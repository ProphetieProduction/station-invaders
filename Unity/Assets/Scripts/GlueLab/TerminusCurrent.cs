#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        Transform faultSymbol,discharge,chargeDial,railFault,groundGlow,loopTrace;
        readonly Transform[] rescueBanks=new Transform[3];
        readonly Renderer[] sockets=new Renderer[3];
        Light ionLight,rescueLight;
        Vector3 arcTarget;

        void BuildPower()
        {
            var root=bay.transform;
            var board=MeridianKit.Child(root,"Service rail");
            board.localPosition=Generator;
            var baseMesh=new MeridianMesh();
            baseMesh.Tube(Y*.001f,Y*.004f,.125f,-1,36);
            var ring=new MeridianMesh();
            for(int i=0;i<12;i++)
                ring.Arc(Y*.006f,X*.112f,Z*.112f,.003f,30*i,30*i+22,6,4);
            var dial=NewGlyph(board,"Capacitor",new Color(.42f,.91f,1));
            dial.sharedMesh=Glyph(Mark.Bolt);
            chargeDial=dial.transform;
            chargeDial.localPosition=Y*.007f;
            chargeDial.localRotation=Quaternion.Euler(90,0,90);
            kit.Mount(board,"ice",ring);

            // A pair of round ferrules and a fork/ring silhouette show the
            // required tools. Closing each gap lights a continuous return path.
            for(int i=0;i<3;i++)
            {
                var at=(i==2?Shunt:Coupler(7*i))-Generator;
                at.y=.004f;
                var contact=new MeridianMesh();
                if(i==2)
                {
                    contact.Arc(at-X*.09f,X*.033f,Z*.033f,.004f,0,360,20,5);
                    contact.Arc(at+X*.09f,X*.044f,Z*.044f,.004f,46,314,20,5);
                    foreach(int s in new[]{-1,1})
                        contact.Beam(at-X*.064f+Z*s*.021f,at+X*.055f+Z*s*.021f,.005f,.004f);
                }
                else contact.Arc(at,X*.044f,Z*.044f,.004f,0,360,20,5);
                sockets[i]=kit.Mount(board,"sun",contact).GetComponent<Renderer>();
            }
            var trace=new MeridianMesh();
            void Line(Vector3 from,Vector3 to)
            {
                from-=Generator;to-=Generator;
                from.y=to.y=.002f;
                baseMesh.Beam(from,to,.018f,.003f);
                trace.Beam(from+Y*.002f,to+Y*.002f,.004f,.002f);
            }
            var elbow=BenchPoint(-.54f,0,.535f);
            Line(Generator+X*.124f,Coupler(0)-X*.044f);
            Line(Coupler(0)+X*.044f,Coupler(7)-X*.044f);
            Line(Coupler(7)+X*.044f,elbow);
            Line(elbow,Shunt-Z*.052f);
            Line(Shunt+X*.13f,Shunt+X*.205f);
            Line(Shunt+X*.205f,Shunt+X*.205f+Z*.18f);
            kit.Mount(board,"night",baseMesh);
            loopTrace=kit.Mount(board,"mint",trace);

            // Branches share a local +Z axis, allowing a real binocular arc
            // from the moving membrane to the contact, without a screen flash.
            var fork=new MeridianMesh();
            for(int k=0;k<4;k++)
            {
                var last=Vector3.zero;
                for(int j=1;j<=14;j++)
                {
                    float t=j/14f;
                    float width=Mathf.Sin(t*Mathf.PI);
                    var next=Z*t+width*(Y*(.012f+.012f*k+.011f*Mathf.Sin(j*13.8f+k))+
                        X*(.007f*(k-2)+.012f*Mathf.Cos(j*7.8f+4*k)));
                    fork.Tube(last,next,k==0?.0026f:.0012f,-1,5);
                    if(j==5 || j==9)fork.Tube(next,next+X*(k%2==1?.032f:-.032f)+Z*.11f,.0013f,.0002f,5);
                    last=next;
                }
            }
            discharge=kit.Mount(root,"ice",fork);
            var pool=new MeridianMesh();
            pool.Quad(-X-Z,-X+Z,X+Z,X-Z);
            groundGlow=Glow(pool,new Color(.09f,.72f,1));
            ionLight=TaskLight(root,Vector3.zero,new Color(.13f,.64f,1),.64f);
            rescueLight=TaskLight(root,Generator+X*.94f+Y*.67f-Z*.52f,new Color(1,.085f,.023f),2.9f);
            railFault=kit.Beacon(bay.cleaners[0],"Isolated rail",false);
            railFault.GetComponent<Renderer>().sharedMaterial=kit.Mat("danger");
            railFault.localPosition=Y*.015f;
            var alarm=NewGlyph(bay.cleaners[0],"Breaker",new Color(1,.45f,.16f));
            alarm.sharedMesh=Glyph(Mark.Bolt,true);
            faultSymbol=alarm.transform;
            faultSymbol.localPosition=Y*.52f;
            for(int bank=0;bank<3;bank++)
            {
                var lamps=new MeridianMesh();
                var pools=new MeridianMesh();
                for(int j=0;j<8;j++)
                {
                    float z=-11.5f+bank*8+j;
                    foreach(int side in new[]{-1,1})
                    {
                        var p=new Vector3(side*1.98f,.004f,z);
                        lamps.Box(p,new Vector3(.037f,.006f,.48f));
                        pools.Quad(p-X*.57f-Z*.85f,p-X*.57f+Z*.85f,p+X*.57f+Z*.85f,p+X*.57f-Z*.85f);
                        lamps.Box(new Vector3(side*4.74f,3.91f,z),new Vector3(.054f,.064f,.79f));
                    }
                    lamps.Box(new Vector3(6.96f,.96f,z),new Vector3(.054f,.04f,.84f));
                }
                var group=rescueBanks[bank]=kit.Mount(root,"danger",lamps);
                Glow(pools,new Color(.94f,.155f,.061f)).SetParent(group,false);
                group.gameObject.SetActive(false);
            }
        }

        void ShowPower()
        {
            float dark=Outage;
            float age=elapsed-arcAt;
            float wave=reducedMotion?.6f:.5f+.5f*Mathf.Cos(3.2f*elapsed);
            float surge=1-Ease(.08f,.65f,age);
            float power=Mathf.Max(chemistry.Charge01,surge);
            skin.SetVector("_Current",new Vector4(power,dark,reducedMotion?0:elapsed,0));
            chargeDial.localScale=Vector3.one*(.067f+.092f*power);
            for(int i=0;i<3;i++)
            {
                bool seated=i==2?bridged:wired;
                var material=kit.Mat(seated?"mint":"sun");
                if(sockets[i].sharedMaterial!=material)sockets[i].sharedMaterial=material;
            }
            loopTrace.gameObject.SetActive(ClosedLoop);
            discharge.gameObject.SetActive(surge>0);
            if(surge>0)
            {
                var origin=Here+Normal*.022f;
                var delta=arcTarget-origin;
                discharge.localPosition=origin;
                discharge.localRotation=Quaternion.LookRotation(delta,Mathf.Abs(delta.normalized.y)>.98f?X:Y);
                discharge.localScale=new Vector3(surge,surge,delta.magnitude);
            }
            float glow=Mathf.Max(power,.38f*dark);
            ionLight.transform.localPosition=Here+Normal*.067f;
            ionLight.intensity=.018f*U*U*glow;
            groundGlow.gameObject.SetActive(glow>0 && !flying);
            groundGlow.position=position+Normal*(.005f*U);
            groundGlow.rotation=Quaternion.FromToRotation(Y,Normal);
            groundGlow.localScale=Vector3.one*(.19f*glow);
            faultSymbol.gameObject.SetActive(PowerDown);
            if(PowerDown)
            {
                var ray=faultSymbol.position-view.transform.position;
                if(ray.sqrMagnitude>.001f)faultSymbol.rotation=Quaternion.LookRotation(ray,view.transform.up);
                faultSymbol.localScale=Vector3.one*Mathf.Min(.15f+.04f*wave,ray.magnitude/U*.19f);
            }
            railFault.gameObject.SetActive(PowerDown);
            railFault.localScale=Vector3.one*(.34f+.09f*wave);
            rescueLight.intensity=U*U*dark*(.52f+.47f*wave);
            for(int i=0;i<3;i++)rescueBanks[i].gameObject.SetActive(dark>.1f+.24f*i);
            if(dark>0)
            {
                softbox.color=Color.Lerp(softbox.color,new Color(.24f,.42f,.86f),dark);
                RenderSettings.ambientLight=Color.Lerp(RenderSettings.ambientLight,new Color(.024f,.034f,.083f),dark);
            }
        }
    }
}
#endif
