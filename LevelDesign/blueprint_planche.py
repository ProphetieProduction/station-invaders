#!/usr/bin/env python3
"""blueprint_planche — dessine la planche cotée d'un tableau à partir de son blueprint.

Usage : python3 LevelDesign/blueprint_planche.py LevelDesign/tableau-01/level.blueprint.json LevelDesign/tableau-01/planche-tableau-01

Produit <sortie>.svg et <sortie>.png : plan de dessus coté, coupe verticale A-A, coupe à l'échelle de la glue
sous une poignée IVA, manifeste des pièces, beats du tableau. Refuse de dessiner si blueprint_check échoue.
Les emprises viennent de kit.catalogue.json (même dossier que le blueprint). Repère : mètres, vue de dessus
X vers la droite, +Y (baie Vénus) vers le haut.
"""
import json
import math
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import blueprint_check as bc  # noqa: E402

COL = {
    "structural": "#DED6C4", "structural_edge": "#6E675C", "grate": "#CFC6B2",
    "architectural": "#E9B872", "architectural_edge": "#8A5A22",
    "dressing": "#F1D38A", "dressing_edge": "#8A6A1E",
    "glue": "#5FC9B8", "refuge": "#8CCB7A", "cleaner": "#D74724", "pip": "#E0A526",
    "launch": "#3E7CB1", "ink": "#2B2722", "grid": "#E6E0D4", "bg": "#FBF8F1",
}


def esc(s):
    return str(s).replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


class Svg:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.parts = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}" font-family="DejaVu Sans, Arial, sans-serif">',
                      f'<rect width="{w}" height="{h}" fill="{COL["bg"]}"/>']

    def add(self, s):
        self.parts.append(s)

    def rect(self, x, y, w, h, fill, stroke="none", sw=1, dash=None, opacity=1):
        d = f' stroke-dasharray="{dash}"' if dash else ""
        self.add(f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" opacity="{opacity}"{d}/>')

    def line(self, x1, y1, x2, y2, stroke, sw=1, dash=None):
        d = f' stroke-dasharray="{dash}"' if dash else ""
        self.add(f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="{stroke}" stroke-width="{sw}"{d}/>')

    def circle(self, x, y, r, fill, stroke="none", sw=1, opacity=1, dash=None):
        d = f' stroke-dasharray="{dash}"' if dash else ""
        self.add(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r:.1f}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" opacity="{opacity}"{d}/>')

    def poly(self, pts, stroke, sw=2, dash=None, fill="none"):
        d = f' stroke-dasharray="{dash}"' if dash else ""
        p = " ".join(f"{x:.1f},{y:.1f}" for x, y in pts)
        self.add(f'<polyline points="{p}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" stroke-linejoin="round" stroke-linecap="round"{d}/>')

    def text(self, x, y, s, size=13, fill=None, anchor="start", weight="normal", rotate=None):
        t = f' transform="rotate({rotate} {x:.1f} {y:.1f})"' if rotate is not None else ""
        self.add(f'<text x="{x:.1f}" y="{y:.1f}" font-size="{size}" fill="{fill or COL["ink"]}" text-anchor="{anchor}" font-weight="{weight}"{t}>{esc(s)}</text>')

    def save(self, path):
        with open(path, "w", encoding="utf-8") as f:
            f.write("\n".join(self.parts + ["</svg>"]) + "\n")


def dim_h(svg, x1, x2, y, label, size=12):
    svg.line(x1, y, x2, y, COL["ink"], 1)
    for x in (x1, x2):
        svg.line(x, y - 5, x, y + 5, COL["ink"], 1)
    svg.text((x1 + x2) / 2, y - 6, label, size, anchor="middle")


def dim_v(svg, x, y1, y2, label, size=12):
    svg.line(x, y1, x, y2, COL["ink"], 1)
    for y in (y1, y2):
        svg.line(x - 5, y, x + 5, y, COL["ink"], 1)
    svg.text(x - 6, (y1 + y2) / 2, label, size, anchor="middle", rotate=-90)



def render_generic(bp, cat, boxes, by_id, an, tb, out):
    counts = {}
    for p in bp["pieces"]:
        counts[p["prefab"]] = counts.get(p["prefab"], 0) + 1
    # Dynamic canvas height so lower band (beats + manifest) never overflows
    est_manifest_h = 110 + 20 * len(counts)
    est_beats_h = 90 + 68 * len(tb.get("beats", []))
    H = max(1950, 1310 + max(est_manifest_h, est_beats_h) + 60)
    W = 2000
    svg = Svg(W, H)

    tid = tb.get("id", "tableau")
    tnum = tid.replace("tableau-", "Tableau ").replace("Tableau 0", "Tableau ")
    svg.text(40, 52, f"Station Invaders — {tnum} · {tb.get('titre', '')}", 30, weight="bold")
    svg.text(40, 80, "Planche cotée du blueprint modulaire · mètres · glue 6 cm (aplatie jusqu'à 2 cm) · proposition à valider avant modélisation", 15)
    svg.text(40, 104, "Action : " + tb.get("action", ""), 14, weight="bold")

    # ---------- 1 · Plan de dessus (dynamique) ----------
    all_mn_x = min(mn[0] for mn, _ in boxes.values())
    all_mx_x = max(mx[0] for _, mx in boxes.values())
    all_mn_y = min(mn[1] for mn, _ in boxes.values())
    all_mx_y = max(mx[1] for _, mx in boxes.values())
    pad_x, pad_y = 0.5, 0.5
    span_x = (all_mx_x - all_mn_x) + 2 * pad_x
    span_y = (all_mx_y - all_mn_y) + 2 * pad_y
    S = min(980.0 / span_x, 820.0 / span_y)
    plan_w = span_x * S
    plan_h = span_y * S
    ox = 130.0 + (1020.0 - plan_w) / 2.0
    oy = 210.0 + (820.0 - plan_h) / 2.0

    def PX(x):
        return ox + (x - (all_mn_x - pad_x)) * S
    def PY(y):
        return oy + ((all_mx_y + pad_y) - y) * S

    svg.text(40, 150, "1 · Plan de dessus", 20, weight="bold")
    gx0 = int(math.floor(all_mn_x))
    gx1 = int(math.ceil(all_mx_x))
    gy0 = int(math.floor(all_mn_y))
    gy1 = int(math.ceil(all_mx_y))
    for gx in range(gx0, gx1 + 1):
        svg.line(PX(gx), PY(all_mx_y + 0.3), PX(gx), PY(all_mn_y - 0.3), COL["grid"], 1)
        svg.text(PX(gx), PY(all_mn_y - 0.3) + 18, f"{gx}", 11, anchor="middle", fill="#7A7268")
    for gy in range(gy0, gy1 + 1):
        svg.line(PX(all_mn_x - 0.3), PY(gy), PX(all_mx_x + 0.3), PY(gy), COL["grid"], 1)
        svg.text(PX(all_mn_x - 0.3) - 8, PY(gy) + 4, f"{gy}", 11, anchor="end", fill="#7A7268")
    svg.text(PX(all_mx_x + 0.3) + 8, PY(all_mn_y - 0.3) + 18, "x", 11, fill="#7A7268")
    svg.text(PX(all_mn_x - 0.3) - 8, PY(all_mx_y + 0.3) - 8, "y", 11, anchor="end", fill="#7A7268")

    order = {"structural": 0, "architectural": 1, "dressing": 2}
    for p in sorted(bp["pieces"], key=lambda p: order[p["layer"]]):
        mn, mx = boxes[p["id"]]
        lay = p["layer"]
        pref = p["prefab"]
        if "Floor_Panel" in pref or "Grate_Panel" in pref:
            fill = COL["grate"] if "Grate" in pref else COL[lay]
            svg.rect(PX(mn[0]), PY(mx[1]), (mx[0] - mn[0]) * S, (mx[1] - mn[1]) * S, fill, COL["structural_edge"], 0.6, opacity=0.55)
            if "Grate" in pref:
                for k in range(1, 5):
                    xx = mn[0] + k * 0.2
                    svg.line(PX(xx), PY(mn[1]), PX(xx), PY(mx[1]), COL["structural_edge"], 0.4)
            continue
        if "Bulkhead" in pref:
            svg.rect(PX(mn[0]), PY(mx[1]), max((mx[0] - mn[0]) * S, 3), max((mx[1] - mn[1]) * S, 3), COL[lay], COL["structural_edge"], 1)
            continue
        if mn[2] >= 1.25 and "Indicator_Lamp" not in pref:
            svg.rect(PX(mn[0]), PY(mx[1]), max((mx[0] - mn[0]) * S, 2), max((mx[1] - mn[1]) * S, 2), "none", COL[lay + "_edge"], 1, dash="3 2")
            continue
        svg.rect(PX(mn[0]), PY(mx[1]), max((mx[0] - mn[0]) * S, 4), max((mx[1] - mn[1]) * S, 4), COL[lay], COL[lay + "_edge"], 1.1, opacity=0.92)

    cx_min, cy_min = PX(all_mn_x - 0.35), PY(all_mx_y + 0.35)
    cw, ch = PX(all_mx_x + 0.35) - cx_min, PY(all_mn_y - 0.35) - cy_min
    svg.add(f'<defs><clipPath id="planClip"><rect x="{cx_min:.1f}" y="{cy_min:.1f}" width="{cw:.1f}" height="{ch:.1f}"/></clipPath></defs>')
    svg.add('<g clip-path="url(#planClip)">')
    for r in an.get("bio_refuges", []):
        svg.circle(PX(r["pos"][0]), PY(r["pos"][1]), r["radius"] * S, COL["refuge"], "#3E7A32", 1.8, opacity=0.18)
    svg.add('</g>')
    for r in an.get("bio_refuges", []):
        ry_off = -34 if r["radius"] >= 2.0 else -10
        svg.text(PX(r["pos"][0]), PY(r["pos"][1]) + ry_off, f"refuge ~{r['radius']:g} m", 11, anchor="middle", fill="#2F6A25", weight="bold")
    for pt in an.get("cleaner_patrols", []):
        pts = [(PX(q[0]), PY(q[1])) for q in pt["points"]]
        svg.poly(pts, COL["cleaner"], 4, dash="10 6")
        svg.circle(pts[0][0], pts[0][1], 0.22 * S, "none", COL["cleaner"], 1.5)
        svg.text(pts[0][0] + 18, pts[0][1] - 4, "robot nettoyeur", 11, fill=COL["cleaner"], weight="bold")
        svg.text(pts[0][0] + 18, pts[0][1] + 10, "magnétique", 11, fill=COL["cleaner"])

    palette = [(COL["glue"], None), ("#2E8C7E", "8 5"), ("#9ADDD2", "3 4"), ("#7FB7AE", "2 4")]
    for idx, q in enumerate(an.get("glue_paths", [])):
        col, dash = palette[idx % len(palette)]
        svg.poly([(PX(p[0]), PY(p[1])) for p in q["points"]], col, 3, dash=dash)
    for q in an.get("launch_lines", []):
        svg.line(PX(q["from"][0]), PY(q["from"][1]), PX(q["to"][0]), PY(q["to"][1]), COL["launch"], 2.2, dash="6 4")
    for q in an.get("passages", []):
        c = q["center"]
        svg.circle(PX(c[0]), PY(c[1]), 4.5, "#FFFFFF", COL["ink"], 1.2)
    for c in an.get("pip_cues", []):
        svg.circle(PX(c["pos"][0]), PY(c["pos"][1]), 9, COL["pip"], COL["ink"], 1)
        svg.text(PX(c["pos"][0]), PY(c["pos"][1]) + 22, "Pip CP-04", 11, anchor="middle", weight="bold")

    # Key piece labels in plan view (clean, non-overlapping)
    if tid == "tableau-03":
        label_map = {
            "T3_bioplant_entry": ("plante départ", 0, -30),
            "T3_rack_bromo_W": ("rack Bromo W", 0, 28),
            "T3_elec_panel_W": ("nœud élec.", 0, 24),
            "T3_halden_bench": ("banc Halden (RF3)", 0, 28),
            "T3_rack_bromo_E": ("relais / rack E", 0, 28),
            "T3_vertical_greenhouse": ("serre verticale", 0, 28),
            "T3_rack_bromo_N": ("rack Bromo N", 0, -30),
            "T3_conduit_bridge_0": ("pont de gaines (1,75 m)", 55, -16),
        }
    else:
        label_map = {
            "T2_galley_counter": ("comptoir café (H22)", 0, 26),
            "T2_crew_table": ("table de carré", 0, 4),
            "T2_mini_greenhouse": ("mini-serre (H23)", 0, 24),
            "T2_bioplant_entry": ("plante départ", 0, -24),
            "T2_puddle_decoy": ("flaque-leurre", 0, 20),
            "T2_rack_bromo_E": ("rack Bromo", 0, -56),
            "T2_rack_bromo_N": ("rack Bromo", 0, -34),
        }
    for pid, (lab, dx, dy) in label_map.items():
        if pid in boxes:
            mn, mx = boxes[pid]
            svg.text(PX((mn[0] + mx[0]) / 2) + dx, PY((mn[1] + mx[1]) / 2) + dy, lab, 11, anchor="middle", weight="bold")

    # Beats numbered circles
    if tid == "tableau-03":
        b_offsets = {1: (-26, 0), 2: (-24, 0), 3: (-24, -20), 4: (0, -26), 5: (24, -20), 6: (52, 0), 7: (22, -18)}
    else:
        b_offsets = {1: (-26, 0), 2: (-24, 0), 3: (-24, -18), 4: (-18, -18), 5: (0, -22), 6: (38, 12), 7: (0, -22)}
    for b in tb.get("beats", []):
        x, y = PX(b["pos"][0]), PY(b["pos"][1])
        dx, dy = b_offsets.get(b["n"], (0, -18))
        svg.circle(x + dx, y + dy, 12, "#FFFFFF", COL["ink"], 1.5)
        svg.text(x + dx, y + dy + 5, str(b["n"]), 13, anchor="middle", weight="bold")

    # Dimensions
    dim_h(svg, PX(all_mn_x), PX(all_mx_x), PY(all_mx_y + 0.3) - 18, f"zone {all_mx_x - all_mn_x:.2f} m")
    dim_v(svg, PX(all_mn_x - 0.3) - 42, PY(all_mx_y), PY(all_mn_y), f"profondeur {all_mx_y - all_mn_y:.2f} m")

    # Legend under Plan
    lx, ly = 40, 1110
    if tid == "tableau-03":
        items = [
            (COL["structural"], "structure (sol, caillebotis central, cloison)"),
            (COL["architectural"], "architecture (racks Bromo, banc Halden RF3, pont, serre)"),
            (COL["dressing"], "habillage (nœud élec., relais, batteries, balises Quart 3)"),
            (COL["glue"], "voie principale (charge Bromo + relais Halden + IVA)"),
            ("#2E8C7E", "voie haute (lancers Lone Echo par pont de gaines)"),
            ("#9ADDD2", "voie basse furtive (contournement Nord)"),
            (COL["cleaner"], "patrouille du robot nettoyeur (Quart 3 actif)"),
            (COL["refuge"], "refuges biologiques (1 m départ / 2,5 m serre verticale)"),
            (COL["launch"], "lignes de lancer / flottaison"),
        ]
    else:
        items = [
            (COL["structural"], "structure (sol, caillebotis, cloison)"),
            (COL["architectural"], "architecture (comptoir, table, mini-serre, poignées, racks)"),
            (COL["dressing"], "habillage (café, gobelets RF2, flaques, banquettes)"),
            (COL["glue"], "voie principale (café + flaque-leurre + poignées IVA)"),
            ("#2E8C7E", "voie rapide (lancers par-dessus la table)"),
            ("#9ADDD2", "voie de contournement Nord"),
            (COL["cleaner"], "patrouille du robot nettoyeur"),
            (COL["refuge"], "refuges biologiques (1 m départ / 2,5 m mini-serre)"),
            (COL["launch"], "lignes de lancer"),
        ]
    for i, (c, lab) in enumerate(items):
        x = lx + (i % 3) * 400
        y = ly + (i // 3) * 26
        svg.rect(x, y - 11, 18, 14, c, COL["ink"], 0.6)
        svg.text(x + 24, y, lab, 12)
    svg.text(lx, ly + 84, "Cercles numérotés : beats du tableau (panneau 4). Petits cercles blancs : passages annotés. Contours pointillés : pièces en hauteur.", 12)
    svg.text(lx, ly + 106, "Repère de la nef : origine au centre du sol, +X vers le labo Halden, +Y vers la baie Vénus, +Z vers le haut.", 12)

    # ---------- 2 · Coupe verticale A-A (vue face à la cloison -Y, projection X-Z) ----------
    RX = 1240
    CS = min(660.0 / (all_mx_x - all_mn_x + 0.6), 410.0 / 4.2)
    cx0 = RX + 55
    cy0 = 610

    def CX(x):
        return cx0 + (x - (all_mn_x - 0.3)) * CS
    def CZ(z):
        return cy0 - z * CS

    svg.text(RX, 150, "2 · Coupe verticale A-A (vue vers cloison −Y)", 20, weight="bold")
    # Floor slab
    svg.rect(CX(all_mn_x), CZ(0), (all_mx_x - all_mn_x) * CS, 0.08 * CS, COL["structural"], COL["structural_edge"], 1)
    # Background bulkhead outline
    svg.rect(CX(all_mn_x), CZ(4.0), (all_mx_x - all_mn_x) * CS, 4.0 * CS, COL["structural"], COL["structural_edge"], 0.8, opacity=0.25)

    for p in sorted(bp["pieces"], key=lambda p: order[p["layer"]]):
        pref = p["prefab"]
        if "Floor_Panel" in pref or "Grate_Panel" in pref or "Bulkhead" in pref:
            continue
        mn, mx = boxes[p["id"]]
        lay = p["layer"]
        op = 0.45 if "Wall_Panel" in pref or "Cable_Tray" in pref else 0.88
        svg.rect(CX(mn[0]), CZ(mx[2]), max((mx[0] - mn[0]) * CS, 2), max((mx[2] - mn[2]) * CS, 2), COL[lay], COL[lay + "_edge"], 0.9, opacity=op)

    # Cleaner bot silhouette in section
    for pt in an.get("cleaner_patrols", []):
        px = pt["points"][0][0]
        svg.rect(CX(px) - 0.225 * CS, CZ(0.15), 0.45 * CS, 0.15 * CS, "none", COL["cleaner"], 1.6, dash="4 3")
        svg.text(CX(px), CZ(0.15) - 10, "robot", 11, anchor="middle", fill=COL["cleaner"], weight="bold")

    # Launch lines in section
    for q in an.get("launch_lines", []):
        svg.line(CX(q["from"][0]), CZ(q["from"][2]), CX(q["to"][0]), CZ(q["to"][2]), COL["launch"], 2, dash="6 4")

    # Main path in section
    if an.get("glue_paths"):
        pts = [(CX(p[0]), CZ(p[2] + 0.03)) for p in an["glue_paths"][0]["points"]]
        svg.poly(pts, "#2E8C7E", 2.2, dash="8 5")

    svg.line(CX(all_mn_x - 0.3), CZ(0), CX(all_mx_x + 0.3), CZ(0), COL["ink"], 1)
    for gx in range(gx0, gx1 + 1):
        svg.text(CX(gx), CZ(0) + 26, f"{gx}", 11, anchor="middle", fill="#7A7268")
    if tid == "tableau-03":
        dim_v(svg, CX(all_mn_x) - 14, CZ(0.9), CZ(0), "0,90 m", 11)
        dim_v(svg, CX(all_mx_x) + 22, CZ(2.0), CZ(0), "2,00 m (serre)", 11)
        svg.text(CX(-1.25), CZ(1.55) - 10, "nœud élec.", 11, anchor="middle", weight="bold")
        svg.text(CX(0.0), CZ(1.66) - 10, "RF3 (1,66 m)", 11, anchor="middle")
        svg.text(CX(1.0), CZ(1.93) - 10, "pont 1,75 m", 11, anchor="middle")
        svg.text(CX(2.75), CZ(2.0) - 10, "serre verticale", 11, anchor="middle", weight="bold", fill="#2F6A25")
        svg.text(RX, 668, "Nœud électrique à 1,15 m (19 hauteurs de glue), banc Halden 0,90 m, pont 1,75 m, serre 2,00 m.", 12)
        svg.text(RX, 686, "Montée par poignée IVA verticale (25 cm) ou lancers Lone Echo (2,4–2,8 m/s) + flottaison.", 12)
    else:
        dim_v(svg, CX(all_mn_x) - 14, CZ(0.9), CZ(0), "0,90 m", 11)
        dim_v(svg, CX(all_mx_x) + 22, CZ(1.4), CZ(0), "1,40 m (H23)", 11)
        svg.text(CX(-8.8), CZ(1.22) - 8, "H22 café", 11, anchor="middle", weight="bold")
        svg.text(CX(-6.75), CZ(0.75) - 8, "table 0,75 m", 11, anchor="middle")
        svg.text(CX(-5.0), CZ(1.4) - 8, "mini-serre H23", 11, anchor="middle", weight="bold", fill="#2F6A25")
        svg.text(RX, 668, "Station à café H22 à 1,10 m (18 hauteurs de glue), table à 0,75 m, mini-serre H23 à 1,40 m.", 12)
        svg.text(RX, 686, "Montées par poignées IVA verticales (25 cm) ou lancers Lone Echo (2,2–2,6 m/s) sous boost café.", 12)

    # ---------- 3 · Coupe à l'échelle de la glue (x20) — sous la poignée IVA ----------
    svg.text(RX, 760, "3 · Coupe à l'échelle de la glue (×20) — sous la poignée IVA", 20, weight="bold")
    gx_o, gy_o = RX + 110, 1030
    GS = 3200
    def GX(x):
        return gx_o + x * GS
    def GZ(z):
        return gy_o - z * GS
    svg.rect(GX(-0.015), GZ(0), 0.19 * GS, 0.01 * GS, COL["structural"], COL["structural_edge"], 1)
    for fx in (0.0, 0.10):
        svg.rect(GX(fx), GZ(0.038), 0.02 * GS, 0.038 * GS, COL["architectural"], COL["architectural_edge"], 1)
    svg.rect(GX(0.0), GZ(0.053), 0.12 * GS, 0.015 * GS, COL["architectural"], COL["architectural_edge"], 1)
    svg.add(f'<ellipse cx="{GX(0.06):.1f}" cy="{GZ(0.015):.1f}" rx="{0.034 * GS:.1f}" ry="{0.014 * GS:.1f}" fill="{COL["glue"]}" stroke="{COL["ink"]}" stroke-width="1" opacity="0.85"/>')
    svg.circle(GX(0.052), GZ(0.017), 4, "#1E3B38")
    svg.circle(GX(0.068), GZ(0.017), 4, "#1E3B38")
    svg.circle(GX(0.155), GZ(0.03), 0.03 * GS, COL["glue"], COL["ink"], 1, opacity=0.55)
    svg.circle(GX(0.147), GZ(0.034), 4, "#1E3B38")
    svg.circle(GX(0.163), GZ(0.034), 4, "#1E3B38")
    svg.text(GX(0.155), GZ(0.06) - 10, "glue 6 cm au repos", 12, anchor="middle")
    dim_v(svg, GX(-0.008), GZ(0.038), GZ(0), "3,8 cm", 12)
    svg.text(GX(0.06), GZ(0.053) - 10, "poignée IVA (coupe en travers)", 11, anchor="middle")
    svg.text(RX, 1100, "Dégagement réel mesuré sous les 2 poignées IVA au sol : 3,8 cm (glue aplatie 2 cm).", 12)
    if tid == "tableau-03":
        svg.text(RX, 1120, "Abris sûrs devant le panneau électrique (Ouest) et sur le caillebotis devant le relais (Est).", 12)
    else:
        svg.text(RX, 1120, "Abris sûrs devant le comptoir café (Ouest) et devant la mini-serre (Est).", 12)

    # ---------- Bande basse : 4 · Beats et 5 · Manifeste ----------
    BAND = 1270
    svg.line(40, BAND - 30, W - 40, BAND - 30, COL["grid"], 1.5)

    BX = 40
    svg.text(BX, BAND, "4 · Beats du tableau", 20, weight="bold")
    y = BAND + 36
    for b in tb.get("beats", []):
        svg.circle(BX + 10, y - 5, 11, "#FFFFFF", COL["ink"], 1.2)
        svg.text(BX + 10, y, str(b["n"]), 12, anchor="middle", weight="bold")
        svg.text(BX + 30, y, b["nom"], 13, weight="bold")
        words = b["texte"].split()
        line, lines = "", []
        for w in words:
            if len(line) + len(w) + 1 > 94:
                lines.append(line)
                line = w
            else:
                line = (line + " " + w).strip()
        lines.append(line)
        for k, ln in enumerate(lines):
            svg.text(BX + 30, y + 18 + 16 * k, ln, 12)
        y += 28 + 16 * len(lines)
    if tb.get("suite"):
        y += 6
        svg.text(BX + 30, y, "Suite — " + tb["suite"], 12, fill="#5A534A")
        y += 20
    beats_bottom = y

    MX = 1180
    svg.text(MX, BAND, "5 · Manifeste des pièces", 20, weight="bold")
    y = BAND + 36
    svg.text(MX, y, "Prefab", 12, weight="bold")
    svg.text(MX + 340, y, "Nb", 12, weight="bold", anchor="end")
    svg.text(MX + 380, y, "Couche", 12, weight="bold")
    y += 8
    svg.line(MX, y, MX + 490, y, COL["ink"], 1)
    for prefab in sorted(counts, key=lambda s: ({"Struct": 0, "Archi": 1, "Dress": 2}[s.split("_")[2]], s)):
        y += 20
        svg.text(MX, y, prefab.replace("SM_SI_", ""), 12)
        svg.text(MX + 340, y, str(counts[prefab]), 12, anchor="end")
        svg.text(MX + 380, y, {"Struct": "structure", "Archi": "architecture", "Dress": "habillage"}[prefab.split("_")[2]], 12)
    y += 10
    svg.line(MX, y, MX + 490, y, COL["ink"], 1)
    y += 24
    svg.text(MX, y, f"Total : {len(bp['pieces'])} pièces, {len(counts)} prefabs", 12, weight="bold")
    tris = sum(cat[p["prefab"]].get("tris_budget", 0) for p in bp["pieces"])
    svg.text(MX, y + 20, f"Budget estimé : {tris} triangles / {bp['budgets']['tris_total']}", 12)
    manifest_bottom = y + 20

    bottom = max(beats_bottom, manifest_bottom)
    if bottom + 40 > H:
        raise SystemExit(f"blueprint_planche : la bande basse déborde de la planche ({bottom:.0f} > {H - 40})")

    svg.save(out + ".svg")
    try:
        import cairosvg
        cairosvg.svg2png(url=out + ".svg", write_to=out + ".png", output_width=W)
    except ImportError:
        print("cairosvg absent : SVG seulement")
    print("blueprint_planche OK —", os.path.basename(out))
    return 0


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    bp_path, out = argv[0], argv[1]
    chk = subprocess.run([sys.executable, os.path.join(HERE, "blueprint_check.py"), bp_path], capture_output=True, text=True)
    if chk.returncode != 0:
        print(chk.stdout)
        print("blueprint_planche REFUSÉ : le blueprint ne passe pas blueprint_check.")
        return 1
    bp = json.load(open(bp_path, encoding="utf-8"))
    cat = {p["prefab"]: p for p in json.load(open(os.path.join(os.path.dirname(os.path.abspath(bp_path)), "kit.catalogue.json"), encoding="utf-8"))["pieces"]}
    boxes = {p["id"]: bc.world_aabb(p, cat[p["prefab"]]) for p in bp["pieces"]}
    by_id = {p["id"]: p for p in bp["pieces"]}
    an = bp["annotations"]
    tb = bp.get("tableau", {})

    if tb.get("id") != "tableau-01":
        return render_generic(bp, cat, boxes, by_id, an, tb, out)

    W, H = 2000, 1900
    svg = Svg(W, H)
    svg.text(40, 52, f"Station Invaders — Tableau 1 · {tb.get('titre', '')}", 30, weight="bold")
    svg.text(40, 80, "Planche cotée du blueprint modulaire · mètres · glue 6 cm (aplatie jusqu'à 2 cm) · proposition à valider avant modélisation", 15)
    svg.text(40, 104, "Action : " + tb.get("action", ""), 15, weight="bold")

    # ---------- 1 · Plan de dessus ----------
    S = 160
    ox, oy = 190, 600
    def PX(x):
        return ox + (x + 13.8) * S
    def PY(y):
        return oy - y * S
    svg.text(40, 150, "1 · Plan de dessus", 20, weight="bold")
    for gx in range(-14, -7):
        svg.line(PX(gx), PY(2.7), PX(gx), PY(-2.7), COL["grid"], 1)
        svg.text(PX(gx), PY(-2.7) + 18, f"{gx}", 11, anchor="middle", fill="#7A7268")
    for gy in range(-2, 3):
        svg.line(PX(-13.8), PY(gy), PX(-7.6), PY(gy), COL["grid"], 1)
        svg.text(PX(-13.8) - 8, PY(gy) + 4, f"{gy}", 11, anchor="end", fill="#7A7268")
    svg.text(PX(-7.6) + 6, PY(-2.7) + 18, "x", 11, fill="#7A7268")
    svg.text(PX(-13.8) - 8, PY(2.7) - 8, "y", 11, anchor="end", fill="#7A7268")

    order = {"structural": 0, "architectural": 1, "dressing": 2}
    for p in sorted(bp["pieces"], key=lambda p: order[p["layer"]]):
        mn, mx = boxes[p["id"]]
        lay = p["layer"]
        if p["id"].startswith("T1_floor"):
            fill = COL["grate"] if "Grate" in p["prefab"] else COL[lay]
            svg.rect(PX(mn[0]), PY(mx[1]), (mx[0] - mn[0]) * S, (mx[1] - mn[1]) * S, fill, COL["structural_edge"], 0.6, opacity=0.55)
            if "Grate" in p["prefab"]:
                for k in range(1, 5):
                    xx = mn[0] + k * 0.2
                    svg.line(PX(xx), PY(mn[1]), PX(xx), PY(mx[1]), COL["structural_edge"], 0.4)
            continue
        if p["prefab"].endswith("Airlock_Shell_240_01"):
            svg.rect(PX(mn[0]), PY(1.24), 1.5 * S, 0.05 * S, COL[lay], COL["structural_edge"], 1)
            svg.rect(PX(mn[0]), PY(-1.19), 1.5 * S, 0.05 * S, COL[lay], COL["structural_edge"], 1)
            continue
        if "Hatch" in p["prefab"]:
            svg.rect(PX(mn[0]), PY(mx[1]), (mx[0] - mn[0]) * S, (mx[1] - mn[1]) * S, "none", COL["structural_edge"], 1.4, dash="5 3")
            continue
        if p["id"].startswith("T1_bulkhead"):
            svg.rect(PX(mn[0]), PY(mx[1]), (mx[0] - mn[0]) * S, (mx[1] - mn[1]) * S, COL[lay], COL["structural_edge"], 1)
            continue
        if mn[2] >= 1.0 and p["id"] != "T1_sample_pod":
            # pièces en hauteur (poignées d'écoutille, panneaux, Pip, chemins de câbles) : contour seulement
            svg.rect(PX(mn[0]), PY(mx[1]), max((mx[0] - mn[0]) * S, 2), max((mx[1] - mn[1]) * S, 2), "none", COL[lay + "_edge"], 1, dash="3 2")
            continue
        svg.rect(PX(mn[0]), PY(mx[1]), max((mx[0] - mn[0]) * S, 3), max((mx[1] - mn[1]) * S, 3), COL[lay], COL[lay + "_edge"], 1.1, opacity=0.92)

    for r in an.get("bio_refuges", []):
        svg.circle(PX(r["pos"][0]), PY(r["pos"][1]), r["radius"] * S, COL["refuge"], COL["refuge"], 2, opacity=0.22)
        svg.text(PX(r["pos"][0]) - r["radius"] * S + 6, PY(r["pos"][1]) + r["radius"] * S - 8, "refuge ~1 m", 12, fill="#3E7A32")
    for pt in an.get("cleaner_patrols", []):
        pts = [(PX(q[0]), PY(q[1])) for q in pt["points"]]
        svg.poly(pts, COL["cleaner"], 4, dash="10 6")
        svg.circle(pts[0][0], pts[0][1], 0.25 * S, "none", COL["cleaner"], 1.5)
        svg.text(pts[0][0] + 46, pts[0][1] - 6, "robot nettoyeur", 12, fill=COL["cleaner"])
        svg.text(pts[0][0] + 46, pts[0][1] + 10, "magnétique", 12, fill=COL["cleaner"])
    styles = {"voie_sure_S": (COL["glue"], None), "voie_rapide": ("#2E8C7E", "8 5"), "voie_sure_N": ("#9ADDD2", "3 4"), "boucle_cachette": ("#7FB7AE", "2 4")}
    for q in an.get("glue_paths", []):
        col, dash = styles.get(q.get("id"), (COL["glue"], None))
        svg.poly([(PX(p[0]), PY(p[1])) for p in q["points"]], col, 3, dash=dash)
    for q in an.get("launch_lines", []):
        svg.line(PX(q["from"][0]), PY(q["from"][1]), PX(q["to"][0]), PY(q["to"][1]), COL["launch"], 2, dash="6 4")
    for q in an.get("passages", []):
        c = q["center"]
        svg.circle(PX(c[0]), PY(c[1]), 5, "#FFFFFF", COL["ink"], 1.2)
    for c in an.get("pip_cues", []):
        svg.circle(PX(c["pos"][0]), PY(c["pos"][1]), 9, COL["pip"], COL["ink"], 1)
        svg.text(PX(c["pos"][0]) - 14, PY(c["pos"][1]) + 4, "Pip CP-04", 12, anchor="end", weight="bold")
    offsets = {1: (-26, 22), 2: (0, -22), 3: (20, -6), 4: (0, -22), 5: (-22, 0), 6: (-24, 18), 7: (0, 24)}
    for b in tb.get("beats", []):
        x, y = PX(b["pos"][0]), PY(b["pos"][1])
        dx, dy = offsets.get(b["n"], (0, 0))
        svg.circle(x + dx, y + dy, 12, "#FFFFFF", COL["ink"], 1.5)
        svg.text(x + dx, y + dy + 5, str(b["n"]), 13, anchor="middle", weight="bold")
    svg.text(PX(-12.75), PY(0) - 44, "sas de collecte", 13, anchor="middle", weight="bold")
    svg.text(PX(-12.3), PY(0) + 36, "berceau", 12, anchor="middle")
    svg.text(PX(-11.6) + 6, PY(0) + 22, "H21", 12, weight="bold")
    svg.text(PX(-11.75) + 12, PY(-1.5) + 4, "poignée IVA", 11)
    svg.text(PX(-11.75) + 12, PY(1.5) + 4, "poignée IVA", 11)
    svg.text(PX(-9.0), PY(-1.3) - 24, "plante en bocal", 12, anchor="middle")
    svg.text(PX(-8.6), PY(-0.9) + 4, "caisses", 11, anchor="middle")
    svg.text(PX(-9.5), PY(1.6) + 4, "console Halden", 11, anchor="middle")
    svg.text(PX(-8.5), PY(-2.0) + 4, "rack Bromo", 11, anchor="middle")
    svg.text(PX(-8.5), PY(2.0) + 4, "rack Bromo", 11, anchor="middle")
    svg.text(PX(-7.95) + 4, PY(-1.0) + 4, "→ tableau 2", 13, weight="bold")
    svg.text(PX(-13.5), PY(1.3) - 6, "trappe extérieure", 11)
    dim_h(svg, PX(-13.5), PX(-12.0), PY(2.7) - 16, "sas 1,50 m")
    dim_h(svg, PX(-12.0), PX(-8.0), PY(2.7) - 16, "seuil 4,00 m (1 travée)")
    dim_v(svg, PX(-13.8) - 44, PY(1.2), PY(-1.2), "écoutille Ø 2,40 m")
    dim_h(svg, PX(-13.27), PX(-11.23), PY(-0.78), "berceau 2,04 m", 11)

    lx, ly = 40, 1110
    items = [(COL["structural"], "structure (sol, cloison, sas)"), (COL["architectural"], "architecture (berceau, poignées, racks, panneaux)"),
             (COL["dressing"], "habillage (conteneur, plante, caisses, console)"), (COL["glue"], "voie sûre côté −Y (s'aplatir sous la poignée)"),
             ("#2E8C7E", "voie rapide (couloir central)"), ("#9ADDD2", "voie sûre côté +Y"),
             (COL["cleaner"], "patrouille du robot nettoyeur"), (COL["refuge"], "refuge biologique (plante en bocal)"),
             (COL["launch"], "ligne de lancer")]
    for i, (c, lab) in enumerate(items):
        x = lx + (i % 3) * 400
        y = ly + (i // 3) * 26
        svg.rect(x, y - 11, 18, 14, c, COL["ink"], 0.6)
        svg.text(x + 24, y, lab, 12)
    svg.text(lx, ly + 84, "Cercles numérotés : beats du tableau (panneau 4). Petits cercles blancs : passages annotés. Contours pointillés : pièces en hauteur ou cadres d'écoutille.", 12)
    svg.text(lx, ly + 106, "Repère de la nef : origine au centre du sol, +X vers les travées, +Y vers la baie Vénus, +Z vers le haut.", 12)

    # ---------- 2 · Coupe verticale ----------
    RX = 1240
    cx0, cy0 = RX + 60, 600
    CS = 110
    def CX(x):
        return cx0 + (x + 13.8) * CS
    def CZ(z):
        return cy0 - z * CS
    svg.text(RX, 150, "2 · Coupe verticale A-A (y ≈ 0)", 20, weight="bold")
    svg.rect(CX(-13.5), CZ(0), 5.5 * CS, 0.08 * CS, COL["structural"], COL["structural_edge"], 1)
    svg.rect(CX(-13.5), CZ(2.78), 1.5 * CS, 0.05 * CS, COL["structural"], COL["structural_edge"], 1)
    svg.rect(CX(-13.5), CZ(0.35), 1.5 * CS, 0.05 * CS, COL["structural"], COL["structural_edge"], 1)
    svg.rect(CX(-13.65), CZ(2.73), 0.22 * CS, (2.73 - 0.35) * CS, COL["structural"], COL["structural_edge"], 1)
    svg.rect(CX(-12.06), CZ(4.0), 0.12 * CS, 1.0 * CS, COL["structural"], COL["structural_edge"], 1)
    svg.rect(CX(-12.06), CZ(0.34), 0.12 * CS, 0.34 * CS, COL["structural"], COL["structural_edge"], 1)
    for z0, z1 in ((2.74, 2.98), (0.10, 0.34)):
        svg.rect(CX(-12.25), CZ(z1), 0.25 * CS, (z1 - z0) * CS, "none", COL["structural_edge"], 1.2, dash="5 3")
    mn, mx = boxes["T1_cradle"]
    svg.rect(CX(mn[0]), CZ(mx[2]), (mx[0] - mn[0]) * CS, (mx[2] - mn[2]) * CS, COL["architectural"], COL["architectural_edge"], 1)
    mn, mx = boxes["T1_sample_pod"]
    svg.rect(CX(mn[0]), CZ(mx[2]), (mx[0] - mn[0]) * CS, (mx[2] - mn[2]) * CS, COL["dressing"], COL["dressing_edge"], 1)
    svg.add(f'<ellipse cx="{CX(-11.95):.1f}" cy="{CZ(1.23):.1f}" rx="{0.03 * CS:.1f}" ry="{0.03 * CS:.1f}" fill="{COL["glue"]}" stroke="{COL["ink"]}" stroke-width="1"/>')
    svg.rect(CX(-10.5) - 0.25 * CS, CZ(0.157), 0.5 * CS, 0.157 * CS, "none", COL["cleaner"], 1.5, dash="4 3")
    svg.text(CX(-10.5), CZ(0.157) - 8, "robot nettoyeur (traverse)", 11, anchor="middle", fill=COL["cleaner"])
    mn, mx = boxes["T1_bioplant"]
    svg.rect(CX(mn[0]), CZ(mx[2]), (mx[0] - mn[0]) * CS, (mx[2] - mn[2]) * CS, COL["refuge"], "#3E7A32", 1, opacity=0.7)
    svg.text(CX(-9.0), CZ(0.32) - 8, "plante (y = −1,3)", 11, anchor="middle")
    svg.poly([(CX(-12.3), CZ(1.23)), (CX(-11.6), CZ(1.23)), (CX(-11.5), CZ(1.23)), (CX(-11.5), CZ(0.03)), (CX(-10.5), CZ(0.03)), (CX(-9.6), CZ(0.03)), (CX(-9.0), CZ(0.03))], "#2E8C7E", 2.5, dash="8 5")
    dim_v(svg, CX(-13.5) - 14, CZ(1.2), CZ(0), "1,20 m", 11)
    dim_v(svg, CX(-7.85), CZ(2.74), CZ(0.34), "Ø 2,40 m", 11)
    svg.line(CX(-13.8), CZ(0), CX(-7.7), CZ(0), COL["ink"], 1)
    for gx in range(-13, -7):
        svg.text(CX(gx), CZ(0) + 34, f"{gx}", 11, anchor="middle", fill="#7A7268")
    svg.text(CX(-12.75), CZ(3.1), "axe du sas z = 1,54 m", 11, anchor="middle")
    svg.text(CX(-12.75), CZ(0.55), "dessous du berceau : 0,98 m", 11, anchor="middle")
    svg.text(CX(-11.62), CZ(1.2) - 12, "H21", 11, weight="bold")
    svg.text(CX(-12.3), CZ(1.65) - 6, "conteneur vide", 11, anchor="middle")
    svg.text(RX, 680, "Berceau à 1,20 m = 20 hauteurs de glue. Descente par la poignée verticale de son flanc,", 12)
    svg.text(RX, 698, "ou petit lancer à réception molle (sans rebond).", 12)

    # ---------- 3 · Coupe à l'échelle de la glue ----------
    svg.text(RX, 760, "3 · Coupe à l'échelle de la glue (×20) — sous la poignée IVA", 20, weight="bold")
    gx0, gy0 = RX + 110, 1060
    GS = 3200
    def GX(x):
        return gx0 + x * GS
    def GZ(z):
        return gy0 - z * GS
    svg.rect(GX(-0.015), GZ(0), 0.19 * GS, 0.01 * GS, COL["structural"], COL["structural_edge"], 1)
    for fx in (0.0, 0.10):
        svg.rect(GX(fx), GZ(0.038), 0.02 * GS, 0.038 * GS, COL["architectural"], COL["architectural_edge"], 1)
    svg.rect(GX(0.0), GZ(0.053), 0.12 * GS, 0.015 * GS, COL["architectural"], COL["architectural_edge"], 1)
    svg.add(f'<ellipse cx="{GX(0.06):.1f}" cy="{GZ(0.015):.1f}" rx="{0.034 * GS:.1f}" ry="{0.014 * GS:.1f}" fill="{COL["glue"]}" stroke="{COL["ink"]}" stroke-width="1" opacity="0.85"/>')
    svg.circle(GX(0.052), GZ(0.017), 4, "#1E3B38")
    svg.circle(GX(0.068), GZ(0.017), 4, "#1E3B38")
    svg.circle(GX(0.155), GZ(0.03), 0.03 * GS, COL["glue"], COL["ink"], 1, opacity=0.55)
    svg.circle(GX(0.147), GZ(0.034), 4, "#1E3B38")
    svg.circle(GX(0.163), GZ(0.034), 4, "#1E3B38")
    svg.text(GX(0.155), GZ(0.06) - 10, "glue 6 cm au repos", 12, anchor="middle")
    dim_v(svg, GX(-0.008), GZ(0.038), GZ(0), "3,8 cm", 12)
    svg.text(GX(0.06), GZ(0.053) - 10, "poignée IVA (coupe en travers)", 11, anchor="middle")
    svg.text(RX, 1100, "Dégagement réel sous une poignée IVA : 3,8 cm. La glue de 6 cm passe en s'aplatissant (minimum 2 cm).", 12)
    svg.text(RX, 1120, "Voie sûre : elle longe la cloison, hors du passage du robot nettoyeur magnétique.", 12)

    # ---------- bande basse : 4 · Beats et 5 · Manifeste, sous le plan et les coupes ----------
    # Les panneaux 2 et 3 occupent toute la largeur à droite du plan : les beats et le manifeste
    # sont donc placés en dessous, côte à côte, pour qu'aucun panneau n'en recouvre un autre.
    BAND = 1270
    svg.line(40, BAND - 30, W - 40, BAND - 30, COL["grid"], 1.5)

    # ---------- 4 · Beats ----------
    BX = 40
    svg.text(BX, BAND, "4 · Beats du tableau", 20, weight="bold")
    y = BAND + 36
    for b in tb.get("beats", []):
        svg.circle(BX + 10, y - 5, 11, "#FFFFFF", COL["ink"], 1.2)
        svg.text(BX + 10, y, str(b["n"]), 12, anchor="middle", weight="bold")
        svg.text(BX + 30, y, b["nom"], 13, weight="bold")
        words = b["texte"].split()
        line, lines = "", []
        for w in words:
            if len(line) + len(w) + 1 > 96:
                lines.append(line)
                line = w
            else:
                line = (line + " " + w).strip()
        lines.append(line)
        for k, ln in enumerate(lines):
            svg.text(BX + 30, y + 18 + 16 * k, ln, 12)
        y += 28 + 16 * len(lines)
    if tb.get("suite"):
        y += 6
        svg.text(BX + 30, y, "Suite — " + tb["suite"], 12, fill="#5A534A")
        y += 20
    beats_bottom = y

    # ---------- 5 · Manifeste ----------
    MX = 1180
    svg.text(MX, BAND, "5 · Manifeste des pièces", 20, weight="bold")
    counts = {}
    for p in bp["pieces"]:
        counts[p["prefab"]] = counts.get(p["prefab"], 0) + 1
    y = BAND + 36
    svg.text(MX, y, "Prefab", 12, weight="bold")
    svg.text(MX + 330, y, "Nb", 12, weight="bold", anchor="end")
    svg.text(MX + 370, y, "Couche", 12, weight="bold")
    y += 8
    svg.line(MX, y, MX + 480, y, COL["ink"], 1)
    for prefab in sorted(counts, key=lambda s: ({"Struct": 0, "Archi": 1, "Dress": 2}[s.split("_")[2]], s)):
        y += 20
        svg.text(MX, y, prefab.replace("SM_SI_", ""), 12)
        svg.text(MX + 330, y, str(counts[prefab]), 12, anchor="end")
        svg.text(MX + 370, y, {"Struct": "structure", "Archi": "architecture", "Dress": "habillage"}[prefab.split("_")[2]], 12)
    y += 10
    svg.line(MX, y, MX + 480, y, COL["ink"], 1)
    y += 24
    svg.text(MX, y, f"Total : {len(bp['pieces'])} pièces, {len(counts)} prefabs", 12, weight="bold")
    tris = sum(cat[p["prefab"]].get("tris_budget", 0) for p in bp["pieces"])
    svg.text(MX, y + 20, f"Budget estimé : {tris} triangles / {bp['budgets']['tris_total']}", 12)
    manifest_bottom = y + 20

    bottom = max(beats_bottom, manifest_bottom)
    if bottom + 40 > H:
        raise SystemExit(f"blueprint_planche : la bande basse déborde de la planche ({bottom:.0f} > {H - 40})")

    svg.save(out + ".svg")
    try:
        import cairosvg
        cairosvg.svg2png(url=out + ".svg", write_to=out + ".png", output_width=W)
    except ImportError:
        print("cairosvg absent : SVG seulement")
    print("blueprint_planche OK —", os.path.basename(out))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
