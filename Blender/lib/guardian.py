"""Static CP-04 from T-000810. Keep the original rig and eight finishes out of the nave."""
from .kit import Batch, PROP, ROOT, V, X, Y, Z, G, S, R, E, bpy, rot

PIP = ROOT.parent/"Assets/Models/Characters/Pip/Pip_Guardian.blend"
CENTER = V((-8.82,-5.873,1.972))

def dock(b):
    # A low charging shoe leaves air between the globe, the back wall and the halo.
    p = CENTER
    b.box(G,p-Y*.41,(.514,.211,.628),.043,style="panel")
    b.box(R,p-Y*.298,(.455,.024,.55),.005)
    b.quad(E,[p-Y*.285+X*x+Z*z for x,z in
              ((.218,-.259),(-.218,-.259),(-.218,.259),(.218,.259))],"dock")
    b.box(G,p-Y*.121-Z*.248,(.295,.457,.072),.021)
    b.cyl(S,p-Z*.217,.174,.048,Z,36,.008)
    b.cyl(G,p-Z*.194,.159,.022,Z,36,.004)
    b.ring(E,p-Z*.182,.099,.092,.004,Z,36)
    for sign in (-1,1):
        b.box(S,p+sign*X*.229-Y*.276,(.035,.082,.392),.011)
        for height in (-.172,.172):
            b.cyl(G,p+sign*X*.229-Y*.232+Z*height,.009,.01,Y,8)

def orb():
    batch = Batch(PROP,"Char_Pip_Guardian",CENTER)
    finishes = {"Shell":E,"Halo":E,"Face":E,"StatusLED":E,"Graphite":G,"Lens":R,"Steel":S}
    with bpy.data.libraries.load(str(PIP),link=True) as (_,data):
        data.collections = [batch.name]
    source = data.collections[0]
    scene = bpy.context.scene
    scene.collection.children.link(source)
    bpy.context.view_layer.update()
    origin = source.all_objects["Pip_Shell"].matrix_world.translation
    # Look down towards the counter. Counter-tilt the independent halo so the
    # eye-level view doesn't reduce a luminous ring to a horizontal bar.
    pose = rot(.16,3,'Z') @ rot(-.19,3,'X')
    for ob in source.all_objects:
        if ob.type!='MESH' or ob.name=="Pip_Core":
            continue  # sealed inside the emissive shell
        mesh = ob.data
        start = len(batch.v)
        orient = rot(.15,3,'X') if ob.name=="Pip_Halo" else pose
        batch.v.extend(orient @ (ob.matrix_world @ v.co-origin) for v in mesh.vertices)
        for f in mesh.polygons:
            key = mesh.materials[f.material_index].name.removeprefix("M_Pip_")
            style = "gold" if finishes[key]==E else None
            if key in ("Shell","Face"):
                offset = .5 if key=="Face" else 0
                style = [(offset+u*.5,v*.5) for u,v in
                         (mesh.uv_layers[0].data[i].uv for i in f.loop_indices)]
            batch.face([start+i for i in f.vertices],finishes[key],style,f.use_smooth)
    scene.collection.children.unlink(source)
    bpy.data.libraries.remove(source.library)
