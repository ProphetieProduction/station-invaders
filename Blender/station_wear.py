"""Fit two catalogue outfits to existing Terminus flights, retaining their motion and faces.
Run from Unity: python ../Blender/station_wear.py <engine-root> (NumPy and Pillow).
"""
import io, sys, json, struct, math
from pathlib import Path
import numpy as np
from PIL import Image
from lib.jersey import fit_jersey

cat=Path(sys.argv[1]).resolve()/'Catalog/Characters'
art=Path('Assets/Art/TerminusCrew')
out=Path('Assets/Resources/StationWear')
out.mkdir(parents=True,exist_ok=True)

def read(p):
    # Some Garments paths exceed the legacy Windows path limit.
    source=Path('\\\\?\\'+str(p.resolve())) if sys.platform=='win32' else p
    b=source.read_bytes()
    n=struct.unpack_from('<I',b,12)[0]
    return json.loads(b[20:20+n]),b[n+28:]


def acc(g,b,i):
    a=g["accessors"][i]
    view=g['bufferViews'][a['bufferView']]
    dtype={5126:'<f',5123:'<H',5125:'<I',5121:'B'}[a['componentType']]
    width=dict(SCALAR=1,VEC3=3,VEC2=2,VEC4=4,MAT4=16)[a['type']]
    assert not view.get('byteStride') and not a.get('sparse')
    offset=view.get('byteOffset',0)+a.get('byteOffset',0)
    return np.frombuffer(b,dtype,offset=offset,count=a['count']*width).reshape(a['count'],width)

def outfit(code,sex):
    f=io.BytesIO((art/(code+'.bytes')).read_bytes())
    def integer():return struct.unpack('<i',f.read(4))[0]
    rest={f.read(integer()).decode():struct.unpack('<fff',f.read(12)) for _ in range(integer())}
    names=list(rest)
    assert len(names)==80
    game=cat/'Body/Base/Humans'/sex/'Body/Game-ready UE5'
    human,data=read(next(game.glob('*.glb')))
    scale=1.77/np.ptp(acc(human,data,0)[:,1])
    buf=io.BytesIO()
    for slot,cut in [('Jersey','tshirt_blanc_propre'),('Cargo','jean_noir_ajuste')]:
        name=cut+('_femme' if code=='F' else '')
        folder=cat/'Wardrobe/Garments'/name/'Essais'
        record=json.loads((folder.parent/'fiche.json').read_text(encoding='utf-8-sig'))
        if record['id']!=name:raise ValueError(f'Garment metadata mismatch for {name}')
        revision='v3' if code=='F' and slot=='Jersey' else 'v1'
        path=next(folder.glob(revision+' - */'+sex+'/'+name+'_'+sex+'.glb'))
        g,b=read(path)
        sk=g['skins'][0]
        joints=[g['nodes'][i]['name'] for i in sk['joints']]
        bind=acc(g,b,sk['inverseBindMatrices']).reshape(-1,4,4)
        axes=np.array([-1.,1.,1.])
        assert set(joints)==set(names)
        for j,key in enumerate(joints):
            assert np.linalg.norm(np.linalg.inv(bind[j])[3,:3]*scale*axes-rest[key])<.002,key
        material=g['materials'][0]['pbrMetallicRoughness']
        tex=g['textures'][material['baseColorTexture']['index']]
        view=g['bufferViews'][g['images'][tex['source']]['bufferView']]
        offset=view['byteOffset']
        image=Image.open(io.BytesIO(b[offset:offset+view['byteLength']])).convert('RGB')
        image=image.resize((1024,1024),Image.Resampling.LANCZOS)
        if slot=='Cargo':image=image.point(lambda x:min(255,16+3*x))
        # Reserve a swatch in the atlas margin for snaps and cuff hardware.
        image.paste((180,191,183),(0,0,10,10))
        image.save(out/(code+slot+'.jpg'),quality=95)
        vertices,indices=[],[]
        for part,p in enumerate(g['meshes'][0]['primitives']):
            def attr(k):return acc(g,b,p['attributes'][k])
            points=attr('POSITION')*axes*scale
            normals=attr('NORMAL')*axes
            uv=attr('TEXCOORD_0').copy()
            if p.get('material')==1:uv[:]=.005
            uv[:,1]=1-uv[:,1]
            tri=acc(g,b,p['indices']).reshape(-1,3)[:,::-1]
            shirt=slot=='Jersey'
            weights=list(fit_jersey(points,tri,rest)) if shirt and part==0 else None
            # Remove the buried tail only after tracing all seams for skinning.
            if shirt:
                tri=tri[points[tri,1].max(axis=1)>.997]
            indices.extend((tri+len(vertices)).tolist())
            ids,w=attr('JOINTS_0'),attr('WEIGHTS_0')
            for i,(x,y,z) in enumerate(points):
                if weights:
                    influence=weights[i]
                    # The turned cuff extends below the elbow on the roll-up.
                    for side in ('_l','_r'):
                        key='upperarm'+side
                        if key in influence and y<rest['lowerarm'+side][1]+.035:
                            ratio=min(1,(rest['lowerarm'+side][1]+.035-y)/.07)
                            influence['lowerarm'+side]=ratio*influence[key]
                            influence[key]*=1-ratio
                else:
                    influence={}
                    for j,value in zip(ids[i],w[i]):
                        key=joints[j]
                        if 'arm' in key or key.startswith(('hand','thumb','index','middle','ring','pinky')):
                            key='pelvis'
                        influence[key]=influence.get(key,0)+value
                if shirt:
                    arm=sum(weight for joint,weight in influence.items() if 'arm' in joint)
                    if arm>.02:
                        # Take in excess cloth around the arm, leaving the
                        # shoulder seam and the location of the elbow intact.
                        side='_l' if x<0 else '_r'
                        top=np.asarray(rest['upperarm'+side])
                        elbow=np.asarray(rest['lowerarm'+side])
                        axis=top+(elbow-top)*min(1,max(0,(top[1]-y)/(top[1]-elbow[1])))
                        taper=arm*min(1,max(0,(1.37-y)/.17))*(.24 if code=='M' else .085)
                        x+=(axis[0]-x)*taper
                        z+=(axis[2]-z)*taper
                    # Fit the tucked hem inside the waistband, including the
                    # placket. Pin it to the pelvis so bending cannot pull it out.
                    waist=1.105 if code=='F' else 1.07
                    tuck=min(1,max(0,(waist+.048-y)/.058))*(1-arm)
                    centre=.025 if code=='F' else .004
                    radius=math.hypot(x/.127,(z-centre)/.083)
                    ease=1-tuck*(1-min(.83,1/max(.01,radius)))
                    x*=ease
                    z=centre+(z-centre)*ease
                    if tuck>.001:
                        influence={k:v*(1-tuck) for k,v in influence.items()}
                        influence['pelvis']=influence.get('pelvis',0)+tuck
                links=sorted(((v,names.index(k)) for k,v in influence.items()),reverse=True)[:4]
                links+=[(0,0)]*(4-len(links))
                total=sum(v for v,_ in links)
                assert total>.94
                vertices.append(struct.pack('<8f4B4f',x,y,z,*normals[i],*uv[i],
                    *(j for _,j in links),*(v/total for v,_ in links)))
        buf.write(struct.pack('<ii',len(vertices),3*len(indices)))
        buf.write(b''.join(vertices))
        buf.write(np.asarray(indices,dtype='<i4').tobytes())
        print(path.name,len(vertices),len(indices))
    (out/(code+'Outfit.bytes')).write_bytes(buf.getvalue())

outfit('F','Femme-base')
outfit('M','Homme-base')
