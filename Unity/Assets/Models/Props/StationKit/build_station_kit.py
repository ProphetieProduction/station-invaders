# Station Invaders - kit de props 3D vie et science Terminus 2049 (T-000814)
# Script Blender reproductible, headless :
#   blender -b --factory-startup -P build_station_kit.py
# Produit dans ce dossier : StationKit.blend, StationKit.glb, StationKit.fbx,
# un .glb et un .fbx par prop, textures/*.png, stationkit_planche.png, stationkit_mesures.json.
import bpy
import bmesh
import math
import os
import json
import numpy as np
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
TEX = os.path.join(HERE, "textures")
os.makedirs(TEX, exist_ok=True)

ROOT = "StationKit"
PROPS = ["Prop_CoffeeStation", "Prop_CoffeePuddle", "Prop_BioPlant", "Prop_HaldenCrate",
         "Prop_CardTable", "Prop_LabConsole", "Prop_ElecNode"]

# Palette (sRGB lineaire approximatif depuis les hex du level design v3), +10 % saturation applique ensuite.
def hexlin(h):
    out = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255.0
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return np.array(out, np.float32)

def sat(c, k=1.10):
    l = float(c @ np.array([0.2126, 0.7152, 0.0722], np.float32))
    return np.clip(l + (c - l) * k, 0, 1).astype(np.float32)

PAL = {
    "enamel": sat(hexlin("A93926")),
    "graphite": sat(hexlin("33302D")),
    "steel": sat(hexlin("C8C5BD")),
    "rubber": sat(hexlin("272624")),
    "ivory": sat(hexlin("DED6C4")),
    "signal": sat(hexlin("D74724")),
    "coffee": sat(hexlin("5A2E14")),
    "leaf": sat(hexlin("4F8A3A")),
    "leaf2": sat(hexlin("7FB05A")),
    "soil": sat(hexlin("3B2A1C")),
    "mint": sat(hexlin("9FE8CF")),
    "amber": sat(hexlin("FFB347")),
    "chrome": sat(hexlin("E6E3DC")),
    "card": sat(hexlin("EFE8D8")),
    "kraft": sat(hexlin("B89A6A")),
    "screen": sat(hexlin("1B2A2C")),
    "strap": sat(hexlin("3A3630")),
}
# metal, rough par tuile
TILES = ["enamel", "graphite", "steel", "rubber", "ivory", "signal", "coffee", "leaf",
         "soil", "card", "kraft", "mint", "chrome", "amber", "screen", "strap"]
TILE_MR = {
    "enamel": (0.15, 0.36), "graphite": (0.40, 0.44), "steel": (0.85, 0.30), "rubber": (0.0, 0.70),
    "ivory": (0.10, 0.40), "signal": (0.20, 0.30), "coffee": (0.0, 0.12), "leaf": (0.0, 0.45),
    "soil": (0.0, 0.85), "card": (0.0, 0.55), "kraft": (0.0, 0.75), "mint": (0.0, 0.30),
    "chrome": (1.0, 0.08), "amber": (0.0, 0.30), "screen": (0.2, 0.15), "strap": (0.0, 0.80),
}
TI = {n: i for i, n in enumerate(TILES)}

# ---------------------------------------------------------------- scene
def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    try:
        bpy.context.preferences.filepaths.save_version = 0
    except Exception:
        pass
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    sc.unit_settings.scale_length = 1.0
    sc.unit_settings.length_unit = 'METERS'
    return sc

def new_coll(name, parent=None):
    c = bpy.data.collections.new(name)
    (parent or bpy.context.scene.collection).children.link(c)
    return c

def set_input(node, names, value):
    for n in names:
        if n in node.inputs:
            node.inputs[n].default_value = value
            return True
    return False

# ---------------------------------------------------------------- textures
def hsh(i, j, seed):
    i = np.asarray(i, np.int64); j = np.asarray(j, np.int64)
    n = (i * 374761393 + j * 668265263 + seed * 2246822519) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    n ^= n >> 16
    return ((n & 0xFFFF) / 65535.0).astype(np.float32)

def vnoise(u, v, fx, fy, seed):
    x, y = u * fx, v * fy
    i, j = np.floor(x), np.floor(y)
    ax, ay = x - i, y - j
    ax = ax * ax * (3 - 2 * ax); ay = ay * ay * (3 - 2 * ay)
    i = i.astype(np.int64); j = j.astype(np.int64)
    a = hsh(i % fx, j % fy, seed); b = hsh((i + 1) % fx, j % fy, seed)
    c = hsh(i % fx, (j + 1) % fy, seed); d = hsh((i + 1) % fx, (j + 1) % fy, seed)
    return (a * (1 - ax) + b * ax) * (1 - ay) + (c * (1 - ax) + d * ax) * ay

def fbm(u, v, f, seed, octaves=4):
    s = np.zeros_like(u); amp = 1.0; tot = 0.0
    for o in range(octaves):
        s += amp * vnoise(u, v, f * 2 ** o, f * 2 ** o, seed + o * 17)
        tot += amp; amp *= 0.5
    return s / tot

def save_img(name, arr, non_color):
    h, w = arr.shape[:2]
    img = bpy.data.images.new(name, w, h, alpha=False, float_buffer=False)
    if non_color:
        img.colorspace_settings.name = 'Non-Color'
    rgba = np.ones((h, w, 4), np.float32)
    rgba[:, :, :3] = np.clip(arr, 0, 1)
    if not non_color:
        rgb = rgba[:, :, :3]
        rgb[:] = np.where(rgb <= .0031308, 12.92 * rgb, 1.055 * np.power(rgb, 1 / 2.4) - 0.055)
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = os.path.join(TEX, name + ".png")
    img.file_format = 'PNG'
    img.save()
    return img

# police 5x7 en blocs, pour les plaques d'equipement seulement (noms autorises)
FONT = {
 "A": ["01110","10001","10001","11111","10001","10001","10001"],
 "B": ["11110","10001","10001","11110","10001","10001","11110"],
 "C": ["01110","10001","10000","10000","10000","10001","01110"],
 "D": ["11110","10001","10001","10001","10001","10001","11110"],
 "E": ["11111","10000","10000","11110","10000","10000","11111"],
 "H": ["10001","10001","10001","11111","10001","10001","10001"],
 "I": ["01110","00100","00100","00100","00100","00100","01110"],
 "L": ["10000","10000","10000","10000","10000","10000","11111"],
 "M": ["10001","11011","10101","10101","10001","10001","10001"],
 "N": ["10001","11001","10101","10011","10001","10001","10001"],
 "O": ["01110","10001","10001","10001","10001","10001","01110"],
 "R": ["11110","10001","10001","11110","10100","10010","10001"],
 "S": ["01111","10000","10000","01110","00001","00001","11110"],
 "T": ["11111","00100","00100","00100","00100","00100","00100"],
 "U": ["10001","10001","10001","10001","10001","10001","01110"],
 "F": ["11111","10000","10000","11110","10000","10000","10000"],
 "G": ["01110","10001","10000","10111","10001","10001","01111"],
 "J": ["00111","00010","00010","00010","00010","10010","01100"],
 "K": ["10001","10010","10100","11000","10100","10010","10001"],
 "P": ["11110","10001","10001","11110","10000","10000","10000"],
 "Q": ["01110","10001","10001","10001","10101","10010","01101"],
 "V": ["10001","10001","10001","10001","10001","01010","00100"],
 "W": ["10001","10001","10001","10101","10101","11011","10001"],
 "X": ["10001","10001","01010","00100","01010","10001","10001"],
 "Y": ["10001","10001","01010","00100","00100","00100","00100"],
 "Z": ["11111","00001","00010","00100","01000","10000","11111"],
 ".": ["00000","00000","00000","00000","00000","00110","00110"],
 "0": ["01110","10001","10011","10101","11001","10001","01110"],
 "1": ["00100","01100","00100","00100","00100","00100","01110"],
 "2": ["01110","10001","00001","00010","00100","01000","11111"],
 "3": ["11110","00001","00001","01110","00001","00001","11110"],
 "4": ["00010","00110","01010","10010","11111","00010","00010"],
 "5": ["11111","10000","11110","00001","00001","10001","01110"],
 "6": ["01110","10000","10000","11110","10001","10001","01110"],
 "7": ["11111","00001","00010","00100","01000","01000","01000"],
 "8": ["01110","10001","10001","01110","10001","10001","01110"],
 "9": ["01110","10001","10001","01111","00001","00001","01110"],
 "-": ["00000","00000","00000","11111","00000","00000","00000"],
 " ": ["00000"] * 7,
}

def text_mask(text, h, w, scale, cx, cy, vertical=False):
    """masque booleen (h,w) ; cx, cy en pixels depuis le bas-gauche."""
    m = np.zeros((h, w), bool)
    cols = len(text) * 6 - 1
    if not vertical:
        x0 = int(cx - cols * scale / 2); y0 = int(cy - 7 * scale / 2)
    else:
        x0 = int(cx - 7 * scale / 2); y0 = int(cy - cols * scale / 2)
    for k, ch in enumerate(text):
        g = FONT.get(ch, FONT[" "])
        for r in range(7):
            for c in range(5):
                if g[r][c] == "1":
                    if not vertical:
                        px = x0 + (k * 6 + c) * scale
                        py = y0 + (6 - r) * scale
                        m[max(py, 0):py + scale, max(px, 0):px + scale] = True
                    else:
                        # texte vertical lu de bas en haut
                        px = x0 + r * scale
                        py = y0 + (k * 6 + (4 - c)) * scale
                        m[max(py, 0):py + scale, max(px, 0):px + scale] = True
    return m

ATLAS = 1024
TS = ATLAS // 4  # 256

def tile_origin(tile):
    return (tile % 4) * TS, (tile // 4) * TS  # x, y (y depuis le bas)

def make_textures():
    base = np.zeros((ATLAS, ATLAS, 3), np.float32)
    orm = np.zeros((ATLAS, ATLAS, 3), np.float32)
    emis = np.zeros((ATLAS, ATLAS, 3), np.float32)
    height = np.zeros((ATLAS, ATLAS), np.float32)
    yy, xx = np.mgrid[0:TS, 0:TS].astype(np.float32)
    u = (xx + 0.5) / TS; v = (yy + 0.5) / TS
    for name in TILES:
        t = TI[name]
        ox, oy = tile_origin(t)
        col = PAL[name].copy()
        n = fbm(u, v, 8, 11 + t)
        fine = fbm(u, v, 64, 31 + t, 2)
        hgt = np.zeros((TS, TS), np.float32)
        c = np.ones((TS, TS, 3), np.float32) * col
        metal, rough = TILE_MR[name]
        rr = np.full((TS, TS), rough, np.float32)
        if name in ("enamel", "ivory", "signal"):
            c *= (0.94 + 0.10 * n)[:, :, None]
            hgt += 0.15 * fine
            # eclats d'email : petites rayures plus sombres
            scr = (vnoise(u, v, 64, 4, 5 + t) > 0.86).astype(np.float32)
            c *= (1 - 0.12 * scr)[:, :, None]
        elif name == "graphite":
            c *= (0.85 + 0.3 * n)[:, :, None]
            hgt += 0.25 * fine
        elif name in ("steel", "chrome"):
            brush = vnoise(u, v, 128, 3, 7 + t)
            c *= (0.90 + 0.16 * brush)[:, :, None]
            rr += 0.06 * (brush - 0.5)
            hgt += 0.35 * (brush - 0.5)
        elif name in ("rubber", "strap"):
            c *= (0.8 + 0.4 * fine)[:, :, None]
            hgt += 0.3 * fine
        elif name == "coffee":
            c *= (0.75 + 0.5 * n)[:, :, None]
            hgt += 0.2 * n
        elif name == "leaf":
            c = c * (0.8 + 0.35 * n)[:, :, None] + PAL["leaf2"] * (0.25 * (n > 0.55))[:, :, None]
            veins = np.abs(np.sin(u * math.pi * 6 + v * 3)) ** 12
            c *= (1 + 0.25 * veins)[:, :, None]
            hgt += 0.4 * veins + 0.1 * fine
        elif name == "soil":
            c *= (0.6 + 0.8 * fine)[:, :, None]
            hgt += 0.6 * fine
        elif name == "kraft":
            c *= (0.85 + 0.3 * n)[:, :, None]
            hgt += 0.2 * fine
        elif name == "card":
            c *= (0.97 + 0.05 * fine)[:, :, None]
        elif name in ("mint", "amber"):
            c *= (0.9 + 0.2 * n)[:, :, None]
            emis[oy:oy + TS, ox:ox + TS] = c
        elif name == "screen":
            # console de labo : grille et traces de courbes abstraites, sans texte
            grid = ((np.abs((u * 12) % 1 - 0.5) > 0.47) | (np.abs((v * 8) % 1 - 0.5) > 0.46)).astype(np.float32)
            curve1 = np.exp(-((v - (0.55 + 0.18 * np.sin(u * 14) + 0.06 * np.sin(u * 41))) ** 2) / 0.00025)
            curve2 = np.exp(-((v - (0.35 + 0.10 * np.sin(u * 7 + 1.3))) ** 2) / 0.0002)
            glow = PAL["mint"] * np.clip(curve1, 0, 1)[:, :, None] + PAL["amber"] * np.clip(curve2, 0, 1)[:, :, None]
            glow += PAL["mint"] * 0.12 * grid[:, :, None]
            c = c + glow * 0.6
            emis[oy:oy + TS, ox:ox + TS] = glow
            # barres de niveau a droite
        base[oy:oy + TS, ox:ox + TS] = c
        orm[oy:oy + TS, ox:ox + TS, 0] = 1.0
        orm[oy:oy + TS, ox:ox + TS, 1] = rr
        orm[oy:oy + TS, ox:ox + TS, 2] = metal
        height[oy:oy + TS, ox:ox + TS] = hgt

    # cartes a jouer : symboles maison (goutte aqua-menthe, anneau, losange, feuille), aucun jeu de cartes commercial
    ox, oy = tile_origin(TI["card"])
    cu, cv = u, v
    ink_dark = PAL["graphite"]; ink_red = PAL["enamel"]
    def put(mask, color):
        reg = base[oy:oy + TS, ox:ox + TS]
        reg[mask] = color
    border = (cu < 0.06) | (cu > 0.94) | (cv < 0.045) | (cv > 0.955)
    inner = (np.abs(cu - 0.5) < 0.41) & (np.abs(cv - 0.5) < 0.43)
    edge = ((np.abs(cu - 0.5) > 0.40) | (np.abs(cv - 0.5) > 0.42)) & inner
    put(border, PAL["ivory"] * 0.92)
    put(edge, ink_dark * 1.2)

    def drop(cx, cy, s):
        dx = (cu - cx) / s; dy = (cv - cy) / s
        body = dx * dx + (dy + 0.25) ** 2 < 0.42 ** 2
        tip = (np.abs(dx) < (0.55 - dy) * 0.55) & (dy > 0.0) & (dy < 0.62)
        return body | tip
    def ring(cx, cy, s):
        d = np.sqrt(((cu - cx) / s) ** 2 + ((cv - cy) / s) ** 2)
        return (d < 0.5) & (d > 0.3)
    def diamond(cx, cy, s):
        return (np.abs(cu - cx) / s + np.abs(cv - cy) / s) < 0.55
    def leaf(cx, cy, s):
        dx = (cu - cx) / s; dy = (cv - cy) / s
        return (np.abs(dx) * 1.6 + np.abs(dy) * 0.9) < 0.55
    put(drop(0.5, 0.5, 0.42), PAL["mint"] * 0.8)
    put(drop(0.5, 0.5, 0.30), PAL["leaf"] * 0.9)
    for (cx, cy) in ((0.17, 0.84), (0.83, 0.16)):
        put(drop(cx, cy, 0.13), ink_red)
    # dos de carte range dans la moitie... non : une seule face par tuile ; le dos utilise la tuile strap + motif plus bas
    # plaque Halden : tuile kraft -> on garde kraft ; la plaque acier recoit le texte
    ox, oy = tile_origin(TI["steel"])
    # rien

    # normale depuis la hauteur
    gx = np.zeros_like(height); gy = np.zeros_like(height)
    gx[:, 1:-1] = height[:, 2:] - height[:, :-2]
    gy[1:-1, :] = height[2:, :] - height[:-2, :]
    st = 2.0
    nx, ny, nz = -gx * st, -gy * st, np.ones_like(height)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    nrm = np.stack([nx / ln, ny / ln, nz / ln], -1) * 0.5 + 0.5

    T = {
        "base": save_img("T_StationKit_BaseColor", base, False),
        "orm": save_img("T_StationKit_ORM", orm, True),
        "normal": save_img("T_StationKit_Normal", nrm, True),
        "emis": save_img("T_StationKit_Emission", emis, False),
    }
    return T

def tex_node(nt, img, loc):
    n = nt.nodes.new("ShaderNodeTexImage")
    n.image = img
    n.location = loc
    n.interpolation = 'Linear'
    return n

def make_materials(T):
    mats = {}
    # opaque atlas
    m = bpy.data.materials.new("M_StationKit_Atlas")
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes.get("Principled BSDF")
    tb = tex_node(nt, T["base"], (-800, 300))
    nt.links.new(tb.outputs["Color"], b.inputs["Base Color"])
    to = tex_node(nt, T["orm"], (-800, 0))
    sep = nt.nodes.new("ShaderNodeSeparateColor"); sep.location = (-500, 0)
    nt.links.new(to.outputs["Color"], sep.inputs["Color"])
    nt.links.new(sep.outputs["Green"], b.inputs["Roughness"])
    nt.links.new(sep.outputs["Blue"], b.inputs["Metallic"])
    tn = tex_node(nt, T["normal"], (-800, -300))
    nm = nt.nodes.new("ShaderNodeNormalMap"); nm.location = (-500, -300)
    nm.inputs["Strength"].default_value = 0.6
    nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    te = tex_node(nt, T["emis"], (-800, -600))
    if "Emission Color" in b.inputs:
        nt.links.new(te.outputs["Color"], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = 2.0
    mats["atlas"] = m

    g = bpy.data.materials.new("M_StationKit_Glass")
    g.use_nodes = True
    gb = g.node_tree.nodes.get("Principled BSDF")
    gb.inputs["Base Color"].default_value = (0.80, 0.90, 0.86, 1)
    gb.inputs["Roughness"].default_value = 0.05
    set_input(gb, ["Transmission Weight", "Transmission"], 1.0)
    gb.inputs["IOR"].default_value = 1.45
    set_input(gb, ["Alpha"], 0.22)
    try:
        g.surface_render_method = 'BLENDED'
    except Exception:
        pass
    try:
        g.blend_method = 'BLEND'
    except Exception:
        pass
    g.use_backface_culling = False
    mats["glass"] = g

    c = bpy.data.materials.new("M_StationKit_Coffee")
    c.use_nodes = True
    cb = c.node_tree.nodes.get("Principled BSDF")
    cb.inputs["Base Color"].default_value = tuple(PAL["coffee"]) + (1,)
    cb.inputs["Roughness"].default_value = 0.10
    set_input(cb, ["Coat Weight", "Clearcoat"], 0.6)
    mats["coffee"] = c

    p = bpy.data.materials.new("M_StationKit_PlantGlow")
    p.use_nodes = True
    pb = p.node_tree.nodes.get("Principled BSDF")
    pb.inputs["Base Color"].default_value = tuple(PAL["mint"]) + (1,)
    pb.inputs["Roughness"].default_value = 0.3
    set_input(pb, ["Emission Color", "Emission"], tuple(PAL["mint"] * 0.6 + PAL["amber"] * 0.4) + (1,))
    set_input(pb, ["Emission Strength"], 1.6)
    mats["glow"] = p
    return mats

# ---------------------------------------------------------------- geometrie
class Builder:
    """Accumule la geometrie d'un objet. Chaque face porte (slot, tuile)."""
    def __init__(self):
        self.bm = bmesh.new()
        self.tags = {}  # face -> (slot, tile, decal or None)

    def _tag(self, faces, slot, tile):
        for f in faces:
            self.tags[f] = (slot, tile)

    def box(self, center, size, tile, slot=0, bevel=0.0, rot=None, seg=1):
        res = bmesh.ops.create_cube(self.bm, size=1.0)
        vs = res["verts"]
        R = rot if rot is not None else Matrix.Identity(3)
        c = Vector(center)
        for v in vs:
            v.co = c + R @ Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        if bevel > 0:
            es = list({e for v in vs for e in v.link_edges})
            bmesh.ops.bevel(self.bm, geom=es, offset=bevel, segments=seg, affect='EDGES', profile=0.7)
        live = [v for v in vs if v.is_valid]
        fs = list({f for v in live for f in v.link_faces})
        if bevel > 0:
            # faces de biseau : voisines des faces d'origine par une arete
            extra = set()
            for f in fs:
                for e in f.edges:
                    for g in e.link_faces:
                        extra.add(g)
            fs = list(set(fs) | extra)
        self._tag(fs, slot, tile)
        return fs

    def cyl(self, center, r, h, tile, axis='Z', seg=16, slot=0, r2=None, caps=True, rot=None):
        r2 = r if r2 is None else r2
        res = bmesh.ops.create_cone(self.bm, cap_ends=caps, cap_tris=False, segments=seg,
                                    radius1=r, radius2=r2, depth=h)
        vs = res["verts"]
        M = {'Z': Matrix.Identity(3),
             'Y': Matrix.Rotation(math.pi / 2, 3, 'X'),
             'X': Matrix.Rotation(math.pi / 2, 3, 'Y')}[axis]
        if rot is not None:
            M = rot @ M
        c = Vector(center)
        for v in vs:
            v.co = c + M @ v.co
        fs = list({f for v in vs for f in v.link_faces})
        self._tag(fs, slot, tile)
        return fs

    def lathe(self, profile, seg, tile, center=(0, 0, 0), slot=0, cap_bottom=False, cap_top=False):
        c = Vector(center)
        rings = []
        for r, z in profile:
            rings.append([self.bm.verts.new(c + Vector((r * math.cos(2 * math.pi * i / seg),
                                                        r * math.sin(2 * math.pi * i / seg), z))) for i in range(seg)])
        fs = []
        for k in range(len(rings) - 1):
            for i in range(seg):
                j = (i + 1) % seg
                fs.append(self.bm.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i])))
        if cap_bottom:
            cc = self.bm.verts.new(c + Vector((0, 0, profile[0][1])))
            for i in range(seg):
                fs.append(self.bm.faces.new((cc, rings[0][(i + 1) % seg], rings[0][i])))
        if cap_top:
            cc = self.bm.verts.new(c + Vector((0, 0, profile[-1][1])))
            for i in range(seg):
                fs.append(self.bm.faces.new((cc, rings[-1][i], rings[-1][(i + 1) % seg])))
        self._tag(fs, slot, tile)
        return fs

    def torus(self, center, R, r, tile, axis='Z', seg=20, sides=6, slot=0):
        M = {'Z': Matrix.Identity(3), 'Y': Matrix.Rotation(math.pi / 2, 3, 'X'),
             'X': Matrix.Rotation(math.pi / 2, 3, 'Y')}[axis]
        c = Vector(center)
        rings = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            ring = []
            for k in range(sides):
                b = 2 * math.pi * k / sides
                rr = R + r * math.cos(b)
                ring.append(self.bm.verts.new(c + M @ Vector((rr * math.cos(a), rr * math.sin(a), r * math.sin(b)))))
            rings.append(ring)
        fs = []
        for i in range(seg):
            i2 = (i + 1) % seg
            for k in range(sides):
                k2 = (k + 1) % sides
                fs.append(self.bm.faces.new((rings[i][k], rings[i2][k], rings[i2][k2], rings[i][k2])))
        self._tag(fs, slot, tile)
        return fs

    def sphere(self, center, radii, tile, seg=12, rings=6, slot=0, hemi=False, rot=None):
        res = bmesh.ops.create_uvsphere(self.bm, u_segments=seg, v_segments=rings, radius=1.0)
        vs = res["verts"]
        c = Vector(center)
        R = rot if rot is not None else Matrix.Identity(3)
        if hemi:
            low = [v for v in vs if v.co.z < -1e-4]
            bmesh.ops.delete(self.bm, geom=low, context='VERTS')
            vs = [v for v in vs if v.is_valid]
        for v in vs:
            v.co = c + R @ Vector((v.co.x * radii[0], v.co.y * radii[1], v.co.z * radii[2]))
        fs = list({f for v in vs if v.is_valid for f in v.link_faces})
        self._tag(fs, slot, tile)
        return fs

    def tube(self, points, r, tile, seg=8, slot=0):
        pts = [Vector(p) for p in points]
        rings = []
        for i, p in enumerate(pts):
            if i == 0:
                d = pts[1] - pts[0]
            elif i == len(pts) - 1:
                d = pts[-1] - pts[-2]
            else:
                d = pts[i + 1] - pts[i - 1]
            d.normalize()
            up = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))
            a = d.cross(up).normalized(); b = d.cross(a).normalized()
            rings.append([self.bm.verts.new(p + (a * math.cos(2 * math.pi * k / seg) + b * math.sin(2 * math.pi * k / seg)) * r) for k in range(seg)])
        fs = []
        for i in range(len(rings) - 1):
            for k in range(seg):
                k2 = (k + 1) % seg
                fs.append(self.bm.faces.new((rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k])))
        for ring, flip in ((rings[0], True), (rings[-1], False)):
            fs.append(self.bm.faces.new(tuple(reversed(ring)) if flip else tuple(ring)))
        self._tag(fs, slot, tile)
        return fs

    def leaf(self, base, direction, length, width, tile, bend=0.25, slot=0, segs=4):
        """feuille en lame pliee (double face non necessaire : coque fine fermee par 2 couches)."""
        b = Vector(base); d = Vector(direction).normalized()
        side = d.cross(Vector((0, 0, 1)))
        if side.length < 1e-4:
            side = Vector((1, 0, 0))
        side.normalize()
        up = side.cross(d).normalized()
        top_l, top_r, bot_l, bot_r = [], [], [], []
        for i in range(segs + 1):
            t = i / segs
            w = width * math.sin(math.pi * min(max(t, 0.02), 0.98)) ** 0.7 * (1 - 0.3 * t)
            p = b + d * (length * t) + up * (bend * length * math.sin(math.pi * t) - 0.35 * length * t * t)
            top_l.append(self.bm.verts.new(p + side * w))
            top_r.append(self.bm.verts.new(p - side * w))
        fs = []
        for i in range(segs):
            fs.append(self.bm.faces.new((top_l[i], top_r[i], top_r[i + 1], top_l[i + 1])))
        # dos legerement decale
        back = []
        for i in range(segs):
            f = fs[i]
            vs = [self.bm.verts.new(v.co - up * 0.0015) for v in f.verts]
            back.append(self.bm.faces.new(tuple(reversed(vs))))
        fs += back
        self._tag(fs, slot, tile)
        return fs

    def decal(self, center, normal, up, w, h, tile_uv, slot=0):
        """quad plat legerement decale, UV plein cadre (pour etiquettes / ecrans / cartes)."""
        n = Vector(normal).normalized(); u = Vector(up).normalized()
        r = u.cross(n).normalized()
        u = n.cross(r).normalized()
        c = Vector(center) + n * 0.0008
        vs = [self.bm.verts.new(c - r * w / 2 - u * h / 2), self.bm.verts.new(c + r * w / 2 - u * h / 2),
              self.bm.verts.new(c + r * w / 2 + u * h / 2), self.bm.verts.new(c - r * w / 2 + u * h / 2)]
        f = self.bm.faces.new(vs)
        self.tags[f] = (slot, None, tile_uv)
        return f

    def finish(self, name, coll, mats, origin=(0, 0, 0)):
        bm = self.bm
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        o = Vector(origin)
        for v in bm.verts:
            v.co -= o
        me = bpy.data.meshes.new(name + "_mesh")
        # etiquettes : garder l'ordre
        faces = list(bm.faces)
        bm.to_mesh(me)
        bm.faces.ensure_lookup_table()
        tags = []
        for f in bm.faces:
            tags.append(self.tags.get(f, (0, TI["graphite"], None)) if f not in self.tags else self.tags[f])
        # bmesh -> mesh conserve l'ordre des faces
        bm.free()
        order = ["atlas", "glass", "coffee", "glow"]
        for k in order:
            me.materials.append(mats[k])
        uv = me.uv_layers.new(name="UVMap")
        me.uv_layers.new(name="UV1_Lightmap")
        margin = 3.0 / TS
        for pi, poly in enumerate(me.polygons):
            tag = tags[pi] if pi < len(tags) else (0, 1, None)
            slot = tag[0]
            poly.material_index = slot
            n = poly.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            a, b = [i for i in range(3) if i != ax]
            cos = [me.vertices[me.loops[li].vertex_index].co for li in poly.loop_indices]
            if tag[1] is None:
                # decal : projeter sur son propre cadre
                xs = [c[a] for c in cos]; ys = [c[b] for c in cos]
                # choisir axes selon la normale du decal
            tile = tag[1]
            if tile is None:
                region = tag[2]  # (u0,v0,u1,v1)
                # parametrer par position dans le plan
                c0 = cos[0]
                e1 = (cos[1] - cos[0]).normalized()
                e2 = n.cross(e1) * -1
                loc = [((c - c0).dot(e1), (c - c0).dot(e2)) for c in cos]
                us = [p[0] for p in loc]; vs_ = [p[1] for p in loc]
                minu, maxu, minv, maxv = min(us), max(us), min(vs_), max(vs_)
                for li, p in zip(poly.loop_indices, loc):
                    fu = (p[0] - minu) / max(maxu - minu, 1e-9)
                    fv = (p[1] - minv) / max(maxv - minv, 1e-9)
                    fv = 1.0 - fv
                    uv.data[li].uv = (region[0] + fu * (region[2] - region[0]), region[1] + fv * (region[3] - region[1]))
                poly.use_smooth = False
                continue
            xs = [c[a] for c in cos]; ys = [c[b] for c in cos]
            minu, maxu, minv, maxv = min(xs), max(xs), min(ys), max(ys)
            du = max(maxu - minu, 1e-6); dv = max(maxv - minv, 1e-6)
            ox, oy = tile_origin(tile)
            for li, c in zip(poly.loop_indices, cos):
                fu = (c[a] - minu) / du; fv = (c[b] - minv) / dv
                uv.data[li].uv = ((ox + margin + fu * (TS - 2 * margin)) / ATLAS,
                                  (oy + margin + fv * (TS - 2 * margin)) / ATLAS)
            poly.use_smooth = False
        ob = bpy.data.objects.new(name, me)
        coll.objects.link(ob)
        return ob

def tile_region(tile, inset=0.0):
    ox, oy = tile_origin(tile)
    m = inset * TS
    return ((ox + m) / ATLAS, (oy + m) / ATLAS, (ox + TS - m) / ATLAS, (oy + TS - m) / ATLAS)


LABELS = {}

# ---------------------------------------------------------------- etiquettes (images dediees)
def make_label(name, w, h, text, bg, fg, sub=None, icon=True):
    img = np.ones((h, w, 3), np.float32) * bg
    yy, xx = np.mgrid[0:h, 0:w]
    border = (xx < 4) | (xx >= w - 4) | (yy < 4) | (yy >= h - 4)
    img[border] = bg * 0.55
    screws = [(12, 12), (w - 13, 12), (12, h - 13), (w - 13, h - 13)]
    for sx, sy in screws:
        img[(xx - sx) ** 2 + (yy - sy) ** 2 < 16] = bg * 0.45
    lines = text if isinstance(text, list) else [text]
    scale = max(2, int(min((w - 40) / (max(len(t) for t in lines) * 6), (h - 24) / (len(lines) * 9))))
    total = len(lines) * 9 * scale
    for k, t in enumerate(lines):
        cy = h / 2 + total / 2 - (k + 0.5) * 9 * scale
        img[text_mask(t, h, w, scale, w / 2 + (10 if icon else 0), cy)] = fg
    if icon:
        # pictogramme neutre : trois traits de mesure (instrument), aucune marque
        x0 = 18
        for k, L in enumerate((int(h * 0.45), int(h * 0.28), int(h * 0.36))):
            x = x0 + k * 7
            img[int(h / 2 - L / 2):int(h / 2 + L / 2), x:x + 3] = fg
    return save_img(name, img, False)

def make_cardback(name="T_StationKit_CardBack", s=256):
    yy, xx = np.mgrid[0:s, 0:s].astype(np.float32)
    u = (xx + .5) / s; v = (yy + .5) / s
    img = np.ones((s, s, 3), np.float32) * PAL["enamel"]
    border = (u < 0.06) | (u > 0.94) | (v < 0.045) | (v > 0.955)
    img[border] = PAL["card"]
    frame = ((np.abs(u - .5) > .40) | (np.abs(v - .5) > .42)) & ~border
    img[frame] = PAL["enamel"] * 0.8
    lat = (np.abs(((u + v) * 9) % 1 - .5) < .06) | (np.abs(((u - v) * 9) % 1 - .5) < .06)
    img[lat & ~border & ~frame] = PAL["enamel"] * 1.25 + PAL["ivory"] * 0.08
    d = np.sqrt((u - .5) ** 2 + (v - .5) ** 2)
    img[(d < .17) & (d > .13)] = PAL["ivory"]
    dx = (u - .5) / .2; dy = (v - .5) / .2
    drop = (dx * dx + (dy + .25) ** 2 < .42 ** 2) | ((np.abs(dx) < (0.55 - dy) * .55) & (dy > 0) & (dy < .62))
    img[drop & (d < .13)] = PAL["mint"]
    return save_img(name, img, False)

def simple_tex_mat(name, img, rough=0.45, metal=0.3):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    t = tex_node(m.node_tree, img, (-500, 200))
    m.node_tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    return m

# ---------------------------------------------------------------- props
def coffee_station(coll, mats, root):
    """Station a cafe murale du coin vie : corps, reservoir, bec, plateau, tasses, gobelet inox RF2."""
    B = Builder()
    # platine murale et corps
    B.box((0, 0.20, 0.36), (0.66, 0.05, 0.70), TI["ivory"], bevel=0.012)
    B.box((0, 0.02, 0.47), (0.56, 0.34, 0.50), TI["graphite"], bevel=0.02, seg=2)
    B.box((0, -0.155, 0.50), (0.50, 0.02, 0.40), TI["enamel"], bevel=0.01)
    # bandeau superieur acier
    B.box((0, 0.0, 0.735), (0.58, 0.36, 0.05), TI["steel"], bevel=0.012)
    # panneau de commandes
    for i in range(4):
        B.cyl((-0.15 + i * 0.07, -0.17, 0.655), 0.018, 0.012, TI["signal"] if i == 0 else TI["ivory"], axis='Y', seg=12)
    B.box((0.14, -0.168, 0.655), (0.10, 0.008, 0.035), TI["screen"])
    # bec verseur
    B.cyl((0, -0.20, 0.55), 0.045, 0.07, TI["steel"], seg=16)
    B.cyl((0, -0.20, 0.49), 0.016, 0.06, TI["graphite"], seg=12)
    # plateau egouttoir
    B.box((0, -0.16, 0.075), (0.56, 0.34, 0.035), TI["steel"], bevel=0.008)
    for i in range(9):
        B.box((-0.20 + i * 0.05, -0.16, 0.094), (0.018, 0.26, 0.004), TI["rubber"])
    B.box((0, 0.10, 0.04), (0.62, 0.24, 0.08), TI["graphite"], bevel=0.015)
    # reservoir lateral transparent avec cafe
    B.lathe([(0.085, 0.10), (0.095, 0.13), (0.095, 0.66), (0.085, 0.69)], 20, TI["steel"], center=(-0.40, 0.02, 0))
    B.lathe([(0.0, 0.13), (0.088, 0.13), (0.088, 0.46), (0.0, 0.46)], 20, TI["coffee"], center=(-0.40, 0.02, 0), slot=2)
    for z in (0.11, 0.675):
        B.cyl((-0.40, 0.02, z), 0.10, 0.035, TI["steel"], seg=20)
    B.box((-0.31, 0.02, 0.40), (0.10, 0.06, 0.05), TI["graphite"])
    # poignee / levier
    B.tube([(0.20, -0.17, 0.55), (0.24, -0.26, 0.50), (0.24, -0.27, 0.40)], 0.012, TI["rubber"], seg=8)
    # tasses a couvercle (~12 cm), posees sur le plateau
    def cup(x, y, band):
        B.lathe([(0.0, 0.0), (0.034, 0.0), (0.043, 0.105), (0.041, 0.112), (0.036, 0.112), (0.030, 0.012)], 20,
                TI["ivory"], center=(x, y, 0.093))
        B.lathe([(0.0375, 0.035), (0.0415, 0.035), (0.0425, 0.07), (0.0385, 0.07)], 20, band, center=(x, y, 0.093))
        B.cyl((x, y, 0.211), 0.046, 0.012, TI["graphite"], seg=20)
        B.box((x, y - 0.03, 0.219), (0.03, 0.012, 0.006), TI["graphite"])
    cup(-0.17, -0.17, TI["enamel"])
    cup(0.17, -0.15, TI["leaf"])
    cup(0.02, -0.25, TI["signal"])
    # gobelet inox RF2 (surface reflechissante) avec paille
    B.lathe([(0.0, 0), (0.035, 0), (0.039, 0.003), (0.039, 0.148), (0.037, 0.151), (0.035, 0.147), (0.035, 0.012)], 28,
            TI["chrome"], center=(0.40, -0.14, 0.0))
    B.cyl((0.40, -0.14, 0.132), 0.0348, 0.004, TI["coffee"], seg=24, slot=2)
    B.tube([(0.40, -0.14, 0.10), (0.415, -0.15, 0.20)], 0.005, TI["ivory"], seg=6)
    # petites gouttes sous le bec
    B.sphere((0, -0.20, 0.44), (0.008, 0.008, 0.012), TI["coffee"], seg=8, rings=5, slot=2)
    ob = B.finish("Prop_CoffeeStation_Mesh", coll, mats)
    return ob

def coffee_puddle(coll, mats, root):
    """Flaques / gouttes de cafe, ~0,08 a 0,15 m, a plat (sol) ; une variante en goutte bombee."""
    B = Builder()
    blobs = [(0, 0, 0.046, 0.032), (0.034, 0.012, 0.020, 0.015), (-0.040, -0.016, 0.012, 0.009),
             (0.050, 0.024, 0.006, 0.005), (-0.024, 0.024, 0.008, 0.006)]
    for x, y, rx, ry in blobs:
        B.sphere((x, y, 0.0006), (rx, ry, 0.0032), TI["coffee"], seg=20, rings=8, slot=2)
    for i in range(4):
        rr = 0.0045 - i * 0.0007
        B.sphere((-0.056 - i * 0.012, 0.010 + i * 0.004, 0.0004), (rr, rr, 0.0016), TI["coffee"], seg=10, rings=6, slot=2)
    # goutte en apesanteur posee a cote
    B.sphere((0.062, -0.026, 0.011), (0.012, 0.012, 0.011), TI["coffee"], seg=12, rings=8, slot=2)
    ob = B.finish("Prop_CoffeePuddle_Mesh", coll, mats)
    return ob

def bio_plant(coll, mats, root):
    """Plante en bocal : petit ilot biologique lisible, socle lumineux chaud legerement verdoyant."""
    B = Builder()
    B.lathe([(0.0, 0), (0.085, 0), (0.095, 0.012), (0.095, 0.045), (0.088, 0.052)], 20, TI["graphite"], center=(0, 0, 0), cap_top=True)
    B.lathe([(0.089, 0.020), (0.0965, 0.020), (0.0965, 0.034), (0.089, 0.034)], 20, TI["mint"], center=(0, 0, 0), slot=3)
    # verre
    B.lathe([(0.080, 0.05), (0.088, 0.065), (0.088, 0.25), (0.074, 0.275), (0.070, 0.29)], 20, TI["steel"], center=(0, 0, 0), slot=1)
    # terre, mousse
    B.cyl((0, 0, 0.075), 0.082, 0.04, TI["soil"], seg=20)
    B.cyl((0, 0, 0.097), 0.080, 0.006, TI["leaf"], seg=20)
    # bague et couvercle
    B.torus((0, 0, 0.283), 0.071, 0.006, TI["steel"], seg=20, sides=6)
    B.lathe([(0.072, 0.288), (0.060, 0.305), (0.0, 0.312)], 20, TI["ivory"], center=(0, 0, 0))
    B.cyl((0, 0, 0.318), 0.012, 0.012, TI["signal"], seg=10)
    # feuillage
    import random
    rnd = random.Random(7)
    for i in range(9):
        a = 2 * math.pi * i / 9 + rnd.uniform(-0.2, 0.2)
        tilt = rnd.uniform(0.35, 0.95)
        d = Vector((math.cos(a) * tilt, math.sin(a) * tilt, 1.0))
        B.leaf((math.cos(a) * 0.012, math.sin(a) * 0.012, 0.10), d, rnd.uniform(0.11, 0.16), rnd.uniform(0.018, 0.028),
               TI["leaf"], bend=0.3)
    for i in range(4):
        a = 2 * math.pi * i / 4 + 0.4
        d = Vector((math.cos(a) * 0.25, math.sin(a) * 0.25, 1.0))
        B.leaf((0, 0, 0.10), d, 0.15, 0.016, TI["leaf"], bend=0.1)
    ob = B.finish("Prop_BioPlant_Mesh", coll, mats)
    return ob

def crate(B, c, size, label_region, label_img_slot, small=False):
    x, y, z = c
    w, d, h = size
    B.box((x, y, z + h / 2), (w, d, h), TI["ivory"], bevel=0.018, seg=2)
    # renforts graphite aux aretes verticales
    for sx in (-1, 1):
        for sy in (-1, 1):
            B.box((x + sx * (w / 2 - 0.012), y + sy * (d / 2 - 0.012), z + h / 2), (0.04, 0.04, h + 0.006), TI["graphite"], bevel=0.006)
    # couvercle et joint
    B.box((x, y, z + h - 0.03), (w + 0.012, d + 0.012, 0.05), TI["graphite"], bevel=0.01)
    B.box((x, y, z + h + 0.0), (w - 0.06, d - 0.06, 0.012), TI["enamel"], bevel=0.004)
    # sangles caoutchouc
    for sx in (-0.28, 0.28):
        B.box((x + sx * w, y, z + h / 2), (0.045, d + 0.016, h + 0.016), TI["strap"])
        B.box((x + sx * w, y - d / 2 - 0.012, z + h * 0.55), (0.06, 0.012, 0.05), TI["steel"], bevel=0.003)
    # poignees laterales
    for sx in (-1, 1):
        B.tube([(x + sx * (w / 2 + 0.004), y - 0.06, z + h * 0.62), (x + sx * (w / 2 + 0.03), y - 0.06, z + h * 0.62),
                (x + sx * (w / 2 + 0.03), y + 0.06, z + h * 0.62), (x + sx * (w / 2 + 0.004), y + 0.06, z + h * 0.62)], 0.011, TI["rubber"], seg=6)
    # pieds
    for sx in (-1, 1):
        for sy in (-1, 1):
            B.box((x + sx * (w / 2 - 0.05), y + sy * (d / 2 - 0.05), z + 0.01), (0.06, 0.06, 0.02), TI["rubber"])
    # plaque etiquette sur la face avant (-Y)
    lw = w * (0.62 if not small else 0.66)
    B.box((x, y - d / 2 - 0.004, z + h * 0.48), (lw + 0.02, 0.008, lw * 0.36 + 0.02), TI["steel"], bevel=0.003)
    B.decal((x, y - d / 2 - 0.008, z + h * 0.48), (0, -1, 0), (0, 0, 1), lw, lw * 0.36, label_region, slot=label_img_slot)
    # bande signal discret
    B.box((x, y - d / 2 - 0.002, z + h * 0.16), (w * 0.5, 0.004, 0.018), TI["signal"])

def halden_crates(coll, mats, root, lab_slot):
    B = Builder()
    crate(B, (0, 0, 0.02), (0.62, 0.44, 0.40), LABELS["halden"], lab_slot)
    crate(B, (0.10, 0.02, 0.42), (0.40, 0.32, 0.26), LABELS["halden2"], lab_slot, small=True)
    # caisse couchee a cote
    crate(B, (-0.62, 0.06, 0.02), (0.46, 0.34, 0.30), LABELS["halden3"], lab_slot, small=True)
    ob = B.finish("Prop_HaldenCrate_Mesh", coll, mats)
    return ob

def card_table(coll, mats, root, back_slot):
    """Table du coin vie (quart pause) avec cartes a jouer et jetons, sangles de microgravite."""
    B = Builder()
    B.cyl((0, 0, 0.735), 0.46, 0.035, TI["ivory"], seg=32)
    B.torus((0, 0, 0.735), 0.455, 0.012, TI["steel"], seg=32, sides=6)
    B.cyl((0, 0, 0.712), 0.40, 0.012, TI["enamel"], seg=32)
    B.cyl((0, 0, 0.38), 0.06, 0.66, TI["graphite"], seg=16)
    B.lathe([(0.0, 0), (0.30, 0), (0.32, 0.02), (0.30, 0.04), (0.08, 0.06)], 24, TI["graphite"], cap_top=True)
    B.cyl((0, 0, 0.10), 0.075, 0.05, TI["steel"], seg=16)
    # repose-pieds anneau
    B.torus((0, 0, 0.22), 0.20, 0.012, TI["steel"], seg=24, sides=6)
    for i in range(3):
        a = 2 * math.pi * i / 3
        B.tube([(0, 0, 0.22), (math.cos(a) * 0.20, math.sin(a) * 0.22, 0.22)], 0.009, TI["steel"], seg=6)
    # cartes : 0,063 x 0,088 m
    cw, ch, ct = 0.063, 0.088, 0.0012
    def card(x, y, ang, face_up, z=0.7525):
        R = Matrix.Rotation(ang, 3, 'Z')
        B.box((x, y, z), (cw, ch, ct), TI["card"], rot=R, bevel=0.0004)
        if face_up:
            B.decal((x, y, z + ct / 2), (0, 0, 1), R @ Vector((0, 1, 0)), cw, ch, tile_region(TI["card"]), slot=0)
        else:
            B.decal((x, y, z + ct / 2), (0, 0, 1), R @ Vector((0, 1, 0)), cw, ch, (0, 0, 1, 1), slot=back_slot)
    # eventail au centre
    for i, a in enumerate((-0.5, -0.25, 0.0, 0.25, 0.5)):
        card(math.sin(a) * 0.10, -0.05 + math.cos(a) * 0.06, -a, True, 0.7525 + i * 0.0013)
    # deux mains face cachee
    for i in range(3):
        card(-0.26 + i * 0.012, 0.20 - i * 0.006, 0.3 + i * 0.05, False, 0.7525 + i * 0.0013)
    for i in range(3):
        card(0.25 - i * 0.012, -0.22 + i * 0.006, -2.8 + i * 0.05, False, 0.7525 + i * 0.0013)
    # pile de pioche
    for i in range(8):
        card(0.02, 0.27, 0.05 * (i % 2), False, 0.753 + i * 0.0013)
    # jetons
    for i, (x, y) in enumerate(((-0.30, -0.12), (-0.27, -0.15), (-0.32, -0.17), (0.31, 0.12))):
        B.cyl((x, y, 0.755 + (0.004 * (i % 2))), 0.018, 0.004, TI["signal"] if i % 2 else TI["ivory"], seg=16)
    # tasse a couvercle posee sur la table
    B.lathe([(0.0, 0.0), (0.034, 0.0), (0.043, 0.105), (0.041, 0.112), (0.036, 0.112), (0.030, 0.012)], 20, TI["ivory"], center=(0.30, 0.25, 0.7525))
    B.lathe([(0.0375, 0.035), (0.0415, 0.035), (0.0425, 0.07), (0.0385, 0.07)], 20, TI["enamel"], center=(0.30, 0.25, 0.7525))
    B.cyl((0.30, 0.25, 0.870), 0.046, 0.012, TI["graphite"], seg=20)
    ob = B.finish("Prop_CardTable_Mesh", coll, mats)
    return ob

def lab_console(coll, mats, root, lab_slot):
    """Console de labo Halden : pupitre incline, ecran, clavier, instruments, voyants."""
    B = Builder()
    # caisson bas
    B.box((0, 0.05, 0.36), (0.90, 0.62, 0.72), TI["ivory"], bevel=0.02, seg=2)
    B.box((0, 0.05, 0.035), (0.94, 0.66, 0.07), TI["graphite"], bevel=0.012)
    # portes et poignees
    for sx in (-1, 1):
        B.box((sx * 0.225, -0.265, 0.36), (0.41, 0.012, 0.56), TI["ivory"], bevel=0.006)
        B.box((sx * 0.06, -0.278, 0.50), (0.025, 0.018, 0.12), TI["rubber"], bevel=0.004)
    # plan de travail
    B.box((0, -0.02, 0.745), (0.96, 0.70, 0.05), TI["steel"], bevel=0.012)
    # pupitre incline
    R = Matrix.Rotation(math.radians(28), 3, 'X')
    B.box((0, 0.16, 0.90), (0.78, 0.40, 0.06), TI["graphite"], bevel=0.012, rot=R)
    B.box((0, 0.155, 0.905), (0.66, 0.30, 0.062), TI["screen"], rot=R)
    # ecran : decal sur la face du pupitre
    n = R @ Vector((0, 0, 1)); up = R @ Vector((0, 1, 0))
    c = Vector((0, 0.155, 0.905)) + n * 0.0315
    B.decal(c, n, up, 0.62, 0.27, tile_region(TI["screen"], 0.02), slot=0)
    # rangee de boutons sous l'ecran
    for i in range(6):
        B.cyl((-0.25 + i * 0.10, -0.10, 0.776), 0.018, 0.012, TI["signal"] if i in (0, 5) else TI["ivory"], seg=12)
    # petit clavier
    for r in range(3):
        for k in range(8):
            B.box((-0.21 + k * 0.06, -0.30 + r * 0.05, 0.776), (0.045, 0.036, 0.010), TI["graphite"], bevel=0.002)
    # instrument de mesure a droite, avec cadran
    B.box((0.34, 0.10, 0.84), (0.20, 0.22, 0.14), TI["graphite"], bevel=0.01)
    B.cyl((0.34, -0.015, 0.85), 0.05, 0.012, TI["ivory"], axis='Y', seg=20)
    B.box((0.34, -0.023, 0.86), (0.006, 0.004, 0.04), TI["signal"])
    # eprouvettes dans un portoir
    B.box((-0.34, -0.18, 0.79), (0.22, 0.08, 0.04), TI["steel"], bevel=0.005)
    for i in range(4):
        x = -0.42 + i * 0.053
        B.cyl((x, -0.18, 0.86), 0.014, 0.12, TI["steel"], seg=10, slot=1)
        B.cyl((x, -0.18, 0.83), 0.011, 0.05, TI["mint"] if i % 2 else TI["coffee"], seg=10, slot=3 if i % 2 else 2)
    # plaque Halden sur le flanc
    B.decal((0, -0.272, 0.14), (0, -1, 0), (0, 0, 1), 0.30, 0.075, LABELS["halden"], slot=lab_slot)
    # voyants
    for i in range(3):
        B.cyl((-0.40 + i * 0.04, -0.272, 0.66), 0.010, 0.006, TI["mint"] if i == 0 else TI["amber"], axis='Y', seg=10)
    ob = B.finish("Prop_LabConsole_Mesh", coll, mats)
    return ob

def elec_node(coll, mats, root):
    """Noeud electrique : boitier mural, deux contacts, cables, voyant ; la glue y absorbe une charge."""
    objs = []
    variants = []
    # variante A : boitier a contacts (rack Bromo)
    B = Builder()
    B.box((0, 0.05, 0.20), (0.62, 0.06, 0.40), TI["ivory"], bevel=0.012)
    B.box((0, 0.0, 0.20), (0.50, 0.08, 0.30), TI["graphite"], bevel=0.015)
    B.box((0, -0.045, 0.20), (0.32, 0.02, 0.20), TI["signal"], bevel=0.006)
    for sx in (-1, 1):
        B.cyl((sx * 0.085, -0.06, 0.20), 0.052, 0.03, TI["graphite"], axis='Y', seg=16)
        B.cyl((sx * 0.085, -0.085, 0.20), 0.034, 0.035, TI["steel"], axis='Y', seg=16)
        B.cyl((sx * 0.085, -0.106, 0.20), 0.018, 0.008, TI["amber"], axis='Y', seg=12)
    B.tube([(-0.16, 0.03, 0.06), (-0.18, 0.03, -0.06), (-0.24, 0.03, -0.14), (-0.24, 0.03, -0.20)], 0.018, TI["rubber"], seg=8)
    B.tube([(0.16, 0.03, 0.06), (0.18, 0.03, -0.06), (0.24, 0.03, -0.14), (0.24, 0.03, -0.20)], 0.018, TI["rubber"], seg=8)
    B.box((0.20, -0.042, 0.31), (0.03, 0.01, 0.03), TI["mint"])
    # petite grille de ventilation
    for i in range(5):
        B.box((-0.18, -0.041, 0.10 + i * 0.0), (0.0, 0, 0), TI["graphite"]) if False else None
    objs.append(B.finish("Prop_ElecNode_Mesh", coll, mats))
    # variante B : panneau mural a disjoncteurs
    B = Builder()
    B.box((0, 0.03, 0.24), (0.36, 0.05, 0.48), TI["ivory"], bevel=0.01)
    B.box((0, 0.0, 0.24), (0.30, 0.03, 0.42), TI["graphite"], bevel=0.008)
    for r in range(3):
        for k in range(2):
            B.box((-0.06 + k * 0.12, -0.025, 0.12 + r * 0.12), (0.07, 0.025, 0.08), TI["rubber"], bevel=0.004)
            B.box((-0.06 + k * 0.12, -0.045, 0.13 + r * 0.12), (0.025, 0.02, 0.035), TI["signal"] if (r + k) % 3 == 0 else TI["ivory"], bevel=0.003)
    B.box((0, -0.02, 0.43), (0.16, 0.012, 0.03), TI["amber"])
    for sx in (-1, 1):
        B.tube([(sx * 0.08, 0.02, 0.02), (sx * 0.08, 0.02, -0.10), (sx * 0.09, 0.02, -0.20)], 0.014, TI["rubber"], seg=8)
    objs.append(B.finish("Prop_ElecNode_Panel_Mesh", coll, mats))
    # variante C : cable denude / contact de rack
    B = Builder()
    B.box((0, 0.02, 0.10), (0.22, 0.04, 0.20), TI["graphite"], bevel=0.008)
    B.tube([(-0.30, 0.0, 0.10), (-0.15, -0.02, 0.10), (-0.06, -0.02, 0.10)], 0.016, TI["rubber"], seg=8)
    B.tube([(0.06, -0.02, 0.10), (0.15, -0.02, 0.10), (0.30, 0.0, 0.10)], 0.016, TI["rubber"], seg=8)
    B.tube([(-0.06, -0.02, 0.10), (0.0, -0.03, 0.11), (0.06, -0.02, 0.10)], 0.007, TI["amber"], seg=6)
    B.cyl((-0.065, -0.02, 0.10), 0.02, 0.02, TI["steel"], axis='X', seg=10)
    B.cyl((0.065, -0.02, 0.10), 0.02, 0.02, TI["steel"], axis='X', seg=10)
    B.cyl((0, 0.0, 0.17), 0.012, 0.008, TI["mint"], axis='Y', seg=10)
    objs.append(B.finish("Prop_ElecNode_Cable_Mesh", coll, mats))
    return objs

# ---------------------------------------------------------------- UV1 lightmap, export
def add_lightmap(ob):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    me = ob.data
    me.uv_layers.active = me.uv_layers["UV1_Lightmap"]
    try:
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.lightmap_pack(PREF_CONTEXT='ALL_FACES', PREF_MARGIN_DIV=0.2)
        bpy.ops.object.mode_set(mode='OBJECT')
    except Exception as e:
        try:
            bpy.ops.object.mode_set(mode='OBJECT')
        except Exception:
            pass
        print("LIGHTMAP_FALLBACK", ob.name, e)
        src = me.uv_layers["UVMap"]; dst = me.uv_layers["UV1_Lightmap"]
        for i in range(len(src.data)):
            dst.data[i].uv = src.data[i].uv
    me.uv_layers.active = me.uv_layers["UVMap"]
    me.uv_layers["UVMap"].active_render = True

def select_only(objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]

def export_pair(objs, base):
    select_only(objs)
    glb = os.path.join(HERE, base + ".glb")
    bpy.ops.export_scene.gltf(filepath=glb, export_format='GLB', use_selection=True, export_yup=True,
                              export_apply=True, export_animations=False)
    fbx = os.path.join(HERE, base + ".fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'MESH', 'EMPTY'},
                             axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                             bake_anim=False, mesh_smooth_type='FACE', use_mesh_modifiers=True,
                             path_mode='COPY', embed_textures=True)

def tris(ob):
    ob.data.calc_loop_triangles()
    return len(ob.data.loop_triangles)

def world_dims(objs):
    pts = []
    for ob in objs:
        for c in ob.bound_box:
            pts.append(ob.matrix_world @ Vector(c))
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return {"min": [round(v, 4) for v in mn], "max": [round(v, 4) for v in mx],
            "taille_m": [round(mx[i] - mn[i], 4) for i in range(3)]}

# ---------------------------------------------------------------- rendus
def setup_render(sc):
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    sc.render.engine = 'CYCLES' if 'CYCLES' in engines else engines[0]
    if sc.render.engine == 'CYCLES':
        sc.cycles.samples = 64
        sc.cycles.use_denoising = True
    sc.render.resolution_x = 900
    sc.render.resolution_y = 700
    sc.render.image_settings.file_format = 'PNG'
    sc.render.film_transparent = False
    try:
        sc.view_settings.view_transform = 'AgX'
        sc.view_settings.look = 'AgX - Punchy'
    except Exception:
        pass
    world = bpy.data.worlds.new("Monde_Planche")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.86, 0.74, 0.56, 1.0)
    bg.inputs[1].default_value = 0.55
    sc.world = world

    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=1.0)
    me = bpy.data.meshes.new("Fond_Planche")
    bm.to_mesh(me); bm.free()
    fond = bpy.data.objects.new("Fond_Planche", me)
    sc.collection.objects.link(fond)
    m = bpy.data.materials.new("M_Fond_Planche")
    m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.62, 0.57, 0.48, 1)
    m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.8
    me.materials.append(m)

    def area(name, loc, rot, size, energy, color):
        ld = bpy.data.lights.new(name, 'AREA')
        ld.energy = energy; ld.size = size; ld.color = color
        lo = bpy.data.objects.new(name, ld)
        sc.collection.objects.link(lo)
        lo.location = loc; lo.rotation_euler = rot
        return lo
    L = [area("L_Baie", (1.5, 2.0, 2.2), (math.radians(-50), 0, math.radians(215)), 3.0, 900, (1.0, 0.86, 0.66)),
         area("L_Face", (-2.0, -2.2, 1.6), (math.radians(58), 0, math.radians(-40)), 3.0, 450, (1.0, 0.95, 0.88)),
         area("L_Haut", (0, 0, 3.0), (0, 0, 0), 3.0, 250, (1.0, 0.97, 0.92))]
    cam_d = bpy.data.cameras.new("Cam_Planche")
    cam_d.lens = 60
    cam_d.clip_start = 0.005
    cam = bpy.data.objects.new("Cam_Planche", cam_d)
    sc.collection.objects.link(cam)
    sc.camera = cam
    return cam, fond, L

def aim(cam, target, dist, az_deg, el_deg):
    az, el = math.radians(az_deg), math.radians(el_deg)
    t = Vector(target)
    pos = Vector((t.x + dist * math.sin(az) * math.cos(el), t.y - dist * math.cos(az) * math.cos(el), t.z + dist * math.sin(el)))
    cam.location = pos
    cam.rotation_euler = (t - pos).to_track_quat('-Z', 'Y').to_euler()

def draw_text(img, text, x, y, scale, color):
    """x, y : coin haut-gauche, y depuis le haut. img (h,w,4) origine bas."""
    H, W = img.shape[:2]
    for k, ch in enumerate(text.upper()):
        g = FONT.get(ch, FONT[" "])
        for r in range(7):
            for c in range(5):
                if g[r][c] == "1":
                    px = x + (k * 6 + c) * scale
                    py_top = y + r * scale
                    y0 = H - py_top - scale
                    img[max(y0, 0):y0 + scale, max(px, 0):px + scale, :3] = color

def text_width(text, scale):
    return (len(text) * 6 - 1) * scale

def main():
    sc = reset_scene()
    T = make_textures()
    mats = make_materials(T)
    lab_img = make_label("T_StationKit_Label_Halden", 512, 160, ["HALDEN", "INSTRUMENTS"], PAL["steel"] * 0.9, PAL["graphite"])
    lab2 = make_label("T_StationKit_Label_Halden_Lot", 512, 160, ["HALDEN", "INSTRUMENTS"], PAL["ivory"], PAL["enamel"])
    lab3 = make_label("T_StationKit_Label_Terminus", 512, 160, ["HALDEN", "TERMINUS 04"], PAL["steel"] * 0.9, PAL["graphite"])
    back_img = make_cardback()
    m_lab = simple_tex_mat("M_StationKit_Label", lab_img, 0.35, 0.6)
    m_lab2 = simple_tex_mat("M_StationKit_Label_Lot", lab2, 0.45, 0.1)
    m_lab3 = simple_tex_mat("M_StationKit_Label_Terminus", lab3, 0.35, 0.6)
    m_back = simple_tex_mat("M_StationKit_CardBack", back_img, 0.5, 0.0)
    LABELS["halden"] = LABELS["halden2"] = LABELS["halden3"] = (0, 0, 1, 1)

    root_coll = new_coll(ROOT)
    groups = {}
    roots = {}
    for p in PROPS:
        c = new_coll(p, root_coll)
        groups[p] = c
        e = bpy.data.objects.new(p, None)
        e.empty_display_size = 0.1
        c.objects.link(e)
        roots[p] = e

    meshes = {}
    meshes["Prop_CoffeeStation"] = [coffee_station(groups["Prop_CoffeeStation"], mats, roots["Prop_CoffeeStation"])]
    meshes["Prop_CoffeePuddle"] = [coffee_puddle(groups["Prop_CoffeePuddle"], mats, roots["Prop_CoffeePuddle"])]
    meshes["Prop_BioPlant"] = [bio_plant(groups["Prop_BioPlant"], mats, roots["Prop_BioPlant"])]
    meshes["Prop_HaldenCrate"] = [halden_crates(groups["Prop_HaldenCrate"], mats, roots["Prop_HaldenCrate"], 0)]
    meshes["Prop_CardTable"] = [card_table(groups["Prop_CardTable"], mats, roots["Prop_CardTable"], 0)]
    meshes["Prop_LabConsole"] = [lab_console(groups["Prop_LabConsole"], mats, roots["Prop_LabConsole"], 0)]
    meshes["Prop_ElecNode"] = elec_node(groups["Prop_ElecNode"], mats, roots["Prop_ElecNode"])

    # materiaux d'etiquettes ajoutes apres coup, indices de slot corriges
    label_mats = [m_lab, m_lab2, m_lab3, m_back]
    for p, obs in meshes.items():
        for ob in obs:
            for m in label_mats:
                ob.data.materials.append(m)
    # Les decals d'etiquette ont ete crees avec slot  lab_slot ; on les reaffecte par prop.
    def set_decal_slot(ob, predicate, slot):
        pass

    # Reaffectation : reperage par materiau impossible ; on refait via les UV : un decal d'etiquette a ses UV dans [0,1]x[0,1]
    # couvrant toute l'image. Les decals de carte face utilisent tile_region (dans l'atlas) ; ceux de dos (0,0,1,1).
    slot_of = {m.name: i for i, m in enumerate(meshes["Prop_CoffeeStation"][0].data.materials)}
    def full_uv_faces(ob):
        me = ob.data
        uv = me.uv_layers["UVMap"]
        out = []
        for poly in me.polygons:
            us = [uv.data[li].uv[0] for li in poly.loop_indices]
            vs = [uv.data[li].uv[1] for li in poly.loop_indices]
            if len(poly.loop_indices) == 4 and min(us) < 0.01 and max(us) > 0.99 and min(vs) < 0.01 and max(vs) > 0.99:
                out.append(poly)
        return out
    for poly in full_uv_faces(meshes["Prop_HaldenCrate"][0]):
        poly.material_index = slot_of[m_lab.name]
    # trois plaques : distinguer par hauteur/position
    crate_faces = full_uv_faces(meshes["Prop_HaldenCrate"][0])
    for poly in crate_faces:
        cx = poly.center
        if cx.x < -0.3:
            poly.material_index = slot_of[m_lab3.name]
        elif cx.z > 0.45:
            poly.material_index = slot_of[m_lab2.name]
        else:
            poly.material_index = slot_of[m_lab.name]
    for poly in full_uv_faces(meshes["Prop_LabConsole"][0]):
        poly.material_index = slot_of[m_lab.name]
    for poly in full_uv_faces(meshes["Prop_CardTable"][0]):
        poly.material_index = slot_of[m_back.name]

    names = {"Prop_CoffeeStation": ["Prop_CoffeeStation_Mesh"],
             "Prop_CoffeePuddle": ["Prop_CoffeePuddle_Mesh"],
             "Prop_BioPlant": ["Prop_BioPlant_Mesh"],
             "Prop_HaldenCrate": ["Prop_HaldenCrate_Mesh"],
             "Prop_CardTable": ["Prop_CardTable_Mesh"],
             "Prop_LabConsole": ["Prop_LabConsole_Mesh"],
             "Prop_ElecNode": ["Prop_ElecNode_Mesh", "Prop_ElecNode_Panel_Mesh", "Prop_ElecNode_Cable_Mesh"]}
    for p, obs in meshes.items():
        for ob in obs:
            ob.parent = roots[p]
            add_lightmap(ob)

    # variantes de noeud disposees cote a cote pour lecture, chacune reste un objet separe
    en = meshes["Prop_ElecNode"]
    en[1].location = (0.62, 0, 0)
    en[2].location = (1.15, 0, 0.0)

    for p_, obs_ in meshes.items():
        for ob in obs_:
            me = ob.data
            used = sorted({pl.material_index for pl in me.polygons})
            remap = {old_i: new_i for new_i, old_i in enumerate(used)}
            keep = [me.materials[i] for i in used]
            idx = [remap[pl.material_index] for pl in me.polygons]
            me.materials.clear()
            for m in keep:
                me.materials.append(m)
            for pl, i in zip(me.polygons, idx):
                pl.material_index = i

    bpy.context.view_layer.update()
    measures = {"unite": "1 unite = 1 m", "props": {}}
    for p, obs in meshes.items():
        measures["props"][p] = {
            "objets": [o.name for o in obs],
            "triangles": {o.name: tris(o) for o in obs},
            "triangles_total": sum(tris(o) for o in obs),
            "dimensions": world_dims(obs),
            "materiaux": sorted({m.name for o in obs for m in o.data.materials if m and any(pp.material_index == i for i, pp in enumerate(o.data.polygons))}),
            "uv": [list(o.data.uv_layers.keys()) for o in obs],
        }
    measures["triangles_total"] = sum(v["triangles_total"] for v in measures["props"].values())
    measures["materiaux"] = sorted({m.name for obs in meshes.values() for o in obs for i, m in enumerate(o.data.materials) if any(pp.material_index == i for pp in o.data.polygons)})

    all_objs = [roots[p] for p in PROPS] + [o for p in PROPS for o in meshes[p]]
    export_pair(all_objs, "StationKit")
    for p in PROPS:
        export_pair([roots[p]] + meshes[p], p)

    # ---------------- planche de rendus
    cam, fond, lights = setup_render(sc)
    tmp = os.path.join(HERE, "_planche_tmp")
    os.makedirs(tmp, exist_ok=True)
    shots = []
    views = {
        "Prop_CoffeeStation": (-30, 16),
        "Prop_CoffeePuddle": (-20, 42),
        "Prop_BioPlant": (-28, 12),
        "Prop_HaldenCrate": (-32, 20),
        "Prop_CardTable": (-25, 38),
        "Prop_LabConsole": (-30, 18),
        "Prop_ElecNode": (-10, 14),
    }
    for p in PROPS:
        for q in PROPS:
            for o in meshes[q] + [roots[q]]:
                o.hide_render = (q != p)
        obs = meshes[p]
        d = world_dims(obs)
        mn = Vector(d["min"]); mx = Vector(d["max"])
        ctr = (mn + mx) / 2
        size = max(d["taille_m"])
        fond.location = (ctr.x, ctr.y, mn.z - 0.002)
        fond.scale = (size * 6, size * 6, 1)
        az, el = views[p]
        aim(cam, ctr, size * 2.3, az, el)
        path = os.path.join(tmp, p + ".png")
        sc.render.filepath = path
        bpy.ops.render.render(write_still=True)
        shots.append((p, path, d))
    for q in PROPS:
        for o in meshes[q] + [roots[q]]:
            o.hide_render = False

    # assemblage de la planche 3 x 3 (7 props + titre + echelle)
    CW, CH = 900, 700
    cols, rows = 3, 3
    HEAD = 120
    W = cols * CW
    H = HEAD + rows * CH
    board = np.ones((H, W, 4), np.float32)
    board[:, :, :3] = np.array([0.16, 0.14, 0.12], np.float32)
    draw_text(board, "STATION INVADERS - KIT DE PROPS VIE ET SCIENCE - TERMINUS 2049", 40, 30, 6, (0.93, 0.88, 0.78))
    draw_text(board, "T-000814  -  1 UNITE = 1 M  -  LOW-POLY VR", 40, 82, 3, (0.75, 0.66, 0.52))
    captions = {
        "Prop_CoffeeStation": "PROP-COFFEESTATION  STATION A CAFE ET TASSES",
        "Prop_CoffeePuddle": "PROP-COFFEEPUDDLE  FLAQUES DE CAFE",
        "Prop_BioPlant": "PROP-BIOPLANT  PLANTE EN BOCAL",
        "Prop_HaldenCrate": "PROP-HALDENCRATE  CAISSES HALDEN INSTRUMENTS",
        "Prop_CardTable": "PROP-CARDTABLE  TABLE ET CARTES A JOUER",
        "Prop_LabConsole": "PROP-LABCONSOLE  CONSOLE DE LABO",
        "Prop_ElecNode": "PROP-ELECNODE  NOEUDS ELECTRIQUES  3 VARIANTES",
    }
    for i, (p, path, d) in enumerate(shots):
        img = bpy.data.images.load(path)
        w, h = img.size
        px = np.array(img.pixels[:], np.float32).reshape(h, w, 4)
        c = i % cols; r = i // cols
        x0 = c * CW
        y0 = H - HEAD - (r + 1) * CH
        board[y0:y0 + CH, x0:x0 + CW] = px
        # bandeau legende
        board[y0:y0 + 64, x0:x0 + CW, :3] = np.array([0.10, 0.09, 0.08], np.float32)
        draw_text(board, captions[p], x0 + 20, H - (y0 + 44), 3, (0.95, 0.90, 0.80))
        t = d["taille_m"]
        info = "%d TRI  -  %.2f X %.2f X %.2f M" % (measures["props"][p]["triangles_total"], t[0], t[1], t[2])
        draw_text(board, info, x0 + 20, H - (y0 + 20), 2, (0.75, 0.70, 0.60))
        # cadre
        board[y0:y0 + CH, x0:x0 + 4, :3] = 0.16
        bpy.data.images.remove(img)
    # case 8 : reference d'echelle, case 9 : budget
    def cell_origin(i):
        c = i % cols; r = i // cols
        return c * CW, H - HEAD - (r + 1) * CH
    # rendu echelle : station a cafe + sphere glue 6 cm
    for q in PROPS:
        for o in meshes[q] + [roots[q]]:
            o.hide_render = q not in ("Prop_CoffeeStation",)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=12, radius=0.03)
    me = bpy.data.meshes.new("REF_Glue_6cm")
    bm.to_mesh(me); bm.free()
    for poly in me.polygons:
        poly.use_smooth = True
    ref = bpy.data.objects.new("REF_Glue_6cm", me)
    sc.collection.objects.link(ref)
    gm = bpy.data.materials.new("M_REF_Glue")
    gm.use_nodes = True
    gb = gm.node_tree.nodes["Principled BSDF"]
    gb.inputs["Base Color"].default_value = (0.55, 0.92, 0.82, 1)
    gb.inputs["Roughness"].default_value = 0.08
    set_input(gb, ["Transmission Weight", "Transmission"], 0.8)
    me.materials.append(gm)
    ref.location = (0.02, -0.42, 0.03)
    bpy.context.view_layer.update()
    d = world_dims(meshes["Prop_CoffeeStation"] + [ref])
    mn = Vector(d["min"]); mx = Vector(d["max"])
    ctr = (mn + mx) / 2
    fond.location = (ctr.x, ctr.y, mn.z - 0.002)
    aim(cam, (0.0, -0.22, 0.30), 1.9, -18, 14)
    path = os.path.join(tmp, "echelle.png")
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path)
    w, h = img.size
    px = np.array(img.pixels[:], np.float32).reshape(h, w, 4)
    x0, y0 = cell_origin(7)
    board[y0:y0 + CH, x0:x0 + CW] = px
    board[y0:y0 + 64, x0:x0 + CW, :3] = np.array([0.10, 0.09, 0.08], np.float32)
    draw_text(board, "ECHELLE GLUE - SPHERE 6 CM PRES DES TASSES DE 12 CM", x0 + 20, H - (y0 + 36), 3, (0.95, 0.90, 0.80))
    bpy.data.images.remove(img)

    x0, y0 = cell_origin(8)
    board[y0:y0 + CH, x0 + 4:x0 + CW, :3] = np.array([0.12, 0.11, 0.10], np.float32)
    draw_text(board, "BUDGET PAR PROP  TRIANGLES", x0 + 30, H - (y0 + CH) + 30, 4, (0.95, 0.90, 0.80))
    yy = H - (y0 + CH) + 90
    for p in PROPS:
        m = measures["props"][p]
        draw_text(board, "%s" % p.replace("_", "-").upper(), x0 + 30, yy, 3, (0.90, 0.84, 0.72))
        draw_text(board, "%d" % m["triangles_total"], x0 + 640, yy, 3, (0.95, 0.90, 0.80))
        yy += 44
    draw_text(board, "TOTAL KIT", x0 + 30, yy + 10, 3, (0.95, 0.75, 0.55))
    draw_text(board, "%d" % measures["triangles_total"], x0 + 640, yy + 10, 3, (0.95, 0.75, 0.55))
    draw_text(board, "MATERIAUX  %d" % len(measures["materiaux"]), x0 + 30, yy + 70, 3, (0.75, 0.70, 0.60))
    draw_text(board, "AUCUNE MARQUE TIERCE", x0 + 30, yy + 120, 3, (0.75, 0.70, 0.60))

    out = bpy.data.images.new("stationkit_planche", W, H, alpha=False)
    out.pixels.foreach_set(board.ravel())
    out.filepath_raw = os.path.join(HERE, "stationkit_planche.png")
    out.file_format = 'PNG'
    out.save()

    with open(os.path.join(HERE, "stationkit_mesures.json"), "w", encoding="utf-8") as fh:
        json.dump(measures, fh, indent=2, ensure_ascii=False)

    # nettoyage des elements de validation
    for o in [ref, fond, cam] + lights:
        bpy.data.objects.remove(o, do_unlink=True)
    for q in PROPS:
        for o in meshes[q] + [roots[q]]:
            o.hide_render = False
    import shutil
    shutil.rmtree(tmp, ignore_errors=True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "StationKit.blend"))
    print("STATIONKIT_OK", json.dumps(measures))

main()
