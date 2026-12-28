#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using static UnityEngine.Mathf;
using static StationInvaders.Lab.MeridianKit;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // An isolated stage at cloud level. The eye never rides the probe.
        // Only the opaque part of the pressure cycle changes the reference frame.
        const int CloudLayer=24;
        Transform clouds, cloudYoung, eyelids, cloudCall, cloudBody, drawRing, samplingPod, jib, piston, belt, shutter;
        readonly Transform[] feelers=new Transform[2], pads=new Transform[2], mistBands=new Transform[3];
        Material dawnSky, shutterMat;
        float lastCloud, echoFlat, startOfDance;
        bool ringCaught;
        static readonly Vector3 DawnEye=new(0,64,0);
        Transform Pearl(Transform parent,string label,Vector3 radii,Material mat,int slices=36,int rows=20)
        {
            var geometry=new MeridianMesh();
            geometry.Orb(Vector3.zero,radii,slices,rows);
            return kit.Mount(parent,label,geometry,mat);
        }

        Material Resin(string colour)
        {
            var mat=kit.Own(new Material(Resources.Load<Shader>("Meridian/Drop")));
            mat.SetColor("_Dye",Colour(colour));
            return mat;
        }

        void Birthplace()
        {
            startOfDance=Time.time;
            dawnSky=kit.Own(new Material(Resources.Load<Shader>("Meridian/Amber")));
            dawnSky.mainTexture=aurora.mainTexture;
            clouds=Child(null,"Venus • At the ceiling of the storm");
            clouds.localScale=Vector3.one*U;
            clouds.position=DawnEye*U;
            var honey=Resin("FF9228");
            var mint=Resin("31DCBE");
            cloudYoung=Child(clouds,"In my own image");
            Pearl(cloudYoung,"Amber",new Vector3(1,.93f,.94f),honey,56,38);
            eyelids=Child(cloudYoung,"Solar tide");
            eyelids.localPosition=new Vector3(0,.096f,-.843f);
            cloudCall=Child(cloudYoung,"First reply");
            cloudCall.localPosition=-Y*.208f-Z*.925f;
            kit["iris"].Arc(.04f*Y,X*.114f,Y*.079f,.022f,186,354,23,8);
            kit.Bake("Smile",cloudCall);
            for(int side=-1;side<=1;side+=2)
            {
                var e=X*(side*.389f);
                kit["iris"].Orb(e,new Vector3(.226f,.31f,.109f),34,24);
                kit["gold"].Orb(e-Y*.065f-Z*.037f,new Vector3(.185f,.218f,.089f),28,20);
                kit["night"].Orb(e+Y*.038f-Z*.065f,new Vector3(.179f,.218f,.094f),30,20);
                kit["lamp"].Orb(e-X*.064f+Y*.134f-Z*.14f,new Vector3(.065f,.078f,.032f),18,14);
                kit["ice"].Orb(e+X*.073f-Y*.061f-Z*.156f,Vector3.one*.028f);
            }
            kit.Bake("Tide pools",eyelids);
            for(int side=-1;side<=1;side+=2)
            {
                var e=X*(side*.608f)-Y*.215f-Z*.712f;
                kit["bud"].Orb(e,new Vector3(.125f,.05f,.045f),20,12);
                for(int k=0;k<3;k++)
                {
                    var a=Quaternion.AngleAxis(side*(46+k*6),Y)*-Z;
                    kit["lamp"].Orb(a*.954f+Y*(.194f-.076f*k),Vector3.one*(.035f-.007f*k));
                }
                var tip=new Vector3(.49f*side,1.054f,-.128f);
                kit["honey"].Tube(tip*.65f,tip,.122f,.025f,22);
                kit["sun"].Orb(tip,Vector3.one*.079f,18,12);
                var fin=Pearl(cloudYoung,"Catch",new Vector3(.17f,.24f,.214f),honey);
                fin.localPosition=new Vector3(.72f*side,-.53f,-.46f);
                fin.localRotation=Quaternion.Euler(24,0,42*side);
            }
            for(int i=0;i<5;i++)
            {
                var tip=Quaternion.AngleAxis(i*72,Y)*Z*.66f-Y*.732f;
                kit["honey"].Orb(tip,new Vector3(.212f,.24f,.214f),24,16);
                kit["sun"].Orb(tip-Y*.174f,Vector3.one*.091f);
            }
            kit.Bake("Finger lights",cloudYoung);

            // A pair of soft feelers mark the edge of the player's own body.
            // These stretch to the two handle lugs on the same press.
            for(int j=0;j<2;j++)
            {
                var arm=Child(clouds,"Strand");
                var ribbon=new MeridianMesh();
                ribbon.Feel(j*2-1);
                kit.Mount(arm,"Web",ribbon,mint);
                feelers[j]=arm;
                var pad=Child(clouds,"Palm");
                Pearl(pad,"Pad",new Vector3(1.16f,.76f,1),mint);
                for(int h=-1;h<=1;h++)
                {
                    var finger=Pearl(pad,"Finger",new Vector3(.40f,.34f,h==0?.66f:.52f),mint,22,14);
                    finger.localPosition=new Vector3(.59f*h,.26f,.72f);
                    finger.localRotation=Quaternion.Euler(-17,12*h,0);
                    kit["ice"].Orb(new Vector3(.56f*h,.588f,.774f),new Vector3(.139f,.068f,.16f));
                }
                kit.Bake("Lights",pad);
                pads[j]=pad;
            }
            var body=Pearl(clouds,"Edge of the membrane",new Vector3(.124f,.082f,.094f),mint,48,32);
            body.localPosition=-Y*.105f-Z*.018f;
            cloudBody=body;

            // Three winds, deliberately different depths, speeds and grain sizes.
            var rand=new System.Random(501);
            float R()=>(float)rand.NextDouble();
            var haze=kit.Own(new Material(Resources.Load<Shader>("Meridian/Halo")));
            haze.SetColor("_Tint",new Color(1.41f,1.17f,.69f));
            for(int j=0;j<3;j++)
            {
                var dust=new MeridianMesh();
                for(int i=0;i<312;i++)
                {
                    float a=R()*PI*2,r=.28f+.64f*j+R()*.5f;
                    var p=new Vector3(Sin(a)*r,(R()-.5f)*r*1.38f,Cos(a)*r);
                    var x=new Vector3(Cos(a),0,-Sin(a));
                    float size=(.002f+.009f*R()*R())*r;
                    dust.Quad(p+(-x-Y)*size,p+(x-Y)*size,p+(x+Y)*size,p+(-x+Y)*size);
                }
                mistBands[j]=kit.Mount(clouds,"Mist",dust,haze);
            }
            MakeProbe();
            foreach(var t in clouds.GetComponentsInChildren<Transform>(true))t.gameObject.layer=CloudLayer;
            shutterMat=kit.Own(new Material(Resources.Load<Shader>("Meridian/Shutter")));
            shutter=Pearl(view.transform,"Pressure cycle",Vector3.one*.46f,shutterMat,26,18);
            shutter.gameObject.layer=CloudLayer;
        }

        void MakeProbe()
        {
            samplingPod=Child(clouds,"Cloud return capsule");
            // A clear sight line to the sample between the two back rails.
            for(int i=-1;i<=1;i+=2)
            {
                var c=Y*(.072f*i);
                kit["ink"].Tube(c,c+Y*(.014f*i),.067f,.066f,54);
                kit["porcelain"].Tube(c+Y*(.012f*i),c+Y*(.027f*i),.074f,.058f,54);
                kit["gold"].Arc(c,X*.066f,Z*.066f,.0056f,0,360,64);
                kit["ice"].Arc(c+Y*(.007f*i),X*.067f,Z*.067f,.0018f,0,360,64);
                for(int j=0;j<18;j++)
                {
                    var a=Quaternion.AngleAxis(20*j,Y);
                    kit[j%3==0?"copper":"steel"].Box(c+Y*(.016f*i)+a*(Z*.068f),
                        new Vector3(.008f,.007f,.006f),a);
                }
                var anchor=new Vector3(.057f*i,0,.029f);
                kit["porcelain"].Tube(anchor-Y*.072f,anchor+Y*.072f,.0075f,.0075f,22);
                kit["gold"].Tube(anchor-Y*.055f-Z*.006f,anchor+Y*.055f-Z*.006f,.0031f);
            }
            kit["steel"].Arc(Z*.015f,X*.064f,Y*.082f,.006f,27,153,40);
            kit["steel"].Tube(Y*.053f+Z*.06f,Y*.074f+Z*.047f,.012f,.011f,28);
            kit["porcelain"].Tube(Y*.093f,Y*.127f,.043f,.024f,44);
            kit["dark"].Tube(Y*.12f,Y*.149f,.023f,.021f,36);
            kit["sun"].Arc(Y*.125f,X*.023f,Z*.023f,.0023f);
            kit["steel"].Beam(new Vector3(.031f,-.082f,0),new Vector3(.057f,-.098f,-.064f),.013f,.009f);
            kit["steel"].Beam(new Vector3(-.031f,-.082f,0),new Vector3(-.057f,-.098f,-.064f),.013f,.009f);
            kit.Bake("Sampling chamber",samplingPod);
            drawRing=Child(samplingPod,"Handle");
            drawRing.localPosition=new Vector3(0,-.098f,-.067f);
            kit["gold"].Arc(Vector3.zero,.058f*X,.027f*Y,.0054f,0,360,72,12);
            kit["ink"].Arc(Vector3.zero,.058f*X,.027f*Y,.0062f,210,330,42,14);
            for(int i=0;i<11;i++)
            {
                float a=(220+i*10)*Deg2Rad;
                kit["ice"].Orb(new Vector3(.058f*Cos(a),.027f*Sin(a),-.005f),.0023f*Vector3.one);
            }
            kit.Bake("Braided metal",drawRing);
            belt=Child(drawRing,"Leading light");
            kit["mint"].Arc(-Z*.005f,.058f*X,.027f*Y,.0024f,0,360,60);
            kit.Bake("Catch me",belt);
            for(int side=0;side<2;side++)
            {
                var arm=Child(clouds,"Actuator");
                kit["steel"].Tube(Z*.02f,Z*.96f,.025f,.022f,34);
                kit["porcelain"].Tube(Z*.08f,Z*.66f,.037f,.034f,34);
                kit["ink"].Beam(-Y*.034f+Z*.12f,-Y*.034f+Z*.6f,.018f,.008f);
                kit["gold"].Tube(Z*.66f,Z*.68f,.036f,.035f,36);
                kit["ice"].Tube(Z*.108f,Z*.116f,.038f,.038f,36);
                kit["steel"].Orb(Vector3.zero,Vector3.one*.043f,28,18);
                kit["porcelain"].Orb(Z,Vector3.one*.046f,28,18);
                kit["gold"].Arc(Z,X*.044f,Z*.045f,.0042f,0,360,48);
                kit.Bake("Elbow",arm);
                if(side==0)jib=arm;else piston=arm;
            }
        }

        void CloudDance(float t,float flat,float reach)
        {
            float now=Time.time-startOfDance;
            float dt=Time.deltaTime;
            float sucked=Ease(6.26f,8.2f,t);
            float caught=Ease(7.78f,8.42f,t);
            float pull=Ease(10.44f,12.2f,t);
            float available=Ease(8.2f,9.57f,t);
            float quiver=Sin(now*3.7f);
            float outstretched=Ease(8.4f,9.2f,t)*(1-reach);
            bool Passed(float s)=>lastCloud<s && t>=s;
            if(Passed(1.15f))sounds.Play(sounds.chirp,.38f,1.28f);
            if(Passed(4.95f))sounds.Play(sounds.stretch,.26f,.67f);
            if(Passed(6.42f))sounds.Play(sounds.swallow,.24f,.72f);
            if(Passed(7.94f))sounds.Play(sounds.chirp,.29f,1.51f);
            if(Passed(11.31f))sounds.Play(sounds.release,.15f,.58f);
            if(!ringCaught && reach>.51f){ringCaught=true;sounds.Play(sounds.grip,.41f,.79f);}
            if(echoFlat<.55f && echoFlat+dt*2.42f>=.55f && flat>.55f)sounds.Play(sounds.flatten,.23f,1.22f);
            echoFlat=MoveTowards(echoFlat,flat,dt*2.42f);
            lastCloud=t;
            for(int j=0;j<3;j++)
            {
                mistBands[j].localRotation=Quaternion.Euler(4*Sin(now*.34f),now*(1.09f+j*.77f),9*j);
                mistBands[j].localPosition=Y*(.022f*Sin(now*.57f+1.3f*j)+.04f*j);
            }

            var lower=new Vector3(.046f,.008f,.331f);
            var offer=new Vector3(.009f,.041f,.244f);
            var start=new Vector3(.45f,.82f,.68f);
            var cup=Vector3.Lerp(start,lower,Ease(4.4f,6.72f,t));
            cup=Vector3.Lerp(cup,offer,available);
            cup+=new Vector3(.067f,.21f,.33f)*pull;
            cup+=Y*.0034f*quiver;
            samplingPod.localPosition=cup;
            samplingPod.localRotation=Quaternion.Euler(-2.7f*(1-available),-16*(1-available),-12*(1-caught)+8*pull);
            var fork=new Vector3(.287f,.24f,.286f)+new Vector3(.22f,.7f,.43f)*(1-Ease(4.47f,6.78f,t))+
                new Vector3(.124f,.175f,.157f)*pull;
            void Link(Transform part,Vector3 a,Vector3 b)
            {
                part.localPosition=a;
                part.localRotation=Quaternion.LookRotation(b-a,Y);
                part.localScale=new Vector3(1,1,(b-a).magnitude);
            }
            Link(jib,cup+samplingPod.localRotation*(.134f*Y),fork);
            Link(piston,fork,new Vector3(.89f,.51f,.723f));
            var glow=1+.12f*Sin(now*6)*outstretched;
            belt.gameObject.SetActive(t>8.4f);
            belt.localScale=new Vector3(glow,glow,1);

            // The little one tries a bow, then follows the player's flattening.
            float ask=Ease(1.42f,1.85f,t)-Ease(2.01f,2.59f,t);
            float pulse=.98f+.037f*quiver;
            float squash=Max(.62f*ask,echoFlat);
            float elongate=Sin(PI*sucked);
            var home=new Vector3(-.018f+.017f*Sin(t*1.23f),.007f*quiver,.147f+.013f*Cos(t*2));
            home+=new Vector3(-.026f,.029f,.084f)*(1-Ease(0,1.4f,t));
            home.y-=squash*.014f;
            var swirl=new Vector3(.011f*Sin(t*6),.024f*Sin(t*3.4f),-.045f)*elongate;
            cloudYoung.localPosition=Vector3.Lerp(home,cup,sucked)+swirl;
            float width=1+.25f*squash-.14f*elongate;
            cloudYoung.localScale=new Vector3(width,pulse*(1-.65f*squash),width+.62f*elongate)*(.0196f+.007f*caught);
            cloudYoung.localRotation=Quaternion.Euler(-6*quiver,10*Sin(t*1.39f),8*Sin(now*2.4f)+24*elongate);
            float blink=Max(0,1-Abs(Repeat(now,3.37f)-2.35f)*8);
            eyelids.localScale=new Vector3(1,1-.96f*blink,1);
            cloudCall.localRotation=Quaternion.Euler(0,0,180*Ease(5.83f,6.35f,t)-180*pull);
            cloudBody.localScale=new Vector3(1+.23f*flat,1-.47f*flat,1);
            cloudBody.localPosition=-Y*(.105f-.014f*flat)-Z*.018f;

            for(int j=0;j<2;j++)
            {
                float side=j*2-1;
                var basePoint=new Vector3(side*.031f,-.044f,-.009f);
                var restPoint=new Vector3(side*(.057f+.014f*flat),
                    -.025f+.005f*Sin(now*2.52f+j)-.014f*flat,.09f+.005f*Sin(now*2+j));
                var lug=cup+samplingPod.localRotation*(drawRing.localPosition+new Vector3(side*.046f,-.014f,0));
                float tryCatch=.29f*outstretched*Pow(.5f+.5f*Sin(now*3.4f+j*.55f),3);
                var target=Vector3.Lerp(restPoint,lug,reach+tryCatch);
                target.z+=reach*.003f;
                float length=(target-basePoint).magnitude;
                var arm=feelers[j];
                arm.localPosition=basePoint;
                arm.localRotation=Quaternion.LookRotation(target-basePoint,Y);
                float size=.081f*Sqrt(.114f/length);
                arm.localScale=new Vector3(size,size,length);
                var tip=pads[j];
                tip.localPosition=target;
                tip.localScale=new Vector3(1+flat*.31f+reach*.44f,1-flat*.66f,1)*.0125f;
                tip.localRotation=arm.localRotation*Quaternion.Euler(-23+reach*48,side*8,-side*(17+reach*70));
            }
        }

        void ShowPrelude(float t,float squash,float reach)
        {
            if(!clouds)Birthplace();
            if(t>=12.2f && !signalBed)MakeResonance();
            bool outside=t<12.42f;
            clouds.gameObject.SetActive(outside);
            var camera=Headset?xrRoot:view.transform;
            if(outside)
            {
                if(RenderSettings.skybox!=dawnSky)RenderSettings.skybox=dawnSky;
                camera.SetPositionAndRotation(DawnEye*U,Quaternion.identity);
                if(!Headset)view.fieldOfView=69;
                view.cullingMask=1<<CloudLayer;
                CloudDance(t,squash,reach);
            }
            else
            {
                if(RenderSettings.skybox!=aurora)RenderSettings.skybox=aurora;
                ShowHandoff(Max(0,t-13));
                IntakeRide(Max(0,t-13));
                ReachAcrossGlass(Max(0,t-13));
                Quaternion q=HandoffLook*Quaternion.Euler(-4,0,0);
                if(Headset)q=Quaternion.LookRotation(Vector3.ProjectOnPlane(q*Z,Y),Y);
                else view.fieldOfView=78;
                camera.SetPositionAndRotation(HandoffEye*U,q);
                view.cullingMask=~(1<<InteriorLayer);
            }
            float f=Max(Max(1-Ease(0,.55f,t),Ease(11.17f,12.21f,t)-Ease(13,14,t)),Ease(24,25,t));
            shutter.gameObject.SetActive(f>.001f);
            shutterMat.SetFloat("_Closed",f);
        }

        void ClosePrelude()
        {
            heardAtIntake=preludeTime>=25 && signalBed;
            CloseHandoff();
            if(!clouds)return;
            if(RenderSettings.skybox==dawnSky)RenderSettings.skybox=aurora;
            if(shutter)Destroy(shutter.gameObject);
            Destroy(clouds.gameObject);
            clouds=null;
        }
    }
}
#endif
