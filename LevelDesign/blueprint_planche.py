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
