// One authored metre of pressurised deck, exported as an embedded GLB material.
// Run with the same local sharp + glTF Transform install as fit-catalog.
const path=require('node:path'),fs=require('node:fs');
const dep=path.resolve(__dirname,'../../Unity/Logs/Fitting/node_modules');
const sharp=require(path.join(dep,'sharp'));
const {Document,NodeIO}=require(path.join(dep,'@gltf-transform/core'));
const n=1024,id='DeckEnamel',u=n*n;
const base=Buffer.alloc(3*u),normal=Buffer.alloc(3*u),orm=Buffer.alloc(3*u),z=new Float32Array(u);
let seed=2049;
const rand=()=>((seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296-.5);
const clamp=v=>Math.max(0,Math.min(1,v));
const byte=x=>Math.round(255*clamp(x));
const band=(x,r,w=1)=>clamp(.5+(r-Math.abs(x))/w);
const rows=Array.from({length:n},rand);
// Brushed alloy under satin blue-grey enamel. Fasteners align with the
// existing 40 mm deck offsets. All heights below are in millimetres.
for(let y=0;y<n;y++)for(let x=0;x<n;x++){
    const i=x+y*n, a=(x+.5)*1000/n,b=(y+.5)*1000/n;
    const dx=Math.min(a,1000-a),dy=Math.min(b,1000-b),edge=Math.min(dx,dy,(dx+dy-23)*.7071);
    const collar=Math.hypot(dx-40,dy-40);
    const seam=band(edge,4,2.3), bevel=band(edge-7,2.6,2);
    const rim=band(edge-19,1.3,1.2),seal=band(collar-14,1.4,1.4);
    const tread=clamp((edge-64)/5);
    const wrap=x=>x-Math.floor(x+.5);
    const stud=Math.hypot(wrap((a+b)/17),wrap((a-b)/17));
    const dimple=clamp((.24-stud)*7)*tread;
    const relief=clamp((.33-stud)*6)*tread;
    const line=band(edge-50,2.15,1.2)*band(Math.max(dx,dy)-227,115,3);
    const lip=band(edge-43,1.4)*band(Math.max(dx,dy)-126,14);
    const dust=rand(),grain=rand(),brushing=rows[y]*.61+grain*.39;
    const wear=.52*Math.sin(.038*a+.026*b)+.4*Math.cos(.087*a-.121*b)+dust;
    const steel=Math.max(bevel,band(collar,12),lip);
    let paint=1-.72*seam-.55*seal-.32*rim-.21*dimple+.034*wear+.11*dust+.056*brushing+.34*steel;
    z[i]=-.97*seam-.36*rim-.4*seal+.18*bevel-.33*relief+.034*grain+.018*brushing;
    for(let c=0;c<3;c++)base[3*i+c]=byte((1-line)*[.48,.528,.55][c]*paint+line*[.76,.55,.31][c]);
    orm[3*i]=byte(1-.52*seam-.26*seal-.29*rim-.16*dimple);
    orm[3*i+1]=byte(.54+.13*grain+.05*wear-.22*steel+.11*relief);
    orm[3*i+2]=byte(.15+.64*steel+.07*brushing);
}
for(let y=0;y<n;y++)for(let x=0;x<n;x++){
    const i=x+y*n;
    const dx=(z[(x+n-1)%n+y*n]-z[(x+1)%n+y*n])*.84;
    const dy=(z[x+((y+1)%n)*n]-z[x+((y+n-1)%n)*n])*.84;
    const length=Math.hypot(dx,dy,1);
    normal[3*i]=byte(.5+.5*dx/length);normal[3*i+1]=byte(.5+.5*dy/length);normal[3*i+2]=byte(.5+.5/length);
}
async function exportDeck(){
    const doc=new Document(),buffer=doc.createBuffer();
    async function layer(data,name){
        const image=await sharp(data,{raw:{width:n,height:n,channels:3}}).png().toBuffer();
        return doc.createTexture(name).setMimeType('image/png').setImage(image);
    }
    const channels=await layer(orm,'Deck ORM');
    const mat=doc.createMaterial(id).setBaseColorTexture(await layer(base,'Deck satin'))
        .setNormalTexture(await layer(normal,'Deck grip')).setMetallicRoughnessTexture(channels).setOcclusionTexture(channels);
    const attr=(type,values)=>doc.createAccessor().setType(type).setArray(new Float32Array(values)).setBuffer(buffer);
    const tile=doc.createPrimitive().setMaterial(mat)
        .setAttribute('POSITION',attr('VEC3',[0,0,0,0,0,1,1,0,1,1,0,0]))
        .setAttribute('NORMAL',attr('VEC3',[0,1,0,0,1,0,0,1,0,0,1,0]))
        .setAttribute('TEXCOORD_0',attr('VEC2',[0,1,0,0,1,0,1,1]))
        .setIndices(doc.createAccessor().setType('SCALAR').setArray(new Uint16Array([0,1,2,0,2,3])).setBuffer(buffer));
    doc.createScene().addChild(doc.createNode(id).setMesh(doc.createMesh().addPrimitive(tile)));
    await new NodeIO().write(path.join(__dirname,id+'.glb'),doc);
    fs.writeFileSync(path.join(__dirname,id+'.json'),JSON.stringify({id,source:id+'.glb',pitchMetres:1,finish:'satin enamel, brushed aluminium, recessed grip',maps:['baseColor','normal','occlusionRoughnessMetallic']},null,2)+'\n');
}
exportDeck().catch(e=>{console.error(e);process.exitCode=1;});
