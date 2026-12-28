// Offline inventory and what-if counts. No mesh, scene or replay is written.
// node QA/Test-MeridianHalden.js [path/to/Run.log]
"use strict";
const fs = require("node:fs");
const path = require("node:path");
const assert = require("node:assert/strict");
const art = path.resolve(__dirname, "../Unity/Assets/Art");
const deck = path.join(art, "LevelDesign/FlightDeck");
const trace = process.argv[2] || path.join(__dirname, "Meridian-Solo.txt");
const row = fs.readFileSync(trace, "utf8").split(/\r?\n/).find(l => l.includes("budget room=Halden "));
assert(row, "Expected a Halden entry snapshot");
const metric = key => {
    const n = row.match(new RegExp(key + "(\\d+)"));
    assert(n, "Missing " + key);
    return Number(n[1]);
};
const estimate = metric("tris~"), distant = metric("distant sections="), saved = metric("saved tris~");
const removed = row.includes("saved floor tris~") ? metric("saved floor tris~") : 0;
const baseline = estimate + removed;
console.log(row);
assert.equal(metric("lock excluded tris~"), 0, "Scenario assumes the camera has crossed the lock");

// Read positions and normals from the actual interleaved float32 buffers.
// Material slots are counted before the runtime sector merge.
function inspect(name) {
    const data = fs.readFileSync(path.join(deck, name), "utf8");
    const vertices = Buffer.from(data.match(/_typelessdata: (\w+)/)[1], "hex");
    const indices = Buffer.from(data.match(/m_IndexBuffer: (\w+)/)[1], "hex");
    const slots = [...data.matchAll(/indexCount: (\d+)/g)].map(m => +m[1]);
    const count = +data.match(/m_VertexCount: (\d+)/)[1];
    assert.equal(count * 48, vertices.length, name + " vertex layout");
    assert.equal(slots.reduce((a,b) => a+b, 0) * 2, indices.length, name + " index layout");
    assert(!/topology: [^0]/.test(data), "Expected triangles");
    const v = (i,c) => vertices.readFloatLE(i*48 + 4*c);
    const at = i => indices.readUInt16LE(i*2);
    const equal = (a,b) => v(a,0)===v(b,0) && v(a,1)===v(b,1) && v(a,2)===v(b,2);
    const length2 = (a,b) => (v(a,0)-v(b,0))**2 + (v(a,1)-v(b,1))**2 + (v(a,2)-v(b,2))**2;
    const floor = name.includes("_Floor"), hull = name.includes("_Hull");
    const remap = Array.from({length:count}, (_,i) => i);
    // Same 16-sided, two-cap rail signature as MeridianBudgetDeck.SimplifyRails.
    if (!floor) for (let j=0; j+96<=count; j++) {
        let match=true;
        for (let k=0; k<16; k++) {
            const a=j+k*4, b=j+((k+1)%16)*4;
            if (!equal(a+1,b) || !equal(a+2,b+3) || !equal(a,j+64+(17-k)%16) || !equal(a+3,j+80+k)) {
                match=false;
                break;
            }
        }
        if (!match) continue;
        for (let k=0; k<16; k+=2) {
            const a=j+k*4;
            remap[a+1]=remap[a+4]=a;
            remap[a+2]=remap[a+7]=a+3;
            remap[j+64+(16-k)%16]=j+64+(17-k)%16;
            remap[j+81+k]=j+80+k;
        }
        j+=95;
    }
    let reduced=0, middle=0, protectedEdges=0;
    const used = new Set();
    let zMax=-Infinity,yMax=-Infinity;
    for (let k=0; k<count; k++) {
        zMax=Math.max(zMax,v(k,2));
        yMax=Math.max(yMax,v(k,1));
    }
    for (let i=0; i<indices.length/2; i+=3) {
        const a=remap[at(i)],b=remap[at(i+1)],c=remap[at(i+2)];
        if (!floor) {
            if (a!==b && b!==c && a!==c) reduced++;
            continue;
        }
        const backing = Math.min(v(a,1),v(b,1),v(c,1)) < -.04;
        const lo = Math.min(v(a,4),v(b,4),v(c,4));
        const hi = Math.max(v(a,4),v(b,4),v(c,4));
        // Current far mesh, including the top of the recessed backing.
        const wide=Math.max(length2(a,b),length2(b,c),length2(c,a))>.0016;
        if (backing || (lo>=.99 && wide)) reduced++;
        // Experiment only. Restore all upward bevels and fastener caps.
        if (backing || hi>0) middle++;
        // Android intermediate detail also keeps vertical panel edges wider than 40 mm.
        if (backing || hi>0 || (lo>=0 && wide)) {
            protectedEdges++;
            used.add(a);used.add(b);used.add(c);
        }
    }
    const bytes=used.size*48+protectedEdges*6;
    const tris=indices.length/6;
    assert(tris>0 && reduced<=tris);
    if (floor) assert(reduced<middle && middle<protectedEdges && protectedEdges<tris);
    return {name,tris,slots:slots.length,cut:tris-reduced,middle,protectedEdges,bytes,zMax,yMax,floor,hull};
}
const families = new Map(), sections=[];
for (const name of fs.readdirSync(deck).sort()) {
    if (!/^SM_.*\.asset$/.test(name)) continue;
    // Meridian() disables the inherited end caps and exterior tender.
    if (/Hull_Caps|CapLiner|Caps_Service|EVA_Ports|Port_Trunk|Dock_Tender/.test(name)) continue;
    const m=inspect(name);
    const kind = m.floor ? "Floor" : m.hull ? "Hull" : /Docking/.test(name) ? "Catwalks" :
        /Grow/.test(name) ? "Grow" : /Living/.test(name) ? "Living" :
        /Pulse|Sterile|Halden|Gas/.test(name) ? "Moving props" : "Other fittings";
    const group=families.get(kind) || {Family:kind,Meshes:0,Tris:0,Slots:0,PotentialFarCut:0};
    group.Meshes++;group.Tris+=m.tris;group.Slots+=m.slots;group.PotentialFarCut+=m.cut;
    families.set(kind,group);
    if (m.floor || m.hull) sections.push(m);
}
assert.equal(sections.length,12);
console.table([...families.values()]);
const all=[...families.values()].reduce((s,f)=>s+f.Tris,0);

// The player reports only a sum. Enumerate which combinations can explain it.
const signatures=new Set();
for (let bits=0;bits<(1<<sections.length);bits++) {
    const chosen=sections.filter((_,i)=>bits&(1<<i));
    if (chosen.length!==distant || chosen.reduce((s,m)=>s+m.cut,0)!==saved) continue;
    signatures.add(chosen.map(m=>m.floor?"floor":m.name.match(/Hull\d/)[0]).sort().join(" "));
}
assert(signatures.size, "No compatible distant sections. Recheck the trace and mesh versions.");
console.log("Compatible cuts, floor identities indistinguishable:",[...signatures]);

// Nominal crossing from the local trial. An AABB distance scenario does not
// establish that a mesh actually appeared in either eye.
const eye={y:1.15,z:11.85};
let active=0, currentCut=0, proposed=0, upper=0, bytes=0, minimal=0;
const model=sections.map(m=>{
    const dz=Math.max(0,eye.z-m.zMax);
    const metres=Math.hypot(dz,Math.max(0,eye.y-m.yMax));
    const far=metres>13; // inbound, reverting from the distant mesh
    const tris=m.tris-(far?m.cut:0);
    const test=m.floor && !far && metres>3.35; // 3.2 m protected plus 15 cm tracking reserve
    const candidate=test?m.protectedEdges:tris;
    if (test) minimal+=tris-m.middle;
    if (far) active++;
    if (test) bytes+=m.bytes;
    currentCut+=m.tris-tris;
    proposed+=tris-candidate;
    upper+=tris;
    return {Section:m.name.match(/(?:Hull|Floor)\d/)[0],Metres:+metres.toFixed(2),Tris:tris,Min:test?m.middle:tris,Edges:candidate,Cut:tris-candidate};
});
console.table(model);
assert(active===distant && currentCut===saved, "Nominal view does not explain the active detail state");
console.log("If all sections appear:",upper-removed,"of",estimate,"tracked triangles.");
console.log("FlightDeck inventory less logged distance reductions:",all-saved-removed);
console.log("Intermediate floor with edges:",proposed,"modelled savings,",baseline-proposed,"remaining,",bytes,"bytes for affected meshes.");
console.log("Without vertical edges:",minimal,"saved,",baseline-minimal,"remaining.");

// DeckCrew.Flight records bone names, bind positions and three skinned meshes.
// Each vertex is 52 bytes. Index counts are integers, not triangle counts.
function readSuit(letter) {
    const b=fs.readFileSync(path.join(art,"TerminusCrew",letter+".bytes"));
    let at=0;
    const int=()=>{const n=b.readInt32LE(at);at+=4;return n;};
    const bones=int();
    for (let i=0; i<bones;i++) { const chars=int();at+=chars+12; }
    const tris=[];
    for(let i=0;i<3;i++){
        const vertices=int(),indices=int();
        assert(vertices>0 && indices>0 && indices%3===0);
        at+=vertices*52;
        for(let k=0;k<indices;k++){const index=int();assert(index>=0 && index<vertices);}
        tris.push(indices/3);
    }
    return tris;
}
const F=readSuit("F"), M=readSuit("M");
const crew=F.map((n,i)=>2*n+M[i]);
console.log("Body, jersey and cargo triangles. F",F,"M",M,"three Halden crew",crew);
console.log("All three skins, excluding rigid trim:",crew.reduce((a,b)=>a+b,0));
