#!/usr/bin/env python3
"""build_greybox — greybox modulaire du Tableau 3 de Station Invaders, pièce par pièce.

Lit level.blueprint.json (grok.level.blueprint/1, mètres, Z-up) et kit.catalogue.json,
puis fabrique :
  greybox/pieces/<prefab>.obj + .mtl   une pièce par prefab SM_SI_* du catalogue
  greybox/pieces/SM_SI_Gauge_Glue_6cm.obj + .mtl
                                      gabarit de la glue : Ø 6 cm, aplatie à 2 cm
  greybox/tableau-03-assembled.obj + .mtl
                                      les 108 instances assemblées, un groupe
                                      « g <instance>__<prefab> » par instance
  greybox/greybox-report.json         vérification : pièces, instances, triangles,
                                      boîtes englobantes, chevauchements, dégagement
                                      sous les poignées IVA et gabarit de la glue

Usage, depuis la racine du dépôt :
  python3 LevelDesign/tableau-03/build_greybox.py
  python3 LevelDesign/tableau-03/build_greybox.py --unity-y-up

Repère par défaut : celui du blueprint, mètres, Z-up, +X vers les travées,
+Y vers la baie Vénus. Rotation d'une instance : R = Rz·Ry·Rx (degrés), comme
LevelDesign/blueprint_check.py.

--unity-y-up écrit en plus greybox/unity_y_up/ (pièces + scène assemblée) en
mètres, Y-up, pour Unity : (x, y, z) devient (x, z, -y), et l'ordre des sommets
de chaque face est inversé pour garder les faces vers l'extérieur. Les .mtl sont
copiés tels quels.

Python 3 standard, aucune dépendance externe. Sortie déterministe.
Code de sortie : 0 = rapport PASS, 1 = rapport FAIL.
"""
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
BLUEPRINT = os.path.join(HERE, "level.blueprint.json")
CATALOGUE = os.path.join(HERE, "kit.catalogue.json")
OUT = os.path.join(HERE, "greybox")
PIECES = os.path.join(OUT, "pieces")
GAUGE = "SM_SI_Gauge_Glue_6cm"

# Couleurs greybox par couche (Kd), plus le gabarit de la glue.
MATERIALS = {
    "structural": ("greybox_structural", (0.62, 0.64, 0.66)),
    "architectural": ("greybox_architectural", (0.78, 0.70, 0.52)),
    "dressing": ("greybox_dressing", (0.55, 0.66, 0.62)),
    "gauge": ("greybox_gauge_glue", (0.95, 0.72, 0.30)),
}

EPS = 1e-6


# ---------------------------------------------------------------- maillage
class Mesh:
    def __init__(self):
        self.v = []
        self.f = []  # faces (polygones), indices 0-based, sens antihoraire vu de l'extérieur
        self.tags = []  # étiquette de construction par sommet (mesure du dessous de barre)

    def vert(self, p, tag=""):
        self.v.append((float(p[0]), float(p[1]), float(p[2])))
        self.tags.append(tag)
        return len(self.v) - 1

    def face(self, idx):
        self.f.append(list(idx))

    def extend(self, other, offset=(0.0, 0.0, 0.0)):
        base = len(self.v)
        for p, t in zip(other.v, other.tags):
            self.vert((p[0] + offset[0], p[1] + offset[1], p[2] + offset[2]), t)
        for fc in other.f:
            self.face([i + base for i in fc])

    def triangles(self):
        return sum(len(fc) - 2 for fc in self.f)

    def bbox(self):
        mn = [min(p[k] for p in self.v) for k in range(3)]
        mx = [max(p[k] for p in self.v) for k in range(3)]
        return mn, mx


def box(mn, mx, tag=""):
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    c = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
         (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
    for p in c:
        m.vert(p, tag)
    for fc in [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]:
        m.face(fc)
    return m


def _circle(n, r, phase=0.0):
    return [(r * math.cos(phase + 2 * math.pi * i / n), r * math.sin(phase + 2 * math.pi * i / n)) for i in range(n)]


def cylinder_z(cx, cy, z0, z1, r, n=24, cap_bottom=True, cap_top=True, rx=None, ry=None):
    """Cylindre (ou cylindre elliptique rx/ry) d'axe Z. n multiple de 4 pour toucher ±r."""
    rx = r if rx is None else rx
    ry = r if ry is None else ry
    m = Mesh()
    ring = _circle(n, 1.0)
    bot = [m.vert((cx + rx * a, cy + ry * b, z0)) for a, b in ring]
    top = [m.vert((cx + rx * a, cy + ry * b, z1)) for a, b in ring]
    for i in range(n):
        j = (i + 1) % n
        m.face([bot[i], bot[j], top[j], top[i]])
    if cap_bottom:
        m.face(list(reversed(bot)))
    if cap_top:
        m.face(list(top))
    return m


def tube_x(x0, x1, r_in, r_out, n=48, cy=0.0, cz=0.0):
    """Tube creux d'axe X, fermé aux deux bouts par des anneaux."""
    m = Mesh()
    ring = _circle(n, 1.0)
    def loop(x, r):
        return [m.vert((x, cy + r * a, cz + r * b)) for a, b in ring]
    o0, o1 = loop(x0, r_out), loop(x1, r_out)
    i0, i1 = loop(x0, r_in), loop(x1, r_in)
    for k in range(n):
        j = (k + 1) % n
        m.face([o0[k], o0[j], o1[j], o1[k]])          # extérieur
        m.face([i0[j], i0[k], i1[k], i1[j]])          # intérieur
        m.face([o0[j], o0[k], i0[k], i0[j]])          # anneau x0
        m.face([o1[k], o1[j], i1[j], i1[k]])          # anneau x1
    return m


def disk_x(x0, x1, r, n=48, cy=0.0, cz=0.0):
    m = Mesh()
    ring = _circle(n, r)
    a = [m.vert((x0, cy + p, cz + q)) for p, q in ring]
    b = [m.vert((x1, cy + p, cz + q)) for p, q in ring]
    for k in range(n):
        j = (k + 1) % n
        m.face([a[k], a[j], b[j], b[k]])
    m.face(list(reversed(a)))
    m.face(list(b))
    return m


def annulus_x(x0, x1, r_in, r_out, n=32, cy=0.0, cz=0.0):
    return tube_x(x0, x1, r_in, r_out, n, cy, cz)


# ---------------------------------------------------------------- pièces
def fp(cat):
    return cat["footprint"]["min"], cat["footprint"]["max"]


def floor_panel(cat):
    mn, mx = fp(cat)
    m = box(mn, mx)
    return m


def grate_panel(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    border = 0.04
    bar = 0.02
    pitch = 0.12  # maille proposée au catalogue
    # Cadre périphérique en quatre longerons.
    m.extend(box((x0, y0, z0), (x1, y0 + border, z1)))
    m.extend(box((x0, y1 - border, z0), (x1, y1, z1)))
    m.extend(box((x0, y0 + border, z0), (x0 + border, y1 - border, z1)))
    m.extend(box((x1 - border, y0 + border, z0), (x1, y1 - border, z1)))
    # Barreaux croisés, maille 12 cm, centrés.
    inner0x, inner1x = x0 + border, x1 - border
    inner0y, inner1y = y0 + border, y1 - border
    k = 1
    while True:
        cx = k * pitch
        if cx + bar / 2 >= inner1x - EPS:
            break
        if cx - bar / 2 > inner0x + EPS:
            m.extend(box((cx - bar / 2, inner0y, z0), (cx + bar / 2, inner1y, z1)))
            m.extend(box((-cx - bar / 2, inner0y, z0), (-cx + bar / 2, inner1y, z1)))
        k += 1
    k = 1
    while True:
        cy = k * pitch
        if cy + bar / 2 >= inner1y - EPS:
            break
        if cy - bar / 2 > inner0y + EPS:
            m.extend(box((inner0x, cy - bar / 2, z0), (inner1x, cy + bar / 2, z1)))
            m.extend(box((inner0x, -cy - bar / 2, z0), (inner1x, -cy + bar / 2, z1)))
        k += 1
    # Barreaux centraux.
    m.extend(box((-bar / 2, inner0y, z0), (bar / 2, inner1y, z1)))
    m.extend(box((inner0x, -bar / 2, z0), (inner1x, bar / 2, z1)))
    return m


def bulkhead(cat):
    mn, mx = fp(cat)
    return box(mn, mx)


def hatch_ring(cat):
    mn, mx = fp(cat)
    return tube_x(mn[0], mx[0], 1.20, mx[1], 48)


def airlock_shell(cat):
    mn, mx = fp(cat)
    # Emprise extérieure 1,24 m : le catalogue donne une paroi de 5 cm, l'emprise fait foi.
    return tube_x(mn[0], mx[0], 1.20, mx[1], 48)


def outer_hatch(cat):
    """Trappe Ø 2,38 m ; hublot central de collecte en creux de 3 cm sur la face extérieure."""
    mn, mx = fp(cat)
    x0, x1, r, n = mn[0], mx[0], mx[1], 48
    rw, depth = 0.30, 0.03
    m = Mesh()
    ring = _circle(n, 1.0)
    def loop(x, rad):
        return [m.vert((x, rad * a, rad * b)) for a, b in ring]
    outer0, outer1 = loop(x0, r), loop(x1, r)
    win0, win1 = loop(x0, rw), loop(x0 + depth, rw)
    back = m.vert((x1, 0.0, 0.0))
    recess = m.vert((x0 + depth, 0.0, 0.0))
    for k in range(n):
        j = (k + 1) % n
        m.face([outer0[k], outer0[j], outer1[j], outer1[k]])   # chant extérieur
        m.face([outer0[j], outer0[k], win0[k], win0[j]])       # face extérieure, autour du hublot
        m.face([win0[k], win0[j], win1[j], win1[k]])           # paroi du creux
        m.face([win1[j], win1[k], recess])                     # fond du hublot
        m.face([outer1[k], outer1[j], back])                   # face intérieure
    return m


def cradle(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    leg = 0.08
    deck = 0.05
    # Quatre pieds : le dessous du berceau reste ouvert (cachette, passage « dessous_berceau »).
    for sx in (x0, x1 - leg):
        for sy in (y0, y1 - leg):
            m.extend(box((sx, sy, z0), (sx + leg, sy + leg, z1 - deck)))
    # Plateau.
    m.extend(box((x0, y0, z1 - deck), (x1, y1, z1 - 0.015)))
    # Deux rails de guidage sur le dessus, le long de X.
    rail_w = 0.06
    m.extend(box((x0, y0 + 0.10, z1 - 0.015), (x1, y0 + 0.10 + rail_w, z1)))
    m.extend(box((x0, y1 - 0.10 - rail_w, z1 - 0.015), (x1, y1 - 0.10, z1)))
    return m


def handrail(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    under = 0.038  # dessous de la barre
    foot = 0.03
    m = Mesh()
    m.extend(box((x0, y0, z0), (x0 + foot, y1, under), "foot"))
    m.extend(box((x1 - foot, y0, z0), (x1, y1, under), "foot"))
    # Barre oblongue 3 × 1,5 cm, chanfreinée.
    m.extend(box((x0, y0, under), (x1, y1, z1), "bar"))
    return m


def quilted_panel(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, _ = mx
    top = mx[2]
    base = top - 0.012
    m = box((x0, y0, z0), (x1, y1, base))
    # Matelassage : coussins chanfreinés 4 × 4, affleurants à l'épaisseur de 4 cm.
    n = 4
    gap = 0.02
    sx = (x1 - x0 - gap * (n + 1)) / n
    sy = (y1 - y0 - gap * (n + 1)) / n
    for i in range(n):
        for j in range(n):
            px = x0 + gap + i * (sx + gap)
            py = y0 + gap + j * (sy + gap)
            m.extend(box((px, py, base - 0.002), (px + sx, py + sy, top)))
    return m


def wood_panel(cat):
    mn, mx = fp(cat)
    return box(mn, mx)


def rack(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    foot = 0.06
    # Pieds bas.
    for sx in (x0, x1 - 0.08):
        for sy in (y0, y1 - 0.08):
            m.extend(box((sx, sy, z0), (sx + 0.08, sy + 0.08, foot)))
    # Corps en retrait de 3 cm sur les côtés X : les passages de câbles latéraux.
    m.extend(box((x0 + 0.03, y0, foot), (x1 - 0.03, y1, z1 - 0.04)))
    # Montants latéraux qui portent l'emprise en X, avec jours de passage de câbles.
    for sx0, sx1 in ((x0, x0 + 0.03), (x1 - 0.03, x1)):
        m.extend(box((sx0, y0, foot), (sx1, y0 + 0.04, z1)))
        m.extend(box((sx0, y1 - 0.04, foot), (sx1, y1, z1)))
    # Coiffe.
    m.extend(box((x0, y0, z1 - 0.04), (x1, y1, z1)))
    return m


def cable_tray(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    t = 0.006
    m.extend(box((x0, y0, z0), (x1, y1, z0 + t)))
    m.extend(box((x0, y0, z0 + t), (x1, y0 + t, z1)))
    m.extend(box((x0, y1 - t, z0 + t), (x1, y1, z1)))
    return m


def sample_pod(cat):
    mn, mx = fp(cat)
    r = mx[0]
    wall = 0.015
    bottom = 0.03
    m = cylinder_z(0, 0, mn[2], bottom, r, 32)
    # Paroi ouverte en haut : le conteneur est vide après le prélèvement.
    m.extend(tube_z(bottom, mx[2], r - wall, r, 32))
    return m


def tube_z(z0, z1, r_in, r_out, n=32):
    m = Mesh()
    ring = _circle(n, 1.0)
    def loop(z, r):
        return [m.vert((r * a, r * b, z)) for a, b in ring]
    o0, o1 = loop(z0, r_out), loop(z1, r_out)
    i0, i1 = loop(z0, r_in), loop(z1, r_in)
    for k in range(n):
        j = (k + 1) % n
        m.face([o0[k], o0[j], o1[j], o1[k]])
        m.face([i0[j], i0[k], i1[k], i1[j]])
        m.face([o0[j], o0[k], i0[k], i0[j]])
        m.face([o1[k], o1[j], i1[j], i1[k]])
    return m


def bio_jar(cat):
    mn, mx = fp(cat)
    rx, ry = mx[0], mx[1]
    m = Mesh()
    # Socle et anneau lumineux.
    m.extend(cylinder_z(0, 0, 0.0, 0.03, 0, 32, rx=rx, ry=ry))
    m.extend(cylinder_z(0, 0, 0.03, 0.06, 0, 32, rx=rx, ry=ry))
    # Bocal.
    m.extend(cylinder_z(0, 0, 0.06, 0.26, 0, 32, rx=rx * 0.92, ry=ry * 0.92))
    # Plante : feuillage qui atteint la hauteur de 0,32 m.
    m.extend(cylinder_z(0, 0, 0.26, mx[2], 0, 16, rx=rx * 0.55, ry=ry * 0.55))
    return m


def console(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    m.extend(box((x0, y0, z0), (x1, y1, 0.78)))
    # Pupitre incliné : prisme dont le dessus monte vers l'arrière jusqu'à 1,01 m.
    top = Mesh()
    xa0, xa1 = x0 + 0.03, x1 - 0.03
    ya0, ya1 = y0 + 0.03, y1 - 0.03
    zb = 0.78
    zf = 0.86
    pts = [(xa0, ya0, zb), (xa1, ya0, zb), (xa1, ya1, zb), (xa0, ya1, zb),
           (xa0, ya0, zf), (xa1, ya0, zf), (xa1, ya1, z1), (xa0, ya1, z1)]
    for p in pts:
        top.vert(p)
    for fc in [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]:
        top.face(fc)
    m.extend(top)
    return m


def crates(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    gap = 0.02
    w = (x1 - x0 - 2 * gap) / 3
    heights = [z1, z1 - 0.10, z1 - 0.04]
    for i in range(3):
        xa = x0 + i * (w + gap)
        m.extend(box((xa, y0, z0), (xa + w, y1, heights[i])))
    return m


def pip_niche(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    t = 0.04
    back = 0.03
    # Fond contre la cloison, cadre autour, niche ouverte vers +Z local.
    m.extend(box((x0, y0, z0), (x1, y1, z0 + back)))
    m.extend(box((x0, y0, z0 + back), (x1, y0 + t, z1)))
    m.extend(box((x0, y1 - t, z0 + back), (x1, y1, z1)))
    m.extend(box((x0, y0 + t, z0 + back), (x0 + t, y1 - t, z1)))
    m.extend(box((x1 - t, y0 + t, z0 + back), (x1, y1 - t, z1)))
    return m


def lamp(cat):
    mn, mx = fp(cat)
    return cylinder_z(0, 0, mn[2], mx[2], mx[0], 16, rx=mx[0], ry=mx[1])


def strap(cat):
    mn, mx = fp(cat)
    return box(mn, mx)


def cable_loop(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    t = 0.012
    gap = 0.02  # écart au mur
    # Deux attaches au mur, puis la boucle écartée d'au moins 2 cm.
    m.extend(box((x0, y0, z0), (x0 + 0.03, y1, gap + t)))
    m.extend(box((x1 - 0.03, y0, z0), (x1, y1, gap + t)))
    m.extend(box((x0, y0, gap), (x1, y1, gap + t)))
    m.extend(box((x0, y0, gap + t), (x0 + t, y1, z1)))
    m.extend(box((x1 - t, y0, gap + t), (x1, y1, z1)))
    m.extend(box((x0, y0, z1 - t), (x1, y1, z1)))
    return m


def glue_gauge():
    # Ø 6 cm, aplatie à 2 cm, posée sur sa base.
    return cylinder_z(0, 0, 0.0, 0.02, 0.03, 32)



def galley_counter(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Plinthe / socle légèrement en retrait
    m.extend(box((x0 + 0.03, y0 + 0.03, z0), (x1 - 0.03, y1 - 0.04, z0 + 0.10)))
    # Caisson principal du comptoir
    m.extend(box((x0, y0, z0 + 0.10), (x1, y1 - 0.02, z1 - 0.05)))
    # Plateau de travail à 0,90 m
    m.extend(box((x0, y0, z1 - 0.05), (x1, y1, z1)))
    return m


def crew_table(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Platine au sol + pied central
    m.extend(box((-0.25, -0.18, z0), (0.25, 0.18, z0 + 0.04)))
    m.extend(box((-0.10, -0.10, z0 + 0.04), (0.10, 0.10, z1 - 0.05)))
    # Plateau de la table de carré à 0,75 m
    m.extend(box((x0, y0, z1 - 0.05), (x1, y1, z1)))
    return m


def mini_greenhouse(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Piètement / bloc technique inférieur (0 à 0,68 m)
    m.extend(box((x0, y0, z0), (x1, y1, 0.68)))
    # Quatre montants de la chambre de culture vitrée (0,68 à 1,32 m)
    p = 0.05
    for cx in (x0, x1 - p):
        for cy in (y0, y1 - p):
            m.extend(box((cx, cy, 0.68), (cx + p, cy + p, z1 - 0.08)))
    # Bac de culture interne
    m.extend(box((x0 + 0.08, y0 + 0.08, 0.68), (x1 - 0.08, y1 - 0.08, 0.86)))
    # Rampe LED supérieure (rebord H23 à 1,40 m)
    m.extend(box((x0, y0, z1 - 0.08), (x1, y1, z1)))
    return m


def coffee_dispenser(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Bac d'égouttage
    m.extend(box((x0, y0, z0), (x1, y1, z0 + 0.04)))
    # Corps arrière du distributeur
    m.extend(box((x0, y0, z0 + 0.04), (x1, y0 + 0.24, z1)))
    # Tête / bec d'écoulement capillaire en surplomb (+Y)
    m.extend(box((x0 + 0.06, y0 + 0.24, z1 - 0.11), (x1 - 0.06, y1, z1)))
    return m


def coffee_cup(cat):
    mn, mx = fp(cat)
    r = (mx[0] - mn[0]) / 2.0
    m = Mesh()
    m.extend(cylinder_z(0.0, 0.0, mn[2], mx[2] - 0.015, r, n=16))
    m.extend(cylinder_z(0.0, 0.0, mx[2] - 0.015, mx[2], r, n=16))
    return m


def coffee_puddle(cat):
    mn, mx = fp(cat)
    r = (mx[0] - mn[0]) / 2.0
    return cylinder_z(0.0, 0.0, mn[2], mx[2], r, n=16)


def crew_bench(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Deux pieds latéraux + assise
    m.extend(box((x0 + 0.04, y0 + 0.02, z0), (x0 + 0.12, y1 - 0.02, z1 - 0.07)))
    m.extend(box((x1 - 0.12, y0 + 0.02, z0), (x1 - 0.04, y1 - 0.02, z1 - 0.07)))
    m.extend(box((x0, y0, z1 - 0.07), (x1, y1, z1)))
    return m


def elec_panel(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Coffret principal en applique murale
    m.extend(box((x0, y0, z0), (x1, y1 - 0.03, z1)))
    # Porte frontale en léger relief + nervures de disjoncteurs
    m.extend(box((x0 + 0.04, y1 - 0.03, z0 + 0.06), (x1 - 0.04, y1, z1 - 0.06)))
    # Collerette de gaine supérieure
    m.extend(box((-0.10, y0 + 0.04, z1 - 0.06), (0.10, y1 - 0.04, z1)))
    return m


def halden_bench(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Deux piètements latéraux robustes + tablette basse
    m.extend(box((x0 + 0.03, y0 + 0.03, z0), (x0 + 0.14, y1 - 0.03, z1 - 0.06)))
    m.extend(box((x1 - 0.14, y0 + 0.03, z0), (x1 - 0.03, y1 - 0.03, z1 - 0.06)))
    m.extend(box((x0 + 0.14, y0 + 0.06, z0 + 0.18), (x1 - 0.14, y1 - 0.06, z0 + 0.24)))
    # Plan de travail à 0,90 m
    m.extend(box((x0, y0, z1 - 0.06), (x1, y1, z1)))
    return m


def halden_labcase_rf3(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Socle technique
    m.extend(box((x0, y0, z0), (x1, y1, z0 + 0.10)))
    # Paroi arrière technique + deux montants latéraux
    m.extend(box((x0, y0, z0 + 0.10), (x1, y0 + 0.14, z1 - 0.08)))
    p = 0.05
    for cx in (x0, x1 - p):
        m.extend(box((cx, y1 - p, z0 + 0.10), (cx + p, y1, z1 - 0.08)))
    # Vitre frontale réfléchissante RF3 (cadre mince en façade +Y)
    m.extend(box((x0 + p, y1 - 0.02, z0 + 0.10), (x1 - p, y1, z1 - 0.08)))
    # Coiffe supérieure du caisson
    m.extend(box((x0, y0, z1 - 0.08), (x1, y1, z1)))
    return m


def vertical_greenhouse(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Réservoir hydroponique inférieur
    m.extend(box((x0, y0, z0), (x1, y1, 0.36)))
    # Quatre montants verticaux jusqu'à 2,00 m
    p = 0.06
    for cx in (x0, x1 - p):
        for cy in (y0, y1 - p):
            m.extend(box((cx, cy, 0.36), (cx + p, cy + p, z1 - 0.10)))
    # Trois plateaux de culture illuminés
    for tz in (0.76, 1.18, 1.58):
        m.extend(box((x0 + p, y0 + p, tz), (x1 - p, y1 - p, tz + 0.07)))
    # Bandeau LED supérieur (z = 2,00 m)
    m.extend(box((x0, y0, z1 - 0.10), (x1, y1, z1)))
    return m


def conduit_bridge(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Chemin porteur inférieur
    m.extend(box((x0, y0, z0), (x1, y1, z0 + 0.06)))
    # Deux gaines cylindriques/prismatiques parallèles
    m.extend(box((x0, y0 + 0.02, z0 + 0.06), (x1, -0.02, z1)))
    m.extend(box((x0, 0.02, z0 + 0.06), (x1, y1 - 0.02, z1)))
    return m


def elec_node(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Platine isolante arrière
    m.extend(box((x0, y0, z0), (x1, y0 + 0.06, z1)))
    # Deux plots condensateurs en saillie (+Y)
    m.extend(box((x0 + 0.03, y0 + 0.06, z0 + 0.05), (-0.02, y1, z1 - 0.05)))
    m.extend(box((0.02, y0 + 0.06, z0 + 0.05), (x1 - 0.03, y1, z1 - 0.05)))
    return m


def lock_relay(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Boîtier principal du relais
    m.extend(box((x0, y0, z0), (x1, y1 - 0.03, z1)))
    # Deux plots de contact en façade (+Y) + loquet central
    m.extend(box((x0 + 0.03, y1 - 0.03, z0 + 0.06), (x1 - 0.03, y1, z0 + 0.13)))
    m.extend(box((x0 + 0.03, y1 - 0.03, z1 - 0.13), (x1 - 0.03, y1, z1 - 0.06)))
    return m


def battery_pack(cat):
    mn, mx = fp(cat)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    m = Mesh()
    # Corps du bloc-batterie
    m.extend(box((x0, y0, z0), (x1, y1, z1 - 0.04)))
    # Poignée de portage supérieure (atteignant exactement z1)
    m.extend(box((x0 + 0.06, -0.03, z1 - 0.04), (x1 - 0.06, 0.03, z1)))
    return m


def warning_beacon(cat):
    mn, mx = fp(cat)
    r = (mx[0] - mn[0]) / 2.0
    m = Mesh()
    # Embase cylindrique + dôme lumineux
    m.extend(cylinder_z(0.0, 0.0, mn[2], mn[2] + 0.06, r, n=16))
    m.extend(cylinder_z(0.0, 0.0, mn[2] + 0.06, mx[2], r * 0.72, n=16))
    return m


BUILDERS = {
    "SM_SI_Archi_Elec_Panel_01": elec_panel,
    "SM_SI_Archi_Halden_Bench_01": halden_bench,
    "SM_SI_Archi_Halden_LabCase_RF3_01": halden_labcase_rf3,
    "SM_SI_Archi_Vertical_Greenhouse_01": vertical_greenhouse,
    "SM_SI_Archi_Conduit_Bridge_01": conduit_bridge,
    "SM_SI_Dress_Elec_Node_01": elec_node,
    "SM_SI_Dress_Lock_Relay_01": lock_relay,
    "SM_SI_Dress_Battery_Pack_01": battery_pack,
    "SM_SI_Dress_Warning_Beacon_01": warning_beacon,

    "SM_SI_Archi_Galley_Counter_01": galley_counter,
    "SM_SI_Archi_Crew_Table_01": crew_table,
    "SM_SI_Archi_MiniGreenhouse_01": mini_greenhouse,
    "SM_SI_Dress_Coffee_Dispenser_01": coffee_dispenser,
    "SM_SI_Dress_Coffee_Cup_RF2_01": coffee_cup,
    "SM_SI_Dress_Coffee_Puddle_01": coffee_puddle,
    "SM_SI_Dress_Crew_Bench_01": crew_bench,

    "SM_SI_Struct_Floor_Panel_1m_01": floor_panel,
    "SM_SI_Struct_Grate_Panel_1m_01": grate_panel,
    "SM_SI_Struct_Bulkhead_Panel_1m_01": bulkhead,
    "SM_SI_Struct_Hatch_Ring_240_01": hatch_ring,
    "SM_SI_Struct_Airlock_Shell_240_01": airlock_shell,
    "SM_SI_Struct_Hatch_Outer_240_01": outer_hatch,
    "SM_SI_Archi_Cradle_Sample_01": cradle,
    "SM_SI_Archi_Handrail_IVA_50cm_01": handrail,
    "SM_SI_Archi_Handrail_IVA_25cm_01": handrail,
    "SM_SI_Archi_Wall_Panel_Quilted_01": quilted_panel,
    "SM_SI_Archi_Wall_Panel_Wood_01": wood_panel,
    "SM_SI_Archi_Rack_Bromo_01": rack,
    "SM_SI_Archi_Cable_Tray_1m_01": cable_tray,
    "SM_SI_Dress_SamplePod_01": sample_pod,
    "SM_SI_Dress_BioPlant_Jar_01": bio_jar,
    "SM_SI_Dress_LabConsole_Halden_01": console,
    "SM_SI_Dress_HaldenCrate_01": crates,
    "SM_SI_Dress_Pip_Niche_01": pip_niche,
    "SM_SI_Dress_Indicator_Lamp_01": lamp,
    "SM_SI_Dress_Strap_01": strap,
    "SM_SI_Dress_Cable_Loop_01": cable_loop,
}


# ---------------------------------------------------------------- transforms
def rot_matrix(rx, ry, rz):
    """R = Rz·Ry·Rx, angles en degrés (même convention que blueprint_check.py)."""
    ax, ay, az = map(math.radians, (rx, ry, rz))
    cx, sx, cy, sy, cz, sz = math.cos(ax), math.sin(ax), math.cos(ay), math.sin(ay), math.cos(az), math.sin(az)
    rxm = [[1, 0, 0], [0, cx, -sx], [0, sx, cx]]
    rym = [[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]
    rzm = [[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]

    def mul(a, b):
        return [[sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)] for i in range(3)]
    return mul(rzm, mul(rym, rxm))


def apply(r, v):
    return [sum(r[i][k] * v[k] for k in range(3)) for i in range(3)]


def fmt(x):
    s = "%.5f" % x
    s = s.rstrip("0").rstrip(".")
    return "0" if s in ("-0", "") else s


def write_mtl(path, names):
    lines = ["# Station Invaders — matériaux greybox du Tableau 3"]
    for key in names:
        name, (r, g, b) = MATERIALS[key]
        lines += ["", "newmtl " + name, "Ka 0.100 0.100 0.100",
                  "Kd %s %s %s" % (fmt(r), fmt(g), fmt(b)),
                  "Ks 0.050 0.050 0.050", "Ns 16", "d 1.0", "illum 2"]
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")


def to_unity(p):
    return (p[0], p[2], -p[1])


def write_obj(path, mtllib, objects, unity=False):
    """objects : liste de (nom_objet, groupe, matériau, Mesh, transformer)."""
    lines = ["# Station Invaders — greybox modulaire du Tableau 3",
             "# mètres, " + ("Y-up (Unity) : (x, y, z) Z-up devient (x, z, -y)" if unity else "Z-up (repère du blueprint grok.level.blueprint/1)"),
             "mtllib " + mtllib]
    base = 1
    for oname, group, mat, mesh, xf in objects:
        lines.append("o " + oname)
        lines.append("g " + group)
        lines.append("usemtl " + mat)
        for p in mesh.v:
            q = xf(p) if xf else p
            if unity:
                q = to_unity(q)
            lines.append("v %s %s %s" % (fmt(q[0]), fmt(q[1]), fmt(q[2])))
        for fc in mesh.f:
            idx = list(reversed(fc)) if unity else fc
            lines.append("f " + " ".join(str(i + base) for i in idx))
        base += len(mesh.v)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")


# ---------------------------------------------------------------- vérification
def close(a, b, tol=1e-5):
    return all(abs(a[k] - b[k]) <= tol for k in range(3))


def world_points(mesh, piece):
    r = rot_matrix(*piece.get("rot", [0, 0, 0]))
    out = []
    for p in mesh.v:
        w = apply(r, p)
        out.append([w[k] + piece["pos"][k] for k in range(3)])
    return out


def aabb_of(points):
    return ([min(p[k] for p in points) for k in range(3)], [max(p[k] for p in points) for k in range(3)])


def overlap_depth(a, b):
    return min(min(a[1][k], b[1][k]) - max(a[0][k], b[0][k]) for k in range(3))


def main(argv):
    unity = "--unity-y-up" in argv
    if any(a not in ("--unity-y-up",) for a in argv):
        print(__doc__)
        return 2
    bp = json.load(open(BLUEPRINT, encoding="utf-8"))
    kit = json.load(open(CATALOGUE, encoding="utf-8"))
    cat = {p["prefab"]: p for p in kit["pieces"]}
    os.makedirs(PIECES, exist_ok=True)

    meshes = {}
    for prefab in sorted(cat):
        if prefab not in BUILDERS:
            print("prefab sans constructeur greybox :", prefab)
            return 1
        meshes[prefab] = BUILDERS[prefab](cat[prefab])
    gauge = glue_gauge()

    # Pièces
    for prefab, mesh in meshes.items():
        layer = cat[prefab]["layer"]
        mat = MATERIALS[layer][0]
        write_mtl(os.path.join(PIECES, prefab + ".mtl"), [layer])
        write_obj(os.path.join(PIECES, prefab + ".obj"), prefab + ".mtl",
                  [(prefab, prefab, mat, mesh, None)])
    write_mtl(os.path.join(PIECES, GAUGE + ".mtl"), ["gauge"])
    write_obj(os.path.join(PIECES, GAUGE + ".obj"), GAUGE + ".mtl",
              [(GAUGE, GAUGE, MATERIALS["gauge"][0], gauge, None)])

    # Scène assemblée
    placed = []
    for piece in bp["pieces"]:
        mesh = meshes[piece["prefab"]]
        r = rot_matrix(*piece.get("rot", [0, 0, 0]))
        pos = piece["pos"]

        def xf(p, r=r, pos=pos):
            w = apply(r, p)
            return tuple(w[k] + pos[k] for k in range(3))
        name = piece["id"] + "__" + piece["prefab"]
        placed.append((name, name, MATERIALS[cat[piece["prefab"]]["layer"]][0], mesh, xf))
    layers_used = ["structural", "architectural", "dressing"]
    write_mtl(os.path.join(OUT, "tableau-03-assembled.mtl"), layers_used)
    write_obj(os.path.join(OUT, "tableau-03-assembled.obj"), "tableau-03-assembled.mtl", placed)

    if unity:
        udir = os.path.join(OUT, "unity_y_up")
        os.makedirs(os.path.join(udir, "pieces"), exist_ok=True)
        for prefab, mesh in list(meshes.items()) + [(GAUGE, gauge)]:
            layer = "gauge" if prefab == GAUGE else cat[prefab]["layer"]
            write_mtl(os.path.join(udir, "pieces", prefab + ".mtl"), [layer])
            write_obj(os.path.join(udir, "pieces", prefab + ".obj"), prefab + ".mtl",
                      [(prefab, prefab, MATERIALS[layer][0], mesh, None)], unity=True)
        write_mtl(os.path.join(udir, "tableau-03-assembled.mtl"), layers_used)
        write_obj(os.path.join(udir, "tableau-03-assembled.obj"), "tableau-03-assembled.mtl", placed, unity=True)

    report = verify(bp, cat, meshes, gauge)
    with open(os.path.join(OUT, "greybox-report.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(report, f, ensure_ascii=False, indent=2)
        f.write("\n")
    print("greybox", report["status"], "—", report["pieces"]["count"], "prefabs,",
          report["instances"]["count"], "instances,", report["triangles"]["assembled"], "triangles")
    for e in report["errors"]:
        print("  ERREUR :", e)
    return 0 if report["status"] == "PASS" else 1


def verify(bp, cat, meshes, gauge):
    errors = []
    pieces = []
    for prefab in sorted(meshes):
        mesh = meshes[prefab]
        mn, mx = mesh.bbox()
        fmn, fmx = cat[prefab]["footprint"]["min"], cat[prefab]["footprint"]["max"]
        ok = close(mn, fmn) and close(mx, fmx)
        if not ok:
            errors.append("boîte englobante hors catalogue : " + prefab)
        tris = mesh.triangles()
        budget = cat[prefab].get("tris_budget")
        if budget is not None and tris > budget:
            errors.append("budget triangles dépassé : %s (%d > %d)" % (prefab, tris, budget))
        pieces.append({
            "prefab": prefab,
            "file": "pieces/" + prefab + ".obj",
            "triangles": tris,
            "tris_budget": budget,
            "bbox_min": [round(c, 5) for c in mn],
            "bbox_max": [round(c, 5) for c in mx],
            "catalogue_min": fmn,
            "catalogue_max": fmx,
            "bbox_matches_catalogue": ok,
        })

    # Instances : boîtes monde des sommets générés, comparées à l'emprise catalogue transformée.
    inst = []
    boxes = {}
    world = {}
    for piece in bp["pieces"]:
        mesh = meshes[piece["prefab"]]
        pts = world_points(mesh, piece)
        mn, mx = aabb_of(pts)
        r = rot_matrix(*piece.get("rot", [0, 0, 0]))
        fmn, fmx = cat[piece["prefab"]]["footprint"]["min"], cat[piece["prefab"]]["footprint"]["max"]
        corners = []
        for x in (fmn[0], fmx[0]):
            for y in (fmn[1], fmx[1]):
                for z in (fmn[2], fmx[2]):
                    w = apply(r, [x, y, z])
                    corners.append([w[k] + piece["pos"][k] for k in range(3)])
        cmn, cmx = aabb_of(corners)
        ok = close(mn, cmn) and close(mx, cmx)
        if not ok:
            errors.append("instance hors emprise transformée : " + piece["id"])
        boxes[piece["id"]] = (mn, mx)
        world[piece["id"]] = (piece, pts)
        inst.append({"id": piece["id"], "prefab": piece["prefab"], "group": piece["id"] + "__" + piece["prefab"],
                     "bbox_matches_catalogue": ok})

    # Chevauchements : même règle que blueprint_check.py (contact ≤ 5 mm toléré,
    # pièces creuses ignorées car leur boîte contient leur vide).
    by_id = {p["id"]: p for p in bp["pieces"]}
    ids = sorted(boxes)
    overlaps = []
    for i in range(len(ids)):
        for j in range(i + 1, len(ids)):
            a, b = ids[i], ids[j]
            d = overlap_depth(boxes[a], boxes[b])
            if d > 0.005 + 1e-9:
                if any(cat[by_id[x]["prefab"]].get("hollow") for x in (a, b)):
                    continue
                overlaps.append({"a": a, "b": b, "depth_m": round(d, 5)})
    if overlaps:
        errors.append("%d chevauchement(s)" % len(overlaps))

    assembled_tris = sum(meshes[p["prefab"]].triangles() for p in bp["pieces"])
    budget_total = bp["budgets"]["tris_total"]
    if assembled_tris > budget_total:
        errors.append("budget triangles de la zone dépassé")

    # Gabarit de la glue
    gmn, gmx = gauge.bbox()
    g_diam = max(gmx[0] - gmn[0], gmx[1] - gmn[1])
    g_h = gmx[2] - gmn[2]
    player = bp["player"]
    gauge_ok = abs(g_diam - player["size"]) < 1e-6 and abs(g_h - player["squeeze_min"]) < 1e-6
    if not gauge_ok:
        errors.append("gabarit de la glue hors cote")

    # Dégagement sous les poignées IVA posées au sol, mesuré sur les sommets générés.
    rails = []
    passages = {q["id"]: q for q in bp.get("annotations", {}).get("passages", [])}
    for pid in ("T3_rail_floor_W", "T3_rail_floor_E"):
        piece, pts = world[pid]
        mesh = meshes[piece["prefab"]]
        r = rot_matrix(*piece.get("rot", [0, 0, 0]))
        up = apply(r, [0, 0, 1])
        bar = [pts[i] for i, t in enumerate(mesh.tags) if t == "bar"]
        underside = min(p[2] for p in bar)
        # Surface d'appui : dessus le plus haut des pièces sous la poignée, au droit de son centre.
        support = None
        support_id = None
        cx, cy = piece["pos"][0], piece["pos"][1]
        for sid, (smn, smx) in boxes.items():
            if sid == pid or "Handrail_IVA" in by_id[sid]["prefab"] or cat[by_id[sid]["prefab"]].get("hollow"):
                continue
            if smn[0] - EPS <= cx <= smx[0] + EPS and smn[1] - EPS <= cy <= smx[1] + EPS and smx[2] <= underside + EPS and smn[2] < underside:
                if support is None or smx[2] > support:
                    support, support_id = smx[2], sid
        gap = underside - support
        # Portée libre entre les pieds, le long de l'axe de la barre.
        feet = [pts[i] for i, t in enumerate(mesh.tags) if t == "foot"]
        axis = 0 if abs(apply(r, [1, 0, 0])[0]) > 0.5 else 1
        # Les pieds occupent les deux bouts ; la portée libre est entre leurs faces intérieures.
        coords = sorted(p[axis] for p in feet)
        mid = (coords[0] + coords[-1]) / 2
        inner_low = max(c for c in coords if c < mid)
        inner_high = min(c for c in coords if c > mid)
        span = inner_high - inner_low
        passage = "sous_poignee_W" if pid.endswith("_W") else "sous_poignee_E"
        declared = passages.get(passage, {}).get("clearance")
        flat_fits = g_h <= gap + 1e-9
        full_fits = player["size"] <= gap + 1e-9
        diam_fits = g_diam <= span + 1e-9
        ok = (abs(up[2] - 1) < 1e-6 and flat_fits and not full_fits and diam_fits
              and declared is not None and abs(gap - declared) < 1e-6)
        if not ok:
            errors.append("dégagement sous la poignée non conforme : " + pid)
        rails.append({
            "instance": pid,
            "passage": passage,
            "support": support_id,
            "underside_z_m": round(underside, 5),
            "support_top_z_m": round(support, 5),
            "clearance_m": round(gap, 5),
            "declared_clearance_m": declared,
            "free_span_between_feet_m": round(span, 5),
            "flattened_gauge_height_m": round(g_h, 5),
            "flattened_gauge_fits": flat_fits,
            "full_glue_height_m": player["size"],
            "full_glue_fits_without_flattening": full_fits,
            "gauge_diameter_fits_between_feet": diam_fits,
            "ok": ok,
        })

    groups = len(bp["pieces"])
    return {
        "tool": "build_greybox",
        "project": "Station Invaders",
        "tableau": bp["tableau"]["id"] + " — " + bp["tableau"]["titre"],
        "status": "FAIL" if errors else "PASS",
        "units": "m",
        "axes": "z-up",
        "pieces": {
            "count": len(meshes),
            "gauge": "pieces/" + GAUGE + ".obj",
            "items": pieces,
            "all_bboxes_match_catalogue": all(p["bbox_matches_catalogue"] for p in pieces),
        },
        "instances": {
            "count": len(inst),
            "expected": len(bp["pieces"]),
            "groups": groups,
            "all_bboxes_match_catalogue": all(i["bbox_matches_catalogue"] for i in inst),
        },
        "triangles": {
            "assembled": assembled_tris,
            "zone_budget": budget_total,
            "within_budget": assembled_tris <= budget_total,
            "pieces_within_prefab_budget": all(p["tris_budget"] is None or p["triangles"] <= p["tris_budget"] for p in pieces),
        },
        "overlaps": {"count": len(overlaps), "rule": "boîtes englobantes monde, contact <= 5 mm toléré, pièces creuses ignorées (même règle que blueprint_check.py)", "items": overlaps},
        "glue_gauge": {
            "file": "pieces/" + GAUGE + ".obj",
            "diameter_m": round(g_diam, 5),
            "flattened_height_m": round(g_h, 5),
            "matches_player": gauge_ok,
        },
        "iva_handrail_clearance": rails,
        "errors": errors,
    }


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
