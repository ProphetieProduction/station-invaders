#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.Rendering;
using StationInvaders.BioRefuge;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // A tiny two-needle survey instrument carried by the glue. It lives in
        // the tangent frame of the animal, so turning one's head leaves it behind.
        Transform xrGuideRoot;
        bool xrGuiding;
        float xrNextFix,xrGuideUntil;
        readonly Scent xrDestination=new Scent(), xrRefuge=new Scent();

        sealed class Scent
        {
            public Transform needle,trail,corona;
            public MeshFilter symbol;
            public Transform gauge,level;
            public Vector3 point;
            public float radius;
        }

        readonly struct Leg
        {
            public readonly string label;
            public readonly Vector3 point;
            public Leg(string label,Vector3 point){this.label=label;this.point=point;}
        }

        // Use the active experiment state. Detours name the next *reachable*
        // waypoint, especially on opposite sides of Isolation B and on the lift.
        Leg NextLeg()
        {
            Vector3 p=Here;
            if(GardenSide)
            {
                if(!haveBrine)return charge>0?new Leg("Brine",Brine):new Leg("Salt coil",Coil);
                if(!haveAster)return updraft || p.y>3.1f?new Leg("Aster",Aster):new Leg("Plume",Thermal);
                if(!opened || p.z<33.5f && Mathf.Abs(p.x)>1.84f && !brood)
                    return new Leg(opened?"Vault entry":"Echo seal",Lock);
                if(!brood)return new Leg("Nursery",Nursery);
                if(p.z<34)return new Leg("South sled",Berth);
                return new Leg("Lab sled",ReturnPort);
            }
            if(witnessed)return brood?new Leg("Families",bay.reader.position/U):new Leg("Garden sled",SouthPort);

            if(AtLaunchLane)return new Leg("Launch",castSite);
            if(ThrustLeg(out var burst))return burst;
            if(GumLeg(out var detour))return detour;
            Vector3 seal=bay.isolation.transform.position/U;
            bool needB=clip && (answers&1)==0;
            bool insideB=p.z>seal.z && p.x>3 && p.y<3.19f;
            if(needB && insideB)return new Leg("Culture B",bay.samples[0].position/U);
            if(insideB)return new Leg("B exit",new Vector3(seal.x,0,seal.z-.56f));
            if(!clip)
            {
                if(p.z<-9.1f && p.x<1.2f)
                    return new Leg("Basil lane",new Vector3(.35f,0,-8.81f));
                if(p.z<-6.85f && p.x<3.24f)
                    return new Leg("Basil",new Vector3(3.47f,0,-8.84f));
                if(p.z<-5.31f && p.x<4.29f)
                    return new Leg("Tray lane",new Vector3(3.43f,0,-4));
                if(p.z>=seal.z && p.x<=3)
                    return new Leg("Gym lane",new Vector3(2.41f,0,4.28f));
                if(tray<.86f)return new Leg("Wait here",new Vector3(4.095f,0,-4));
                return new Leg("Open tray",bay.tool.position/U);
            }
            if(needB)
            {
                if(p.z>=seal.z && p.x<=3)
                    return new Leg("B approach",new Vector3(2.41f,0,4.26f));
                if(p.z<3.45f && p.x<4.84f)
                    return new Leg("B approach",new Vector3(4.09f,0,4.27f));
                if(Mathf.Abs(p.x-seal.x)>.41f)return new Leg("Align B",new Vector3(seal.x,0,seal.z-.57f));
                return new Leg(opening>.9f?"B entry":"Flatten",new Vector3(seal.x,0,seal.z+.47f));
            }
            Vector3 lift=bay.lift.position/U+Y*.045f;
            if((answers&2)==0)
            {
                if(p.y>8.25f || Riding && (service>0 || liftHeight>.25f))
                    return new Leg("R-12",bay.samples[1].position/U);
                if(p.z>4.18f && p.x>3 && p.y<1)
                    return new Leg("Launch",new Vector3(4.18f,0,3.82f));
                // Wait at the foot of the shaft even when the car is away.
                return new Leg(liftHeight>.4f?"Lift base":"Lift",new Vector3(lift.x,.09f,lift.z));
            }
            if(p.y>3 && !flying && !Riding)return new Leg("Lift down",upperStop);
            return new Leg("Red plate",bay.reader.position/U);
        }

        void BuildGuide()
        {
            xrGuideRoot=MeridianKit.Child(transform,"Pollen compass");
            var dial=MeridianKit.Child(xrGuideRoot,"Compass lens");
            dial.localPosition=new Vector3(-1.22f,.98f,3.02f);
            dial.localRotation=Quaternion.LookRotation(dial.localPosition-Y*.78f,Y);
            // The glass and both pointers obey world occlusion.
            var backing=new MeridianMesh();
            backing.Quad(new Vector3(-.68f,-.241f),new Vector3(.68f,-.241f),
                new Vector3(.68f,.241f),new Vector3(-.68f,.241f));
            var lens=kit.Own(new Material(Resources.Load<Shader>("Meridian/Inlay")){renderQueue=2968});
            lens.SetFloat("_Card",1);
            var cover=kit.Mount(dial,"Tinted sapphire",backing,lens);
            cover.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            void Trace(Scent scent,bool shelter)
            {
                float y=shelter?-.106f:.11f;
                var mat=kit.Mat(shelter?"mint":"sun");
                var ink=shelter?new Color(.47f,1,.84f):new Color(1,.79f,.42f);
                scent.symbol=NewGlyph(dial,"Scent",ink);
                scent.symbol.transform.localPosition=new Vector3(-.29f,y,-.011f);
                scent.symbol.transform.localScale=Vector3.one*.166f;
                var bar=new MeridianMesh();
                bar.Quad(new Vector3(0,-.016f),new Vector3(.51f,-.016f),new Vector3(.51f,.016f),new Vector3(0,.016f));
                scent.gauge=kit.Mount(dial,"Proximity",bar,mat);
                scent.gauge.localPosition=new Vector3(-.14f,y,-.011f);
                var chevron=new MeridianMesh();
                chevron.Quad(new Vector3(-.078f,-.023f),new Vector3(0,.031f),new Vector3(.078f,-.023f),new Vector3(0,.071f));
                scent.level=kit.Mount(dial,"Elevation",chevron,mat);
                scent.level.localPosition=new Vector3(.516f,y,-.011f);
                var arrow=new MeridianMesh();
                arrow.Arc(Vector3.zero,X*.086f,Y*.086f,.005f,0,360,56);
                arrow.Quad(Y*.077f,-X*.044f-Y*.046f,-Y*.021f,X*.044f-Y*.046f);
                scent.needle=kit.Mount(dial,"Needle",arrow,mat);
                scent.needle.localPosition=new Vector3(-.537f,y,-.012f);
                // Separate silhouettes keep the two cues distinguishable in dim
                // light. Gold has angular barbs. The refuge has round droplets.
                var glow=new MeridianMesh();
                for(int j=0;j<5;j++)
                {
                    float d=1.83f+.72f*j+.26f*j*j;
                    Vector3 at=Z*d+X*(shelter?-.081f:.081f)*d;
                    if(shelter)
                    {
                        float r=.014f*d;
                        glow.Orb(at,new Vector3(r,r*.52f,r*1.72f),10,7);
                    }
                    else for(int sign=-1;sign<=1;sign+=2)
                        glow.Beam(at,at+new Vector3(sign*.045f,0,-.075f)*d,.015f*d,.009f);
                }
                scent.trail=kit.Mount(xrGuideRoot,"Surface trace",glow,mat);
                scent.trail.localPosition=Y*.035f;
                var halo=new MeridianMesh();
                for(int i=0;i<3;i++)
                    halo.Arc(Vector3.zero,X,Y,.043f,120*i+4,120*i+94,36);
                if(shelter)halo.Orb(Y*1.23f,Vector3.one*.127f);
                else halo.Tube(Y*1.72f,Y*1.14f,.26f,.035f);
                scent.corona=kit.Mount(xrGuideRoot,"Pollen halo",halo,mat);
            }
            Trace(xrDestination,false);
            Trace(xrRefuge,true);
            xrGuideRoot.gameObject.SetActive(false);
        }

        string RefugeName(BioRefugeSource source)
        {
            if(source.Kind!=BioRefugeKind.Human)
                return source.Kind==BioRefugeKind.BioPlant?"Sprout":"Garden";
            if(source.transform.IsChildOf(gardener))return "Talla";
            for(int i=0;i<bay.crew.Length;i++)
                if(source.transform.IsChildOf(bay.crew[i]))return NameTag(i);
            return "Crew";
        }

        void FixScent(Scent scent,string name,Vector3 destination,float radius)
        {
            scent.point=destination;
            scent.radius=radius;
            var direction=destination-Here;
            float distance=Mathf.Max(0,direction.magnitude-radius);
            scent.symbol.sharedMesh=Glyph(CompassMark(name));
            // A full bar means contact. Tilt is relative to the current surface,
            // including when the creature is inverted on the ceiling.
            scent.gauge.localScale=new Vector3(1/(1+distance*.34f),1,1);
            float height=Vector3.Dot(direction,Normal);
            scent.level.localRotation=Quaternion.AngleAxis(height<0?180:0,Z);
            scent.level.localScale=new Vector3(1,Mathf.Abs(height)<.2f?.16f:1,1);
        }

        void AimScent(Scent scent)
        {
            Vector3 delta=scent.point-Here;
            float d=delta.magnitude;
            Vector3 local=Quaternion.Inverse(surfaceFrame)*delta;
            float azimuth=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
            if(local.x*local.x+local.z*local.z<.0121f)azimuth=local.y<0?180:0;
            bool inside=d<=scent.radius;
            scent.needle.localRotation=Quaternion.AngleAxis(-azimuth,Z);
            bool trail=!inside && !flying && d>.1f && local.x*local.x+local.z*local.z>.0121f;
            scent.trail.gameObject.SetActive(trail);
            if(trail)
            {
                scent.trail.localRotation=Quaternion.AngleAxis(azimuth,Y);
                float length=Mathf.Min(1,d*U/9);
                scent.trail.localScale=new Vector3(length,1,length);
            }
            // An actual world marker with parallax. Opaque obstacles occlude it.
            bool visible=!inside && d>.58f;
            scent.corona.gameObject.SetActive(visible);
            if(visible)
            {
                float scale=Mathf.Clamp(.029f*d,.048f,.38f);
                var point=(scent.point+Y*(scale*1.55f+.063f))*U;
                Vector3 forward=point-view.transform.position;
                if(forward.sqrMagnitude>.0001f)
                    scent.corona.SetPositionAndRotation(point,Quaternion.LookRotation(forward,view.transform.up));
                scent.corona.localScale=Vector3.one*(U*scale);
            }
        }

        void UpdateGuide()
        {
            bool show=xrGuiding && !MeetingSchool && !ByChild && !arriving && !Expired && !shuttle && !Fasten && !listening &&
                !xrBook && !xrHelp && carrier<0 && !disguised && !LabHabitat.Passing;
            if(!show)
            {
                if(xrGuideRoot)xrGuideRoot.gameObject.SetActive(false);
                return;
            }
            if(!xrGuideRoot)BuildGuide();
            if(!xrGuideRoot.gameObject.activeSelf)
            {
                xrGuideRoot.gameObject.SetActive(true);
                xrNextFix=0;
            }
            xrGuideRoot.SetPositionAndRotation(position,surfaceFrame);
            // Six readings per second for moving refuges. Needles follow heading
            // at the full display cadence.
            if(Time.unscaledTime>=xrNextFix)
            {
                xrNextFix=Time.unscaledTime+.16f;
                Leg next=NextLeg();
                FixScent(xrDestination,next.label,next.point,0);
                var life=BioRefugeField.Sample(position);
                xrRefuge.symbol.gameObject.SetActive(life.nearest);
                xrRefuge.gauge.gameObject.SetActive(life.nearest);
                xrRefuge.level.gameObject.SetActive(life.nearest);
                xrRefuge.needle.gameObject.SetActive(life.nearest);
                if(life.nearest)FixScent(xrRefuge,RefugeName(life.nearest),life.nearestCenter/U,life.nearest.Radius/U);
                else xrRefuge.radius=float.PositiveInfinity;
            }
            AimScent(xrDestination);
            AimScent(xrRefuge);
        }
    }
}
#endif
