#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Opt-in preview exercise. The trigger selects the existing lab shortcut.
        // Stage the second interaction at the pad, never move crew or set a duty.
        bool signalProbe;
        int probePhase;
        Vector3 beforeEcho,beforeRack;
        bool sawEcho,sawRack;

        bool ProbePress()
        {
            if(probePhase==0 && elapsed>1)
            {
                Debug.Log($"[Comp test] dock={Here:F2} orb={pip.localPosition:F2} floor={OnFloor}");
                beforeEcho=bay.crew[Mara].localPosition;
                probePhase=1;
                return true;
            }
            if(probePhase==2 && elapsed>8)
            {
                beforeRack=bay.crew[Idris].localPosition;
                probePhase=3;
                return true;
            }
            return false;
        }

        void RunSignalProbe()
        {
            if(arriving || xrSuspended || probePhase==4)return;
            bool Lit(int i,bool echo)
            {
                var r=receivers[i];
                return CheckingComp(i) && r.echo==echo && r.lamp.gameObject.activeInHierarchy &&
                    r.footprint.gameObject.activeInHierarchy && r.notes>0;
            }
            if(probePhase==1)
            {
                if(!sawEcho && responder==Mara && Lit(Mara,true))
                {
                    sawEcho=true;
                    ScreenCapture.CaptureScreenshot("CompEcho.png",ScreenCapture.StereoScreenCaptureMode.LeftEye);
                }
                if(elapsed<7)return;
                float travel=Vector3.Distance(beforeEcho,bay.crew[Mara].localPosition);
                bool pass=sawEcho && travel>.5f && receivers[Mara].notes==2 && echoReady>elapsed;
                Debug.Log($"[Comp test] Pip {(pass?"PASS":"FAIL")} travel={travel:F2} lit={sawEcho} notes={receivers[Mara].notes}");
                ReturnTo((Vector3.ProjectOnPlane(bay.lure.localPosition,Y)-Z*.39f)*U,"");
                probePhase=2;
            }
            if(probePhase==3)
            {
                if(!sawRack && overrideTime>0 && Lit(Idris,false))
                {
                    sawRack=true;
                    ScreenCapture.CaptureScreenshot("CompRack.png",ScreenCapture.StereoScreenCaptureMode.LeftEye);
                }
                if(elapsed<14)return;
                float travel=Vector3.Distance(beforeRack,bay.crew[Idris].localPosition);
                bool pass=sawRack && travel>.5f && receivers[Idris].notes==3 && !campaign &&
                    !pip.GetComponentInChildren<StationInvaders.BioRefuge.BioRefugeSource>(true);
                Debug.Log($"[Comp test] Bromo {(pass?"PASS":"FAIL")} travel={travel:F2} lit={sawRack} notes={receivers[Idris].notes}");
                probePhase=4;
            }
        }
    }
}
#endif
