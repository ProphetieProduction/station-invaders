# Robot nettoyeur magnetique - Station Invaders (PICO Space Program)
# T-000811 - staging Assets/Models/Props/CleanerBot/
#
# Script Blender reproductible (Blender 5.2 LTS, headless) :
#   blender -b --factory-startup -P build_cleaner_bot.py
#
# Produit, dans le dossier du script :
#   Prop_CleanerBot.blend, Prop_CleanerBot.glb, Prop_CleanerBot.fbx,
#   textures/T_CleanerBot_*.png (PBR : basecolor, ORM, normal, emission),
#   render_01_trois_quarts.png, render_02_dessous_aimants.png,
#   render_03_aspiration_echelle_glue.png, cleanerbot_mesures.json
#
# Echelle : 1 unite = 1 m. Disque de 0,45 m de diametre, ~0,15 m de haut,
# pose sur z = 0, avant vers -Y (Blender). Objet racine : Prop_CleanerBot.
# Animations (Actions + pistes NLA) :
#   Anim_Brushes_Rotate, Anim_Magnetic_Suction,
#   Anim_LED_Patrol, Anim_LED_Detect, Anim_LED_Suction

import bpy
import bmesh
import json
import math
import os
import struct
import zlib
import numpy as np
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
TEX = os.path.join(HERE, "textures")
ROOT = "Prop_CleanerBot"
FPS = 24

# Palette (sRGB lineaire approx. via conversion)
def srgb_to_lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

def hexlin(h):
    h = h.lstrip("#")
    return tuple(srgb_to_lin(int(h[i:i + 2], 16) / 255.0) for i in (0, 2, 4))

PAL = {
    "enamel": hexlin("A93926"),
    "graphite": hexlin("33302D"),
    "steel": hexlin("C8C5BD"),
    "rubber": hexlin("272624"),
    "ivory": hexlin("DED6C4"),
    "signal": hexlin("D74724"),
    "copper": hexlin("B87333"),
    "bristle": hexlin("1E1C1A"),
    "mint": hexlin("8FE3C8"),
}

# --------------------------------------------------------------------------
# Textures PBR (atlas 4x4 tuiles de 256 px, 1024x1024)
# --------------------------------------------------------------------------
TILE = 256
GRID = 4
SIZE = TILE * GRID

# nom: (base srgb 0-1 approx via linear stored, metallic, roughness, normal style, emission)
# On stocke la couleur lineaire dans l'atlas basecolor (image Non-Color -> shader),
# plus simple : stocker sRGB et declarer l'image sRGB.
def lin_to_srgb(c):
    return c * 12.92 if c <= 0.0031308 else 1.055 * (c ** (1 / 2.4)) - 0.055

TILES = [
    # index, name, linear color, metallic, roughness, bump kind, ao
    (0, "ivory", PAL["ivory"], 0.0, 0.38, "enamel", 1.0),
    (1, "enamel", PAL["enamel"], 0.0, 0.32, "enamel", 1.0),
    (2, "graphite", PAL["graphite"], 0.25, 0.48, "fine", 0.92),
    (3, "steel", PAL["steel"], 1.0, 0.30, "brushed", 1.0),
    (4, "rubber", PAL["rubber"], 0.0, 0.78, "fine", 0.85),
    (5, "bristle", PAL["bristle"], 0.0, 0.85, "bristle", 0.8),
    (6, "copper", PAL["copper"], 1.0, 0.35, "brushed", 1.0),
    (7, "led", (0.20, 0.22, 0.21), 0.0, 0.20, "smooth", 1.0),
    (8, "magnet", (0.05, 0.05, 0.055), 0.6, 0.40, "fine", 0.9),
    (9, "intake", (0.012, 0.012, 0.012), 0.1, 0.60, "grille", 0.6),
    (10, "eye", (0.02, 0.025, 0.03), 0.0, 0.08, "smooth", 1.0),
    (11, "signal", PAL["signal"], 0.0, 0.35, "enamel", 1.0),
]


def tile_uv_center(idx):
    col = idx % GRID
    row = idx // GRID
    # image rows : numpy row 0 = bas de l'image Blender si on ecrit ainsi ; on gere plus bas
    return col, row


def build_textures():
    os.makedirs(TEX, exist_ok=True)
    rng = np.random.default_rng(811)
    base = np.zeros((SIZE, SIZE, 4), dtype=np.float32)
    orm = np.zeros((SIZE, SIZE, 4), dtype=np.float32)
    nrm = np.zeros((SIZE, SIZE, 4), dtype=np.float32)
    emis = np.zeros((SIZE, SIZE, 4), dtype=np.float32)
    base[..., 3] = 1
    orm[..., 3] = 1
    nrm[..., 3] = 1
    emis[..., 3] = 1
    nrm[..., 0] = 0.5
    nrm[..., 1] = 0.5
    nrm[..., 2] = 1.0

    yy, xx = np.mgrid[0:TILE, 0:TILE].astype(np.float32)
    u = xx / TILE
    v = yy / TILE

    for idx, name, col, metal, rough, kind, ao in TILES:
        c, r = tile_uv_center(idx)
        # numpy row index augmente vers le haut de l'image quand on sauve via Blender pixels
        # (Blender: pixels[0] = bas-gauche). On place la tuile r depuis le bas.
        y0 = r * TILE
        x0 = c * TILE
        noise = rng.normal(0, 1, (TILE, TILE)).astype(np.float32)
        # lissage simple
        k = noise.copy()
        for _ in range(2):
            k = (k + np.roll(k, 1, 0) + np.roll(k, -1, 0) + np.roll(k, 1, 1) + np.roll(k, -1, 1)) / 5.0
        height = np.zeros((TILE, TILE), dtype=np.float32)
        if kind == "enamel":
            height = k * 0.15
        elif kind == "fine":
            height = k * 0.35
        elif kind == "brushed":
            streak = rng.normal(0, 1, (TILE, 1)).astype(np.float32)
            streak = np.repeat(streak, TILE, axis=1)
            height = streak * 0.5 + k * 0.1
        elif kind == "bristle":
            height = np.sin(u * math.pi * 2 * 24) * 0.6 + k * 0.2
        elif kind == "grille":
            gx = (np.sin(u * math.pi * 2 * 10) > 0.2).astype(np.float32)
            gy = (np.sin(v * math.pi * 2 * 10) > 0.2).astype(np.float32)
            height = -(1.0 - gx * gy) * 0.8
        # derivees
        dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * 0.5
        dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 0.5
        nx = -dx * 1.2
        ny = -dy * 1.2
        nz = np.ones_like(nx)
        ln = np.sqrt(nx * nx + ny * ny + nz * nz)
        sl = (slice(y0, y0 + TILE), slice(x0, x0 + TILE))
        srgb = [lin_to_srgb(float(ch)) for ch in col]
        var = 1.0 + k * 0.04
        for ch in range(3):
            base[sl[0], sl[1], ch] = np.clip(srgb[ch] * var, 0, 1)
        orm[sl[0], sl[1], 0] = ao
        orm[sl[0], sl[1], 1] = np.clip(rough + k * 0.05, 0.02, 1)
        orm[sl[0], sl[1], 2] = metal
        nrm[sl[0], sl[1], 0] = nx / ln * 0.5 + 0.5
        nrm[sl[0], sl[1], 1] = ny / ln * 0.5 + 0.5
        nrm[sl[0], sl[1], 2] = nz / ln * 0.5 + 0.5
        if name == "led":
            emis[sl[0], sl[1], 0:3] = 1.0
        else:
            emis[sl[0], sl[1], 0:3] = 0.0

    def save(arr, path, colorspace):
        img = bpy.data.images.new(os.path.basename(path), SIZE, SIZE, alpha=True)
        img.colorspace_settings.name = colorspace
        img.pixels.foreach_set(arr.reshape(-1))
        img.filepath_raw = path
        img.file_format = 'PNG'
        img.save()
        bpy.data.images.remove(img)

    save(base, os.path.join(TEX, "T_CleanerBot_BaseColor.png"), 'sRGB')
    save(orm, os.path.join(TEX, "T_CleanerBot_ORM.png"), 'Non-Color')
    save(nrm, os.path.join(TEX, "T_CleanerBot_Normal.png"), 'Non-Color')
    save(emis, os.path.join(TEX, "T_CleanerBot_Emission.png"), 'sRGB')


def tile_of_face_uv(idx):
    """Retourne le centre UV de la tuile, avec marge interieure."""
    c = idx % GRID
    r = idx // GRID
    return ((c + 0.5) / GRID, (r + 0.5) / GRID)


# --------------------------------------------------------------------------
# Scene
# --------------------------------------------------------------------------
def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    sc.unit_settings.scale_length = 1.0
    sc.render.fps = FPS
    return sc


def make_material(name, led=False):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    base_img = bpy.data.images.load(os.path.join(TEX, "T_CleanerBot_BaseColor.png"))
    orm_img = bpy.data.images.load(os.path.join(TEX, "T_CleanerBot_ORM.png"))
    nrm_img = bpy.data.images.load(os.path.join(TEX, "T_CleanerBot_Normal.png"))
    orm_img.colorspace_settings.name = 'Non-Color'
    nrm_img.colorspace_settings.name = 'Non-Color'

    tb = nt.nodes.new("ShaderNodeTexImage")
    tb.image = base_img
    tb.location = (-700, 300)
    to = nt.nodes.new("ShaderNodeTexImage")
    to.image = orm_img
    to.location = (-700, 0)
    tn = nt.nodes.new("ShaderNodeTexImage")
    tn.image = nrm_img
    tn.location = (-700, -300)
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    sep.location = (-420, 0)
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nm.location = (-420, -300)
    nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(to.outputs["Color"], sep.inputs["Color"])
    nt.links.new(sep.outputs["Green"], bsdf.inputs["Roughness"])
    nt.links.new(sep.outputs["Blue"], bsdf.inputs["Metallic"])
    nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    if led:
        te = nt.nodes.new("ShaderNodeTexImage")
        te.image = bpy.data.images.load(os.path.join(TEX, "T_CleanerBot_Emission.png"))
        te.location = (-700, 600)
        rgb = nt.nodes.new("ShaderNodeRGB")
        rgb.name = "LED_Color"
        rgb.outputs[0].default_value = (0.55, 0.95, 0.75, 1.0)
        rgb.location = (-420, 620)
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = 'RGBA'
        mix.blend_type = 'MULTIPLY'
        mix.inputs["Factor"].default_value = 1.0
        mix.location = (-200, 560)
        nt.links.new(te.outputs["Color"], mix.inputs["A"])
        nt.links.new(rgb.outputs[0], mix.inputs["B"])
        nt.links.new(rgb.outputs[0], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = 2.0
        # couleur de base sombre pour que l'emission domine la lecture
        for l in list(bsdf.inputs["Base Color"].links):
            nt.links.remove(l)
        bsdf.inputs["Base Color"].default_value = (0.02, 0.02, 0.02, 1.0)
        bsdf.inputs["Roughness"].default_value = 0.35
    return mat


# --------------------------------------------------------------------------
# Geometrie
# --------------------------------------------------------------------------
class MeshBuilder:
    def __init__(self):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.uv1 = self.bm.loops.layers.uv.new("UVLightmap")

    def _assign(self, faces, tile, mat_index=0):
        cu, cv = tile_of_face_uv(tile)
        for f in faces:
            f.material_index = mat_index
            f.smooth = False
            for lp in f.loops:
                # petite variation dans la tuile pour eviter un point unique, suffisant
                lp[self.uv].uv = (cu, cv)
                lp[self.uv1].uv = (cu, cv)

    def cylinder(self, center, radius, depth, axis='Z', segments=32, tile=0, r_top=None, mat_index=0, cap=True):
        r_top = radius if r_top is None else r_top
        res = bmesh.ops.create_cone(self.bm, cap_ends=cap, cap_tris=False, segments=segments,
                                    radius1=radius, radius2=r_top, depth=depth)
        verts = res["verts"]
        rot = Matrix.Identity(3)
        if axis == 'X':
            rot = Matrix.Rotation(math.pi / 2, 3, 'Y')
        elif axis == 'Y':
            rot = Matrix.Rotation(math.pi / 2, 3, 'X')
        bmesh.ops.rotate(self.bm, cent=(0, 0, 0), matrix=rot, verts=verts)
        bmesh.ops.translate(self.bm, vec=Vector(center), verts=verts)
        faces = {f for v in verts for f in v.link_faces}
        self._assign(faces, tile, mat_index)
        return verts

    def box(self, center, size, tile=0, rot_z=0.0, mat_index=0):
        res = bmesh.ops.create_cube(self.bm, size=1.0)
        verts = res["verts"]
        bmesh.ops.scale(self.bm, vec=Vector(size), verts=verts)
        if rot_z:
            bmesh.ops.rotate(self.bm, cent=(0, 0, 0), matrix=Matrix.Rotation(rot_z, 3, 'Z'), verts=verts)
        bmesh.ops.translate(self.bm, vec=Vector(center), verts=verts)
        faces = {f for v in verts for f in v.link_faces}
        self._assign(faces, tile, mat_index)
        return verts

    def torus_ring(self, center, major, minor, seg_major=32, seg_minor=8, tile=0, mat_index=0):
        # anneau bas-poly par revolution
        verts_all = []
        rings = []
        for i in range(seg_major):
            a = 2 * math.pi * i / seg_major
            ring = []
            for j in range(seg_minor):
                b = 2 * math.pi * j / seg_minor
                rr = major + minor * math.cos(b)
                z = minor * math.sin(b)
                v = self.bm.verts.new((center[0] + rr * math.cos(a), center[1] + rr * math.sin(a), center[2] + z))
                ring.append(v)
                verts_all.append(v)
            rings.append(ring)
        faces = []
        for i in range(seg_major):
            r0 = rings[i]
            r1 = rings[(i + 1) % seg_major]
            for j in range(seg_minor):
                f = self.bm.faces.new((r0[j], r1[j], r1[(j + 1) % seg_minor], r0[(j + 1) % seg_minor]))
                faces.append(f)
        self._assign(faces, tile, mat_index)
        return verts_all

    def to_object(self, name, materials, parent=None, location=(0, 0, 0)):
        me = bpy.data.meshes.new(name)
        self.bm.normal_update()
        self.bm.to_mesh(me)
        self.bm.free()
        for m in materials:
            me.materials.append(m)
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        ob.location = location
        if parent:
            ob.parent = parent
        # UV unwrap projete : meilleure lecture des textures que le centre de tuile
        return ob


def project_uv(ob, tile_by_material=None):
    """Projette chaque face dans sa tuile selon un mapping planaire local, en gardant la tuile choisie."""
    me = ob.data
    uv = me.uv_layers["UVMap"]
    uv1 = me.uv_layers["UVLightmap"]
    margin = 0.06  # fraction de tuile
    for poly in me.polygons:
        # tuile deja stockee dans le centre
        cu, cv = uv.data[poly.loop_indices[0]].uv
        c = int(cu * GRID)
        r = int(cv * GRID)
        n = poly.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        coords = []
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            if ax == 0:
                coords.append((co.y, co.z))
            elif ax == 1:
                coords.append((co.x, co.z))
            else:
                coords.append((co.x, co.y))
        xs = [p[0] for p in coords]
        ys = [p[1] for p in coords]
        # echelle fixe : 0.5 m -> une tuile, pour une densite de texel coherente
        scale = 1.0 / 0.5
        for li, (x, y) in zip(poly.loop_indices, coords):
            fu = 0.5 + (x * scale) % 1.0 * 0.0 + x * scale
            fv = 0.5 + y * scale
            fu = min(max(fu, margin), 1 - margin)
            fv = min(max(fv, margin), 1 - margin)
            uu = (c + fu) / GRID
            vv = (r + fv) / GRID
            uv.data[li].uv = (uu, vv)
            uv1.data[li].uv = (uu, vv)


def smart_uv1(ob):
    """UV1 lightmap : depliage smart project dans la seconde couche."""
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    me = ob.data
    me.uv_layers.active = me.uv_layers["UVLightmap"]
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    try:
        bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
    except Exception as e:
        print("smart_project", e)
    bpy.ops.object.mode_set(mode='OBJECT')
    me.uv_layers.active = me.uv_layers["UVMap"]
    me.uv_layers["UVMap"].active_render = True


# --------------------------------------------------------------------------
# Construction du robot
# --------------------------------------------------------------------------
def build():
    body_mat = make_material("M_CleanerBot_Body")
    led_mat = make_material("M_CleanerBot_LED", led=True)
    mats = [body_mat, led_mat]

    root = bpy.data.objects.new(ROOT, None)
    root.empty_display_type = 'PLAIN_AXES'
    root.empty_display_size = 0.1
    bpy.context.scene.collection.objects.link(root)

    # --- Chassis ---
    b = MeshBuilder()
    # jupe caoutchouc basse
    b.cylinder((0, 0, 0.022), 0.214, 0.030, segments=40, tile=4)
    # pare-chocs graphite
    b.cylinder((0, 0, 0.052), 0.225, 0.036, segments=40, tile=2)
    # bande email rouge
    b.cylinder((0, 0, 0.080), 0.220, 0.020, segments=40, tile=1)
    # pont ivoire
    b.cylinder((0, 0, 0.104), 0.206, 0.028, segments=40, tile=0, r_top=0.196)
    # capot superieur ivoire legerement bombe
    b.cylinder((0, 0, 0.124), 0.150, 0.014, segments=36, tile=0, r_top=0.140)
    # anneaux d'accent
    b.torus_ring((0, 0, 0.036), 0.216, 0.005, seg_major=40, seg_minor=6, tile=3)
    b.torus_ring((0, 0, 0.091), 0.214, 0.004, seg_major=40, seg_minor=6, tile=3)
    # tourelle capteur
    b.cylinder((0, 0.01, 0.140), 0.070, 0.020, segments=28, tile=2, r_top=0.062)
    b.cylinder((0, 0.01, 0.153), 0.050, 0.008, segments=24, tile=3)

    # visage comique et un peu menacant, a l'avant (-Y)
    # deux yeux lentilles sombres, legerement en biais
    for s in (-1, 1):
        b.cylinder((s * 0.044, -0.186, 0.112), 0.024, 0.030, axis='Y', segments=16, tile=3)
        b.cylinder((s * 0.044, -0.202, 0.112), 0.016, 0.006, axis='Y', segments=14, tile=10)
        # sourcil fronce : plaque inclinee au-dessus de l'oeil, penchee vers le centre
        b.box((s * 0.046, -0.196, 0.132), (0.060, 0.014, 0.011), tile=1, rot_z=s * math.radians(-16))
    # bouche d'aspiration : fente grille sous les yeux
    b.box((0, -0.222, 0.046), (0.150, 0.024, 0.028), tile=9)
    for i in range(7):
        x = -0.060 + i * 0.020
        b.box((x, -0.235, 0.046), (0.006, 0.006, 0.022), tile=3)
    # petites "dents" comiques au-dessus de la bouche
    for i in range(5):
        x = -0.040 + i * 0.020
        b.box((x, -0.232, 0.064), (0.010, 0.008, 0.008), tile=0)

    # boutons de commande sur le capot (signal = commandes seulement)
    b.cylinder((0.0, 0.055, 0.134), 0.016, 0.008, segments=14, tile=11)
    b.cylinder((-0.030, 0.070, 0.133), 0.010, 0.006, segments=12, tile=2)
    b.cylinder((0.030, 0.070, 0.133), 0.010, 0.006, segments=12, tile=2)

    # dessous : plaque, bouche d'aspiration centrale, aimants
    b.cylinder((0, 0, 0.008), 0.190, 0.010, segments=36, tile=2)
    b.cylinder((0, 0, 0.004), 0.070, 0.008, segments=28, tile=9)
    b.torus_ring((0, 0, 0.006), 0.078, 0.006, seg_major=28, seg_minor=6, tile=3)
    # 6 aimants en couronne
    for i in range(6):
        a = 2 * math.pi * i / 6 + math.pi / 6
        x = math.cos(a) * 0.135
        y = math.sin(a) * 0.135
        b.cylinder((x, y, 0.006), 0.030, 0.012, segments=16, tile=8)
        b.torus_ring((x, y, 0.004), 0.031, 0.004, seg_major=16, seg_minor=6, tile=6)
    # roues / chenilles magnetiques laterales sous la jupe
    for s in (-1, 1):
        b.cylinder((s * 0.150, 0.02, 0.020), 0.018, 0.022, axis='X', segments=16, tile=4)


    body = b.to_object("Prop_CleanerBot_Body", mats, parent=root)
    project_uv(body)

    # --- Brosses rotatives laterales avant ---
    brushes = []
    for s, nm in ((-1, "Prop_CleanerBot_Brush_L"), (1, "Prop_CleanerBot_Brush_R")):
        bb = MeshBuilder()
        # moyeu
        bb.cylinder((0, 0, 0), 0.022, 0.016, segments=14, tile=3)
        bb.cylinder((0, 0, 0.012), 0.014, 0.010, segments=12, tile=1)
        # 3 bras de brosse avec poils
        for k in range(3):
            a = 2 * math.pi * k / 3
            cx = math.cos(a) * 0.045
            cy = math.sin(a) * 0.045
            bb.box((cx, cy, -0.002), (0.070, 0.016, 0.008), tile=2, rot_z=a)
            # touffes
            for t in range(3):
                d = 0.030 + t * 0.020
                bb.box((math.cos(a) * d, math.sin(a) * d, -0.012), (0.012, 0.010, 0.016), tile=5, rot_z=a)
        br = bb.to_object(nm, [body_mat], parent=root, location=(s * 0.205, -0.150, 0.020))
        project_uv(br)
        brushes.append(br)

    # anneau LED de statut + LED frontale, objet separe pour l'animation d'etat
    lb = MeshBuilder()
    lb.torus_ring((0, 0, 0.118), 0.176, 0.008, seg_major=40, seg_minor=6, tile=7)
    lb.cylinder((0, -0.150, 0.132), 0.012, 0.006, segments=12, tile=7)
    led = lb.to_object("Prop_CleanerBot_LED", [led_mat], parent=root)
    project_uv(led)

    # volet d'aspiration (levre) devant la bouche, anime pendant l'aspiration
    fb = MeshBuilder()
    fb.box((0, 0, 0), (0.160, 0.018, 0.012), tile=2)
    flap = fb.to_object("Prop_CleanerBot_IntakeFlap", [body_mat], parent=root, location=(0, -0.222, 0.022))
    project_uv(flap)

    # cone d'aspiration visuel : disque sombre sous la bouche centrale, pulse
    sb = MeshBuilder()
    sb.cylinder((0, 0, 0), 0.060, 0.004, segments=24, tile=9)
    suck = sb.to_object("Prop_CleanerBot_SuctionDisc", [body_mat], parent=root, location=(0, 0, 0.003))
    project_uv(suck)

    for ob in (body, flap, suck, led, *brushes):
        smart_uv1(ob)

    return root, body, brushes, flap, suck, led, led_mat


# --------------------------------------------------------------------------
# Animations
# --------------------------------------------------------------------------
def action_fcurves(act):
    if hasattr(act, "fcurves"):
        return list(act.fcurves)
    out = []
    for layer in act.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                out.extend(bag.fcurves)
    return out


def new_action(name):
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    return act


def assign_action(ob, act):
    if ob.animation_data is None:
        ob.animation_data_create()
    ob.animation_data.action = act
    # Blender 4.4+ : slots
    try:
        if hasattr(ob.animation_data, "action_slot") and len(act.slots):
            ob.animation_data.action_slot = act.slots[0]
    except Exception as e:
        print("slot", e)


def push_nla(ob, act, track_name):
    ad = ob.animation_data
    if ad is None:
        ob.animation_data_create()
        ad = ob.animation_data
    track = ad.nla_tracks.new()
    track.name = track_name
    start = int(act.frame_range[0])
    strip = track.strips.new(act.name, start, act)
    track.mute = True
    ad.action = None
    return strip


def key_rot(ob, frame, axis_index, angle):
    ob.rotation_euler[axis_index] = angle
    ob.keyframe_insert(data_path="rotation_euler", index=axis_index, frame=frame)


def animate(root, body, brushes, flap, suck, led, led_mat):
    sc = bpy.context.scene
    actions = {}

    # 1. Brosses rotatives : 2 tours en 48 images, sens opposes, boucle
    for br, sign, side in zip(brushes, (-1, 1), ("L", "R")):
        act = new_action("Anim_Brushes_Rotate_" + side)
        assign_action(br, act)
        key_rot(br, 1, 2, 0.0)
        key_rot(br, 49, 2, sign * 4 * math.pi)
        for fc in action_fcurves(act):
            for kp in fc.keyframe_points:
                kp.interpolation = 'LINEAR'
        push_nla(br, act, "Anim_Brushes_Rotate")
        actions.setdefault("Anim_Brushes_Rotate", []).append(act.name)

    # 2. Aspiration magnetique : le robot se tasse, la levre s'ouvre, le disque d'aspiration pulse,
    #    petit tremblement, puis retour.
    act_body = new_action("Anim_Magnetic_Suction_Body")
    assign_action(body, act_body)
    for f, z in ((1, 0.0), (8, -0.006), (16, -0.010), (24, -0.008), (32, -0.010), (40, -0.004), (48, 0.0)):
        body.location.z = z
        body.keyframe_insert(data_path="location", index=2, frame=f)
    for f, a in ((1, 0.0), (10, 0.03), (14, -0.03), (18, 0.03), (22, -0.03), (26, 0.02), (32, 0.0), (48, 0.0)):
        body.rotation_euler[2] = a
        body.keyframe_insert(data_path="rotation_euler", index=2, frame=f)
    push_nla(body, act_body, "Anim_Magnetic_Suction")

    act_flap = new_action("Anim_Magnetic_Suction_Flap")
    assign_action(flap, act_flap)
    for f, a in ((1, 0.0), (8, math.radians(-35)), (36, math.radians(-35)), (48, 0.0)):
        flap.rotation_euler[0] = a
        flap.keyframe_insert(data_path="rotation_euler", index=0, frame=f)
    push_nla(flap, act_flap, "Anim_Magnetic_Suction")

    act_suck = new_action("Anim_Magnetic_Suction_Disc")
    assign_action(suck, act_suck)
    for f, s in ((1, 1.0), (8, 1.15), (14, 0.80), (20, 1.15), (26, 0.80), (32, 1.10), (40, 0.9), (48, 1.0)):
        suck.scale = (s, s, 1.0)
        suck.keyframe_insert(data_path="scale", frame=f)
    for f, z in ((1, 0.003), (8, 0.001), (36, 0.001), (48, 0.003)):
        suck.location.z = z
        suck.keyframe_insert(data_path="location", index=2, frame=f)
    push_nla(suck, act_suck, "Anim_Magnetic_Suction")

    # 3. LED d'etat : couleur + intensite sur le materiau LED
    nt = led_mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    rgb = nt.nodes.get("LED_Color")
    states = {
        "Anim_LED_Patrol": ((0.45, 0.95, 0.72, 1.0), [(1, 1.5), (24, 3.0), (48, 1.5)]),   # vert doux, respiration lente
        "Anim_LED_Detect": ((1.0, 0.62, 0.12, 1.0), [(1, 1.0), (6, 6.0), (12, 1.0), (18, 6.0), (24, 1.0), (30, 6.0), (36, 1.0), (42, 6.0), (48, 1.0)]),  # ambre, clignote
        "Anim_LED_Suction": ((1.0, 0.16, 0.06, 1.0), [(1, 8.0), (4, 3.0), (8, 8.0), (12, 3.0), (16, 8.0), (20, 3.0), (24, 8.0), (28, 3.0), (32, 8.0), (36, 3.0), (40, 8.0), (44, 3.0), (48, 8.0)]),  # rouge, pulse rapide
    }
    if led_mat.animation_data is None:
        led_mat.animation_data_create()
    for name, (color, keys) in states.items():
        act = new_action(name)
        led_mat.animation_data.action = act
        try:
            if hasattr(led_mat.animation_data, "action_slot") and len(act.slots) == 0:
                pass
            if hasattr(led_mat.animation_data, "action_slot") and len(act.slots):
                led_mat.animation_data.action_slot = act.slots[0]
        except Exception as e:
            print("led slot", e)
        rgb.outputs[0].default_value = color
        rgb.outputs[0].keyframe_insert("default_value", frame=1)
        rgb.outputs[0].keyframe_insert("default_value", frame=48)
        for f, strength in keys:
            bsdf.inputs["Emission Strength"].default_value = strength
            bsdf.inputs["Emission Strength"].keyframe_insert("default_value", frame=f)
        track = led_mat.animation_data.nla_tracks.new()
        track.name = name
        track.strips.new(name, 1, act)
        track.mute = True
        led_mat.animation_data.action = None

    led_keys = {
        "Anim_LED_Patrol": [(1, 1.0), (24, 1.04), (48, 1.0)],
        "Anim_LED_Detect": [(1, 1.0), (6, 1.08), (12, 1.0), (18, 1.08), (24, 1.0), (30, 1.08), (36, 1.0), (42, 1.08), (48, 1.0)],
        "Anim_LED_Suction": [(1, 1.10), (4, 0.96), (8, 1.10), (12, 0.96), (16, 1.10), (20, 0.96), (24, 1.10), (28, 0.96), (32, 1.10), (36, 0.96), (40, 1.10), (44, 0.96), (48, 1.10)],
    }
    for name, keys in led_keys.items():
        act = new_action(name + "_Ring")
        assign_action(led, act)
        for f, s in keys:
            led.scale = (s, s, 1.0 + (s - 1.0) * 2.0)
            led.keyframe_insert(data_path="scale", frame=f)
        push_nla(led, act, name)
    led.scale = (1.0, 1.0, 1.0)

    # etat de repos : patrouille
    rgb.outputs[0].default_value = (0.45, 0.95, 0.72, 1.0)
    bsdf.inputs["Emission Strength"].default_value = 2.0
    if nt.animation_data:
        # Blender 5 range l'action du materiau sur l'arbre de noeuds : la laisser vide,
        # sinon elle ecrase la couleur de repos et les etats choisis pour les rendus.
        nt.animation_data.action = None
        for tr in nt.animation_data.nla_tracks:
            tr.mute = True
    sc.frame_start = 1
    sc.frame_end = 48
    sc.frame_set(1)


# --------------------------------------------------------------------------
# Export
# --------------------------------------------------------------------------
def select_hierarchy(root):
    bpy.ops.object.select_all(action='DESELECT')
    root.select_set(True)
    for ch in root.children_recursive:
        ch.select_set(True)
    bpy.context.view_layer.objects.active = root


def export_all(root):
    # demuter les pistes NLA pour l'export ? On exporte les actions via NLA.
    select_hierarchy(root)
    glb = os.path.join(HERE, "Prop_CleanerBot.glb")
    kw = dict(filepath=glb, export_format='GLB', use_selection=True, export_yup=True,
              export_apply=False, export_animations=True)
    # exporter toutes les actions
    try:
        bpy.ops.export_scene.gltf(**kw, export_animation_mode='ACTIONS')
    except TypeError:
        try:
            bpy.ops.export_scene.gltf(**kw, export_nla_strips=True)
        except TypeError:
            bpy.ops.export_scene.gltf(**kw)
    fbx = os.path.join(HERE, "Prop_CleanerBot.fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'EMPTY', 'MESH'},
                             axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                             bake_anim=True, bake_anim_use_all_actions=True,
                             bake_anim_use_nla_strips=True, path_mode='COPY', embed_textures=True,
                             mesh_smooth_type='FACE')


# --------------------------------------------------------------------------
# Rendu
# --------------------------------------------------------------------------
def setup_render(sc):
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in engines else engines[0]
    sc.render.resolution_x = 1600
    sc.render.resolution_y = 1200
    sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = 'PNG'
    sc.view_settings.view_transform = 'Standard'
    sc.render.film_transparent = False
    try:
        sc.eevee.taa_render_samples = 64
    except Exception:
        pass
    world = bpy.data.worlds.new("World_Venus")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.36, 0.26, 0.16, 1.0)
    bg.inputs[1].default_value = 0.8
    sc.world = world

    # sol
    bpy.ops.mesh.primitive_plane_add(size=4.0, location=(0, 0, 0))
    floor = bpy.context.active_object
    floor.name = "Render_Floor"
    fm = bpy.data.materials.new("M_Render_Floor")
    fm.use_nodes = True
    fb = fm.node_tree.nodes.get("Principled BSDF")
    fb.inputs["Base Color"].default_value = (*hexlin("C8C5BD"), 1.0)
    fb.inputs["Metallic"].default_value = 0.8
    fb.inputs["Roughness"].default_value = 0.35
    floor.data.materials.append(fm)

    # lumiere chaude venant de la baie (+Y)
    sun = bpy.data.lights.new("Light_Bay", 'SUN')
    sun.energy = 2.0
    sun.color = (1.0, 0.86, 0.66)
    sun.angle = math.radians(8)
    so = bpy.data.objects.new("Light_Bay", sun)
    bpy.context.scene.collection.objects.link(so)
    so.rotation_euler = (math.radians(50), 0, math.radians(200))
    fill = bpy.data.lights.new("Light_Fill", 'AREA')
    fill.energy = 18
    fill.color = (1.0, 0.93, 0.82)
    fill.size = 1.5
    fo = bpy.data.objects.new("Light_Fill", fill)
    bpy.context.scene.collection.objects.link(fo)
    fo.location = (-0.8, -0.9, 0.8)
    fo.rotation_euler = (math.radians(40), 0, math.radians(-40))

    cam_data = bpy.data.cameras.new("Render_Cam")
    cam_data.lens = 50
    cam = bpy.data.objects.new("Render_Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    sc.camera = cam
    return cam, floor


def look_at(cam, target):
    d = Vector(target) - cam.location
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()


def set_led(led_mat, color, strength):
    if led_mat.animation_data:
        led_mat.animation_data.action = None
        for tr in led_mat.animation_data.nla_tracks:
            tr.mute = True
    nt_ad = led_mat.node_tree.animation_data
    if nt_ad:
        nt_ad.action = None
        for tr in nt_ad.nla_tracks:
            tr.mute = True
    nt = led_mat.node_tree
    nt.nodes.get("LED_Color").outputs[0].default_value = color
    nt.nodes.get("Principled BSDF").inputs["Emission Strength"].default_value = strength


def add_glue_scale():
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=0.03, location=(-0.02, -0.36, 0.030))
    g = bpy.context.active_object
    g.name = "Render_Scale_Glue_6cm"
    m = bpy.data.materials.new("M_Render_ScaleGlue")
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (0.52, 0.90, 0.78, 1.0)
    b.inputs["Roughness"].default_value = 0.08
    try:
        b.inputs["Transmission Weight"].default_value = 0.0
    except Exception:
        pass
    g.data.materials.append(m)
    for p in g.data.polygons:
        p.use_smooth = True
    return g


def render_all(sc, root, led_mat):
    cam, floor = setup_render(sc)
    outs = []
    # 1. trois-quarts avant, patrouille
    set_led(led_mat, (0.10, 1.0, 0.40, 1.0), 3.0)
    cam.location = (0.30, -0.66, 0.30)
    look_at(cam, (0, -0.02, 0.07))
    p = os.path.join(HERE, "render_01_trois_quarts.png")
    sc.render.filepath = p
    bpy.ops.render.render(write_still=True)
    outs.append(p)

    # 2. dessous : aimants. On souleve et incline le robot, on masque le sol.
    floor.hide_render = True
    root.location = (0, 0, 0.30)
    root.rotation_euler = (math.radians(180), math.radians(-18), math.radians(10))
    set_led(led_mat, (1.0, 0.50, 0.04, 1.0), 3.0)
    cam.location = (0.10, -0.42, 1.05)
    look_at(cam, (0, 0, 0.30))
    p = os.path.join(HERE, "render_02_dessous_aimants.png")
    sc.render.filepath = p
    bpy.ops.render.render(write_still=True)
    outs.append(p)
    root.location = (0, 0, 0)
    root.rotation_euler = (0, 0, 0)
    floor.hide_render = False

    # 3. aspiration, LED rouge, sphere d'echelle glue 6 cm
    set_led(led_mat, (1.0, 0.06, 0.02, 1.0), 3.5)
    g = add_glue_scale()
    cam.location = (-0.42, -0.78, 0.26)
    look_at(cam, (-0.02, -0.16, 0.06))
    p = os.path.join(HERE, "render_03_aspiration_echelle_glue.png")
    sc.render.filepath = p
    bpy.ops.render.render(write_still=True)
    outs.append(p)
    bpy.data.objects.remove(g, do_unlink=True)
    set_led(led_mat, (0.45, 0.95, 0.72, 1.0), 2.0)
    return outs


def measure(root):
    tris = 0
    verts = 0
    mats = set()
    objs = []
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for ob in [root] + list(root.children_recursive):
        objs.append(ob.name)
        if ob.type != 'MESH':
            continue
        me = ob.data
        me.calc_loop_triangles()
        tris += len(me.loop_triangles)
        verts += len(me.vertices)
        for m in me.materials:
            if m:
                mats.add(m.name)
        for v in me.vertices:
            w = ob.matrix_world @ v.co
            mn = Vector(map(min, mn, w))
            mx = Vector(map(max, mx, w))
    acts = sorted(a.name for a in bpy.data.actions)
    data = {
        "root": root.name,
        "objects": objs,
        "triangles": tris,
        "vertices": verts,
        "materials": sorted(mats),
        "dimensions_m": [round(mx[i] - mn[i], 4) for i in range(3)],
        "min_m": [round(v, 4) for v in mn],
        "max_m": [round(v, 4) for v in mx],
        "actions": acts,
    }
    with open(os.path.join(HERE, "cleanerbot_mesures.json"), "w", encoding="utf-8") as f:
        json.dump(data, f, indent=2)
    print("MEASURES", json.dumps(data))
    return data


def main():
    sc = reset_scene()
    build_textures()
    root, body, brushes, flap, suck, led, led_mat = build()
    animate(root, body, brushes, flap, suck, led, led_mat)
    bpy.context.view_layer.update()
    measure(root)
    export_all(root)
    render_all(sc, root, led_mat)
    # textures embarquees dans le .blend
    for img in bpy.data.images:
        if img.source == 'FILE' and img.filepath:
            try:
                img.pack()
            except Exception as e:
                print("pack", e)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Prop_CleanerBot.blend"))
    print("DONE")


main()
