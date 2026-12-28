#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using StationInvaders.Morphing;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
#if MERIDIAN_ROUTE_QA && UNITY_ANDROID && !UNITY_EDITOR
        // Isolated from the uninterrupted mission replay. Only the initial
        // sightline is staged. Normal XR input drives every encounter.
        sealed class SamplingTrial
        {
            readonly string prefix;
            readonly string[] names={"Still","Flat","Moving"};
            int test,age,settle;
            bool seen,reach,lift,lower;
            Vector3 previous;
            public SamplingTrial(bool capture)
            {
                if(capture)prefix="Sample-"+System.DateTime.UtcNow.Ticks.ToString("X")+"-";
            }

            void Mark(GlueLab lab,string phase)
            {
                string label=names[test]+phase;
                Debug.Log($"[Orbit QA] SAMPLE {label} n={lab.routeTick} at={lab.Here:F3}");
                if(prefix==null)return;
                string file=prefix+label+".png";
                ScreenCapture.CaptureScreenshot(file,ScreenCapture.StereoScreenCaptureMode.LeftEye);
                Debug.Log("[Orbit QA] SAMPLE photo="+file);
            }

            public void Input(GlueLab lab)
            {
                int tick=++lab.routeTick;
                void Fail(string why)=>lab.RouteEnd($"FAIL Sampling test={test} {why} at={lab.Here:F3}");
                if(tick>2800 || lab.Expired){Fail("timeout");return;}
                if(tick<=40)return;
                if(lab.arriving){lab.xrRight.secondary=true;return;}
                if(settle>0)
                {
                    if(settle==10)Mark(lab,"Clear");
                    if(--settle==0 && ++test==3)lab.RouteEnd("PASS Sampling still, comparator, sorting");
                    return;
                }
                if(age++==0)
                {
                    var person=lab.bay.crew[0];
                    person.localPosition=new Vector3(.45f,0,-2);
                    person.localRotation=Quaternion.identity;
                    lab.position=new Vector3(.45f,0,-.65f+.08f*test)*U;
                    lab.protection=0;
                    lab.surfaceFrame=Quaternion.Euler(0,180,0);
                    lab.ResetEye();
                    lab.xrRoot.rotation=lab.surfaceFrame;
                    seen=reach=lift=lower=false;
                }
                else
                {
                    float delta=Vector3.Distance(previous,lab.Here);
                    lab.routeMax=Mathf.Max(lab.routeMax,delta);
                    if(delta>.15f || age>1150 || !lab.view.stereoEnabled){Fail($"jump={delta} age={age} stereo={lab.view.stereoEnabled}");return;}
                }
                previous=lab.Here;
                if(lab.observerId==0 && lab.scrutiny>.8f && !seen){seen=true;Mark(lab,"Look");}
                if(lab.carrier>=0)
                {
                    if(!seen || lab.carrier!=0 || lab.assay!=(test!=2) || !lab.pad.gameObject.activeSelf)
                    {Fail("unexpected pickup");return;}
                    if(lab.gripTime>Contact && Vector3.Dot(lab.eyePosition-lab.pad.position,lab.Normal)<=.004f*U)
                    {Fail("eye below tray");return;}
                    if(!reach && lab.gripTime>.38f){reach=true;Mark(lab,"Reach");}
                    if(!lift && lab.gripTime>2 && lab.Here.y>.55f){lift=true;Mark(lab,"Carry");}
                    if(!lower && lab.lowering>.48f){lower=true;}
                }
                else if(lift)
                {
                    if(!seen || !reach || !lower || lab.disguised || lab.pad.gameObject.activeSelf ||
                       Vector3.Distance(lab.position,lab.DeliveryPoint)>.01f*U)
                    {Fail("bad release");return;}
                    settle=18;
                    age=0;
                    return;
                }
                else if(test==1)lab.xrLeft.grip=true;
                else if(test==2)lab.xrLeft.stick=Vector2.up;
            }
        }
#endif

        int observerId=-1;
        float scrutiny, motionTime, flatTime, stillTime, lowering;
        bool assay;
        Vector3 pickupPoint, lastSpot, releasePoint;
        Quaternion pickupFrame;
        Transform probe, pad, collar;

        Transform scan;
        Renderer scanBand;
        Vector3 trayPoint, traySpeed;
        const float Contact=.65f, Raised=1.85f, SetDown=1.15f;

        // A broken circle projected onto the surface, visible at gel height.
        // The arcs tighten around a still or compressed chemical sample.
        void ScanSpill()
        {
            if(!scan)
            {
                var ring=new MeridianMesh();
                for(int i=0;i<12;i++)
                    ring.Arc(Vector3.zero,Vector3.right,Vector3.forward,.024f,i*30+3,i*30+27,16);
                scan=kit.Mount(transform,"Assay light",ring,kit.Mat("sun"));
                scanBand=scan.GetComponent<Renderer>();
                scanBand.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if(!scan.gameObject.activeSelf)scan.gameObject.SetActive(true);
            bool flat=flatTime>0;
            float progress=Mathf.Max(stillTime/1.3f,flat?flatTime/.65f:motionTime/.45f);
            float radius=Mathf.Lerp(.25f,.125f,Ease(0,.55f,scrutiny));
            radius=Mathf.Lerp(radius,.065f,progress);
            scan.SetPositionAndRotation(position+Normal*(.002f*U),surfaceFrame*
                Quaternion.Euler(0,scrutiny*(flat?12:42),0));
            scan.localScale=Vector3.one*(radius*U);
            scanBand.sharedMaterial=kit.Mat(flat?"mint":motionTime>.12f?"danger":"sun");
        }

        // Keep the technician beside the instrument, off the player landing spot.
        Vector3 DeliveryStand => assay ? bay.reader.localPosition+new Vector3(.83f,-.012f,0)
            : bay.recycle.localPosition+Vector3.left*.55f;
        Vector3 DeliveryPoint => assay ? bay.reader.position+new Vector3(.41f,.012f,0)*U : bay.recycle.position;

        void ClearInspection()
        {
            observerId=carrier=-1;
            disguised=false;
            scrutiny=motionTime=flatTime=gripTime=lowering=0;
            if(probe)ShowProbe(false);
            if(scan)scan.gameObject.SetActive(false);
        }

        void InspectSpill(int who,float dt)
        {
            // Measure the gel, never head tracking or a turn in place.
            bool moving=Vector3.Distance(lastSpot,position)>.035f*U*dt || tension>.18f;
            lastSpot=position;
            if(who<0)
            {
                if(observerId>=0 && scan)scan.gameObject.SetActive(false);
                observerId=-1;
                return;
            }
            if(observerId!=who)
            {
                observerId=who;
                scrutiny=motionTime=flatTime=stillTime=0;
                Speak(who,1);
                if(Headset){xrLeft.Pulse(.16f);xrRight.Pulse(.16f);}
            }
            scrutiny+=dt;
            if(scrutiny<.55f) { ScanSpill(); return; }
            motionTime=Mathf.Max(0,motionTime+(moving?dt:-dt*.6f));
            flatTime=!moving && shape.flatten01>.72f ? flatTime+dt : 0;
            stillTime=moving?0:stillTime+dt;
            ScanSpill();
            if(Headset && motionTime>=.2f && motionTime-dt<.2f && moving)
            {xrLeft.Pulse(.28f);xrRight.Pulse(.28f);}
            var reaction=StationCampaign.Inspect(stillTime,flatTime,motionTime);
            if(reaction==StationCampaign.Reaction.Inspect)return;
            assay=reaction==StationCampaign.Reaction.Sample;
            scan.gameObject.SetActive(false);
            traySpeed=Vector3.zero;
            carrier=who;
            observerId=-1;
            disguised=true;
            if(Headset){xrLeft.Pulse(.34f);xrRight.Pulse(.34f);}
            pickupPoint=position;
            pickupFrame=surfaceFrame;
            gripTime=lowering=0;
            Tell(assay?"Sample transfer    /    Comparator":"Spill cleanup    /    Sorting",35);
            TransferSample(dt);
        }

        void SamplePose(int i,float dt)
        {
            var actor=bay.crew[i];
            float point=.86f*Ease(.12f,.68f,scrutiny);
            float reach=carrier<0?point:Mathf.Lerp(point,1,Ease(0,Contact,gripTime));
            float lift=Ease(Contact,Raised,gripTime);
            float bend=Ease(0,.55f,scrutiny)*(1-lift)+Ease(0,.65f,lowering);
            var target=carrier<0?position:Vector3.Lerp(pickupPoint,actor.TransformPoint(.17f,1,.55f),lift);
            target=Vector3.Lerp(target,DeliveryPoint,Ease(0,SetDown,lowering));
            poses[i].Attend(target,false,dt);
            // Point the empty hand down first, then extend the sampler.
            var pointAt=actor.TransformPoint(.31f,.42f,.44f);
            poses[i].Sample(Vector3.Lerp(pointAt,target,carrier<0?0:Ease(0,Contact,gripTime)),bend,reach);
        }

        void ShowProbe(bool active)
        {
            probe.gameObject.SetActive(active);
            pad.gameObject.SetActive(active);
            collar.gameObject.SetActive(active);
        }

        void TransferSample(float dt)
        {
            gripTime+=dt;
            var actor=bay.crew[carrier];
            var hand=poses[carrier].PotContact;
            float lift=Ease(Contact,Raised,gripTime);
            if(lowering==0)
            {
                // The extendable stem takes up wrist bob and sudden changes of
                // heading. Only the tray is damped, never the tracked head pose.
                var target=actor.TransformPoint(.37f,.91f,.52f);
                if(gripTime<=Contact)trayPoint=target;
                else trayPoint=Vector3.SmoothDamp(trayPoint,target,ref traySpeed,.19f,1.6f*U,dt);
                position=Vector3.Lerp(pickupPoint,trayPoint,lift);
                surfaceFrame=Quaternion.Slerp(pickupFrame,Quaternion.FromToRotation(pickupFrame*Vector3.up,Vector3.up)*pickupFrame,lift);
                if(gripTime>=Raised && Vector3.Distance(actor.localPosition,DeliveryStand)<.025f)
                {
                    releasePoint=position;
                    lowering=dt;
                }
            }
            else
            {
                lowering+=dt;
                position=Vector3.Lerp(releasePoint,DeliveryPoint,Ease(0,SetDown,lowering));
                if(lowering>=SetDown)
                {
                    ClearInspection();
                    protection=4;
                    cold=0;
                    Tell(assay?"Comparator    /    Sample delivered":"Sorting    /    Follow the green lamps");
                    return;
                }
            }
            if(gripTime>35) { ReturnTo(LivingPerch(),"Transfer interrupted"); return; }
            // A telescoping sampler bridges floor-height spills without stretching the rig.
            if(!probe)
            {
                probe=Part("Sampler",hand,Vector3.one,Paint("9BB6BC"),PrimitiveType.Cylinder);
                pad=Ball("Sample disc",1,Paint("214452"));
                collar=Ball("Sampler ring",1,Paint("50ECCA"));
            }
            if(gripTime<=dt)collar.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor",
                assay?new Color(.31f,.93f,.79f):new Color(1,.52f,.16f));
            if(!probe.gameObject.activeSelf)ShowProbe(true);
            var tip=Vector3.Lerp(hand,position-Normal*.002f*U,Ease(0,Contact,gripTime));
            // Attach at the rim, outside the gel and the first-person eye.
            var edge=Vector3.ProjectOnPlane(hand-tip,Normal);
            if(edge.sqrMagnitude<.0001f)edge=surfaceFrame*Vector3.right;
            var axis=tip+edge.normalized*(.05f*U)-hand;
            probe.position=hand+axis*.5f;
            probe.localScale=new Vector3(.012f*U,axis.magnitude*.5f,.012f*U);
            if(axis.sqrMagnitude>.00001f)probe.rotation=Quaternion.FromToRotation(Vector3.up,axis);
            pad.SetPositionAndRotation(tip,surfaceFrame);
            pad.localScale=new Vector3(.105f,.008f,.105f)*U;
            collar.SetPositionAndRotation(tip-Normal*.003f*U,surfaceFrame);
            collar.localScale=new Vector3(.111f,.006f,.111f)*U;
            GlueViscoelasticSolver.Step(ref shape,physics,dt,1);
        }
    }
}
#endif
