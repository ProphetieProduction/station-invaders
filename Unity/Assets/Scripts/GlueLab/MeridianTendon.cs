#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace StationInvaders.Lab
{
    // Extended hands have a circular section in both eyes. A cross-section
    // at the contact fans into five lobes in the plane of the actual anchor.
    // One dynamic mesh per arm. Contact and traction still belong to GlueLab.
    internal sealed class MeridianTendon
    {
        const int Sides=24, Sections=41, Fingers=40, Rings=6;
        const int Seat=Sides*Sections;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly Material gel;
        readonly Vector3[] p=new Vector3[Seat+Fingers*Rings];
        readonly Vector3[] n=new Vector3[Seat+Fingers*Rings];
        readonly Vector2[] circle=new Vector2[Sides+Fingers];
        readonly float[] lobes=new float[Fingers];
        readonly Color baseColour,bright;

        public MeridianTendon(Transform parent,MeridianKit kit,Material material)
        {
            var t=MeridianKit.Child(parent,"Reaching membrane");
            gel=kit.Own(material);
            baseColour=gel.GetColor("_Color");
            bright=new Color(.32f,.65f,.81f,.39f);
            gel.SetFloat("_Tendon",1);
            gel.renderQueue=3010;
            mesh=kit.Own(new Mesh{name="Tendon and adhesive foot"});
            mesh.MarkDynamic();
            mesh.vertices=p;
            mesh.normals=n;
            int[] triangles=new int[6*(Sides*(Sections-1)+Fingers*(Rings-1))];
            int count=0;
            void Connect(int offset,int width,int height,bool disk)
            {
                for(int i=0;i<width;i++)
                {
                    float a=i*(2f*PI/width);
                    circle[(disk?Sides:0)+i]=new Vector2(Cos(a),Sin(a));
                    if(disk)lobes[i]=Pow(.5f+.5f*Cos(5*a),2);
                    for(int j=0;j<height-1;j++)
                    {
                        int a0=offset+j*width+i,b0=offset+j*width+(i+1)%width;
                        if(disk)(a0,b0)=(b0,a0);
                        triangles[count++]=a0;triangles[count++]=b0;triangles[count++]=a0+width;
                        triangles[count++]=b0;triangles[count++]=b0+width;triangles[count++]=a0+width;
                    }
                }
            }
            Connect(0,Sides,Sections,false);
            Connect(Seat,Fingers,Rings,true);
            mesh.triangles=triangles;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=gel;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.enabled=false;
        }

        public void Hide()=>renderer.enabled=false;

        // Project both bends off the chord. The tangent and its ring stay
        // perpendicular even with a controller aimed straight up a wall.
        internal static Vector3 Bow(Vector3 f,Vector3 up,Vector3 side,float length,float strain)
        {
            Vector3 outwards=Vector3.ProjectOnPlane(side,f);
            Vector3 lift=Vector3.ProjectOnPlane(up,f);
            float span=Min(length,12);
            return (outwards*(.106f-.062f*strain)+lift*(.065f-.024f*strain))*span;
        }

        internal static float Radius(float t,float length,float strain,float beat)
        {
            float wave=Max(0,1-Abs(t-beat)*5);
            float waist=.155f/Sqrt(1+.105f*length+1.56f*strain);
            float shoulder=1-t;
            return waist*(1+.09f*wave*wave)+.052f*Pow(shoulder,7)+.044f*Pow(t,9);
        }

        public void Draw(Vector3 start,Vector3 tip,Vector3 up,Vector3 side,Vector3 normal,float strain,float spread)
        {
            var chord=tip-start;
            float length=chord.magnitude;
            renderer.enabled=length>.042f;
            if(!renderer.enabled)return;
            Vector3 f=chord/length;
            var axis=Abs(Vector3.Dot(f,up))<.93f?up:side;
            var u=Vector3.Cross(axis,f).normalized;
            Vector3 bend=Bow(f,up,side,length,strain);
            float beat=Repeat(Time.time*1.27f,1);
            for(int k=0;k<Sections;k++)
            {
                float t=k/(Sections-1f);
                var center=start+chord*t+bend*(4*t*(1-t));
                var tangent=(chord+bend*(4-8*t)).normalized;
                var v=Vector3.Cross(tangent,u).normalized;
                var x=Vector3.Cross(v,tangent);
                float radius=Radius(t,length,strain,beat);
                for(int i=0;i<Sides;i++)
                {
                    Vector2 c=circle[i];
                    int j=k*Sides+i;
                    n[j]=x*c.x+v*c.y;
                    p[j]=center+n[j]*radius;
                }
            }
            var forward=Vector3.ProjectOnPlane(f,normal);
            if(forward.sqrMagnitude<.0001f)forward=Vector3.ProjectOnPlane(u,normal);
            forward.Normalize();
            var across=Vector3.Cross(normal,forward);
            // The contact target is held 0.11 units clear of the surface.
            // The lip unfurls outward while its outermost edge meets the wall.
            Vector3 contact=tip-normal*.11f;
            for(int i=0;i<Fingers;i++)
            {
                var c=circle[Sides+i];
                var ray=forward*c.x+across*c.y;
                float widthAtTip=(.33f+.169f*lobes[i])*spread;
                for(int k=0;k<Rings;k++)
                {
                    float r=k==0?0:k==1?.34f:k==2?.68f:k==3?.89f:k==4?.99f:1;
                    float depth=k==0?.211f:k==1?.14f:k==2?.062f:k==3?.077f:k==4?.042f:.006f;
                    float slope=k==0?0:k==1?.64f:k==2?.14f:k==3?0:k==4?1.1f:3.2f;
                    int j=Seat+k*Fingers+i;
                    p[j]=contact+normal*depth+ray*(widthAtTip*r);
                    n[j]=(normal+ray*slope).normalized;
                }
            }
            mesh.vertices=p;
            mesh.normals=n;
            mesh.bounds=new Bounds((start+tip)*.5f,
                new Vector3(Abs(chord.x),Abs(chord.y),Abs(chord.z))+Vector3.one*(1.6f+2*bend.magnitude));
            gel.SetColor("_Color",Color.Lerp(baseColour,bright,strain*strain));
        }
    }
}
#endif
