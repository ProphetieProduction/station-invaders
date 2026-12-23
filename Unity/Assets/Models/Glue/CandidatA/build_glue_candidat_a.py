# Glue venusienne - Candidat A (organique bioluminescent) - T-000807
# Rejouable : "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python-exit-code 1 -P build_glue_candidat_a.py
# Produit dans ce dossier : Glue_CandidatA.blend, Glue_CandidatA.glb, Glue_CandidatA.fbx,
#   renders/candidatA-{repos,gonfle,ecrase}.png, renders/candidatA-planche.png, renders/mesures.json
import bpy, bmesh, math, json, os, sys
from mathutils import Vector, Matrix

OUT = os.path.dirname(os.path.abspath(__file__))
RENDERS = os.path.join(OUT, "renders")
os.makedirs(RENDERS, exist_ok=True)

H_REST = 0.060          # oeuf ~6 cm
GONFLE = 1.40           # +40 %
ECRASE = 0.70           # -30 %
SEG, RINGS = 64, 40     # sphere UV du corps
N_LOBES = 7

# ---------------------------------------------------------------- scene
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0
scene.unit_settings.length_unit = 'CENTIMETERS'

def coll(name):
    c = bpy.data.collections.new(name)
    scene.collection.children.link(c)
    return c

C_GLUE = coll("Char_Glue")
C_STAGE = coll("Review_Stage")   # sol + regle d'echelle, non exportes
C_LIGHT = coll("Lighting_Refs")  # non exportes

def link(obj, c):
    for uc in list(obj.users_collection):
        uc.objects.unlink(obj)
    c.objects.link(obj)

# ---------------------------------------------------------------- materiaux
def principled(mat):
    nt = mat.node_tree
    for n in nt.nodes:
        if n.type == 'BSDF_PRINCIPLED':
            return n, nt
    return None, nt

def set_in(node, name, value):
    if name in node.inputs:
        node.inputs[name].default_value = value
        return True
    return False

def mat_membrane():
    m = bpy.data.materials.new("M_Glue_Membrane_Bio")
    b, nt = principled(m)
    # gel vivant menthe, translucide (ref-04, ref-06) : transmission, surface humide satinee, pas un verre poli
    set_in(b, "Base Color", (0.28, 0.88, 0.62, 1.0))
    set_in(b, "Roughness", 0.16)
    set_in(b, "IOR", 1.36)
    set_in(b, "Transmission Weight", 0.80)
    set_in(b, "Specular IOR Level", 0.5)
    set_in(b, "Coat Weight", 0.45)
    set_in(b, "Coat Roughness", 0.14)
    set_in(b, "Subsurface Weight", 0.18)
    set_in(b, "Subsurface Radius", (0.006, 0.012, 0.009))
    set_in(b, "Subsurface Scale", 0.010)
    set_in(b, "Thin Film IOR", 1.33)

    coord = nt.nodes.new("ShaderNodeTexCoord")
    # granules vivants : bruit fin, micro-relief mou
    grain = nt.nodes.new("ShaderNodeTexNoise")
    grain.inputs["Scale"].default_value = 14.0
    grain.inputs["Detail"].default_value = 4.0
    nt.links.new(coord.outputs["Generated"], grain.inputs["Vector"])
    cloud = nt.nodes.new("ShaderNodeTexNoise")
    cloud.inputs["Scale"].default_value = 2.2
    cloud.inputs["Detail"].default_value = 2.0
    nt.links.new(coord.outputs["Generated"], cloud.inputs["Vector"])
    film = nt.nodes.new("ShaderNodeMapRange")
    film.inputs["From Min"].default_value = 0.30
    film.inputs["From Max"].default_value = 0.70
    film.inputs["To Min"].default_value = 300.0
    film.inputs["To Max"].default_value = 700.0
    nt.links.new(cloud.outputs["Fac"], film.inputs["Value"])
    nt.links.new(film.outputs["Result"], b.inputs["Thin Film Thickness"])

    # iridescence legere : nappes diagonales ondulees menthe / bleu / lilas / rose / dore, melangees a la menthe
    wave = nt.nodes.new("ShaderNodeTexWave")
    wave.wave_type = 'BANDS'
    wave.bands_direction = 'DIAGONAL'
    wave.inputs["Scale"].default_value = 0.65
    wave.inputs["Distortion"].default_value = 4.0
    wave.inputs["Detail"].default_value = 3.0
    nt.links.new(coord.outputs["Generated"], wave.inputs["Vector"])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    cr = ramp.color_ramp
    cols = [(0.0, (0.26, 0.92, 0.64, 1.0)), (0.25, (0.36, 0.78, 0.98, 1.0)), (0.45, (0.64, 0.50, 0.98, 1.0)),
            (0.62, (0.98, 0.48, 0.78, 1.0)), (0.80, (0.98, 0.80, 0.44, 1.0)), (1.0, (0.26, 0.92, 0.64, 1.0))]
    cr.elements[0].position, cr.elements[0].color = cols[0]
    cr.elements[1].position, cr.elements[1].color = cols[-1]
    for pos, col in cols[1:-1]:
        e = cr.elements.new(pos)
        e.color = col
    nt.links.new(wave.outputs["Fac"], ramp.inputs["Fac"])
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = 'RGBA'
    mix.inputs["Factor"].default_value = 0.75
    mix.inputs[6].default_value = (0.28, 0.88, 0.62, 1.0)
    nt.links.new(ramp.outputs["Color"], mix.inputs[7])
    nt.links.new(mix.outputs[2], b.inputs["Base Color"])
    nt.links.new(ramp.outputs["Color"], b.inputs["Coat Tint"])

    # lueur interne douce : noyau Glue_Core_Glow marque par l'attribut bio_core, membrane legerement lumineuse
    an = nt.nodes.new("ShaderNodeAttribute")
    an.attribute_type = 'GEOMETRY'
    an.attribute_name = "bio_core"
    lw = nt.nodes.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.32
    mr = nt.nodes.new("ShaderNodeMapRange")
    mr.inputs["To Min"].default_value = 1.1 * 0.6
    mr.inputs["To Max"].default_value = 1.1
    nt.links.new(lw.outputs["Facing"], mr.inputs["Value"])
    add = nt.nodes.new("ShaderNodeMath")
    add.operation = 'MULTIPLY_ADD'
    nt.links.new(an.outputs["Fac"], add.inputs[0])
    add.inputs[1].default_value = 3.5
    nt.links.new(mr.outputs["Result"], add.inputs[2])
    nt.links.new(add.outputs["Value"], b.inputs["Emission Strength"])
    ecol = nt.nodes.new("ShaderNodeMix")
    ecol.data_type = 'RGBA'
    ecol.inputs["Factor"].default_value = 0.35
    ecol.inputs[6].default_value = (0.40, 1.0, 0.72, 1.0)
    nt.links.new(mix.outputs[2], ecol.inputs[7])
    nt.links.new(ecol.outputs[2], b.inputs["Emission Color"])

    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.05
    bump.inputs["Distance"].default_value = 0.0004
    nt.links.new(grain.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], b.inputs["Normal"])

    # volume interne : brume lumineuse menthe legere
    vs = nt.nodes.new("ShaderNodeVolumePrincipled")
    vs.inputs["Color"].default_value = (0.45, 0.95, 0.78, 1.0)
    vs.inputs["Density"].default_value = 6.0
    vs.inputs["Emission Color"].default_value = (0.42, 1.0, 0.74, 1.0)
    vs.inputs["Emission Strength"].default_value = 8.0
    vs.inputs["Anisotropy"].default_value = 0.2
    out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
    nt.links.new(vs.outputs["Volume"], out.inputs["Volume"])

    m.diffuse_color = (0.55, 0.92, 0.82, 0.7)
    try:
        m.surface_render_method = 'DITHERED'
    except Exception:
        pass
    m.use_backface_culling = False
    for attr in ("use_raytrace_refraction", "use_screen_refraction", "use_transparent_shadow"):
        try:
            setattr(m, attr, True)
        except Exception as e:
            print("mat attr", attr, e)
    try:
        m.thickness_mode = 'SPHERE'
    except Exception:
        pass
    return m


def mat_dark():
    m = bpy.data.materials.new("M_Glue_Inner_Dark")
    b, nt = principled(m)
    set_in(b, "Base Color", (0.006, 0.010, 0.012, 1.0))
    set_in(b, "Roughness", 0.10)
    set_in(b, "Coat Weight", 1.0)
    set_in(b, "Coat Roughness", 0.03)
    # petit reflet blanc dans l'oeil : point lumineux vu de face-haut
    lw = nt.nodes.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.35
    m.diffuse_color = (0.01, 0.015, 0.02, 1.0)
    return m

M_MEMBRANE = mat_membrane()
M_DARK = mat_dark()

# ---------------------------------------------------------------- formes du corps
def smoothstep(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)

def body_rest(u):
    """u : point unitaire de la sphere. Renvoie la position au repos (m), base a z = 0."""
    x, y, z = u
    t = (z + 1.0) * 0.5                      # 0 en bas, 1 en haut
    # profil d'oeuf : rho vient de la sphere elle-meme (poles arrondis), un peu plus etroit en haut
    rho = math.hypot(x, y)
    r = 0.0228 * (1.0 - 0.16 * t)
    # collerette de jupe et petits lobes de pied (ref-06)
    skirt = smoothstep(0.32, 0.03, t)
    phi = math.atan2(y, x)
    lobes = 0.5 + 0.5 * math.cos(N_LOBES * phi + 0.4)
    swell = 1.0 + 0.10 * skirt + 0.16 * (skirt ** 1.5) * lobes
    px, py = x * r * swell, y * r * swell
    pz = t * H_REST
    # base legerement aplatie (pose sur une surface)
    if t < 0.07:
        pz = H_REST * (0.45 * 0.07 * (t / 0.07) ** 0.6 + 0.55 * t)
    # les lobes de pied descendent un peu, comme de petites gouttes
    if rho > 1e-6:
        pz -= 0.0022 * (skirt ** 2.0) * lobes * smoothstep(0.55, 0.95, rho)
    return Vector((px, py, pz))

def normalize_height(pts, target_h, base=0.0):
    zs = [p.z for p in pts]
    z0, z1 = min(zs), max(zs)
    k = target_h / (z1 - z0)
    # mise a l'echelle uniforme : conserve les proportions (rondeur de la vessie)
    return [Vector((p.x * k, p.y * k, base + (p.z - z0) * k)) for p in pts]

def body_gonfle(p):
    """Vessie de flottaison : le corps devient une bulle ronde, +40 % en hauteur."""
    # p : position au repos (base 0)
    c = Vector((0.0, 0.0, H_REST * 0.47))
    d = p - c
    L = d.length if d.length > 1e-9 else 1e-9
    n = d / L
    t = p.z / H_REST
    # rayon de bulle : moyenne entre la forme d'oeuf et une sphere
    sphere_r = 0.0295
    R = L * 0.12 + sphere_r * 0.88
    # la jupe et ses lobes se retractent dans la bulle
    skirt = smoothstep(0.30, 0.0, t)
    R = R * (1.0 - 0.55 * skirt) + sphere_r * 0.55 * skirt
    q = c + n * R
    # petit creux sous la bulle (contact doux)
    return q

def body_ecrase(p):
    """Passage en fissure : aplati, etale en flaque a lobes, -30 % en hauteur."""
    t = p.z / H_REST
    spread = 1.34 + 0.12 * smoothstep(0.5, 0.0, t)
    phi = math.atan2(p.y, p.x)
    lobes = 0.5 + 0.5 * math.cos(N_LOBES * phi + 0.4)
    spread *= 1.0 + 0.06 * lobes * smoothstep(0.45, 0.0, t)
    return Vector((p.x * spread, p.y * spread, p.z * ECRASE))

# ---------------------------------------------------------------- construction
bm = bmesh.new()
bmesh.ops.create_uvsphere(bm, u_segments=SEG, v_segments=RINGS, radius=1.0)
bm.verts.ensure_lookup_table()
units = [v.co.normalized() for v in bm.verts]
rest = normalize_height([body_rest(u) for u in units], H_REST)
gonf = [body_gonfle(p) for p in rest]
gonf = normalize_height(gonf, H_REST * GONFLE)
ecra = normalize_height([body_ecrase(p) for p in rest], H_REST * ECRASE)
for v, p in zip(bm.verts, rest):
    v.co = p
mesh = bpy.data.meshes.new("Char_Glue_Mesh")
bm.to_mesh(mesh)
bm.free()
glue = bpy.data.objects.new("Char_Glue", mesh)
C_GLUE.objects.link(glue)
mesh.materials.append(M_MEMBRANE)
mesh.materials.append(M_DARK)
for poly in mesh.polygons:
    poly.use_smooth = True

# repere de surface : rayon du corps selon (phi, t) au repos, pour poser yeux, bouche, noyau
def surface_radius(shape, phi, t):
    best, bd = None, 1e9
    for p in shape:
        if p.x == 0 and p.y == 0:
            continue
        tt = (p.z - min(q.z for q in shape)) / (max(q.z for q in shape) - min(q.z for q in shape))
        pp = math.atan2(p.y, p.x)
        dphi = abs((pp - phi + math.pi) % (2 * math.pi) - math.pi)
        d = dphi * 0.6 + abs(tt - t) * 2.0
        if d < bd:
            bd, best = d, math.hypot(p.x, p.y)
    return best

shapes = {"repos": rest, "gonfle": gonf, "ecrase": ecra}
FRONT = -math.pi / 2   # la glue regarde vers -Y

extras = []  # (objet, {forme: matrice de placement})
BASES = {}

def add_sphere(name, mat_index, seg=24, rings=16):
    b = bmesh.new()
    bmesh.ops.create_uvsphere(b, u_segments=seg, v_segments=rings, radius=1.0)
    m = bpy.data.meshes.new(name + "_Mesh")
    b.to_mesh(m)
    b.free()
    o = bpy.data.objects.new(name, m)
    C_GLUE.objects.link(o)
    m.materials.append(M_MEMBRANE)
    m.materials.append(M_DARK)
    for poly in m.polygons:
        poly.use_smooth = True
        poly.material_index = mat_index
    return o

def face_point(shape, phi, t, depth):
    """Point sur la face avant, depth > 0 vers l'exterieur."""
    zmin = min(q.z for q in shape)
    h = max(q.z for q in shape) - zmin
    r = surface_radius(shape, phi, t)
    return Vector((math.cos(phi) * (r + depth), math.sin(phi) * (r + depth), zmin + t * h)), r

# yeux : deux grosses billes sombres, legerement enfoncees dans la membrane
EYE_T = 0.60
EYE_DPHI = 0.36
for side, sgn in (("L", -1), ("R", 1)):
    eye = add_sphere("Glue_Eye_" + side, 1)
    hi = add_sphere("Glue_EyeHighlight_" + side, 0, seg=12, rings=8)
    plac_eye, plac_hi = {}, {}
    for name, shape in shapes.items():
        phi = FRONT + sgn * EYE_DPHI
        p, r = face_point(shape, phi, EYE_T, 0.0)
        h = max(q.z for q in shape) - min(q.z for q in shape)
        s = h / H_REST
        rad = 0.0052 * (0.55 + 0.45 * s)
        n = Vector((math.cos(phi), math.sin(phi), 0.0))
        center = p - n * rad * 0.35
        plac_eye[name] = Matrix.Translation(center) @ Matrix.Diagonal((rad, rad, rad * 1.12, 1.0))
        # reflet : petite perle claire en haut a gauche de l'oeil
        hp = center + n * rad * 0.78 + Vector((0, 0, rad * 0.42)) + Vector((-sgn * rad * 0.30, 0, 0)) * 0.0
        hr = rad * 0.30
        plac_hi[name] = Matrix.Translation(hp) @ Matrix.Scale(hr, 4)
    extras.append((eye, plac_eye))
    extras.append((hi, plac_hi))

# bouche : petit sourire sombre (ref-04), tube courbe
def add_mouth():
    b = bmesh.new()
    NA, NB = 14, 8
    rings_ = []
    for i in range(NA + 1):
        a = i / NA
        ring = []
        for j in range(NB):
            ring.append(b.verts.new((a, math.cos(2 * math.pi * j / NB), math.sin(2 * math.pi * j / NB))))
        rings_.append(ring)
    for i in range(NA):
        for j in range(NB):
            b.faces.new((rings_[i][j], rings_[i][(j + 1) % NB], rings_[i + 1][(j + 1) % NB], rings_[i + 1][j]))
    b.faces.new(list(reversed(rings_[0])))
    b.faces.new(rings_[-1])
    m = bpy.data.meshes.new("Glue_Mouth_Mesh")
    b.to_mesh(m)
    b.free()
    o = bpy.data.objects.new("Glue_Mouth", m)
    C_GLUE.objects.link(o)
    m.materials.append(M_MEMBRANE)
    m.materials.append(M_DARK)
    for poly in m.polygons:
        poly.use_smooth = True
        poly.material_index = 1
    return o

mouth = add_mouth()
mouth_shapes = {}
for name, shape in shapes.items():
    h = max(q.z for q in shape) - min(q.z for q in shape)
    s = h / H_REST
    width = 0.0090 * (0.6 + 0.4 * (1.0 / s if name == "ecrase" else s ** 0.5))
    pts = []
    N = 15
    for i in range(N):
        a = i / (N - 1) - 0.5          # -0.5 .. 0.5
        phi = FRONT + a * (width / 0.020)
        tt = 0.455 + 0.030 * (2 * a) ** 2 * 2.0 * 0.5   # sourire : coins releves
        p, r = face_point(shape, phi, tt, -0.0004)
        pts.append(p)
    mouth_shapes[name] = pts
extras.append((mouth, mouth_shapes))

# noyau interne bioluminescent : petite masse lumineuse visible a travers la membrane
core = add_sphere("Glue_Core_Glow", 0, seg=24, rings=16)
core_plac = {}
for name, shape in shapes.items():
    zmin = min(q.z for q in shape)
    h = max(q.z for q in shape) - zmin
    s = h / H_REST
    c = Vector((0.0, 0.001, zmin + 0.42 * h))
    rr = 0.0115 * 1.45 * s ** 0.8   # noyau elargi : lueur interne douce visible a travers la membrane
    core_plac[name] = Matrix.Translation(c) @ Matrix.Diagonal((rr, rr * 0.9, rr * 1.15, 1.0))
extras.append((core, core_plac))
_bio = core.data.attributes.new("bio_core", 'FLOAT', 'POINT')
for _d in _bio.data:
    _d.value = 1.0

# ---------------------------------------------------------------- shape keys
def place_extra(obj, target):
    if obj is mouth:
        # target : liste de points ; on courbe le tube.
        # Le parametre du tube (a, section y/z) est lu dans la copie d'origine BASES,
        # jamais dans v.co, qui contient deja une position monde apres le placement repos.
        pts = target
        N = len(pts)
        thick = 0.00075
        base = BASES[obj.name]
        for i_v, v in enumerate(obj.data.vertices):
            a = base[i_v].x
            f = a * (N - 1)
            i = min(int(f), N - 2)
            k = f - i
            p = pts[i].lerp(pts[i + 1], k)
            tang = (pts[i + 1] - pts[i]).normalized()
            up = Vector((0, 0, 1))
            side = tang.cross(up).normalized()
            up2 = side.cross(tang).normalized()
            taper = 0.55 + 0.45 * math.sin(math.pi * a)
            v.co = p + side * base[i_v].y * thick * taper + up2 * base[i_v].z * thick * 0.8 * taper
    else:
        base = BASES[obj.name]
        for i, v in enumerate(obj.data.vertices):
            v.co = target @ base[i]

for obj, _ in extras:
    BASES[obj.name] = [v.co.copy() for v in obj.data.vertices]

def shape_keys_for(obj, per_shape):
    obj.shape_key_add(name="repos", from_mix=False)
    for name in ("gonfle", "ecrase"):
        per_shape(name)
        kb = obj.shape_key_add(name=name, from_mix=False)
    per_shape("repos")
    for kb in obj.data.shape_keys.key_blocks:
        kb.value = 0.0
    obj.data.shape_keys.key_blocks["repos"].value = 1.0

def set_body(name):
    for v, p in zip(mesh.vertices, shapes[name]):
        v.co = p
shape_keys_for(glue, set_body)

for obj, per in extras:
    def setter(name, obj=obj, per=per):
        place_extra(obj, per[name])
    setter("repos")
    shape_keys_for(obj, setter)
    obj.parent = glue

# ---------------------------------------------------------------- scene de revue (non exportee)
def add_box(name, size, loc, mat):
    b = bmesh.new()
    bmesh.ops.create_cube(b, size=1.0)
    m = bpy.data.meshes.new(name + "_Mesh")
    b.to_mesh(m)
    b.free()
    o = bpy.data.objects.new(name, m)
    C_STAGE.objects.link(o)
    o.scale = size
    o.location = loc
    m.materials.append(mat)
    return o

def plain_mat(name, col, rough=0.5, metal=0.0):
    m = bpy.data.materials.new(name)
    b, nt = principled(m)
    set_in(b, "Base Color", (*col, 1.0))
    set_in(b, "Roughness", rough)
    set_in(b, "Metallic", metal)
    return m

M_STEEL = plain_mat("Review_Steel", (0.50, 0.48, 0.44), 0.32, 0.9)
M_TICK = plain_mat("Review_Tick", (0.62, 0.10, 0.04), 0.5)
M_TICK_IVORY = plain_mat("Review_TickIvory", (0.80, 0.75, 0.62), 0.5)
floor = add_box("Review_Floor", (1.0, 1.0, 0.002), (0, 0, -0.001), M_STEEL)

# regle verticale : tige d'acier graduee tous les 1 cm, reperes a 6 cm
RX, RY = 0.058, 0.022
add_box("Review_Ruler", (0.0022, 0.0022, 0.100), (RX, RY, 0.050), M_STEEL)
for i in range(0, 11):
    z = i * 0.010
    w = 0.0075 if i % 5 == 0 else 0.0045
    add_box("Review_Tick_%02d" % i, (w, 0.0012, 0.0006), (RX - 0.0011 - w / 2, RY - 0.0012, z),
            M_TICK if i == 6 else M_TICK_IVORY)

world = bpy.data.worlds.new("World_Venus_Warm")
scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes.get("Background")
bg.inputs["Color"].default_value = (0.30, 0.20, 0.12, 1.0)
bg.inputs["Strength"].default_value = 0.55

def area(name, loc, rot, size, power, color):
    ld = bpy.data.lights.new(name, 'AREA')
    ld.shape = 'DISK'
    ld.energy = power
    ld.size = size
    ld.color = color
    o = bpy.data.objects.new(name, ld)
    C_LIGHT.objects.link(o)
    o.location = loc
    o.rotation_euler = rot
    return o

# lumiere chaude doree venant de la baie (ref-07), contre-jour doux pour lire la translucidite
area("Light_Bay_Warm", (0.10, 0.16, 0.12), (math.radians(-50), 0, math.radians(150)), 0.18, 7.0, (1.0, 0.80, 0.55))
area("Light_Key_Soft", (-0.12, -0.14, 0.13), (math.radians(50), 0, math.radians(-40)), 0.14, 3.2, (1.0, 0.93, 0.84))
area("Light_Rim_Cool", (-0.14, 0.06, 0.05), (math.radians(80), 0, math.radians(-110)), 0.08, 1.6, (0.70, 0.95, 1.0))

cam_d = bpy.data.cameras.new("Review_Camera")
cam_d.lens = 85
cam = bpy.data.objects.new("Review_Camera", cam_d)
C_LIGHT.objects.link(cam)
scene.camera = cam
target = bpy.data.objects.new("Review_Target", None)
C_LIGHT.objects.link(target)
tc = cam.constraints.new('TRACK_TO')
tc.target = target
tc.track_axis = 'TRACK_NEGATIVE_Z'
tc.up_axis = 'UP_Y'

try:
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 256
    scene.cycles.use_denoising = True
    scene.cycles.transmission_bounces = 12
    scene.cycles.transparent_max_bounces = 12
    try:
        cp = bpy.context.preferences.addons['cycles'].preferences
        cp.compute_device_type = 'OPTIX'
        cp.get_devices()
        for d in cp.devices:
            d.use = True
        scene.cycles.device = 'GPU'
    except Exception as e:
        print('gpu', e)
except Exception as e:
    print('cycles', e)
    scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = 1280
scene.render.resolution_y = 1280
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
scene.render.film_transparent = False
try:
    scene.eevee.taa_render_samples = 128
    scene.eevee.use_raytracing = True
except Exception as e:
    print("eevee opts", e)
try:
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Punchy'
except Exception as e:
    print("view", e)

# ---------------------------------------------------------------- mesures
def evaluated_bounds(objs):
    dg = bpy.context.evaluated_depsgraph_get()
    lo = Vector((1e9, 1e9, 1e9)); hi = Vector((-1e9, -1e9, -1e9))
    tris = 0
    for o in objs:
        oe = o.evaluated_get(dg)
        me = oe.to_mesh()
        me.calc_loop_triangles()
        tris += len(me.loop_triangles)
        for v in me.vertices:
            w = oe.matrix_world @ v.co
            lo = Vector(map(min, lo, w)); hi = Vector(map(max, hi, w))
        oe.to_mesh_clear()
    return lo, hi, tris

def set_form(name):
    for o in [glue] + [e[0] for e in extras]:
        for kb in o.data.shape_keys.key_blocks:
            kb.value = 1.0 if kb.name == name else 0.0
    bpy.context.view_layer.update()

glue_objs = [glue] + [e[0] for e in extras]
report = {"triangles": {}, "dimensions_m": {}, "shape_keys": [kb.name for kb in glue.data.shape_keys.key_blocks],
          "materials": [m.name for m in mesh.materials]}
for name in ("repos", "gonfle", "ecrase"):
    set_form(name)
    lo, hi, tris = evaluated_bounds(glue_objs)
    d = hi - lo
    report["triangles"][name] = tris
    report["dimensions_m"][name] = {"largeur_x": round(d.x, 5), "profondeur_y": round(d.y, 5),
                                    "hauteur_z": round(d.z, 5), "base_z": round(lo.z, 5)}

# ---------------------------------------------------------------- rendus
views = {
    "repos": (Vector((0.125, -0.215, 0.080)), Vector((0.016, 0.004, 0.034))),
    "gonfle": (Vector((0.185, -0.330, 0.120)), Vector((0.020, 0.004, 0.044))),
    "ecrase": (Vector((0.140, -0.240, 0.100)), Vector((0.016, 0.004, 0.026))),
}
for name, (cl, tl) in views.items():
    set_form(name)
    cam.location = cl
    target.location = tl
    bpy.context.view_layer.update()
    scene.render.filepath = os.path.join(RENDERS, "candidatA-%s.png" % name)
    bpy.ops.render.render(write_still=True)

# ---------------------------------------------------------------- sauvegarde + export
set_form("repos")
blend_path = os.path.join(OUT, "Glue_CandidatA.blend")
bpy.ops.wm.save_as_mainfile(filepath=blend_path, compress=True)

for o in bpy.data.objects:
    o.select_set(False)
for o in glue_objs:
    o.select_set(True)
bpy.context.view_layer.objects.active = glue
glb_path = os.path.join(OUT, "Glue_CandidatA.glb")
bpy.ops.export_scene.gltf(filepath=glb_path, export_format='GLB', use_selection=True,
                          export_yup=True, export_apply=False, export_morph=True,
                          export_morph_normal=True, export_materials='EXPORT')
fbx_path = os.path.join(OUT, "Glue_CandidatA.fbx")
try:
    bpy.ops.export_scene.fbx(filepath=fbx_path, use_selection=True, axis_forward='-Z', axis_up='Y',
                             apply_scale_options='FBX_SCALE_ALL', bake_anim=False, mesh_smooth_type='FACE',
                             use_mesh_modifiers=False)
    report["fbx"] = "ok"
except Exception as e:
    report["fbx"] = "echec: %s" % e

with open(os.path.join(RENDERS, "mesures.json"), "w", encoding="utf-8") as f:
    json.dump(report, f, indent=2, ensure_ascii=False)
print("REPORT", json.dumps(report))
