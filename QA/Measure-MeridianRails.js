// Offline only. Estimate the marginal use of the existing rail reducer near Halden.
"use strict";
const fs = require("node:fs"), path = require("node:path"), assert = require("node:assert/strict");
const dir = path.join(__dirname, "../Unity/Assets/Art/LevelDesign/FlightDeck");
const trace = process.argv[2] || path.join(__dirname, "Meridian-Solo.txt");
const snapshot = fs.readFileSync(trace, "utf8").split(/\r?\n/).find(line=>line.includes("budget room=Halden "));
assert(snapshot && snapshot.includes("distant sections=4 saved tris~23872"), "Expected nominal Halden approach");
console.log(snapshot);
const eye = [0,1.15,11.85]; // same centreline hypothesis as Test-MeridianHalden.js
const group = new Map();
for(const name of fs.readdirSync(dir).sort()){
    if (!/^SM_(Catwalks_Docking_|Props_Static_|Env_Structure_(Intake|Hull[2-5]_)).*\.asset$/.test(name))continue;
    // Exclude Floor*, moving props and distant Hull0/1, which already have their rails reduced.
    const s = fs.readFileSync(path.join(dir,name),"utf8");
    const bytes = Buffer.from(s.match(/_typelessdata: (\w+)/)[1],"hex");
    const indices = Buffer.from(s.match(/m_IndexBuffer: (\w+)/)[1],"hex");
    const count = +s.match(/m_VertexCount: (\d+)/)[1];
    assert.equal(count*48,bytes.length);
    const p = Array.from({length:count},(_,i)=>[0,4,8].map(d=>bytes.readFloatLE(48*i+d)));
    const same = (a,b)=>p[a].every((n,j)=>n===p[b][j]);
    // Mirror the export signature accepted by MeridianBudgetDeck.SimplifyRails.
    const rails = [];
    const nearBox = verts=>Math.hypot(...eye.map((v,d)=>{
        let lo=Infinity,hi=-Infinity;
        for(const p of verts){lo=Math.min(lo,p[d]);hi=Math.max(hi,p[d]);}
        return Math.max(0,lo-v,v-hi);
    }))-.15;
    const sourceDistance = nearBox(p);
    const owner = new Int32Array(count).fill(-1);
    const map = p.map((_,i)=>i);
    for(let j=0;j+96<=count;j++){
        let fits=true;
        for(let k=0;k<16;k++){
            const a=j+4*k,b=j+4*((k+1)%16);
            if(!same(a+1,b)||!same(a+2,b+3)||!same(a,j+64+(17-k)%16)||!same(a+3,j+80+k)){
                fits=false; break;
            }
        }
        if(!fits)continue;
        for(let k=0;k<16;k+=2){
            const a=j+4*k;
            map[a+1]=map[a+4]=a;
            map[a+2]=map[a+7]=a+3;
            map[j+64+(16-k)%16]=j+64+(17-k)%16;
            map[j+81+k]=j+80+k;
        }
        // Max distance of each omitted sample to the midpoint of the replacement chord.
        let error=0;
        for(let k=0;k<16;k+=2)for(const side of [0,3]){
            const a=p[j+4*k+side],b=p[j+4*(k+1)+side],c=p[j+4*((k+2)%16)+side];
            error=Math.max(error, Math.hypot(...b.map((n,d)=>n-(a[d]+c[d])/2)));
        }
        // Use the closest point of the rail box and a 15 cm stereo/tracking reserve.
        const vertices=p.slice(j,j+96);
        const distance=nearBox(vertices);
        owner.fill(rails.length,j,j+96);
        rails.push({distance,sourceDistance,error,removed:0});
        j+=95;
    }
    for(let i=0;i<indices.length;i+=6){
        const [a,b,c]=[0,2,4].map(n=>indices.readUInt16LE(i+n));
        if(owner[a]<0)continue;
        assert(owner[a]===owner[b] && owner[a]===owner[c]);
        if(map[a]===map[b] || map[a]===map[c] || map[b]===map[c])rails[owner[a]].removed++;
    }
    const family=name.includes("_Hull")?"Hull2–5":name.includes("_Docking")?"Catwalks":name.includes("_Grow")?"Grow":name.includes("_Living")?"Living":"Other static";
    if(!group.has(family))group.set(family,[]);
    group.get(family).push(...rails);
}
group.set("Total",[...group.values()].flat());
const results=[];
for(const [family,rails] of group){
    const cut=tolerance=>rails.reduce((n,r)=>n+(r.distance>=3.8 && r.error<=r.distance*tolerance?r.removed:0),0);
    const fixed=rails.reduce((n,r)=>n+(r.sourceDistance>=4 && r.error<=.004?r.removed:0),0);
    results.push({family,rails:rails.length,all:rails.reduce((n,r)=>n+r.removed,0),over3_8m:cut(Infinity),at1mrad:cut(.001),at0_5mrad:cut(.0005),fixed});
}
console.table(results);
console.log("Fixed uses a 4 mm error limit and the 4 m source mesh distance. Others use per-rail distance. All are upper bounds before visibility and batching.");
