#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using StationInvaders.UI;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        enum ComfortPage { Closed, Turning, Motion }
        ComfortPage comfortPage;
        bool comfortRelease, comfortPressed, reducedMotion, snapLatched;
        float comfortStart, snapDegrees;
        int turnChoice;
        bool motionChoice;

        void LoadComfort()
        {
#if !MERIDIAN_ROUTE_QA
            if(!Headset)return;
            snapDegrees=ComfortSettings.SnapTurn?ComfortSettings.SnapAngle:0;
            reducedMotion=ComfortSettings.ReducedMotion;
            Debug.Log($"[Comfort] loaded snap={snapDegrees} reduced={reducedMotion}");
            if(!ComfortSettings.Configured)OpenComfort();
#endif
        }

        void OpenComfort()
        {
            var angles=ComfortSettings.SnapAngles;
            turnChoice=snapDegrees==0?angles.Length:System.Array.IndexOf(angles,snapDegrees);
            motionChoice=reducedMotion;
            comfortPage=ComfortPage.Turning;
            newGameHold=0;
            CancelXRInput();
            Debug.Log("[Comfort] settings opened");
        }

        string ComfortCaption()
        {
            var angles=ComfortSettings.SnapAngles;
            string turning=turnChoice==angles.Length?"Smooth":"Snap "+angles[turnChoice]+" degrees";
            bool first=comfortPage==ComfortPage.Turning;
            return "SETTINGS   /   VR COMFORT     "+(first?"1 of 2":"2 of 2")+"\n"+
                (first?">  ":"")+"Turning     "+turning+"\n"+
                (first?"":">  ")+"Reduced motion     "+(motionChoice?"On":"Off")+"\n"+
                (first?"Snap turns once per stick tilt.":"Slows smooth turns and automatic rotation.")+"\n"+
                "Tap trigger to change    /    Hold to "+(first?"advance":"save");
        }

        // A tap is committed on release. Consume the entire hold and require
        // neutral input before another menu action or gameplay is allowed.
        bool ComfortInput(XRHand hand,out bool triggerTap)
        {
            triggerTap=false;
#if MERIDIAN_ROUTE_QA
            return false;
#else
            if(comfortRelease)
            {
                if(hand.Neutral && (xrSolo || xrLeft.Neutral))comfortRelease=false;
                return true;
            }
            if(hand.trigger)
            {
                if(!comfortPressed){comfortStart=Time.unscaledTime;comfortPressed=true;}
                if(Time.unscaledTime-comfortStart>=1f)
                {
                    if(comfortPage==ComfortPage.Closed)OpenComfort();
                    else if(comfortPage==ComfortPage.Turning)comfortPage=ComfortPage.Motion;
                    else
                    {
                        var angles=ComfortSettings.SnapAngles;
                        ComfortSettings.SnapTurn=turnChoice<angles.Length;
                        if(turnChoice<angles.Length)ComfortSettings.SnapAngle=angles[turnChoice];
                        ComfortSettings.ReducedMotion=motionChoice;
                        ComfortSettings.Configured=true;
                        ComfortSettings.Save();
                        comfortPage=ComfortPage.Closed;
                        LoadComfort();
                        Debug.Log("[Comfort] settings saved");
                    }
                    comfortPressed=false;
                    comfortRelease=true;
                    hand.Pulse(.24f);
                }
                return true;
            }
            if(comfortPressed && hand.TriggerReleased)
            {
                comfortPressed=false;
                if(comfortPage==ComfortPage.Closed)
                {
                    triggerTap=true;
                    return false;
                }
                if(comfortPage==ComfortPage.Turning)
                    turnChoice=(turnChoice+1)%(ComfortSettings.SnapAngles.Length+1);
                else motionChoice=!motionChoice;
                hand.Pulse(.12f);
            }
            return comfortPressed || comfortPage!=ComfortPage.Closed;
#endif
        }

        void TurnXR(float dt)
        {
            if(snapDegrees==0)
            {
                arrowSpeed=Mathf.MoveTowards(arrowSpeed,xrTurn*(reducedMotion?34:68),dt*360);
                surfaceFrame*=Quaternion.AngleAxis(arrowSpeed*dt,Y);
                return;
            }
            if(transit>0 || listening || snapLatched || Mathf.Abs(xrTurn)<.7f)return;
            snapLatched=true;
            var yaw=Quaternion.AngleAxis(Mathf.Sign(xrTurn)*snapDegrees,Y);
            surfaceFrame*=yaw;
            // Rotate the rig with the body, bypassing only the automatic yaw
            // easing. The tracked camera's local pose is still owned by OpenXR.
            xrRoot.rotation*=yaw;
        }
    }
}
#endif
