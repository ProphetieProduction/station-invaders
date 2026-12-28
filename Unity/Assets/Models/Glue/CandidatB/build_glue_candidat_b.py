# Glue venusienne - Candidat B (gelatineux expressif, cartoon +10 %)
# T-000808 - Station Invaders (PICO Space Program)
#
# Script Blender reproductible (Blender 5.2 LTS, mode headless) :
#   blender -b --factory-startup -P build_glue_candidat_b.py
#
# Produit, dans le dossier du script :
#   Glue_CandidatB.blend, Glue_CandidatB.glb, Glue_CandidatB.fbx,
#   candidatB_repos.png, candidatB_gonfle.png, candidatB_ecrase.png,
#   candidatB_mesures.json
#
# Echelle : 1 unite = 1 m. Repos = oeuf de 6 cm de haut, pose sur z = 0,
# face vers -Y (Blender). Shape keys : repos (Basis), gonfle, ecrase,
# expr_sursaut, expr_joie, expr_inquiet, expr_clin_oeil,
# regard_gauche, regard_droite, regard_haut, regard_bas.

import bpy
import bmesh
import json
import math
import os
from mathutils import Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
NAME = "Char_Glue_CandidatB"
H_REST = 0.060

# --------------------------------------------------------------------------
# Scene
# --------------------------------------------------------------------------

def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    sc.unit_settings.scale_length = 1.0
    sc.unit_settings.length_unit = 'CENTIMETERS'
    return sc


def set_input(node, names, value):
    for n in names:
        if n in node.inputs:
            node.inputs[n].default_value = value
            return True
    return False

# --------------------------------------------------------------------------
# Materiaux (2)
# --------------------------------------------------------------------------

def mat_gel():
    m = bpy.data.materials.new("M_Glue_Gel_AquaMenthe")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    set_input(bsdf, ["Roughness"], 0.06)
    set_input(bsdf, ["IOR"], 1.36)
    set_input(bsdf, ["Transmission Weight", "Transmission"], 0.72)
    set_input(bsdf, ["Coat Weight", "Clearcoat"], 1.0)
    set_input(bsdf, ["Coat Roughness", "Clearcoat Roughness"], 0.03)
    # legere iridescence : bord rose-lilas par Fresnel
    lw = nt.nodes.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.30
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.30
    ramp.color_ramp.elements[0].color = (0.52, 0.90, 0.78, 1.0)
    ramp.color_ramp.elements[1].position = 0.92
    ramp.color_ramp.elements[1].color = (0.80, 0.55, 0.92, 1.0)
    nt.links.new(lw.outputs["Facing"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    for attr, val in (("use_raytrace_refraction", True), ("use_screen_refraction", True),
                      ("use_transparent_shadow", True)):
        if hasattr(m, attr):
            try:
                setattr(m, attr, val)
            except Exception:
                pass
    m.diffuse_color = (0.40, 0.86, 0.70, 0.6)
    return m


def mat_face():
    m = bpy.data.materials.new("M_Glue_Visage")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    attr = nt.nodes.new("ShaderNodeAttribute")
    attr.attribute_type = 'GEOMETRY'
    attr.attribute_name = "Col"
    nt.links.new(attr.outputs["Color"], bsdf.inputs["Base Color"])
    set_input(bsdf, ["Roughness"], 0.10)
    set_input(bsdf, ["Coat Weight", "Clearcoat"], 0.8)
    m.diffuse_color = (0.02, 0.02, 0.025, 1.0)
    return m

# --------------------------------------------------------------------------
# Corps
# --------------------------------------------------------------------------

BODY_SEG = 56
BODY_RINGS = 34
FOOT_LOBES = 9
FOOT_AMP = 0.0026
FOOT_BAND = 0.17


def body_radius(t):
    s = math.sin(math.pi * (t ** 0.80))
    return 0.0248 * (s ** 0.58) * (1.0 - 0.10 * t)


def build_body(coll, mat):
    bm = bmesh.new()
    rings = []
    for j in range(1, BODY_RINGS):
        t = j / BODY_RINGS
        z = H_REST * t
        r = body_radius(t)
        ring = []
        for i in range(BODY_SEG):
            a = 2 * math.pi * i / BODY_SEG
            rr, zz = r, z
            if t < FOOT_BAND:
                w = (1.0 - t / FOOT_BAND) ** 1.5
                lobe = math.cos(FOOT_LOBES * a)
                rr += FOOT_AMP * w * lobe
                zz -= 0.0010 * w * max(0.0, lobe)
            ring.append(bm.verts.new((rr * math.cos(a), rr * math.sin(a), max(zz, 0.0))))
        rings.append(ring)
    bottom = bm.verts.new((0, 0, 0.0))
    top = bm.verts.new((0, 0, H_REST))
    for k in range(len(rings) - 1):
        for i in range(BODY_SEG):
            i2 = (i + 1) % BODY_SEG
            bm.faces.new((rings[k][i], rings[k][i2], rings[k + 1][i2], rings[k + 1][i]))
    for i in range(BODY_SEG):
        i2 = (i + 1) % BODY_SEG
        bm.faces.new((bottom, rings[0][i2], rings[0][i]))
        bm.faces.new((top, rings[-1][i], rings[-1][i2]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(NAME + "_mesh")
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    ob = bpy.data.objects.new(NAME, me)
    coll.objects.link(ob)
    me.materials.append(mat)
    return ob


def body_bvh(ob):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bvh = BVHTree.FromBMesh(bm)
    bm.free()
    return bvh


def front_y(bvh, x, z):
    hit = bvh.ray_cast(Vector((x, -0.2, z)), Vector((0, 1, 0)))
    if hit[0] is None:
        raise RuntimeError("pas de surface en x=%f z=%f" % (x, z))
    return hit[0].y

# --------------------------------------------------------------------------
# Visage (construit separement, puis joint au corps)
# --------------------------------------------------------------------------

BLACK = (0.012, 0.014, 0.018, 1.0)
WHITE = (1.0, 1.0, 1.0, 1.0)
MOUTH_DARK = (0.10, 0.02, 0.035, 1.0)


def build_face(coll, mat, bvh):
    bm = bmesh.new()
    parts = []  # (nom de groupe, [verts bmesh], couleur)

    def sphere(name, center, radii, color, seg=24, rings=14):
        res = bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1.0)
        for v in res["verts"]:
            v.co = Vector((center[0] + v.co.x * radii[0],
                           center[1] + v.co.y * radii[1],
                           center[2] + v.co.z * radii[2]))
        parts.append((name, list(res["verts"]), color))

    eye_dx, eye_z = 0.0086, 0.0350
    eye_r = (0.0056, 0.0036, 0.0070)
    for side, sx in (("G", -1), ("D", 1)):
        x = sx * eye_dx
        ys = front_y(bvh, x, eye_z)
        sphere("oeil_" + side, (x, ys + 0.0016, eye_z), eye_r, BLACK, 24, 14)
        sphere("reflet_" + side, (x - sx * 0.0018, ys + 0.0016 - 0.0031, eye_z + 0.0026),
               (0.0019, 0.0009, 0.0023), WHITE, 12, 8)
        sphere("reflet2_" + side, (x + sx * 0.0016, ys + 0.0016 - 0.0028, eye_z - 0.0028),
               (0.0008, 0.0006, 0.0009), WHITE, 10, 6)
        # sourcil : une seule lentille allongee, legerement arquee, posee sur le gel
        bx = x + sx * 0.0006
        bz = eye_z + 0.0100
        by = front_y(bvh, bx, bz) + 0.0003
        res = bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=10, radius=1.0)
        brow = list(res["verts"])
        tilt = sx * math.radians(-8)  # coin externe un peu plus bas
        ct, st = math.cos(tilt), math.sin(tilt)
        for v in brow:
            lx, ly, lz = v.co.x * 0.0052, v.co.y * 0.0016, v.co.z * 0.0017
            lz += 0.0009 * (1 - v.co.x * v.co.x)  # arc
            v.co = Vector((bx + lx * ct - lz * st, by + ly, bz + lx * st + lz * ct))
        parts.append(("sourcil_" + side, brow, BLACK))

    mouth_z = 0.0252
    nseg, nring = 14, 7
    rows = []
    for k in range(nseg + 1):
        u = -1 + 2 * k / nseg
        mx = u * 0.0042
        mz = mouth_z + 0.0015 * u * u
        my = front_y(bvh, mx, mz) + 0.0002
        taper = 0.55 + 0.45 * (1 - u * u)
        row = []
        for q in range(nring):
            b = 2 * math.pi * q / nring
            row.append(bm.verts.new((mx, my + 0.0011 * taper * math.cos(b),
                                     mz + 0.00075 * taper * math.sin(b))))
        rows.append(row)
    for k in range(nseg):
        for q in range(nring):
            q2 = (q + 1) % nring
            bm.faces.new((rows[k][q], rows[k][q2], rows[k + 1][q2], rows[k + 1][q]))
    bm.faces.new(list(reversed(rows[0])))
    bm.faces.new(rows[-1])
    parts.append(("bouche", [v for r in rows for v in r], MOUTH_DARK))

    bm.verts.index_update()
    groups = {name: [v.index for v in vs] for name, vs, c in parts}
    colors = {}
    for name, vs, c in parts:
        for v in vs:
            colors[v.index] = c
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(NAME + "_Visage_mesh")
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    ob = bpy.data.objects.new(NAME + "_Visage", me)
    coll.objects.link(ob)
    me.materials.append(mat)
    attr = me.color_attributes.new("Col", 'FLOAT_COLOR', 'POINT')
    for i in range(len(me.vertices)):
        attr.data[i].color = colors.get(i, BLACK)
    for name, idx in groups.items():
        vg = ob.vertex_groups.new(name=name)
        vg.add(idx, 1.0, 'REPLACE')
    return ob


def join(body, face):
    nb = len(body.data.vertices)
    bpy.ops.object.select_all(action='DESELECT')
    face.select_set(True)
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()
    vg = body.vertex_groups.new(name="corps")
    vg.add(list(range(nb)), 1.0, 'REPLACE')
    body.data.materials[1].name  # visage
    for p in body.data.polygons:
        if p.material_index == 1 or min(p.vertices) >= nb:
            p.material_index = 1
    return nb

# --------------------------------------------------------------------------
# Shape keys
# --------------------------------------------------------------------------

def group_map(ob):
    names = {g.index: g.name for g in ob.vertex_groups}
    out = {}
    for v in ob.data.vertices:
        gs = [names[g.group] for g in v.groups if g.weight > 0.5]
        out[v.index] = gs[0] if gs else "corps"
    return out


def centroid(coords, idx):
    c = Vector((0, 0, 0))
    for i in idx:
        c += coords[i]
    return c / max(1, len(idx))


def add_key(ob, name, fn, groups, parts):
    key = ob.shape_key_add(name=name, from_mix=False)
    base = ob.data.shape_keys.key_blocks["Basis"]
    coords = [base.data[i].co.copy() for i in range(len(base.data))]
    new = fn(coords, groups, parts)
    for i, co in enumerate(new):
        key.data[i].co = co
    key.value = 0.0
    return key


def smoothstep(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def scale_about(p, c, s):
    return c + Vector(((p.x - c.x) * s[0], (p.y - c.y) * s[1], (p.z - c.z) * s[2]))


def balloon(t):
    """Profil de ballon : ellipsoidale, sommet et base arrondis. t = 0..1."""
    hb = 0.084
    u = t ** 0.90
    # sphere centree a mi-hauteur, legerement aplatie en bas
    zc = 0.5
    dz = (u - zc) / (zc if u < zc else (1 - zc))
    rb = 0.0405 * math.sqrt(max(0.0, 1.0 - dz * dz))
    if u < zc:
        rb *= 1.0  # base arrondie
    return hb * u, rb


def make_gonfle(coords, groups, parts):
    out = [c.copy() for c in coords]
    # corps : ballon rond (vessie de flottaison), +40 % en hauteur
    for i, g in groups.items():
        if g == "corps":
            p = coords[i]
            t = p.z / H_REST
            # profil de ballon : large au milieu, haut a 0.084
            zb, rb = balloon(t)
            r = math.hypot(p.x, p.y)
            if r > 1e-9:
                # le feston du pied s'efface en gonflant
                rr = rb + (r - body_radius(t)) * 0.25 * smoothstep(0.0, 0.2, t)
                k = rr / r
                out[i] = Vector((p.x * k, p.y * k, zb))
            else:
                out[i] = Vector((p.x, p.y, zb if p.z > 0 else 0.0))
    # visage : suit la surface gonflee, traits un peu plus ecartes, joues rondes
    for gname, idx in parts.items():
        if gname == "corps":
            continue
        for i in idx:
            p = coords[i]
            t = p.z / H_REST
            zb, rb = balloon(t)
            r = math.hypot(p.x, p.y)
            depth = r - body_radius(t)  # decalage par rapport a la surface au repos
            a = math.atan2(p.y, p.x)
            rn = rb + depth
            out[i] = Vector((rn * math.cos(a), rn * math.sin(a), zb))
    # ecartement lateral des traits
    for gname, idx in parts.items():
        if gname == "corps":
            continue
        for i in idx:
            out[i].x *= 1.10
    return out


def make_ecrase(coords, groups, parts):
    out = []
    for p in coords:
        # aplatissement : hauteur -30 %, etalement lateral (surtout en largeur)
        out.append(Vector((p.x * 1.32, p.y * 1.22, p.z * 0.70)))
    return out


def eye_group_indices(parts, side):
    idx = list(parts.get("oeil_" + side, []))
    idx += parts.get("reflet_" + side, [])
    idx += parts.get("reflet2_" + side, [])
    return idx


def make_expr(kind):
    def fn(coords, groups, parts):
        out = [c.copy() for c in coords]
        centers = {}
        for s in "GD":
            centers[s] = centroid(coords, parts["oeil_" + s])
        bc = centroid(coords, parts["bouche"])
        body_idx = parts["corps"]

        def body_fn(f):
            for i in body_idx:
                out[i] = f(coords[i])

        def eyes(side, s):
            c = centers[side]
            for i in eye_group_indices(parts, side):
                out[i] = scale_about(coords[i], c, s)

        def move(gname, d):
            for i in parts.get(gname, []):
                out[i] = coords[i] + Vector(d)

        def brow(side, dz, tilt):
            idx = parts["sourcil_" + side]
            c = centroid(coords, idx)
            sx = -1 if side == "G" else 1
            for i in idx:
                p = coords[i]
                out[i] = Vector((p.x, p.y, p.z + dz + tilt * sx * (p.x - c.x) / 0.0048 * 0.0012))

        if kind == "sursaut":
            # sursaut devant son reflet : yeux agrandis, sourcils hauts,
            # bouche en O, corps qui se retracte vers le haut et recule
            for s in "GD":
                eyes(s, (1.22, 1.15, 1.22))
                brow(s, 0.0026, 0.0)
            # bouche en O : le tube du sourire (15 rangees x 7 sommets) est
            # replie en anneau ovale ; les deux bouts se rejoignent
            mb = parts["bouche"]
            nseg_m, nring_m = 14, 7
            rx, rz, rt = 0.0026, 0.0031, 0.0007
            for j, i in enumerate(mb):
                kk, q = divmod(j, nring_m)
                th = 2 * math.pi * kk / nseg_m
                bq = 2 * math.pi * q / nring_m
                cx = bc.x + rx * math.cos(th)
                cz = bc.z - 0.0006 + rz * math.sin(th)
                out[i] = Vector((cx + rt * math.cos(bq) * math.cos(th),
                                 coords[i].y - 0.0006 + rt * math.sin(bq) * 0.8,
                                 cz + rt * math.cos(bq) * math.sin(th)))
            def f(p):
                t = p.z / H_REST
                # se redresse et s'etire : +8 % hauteur, retrecit en bas, recule (+Y)
                z = p.z * 1.08
                k = 1.0 - 0.10 * (1 - t) + 0.04 * t
                return Vector((p.x * k, p.y * k + 0.0025 * t, z))
            body_fn(f)
            for gname, idx in parts.items():
                if gname == "corps":
                    continue
                for i in idx:
                    p = out[i]
                    t = coords[i].z / H_REST
                    k = 1.0 - 0.10 * (1 - t) + 0.04 * t
                    out[i] = Vector((p.x * k, p.y * k + 0.0025 * t, p.z * 1.08))
        elif kind == "joie":
            # yeux plisses en arc heureux, grand sourire, petit bond ecrase
            for s in "GD":
                c = centers[s]
                for i in eye_group_indices(parts, s):
                    p = coords[i]
                    q = scale_about(p, c, (1.05, 1.0, 0.45))
                    # arc : les coins descendent
                    q.z -= 0.0022 * ((p.x - c.x) / 0.0056) ** 2 * 0 + 0.0016 * (1 - ((p.x - c.x) / 0.0056) ** 2) * 0
                    out[i] = q
                brow(s, 0.0012, 0.0)
            for i in parts["bouche"]:
                p = coords[i]
                u = (p.x - bc.x) / 0.0042
                out[i] = Vector((bc.x + (p.x - bc.x) * 1.45, p.y - 0.0003,
                                 bc.z + (p.z - bc.z) * 1.6 + 0.0012 * u * u))
            def f(p):
                t = p.z / H_REST
                return Vector((p.x * (1.06 - 0.04 * t), p.y * (1.06 - 0.04 * t), p.z * 0.94))
            body_fn(f)
            for gname, idx in parts.items():
                if gname == "corps":
                    continue
                for i in idx:
                    p = out[i]
                    t = coords[i].z / H_REST
                    out[i] = Vector((p.x * (1.06 - 0.04 * t), p.y * (1.06 - 0.04 * t), p.z * 0.94))
        elif kind == "inquiet":
            # sourcils en accent circonflexe (coin interne leve), bouche retombee
            for s in "GD":
                eyes(s, (1.08, 1.0, 1.10))
                idx = parts["sourcil_" + s]
                c = centroid(coords, idx)
                sx = -1 if s == "G" else 1
                for i in idx:
                    p = coords[i]
                    inner = -sx * (p.x - c.x) / 0.0048   # +1 cote interieur
                    out[i] = Vector((p.x, p.y, p.z + 0.0006 + 0.0018 * inner))
            for i in parts["bouche"]:
                p = coords[i]
                u = (p.x - bc.x) / 0.0042
                out[i] = Vector((p.x, p.y, bc.z - (p.z - bc.z) * 0.6 - 0.0014 * u * u + 0.0006))
            def f(p):
                t = p.z / H_REST
                return Vector((p.x * 1.03, p.y * 1.03 - 0.001 * t, p.z * 0.96))
            body_fn(f)
            for gname, idx in parts.items():
                if gname == "corps":
                    continue
                for i in idx:
                    p = out[i]
                    t = coords[i].z / H_REST
                    out[i] = Vector((p.x * 1.03, p.y * 1.03 - 0.001 * t, p.z * 0.96))
        elif kind == "clin":
            # clin d'oeil : oeil gauche (G, a gauche vu de face ? non) ferme
            s = "D"
            c = centers[s]
            for i in eye_group_indices(parts, s):
                p = coords[i]
                out[i] = scale_about(p, c, (1.08, 0.6, 0.14))
            brow(s, -0.0016, 0.0)
            brow("G", 0.0010, 0.0)
            def f(p):
                return Vector((p.x, p.y, p.z))
            body_fn(f)
        elif kind.startswith("regard"):
            d = {"regard_gauche": (-0.0024, 0, 0), "regard_droite": (0.0024, 0, 0),
                 "regard_haut": (0, 0, 0.0026), "regard_bas": (0, 0, -0.0026)}[kind]
            for s in "GD":
                c = centers[s]
                # l'oeil glisse sur la surface : decalage lateral + leger enfoncement
                for i in eye_group_indices(parts, s):
                    p = coords[i]
                    q = p + Vector(d)
                    if d[0] != 0:
                        q.y += 0.0012 * abs(d[0]) / 0.0024 * (abs(p.x) / 0.012)
                    out[i] = q
        return out
    return fn

# --------------------------------------------------------------------------
# Export
# --------------------------------------------------------------------------

def export_all(ob):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    glb = os.path.join(HERE, "Glue_CandidatB.glb")
    bpy.ops.export_scene.gltf(filepath=glb, export_format='GLB', use_selection=True,
                              export_morph=True, export_morph_normal=True,
                              export_yup=True, export_attributes=True,
                              export_apply=False)
    fbx = os.path.join(HERE, "Glue_CandidatB.fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'MESH'},
                             axis_forward='-Z', axis_up='Y',
                             apply_scale_options='FBX_SCALE_ALL',
                             bake_anim=False, mesh_smooth_type='FACE',
                             use_mesh_modifiers=False, path_mode='COPY', embed_textures=False)

# --------------------------------------------------------------------------
# Rendus de validation
# --------------------------------------------------------------------------

def setup_render(sc):
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in engines else engines[0]
    sc.render.resolution_x = 1280
    sc.render.resolution_y = 960
    sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = 'PNG'
    sc.render.film_transparent = False
    if hasattr(sc, "eevee"):
        for attr, val in (("taa_render_samples", 64), ("use_raytracing", True),
                          ("use_shadows", True)):
            if hasattr(sc.eevee, attr):
                setattr(sc.eevee, attr, val)
    try:
        sc.view_settings.view_transform = 'AgX'
        sc.view_settings.look = 'AgX - Punchy'
    except Exception:
        pass

    world = bpy.data.worlds.new("Monde_Validation")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.85, 0.74, 0.58, 1.0)
    bg.inputs[1].default_value = 0.9
    sc.world = world

    # fond chaud neutre (pas un decor) : cyclorama ivoire
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=1.0)
    me = bpy.data.meshes.new("Fond_Validation")
    bm.to_mesh(me)
    bm.free()
    fond = bpy.data.objects.new("Fond_Validation", me)
    sc.collection.objects.link(fond)
    fond.scale = (0.6, 0.6, 1)
    m = bpy.data.materials.new("M_Fond_Validation")
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    set_input(b, ["Base Color"], (0.80, 0.74, 0.64, 1.0))
    set_input(b, ["Roughness"], 0.35)
    set_input(b, ["Metallic"], 0.0)
    me.materials.append(m)
    fond["validation_only"] = True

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

    # lumiere chaude venant de la baie (cote +Y / arriere droit), contre doux devant
    area("L_Baie_Chaude", (0.10, 0.14, 0.16), (math.radians(-50), math.radians(20), math.radians(150)),
         0.20, 3.0, (1.0, 0.88, 0.70))
    area("L_Face_Douce", (-0.12, -0.18, 0.10), (math.radians(62), 0, math.radians(-32)),
         0.25, 2.2, (1.0, 0.96, 0.90))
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
    # az = 0 : camera devant (-Y)
    pos = Vector((target[0] + dist * math.sin(az) * math.cos(el),
                  target[1] - dist * math.cos(az) * math.cos(el),
                  target[2] + dist * math.sin(el)))
    cam.location = pos
    d = Vector(target) - pos
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()


def set_keys(ob, values):
    for kb in ob.data.shape_keys.key_blocks:
        if kb.name not in ("repos", "Basis"):
            kb.value = values.get(kb.name, 0.0)
    bpy.context.view_layer.update()


def evaluated_dims(ob):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = ob.evaluated_get(dg)
    me = ev.to_mesh()
    co = [ob.matrix_world @ v.co for v in me.vertices]
    ev.to_mesh_clear()
    xs = [c.x for c in co]; ys = [c.y for c in co]; zs = [c.z for c in co]
    return {"largeur_x_m": max(xs) - min(xs), "profondeur_y_m": max(ys) - min(ys),
            "hauteur_z_m": max(zs) - min(zs), "z_min_m": min(zs)}


def render(sc, path):
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)

# --------------------------------------------------------------------------
# Main
# --------------------------------------------------------------------------

def main():
    sc = reset_scene()
    root = sc.collection
    gel = mat_gel()
    fm = mat_face()
    body = build_body(root, gel)
    bvh = body_bvh(body)
    face = build_face(root, fm, bvh)
    join(body, face)
    ob = body
    ob.name = NAME
    ob.data.name = NAME + "_mesh"

    groups = group_map(ob)
    parts = {}
    for i, g in groups.items():
        parts.setdefault(g, []).append(i)

    ob.shape_key_add(name="Basis", from_mix=False)
    ob.shape_key_add(name="repos", from_mix=False)
    add_key(ob, "gonfle", make_gonfle, groups, parts)
    add_key(ob, "ecrase", make_ecrase, groups, parts)
    for k, kind in (("expr_sursaut", "sursaut"), ("expr_joie", "joie"),
                    ("expr_inquiet", "inquiet"), ("expr_clin_oeil", "clin"),
                    ("regard_gauche", "regard_gauche"), ("regard_droite", "regard_droite"),
                    ("regard_haut", "regard_haut"), ("regard_bas", "regard_bas")):
        add_key(ob, k, make_expr(kind), groups, parts)

    # mesures
    measures = {}
    for k in ("repos", "gonfle", "ecrase", "expr_sursaut", "expr_joie", "expr_inquiet"):
        set_keys(ob, {k: 1.0})
        measures[k] = evaluated_dims(ob)
    set_keys(ob, {})
    h0 = measures["repos"]["hauteur_z_m"]
    for k, m in measures.items():
        m["variation_hauteur_pct"] = round(100 * (m["hauteur_z_m"] / h0 - 1), 1)
        for f in ("largeur_x_m", "profondeur_y_m", "hauteur_z_m", "z_min_m"):
            m[f] = round(m[f], 5)
    me = ob.data
    me.calc_loop_triangles()
    measures["triangles"] = len(me.loop_triangles)
    measures["sommets"] = len(me.vertices)
    measures["materiaux"] = [m.name for m in me.materials]
    measures["shape_keys"] = [kb.name for kb in me.shape_keys.key_blocks]

    cam, fond = setup_render(sc)
    views = [("repos", {}, "candidatB_repos.png"),
             ("gonfle", {"gonfle": 1.0}, "candidatB_gonfle.png"),
             ("ecrase", {"ecrase": 1.0}, "candidatB_ecrase.png")]
    for k, vals, fn in views:
        set_keys(ob, vals)
        h = measures[k]["hauteur_z_m"]
        aim(cam, (0, 0, h * 0.5), 0.25 * max(1.0, h / H_REST) * 1.05, 14, 8)
        render(sc, os.path.join(HERE, fn))
    set_keys(ob, {})

    # planche d'expressions : rendue par un second passage plus bas si demande
    export_all(ob)
    set_keys(ob, {})

    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Glue_CandidatB.blend"))
    with open(os.path.join(HERE, "candidatB_mesures.json"), "w", encoding="utf-8") as f:
        json.dump(measures, f, indent=2, ensure_ascii=False)
    print("MEASURES " + json.dumps(measures))


if __name__ == "__main__":
    main()