// Offline geometry checks on the two baked rigs. No Unity player or pose blending.
// Add --jersey to measure shirt distortion on selected frames. Pass an optional
// directory after --jersey to compare a staged pair of F.bytes and M.bytes.
const fs = require('node:fs')
const path = require('node:path')
const assert = require('node:assert/strict')
const read = file => fs.readFileSync(path.join(__dirname, '../Unity/Assets', file))
const source = name => read('Scripts/GlueLab/' + name + '.cs').toString()
const crew = source('DeckCrew'), garden = source('MeridianCrew'), lab = source('TerminusWitness')
const floats = text => [...text.matchAll(/-?(?:\d*\.)?\d+f/g)].map(m => parseFloat(m[0]))
const line = (text, key) => text.split('\n').find(s => s.includes(key))
const add = (a,b) => a.map((v,i) => v+b[i])
const sub = (a,b) => a.map((v,i) => v-b[i])
const scale = (a,k) => a.map(v => v*k)
const dot = (a,b) => a.reduce((s,v,i) => s+v*b[i],0)
const length = a => Math.hypot(...a)
const unit = a => scale(a,1/length(a))
const cross = ([a,b,c],[x,y,z]) => [b*z-c*y,c*x-a*z,a*y-b*x]
const jersey = process.argv.indexOf('--jersey')

// Check the actual M rig surface against the tilted card in hand space.
// A vertex test cannot exclude clipping between samples or triangle edges.
function checkCard(b,offset,nv,names,rest) {
  const [fx,fy,fz,ux,uy,uz]=floats(crew.split('cardInHand=Quaternion.LookRotation(')[1].split(';')[0])
  const forward=unit([fx,fy,fz]), right=unit(cross([ux,uy,uz],forward))
  const axes=[right,cross(forward,right),forward]
  const grip=scale(add(rest.thumb_03_l,rest.index_02_l),.5)
  const gap={thumb:Infinity,index:Infinity}
  for(let j=0;j<nv;j++,offset+=52){
    const bone=names[b.readUInt8(offset+32)]
    if(!/^(thumb|index|middle|ring|pinky|hand).*_l$/.test(bone))continue
    const v=sub([0,4,8].map(d=>b.readFloatLE(offset+d)),grip)
    const p=sub(axes.map(axis=>dot(axis,v)),[cardX,cardY,cardZ])
    const d=length(p.map((x,k)=>Math.max(0,Math.abs(x)-[.057,.0035,.0385][k])))
    assert(d>0,'Finger vertex intersects the card at '+bone)
    const key=bone.split('_')[0]
    if(key in gap)gap[key]=Math.min(gap[key],d)
  }
  assert(gap.thumb<.001 && gap.index<.001,'Both pads must touch within one millimetre')
}

// DeckCrew.Flight stores each joint in the same metre-space frame.
function samples(rig, clips, inspect) {
  const folder=jersey>0 && process.argv[jersey+1]
  const b = folder ? fs.readFileSync(path.join(folder,rig+'.bytes')) : read('Art/TerminusCrew/' + rig + '.bytes')
  let offset = 0, count = 0
  let cloth
  function int() { offset += 4; return b.readInt32LE(offset-4) }
  function word() {
    const size = int()
    offset += size
    return b.toString('utf8',offset-size,offset)
  }
  const rest={}
  const names = Array.from({length:int()}, () => {
    const key = word()
    rest[key]=[0,4,8].map(d=>b.readFloatLE(offset+d))
    offset += 12
    return key
  })
  for (let i=0;i<3;i++) {
    const vertices = int(), indices = int()
    if(rig==='M' && i===0)checkCard(b,offset,vertices,names,rest)
    if(jersey>0 && i===1)cloth=shirt(b,offset,vertices,indices,names,rest,rig)
    offset += vertices*52 + indices*4
  }
  for (let k=int(); k>0; k--) {
    const clip = word(), frames = int()
    offset += 4 // fps
    const pelvis = offset+28*names.indexOf('pelvis')
    const root = frame => [0,4,8].map(d => b.readFloatLE(pelvis+frame*names.length*28+d))
    const start = root(0), end = root(frames-1)
    for (let frame=0;frame<frames;frame++,offset+=28*names.length) {
      if (!clips.includes(clip)) continue
      const joint = key => {
        const index = names.indexOf(key)
        assert(index>=0,key)
        return [0,4,8].map(d => b.readFloatLE(offset+index*28+d))
      }
      const lift = .11-Math.min(joint('foot_l')[1],joint('foot_r')[1])
      const travel = add(start,scale(sub(end,start),frame/(frames-1)))
      const at=key => add(joint(key),[-travel[0],lift,-travel[2]])
      inspect(at,clip)
      if(cloth && (frame%24===0 || frame===frames-1))cloth.pose(at,clip,frame,offset)
      count++
    }
  }
  assert.equal(offset,b.length)
  assert(count>0)
  if(cloth)cloth.report()
  return count
}

// Reconstruct the two-link reach, then rotate the sampled fingers with the forearm.
function reach(joint, side, target) {
  const [a,b,c] = ['upperarm','lowerarm','hand'].map(k=>joint(k+'_'+side))
  const upper=length(sub(b,a)), lower=length(sub(c,b)), aim=sub(target,a)
  const d=Math.min(length(aim),upper+lower-.006), axis=unit(aim)
  const bend=[side==='r'?.53:-.53,-1,-.54]
  const pole=unit(sub(bend,scale(axis,dot(bend,axis))))
  const advance=(upper*upper+d*d-lower*lower)/(2*d)
  const elbow=add(add(a,scale(axis,advance)),scale(pole,Math.sqrt(upper*upper-advance*advance)))
  const wrist=add(a,scale(axis,d))
  assert(Math.abs(length(sub(wrist,elbow))-lower)<1e-5)
  const before=unit(sub(c,b)), after=unit(sub(wrist,elbow)), rotation=cross(before,after)
  const rotate=(delta,r,cosine)=>{
    const twist=cross(r,delta)
    return add(add(delta,twist),scale(cross(r,twist),1/(1+cosine)))
  }
  const u=unit(sub(b,a)), v=unit(sub(elbow,a))
  const forearm=p=>add(wrist,rotate(sub(p,c),rotation,dot(before,after)))
  const fingerPoint=finger=>forearm(joint(finger+'_'+side))
  fingerPoint.upper=p=>add(a,rotate(sub(p,a),cross(u,v),dot(u,v)))
  fingerPoint.lower=forearm
  return fingerPoint
}

// Apply translation-only bind poses and the two reach rotations to each
// contribution before blending it, like DeckCrew. Measure real triangle
// edges, never distances across overlapping seams or disconnected pieces.
function shirt(b,offset,nv,ni,names,rest,rig) {
  const points=Array.from({length:nv},(_,id)=>{
    const pos=offset+52*id
    const p=[0,4,8].map(d=>b.readFloatLE(pos+d))
    const groups=[]
    for(let k=0;k<4;k++){
      const bone=b[pos+32+k], w=b.readFloatLE(pos+36+4*k)
      if(w>0)groups.push({bone,w,delta:sub(p,rest[names[bone]])})
    }
    assert(Math.abs(groups.reduce((sum,g)=>sum+g.w,0)-1)<1e-5)
    return {p,groups}
  })
  const edges=new Map()
  for(let i=0;i<ni;i+=3) {
    const ids=[0,1,2].map(j=>b.readInt32LE(offset+nv*52+4*(i+j)))
    ids.forEach((a,k)=>{
      const c=ids[(k+1)%3], key=Math.min(a,c)*nv+Math.max(a,c)
      if(edges.has(key))return
      const initial=length(sub(points[a].p,points[c].p))
      edges.set(key,{a,c,initial,gain:0})
    })
  }
  let samples=0
  function pose(at,clip,frame,base) {
    const left=rig==='F'?reach(at,'l',[bx+cx,by+cy,bz+cz]):reach(at,'l',[-.13,1.27,.24])
    const right=rig==='F'?reach(at,'r',[x+dx,y+dy,z+dz]):null
    const transforms=names.map((name,i)=>{
      const anchor=at(name), start=base+i*28+12
      const [a,c,d,w]=[0,4,8,12].map(n=>b.readFloatLE(start+n))
      const q=[a,c,d], turn=name.endsWith('_l')?left:right
      return delta=>{
        const t=scale(cross(q,delta),2)
        const p=add(anchor,add(delta,add(scale(t,w),cross(q,t))))
        if(!turn)return p
        if(name.startsWith('upperarm'))return turn.upper(p)
        return /^(lowerarm|hand|thumb|index|pinky|middle|ring)/.test(name)?turn.lower(p):p
      }
    })
    const moved=points.map(v=>v.groups.reduce((p,g)=>add(p,scale(transforms[g.bone](g.delta),g.w)),[0,0,0]))
    for(const e of edges.values()){
      const gain=length(sub(moved[e.a],moved[e.c]))-e.initial
      assert(Number.isFinite(gain))
      if(gain>e.gain)Object.assign(e,{gain,clip,frame})
    }
    samples++
  }
  function report() {
    const ranked=Array.from(edges.values()).sort((a,c)=>c.gain-a.gain)
    const worst=ranked[0], mm=x=>(x*1000).toFixed(1)
    console.log(rig,samples,'reach poses.',ranked.filter(e=>e.gain>.05).length,'of',ranked.length,
      'edges lengthen over 50 mm. Worst',worst.a,worst.c,mm(worst.initial),'to',mm(worst.initial+worst.gain),
      'mm in',worst.clip,worst.frame)
    for(const index of [worst.a,worst.c]){
      const v=points[index]
      console.log(index,v.p.map(mm).join(','),'mm',v.groups.map(g=>names[g.bone]+' '+g.w.toFixed(2)).join(' '))
    }
  }
  return {pose,report}
}

assert.match(crew,/PotContact.*middle_01_r.*thumb_03_r/)
assert.match(crew,/CardContact.*thumb_03_l.*index_02_l/)
assert.match(garden,/SupportPot\(gardener.TransformPoint\(hold\)\)/)
const [x,dx,y,dy,z,dz]=floats(line(garden,'var hold='))
const [extension]=floats(line(garden,'hold+=X*(peek'))
const [bx,cx,by,cy,bz,cz]=floats(line(garden,'var beckon='))
const [turn,lean]=floats(line(garden,'if(invite)facing=')).filter(n=>n!==.01)
const [mix]=floats(line(crew,'public Vector3 PotContact'))
assert(turn*177>180 && 2.4-turn>1,'Leave time for both the invitation and a full reversal')
const noor=samples('F',['standing_relax','idle','walk'],(joint,clip)=>{
  for(const offer of [0,1]) {
    let last
    for(const peek of [0,.5,1]){
      const hand=reach(joint,'r',[x+offer*dx+extension*peek,y+offer*dy,z+offer*dz])
      const contact=add(scale(hand('middle_01'),1-mix),scale(hand('thumb_03'),mix))
      assert(contact[2]>.21 && contact[0]>.14,'Pot needs room in front of the torso')
      if(last)assert(contact[0]>last,'The rim must clear the right hip as the passenger peeks out')
      last=contact[0]
    }
    if(clip!=='standing_relax')continue
    const wrist=reach(joint,'l',[bx+cx*offer,by+cy*offer,bz+cz*offer])('hand')
    const clearance=-wrist[0]*Math.sqrt(1-lean*lean)-Math.abs(wrist[2])*lean
    assert(clearance>.29,'Beckoning wrist hidden behind body')
  }
})
const gripOffset=line(lab,'var hand=poses[Idris].CardContact').split('new Vector3(')[1]
const [cardX,cardY,cardZ]=gripOffset.split(',').map(parseFloat)
assert(Math.abs(cardX)<.114/2 && Math.abs(cardZ)<.077/2,'Anchor outside the card')
assert(Math.abs(cardY)<.012,'Grip farther than a finger pad from card surface')
const idris=samples('M',['idle','walk'],joint=>{
  const hand=reach(joint,'l',[-.13,1.27,.24])
  const grip=scale(add(hand('thumb_03'),hand('index_02')),.5)
  const separation=length(sub(grip,hand('hand')))
  assert(separation>.08 && separation<.18,'Card grip should be ahead of the wrist')
})
console.log('Checked '+noor+' Noor and '+idris+' Idris pose samples. Inspect cloth, finger closure and occlusion in the game.')
