"""Bake the licensed catalogue meshes, fitted clothes and captured poses for Unity.

blender -b -P Blender/terminus_crew.py -- --out QA/crew-fit
Use --legacy-jersey to reproduce the old proximity weights for comparison.
Without --out the export goes to Unity/Assets/Art/TerminusCrew.
"""
from pathlib import Path
import argparse, bpy, struct, sys
from mathutils import Matrix, Vector, Quaternion
root=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'Blender'))
from lib.jersey import fit_jersey

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--out',type=Path,default=root/'Unity/Assets/Art/TerminusCrew')
parser.add_argument('--legacy-jersey',action='store_true')
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
catalog=root.parents[2]/'Catalog/Characters'
out=args.out.resolve()
out.mkdir(parents=True,exist_ok=True)
# Character faces Blender -Y. Reflect to Unity left-handed +Z.
basis=Matrix(((-1,0,0),(0,0,1),(0,-1,0)))
def write(fmt,*values): f.write(struct.pack('<'+fmt,*values))
def string(s):
    b=s.encode();write('i',len(b));f.write(b)
def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if path.suffix=='.glb': bpy.ops.import_scene.gltf(filepath=str(path))
    else: bpy.ops.import_scene.fbx(filepath=str(path),use_anim=True)
    return next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')

def jersey_ease(y):
    return .88+.18*min(1,max(0,(y-1.025)/.135))

def sleeve_weights(vertices,tris):
    # Use exported float32 positions and triangle order, including split UV
    # seams, to match lib.jersey.stage_pair when re-baking a complete rig.
    points=[]
    for x,y,z in vertices:
        ease=jersey_ease(y)
        points.append((x/ease,y,z/ease))
    faces=(tris[n:n+3] for n in range(0,len(tris),3))
    joints={key:tuple(basis@p) for key,p in rest.items()}
    for influences in fit_jersey(points,faces,joints):
        values=sorted(((w,names.index(k)) for k,w in influences.items()),reverse=True)
        if (len(values)!=4 or any(not 0<=w<=1 for w,_ in values)
                or abs(sum(w for w,_ in values)-1)>1e-6):
            raise ValueError('Invalid jersey weights')
        yield [j for _,j in values],[w for w,_ in values]

def article(path,label):
    global rest, names, scale, parents
    rig=load(path)
    mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH' and len(o.vertex_groups)>0)
    if label=='Body':
        names=[b.name for b in rig.data.bones]
        assert len(names)==80
        parents={b.name:b.parent.name if b.parent else None for b in rig.data.bones}
        scale=1.77/mesh.dimensions.z
        rest={b.name:(rig.matrix_world @ b.head_local)*scale for b in rig.data.bones}
        write("i",len(names))
        for key in names:
            string(key)
            write("3f",*(basis@rest[key]))
    assert set(names)==set(b.name for b in rig.data.bones)
    image=next(i for i in bpy.data.images if 'basecolor' in i.name.lower() or i.name.startswith('T_Tissu_C'))
    image.filepath_raw=str(out/(gender+label+'.png'))
    image.file_format='PNG'
    image.save()
    m=mesh.data
    m.calc_loop_triangles()
    uv=m.uv_layers.active.data
    positions=[mesh.matrix_world@v.co for v in m.vertices]
    fit=label=='Jersey' and not args.legacy_jersey
    def original_weights(v):
        # Proximity weights can catch the resting forearm beside the pocket.
        # Keep trouser pockets and the tucked hem on the waist as the hand rises.
        height=positions[v.index].z*scale
        waist=label=='Cargo' or (label=='Jersey' and height<1.15)
        weights_by_joint={}
        for g in v.groups:
            if g.weight<=0:continue
            name=mesh.vertex_groups[g.group].name
            if waist and name.startswith(('upperarm','lowerarm','hand','thumb','index','middle','ring','pinky')):
                name='pelvis' if height<1.05 else 'spine_01'
            weights_by_joint[name]=weights_by_joint.get(name,0)+g.weight
        w=sorted(((weight,names.index(key)) for key,weight in weights_by_joint.items()),reverse=True)[:4]
        total=sum(x[0] for x in w)
        w.extend([(0,0)]*(4-len(w)))
        return [x[1] for x in w],[x[0]/total for x in w]
    weights=[] if fit else [original_weights(v) for v in m.vertices]
    # Remove the skin covered by both garments and the boots. Keep the neck and forearms.
    def exposed(i):
        if label!='Body':return True
        joint=names[weights[i][0][0]]
        height=positions[i].z*scale
        return (height>1.473 or (joint.startswith('upperarm') and height<1.303)
                or joint.startswith(('lowerarm','hand','thumb','index','middle','ring','pinky')))
    ids={}
    tris=[]
    for t in m.loop_triangles:
        if any(exposed(i) for i in t.vertices):
            for l in reversed(t.loops):
                key=(m.loops[l].vertex_index,*uv[l].uv)
                tris.append(ids.setdefault(key,len(ids)))
    def dressed(i):
        pos=basis@positions[i]*scale
        if label=='Jersey':
            # Tuck the shirt under the belt and keep the shoulders off the skin.
            ease=jersey_ease(pos.y)
            pos.x*=ease
            pos.z*=ease
        return pos
    vertices=[dressed(i) for i,u,v in ids]
    exported=sleeve_weights(vertices,tris) if fit else (weights[i] for i,u,v in ids)
    write("2i",len(ids),len(tris))
    for (i,u,v),pos,(bones,values) in zip(ids,vertices,exported,strict=True):
        norm=basis@(mesh.matrix_world.to_3x3()@m.vertices[i].normal).normalized()
        write('8f4B4f',*pos,*norm,u,v,*bones,*values)
    write(str(len(tris))+'i',*tris)
    print('ARTICLE',gender,label,len(ids),len(tris)//3)

def motion(file):
    rig=load(src/'Animations'/(file+'.fbx'))
    scene=bpy.context.scene
    start,end=map(round,rig.animation_data.action.frame_range)
    assert set(names)==set(b.name for b in rig.data.bones)
    string(file)
    write('if',end-start+1,scene.render.fps/scene.render.fps_base)
    # Solve each swing in its parent's frame. GLB and FBX bone roll conventions differ.
    pairs={'pelvis':'spine_01','head':'neck_02'}
    for side in ['l','r']:
        for a,b in [('upperarm','lowerarm'),('lowerarm','hand'),('thigh','calf'),('calf','foot'),('foot','ball'),('hand','middle_01'),('clavicle','upperarm')]:
            pairs[a+'_'+side]=b+'_'+side
    for i in range(1,5):pairs['spine_0'+str(i)]='spine_0'+str(i+1)
    pairs.update(spine_05='neck_01',neck_01='neck_02',neck_02='head')
    floor=[]
    for frame in range(start,end+1):
        scene.frame_set(frame)
        p={b.name:(rig.matrix_world@b.head)*scale for b in rig.pose.bones}
        base=p['root'].copy();base.z=0
        for k in p:p[k]-=base
        low=min(p['foot_l'].z,p['foot_r'].z)
        floor.append(low)
        q={}
        for k in names:
            parent=parents[k]
            r=q[parent] if parent else Quaternion()
            if k in pairs:
                other=pairs[k]
                r=(r@(rest[other]-rest[k])).rotation_difference(p[other]-p[k])@r
            q[k]=r
            # preserve twist joints and fingers in the solved segment's local space.
            if parent and (k not in pairs and k!='root'):
                p[k]=p[parent]+q[parent]@(rest[k]-rest[parent])
            pos=basis@p[k]
            rot=(basis@r.to_matrix()@basis.inverted()).to_quaternion()
            write('7f',*pos,rot.x,rot.y,rot.z,rot.w)
    print('TAKE',gender,file,end-start+1,round(min(floor),3),round(max(floor),3))

for gender,n in [('F','Femme-base'),('M','Homme-base')]:
    src=catalog/'Body/Base/Humans'/n
    with open(out/(gender+'.bytes'),'wb') as f:
        article(next((src/'Body/Game-ready UE5').glob('*.glb')),'Body')
        for item,label in [('tshirt_blanc_propre','Jersey'),('cargo_olive_poches','Cargo')]:
            article(next((catalog/'Wardrobe/Garments').glob(item+'*/**/*'+n+'.glb')),label)
        clips=['idle','walk','run','fold_arms','agree','look_around','play_mobile_game','greet_01','standing_relax']
        write("i",len(clips))
        for c in clips:motion(c)
