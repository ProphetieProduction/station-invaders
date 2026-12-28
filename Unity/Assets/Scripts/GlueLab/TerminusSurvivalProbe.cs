#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using StationInvaders.BioRefuge;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        int survivalFrame;
        bool survivalOK=true;
        Vector3 sweepStart;

        void CheckSurvival(bool ok,string label)
        {
            survivalOK&=ok;
            Debug.Log($"[Survival] {label} ok={ok} day={Day} mask={sealedMask} time={elapsed:F2}");
        }

        // Seek between distant shifts only. The warning, physical closure,
        // evacuation, accelerated waits and terminal purge run on Watch.
        void ProbeSurvival()
        {
            CalibrateXR();
            if(!xrCentered || !view.stereoEnabled || Time.frameCount<60 || survivalFrame>692)return;
            int f=survivalFrame++;
            const float dt=.05f;
            Vector3 landing=new Vector3(2.72f,0,3.12f);
            void Stand(Vector3 point)
            {
                ReturnTo(point*U,"");
                surfaceFrame=East;
                ResetEye();
            }
            void Pose(Vector3 eye,Vector3 target)
            {
                xrRoot.SetPositionAndRotation(eye*U,Quaternion.LookRotation(target-eye,Y));
                view.cullingMask=-1;
                skin.SetFloat("_Eye",0);
            }
            if(f==0)
            {
                comfortPage=ComfortPage.Closed;
                EnterStation(false);
                campaign=false;
                elapsed=64;
                Stand(landing);
            }
            if(f==45)elapsed=DayLength-13;
            if(f==200)elapsed=DayLength-3;
            if(f==251)Stand(new Vector3(5.85f,0,3.08f));
            if(f==321)Stand(landing);
            if(f==356)
            {
                elapsed=DayLength*2.58f;
                sweepStart=bay.cleaners[1].position;
            }
            if(f==472)Stand(new Vector3(0,0,18.73f));
            if(f==516)Stand(new Vector3(2,0,2.45f));
            if(f==560)
            {
                VerifyDaySaves();
                Stand(landing);
                elapsed=3*DayLength-.25f;
            }
            xrUse=xrFlat=xrWait=xrJump=false;
            protection=7;
            if(f<680)Watch(null,dt);
            if(f==680)
            {
                CheckSurvival(Expired && retryReleased && failureAge>3 && retryMark.gameObject.activeInHierarchy &&
                    !xrText.gameObject.activeInHierarchy && !xrCard.gameObject.activeInHierarchy,"wordless failure");
                if(checkpoint!=null)
                {
                    BeginCampaign(true);
                    retryPurge=true;
                    RetryWindow();
                    campaign=false;
                }
                CheckSurvival(!Expired && sealedMask==15 && elapsed<=2.66f*DayLength &&
                    BioRefugeField.IsInsideRefuge(position),"retry and live refuge");
            }
            MeridianTime(dt);
            if(!Expired)
            {
                left.tip=position+East*new Vector3(-.55f,.21f,0);
                right.tip=position+East*new Vector3(.55f,.21f,0);
                follow=f>=438 && f<458?0:1;
                Deform();
            }
            // The terminal purge freezes Deform. On leaving the exterior
            // proof pose, restore the same visibility as live XR.
            if(f==626)
            {
                follow=0;
                berry.gameObject.SetActive(false);
            }
            XREye(0);
            if(f==34)CheckSurvival(sealedMask==0 && beds.Count>=8 && !xrText.gameObject.activeInHierarchy &&
                !xrCard.gameObject.activeInHierarchy && (!readout || !readout.gameObject.activeInHierarchy),"open habitat");
            if(f==185)CheckSurvival(PipAlarm && pipSignal.gameObject.activeInHierarchy && workLight.intensity>0 &&
                !pip.GetComponentInChildren<BioRefugeSource>(true),"CP-04 warning without biomass");
            if(f==280)CheckSurvival(sealedMask==1 && !Quarantined(Here) && BioRefugeField.IsInsideRefuge(position) &&
                !LabHabitat.Visible(new Vector3(4.54f,.64f,3.21f)*U,new Vector3(6,.64f,3.21f)*U),"seal and evacuation");
            if(f==432)
            {
                float travel=Vector3.Distance(sweepStart,bay.cleaners[1].position)/U;
                CheckSurvival(travel>.22f && sealedMask==15 && Emergency>.7f,$"sweeper moved {travel:F2}m");
                bool open=true;
                foreach(var p in new[]{bay.launch.localPosition,Roller,Wrapper,VentPad,Generator,Shunt,
                    bay.lure.localPosition,bay.recycle.localPosition,bay.tool.position/U,bay.reader.localPosition,
                    bay.samples[0].localPosition,bay.samples[1].localPosition,SouthPort,Berth,Coil,Brine,Thermal,Aster,Lock,Nursery})
                    open&=!Quarantined(p);
                for(int j=-10;j<=14;j++)open&=!Quarantined(Z*j);
                // Crawl through the fully closed isolation shutter from both sides.
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var foot=new Vector3(5,0,5-sign*.16f)*U;
                    var frame=Quaternion.identity;
                    for(int j=0;j<32;j++)
                    {
                        LabHabitat.SetPassage(foot,1);
                        LabHabitat.Advance(ref foot,ref frame,Z*(sign*.01f*U));
                    }
                    open&=(foot.z/U-5)*sign>.095f;
                }
                LabHabitat.SetPassage(position,0);
                CheckSurvival(open,"spine, both isolation crossings and objectives");
            }
            if(f>=121 && f<=189)
                Pose(pip.localPosition+new Vector3(-.64f,.13f,-.55f),pip.localPosition+Y*.07f);
            else if(f>=458 && f<472)
            {
                var at=bay.cleaners[1].localPosition;
                Pose(at+new Vector3(-.73f,.23f,-.57f),at+Y*.17f);
            }
            else if(f>=472 && f<516)Pose(new Vector3(-.84f,.75f,16.35f),new Vector3(2.17f,1.42f,19.6f));
            else if(f>=516 && f<560)Pose(new Vector3(3.38f,1.37f,-4.77f),new Vector3(7,2.38f,-3.58f));
            else if(f>=560 && f<626)Pose(landing+new Vector3(-.22f,.091f,-.15f),landing+Y*.07f);
            else if(f<438)Pose(new Vector3(1.12f,.84f,1.65f),new Vector3(5.5f,1.56f,2.58f));
            string shot=f switch {
                34=>"Day1",180=>"Warning",232=>"Closing",348=>"Day2",428=>"Day3",449=>"Eyes",
                466=>"Sweep",498=>"Garden",544=>"Venus",612=>"Failure",651=>"Retry",_=>null
            };
            if(shot!=null)ScreenCapture.CaptureScreenshot("Survival"+shot+".png",ScreenCapture.StereoScreenCaptureMode.LeftEye);
            if(f==692)Debug.Log($"[Survival] complete pass={survivalOK}");
        }
    }
}
#endif
