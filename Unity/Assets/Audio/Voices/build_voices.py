# build_voices.py — Station Invaders voice pack (T-000815)
# Procedural synthesis only: no samples, no recorded voice, no third-party bank.
# Run with Blender's bundled Python (numpy included):
#   & "C:\Program Files\Blender Foundation\Blender 5.2\5.2\python\bin\python.exe" build_voices.py
# Writes 48 kHz / 16-bit / mono WAV files next to this script, peak-normalised to -1 dBFS.

import math
import os
import wave
import json
import numpy as np

SR = 48000
HERE = os.path.dirname(os.path.abspath(__file__))
PEAK_DBFS = -1.0

# ---------------------------------------------------------------- utilities

def db_to_lin(db):
    return 10.0 ** (db / 20.0)

def fade(x, ms_in=6.0, ms_out=25.0):
    x = x.copy()
    ni = min(len(x), int(SR * ms_in / 1000.0))
    no = min(len(x), int(SR * ms_out / 1000.0))
    if ni > 1:
        x[:ni] *= np.linspace(0.0, 1.0, ni)
    if no > 1:
        x[-no:] *= np.linspace(1.0, 0.0, no)
    return x

def one_pole_lp(x, cutoff):
    a = math.exp(-2.0 * math.pi * cutoff / SR)
    y = np.zeros_like(x)
    acc = 0.0
    for i in range(len(x)):
        acc = (1.0 - a) * x[i] + a * acc
        y[i] = acc
    return y

def resonator_step_coeffs(f, bw):
    r = math.exp(-math.pi * bw / SR)
    theta = 2.0 * math.pi * f / SR
    b = 2.0 * r * math.cos(theta)
    c = -(r * r)
    a = 1.0 - b - c
    return a, b, c

class Cascade:
    """Four cascaded two-pole resonators (formants), coefficients updated per sample."""
    def __init__(self):
        self.y1 = [0.0] * 4
        self.y2 = [0.0] * 4

    def process(self, x, freqs, bws):
        n = len(x)
        out = np.zeros(n)
        y1 = self.y1
        y2 = self.y2
        for i in range(n):
            v = x[i]
            for k in range(4):
                a, b, c = resonator_step_coeffs(freqs[k][i], bws[k])
                y = a * v + b * y1[k] + c * y2[k]
                y2[k] = y1[k]
                y1[k] = y
                v = y
            out[i] = v
        return out

def glottal_source(f0, rng, open_quotient=0.6, jitter=0.012, shimmer=0.06, breath=0.03):
    """Rosenberg glottal pulse, differentiated (flow derivative), with jitter/shimmer and aspiration."""
    n = len(f0)
    flow = np.zeros(n)
    phase = 0.0
    amp = 1.0
    period_jitter = 1.0
    for i in range(n):
        t = phase
        oq = open_quotient
        tp = 0.4 / 0.6 * oq  # opening portion, scaled so closing lands at oq
        tn = oq - tp
        if t < tp:
            flow[i] = 0.5 * (1.0 - math.cos(math.pi * t / tp))
        elif t < oq:
            flow[i] = math.cos(0.5 * math.pi * (t - tp) / max(tn, 1e-4))
        else:
            flow[i] = 0.0
        flow[i] *= amp
        phase += f0[i] * period_jitter / SR
        if phase >= 1.0:
            phase -= 1.0
            period_jitter = 1.0 + jitter * rng.standard_normal()
            amp = 1.0 + shimmer * rng.standard_normal()
    exc = np.diff(flow, prepend=flow[0])
    if breath > 0:
        noise = rng.standard_normal(n)
        noise = one_pole_lp(noise, 3500.0)
        # aspiration follows the open phase roughly through the flow envelope
        exc = exc + breath * noise * (0.25 + 0.75 * flow)
    return exc

# Vowel targets: (F1, F2, F3, F4) in Hz for a neutral adult tract.
VOWELS = {
    "a": (730, 1090, 2440, 3400),
    "e": (530, 1840, 2480, 3500),
    "i": (270, 2290, 3010, 3600),
    "o": (570, 840, 2410, 3400),
    "u": (300, 870, 2240, 3300),
    "y": (300, 1750, 2200, 3400),   # rounded front, cartoon-ish
    "oe": (500, 1500, 2400, 3400),
    "uh": (600, 1200, 2400, 3400),
}
BW = (80.0, 100.0, 140.0, 220.0)

VOICES = {
    # f0 base, tract scale (formant shift), breath, open quotient, vibrato Hz/depth
    "Mara":   dict(f0=152.0, tract=0.93, breath=0.035, oq=0.58, vib_rate=5.1, vib_depth=0.012, tilt=1.00),
    "Idris":  dict(f0=118.0, tract=0.86, breath=0.055, oq=0.64, vib_rate=4.6, vib_depth=0.010, tilt=0.92),
    "Soojin": dict(f0=226.0, tract=1.12, breath=0.025, oq=0.52, vib_rate=5.6, vib_depth=0.016, tilt=1.08),
}

def interp_track(points, n):
    """points: list of (time_fraction, value)."""
    ts = np.array([p[0] for p in points])
    vs = np.array([p[1] for p in points])
    x = np.linspace(0.0, 1.0, n)
    return np.interp(x, ts, vs)


def parallel_formants(x, freqs, bws, gains):
    """Parallel two-pole resonators, alternating sign, so upper formants stay present."""
    n = len(x)
    out = np.zeros(n)
    signs = (1.0, -1.0, 1.0, -1.0)
    for k in range(4):
        y1 = 0.0
        y2 = 0.0
        acc = np.zeros(n)
        for i in range(n):
            a, b, c = resonator_step_coeffs(freqs[k][i], bws[k])
            y = a * x[i] + b * y1 + c * y2
            y2 = y1
            y1 = y
            acc[i] = y
        out += signs[k] * gains[k] * acc
    return out


def pulse_source(f0, rng, breath=0.03, tilt_hz=900.0):
    """Periodic pulse train with light jitter, gentle spectral tilt, and a little aspiration."""
    n = len(f0)
    x = np.zeros(n)
    t = 0.0
    while t < n - 1:
        i = int(t)
        frac = t - i
        amp = 1.0 + 0.04 * rng.standard_normal()
        if i + 1 < n:
            x[i] += amp * (1.0 - frac)
            x[i + 1] += amp * frac
        else:
            x[i] += amp
        step = SR / max(f0[min(i, n - 1)], 40.0)
        step *= 1.0 + 0.008 * rng.standard_normal()
        t += max(step, 8.0)
    x = one_pole_lp(x, tilt_hz)
    if breath > 0:
        noise = one_pole_lp(rng.standard_normal(n), 2800.0)
        x = x + breath * 0.35 * noise * (np.max(np.abs(x)) + 1e-9)
    return x

def syllable(voice, vowel_from, vowel_to, dur, pitch_points, rng, amp=1.0,
             onset=None, breath_extra=0.0, vib=1.0):
    """One voiced gibberish syllable. pitch_points are semitone offsets from the voice base."""
    v = VOICES[voice]
    n = max(8, int(dur * SR))
    semis = interp_track(pitch_points, n)
    t = np.arange(n) / SR
    vibr = 1.0 + vib * v["vib_depth"] * np.sin(2 * math.pi * v["vib_rate"] * t)
    f0 = v["f0"] * (2.0 ** (semis / 12.0)) * vibr
    exc = pulse_source(f0, rng, breath=v["breath"] + breath_extra, tilt_hz=900.0 * v["tilt"])
    fa = VOWELS[vowel_from]
    fb = VOWELS[vowel_to]
    freqs = []
    glide = np.clip((np.linspace(0, 1, n) - 0.25) / 0.5, 0, 1)
    glide = glide * glide * (3 - 2 * glide)
    for k in range(4):
        freqs.append((fa[k] * (1 - glide) + fb[k] * glide) * v["tract"])
    y = parallel_formants(exc, freqs, BW, gains=(1.0, 0.85, 0.55, 0.28))
    # lip radiation
    y = np.diff(y, prepend=y[0])
    # amplitude envelope: soft attack, gentle decay
    env = np.ones(n)
    na = max(2, int(0.018 * SR))
    nr = max(2, int(min(0.06, dur * 0.35) * SR))
    env[:na] = np.linspace(0, 1, na) ** 1.5
    env[-nr:] *= np.linspace(1, 0, nr) ** 1.2
    # slight swell in the middle
    env *= 0.85 + 0.15 * np.sin(np.pi * np.linspace(0, 1, n))
    y = y * env * amp
    if onset == "soft":
        # short low noise burst, like a soft consonant, no lexical content
        nb = int(0.035 * SR)
        burst = rng.standard_normal(nb)
        burst = one_pole_lp(burst, 1800.0 * v["tract"])
        burst *= np.hanning(nb) * 0.25 * np.max(np.abs(y) + 1e-9)
        y[:nb] += burst
    elif onset == "stop":
        nb = int(0.018 * SR)
        burst = rng.standard_normal(nb) * np.linspace(1, 0, nb)
        burst = one_pole_lp(burst, 3000.0)
        gap = int(0.025 * SR)
        y[:gap] *= 0.05
        y[gap:gap + nb] += burst * 0.35 * np.max(np.abs(y) + 1e-9)
    peak = np.max(np.abs(y)) + 1e-12
    return y / peak * amp

def silence(dur):
    return np.zeros(int(dur * SR))

def concat(parts):
    return np.concatenate(parts) if parts else np.zeros(1)

def breath_noise(dur, rng, cutoff=1400.0, shape="sigh"):
    n = int(dur * SR)
    x = rng.standard_normal(n)
    x = one_pole_lp(x, cutoff)
    x = one_pole_lp(x, cutoff)
    tt = np.linspace(0, 1, n)
    if shape == "sigh":
        env = np.sin(np.pi * tt) ** 1.4 * np.exp(-1.2 * tt)
    elif shape == "gasp":
        env = np.minimum(1.0, tt / 0.15) * np.exp(-3.0 * tt)
    else:
        env = np.sin(np.pi * tt)
    return x * env

def laugh(voice, pulses, rng, start_semi, drop_per_pulse, pulse_dur, gap, vowel="a", decay=0.06, breathy=0.02):
    parts = []
    for k in range(pulses):
        semi = start_semi - drop_per_pulse * k + 0.6 * math.sin(k * 1.7)
        wobble = [(0.0, semi + 1.5), (0.35, semi), (1.0, semi - 2.0)]
        s = syllable(voice, vowel, vowel, pulse_dur * (1.0 + 0.05 * k), wobble, rng,
                     amp=max(0.35, 1.0 - decay * k * 2.0), onset=None, breath_extra=breathy)
        parts.append(s)
        if k < pulses - 1:
            parts.append(silence(gap))
    return concat(parts)

# ---------------------------------------------------------------- intentions

def phrase_work(voice, rng):
    """Work conversation: steady, medium pace, small pitch movement, statement then short reply-like rise."""
    if voice == "Mara":
        plan = [("o", "a", 0.20, [(0, 0.5), (1, -0.5)], 0.07, "soft"),
                ("a", "uh", 0.17, [(0, 0.0), (1, -1.0)], 0.06, None),
                ("e", "i", 0.22, [(0, -0.5), (1, 1.0)], 0.16, "stop"),
                ("u", "o", 0.19, [(0, 1.0), (1, -0.5)], 0.06, None),
                ("a", "e", 0.26, [(0, 0.0), (0.6, 0.5), (1, -2.0)], 0.0, "soft")]
    elif voice == "Idris":
        plan = [("uh", "o", 0.22, [(0, -0.5), (1, 0.0)], 0.08, None),
                ("o", "u", 0.24, [(0, 0.0), (1, -1.5)], 0.18, "soft"),
                ("a", "o", 0.20, [(0, 0.5), (1, 0.0)], 0.07, "stop"),
                ("e", "uh", 0.18, [(0, 0.0), (1, 1.5)], 0.06, None),
                ("o", "a", 0.30, [(0, 1.0), (1, -2.5)], 0.0, None)]
    else:
        plan = [("i", "e", 0.16, [(0, 0.5), (1, 0.0)], 0.05, "soft"),
                ("e", "a", 0.18, [(0, 0.0), (1, -0.5)], 0.06, None),
                ("y", "i", 0.17, [(0, -0.5), (1, 1.5)], 0.15, "stop"),
                ("a", "e", 0.15, [(0, 1.0), (1, 0.0)], 0.05, None),
                ("e", "i", 0.24, [(0, 0.5), (0.5, 1.0), (1, -1.5)], 0.0, "soft")]
    parts = [silence(0.04)]
    for vf, vt, d, p, gap, onset in plan:
        parts.append(syllable(voice, vf, vt, d, p, rng, onset=onset))
        parts.append(silence(gap))
    parts.append(silence(0.06))
    return concat(parts)

def phrase_greeting(voice, rng):
    """Casual greeting when a human sees the glue: warm, lifted, rising then settling, smile."""
    if voice == "Mara":
        plan = [("a", "o", 0.26, [(0, 0.5), (0.45, 6.5), (1, 5.0)], 0.05, "soft"),
                ("o", "uh", 0.22, [(0, 5.0), (1, 2.5)], 0.07, None),
                ("e", "i", 0.34, [(0, 3.0), (0.4, 7.0), (1, 1.0)], 0.0, None)]
    elif voice == "Idris":
        plan = [("o", "a", 0.30, [(0, 0.0), (0.45, 6.0), (1, 4.5)], 0.06, None),
                ("a", "e", 0.24, [(0, 5.0), (1, 2.0)], 0.08, "soft"),
                ("uh", "o", 0.38, [(0, 2.5), (0.35, 6.5), (1, 0.0)], 0.0, None)]
    else:
        plan = [("i", "e", 0.22, [(0, 1.5), (0.5, 7.5), (1, 6.0)], 0.05, "soft"),
                ("e", "a", 0.20, [(0, 6.0), (1, 3.5)], 0.06, None),
                ("y", "i", 0.32, [(0, 4.0), (0.4, 8.0), (1, 1.5)], 0.0, None)]
    parts = [silence(0.04)]
    for vf, vt, d, p, gap, onset in plan:
        parts.append(syllable(voice, vf, vt, d, p, rng, onset=onset, vib=1.3))
        parts.append(silence(gap))
    parts.append(silence(0.08))
    return concat(parts)

def phrase_surprise(voice, rng):
    """Surprise: quick gasp, sharp upward leap, short bright vowel, fast drop."""
    parts = [silence(0.03)]
    gasp = breath_noise(0.09 if voice != "Idris" else 0.11, rng, cutoff=2200.0, shape="gasp")
    gasp = gasp / (np.max(np.abs(gasp)) + 1e-12) * 0.35
    parts.append(gasp)
    parts.append(silence(0.015))
    if voice == "Mara":
        parts.append(syllable(voice, "a", "a", 0.34, [(0, 3.0), (0.18, 9.0), (0.55, 7.5), (1, 1.0)], rng, onset="stop"))
        parts.append(silence(0.05))
        parts.append(syllable(voice, "o", "uh", 0.20, [(0, 2.0), (1, -1.0)], rng, amp=0.7))
    elif voice == "Idris":
        parts.append(syllable(voice, "o", "a", 0.40, [(0, 2.0), (0.2, 8.0), (0.6, 6.0), (1, -1.5)], rng, onset="stop"))
        parts.append(silence(0.06))
        parts.append(syllable(voice, "u", "o", 0.24, [(0, 0.5), (1, -2.5)], rng, amp=0.65))
    else:
        parts.append(syllable(voice, "i", "e", 0.30, [(0, 4.0), (0.15, 11.0), (0.5, 9.0), (1, 2.0)], rng, onset="stop"))
        parts.append(silence(0.04))
        parts.append(syllable(voice, "e", "i", 0.18, [(0, 3.0), (1, 0.0)], rng, amp=0.7))
    parts.append(silence(0.06))
    return concat(parts)

def phrase_laugh(voice, rng):
    """Card-night laughter: rhythmic voiced pulses, descending, bouncy."""
    parts = [silence(0.03)]
    if voice == "Mara":
        parts.append(laugh(voice, 6, rng, start_semi=5.0, drop_per_pulse=0.7, pulse_dur=0.13, gap=0.055, vowel="a"))
        parts.append(silence(0.12))
        parts.append(laugh(voice, 4, rng, start_semi=3.5, drop_per_pulse=0.9, pulse_dur=0.12, gap=0.06, vowel="a", decay=0.09))
    elif voice == "Idris":
        parts.append(laugh(voice, 5, rng, start_semi=3.0, drop_per_pulse=0.8, pulse_dur=0.16, gap=0.07, vowel="o", breathy=0.03))
        parts.append(silence(0.14))
        parts.append(laugh(voice, 3, rng, start_semi=1.5, drop_per_pulse=1.0, pulse_dur=0.17, gap=0.075, vowel="o", decay=0.1, breathy=0.03))
    else:
        parts.append(laugh(voice, 7, rng, start_semi=6.5, drop_per_pulse=0.55, pulse_dur=0.105, gap=0.045, vowel="i"))
        parts.append(silence(0.10))
        parts.append(laugh(voice, 5, rng, start_semi=5.0, drop_per_pulse=0.7, pulse_dur=0.10, gap=0.05, vowel="e", decay=0.07))
    parts.append(silence(0.08))
    return concat(parts)

def phrase_fatigue(voice, rng):
    """End-of-shift fatigue: slow, low, sagging pitch, breathy, ending in a sigh."""
    parts = [silence(0.05)]
    if voice == "Mara":
        plan = [("o", "uh", 0.42, [(0, -1.0), (1, -3.5)], 0.16),
                ("uh", "a", 0.38, [(0, -3.0), (1, -5.0)], 0.20),
                ("a", "o", 0.55, [(0, -4.0), (1, -7.0)], 0.10)]
    elif voice == "Idris":
        plan = [("u", "o", 0.48, [(0, -1.5), (1, -4.0)], 0.18),
                ("o", "uh", 0.44, [(0, -3.5), (1, -5.5)], 0.22),
                ("uh", "u", 0.62, [(0, -4.5), (1, -8.0)], 0.10)]
    else:
        plan = [("e", "uh", 0.36, [(0, -0.5), (1, -3.0)], 0.15),
                ("uh", "oe", 0.34, [(0, -2.5), (1, -4.5)], 0.18),
                ("oe", "u", 0.50, [(0, -3.5), (1, -6.5)], 0.10)]
    for vf, vt, d, p, gap in plan:
        parts.append(syllable(voice, vf, vt, d, p, rng, breath_extra=0.08, vib=0.4, amp=0.85))
        parts.append(silence(gap))
    sigh = breath_noise(0.55 if voice != "Idris" else 0.65, rng, cutoff=1100.0, shape="sigh")
    sigh = sigh / (np.max(np.abs(sigh)) + 1e-12) * 0.28
    parts.append(sigh)
    parts.append(silence(0.06))
    return concat(parts)

# ---------------------------------------------------------------- Pip

def tone(freq_points, dur, rng, harmonics=((1, 1.0), (2, 0.18), (3, 0.06)), attack=0.012, release=0.08, trem_rate=0.0, trem_depth=0.0, amp=1.0):
    n = int(dur * SR)
    f = interp_track(freq_points, n)
    phase = 2 * math.pi * np.cumsum(f) / SR
    y = np.zeros(n)
    for h, g in harmonics:
        y += g * np.sin(h * phase)
    t = np.arange(n) / SR
    if trem_depth > 0:
        y *= 1.0 - trem_depth * 0.5 * (1 - np.cos(2 * math.pi * trem_rate * t))
    env = np.ones(n)
    na = max(2, int(attack * SR))
    nr = max(2, int(release * SR))
    env[:na] = np.sin(np.linspace(0, math.pi / 2, na)) ** 2
    env[-nr:] *= np.sin(np.linspace(math.pi / 2, 0, nr)) ** 2
    y *= env * amp
    return y

def pip_friendly(variant, rng):
    parts = [silence(0.02)]
    if variant == 1:
        # two soft rising notes, major third then fifth feel, rounded
        parts.append(tone([(0, 660), (1, 700)], 0.16, rng, release=0.06))
        parts.append(silence(0.05))
        parts.append(tone([(0, 830), (0.6, 880), (1, 880)], 0.26, rng, release=0.12, amp=0.95))
    else:
        parts.append(tone([(0, 740), (1, 760)], 0.12, rng, release=0.05))
        parts.append(silence(0.04))
        parts.append(tone([(0, 880), (1, 900)], 0.12, rng, release=0.05, amp=0.9))
        parts.append(silence(0.04))
        parts.append(tone([(0, 1100), (0.5, 1175), (1, 1175)], 0.30, rng, release=0.16, amp=0.95))
    parts.append(silence(0.05))
    return concat(parts)

def pip_alert(variant, rng):
    parts = [silence(0.02)]
    if variant == 1:
        for k in range(4):
            f = 1320 if k % 2 == 0 else 990
            parts.append(tone([(0, f), (1, f * 0.985)], 0.09, rng,
                              harmonics=((1, 1.0), (2, 0.35), (3, 0.22), (4, 0.08)),
                              attack=0.004, release=0.03, amp=1.0 if k % 2 == 0 else 0.85))
            parts.append(silence(0.055))
    else:
        # rising urgent chirps, three pairs
        for k in range(3):
            base = 1180 + 80 * k
            parts.append(tone([(0, base), (1, base * 1.26)], 0.11, rng,
                              harmonics=((1, 1.0), (2, 0.3), (3, 0.18)),
                              attack=0.004, release=0.025))
            parts.append(silence(0.035))
            parts.append(tone([(0, base * 1.26), (1, base * 1.24)], 0.07, rng,
                              harmonics=((1, 1.0), (2, 0.3), (3, 0.18)),
                              attack=0.004, release=0.02, amp=0.8))
            parts.append(silence(0.09))
    parts.append(silence(0.04))
    return concat(parts)

# ---------------------------------------------------------------- output

def normalize(x):
    x = x - np.mean(x)
    x = fade(x)
    peak = np.max(np.abs(x)) + 1e-12
    x = x * (db_to_lin(PEAK_DBFS) / peak)
    return x

def write_wav(path, x):
    pcm = np.clip(np.round(x * 32767.0), -32768, 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())

def stats(x):
    peak = float(np.max(np.abs(x)))
    rms = float(np.sqrt(np.mean(x * x)))
    clipped = int(np.sum(np.abs(x) >= 0.999))
    return dict(duration=round(len(x) / SR, 3),
                peak_dbfs=round(20 * math.log10(peak + 1e-12), 2),
                rms_dbfs=round(20 * math.log10(rms + 1e-12), 2),
                clipped_samples=clipped,
                dc=round(float(np.mean(x)), 6))

def main():
    jobs = []
    intentions = [
        ("WorkConversation", phrase_work, "Conversation de travail (quart 1) : débit moyen, hauteur stable, petites inflexions."),
        ("GreetingGlue", phrase_greeting, "Salut décontracté quand un humain voit la glue : contour montant puis posé, timbre plus ouvert."),
        ("Surprise", phrase_surprise, "Surprise : petit souffle, saut de hauteur brusque vers le haut, puis redescente."),
        ("CardsLaugh", phrase_laugh, "Rires de soirée cartes (quart 2) : impulsions rythmées qui descendent."),
        ("EndShiftFatigue", phrase_fatigue, "Fatigue de fin de quart : lent, grave, hauteur qui s'affaisse, souffle, soupir final."),
    ]
    report = []
    seed = 815
    for intent, fn, desc in intentions:
        for voice in ("Mara", "Idris", "Soojin"):
            rng = np.random.default_rng(seed)
            seed += 1
            audio = normalize(fn(voice, rng))
            name = f"VO_{intent}_{voice}.wav"
            write_wav(os.path.join(HERE, name), audio)
            st = stats(audio)
            st.update(file=name, voice=voice, intention=intent)
            report.append(st)
    for variant in (1, 2):
        rng = np.random.default_rng(seed); seed += 1
        audio = normalize(pip_friendly(variant, rng))
        name = f"PIP_Friendly_0{variant}.wav"
        write_wav(os.path.join(HERE, name), audio)
        st = stats(audio); st.update(file=name, voice="Pip", intention="Friendly")
        report.append(st)
    for variant in (1, 2):
        rng = np.random.default_rng(seed); seed += 1
        audio = normalize(pip_alert(variant, rng))
        name = f"PIP_Alert_0{variant}.wav"
        write_wav(os.path.join(HERE, name), audio)
        st = stats(audio); st.update(file=name, voice="Pip", intention="Alert")
        report.append(st)
    with open(os.path.join(HERE, "voices_checks.json"), "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    for st in report:
        print(f"{st['file']:36s} {st['duration']:6.3f}s  peak {st['peak_dbfs']:6.2f} dBFS  rms {st['rms_dbfs']:6.2f}  clip {st['clipped_samples']}")

if __name__ == "__main__":
    main()
