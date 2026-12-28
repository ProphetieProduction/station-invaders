# Le Petit (echantillon de glue) + capsule de confinement lumineuse du labo Halden Instruments
# T-000813 - Station Invaders (PICO Space Program)
#
# Script Blender reproductible (Blender 5.2 LTS, mode headless) :
#   blender -b --factory-startup -P build_kid_sample.py
#
# Produit, dans le dossier du script :
#   KidSample.blend, KidSample.glb, KidSample.fbx (Petit + capsule),
#   textures/T_*.png (PBR), kidsample_01_petit.png, kidsample_02_capsule.png,
#   kidsample_03_appel_echelle.png, kidsample_mesures.json
#
# Echelle : 1 unite = 1 m. Petit = 2,8 cm de haut (bebe de la glue de 6 cm),
# pose sur z = 0, face vers -Y (Blender).
# Animation : action "Kid_Appel" (48 images, 24 i/s, boucle de 2 s) :
# deux pulsations douces du corps et du noyau lumineux, petit bond d'appel,
# bras de gelee qui se tendent vers l'avant, bouche qui s'ouvre, clignement.

import bpy
import bmesh
import json
import math
import os
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
TEX = os.path.join(HERE, "textures")
os.makedirs(TEX, exist_ok=True)

KID = "Prop_KidSample_Petit"
CORE = "Prop_KidSample_Noyau"
CAP = "Prop_KidSample_Capsule"
ROOT = "Prop_KidSample"
H_KID = 0.028
FPS = 24
F_END = 49  # image 49 = image 1 (boucle)

BLACK = (0.012, 0.011, 0.013, 1.0)
WHITE = (1.0, 1.0, 1.0, 1.0)
MOUTH = (0.30, 0.06, 0.10, 1.0)
BLUSH = (0.95, 0.55, 0.62, 1.0)

# Capsule
CAP_X = 0.0
GLASS_R = 0.0225
GLASS_Z0, GLASS_Z1 = 0.0095, 0.0505
FLOOR_Z = 0.0130
BASE_TOP = 0.0125


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    try:
        bpy.context.preferences.filepaths.save_version = 0
    except Exception:
        pass
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    sc.unit_settings.scale_length = 1.0
    sc.unit_settings.length_unit = 'CENTIMETERS'
    sc.render.fps = FPS
    sc.frame_start = 1
    sc.frame_end = F_END
    return sc


def set_input(node, names, value):
    for n in names:
        if n in node.inputs:
            node.inputs[n].default_value = value
            return True
    return False


def new_coll(name, parent=None):
    c = bpy.data.collections.new(name)
    (parent or bpy.context.scene.collection).children.link(c)
    return c


# --------------------------------------------------------------------------
# Textures PBR (generees par Blender, reproductibles)
# --------------------------------------------------------------------------

def save_img(name, w, h, pixels, non_color):
    img = bpy.data.images.new(name, w, h, alpha=False, float_buffer=False)
    if non_color:
        img.colorspace_settings.name = 'Non-Color'
    img.pixels.foreach_set(pixels)
    img.filepath_raw = os.path.join(TEX, name + ".png")
    img.file_format = 'PNG'
    img.save()
    return img


def hsh(i, j, seed):
    n = (i * 374761393 + j * 668265263 + seed * 2246822519) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    n ^= n >> 16
    return (n & 0xFFFF) / 65535.0


def vnoise(u, v, freq, seed):
    x, y = u * freq, v * freq
    i, j = int(math.floor(x)), int(math.floor(y))
    fx, fy = x - i, y - j
    fx = fx * fx * (3 - 2 * fx)
    fy = fy * fy * (3 - 2 * fy)
    a = hsh(i % freq, j % freq, seed)
    b = hsh((i + 1) % freq, j % freq, seed)
    c = hsh(i % freq, (j + 1) % freq, seed)
    d = hsh((i + 1) % freq, (j + 1) % freq, seed)
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(u, v, freq, seed, octaves=3):
    s, amp, tot = 0.0, 1.0, 0.0
    for o in range(octaves):
        s += amp * vnoise(u, v, freq * (2 ** o), seed + o * 17)
        tot += amp
        amp *= 0.5
    return s / tot


def make_textures(size=512):
    n = size
    out = {}
    # --- Gel du Petit : aqua-menthe, marbrures douces, micro-bulles ---
    bc, nrm, orm, emi = [], [], [], []
    height = [[0.0] * n for _ in range(n)]
    for j in range(n):
        v = j / n
        for i in range(n):
            u = i / n
            m = fbm(u, v, 4, 11)
            bub = vnoise(u, v, 24, 5)
            spot = max(0.0, bub - 0.80) * 4.0
            height[j][i] = 0.25 * m + spot
            r = 0.56 + 0.10 * (m - 0.5) + 0.10 * spot
            g = 0.90 + 0.05 * (m - 0.5) + 0.04 * spot
            b = 0.79 + 0.06 * (m - 0.5) + 0.10 * spot
            bc += [min(1, r), min(1, g), min(1, b), 1.0]
            e = 0.10 + 0.08 * m + 0.25 * spot
            emi += [0.30 * e, 0.95 * e, 0.72 * e, 1.0]
            rough = 0.05 + 0.05 * m + 0.03 * spot
            orm += [1.0, rough, 0.0, 1.0]
    out["T_KidSample_Gel_BaseColor"] = save_img("T_KidSample_Gel_BaseColor", n, n, bc, False)
    out["T_KidSample_Gel_Emission"] = save_img("T_KidSample_Gel_Emission", n, n, emi, False)
    out["T_KidSample_Gel_ORM"] = save_img("T_KidSample_Gel_ORM", n, n, orm, True)
    out["T_KidSample_Gel_Normal"] = save_img("T_KidSample_Gel_Normal", n, n, normal_from_height(height, 1.2), True)

    # --- Capsule : atlas 2x2 (u,v) ---
    # (0,0) graphite | (1,0) acier brosse | (0,1) ivoire | (1,1) anneau lumineux
    n = 1024
    bc, nrm, orm, emi = [], [], [], []
    height = [[0.0] * n for _ in range(n)]
    kind = [[0] * n for _ in range(n)]
    for j in range(n):
        v = j / n
        for i in range(n):
            u = i / n
            qx, qy = (1 if u >= 0.5 else 0), (1 if v >= 0.5 else 0)
            lu, lv = (u - 0.5 * qx) * 2, (v - 0.5 * qy) * 2
            k = qx + 2 * qy
            kind[j][i] = k
            grain = hsh(i, j, 3)
            if k == 0:  # graphite, leger grain moule
                m = fbm(lu, lv, 8, 21)
                c = 0.17 + 0.03 * (m - 0.5) + 0.01 * (grain - 0.5)
                bc += [c * 1.02, c, c * 0.96, 1.0]
                orm += [1.0, 0.55 + 0.08 * m, 0.0, 1.0]
                emi += [0, 0, 0, 1.0]
                height[j][i] = 0.15 * m + 0.05 * grain
            elif k == 1:  # acier brosse horizontal
                streak = vnoise(lu * 0.02, lv, 64, 31) * 0.6 + vnoise(lu * 0.01, lv, 128, 32) * 0.4
                c = 0.76 + 0.08 * (streak - 0.5)
                bc += [c * 1.0, c * 0.99, c * 0.955, 1.0]
                orm += [1.0, 0.30 + 0.10 * streak, 1.0, 1.0]
                emi += [0, 0, 0, 1.0]
                height[j][i] = 0.08 * streak
            elif k == 2:  # ivoire satine
                m = fbm(lu, lv, 6, 41)
                bc += [0.87 + 0.03 * (m - 0.5), 0.84 + 0.03 * (m - 0.5), 0.77 + 0.03 * (m - 0.5), 1.0]
                orm += [1.0, 0.38 + 0.06 * m, 0.0, 1.0]
                emi += [0, 0, 0, 1.0]
                height[j][i] = 0.1 * m
            else:  # anneau lumineux aqua-menthe, stries verticales douces
                stripe = 0.5 + 0.5 * math.sin(lu * math.pi * 2 * 12)
                glow = 0.75 + 0.25 * stripe
                bc += [0.45, 0.92, 0.80, 1.0]
                orm += [1.0, 0.2, 0.0, 1.0]
                emi += [0.35 * glow, 1.0 * glow, 0.78 * glow, 1.0]
                height[j][i] = 0.05 * stripe
    out["T_KidSample_Capsule_BaseColor"] = save_img("T_KidSample_Capsule_BaseColor", n, n, bc, False)
    out["T_KidSample_Capsule_ORM"] = save_img("T_KidSample_Capsule_ORM", n, n, orm, True)
    out["T_KidSample_Capsule_Emission"] = save_img("T_KidSample_Capsule_Emission", n, n, emi, False)
    out["T_KidSample_Capsule_Normal"] = save_img("T_KidSample_Capsule_Normal", n, n, normal_from_height(height, 1.0), True)

    # verre : legeres trainees verticales, rugosite tres faible
    n = 512
    bc, orm, nrm = [], [], []
    height = [[0.0] * n for _ in range(n)]
    for j in range(n):
        v = j / n
        for i in range(n):
            u = i / n
            s = vnoise(u, v * 0.05, 32, 51)
            bc += [0.90, 0.97, 0.95, 1.0]
            orm += [1.0, 0.02 + 0.04 * s, 0.0, 1.0]
            height[j][i] = 0.04 * s
    out["T_KidSample_Glass_BaseColor"] = save_img("T_KidSample_Glass_BaseColor", n, n, bc, False)
    out["T_KidSample_Glass_ORM"] = save_img("T_KidSample_Glass_ORM", n, n, orm, True)
    out["T_KidSample_Glass_Normal"] = save_img("T_KidSample_Glass_Normal", n, n, normal_from_height(height, 0.4), True)
    return out


def normal_from_height(hmap, strength):
    n = len(hmap)
    px = []
    for j in range(n):
        for i in range(n):
            hl = hmap[j][(i - 1) % n]
            hr = hmap[j][(i + 1) % n]
            hd = hmap[(j - 1) % n][i]
            hu = hmap[(j + 1) % n][i]
            dx = (hr - hl) * strength
            dy = (hu - hd) * strength
            nx, ny, nz = -dx, -dy, 1.0
            l = math.sqrt(nx * nx + ny * ny + nz * nz)
            px += [0.5 + 0.5 * nx / l, 0.5 + 0.5 * ny / l, 0.5 + 0.5 * nz / l, 1.0]
    return px


# --------------------------------------------------------------------------
# Materiaux
# --------------------------------------------------------------------------

def tex_node(nt, img, loc):
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = img
    t.location = loc
    return t


def orm_nodes(nt, img, bsdf, loc=(-600, -300)):
    t = tex_node(nt, img, loc)
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    sep.location = (loc[0] + 300, loc[1])
    nt.links.new(t.outputs["Color"], sep.inputs["Color"])
    nt.links.new(sep.outputs["Green"], bsdf.inputs["Roughness"])
    nt.links.new(sep.outputs["Blue"], bsdf.inputs["Metallic"])
    return t


def normal_node(nt, img, bsdf, strength=0.5, loc=(-600, -650)):
    t = tex_node(nt, img, loc)
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nm.location = (loc[0] + 300, loc[1])
    nm.inputs["Strength"].default_value = strength
    nt.links.new(t.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])


def mat_gel(T):
    m = bpy.data.materials.new("M_KidSample_Gel_AquaMenthe")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    tb = tex_node(nt, T["T_KidSample_Gel_BaseColor"], (-900, 300))
    # legere iridescence de bord rose-lilas (Fresnel)
    lw = nt.nodes.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.30
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = 'RGBA'
    mix.blend_type = 'MIX'
    ramp = nt.nodes.new("ShaderNodeMapRange")
    ramp.inputs["From Min"].default_value = 0.35
    ramp.inputs["From Max"].default_value = 0.95
    nt.links.new(lw.outputs["Facing"], ramp.inputs["Value"])
    nt.links.new(ramp.outputs["Result"], mix.inputs["Factor"])
    nt.links.new(tb.outputs["Color"], mix.inputs[6])
    mix.inputs[7].default_value = (0.80, 0.55, 0.92, 1.0)
    nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
    set_input(bsdf, ["IOR"], 1.36)
    set_input(bsdf, ["Transmission Weight", "Transmission"], 0.88)
    set_input(bsdf, ["Coat Weight", "Clearcoat"], 1.0)
    set_input(bsdf, ["Coat Roughness", "Clearcoat Roughness"], 0.03)
    orm_nodes(nt, T["T_KidSample_Gel_ORM"], bsdf)
    normal_node(nt, T["T_KidSample_Gel_Normal"], bsdf, 0.25)
    te = tex_node(nt, T["T_KidSample_Gel_Emission"], (-900, -950))
    nt.links.new(te.outputs["Color"], bsdf.inputs["Emission Color"])
    set_input(bsdf, ["Emission Strength"], 0.35)
    for attr in ("use_raytrace_refraction", "use_screen_refraction", "use_transparent_shadow"):
        if hasattr(m, attr):
            try:
                setattr(m, attr, True)
            except Exception:
                pass
    m.diffuse_color = (0.45, 0.88, 0.74, 0.6)
    return m


def mat_core():
    m = bpy.data.materials.new("M_KidSample_Noyau")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    set_input(bsdf, ["Base Color"], (0.55, 1.0, 0.85, 1.0))
    set_input(bsdf, ["Emission Color", "Emission"], (0.45, 1.0, 0.80, 1.0))
    set_input(bsdf, ["Emission Strength"], 3.0)
    set_input(bsdf, ["Roughness"], 0.3)
    m.diffuse_color = (0.5, 1.0, 0.82, 1.0)
    return m


def mat_face():
    m = bpy.data.materials.new("M_KidSample_Visage")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    attr = nt.nodes.new("ShaderNodeAttribute")
    attr.attribute_type = 'GEOMETRY'
    attr.attribute_name = "Col"
    nt.links.new(attr.outputs["Color"], bsdf.inputs["Base Color"])
    set_input(bsdf, ["Roughness"], 0.08)
    set_input(bsdf, ["Coat Weight", "Clearcoat"], 0.9)
    m.diffuse_color = (0.02, 0.02, 0.025, 1.0)
    return m


def mat_capsule(T):
    m = bpy.data.materials.new("M_KidSample_Capsule")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    tb = tex_node(nt, T["T_KidSample_Capsule_BaseColor"], (-900, 300))
    nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])
    orm_nodes(nt, T["T_KidSample_Capsule_ORM"], bsdf)
    normal_node(nt, T["T_KidSample_Capsule_Normal"], bsdf, 0.4)
    te = tex_node(nt, T["T_KidSample_Capsule_Emission"], (-900, -950))
    nt.links.new(te.outputs["Color"], bsdf.inputs["Emission Color"])
    set_input(bsdf, ["Emission Strength"], 4.0)
    return m


def mat_glass(T):
    m = bpy.data.materials.new("M_KidSample_Verre")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    tb = tex_node(nt, T["T_KidSample_Glass_BaseColor"], (-900, 300))
    nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])
    orm_nodes(nt, T["T_KidSample_Glass_ORM"], bsdf)
    normal_node(nt, T["T_KidSample_Glass_Normal"], bsdf, 0.15)
    set_input(bsdf, ["Transmission Weight", "Transmission"], 1.0)
    set_input(bsdf, ["IOR"], 1.45)
    set_input(bsdf, ["Alpha"], 0.18)
    for attr in ("use_raytrace_refraction", "use_screen_refraction", "use_transparent_shadow"):
        if hasattr(m, attr):
            try:
                setattr(m, attr, True)
            except Exception:
                pass
    try:
        m.surface_render_method = 'BLENDED'
    except Exception:
        pass
    m.diffuse_color = (0.85, 0.95, 0.93, 0.2)
    return m


def mat_simple(name, color, rough=0.5):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    set_input(b, ["Base Color"], color)
    set_input(b, ["Roughness"], rough)
    return m


# --------------------------------------------------------------------------
# Utilitaires maillage
# --------------------------------------------------------------------------

def mesh_from_bm(bm, name, coll, mats):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name + "_mesh")
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    for m in mats:
        me.materials.append(m)
    return ob


def uv_project(ob, fn):
    me = ob.data
    uv = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            vi = me.loops[li].vertex_index
            uv.data[li].uv = fn(me.vertices[vi].co, poly)


def quad_uv(u, v, q, margin=0.02):
    # atlas 2x2 ; q = (qx, qy)
    qx, qy = q
    return (0.5 * qx + margin + u * (0.5 - 2 * margin),
            0.5 * qy + margin + v * (0.5 - 2 * margin))


# --------------------------------------------------------------------------
# Le Petit
# --------------------------------------------------------------------------

SEG = 48
RINGS = 30
LOBES = 7


def kid_radius(t):
    # goutte ronde de bebe : large en bas, sommet bien rond
    s = math.sin(math.pi * (t ** 0.72))
    return 0.0136 * (s ** 0.50) * (1.0 - 0.04 * t)


def build_kid_body(coll, mat):
    bm = bmesh.new()
    rings = []
    arm_group = []
    for j in range(1, RINGS):
        t = j / RINGS
        z = H_KID * t
        r = kid_radius(t)
        ring = []
        for i in range(SEG):
            a = 2 * math.pi * i / SEG
            rr, zz = r, z
            if t < 0.20:
                w = (1.0 - t / 0.20) ** 1.5
                lobe = math.cos(LOBES * a)
                rr += 0.0013 * w * lobe
                zz -= 0.0005 * w * max(0.0, lobe)
            ring.append(bm.verts.new((rr * math.cos(a), rr * math.sin(a), max(zz, 0.0))))
        rings.append(ring)
    bottom = bm.verts.new((0, 0, 0.0))
    top = bm.verts.new((0, 0, H_KID))
    for k in range(len(rings) - 1):
        for i in range(SEG):
            i2 = (i + 1) % SEG
            bm.faces.new((rings[k][i], rings[k][i2], rings[k + 1][i2], rings[k + 1][i]))
    for i in range(SEG):
        i2 = (i + 1) % SEG
        bm.faces.new((bottom, rings[0][i2], rings[0][i]))
        bm.faces.new((top, rings[-1][i], rings[-1][i2]))

    # petits bras de gelee, replies contre le corps, un peu vers l'avant
    arms = {}
    for side, sx in (("G", -1), ("D", 1)):
        res = bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=1.0)
        vs = res["verts"]
        rot = Matrix.Rotation(sx * math.radians(-22), 4, 'Y') @ Matrix.Rotation(math.radians(32), 4, 'X')
        c = Vector((sx * 0.0122, -0.0056, 0.0124))
        for v in vs:
            p = Vector((v.co.x * 0.0032, v.co.y * 0.0028, v.co.z * 0.0056))
            v.co = c + rot @ p
        arms["bras_" + side] = vs

    bm.verts.index_update()
    groups = {k: [v.index for v in vs] for k, vs in arms.items()}
    ob = mesh_from_bm(bm, KID, coll, [mat])
    for name, idx in groups.items():
        vg = ob.vertex_groups.new(name=name)
        vg.add(idx, 1.0, 'REPLACE')
    uv_project(ob, lambda co, poly: (0.5 + math.atan2(co.x, -co.y) / (2 * math.pi),
                                     max(0.0, min(1.0, co.z / H_KID))))
    return ob


def bvh_of(ob):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bvh = BVHTree.FromBMesh(bm)
    bm.free()
    return bvh


def front_y(bvh, x, z):
    loc, nrm, idx, dist = bvh.ray_cast(Vector((x, -0.1, z)), Vector((0, 1, 0)))
    if loc is None:
        return -0.010
    return loc.y


def build_face(coll, mat, bvh):
    bm = bmesh.new()
    parts = []

    def sphere(name, center, radii, color, seg=24, rings=14):
        res = bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1.0)
        for v in res["verts"]:
            v.co = Vector((center[0] + v.co.x * radii[0],
                           center[1] + v.co.y * radii[1],
                           center[2] + v.co.z * radii[2]))
        parts.append((name, list(res["verts"]), color))

    # grands yeux de bebe, tres rapproches, hauts sur la goutte
    eye_dx, eye_z = 0.0046, 0.0162
    eye_r = (0.0035, 0.0022, 0.0043)
    for side, sx in (("G", -1), ("D", 1)):
        x = sx * eye_dx
        ys = front_y(bvh, x, eye_z)
        sphere("oeil_" + side, (x, ys + 0.0009, eye_z), eye_r, BLACK)
        sphere("reflet_" + side, (x - sx * 0.0011, ys + 0.0009 - 0.0019, eye_z + 0.0017),
               (0.0013, 0.0006, 0.0016), WHITE, 12, 8)
        sphere("reflet2_" + side, (x + sx * 0.0010, ys + 0.0009 - 0.0017, eye_z - 0.0018),
               (0.00055, 0.0004, 0.0006), WHITE, 10, 6)
        # joues roses
        cx = sx * 0.0084
        cz = 0.0124
        cy = front_y(bvh, cx, cz)
        sphere("joue_" + side, (cx, cy + 0.0004, cz), (0.0019, 0.0005, 0.0012), BLUSH, 14, 8)

    # petite bouche en "o" d'appel, juste sous les yeux
    mz = 0.0098
    my = front_y(bvh, 0.0, mz)
    sphere("bouche", (0.0, my + 0.0003, mz), (0.0013, 0.0006, 0.0015), MOUTH, 16, 10)

    bm.verts.index_update()
    groups = {name: [v.index for v in vs] for name, vs, c in parts}
    colors = {}
    for name, vs, c in parts:
        for v in vs:
            colors[v.index] = c
    ob = mesh_from_bm(bm, KID + "_Visage", coll, [mat])
    attr = ob.data.color_attributes.new("Col", 'FLOAT_COLOR', 'POINT')
    for i in range(len(ob.data.vertices)):
        attr.data[i].color = colors.get(i, BLACK)
    for name, idx in groups.items():
        vg = ob.vertex_groups.new(name=name)
        vg.add(idx, 1.0, 'REPLACE')
    return ob


def join(a, b):
    bpy.ops.object.select_all(action='DESELECT')
    a.select_set(True)
    b.select_set(True)
    bpy.context.view_layer.objects.active = a
    bpy.ops.object.join()
    return a


def build_core(coll, mat):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * 0.0036, v.co.y * 0.0036, v.co.z * 0.0042 + 0.0115))
    ob = mesh_from_bm(bm, CORE, coll, [mat])
    return ob


# --------------------------------------------------------------------------
# Shape keys et animation d'appel
# --------------------------------------------------------------------------

def vgroup_indices(ob, name):
    vg = ob.vertex_groups.get(name)
    if vg is None:
        return set()
    gi = vg.index
    return {v.index for v in ob.data.vertices if any(g.group == gi for g in v.groups)}


def add_shape_keys(ob):
    ob.shape_key_add(name="Basis", from_mix=False)
    base = [v.co.copy() for v in ob.data.vertices]
    eyes = {s: vgroup_indices(ob, "oeil_" + s) for s in "GD"}
    refl = set()
    for s in "GD":
        refl |= vgroup_indices(ob, "reflet_" + s) | vgroup_indices(ob, "reflet2_" + s)
        eyes[s] = eyes[s] | vgroup_indices(ob, "reflet_" + s) | vgroup_indices(ob, "reflet2_" + s)
    mouth = vgroup_indices(ob, "bouche")
    arms = {s: vgroup_indices(ob, "bras_" + s) for s in "GD"}
    face_all = set(mouth)
    for s in "GD":
        face_all |= eyes[s] | vgroup_indices(ob, "joue_" + s)
    body = {i for i in range(len(base))} - face_all - arms["G"] - arms["D"]

    def key(name, fn):
        kb = ob.shape_key_add(name=name, from_mix=False)
        for i, co in enumerate(base):
            kb.data[i].co = fn(i, co.copy())
        kb.value = 0.0

    def pulse(i, co):
        if i in body or i in arms["G"] or i in arms["D"]:
            t = co.z / H_KID
            s = 1.0 + 0.07 * (1.0 - 0.5 * t)
            return Vector((co.x * s, co.y * s, co.z * (1.0 - 0.05)))
        return co

    def appel(i, co):
        # bras tendus vers l'avant (-Y) et un peu vers le haut, corps qui se redresse
        for s, sx in (("G", -1), ("D", 1)):
            if i in arms[s]:
                c = Vector((sx * 0.0122, -0.0056, 0.0124))
                d = co - c
                d = Matrix.Rotation(math.radians(-55), 3, 'X') @ d
                d.z *= 1.15
                return c + d + Vector((sx * 0.0010, -0.0040, 0.0020))
        if i in body:
            t = co.z / H_KID
            return Vector((co.x * (1.0 - 0.03 * t), co.y * (1.0 - 0.03 * t) - 0.0006 * t, co.z * (1.0 + 0.06)))
        if i in mouth:
            c = Vector((0.0, co.y, 0.0098))
            return Vector((co.x * 1.35, co.y, 0.0098 + (co.z - 0.0098) * 1.45))
        return co

    def blink(i, co):
        for s in "GD":
            if i in eyes[s]:
                zc = 0.0162
                return Vector((co.x, co.y, zc + (co.z - zc) * 0.08))
        return co

    key("pulse", pulse)
    key("appel", appel)
    key("clin_oeil", blink)


def fcurves_of(act):
    fcs = []
    if hasattr(act, "fcurves"):
        try:
            fcs = list(act.fcurves)
        except Exception:
            fcs = []
    if not fcs:
        for layer in getattr(act, "layers", []):
            for strip in layer.strips:
                for cb in getattr(strip, "channelbags", []):
                    fcs += list(cb.fcurves)
    return fcs


def animate(kid, core, glass_mat_unused=None):
    sk = kid.data.shape_keys
    keys = [
        # frame, pulse, appel, clin
        (1, 0.0, 0.0, 0.0),
        (7, 1.0, 0.15, 0.0),
        (13, 0.0, 0.35, 0.0),
        (18, 0.0, 1.0, 0.0),
        (27, 0.6, 1.0, 0.0),
        (31, 0.2, 0.9, 1.0),
        (34, 0.0, 0.8, 0.0),
        (41, 0.0, 0.25, 0.0),
        (49, 0.0, 0.0, 0.0),
    ]
    for f, p, a, c in keys:
        sk.key_blocks["pulse"].value = p
        sk.key_blocks["appel"].value = a
        sk.key_blocks["clin_oeil"].value = c
        for n in ("pulse", "appel", "clin_oeil"):
            sk.key_blocks[n].keyframe_insert("value", frame=f)
    sk.animation_data.action.name = "Kid_Appel_Formes"

    # petit bond d'appel (saut doux) au moment ou les bras se tendent
    hops = [(1, 0.0), (13, 0.0), (18, 0.0032), (23, 0.0), (26, 0.0012), (29, 0.0), (49, 0.0)]
    for f, z in hops:
        kid.location = (kid.location.x, kid.location.y, FLOOR_Z + z)
        kid.keyframe_insert("location", frame=f)
    kid.animation_data.action.name = "Kid_Appel"

    # noyau lumineux qui pulse en synchronie
    for f, p, a, c in keys:
        s = 1.0 + 0.35 * p + 0.15 * a
        core.scale = (s, s, s)
        core.location = (kid.location.x, kid.location.y, kid.location.z)
        core.keyframe_insert("scale", frame=f)
    # suivre le bond
    for f, z in hops:
        core.location = (kid.location.x, kid.location.y, FLOOR_Z + z)
        core.keyframe_insert("location", frame=f)
    core.animation_data.action.name = "Kid_Appel_Noyau"

    for ob in (kid, core):
        for fc in fcurves_of(ob.animation_data.action):
            for kp in fc.keyframe_points:
                kp.interpolation = 'BEZIER'
    for fc in fcurves_of(sk.animation_data.action):
        for kp in fc.keyframe_points:
            kp.interpolation = 'BEZIER'


# --------------------------------------------------------------------------
# Capsule de confinement
# --------------------------------------------------------------------------

def lathe(bm, profile, seg, mat_index, cx=0.0, closed_bottom=False, closed_top=False):
    """profile : liste (r, z). Retourne les faces creees."""
    rings = []
    for r, z in profile:
        rings.append([bm.verts.new((cx + r * math.cos(2 * math.pi * i / seg),
                                    r * math.sin(2 * math.pi * i / seg), z)) for i in range(seg)])
    faces = []
    for k in range(len(rings) - 1):
        for i in range(seg):
            i2 = (i + 1) % seg
            faces.append(bm.faces.new((rings[k][i], rings[k][i2], rings[k + 1][i2], rings[k + 1][i])))
    if closed_bottom:
        c = bm.verts.new((cx, 0, profile[0][1]))
        for i in range(seg):
            faces.append(bm.faces.new((c, rings[0][(i + 1) % seg], rings[0][i])))
    if closed_top:
        c = bm.verts.new((cx, 0, profile[-1][1]))
        for i in range(seg):
            faces.append(bm.faces.new((c, rings[-1][i], rings[-1][(i + 1) % seg])))
    for f in faces:
        f.material_index = mat_index
    return faces, rings


def box(bm, center, size, mat_index, bevel=0.0006):
    res = bmesh.ops.create_cube(bm, size=1.0)
    vs = res["verts"]
    for v in vs:
        v.co = Vector((center[0] + v.co.x * size[0], center[1] + v.co.y * size[1], center[2] + v.co.z * size[2]))
    fs = {f for v in vs for f in v.link_faces}
    for f in fs:
        f.material_index = mat_index
    if bevel > 0:
        es = {e for v in vs for e in v.link_edges}
        bmesh.ops.bevel(bm, geom=list(es), offset=bevel, segments=2, affect='EDGES')
        for v in vs:
            pass
    return fs


Q_GRAPHITE, Q_STEEL, Q_IVORY, Q_GLOW = (0, 0), (1, 0), (0, 1), (1, 1)


def build_capsule(coll, mats):
    # mats : [capsule atlas, verre]
    bm = bmesh.new()
    seg = 64
    zones = {}  # id(face) -> quadrant

    def tag(faces, q):
        for f in faces:
            zones[f] = q

    cx = CAP_X
    # socle graphite a chanfrein, avec trois pieds
    f, _ = lathe(bm, [(0.0, 0.0012), (0.0245, 0.0012), (0.0262, 0.0030), (0.0262, 0.0082),
                      (0.0248, 0.0098), (0.0232, 0.0098), (0.0232, BASE_TOP), (0.0, BASE_TOP)], seg, 0)
    tag(f, Q_GRAPHITE)
    for k in range(3):
        a = math.radians(90 + 120 * k)
        res = bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=0.0032, radius2=0.0028, depth=0.0016)
        vs = res["verts"]
        for v in vs:
            v.co = Vector((cx + v.co.x + 0.020 * math.cos(a), v.co.y + 0.020 * math.sin(a), v.co.z + 0.0008))
        tag({ff for v in vs for ff in v.link_faces}, Q_GRAPHITE)
    # anneau lumineux bas (aqua-menthe)
    f, _ = lathe(bm, [(0.0264, 0.0040), (0.0269, 0.0046), (0.0269, 0.0066), (0.0264, 0.0072)], seg, 0)
    tag(f, Q_GLOW)
    # bague acier brosse qui tient le verre
    f, _ = lathe(bm, [(0.0222, BASE_TOP), (0.0240, BASE_TOP), (0.0240, 0.0155), (0.0222, 0.0155), (0.0222, BASE_TOP)], seg, 0)
    tag(f, Q_STEEL)
    # plateau interieur ivoire (ou repose le Petit)
    f, _ = lathe(bm, [(0.0, FLOOR_Z), (0.0218, FLOOR_Z)], seg, 0)
    tag(f, Q_IVORY)
    # couvercle ivoire bombe, bague acier, bouton graphite, petit voyant
    f, _ = lathe(bm, [(0.0222, GLASS_Z1 - 0.0012), (0.0242, GLASS_Z1 - 0.0012), (0.0242, 0.0545),
                      (0.0225, 0.0545), (0.0225, 0.0530)], seg, 0)
    tag(f, Q_STEEL)
    f, _ = lathe(bm, [(0.0230, 0.0545), (0.0230, 0.0568), (0.0210, 0.0592), (0.0150, 0.0606),
                      (0.0, 0.0610)], seg, 0)
    tag(f, Q_IVORY)
    f, _ = lathe(bm, [(0.0266, 0.0512), (0.0271, 0.0518), (0.0271, 0.0532), (0.0266, 0.0538)], seg, 0)
    # anneau lumineux haut sur la bague acier superieure -> epaissir la bague
    tag(f, Q_GLOW)
    f, _ = lathe(bm, [(0.0, 0.0610), (0.0042, 0.0610), (0.0046, 0.0618), (0.0042, 0.0628), (0.0, 0.0632)], 32, 0)
    tag(f, Q_GLOW)
    # loquet frontal : petite languette graphite + goupille acier (sur la bague du bas)
    fs = box(bm, (cx, -0.0248, 0.0138), (0.0070, 0.0026, 0.0044), 0, 0.0005)
    tag(fs, Q_GRAPHITE)
    res = bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.0011, radius2=0.0011, depth=0.0080)
    vs = res["verts"]
    rot = Matrix.Rotation(math.radians(90), 4, 'Y')
    for v in vs:
        v.co = rot @ v.co + Vector((cx, -0.0262, 0.0140))
    tag({ff for v in vs for ff in v.link_faces}, Q_STEEL)

    # UV par zones : projection cylindrique / planaire dans le quadrant
    bm.faces.ensure_lookup_table()
    face_zone = {}
    for f in bm.faces:
        face_zone[f.index] = zones.get(f, Q_GRAPHITE)
    ob = mesh_from_bm(bm, CAP, coll, mats[:1])
    me = ob.data
    uv = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        q = face_zone.get(poly.index, Q_GRAPHITE)
        horiz = abs(poly.normal.z) > 0.7
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            if horiz:
                u = 0.5 + co.x / 0.060
                v = 0.5 + co.y / 0.060
            else:
                u = 0.5 + math.atan2(co.x - cx, -co.y) / (2 * math.pi)
                v = co.z / 0.064
            uv.data[li].uv = quad_uv(max(0, min(1, u)), max(0, min(1, v)), q)

    # verre : cylindre fin (paroi double) legerement teinte
    bm = bmesh.new()
    ro, ri = GLASS_R, GLASS_R - 0.0012
    f, _ = lathe(bm, [(ro, GLASS_Z0), (ro, GLASS_Z1), (ri, GLASS_Z1), (ri, GLASS_Z0), (ro, GLASS_Z0)], 64, 0, cx)
    glass = mesh_from_bm(bm, CAP + "_Verre", coll, [mats[1]])
    uv_project(glass, lambda co, poly: (0.5 + math.atan2(co.x - cx, -co.y) / (2 * math.pi),
                                        (co.z - GLASS_Z0) / (GLASS_Z1 - GLASS_Z0)))
    return ob, glass


# --------------------------------------------------------------------------
# Export
# --------------------------------------------------------------------------

def export_all(objs):
    sc = bpy.context.scene
    sc.frame_set(1)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    glb = os.path.join(HERE, "KidSample.glb")
    kw = dict(filepath=glb, export_format='GLB', use_selection=True, export_yup=True,
              export_morph=True, export_morph_normal=True, export_animations=True,
              export_attributes=True, export_apply=False)
    try:
        bpy.ops.export_scene.gltf(**kw, export_animation_mode='ACTIONS')
    except TypeError:
        bpy.ops.export_scene.gltf(**kw)
    fbx = os.path.join(HERE, "KidSample.fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'MESH', 'EMPTY'},
                             axis_forward='-Z', axis_up='Y',
                             apply_scale_options='FBX_SCALE_ALL',
                             bake_anim=True, bake_anim_use_all_actions=False,
                             bake_anim_use_nla_strips=False,
                             mesh_smooth_type='FACE', use_mesh_modifiers=False,
                             path_mode='COPY', embed_textures=True)


# --------------------------------------------------------------------------
# Rendus
# --------------------------------------------------------------------------

def setup_render(sc):
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    sc.render.engine = 'CYCLES' if 'CYCLES' in engines else engines[0]
    if sc.render.engine == 'CYCLES':
        sc.cycles.samples = 96
        sc.cycles.use_denoising = True
        try:
            sc.cycles.transmission_bounces = 12
            sc.cycles.transparent_max_bounces = 12
        except Exception:
            pass
    sc.render.resolution_x = 1280
    sc.render.resolution_y = 960
    sc.render.image_settings.file_format = 'PNG'
    try:
        sc.view_settings.view_transform = 'AgX'
        sc.view_settings.look = 'AgX - Punchy'
    except Exception:
        pass

    world = bpy.data.worlds.new("Monde_Validation")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.85, 0.74, 0.58, 1.0)
    bg.inputs[1].default_value = 0.6
    sc.world = world

    # cyclorama ivoire, fond chaud de la nef (validation seulement, non exporte)
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=1.0)
    me = bpy.data.meshes.new("Fond_Validation")
    bm.to_mesh(me)
    bm.free()
    fond = bpy.data.objects.new("Fond_Validation", me)
    sc.collection.objects.link(fond)
    fond.scale = (0.6, 0.6, 1)
    fond.location = (0, 0.25, 0)
    m = mat_simple("M_Fond_Validation", (0.80, 0.74, 0.64, 1.0), 0.35)
    me.materials.append(m)

    def area(name, loc, rot, size, energy, color):
        ld = bpy.data.lights.new(name, 'AREA')
        ld.energy = energy
        ld.size = size
        ld.color = color
        lo = bpy.data.objects.new(name, ld)
        sc.collection.objects.link(lo)
        lo.location = loc
        lo.rotation_euler = rot
        return lo

    area("L_Baie_Chaude", (0.10, 0.14, 0.16), (math.radians(-50), math.radians(20), math.radians(150)),
         0.20, 3.0, (1.0, 0.88, 0.70))
    area("L_Face_Douce", (-0.12, -0.18, 0.10), (math.radians(62), 0, math.radians(-32)),
         0.25, 1.6, (1.0, 0.96, 0.90))
    area("L_Contre_Froide", (0.14, -0.02, 0.05), (math.radians(80), 0, math.radians(95)),
         0.10, 0.5, (0.75, 0.90, 1.0))

    cam_d = bpy.data.cameras.new("Cam_Validation")
    cam_d.lens = 85
    cam_d.clip_start = 0.001
    cam = bpy.data.objects.new("Cam_Validation", cam_d)
    sc.collection.objects.link(cam)
    sc.camera = cam
    return cam, fond


def aim(cam, target, dist, az_deg, el_deg):
    az, el = math.radians(az_deg), math.radians(el_deg)
    pos = Vector((target[0] + dist * math.sin(az) * math.cos(el),
                  target[1] - dist * math.cos(az) * math.cos(el),
                  target[2] + dist * math.sin(el)))
    cam.location = pos
    d = Vector(target) - pos
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()


def render(sc, path):
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def dims(objs):
    dg = bpy.context.evaluated_depsgraph_get()
    xs, ys, zs = [], [], []
    for ob in objs:
        ev = ob.evaluated_get(dg)
        me = ev.to_mesh()
        for v in me.vertices:
            c = ob.matrix_world @ v.co
            xs.append(c.x); ys.append(c.y); zs.append(c.z)
        ev.to_mesh_clear()
    return {"largeur_x_m": round(max(xs) - min(xs), 5), "profondeur_y_m": round(max(ys) - min(ys), 5),
            "hauteur_z_m": round(max(zs) - min(zs), 5), "z_min_m": round(min(zs), 5), "z_max_m": round(max(zs), 5)}


def tris(ob):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = ob.evaluated_get(dg)
    me = ev.to_mesh()
    me.calc_loop_triangles()
    n = len(me.loop_triangles)
    ev.to_mesh_clear()
    return n


def scale_reference(coll):
    # silhouette de la glue adulte (6 cm) pour le controle d'echelle, non exportee
    bm = bmesh.new()
    rings = []
    H = 0.060
    seg, nr = 40, 24
    for j in range(1, nr):
        t = j / nr
        s = math.sin(math.pi * (t ** 0.80))
        r = 0.0248 * (s ** 0.58) * (1.0 - 0.10 * t)
        rings.append([bm.verts.new((r * math.cos(2 * math.pi * i / seg), r * math.sin(2 * math.pi * i / seg), H * t)) for i in range(seg)])
    bot = bm.verts.new((0, 0, 0))
    top = bm.verts.new((0, 0, H))
    for k in range(len(rings) - 1):
        for i in range(seg):
            i2 = (i + 1) % seg
            bm.faces.new((rings[k][i], rings[k][i2], rings[k + 1][i2], rings[k + 1][i]))
    for i in range(seg):
        i2 = (i + 1) % seg
        bm.faces.new((bot, rings[0][i2], rings[0][i]))
        bm.faces.new((top, rings[-1][i], rings[-1][i2]))
    m = bpy.data.materials.new("M_Ref_Glue_Adulte")
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes.get("Principled BSDF")
    set_input(b, ["Base Color"], (0.52, 0.90, 0.78, 1.0))
    set_input(b, ["Alpha"], 0.25)
    set_input(b, ["Roughness"], 0.1)
    try:
        m.surface_render_method = 'BLENDED'
    except Exception:
        pass
    ob = mesh_from_bm(bm, "REF_Glue_Adulte_6cm", coll, [m])
    ob.location = (-0.062, 0.0, 0.0)
    # yeux simples pour lire la silhouette
    for sx in (-1, 1):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=1.0)
        for v in bm.verts:
            v.co = Vector((v.co.x * 0.0056 + sx * 0.0086, v.co.y * 0.002 - 0.0215, v.co.z * 0.007 + 0.035))
        e = mesh_from_bm(bm, "REF_Glue_Oeil", coll, [mat_simple("M_Ref_Oeil_%d" % sx, BLACK, 0.1)])
        e.location = ob.location
    return ob


# --------------------------------------------------------------------------
# Main
# --------------------------------------------------------------------------

def main():
    sc = reset_scene()
    T = make_textures()
    m_gel = mat_gel(T)
    m_face = mat_face()
    m_core = mat_core()
    m_cap = mat_capsule(T)
    m_glass = mat_glass(T)

    root_coll = new_coll(ROOT)
    root = bpy.data.objects.new(ROOT, None)
    root.empty_display_size = 0.01
    root_coll.objects.link(root)

    body = build_kid_body(root_coll, m_gel)
    bvh = bvh_of(body)
    face = build_face(root_coll, m_face, bvh)
    kid = join(body, face)
    kid.name = KID
    add_shape_keys(kid)
    core = build_core(root_coll, m_core)
    cap, glass = build_capsule(root_coll, [m_cap, m_glass])

    kid.location = (CAP_X, 0.0, FLOOR_Z)
    core.location = (CAP_X, 0.0, FLOOR_Z)
    for o in (kid, core, cap, glass):
        o.parent = root
    animate(kid, core)
    kid_action = kid.animation_data.action
    core_action = core.animation_data.action

    # mesures
    sc.frame_set(1)
    bpy.context.view_layer.update()
    measures = {
        "unite": "1 unite = 1 m",
        "petit_dans_capsule": dims([kid]),
        "capsule": dims([cap, glass]),
        "triangles": {o.name: tris(o) for o in (kid, core, cap, glass)},
        "materiaux": [m_gel.name, m_face.name, m_core.name, m_cap.name, m_glass.name],
        "shape_keys": [kb.name for kb in kid.data.shape_keys.key_blocks],
        "animation": {"nom": "Kid_Appel", "images": [1, F_END], "fps": FPS},
        "textures": sorted(os.listdir(TEX)),
    }
    measures["triangles_total"] = sum(measures["triangles"].values())
    frames = {}
    for f in (1, 7, 18, 31):
        sc.frame_set(f)
        bpy.context.view_layer.update()
        frames[str(f)] = dims([kid])
    measures["petit_par_image"] = frames
    sc.frame_set(1)

    export_all([root, kid, core, cap, glass])

    cam, fond = setup_render(sc)
    # 1. le Petit seul, hors capsule, pose au sol
    cap.hide_render = glass.hide_render = True
    saved = (kid.location.copy(), core.location.copy())
    kid.animation_data.action = None
    core.animation_data.action = None
    kid.location = (0, 0, 0)
    core.location = (0, 0, 0)
    for kb in kid.data.shape_keys.key_blocks:
        kb.value = 0.0
    core.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    measures["petit_seul"] = dims([kid])
    aim(cam, (0, 0, 0.0145), 0.125, -26, 10)
    render(sc, os.path.join(HERE, "kidsample_01_petit.png"))

    # 2. le Petit dans sa capsule lumineuse (repos)
    cap.hide_render = glass.hide_render = False
    kid.location, core.location = saved
    bpy.context.view_layer.update()
    aim(cam, (0, 0, 0.031), 0.19, 30, 14)
    render(sc, os.path.join(HERE, "kidsample_02_capsule.png"))

    # 3. appel (image 18) a cote de la silhouette de la glue adulte de 6 cm
    ref = scale_reference(sc.collection)
    sc.frame_set(18)
    for kb, val in (("pulse", 0.6), ("appel", 1.0), ("clin_oeil", 0.0)):
        kid.data.shape_keys.key_blocks[kb].value = val
    kid.location = (CAP_X, 0.0, FLOOR_Z + 0.0032)
    core.location = kid.location
    core.scale = (1.24, 1.24, 1.24)
    bpy.context.view_layer.update()
    aim(cam, (-0.024, 0, 0.030), 0.30, -12, 8)
    render(sc, os.path.join(HERE, "kidsample_03_appel_echelle.png"))
    sc.frame_set(1)

    with open(os.path.join(HERE, "kidsample_mesures.json"), "w", encoding="utf-8") as fh:
        json.dump(measures, fh, indent=2, ensure_ascii=False)

    # etat de livraison : animation active, image 1
    kid.animation_data_create()
    kid.animation_data.action = kid_action
    core.animation_data.action = core_action
    kid.location = (CAP_X, 0.0, FLOOR_Z)
    core.location = (CAP_X, 0.0, FLOOR_Z)
    core.scale = (1, 1, 1)
    for o in (ref, fond, cam):
        bpy.data.objects.remove(o, do_unlink=True)
    for o in list(bpy.data.objects):
        if o.name.startswith("REF_") or o.type == "LIGHT":
            bpy.data.objects.remove(o, do_unlink=True)
    sc.frame_set(1)
    bpy.context.view_layer.update()
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "KidSample.blend"))
    print("KIDSAMPLE_OK", json.dumps(measures))


main()
