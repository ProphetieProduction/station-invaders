#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using StationInvaders.BioRefuge;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        Transform pipSignal,finalFront,iceRing,retryMark;
        readonly Transform[] runners=new Transform[2];
        readonly Transform[] searchFans=new Transform[2];
        Light flood;
        Material perimeter;
        void BuildSectors()
        {
            DressStation();
            survivalProbe=PreviewFlag("stationSurvivalProbe");
            perimeter=kit.Own(new Material(kit.Mat("danger")));
            var frame=new MeridianMesh();
            var hazard=new MeridianMesh();
            var sources=bay.GetComponentsInChildren<BioRefugeSource>(true);
            foreach(var c in cells)
            {
                var size=c.box.size;
                var top=c.box.center+Y*size.y*.5f;
                var post=MeridianKit.Child(bay.transform,"Containment volume");
                c.solid=post.gameObject.AddComponent<BoxCollider>();
                c.solid.size=size;
                contacts.Add(c.solid);
                foreach(var s in sources)
                    if(s.Kind!=BioRefugeKind.Human && c.box.Contains(s.Center/U))beds.Add((s,c.pass));
                BuildIris(c,top,size,frame,hazard);
            }
            kit.Mount(bay.transform,"ink",frame);
            kit.Mount(bay.transform,"honey",hazard);
            var icon=NewGlyph(pip,"Evacuate",new Color(1,.69f,.19f));
            icon.sharedMesh=Glyph(Mark.Return,true);
            pipSignal=icon.transform;
            pipSignal.localPosition=Y*.26f;
            for(int i=0;i<2;i++)
            {
                var strip=new MeridianMesh();
                var pool=new MeridianMesh();
                for(int j=0;j<24;j++)
                {
                    var p=Z*(j-11.5f)+X*(i==0?1.34f:-1.34f);
                    strip.Box(p+Y*.003f,new Vector3(.022f,.004f,.86f));
                    strip.Box(p+Y*3.65f,new Vector3(.048f,.034f,.91f));
                    for(int s=-1;s<=1;s+=2)
                        strip.Beam(p+Y*.006f+Z*.16f,p+Y*.006f+X*(s*.092f),.022f,.006f);
                    p+=Y*.004f;
                    pool.Quad(p-X*.53f-Z,p-X*.53f+Z,p+X*.53f+Z,p+X*.53f-Z);
                }
                var rail=runners[i]=kit.Mount(bay.transform,"Evacuation lights",strip,perimeter);
                Glow(pool,new Color(.92f,.21f,.04f)).SetParent(rail,false);
                var scan=new MeridianMesh();
                for(int j=0;j<3;j++)scan.Arc(Vector3.zero,X*.42f,Z*.42f,.009f,120*j,120*j+94,18,5);
                searchFans[i]=kit.Mount(bay.transform,"Sweep",scan,perimeter);
            }
            flood=TaskLight(bay.transform,new Vector3(5.62f,1.18f,3.35f),new Color(1,.31f,.115f),4.8f);
            BuildPurge();
        }

        void BuildPurge()
        {
            var front=new MeridianMesh();
            var flakes=new MeridianMesh();
            for(int j=0;j<3;j++)
            {
                var p=Y*j*.029f;
                front.Arc(p,X,Z,.009f,0,360,68,6);
                front.Arc(p,X,Y,.006f,0,360,68,6);
                front.Arc(p,Y,Z,.006f,0,360,68,6);
            }
            for(int i=0;i<110;i++)
            {
                var q=Quaternion.Euler(i*47,i*137,0);
                var p=q*Z*(.18f+.15f*Mathf.Sin(23*i));
                flakes.Tube(p,p+q*(Y*.014f+X*.004f),.0021f,.0001f,4);
            }
            finalFront=kit.Mount(bay.transform,"ice",front);
            iceRing=kit.Mount(bay.transform,"ice",flakes);
            var reset=NewGlyph(view.transform,"Retry",new Color(.43f,1,.93f));
            reset.sharedMesh=Glyph(Mark.Return);
            retryMark=reset.transform;
            var ink=kit.Own(new Material(glyphMaterial){renderQueue=3976});
            ink.SetFloat("_ZTest",(float)UnityEngine.Rendering.CompareFunction.Always);
            reset.GetComponent<Renderer>().sharedMaterial=ink;
            retryMark.localPosition=new Vector3(0,-.32f,1.26f);
        }

        void ShowSurvival()
        {
            float alarm=Emergency;
            float beat=reducedMotion?.65f:.5f+.5f*Mathf.Sin(elapsed*3);
            float urgent=FinalWave;
            float end=Expired?Ease(0,2.8f,failureAge):0;
            pipSignal.gameObject.SetActive(PipAlarm);
            if(PipAlarm)
            {
                pipSignal.localScale=Vector3.one*(.15f+.06f*beat);
                pipSignal.rotation=view.transform.rotation;
            }
            for(int i=0;i<2;i++)
            {
                runners[i].gameObject.SetActive(alarm>(i==0?.03f:.4f));
                var sweepRing=searchFans[i];
                sweepRing.gameObject.SetActive(alarm>0 && !(i==0 && PowerDown));
                sweepRing.localPosition=bay.cleaners[i].localPosition+Y*.012f;
                sweepRing.localScale=Vector3.one*(1+.64f*alarm+.36f*beat);
                sweepRing.localRotation=Quaternion.Euler(0,reducedMotion?0:elapsed*45,0);
            }
            if(alarm>0)
            {
                perimeter.SetColor("_EmissionColor",new Color(1,.058f,.006f)*(.91f+beat*1.36f));
                softbox.color=Color.Lerp(softbox.color,new Color(1,.47f,.21f),alarm*.88f);
                RenderSettings.ambientLight=Color.Lerp(RenderSettings.ambientLight,new Color(.055f,.076f,.143f),alarm*.82f);
            }
            if(urgent<=0)
            {
                flood.transform.localPosition=new Vector3(5.62f,1.18f,3.35f);
                flood.color=new Color(1,.31f,.115f);
            }
            flood.intensity=U*U*alarm*(1.35f+beat*1.2f);
            if(urgent>0)
            {
                flood.transform.localPosition=Here+Normal*.41f;
                flood.color=Color.Lerp(new Color(1,.12f,.018f),new Color(.14f,.55f,1),end);
                flood.intensity=U*U*urgent*.36f*(1-.92f*end);
            }
            finalFront.gameObject.SetActive(Expired && end<1);
            iceRing.gameObject.SetActive(Expired);
            retryMark.gameObject.SetActive(Expired && failureAge>=3);
            if(!Expired)return;
            finalFront.localPosition=iceRing.localPosition=Here+Normal*.023f;
            finalFront.localScale=Vector3.one*Mathf.Lerp(reducedMotion?.34f:1.65f,.032f,end);
            iceRing.localScale=Vector3.one*Mathf.Lerp(.36f,1.12f,end);
            iceRing.localRotation=Quaternion.Euler(0,reducedMotion?0:failureAge*12,0);
            retryMark.localScale=Vector3.one*(.16f+(reducedMotion?0:.018f*Mathf.Sin(failureAge*3)));
            skin.SetVector("_Current",new Vector4(1-end,.8f,failureAge,0));
            softbox.intensity=.16f*(1-end);
        }
    }
}
#endif
