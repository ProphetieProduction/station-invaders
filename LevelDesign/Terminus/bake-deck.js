// Rebuild the tiling deck laminate with node LevelDesign/Terminus/bake-deck.js.
// The 384 mm plate repeats. RGB carries diffused light through the brushed topcoat.
const fs = require("node:fs"), path = require("node:path"), zlib = require("node:zlib");
const n = 1024, out = Buffer.alloc((3*n+1)*n);
const {abs, sqrt, min, max, floor, sin, cos, hypot, PI} = Math;
let seed=4077;
function noise() {seed=(Math.imul(1664525,seed)+1013904223)>>>0;return seed/4294967296;}
const grooves = new Float32Array(n*n);
for (let j=0;j<110;j++) {
    let x=noise()*n,y=noise()*n,dir=noise()*PI, dx=cos(dir),dy=sin(dir);
    const t=18+noise()*250,w=(noise()-.45)*74;
    for(let k=0;k<t;k++){
        const idx=(floor(y)&1023)*n+(floor(x)&1023);
        grooves[idx]+=w*sin(k*PI/t);x+=dx;y+=dy;dx+=.0014*dy;
    }
}
const striation = Array.from({length:n},()=>noise()-.5);
for(let y=0;y<n;y++)for(let x=0;x<n;x++){
    const px=x+.5, py=y+.5;
    const u=min(px,n-px),v=min(py,n-py);
    const edge=min(u,v,(u+v-42)*.707);
    const t=(x/1024)*PI*2,s=(y/1024)*PI*2;
    const brush=striation[y]*5+(noise()-.5)*14+grooves[y*n+x]+2*sin(t*17+s*2);
    const traffic=sin(t*3+s*2+sin(t*9-s*3)*.34);
    const polish=sin(t*2-s)+.55*sin(t*3+s*8)+.28*sin(s*13+cos(t*11));
    let shade=176+polish*6+traffic*6+3*sin(s*4);
    let copper=0;
    if(edge>33){
        // Rounded opposing grips. A shallow contact strip and a warm lip
        // paint the light and shade of the relief directly into its mip chain.
        const band=floor(px/64);
        let a=px%64-32, b=py%32-16;
        if(band%2===0)a=-a;
        const dx=.966*a+.259*b,dy=.966*b-.259*a;
        const radius=hypot(max(0,abs(dx)-18),dy);
        const worn=.9+.22*traffic;
        if(radius<11)shade-=worn*(11-radius)*5;
        if(radius<7.6)shade-=worn*27;
        if(radius<6.3)shade+=worn*(59+dy*6.8);
        if(radius<4)shade+=worn*9;
        if(radius<5.6&&radius>4.3&&dy>0)shade+=worn*26;
        if(radius<4.1)shade+=noise()*9;
        // A wheel that turned under load.
        const scuff=hypot(px-305,py-792);
        if(scuff>237&&scuff<258&&px>338&&py<777)shade-=noise()*20*(1+cos(scuff*2));
    }else{
        if(edge<1.8)shade=36;
        else if(edge<4.1)shade=71;
        else if(edge<6.2)shade=(x>y?212:149);
        else if(edge<11)shade=123;
        else if(edge<13)shade=215;
        else if(edge<18)shade=157;
        else if(edge<25)shade=137;
        else if(edge<28)shade=195;
        else shade=153;
        if(edge>13&&edge<25&&v>108&&u<30&&py%48<5){shade=199;copper=.93;}
    }
    if(u<102&&v<102){
        const a=u-55,b=v-55,d=hypot(a,b);
        if(d<39)shade=131;
        if(d<34)shade=67;
        if(d<30){shade=155+1.4*b;copper=.85;}
        if(d<26){shade=75;copper=0;}
        if(d<22)shade=175+33*cos(Math.atan2(a,b)*3);
        if(d<14&&abs(a*.81+b*.58)<2.8)shade=58;
    }
    const i=y*(3*n+1)+x*3+1;
    const byte=f=>max(0,min(255,Math.round(f+brush)));
    out[i]=byte(shade+46*copper);
    out[i+1]=byte(shade-16*copper);
    out[i+2]=byte(shade-83*copper);
}
function int(x){const b=Buffer.alloc(4);b.writeUInt32BE(x>>>0);return b;}
function chunk(name,payload){
    const bytes=Buffer.concat([Buffer.from(name),payload]);
    let crc=-1;
    for(const b of bytes){crc^=b;for(let i=0;i<8;i++)crc=(crc>>>1)^((crc&1)*0xedb88320);}
    return Buffer.concat([int(payload.length),bytes,int(~crc)]);
}
const png=Buffer.concat([Buffer.from("89504e470d0a1a0a","hex"),
    chunk("IHDR",Buffer.concat([int(n),int(n),Buffer.from([8,2,0,0,0])])),
    chunk("IDAT",zlib.deflateSync(out)),chunk("IEND",Buffer.alloc(0))]);
fs.writeFileSync(path.join(__dirname,"../../Unity/Assets/Resources/Meridian/Tread.png"),png);
