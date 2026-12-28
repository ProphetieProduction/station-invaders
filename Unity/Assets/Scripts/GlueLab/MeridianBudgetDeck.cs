#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StationInvaders.Lab
{
    // Render-only variants share bounds, pivot and material slots.
    sealed class MeridianBudgetDeck
    {
        enum Detail { Close, Middle, Far }
        readonly MeshFilter filter;
        readonly Mesh close,middle,far,throughLock;
        readonly int saving,lockSaving,middleSaving;
        // A hull slice spans the cabin. Only its rails change in the far mesh.
        // Test those rails, including both end rings, before switching early.
        readonly List<(Bounds box,float restore,float reduce)> rails;
        bool RailsDistant(Vector3 eye)
        {
            if(rails==null || rails.Count==0)return false;
            foreach(var rail in rails)
                if(rail.box.SqrDistance(eye)<=(detail==Detail.Far?rail.restore:rail.reduce))return false;
            return true;
        }
        Detail detail;
        bool through;
        HullFaces hull;
        bool filtering;
        Mesh Selected=>through?throughLock:filtering?hull.mesh:detail==Detail.Far?far:detail==Detail.Middle?middle:close;
        public int Backfaces=>filtering && !through?hull.omitted:0;
        public int Saved=>far && (detail==Detail.Far || through)?saving:0;
        public int LockSaved=>through?lockSaving:0;
        public bool Floor=>middle && far;
        public int MiddleSaved=>detail==Detail.Middle && !through?middleSaving:0;
        MeridianBudgetDeck(MeshFilter filter,Mesh far,int saving,Mesh throughLock,int lockSaving,
            Mesh middle,int middleSaving,List<(Bounds,float,float)> rails)
        {
            this.filter=filter;close=filter.sharedMesh;this.far=far;this.saving=saving;
            this.throughLock=throughLock;this.lockSaving=lockSaving;
            this.rails=rails;this.middle=middle;this.middleSaving=middleSaving;
        }
        public void Select(Vector3 eye,Bounds bounds,bool filterHull=true)
        {
            if(!far && !middle)return;
            // One choice for both eyes. Restore fine hardware at 3.2 m plus
            // 15 cm of tracking allowance. Leave it only past 3.8 m.
            float distanceSquared=bounds.SqrDistance(eye);
            float outer=(detail==Detail.Far?13f:15f)*LabHabitat.Units;
            float inner=(detail==Detail.Close?3.8f:3.35f)*LabHabitat.Units;
            Detail next=far && (distanceSquared>outer*outer || RailsDistant(eye))?Detail.Far:
                middle && distanceSquared>inner*inner?Detail.Middle:Detail.Close;
            bool enabled=hull!=null && filterHull && !through;
            if(enabled)hull.Refresh(eye*(1f/LabHabitat.Units),next==Detail.Far);
            if(next==detail && filtering==enabled)return;
            filtering=enabled;
            detail=next;
            if(!through)filter.sharedMesh=Selected;
        }

        // Only the opaque Halden pressure wall is used. No window or botanical
        // surface is an occluder. Check every LateUpdate before any staggered work.
        public static bool CentralView(Vector3 metres,bool wasCentral)
        {
            float side=wasCentral?1.2f:1f;
            return metres.z>=(wasCentral?28:29) && metres.x>=-side && metres.x<=side &&
                metres.y>=0 && metres.y<=18;
        }
        public void ViewThroughLock(bool central)
        {
            if(!throughLock || central==through)return;
            through=central;
            filter.sharedMesh=Selected;
        }

        // In metres, the opening at z=12 spans x=+/-2.5 and y=0..3.2.
        // Allow another 15 cm in every axis for stereo and late tracking.
        // For a point d behind it, a possible ray requires
        // |x| <= 2.5 + (2.5 + 1.35) d / 15.85, y <= 3.2 + (3.2 + .15) d / 15.85.
        // Never clip the floor band or the ends of the wall. Triangles are
        // discarded only when all three corners lie outside the same plane.
        static int BlockedPlanes(Vector3 p)
        {
            if(p.z>11.98f || p.z< -12.5f || p.y<.25f || p.y>19 || p.x< -15 || p.x>15)return 0;
            float depth=12-p.z,edge=2.65f+.25f*depth,top=3.37f+.22f*depth;
            return (p.x< -edge?1:p.x>edge?2:0) | (p.y>top?4:0);
        }

        // The FlightDeck exporter writes each 16-sided rail as 16 independent quads
        // then two oppositely wound caps. Require every seam and both caps to match.
        // Keep alternate ring samples on both ends, with identical cap and wall edges.
        static int SimplifyRails(List<Vector3> p,int[] map,int[] railIds=null,
            List<(Bounds,float,float)> limits=null)
        {
            int rails=0;
            for(int start=0;start+96<=p.Count;start++)
            {
                bool matched=true;
                for(int i=0;i<16;i++)
                {
                    int a=start+4*i,b=start+4*((i+1)%16);
                    if(!p[a+1].Equals(p[b]) || !p[a+2].Equals(p[b+3]) ||
                        !p[a].Equals(p[start+64+(17-i)%16]) || !p[a+3].Equals(p[start+80+i]))
                    {matched=false;break;}
                }
                if(!matched)continue;
                // At 3.35 m minus tracking reserve, 3.2 mm subtends one
                // milliradian. Test every omitted sample on both end rings.
                if(railIds!=null || limits!=null)
                {
                    float errorSquared=0;
                    for(int i=0;i<16 && matched;i+=2)
                    for(int end=0;end<=3;end+=3)
                    {
                        var a=p[start+4*i+end];
                        var b=p[start+4*(i+1)+end];
                        var c=p[start+4*((i+2)%16)+end];
                        float deviation=((b-a)-(c-b)).sqrMagnitude*.25f;
                        if(deviation>errorSquared)errorSquared=deviation;
                        if(railIds!=null && deviation>.0032f*.0032f)matched=false;
                    }
                    if(!matched){start+=95;continue;}
                    if(limits!=null)
                    {
                        const float unit=LabHabitat.Units;
                        var box=new Bounds(p[start]*unit,Vector3.zero);
                        for(int i=0;i<64;i++)box.Encapsulate(p[start+i]*unit);
                        // Cap the chord deviation at 1.5 milliradians for both
                        // eyes, with 15 cm tracking reserve and 45 cm hysteresis.
                        float threshold=System.Math.Max(3.2f,Mathf.Sqrt(errorSquared)/.0015f)+.15f;
                        float restore=threshold*unit,reduce=(threshold+.45f)*unit;
                        limits.Add((box,restore*restore,reduce*reduce));
                    }
                }
                rails++;
                if(railIds!=null)
                    for(int i=0;i<96;i++)railIds[start+i]=rails;
                for(int i=0;i<16;i+=2)
                {
                    int a=start+4*i;
                    map[a+1]=map[a+4]=a;
                    map[a+2]=map[a+7]=a+3;
                    map[start+64+(16-i)%16]=start+64+(17-i)%16;
                    map[start+81+i]=start+80+i;
                }
                start+=95;
            }
            return rails;
        }

        // Materials, visible panel faces, original UVs and 4 mm gaps remain. The
        // backing plate closes the seams. Omit screw relief and buried bevel faces.
        static bool DeckFace(List<Vector3> p,List<Vector3> n,int a,int b,int c,bool middle)
        {
            if(p[a].y<-.04f || p[b].y<-.04f || p[c].y<-.04f)return true;
            // At mid distance keep all upward faces, including screw caps and
            // top bevels. Keep the long vertical walls at each panel seam too.
            if(middle && (n[a].y>0 || n[b].y>0 || n[c].y>0))return true;
            float minY=middle?0:.99f;
            if(n[a].y<minY || n[b].y<minY || n[c].y<minY)return false;
            return (p[a]-p[b]).sqrMagnitude>.0016f || (p[b]-p[c]).sqrMagnitude>.0016f ||
                (p[c]-p[a]).sqrMagnitude>.0016f;
        }

        // The fixed hull never casts shadows. Skip only triangles that the
        // material would backface-cull for every eye in the tracking volume.
        // Close and distant rails use different chords, hence different planes.
        sealed class HullFaces
        {
            readonly struct Face
            {
                readonly Vector3 normal;
                readonly float limit;
                public readonly ushort a,b,c;
                public Face(List<Vector3> points,int i,int j,int k,bool oneSided,float margin)
                {
                    a=(ushort)i;b=(ushort)j;c=(ushort)k;
                    normal=oneSided?Vector3.Cross(points[j]-points[i],points[k]-points[i]).normalized:Vector3.zero;
                    limit=Vector3.Dot(normal,points[i])-margin;
                }
                public bool Visible(Vector3 eye)=>Vector3.Dot(normal,eye)>=limit;
            }
            readonly Face[][] original,distant;
            readonly ushort[] buffer;
            readonly SubMeshDescriptor[] slots;
            readonly int vertices;
            readonly Bounds bounds;
            readonly float radius;
            Vector3 centre;
            Face[][] current;
            public readonly Mesh mesh;
            public int omitted {get;private set;}

            public HullFaces(MeridianKit kit,Mesh source,List<Vector3> points,List<List<int>> indices,
                int[] map,bool[] oneSided)
            {
                // Stagger refreshes across slices. Reserve another 16 cm beyond
                // the entire reuse sphere for stereo separation and late motion.
                radius=.26f+.04f*(source.vertexCount%7);
                mesh=kit.Own(Object.Instantiate(source));
                mesh.MarkDynamic();
                bounds=source.bounds;vertices=source.vertexCount;
                slots=new SubMeshDescriptor[source.subMeshCount];
                original=new Face[slots.Length][];
                distant=new Face[slots.Length][];
                int capacity=0;
                for(int s=0;s<slots.Length;s++)
                {
                    var src=indices[s];
                    capacity+=src.Count;
                    var near=original[s]=new Face[src.Count/3];
                    int count=0;
                    for(int i=0;i<src.Count;i+=3)
                    {
                        int a=src[i],b=src[i+1],c=src[i+2];
                        near[i/3]=new Face(points,a,b,c,oneSided[s],radius+.16f);
                        if(map[a]!=map[b] && map[a]!=map[c] && map[b]!=map[c])count++;
                    }
                    var far=distant[s]=new Face[count];
                    count=0;
                    for(int i=0;i<src.Count;i+=3)
                    {
                        int a=map[src[i]],b=map[src[i+1]],c=map[src[i+2]];
                        if(a!=b && a!=c && b!=c)far[count++]=new Face(points,a,b,c,oneSided[s],radius+.16f);
                    }
                }
                buffer=new ushort[capacity];
            }
            public void Refresh(Vector3 eye,bool far)
            {
                var faces=far?distant:original;
                if(current==faces && (eye-centre).sqrMagnitude<=radius*radius)return;
                current=faces;centre=eye;
                int end=0,total=0;
                for(int s=0;s<slots.Length;s++)
                {
                    int start=end;
                    total+=faces[s].Length;
                    foreach(var f in faces[s])
                    {
                        if(!f.Visible(eye))continue;
                        buffer[end++]=f.a;buffer[end++]=f.b;buffer[end++]=f.c;
                    }
                    slots[s]=new SubMeshDescriptor(start,end-start){bounds=bounds,vertexCount=vertices};
                }
                const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds;
                mesh.SetIndexBufferData(buffer,0,0,end,flags);
                mesh.SetSubMeshes(slots,0,slots.Length,flags);
                omitted=total-end/3;
            }
        }

        // Reuse the import scratch buffers across all twelve sections at startup.
        internal sealed class Builder
        {
            enum Shape { FarFloor, MidFloor, FarHull, Lock, Fittings }
            readonly List<Vector3> p=new(),n=new(),points=new(),normals=new();
            readonly List<Vector2> uv=new(),coords=new();
            readonly List<Vector4> t=new(),tangents=new();
            readonly List<List<int>> sources=new();
            readonly List<List<int>> slots=new();
            readonly Dictionary<MeshFilter,MeridianBudgetDeck> sectors=new();
            int[] map=new int[0],compact=new int[0],blocked=new int[0];
            void Reserve(int count)
            {
                if(map.Length>=count)return;
                map=new int[count];compact=new int[count];blocked=new int[count];
            }

            // Partition before upload. Move whole material slots so the split adds no draws.
            // Keep the original finish order and fall back intact on a shared seam.
            internal Mesh SplitRails(MeridianKit kit,List<Vector3> positions,List<Vector3> directions,
                List<Vector2> textures,List<Vector4> basis,List<List<int>> faces,int count,List<int> finishes)
            {
                finishes.Clear();
                Reserve(positions.Count);
                System.Array.Clear(blocked,0,positions.Count);
                int rails=SimplifyRails(positions,map,blocked);
                if(rails<16 || rails*96==positions.Count)return null;
                int selected=0;
                for(int j=0;j<count;j++)
                {
                    var src=faces[j];
                    int railIndices=0;
                    for(int k=0;k<src.Count;k+=3)
                    {
                        int id=blocked[src[k]];
                        if(id!=blocked[src[k+1]] || id!=blocked[src[k+2]])return null;
                        if(id!=0)railIndices+=3;
                    }
                    // Cap the amount of unrelated geometry copied into the LOD.
                    if(railIndices>0 && railIndices*4>=src.Count)
                    {
                        finishes.Add(j);
                        selected+=railIndices;
                    }
                }
                if(selected<16*60*3 || finishes.Count==count)return null;
                System.Array.Clear(blocked,0,positions.Count);
                for(int j=0;j<count;j++)
                {
                    int group=finishes.Contains(j)?1:-1;
                    foreach(int v in faces[j])
                    {
                        if(blocked[v]==-group)return null;
                        blocked[v]=group;
                    }
                }
                points.Clear();normals.Clear();coords.Clear();tangents.Clear();
                int kept=0;
                for(int i=0;i<positions.Count;i++)
                {
                    if(blocked[i]==1)
                    {
                        compact[i]=points.Count;
                        points.Add(positions[i]);normals.Add(directions[i]);
                        coords.Add(textures[i]);tangents.Add(basis[i]);
                    }
                    else
                    {
                        compact[i]=kept;
                        positions[kept]=positions[i];directions[kept]=directions[i];
                        textures[kept]=textures[i];basis[kept++]=basis[i];
                    }
                }
                int remove=positions.Count-kept;
                positions.RemoveRange(kept,remove);directions.RemoveRange(kept,remove);
                textures.RemoveRange(kept,remove);basis.RemoveRange(kept,remove);
                var mesh=kit.Own(new Mesh{name="FlightDeck rails"});
                mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,coords);mesh.SetTangents(tangents);
                mesh.subMeshCount=finishes.Count;
                int slot=0;
                for(int j=0;j<count;j++)
                {
                    var src=faces[j];
                    for(int k=0;k<src.Count;k++)src[k]=compact[src[k]];
                    if(!finishes.Contains(j))continue;
                    mesh.SetTriangles(src,slot++,false);
                    src.Clear();
                }
                return mesh;
            }
            public void RegisterSector(MeshFilter filter,MeridianKit kit)
            {
                // Source is still readable here. GroupFittings releases it immediately.
                var entry=Build(filter,kit,true);
                if(entry!=null)sectors.Add(filter,entry);
            }
            public MeridianBudgetDeck Create(MeshFilter filter,MeridianKit kit,bool[] oneSided=null)
            {
                if(sectors.TryGetValue(filter,out var sector))return sector;
                return Build(filter,kit,false,oneSided);
            }
            MeridianBudgetDeck Build(MeshFilter filter,MeridianKit kit,bool sector,bool[] oneSided=null)
            {
                var m=filter.sharedMesh;
                if(!m || m.vertexCount<(sector?1000:10000) || m.vertexCount>65535 || !m.isReadable)return null;
                bool deck=!sector && m.name.StartsWith("SM_Sticky_Surfaces_Floor",System.StringComparison.Ordinal);
                if(!sector && !deck && !m.name.StartsWith("SM_Env_Structure_Hull",System.StringComparison.Ordinal))return null;
                if(!m.HasVertexAttribute(VertexAttribute.Tangent) || !m.HasVertexAttribute(VertexAttribute.Normal) ||
                    !m.HasVertexAttribute(VertexAttribute.TexCoord0))return null;
                m.GetVertices(p);m.GetNormals(n);m.GetTangents(t);m.GetUVs(0,uv);
                Reserve(p.Count);
                for(int i=0;i<p.Count;i++)map[i]=i;
                for(int j=0;j<m.subMeshCount;j++)
                {
                    if(j==sources.Count)sources.Add(new List<int>());
                    m.GetTriangles(sources[j],j);
                }
                var limits=!deck && !sector?new List<(Bounds,float,float)>():null;
                if(limits!=null)SimplifyRails(p,map,null,limits);
                Mesh far=null,aperture=null,middle=null;
                int saving=0,extra=0,middleSaving=0;
                if(!sector)far=Variant(m,kit,deck?Shape.FarFloor:Shape.FarHull,0,out saving);
                if(deck && far)middle=Variant(m,kit,Shape.MidFloor,0,out middleSaving);
                if(!deck && (sector || far))
                {
                    for(int i=0;i<p.Count;i++)blocked[i]=BlockedPlanes(p[i]);
                    aperture=Variant(m,kit,Shape.Lock,saving,out extra);
                }
                // Keep the lock variant independent: it clips original fittings.
                // A 16-sided rail saves 32 triangles. Skip small returns before copying.
                if(sector && m.name=="FlightDeck rails" && SimplifyRails(p,map,blocked)>=16)
                    middle=Variant(m,kit,Shape.Fittings,0,out middleSaving);
                if(!far && !aperture && !middle)return null;
                var result=new MeridianBudgetDeck(filter,far,saving,aperture,extra,middle,middleSaving,limits);
                if(limits!=null && far && oneSided!=null && oneSided.Length==m.subMeshCount && m.indexFormat==IndexFormat.UInt16)
                    result.hull=new HullFaces(kit,m,p,sources,map,oneSided);
                return result;
            }
            Mesh Variant(Mesh m,MeridianKit kit,Shape shape,int prior,out int saving)
            {
                bool middle=shape==Shape.MidFloor,deck=middle || shape==Shape.FarFloor,lockView=shape==Shape.Lock;
                for(int i=0;i<p.Count;i++)compact[i]=-1;
                points.Clear();normals.Clear();coords.Clear();tangents.Clear();
                int Index(int v)
                {
                    if(compact[v]>=0)return compact[v];
                    compact[v]=points.Count;
                    points.Add(p[v]);normals.Add(n[v]);coords.Add(uv[v]);tangents.Add(t[v]);
                    return compact[v];
                }
                saving=-prior;
                int kept=0;
                for(int j=0;j<m.subMeshCount;j++)
                {
                    if(j==slots.Count)slots.Add(new List<int>());
                    var dst=slots[j];dst.Clear();
                    var src=sources[j];
                    for(int k=0;k<src.Count;k+=3)
                    {
                        int a=map[src[k]],b=map[src[k+1]],c=map[src[k+2]];
                        if(a==b || b==c || c==a || (deck && !DeckFace(p,n,a,b,c,middle)))continue;
                        if(lockView && (blocked[a]&blocked[b]&blocked[c])!=0)continue;
                        dst.Add(Index(a));dst.Add(Index(b));dst.Add(Index(c));
                    }
                    if(dst.Count==0 && !lockView)return null;
                    kept+=dst.Count/3;
                    saving+=(src.Count-dst.Count)/3;
                }
                // Avoid a second resident copy for marginal gains.
                // A split rail group can be entirely behind the pressure wall.
                // Retain one vertex and the source bounds, with no drawable faces.
                bool railLock=lockView && m.name=="FlightDeck rails";
                if(saving<500 || (!railLock && (kept==0 || (lockView && kept>2*saving))))return null;
                if(kept==0)Index(0);
                var proxy=kit.Own(new Mesh{name=m.name+(lockView?" through lock":middle || shape==Shape.Fittings?" intermediate":" distant")});
                proxy.SetVertices(points);proxy.SetNormals(normals);proxy.SetUVs(0,coords);
                proxy.SetTangents(tangents);proxy.subMeshCount=m.subMeshCount;
                for(int j=0;j<m.subMeshCount;j++)proxy.SetTriangles(slots[j],j,false);
                proxy.bounds=m.bounds;
                proxy.UploadMeshData(true);
                return proxy;
            }
        }
    }
}
#endif
