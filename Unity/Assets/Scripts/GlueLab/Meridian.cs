#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using StationInvaders.BioRefuge;
using static UnityEngine.Mathf;
using static StationInvaders.Lab.MeridianKit;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        MeridianKit kit;
        Transform wheel, gate, seed, glider, scarab, buoy, skiff;
        Transform[] grain=new Transform[3];
        Material aurora;
        readonly Color ivory=Colour("FFE4AB"),aqua=Colour("86F9F1");
        void Slab(string key,Vector3 p,Vector3 size,bool solid=false)
        {
            kit[key].Box(p,size);
            if(solid)kit.Solid(p,size,"Grip • "+key);
        }
        Transform Warm(Vector3 p,float r)
        {
            var t=Child(kit.root,"Live biomass");
            t.localPosition=p;
            var life=t.gameObject.AddComponent<BioRefugeSource>();
            life.Configure(BioRefugeKind.Greenhouse);
            life.Radius=r;
            return t;
        }
        void Meridian()
        {
            kit=new MeridianKit(bay.transform,surface);
            // Replace the two sealed end caps of the original rehearsal module.
            foreach(Transform t in bay.transform)
                if(t.localPosition.z>11.6f && t.name is "Pressure cap" or "Seal" or "Cap stripe" or "Hatch" or "Lock" or "Grip" or "Catch" ||
                   t.name.Contains("TERMINUS")) t.gameObject.SetActive(false);
            foreach(var r in bay.GetComponentsInChildren<MeshRenderer>())
                if(r.name.Contains("Hull_Caps")||r.name.Contains("CapLiner")||r.name.Contains("Caps_Service")||
                   r.name.Contains("EVA_Ports")||r.name.Contains("Port_Trunk")||r.name.Contains("Dock_Tender"))r.enabled=false;
            aurora=kit.Own(new Material(Resources.Load<Shader>("Meridian/MorningStar")));
            aurora.mainTexture=Resources.Load<Texture2D>("Meridian/Venus");
            bay.sky=aurora;
            view.farClipPlane=325*U;
            Passage();
            Promenade();
            Wheel(Application.isMobilePlatform);
            Observatory();
            Atrium();
            Glasshouse();
            Orchard();
            Instruments();
        }
        void Passage()
        {
            // Back plate and the lock between the pressure compartments.
            for(int j=-3;j<=3;j++)
                for(int i=0;i<6;i++)
                    Slab("tile",new Vector3(2*j,1+2*i,-12.1f),new Vector3(1.992f,1.99f,.21f));
            for(int s=-1;s<=1;s+=2)
            {
                Slab("ink",new Vector3(s*9.24f,10,12),new Vector3(13.48f,20,.15f));
                for(int i=0;i<7;i++)for(int j=0;j<9;j++)
                    Slab(i==1?"tile":"dark",new Vector3(s*(3.45f+1.9f*i),1+j*2,12.095f),new Vector3(1.89f,1.98f,.084f));
                Slab("porcelain",new Vector3(s*2.69f,1.66f,12),new Vector3(.38f,3.32f,.66f));
                Slab("sun",new Vector3(s*2.72f,1.62f,12.345f),new Vector3(.033f,2.98f,.033f));
                Slab("sun",new Vector3(s*2.72f,1.62f,11.65f),new Vector3(.033f,2.98f,.033f));
            }
            Slab("ink",new Vector3(0,11.61f,12),new Vector3(5,16.82f,.43f));
            Slab("gold",new Vector3(0,3.25f,12),new Vector3(5,.11f,.68f));
            kit.Sign("01    /    HALDEN     •     LAB",new Vector3(0,3.87f,12.25f),.335f,ivory,180);
            kit.Sign("07    /    GREENHOUSE   •   MERIDIAN",new Vector3(0,3.69f,11.73f),.34f,aqua);
            for(int i=0;i<4;i++)
            {
                Vector3 p=Z*(12.23f)+Y*9;
                kit[i%2==0?"gold":"sun"].Arc(p,X*(2.1f+.4f*i),Y*(2.1f+.4f*i),.044f,30*i,310+10*i,72);
            }
            kit.Sign("T   /   49",new Vector3(0,9,12.4f),1.1f,ivory,180);
            // Running lights on the lab side identify the way back to the garden.
            for(int i=0;i<12;i++)
            {
                float z=-11+2*i;
                for(int s=-1;s<=1;s+=2)
                {
                    var o=new Vector3(1.45f*s,.002f,z);
                    kit["gold"].Box(o,new Vector3(.037f,.003f,1.975f));
                    kit["ice"].Box(o+X*.07f*s,new Vector3(.032f,.004f,.23f));
                }
                kit["gold"].Arc(new Vector3(0,4.07f,z),X*6.89f,Y*7.63f,.062f,0,180,32);
                kit["sun"].Arc(new Vector3(0,4.07f,z),X*6.79f,Y*7.54f,.019f,8,172,32);
            }
            kit.Bake("Transfer • 01 07");
        }
        // The crew can only see the counterwheel from the -Z side of the glass.
        // Keep depth on the rim and spokes, and put the window pattern on its face.
        void DistantWheel()
        {
            var ink=kit["ink"];
            var steel=kit["steel"];
            void Panel(string finish,Vector3 center,Vector3 radial,Vector3 tangent)
            {
                kit[finish].Quad(center-radial-tangent,center-radial+tangent,
                    center+radial+tangent,center+radial-tangent);
            }
            void Stripe(string finish,Vector3 center,float radius,float width,int steps=64)
            {
                var last=X;
                for(int i=1;i<=steps;i++)
                {
                    var next=i==steps?X:Quaternion.AngleAxis(i*360f/steps,Z)*X;
                    kit[finish].Quad(center+last*(radius-width),center+next*(radius-width),
                        center+next*(radius+width),center+last*(radius+width));
                    last=next;
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                var p=Z*s*6f;
                steel.Arc(p,53*X,53*Y,.6f,0,360,96);
                Stripe("sun",p,54,.13f);
                Stripe("gold",p+Z*(s*.8f),59.37f,.21f);
                for(int j=0;j<6;j++)
                {
                    var u=Quaternion.AngleAxis(60*j,Z)*X;
                    ink.Tube(u*5+Z*s*11,u*55+p,1.45f,.73f,8,false);
                    steel.Tube(u*6+Z*s*13,u*55+p,.43f,-1,6,false);
                    kit["ice"].Tube(u*14+Z*s*11,u*53+p,.136f,-1,6,false);
                }
            }
            Stripe("ink",-Z*6,57,1.77f,48);
            for(int j=0;j<96;j++)
            {
                var rot=Quaternion.AngleAxis(j*3.75f,Z);
                var r=rot*X;var tangent=rot*Y;
                var p=r*57;
                kit[j%12<2?"lacquer":"shell"].Box(p-Z*.675f,new Vector3(5.4f,3.56f,12.05f),rot);
                Panel("ink",p-Z*6.72f,r*1.8f,tangent*1.705f);
                for(int f=-1;f<=1;f++)
                    Panel((j*3+f)%7==0?"ink":"lamp",p-Z*6.845f+r*(1.02f*f),r*.16f,tangent*1.35f);
                kit[j%2==0?"steel":"ink"].Box(p+r*2.94f,new Vector3(.8f,2.97f,8.86f),rot);
                if(j%4!=0)continue;
                ink.Tube(p-Z*8,p+Z*8,.71f,-1,6);
                kit["porcelain"].Tube(p-Z*7.54f,p-Z*9,.69f,1.1f,8);
                Panel("sun",p-Z*9.2f,r*.3f,tangent*.3f);
                ink.Tube(r*52-Z*5,r*60+tangent*4+Z*5,.31f,-1,6);
            }
            for(int i=0;i<13;i++)
            {
                float radius=6+Sin(i*.65f)*1.6f;
                var p=Z*(i*3-20);
                ink.Tube(p,p+Z*3,radius,-1,16);
                kit[i%2==0?"gold":"porcelain"].Tube(p-Z*.25f,p+Z*.25f,radius+.5f,-1,16,false);
            }
        }
        void DetailedWheel()
        {
            var d=kit["ink"];var m=kit["steel"];var w=kit["porcelain"];
            for(int s=-1;s<=1;s+=2)
            {
                var p=Z*s*6f;
                d.Arc(p,57*X,57*Y,1.77f,0,360,144);
                m.Arc(p,53*X,53*Y,.6f,0,360,144);
                kit["sun"].Arc(p,54*X,54*Y,.13f,0,360,144);
                kit["gold"].Arc(p,59.37f*X,59.37f*Y,.21f,0,360,144);
                for(int j=0;j<6;j++)
                {
                    var u=Quaternion.AngleAxis(60*j,Z)*X;
                    d.Tube(u*5+Z*s*11,u*55+p,1.45f,.73f,10);
                    m.Tube(u*6+Z*s*13,u*55+p,.43f);
                    kit["ice"].Tube(u*14+Z*s*11,u*53+p,.136f);
                }
            }
            for(int j=0;j<96;j++)
            {
                var rot=Quaternion.AngleAxis(j*3.75f,Z);
                var r=rot*X;var tangent=rot*Y;
                var p=r*57;
                kit[j%12<2?"lacquer":"shell"].Box(p,new Vector3(5.4f,3.56f,10.7f),rot);
                d.Box(p-Z*6,new Vector3(3.6f,3.41f,1.4f),rot);
                for(int f=-1;f<=1;f++)
                    kit[(j*3+f)%7==0?"ink":"lamp"].Box(p-Z*6.75f+r*(1.02f*f),new Vector3(.32f,2.7f,.19f),rot);
                for(int k=-1;k<=1;k++)
                    kit[j%2==0?"steel":"ink"].Box(p+Z*(k*3)+r*2.94f,new Vector3(.8f,2.97f,2.86f),rot);
                if(j%4==0)
                {
                    d.Tube(p-Z*8,p+Z*8,.71f);
                    w.Tube(p-Z*7.54f,p-Z*9,.69f,1.1f);
                    kit["sun"].Orb(p-Z*9.2f,.3f*Vector3.one);
                    d.Tube(r*52-Z*5,r*60+tangent*4+Z*5,.31f);
                }
            }
            for(int i=0;i<13;i++)
            {
                float radius=6+Sin(i*.65f)*1.6f;
                d.Tube(Z*(i*3-20),Z*(i*3-17),radius,-1,32);
                kit[i%2==0?"gold":"porcelain"].Arc(Z*(i*3-20),radius*X,radius*Y,.5f);
            }
        }
        void Wheel(bool distant=false)
        {
            // The sister wheel and its axial transfer spine, seen through the end glass.
            wheel=Child(kit.root,"Counterwheel");
            wheel.localPosition=new Vector3(-44,33,134);
            if(distant)DistantWheel();
            else DetailedWheel();
            kit.Bake("Sister ship",wheel);
            // Axial sail trusses and solar collectors, separated in depth.
            for(int s=-1;s<=1;s+=2)
            {
                var root=new Vector3(38*s,4,26);
                kit["ink"].Tube(root-Y*19,root+Y*63,1.45f);
                for(int i=0;i<10;i++)
                {
                    var p=root+Y*(i*6-12);
                    kit["porcelain"].Arc(p,X*1.58f,Z*1.58f,.26f);
                    for(int a=-1;a<=1;a+=2)
                    {
                        var start=p+Z*2*a;
                        kit["gold"].Beam(p,p+Z*23*a,.3f,.29f);
                        for(int n=0;n<5;n++)
                            kit["dark"].Box(start+Z*a*(1.91f+4*n),new Vector3(.28f,5.73f,3.95f),Quaternion.Euler(0,0,-14*s));
                    }
                }
            }
            kit.Bake("Power field");
        }
        void Atrium()
        {
            var ink=kit["ink"];var gold=kit["gold"];var light=kit["lamp"];
            // Deck surface and its reflection have a separate render layer.
            for(int s=-1;s<=1;s+=2)
            {
                Slab("copper",new Vector3(1.21f*s,.001f,30),new Vector3(.19f,.002f,36));
                Slab("gold",new Vector3(1.35f*s,.001f,30),new Vector3(.035f,.002f,36));
                for(int i=0;i<36;i++)
                {
                    Slab(i%4==0?"sun":"steel",new Vector3(1.21f*s,.003f,12.5f+i),new Vector3(.11f,.003f,.46f));
                    kit["ink"].Box(new Vector3(s*16,1,12.5f+i),new Vector3(.15f,2,1));
                }
                for(int tier=0;tier<3;tier++)
                {
                    float height=4.2f+tier*4.45f;
                    float edge=10.25f+tier*1.58f;
                    var p=new Vector3(s*(edge+16)/2,height-.17f,30);
                    Slab("ink",p,new Vector3(16-edge,.34f,36),true);
                    for(int j=0;j<18;j++)
                    {
                        var o=new Vector3(s*edge,height,13+j*2);
                        kit["shell"].Box(o-Y*.12f,new Vector3(.24f,.27f,1.966f));
                        kit[j%3==0?"sun":"lamp"].Box(o-X*s*.14f-Y*.17f,new Vector3(.07f,.038f,1.76f));
                        kit["steel"].Tube(o+X*s*.08f,o+X*s*.08f+Y,.035f);
                        if(j%2==0)
                        {
                            kit["steel"].Beam(o-Y*.27f,o+X*s*1.6f-Y*1.4f,.126f,.16f);
                            kit["ink"].Beam(o+X*s*1.6f-Y*1.4f,o+X*s*1.6f-Y*.19f,.22f,.22f);
                        }
                        if(j%4!=2)
                        {
                            var entry=o+s*X*(15.55f-edge);
                            kit["shell"].Box(entry+Y*1.56f,new Vector3(.79f,3.1f,1.973f));
                            kit["night"].Box(entry+Y*1.5f-s*X*.41f,new Vector3(.1f,1.45f,1.63f));
                            for(int k=-1;k<=1;k++)kit[(j+tier+k)%4==0?"steel":j%3==2?"ice":"sun"].Box(
                                entry+Y*(1.5f+k*.36f)-s*X*.49f,new Vector3(.038f,.24f,1.43f));
                        }
                    }
                    for(int k=0;k<2;k++)
                    {
                        var o=new Vector3(s*(edge+.08f),height+.48f+.52f*k,12);
                        kit[k==1?"gold":"steel"].Tube(o,o+36*Z,.039f);
                    }
                }
            }
            kit.Bake("Residential terraces");
            for(int i=0;i<=6;i++)
            {
                float z=12+i*6;
                var p=Z*z+Y*3;
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 a=p+X*s*15.94f;
                    kit["ink"].Tube(a-3*Y,a+16*Y,.39f);
                    for(int j=0;j<3;j++)
                    {
                        var c=a+Y*(j*4.4f);
                        kit["copper"].Tube(c,c+Y*1.15f,.43f);
                    }
                    kit["ink"].Tube(new Vector3(s*10.75f,.08f,z),new Vector3(15.8f*s,16,z),.218f);
                }
                for(int h=-1;h<=1;h+=2)
                {
                    kit["porcelain"].Arc(p+Z*h*.23f,X*15.9f,Y*17,.185f,0,180);
                    kit["ink"].Arc(p+Z*h*.23f,X*15.2f,Y*16.22f,.145f,0,180);
                    kit[i%2==0?"sun":"lamp"].Arc(p+Z*h*.228f,X*15.04f,Y*16.063f,.045f,8,172);
                }
                for(int j=0;j<42;j++)
                {
                    float a=j*PI/42,b=(j+1)*PI/42;
                    Vector3 k=p+X*(15.9f*Cos(a))+Y*17*Sin(a);
                    Vector3 n=p+X*(15.2f*Cos(b))+Y*16.22f*Sin(b);
                    kit["gold"].Tube(k-Z*.23f,n+Z*.23f,.053f,-1,7,false);
                    if(i<6 && j%3==0)kit["steel"].Tube(k,k+Z*6,.062f);
                }
                kit.Bake("Rib "+i);
            }
            // The rose window floats above the surgical iris.
            for(int s=-1;s<=1;s+=2)
                for(int j=0;j<6;j++)
                {
                    var b=new Vector3(s*(1.33f+2.66f*j),0,48);
                    kit["steel"].Beam(b,b+Y*19,.103f,.13f);
                }
            for(int i=0;i<4;i++)
            {
                var o=new Vector3(0,8.7f,47.88f);
                float r=6.58f+.34f*i;
                kit[i%2==0?"gold":"ink"].Arc(o,X*r,Y*r,.084f,0,360,96);
                if(i==0)kit["lamp"].Arc(o,X*(r-.135f),Y*(r-.135f),.035f,0,360,96);
                if(i==1)for(int m=0;m<72;m++)
                {
                    var v=Quaternion.AngleAxis(m*5,Z)*Y;
                    kit[m%6==0?"lamp":"steel"].Tube(o+v*6.72f,o+v*7.51f,m%6==0?.058f:.027f);
                }
            }
            kit.Bake("Solar clock");
        }

        int botany;
        void Garden(Vector3 p,float r,float height,bool cover=true)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if(Abs(p.y)<.001f)groundBeds.Add((p,r));
#endif
            if(cover)Warm(p+Y*.53f,2.55f);
            kit["night"].Tube(p,p+Y*.42f,r,r*.95f,32);
            kit["porcelain"].Tube(p+Y*.09f,p+Y*.33f,r*1.015f,r*1.045f,32);
            kit["mint"].Arc(p+Y*.38f,X*r,Z*r,.017f,0,360,32);
            kit["gold"].Arc(p+Y*.45f,X*r,Z*r,.038f,0,360,32);
            if(r>.48f)kit.Solid(p+Y*.21f,new Vector3(r*1.52f,.42f,r*1.52f),"Planter");
            PlantBed(p,r,height,botany++);
        }
        void Orchard()
        {
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<5;i++)
                {
                    var o=new Vector3(side*9,0,16+i*7.28f);
                    Garden(o,1.14f,i%2==0?4:2.97f);
                    var tip=o+Y*(8.2f+Sin(37*i));
                    for(int j=0;j<3;j++)
                    {
                        var c=Quaternion.AngleAxis(j*120,Y)*X*.55f;
                        kit["gold"].Tube(tip+c,tip+c+Y*9,.026f);
                    }
                    Garden(tip,.86f,2.1f);
#if UNITY_ANDROID && !UNITY_EDITOR
                    // Split at the nursery seal (Z 34). Preserve each plant and
                    // its growth order, but let Unity cull the two sides separately.
                    if(i==2)kit.Bake("Conservatory bromeliads "+side);
#endif
                }
                kit.Bake("Bromeliads "+side);
                // A suspended Venusian crown, ribbed seed cases and trailing roots.
                for(int i=0;i<3;i++)
                {
                    var center=new Vector3(6.4f*side,11.2f+i*.56f,19+10*i);
                    for(int j=0;j<5;j++)
                    {
                        var root=center+Quaternion.AngleAxis(j*72,Y)*X;
                        var top=root+Y*5.75f;
                        kit["copper"].Tube(root,top,.061f);
                        kit["lamp"].Orb(top-Y*.45f,new Vector3(.128f,.31f,.128f));
                    }
                    kit["ink"].Tube(center-Y*.65f,center,.62f,1.85f,48);
                    kit["gold"].Arc(center,X*1.86f,Z*1.86f,.13f);
                    kit["sun"].Arc(center-Y*.23f,X*1.52f,Z*1.52f,.067f);
                    for(int j=0;j<15;j++)
                    {
                        var r=Quaternion.AngleAxis(24*j,Y)*X;
                        if(j%5==0)Fit("Fern_Cluster",center+r*.94f,1.94f+Sin(j*72),24*j);
                        var p=center+r*1.78f;
                        for(int k=0;k<9;k++)
                        {
                            var q=p-Y*(.19f+.05f*Cos(j*13))+r*Cos(k*.68f+j*3)*.125f;
                            kit["leaf"].Tube(p,q,.026f,-1,5,false);
                            if(k%2==0)kit[k==8?"mint":"jade"].Orb(q,new Vector3(.087f,.135f,.087f),7,4);
                            p=q;
                        }
                    }
                    Warm(center,2.9f);
#if UNITY_ANDROID && !UNITY_EDITOR
                    if(i==1)kit.Bake("Conservatory crowns "+side);
#endif
                }
                kit.Bake("Hanging gardens");
            }
            Garden(new Vector3(-1.7f,0,14.53f),.58f,.96f);
            Garden(new Vector3(.28f,0,23.35f),.52f,1.69f);
            Garden(new Vector3(2.5f,0,19),.73f,2.2f);
            Garden(new Vector3(-3.6f,0,25.45f),.62f,1.4f);
            Garden(new Vector3(1.75f,0,29.7f),.67f,1.37f);
            // Keep the return path through the seal inside the west planter's
            // field. A visitor can stop here and watch Noor finish her round.
            Garden(new Vector3(-1.94f,0,33),.56f,.99f);
            Garden(new Vector3(2.32f,0,38.7f),.71f,2.46f);
            Garden(new Vector3(-2.35f,0,43.8f),.89f,3.36f);
#if UNITY_ANDROID && !UNITY_EDITOR
            // One opaque batch per side of the pressure lock. The small Halden
            // planter must not keep the entire garden in the forward view.
            kit.Bake("Conservatory oxygen beds");
#endif
            Garden(new Vector3(-2.27f,0,8.75f),.39f,.97f);
            kit.Bake("Oxygen beds");
            for(int side=-1;side<=1;side+=2)
            {
                var p=new Vector3(6.4f*side,0,44);
                Fit("Shrub",p+Z*1.6f,3.1f,side*35);
                Garden(p,1.26f,8.4f);
            }
            kit.Bake("Seed bank");
        }

        void Medallion(Vector3 p,string material,float radius)
        {
            if(p!=Berth)kit["landing"].Tube(p,p+Y*.001f,radius,-1,48);
            for(int i=0;i<3;i++)
            {
                float r=radius*(.96f-.14f*i);
                kit[i==1?"gold":material].Arc(p+Y*.002f,X*r,Z*r,radius*.0023f,0,360,48);
            }
            for(int i=0;i<16;i++)
            {
                Vector3 u=Quaternion.AngleAxis(22.5f*i,Y)*Z;
                kit[material].Tube(p+u*.51f*radius+Y*.002f,p+u*.65f*radius+Y*.002f,.002f);
            }
        }

        void Shrine(Vector3 p,string key,string label)
        {
            Medallion(p,key,1.08f);
            var top=p+Y*1.13f+Z*.5f;
            for(int i=0;i<3;i++)
            {
                float r=.74f+.118f*i;
                kit[i==1?"gold":"porcelain"].Arc(top+Z*.11f*i,X*r,Y*r,.054f,0,360,48);
            }
            kit[key].Arc(top-Z*.022f,X*.683f,Y*.683f,.022f,0,360,48);
            for(int s=-1;s<=1;s+=2)
            {
                var a=p+X*s*.81f+Z*.57f;
                kit["ink"].Tube(a,a+Y*1.57f,.147f,.093f);
                kit["gold"].Tube(a+Y*.51f,a+Y*.88f,.135f);
                kit[key].Orb(a+Y*1.58f,.101f*Vector3.one);
            }
            kit.Sign(label,top+Y*1.19f,.162f,ivory);
            kit["night"].Box(top+Y*1.19f+Z*.03f,new Vector3(2.43f,.32f,.052f));
        }
        void Instruments()
        {
            Medallion(Berth,"sun",.94f);
            Medallion(Coil,"ice",.94f);
            Medallion(Thermal,"violet",1.37f);
            Medallion(Lock,"gold",1.21f);
            Medallion(ReturnPort,"mint",1.17f);
            Shrine(Brine,"ice","01   /   BRINE");
            Shrine(Aster,"violet","02   /   ASTER");
            Shrine(Nursery,"sun","03   /   SEED VAULT");
            for(int j=0;j<3;j++)
            {
                var q=Coil+Z*(.5f+j*.135f);
                kit["gold"].Arc(q+Y*.83f,X*(.68f-j*.1f),Y*.79f,.04f);
                kit["ice"].Orb(q+Y*(1.6f-.19f*j),.093f*Vector3.one);
            }
            var label=Coil+Y*1.88f+Z*.56f;
            Slab("night",label,new Vector3(1.45f,.31f,.061f));
            kit.Sign("01    /    NaCl",label-Z*.05f,.133f,ivory);
            Warm(Coil,1.72f);Warm(Brine,2.52f);Warm(Aster,2.3f);Warm(Thermal,2.01f);
            Warm(ReturnPort,1.87f);
            Warm(Berth,1.52f);
            Warm(Nursery,1.88f);
            for(int i=0;i<3;i++)
            {
                Vector3 p=new Vector3(5.25f,1.25f+i*1.27f,26.28f+i*1.19f);
                Slab("ink",p-Y*.136f,new Vector3(2.9f,.272f,1.09f),true);
                Slab("gold",p-Z*.55f-Y*.06f,new Vector3(2.88f,.11f,.048f));
                Slab("violet",p-Z*.58f-Y*.04f,new Vector3(2.21f,.028f,.037f));
                for(int s=-1;s<=1;s+=2)
                    kit["steel"].Tube(p+s*1.22f*X-Y*.27f,p+s*1.22f*X+Y*(15-p.y),.043f);
            }
            Slab("shell",new Vector3(6.9f,3.67f,30.4f),new Vector3(7,.24f,2.52f),true);
            Slab("ink",new Vector3(6.9f,3.47f,30.4f),new Vector3(6.77f,.18f,2.45f));
            Garden(new Vector3(8.7f,3.79f,30.69f),.57f,1.5f);
            Slab("dark",new Vector3(4.2f,1.78f,31.2f),new Vector3(.84f,3.56f,.62f),true);
            // Lateral microchannels. Under the baffle, over the rack or between the fins.
            for(int i=0;i<4;i++)
            {
                float z=22.7f+2.16f*i;
                float x=i%2==0?-10.86f:-13.96f;
                var p=new Vector3(x,1.28f,z);
                Slab("tile",p,new Vector3(4.04f,2.56f,.38f),true);
                for(int k=-6;k<=6;k++)
                {
                    var a=p+X*(k*.29f)-Y*1.24f;
                    kit["copper"].Tube(a,a+Y*2.47f,.055f);
                    kit["mint"].Orb(a+Y*2.45f,.063f*Vector3.one,8,5);
                }
            }
            kit.Bake("Core samples");
            // Quarantine bulkhead. Transparent upper pressure skin with load-bearing ribs.
            for(int s=-1;s<=1;s+=2)
            {
                var p=new Vector3(9.15f*s,2.1f,34);
                Slab("dark",p,new Vector3(13.7f,4.2f,.39f),true);
                for(int j=0;j<7;j++)
                {
                    var panel=new Vector3((3.29f+1.95f*j)*s,2,34);
                    kit["steel"].Box(panel,new Vector3(1.87f,3.68f,.443f));
                    kit["night"].Box(panel,new Vector3(1.72f,3.45f,.465f));
                    for(int k=0;k<8;k++)
                    {
                        var t=panel+Y*(k*.418f-1.43f);
                        kit[j%2==0?"shell":"tile"].Box(t,new Vector3(1.58f,.39f,.48f));
                        kit[j%3==0?"sun":"ice"].Box(t+X*.57f,new Vector3(.135f,.047f,.486f));
                    }
                    kit["steel"].Beam(panel+2*Y,panel+Y*18,.12f,.12f);
                }
                Slab("gold",new Vector3(2.46f*s,2.1f,34),new Vector3(.315f,4.2f,.63f));
            }
            Slab("ink",new Vector3(0,4.27f,34),new Vector3(32,.27f,.62f));
            kit.Solid(new Vector3(0,12.1f,34),new Vector3(32,15.8f,.21f),"Glass shield");
            kit.Sign("S E E D    /    V A U L T",new Vector3(0,4.86f,33.61f),.44f,ivory);
            Slab("ink",new Vector3(0,4.91f,34),new Vector3(7.45f,1,.53f));
            for(int k=0;k<6;k++)
                kit["gold"].Arc(new Vector3(0,5.21f,34),X*(3.5f+.21f*k),Y*(3.5f+.21f*k),.053f,0,180,42);
            kit.Bake("Pressure wall");
            // A continuous pressure window closes the roof route to the nursery.
            kit.Solid(new Vector3(0,12.1f,34),new Vector3(32,15.82f,.12f),"Vault glazing");
            for(int k=-7;k<=7;k++)
            {
                var p=new Vector3(k*2.12f,4.2f,34);
                kit["steel"].Tube(p,p+Y*15.79f,.021f);
                for(int i=0;i<6;i++)
                {
                    var pin=p+Y*(.48f+i*2.82f);
                    kit["gold"].Orb(pin,Vector3.one*.065f,8,6);
                    kit["steel"].Tube(pin,pin+X*2.12f,.011f,-1,5);
                }
            }
            kit.Bake("Glass curtain");
            gate=kit.Solid(new Vector3(0,2.1f,34),new Vector3(4.6f,4.2f,.4f),"Harmonic seal");
            Slab("tile",Vector3.zero,new Vector3(4.6f,4.2f,.4f));
            for(int i=0;i<8;i++)
                kit[i%2==0?"ink":"gold"].Arc(-Z*.225f,X*(.61f+.14f*i),Y*(.61f+.14f*i),.071f,0,360,64);
            for(int i=0;i<3;i++)
                kit[i==0?"ice":"violet"].Orb(new Vector3((i-1)*.31f,0,-.23f),new Vector3(.12f,.12f,.043f));
            kit.Bake("Resonator",gate);
            LifeForms();
        }
    }
}
#endif
