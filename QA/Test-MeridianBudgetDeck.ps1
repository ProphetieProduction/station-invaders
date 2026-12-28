#requires -Version 7
# Exercise the Android mesh builder on actual, uncompressed FlightDeck source buffers.
# Unity is not required. Stubs below stand in for the mesh upload and camera distance.
$ErrorActionPreference='Stop'
$unity=Join-Path $PSScriptRoot '../Unity'
$source=Get-Content "$unity/Assets/Scripts/GlueLab/MeridianBudgetDeck.cs" -Raw
$checks=@'
namespace UnityEngine.Rendering { public enum VertexAttribute { Normal, Tangent, TexCoord0 } }
namespace UnityEngine.Rendering {
    public enum IndexFormat { UInt16, UInt32 }
    public enum MeshUpdateFlags { DontRecalculateBounds }
    public struct SubMeshDescriptor {
        public int start,count,vertexCount;
        public UnityEngine.Bounds bounds;
        public SubMeshDescriptor(int s,int c){start=s;count=c;vertexCount=0;bounds=default;}
    }
}
namespace UnityEngine {
    public class Object {
        public static Mesh Instantiate(Mesh source)=>new Mesh{points=source.points,subMeshCount=source.subMeshCount,
            bounds=source.bounds,name=source.name};
    }
    public struct Vector2 { public float x,y; }
    public struct Vector4 { public float x,y,z,w; }
    public static class Mathf {public static float Sqrt(float v)=>System.MathF.Sqrt(v);}
    public struct Vector3 {
        public static Vector3 zero=>default;
        public static Vector3 operator *(Vector3 v,float f)=>new Vector3{x=v.x*f,y=v.y*f,z=v.z*f};
        public float x,y,z;
        public float sqrMagnitude=>x*x+y*y+z*z;
        public Vector3 normalized=>sqrMagnitude>1e-10f?this*(1f/Mathf.Sqrt(sqrMagnitude)):zero;
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
        public static Vector3 Cross(Vector3 a,Vector3 b)=>new Vector3{x=a.y*b.z-a.z*b.y,y=a.z*b.x-a.x*b.z,z=a.x*b.y-a.y*b.x};
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3{x=a.x-b.x,y=a.y-b.y,z=a.z-b.z};
    }
    public struct Bounds {
        public Vector3 min,max;
        public Bounds(Vector3 center,Vector3 size){min=max=center;}
        public void Encapsulate(Vector3 p){
            min.x=System.Math.Min(min.x,p.x);min.y=System.Math.Min(min.y,p.y);min.z=System.Math.Min(min.z,p.z);
            max.x=System.Math.Max(max.x,p.x);max.y=System.Math.Max(max.y,p.y);max.z=System.Math.Max(max.z,p.z);
        }
        public float SqrDistance(Vector3 eye){
            float Gap(float p,float lo,float hi)=>System.Math.Max(0,System.Math.Max(lo-p,p-hi));
            float x=Gap(eye.x,min.x,max.x),y=Gap(eye.y,min.y,max.y),z=Gap(eye.z,min.z,max.z);
            return x*x+y*y+z*z;
        }
    }
    public class MeshFilter { public Mesh sharedMesh; }
    public class Mesh {
        public IndexFormat indexFormat;
        public int writes;
        int[] buffer;
        public void MarkDynamic(){}
        public void SetIndexBufferData(ushort[] data,int from,int to,int length,MeshUpdateFlags flags){
            writes++;
            buffer=System.Array.ConvertAll(data[from..(from+length)],x=>(int)x);
        }
        public void SetSubMeshes(SubMeshDescriptor[] slots,int start,int count,MeshUpdateFlags flags){
            if(count!=subMeshCount || start!=0)throw new System.Exception("Changed material slots");
            indices.Clear();
            foreach(var slot in slots)indices.Add(buffer[slot.start..(slot.start+slot.count)]);
        }
        public static implicit operator bool(Mesh m)=>m!=null;
        public int vertexCount=>points.Count;
        public int subMeshCount;
        public string name;
        public bool isReadable=true;
        public Bounds bounds;
        public List<Vector3> points=new(),normals=new();
        public List<Vector2> coords=new();
        public List<Vector4> tangents=new();
        public List<int[]> indices=new();
        public bool HasVertexAttribute(VertexAttribute v)=>true;
        public void GetVertices(List<Vector3> v){v.Clear();v.AddRange(points);}
        public void GetNormals(List<Vector3> n){n.Clear();n.AddRange(normals);}
        public void GetTangents(List<Vector4> t){t.Clear();t.AddRange(tangents);}
        public void GetUVs(int channel,List<Vector2> uv){uv.Clear();uv.AddRange(coords);}
        public void GetTriangles(List<int> dest,int slot){dest.Clear();dest.AddRange(indices[slot]);}
        public void SetVertices(List<Vector3> v){points.AddRange(v);}
        public void SetNormals(List<Vector3> n){normals.AddRange(n);}
        public void SetTangents(List<Vector4> t){if(t.Count!=vertexCount)throw new System.Exception("Tangent count");tangents.AddRange(t);}
        public void SetUVs(int channel,List<Vector2> v){if(v.Count!=vertexCount)throw new System.Exception("UV count");coords.AddRange(v);}
        public void SetTriangles(List<int> src,int slot,bool bounds){indices.Add(src.ToArray());}
        public void UploadMeshData(bool discard){isReadable=!discard;}
    }
}
namespace StationInvaders.Lab {
    using System;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    class MeridianKit {public Mesh Own(Mesh m)=>m;}
    class LabHabitat {public const float Units=30;}
    public static class DeckCheck {
        static Mesh Load(string path){
            string src=File.ReadAllText(path);
            var m=new Mesh{name=Regex.Match(src,@"m_Name: (\S+)").Groups[1].Value};
            byte[] vertices=Convert.FromHexString(Regex.Match(src,@"_typelessdata: (\w+)").Groups[1].Value);
            byte[] indices=Convert.FromHexString(Regex.Match(src,@"m_IndexBuffer: (\w+)").Groups[1].Value);
            Vector3 Read(int p)=>new Vector3{x=BitConverter.ToSingle(vertices,p),y=BitConverter.ToSingle(vertices,p+4),z=BitConverter.ToSingle(vertices,p+8)};
            for(int i=0;i<vertices.Length;i+=48){
                m.points.Add(Read(i));m.normals.Add(Read(i+12));
                var t=Read(i+24);
                m.tangents.Add(new Vector4{x=t.x,y=t.y,z=t.z,w=BitConverter.ToSingle(vertices,i+36)});
                m.coords.Add(new Vector2{x=BitConverter.ToSingle(vertices,i+40),y=BitConverter.ToSingle(vertices,i+44)});
            }
            int offset=0;
            foreach(Match match in Regex.Matches(src,@"indexCount: (\d+)")){
                int[] slot=new int[int.Parse(match.Groups[1].Value)];
                for(int i=0;i<slot.Length;i++){slot[i]=BitConverter.ToUInt16(indices,offset);offset+=2;}
                m.indices.Add(slot);
            }
            m.subMeshCount=m.indices.Count;
            if(offset!=indices.Length || m.vertexCount!=int.Parse(Regex.Match(src,@"m_VertexCount: (\d+)").Groups[1].Value))
                throw new Exception("Unexpected source layout "+path);
            return m;
        }
        static int Triangles(Mesh m,bool permitEmpty=false){
            int total=0;
            foreach(var group in m.indices){
                if((!permitEmpty && group.Length==0)||group.Length%3!=0)throw new Exception("Empty or invalid submesh");
                foreach(int index in group)if(index<0||index>=m.vertexCount)throw new Exception("Bad index");
                total+=group.Length/3;
            }
            return total;
        }
        // Independent optical check. Project each removed face onto the actual
        // pressure wall at both edges of the allowed view, plus tracking reserve.
        static void CheckBlocked(Mesh original,Mesh clipped){
            for(int slot=0;slot<original.indices.Count;slot++){
                var input=original.indices[slot];var output=clipped.indices[slot];
                int j=0;
                for(int i=0;i<input.Length;i+=3){
                    bool same=j<output.Length;
                    for(int v=0;same && v<3;v++)
                        same=original.points[input[i+v]].Equals(clipped.points[output[j+v]]);
                    if(same){j+=3;continue;}
                    foreach(double ex in new[]{-1.35,1.35})
                    foreach(double ey in new[]{-.15,.02,1.75,18.15})
                    foreach(double ez in new[]{27.85,48.15}){
                        bool left=true,right=true,high=true;
                        for(int v=0;v<3;v++){
                            var p=original.points[input[i+v]];
                            double t=(ez-12)/(ez-p.z);
                            double x=ex+t*(p.x-ex), y=ey+t*(p.y-ey);
                            if(t<=0||t>=1||Math.Abs(x)>15.98||y<0||y>20)throw new Exception("Off pressure wall");
                            left&=x< -2.5;right&=x>2.5;high&=y>3.2;
                        }
                        if(!left && !right && !high)throw new Exception("Triangle exposed through lock");
                    }
                }
                if(j!=output.Length)throw new Exception("Unexpected new face in lock variant");
            }
        }
        static void CheckGate(){
            foreach(float h in new[]{0f,.02f,1.75f,18f}){
                bool At(float x,float z,bool last)=>MeridianBudgetDeck.CentralView(new Vector3{x=x,y=h,z=z},last);
                if(!At(0,34,false)||!At(-1.2f,28,true)||At(1.21f,34,true)||At(0,27.99f,true))
                    throw new Exception("Bad central camera envelope");
                foreach(float z in new[]{11.75f,12f,12.25f,15f,25f})
                    if(At(0,z,true)||At(0,z,false))throw new Exception("Portal still active near threshold");
            }
        }
        // Fixed fixtures for the five large static sectors of this export.
        // Keep independent material slots so even completely emptied slots are
        // exercised. Actual visible sectors are measured by the Android logger.
        static IEnumerable<Mesh> Sectors(string directory){
            var groups=new Dictionary<int,string>{
                [1]="EVA_Store Grow6 Grow7 Grow8 Living",
                [2]="Chamber1 Grow1 Grow2 Grow9 Instruments Nursery0 UpperLanding",
                [6]="Docking_-1_4 Docking_-1_8 Canopy",
                [7]="Docking_1_4 Docking_1_8",
                [9]="BioScope Chamber0 Grow11 Grow4 Reclaimer"
            };
            foreach(var group in groups){
                var sector=new Mesh{name="Sector "+group.Key};
                foreach(var item in group.Value.Split(' ')){
                    string prefix=item.StartsWith("Docking_")?"SM_Catwalks_":"SM_Props_Static_";
                    var m=Load(Path.Combine(directory,prefix+item+"_01.asset"));
                    int offset=sector.vertexCount;
                    sector.points.AddRange(m.points);sector.normals.AddRange(m.normals);
                    sector.tangents.AddRange(m.tangents);sector.coords.AddRange(m.coords);
                    foreach(var slot in m.indices)
                        sector.indices.Add(Array.ConvertAll(slot,index=>index+offset));
                }
                sector.subMeshCount=sector.indices.Count;
                yield return sector;
            }
        }
        // Every merged rail must still join both of its end caps. Count unpaired
        // edges by position, ignoring UV and material splits in the vertex buffers.
        static int OpenEdges(Mesh m){
            var ids=new Dictionary<Vector3,int>();
            var edges=new HashSet<(int,int)>();
            int Id(int vertex){
                var point=m.points[vertex];
                if(!ids.TryGetValue(point,out int id))ids.Add(point,id=ids.Count);
                return id;
            }
            void Edge(int a,int b){
                var key=a<b?(a,b):(b,a);
                if(!edges.Add(key))edges.Remove(key);
            }
            foreach(var group in m.indices)
            for(int i=0;i<group.Length;i+=3){
                int a=Id(group[i]),b=Id(group[i+1]),c=Id(group[i+2]);
                Edge(a,b);Edge(b,c);Edge(c,a);
            }
            return edges.Count;
        }
        static void CheckFloorFaces(Mesh source,Mesh middle){
            for(int slot=0;slot<source.indices.Count;slot++){
                var original=source.indices[slot];var retained=middle.indices[slot];
                int next=0;
                for(int i=0;i<original.Length;i+=3){
                    bool backing=false,up=false,vertical=true,longEdge=false;
                    for(int v=0;v<3;v++){
                        int from=original[i+v],to=original[i+(v+1)%3];
                        backing|=source.points[from].y<-.04f;
                        up|=source.normals[from].y>0;
                        vertical&=source.normals[from].y==0;
                        longEdge|=(source.points[from]-source.points[to]).sqrMagnitude>.0016f;
                    }
                    if(!backing && !up && !(vertical && longEdge))continue;
                    for(int v=0;v<3;v++){
                        int a=original[i+v],b=retained[next++];
                        if(!source.points[a].Equals(middle.points[b]) || !source.normals[a].Equals(middle.normals[b]) ||
                            !source.coords[a].Equals(middle.coords[b]) || !source.tangents[a].Equals(middle.tangents[b]))
                            throw new Exception("Changed face, winding, material or shading on "+source.name);
                    }
                }
                if(next!=retained.Length)throw new Exception("Unexpected additional floor face");
            }
        }
        static int CheckTravel(MeridianBudgetDeck lod,MeshFilter f,Mesh near,Mesh middle,Mesh far){
            const float unit=LabHabitat.Units;
            Vector3 World(float x,float y,float z)=>new Vector3{x=x*unit,y=y*unit,z=z*unit};
            var lo=near.points[0];var hi=lo;
            foreach(var v in near.points){
                lo.x=Math.Min(lo.x,v.x);lo.y=Math.Min(lo.y,v.y);lo.z=Math.Min(lo.z,v.z);
                hi.x=Math.Max(hi.x,v.x);hi.y=Math.Max(hi.y,v.y);hi.z=Math.Max(hi.z,v.z);
            }
            var box=new Bounds{min=World(lo.x,lo.y,lo.z),max=World(hi.x,hi.y,hi.z)};
            bool central=false;
            void Sample(float height,float z){
                var centre=World(0,height,z);
                lod.Select(centre,box);
                central=MeridianBudgetDeck.CentralView(new Vector3{y=height,z=z},central);
                lod.ViewThroughLock(central);
                if(lod.LockSaved!=0 || (lod.Saved>0)!=(f.sharedMesh==far) || (lod.MiddleSaved>0)!=(f.sharedMesh==middle))
                    throw new Exception("Overlapping or missing detail savings");
                foreach(float offset in new[]{-.15f,-.035f,.035f,.15f})
                foreach(var eye in new[]{World(offset,height,z),World(0,height+offset,z),World(0,height,z+offset)}){
                    if(box.SqrDistance(eye)<=3.2f*3.2f*unit*unit && f.sharedMesh!=near)
                        throw new Exception("Detail missing within 3.2 m of an eye");
                }
            }
            foreach(float height in new[]{.007f,.02f,1.15f,1.75f,4.2f,8.5f,12f}){
                for(int step=136;step>=-48;step--)Sample(height,step*.25f);
                for(int step=-48;step<=136;step++)Sample(height,step*.25f);
            }
            Sample(1.15f,34);
            Sample(1.15f,11.85f);
            return lod.MiddleSaved;
        }
        static int CheckHull(Mesh near,Mesh far,Bounds bounds,MeridianBudgetDeck.Builder builder){
            var f=new MeshFilter{sharedMesh=near};
            var sides=Enumerable.Repeat(true,near.subMeshCount).ToArray();
            var lod=builder.Create(f,new MeridianKit(),sides);
            int Inspect(Vector3 eye){
                lod.Select(eye*LabHabitat.Units,bounds);
                var source=lod.Saved>0?far:near;
                var output=f.sharedMesh;
                if(Triangles(source)-Triangles(output,true)!=lod.Backfaces)throw new Exception("Wrong face budget");
                for(int s=0;s<source.subMeshCount;s++){
                    var src=source.indices[s];var dst=output.indices[s];
                    int j=0;
                    for(int k=0;k<src.Length;k+=3){
                        bool same=j<dst.Length;
                        for(int q=0;same && q<3;q++)same=source.points[src[k+q]].Equals(output.points[dst[j+q]]);
                        if(same){j+=3;continue;}
                        // Check oriented area in double precision. No point within
                        // 15 cm of the current eye may see an omitted front face.
                        var a=source.points[src[k]];var b=source.points[src[k+1]]-a;var c=source.points[src[k+2]]-a;
                        double x=(double)b.y*c.z-(double)b.z*c.y,y=(double)b.z*c.x-(double)b.x*c.z,z=(double)b.x*c.y-(double)b.y*c.x;
                        var d=eye-a;
                        if(!sides[s] || x*d.x+y*d.y+z*d.z>=-.15*Math.Sqrt(x*x+y*y+z*z))throw new Exception("Visible face lost "+near.name);
                    }
                    if(j!=dst.Length)throw new Exception("Unexpected material order");
                }
                return lod.Backfaces;
            }
            Inspect(new Vector3{y=1.15f,z=11.85f});
            var dynamicMesh=f.sharedMesh;
            Inspect(new Vector3{x=.25f,y=1.15f,z=11.85f});
            if(dynamicMesh.writes!=1)throw new Exception("Unnecessary refresh");
            lod.Select(new Vector3{y=1.15f,z=11.85f}*LabHabitat.Units,bounds,false);
            if(lod.Backfaces!=0 || Triangles(f.sharedMesh)!=Triangles(near)-lod.Saved)
                throw new Exception("Control must retain the original rail LOD");
            for(int i=0;i<80;i++)Inspect(new Vector3{x=-4.19f,y=.1f+i*.12f,z=-8.56f});
            lod.ViewThroughLock(true);
            lod.Select(new Vector3{z=32}*LabHabitat.Units,bounds);
            if(lod.LockSaved>0 && lod.Backfaces!=0)throw new Exception("Double counted lock");
            lod.ViewThroughLock(false);
            int lift=Inspect(new Vector3{x=-4.19f,y=9.5f,z=-8.56f});
            sides[0]=false;
            f.sharedMesh=near;
            lod=builder.Create(f,new MeridianKit(),sides);
            Inspect(new Vector3{y=6,z=0});
            return lift;
        }
        public static IEnumerable<string> Test(string directory){
            int hullCut=0;
            CheckGate();
            int count=0,before=0,after=0,bytes=0,lockBytes=0,lockSaved=0;
            int middleBytes=0,crossing=0,railCut=0;
            var builder=new MeridianBudgetDeck.Builder();
            foreach(string path in Directory.GetFiles(directory,"SM*.asset")){
                if(!Regex.IsMatch(path,@"_(Hull|Floor)\d_01\.asset$"))continue;
                var near=Load(path);
                var filter=new MeshFilter{sharedMesh=near};
                var lod=builder.Create(filter,new MeridianKit());
                if(lod==null)throw new Exception("No proxy for "+near.name);
                void Move(float distance)=>lod.Select(new Vector3{x=distance*LabHabitat.Units},near.bounds);
                Move(35);
                var far=filter.sharedMesh;
                int a=Triangles(near),b=Triangles(far);
                if(a<=b||lod.Saved!=a-b||near.subMeshCount!=far.indices.Count)throw new Exception("Invalid proxy "+near.name);
                if(near.name.Contains("Hull") && OpenEdges(far)!=OpenEdges(near))throw new Exception("Open rail seams "+near.name);
                lod.ViewThroughLock(true);
                var through=filter.sharedMesh;
                int c=Triangles(through,true);
                if(lod.LockSaved!=b-c || through.isReadable)throw new Exception("Lock count or retained buffer");
                if(c<b){
                    CheckBlocked(far,through);
                    lockSaved+=b-c;
                    lockBytes+=through.vertexCount*48+c*6;
                }
                lod.ViewThroughLock(false);
                if(filter.sharedMesh!=far||lod.LockSaved!=0)throw new Exception("Lock view did not clear");
                if(near.name.Contains("Floor")){
                    Move(14);if(filter.sharedMesh!=far)throw new Exception("Inward chatter");
                    Move(12);var middle=filter.sharedMesh;Move(14);
                    if(filter.sharedMesh!=middle||lod.Saved!=0||lod.LockSaved!=0)throw new Exception("Outward chatter");
                    int mc=Triangles(middle);
                    if(mc!=3580 || lod.MiddleSaved!=a-mc || middle.isReadable || middle.indices.Count!=near.indices.Count)
                        throw new Exception("Invalid intermediate floor "+near.name+" triangles "+mc);
                    CheckFloorFaces(near,middle);
                    void Expect(float d,Mesh expected){
                        Move(d);
                        if(filter.sharedMesh!=expected || lod.MiddleSaved!=(expected==middle?a-mc:0) ||
                            lod.Saved!=(expected==far?a-b:0))throw new Exception("Incorrect detail at "+d+" m");
                    }
                    Expect(3.36f,middle);Expect(3.34f,near);Expect(3.79f,near);Expect(3.81f,middle);
                    Expect(14.99f,middle);Expect(15.01f,far);Expect(13.01f,far);Expect(12.99f,middle);
                    Expect(.02f,near);Expect(35f,far);Expect(0,near);
                    middleBytes+=middle.vertexCount*48+mc*6;
                    crossing+=CheckTravel(lod,filter,near,middle,far);
                }else{
                    // Start each approach in the distant state. Both eyes must
                    // recover the original mesh within 3.2 m, even with tracking offset.
                    var box=new Bounds(near.points[0]*LabHabitat.Units,Vector3.zero);
                    foreach(var point in near.points)box.Encapsulate(point*LabHabitat.Units);
                    var removed=near.points.Except(far.points).ToArray();
                    if(removed.Length==0)throw new Exception("Expected removed rail points");
                    foreach(var point in removed.Where((_,i)=>i%16==0)){
                        lod.Select(new Vector3{z=60}*LabHabitat.Units,box);
                        if(filter.sharedMesh!=far)throw new Exception("Rail never reduced");
                        var close=point;
                        close.z+=3.34f;
                        lod.Select(close*LabHabitat.Units,box);
                        if(filter.sharedMesh!=near)throw new Exception("Close rail reduced");
                    }
                    lod.Select(removed[0]*LabHabitat.Units,box);
                    var eye=new Vector3{y=1.15f,z=11.85f}*LabHabitat.Units;
                    lod.Select(eye,box);
                    if(filter.sharedMesh==far && box.SqrDistance(eye)<225*LabHabitat.Units*LabHabitat.Units)
                        railCut+=lod.Saved;
                    if(lod.MiddleSaved!=0)throw new Exception("Unexpected intermediate hull");
                    hullCut+=CheckHull(near,far,box,builder);
                }
                count++;before+=a;after+=b;bytes+=far.vertexCount*48+b*6;
                yield return near.name+" "+a+" -> "+b+" -> "+c;
            }
            if(hullCut<25000)throw new Exception("Insufficient modelled hull reduction "+hullCut);
            yield return "PASS. Omitted "+hullCut+" hull backfaces at modelled lift. Stereo margin and double-sided slot checked.";
            if(railCut<4736)throw new Exception("Expected at least two additional distant hull sections");
            yield return "Extra rail savings at modelled Halden crossing: "+railCut;
            if(count!=12||before-after<60000)throw new Exception("Expected 12 sections and at least 60k triangles removed");
            if(crossing!=19920 || middleBytes>2000000)throw new Exception("Unexpected intermediate savings "+crossing+" or bytes "+middleBytes);
            yield return "PASS. Intermediate floors: "+crossing+" fewer triangles at modelled Halden crossing, "+middleBytes+" estimated bytes for six sections. Hysteresis and eye margins passed at seven heights.";
            yield return "PASS. All sections distant: "+before+" -> "+after+" triangles, "+(before-after)+" saved. Estimated proxy buffers "+bytes+" bytes.";
            if(lockSaved<25000)throw new Exception("Expected at least 25k additional occluded hull triangles");
            yield return "PASS. Hull behind the pressure wall: "+lockSaved+" additional triangles omitted, "+lockBytes+" estimated buffer bytes.";
            foreach(var fixture in Sectors(directory)){
                var f=new MeshFilter{sharedMesh=fixture};
                builder.RegisterSector(f,new MeridianKit());
                fixture.UploadMeshData(true);
                var sector=builder.Create(f,new MeridianKit());
                if(sector==null)throw new Exception("Missing sector variant after source upload "+fixture.name);
                sector.ViewThroughLock(true);
                CheckBlocked(fixture,f.sharedMesh);
                int kept=Triangles(f.sharedMesh,true);
                if(Triangles(fixture)-kept!=sector.LockSaved || f.sharedMesh.isReadable)
                    throw new Exception("Bad fitting count or retained CPU data");
                lockSaved+=sector.LockSaved;
                lockBytes+=f.sharedMesh.vertexCount*48+kept*6;
                yield return fixture.name+" fixture through lock: "+sector.LockSaved+" triangles omitted.";
                sector.ViewThroughLock(false);
                if(f.sharedMesh!=fixture)throw new Exception("Sector not restored");
            }
            if(lockSaved<70000 || lockBytes>4194304)throw new Exception("Unexpected lock savings or buffer growth");
            yield return "PASS. Hull and fitting fixtures: "+lockSaved+" triangles omitted, "+lockBytes+" estimated extra bytes.";
        }
    }
}
'@
Add-Type -TypeDefinition ("#define UNITY_ANDROID`n"+$source+"`n"+$checks)
[StationInvaders.Lab.DeckCheck]::Test((Resolve-Path "$unity/Assets/Art/LevelDesign/FlightDeck").Path)
