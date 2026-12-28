#requires -Version 7
# Check real procedural geometry in memory. By default the reference merges
# both sides of the nursery seal. -ReferenceSource can supply a prior Meridian.cs.
param([string]$ReferenceSource)
$ErrorActionPreference='Stop'
$src=Join-Path $PSScriptRoot '../Unity/Assets/Scripts/GlueLab'
$level=Get-Content "$src/Meridian.cs" -Raw
$mesh=Get-Content "$src/MeridianMesh.cs" -Raw
function Get-BatchSourceRange([string]$Text,[string]$First,[string]$Last) {
    $a=$Text.IndexOf($First,[StringComparison]::Ordinal)
    if ($a -lt 0) { throw "Cannot locate $First" }
    $b=$Text.IndexOf($Last,$a,[StringComparison]::Ordinal)
    if ($b -lt $a) { throw "Cannot locate $Last after $First" }
    return $Text.Substring($a,$b-$a)
}
function Get-MeridianGenerator([string]$Text,[string]$Name) {
    $parts=(Get-BatchSourceRange $Text 'void Passage()' '// Axial sail trusses') + " } " +
        (Get-BatchSourceRange $Text 'int botany;' 'void Medallion(')
    'sealed class '+$Name+' : Fixture { public override void Generate(){Passage();Wheel();Orchard();} '+$parts+' }'
}
$geometry=Get-BatchSourceRange $mesh 'static readonly Vector3 X=' 'public Mesh Build('
$handlers=Get-MeridianGenerator $level 'Current'
$arrival=Get-Content "$src/MeridianArrival.cs" -Raw
$handlers+='sealed class Wall : Fixture { public override void Generate(){Atrium();Orchard();Instruments();} ' +
    (Get-BatchSourceRange $arrival 'static readonly Vector3 Berth=' 'bool arriving') +
    (Get-BatchSourceRange $level 'void Atrium()' '// The rose window') + ' } ' +
    (Get-BatchSourceRange $level 'int botany;' '// Quarantine bulkhead') + ' } }'
if ($ReferenceSource) { $handlers+=Get-MeridianGenerator $ReferenceSource 'Reference' }
$head=@'
#define UNITY_ANDROID
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Model;
static class Model {
    public const float PI=MathF.PI,Deg2Rad=PI/180;
    public static float Sin(float x)=>MathF.Sin(x);
    public static float Cos(float x)=>MathF.Cos(x);
    public static float Abs(float x)=>MathF.Abs(x);
    public static float Lerp(float x,float y,float t)=>x+(y-x)*t;
    public static float Max(float x,float y)=>MathF.Max(x,y);
    public static int Max(int x,int y)=>Math.Max(x,y);
    public static int Min(int x,int y)=>Math.Min(x,y);
    public static Vector3 Normal(this Vector3 v)=>v.Length()>1e-5f?Vector3.Normalize(v):Vector3.Zero;
}
struct Rotation {
    Quaternion q;
    public static Rotation identity=>new Rotation{q=Quaternion.Identity};
    public static Rotation AngleAxis(float degrees,Vector3 axis)=>new Rotation{q=Quaternion.CreateFromAxisAngle(axis,degrees*Deg2Rad)};
    public static Vector3 operator *(Rotation r,Vector3 v)=>Vector3.Transform(v,r.q);
    public static Rotation LookRotation(Vector3 a,Vector3 b){
        var z=a.Normal();var x=Vector3.Cross(b,z).Normal();var y=Vector3.Cross(z,x);
        return new Rotation{q=Quaternion.CreateFromRotationMatrix(new Matrix4x4(
            x.X,x.Y,x.Z,0,y.X,y.Y,y.Z,0,z.X,z.Y,z.Z,0,0,0,0,1))};
    }
}
static class Application { public static bool isMobilePlatform=>true; }
class Transform { public Vector3 localPosition; }
record struct Corner(Vector3 P,Vector3 N,Vector2 UV);
record struct FaceKey(string Finish,Corner A,Corner B,Corner C);
class Batch {
    public HashSet<FaceKey> seen=new();
    public int triangles,vertices;
    public Vector3 lo=new(float.PositiveInfinity),hi=new(float.NegativeInfinity);
    public void Add(FaceKey key) {
        triangles++;
        // Cyclic permutations have the same winding. A reversed face is distinct.
        if(seen.Contains(new FaceKey(key.Finish,key.B,key.C,key.A)) ||
           seen.Contains(new FaceKey(key.Finish,key.C,key.A,key.B)))return;
        seen.Add(key);
    }
}
class Surface {
    List<Vector3> vertices=new(), normals=new();
    List<Vector2> coords=new();
    List<int> indices=new();
    public void Append(Surface part){
        int offset=vertices.Count;
        vertices.AddRange(part.vertices);
        foreach(int i in part.indices)indices.Add(offset+i);
    }
    public int CheckWall(string label){
        var source=indices.ToArray();
        int visible=PartitionWall();
        if(visible%3!=0 || source.Length!=indices.Count)throw new Exception("Invalid index range");
        int front=0,back=visible;
        for(int i=0;i<source.Length;i+=3){
            bool Match(int j)=>j<indices.Count && source[i]==indices[j] && source[i+1]==indices[j+1] && source[i+2]==indices[j+2];
            if(front<visible && Match(front)){front+=3;continue;}
            if(!Match(back))throw new Exception("Changed triangle or winding in "+label);
            back+=3;
            // Independently intersect rays from the eight extremes of the
            // tracked eye box with the actual plane of the pressure wall.
            for(int corner=0;corner<8;corner++){
                double ex=(corner&1)==0?-7.4:7.4,ey=(corner&2)==0?3.4:13.65,ez=(corner&4)==0?-13.15:-4.85;
                bool left=true,right=true,above=true;
                for(int j=0;j<3;j++){
                    var p=vertices[source[i+j]];
                    double t=(12-ez)/(p.Z-ez),x=ex+t*(p.X-ex),y=ey+t*(p.Y-ey);
                    if(!(t>0 && t<1 && Math.Abs(x)<15.98 && y>0 && y<20))throw new Exception("Past wall edge in "+label);
                    left &= x < -2.5;right &= x > 2.5;above &= y>3.2;
                }
                if(!(left || right || above))throw new Exception("Doorway clipped in "+label);
            }
        }
        if(front!=visible || back!=indices.Count)throw new Exception("Lost indices");
        Console.WriteLine($"{label}: {visible/3} of {indices.Count/3} triangles retained in upper Halden");
        return (indices.Count-visible)/3;
    }
    public static void CheckFans() {
        // Weld only the longitudinal texture seam for the topology check.
        void Check(Surface mesh,int triangles,int boundary) {
            var edges=new HashSet<(int,int)>();
            var unique=new List<Vector3>();
            int Weld(Vector3 p) {
                int index=unique.FindIndex(v=>Vector3.DistanceSquared(p,v)<1e-10f);
                if(index>=0)return index;
                unique.Add(p);return unique.Count-1;
            }
            if(mesh.indices.Count!=3*triangles)throw new Exception("Fan triangle count");
            for(int i=0;i<mesh.indices.Count;i+=3){
                Vector3 Point(int j)=>mesh.vertices[mesh.indices[i+j]];
                var area=Vector3.Cross(Point(1)-Point(0),Point(2)-Point(0));
                if(!(area.LengthSquared()>1e-12f))throw new Exception("Collapsed fan");
                for(int j=0;j<3;j++){
                    int a=Weld(Point(j)),b=Weld(Point((j+1)%3));
                    if(!edges.Remove((b,a)) && !edges.Add((a,b)))throw new Exception("Reversed face");
                }
            }
            if(edges.Count!=boundary)throw new Exception("Open seam or reversed fan");
        }
        var orb=new Surface();
        orb.Orb(Vector3.Zero,new Vector3(.087f,.135f,.087f),7,4);
        Check(orb,20,0);
    }
    public void Submit(string finish,Batch b) {
        b.vertices+=vertices.Count;
        foreach(var p in vertices){b.lo=Vector3.Min(b.lo,p);b.hi=Vector3.Max(b.hi,p);}
        Corner At(int i){int k=indices[i];return new Corner(vertices[k],normals[k],coords[k]);}
        for(int i=0;i<indices.Count;i+=3)b.Add(new FaceKey(finish,At(i),At(i+1),At(i+2)));
    }
'@
$tail=@'
}
class Kit {
    public int omitted;
    public Transform root=new();
    public Dictionary<string,Batch> output=new();
    public List<(string,Vector3,Vector3)> anchors=new();
    public bool mergeSeal;
    Dictionary<string,Surface> pending=new();
    public Surface this[string key]=>pending.TryGetValue(key,out var s)?s:pending[key]=new Surface();
    public void Solid(Vector3 p,Vector3 size,string label)=>anchors.Add((label,p,size));
    public void Sign(string name,Vector3 p,float height,object finish,float yaw=0)=>anchors.Add((name,p,new Vector3(height,yaw,0)));
    public void Bake(string key,Transform parent=null) {
        // Rebuild the same shapes in the single batch per side used by Fit.
        if(mergeSeal && (key.StartsWith("Conservatory bromeliads ") || key.StartsWith("Conservatory crowns ")))return;
        if(output.ContainsKey(key))key+=" #2";
        var b=new Batch();output.Add(key,b);
        foreach(var entry in pending)entry.Value.Submit(entry.Key,b);
        if(key.StartsWith("Rib ") || key=="Residential terraces" || key=="Core samples"){
            var combined=new Surface();
            foreach(var part in pending.Values)combined.Append(part);
            omitted+=combined.CheckWall(key);
        }
        pending.Clear();
    }
}
abstract class Fixture {
    protected Kit kit=new();
    protected Transform wheel;
    protected object ivory=new(),aqua=new();
    protected List<(Vector3,float)> groundBeds=new();
    protected static Vector3 X=Vector3.UnitX,Y=Vector3.UnitY,Z=Vector3.UnitZ;
    protected Transform Child(Transform t,string name)=>new Transform();
    readonly List<(Vector3 center,Vector3 size)> pressureSlabs=new();
    protected void Slab(string key,Vector3 p,Vector3 size,bool solid=false){
        if(key=="ink" && p.Z==12)pressureSlabs.Add((p,size));
        kit[key].Box(p,size);
    }
    protected void Fit(string id,Vector3 p,float size,float yaw)=>kit.anchors.Add((id,p,new Vector3(size,yaw,0)));
    protected void PlantBed(Vector3 p,float r,float h,int index)=>kit.anchors.Add(("Bed",p,new Vector3(r,h,index)));
    protected void Warm(Vector3 p,float r)=>kit.anchors.Add(("Warm",p,new Vector3(r)));
    public abstract void Generate();
    public void CheckAperture(){
        Generate();
        if(kit.omitted<25000)throw new Exception("Insufficient pressure wall savings: "+kit.omitted);
        bool active=false;
        foreach(var (y,expected) in new[]{(0f,false),(3.6f,false),(4.2f,true),(3.6f,true),(3.5f,false)}){
            active=Surface.UpperHalden(new Vector3(-4.194f,y,-8.562f),active);
            if(active!=expected)throw new Exception("Lift hysteresis");
        }
        foreach(var eye in new[]{new Vector3(0,5,-4.99f),new Vector3(7.26f,5,-6),new Vector3(-7.26f,5,-6),
            new Vector3(0,5,-13.01f),new Vector3(0,13.51f,-6)})
            if(Surface.UpperHalden(eye,true))throw new Exception("Stale aperture on exit");
        Console.WriteLine($"PASS. {kit.omitted} faces behind the pressure wall, including stereo and tracking reserve.");
    }
    void CheckSeal(Kit before) {
        var groups=new List<(Batch old,Batch inner,Batch outer)>();
        int outbound=0,inbound=0;
        foreach(int side in new[]{-1,1}){
            void Pair(string key,string extra,int expectedInner,int expectedOuter){
                var old=before.output[key];var inner=kit.output[extra];var outer=kit.output[key];
                if(inner.triangles!=expectedInner || outer.triangles!=expectedOuter ||
                    inner.triangles+outer.triangles!=old.triangles || inner.vertices+outer.vertices!=old.vertices ||
                    Vector3.Min(inner.lo,outer.lo)!=old.lo || Vector3.Max(inner.hi,outer.hi)!=old.hi)
                    throw new Exception("Unexpected triangle count or changed bounds at "+key);
                if(inner.seen.Overlaps(outer.seen) || !old.seen.SetEquals(inner.seen.Concat(outer.seen)))
                    throw new Exception("Duplicate or changed faces at "+key);
                foreach(var b in new[]{inner,outer})
                    if((b.hi-b.lo).LengthSquared()<1.6f || b.lo.Z<=12)
                        throw new Exception("New batch intersects lock or qualifies as small hardware");
                // Conservative half-space only. Check longitudinal separation from Z 34
                // over a 1 m crossing and a 15 cm tracking reserve including stereo.
                foreach(float z in new[]{33.35f,34f,34.65f}){
                    if(old.hi.Z<=z || old.lo.Z>=z || inner.hi.Z>=z || outer.lo.Z<=z)
                        throw new Exception("A split group crosses the seal at "+z);
                }
                outbound+=old.triangles-outer.triangles;
                inbound+=old.triangles-inner.triangles;
                groups.Add((old,inner,outer));
            }
            Pair("Bromeliads "+side,"Conservatory bromeliads "+side,2304,1536);
            Pair(side<0?"Hanging gardens":"Hanging gardens #2","Conservatory crowns "+side,6328,3164);
        }
        if(outbound!=17264 || inbound!=9400)throw new Exception("Unexpected seal coverage");
        Console.WriteLine($"PASS. Geometry behind the eye plane at Z 34 m: outbound {outbound}, return {inbound} triangles. Conditional on parent visibility.");
        // Compare two hypothetical square, level frusta. Test the union of both
        // eyes. An old batch already outside the frustum earns no saving.
        int Compare(float height,float fov,bool forward){
            float slope=MathF.Tan(fov*Deg2Rad*.5f),x=forward?.18f:0;
            float Gap(float a,float lo,float hi)=>Max(0,Max(lo-a,a-hi));
            bool InView(Batch b){
                float reach=slope*(forward?b.hi.Z-34:34-b.lo.Z);
                return Gap(height,b.lo.Y,b.hi.Y)<=reach && (Gap(x-.035f,b.lo.X,b.hi.X)<=reach ||
                    Gap(x+.035f,b.lo.X,b.hi.X)<=reach);
            }
            int saved=0;
            foreach(var (old,inner,outer) in groups){
                if(!InView(old)){
                    if(InView(inner) || InView(outer))throw new Exception("Invalid subset bounds");
                    continue;
                }
                if(InView(forward?inner:outer))throw new Exception("Rear group remained in front");
                saved+=old.triangles-(InView(inner)?inner.triangles:0)-(InView(outer)?outer.triangles:0);
            }
            return saved;
        }
        foreach(float h in new[]{.02f,1.75f,8.5f})
        foreach(float fov in new[]{90f,110f})
            Console.WriteLine($"Model only. Eye {h} m, square {fov} degrees: outbound {Compare(h,fov,true)}, return {Compare(h,fov,false)} fewer triangles.");
    }
    public void Check(Fixture prior) {
        Surface.CheckFans();
        Generate();
        var transfer=kit.output["Transfer • 01 07"];
        // The projection test relies on these three opaque slabs in Passage.
        foreach(float x in new[]{-9.24f,9.24f})
            if(!pressureSlabs.Contains((new Vector3(x,10,12),new Vector3(13.48f,20,.15f))))
                throw new Exception("Recheck the pressure wall side and outer edge");
        if(!pressureSlabs.Contains((new Vector3(0,11.61f,12),new Vector3(5,16.82f,.43f))))
            throw new Exception("Recheck the pressure wall lintel");
        var ship=kit.output["Sister ship"];
        var local=kit.output["Oxygen beds"];
        var garden=kit.output["Conservatory oxygen beds"];
        Console.WriteLine($"Transfer {transfer.triangles}, wheel {ship.triangles}, batches {kit.output.Count}, planters {local.triangles}/{garden.triangles}");
        if(transfer.triangles!=6936 || ship.triangles!=20564 || kit.output.Count!=13)
            throw new Exception("Check the transfer, wheel and nursery seal batches");
        if(local.triangles!=360 || garden.triangles!=2880 || local.hi.Z>=12 || garden.lo.Z<=12)
            throw new Exception("Unexpected geometry across the pressure lock");
        if ((local.hi-local.lo).LengthSquared()<1.6f)throw new Exception("Halden planter subject to small-part culling");
        foreach(var e in kit.output){
            var b=e.Value;
            Console.WriteLine($"{e.Key}  tris {b.triangles}  duplicate {b.triangles-b.seen.Count}  vertices {b.vertices}  Z [{b.lo.Z:F2},{b.hi.Z:F2}]");
            if(b.triangles!=b.seen.Count)throw new Exception("Duplicate triangles in "+e.Key);
        }
        prior.kit.mergeSeal=true;
        prior.Generate();
        if(!kit.anchors.SequenceEqual(prior.kit.anchors) || !groundBeds.SequenceEqual(prior.groundBeds) ||
            wheel.localPosition!=prior.wheel.localPosition)
            throw new Exception("Changed contact or warm zone");
        CheckSeal(prior.kit);
        foreach(var e in prior.kit.output){
            if(e.Key.StartsWith("Bromeliads ") || e.Key.StartsWith("Hanging gardens"))continue;
            var source=e.Value;var current=kit.output[e.Key];
            var faces=current.seen.ToHashSet();
            if(e.Key=="Oxygen beds" && !prior.kit.output.ContainsKey("Conservatory oxygen beds"))
                faces.UnionWith(garden.seen);
            if(!faces.SetEquals(source.seen))throw new Exception("Changed face in "+e.Key);
            int removed=source.triangles-faces.Count;
            int expected=e.Key=="Transfer • 01 07"?3072:e.Key=="Sister ship"?6912:0;
            if(removed!=0 && removed!=expected)throw new Exception("Unexpected reduction in "+e.Key);
            if(removed>0)Console.WriteLine($"{e.Key}  removed {removed} triangles, {source.vertices-current.vertices} vertices");
        }
        Console.WriteLine("PASS. Reference matches positions, normals, UVs, winding, finishes and anchors.");
    }
}
'@
# Substitute value-type math and indexing only. Retain the Android tessellation loops.
function Convert-MeridianMath([string]$Code) {
    $Code.Replace('Vector3.right','Vector3.UnitX').Replace('Vector3.up','Vector3.UnitY').Replace('Vector3.forward','Vector3.UnitZ').Replace('Vector3.one','Vector3.One').Replace('Vector3.zero','Vector3.Zero').Replace('Vector3.Scale','Vector3.Multiply').Replace('.magnitude','.Length()').Replace('.normalized','.Normal()').Replace('Quaternion','Rotation').Replace('.x','.X').Replace('.y','.Y').Replace('.z','.Z')
}
$prior=if($ReferenceSource){ 'new Reference()' }else{ 'new Current()' }
$source=$head+[Environment]::NewLine+(Convert-MeridianMath $geometry)+$tail+[Environment]::NewLine+(Convert-MeridianMath $handlers)
$source+="public static class MeridianBatchTest { public static void Run(){new Current().Check($prior);new Wall().CheckAperture();} }"
Add-Type -TypeDefinition $source
[MeridianBatchTest]::Run()
'Procedural batch check passed. This models mesh data, not hardware frame time or visibility.'
