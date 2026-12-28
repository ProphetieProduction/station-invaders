# Candidat C — Glue vénusienne cristalline, translucide et réfractive (T-000809)
# Reproductible : blender --background --factory-startup --python build_glue_candidat_c.py
# Sorties (dans le dossier du script) : Glue_CandidatC.blend, Glue_CandidatC.glb,
#   Glue_CandidatC.fbx, render_repos.png, render_gonfle.png, render_ecrase.png,
#   render_apercu_pico_mobile.png, checks.json
# Unités : 1 unité = 1 m. Z haut dans Blender. Repos : œuf de 0,060 m de haut, base à z = 0.
import bpy, bmesh, math, json, os, sys
from mathutils import Vector

OUT = os.path.dirname(os.path.abspath(__file__))
H_REST = 0.060
NAME = "Char_Glue_CandidatC"

# ---------------------------------------------------------------- scène vierge
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

def lin(hexstr):
    h = hexstr.lstrip('#')
    out = []
    for i in (0, 2, 4):
        c = int(h[i:i+2], 16) / 255.0
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return tuple(out)

# ---------------------------------------------------------------- profil d'œuf
# Rayon relatif en fonction de la hauteur normalisée t (0 = base, 1 = sommet).
PROFILE = [(0.00, 0.00), (0.008, 0.30), (0.03, 0.47), (0.07, 0.56), (0.12, 0.615), (0.18, 0.57), (0.28, 0.635),
           (0.38, 0.665), (0.48, 0.66), (0.58, 0.625), (0.68, 0.565), (0.78, 0.48),
           (0.86, 0.385), (0.93, 0.27), (0.975, 0.15), (1.00, 0.00)]

def radius_at(t):
    t = min(max(t, 0.0), 1.0)
    for (t0, r0), (t1, r1) in zip(PROFILE, PROFILE[1:]):
        if t0 <= t <= t1:
            u = (t - t0) / (t1 - t0)
            # interpolation cosinus (lisse)
            u = 0.5 - 0.5 * math.cos(math.pi * u)
            return r0 + (r1 - r0) * u
    return 0.0

RMAX = max(r for _, r in PROFILE)

bm = bmesh.new()
bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1.0)
bm.verts.ensure_lookup_table()
for v in bm.verts:
    d = v.co.normalized()
    t = (d.z + 1.0) / 2.0
    r = radius_at(t)
    # légère facettisation cristalline : 8 pans verticaux très doux (+/- 1,2 %)
    facet = 1.0 + 0.012 * math.cos(8.0 * math.atan2(d.y, d.x))
    v.co = Vector((d.x * r * facet, d.y * r * facet, t))
# mise à l'échelle réelle
xs = [v.co.x for v in bm.verts]; ys = [v.co.y for v in bm.verts]
half_w = max(max(abs(x) for x in xs), max(abs(y) for y in ys))
WIDTH = 0.046  # largeur max ~4,6 cm pour un œuf de 6 cm
s_xy = (WIDTH / 2.0) / half_w
for v in bm.verts:
    v.co.x *= s_xy
    v.co.y *= s_xy
    v.co.z *= H_REST
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)

me = bpy.data.meshes.new(NAME)
bm.to_mesh(me)
bm.free()
body = bpy.data.objects.new(NAME, me)
scene.collection.objects.link(body)
for p in me.polygons:
    p.use_smooth = False  # facettes cristallines

body_verts = len(me.vertices)

# ---------------------------------------------------------------- visage
def surface_point(x, z, front=-1.0):
    """Point sur la surface de l'œuf pour (x, z), côté avant (front=-1 : -Y)."""
    t = z / H_REST
    r = radius_at(t) * s_xy
    facet = 1.0 + 0.012 * math.cos(8.0 * math.atan2(front, x if x else 1e-9))
    rr = r * facet
    y2 = max(rr * rr - x * x, 0.0)
    return Vector((x, front * math.sqrt(y2), z))

extras = []
def add_sphere(name, loc, scale, mat_index, subdiv=2, rot=None):
    b = bmesh.new()
    bmesh.ops.create_icosphere(b, subdivisions=subdiv, radius=1.0)
    m = bpy.data.meshes.new(name)
    b.to_mesh(m); b.free()
    o = bpy.data.objects.new(name, m)
    scene.collection.objects.link(o)
    o.location = loc
    o.scale = scale
    if rot:
        o.rotation_euler = rot
    for p in m.polygons:
        p.use_smooth = True
    m.materials.append(None)
    extras.append((o, mat_index, name.startswith("eye_hl")))
    return o

EYE_Z = 0.0365
EYE_X = 0.0082
for sx in (-1, 1):
    p = surface_point(sx * EYE_X, EYE_Z)
    # œil : lentille sombre légèrement enfoncée
    add_sphere("eye", p + Vector((0, -0.0012, 0)), (0.0044, 0.0022, 0.0056), 1, subdiv=3)
    # reflet blanc de l'œil
    add_sphere("eye_hl", p + Vector((sx * -0.0013, -0.0032, 0.0022)), (0.0015, 0.0009, 0.0015), 1, subdiv=2)
    add_sphere("eye_hl2", p + Vector((sx * 0.0014, -0.0032, -0.0018)), (0.0007, 0.0005, 0.0007), 1, subdiv=1)

# sourire : petit arc sombre continu (tube), posé sur la surface
cu = bpy.data.curves.new("mouth", 'CURVE')
cu.dimensions = '3D'
cu.bevel_depth = 0.00055
cu.bevel_resolution = 2
cu.resolution_u = 6
sp = cu.splines.new('POLY')
N_M = 14
sp.points.add(N_M - 1)
for i in range(N_M):
    u = -1 + 2 * i / (N_M - 1)
    x = u * 0.0046
    z = 0.0276 + 0.0014 * (u * u)
    p = surface_point(x, z)
    p = p + Vector((0, -0.00045, 0))
    sp.points[i].co = (p.x, p.y, p.z, 1.0)
mo = bpy.data.objects.new("mouth", cu)
scene.collection.objects.link(mo)
bpy.ops.object.select_all(action='DESELECT')
mo.select_set(True)
bpy.context.view_layer.objects.active = mo
bpy.ops.object.convert(target='MESH')
mo = bpy.context.view_layer.objects.active
for p in mo.data.polygons:
    p.use_smooth = True
mo.data.materials.append(None)
extras.append((mo, 1, False))

# ---------------------------------------------------------------- matériaux
def new_mat(name):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    return m, m.node_tree, m.node_tree.nodes, m.node_tree.links

# Corps cristallin : verre teinté aqua-menthe pâle, faible rugosité, iridescence légère (couche mince)
mat_body, nt, nodes, links = new_mat("M_Glue_Crystal_AquaMint")
bsdf = nodes.get("Principled BSDF")
bsdf.inputs["Base Color"].default_value = (*lin("#A8F3E4"), 1.0)
bsdf.inputs["Roughness"].default_value = 0.04
bsdf.inputs["IOR"].default_value = 1.46
bsdf.inputs["Transmission Weight"].default_value = 1.0
if "Thin Film Thickness" in bsdf.inputs:
    bsdf.inputs["Thin Film Thickness"].default_value = 420.0
    bsdf.inputs["Thin Film IOR"].default_value = 1.35
# absorption interne légère : teinte plus dense au cœur
vol = nodes.new("ShaderNodeVolumeAbsorption")
vol.inputs["Color"].default_value = (*lin("#9FE8D2"), 1.0)
vol.inputs["Density"].default_value = 18.0
nt.links.new(vol.outputs["Volume"], nodes.get("Material Output").inputs["Volume"])
mat_body.diffuse_color = (*lin("#B9F1DE"), 0.45)

mat_eye, nt2, n2, l2 = new_mat("M_Glue_Eyes_Dark")
b2 = n2.get("Principled BSDF")
b2.inputs["Base Color"].default_value = (*lin("#0E1A1C"), 1.0)
b2.inputs["Roughness"].default_value = 0.08
b2.inputs["Coat Weight"].default_value = 1.0
mat_eye.diffuse_color = (*lin("#0E1A1C"), 1.0)
_vc = n2.new("ShaderNodeVertexColor"); _vc.layer_name = "Col"
_mx = n2.new("ShaderNodeMix"); _mx.data_type = 'RGBA'
_mx.inputs["A"].default_value = (*lin("#0E1A1C"), 1.0)
_mx.inputs["B"].default_value = (1, 1, 1, 1)
l2.new(_vc.outputs["Color"], _mx.inputs["Factor"])
l2.new(_mx.outputs["Result"], b2.inputs["Base Color"])
l2.new(_vc.outputs["Color"], b2.inputs["Emission Color"])
b2.inputs["Emission Strength"].default_value = 0.8

mat_hl = None  # (reflets blancs = couleur de sommet sur M_Glue_Eyes_Dark)

me.materials.append(mat_body)
me.materials.append(mat_eye)
_a = me.color_attributes.new(name="Col", type='FLOAT_COLOR', domain='POINT')
for d in _a.data:
    d.color = (0, 0, 0, 1)

# appliquer les transformations des extras puis joindre
bpy.context.view_layer.update()
for o, mi, hl in extras:
    for p in o.data.polygons:
        p.material_index = mi
    attr = o.data.color_attributes.new(name="Col", type='FLOAT_COLOR', domain='POINT')
    for d in attr.data:
        d.color = (1, 1, 1, 1) if hl else (0, 0, 0, 1)
    o.data.materials.clear()
    o.data.materials.append(mat_body)
    o.data.materials.append(mat_eye)

bpy.ops.object.select_all(action='DESELECT')
for o, mi, hl in extras:
    o.select_set(True)
body.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.join()
glue = bpy.context.view_layer.objects.active
glue.name = NAME
glue.data.name = NAME
me = glue.data

# ---------------------------------------------------------------- matériaux par îlot
bm2 = bmesh.new()
bm2.from_mesh(me)
bm2.verts.ensure_lookup_table()
seen = set()
comps = []
for v in bm2.verts:
    if v.index in seen:
        continue
    stack = [v]; comp = []
    seen.add(v.index)
    while stack:
        cur = stack.pop(); comp.append(cur.index)
        for e in cur.link_edges:
            ov = e.other_vert(cur)
            if ov.index not in seen:
                seen.add(ov.index); stack.append(ov)
    comps.append(comp)
comps.sort(key=len, reverse=True)
vert_mat = {}
for ci, comp in enumerate(comps):
    for vi in comp:
        vert_mat[vi] = 0 if ci == 0 else 1
for p in me.polygons:
    p.material_index = vert_mat[p.vertices[0]]
bm2.free()
print("COMPONENTS", [len(c) for c in comps])

# ---------------------------------------------------------------- shape keys
basis = glue.shape_key_add(name="Basis", from_mix=False)
k_repos = glue.shape_key_add(name="repos", from_mix=False)
k_gonfle = glue.shape_key_add(name="gonfle", from_mix=False)
k_ecrase = glue.shape_key_add(name="ecrase", from_mix=False)

co = [v.co.copy() for v in me.vertices]
zs = [c.z for c in co[:body_verts]]
zmin, zmax = min(zs), max(zs)
cx = sum(c.x for c in co[:body_verts]) / body_verts
cy = sum(c.y for c in co[:body_verts]) / body_verts
cz = (zmin + zmax) / 2.0
center = Vector((cx, cy, cz))

# repos : identique à la base (œuf ~6 cm), présent pour que le nom convenu existe.
for i, c in enumerate(co):
    k_repos.data[i].co = c

# gonfle : vessie de flottaison +40 % en hauteur, corps plus rond (sphérique),
# léger étirement vers le haut ; la base reste posée à z = 0 (ou flotte : origine conservée).
G = 1.40
R_SPH = (zmax - zmin) / 2.0 * 1.02
gonfle = []
for i, c in enumerate(co):
    if i < body_verts:
        rel = c - center
        sph = center + rel.normalized() * R_SPH if rel.length > 1e-9 else c
        blended = rel * 0.45 + (sph - center) * 0.55
        p = center + blended * G
        # recentre verticalement : base à 0
        gonfle.append(p)
    else:
        gonfle.append(c.copy())
gz_min = min(p.z for p in gonfle[:body_verts])
for i in range(body_verts):
    gonfle[i].z -= gz_min
# yeux et bouche : suivent la surface gonflée (projection radiale approximative)
for i in range(body_verts, len(co)):
    c = co[i]
    rel = c - center
    # même transformation moyenne : mélange + échelle
    t = (c.z - zmin) / (zmax - zmin)
    r_here = radius_at(t) * s_xy
    horiz = Vector((rel.x, rel.y, 0)).length
    # facteur radial local : rayon sphère / rayon œuf
    target = (center + rel.normalized() * R_SPH) if rel.length > 1e-9 else c
    blended = rel * 0.45 + (target - center) * 0.55
    p = center + blended * G
    p.z -= gz_min
    gonfle[i] = p
gz_max = max(p.z for p in gonfle)
gz_min2 = min(p.z for p in gonfle)
corr = (H_REST * G) / (gz_max - gz_min2)
for p in gonfle:
    p.x = cx + (p.x - cx) * corr
    p.y = cy + (p.y - cy) * corr
    p.z = gz_min2 + (p.z - gz_min2) * corr
for i, p in enumerate(gonfle):
    k_gonfle.data[i].co = p

# ecrase : passage en fissure, -30 % en hauteur, élargissement latéral (volume à peu près conservé)
EZ = 0.70
EXY = 1.0 / math.sqrt(EZ)  # ~1.195
for i, c in enumerate(co):
    p = Vector((cx + (c.x - cx) * EXY, cy + (c.y - cy) * EXY, zmin + (c.z - zmin) * EZ))
    k_ecrase.data[i].co = p

for kb in (k_repos, k_gonfle, k_ecrase):
    kb.value = 0.0
glue.active_shape_key_index = 1

# ---------------------------------------------------------------- UV
bpy.ops.object.select_all(action='DESELECT')
glue.select_set(True)
bpy.context.view_layer.objects.active = glue
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
bpy.ops.object.mode_set(mode='OBJECT')
me.uv_layers[0].name = "UVMap"
me.uv_layers.new(name="UVLightmap")

# ---------------------------------------------------------------- décor de rendu (non exporté)
stage = bpy.data.collections.new("Render_Stage_NoExport")
scene.collection.children.link(stage)

def link_stage(o):
    for c in list(o.users_collection):
        c.objects.unlink(o)
    stage.objects.link(o)

# sol poli sombre chaud (montre le reflet)
bpy.ops.mesh.primitive_plane_add(size=1.2, location=(0, 0, 0))
floor = bpy.context.active_object
floor.name = "Stage_Floor"
link_stage(floor)
mf, ntf, nf, lf = new_mat("Stage_Floor_Polished")
bf = nf.get("Principled BSDF")
bf.inputs["Base Color"].default_value = (*lin("#3A2A20"), 1.0)
bf.inputs["Roughness"].default_value = 0.12
bf.inputs["Metallic"].default_value = 0.35
floor.data.materials.append(mf)

# plaque réfléchissante verticale derrière, à droite : évoque le gag du reflet (RF2 gobelet inox)
bpy.ops.mesh.primitive_cylinder_add(vertices=64, radius=0.035, depth=0.12, location=(0.062, 0.055, 0.06))
mirror = bpy.context.active_object
mirror.name = "Stage_ReflectiveCup"
link_stage(mirror)
mm, ntm, nm, lm = new_mat("Stage_Chrome")
bmm = nm.get("Principled BSDF")
bmm.inputs["Base Color"].default_value = (*lin("#C8C5BD"), 1.0)
bmm.inputs["Metallic"].default_value = 1.0
bmm.inputs["Roughness"].default_value = 0.06
mirror.data.materials.append(mm)
for p in mirror.data.polygons:
    p.use_smooth = True

# fond : panneau dégradé ambré (nuages de Vénus stylisés, sans image tierce)
bpy.ops.mesh.primitive_plane_add(size=3.0, location=(0, 0.6, 0.6))
back = bpy.context.active_object
back.name = "Stage_Backdrop"
back.rotation_euler = (math.radians(90), 0, 0)
link_stage(back)
mb, ntb, nb, lb = new_mat("Stage_VenusAmber")
nb.remove(nb.get("Principled BSDF"))
emit = nb.new("ShaderNodeEmission")
grad = nb.new("ShaderNodeTexGradient")
grad.gradient_type = 'EASING'
tc = nb.new("ShaderNodeTexCoord")
mp = nb.new("ShaderNodeMapping")
mp.inputs["Rotation"].default_value = (0, math.radians(90), 0)
ramp = nb.new("ShaderNodeValToRGB")
ramp.color_ramp.elements[0].position = 0.25
ramp.color_ramp.elements[0].color = (*lin("#7A4418"), 1.0)
ramp.color_ramp.elements[1].position = 0.85
ramp.color_ramp.elements[1].color = (*lin("#F6D49A"), 1.0)
e = ramp.color_ramp.elements.new(0.55)
e.color = (*lin("#D99A4E"), 1.0)
noise = nb.new("ShaderNodeTexNoise")
noise.inputs["Scale"].default_value = 3.0
noise.inputs["Detail"].default_value = 6.0
mix = nb.new("ShaderNodeMix")
mix.data_type = 'RGBA'
mix.blend_type = 'SOFT_LIGHT'
mix.inputs["Factor"].default_value = 0.35
lb.new(tc.outputs["Generated"], mp.inputs["Vector"])
lb.new(mp.outputs["Vector"], grad.inputs["Vector"])
lb.new(grad.outputs["Fac"], ramp.inputs["Fac"])
lb.new(tc.outputs["Generated"], noise.inputs["Vector"])
lb.new(ramp.outputs["Color"], mix.inputs["A"])
lb.new(noise.outputs["Color"], mix.inputs["B"])
lb.new(mix.outputs["Result"], emit.inputs["Color"])
emit.inputs["Strength"].default_value = 1.6
lb.new(emit.outputs["Emission"], nb.get("Material Output").inputs["Surface"])
back.data.materials.append(mb)

# ---------------------------------------------------------------- lumière ambrée de Vénus
world = bpy.data.worlds.new("World_VenusAmber")
scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes.get("Background")
bg.inputs["Color"].default_value = (*lin("#E8A85A"), 1.0)
bg.inputs["Strength"].default_value = 0.55

def area(name, loc, rot, size, energy, color, size_y=None):
    ld = bpy.data.lights.new(name, 'AREA')
    ld.shape = 'RECTANGLE' if size_y else 'DISK'
    ld.size = size
    if size_y:
        ld.size_y = size_y
    ld.energy = energy
    ld.color = color
    o = bpy.data.objects.new(name, ld)
    o.location = loc
    if rot:
        o.rotation_euler = rot
    stage.objects.link(o)
    return o

def aim(o, target):
    d = Vector(target) - o.location
    o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()

# grande source chaude venant de la baie (+Y, haut) : dorée
k = area("L_VenusBay_Key", (0.10, 0.22, 0.20), None, 0.30, 9.0, (1.0, 0.80, 0.55))
aim(k, (0, 0, 0.03))
# contre-jour ambré pour faire briller les arêtes du cristal
r = area("L_Amber_Rim", (-0.12, 0.10, 0.12), None, 0.12, 4.0, (1.0, 0.70, 0.38))
aim(r, (0, 0, 0.03))
# remplissage doux crème côté caméra
f = area("L_Cream_Fill", (-0.10, -0.25, 0.08), None, 0.35, 1.6, (1.0, 0.92, 0.80))
aim(f, (0, 0, 0.03))
# petite source froide très faible pour les reflets irisés
c = area("L_Cool_Accent", (0.16, -0.10, 0.10), None, 0.06, 0.5, (0.70, 0.90, 1.0))
aim(c, (0, 0, 0.03))

# ---------------------------------------------------------------- caméra
cam_d = bpy.data.cameras.new("Cam_Check")
cam_d.lens = 85
cam = bpy.data.objects.new("Cam_Check", cam_d)
stage.objects.link(cam)
scene.camera = cam

def place_camera(target_z, dist, height):
    cam.location = Vector((dist * 0.22, -dist * 0.975, height))
    aim(cam, (0.004, 0.0, target_z))

# ---------------------------------------------------------------- rendu
scene.render.engine = 'CYCLES'
try:
    prefs = bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type = 'OPTIX'
    prefs.get_devices()
    gpu = [d for d in prefs.devices if d.type in ('OPTIX', 'CUDA')]
    for d in prefs.devices:
        d.use = d.type in ('OPTIX', 'CUDA')
    scene.cycles.device = 'GPU' if gpu else 'CPU'
except Exception as ex:
    print("GPU indisponible :", ex)
    scene.cycles.device = 'CPU'
scene.cycles.samples = 256
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 16
scene.cycles.transmission_bounces = 16
scene.cycles.transparent_max_bounces = 16
scene.render.resolution_x = 1280
scene.render.resolution_y = 1280
scene.render.film_transparent = False
scene.view_settings.view_transform = 'AgX'
scene.view_settings.look = 'AgX - Punchy' if 'AgX - Punchy' in [i.identifier for i in scene.view_settings.bl_rna.properties['look'].enum_items] else 'None'

def set_shape(name):
    for kb in glue.data.shape_keys.key_blocks:
        if kb.name != "Basis":
            kb.value = 1.0 if kb.name == name else 0.0
    bpy.context.view_layer.update()

def evaluated_height():
    dg = bpy.context.evaluated_depsgraph_get()
    ev = glue.evaluated_get(dg)
    m = ev.to_mesh()
    zs = [(ev.matrix_world @ v.co).z for v in m.vertices]
    xs = [(ev.matrix_world @ v.co).x for v in m.vertices]
    ys = [(ev.matrix_world @ v.co).y for v in m.vertices]
    tris = sum(len(p.vertices) - 2 for p in m.polygons)
    ev.to_mesh_clear()
    return dict(z_min=min(zs), z_max=max(zs), height=max(zs) - min(zs),
                width_x=max(xs) - min(xs), depth_y=max(ys) - min(ys), triangles=tris)

report = {"shapes": {}}
views = {
    "repos": (0.030, 0.20, 0.070),
    "gonfle": (0.042, 0.26, 0.090),
    "ecrase": (0.022, 0.21, 0.065),
}
for shape, (tz, dist, hgt) in views.items():
    set_shape(shape)
    report["shapes"][shape] = evaluated_height()
    place_camera(tz, dist, hgt)
    scene.render.filepath = os.path.join(OUT, f"render_{shape}.png")
    bpy.ops.render.render(write_still=True)

# ---------------------------------------------------------------- export
set_shape("repos")
bpy.ops.object.select_all(action='DESELECT')
glue.select_set(True)
bpy.context.view_layer.objects.active = glue
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

glb = os.path.join(OUT, "Glue_CandidatC.glb")
bpy.ops.export_scene.gltf(filepath=glb, export_format='GLB', use_selection=True,
                          export_yup=True, export_apply=False, export_morph=True,
                          export_morph_normal=True, export_texcoords=True,
                          export_materials='EXPORT')
fbx = os.path.join(OUT, "Glue_CandidatC.fbx")
try:
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, axis_forward='-Z', axis_up='Y',
                             apply_scale_options='FBX_SCALE_ALL', bake_anim=False,
                             use_mesh_modifiers=False, mesh_smooth_type='FACE')
except Exception as ex:
    print("FBX export:", ex)

# valeur par défaut dans le .blend : repos
set_shape("repos")
blend = os.path.join(OUT, "Glue_CandidatC.blend")
bpy.ops.wm.save_as_mainfile(filepath=blend)

me.calc_loop_triangles()
report["triangles_total"] = len(me.loop_triangles)
report["vertices_total"] = len(me.vertices)
report["materials"] = [m.name for m in me.materials if m]
report["material_slots"] = len(me.materials)
report["shape_keys"] = [kb.name for kb in glue.data.shape_keys.key_blocks]
report["device"] = scene.cycles.device
with open(os.path.join(OUT, "checks.json"), "w", encoding="utf-8") as fh:
    json.dump(report, fh, indent=2)
print("REPORT", json.dumps(report))
