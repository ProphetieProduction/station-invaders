"""Prepare static batches for delivery without changing the working scene."""
import json
import struct
from .kit import *

def colliders():
    for i,(name,p,size,q,owner) in enumerate(proxies):
        b = Batch(COL,f"COL_{name}_{i:03d}",p)
        b.box(G,p,size)
        ob = b.build()
        if q is not None:
            ob.rotation_euler = q.to_euler()
        ob["target"] = owner
        ob["shape"] = "Box"
        ob.display_type = 'WIRE'
        ob.hide_render = True
        ob.hide_set(True)

def combine(group):
    sources = [b for b in batches if b.group==group and b.name.startswith("SM_")]
    if len(sources)<2:
        return
    target = Batch(group,"Static_Batch")
    for b in sources:
        for delta in (V(),*b.copies):
            n = len(target.v)
            target.v.extend(v+b.pivot+delta for v in b.v)
            target.f.extend(tuple(n+j for j in f) for f in b.f)
            target.surfaces.extend(b.surfaces)
    source_names = {b.name for b in sources}
    for ob in list(sets[group].objects):
        if ob.data and ob.data.name in source_names:
            sets[group].objects.unlink(ob)
    for ob in sets[COL].objects:
        if ob["target"] in source_names:
            ob["target"] = target.name
    for ob in sets[STICK].objects:
        if ob.get("support") in source_names:
            ob["support"] = target.name
    target.build()

def glb(path):
    with path.open("rb") as file:
        magic,version,length,n,typ = struct.unpack("<4s4I",file.read(20))
        assert magic==b'glTF' and version==2 and length==path.stat().st_size
        doc = json.loads(file.read(n))
    draw,tri = 0,0
    for node in doc["nodes"]:
        if 'mesh' not in node:
            continue
        for prim in doc["meshes"][node["mesh"]]["primitives"]:
            assert {"TEXCOORD_0","TEXCOORD_1","NORMAL"}<=set(prim["attributes"])
            draw += 1
            tri += doc["accessors"][prim["indices"]]["count"]//3
    return draw,tri,doc

def deliver(scene):
    out = ROOT/"export"
    out.mkdir(exist_ok=True)
    colliders()
    bpy.context.view_layer.update()
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/(NAME+".blend")),compress=True)
    # Use a temporary export hierarchy. No further save to the authoring file.
    for group in (PROP,STRUCT,BAY,WALK,VENT,STICK):
        combine(group)
    groupings = {
        "NefTerminus":(STRUCT,ZONE,BAY,WALK,STICK,DRY,RF,ACT,PROP,VENT,H),
        "Exterior_Backdrop":(EXT,),
        "Colliders":(COL,)
    }
    result = {}
    for file,groups in groupings.items():
        bpy.ops.object.select_all(action='DESELECT')
        parents = {}
        for group in groups:
            objects = list(sets[group].objects)
            parent = parents[group] = place(group,group,None)
            if group==ZONE:
                parent.parent = parents[STRUCT]
            for ob in objects+[parent]:
                if ob!=parent and ob.parent is None:
                    ob.parent = parent
                ob.hide_set(False)
                ob.select_set(True)
        bpy.context.view_layer.update()
        path = out/(file+".glb")
        assert 'FINISHED' in bpy.ops.export_scene.gltf(
            filepath=str(path),export_format='GLB',use_selection=True,export_yup=True,
            export_extras=True,export_animations=False,export_texcoords=True,
            export_normals=True,export_tangents=False,export_materials='EXPORT')
        assert 'FINISHED' in bpy.ops.export_scene.fbx(
            filepath=str(out/(file+".fbx")),use_selection=True,axis_forward='-Z',axis_up='Y',
            apply_scale_options='FBX_SCALE_ALL',use_custom_props=True,global_scale=1,
            bake_anim=False,object_types={'EMPTY','MESH'},path_mode='COPY',embed_textures=True)
        draws,tris,doc = glb(path)
        result[file] = (draws,tris)
        print("EXPORT",file,draws,tris)
        if file=="NefTerminus":
            nodes = {n["name"]:n for n in doc["nodes"]}
            assert len([k for k in nodes if k.startswith("Grip_H")])==48
            assert all(k in nodes for k in ("Prop_BioPlant","Zone_Greenhouse","Zone_SampleAirlock",
                       "Prop_CleanerBot_PoseNef","Prop_CoffeeStation","Prop_CoffeePuddle","Prop_ElecNode",
                       "Prop_R12_Tank","Prop_R12_Silhouette","Char_Pip_Guardian",
                       *[f"SM_REFL_RF{i}" for i in range(1,6)]))
            assert not any(k.startswith("REF_") for k in nodes)
            from .routes import points
            for j,(x,y,z) in enumerate(points,1):
                assert (V(nodes[f"H{j:02d}"]["translation"])-V((x,z,-y))).length<1e-4
    assert sum(result[k][0] for k in ("NefTerminus","Exterior_Backdrop"))<=150
    return result
