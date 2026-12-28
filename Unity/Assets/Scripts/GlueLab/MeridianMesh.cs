#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace StationInvaders.Lab
{
    // Mesh coordinates are metres in the station frame. Each rigid assembly has
    // one indexed surface per finish. Small hardware never becomes a physics body.
    sealed class MeridianMesh
    {
        readonly List<Vector3> vertices=new(), normals=new();
        readonly List<Vector2> coords=new();
        readonly List<int> indices=new();
#if UNITY_ANDROID && !UNITY_EDITOR
        readonly List<Color32> tint=new();
        // One material per moving assembly, with pigment and emission baked into vertices.
        public void ReserveBatch(Dictionary<string,MeridianMesh>.ValueCollection parts)
        {
            int points=0,faces=0;
            foreach(var part in parts){points+=part.vertices.Count;faces+=part.indices.Count;}
            vertices.Capacity=normals.Capacity=tint.Capacity=points;
            indices.Capacity=faces;
        }
        public void Paint(MeridianMesh part,Material finish)
        {
            int start=vertices.Count;
            var c=finish.HasProperty("_Tint")?finish.GetColor("_Tint"):finish.color.linear;
            c.a=finish.IsKeywordEnabled("_EMISSION")?Clamp01(finish.GetColor("_EmissionColor").maxColorComponent/3.7f):
                finish.HasProperty("_Sepal")?.23f*finish.GetFloat("_Sepal"):0;
            Color32 packed=c;
            vertices.AddRange(part.vertices);
            normals.AddRange(part.normals);
            for(int i=0;i<part.vertices.Count;i++)tint.Add(packed);
            foreach(int k in part.indices)indices.Add(k+start);
        }
#endif
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
#if UNITY_ANDROID && !UNITY_EDITOR
        // Passage builds opaque slabs at z=12, x=±15.98, y=0..20,
        // with a central opening |x|<=2.5, y<=3.2. Work in station metres.
        internal static bool UpperHalden(Vector3 eye,bool active)
        {
            float inset=active?0:.2f;
            return Abs(eye.x)<=7.25f-inset && eye.y>=3.55f+inset && eye.y<=13.5f-inset &&
                eye.z>=-13+inset && eye.z<=-5-inset;
        }

        // Include 15 cm for stereo and tracking. Eye depth from the wall is
        // 16.85..25.15 m. Project the opening outwards and the outer slab edges
        // conservatively inwards. Never rely on the floor, glass or wall trim.
        static int WallMask(Vector3 p)
        {
            float d=p.z-12;
            if(d<.02f || p.y<.01f || p.y>19.9f+.24f*d || Abs(p.x)>15.9f+.32f*d)return 0;
            float edge=2.55f+.59f*d;
            return (p.x< -edge?1:p.x>edge?2:0) | (p.y>3.25f?4:0);
        }

        // The intersection of each set of planes is convex. All three
        // vertices must be behind the same part of the wall. Keep both
        // runs in one index buffer, preserving winding and order in each.
        internal int PartitionWall()
        {
            var mask=new byte[vertices.Count];
            for(int i=0;i<vertices.Count;i++)mask[i]=(byte)WallMask(vertices[i]);
            int kept=0;
            var hidden=new List<int>(indices.Count);
            for(int i=0;i<indices.Count;i+=3)
            {
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                if((mask[a]&mask[b]&mask[c])!=0)
                {
                    hidden.Add(a);hidden.Add(b);hidden.Add(c);
                }
                else {indices[kept++]=a;indices[kept++]=b;indices[kept++]=c;}
            }
            for(int i=0;i<hidden.Count;i++)indices[kept+i]=hidden[i];
            return kept;
        }
#endif
        void V(Vector3 p,Vector3 n,float u=0,float v=0)
        {
            vertices.Add(p);normals.Add(n);coords.Add(new Vector2(u,v));
        }
        void Triangle(int a,int b,int c)
        {
            indices.Add(a);indices.Add(b);indices.Add(c);
        }
        void Face(int a,int b,int c,int d)
        {
            Triangle(a,b,c);Triangle(a,c,d);
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float u=1,float v=1)
        {
            int j=vertices.Count;
            Vector3 n=Vector3.Cross(b-a,d-a).normalized;
            V(a,n);V(b,n,u);V(c,n,u,v);V(d,n,0,v);
            Face(j,j+1,j+2,j+3);
        }
        public void Box(Vector3 p,Vector3 size)=>Box(p,size,Quaternion.identity);
        public void Box(Vector3 p,Vector3 size,Quaternion rotation)
        {
            var x=rotation*X*size.x*.5f;var y=rotation*Y*size.y*.5f;var z=rotation*Z*size.z*.5f;
            void Side(Vector3 c,Vector3 a,Vector3 b)=>Quad(c-a-b,c+a-b,c+a+b,c-a+b);
            Side(p+y,x,-z);Side(p-y,x,z);Side(p+x,y,z);Side(p-x,z,y);Side(p+z,x,y);Side(p-z,y,x);
        }
        public void Beam(Vector3 a,Vector3 b,float width,float depth)
        {
            var axis=b-a;
            Box((a+b)*.5f,new Vector3(width,depth,axis.magnitude),
                Quaternion.LookRotation(axis,Abs(axis.normalized.y)>.99f?Z:Y));
        }
        public void Tube(Vector3 a,Vector3 b,float r,float tip=-1,int sides=10,bool caps=true)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            sides=Max(3,Min(14,sides/2));
#endif
            if(tip<0)tip=r;
            var z=(b-a).normalized;
            var x=Vector3.Cross(z,Abs(z.y)>.9f?Z:Y).normalized;
            var y=Vector3.Cross(z,x);
            int j=vertices.Count;
            for(int i=0;i<=sides;i++)
            {
                float t=i*PI*2/sides;
                var n=x*Cos(t)+y*Sin(t);
                var norm=(n+z*((r-tip)/Max(.001f,(b-a).magnitude))).normalized;
                V(a+n*r,norm,i/(float)sides);V(b+n*tip,norm,i/(float)sides,1);
                int k=j+2*i;
                if(i>0)Face(k-2,k,k+1,k-1);
            }
            if(!caps)return;
            for(int s=0;s<2;s++)
            {
                int start=vertices.Count;
                for(int i=0;i<sides;i++)
                {
                    float t=i*PI*2/sides*(s==0?-1:1);
                    V((s==0?a:b)+(x*Cos(t)+y*Sin(t))*(s==0?r:tip),s==0?-z:z,.5f+.5f*Cos(t),.5f+.5f*Sin(t));
                    if(i>1){indices.Add(start);indices.Add(start+i-1);indices.Add(start+i);}
                }
            }
        }
        public void Arc(Vector3 center,Vector3 a,Vector3 b,float width,float from=0,float to=360,int steps=64,int sides=8)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            steps=Max(5,steps/2);
            sides=4;
#endif
            var axis=Vector3.Cross(a,b).normalized;
            int j=vertices.Count;
            for(int i=0;i<=steps;i++)
            {
                float t=Deg2Rad*Lerp(from,to,i/(float)steps);
                var r=a*Cos(t)+b*Sin(t);
                var p=center+r;
                var u=Vector3.Cross(-a*Sin(t)+b*Cos(t),axis).normalized;
                for(int h=0;h<=sides;h++)
                {
                    float k=h*PI*2/sides;
                    var n=Cos(k)*u+Sin(k)*axis;
                    V(p+width*n,n,i/(float)steps,h/(float)sides);
                    int q=j+i*(sides+1)+h;
                    if(i*h!=0) Face(q-sides-2,q-1,q,q-sides-1);
                }
            }
        }
        // A single elastic web with a heavier shoulder and a soft concave palm.
        // Consecutive rings share their vertices so the highlight travels unbroken.
        public void Feel(float side)
        {
            const int rows=23,slices=15;
            int first=vertices.Count;
            Vector3 Centre(float u)=>Z*u-Y*(.143f*Sin(u*PI))+X*(side*.098f*Sin(u*PI*1.18f)*(1-u));
            Vector3 Spot(float u,float a)
            {
                var z=(Centre(u+.001f)-Centre(u-.001f)).normalized;
                var x=Vector3.Cross(Y,z).normalized;
                var y=Vector3.Cross(z,x);
                float u3=u*u*u;
                float radius=.059f+.144f*(1-u)*(1-u)*(1-u)+.071f*u3*u3;
                var ray=x*Cos(a)+y*(Sin(a)*(.96f-.27f*u));
                return Centre(u)+ray*(radius*(1+.069f*Sin(a*3+4*u)));
            }
            for(int k=0;k<=rows;k++)
            for(int h=0;h<=slices;h++)
            {
                float u=k/(float)rows,a=h*PI*2/slices;
                var dx=Spot(u,a+.004f)-Spot(u,a-.004f);
                var dz=Spot(u+.004f,a)-Spot(u-.004f,a);
                V(Spot(u,a),Vector3.Cross(dx.normalized,dz.normalized).normalized,h/(float)slices,u);
                int q=first+k*(slices+1)+h;
                if(k*h!=0)Face(q-slices-2,q-slices-1,q,q-1);
            }
        }
        public void Orb(Vector3 p,Vector3 radius,int slices=14,int stacks=9)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            slices=Max(5,slices/2);stacks=Max(3,stacks/2);
#endif
            int j=vertices.Count;
            for(int h=0;h<=stacks;h++)
            {
                float v=h/(float)stacks,t=(v-.5f)*PI;
#if UNITY_ANDROID && !UNITY_EDITOR
                // The mobile batch uses vertex colour. A single pole can be
                // shared around the entire fan without a texture seam.
                if(h==0 || h==stacks)
                {
                    int pole=vertices.Count;
                    float sign=h==0?-1:1;
                    V(p+Y*(sign*radius.y),Y*sign,.5f,v);
                    if(h==stacks)
                        for(int i=pole-slices-1;i<pole-1;i++)Triangle(i,i+1,pole);
                    continue;
                }
#endif
                for(int i=0;i<=slices;i++)
                {
                    float u=i/(float)slices,l=u*PI*2;
                    Vector3 n=new Vector3(Cos(l)*Cos(t),Sin(t),Sin(l)*Cos(t));
                    V(p+Vector3.Scale(radius,n),new Vector3(n.x/radius.x,n.y/radius.y,n.z/radius.z).normalized,u,v);
                    int k=vertices.Count-1;
#if UNITY_ANDROID && !UNITY_EDITOR
                    if(h==1)
                    {
                        if(i>0)Triangle(j,k,k-1);
                        continue;
                    }
#endif
                    if(i*h!=0)Face(k-slices-2,k-slices-1,k,k-1);
                }
            }
        }
        public Mesh Build(string label)
        {
            Mesh m=new Mesh{name=label,indexFormat=vertices.Count>65530?IndexFormat.UInt32:IndexFormat.UInt16};
            m.SetVertices(vertices);m.SetNormals(normals);if(coords.Count>0)m.SetUVs(0,coords);
#if UNITY_ANDROID && !UNITY_EDITOR
            if(tint.Count>0)m.SetColors(tint);
#endif
            m.SetTriangles(indices,0);
            return m; // SetTriangles already recalculates bounds.
        }
    }

    sealed class MeridianKit
    {
        public readonly Transform root;
        readonly Shader lit;
        Material lettering;
        public readonly Texture2D tread;
        readonly List<Object> resources=new();
        readonly Dictionary<string,Material> mats=new();
        readonly Dictionary<string,MeridianMesh> batches=new();
#if UNITY_ANDROID && !UNITY_EDITOR
        readonly List<(Mesh mesh,int full,int visible)> wallBatches=new();
        bool upper;
        public void SelectWall(Vector3 eye)
        {
            bool next=MeridianMesh.UpperHalden(eye,upper);
            if(next==upper)return;
            upper=next;
            foreach(var batch in wallBatches)
            {
                var slot=batch.mesh.GetSubMesh(0);
                slot.indexCount=upper?batch.visible:batch.full;
                batch.mesh.SetSubMesh(0,slot,MeshUpdateFlags.DontRecalculateBounds);
#if MERIDIAN_ROUTE_QA
                if(batch.mesh.GetIndexCount(0)!=slot.indexCount)
                    throw new System.InvalidOperationException("Pressure wall index range mismatch");
#endif
            }
#if MERIDIAN_ROUTE_QA
            Debug.Log($"[Meridian] aperture upper={upper} batches={wallBatches.Count}");
#endif
        }
        public bool WallBatch(Mesh mesh)
        {
            foreach(var batch in wallBatches)if(batch.mesh==mesh)return true;
            return false;
        }
#endif
        public MeridianKit(Transform parent,Shader surface)
        {
            root=Child(parent,"Terminus • Serre R-12");
            lit=surface;
            tread=Resources.Load<Texture2D>("Meridian/Tread");
            tread.filterMode=FilterMode.Trilinear;
            tread.anisoLevel=4;
#if UNITY_ANDROID && !UNITY_EDITOR
            mats["alloy"]=Own(new Material(Resources.Load<Shader>("Meridian/Alloy")));
            mats["walkway"]=Own(new Material(mats["alloy"]));
            mats["walkway"].EnableKeyword("MERIDIAN_WALKWAY");
            mats["walkway"].SetTexture("_Grip",tread);
#endif
            Finish("landing","7E929E",.43f,.59f);
            mats["landing"].mainTexture=tread;
            mats["landing"].mainTextureScale=new Vector2(6,6);
            Finish("ink","132333",.42f,.6f);Finish("night","07151F",.24f,.34f);
            Finish("steel","586E80",.62f,.64f);Finish("porcelain","F0E5D1",.18f,.54f);
            Finish("copper","BC653A",.52f,.6f);Finish("gold","DEAB61",.53f,.75f);
            Finish("lacquer","AC3820",.32f,.53f);Finish("tile","577380",.18f,.62f,0,true);
            Finish("shell","FFEDD4",.12f,.42f,0,true);Finish("dark","213440",.24f,.51f,0,true);
            Finish("leaf","167267");Finish("jade","54B688");
            Finish("ice","75F6FD",0,.45f,2.6f);Finish("sun","FFAF54",0,.5f,3.4f);
            Finish("lamp","FFEAC4",0,.4f,4.3f);Finish("bud","F78E5B",0,.27f,.8f);
            Finish("mint","51F4BB",0,.53f,1.25f);Finish("danger","FC4F35",0,.32f,2);
            Finish("lagoon","32CECC",.08f,.75f,.34f);
            Finish("mallow","AC66EE",.05f,.71f,.34f);
            Finish("honey","FF882B",.09f,.74f,.48f);
            Finish("iris","070E21",.42f,.88f);
            Finish("violet","BB91FF",0,.46f,1.8f);
        }
        public static Transform Child(Transform parent,string label)
        {
            var t=new GameObject(label).transform;t.SetParent(parent,false);return t;
        }
        public T Own<T>(T item) where T:Object {resources.Add(item);return item;}
        public Material Mat(string k)=>mats[k];
        public static Color Colour(string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;
        }
        void Finish(string key,string hex,float metal=0,float shine=.32f,float glow=0,bool panel=false)
        {
            Color c=Colour(hex);
            var m=Own(new Material(lit){name=key,color=c});
            m.SetFloat("_Metallic",metal);m.enableInstancing=true;m.SetFloat("_Smoothness",shine);
            m.SetFloat("_Cull",0);
            if(panel)m.mainTexture=Resources.Load<Texture2D>("Meridian/Pearl");
            if(glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c.linear*glow);}
            mats[key]=m;
        }
        public MeridianMesh this[string key]
        {
            get
            {
                if(!batches.TryGetValue(key,out var b))batches[key]=b=new MeridianMesh();
                return b;
            }
        }
        public Transform Beacon(Transform parent,string label,bool lens)
        {
            var mesh=new MeridianMesh();
            if(lens)mesh.Box(Vector3.zero,new Vector3(.073f,.047f,.012f));
            else for(int i=0;i<3;i++)
                mesh.Arc(Vector3.zero,Vector3.right,Vector3.forward,.038f,120*i,120*i+102,12,4);
            var beacon=Mount(parent,label,mesh,Mat(lens?"sun":"ice"));
            beacon.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return beacon;
        }

        public Transform Mount(Transform parent,string key,MeridianMesh batch,Material mat=null)
        {
            var t=Child(parent,key);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=Own(batch.Build(key));
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mat?mat:mats[key];
            if(!mat && mats[key].IsKeywordEnabled("_EMISSION"))r.shadowCastingMode=ShadowCastingMode.Off;
            return t;
        }
        public void Bake(string name,Transform parent=null)
        {
            var t=Child(parent?parent:root,name);
#if UNITY_ANDROID && !UNITY_EDITOR
            var combined=new MeridianMesh();
            combined.ReserveBatch(batches.Values);
            foreach(var kv in batches)combined.Paint(kv.Value,mats[kv.Key]);
            bool walkable=name is "Core samples" or "Residential terraces" or "Firefly finder" or "Pollen landing";
            bool behind=!parent && (name is "Core samples" or "Residential terraces" ||
                name.StartsWith("Rib ",System.StringComparison.Ordinal));
            int visible=behind?combined.PartitionWall():-1;
            var surface=Mount(t,walkable?"walkway":"alloy",combined);
            if(behind)
            {
                var mesh=surface.GetComponent<MeshFilter>().sharedMesh;
                int full=(int)mesh.GetIndexCount(0);
                if(visible<full)wallBatches.Add((mesh,full,visible));
            }
#else
            foreach(var kv in batches)Mount(t,kv.Key,kv.Value);
#endif
            batches.Clear();
        }
        public Transform Solid(Vector3 center,Vector3 size,string label)
        {
            var t=Child(root,label);t.localPosition=center;
            t.gameObject.AddComponent<BoxCollider>().size=size;
            return t;
        }
        public TextMesh Sign(string word,Vector3 p,float size,Color color,float yaw=0,float pitch=0)
        {
            var t=Child(root,"Inlay");
            t.localPosition=p;t.localRotation=Quaternion.Euler(pitch,yaw,0);
            var text=t.gameObject.AddComponent<TextMesh>();
            text.fontSize=108;text.characterSize=size/8;text.anchor=TextAnchor.MiddleCenter;
            text.alignment=TextAlignment.Center;text.color=color;text.text=word;
            var renderer=t.GetComponent<Renderer>();
            if(!lettering)lettering=Own(new Material(Resources.Load<Shader>("Meridian/Inlay")){
                mainTexture=renderer.sharedMaterial.mainTexture});
            renderer.sharedMaterial=lettering;
            return text;
        }
        public void Dispose(){foreach(var item in resources)Object.Destroy(item);}
    }
}
#endif
