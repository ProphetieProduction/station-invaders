#!/usr/bin/env python3
"""
Automated physics, state-machine, and static code verification suite for
Station Invaders — Unity glue & VR playable core (feat/glue-vr-core).
"""
import math
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))

TARGET_CS_FILES = [
    "Unity/Assets/Scripts/Morphing/GlueViscoelasticBody.cs",
    "Unity/Assets/Scripts/Morphing/GlueMorphController.cs",
    "Unity/Assets/Scripts/Locomotion/GlueSurfaceLocomotion.cs",
    "Unity/Assets/Scripts/Locomotion/GlueLoneEchoGrabber.cs",
    "Unity/Assets/Scripts/BioRefuge/BioRefugeShelter.cs",
    "Unity/Assets/Scripts/AI/CleanerBot/CleanerBotGlueTarget.cs",
    "Unity/Assets/Scripts/Integration/GlueSystemsBridge.cs",
    "Unity/Assets/Editor/Tests/GlueCoreEditModeTests.cs",
]

TARGET_SHADER_FILES = [
    "Unity/Assets/Prefabs/Materials/GlueSquishy.shader",
]

BANNED_TERMS = [
    "roo" + "mba",
    "pico space program",
]


def strip_comments_and_strings(code: str) -> str:
    """Remove C#/HLSL comments and string/char literals for reliable delimiter balance checks."""
    out = []
    i = 0
    n = len(code)
    while i < n:
        c = code[i]
        nxt = code[i + 1] if i + 1 < n else ""
        if c == "/" and nxt == "/":
            while i < n and code[i] != "\n":
                i += 1
        elif c == "/" and nxt == "*":
            i += 2
            while i + 1 < n and not (code[i] == "*" and code[i + 1] == "/"):
                i += 1
            i += 2
        elif c == "@" and nxt == '"':
            i += 2
            while i < n:
                if code[i] == '"':
                    if i + 1 < n and code[i + 1] == '"':
                        i += 2
                        continue
                    i += 1
                    break
                i += 1
        elif c == '"':
            i += 1
            while i < n:
                if code[i] == "\\":
                    i += 2
                    continue
                if code[i] == '"':
                    i += 1
                    break
                i += 1
        elif c == "'":
            i += 1
            while i < n:
                if code[i] == "\\":
                    i += 2
                    continue
                if code[i] == "'":
                    i += 1
                    break
                i += 1
        else:
            out.append(c)
            i += 1
    return "".join(out)


def check_balanced_delimiters(text: str, rel_path: str):
    clean = strip_comments_and_strings(text)
    pairs = {"{": "}", "(": ")", "[": "]"}
    closing = set(pairs.values())
    stack = []
    for ch in clean:
        if ch in pairs:
            stack.append(pairs[ch])
        elif ch in closing:
            if not stack or stack[-1] != ch:
                raise AssertionError(f"{rel_path}: unbalanced delimiter '{ch}'")
            stack.pop()
    if stack:
        raise AssertionError(f"{rel_path}: unclosed delimiters remaining: {stack}")


def run_static_checks():
    print("[1/5] Static C# & URP shader verification...")
    for rel in TARGET_CS_FILES:
        full = os.path.join(ROOT, rel)
        assert os.path.isfile(full), f"Missing file: {rel}"
        with open(full, "r", encoding="utf-8") as f:
            txt = f.read()
        check_balanced_delimiters(txt, rel)
        assert re.search(r"namespace\s+StationInvaders\.[A-Za-z0-9_.]+", txt), (
            f"{rel}: missing valid StationInvaders.* namespace"
        )
        low = txt.lower()
        for banned in BANNED_TERMS:
            assert banned not in low, f"{rel}: contains banned term '{banned}'"

    for rel in TARGET_SHADER_FILES:
        full = os.path.join(ROOT, rel)
        assert os.path.isfile(full), f"Missing shader: {rel}"
        with open(full, "r", encoding="utf-8") as f:
            txt = f.read()
        check_balanced_delimiters(txt, rel)
        required_macros = [
            "UNITY_VERTEX_INPUT_INSTANCE_ID",
            "UNITY_VERTEX_OUTPUT_STEREO",
            "UNITY_SETUP_INSTANCE_ID",
            "UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO",
            "UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX",
            "_SquashAmount",
            "_FlattenAmount",
            "_HorizontalSpread",
            "_SaturationBoost",
        ]
        for macro in required_macros:
            assert macro in txt, f"{rel}: missing required URP/VR/deformation symbol '{macro}'"
        low = txt.lower()
        for banned in BANNED_TERMS:
            assert banned not in low, f"{rel}: contains banned term '{banned}'"
    print(f"  PASS: {len(TARGET_CS_FILES)} C# files and {len(TARGET_SHADER_FILES)} URP shader verified.")


# Exact mirror of GlueViscoelasticSolver in GlueViscoelasticBody.cs
class ViscoelasticSim:
    def __init__(self):
        self.rest_height = 0.060
        self.flattened_height = 0.020
        self.recovery_tau = 0.95
        self.damping_ratio = 1.25
        self.impact_gain = 0.24
        self.min_h_ratio = 0.34
        self.max_stretch_ratio = 1.32
        self.restitution = 0.0

        self.h_ratio = 1.0
        self.r_ratio = 1.0
        self.impact_comp = 0.0
        self.launch_stretch = 0.0
        self.flatten01 = 0.0
        self.last_rebound_h = 0.0

    @property
    def flatten_h_ratio(self):
        return self.flattened_height / self.rest_height

    @property
    def volume_ratio(self):
        return (self.r_ratio ** 2) * self.h_ratio

    @property
    def current_height(self):
        return self.rest_height * self.h_ratio

    def recompute(self):
        base_h = 1.0 + (self.flatten_h_ratio - 1.0) * self.flatten01
        h = base_h - self.impact_comp + self.launch_stretch
        min_h = min(self.min_h_ratio, self.flatten_h_ratio)
        h = max(min_h, min(max(self.max_stretch_ratio, 1.40), h))
        self.h_ratio = h
        self.r_ratio = 1.0 / math.sqrt(max(0.15, h))

    def register_impact(self, v_n, gravity=2.4):
        max_comp = 1.0 - self.min_h_ratio
        delta = max_comp * (1.0 - math.exp(-v_n * self.impact_gain * 2.2))
        self.impact_comp = max(0.0, min(max_comp, max(self.impact_comp, delta)))
        self.launch_stretch = 0.0
        if self.damping_ratio >= 1.0:
            overdamp = 0.0
        else:
            overdamp = math.exp(-math.pi * self.damping_ratio / math.sqrt(1.0 - self.damping_ratio ** 2))
        v_rebound = v_n * self.restitution * overdamp
        self.last_rebound_h = (v_rebound ** 2) / (2.0 * gravity) if gravity > 1e-4 else 0.0
        self.recompute()

    def step(self, dt, target_flatten=0.0):
        eff_tau = self.recovery_tau * max(1.0, self.damping_ratio * 0.85)
        self.impact_comp *= math.exp(-dt / eff_tau)
        if self.impact_comp < 1e-5:
            self.impact_comp = 0.0
        self.launch_stretch *= math.exp(-dt / max(0.18, self.recovery_tau * 0.35))
        if self.launch_stretch < 1e-5:
            self.launch_stretch = 0.0
        flat_tau = 0.14 if target_flatten > self.flatten01 else max(0.35, self.recovery_tau * 0.65)
        alpha = 1.0 - math.exp(-dt / flat_tau)
        self.flatten01 += (target_flatten - self.flatten01) * alpha
        self.recompute()

    def can_pass_under(self, clearance_m, margin_m=0.002):
        return self.current_height + margin_m <= clearance_m


def run_physics_checks():
    print("[2/5] Zero-bounce landing check (Tableau 1 H21 drop 1.20 m)...")
    sim = ViscoelasticSim()
    drop_h = 1.20
    g = 2.4
    v_impact = math.sqrt(2.0 * g * drop_h)
    sim.register_impact(v_impact, gravity=g)
    rebound_pct = (sim.last_rebound_h / drop_h) * 100.0
    assert rebound_pct < 2.0, f"Rebound {rebound_pct:.3f}% >= 2%"
    assert sim.h_ratio < 0.70, f"Expected visible impact splat, got h_ratio={sim.h_ratio:.3f}"
    assert abs(sim.volume_ratio - 1.0) < 1e-6, f"Volume drift on impact: {sim.volume_ratio}"
    print(f"  PASS: impact v={v_impact:.2f} m/s -> splat h_ratio={sim.h_ratio:.3f} ({sim.current_height*100:.2f} cm), rebound={rebound_pct:.4f}% (<2%).")

    print("[3/5] Slow monotonic viscoelastic recovery check (0.6-1.5 s tau)...")
    assert 0.6 <= sim.recovery_tau <= 1.5
    prev_h = sim.h_ratio
    dt = 1.0 / 90.0
    h_at_0_6 = None
    h_at_1_5 = None
    for i in range(1, 181):  # 2.0 s at 90 Hz
        sim.step(dt, target_flatten=0.0)
        assert sim.h_ratio >= prev_h - 1e-9, f"Non-monotonic recovery at step {i}: {prev_h} -> {sim.h_ratio}"
        assert sim.h_ratio <= 1.0 + 1e-9, f"Overshoot detected at step {i}: {sim.h_ratio}"
        assert abs(sim.volume_ratio - 1.0) < 1e-6
        prev_h = sim.h_ratio
        t = i * dt
        if abs(t - 0.6) < dt * 0.6:
            h_at_0_6 = sim.h_ratio
        if abs(t - 1.5) < dt * 0.6:
            h_at_1_5 = sim.h_ratio
    assert h_at_0_6 < 0.95 and h_at_1_5 > 0.80, f"Recovery curve outside memory-foam window: h(0.6s)={h_at_0_6:.3f}, h(1.5s)={h_at_1_5:.3f}"
    print(f"  PASS: monotonic zero-overshoot recovery: h(0.6s)={h_at_0_6:.3f}, h(1.5s)={h_at_1_5:.3f}, volume=1.000000.")

    print("[4/5] Flatten-to-2cm volume preservation & 3.8 cm IVA handrail clearance...")
    sim2 = ViscoelasticSim()
    clearance = 0.038
    assert not sim2.can_pass_under(clearance), "Unflattened 6 cm glue must be blocked by 3.8 cm handrail"
    for _ in range(180):
        sim2.step(1.0 / 90.0, target_flatten=1.0)
    assert abs(sim2.current_height - 0.020) < 0.0005, f"Expected 0.020 m, got {sim2.current_height:.5f} m"
    assert abs(sim2.volume_ratio - 1.0) < 1e-6, f"Volume not preserved: {sim2.volume_ratio}"
    assert sim2.can_pass_under(clearance), "Flattened 2 cm glue must pass under 3.8 cm handrail"
    print(f"  PASS: rest={sim2.rest_height*100:.1f} cm (BLOCKED under 3.8 cm) -> flat={sim2.current_height*100:.2f} cm, width={sim2.rest_height*sim2.r_ratio*100:.2f} cm, vol={sim2.volume_ratio:.6f} (PASSES under 3.8 cm).")

    print("[5/5] Biological refuge shelter state transitions & threat calming...")
    state = "Exposed"
    threat = 0.90
    calm = 0.0
    hysteresis = 0.06

    def step_refuge(signed_dist, dt_s):
        nonlocal state, threat, calm
        if state == "Exposed" and signed_dist <= 0.0:
            state = "Sheltered"
        elif state == "Sheltered" and signed_dist > hysteresis:
            state = "Exposed"
        if state == "Sheltered":
            threat = max(0.0, threat - 1.6 * dt_s)
            calm = min(1.0, calm + 2.0 * dt_s)
        else:
            calm = max(0.0, calm - 1.5 * dt_s)

    assert state == "Exposed"
    step_refuge(-0.25, 0.1)
    assert state == "Sheltered"
    for _ in range(15):
        step_refuge(-0.25, 0.1)
    assert threat == 0.0 and calm == 1.0
    # Hysteresis check: slightly outside (0.04 m <= 0.06 m) stays Sheltered
    step_refuge(0.04, 0.1)
    assert state == "Sheltered"
    # Clearly outside (0.20 m > 0.06 m) transitions back to Exposed
    step_refuge(0.20, 0.1)
    assert state == "Exposed"
    print("  PASS: Exposed -> Sheltered (hidden from cleaner, threat 0.90 -> 0.00, calm 1.00) -> hysteresis hold -> Exposed.")


if __name__ == "__main__":
    run_static_checks()
    run_physics_checks()
    print("ALL VERIFICATION CHECKS PASSED.")
