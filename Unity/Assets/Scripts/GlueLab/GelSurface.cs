using System.Collections.Generic;
using UnityEngine;

namespace StationInvaders.Lab
{
    // Surface nets over a sparse, world-aligned field. Only samples touched by
    // the current muscles are visited. Fingers can merge and split freely.
    internal sealed class GelSurface
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        const float Cell=.116f;
        const int Row=76, Layer=Row*Row, Count=Layer*Row;
#else
        const float Cell = .075f;
        const int Row = 112, Layer = Row * Row, Count = Layer * Row;
#endif
        Vector3 origin;
        readonly float[] field = new float[Count];
        readonly int[] indices = new int[Count];
        readonly List<int> touched = new List<int>(32000);
        readonly List<int> surfaceCells = new List<int>(12000);
        readonly List<Vector3> points = new List<Vector3>(12000);
        readonly List<int> triangles = new List<int>(72000);
        readonly int[] corners = { 0, 1, Row, Row+1, Layer, Layer+1, Layer+Row, Layer+Row+1 };
        readonly Mesh mesh;

        public GelSurface(Mesh mesh)
        {
            this.mesh = mesh;
            mesh.MarkDynamic();
            System.Array.Fill(field, 1f);
        }

        public void Begin(Vector3 center,bool inHabitat=true)
        {
            // Keep samples aligned to the station grid as the active volume travels.
            origin = ((Vector3)Vector3Int.RoundToInt(center/Cell)-Vector3.one*(Row/2+.5f))*Cell;
            if(inHabitat)LabHabitat.SelectLocal(center);
        }

        public void Add(Vector3 center, Vector3 radius, float blend = .14f)
        {
            Vector3 grid = (center - origin) / Cell;
            Vector3 extent = (radius + Vector3.one * (blend + Cell)) / Cell;
            int x0 = Mathf.Max(1, Mathf.FloorToInt(grid.x - extent.x));
            int y0 = Mathf.Max(1, Mathf.FloorToInt(grid.y - extent.y));
            int z0 = Mathf.Max(1, Mathf.FloorToInt(grid.z - extent.z));
            int x1 = Mathf.Min(Row-2, Mathf.CeilToInt(grid.x + extent.x));
            int y1 = Mathf.Min(Layer/Row-2, Mathf.CeilToInt(grid.y + extent.y));
            int z1 = Mathf.Min(Count/Layer-2, Mathf.CeilToInt(grid.z + extent.z));
            float scale = Mathf.Min(radius.x, Mathf.Min(radius.y, radius.z));
            for (int z = z0; z <= z1; z++)
            {
                float dz = (z - grid.z) * Cell / radius.z;
                for (int y = y0; y <= y1; y++)
                {
                    float dy = (y - grid.y) * Cell / radius.y;
                    float yz = dy*dy + dz*dz;
                    int start = z*Layer + y*Row;
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = (x - grid.x) * Cell / radius.x;
                        float distance = (Mathf.Sqrt(dx*dx + yz) - 1) * scale;
                        int i = start + x;
                        float old = field[i];
                        if (distance >= old + blend) continue;
                        if (old == 1f) touched.Add(i);
                        float overlap = Mathf.Max(0, blend - Mathf.Abs(old - distance));
                        field[i] = Mathf.Min(old, distance) - overlap*overlap / (4*blend);
                    }
                }
            }
        }

        // GLB horizontal contours in tracking space, sampled in the same
        // sparse field as the folded arms. The two vertical limits and the
        // saddle of each contact move continuously as the gel flattens.
        public void Body(Vector3 center,Vector3 normal,Vector3 axis,float width,float height,
            float stretch,float[][] profiles,float inflated,float splat)
        {
            const float blend=.105f;
            var extent=Vector3.one*(Mathf.Max(width+stretch,height)+Cell+blend);
            var low=(center-origin-extent)/Cell;
            var high=(center-origin+extent)/Cell;
            int ToGrid(float x)=>Mathf.Clamp(Mathf.RoundToInt(x),1,Row-2);
            int x0=ToGrid(low.x),y0=ToGrid(low.y),z0=ToGrid(low.z);
            int x1=ToGrid(high.x),y1=ToGrid(high.y),z1=ToGrid(high.z);
            float invH=.5f/height;
            float elongation=width/(width+stretch);
            float anisotropy=1-elongation*elongation;
            float Profile(int i)=>Mathf.Lerp(Mathf.Lerp(profiles[0][i],profiles[1][i],inflated),profiles[2][i],splat);
            for(int z=z0;z<=z1;z++)
                for(int y=y0;y<=y1;y++)
                {
                    var p=origin+new Vector3(x0,y,z)*Cell-center;
                    for(int x=x0;x<=x1;x++,p.x+=Cell)
                    {
                        float axial=Vector3.Dot(p,normal);
                        float section=Mathf.Clamp01(axial*invH+.5f)*64;
                        int j=Mathf.Min(63,(int)section);
                        float radius=width*Mathf.Lerp(Profile(j),Profile(j+1),section-j);
                        float along=Vector3.Dot(p,axis);
                        float radial=Mathf.Sqrt(Mathf.Max(0,p.sqrMagnitude-axial*axial-along*along*anisotropy));
                        float distance=Mathf.Max(radial-radius,Mathf.Abs(axial)-height);
                        int i=z*Layer+y*Row+x;
                        float old=field[i];
                        if(distance>=old+blend)continue;
                        if(old==1)touched.Add(i);
                        float overlap=Mathf.Max(0,blend-Mathf.Abs(old-distance));
                        field[i]=Mathf.Min(old,distance)-overlap*overlap/(4*blend);
                    }
                }
        }

        public void Muscle(Vector3 from, Vector3 to, float root, float tip)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from,to) / .115f));
            for (int i = 0; i <= count; i++)
            {
                float t = (float)i / count;
                float r = Mathf.Lerp(root, tip, t);
                Add(Vector3.Lerp(from,to,t), new Vector3(r, r*.83f, r), .07f);
            }
        }

        void Edge(int a, int b, Vector3 start, Vector3 axis, ref Vector3 sum, ref int hits)
        {
            if ((field[a] < 0) == (field[b] < 0)) return;
            sum += start + axis * (field[a] / (field[a] - field[b]));
            hits++;
        }

        int Vertex(int i)
        {
            if (indices[i] != 0) return indices[i]-1;
            Vector3 sum = Vector3.zero;
            int hits = 0;
            for (int c = 0; c < 8; c++)
            {
                int a = i + corners[c];
                var start = new Vector3(c & 1, (c>>1)&1, c>>2);
                if ((c&1)==0) Edge(a,a+1,start,Vector3.right,ref sum,ref hits);
                if ((c&2)==0) Edge(a,a+Row,start,Vector3.up,ref sum,ref hits);
                if ((c&4)==0) Edge(a,a+Layer,start,Vector3.forward,ref sum,ref hits);
            }
            Vector3 cell = new Vector3(i%Row, i%Layer/Row, i/Layer);
            points.Add(origin + (cell + sum/hits)*Cell);
            surfaceCells.Add(i);
            indices[i] = points.Count;
            return points.Count-1;
        }

        void Face(int i, int u, int v)
        {
            int a = Vertex(i);
            int b = Vertex(i-u);
            int c = Vertex(i-u-v);
            int d = Vertex(i-v);
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
            triangles.Add(a);
            triangles.Add(c);
            triangles.Add(d);
        }

        public void Finish(bool inHabitat=true)
        {
            if(inHabitat)
            foreach (int i in touched)
            {
                Vector3 cell = new Vector3(i%Row,i%Layer/Row,i/Layer);
                field[i] = Mathf.Max(field[i],.004f-LabHabitat.Clearance(origin+cell*Cell));
            }
            foreach (int i in touched)
            {
                if (field[i] >= 0) continue;
                if (field[i+1] >= 0) Face(i,Row,Layer);
                if (field[i-1] >= 0) Face(i-1,Layer,Row);
                if (field[i+Row] >= 0) Face(i,Layer,1);
                if (field[i-Row] >= 0) Face(i-Row,1,Layer);
                if (field[i+Layer] >= 0) Face(i,1,Row);
                if (field[i-Layer] >= 0) Face(i-Layer,Row,1);
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            foreach (int i in touched) field[i] = 1;
            foreach (int i in surfaceCells) indices[i] = 0;
            surfaceCells.Clear();
            touched.Clear();
            points.Clear();
            triangles.Clear();
        }
    }
}
