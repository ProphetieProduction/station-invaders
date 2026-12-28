#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using StationInvaders.Morphing;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Continue in the same isolated preview after the gum route. Only
        // the initial approach and return from a saved refuge are staged.
        int jetFrame,jetWitness;
        Vector3 witnessOrigin;
        bool jetPass=true;

        void CheckJet(bool ok,string step)
        {
            jetPass&=ok;
            Debug.Log($"[Jet] {step} ok={ok} fuel={fuel} position={Here:F3} worker={heatResponder}");
        }

        void ProbeThrust()
        {
            if(jetFrame>705)return;
            int frame=jetFrame++;
            const float dt=1f/30;
            void Approach()
            {
                ReturnTo((VentPad+X*.23f)*U,"");
                surfaceFrame=Quaternion.LookRotation(-X,Y);
                ResetEye();
            }
            if(frame==0)
            {
                campaign=true;
                Approach();
            }
            if(frame==20)
            {
                CheckJet(fuel==FuelCapacity && nozzleReady>elapsed,"intake");
                SaveCampaign(true);
                float ready=nozzleReady;
                checkpoint=null;
                fuel=0;
                nozzleReady=0;
                FindCheckpoint();
                if(checkpoint!=null)BeginCampaign(true);
                CheckJet(checkpoint!=null && fuel==FuelCapacity && Mathf.Abs(ready-nozzleReady)<.01f,"disk reload");
                Approach();
            }
            // The first flight deliberately misses the bank. Wait for the
            // actual contact before refuelling and trying a lateral impulse.
            if(frame==397)
            {
                CheckJet(!flying && AtVent && fuel==1,"miss and return");
                // Re-enter from the refuge with one charge. Neither a failed
                // attempt nor a save may refill the reserve or restart a fault.
                int worker=heatResponder;
                float deadline=heatUntil;
                SaveCampaign(true);
                checkpoint=null;
                fuel=0;
                heatResponder=-1;
                heatUntil=0;
                FindCheckpoint();
                if(checkpoint!=null)BeginCampaign(true);
                CheckJet(checkpoint!=null && fuel==1 && Hot && worker==heatResponder &&
                    Mathf.Abs(heatUntil-deadline)<.01f,"active fault reload");
                Approach();
            }
            if(frame==407)CheckJet(fuel==FuelCapacity,"refill");
            xrFlat=frame is 8 or 30 or 412 or 574;
            xrUse=xrFlat || frame is 14 or 403;
            xrMove=frame==574?Z:Vector3.zero;
            bool frozen=Watch(null,dt);
            if(!frozen && flying)Fly(Vector3.zero,false,dt);
            GlueViscoelasticSolver.Step(ref shape,physics,dt,xrFlat?1:0);
            left.tip=position+surfaceFrame*new Vector3(-.55f,.21f,0);
            right.tip=position+surfaceFrame*new Vector3(.55f,.21f,0);
            bool exterior=frame is >=34 and <=41 or >=578 and <=583;
            follow=exterior?1:0;
            Deform();
            XREye(0);
            if(frame==9)CheckJet(!flying && fuel==0 && emptyUntil>elapsed,"empty refusal");
            if(frame==31)
            {
                jetWitness=heatResponder;
                if(jetWitness>=0)witnessOrigin=bay.crew[jetWitness].position;
                CheckJet(HasJet && flying && fuel==1 && jetWitness>=0 && CheckingComp(jetWitness) &&
                    receivers[jetWitness].lamp.gameObject.activeInHierarchy && !receivers[jetWitness].echo,CompanionId);
            }
            if(frame==131)CheckJet(jetWitness>=0 && heatResponder==jetWitness &&
                Vector3.Distance(witnessOrigin,bay.crew[jetWitness].position)>.15f*U &&
                heatPoint.y==0 && Here.y>5,"crew diversion");
            if(frame==575)CheckJet(flying && velocity.x<-.9f*U && fuel==0 && Here.y>8.5f,"directed burst");
            if(frame==668)CheckJet(!flying && !Riding && Normal.y>.98f && Near(bay.samples[1],.74f) && Day==1 &&
                answers==0 && !clip && !Jammed && Here.y>8.48f,"physical R-12 landing");

            // A side camera for the proof only. It follows the same live
            // membrane, flame and deck, without changing the shot trajectory.
            if(exterior)
            {
                var offset=frame>=578?new Vector3(-.08f,.055f,.164f):new Vector3(-.154f,-.019f,.093f);
                Vector3 eye=position+offset*U;
                Vector3 target=position+(.018f*Y+.049f*exhaust)*U;
                xrRoot.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye,Y));
                view.cullingMask=-1;
                skin.SetFloat("_Eye",0);
            }
            string shot=frame switch {
                6=>"Intake",37=>"Lift",39=>"LiftRight",416=>"Eyes",581=>"Recoil",668=>"Landing",_=>null
            };
            if(shot!=null)ScreenCapture.CaptureScreenshot("Jet"+shot+".png",frame==39?
                ScreenCapture.StereoScreenCaptureMode.RightEye:ScreenCapture.StereoScreenCaptureMode.LeftEye);
            if(frame==705)
            {
                campaign=false;
                Debug.Log($"[Jet] complete pass={jetPass}");
            }
        }
    }
}
#endif
