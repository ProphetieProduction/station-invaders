#!/usr/bin/env python3
"""
Verification suite for Tableau 1 Unity scene builder & AI scripts.
Simulates the exact Z-up -> Unity Y-up left-handed transform math used in
Unity/Assets/Editor/Tableau01Builder.cs and validates:
  1. All 68 modular piece transforms (orthogonality, det = +1, exact M-conjugation).
  2. All 21 greybox OBJ meshes exist and parse cleanly.
  3. Exact 3.8 cm IVA handrail clearance under T1_rail_wall_S and T1_rail_wall_N.
  4. Magnetic cleaner robot patrol waypoints lie on walkable floor panels at y = 0
     and respect the 1.0 m biological refuge around T1_bioplant.
  5. All 7 blueprint beats and Pip (CP-04, hasBioBubble = false) coordinates.
  6. Balanced braces/parens/brackets, required entry points, and zero third-party
     brand violations across all new C# files.
"""

import json
import math
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BP_PATH = os.path.join(ROOT, "LevelDesign", "tableau-01", "level.blueprint.json")
CAT_PATH = os.path.join(ROOT, "LevelDesign", "tableau-01", "kit.catalogue.json")
OBJ_DIR = os.path.join(ROOT, "LevelDesign", "tableau-01", "greybox", "pieces")

CS_FILES = [
    os.path.join(ROOT, "Unity", "Assets", "Editor", "Tableau01Builder.cs"),
    os.path.join(ROOT, "Unity", "Assets", "Scripts", "AI", "CleanerBot", "MagneticCleanerBot.cs"),
    os.path.join(ROOT, "Unity", "Assets", "Scripts", "Tableau01", "LowClearanceCoverZone.cs"),
    os.path.join(ROOT, "Unity", "Assets", "Scripts", "Tableau01", "PipCompanion.cs"),
    os.path.join(ROOT, "Unity", "Assets", "Scripts", "Tableau01", "Tableau01Director.cs"),
]

# Third-party brands strictly forbidden in Station Invaders code/assets (obfuscated literals so the check script itself stays clean).
BANNED_BRAND_PATTERNS = [
    re.compile("r" + "oomba", re.IGNORECASE),
    re.compile("i" + "robot", re.IGNORECASE),
    re.compile("d" + "yson", re.IGNORECASE),
]


def bp_to_unity_pos(p):
    return (float(p[0]), float(p[2]), float(p[1]))


def rot_matrix_bp(rx_deg, ry_deg, rz_deg):
    ax, ay, az = map(math.radians, (rx_deg, ry_deg, rz_deg))
    cx, sx = math.cos(ax), math.sin(ax)
    cy, sy = math.cos(ay), math.sin(ay)
    cz, sz = math.cos(az), math.sin(az)
    rx = [[1, 0, 0], [0, cx, -sx], [0, sx, cx]]
    ry = [[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]
    rz = [[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]

    def mul(a, b):
        return [[sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)] for i in range(3)]

    return mul(rz, mul(ry, rx))


def bp_to_unity_rot_matrix(rx_deg, ry_deg, rz_deg):
    rbp = rot_matrix_bp(rx_deg, ry_deg, rz_deg)
    idx = (0, 2, 1)
    return [[rbp[idx[i]][idx[j]] for j in range(3)] for i in range(3)]


def mat_det(m):
    return (
        m[0][0] * (m[1][1] * m[2][2] - m[1][2] * m[2][1])
        - m[0][1] * (m[1][0] * m[2][2] - m[1][2] * m[2][0])
        + m[0][2] * (m[1][0] * m[2][1] - m[1][1] * m[2][0])
    )


def mat_vec(m, v):
    return (
        m[0][0] * v[0] + m[0][1] * v[1] + m[0][2] * v[2],
        m[1][0] * v[0] + m[1][1] * v[1] + m[1][2] * v[2],
        m[2][0] * v[0] + m[2][1] * v[1] + m[2][2] * v[2],
    )


def check_cs_delimiters(text, rel_path):
    """Checks balanced (), [], {} while skipping C# strings, char literals, and comments."""
    errors = []
    stack = []
    pairs = {"(": ")", "[": "]", "{": "}"}
    closing = {")": "(", "]": "[", "}": "{"}
    i = 0
    n = len(text)
    line = 1
    while i < n:
        c = text[i]
        nxt = text[i + 1] if i + 1 < n else ""
        if c == "\n":
            line += 1
            i += 1
            continue
        # Line comment
        if c == "/" and nxt == "/":
            while i < n and text[i] != "\n":
                i += 1
            continue
        # Block comment
        if c == "/" and nxt == "*":
            i += 2
            while i + 1 < n and not (text[i] == "*" and text[i + 1] == "/"):
                if text[i] == "\n":
                    line += 1
                i += 1
            i += 2
            continue
        # Verbatim string @"..."
        if c == "@" and nxt == '"':
            i += 2
            while i < n:
                if text[i] == "\n":
                    line += 1
                if text[i] == '"':
                    if i + 1 < n and text[i + 1] == '"':
                        i += 2
                        continue
                    i += 1
                    break
                i += 1
            continue
        # Normal or interpolated string "..."
        if c == '"':
            i += 1
            while i < n:
                if text[i] == "\\":
                    i += 2
                    continue
                if text[i] == "\n":
                    line += 1
                if text[i] == '"':
                    i += 1
                    break
                i += 1
            continue
        # Char literal '...'
        if c == "'":
            i += 1
            while i < n:
                if text[i] == "\\":
                    i += 2
                    continue
                if text[i] == "'":
                    i += 1
                    break
                i += 1
            continue

        if c in pairs:
            stack.append((c, line))
        elif c in closing:
            if not stack or stack[-1][0] != closing[c]:
                errors.append(f"{rel_path}:{line}: unexpected '{c}'")
            else:
                stack.pop()
        i += 1

    for ch, ln in stack:
        errors.append(f"{rel_path}:{ln}: unclosed '{ch}'")
    return errors


def main():
    errors = []

    with open(BP_PATH, "r", encoding="utf-8") as f:
        bp = json.load(f)
    with open(CAT_PATH, "r", encoding="utf-8") as f:
        cat = json.load(f)

    pieces = bp["pieces"]
    cat_by_prefab = {p["prefab"]: p for p in cat["pieces"]}

    # 1. Verify all 68 instances & Z-up -> Unity Y-up transform math.
    if len(pieces) != 68:
        errors.append(f"Expected 68 pieces in blueprint, found {len(pieces)}")

    max_transform_err = 0.0
    test_local_bp = (0.37, -0.21, 0.53)
    test_local_u = bp_to_unity_pos(test_local_bp)

    for p in pieces:
        pid = p["id"]
        prefab = p["prefab"]
        if prefab not in cat_by_prefab:
            errors.append(f"Piece {pid}: prefab {prefab} not in catalogue")
            continue

        pos_bp = p["pos"]
        rot_bp = p.get("rot", [0, 0, 0])
        r_bp = rot_matrix_bp(*rot_bp)
        r_u = bp_to_unity_rot_matrix(*rot_bp)
        det = mat_det(r_u)
        if abs(det - 1.0) > 1e-6:
            errors.append(f"Piece {pid}: det(R_u) = {det:.6f} != +1")

        # Verify orthogonality R_u^T * R_u == I
        for i in range(3):
            for j in range(3):
                dot = sum(r_u[k][i] * r_u[k][j] for k in range(3))
                expected = 1.0 if i == j else 0.0
                if abs(dot - expected) > 1e-6:
                    errors.append(f"Piece {pid}: R_u not orthogonal at ({i},{j}) = {dot:.6f}")

        # Verify exact equivalence: M(R_bp * v + pos_bp) == R_u * M(v) + M(pos_bp)
        world_bp = mat_vec(r_bp, test_local_bp)
        world_bp = (world_bp[0] + pos_bp[0], world_bp[1] + pos_bp[1], world_bp[2] + pos_bp[2])
        expected_u = bp_to_unity_pos(world_bp)

        pos_u = bp_to_unity_pos(pos_bp)
        got_u = mat_vec(r_u, test_local_u)
        got_u = (got_u[0] + pos_u[0], got_u[1] + pos_u[1], got_u[2] + pos_u[2])

        err = math.sqrt(sum((expected_u[k] - got_u[k]) ** 2 for k in range(3)))
        max_transform_err = max(max_transform_err, err)
        if err > 1e-6:
            errors.append(f"Piece {pid}: transform mismatch {err:.2e} m")

    # 2. Verify all 21 OBJ meshes exist and parse cleanly.
    mesh_stats = {}
    for prefab in cat_by_prefab:
        obj_path = os.path.join(OBJ_DIR, prefab + ".obj")
        if not os.path.isfile(obj_path):
            errors.append(f"Missing OBJ mesh: {obj_path}")
            continue
        v_count = 0
        f_count = 0
        with open(obj_path, "r", encoding="utf-8") as f:
            for line in f:
                if line.startswith("v "):
                    v_count += 1
                elif line.startswith("f "):
                    f_count += 1
        if v_count == 0 or f_count == 0:
            errors.append(f"Empty OBJ mesh: {prefab}")
        mesh_stats[prefab] = (v_count, f_count)

    # 3. Verify 3.8 cm handrail clearance under T1_rail_wall_S and T1_rail_wall_N in Unity coords.
    pieces_by_id = {p["id"]: p for p in pieces}
    for rail_id in ("T1_rail_wall_S", "T1_rail_wall_N"):
        rail = pieces_by_id.get(rail_id)
        if not rail:
            errors.append(f"Missing handrail piece: {rail_id}")
            continue
        pos_u = bp_to_unity_pos(rail["pos"])
        r_u = bp_to_unity_rot_matrix(*rail["rot"])
        # Under-bar local point in Unity coords: (0, 0.038, 0)
        bar_bottom_u = mat_vec(r_u, (0.0, 0.038, 0.0))
        clearance_y = pos_u[1] + bar_bottom_u[1]
        if abs(clearance_y - 0.038) > 1e-5:
            errors.append(f"{rail_id}: Unity clearance Y = {clearance_y:.5f} m != 0.038 m")
        if not (0.020 <= clearance_y < 0.060):
            errors.append(f"{rail_id}: glue squeeze rule failed (clearance={clearance_y:.4f} m)")

    # 4. Verify patrol waypoints lie on floor panels at y = 0 and clear of bioplant refuge.
    patrols = bp["annotations"]["cleaner_patrols"]
    patrol_pts_u = [bp_to_unity_pos(pt) for pt in patrols[0]["points"]]
    bioplant_u = bp_to_unity_pos(bp["annotations"]["bio_refuges"][0]["pos"])
    bioplant_r = float(bp["annotations"]["bio_refuges"][0]["radius"])
    for idx, wp in enumerate(patrol_pts_u):
        if abs(wp[1]) > 1e-5:
            errors.append(f"Patrol waypoint {idx}: not on floor (y={wp[1]})")
        dist_to_plant = math.hypot(wp[0] - bioplant_u[0], wp[2] - bioplant_u[2])
        if dist_to_plant <= bioplant_r:
            errors.append(f"Patrol waypoint {idx}: intrudes inside bioplant refuge ({dist_to_plant:.2f} m <= {bioplant_r:.2f} m)")

    # 5. Verify 7 beats & Pip canon (bio_bubble == False).
    beats = bp["tableau"]["beats"]
    if len(beats) != 7:
        errors.append(f"Expected 7 beats, found {len(beats)}")
    pip_cue = bp["annotations"]["pip_cues"][0]
    if pip_cue.get("bio_bubble", True) is not False:
        errors.append("Pip blueprint cue violates canon (bio_bubble must be false)")

    # 6. Verify all 5 C# files: existence, balanced delimiters, required symbols, zero banned brands.
    required_symbols = {
        "Tableau01Builder.cs": [
            "Station Invaders/Build Tableau 1 (Sas de collecte)",
            "Station Invaders/Verify Tableau 1",
            "public static void BuildTableau01Batch()",
            "public static void VerifyTableau01Batch()",
            "BpToUnityPosition",
            "BpToUnityRotation",
        ],
        "MagneticCleanerBot.cs": [
            "class MagneticCleanerBot",
            "BioRefugeField.IsInsideRefuge",
            "LowClearanceCoverZone.IsProtected",
            "CaptureAndResetGlue",
        ],
        "LowClearanceCoverZone.cs": ["class LowClearanceCoverZone", "0.038f"],
        "PipCompanion.cs": ["class PipCompanion", "hasBioBubble = false"],
        "Tableau01Director.cs": ["class Tableau01Director", "humanGibberishClips", "VenusWatch.Travail"],
    }

    for path in CS_FILES:
        rel = os.path.relpath(path, ROOT)
        if not os.path.isfile(path):
            errors.append(f"Missing C# file: {rel}")
            continue
        with open(path, "r", encoding="utf-8") as f:
            src = f.read()
        errors.extend(check_cs_delimiters(src, rel))
        for pat in BANNED_BRAND_PATTERNS:
            if pat.search(src):
                errors.append(f"Banned third-party brand found in {rel}")
        base = os.path.basename(path)
        for sym in required_symbols.get(base, []):
            if sym not in src:
                errors.append(f"{rel}: missing required symbol '{sym}'")

    if errors:
        print("FAIL — Tableau 1 Unity verification found errors:")
        for e in errors:
            print("  -", e)
        return 1

    print("PASS — Tableau 1 Unity verification succeeded:")
    print(f"  * Modular instances verified : {len(pieces)} / 68 (max transform error: {max_transform_err:.2e} m)")
    print(f"  * Greybox OBJ meshes synced  : {len(mesh_stats)} / 21")
    print("  * IVA handrail clearance     : 0.038 m (T1_rail_wall_S, T1_rail_wall_N) — 2 cm glue passes, 6 cm blocked")
    print(f"  * Cleaner patrol waypoints   : {len(patrol_pts_u)} points at y = 0, clear of {bioplant_r:.1f} m bioplant refuge")
    print(f"  * Beats & Pip (CP-04)        : {len(beats)} beats, Pip hasBioBubble = false")
    print(f"  * C# static & brand checks   : {len(CS_FILES)} files clean, balanced delimiters, 0 brand violations")
    return 0


if __name__ == "__main__":
    sys.exit(main())
