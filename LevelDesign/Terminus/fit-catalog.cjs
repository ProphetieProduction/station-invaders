// Offline import. From Unity install @gltf-transform/core@4 and sharp@0.34.5
// under Logs/Fitting, then node ../LevelDesign/Terminus/fit-catalog.cjs <engine-root>.
const fs=require('node:fs'), path=require('node:path'), crypto=require('node:crypto');
const root=path.resolve(process.argv[2]), project=path.resolve(__dirname,'../../Unity');

const deps=path.join(project,'Logs/Fitting/node_modules');
const sharp=require(path.join(deps,'sharp'));
const {NodeIO}=require(path.join(deps,'@gltf-transform/core'));
const dest=path.join(project,'Assets/Resources/StationFittings');
fs.mkdirSync(dest,{recursive:true});
const manifest={reader:'StationInvaders/glb-static-v2',assets:[]};
function source(name) {
    const bytes=fs.readFileSync(path.join(root,'Catalog',name));
    manifest.assets.push({name,sha256:crypto.createHash('sha256').update(bytes).digest('hex')});
    return bytes;
}
const groups={
    Furniture:['MRI_Machine','Low_Cabinet_with_Screen','Desk_Lamp','IV_Stand','Lockers','Tripod_Work_Lamp','Waiting_Room_Chair',
        'Counter_Module','Workbench','Fluorescent_Light_Fixture','Glass_Door_Fridge','Metal_Shelving'],
    Industrial:['Hydraulic_Hatch','Pipe_Section','Liquid_Oxygen_Tank','Cargo_Crate','Bac-isotherme-empilable'],
    Kitchen:['Drip_Coffee_Machine','Coffee_Mug','Coffee_Pot'],
    Nature:['Fern_Cluster','Flower_Bed','Palm_Tree','Shrub'],
    Farming:['Vertical_Grow_Rack','Hose_Reel'],
    Tech:['Battery_Bank','Energy_Cell','Robot_Charging_Station','Fuel_Cell','Lecteur-de-retrait-orientable'],
    Urban:['Induction_Pad'],
    Tools:['Tool_Chest_Cart','Adjustable_Wrench']
};
// URP Lit consumes metallic in R, occlusion in G and smoothness in A.
// Filter data maps as linear bytes. Never flatten a cutout to JPEG.
async function material(id,m,plant,robot) {
    const texture=t=>sharp(t.getImage()).resize({width:1024,height:1024,fit:'inside',withoutEnlargement:true});
    const rgba=async t=>texture(t).ensureAlpha().raw().toBuffer({resolveWithObject:true});
    const base=m.getBaseColorTexture(), norm=m.getNormalTexture(), mr=m.getMetallicRoughnessTexture(), ao=m.getOcclusionTexture();
    for(const info of [m.getBaseColorTextureInfo(),m.getNormalTextureInfo(),m.getMetallicRoughnessTextureInfo(),m.getOcclusionTextureInfo()])
        if(info && info.getTexCoord()!==0)throw Error(id+' requires secondary UVs');
    const cut=m.getAlphaMode()==='MASK'||plant;
    if(m.getAlphaMode()==='BLEND'&&!plant)throw Error(id+' needs transparent sorting');
    const albedo=base?id+'_Albedo'+(cut?'.png':'.jpg'):robot?'Uniform_Albedo.png':null;
    if(base)await (cut?texture(base).png():texture(base).jpeg({quality:94})).toFile(path.join(dest,albedo));
    if(norm)await texture(norm).png().toFile(path.join(dest,id+'_Normal.png'));
    const metal=mr&&await rgba(mr), occ=ao&&await rgba(ao);
    const {width,height}=metal?.info||occ?.info||{width:1,height:1};
    const map=Buffer.alloc(width*height*4);
    for(let i=0;i<width*height;i++){
        const j=occ?Math.floor(i%width*occ.info.width/width)+occ.info.width*Math.floor(Math.floor(i/width)*occ.info.height/height):0;
        map[4*i]=Math.round((metal?.data[4*i+2]??255)*m.getMetallicFactor());
        map[4*i+1]=occ?.data[4*j]??255;
        map[4*i+3]=255-Math.round((metal?.data[4*i+1]??255)*m.getRoughnessFactor());
    }
    await sharp(map,{raw:{width,height,channels:4}}).png().toFile(path.join(dest,id+'_Mask.png'));
    // Keep the V07 ceramic receiver luminous, not the entire graphite deck.
    const glow=robot && m.getEmissiveTexture();
    if(glow)await texture(glow).png().toFile(path.join(dest,id+'_Glow.png'));
    const spec={glow:glow?true:undefined, emission:robot && m.getEmissiveFactor().some(x=>x>0)?m.getEmissiveFactor():undefined,
        emissive:id==='Induction_Pad'||undefined,albedo,color:m.getBaseColorFactor(),normal:!!norm,normalScale:m.getNormalScale(),
        occlusion:m.getOcclusionStrength(),doubleSided:m.getDoubleSided()||plant,cut,cutoff:m.getAlphaCutoff()};
    fs.writeFileSync(path.join(dest,id+'_Surface.stationpbr'),JSON.stringify(spec,null,2)+'\n');
}
async function model(data,id,group) {
    const doc=await new NodeIO().readBinary(data),root=doc.getRoot();
    const pieces=[],min=[Infinity,Infinity,Infinity],max=min.map(v=>-v);
    (root.getDefaultScene()||root.listScenes()[0]).traverse(node=>{
        const t=node.getWorldMatrix();
        // World basis and inverse transpose for non-uniformly scaled instances.
        const cross=(i,j)=>[0,1,2].map(a=>t[i+(a+1)%3]*t[j+(a+2)%3]-t[i+(a+2)%3]*t[j+(a+1)%3]);
        const co=[cross(4,8),cross(8,0),cross(0,4)];
        const det=co[0].reduce((v,x,i)=>v+x*t[i],0);
        for(const p of node.getMesh()?.listPrimitives()||[]){
            if(!det||p.getMode()!==4||node.getSkin())throw Error(id+' requires static triangles');
            const pos=p.getAttribute('POSITION'),norm=p.getAttribute('NORMAL'),uv=p.getAttribute('TEXCOORD_0');
            const count=pos.getCount(),v=new Float32Array(count*8);
            const x=[],n=[],u=[];
            for(let i=0;i<count;i++){
                pos.getElement(i,x);norm.getElement(i,n);uv.getElement(i,u);
                for(let a=0;a<3;a++){
                    const sign=a===0?-1:1;
                    const value=sign*(t[a]*x[0]+t[4+a]*x[1]+t[8+a]*x[2]+t[12+a]);
                    v[i*8+a]=value;
                    min[a]=Math.min(min[a],value);max[a]=Math.max(max[a],value);
                    v[i*8+3+a]=sign*(co[0][a]*n[0]+co[1][a]*n[1]+co[2][a]*n[2])/det;
                }
                v[i*8+6]=u[0];v[i*8+7]=1-u[1];
            }
            const indices=p.getIndices(),idx=new Uint32Array(indices?.getCount()??count);
            for(let i=0;i<idx.length;i++){
                const j=det>0?i+[0,1,-1][i%3]:i;
                idx[i]=indices?indices.getScalar(j):j;
                if(idx[i]>=count)throw Error(id+' index outside mesh');
            }
            pieces.push({v,idx,m:p.getMaterial()||doc.createMaterial()});
        }
    });
    // Each robot is rigid. Combine the disconnected islands of each finish
    // before writing, so the brush and housing can share the same PBR maps.
    if(group==='Robots'){
        const batches=new Map();
        for(const {v,idx,m} of pieces){
            if(!batches.has(m))batches.set(m,{v:[],idx:[],m});
            const dst=batches.get(m),offset=dst.v.length/8;
            for(const x of v)dst.v.push(x);
            for(const i of idx)dst.idx.push(offset+i);
        }
        pieces.length=0;
        for(const {v,idx,m} of batches.values())pieces.push({v:Float32Array.from(v),idx:Uint32Array.from(idx),m});
    }
    const size=max.map((x,a)=>x-min[a]),pivot=min.map((x,a)=>a===1?x:x+size[a]/2);
    if(!pieces.length||!size.every(Number.isFinite))throw Error(id+' invalid bounds');
    const ints=(...x)=>Buffer.from(Int32Array.from(x).buffer),blocks=[ints(2,pieces.length)];
    const submeshes=[];
    for(const [i,{v,idx,m}] of pieces.entries()){
        for(let k=0;k<v.length;k+=8)for(let a=0;a<3;a++)v[k+a]-=pivot[a];
        const key=i?id+'_'+i:id;
        await material(key,m,group==='Nature',group==='Robots');
        submeshes.push({key,triangles:idx.length/3,source:m.getName()});
        blocks.push(ints(v.length/8,idx.length),Buffer.from(v.buffer),Buffer.from(idx.buffer));
    }
    return {bytes:Buffer.concat(blocks),size,pivot,submeshes,triangles:submeshes.reduce((s,p)=>s+p.triangles,0)};
}
// Read the same local source used by the first Unity integration. This is a
// working species binding, not studio approval of a character. Keep the GLB
// shape profiles. Use transverse cuts through the skin to animate the
// continuous surface net with the player's two tentacles and soft landings.
async function species(){
    const base='Assets/Models/Glue/CandidatA/';
    const source=base+'Glue_CandidatA.glb',record=base+'renders/mesures.json';
    const load=name=>fs.readFileSync(path.join(project,'..',name));
    const digest=name=>crypto.createHash('sha256').update(load(name)).digest('hex');
    const meta=JSON.parse(load(record)),doc=await new NodeIO().readBinary(load(source));
    const part=name=>doc.getRoot().listNodes().find(node=>node.getName()===name).getMesh().listPrimitives()[0];
    const body=part('Char_Glue'), pos=body.getAttribute('POSITION'),indices=body.getIndices();
    const floats=values=>Buffer.from(Float32Array.from(values).buffer);
    const ints=values=>Buffer.from(Int32Array.from(values).buffer);
    const chunks=[ints([1])];
    const sections=64;
    for(const [j,pose] of ['repos','gonfle','ecrase'].entries()){
        const change=j===0?null:body.listTargets()[j-1].getAttribute('POSITION');
        const xyz=Array.from({length:pos.getCount()},(_,i)=>{
            const d=change?change.getElement(i,[]):[0,0,0];
            return pos.getElement(i,[]).map((x,k)=>x+d[k]);
        });
        const y=xyz.map(v=>v[1]),bottom=Math.min(...y),height=Math.max(...y)-bottom;
        if(Math.abs(height-meta.dimensions_m[pose].hauteur_z)>.00002)throw Error('Stale measurements for '+pose);
        const radius=new Float32Array(sections+1);
        for(let i=0;i<indices.getCount();i++){
            const a=xyz[indices.getScalar(i)],b=xyz[indices.getScalar(i%3===2?i-2:i+1)];
            if(b[1]<=a[1])continue;
            for(let j=0;j<=sections;j++){
                const t=(bottom+height*j/sections-a[1])/(b[1]-a[1]);
                if(t<0||t>1)continue;
                const at=k=>a[k]+t*(b[k]-a[k]);
                radius[j]=Math.max(radius[j],Math.hypot(at(0),at(2)));
            }
        }
        const largest=Math.max(...radius);
        if(!(largest>0)||radius.slice(1,-1).some(x=>x<=0))throw Error('Incomplete profile for '+pose);
        chunks.push(floats(radius.map(x=>x/largest)));
    }
    // The runtime uses only deformation profiles, with no facial attachments.
    const payload=Buffer.concat(chunks);
    fs.writeFileSync(path.join(dest,'Venusian.bytes'),payload);
    manifest.species={source,record,sourceHash:digest(source),recordHash:digest(record),
        outputHash:crypto.createHash('sha256').update(payload).digest('hex')};
}
async function robots(){
    const sourceDir=path.join(project,'Assets/Models');
    // Untextured GLB finishes multiply a white texel by their baseColorFactor.
    // Unity drops a transient Texture2D.whiteTexture reference in player builds.
    await sharp({create:{width:4,height:4,channels:3,background:'white'}})
        .png().toFile(path.join(dest,'Uniform_Albedo.png'));
    const entries=[];
    for(const [id,file,card] of [
        ['Pip_Guardian','Characters/Pip/Pip_Guardian.glb','Characters/Pip/renders/mesures.json'],
        ['CleanerBot','Props/CleanerBot/Prop_CleanerBot.glb','Props/CleanerBot/cleanerbot_mesures.json']
    ]){
        const data=fs.readFileSync(path.join(sourceDir,file)),meta=fs.readFileSync(path.join(sourceDir,card));
        const {bytes,...info}=await model(data,id,'Robots');
        if(JSON.parse(meta).triangles!==info.triangles)throw Error('Robot mesh mismatch '+file);
        fs.writeFileSync(path.join(dest,id+'.bytes'),bytes);
        const hash=b=>crypto.createHash('sha256').update(b).digest('hex');
        entries.push({id,file,card,sourceHash:hash(data),cardHash:hash(meta),outputHash:hash(bytes),...info});
        console.log(id,info.triangles,info.size,info.pivot);
    }
    fs.writeFileSync(path.join(__dirname,'station-robots.json'),JSON.stringify(entries,null,2)+'\n');
}
async function main(){
    await robots();
    if(process.argv.includes('--robots-only'))return;
    await species();
    const finish=JSON.parse(fs.readFileSync(path.join(__dirname,'DeckEnamel.json')));
    const tile=await model(fs.readFileSync(path.join(__dirname,finish.source)),finish.id,'Deck');
    if(tile.size[0]!==finish.pitchMetres || tile.size[2]!==finish.pitchMetres)throw Error('Deck pitch mismatch');
    if(process.argv.includes('--local-only')){
        const filename=path.join(__dirname,'station-fittings.json');
        const before=JSON.parse(fs.readFileSync(filename));
        before.species=manifest.species;
        fs.writeFileSync(filename,JSON.stringify(before,null,2)+'\n');
        return;
    }
    for(const [group,items] of Object.entries(groups)){
        const folder='Props/'+group;
        const names=fs.readdirSync(path.join(root,'Catalog',folder),{recursive:true});
        for(const id of items){
            const name=names.find(f=>path.basename(f)===id+'.glb');
            const {bytes,...info}=await model(source(folder+'/'+name.replaceAll('\\','/')),id,group);
            fs.writeFileSync(path.join(dest,id+'.bytes'),bytes);
            const entry=manifest.assets.at(-1);
            const companion=entry.name.replace(/\.glb$/,'.json');
            const bytesMeta=fs.readFileSync(path.join(root,'Catalog',companion));
            const metadata=JSON.parse(bytesMeta.toString().replace(/^\ufeff/,''));
            if(!metadata.name && !metadata.id)throw Error('Unidentified model: '+name);
            Object.assign(entry,{id,companion,catalogId:metadata.id,status:metadata.status,
                companionHash:crypto.createHash('sha256').update(bytesMeta).digest('hex'),...info});
            console.log(id,info.triangles,info.submeshes.length);
        }
    }
    for(const file of ['Props/Architecture/siding.png','Props/Architecture/subway.png','Effects/dust.png'])
        await sharp(source(file)).resize(512,512).png().toFile(path.join(dest,path.basename(file)));
    for(const id of ['doorClose_001','forceField_003','engineCircular_002'])
        fs.writeFileSync(path.join(dest,id+'.ogg'),source('Sounds/Kenney/Pack/kenney_sci-fi-sounds/Audio/'+id+'.ogg'));
    fs.writeFileSync(path.join(__dirname,'station-fittings.json'),JSON.stringify(manifest,null,2)+'\n');
}
main().catch(e=>{console.error(e);process.exitCode=1;});
