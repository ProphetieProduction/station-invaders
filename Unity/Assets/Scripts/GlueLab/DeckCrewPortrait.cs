using UnityEngine;
using static UnityEngine.Mathf;

namespace StationInvaders.Lab
{
    internal sealed partial class DeckCrew
    {
        SkinnedMeshRenderer portrait;
        AudioSource speech;
        readonly float[] envelope=new float[128];
        float blinkPhase,lip;
        public Transform Head=>Joint("head");
        public int JointCount=>bones.Length;

        // Rest-space landmarks measured on the two catalogue head meshes.
        // Keep the original UVs and skinning, and share the delta streams
        // between actors. The skinned weight channels remain per performer.
        void FitPortrait(int index,AudioSource voice)
        {
            if(bones.Length!=80)throw new System.IO.InvalidDataException("Expected an 80 joint flight rig");
            speech=voice;
            blinkPhase=index*1.17f;
            var mesh=portrait.sharedMesh;
            if(mesh.blendShapeCount!=0)return;
            bool male=index==1;
            var v=mesh.vertices;
            var mouth=new Vector3[v.Length];
            var blink=new Vector3[v.Length];
            var glance=new Vector3[v.Length];
            var origin=flight.rest[ids["head"]];
            for(int i=0;i<v.Length;i++)
            {
                var p=v[i]-origin;
                if(p.z<.073f || Abs(p.x)>.085f || Abs(p.y)>.14f)continue;
                float x=p.x-(male?.006f:.002f);
                float y=p.y-(male?.007f:-.024f);
                float strength=Exp(-x*x/.00125f-y*y/.00046f);
                float jaw=Clamp01(-y*95+.45f);
                mouth[i]=new Vector3(-x*.081f,.002f-jaw*.013f,.0016f)*strength;
                float lid=p.y-(male?.083f:.048f);
                float eye=Abs(x)-(male?.034f:.038f);
                float mask=Exp(-eye*eye/.00032f-lid*lid/.00015f);
                blink[i]=new Vector3(0,-lid*1.15f-.001f,.001f)*mask;
                glance[i]=new Vector3(.0038f,.0006f,.0003f)*mask;
            }
            mesh.AddBlendShapeFrame("Speech",100,mouth,null,null);
            mesh.AddBlendShapeFrame("Lids",100,blink,null,null);
            mesh.AddBlendShapeFrame("Focus",100,glance,null,null);
        }

        void Expression(float dt)
        {
            if(portrait.sharedMesh!=flight.meshes[0])return;
            float t=Time.time+blinkPhase;
            float phase=Repeat(t,3.71f);
            float lid=Exp(-Pow((phase-1.3f)*15,2));
            float jaw=0;
            if(speech && speech.isPlaying)
            {
                speech.GetOutputData(envelope,0);
                float peak=0;
                foreach(float s in envelope)peak=Max(peak,Abs(s));
                jaw=Clamp01(peak*7)*(.75f+.25f*Sin(t*27));
            }
            lip=Lerp(lip,jaw,1-Exp(-dt*24));
            portrait.SetBlendShapeWeight(0,lip*100);
            portrait.SetBlendShapeWeight(1,lid*100);
            portrait.SetBlendShapeWeight(2,Clamp(eyes.y*2+Sin(t*2.8f)*16,-92,92));
        }

        // Individual swept locks follow an asymmetric part. The edges stop
        // behind the temples, leaving the brow, headset and jaw unobstructed.
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
        internal static readonly Vector3 ReceiverCentre=new Vector3(.077f,.045f,.153f);

        void SuitHardware(int role)
        {
            var housing=new MeridianMesh();
            var alloy=new MeridianMesh();
            var thread=new MeridianMesh();
            var c=ReceiverCentre;
            var normal=new Vector3(.18f,.37f,1).normalized;
            var x=Vector3.Cross(Vector3.up,normal).normalized;
            var y=Vector3.Cross(normal,x);
            // Recessed transceiver, quarter-turn retaining clips and sewn role chevrons.
            housing.Tube(c-normal*.028f,c,.042f,.038f,40);
            alloy.Arc(c,x*.034f,y*.034f,.0026f,0,360,36,8);
            housing.Tube(c,c+normal*.009f,.029f,.022f,32);
            thread.Arc(c+normal*.009f,x*.021f,y*.021f,.002f,-70,225,28,6);
            for(int j=0;j<3;j++)
            {
                float a=j*2*PI/3;
                var p=c+.034f*(x*Cos(a)+y*Sin(a));
                alloy.Tube(p,p+normal*.005f,.004f,.003f,12);
            }
            for(int j=0;j<=role;j++)
            {
                var p=c+y*(.044f+.007f*j)-normal*.009f;
                for(int s=-1;s<=1;s+=2)thread.Tube(p,p+x*.019f*s+y*.006f,.0025f,-1,8);
            }
            var joint=Joint("spine_05");
            void Mount(MeridianMesh shape,Material mat)
            {
                var t=MeridianKit.Child(joint,"Receiver");
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=Own(shape.Build("Receiver"));
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
            Mount(housing,ink);
            Mount(alloy,trim);
            Mount(thread,band);
        }

        void Coiffure(int style,Material hair)
        {
            var strands=new MeridianMesh();
            var glints=new MeridianMesh();
            float h=style==1?.151f:.132f;
            Vector3 Crown(float a,float t)
            {
                float part=style==0?.55f:style==1?-.31f:.24f;
                float extent=1.86f-.81f*Cos(a)+.043f*Sin(5*a)+.026f*Sin(13*a);
                if(style==0)extent+=.26f*Max(0,Sin(a))*Max(0,Cos(a));
                if(style==2)extent+=.38f*Abs(Sin(a));
                float phi=extent*t;
                float twist=(1-t)*(style==0?.86f:style==1?-.21f:-.67f);
                float ridge=.0021f*Cos(a*(style==1?29:20))+.0012f*Sin(a*47);
                ridge+=.016f*(1-t)*Sin(a-part)*Sin(phi*2);
                return new Vector3(.004f+(.103f+ridge)*Sin(phi)*Sin(a+twist),
                    (style==1?.08f:.064f)+(h+ridge)*Cos(phi),
                    .016f+(.126f+ridge)*Sin(phi)*Cos(a+twist));
            }
            for(int i=0;i<96;i++)
            {
                float a=2*PI*i/96,b=2*PI*(i+1)/96;
                for(int j=0;j<13;j++)
                {
                    float s=j/13f,t=(j+1)/13f;
                    strands.Quad(Crown(a,s),Crown(b,s),Crown(b,t),Crown(a,t));
                    if(i%4==0 && j>1)glints.Tube(Crown(a,s),Crown(a,t),.0012f,.0011f,4);
                }
            }
            // Tapered locks cross the original scalp edge at the temples.
            for(int k=0;k<66;k++)
            {
                float a=k*2*PI/66;
                float length=(.008f+.016f*Abs(Sin(41*k)))*(style==1?.46f:1);
                if(style==2)length+=.083f*Max(0,-Cos(a)+.32f);
                Vector3 Lock(float t)
                {
                    float u=.22f+.78f*t;
                    float angle=a+.072f*Sin(3*t+k)*t;
                    var outward=new Vector3(Sin(angle),.18f,Cos(angle));
                    return Crown(angle,u)+outward*(.003f+.003f*Sin(t*PI))-
                        Vector3.up*length*t*t*t+Vector3.right*(style==1?.012f:-.017f)*Sin(t*PI);
                }
                for(int j=0;j<8;j++)
                    (k%5==1?glints:strands).Tube(Lock(j/8f),Lock((j+1)/8f),
                        .005f-.0006f*j,.005f-.0006f*(j+1),8,false);
            }
            if(style!=1)
            {
                for(int i=0;i<12;i++)
                {
                    float a=i*PI/6;
                    Vector3 Curl(float t)
                    {
                        float turn=a+t*(style==0?6:4);
                        float radius=(.012f+.022f*Sin(PI*t))*(1-.48f*t);
                        return new Vector3(radius*Cos(turn),.086f+radius*Sin(turn)+(style==0?-.23f*t:.069f*t),
                            -.078f-.098f*t-.035f*Sin(PI*t));
                    }
                    for(int j=0;j<14;j++)
                        (i%4==0?glints:strands).Tube(Curl(j/14f),Curl((j+1)/14f),.014f-j*.00053f,-1,7);
                }
            }
            void Attach(MeridianMesh shape,Material finish)
            {
                var t=MeridianKit.Child(Head,"Hair");
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=Own(shape.Build("Strands"));
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=finish;
            }
            Attach(strands,hair);
            var gloss=Own(new Material(hair));
            gloss.color=hair.color*1.52f;
            hair.SetFloat("_Smoothness",.14f);
            gloss.SetFloat("_Smoothness",.41f);
            Attach(glints,gloss);
        }
#endif
    }
}
