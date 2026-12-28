#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using Unity.XR.CoreUtils;
using ByteDance.PICO.XR;
using Device = UnityEngine.XR.InputDevice;
using Feature = UnityEngine.XR.CommonUsages;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // The Android player uses the project's PICO loader. Batch editor tests keep
        // their own keyboard/mouse devices even when the active build target is Android.
        static bool Headset => Application.platform==RuntimePlatform.Android;
        const float TrackingScale=1.5f;
        Transform xrRoot,xrOrigin,xrLeftDot,xrRightDot;
        bool xrCentered,xrFocus=true,xrIgnoreLaunch,xrIgnoreUse,xrWaitForRelease;
        bool xrClockStopped,xrPaused,xrPicoFocus=true,xrSuspended,xrAudioWasPaused;
        float xrPreviousScale;
        bool xrSolo,xrForceSolo,xrSoloLeft,xrPin;
        MeridianStick xrStick;
        bool xrStart,xrLab,xrObserve,xrUse,xrLower,xrHigher,xrWait,xrJump,xrFlat,xrBook,xrHelp;
        bool xrGrabLeft,xrGrabRight,xrPaging;
        float xrTurn;
        Vector3 xrMove, xrLeftAim, xrRightAim, xrPinned;
        XRHand xrLeft,xrRight;

        struct XRHand
        {
            public Device device;
            public bool connected,menu,primary,secondary,trigger,grip,click;
            public Vector2 stick;
            bool squeezing,triggerSeen,triggerMissing;
            public bool TriggerReleased=>!trigger && !triggerMissing;
            public bool Neutral=>!connected || TriggerReleased && !(menu || primary || secondary || grip || click ||
                squeezing || stick.magnitude>.01f);
            public bool SameSource(XRHand previous)=>connected==previous.connected &&
                (!connected || device.Equals(previous.device));
            public static XRHand Sample(XRNode side,XRHand previous)
            {
                var device=InputDevices.GetDeviceAtXRNode(side);
                // Remember the capability across missing samples, never across devices.
                var absent=new XRHand{device=previous.device,triggerSeen=previous.triggerSeen};
                if(!device.isValid)return absent;
                bool Button(InputFeatureUsage<bool> feature)=>device.TryGetFeatureValue(feature,out var down) && down;
                // The device can still be listed for a few frames after sleep.
                // Missing data must not count as the release of a held control.
                if(!device.TryGetFeatureValue(Feature.primary2DAxis,out var stick) &&
                    !device.TryGetFeatureValue(Feature.primaryButton,out _))return absent;
                bool axis=device.TryGetFeatureValue(Feature.trigger,out var pull);
                bool button=device.TryGetFeatureValue(Feature.triggerButton,out var pressed);
                // A profile may have only one trigger channel, or none. Loss of
                // both after a valid read cannot clear the neutral-input gate.
                bool missing=!axis && !button && previous.triggerSeen && device.Equals(previous.device);
                device.TryGetFeatureValue(Feature.grip,out var squeeze);
                return new XRHand{
                    device=device,connected=true,menu=Button(Feature.menuButton),primary=Button(Feature.primaryButton),secondary=Button(Feature.secondaryButton),
                    triggerSeen=axis || button || missing,triggerMissing=missing,
                    trigger=button && pressed || axis && pull>.55f,grip=Button(Feature.gripButton)||squeeze>.55f,
                    squeezing=axis && pull>.18f || squeeze>.18f,
                    click=Button(Feature.primary2DAxisClick),
                    stick=stick.normalized*Mathf.InverseLerp(.18f,.96f,stick.magnitude)
                };
            }
            public void Pulse(float strength)
            {
                if(connected && device.isValid && device.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse)
                    device.SendHapticImpulse(0,strength,.045f);
            }
        }

        // The driver's camera is never used as the locomotion transform. Its local
        // six-axis pose is owned by XR, including the before-render sample.
        void InstallXR()
        {
            if(!Headset)return;
#if UNITY_ANDROID && !UNITY_EDITOR
            resumeProbe=PreviewFlag("stationResumeProbe");
            journey=PreviewFlag("stationReplayProbe")?2:1;
            campaignProbe=resumeProbe || journey==2 || PreviewFlag("stationCampaignProbe");
            if(campaignProbe)Time.captureFramerate=30;
#endif
            pauseProbe=PreviewFlag("stationPauseProbe");
            var rig=new GameObject("Meridian XR Origin");
            rig.SetActive(false);
            xrRoot=rig.transform;
            xrRoot.localScale=Vector3.one*TrackingScale;
            var offset=MeridianKit.Child(xrRoot,"Camera Offset");
            xrOrigin=MeridianKit.Child(offset,"Eye reference");
            view.transform.SetParent(xrOrigin,false);
            view.gameObject.tag="MainCamera";
            var driver=view.gameObject.AddComponent<TrackedPoseDriver>();
            driver.trackingType=TrackedPoseDriver.TrackingType.RotationAndPosition;
            driver.updateType=TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            driver.positionInput=new InputActionProperty(new InputAction("Head position",binding:"<XRHMD>/centerEyePosition",expectedControlType:"Vector3"));
            driver.rotationInput=new InputActionProperty(new InputAction("Head rotation",binding:"<XRHMD>/centerEyeRotation",expectedControlType:"Quaternion"));
            var origin=rig.AddComponent<XROrigin>();
            origin.Camera=view;
            origin.CameraFloorOffsetObject=offset.gameObject;
            origin.CameraYOffset=0;
            origin.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Device;
            if(!FindFirstObjectByType<PXR_Manager>())rig.AddComponent<PXR_Manager>();
            rig.SetActive(true);
            xrLeftDot=Ball("Salt aim",.022f,kit.Mat("ice"));
            xrRightDot=Ball("Plume aim",.022f,kit.Mat("sun"));
            xrLeftDot.gameObject.SetActive(false);
            xrRightDot.gameObject.SetActive(false);
            BuildXRPanel();
            Debug.Log("[Meridian XR] PICO camera and dual aim installed. Stereo "+XRSettings.isDeviceActive);
        }

        // PICO's system overlay can take XR input without Android pausing the
        // activity. All three signals must agree before the game can resume.
        void OnEnable()
        {
            if(!Headset)return;
            PXR_Plugin.System.FocusStateLost+=LosePicoFocus;
            PXR_Plugin.System.FocusStateAcquired+=GainPicoFocus;
        }

        void OnDisable()
        {
            if(!Headset)return;
            PXR_Plugin.System.FocusStateLost-=LosePicoFocus;
            PXR_Plugin.System.FocusStateAcquired-=GainPicoFocus;
            pauseOpen=false;
            RestoreXRClock(false);
            SetXRClock(false);
        }

        void LosePicoFocus(){xrPicoFocus=false;SuspendXR();}
        void GainPicoFocus(){xrPicoFocus=true;}
        void OnApplicationPause(bool paused)
        {
            if(paused && !pauseOpen)SaveCampaign(true);
            xrPaused=paused;
            if(!Headset)
            {
                if(paused && (inPrelude || preludeRelease))preludeInputLost=true;
                return;
            }
            if(paused)SuspendXR();
        }
        void OnApplicationFocus(bool focused)
        {
            if(!focused && !pauseOpen)SaveCampaign(true);
            xrFocus=focused;
            if(!Headset)
            {
                if(!focused && (inPrelude || preludeRelease))preludeInputLost=true;
                return;
            }
            if(!focused)SuspendXR();
        }

        string xrResumeHint=>!xrLeft.connected && !xrRight.connected?
            "Paused    /    Connect a controller":"Paused    /    Release buttons and center sticks";

        void CancelXRInput()
        {
            pausePressed=false;
            pauseWait=true;
            xrStick=default;
            comfortPressed=false;
            comfortRelease=true;
            snapLatched=true;
            preludeForward=0;
            preludeArmed=false;
            xrStart=xrLab=xrObserve=xrJump=xrUse=xrLower=xrHigher=xrFlat=xrWait=false;
            xrBook=xrPaging=xrHelp=xrGrabLeft=xrGrabRight=xrPin=false;
            xrMove=Vector3.zero;
            CancelDraw();
            xrTurn=arrowSpeed=0;
        }

        // Menu pause and headset suspension can overlap. Capture the pre-pause
        // clock only once and restore it when the last owner releases it.
        void SetXRClock(bool stopped)
        {
            if(stopped==xrClockStopped)return;
            xrClockStopped=stopped;
            if(stopped)
            {
                xrPreviousScale=Time.timeScale;
                xrAudioWasPaused=AudioListener.pause;
            }
            Time.timeScale=stopped?0:xrPreviousScale;
            AudioListener.pause=stopped || xrAudioWasPaused;
        }

        void SuspendXR()
        {
            if(!xrFocus || xrPaused || !xrPicoFocus)xrCentered=false;
            if(xrSuspended)return;
            CancelXRInput();
            xrSuspended=true;
            // The schedule uses deltaTime, but dialogue and musical replies
            // also read Time.time directly. Preserve both clocks and the mix.
            SetXRClock(true);
            Debug.Log(System.FormattableString.Invariant($"[Meridian XR] suspended time={elapsed:F2}"));
        }

        void RestoreXRClock(bool announce)
        {
            if(!xrSuspended)return;
            xrSuspended=false;
            SetXRClock(pauseOpen);
            if(announce)Debug.Log(System.FormattableString.Invariant($"[Meridian XR] resumed time={elapsed:F2}"));
        }

        void CalibrateXR()
        {
            if(xrCentered || !xrFocus)return;
            var hmd=InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if(!hmd.isValid || !hmd.TryGetFeatureValue(Feature.devicePosition,out var p) ||
                !hmd.TryGetFeatureValue(Feature.deviceRotation,out var q))return;
            if(hmd.TryGetFeatureValue(Feature.centerEyePosition,out var center))p=center;
            if(hmd.TryGetFeatureValue(Feature.centerEyeRotation,out var eyes))q=eyes;
            var ahead=Vector3.ProjectOnPlane(q*Z,Y);
            if(ahead.sqrMagnitude<.001f)return;
            var baseRotation=Quaternion.Inverse(Quaternion.LookRotation(ahead,Y));
            xrOrigin.SetLocalPositionAndRotation(baseRotation*(-p),baseRotation);
            xrCentered=true;
            Debug.Log("[Meridian XR] Head reference set. Left "+xrLeft.connected+" Right "+xrRight.connected);
        }

        void XRTitle()
        {
            // A fixed arrival balcony. Head tracking stays active in the menu.
            xrRoot.SetPositionAndRotation(new Vector3(0,4.68f,13.52f)*U,Quaternion.identity);
            view.cullingMask=~(1<<InteriorLayer);
            ShowXRPanel();
        }

        void XREye(float dt)
        {
            float squash=shape.flatten01;
            Vector3 centre=position+Normal*Mathf.Lerp(.78f,.213f,squash);
            // The sampler already smooths the transport. A second lag here
            // would put the eyes under the disc during ascent.
            if(dt<=0 || carrier>=0){eyePosition=centre;eyeSpeed=Vector3.zero;}
            else eyePosition=Vector3.SmoothDamp(eyePosition,centre,ref eyeSpeed,.073f,175,dt);
            // Only the transported body frame eases. No artificial pitch, launch
            // yaw, head filtering, forced zoom or camera roll on Pip's ascent.
            var desired=(transit>0 || listening)?Quaternion.identity:surfaceFrame;
            var current=xrRoot.rotation;
            float speed=Vector3.Dot(current*Y,desired*Y)<.997f?48f:83f;
            if(reducedMotion)speed*=.5f;
            var next=dt<=0?desired:Quaternion.RotateTowards(current,desired,dt*speed);
            xrRoot.SetPositionAndRotation(eyePosition,next);
            // Preserve head translation until a solid would be crossed.
            var actual=view.transform.position;
            xrRoot.position+=LabHabitat.PodClearance(actual,position);
            actual=view.transform.position;
            LabHabitat.SelectLocal(actual);
            float gap=LabHabitat.Clearance(actual);
            if(gap<.118f)xrRoot.position+=LabHabitat.Normal(actual)*(.118f-gap);
            view.cullingMask=~(1<<InteriorLayer);
            skin.SetFloat("_Eye",1);
            if(AtFinder || finder>0)
            {
                var unused=view.transform.rotation;
                float unusedFov=0;
                TrackCourier(dt,ref unused,ref unusedFov);
            }
            UpdateGuide();
            ShowXRPanel();
        }

        bool XRSinging=>!Expired && (PlayingCall || !opened && haveAster && haveBrine && Close(Lock,1.38f) ||
            !witnessed && answers==3 && Near(bay.reader,.85f) && call>0 && Near(bay.crew[Soo],1.9f));

        void ReadXR()
        {
            if(!xrFocus || xrPaused || !xrPicoFocus){SuspendXR();return;}
            var oldLeft=xrLeft;
            var oldRight=xrRight;
            xrLeft=XRHand.Sample(XRNode.LeftHand,oldLeft);
            xrRight=XRHand.Sample(XRNode.RightHand,oldRight);
            CalibrateXR();
#if MERIDIAN_ROUTE_QA && UNITY_ANDROID && !UNITY_EDITOR
            RouteInput();
#elif UNITY_ANDROID && !UNITY_EDITOR
            if(campaignProbe)CampaignInput();
#endif
            // X means wait with two hands and jump with only the left. A held
            // control must not cross that boundary or complete a pending tap.
            bool useLeft=!xrForceSolo || !xrRight.connected;
            bool changed=(oldLeft.connected || oldRight.connected) &&
                (!xrRight.SameSource(oldRight) || useLeft && !xrLeft.SameSource(oldLeft));
            bool idle=xrRight.Neutral && (!useLeft || xrLeft.Neutral);
            if(!xrRight.connected && !xrLeft.connected || (changed || xrSuspended || !oldLeft.connected && !oldRight.connected) && !idle)
            {
                SuspendXR();
                ShowXRPanel();
                return;
            }
            if(changed)CancelXRInput();
            RestoreXRClock(true);
            bool single=xrForceSolo || !xrLeft.connected || !xrRight.connected;
            bool singleLeft=single && !xrRight.connected;
            if(single!=xrSolo || singleLeft!=xrSoloLeft || flying || !xrFocus)xrPin=false;
            bool swapped=single && xrSolo && singleLeft!=xrSoloLeft;
            xrSolo=single;xrSoloLeft=singleLeft;
            if(inPrelude || preludeRelease)
            {
                // Read the physical buttons in PlayPrelude. A squeeze must
                // never also choose the garden, pin an arm or summon Pip.
                CancelXRInput();
                return;
            }
            XRHand main=singleLeft?xrLeft:xrRight;
            bool menu=main.menu || (!single && xrLeft.menu);
            if(pauseOpen || !arriving && (menu || main.primary && main.secondary || pauseProbe && main.trigger))
            {
                if(pauseOpen)PauseInput(main,idle,menu);
                else OpenPause();
                if(pauseOpen)ShowXRPanel();
                return;
            }
            bool press=main.primary;
            bool use=main.secondary;
            bool observe=xrSolo?(arriving?main.click:main.grip && (AtDock || UnderRoof || AtFinder)):xrLeft.secondary;
            bool triggered=main.trigger;
            xrStart=press || triggered;
            xrLab=use;
            xrObserve=observe || (arriving && !xrSolo && xrLeft.trigger);
            if(arriving)
            {
                // Holding grip while choosing A supports emulators which advertise
                // both hands even when only the right controller can be driven.
                if(press && xrRight.grip)xrForceSolo=true;
                xrIgnoreLaunch=press;xrIgnoreUse=use;xrWaitForRelease=triggered || xrLeft.trigger;
            }
            if(!press)xrIgnoreLaunch=false;
            if(!use)xrIgnoreUse=false;
            if(single?main.TriggerReleased:xrLeft.TriggerReleased && xrRight.TriggerReleased)xrWaitForRelease=false;
            xrJump=press && !xrIgnoreLaunch;
            xrUse=use && !xrIgnoreUse;
            bool chord=XRSinging;
            xrLower=chord && (single?main.trigger:xrLeft.trigger);
            xrHigher=chord && (single?main.grip:xrRight.trigger);
            xrFlat=!chord && !observe && (main.grip || (!single && xrLeft.grip));
            var button=single?main:xrLeft;
            var gesture=xrStick.Read(!swapped && !arriving && !Expired && xrFocus && button.connected,
                single,button.click,button.stick.x,button.stick.y,Time.unscaledTime);
            if(gesture==MeridianStick.Action.Compass)
            {
                xrGuiding=!xrGuiding;
                xrGuideUntil=Time.unscaledTime+2.6f;
                button.Pulse(.29f);
            }
            xrWait=single?gesture==MeridianStick.Action.Wait:xrLeft.primary;
            bool browsing=xrBook;
            xrBook=single?gesture==MeridianStick.Action.Journal:xrRight.click;
            if(xrBook && !browsing)xrPaging=true; // Opening with a sideways click keeps the current page.
            xrHelp=gesture==MeridianStick.Action.Help;
            var move=single?main.stick:xrLeft.stick;
            bool stop=xrWait || xrBook || single && button.click;
            // Flattening opens a precision strafe. In the plume the same
            // horizontal axis steers the membrane instead of spinning the body.
            bool lateral=single && (xrFlat || flying && (drifting || updraft));
            xrMove=stop?Vector3.zero:new Vector3(!single || lateral?move.x:0,0,move.y);
            xrTurn=stop || lateral?0:main.stick.x;
            if(Mathf.Abs(main.stick.x)<.28f)snapLatched=false;
            else if(stop || lateral || arriving || carrier>=0 || shuttle || listening)snapLatched=true;
            if(xrBook && Mathf.Abs(main.stick.x)>.65f)
            {
                if(!xrPaging)xrPage=(xrPage+(main.stick.x>0?1:Pages.Length-1))%Pages.Length;
                xrPaging=true;
            }
            else xrPaging=false;
            bool aim=!arriving && !Expired && !flying && !disguised && !chord && carrier<0 &&
                !listening && !Fasten && !xrBook && xrFocus;
            xrLeftAim=AimXR(xrLeft,xrLeftDot,aim && (!single || singleLeft) && xrLeft.connected);
            xrRightAim=AimXR(xrRight,xrRightDot,aim && !singleLeft && xrRight.connected);
            if(single && aim && gesture==MeridianStick.Action.Pin)
            {
                xrPin=!xrPin;
                xrPinned=singleLeft?xrLeftAim:xrRightAim;
                main.Pulse(.35f);
            }
            if(!aim && !xrBook)xrPin=false;
            if(xrPin)
            {
                if(singleLeft)xrRightAim=xrPinned;
                else xrLeftAim=xrPinned;
            }
            xrGrabLeft=aim && !xrWaitForRelease && (single && !singleLeft?xrPin:xrLeft.trigger);
            xrGrabRight=aim && !xrWaitForRelease && (singleLeft?xrPin:xrRight.trigger);
            if(xrGrabLeft && !left.held && !left.locked)xrLeft.Pulse(.25f);
            if(xrGrabRight && !right.held && !right.locked)xrRight.Pulse(.25f);
        }

        Vector3 AimXR(XRHand hand,Transform mark,bool active)
        {
            mark.gameObject.SetActive(active);
            Vector3 p=view.transform.position,direction=view.transform.forward;
            if(hand.connected)
            {
                if(hand.device.TryGetFeatureValue(Feature.devicePosition,out var at))
                {
                    var grip=xrOrigin.TransformPoint(at);
                    if(LabHabitat.Clearance(grip)>.065f && LabHabitat.Visible(p,grip))p=grip;
                }
                if(hand.device.TryGetFeatureValue(Feature.deviceRotation,out var q))
                    direction=xrOrigin.TransformDirection(q*Z);
            }
#if MERIDIAN_ROUTE_QA && UNITY_ANDROID && !UNITY_EDITOR
            if(routePoint.HasValue)direction=(routePoint.Value-p).normalized;
#elif UNITY_ANDROID && !UNITY_EDITOR
            if(campaignProbe && flightAim.HasValue)
            {
                var side=Vector3.Cross(Normal,flightAim.Value-position).normalized;
                direction=(flightAim.Value+side*(mark==xrLeftDot?-.053f:.053f)*U-p).normalized;
            }
#endif
            if(!active)return p+direction;
            var ray=new Ray(p,direction);
            Vector3 contact=LabHabitat.Aim(ray);
            float distance=Vector3.Distance(p,contact);
            float radius=Mathf.Clamp(distance*.006f,.012f,1.6f);
            mark.position=ray.GetPoint(Mathf.Max(0,distance-radius-.018f));
            mark.localScale=Vector3.one*radius*2;
            return contact;
        }
    }
}
#endif
