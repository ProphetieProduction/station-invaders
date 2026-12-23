"""Reopen the native file, then import all six payloads in isolated scenes."""
from pathlib import Path
import sys
import bpy
from mathutils import Vector
ROOT = Path(__file__).resolve().parent
sys.path.insert(0,str(ROOT))
sys.dont_write_bytecode = True
from lib import kit, routes, checks, review, export

def near(v,w,tol=.0002):
    assert (Vector(v)-Vector(w)).length<tol,(tuple(v),tuple(w))

def check_window_and_pip():
    """Test the actual sight line and the two silhouettes after loading each format."""
    scene = bpy.context.scene
    tank = scene.objects["Prop_R12_Tank"]
    young = scene.objects["Prop_R12_Silhouette"]
    def shader(name):
        nodes = bpy.data.materials[name].node_tree.nodes
        return next(n for n in nodes if n.type=='BSDF_PRINCIPLED').inputs
    beacon = shader("M_Beacon")
    assert beacon["Emission Color"].is_linked and abs(beacon["Emission Strength"].default_value-5)<.001
    assert abs(shader("M_Glass_Dark")["Alpha"].default_value-.064)<.001
    assert young.parent==tank and .025<=young.dimensions.z<=.0305
    # A solid oval would fail the two raised/trailing arm probes or the gaps.
    def inside(y,z):
        return young.ray_cast((.03,y/1000,z/1000),(-1,0,0))[0]
    assert inside(0,0) and inside(15,2) and inside(-15,-5)
    assert not inside(15,-5) and not inside(-15,2)
    eye = Vector(routes.WINDOW_VIEW)
    target = young.matrix_world.translation
    ray = (target-eye).normalized()
    deps = bpy.context.evaluated_depsgraph_get()
    for obj,mat in ((tank,"M_Glass_Dark"),(tank,"M_Glass_Dark"),
                    (young,"M_Beacon"),(young,"M_Beacon"),(tank,"M_Beacon")):
        found,hit,_,index,actual,_ = scene.ray_cast(deps,eye,ray,distance=.2)
        assert found and actual==obj,(actual,obj)
        assert obj.data.materials[obj.data.polygons[index].material_index].name==mat
        eye = hit+ray*.0001
    pip = scene.objects["Char_Pip_Guardian"]
    near(pip.matrix_world.translation,(-8.82,-5.873,1.972))
    # Separate the luminous 30 cm globe from the tilted halo above it.
    mesh = pip.data
    light = [mesh.vertices[j].co for f in mesh.polygons
             if mesh.materials[f.material_index].name=="M_Beacon" for j in f.vertices]
    shell = [p for p in light if abs(p.length-.15)<.001]
    halo = [p for p in light if p.z>.17]
    assert all(max(p[i] for p in shell)-min(p[i] for p in shell)>.295 for i in range(3))
    assert max(p.x for p in halo)-min(p.x for p in halo)>.23
    print("PASS R-12 through glass, height (mm)",round(young.dimensions.z*1000,2),
          "Pip globe and halo",tuple(round(s,4) for s in pip.dimensions))

def check_import(path,count):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if path.suffix==".glb":
        bpy.ops.import_scene.gltf(filepath=str(path))
    else:
        bpy.ops.import_scene.fbx(filepath=str(path),use_anim=False)
    bpy.context.view_layer.update()
    objs = bpy.context.scene.objects
    meshes = [ob for ob in objs if ob.type=="MESH"]
    assert meshes and all(len(ob.data.uv_layers)>=2 for ob in meshes)
    actual = sum(len(ob.data.loop_triangles) for ob in meshes)
    assert count==actual,(path,count,actual)
    if path.stem=="NefTerminus":
        check_window_and_pip()
        for i,p in enumerate(routes.points,1):
            near(objs[f"H{i:02d}"].matrix_world.translation,p)
        for name,(p,size) in measures.items():
            ob = objs[name]
            near(ob.matrix_world.translation,p)
            near(ob.dimensions,size)
        assert not any(ob.name.startswith(("COL_","REF_")) for ob in objs)
        assert sum(ob.name.startswith("Grip_H") for ob in objs)==48
    elif path.stem=="Colliders":
        assert all(ob.name.startswith("COL_") for ob in meshes)
        for ob in meshes:
            origin,size = bounds[ob.name]
            near(ob.matrix_world.translation,origin)
            near(ob.dimensions,size)
    else:
        sky = next(ob for ob in meshes if "Atmosphere" in ob.name)
        near(sky.dimensions,(290,290,290),.002)
    print("PASS",path.name,len(meshes),"meshes",actual,"triangles")

bpy.ops.wm.open_mainfile(filepath=str(ROOT/(kit.NAME+".blend")))
kit.sets.update({g.name:g for g in bpy.data.collections})
totals = checks.summary()
assert not bpy.data.libraries
near(bpy.data.objects["r12-window"].location,routes.WINDOW_VIEW)
check_window_and_pip()
assert all(i.packed_file for i in bpy.data.images if i.source=="FILE")
assert len([ob for ob in bpy.context.scene.objects if ob.type=="LIGHT"])==3
bounds = {ob.name:(ob.matrix_world.translation.copy(),ob.dimensions.copy()) for ob in kit.sets[kit.COL].objects}
measures = {ob.name:(ob.matrix_world.translation.copy(),ob.dimensions.copy())
            for ob in bpy.context.scene.objects if ob.name.startswith(("Prop_","Char_","Zone_","SM_REFL_"))}
near(measures["Prop_CleanerBot_PoseNef"][1],(.45,.45,.15))
near(bpy.data.objects["REF_Egg"].dimensions,(.06,.06,.06))
near(bpy.data.objects["glue-egg-scale"].location,(-9.722,-5.12,.94))
window = measures["SM_REFL_RF5"][1]
assert abs(window.x-18)<.0001 and abs(window.z-7)<.0001

# Measure contact planes, not the dimensions of the combined set with trim and sky.
def extent(o,axis):
    return max((o.matrix_world.to_3x3()@v.co)[axis] for v in o.data.vertices)

def planes(part,axis,face):
    return {round(o.location[axis]+face*extent(o,axis),4)
            for o in kit.sets[kit.COL].objects if o.name.startswith("COL_"+part+"_")}
assert planes("Floor",2,1)=={0}
assert planes("Roof",2,-1)=={12}
assert planes("Side",1,-1).issuperset({7})
assert planes("Side",1,1).issuperset({-7})
assert planes("Bridge",2,1)=={4,8}
assert planes("Bulkhead",0,0)=={-12,12}
deck = kit.sets[kit.STICK].objects["SM_Sticky_Surfaces_Hull_Deck_01"].data
ribs = {round(v.co.x-.14,3) for v in deck.vertices if abs(v.co.y-4)<.0001
        and abs(v.co.z-.0275)<.0001 and abs((v.co.x-.14)/4-round((v.co.x-.14)/4))<.0001}
assert ribs==set(range(-12,13,4)), ribs
print("PASS nominal 24 x 14 x 12 m, 6 bays, decks at 0 / 4 / 8 m")
for group in (kit.H,kit.COL):
    assert len(kit.sets[group].objects)>0
exterior = sum(len(o.data.loop_triangles) for o in kit.sets[kit.EXT].objects)
draws,_,doc = export.glb(ROOT/"export/NefTerminus.glb")
materials = {m["name"]:m for m in doc["materials"]}
glass = materials["M_Glass_Dark"]
assert glass["alphaMode"]=="BLEND" and glass["pbrMetallicRoughness"]["baseColorFactor"][3]<.1
light = materials["M_Beacon"]
assert "emissiveTexture" in light and light["extensions"]["KHR_materials_emissive_strength"]["emissiveStrength"]>1
outside,_,sky = export.glb(ROOT/"export/Exterior_Backdrop.glb")
assert draws+outside<=150 and len(set(materials)|{m["name"] for m in sky["materials"]})<=12
print("PASS GLB glass, emissive atlas and primitive counts",draws,outside)
for suffix in ("glb","fbx"):
    for stem,n in (("NefTerminus",totals-exterior),("Exterior_Backdrop",exterior),("Colliders",12*len(bounds))):
        check_import(ROOT/"export"/(stem+"."+suffix),n)
if "--models-only" not in sys.argv:
    import struct
    for j,(name,*_) in enumerate(review.shots,1):
        with (ROOT/"checks"/f"check-{j:02d}-{name}.png").open("rb") as file:
            header = file.read(24)
            assert header.startswith(b"\x89PNG") and struct.unpack(">II",header[16:24])==(1920,1080)
print("Delivery verified")
