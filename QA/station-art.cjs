/* Local preflight and fresh left-eye contact sheets. From Unity:
   node ../QA/station-art.cjs [path-to-art-captures] */
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const project=path.resolve(__dirname,'../Unity');
const dir=path.join(project,'Assets/Resources/StationFittings');
const catalog=path.resolve(project,'../../../../Catalog');
const read=p=>fs.readFileSync(p);
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const canon=JSON.parse(read(path.join(catalog,'Studio/ArtDirection/prophetie-canon.json')));
assert.equal(canon.schema,'grok.art-direction/2');
assert.equal(canon.overrides['station-invaders'].era,'2049');
assert.equal(canon.settings.exposure,100);
assert.deepEqual(canon.settings.pbr.skinClothHairRoughness,[.61,.68]);
assert.equal(canon.settings.pbr.skinClothHairMetallic,0);
const manifest=require('../LevelDesign/Terminus/station-fittings.json');
const lab=read(path.join(project,'Assets/Scripts/GlueLab/StationLaboratory.cs')).toString();
for(const id of ['Fuel_Cell','Lecteur-de-retrait-orientable','Workbench','Glass_Door_Fridge','Metal_Shelving',
    'Counter_Module','Fluorescent_Light_Fixture','Cargo_Crate','Bac-isotherme-empilable']){
    assert(lab.includes('"'+id+'"'),id+' unmounted');
    assert(manifest.assets.some(a=>a.id===id && a.name.startsWith('Props/') && a.name.endsWith('.glb')),id+' missing GLB');
}
const prefab=read(path.join(project,'Assets/Art/LevelDesign/TerminusBay/TerminusBay.prefab')).toString().replaceAll('\r','');
assert(!prefab.includes('Prop_KidSample_'),'obsolete sample model');
for(const anchor of ['Slide','Projection'])
    assert.equal(prefab.split('m_Name: '+anchor+'\n').length-1,2,anchor+' optical registration points');
const deck=require('../LevelDesign/Terminus/DeckEnamel.json');
assert.equal(deck.pitchMetres,1);
const glb=read(path.join(project,'../LevelDesign/Terminus',deck.source));
assert.equal(glb.toString('ascii',0,4),'glTF');
const source=JSON.parse(glb.toString('utf8',20,20+glb.readUInt32LE(12)));
const enamel=source.materials.find(m=>m.name===deck.id);
const pbr=enamel.pbrMetallicRoughness;
assert.equal(enamel.occlusionTexture.index,pbr.metallicRoughnessTexture.index);
const layers=[enamel.normalTexture,pbr.baseColorTexture,pbr.metallicRoughnessTexture];
assert.equal(new Set(layers.map(t=>source.textures[t.index].source)).size,3);
for(const t of layers)assert(Number.isInteger(source.images[source.textures[t.index].source].bufferView));
const finish=JSON.parse(read(path.join(dir,deck.id+'_Surface.stationpbr')));
assert(finish.normal && finish.occlusion && finish.albedo===deck.id+'_Albedo.jpg');
for(const file of [finish.albedo,deck.id+'_Mask.png',deck.id+'_Normal.png'])
    assert(read(path.join(dir,file)).length>0,file);
assert.equal((prefab.match(/m_Name: SM_Sticky_Surfaces_Floor[0-5]_01\n/g)||[]).length,6);
const species=manifest.species;
assert.equal(sha(read(path.join(project,'..',species.source))),species.sourceHash);
assert.equal(sha(read(path.join(project,'..',species.record))),species.recordHash);
const profile=read(path.join(dir,'Venusian.bytes'));
assert.equal(sha(profile),species.outputHash);
assert.equal(profile.readInt32LE(0),1);
let offset=4;
for(const state of ['rest','inflated','compressed']){
    const ring=Array.from({length:65},()=>{offset+=4;return profile.readFloatLE(offset-4);});
    assert.equal(Math.max(...ring),1,state+' not normalized');
    assert(ring.slice(1,-1).every(r=>r>0),state+' open section');
}
assert.equal(offset,profile.length);
assert(manifest.assets.some(a=>a.catalogId==='V07' && a.id==='Induction_Pad'));
assert(JSON.parse(read(path.join(dir,'Induction_Pad_Surface.stationpbr'))).emissive);
let total=0,parts=0;
for(const asset of manifest.assets){
    const src=read(path.join(catalog,asset.name));
    assert.equal(sha(src),asset.sha256,asset.name+' changed');
    if(!asset.id)continue;
    assert.equal(asset.companion,asset.name.replace(/\.glb$/,'.json'));
    assert.equal(sha(read(path.join(catalog,asset.companion))),asset.companionHash,asset.name+' metadata changed');
    const doc=JSON.parse(src.subarray(20,20+src.readUInt32LE(12)));
    const triangles=doc.nodes.filter(n=>n.mesh!=null).flatMap(n=>doc.meshes[n.mesh].primitives)
        .reduce((sum,p)=>sum+doc.accessors[p.indices??p.attributes.POSITION].count/3,0);
    assert.equal(asset.triangles,triangles,asset.id);
    const buf=read(path.join(dir,asset.id+'.bytes'));
    let pos=0;
    const next=()=>{const n=buf.readUInt32LE(pos);pos+=4;return n;};
    assert.equal(next(),2);
    assert.equal(next(),asset.submeshes.length);
    const min=[Infinity,Infinity,Infinity],max=min.map(v=>-v);
    let faces=0;
    for(const part of asset.submeshes){
        const count=next(),indices=next();
        for(let j=0;j<count*8;j++,pos+=4){
            const x=buf.readFloatLE(pos),k=j%8;
            assert(Number.isFinite(x));
            if(k<3){min[k]=Math.min(min[k],x);max[k]=Math.max(max[k],x);}
        }
        assert.equal(indices,3*part.triangles);
        for(let j=0;j<indices;j++)assert(next()<count);
        faces+=indices/3;parts++;
        const key=part.key;
        const mat=JSON.parse(read(path.join(dir,key+'_Surface.stationpbr')));
        for(const file of [mat.albedo,key+'_Mask.png',mat.normal&&key+'_Normal.png'].filter(Boolean))
            assert(fs.statSync(path.join(dir,file)).size>0);
        if(asset.name.includes('/Nature/'))assert(mat.cut && mat.doubleSided && mat.albedo.endsWith('.png'));
    }
    for(let j=0;j<3;j++)assert(Math.abs(max[j]-min[j]-asset.size[j])<1e-5);
    assert.equal(pos,buf.length);
    assert.equal(faces,triangles);
    total+=faces;
}
console.log(canon.id,canon.overrides['station-invaders'].era,parts,'submeshes,',total,'triangles preserved');
async function review(folder){
    const sharp=require(path.join(project,'Logs/Fitting/node_modules/sharp'));
    const proof={images:{}};
    async function sheet(file,names){
        const layers=[];
        for(const [i,name] of names.entries()){
            const raw=read(path.join(folder,'Art'+name+'.png'));
            const image=sharp(raw).removeAlpha();
            const {data,info}=await image.raw().toBuffer({resolveWithObject:true});
            let white=0,min=255,max=0;
            for(let p=0;p<data.length;p+=3){
                if(Math.min(data[p],data[p+1],data[p+2])>=250)white++;
                min=Math.min(min,data[p+1]);max=Math.max(max,data[p+1]);
            }
            assert(max-min>20,name+' empty capture');
            proof.images[name]={sha256:sha(raw),whiteFraction:white/(info.width*info.height)};
            const input=await sharp(raw).resize(480,480,{fit:'contain'}).png().toBuffer();
            layers.push({input,left:i%3*480,top:Math.floor(i/3)*480});
        }
        await sharp({create:{width:1440,height:480*names.length/3,channels:3,background:'black'}})
            .composite(layers).png().toFile(path.join(folder,file+'.png'));
    }
    await sheet('CrewKit',['Mara','Idris','Soo','Uniform','Crew','Profile']);
    await sheet('StationPico',['Garden','Canopy','Nursery','Rack','Habitat','Galley','R12','Culture','Gel']);
    await sheet('GelRecovery',['Splat','Memory','Rest']);
    await sheet('SurfaceReview',['Comparator','Culture','Gel']);
    fs.writeFileSync(path.join(folder,'art-report.json'),JSON.stringify(proof,null,2));
}
if(process.argv[2])review(path.resolve(process.argv[2])).catch(e=>{console.error(e);process.exitCode=1;});
