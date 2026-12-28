#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Fixed poses in the isolated preview. Alternate pair order to avoid
        // always charging the first view for a new room. No campaign clock.
        bool visionProbe;
        int visionStage,visionTick,visionSlots,visionTris,visionStart;
        double visionTime,visionRender,visionGpu;
        int renderSamples,gpuSamples;
        ulong visionStamp;
        readonly FrameTiming[] visionTiming=new FrameTiming[1];
        const int VisionWarmup=48, Samples=72;

        void ProbeVision()
        {
            CalibrateXR();
            if(!xrCentered || !view.stereoEnabled || Time.frameCount<60 || visionStage>8)return;
            int roomIndex=(visionStage+1)/2;
            string area=roomIndex switch {0=>"Venus",1=>"Dock",2=>"Upper",3=>"Garden",_=>"Nursery"};
            bool limited=visionStage%4==2 || visionStage%4==3;
            string mode=limited?"Short":"Full";
            if(visionTick==0)
            {
                referenceView=roomIndex!=0 && !limited;
                if(roomIndex==0){BeginPrelude();ShowPrelude(4,0,0);}
                else
                {
                    if(inPrelude){ClosePrelude();inPrelude=false;EnterStation(false);}
                    position=roomIndex switch {
                        1=>bay.launch.position,
                        2=>new Vector3(-4.23f,8.5f,-8.52f)*U,
                        3=>new Vector3(-1,0,15)*U,
                        _=>new Vector3(0,0,40.5f)*U
                    };
                    surfaceFrame=Quaternion.LookRotation(roomIndex==1?
                        Vector3.ProjectOnPlane(pip.position-position,Y):Z);
                    ResetEye();
                    XREye(0);
                    NotifySuit(Mara,true);
                    NotifySuit(GardenReceiver,false);
                    SignalLights(true);
                }
                xrCard.gameObject.SetActive(false);
                xrShade.gameObject.SetActive(false);
                xrText.gameObject.SetActive(false);
            }
            if(visionTick==12)
                ScreenCapture.CaptureScreenshot($"Vision{area}{mode}.png",ScreenCapture.StereoScreenCaptureMode.LeftEye);
            FrameTimingManager.CaptureFrameTimings();
            if(visionTick==VisionWarmup)
            {
                visionTime=Time.realtimeSinceStartupAsDouble;
                visionRender=visionGpu=0;
                visionStart=focus.frames;
                renderSamples=gpuSamples=0;
            }
            if(visionTick>VisionWarmup && FrameTimingManager.GetLatestTimings(1,visionTiming)>0)
            {
                var t=visionTiming[0];
                if(t.frameStartTimestamp!=visionStamp)
                {
                    visionStamp=t.frameStartTimestamp;
                    if(t.cpuRenderThreadFrameTime>0){visionRender+=t.cpuRenderThreadFrameTime;renderSamples++;}
                    if(t.gpuFrameTime>0){visionGpu+=t.gpuFrameTime;gpuSamples++;}
                }
            }
            if(visionTick++<VisionWarmup+Samples)return;
            double ms=(Time.realtimeSinceStartupAsDouble-visionTime)*1000/Samples;
            int draws=focus.frames-visionStart;
            bool valid=ShortVision==limited && (limited?draws>=Samples:draws==0);
            ReportBudget();
            if(roomIndex==1)valid &= orbWave.gameObject.activeInHierarchy && orbWave.GetComponent<Renderer>().isVisible;
            Debug.Log(System.FormattableString.Invariant(
                $"[Vision] sample {area} {mode} valid={valid} passes={draws} frames={Samples} ms={ms:F3} renderMs={visionRender/Mathf.Max(1,renderSamples):F3}/{renderSamples} gpuMs={visionGpu/Mathf.Max(1,gpuSamples):F3}/{gpuSamples} slots={visionSlots} tris={visionTris}"));
            visionTick=0;
            if(++visionStage==9)Debug.Log("[Vision] complete");
        }
    }
}
#endif
