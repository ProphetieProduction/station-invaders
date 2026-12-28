#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Preview only. Stage approaches, then drive the normal Use edge,
        // crew clock and moving platform. Never write a player's save.
        int gumFrame,worker;
        Vector3 workerStart;
        Quaternion stoppedWheel;
        bool gumPass=true;

        void GumCheck(bool ok,string test)
        {
            gumPass &= ok;
            Debug.Log($"[Gum] {test} ok={ok} state={gum} remaining={GumLeft:F2} position={Here:F2}");
        }

        void GumReload()
        {
            var expected=gum;
            float remaining=GumLeft;
            int crew=mechanic;
            SaveCampaign(true);
            int sequence=checkpoint?.sequence??0;
            checkpoint=null;
            SetGum(GumState.Discarded);
            FindCheckpoint();
            if(checkpoint!=null)BeginCampaign(true);
            GumCheck(sequence>0 && checkpoint?.sequence==sequence && gum==expected && mechanic==crew &&
                Mathf.Abs(remaining-GumLeft)<.01f,"disk reload");
        }

        void ProbeGum()
        {
            CalibrateXR();
            if(!xrCentered || !view.stereoEnabled || Time.frameCount<60 || gumFrame>420)return;
            void Stage(Vector3 p,Vector3 forward)
            {
                ReturnTo(p*U,"");
                surfaceFrame=Quaternion.LookRotation(forward,Y);
                ResetEye();
            }
            void Shot(string name)=>ScreenCapture.CaptureScreenshot("Gum"+name+".png",
                ScreenCapture.StereoScreenCaptureMode.LeftEye);

            int frame=gumFrame++;
            if(frame==0)
            {
                comfortPage=ComfortPage.Closed;
                xrPanelTime=0;
                EnterStation(false);
                campaign=true;
                Stage(Wrapper-Z*.18f,Z);
            }
            if(frame==24)Shot("Find");
            if(frame==35)Stage(Roller+X*.26f,-X);
            if(frame==45)
            {
                GumCheck(gum==GumState.Hard && !Jammed,"hard refusal");
                Stage(bay.coffee.localPosition-Y*bay.coffee.localPosition.y-Z*.21f,Z);
            }
            if(frame==60)
            {
                GumCheck(gum==GumState.Soft,"soften");
                GumReload();
                elapsed+=PliableSeconds;
            }
            if(frame==62)
            {
                GumCheck(gum==GumState.Hard,"cooling");
                Stage(Vector3.ProjectOnPlane(bay.coffee.localPosition,Y)-Z*.21f,Z);
            }
            if(frame==72)
            {
                GumCheck(gum==GumState.Soft,"reheat");
                Stage(Roller+X*.26f,-X);
            }
            if(frame==82)
            {
                worker=mechanic;
                if(worker>=0)workerStart=bay.crew[worker].position;
                stoppedWheel=rollerWheel.localRotation;
                GumCheck(gum==GumState.Wedged && worker>=0 && CheckingComp(worker) &&
                    receivers[worker].lamp.gameObject.activeInHierarchy && !receivers[worker].echo,CompanionId);
            }
            if(frame==94)Shot("Jam");
            if(frame==96)ScreenCapture.CaptureScreenshot("GumJamRight.png",ScreenCapture.StereoScreenCaptureMode.RightEye);
            if(frame==138)
            {
                GumCheck(rollerWheel.localRotation==stoppedWheel && wad.GetComponent<Renderer>().isVisible &&
                    worker>=0 && Vector3.Distance(workerStart,bay.crew[worker].position)>.1f*U,"blocked and diverted");
                GumReload();
                Stage(new Vector3(-4.23f,.09f,-8.52f),Z);
            }
            if(frame==325)
            {
                GumCheck(Day==1 && gum==GumState.Ascent && Riding && Here.y>8.48f && answers==0,"early R-12");
                Shot("Arrival");
            }
            if(frame==350)
            {
                elapsed+=RideSeconds;
                Stage(new Vector3(0,0,40.5f),Z);
            }
            if(frame==371)GumCheck(gum==GumState.Discarded && mechanic<0,"release");
            if(frame==384)Shot("Nursery");
            if(frame==420)
            {
                campaign=false;
                Debug.Log($"[Gum] complete pass={gumPass}");
                return;
            }
            // Run the station clock through the expiry check before holding the final pose.
            if(frame<=371)
            {
                xrUse=frame is 30 or 40 or 50 or 66 or 80 or 144;
                Watch(null,.05f);
            }
            XREye(0);
            if(frame==94)GumCheck(!xrText.gameObject.activeInHierarchy && (!readout || !readout.gameObject.activeInHierarchy),"wordless HUD");
        }
    }
}
#endif
