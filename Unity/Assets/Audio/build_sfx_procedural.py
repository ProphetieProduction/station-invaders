# build_sfx_procedural.py — Station Invaders (PICO Space Program), T-000816
# Synthese procedurale originale des SFX de la glue et de l'ambiance de la nef Terminus.
# Aucun echantillon externe : tout est genere par ce script (numpy, stdlib wave).
# Usage : python build_sfx_procedural.py [dossier_sortie]   (defaut : dossier du script)
import os, sys, wave, json
import numpy as np

SR = 48000
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.abspath(__file__))
PEAK_DB = -3.0      # crete visee pour les one-shots
LOOP_RMS_DB = -20.0 # niveau RMS vise pour les boucles

# ---------------------------------------------------------------- outils
def t_axis(dur):
    return np.arange(int(round(dur * SR))) / SR

def rng_for(seed):
    return np.random.default_rng(seed)

def fft_filter(x, lo=None, hi=None, slope_db_oct=24.0, tilt_db_oct=0.0):
    """Filtre passe-bande a pentes douces dans le domaine frequentiel (zero phase)."""
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    g = np.ones_like(f)
    ff = np.maximum(f, 1e-3)
    if lo:
        r = ff / lo
        g *= 1.0 / np.sqrt(1.0 + r ** (-slope_db_oct / 3.0103))
    if hi:
        r = ff / hi
        g *= 1.0 / np.sqrt(1.0 + r ** (slope_db_oct / 3.0103))
    if tilt_db_oct:
        g *= (ff / 1000.0) ** (tilt_db_oct / 6.0206)
    g[0] = 0.0
    return np.fft.irfft(X * g, n)

def fft_filter_lin(x, lo=None, hi=None, slope_db_oct=24.0):
    """Meme filtre, mais sans repli circulaire : zeros ajoutes avant et apres (one-shots)."""
    pad = SR // 2
    if x.ndim == 1:
        y = fft_filter(np.pad(x, (pad, pad)), lo, hi, slope_db_oct)
        return y[pad:-pad]
    cols = [fft_filter_lin(x[:, c], lo, hi, slope_db_oct) for c in range(x.shape[1])]
    return np.stack(cols, axis=1)

def finish_oneshot(x, fin=0.003, fout=0.03, peak_db=PEAK_DB):
    x = dc_remove(x)
    x = fade_edges(x, fin, fout)
    return peak_norm(x, peak_db)

def noise(n, seed):
    return rng_for(seed).standard_normal(n)

def band_noise(n, seed, lo=None, hi=None, slope=24.0, tilt=0.0):
    return fft_filter(noise(n, seed), lo, hi, slope, tilt)

def sweep_noise(n, seed, centres, width_oct=0.6, slope=30.0):
    """Bruit dont la bande suit une courbe de frequences centrales (variation dans le temps),
    par fondu entre quelques bandes fixes."""
    centres = np.asarray(centres, dtype=float)
    bands = np.geomspace(centres.min() * 0.5, centres.max() * 2.0, 14)
    src = noise(n, seed)
    outs = [fft_filter(src, b / 2 ** width_oct, b * 2 ** width_oct, slope) for b in bands]
    logb = np.log2(bands)
    lc = np.log2(np.clip(centres, bands[0], bands[-1]))
    y = np.zeros(n)
    idx = np.clip(np.searchsorted(logb, lc) - 1, 0, len(bands) - 2)
    frac = (lc - logb[idx]) / (logb[idx + 1] - logb[idx])
    for k in range(len(bands) - 1):
        m = idx == k
        if not m.any():
            continue
        y[m] = outs[k][m] * (1 - frac[m]) + outs[k + 1][m] * frac[m]
    return y

def osc(freq, phase0=0.0):
    freq = np.asarray(freq, dtype=float)
    ph = phase0 + 2 * np.pi * np.cumsum(freq) / SR
    return np.sin(ph)

def env_ar(n, attack, release, curve=2.0):
    t = np.arange(n) / SR
    dur = n / SR
    a = np.clip(t / max(attack, 1e-5), 0, 1)
    r = np.clip((dur - t) / max(release, 1e-5), 0, 1) ** curve
    return a * a * (3 - 2 * a) * r

def expdec(n, tau, delay=0.0):
    t = np.arange(n) / SR - delay
    e = np.where(t >= 0, np.exp(-np.maximum(t, 0) / tau), 0.0)
    if delay > 0:
        k = int(0.003 * SR)
        ramp = np.clip((np.arange(n) / SR - delay) / 0.003, 0, 1)
        e *= ramp
    return e

def place(buf, sig, at):
    i = int(round(at * SR))
    j = min(len(buf), i + len(sig))
    if i < len(buf):
        buf[i:j] += sig[: j - i]

def bubble(f0, dur, rise=1.6, tau=None, amp=1.0):
    """Petite bulle : sinus dont la frequence monte vite (resonance de bulle)."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    f = f0 * (1 + (rise - 1) * t / dur)
    tau = tau or dur / 3
    return amp * osc(f) * expdec(n, tau) * np.clip(t / 0.0015, 0, 1)

def reverb(x, decay=1.2, seed=7, wet=0.25, predelay=0.012, lo=120, hi=6500):
    """Reverb simple par convolution avec un bruit qui decroit (la nef, grand volume metallique)."""
    if x.ndim == 1:
        x = x[:, None]
    n = len(x)
    tail = int(decay * 1.6 * SR)
    m = n + tail
    N = 1 << int(np.ceil(np.log2(m)))
    out = np.zeros((m, x.shape[1]))
    pd = int(predelay * SR)
    for c in range(x.shape[1]):
        ir = rng_for(seed + c).standard_normal(tail) * np.exp(-np.arange(tail) / SR / (decay / 6.9))
        ir = fft_filter(ir, lo, hi)
        ir[: int(0.004 * SR)] *= np.linspace(0, 1, int(0.004 * SR))
        ir /= np.sqrt(np.sum(ir ** 2)) + 1e-12
        w = np.fft.irfft(np.fft.rfft(x[:, c], N) * np.fft.rfft(ir, N), N)[:m]
        dry = np.zeros(m); dry[:n] = x[:, c]
        wsh = np.zeros(m); wsh[pd:] = w[: m - pd]
        out[:, c] = dry + wet * wsh * np.sqrt(n) * 0.0 + wet * wsh * 3.0
    return out if out.shape[1] > 1 else out[:, 0]

def fade_edges(x, fin=0.004, fout=0.02):
    n = len(x)
    a = int(fin * SR); b = int(fout * SR)
    w = np.ones(n)
    if a > 0: w[:a] = np.linspace(0, 1, a)
    if b > 0: w[-b:] *= np.linspace(1, 0, b) ** 1.5
    return x * (w if x.ndim == 1 else w[:, None])

def dc_remove(x):
    return x - x.mean(axis=0)

def peak_norm(x, db=PEAK_DB):
    p = np.max(np.abs(x)) + 1e-12
    return x * (10 ** (db / 20) / p)

def rms_norm(x, db=LOOP_RMS_DB, max_peak_db=-2.0):
    r = np.sqrt(np.mean(x ** 2)) + 1e-12
    y = x * (10 ** (db / 20) / r)
    p = np.max(np.abs(y))
    lim = 10 ** (max_peak_db / 20)
    if p > lim:
        y *= lim / p
    return y

def write_wav(path, x):
    x = np.asarray(x, dtype=float)
    if x.ndim == 1:
        x = x[:, None]
    pcm = np.round(np.clip(x, -1, 1) * 32767).astype("<i2")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as w:
        w.setnchannels(x.shape[1]); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())

def loop_wrap_tail(x, tail):
    """Replie la queue (au-dela de la longueur de boucle) sur le debut : bouclage exact."""
    n = len(x) - len(tail) if tail is not None else len(x)
    return x

# ---------------------------------------------------------------- SFX glue
def glue_move_suction_loop():
    """Deplacement ventouse : suite de petites ventouses humides qui se posent et se decollent."""
    L = 2.4
    n = int(L * SR)
    out = np.zeros(n + SR)  # marge pour replier les queues
    r = rng_for(101)
    steps = 6
    for k in range(steps):
        at = k * L / steps + r.uniform(-0.02, 0.02)
        at = at % L
        # pose : petit "plop" mou, grave et humide
        d = 0.09
        m = int(d * SR)
        f = 260 * (1 - 0.35 * np.arange(m) / m) * r.uniform(0.92, 1.08)
        plop = osc(f) * expdec(m, 0.022) * 0.9
        slap = band_noise(m, 200 + k, 300, 2500) * expdec(m, 0.008) * 0.5
        place(out, plop + slap, at)
        # decollement : "schlick" aspirant, bande qui monte, plus aigu
        d2 = 0.11
        m2 = int(d2 * SR)
        c = np.linspace(900, 2600, m2) * r.uniform(0.9, 1.1)
        sch = sweep_noise(m2, 300 + k, c, 0.45) * env_ar(m2, 0.03, 0.05, 1.5) * 0.55
        place(out, sch, at + L / steps * 0.55)
    y = out[:n] + np.pad(out[n:], (0, n - len(out[n:])))
    y = fft_filter(y, 90, 7000)
    return rms_norm(y, -21)

def bladder_inflate():
    dur = 1.5
    n = int(dur * SR); t = np.arange(n) / SR; u = t / dur
    c = 350 + 1500 * u ** 1.3
    air = sweep_noise(n, 401, c, 0.7) * (np.sin(np.pi * u) ** 1.2) * 0.8
    # membrane qui s'etire : petite resonance qui monte
    mem = osc(140 + 190 * u ** 1.5) * np.sin(np.pi * u) ** 2 * 0.25
    # leger tremblement elastique
    mem *= 1 + 0.3 * np.sin(2 * np.pi * 9 * t)
    y = air + mem
    y = fade_edges(y, 0.02, 0.12)
    return finish_oneshot(fft_filter_lin(y, 80, 8000), 0.02, 0.12)

def bladder_deflate():
    dur = 1.2
    n = int(dur * SR); t = np.arange(n) / SR; u = t / dur
    c = 2600 - 2000 * u ** 0.8
    air = sweep_noise(n, 402, c, 0.55) * (np.exp(-2.2 * u)) * np.clip(u / 0.03, 0, 1) * 0.9
    # petit petillement de membrane en fin de degonflement ("pbbt" doux, sans voix)
    flut = np.zeros(n)
    r = rng_for(403)
    tt = 0.55
    while tt < 1.05:
        m = int(0.03 * SR)
        flut_b = band_noise(m, int(tt * 10000), 150, 900) * expdec(m, 0.008)
        place(flut, flut_b * (1.05 - tt), tt)
        tt += r.uniform(0.035, 0.06)
    body = osc(220 - 120 * u) * np.exp(-3 * u) * 0.18
    y = air + flut * 0.7 + body
    y = fade_edges(y, 0.005, 0.1)
    return finish_oneshot(fft_filter_lin(y, 70, 8500), 0.005, 0.1)

def propulsion():
    """Detente : la glue se comprime puis se propulse (poussee elastique + souffle)."""
    dur = 0.7
    n = int(dur * SR); t = np.arange(n) / SR
    # compression : petite montee de tension
    ten = osc(180 + 500 * np.clip(t / 0.12, 0, 1) ** 2) * np.clip(t / 0.12, 0, 1) * (t < 0.12) * 0.25
    # detente : "boing" mou descendant
    tr = np.maximum(t - 0.12, 0)
    f = 120 + 420 * np.exp(-tr / 0.07)
    boing = osc(f) * expdec(n, 0.09, 0.12) * 0.8
    boing *= 1 + 0.25 * np.sin(2 * np.pi * 28 * tr) * np.exp(-tr / 0.15)
    # souffle de poussee
    c = 600 + 2200 * np.exp(-tr / 0.12)
    wh = sweep_noise(n, 501, c, 0.8) * expdec(n, 0.13, 0.12) * 0.6
    y = ten + boing + wh
    y = fade_edges(y, 0.003, 0.08)
    return finish_oneshot(fft_filter_lin(y, 60, 9000), 0.003, 0.08)

def throw_flight():
    """Lancer : volee dans l'air de la nef, souffle qui passe puis s'eloigne, avec trainee."""
    dur = 1.3
    n = int(dur * SR); t = np.arange(n) / SR; u = t / dur
    c = 700 + 2600 * np.sin(np.pi * np.clip(u * 1.15, 0, 1)) ** 1.5
    who = sweep_noise(n, 502, c, 0.9) * (np.sin(np.pi * u) ** 1.4)
    # trainee gelatineuse : leger vibrato
    who *= 1 + 0.18 * np.sin(2 * np.pi * (14 - 6 * u) * t)
    trail = osc(520 - 260 * u) * np.sin(np.pi * u) ** 2 * 0.08
    y = who + trail
    y = reverb(y, decay=1.0, seed=51, wet=0.18)
    return finish_oneshot(y, 0.02, 0.25)

def stick():
    """Collage : arrivee sur une surface, "splatch" mou puis succion qui accroche."""
    dur = 0.55
    n = int(dur * SR); t = np.arange(n) / SR
    m = n
    splat = band_noise(m, 601, 200, 3500) * expdec(m, 0.018) * 0.9
    thud = osc(150 * np.exp(-t / 0.05) + 70) * expdec(m, 0.05) * 0.7
    # succion : bande etroite qui monte
    c = 500 + 1800 * np.clip((t - 0.05) / 0.25, 0, 1)
    suck = sweep_noise(m, 602, c, 0.35) * expdec(m, 0.09, 0.05) * 0.5
    y = splat + thud + suck
    y = reverb(y, decay=0.6, seed=61, wet=0.12)
    y = fade_edges(y, 0.001, 0.08)
    return finish_oneshot(fft_filter_lin(y, 50, 9000), 0.001, 0.08)

def coffee_absorb():
    """Absorption de cafe : aspiration humide, gorgées, petites bulles."""
    dur = 1.4
    n = int(dur * SR); t = np.arange(n) / SR; u = t / dur
    slurp = sweep_noise(n, 701, 500 + 900 * u, 0.5) * (np.sin(np.pi * u) ** 0.8) * 0.35
    y = slurp.copy()
    r = rng_for(702)
    for k, at in enumerate([0.08, 0.38, 0.66, 0.95]):
        d = 0.22
        m = int(d * SR)
        tt = np.arange(m) / SR
        g = sweep_noise(m, 710 + k, 700 + 1500 * tt / d, 0.4) * env_ar(m, 0.05, 0.08, 1.2)
        gl = osc(180 + 260 * tt / d) * env_ar(m, 0.04, 0.1) * 0.35
        place(y, (g * 0.8 + gl) * r.uniform(0.8, 1.0), at)
    for k in range(9):
        at = r.uniform(0.1, 1.2)
        place(y, bubble(r.uniform(500, 1400), r.uniform(0.04, 0.08), 1.5, amp=r.uniform(0.12, 0.3)), at)
    y = fade_edges(y, 0.02, 0.12)
    return finish_oneshot(fft_filter_lin(y, 90, 8000), 0.02, 0.12)

def coffee_splash():
    """Splash / flaque de cafe : eclaboussure liquide puis gouttes en apesanteur."""
    dur = 1.1
    n = int(dur * SR)
    m = int(0.25 * SR)
    sp = band_noise(m, 801, 400, 6000) * expdec(m, 0.05) * 0.9
    y = np.zeros(n)
    place(y, sp, 0.0)
    place(y, osc(np.linspace(220, 90, m)) * expdec(m, 0.06) * 0.5, 0.0)
    r = rng_for(802)
    for k in range(7):
        at = r.uniform(0.12, 0.9)
        place(y, bubble(r.uniform(700, 2200), r.uniform(0.05, 0.1), 1.8, amp=r.uniform(0.2, 0.45) * (1 - at * 0.6)), at)
    y = reverb(y, decay=0.7, seed=81, wet=0.15)
    y = fade_edges(y, 0.001, 0.12)
    return finish_oneshot(fft_filter_lin(y, 70, 10000), 0.001, 0.12)

def elec_arc():
    """Arc electrique : crepitements secs et irreguliers."""
    dur = 0.8
    n = int(dur * SR)
    y = np.zeros(n)
    r = rng_for(901)
    tt = 0.0
    while tt < dur - 0.05:
        d = r.uniform(0.004, 0.03)
        m = int(d * SR)
        crack = band_noise(m, int(r.integers(1, 1e6)), 1500, 14000, 18) * expdec(m, d / 3)
        place(y, crack * r.uniform(0.4, 1.0), tt)
        tt += r.uniform(0.008, 0.06)
    buzz = np.sign(np.sin(2 * np.pi * 120 * np.arange(n) / SR)) * band_noise(n, 902, 800, 5000) * 0.0
    hum = osc(np.full(n, 120.0)) * 0.08 * env_ar(n, 0.02, 0.1)
    y = y + hum + buzz
    y = fade_edges(y, 0.002, 0.06)
    return finish_oneshot(fft_filter_lin(y, 150, 15000), 0.002, 0.06)

def elec_charge():
    """Charge electrique : la glue absorbe une charge, bourdonnement qui monte et crepite."""
    dur = 1.8
    n = int(dur * SR); t = np.arange(n) / SR; u = t / dur
    f = 90 * 2 ** (1.6 * u)
    tone = sum(osc(f * h) / h ** 1.3 for h in (1, 2, 3, 5)) * 0.35
    tone *= 1 + 0.2 * np.sin(2 * np.pi * 7 * t)
    shimmer = band_noise(n, 1001, 2500, 9000) * u ** 2 * 0.25
    y = (tone + shimmer) * np.clip(u / 0.1, 0, 1)
    r = rng_for(1002)
    for k in range(14):
        at = r.uniform(0.4, 1.7)
        m = int(0.012 * SR)
        place(y, band_noise(m, 1010 + k, 2000, 12000) * expdec(m, 0.003) * 0.35 * at / dur, at)
    # fin : petit "cling" de charge pleine
    m = int(0.25 * SR)
    place(y, (osc(np.full(m, 1760.0)) + 0.5 * osc(np.full(m, 2640.0))) * expdec(m, 0.06) * 0.25, 1.55)
    y = fade_edges(y, 0.01, 0.08)
    return finish_oneshot(fft_filter_lin(y, 60, 13000), 0.01, 0.08)

def cleaner_hum_loop():
    """Bourdonnement du robot nettoyeur magnetique : moteur + brosses, boucle."""
    L = 4.0
    n = int(L * SR); t = np.arange(n) / SR
    def harm(f0, amps):
        s = np.zeros(n)
        for h, a in enumerate(amps, start=1):
            k = round(f0 * h * L) / L  # frequence calee sur la grille de la boucle
            s += a * np.sin(2 * np.pi * k * t + h * 0.7)
        return s
    motor = harm(96.0, [1.0, 0.55, 0.35, 0.2, 0.15, 0.1, 0.08])
    whine = harm(612.0, [0.12, 0.05])
    # modulation d'amplitude calee sur la boucle (2 Hz et 0.5 Hz)
    am = 1 + 0.12 * np.sin(2 * np.pi * 2.0 * t) + 0.06 * np.sin(2 * np.pi * 0.5 * t + 1.0)
    brush = periodic_band_noise(n, 1101, 1200, 5000) * (0.18 + 0.05 * np.sin(2 * np.pi * 3.0 * t))
    roll = periodic_band_noise(n, 1102, 60, 250) * 0.25
    y = motor * am * 0.5 + whine + brush + roll
    return rms_norm(y, -21)

def cleaner_suction_loop():
    """Aspiration du robot nettoyeur : souffle d'aspiration continu, boucle."""
    L = 3.0
    n = int(L * SR); t = np.arange(n) / SR
    air = periodic_band_noise(n, 1201, 250, 4500, tilt=-3) 
    hiss = periodic_band_noise(n, 1202, 3000, 9000) * 0.25
    whine_f = round(880 * L) / L
    whine = np.sin(2 * np.pi * whine_f * t) * 0.08
    puls = 1 + 0.15 * np.sin(2 * np.pi * (round(11 * L) / L) * t) + 0.08 * np.sin(2 * np.pi * t / L * 2)
    low = np.sin(2 * np.pi * (round(140 * L) / L) * t) * 0.2
    y = (air + hiss + whine) * puls + low
    return rms_norm(y, -21)

def periodic_band_noise(n, seed, lo, hi, tilt=0.0):
    """Bruit exactement periodique sur n echantillons (spectre limite aux bins de la boucle)."""
    r = rng_for(seed)
    f = np.fft.rfftfreq(n, 1 / SR)
    mag = np.zeros_like(f)
    sel = (f >= lo * 0.5) & (f <= hi * 2)
    mag[sel] = 1.0
    ff = np.maximum(f, 1e-3)
    mag *= 1 / np.sqrt(1 + (ff / lo) ** -8)
    mag *= 1 / np.sqrt(1 + (ff / hi) ** 8)
    if tilt:
        mag *= (ff / 1000) ** (tilt / 6.0206)
    ph = r.uniform(0, 2 * np.pi, len(f))
    X = mag * np.exp(1j * ph); X[0] = 0
    y = np.fft.irfft(X, n)
    return y / (np.std(y) + 1e-12)

def mirror_startle():
    """Sursaut comique devant le miroir : petit bond gelatineux, tremblement, retombee molle. Pas de voix."""
    dur = 0.9
    n = int(dur * SR); t = np.arange(n) / SR
    # "boing" surpris qui monte vite
    f = 300 + 900 * np.clip(t / 0.09, 0, 1) ** 0.7
    f = np.where(t > 0.09, 1200 * np.exp(-(t - 0.09) / 0.25) + 260, f)
    vib = 1 + 0.06 * np.sin(2 * np.pi * 22 * t) * np.exp(-t / 0.3)
    boing = osc(f * vib) * expdec(n, 0.22) * np.clip(t / 0.004, 0, 1)
    boing += 0.3 * osc(2 * f) * expdec(n, 0.1)
    # gelatine qui tremble
    wob = osc(95 + 30 * np.sin(2 * np.pi * 13 * t)) * expdec(n, 0.18, 0.12) * 0.5
    # retombee : petit "plop"
    m = int(0.12 * SR)
    plop = osc(np.linspace(240, 130, m)) * expdec(m, 0.03)
    y = boing * 0.8 + wob
    place(y, plop * 0.6, 0.62)
    y = reverb(y, decay=0.6, seed=131, wet=0.12)
    y = fade_edges(y, 0.002, 0.1)
    return finish_oneshot(fft_filter_lin(y, 60, 9000), 0.003, 0.08)

def r12_resonance():
    """Resonance douce du caisson R-12 : appel cristallin et tendre du petit enferme."""
    dur = 3.6
    n = int(dur * SR); t = np.arange(n) / SR
    y = np.zeros(n + SR)
    def chime(at, f0, amp, tau):
        m = int(3.0 * SR)
        tt = np.arange(m) / SR
        parts = [(1.0, 1.0, tau), (2.76, 0.35, tau * 0.6), (5.40, 0.12, tau * 0.35), (8.93, 0.05, tau * 0.2)]
        s = np.zeros(m)
        for ratio, a, tu in parts:
            s += a * np.sin(2 * np.pi * f0 * ratio * tt) * np.exp(-tt / tu)
            s += a * 0.3 * np.sin(2 * np.pi * f0 * ratio * 1.004 * tt) * np.exp(-tt / tu)  # battement doux
        s *= np.clip(tt / 0.02, 0, 1) * amp
        # corps du caisson : resonance grave douce
        s += 0.25 * amp * np.sin(2 * np.pi * f0 * 0.5 * tt) * np.exp(-tt / (tau * 1.2)) * np.clip(tt / 0.03, 0, 1)
        place(y, s, at)
    chime(0.0, 659.26, 0.8, 0.9)    # mi
    chime(0.55, 987.77, 0.55, 0.8)  # si
    chime(1.15, 783.99, 0.45, 1.0)  # sol
    y = y[: n + SR]
    y = reverb(y, decay=1.8, seed=141, wet=0.3)
    y = y[:n] if len(y) >= n else np.pad(y, (0, n - len(y)))
    # on garde la queue complete dans la duree : fondu long
    y = fade_edges(y, 0.005, 0.6)
    return finish_oneshot(fft_filter_lin(y, 120, 12000), 0.005, 0.6, -4)

# ---------------------------------------------------------------- ambiance
def ambience_loop():
    """Boucle d'ambiance de la nef Terminus au-dessus de Venus : ventilation, structure, machines lointaines."""
    L = 60.0
    n = int(L * SR); t = np.arange(n) / SR
    def tone(f0, a, ph=0.0):
        k = round(f0 * L) / L
        return a * np.sin(2 * np.pi * k * t + ph)
    def lfo(cycles, ph=0.0):
        return np.sin(2 * np.pi * cycles * t / L + ph)
    # ventilation : souffle large, grave-medium, lentement module
    vent = periodic_band_noise(n, 2001, 70, 900, tilt=-4.5)
    vent *= 1 + 0.10 * lfo(3, 0.4) + 0.05 * lfo(7, 2.0)
    vent_hi = periodic_band_noise(n, 2002, 900, 3500, tilt=-3) * 0.08 * (1 + 0.15 * lfo(5, 1.1))
    # structure : grondement grave de la coque
    hull = tone(41.0, 0.35) + tone(61.5, 0.18, 1.0) + tone(82.0, 0.08, 2.0)
    hull *= 1 + 0.08 * lfo(2)
    # racks Bromo : nappes de ventilateurs lointains
    racks = tone(180.0, 0.05, 0.3) + tone(360.0, 0.025, 1.7) + tone(243.0, 0.02, 0.9)
    racks *= 1 + 0.2 * lfo(4, 0.2)
    mono = vent * 0.55 + vent_hi + hull + racks

    # evenements lointains replies sur la boucle (stereo)
    left = mono.copy(); right = mono.copy()
    r = rng_for(2003)
    def put_wrap(sigL, sigR, at):
        i = int(round(at * SR)) % n
        for k in range(len(sigL)):
            j = (i + k) % n
            left[j] += sigL[k]; right[j] += sigR[k]
    def pan(sig, p):
        a = (p + 1) * np.pi / 4
        return sig * np.cos(a), sig * np.sin(a)
    # cliquetis metalliques lointains (dilatation, relais)
    for k in range(9):
        at = r.uniform(0, L)
        m = int(0.5 * SR); tt = np.arange(m) / SR
        f0 = r.uniform(900, 2400)
        s = (np.sin(2 * np.pi * f0 * tt) + 0.4 * np.sin(2 * np.pi * f0 * 2.7 * tt)) * np.exp(-tt / r.uniform(0.05, 0.12))
        s += band_noise(m, 2100 + k, 1500, 6000) * np.exp(-tt / 0.01) * 0.5
        s *= r.uniform(0.015, 0.035)
        s = reverb(s, decay=1.6, seed=220 + k, wet=0.5)
        a, b = pan(s, r.uniform(-0.8, 0.8))
        put_wrap(a, b, at)
    # bips doux d'instruments Halden, tres lointains
    for k, at in enumerate([8.3, 21.7, 37.1, 52.4]):
        m = int(0.35 * SR); tt = np.arange(m) / SR
        f0 = [1320, 990, 1180, 880][k]
        s = np.sin(2 * np.pi * f0 * tt) * np.sin(np.pi * np.clip(tt / 0.12, 0, 1)) ** 2 * (tt < 0.12)
        s = s + 0.0
        s = np.pad(s, (0, 0))
        s = reverb(s, decay=1.2, seed=240 + k, wet=0.45) * 0.025
        a, b = pan(s, [-0.5, 0.6, -0.2, 0.4][k])
        put_wrap(a, b, at)
    # grincement grave occasionnel de la structure
    for k, at in enumerate([15.0, 44.5]):
        m = int(1.8 * SR); tt = np.arange(m) / SR
        f0 = 130 + 40 * np.sin(2 * np.pi * 0.7 * tt)
        s = sum(np.sin(2 * np.pi * np.cumsum(f0 * h) / SR) / h for h in (1, 2, 3))
        s *= np.sin(np.pi * tt / 1.8) ** 2 * 0.03
        s = reverb(s, decay=1.5, seed=260 + k, wet=0.4)
        a, b = pan(s, [0.7, -0.7][k])
        put_wrap(a, b, at)
    # decorrelation stereo legere de la ventilation
    dl = int(0.013 * SR)
    left += 0.25 * np.roll(vent_hi, dl)
    right += 0.25 * np.roll(vent_hi, -dl)
    y = np.stack([left, right], axis=1)
    y = dc_remove(y)
    return rms_norm(y, -23, -3.0)

# ---------------------------------------------------------------- generation
FILES = [
    ("SFX/SFX_Glue_Deplacement_Ventouse_Loop.wav", glue_move_suction_loop, True),
    ("SFX/SFX_Glue_Vessie_Gonflement.wav", bladder_inflate, False),
    ("SFX/SFX_Glue_Vessie_Degonflement.wav", bladder_deflate, False),
    ("SFX/SFX_Glue_Propulsion.wav", propulsion, False),
    ("SFX/SFX_Glue_Lancer_Volee.wav", throw_flight, False),
    ("SFX/SFX_Glue_Collage.wav", stick, False),
    ("SFX/SFX_Glue_Cafe_Absorption.wav", coffee_absorb, False),
    ("SFX/SFX_Glue_Cafe_Splash.wav", coffee_splash, False),
    ("SFX/SFX_Glue_Arc_Electrique.wav", elec_arc, False),
    ("SFX/SFX_Glue_Charge_Electrique.wav", elec_charge, False),
    ("SFX/SFX_RobotNettoyeur_Bourdonnement_Loop.wav", cleaner_hum_loop, True),
    ("SFX/SFX_RobotNettoyeur_Aspiration_Loop.wav", cleaner_suction_loop, True),
    ("SFX/SFX_Glue_Sursaut_Miroir.wav", mirror_startle, False),
    ("SFX/SFX_R12_Resonance_Douce.wav", r12_resonance, False),
    ("Ambience/AMB_Nef_Terminus_Venus_Loop.wav", ambience_loop, True),
]

if __name__ == "__main__":
    for rel, fn, loop in FILES:
        x = fn()
        write_wav(os.path.join(OUT, rel), x)
        print(rel, "loop" if loop else "one-shot", round(len(x) / SR, 3), "s")
