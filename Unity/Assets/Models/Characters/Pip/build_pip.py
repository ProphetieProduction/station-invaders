# build_pip.py — Pip, Comp Guardian (CP-04) de la station (Station Invaders, T-000810)
# Rejouable : "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --python-exit-code 1 -P build_pip.py
# 1 unite = 1 m, Z en haut, avant (camera/visage) = +Y, comme le Char_Pip_Guardian de la nef (T-000804).
import bpy, bmesh, math, os, json, struct
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
TEX = os.path.join(HERE, "textures")
REND = os.path.join(HERE, "renders")
os.makedirs(TEX, exist_ok=True)
os.makedirs(REND, exist_ok=True)

R = 0.150            # rayon de la coque : diametre 0,30 m (fourchette du prompt : 0,25-0,35 m)
HOVER = 0.240        # centre de l'orbe au-dessus de l'origine (hauteur de survol au repos)

# ------------------------------------------------------------------ nettoyage
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

def coll(name):
    c = bpy.data.collections.new(name)
    scene.collection.children.link(c)
    return c

C_PIP = coll("Char_Pip_Guardian")
C_STAGE = coll("Review_Stage")
C_LIGHT = coll("Lighting_Refs")

def link(obj, c):
    for cc in list(obj.users_collection):
        cc.objects.unlink(obj)
    c.objects.link(obj)

def srgb_to_lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

def hexlin(h):
    h = h.lstrip("#")
    return tuple(srgb_to_lin(int(h[i:i + 2], 16) / 255) for i in (0, 2, 4))

# ------------------------------------------------------------------ textures PBR (512 x 512, generees par le script)
N = 512

def new_img(name, non_color):
    img = bpy.data.images.new(name, N, N, alpha=False)
    if non_color:
        img.colorspace_settings.name = 'Non-Color'
    return img

def save_img(img):
    img.filepath_raw = os.path.join(TEX, img.name + ".png")
    img.file_format = 'PNG'
    img.save()

def hash2(x, y):
    n = (x * 374761393 + y * 668265263) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0

def vnoise(u, v, freq):
    x, y = u * freq, v * freq
    x0, y0 = int(math.floor(x)), int(math.floor(y))
    fx, fy = x - x0, y - y0
    fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
    a = hash2(x0 % freq, y0 % freq); b = hash2((x0 + 1) % freq, y0 % freq)
    c = hash2(x0 % freq, (y0 + 1) % freq); d = hash2((x0 + 1) % freq, (y0 + 1) % freq)
    return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy

def smooth(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)

def build_shell_textures():
    base = new_img("T_Pip_Shell_BaseColor", False)
    orm = new_img("T_Pip_Shell_ORM", True)       # R = occlusion, G = rugosite, B = metallique
    emis = new_img("T_Pip_Shell_Emission", False)
    nrm = new_img("T_Pip_Shell_Normal", True)
    ivory = hexlin("#DED6C4"); warm = hexlin("#E9C98A")
    gold = (1.0, 0.62, 0.22)
    pb, po, pe, pn = [], [], [], []
    height = [[0.0] * N for _ in range(N)]
    seams_v = [0.30, 0.70]           # joints horizontaux (latitude), v = 0 pole sud, 1 pole nord
    seams_u = [k / 8.0 for k in range(8)]
    for j in range(N):
        v = (j + 0.5) / N
        for i in range(N):
            u = (i + 0.5) / N
            n = vnoise(u, v, 16) * 0.6 + vnoise(u, v, 48) * 0.4
            # distance aux joints (u periodique)
            dv = min(abs(v - s) for s in seams_v)
            du = min(min(abs(u - s), 1 - abs(u - s)) for s in seams_u)
            # les joints verticaux s'arretent pres des poles
            pole = smooth(0.08, 0.18, v) * smooth(0.92, 0.82, v)
            seam_v = 1 - smooth(0.0025, 0.006, dv)
            seam_u = (1 - smooth(0.0025, 0.006, du)) * pole
            seam = max(seam_v, seam_u)
            # bande equatoriale metallique
            band = 1 - smooth(0.030, 0.040, abs(v - 0.5))
            h = -0.9 * seam - 0.25 * band + 0.06 * (n - 0.5)
            height[j][i] = h
            t = 0.25 + 0.35 * n
            col = [ivory[k] * (1 - t) + warm[k] * t for k in range(3)]
            col = [c * (1 - 0.55 * seam) for c in col]
            metal_col = hexlin("#C8C5BD")
            col = [col[k] * (1 - band) + metal_col[k] * band for k in range(3)]
            pb += [col[0], col[1], col[2], 1.0]
            rough = 0.34 + 0.10 * (n - 0.5) + 0.25 * seam
            rough = rough * (1 - band) + 0.30 * band
            metal = 0.05 * (1 - band) + 1.0 * band
            ao = 1 - 0.45 * seam - 0.1 * band
            po += [ao, rough, metal, 1.0]
            # lueur douce qui fuit par les joints, plus forte vers l'equateur
            glow = seam * (0.35 + 0.65 * (1 - abs(v - 0.5) * 2) ** 0.7)
            pe += [gold[0] * glow, gold[1] * glow, gold[2] * glow, 1.0]
    # normale depuis la hauteur
    strength = 2.2
    for j in range(N):
        for i in range(N):
            hl = height[j][(i - 1) % N]; hr = height[j][(i + 1) % N]
            hd = height[max(j - 1, 0)][i]; hu = height[min(j + 1, N - 1)][i]
            nx = (hl - hr) * strength; ny = (hd - hu) * strength; nz = 1.0
            l = math.sqrt(nx * nx + ny * ny + nz * nz)
            pn += [nx / l * 0.5 + 0.5, ny / l * 0.5 + 0.5, nz / l * 0.5 + 0.5, 1.0]
    for img, px in ((base, pb), (orm, po), (emis, pe), (nrm, pn)):
        img.pixels.foreach_set(px)
        save_img(img)
    return base, orm, emis, nrm

def build_face_textures():
    """Atlas 2x2 : visage neutre (0), attentif (1), alerte (2), veille (3). Trait lumineux dore sur fond noir."""
    img = new_img("T_Pip_Face_Emission", False)
    px = [0.0] * (N * N * 4)
    gold = (1.0, 0.66, 0.26)
    cells = {0: (0, 0), 1: (1, 0), 2: (0, 1), 3: (1, 1)}
    for idx, (cx, cy) in cells.items():
        for j in range(N // 2):
            for i in range(N // 2):
                x = (i + 0.5) / (N // 2) * 2 - 1   # -1..1 dans la cellule
                y = (j + 0.5) / (N // 2) * 2 - 1
                val = 0.0
                for sx in (-1, 1):
                    ex, ey = sx * 0.36, 0.16
                    dx, dy = x - ex, y - ey
                    if idx == 3:   # veille : yeux fermes, petits arcs
                        d = abs(math.sqrt(dx * dx + (dy + 0.10) ** 2) - 0.16)
                        inside = dy < 0.02 and abs(dx) < 0.15
                        val = max(val, (1 - smooth(0.012, 0.035, d)) if inside else 0.0)
                    else:
                        rx, ry = (0.105, 0.15) if idx != 1 else (0.125, 0.175)
                        if idx == 2:
                            ry = 0.10
                        e = (dx / rx) ** 2 + (dy / ry) ** 2
                        val = max(val, 1 - smooth(0.75, 1.05, e))
                        # reflet : petit trou sombre
                        hx, hy = dx - 0.035, dy - 0.05
                        if hx * hx + hy * hy < 0.028 ** 2:
                            val *= 0.15
                # bouche
                if idx == 0:
                    d = abs(math.sqrt(x * x + (y + 0.05) ** 2) - 0.30)
                    ok = y < -0.20 and abs(x) < 0.22
                elif idx == 1:
                    d = abs(y + 0.30); ok = abs(x) < 0.14
                elif idx == 2:
                    e = (x / 0.075) ** 2 + ((y + 0.30) / 0.095) ** 2
                    d = 0.0 if e < 1 else 1.0; ok = True
                else:
                    d = abs(y + 0.30); ok = abs(x) < 0.07
                if ok:
                    val = max(val, 1 - smooth(0.012, 0.036, d))
                if val > 0:
                    k = ((cy * N // 2 + j) * N + cx * N // 2 + i) * 4
                    px[k] = gold[0] * val; px[k + 1] = gold[1] * val; px[k + 2] = gold[2] * val; px[k + 3] = 1.0
    img.pixels.foreach_set(px)
    save_img(img)
    return img

SB, SO, SE, SN = build_shell_textures()
FACE = build_face_textures()

# ------------------------------------------------------------------ materiaux
def principled(name):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    return m, nt, bsdf

def set_in(node, name, value):
    if name in node.inputs:
        node.inputs[name].default_value = value

def tex_node(nt, img, loc):
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = img
    t.location = loc
    return t

def mat_shell():
    m, nt, b = principled("M_Pip_Shell")
    tb = tex_node(nt, SB, (-700, 300))
    to = tex_node(nt, SO, (-700, 0))
    te = tex_node(nt, SE, (-700, -300))
    tn = tex_node(nt, SN, (-700, -600))
    nt.links.new(tb.outputs["Color"], b.inputs["Base Color"])
    sep = nt.nodes.new("ShaderNodeSeparateColor"); sep.location = (-400, 0)
    nt.links.new(to.outputs["Color"], sep.inputs["Color"])
    nt.links.new(sep.outputs["Green"], b.inputs["Roughness"])
    nt.links.new(sep.outputs["Blue"], b.inputs["Metallic"])
    nm = nt.nodes.new("ShaderNodeNormalMap"); nm.location = (-400, -600)
    nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    nt.links.new(te.outputs["Color"], b.inputs["Emission Color"])
    set_in(b, "Emission Strength", 2.4)
    set_in(b, "Coat Weight", 0.35)
    return m

def mat_core():
    m, nt, b = principled("M_Pip_Core_Glow")
    set_in(b, "Base Color", (1.0, 0.62, 0.25, 1))
    set_in(b, "Emission Color", (1.0, 0.66, 0.28, 1))
    set_in(b, "Emission Strength", 6.0)
    set_in(b, "Roughness", 0.4)
    return m

def plain(name, col, rough, metal=0.0, emis=None, strength=0.0, coat=0.0):
    m, nt, b = principled(name)
    set_in(b, "Base Color", (*col, 1))
    set_in(b, "Roughness", rough)
    set_in(b, "Metallic", metal)
    set_in(b, "Coat Weight", coat)
    if emis:
        set_in(b, "Emission Color", (*emis, 1))
        set_in(b, "Emission Strength", strength)
    return m

def mat_face():
    m, nt, b = principled("M_Pip_Face")
    set_in(b, "Base Color", (*hexlin("#1C1A18"), 1))
    set_in(b, "Roughness", 0.12)
    set_in(b, "Coat Weight", 0.6)
    t = tex_node(nt, FACE, (-500, -200))
    nt.links.new(t.outputs["Color"], b.inputs["Emission Color"])
    set_in(b, "Emission Strength", 7.0)
    return m

M_SHELL = mat_shell()
M_CORE = mat_core()
M_DARK = plain("M_Pip_Graphite", hexlin("#33302D"), 0.45, 0.6)
M_STEEL = plain("M_Pip_Steel", hexlin("#C8C5BD"), 0.32, 1.0)
M_LENS = plain("M_Pip_Lens", (0.004, 0.004, 0.006), 0.04, 0.0, coat=1.0)
M_FACE = mat_face()
M_HALO = plain("M_Pip_Halo", (1.0, 0.7, 0.3), 0.3, 0.0, emis=(1.0, 0.68, 0.30), strength=3.0)
M_LED = plain("M_Pip_StatusLED", (0.9, 0.55, 0.2), 0.3, 0.0, emis=(1.0, 0.62, 0.22), strength=8.0)

# ------------------------------------------------------------------ geometrie
def finish(obj, mats, smooth=True):
    for m in mats:
        obj.data.materials.append(m)
    if smooth:
        for p in obj.data.polygons:
            p.use_smooth = True
    link(obj, C_PIP)
    return obj

def sphere(name, r, seg, rings, loc=(0, 0, 0), scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=r, location=loc)
    o = bpy.context.active_object
    o.name = name; o.data.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    return o

def cyl(name, r, depth, verts, loc, axis='Z', r2=None):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=loc)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=depth, location=loc)
    o = bpy.context.active_object
    o.name = name; o.data.name = name
    if axis == 'Y':
        o.rotation_euler = (math.radians(90), 0, 0)
    elif axis == 'X':
        o.rotation_euler = (0, math.radians(90), 0)
    bpy.ops.object.transform_apply(rotation=True)
    return o

def torus(name, major, minor, ms, ns, loc, axis='Z'):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, major_segments=ms, minor_segments=ns, location=loc)
    o = bpy.context.active_object
    o.name = name; o.data.name = name
    if axis == 'Y':
        o.rotation_euler = (math.radians(90), 0, 0)
        bpy.ops.object.transform_apply(rotation=True)
    return o

def join(target, others):
    bpy.ops.object.select_all(action='DESELECT')
    for o in others:
        o.select_set(True)
    target.select_set(True)
    bpy.context.view_layer.objects.active = target
    bpy.ops.object.join()
    return target

def set_mat_index(obj, idx):
    for p in obj.data.polygons:
        p.material_index = idx

def smart_uv(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
    bpy.ops.object.mode_set(mode='OBJECT')

parts = []

# Coque : UV sphere, UV spherique native (u longitude, v latitude)
shell = sphere("Pip_Shell", R, 32, 16)
finish(shell, [M_SHELL])
parts.append(shell)

# Noyau lumineux, visible a travers la fenetre du visage et les joints
core = sphere("Pip_Core", 0.112, 20, 10)
finish(core, [M_CORE])
parts.append(core)

# Fenetre du visage : calotte sombre en verre sur +Y, visage affiche en emission
def face_window():
    seg, rings = 28, 6
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    rr = R + 0.0015
    half = math.radians(40)   # demi-ouverture angulaire
    center = Vector((0, 0, 0.0))
    rows = []
    c = bm.verts.new((0, rr, 0.0))
    rows.append([c])
    for k in range(1, rings + 1):
        a = half * k / rings
        row = []
        for s in range(seg):
            ph = 2 * math.pi * s / seg
            d = Vector((math.sin(a) * math.cos(ph), math.cos(a), math.sin(a) * math.sin(ph)))
            row.append(bm.verts.new(d * rr))
        rows.append(row)
    faces = []
    for s in range(seg):
        f = bm.faces.new((rows[0][0], rows[1][s], rows[1][(s + 1) % seg]))
        faces.append(f)
    for k in range(1, rings):
        for s in range(seg):
            s2 = (s + 1) % seg
            f = bm.faces.new((rows[k][s], rows[k + 1][s], rows[k + 1][s2], rows[k][s2]))
            faces.append(f)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    # UV : projection planaire x/z -> cellule 0 (bas gauche), marge
    lim = math.sin(half) * rr
    for f in bm.faces:
        for lp in f.loops:
            co = lp.vert.co
            uu = (co.x / lim) * 0.5 + 0.5
            vv = (co.z / lim) * 0.5 + 0.5
            lp[uv_layer].uv = (0.09 + uu * 0.32, 0.09 + vv * 0.32)
    me = bpy.data.meshes.new("Pip_Face")
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("Pip_Face", me)
    C_PIP.objects.link(o)
    return o

face = face_window()
finish(face, [M_FACE])
parts.append(face)

# Anneau de la fenetre : cadre graphite
rim = torus("Pip_FaceRim", R * math.sin(math.radians(40)) + 0.002, 0.006, 32, 6, (0, R * math.cos(math.radians(40)) - 0.001, 0), axis='Y')
finish(rim, [M_DARK])
parts.append(rim)

# Bande equatoriale : deux liserees acier autour de la bande peinte
band_parts = []
for zz in (-0.019, 0.019):
    t = torus("band", math.sqrt(max(R * R - zz * zz, 0)) + 0.001, 0.0035, 40, 6, (0, 0, zz))
    band_parts.append(t)
band = join(band_parts[0], band_parts[1:])
band.name = "Pip_EquatorTrim"; band.data.name = band.name
finish(band, [M_STEEL])
# retirer les portions des liserees qui traversent la fenetre du visage (+Y, |x| < rayon de la fenetre)
bm = bmesh.new(); bm.from_mesh(band.data)
fw = R * math.sin(math.radians(40)) + 0.012
kill = [f for f in bm.faces if f.calc_center_median().y > 0.02 and abs(f.calc_center_median().x) < fw]
bmesh.ops.delete(bm, geom=kill, context='FACES')
loose = [v for v in bm.verts if not v.link_faces]
bmesh.ops.delete(bm, geom=loose, context='VERTS')
bm.to_mesh(band.data); bm.free()
parts.append(band)

# Camera (lore : sphere lumineuse avec camera et micro) : lentille au pole superieur avant, inclinee
cam_parts = []
tilt = math.radians(4)
cdir = Vector((0, math.sin(tilt), math.cos(tilt)))
housing = cyl("cam_h", 0.034, 0.016, 20, tuple(cdir * (R - 0.006)), r2=0.030)
lens = sphere("cam_l", 0.020, 16, 8, tuple(cdir * (R + 0.004)), scale=(1, 1, 0.55))
q0 = Vector((0, 0, 1)).rotation_difference(cdir)
lens.rotation_euler = q0.to_euler(); bpy.context.view_layer.objects.active = lens; lens.select_set(True)
bpy.ops.object.transform_apply(rotation=True)
iris = torus("cam_i", 0.024, 0.0035, 20, 6, tuple(cdir * (R + 0.002)))
for o, ax in ((housing, cdir), (lens, cdir), (iris, cdir)):
    q = Vector((0, 0, 1)).rotation_difference(ax)
    o.rotation_euler = q.to_euler()
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.transform_apply(rotation=True)
finish(housing, [M_DARK]); finish(lens, [M_LENS]); finish(iris, [M_STEEL])
camera = join(housing, [lens, iris])
camera.name = "Pip_Camera"; camera.data.name = camera.name
parts.append(camera)

# Micro : petite grille de fentes sous la fenetre du visage
mic_parts = []
mdir = Vector((0, math.sin(math.radians(-42)), math.cos(math.radians(-42))))
plate = cyl("mic_p", 0.026, 0.008, 20, tuple(mdir * (R - 0.001)))
q = Vector((0, 0, 1)).rotation_difference(mdir)
plate.rotation_euler = q.to_euler(); bpy.context.view_layer.objects.active = plate; plate.select_set(True)
bpy.ops.object.transform_apply(rotation=True)
finish(plate, [M_DARK])
mic_parts.append(plate)
side = Vector((1, 0, 0)); up = mdir.cross(side).normalized()
for k in (-1.5, -0.5, 0.5, 1.5):
    s = cyl("mic_s", 0.0022, 0.030 if abs(k) < 1 else 0.020, 6, tuple(mdir * (R + 0.004) + up * (k * 0.0075)), axis='X')
    finish(s, [M_STEEL], smooth=False)
    mic_parts.append(s)
mic = join(mic_parts[0], mic_parts[1:])
mic.name = "Pip_Mic"; mic.data.name = mic.name
parts.append(mic)

# LED d'etat : petit voyant sous la bande, decale a droite
ldir = Vector((0.86, 0.42, -0.28)).normalized()
led = sphere("Pip_StatusLED", 0.011, 12, 6, tuple(ldir * (R + 0.001)))
finish(led, [M_LED])
parts.append(led)
ledring = torus("Pip_StatusLED_Ring", 0.014, 0.003, 14, 5, tuple(ldir * (R - 0.001)))
q = Vector((0, 0, 1)).rotation_difference(ldir)
ledring.rotation_euler = q.to_euler(); bpy.context.view_layer.objects.active = ledring; ledring.select_set(True)
bpy.ops.object.transform_apply(rotation=True)
finish(ledring, [M_STEEL])
parts.append(ledring)

# Halo : anneau de lumiere fin, incline, autour de l'orbe
halo = torus("Pip_Halo", R * 0.80, 0.0055, 48, 6, (0, 0, R + 0.048))
halo.rotation_euler = (0, 0, 0)
bpy.context.view_layer.objects.active = halo; halo.select_set(True)
bpy.ops.object.transform_apply(rotation=True)
finish(halo, [M_HALO])
parts.append(halo)

# Propulsion / base : petit disque sombre sous l'orbe (lecture "machine", pas de pieds)
base_p = cyl("Pip_Base", 0.052, 0.014, 24, (0, 0, -R + 0.002), r2=0.040)
finish(base_p, [M_DARK])
parts.append(base_p)
base_g = torus("Pip_BaseGlow", 0.034, 0.0035, 24, 5, (0, 0, -R - 0.005))
finish(base_g, [M_HALO])
parts.append(base_g)

for o in parts:
    if o is not shell and o is not face:
        smart_uv(o)

# ------------------------------------------------------------------ racine Char_Pip_Guardian + rig
root = bpy.data.objects.new("Char_Pip_Guardian", None)
root.empty_display_type = 'PLAIN_AXES'
root.empty_display_size = 0.08
C_PIP.objects.link(root)

arm_data = bpy.data.armatures.new("Pip_Rig")
rig = bpy.data.objects.new("Pip_Rig", arm_data)
C_PIP.objects.link(rig)
rig.parent = root
bpy.context.view_layer.objects.active = rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
eb = arm_data.edit_bones
def bone(name, head, tail, parent=None):
    b = eb.new(name)
    b.head = head; b.tail = tail
    if parent:
        b.parent = eb[parent]
    return b
bone("Pip_Root", (0, 0, 0), (0, 0, 0.06))
bone("Pip_Float", (0, 0, HOVER), (0, 0, HOVER + 0.08), "Pip_Root")
bone("Pip_Orient", (0, 0, HOVER), (0, 0.10, HOVER), "Pip_Float")
bone("Pip_Halo", (0, 0, HOVER + R + 0.048), (0, 0, HOVER + R + 0.10), "Pip_Orient")
bone("Pip_StatusLED", tuple(ldir * (R) + Vector((0, 0, HOVER))), tuple(ldir * (R + 0.03) + Vector((0, 0, HOVER))), "Pip_Orient")
bpy.ops.object.mode_set(mode='OBJECT')

# placer les pieces a la hauteur de survol, puis parentage aux os
bone_of = {"Pip_Halo": "Pip_Halo", "Pip_StatusLED": "Pip_StatusLED", "Pip_StatusLED_Ring": "Pip_StatusLED"}
for o in parts:
    o.location = o.location + Vector((0, 0, HOVER))
bpy.context.view_layer.update()
for o in parts:
    mw = o.matrix_world.copy()
    o.parent = rig
    o.parent_type = 'BONE'
    o.parent_bone = bone_of.get(o.name, "Pip_Orient")
    bpy.context.view_layer.update()
    o.matrix_world = mw
bpy.context.view_layer.update()

# ------------------------------------------------------------------ animations
scene.render.fps = 24
rig.animation_data_create()

def key_action(name, keys):
    act = bpy.data.actions.new(name)
    rig.animation_data.action = act
    for bname, path, frames in keys:
        pb = rig.pose.bones[bname]
        for f, val in frames:
            setattr(pb, path, val)
            pb.keyframe_insert(data_path=path, frame=f)
    rig.animation_data.action = None
    return act

for pb in rig.pose.bones:
    pb.rotation_mode = 'XYZ'

# Pip_Float : flottement vertical doux, 4 s en boucle
float_keys = [("Pip_Float", "location", [(1, (0, 0, 0)), (25, (0, 0.012, 0)), (49, (0, 0, 0)), (73, (0, -0.008, 0)), (97, (0, 0, 0))])]
# en pose, l'axe Y de l'os suit l'os ; os vertical => Y local = Z monde. On verifie plus bas.
A_FLOAT = key_action("Pip_Float", float_keys)
A_ORIENT = key_action("Pip_Orient", [
    ("Pip_Orient", "rotation_euler", [(1, (0, 0, 0)), (30, (0, math.radians(35), math.radians(8))), (60, (0, 0, 0)),
                                     (90, (0, math.radians(-35), math.radians(-6))), (120, (0, 0, 0))]),
])
A_HALO = key_action("Pip_HaloPulse", [
    ("Pip_Halo", "scale", [(1, (1, 1, 1)), (13, (1.06, 1.06, 1.06)), (25, (1, 1, 1)), (37, (1.03, 1.03, 1.03)), (49, (1, 1, 1))]),
    ("Pip_StatusLED", "scale", [(1, (1, 1, 1)), (13, (1.35, 1.35, 1.35)), (25, (1, 1, 1)), (37, (1.2, 1.2, 1.2)), (49, (1, 1, 1))]),
])
A_ALERT = key_action("Pip_Alert", [
    ("Pip_StatusLED", "scale", [(1, (1, 1, 1)), (4, (1.6, 1.6, 1.6)), (7, (1, 1, 1)), (10, (1.6, 1.6, 1.6)), (13, (1, 1, 1))]),
    ("Pip_Halo", "scale", [(1, (1, 1, 1)), (7, (0.94, 0.94, 0.94)), (13, (1, 1, 1))]),
])

for act in (A_FLOAT, A_ORIENT, A_HALO, A_ALERT):
    tr = rig.animation_data.nla_tracks.new()
    tr.name = act.name
    st = tr.strips.new(act.name, 1, act)
    tr.mute = True

# verifier le sens du flottement : l'os Pip_Float est vertical, son Y local = Z monde
scene.frame_set(25)
bpy.context.view_layer.update()
rig.animation_data.action = A_FLOAT
scene.frame_set(25)
bpy.context.view_layer.update()
dz = (rig.matrix_world @ rig.pose.bones["Pip_Float"].matrix @ Vector((0, 0, 0))).z - HOVER
float_axis_ok = dz > 0.005
rig.animation_data.action = None
scene.frame_set(1)

# ------------------------------------------------------------------ scene de revue (non exportee)
M_STAGE = plain("M_Review_Stage", hexlin("#DED6C4"), 0.6)
M_MARK = plain("M_Review_Mark", hexlin("#A93926"), 0.5)
M_GLUE = plain("M_Review_GlueRef", (0.40, 0.83, 0.69), 0.1)
bpy.ops.mesh.primitive_plane_add(size=2.4, location=(0, 0, 0))
floor = bpy.context.active_object; floor.name = "Review_Floor"; link(floor, C_STAGE)
floor.data.materials.append(M_STAGE)
# regle d'echelle : reperes tous les 10 cm, de 0 a 0,40 m, posee au sol devant
for k in range(5):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(-0.30 + 0.0, 0.26, 0.001))
    m = bpy.context.active_object
    m.scale = (0.004, 0.03 if k % 1 == 0 else 0.02, 0.001)
    m.location = (-0.30 + k * 0.10, 0.27, 0.0015)
    bpy.ops.object.transform_apply(scale=True)
    m.name = "Review_Tick_%02dcm" % (k * 10)
    link(m, C_STAGE)
    m.data.materials.append(M_MARK if k == 3 else M_DARK)
bpy.ops.mesh.primitive_cube_add(size=1, location=(-0.10, 0.30, 0.001))
ruler = bpy.context.active_object; ruler.scale = (0.40, 0.003, 0.001); bpy.ops.object.transform_apply(scale=True)
ruler.name = "Review_Ruler"; link(ruler, C_STAGE); ruler.data.materials.append(M_DARK)
# repere glue 6 cm
glue = sphere("Review_GlueScale_6cm", 0.03, 20, 10, (0.36, 0.20, 0.03))
link(glue, C_STAGE); glue.data.materials.append(M_GLUE)
for p in glue.data.polygons:
    p.use_smooth = True

def area(name, loc, target, size, power, color):
    ld = bpy.data.lights.new(name, 'AREA')
    ld.energy = power; ld.size = size; ld.color = color
    o = bpy.data.objects.new(name, ld)
    C_LIGHT.objects.link(o)
    o.location = loc
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    return o

# lumiere chaude doree de la baie (ref-07) + remplissage doux
area("Light_Venus_Key", (1.2, 1.6, 1.3), (0, 0, HOVER), 1.6, 90, (1.0, 0.86, 0.66))
area("Light_Fill", (-1.4, 0.9, 0.6), (0, 0, HOVER), 1.4, 25, (1.0, 0.93, 0.84))
area("Light_Rim", (-0.6, -1.5, 1.2), (0, 0, HOVER), 1.0, 45, (1.0, 0.80, 0.55))
world = bpy.data.worlds.new("World_Warm")
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.30, 0.22, 0.15, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.6
scene.world = world

cam_data = bpy.data.cameras.new("Review_Camera")
cam_data.lens = 60
cam = bpy.data.objects.new("Review_Camera", cam_data)
C_LIGHT.objects.link(cam)
scene.camera = cam

def place_cam(loc, target, lens=60):
    cam.location = loc
    cam_data.lens = lens
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()

scene.render.engine = 'CYCLES'
scene.cycles.samples = 96
scene.cycles.use_denoising = True
scene.render.resolution_x = 1280
scene.render.resolution_y = 1280
scene.render.image_settings.file_format = 'PNG'
scene.view_settings.view_transform = 'AgX' if 'AgX' in [i.identifier for i in scene.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Filmic'

def render(path):
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)

def set_face(idx):
    # decale les UV de la fenetre vers la cellule de l'atlas
    cx, cy = {0: (0, 0), 1: (1, 0), 2: (0, 1), 3: (1, 1)}[idx]
    uv = face.data.uv_layers["UVMap"]
    lim = math.sin(math.radians(40)) * (R + 0.0015)
    for lp in face.data.loops:
        co = face.data.vertices[lp.vertex_index].co
        uu = (co.x / lim) * 0.5 + 0.5
        vv = (co.z / lim) * 0.5 + 0.5
        uv.data[lp.index].uv = (cx * 0.5 + 0.09 + uu * 0.32, cy * 0.5 + 0.09 + vv * 0.32)

# ------------------------------------------------------------------ sauvegarde + export
blend_path = os.path.join(HERE, "Pip_Guardian.blend")
for o in bpy.data.objects:
    o.select_set(False)
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=blend_path, compress=True)

export_objs = [root, rig] + parts
for o in export_objs:
    o.select_set(True)
bpy.context.view_layer.objects.active = root
glb_path = os.path.join(HERE, "Pip_Guardian.glb")
fbx_path = os.path.join(HERE, "Pip_Guardian.fbx")

def try_export(fn, variants):
    last = None
    for kw in variants:
        try:
            fn(**kw)
            return kw
        except TypeError as e:
            last = e
    raise last

gltf_kw = try_export(bpy.ops.export_scene.gltf, [
    dict(filepath=glb_path, export_format='GLB', use_selection=True, export_yup=True, export_apply=False,
         export_animations=True, export_animation_mode='NLA_TRACKS', export_materials='EXPORT', export_image_format='AUTO'),
    dict(filepath=glb_path, export_format='GLB', use_selection=True, export_yup=True, export_apply=False,
         export_animations=True, export_materials='EXPORT'),
])
fbx_kw = try_export(bpy.ops.export_scene.fbx, [
    dict(filepath=fbx_path, use_selection=True, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
         object_types={'EMPTY', 'ARMATURE', 'MESH'}, bake_anim=True, bake_anim_use_nla_strips=False,
         bake_anim_use_all_actions=True, path_mode='COPY', embed_textures=True, add_leaf_bones=False),
])

# ------------------------------------------------------------------ rendus
set_face(0)
place_cam((0.62, 0.95, 0.50), (0.02, 0.05, 0.17), 55)
render(os.path.join(REND, "pip-01-trois-quarts.png"))
render(os.path.join(HERE, "pip-01-trois-quarts.png"))

set_face(2)
rig.animation_data.action = A_ALERT
scene.frame_set(4)
place_cam((0.0, 1.05, 0.30), (0, 0.0, 0.23), 70)
render(os.path.join(REND, "pip-02-face-alerte.png"))
render(os.path.join(HERE, "pip-02-face-alerte.png"))
rig.animation_data.action = None
scene.frame_set(1)

set_face(1)
place_cam((0.95, 1.35, 0.75), (0.02, 0.12, 0.14), 45)
render(os.path.join(REND, "pip-03-echelle-glue.png"))
render(os.path.join(HERE, "pip-03-echelle-glue.png"))
set_face(0)

# ------------------------------------------------------------------ mesures
deps = bpy.context.evaluated_depsgraph_get()
tris = 0
per = {}
for o in parts:
    ev = o.evaluated_get(deps)
    me = ev.to_mesh()
    me.calc_loop_triangles()
    per[o.name] = len(me.loop_triangles)
    tris += len(me.loop_triangles)
    ev.to_mesh_clear()
pts = []
for o in parts:
    for c in o.bound_box:
        pts.append(o.matrix_world @ Vector(c))
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
shell_pts = [shell.matrix_world @ v.co for v in shell.data.vertices]
sd = max(p.x for p in shell_pts) - min(p.x for p in shell_pts)

def glb_json(path):
    with open(path, "rb") as f:
        data = f.read()
    ln = struct.unpack("<I", data[12:16])[0]
    return json.loads(data[20:20 + ln])

g = glb_json(glb_path)
report = {
    "triangles": tris, "triangles_par_objet": per,
    "materiaux": sorted({m.name for o in parts for m in o.data.materials}),
    "objets": [root.name, rig.name] + [o.name for o in parts],
    "os": [b.name for b in arm_data.bones],
    "actions": [a.name for a in (A_FLOAT, A_ORIENT, A_HALO, A_ALERT)],
    "diametre_coque_m": round(sd, 4),
    "encombrement_m": [round(mx.x - mn.x, 4), round(mx.y - mn.y, 4), round(mx.z - mn.z, 4)],
    "z_min_m": round(mn.z, 4), "z_max_m": round(mx.z, 4),
    "centre_orbe_z_m": HOVER,
    "flottement_axe_vertical_ok": float_axis_ok,
    "glb_nodes": [n.get("name") for n in g.get("nodes", [])],
    "glb_animations": [a.get("name") for a in g.get("animations", [])],
    "glb_images": [i.get("name") for i in g.get("images", [])],
    "glb_materials": [m.get("name") for m in g.get("materials", [])],
    "glb_skins": len(g.get("skins", [])),
}
with open(os.path.join(REND, "mesures.json"), "w", encoding="utf-8") as f:
    json.dump(report, f, indent=2, ensure_ascii=False)
print("PIP_REPORT " + json.dumps(report, ensure_ascii=False))
