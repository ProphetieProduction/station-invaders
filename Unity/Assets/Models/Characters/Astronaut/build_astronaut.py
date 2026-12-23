# T-000812 - Astronaute Terminus 2049 : modèle de base riggé, 3 variantes de tenue, 6 animations de routine.
# Blender 5.2 LTS, mode arrière-plan :
#   blender --background --factory-startup --python build_astronaut.py
# Produit, dans ce dossier : Astronaut.blend, Astronaut_<Variante>.glb/.fbx, renders/*.png, checks.json.
# Aucune marque tierce, aucun visage identifiable.
import bpy, bmesh, math, os, json, colorsys, sys
from mathutils import Vector, Matrix, Euler

OUT = os.path.dirname(os.path.abspath(__file__))
REN = os.path.join(OUT, "renders")
os.makedirs(REN, exist_ok=True)

def hx(h):
    h = h.lstrip('#'); return tuple(int(h[i:i+2], 16) / 255 for i in (0, 2, 4))

def sat(c, k=1.10):
    h, l, s = colorsys.rgb_to_hls(*c)
    return colorsys.hls_to_rgb(h, l, min(1.0, s * k))

def lin(c):
    return tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c)

PAL = {
    "enamel": "#A93926", "graphite": "#33302D", "steel": "#C8C5BD", "rubber": "#272624",
    "ivory": "#DED6C4", "signal": "#D74724",
    "suit_ivory": "#E6DFCF", "suit_ivory_dark": "#C9BFA9", "lab_white": "#EFEDE6",
    "lab_mint": "#9FC9BC", "tech_graphite": "#4A4641", "tech_orange": "#C8642E",
    "skin_a": "#C98E6B", "skin_b": "#8A5A3E", "skin_c": "#E0B08C",
    "hair_dark": "#2A2320", "hair_brown": "#5A3A26", "boot": "#3B3733",
    "coffee": "#6B3E22", "card": "#F1EBDD", "eye": "#1C1714", "console": "#3A3835", "screen": "#7FD6C6",
}
MATS = {}
def mat(name, color, rough=0.6, metal=0.0, emit=None, es=0.0):
    full = "M_Astronaut_" + name
    if full in MATS: return MATS[full]
    m = bpy.data.materials.new(full); m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    c = sat(hx(PAL.get(color, color)))
    b.inputs["Base Color"].default_value = (*lin(c), 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit:
        b.inputs["Emission Color"].default_value = (*lin(sat(hx(PAL.get(emit, emit)))), 1)
        b.inputs["Emission Strength"].default_value = es
    MATS[full] = m
    return m

def coll(name):
    c = bpy.data.collections.get(name)
    if not c:
        c = bpy.data.collections.new(name); bpy.context.scene.collection.children.link(c)
    return c

PARTS = {}

def _finish(obj, m, bone, key, smooth):
    obj.data.materials.append(m)
    if smooth:
        for p in obj.data.polygons: p.use_smooth = True
    for c in list(obj.users_collection): c.objects.unlink(obj)
    coll("SRC").objects.link(obj)
    PARTS.setdefault(key, []).append((obj, bone))
    return obj

def sphere(key, bone, m, center, radii, seg=12, rings=8, smooth=True):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * radii[0], v.co.y * radii[1], v.co.z * radii[2])) + Vector(center)
    me = bpy.data.meshes.new("p"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("p", me); bpy.context.scene.collection.objects.link(o)
    return _finish(o, m, bone, key, smooth)

def tube(key, bone, m, p0, p1, r0, r1, seg=10, cap=True, smooth=True, flat=1.0):
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0; L = d.length
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=cap, cap_tris=False, segments=seg, radius1=r0, radius2=r1, depth=L)
    q = Vector((0, 0, 1)).rotation_difference(d.normalized())
    mid = (p0 + p1) / 2
    for v in bm.verts:
        v.co.y *= flat
        v.co = q @ v.co + mid
    me = bpy.data.meshes.new("p"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("p", me); bpy.context.scene.collection.objects.link(o)
    return _finish(o, m, bone, key, smooth)

def box(key, bone, m, center, size, rot=(0, 0, 0), bevel=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges) + list(bm.verts), offset=bevel * min(size), segments=1, affect='EDGES')
    R = Euler(rot).to_matrix()
    for v in bm.verts:
        v.co = R @ Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2])) + Vector(center)
    me = bpy.data.meshes.new("p"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("p", me); bpy.context.scene.collection.objects.link(o)
    return _finish(o, m, bone, key, False)

# ------------------------------------------------------------------ squelette (Z haut, face -Y, 1,75 m)
BONES = [
    ("Root",  (0, 0, 0.00), (0, 0, 0.20), None),
    ("Hips",  (0, 0, 0.93), (0, 0, 1.03), "Root"),
    ("Spine", (0, 0, 1.03), (0, 0, 1.20), "Hips"),
    ("Chest", (0, 0, 1.20), (0, 0, 1.41), "Spine"),
    ("Neck",  (0, 0, 1.41), (0, 0, 1.50), "Chest"),
    ("Head",  (0, 0, 1.50), (0, 0, 1.72), "Neck"),
]
for s, x in (("L", 1), ("R", -1)):
    BONES += [
        (f"Shoulder.{s}", (0.04 * x, 0, 1.385), (0.17 * x, 0, 1.385), "Chest"),
        (f"UpperArm.{s}", (0.19 * x, 0, 1.375), (0.215 * x, 0, 1.09), f"Shoulder.{s}"),
        (f"Forearm.{s}",  (0.215 * x, 0, 1.09), (0.235 * x, 0, 0.84), f"UpperArm.{s}"),
        (f"Hand.{s}",     (0.235 * x, 0, 0.84), (0.245 * x, -0.01, 0.72), f"Forearm.{s}"),
        (f"Thigh.{s}",    (0.095 * x, 0, 0.90), (0.10 * x, 0, 0.50), "Hips"),
        (f"Shin.{s}",     (0.10 * x, 0, 0.50), (0.10 * x, 0, 0.10), f"Thigh.{s}"),
        (f"Foot.{s}",     (0.10 * x, 0, 0.10), (0.10 * x, -0.17, 0.035), f"Shin.{s}"),
    ]
BONES += [
    ("Prop_Cup",     (-0.245, -0.06, 0.79), (-0.245, -0.06, 0.86), "Hand.R"),
    ("Prop_Cards_L", (0.24, -0.04, 0.79), (0.24, -0.04, 0.86), "Hand.L"),
    ("Prop_Cards_R", (-0.24, -0.04, 0.79), (-0.24, -0.04, 0.86), "Hand.R"),
    ("Prop_Strap",   (0, 0, 1.27), (0, 0, 1.34), "Chest"),
    ("Prop_Strap_Hips", (0, 0, 0.66), (0, 0, 0.73), "Hips"),
    ("Prop_Console", (0, -0.66, 1.12), (0, -0.66, 1.19), "Root"),
]
BONE_POS = {b[0]: (Vector(b[1]), Vector(b[2])) for b in BONES}

def build_armature():
    arm = bpy.data.armatures.new("Astronaut_Rig")
    rig = bpy.data.objects.new("Astronaut_Rig", arm)
    coll("Astronaut").objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    for name, h, t, p in BONES:
        eb = arm.edit_bones.new(name); eb.head = h; eb.tail = t
        if p: eb.parent = arm.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in rig.pose.bones: pb.rotation_mode = 'XYZ'
    rig.show_in_front = True
    return rig

# Repère « monde » -> axes locaux d'un os : colonnes = axes locaux exprimés dans le monde.
def bone_axes(rig):
    ax = {}
    for pb in rig.pose.bones:
        m = pb.bone.matrix_local.to_3x3()
        ax[pb.name] = [m.col[i].normalized() for i in range(3)]
    return ax

def pb_matrix(axes):
    m = Matrix.Identity(3)
    for i in range(3):
        for j in range(3):
            m[j][i] = axes[i][j]
    return m

def world_rot_to_local(axes, wx=0, wy=0, wz=0):
    """rotation voulue autour des axes du monde (degrés), convertie en Euler XYZ local de l'os."""
    R = Euler((math.radians(wx), math.radians(wy), math.radians(wz)), 'XYZ').to_matrix()
    M = pb_matrix(axes)
    Rl = M.inverted() @ R @ M
    return Rl.to_euler('XYZ')

# ------------------------------------------------------------------ personnage
VARIANTS = {
    "Equipage":  dict(suit="suit_ivory", suit2="suit_ivory_dark", accent="enamel", skin="skin_a", hair="hair_dark", hair_style="short"),
    "Labo":      dict(suit="suit_ivory", suit2="lab_white", accent="lab_mint", skin="skin_c", hair="hair_brown", hair_style="bun"),
    "Technique": dict(suit="tech_graphite", suit2="graphite", accent="tech_orange", skin="skin_b", hair="hair_dark", hair_style="curly"),
}

def build_character(v):
    V = VARIANTS[v]
    suit = mat("Suit_" + v, V["suit"], 0.7); suit2 = mat("Suit2_" + v, V["suit2"], 0.7)
    acc = mat("Accent_" + v, V["accent"], 0.55); skin = mat("Skin_" + v, V["skin"], 0.55)
    hair = mat("Hair_" + v, V["hair"], 0.8); boot = mat("Boot", "boot", 0.6)
    rub = mat("Strap", "rubber", 0.8); eye = mat("Eye", "eye", 0.3); steel = mat("Steel", "steel", 0.35, 0.6)
    sphere(v, "Hips", suit, (0, 0, 0.95), (0.165, 0.115, 0.12), 14, 8)
    tube(v, "Spine", suit, (0, 0, 1.00), (0, 0, 1.21), 0.15, 0.16, 14, flat=0.72)
    tube(v, "Chest", suit, (0, 0, 1.19), (0, 0, 1.40), 0.165, 0.185, 14, flat=0.70)
    sphere(v, "Chest", suit, (0, 0, 1.395), (0.19, 0.125, 0.06), 14, 6)
    tube(v, "Neck", skin, (0, 0, 1.40), (0, 0, 1.50), 0.05, 0.048, 10)
    tube(v, "Neck", suit2, (0, 0, 1.395), (0, 0, 1.44), 0.075, 0.07, 12)
    tube(v, "Hips", rub, (0, 0, 0.985), (0, 0, 1.025), 0.168, 0.168, 14, cap=False, flat=0.76)
    box(v, "Hips", steel, (0, -0.128, 1.005), (0.05, 0.012, 0.03))
    # tête stylisée, non identifiable
    sphere(v, "Head", skin, (0, -0.005, 1.615), (0.098, 0.105, 0.118), 16, 10)
    for x in (0.036, -0.036):
        sphere(v, "Head", eye, (x, -0.098, 1.625), (0.014, 0.008, 0.017), 8, 6)
        sphere(v, "Head", skin, (x * 2.75, -0.005, 1.61), (0.014, 0.022, 0.03), 8, 6)
    sphere(v, "Head", skin, (0, -0.108, 1.60), (0.013, 0.016, 0.016), 8, 6)
    box(v, "Head", eye, (0, -0.103, 1.562), (0.034, 0.006, 0.005))
    if V["hair_style"] == "short":
        sphere(v, "Head", hair, (0, 0.012, 1.655), (0.103, 0.108, 0.095), 16, 8)
    elif V["hair_style"] == "bun":
        sphere(v, "Head", hair, (0, 0.014, 1.655), (0.104, 0.11, 0.098), 16, 8)
        sphere(v, "Head", hair, (0, 0.115, 1.67), (0.045, 0.04, 0.045), 10, 6)
    else:
        sphere(v, "Head", hair, (0, 0.012, 1.66), (0.108, 0.112, 0.10), 16, 8)
        for i in range(7):
            a = i * math.tau / 7
            sphere(v, "Head", hair, (0.075 * math.cos(a), 0.02 + 0.07 * math.sin(a), 1.705), (0.035, 0.035, 0.03), 8, 6)
    for s, x in (("L", 1), ("R", -1)):
        h, t = BONE_POS[f"UpperArm.{s}"]
        sphere(v, f"UpperArm.{s}", suit, (0.185 * x, 0, 1.375), (0.066, 0.066, 0.066), 10, 6)
        tube(v, f"UpperArm.{s}", suit, h, t, 0.058, 0.05, 10)
        h, t = BONE_POS[f"Forearm.{s}"]
        sphere(v, f"Forearm.{s}", suit, h, (0.05, 0.05, 0.05), 10, 6)
        tube(v, f"Forearm.{s}", suit, h, t, 0.05, 0.04, 10)
        tube(v, f"Forearm.{s}", suit2, Vector(t) + Vector((0, 0, 0.03)), Vector(t) - Vector((0, 0, 0.005)), 0.043, 0.042, 10)
        h, t = BONE_POS[f"Hand.{s}"]
        sphere(v, f"Hand.{s}", skin, (h + t) / 2, (0.036, 0.024, 0.058), 10, 6)
        sphere(v, f"Hand.{s}", skin, Vector(h).lerp(Vector(t), 0.35) + Vector((-0.032 * x, -0.012, 0)), (0.014, 0.013, 0.024), 8, 6)
        h, t = BONE_POS[f"Thigh.{s}"]
        tube(v, f"Thigh.{s}", suit, h + Vector((0, 0, 0.03)), t, 0.08, 0.065, 10)
        h, t = BONE_POS[f"Shin.{s}"]
        sphere(v, f"Shin.{s}", suit, h, (0.066, 0.066, 0.066), 10, 6)
        tube(v, f"Shin.{s}", suit, h, t + Vector((0, 0, 0.06)), 0.063, 0.05, 10)
        tube(v, f"Shin.{s}", boot, (0.10 * x, 0, 0.17), (0.10 * x, 0, 0.07), 0.056, 0.058, 10)
        sphere(v, f"Foot.{s}", boot, (0.10 * x, -0.055, 0.055), (0.058, 0.125, 0.048), 10, 6)
        box(v, f"Foot.{s}", rub, (0.10 * x, -0.055, 0.012), (0.115, 0.25, 0.022), bevel=0.2)
        a0, a1 = BONE_POS[f"UpperArm.{s}"]
        tube(v, f"UpperArm.{s}", acc, Vector(a0).lerp(Vector(a1), 0.25), Vector(a0).lerp(Vector(a1), 0.38), 0.058, 0.057, 10, cap=False)
    for x in (0.085, -0.085):
        box(v, "Chest", suit2, (x, -0.112, 1.30), (0.075, 0.012, 0.08), bevel=0.15)
    box(v, "Chest", acc, (-0.085, -0.12, 1.315), (0.03, 0.004, 0.03))

    if v == "Equipage":
        box(v, "Chest", suit2, (0, -0.118, 1.27), (0.035, 0.008, 0.24))
        tube(v, "UpperArm.L", acc, (0.205, -0.055, 1.33), (0.205, -0.064, 1.33), 0.024, 0.024, 10)
    elif v == "Labo":
        tube(v, "Chest", suit2, (0, 0, 1.20), (0, 0, 1.405), 0.178, 0.195, 14, cap=False, flat=0.72)
        tube(v, "Spine", suit2, (0, 0, 1.02), (0, 0, 1.21), 0.166, 0.178, 14, cap=False, flat=0.74)
        tube(v, "Hips", suit2, (0, 0, 0.80), (0, 0, 1.03), 0.185, 0.17, 14, cap=False, flat=0.76)
        box(v, "Chest", acc, (0, -0.132, 1.30), (0.012, 0.006, 0.2))
        for x in (0.10, -0.10):
            box(v, "Hips", suit2, (x, -0.13, 0.90), (0.08, 0.012, 0.09), bevel=0.15)
        tube(v, "Chest", acc, (0.09, -0.135, 1.33), (0.09, -0.141, 1.33), 0.02, 0.02, 6)
        for s, x in (("L", 1), ("R", -1)):
            h, t = BONE_POS[f"UpperArm.{s}"]
            tube(v, f"UpperArm.{s}", suit2, h, Vector(h).lerp(Vector(t), 0.85), 0.064, 0.058, 10, cap=False)
    else:
        vest = mat("Tech_Vest", "graphite", 0.75)
        tube(v, "Chest", vest, (0, 0, 1.215), (0, 0, 1.395), 0.176, 0.193, 14, cap=False, flat=0.73)
        tube(v, "Spine", vest, (0, 0, 1.05), (0, 0, 1.22), 0.164, 0.176, 14, cap=False, flat=0.75)
        for z in (1.27, 1.33):
            tube(v, "Chest", acc, (0, 0, z), (0, 0, z + 0.022), 0.19, 0.19, 14, cap=False, flat=0.74)
        tube(v, "Hips", rub, (0, 0, 0.95), (0, 0, 1.03), 0.176, 0.176, 14, cap=False, flat=0.78)
        box(v, "Hips", steel, (0.15, -0.07, 0.93), (0.05, 0.035, 0.11), bevel=0.15)
        box(v, "Hips", acc, (-0.15, -0.07, 0.94), (0.05, 0.035, 0.09), bevel=0.15)
        for s, x in (("L", 1), ("R", -1)):
            sphere(v, f"Shin.{s}", rub, (0.10 * x, -0.055, 0.49), (0.06, 0.035, 0.065), 10, 6)

def join_parts(key, name, rig):
    items = PARTS[key]
    for o, b in items:
        vg = o.vertex_groups.new(name=b)
        vg.add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
    bpy.ops.object.select_all(action='DESELECT')
    for o, b in items: o.select_set(True)
    bpy.context.view_layer.objects.active = items[0][0]
    if len(items) > 1: bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name; obj.data.name = name
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66))
    bpy.ops.object.mode_set(mode='OBJECT')
    obj.data.uv_layers[0].name = "UVMap"
    obj.data.uv_layers.new(name="UVLightmap")
    for c in list(obj.users_collection): c.objects.unlink(obj)
    coll("Astronaut").objects.link(obj)
    obj.parent = rig
    md = obj.modifiers.new("Armature", 'ARMATURE'); md.object = rig
    orig_bone = {}
    for vt in obj.data.vertices:
        if vt.groups:
            orig_bone[vt.index] = obj.vertex_groups[max(vt.groups, key=lambda g: g.weight).group].name
    if not name.startswith("Prop_"):
        # skinning lissé (poids automatiques) pour que les articulations restent fermées en pose ;
        # les os d'accessoires ne déforment pas le corps.
        for b in rig.data.bones:
            if b.name.startswith("Prop_"): b.use_deform = False
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True); rig.select_set(True)
        bpy.context.view_layer.objects.active = rig
        bpy.ops.object.parent_set(type='ARMATURE_AUTO')
        for b in rig.data.bones: b.use_deform = True
        # retirer les modificateurs Armature en double éventuels
        arms = [m for m in obj.modifiers if m.type == 'ARMATURE']
        for m in arms[1:]: obj.modifiers.remove(m)
        # sommets non atteints par les poids automatiques (îlots fermés) : os d'origine de la pièce
        fixed = 0
        for vt in obj.data.vertices:
            if sum(g.weight for g in vt.groups) > 1e-4: continue
            best = orig_bone.get(vt.index, "Hips")
            vg = obj.vertex_groups.get(best) or obj.vertex_groups.new(name=best)
            vg.add([vt.index], 1.0, 'REPLACE'); fixed += 1
        print("poids corrigés", name, fixed)
    return obj

# ------------------------------------------------------------------ accessoires (skinnés rigidement, échelle animée par clip)
def cup(key):
    m = mat("Cup_Steel", "steel", 0.3, 0.7); c = mat("Coffee", "coffee", 0.3)
    cx, cy, cz = -0.245, -0.06, 0.79
    tube(key, "Prop_Cup", m, (cx, cy, cz - 0.045), (cx, cy, cz + 0.045), 0.034, 0.037, 12)
    tube(key, "Prop_Cup", c, (cx, cy, cz + 0.036), (cx, cy, cz + 0.038), 0.032, 0.032, 12)

def cards(key):
    cb = mat("Card_Back", "enamel", 0.6); cf = mat("Card_Face", "card", 0.6)
    for s, x in (("L", 1), ("R", -1)):
        for i in range(4):
            box(key, f"Prop_Cards_{s}", cb if s == "L" else cf, (0.235 * x - 0.012 * x * i, -0.045, 0.80), (0.004, 0.055, 0.08), rot=(0, 0.25 * x, 0))

def strap(key):
    r = mat("Strap", "rubber", 0.8); st = mat("Steel", "steel", 0.35, 0.6)
    for z, w, bone in ((1.27, 0.215, "Chest"), (0.66, 0.20, "Hips")):
        pb_ = "Prop_Strap" if bone == "Chest" else "Prop_Strap_Hips"
        box(key, pb_, r, (0, 0, z), (2 * w + 0.02, 0.27, 0.045))
        box(key, pb_, st, (0, -0.138 if bone == "Chest" else -0.128, z), (0.05, 0.008, 0.035))

def console(key):
    g = mat("Console", "console", 0.6); sc = mat("Screen", "screen", 0.3, 0, "screen", 1.5)
    sg = mat("Signal", "signal", 0.5); st = mat("Steel", "steel", 0.35, 0.6)
    box(key, "Prop_Console", g, (0, -0.66, 1.12), (0.9, 0.08, 0.55), bevel=0.05)
    box(key, "Prop_Console", sc, (0, -0.615, 1.21), (0.62, 0.006, 0.28))
    for i, x in enumerate((-0.25, -0.12, 0.12, 0.25)):
        box(key, "Prop_Console", sg if i == 0 else st, (x, -0.612, 0.95), (0.05, 0.012, 0.03))

# ------------------------------------------------------------------ animations
# Rotations exprimées autour des axes du MONDE en pose de repos (degrés) :
#   X : bascule avant/arrière (négatif = vers l'avant, -Y)
#   Y : écartement latéral (bras droit : positif = vers l'extérieur ; bras gauche : négatif = extérieur)
#   Z : rotation autour de la verticale.
# Déplacement de Root : (avant, haut, droite) en mètres.
PROP_BONES = {"cup": ["Prop_Cup"], "cards": ["Prop_Cards_L", "Prop_Cards_R"], "strap": ["Prop_Strap", "Prop_Strap_Hips"], "console": ["Prop_Console"]}

def animate(rig):
    AX = bone_axes(rig)
    def P(**kw):
        d = {n: False for n in PROP_BONES}; d.update(kw); return d

    def mg(f):
        ph = math.sin(f * math.tau); pc = math.cos(f * math.tau)
        r = {"Root": (-78 + 4 * ph, 0, 6 * pc), "Spine": (6 * ph, 0, 0), "Chest": (4 * ph, 0, 0), "Head": (55, 0, 8 * pc)}
        r["UpperArm.L"] = (-25 + 30 * ph, -35 - 15 * pc, 0); r["UpperArm.R"] = (-25 - 30 * ph, 35 + 15 * pc, 0)
        r["Forearm.L"] = (-30 - 15 * ph, 0, 0); r["Forearm.R"] = (-30 + 15 * ph, 0, 0)
        r["Thigh.L"] = (-15 * ph, 0, 0); r["Thigh.R"] = (15 * ph, 0, 0)
        r["Shin.L"] = (25 + 15 * pc, 0, 0); r["Shin.R"] = (25 - 15 * pc, 0, 0)
        return r, (0, 0.0, 0), P()

    def cafe(up, sip):
        r = {"UpperArm.R": (-25 - 15 * up, 12, 0), "Forearm.R": (-60 - 70 * up, 0, 0), "Hand.R": (-10 * up, 0, 0),
             "Head": (-4 * up + 12 * sip, 0, 0), "UpperArm.L": (-20, -12, 0), "Forearm.L": (-50, 0, 0),
             "Thigh.L": (-10, 0, 0), "Thigh.R": (-10, 0, 0), "Shin.L": (25, 0, 0), "Shin.R": (25, 0, 0), "Spine": (-3, 0, 0)}
        return r, (0, 0.0, 0), P(cup=True)

    def cons(a, b, look):
        r = {"UpperArm.L": (-45, -8, 0), "UpperArm.R": (-45, 8, 0),
             "Forearm.L": (-45 + 10 * a, 0, 0), "Forearm.R": (-45 + 10 * b, 0, 0),
             "Hand.L": (-10 * a, 0, 0), "Hand.R": (-10 * b, 0, 0),
             "Head": (14, 0, 10 * look), "Spine": (4, 0, 0),
             "Thigh.L": (-6, 0, 0), "Thigh.R": (-6, 0, 0), "Shin.L": (15, 0, 0), "Shin.R": (15, 0, 0)}
        return r, (0, 0, 0), P(console=True)

    def sleep(br):
        r = {"Root": (-90, 0, 0), "Chest": (-1.5 * br, 0, 0), "Spine": (-1 * br, 0, 0), "Head": (3, 0, 8),
             "UpperArm.L": (-35, -8, 0), "UpperArm.R": (-35, 8, 0),
             "Forearm.L": (-100, -35, 0), "Forearm.R": (-100, 35, 0),
             "Thigh.L": (-3, 0, 0), "Thigh.R": (-3, 0, 0), "Shin.L": (6, 0, 0), "Shin.R": (6, 0, 0)}
        return r, (0, 0.45, 0), P(strap=True)

    def cards(play, react):
        r = {"UpperArm.L": (-40, -12, 0), "Forearm.L": (-85, -20, 0),
             "UpperArm.R": (-40 - 20 * play, 12, 0), "Forearm.R": (-85 + 30 * play, 20, 0),
             "Head": (18 - 10 * react, 0, -6 * play), "Spine": (6 - 4 * react, 0, 0),
             "Thigh.L": (-75, 0, 0), "Thigh.R": (-75, 0, 0), "Shin.L": (80, 0, 0), "Shin.R": (80, 0, 0)}
        return r, (0, -0.38, 0), P(cards=True)

    def wave(w, n):
        r = {"UpperArm.R": (-10, 125, 0), "Forearm.R": (0, 35, 0), "Hand.R": (0, 0, 25 * w),
             "Head": (5 * n, 0, 6), "UpperArm.L": (0, -6, 0), "Forearm.L": (-12, 0, 0)}
        return r, (0, 0, 0), P()

    clips = {
        "Anim_Microgravite": (120, [(f, mg(f)) for f in (0, 0.25, 0.5, 0.75, 1.0)]),
        "Anim_Cafe": (120, [(0.0, cafe(0, 0)), (0.3, cafe(1, 0)), (0.45, cafe(1, 1)), (0.6, cafe(1, 0)), (0.85, cafe(0, 0)), (1.0, cafe(0, 0))]),
        "Anim_Console": (120, [(i / 8, cons([0, 1, 0, 1, 0, 1, 0, 1, 0][i], [1, 0, 1, 0, 1, 0, 1, 0, 1][i], [0, .5, 1, .5, 0, -.5, -1, -.5, 0][i])) for i in range(9)]),
        "Anim_Dormir_Sangle": (150, [(0.0, sleep(0)), (0.5, sleep(1)), (1.0, sleep(0))]),
        "Anim_Cartes": (120, [(0.0, cards(0, 0)), (0.3, cards(0, 0)), (0.45, cards(1, 0)), (0.55, cards(1, 0)), (0.7, cards(0, 1)), (0.85, cards(0, 0.4)), (1.0, cards(0, 0))]),
        "Anim_Saluer": (90, [(0.0, wave(0, 0)), (0.15, wave(1, 0)), (0.3, wave(-1, 1)), (0.45, wave(1, 0)), (0.6, wave(-1, 1)), (0.75, wave(0.5, 0)), (1.0, wave(0, 0))]),
    }
    rig.animation_data_create()
    lengths = {}
    for name, (length, keys) in clips.items():
        act = bpy.data.actions.new(name); act.use_fake_user = True
        rig.animation_data.action = act
        for f, (rots, mv, vis) in keys:
            frame = 1 + round(f * (length - 1))
            for pb in rig.pose.bones:
                wx, wy, wz = rots.get(pb.name, (0, 0, 0))
                pb.rotation_euler = world_rot_to_local(AX[pb.name], wx, wy, wz)
                pb.keyframe_insert("rotation_euler", frame=frame)
                pb.location = (0, 0, 0)
                pb.keyframe_insert("location", frame=frame)
                sc = 1.0
                for pn, bones in PROP_BONES.items():
                    if pb.name in bones and not vis.get(pn): sc = 0.001
                pb.scale = (sc, sc, sc)
                pb.keyframe_insert("scale", frame=frame)
            root = rig.pose.bones["Root"]
            fwd, up, right = mv
            M = pb_matrix(AX["Root"])
            root.location = M.inverted() @ Vector((right, -fwd, up))
            root.keyframe_insert("location", frame=frame)
        act.use_frame_range = True; act.frame_start = 1; act.frame_end = length
        tr = rig.animation_data.nla_tracks.new(); tr.name = name
        st = tr.strips.new(name, 1, act); st.name = name
        st.influence = 1.0
        lengths[name] = length
    rig.animation_data.action = None
    return lengths

# ------------------------------------------------------------------ scène
def setup_scene():
    sc = bpy.context.scene
    sc.render.fps = 30
    sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0
    stage = coll("Render_Stage_NoExport")
    bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 0, 0))
    fl = bpy.context.active_object; fl.name = "Stage_Floor"
    fl.data.materials.append(mat("Stage_Floor", "#8C8478", 0.8))
    for c in list(fl.users_collection): c.objects.unlink(fl)
    stage.objects.link(fl)
    bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 4, 0), rotation=(math.radians(90), 0, 0))
    bg = bpy.context.active_object; bg.name = "Stage_Back"
    bg.data.materials.append(mat("Stage_Back", "#B9A58A", 0.9))
    for c in list(bg.users_collection): c.objects.unlink(bg)
    stage.objects.link(bg)
    def light(name, kind, loc, energy, color, size=3.0, rot=None):
        ld = bpy.data.lights.new(name, kind); ld.energy = energy; ld.color = color
        if kind == 'AREA': ld.size = size
        if kind == 'SUN': ld.angle = math.radians(8)
        o = bpy.data.objects.new(name, ld); stage.objects.link(o); o.location = loc
        if rot: o.rotation_euler = rot
        return o
    # lumière chaude dorée de la baie Vénus (ref-07)
    light("Key_Venus", 'SUN', (3, -4, 5), 3.2, (1.0, 0.86, 0.66), rot=(math.radians(50), 0, math.radians(35)))
    light("Fill", 'AREA', (-3, -3, 2.5), 250, (1.0, 0.93, 0.85), 4)
    light("Rim", 'AREA', (0, 3, 3), 300, (1.0, 0.8, 0.6), 3)
    cam_d = bpy.data.cameras.new("Cam"); cam_d.lens = 50
    cam = bpy.data.objects.new("Cam", cam_d); stage.objects.link(cam); sc.camera = cam
    w = bpy.data.worlds.new("World"); w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.42, 0.28, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    sc.world = w
    try:
        sc.render.engine = 'BLENDER_EEVEE'
    except Exception:
        sc.render.engine = 'CYCLES'; sc.cycles.samples = 48
    sc.render.resolution_x = 1280; sc.render.resolution_y = 1280
    sc.render.image_settings.file_format = 'PNG'
    sc.view_settings.view_transform = 'AgX' if 'AgX' in [i.identifier for i in sc.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Filmic'
    return cam, fl, bg

def look_at(cam, target):
    d = Vector(target) - cam.location
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()

def set_clip(rig, name, frame):
    rig.animation_data.action = None
    for ob in [rig]:
        for tr in ob.animation_data.nla_tracks:
            tr.mute = (tr.name != name) if name else True
    if not name:
        for pb in rig.pose.bones:
            pb.rotation_euler = (0, 0, 0); pb.location = (0, 0, 0)
            hidden = pb.name.startswith("Prop_")
            pb.scale = (0.001, 0.001, 0.001) if hidden else (1, 1, 1)
    bpy.context.scene.frame_set(frame)
    bpy.context.view_layer.update()

def render(cam, path, loc, target, floor_z=0.0, floor=None):
    cam.location = loc; look_at(cam, target)
    if floor is not None: floor.location.z = floor_z
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)

def tris(obj):
    dg = bpy.context.evaluated_depsgraph_get()
    me = obj.evaluated_get(dg).to_mesh()
    me.calc_loop_triangles()
    n = len(me.loop_triangles)
    obj.evaluated_get(dg).to_mesh_clear()
    return n

def export(rig, variant, meshes):
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    for m in meshes: m.select_set(True)
    bpy.context.view_layer.objects.active = rig
    glb = os.path.join(OUT, f"Astronaut_{variant}.glb")
    kw = dict(filepath=glb, export_format='GLB', use_selection=True, export_yup=True, export_apply=False,
              export_animations=True, export_skins=True, export_texcoords=True)
    try:
        bpy.ops.export_scene.gltf(**kw, export_animation_mode='NLA_TRACKS', export_force_sampling=True)
    except TypeError as e:
        print("gltf kw", e); bpy.ops.export_scene.gltf(**kw)
    fbx = os.path.join(OUT, f"Astronaut_{variant}.fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, axis_forward='-Z', axis_up='Y',
                             apply_scale_options='FBX_SCALE_ALL', bake_anim=True,
                             bake_anim_use_all_bones=True, bake_anim_use_nla_strips=True,
                             bake_anim_use_all_actions=False, add_leaf_bones=False,
                             object_types={'ARMATURE', 'MESH'}, mesh_smooth_type='FACE')

PROPS = {}

def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig = build_armature()
    chars = {}
    for v in VARIANTS:
        build_character(v)
        chars[v] = join_parts(v, "Astronaut_" + v, rig)
    for pn, fn in (("cup", cup), ("cards", cards), ("strap", strap), ("console", console)):
        fn("PROP_" + pn)
        PROPS[pn] = join_parts("PROP_" + pn, "Prop_" + pn.capitalize(), rig)
    src = bpy.data.collections.get("SRC")
    if src: bpy.data.collections.remove(src)
    lengths = animate(rig)
    cam, floor, bg = setup_scene()

    report = {"task": "T-000812", "blender": bpy.app.version_string, "variants": {}, "animations": lengths}
    for v, o in chars.items():
        o.modifiers.new("Triangulate", 'TRIANGULATE')
    bpy.context.view_layer.update()
    for v, o in chars.items():
        report["variants"][v] = {"triangles": tris(o), "materials": len(o.data.materials),
                                 "bones_weighted": len(o.vertex_groups)}
    report["props_triangles"] = {n: tris(p) for n, p in PROPS.items()}
    report["bones"] = [b.name for b in rig.data.bones]

    # exports : une variante par fichier, avec le rig, les accessoires et les 6 clips
    for v, o in chars.items():
        for v2, o2 in chars.items():
            o2.hide_set(v2 != v); o2.select_set(v2 == v)
        export(rig, v, [o] + list(PROPS.values()))
    for o in chars.values(): o.hide_set(False)

    # rendus : 3 variantes côte à côte (repos), puis poses clés
    set_clip(rig, None, 1)
    offs = {"Equipage": -1.0, "Labo": 0.0, "Technique": 1.0}
    for v, o in chars.items(): o.location.x = offs[v]
    for p in PROPS.values(): p.hide_render = True
    render(cam, os.path.join(REN, "astronaut_3_variantes.png"), (0.6, -5.6, 1.5), (0, 0, 0.9), floor=floor)
    for v, o in chars.items():
        for v2, o2 in chars.items(): o2.hide_render = (v2 != v)
        o.location.x = 0
        render(cam, os.path.join(REN, f"variante_{v.lower()}_face.png"), (1.3, -3.2, 1.35), (0, 0, 0.95), floor=floor)
        render(cam, os.path.join(REN, f"variante_{v.lower()}_dos.png"), (-1.4, 3.2, 1.5), (0, 0, 0.95), floor=floor)
        o.location.x = offs[v]
    for o in chars.values(): o.hide_render = False; o.location.x = 0

    # poses clés : une variante par animation pour montrer les trois tenues
    shots = [
        ("Anim_Microgravite", 30, "Equipage", (2.4, -2.8, 1.9), (0, 0.1, 0.95), -3.0),
        ("Anim_Cafe", 54, "Labo", (1.7, -3.0, 1.5), (0, 0, 1.0), 0.0),
        ("Anim_Console", 30, "Technique", (2.3, 2.2, 1.9), (0, -0.3, 1.1), 0.0),
        ("Anim_Dormir_Sangle", 75, "Equipage", (2.3, -1.8, 2.6), (0, 0.85, 0.45), 0.0),
        ("Anim_Cartes", 54, "Labo", (1.6, -2.8, 1.5), (0, -0.1, 0.8), 0.0),
        ("Anim_Saluer", 40, "Technique", (1.3, -3.3, 1.45), (0, 0, 1.0), 0.0),
    ]
    for clip, frame, v, loc, tgt, fz in shots:
        for p in PROPS.values(): p.hide_render = False
        for v2, o2 in chars.items(): o2.hide_render = (v2 != v)
        set_clip(rig, clip, frame)
        render(cam, os.path.join(REN, f"pose_{clip.replace('Anim_', '').lower()}_{v.lower()}.png"), loc, tgt, floor_z=fz, floor=floor)
    for o in chars.values(): o.hide_render = False

    # état d'enregistrement : repos, variante Équipage visible, accessoires masqués
    set_clip(rig, None, 1)
    for v, o in chars.items():
        o.hide_render = (v != "Equipage"); o.hide_set(v != "Equipage")
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "Astronaut.blend"))
    with open(os.path.join(OUT, "checks.json"), "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2, ensure_ascii=False)
    print("REPORT", json.dumps(report))

main()
