#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.InputSystem;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        bool inPrelude,preludeRelease,preludeInputLost,preludeArmed;
        float preludeTime,preludeForward;
        float preludeSquash,preludeReach;
        bool preludeCaught;
        RingPress preludeLeft,preludeRight;

        // The ring is within reach from second nine. A fresh press catches it
        // immediately. An earlier squeeze must start inside the scene and stay
        // down for 120 ms in reach. A button held through the title never counts.
        struct RingPress
        {
            bool armed,wasDown;
            float held;
            public bool Read(bool down,bool pressed,bool ready,float dt)
            {
                bool fresh=armed && (pressed || down && !wasDown);
                wasDown=down;
                if(!down)armed=true;
                held=armed && ready && down?held+dt:0;
                return ready && (fresh || held>=.12f);
            }
        }

        bool PreludeIdle(Keyboard key)
        {
            if(Headset)return xrRight.Neutral && (xrForceSolo && xrRight.connected || xrLeft.Neutral);
            var mouse=Mouse.current;
            return !key.anyKey.isPressed && !key.leftShiftKey.isPressed && !key.rightShiftKey.isPressed &&
                !mouse.leftButton.isPressed && !mouse.rightButton.isPressed &&
                !mouse.middleButton.isPressed && mouse.scroll.y.ReadValue()==0;
        }

        bool SelectPrelude(Keyboard key,float dt)
        {
            if(!Headset)return key.iKey.isPressed || key.iKey.wasPressedThisFrame;
            if(PreludeIdle(key))preludeArmed=true;
            var hand=xrSolo && !xrSoloLeft?xrRight:xrLeft;
            bool forward=preludeArmed && hand.connected && !hand.click && !hand.grip &&
                hand.stick.y>=.65f && Mathf.Abs(hand.stick.x)<.45f;
            preludeForward=forward?preludeForward+dt:0;
            return preludeForward>=(checkpoint==null?.5f:1.5f);
        }

        void ResetPreludeInput()
        {
            preludeArmed=preludeInputLost=preludeCaught=false;
            preludeTime=preludeForward=preludeSquash=preludeReach=0;
            preludeLeft=preludeRight=default;
        }

        void BeginPrelude()
        {
            ResetPreludeInput();
            inPrelude=true;
            preludeRelease=false;
            if(Headset)
            {
                CancelXRInput();
                xrPanelTime=0;
                ShowXRPanel();
            }
            ShowPrelude(0,0,0);
        }

        void FinishPrelude(Keyboard key)
        {
            ClosePrelude();
            inPrelude=false;
            preludeRelease=!PreludeIdle(key);
            ResetPreludeInput();
            if(Headset)
            {
                CancelXRInput();
                xrPanelTime=0;
            }
            EnterStation(true);
        }

        // Arrival returns before Watch, crew schedules and gameplay input.
        // Keep the XR pose live and advance only the scene's own clock.
        void PlayPrelude(Keyboard key,float dt)
        {
            if(!Headset && (!xrFocus || xrPaused || preludeInputLost))
            {
                if(xrFocus && !xrPaused && PreludeIdle(key))preludeInputLost=false;
                return;
            }
            if(preludeRelease)
            {
                if(PreludeIdle(key))preludeRelease=false;
                if(Headset)ShowXRPanel();
                return;
            }
            var main=xrSoloLeft?xrLeft:xrRight;
            if(Headset?main.primary:key.enterKey.isPressed)
            {
                FinishPrelude(key);
                return;
            }
            if(Headset)ShowXRPanel();
            bool squash=Headset?main.grip || !xrSolo && xrLeft.grip:
                key.leftShiftKey.isPressed || key.rightShiftKey.isPressed;
            preludeSquash=Mathf.MoveTowards(preludeSquash,preludeTime<5 && squash?1:0,dt*4);
            preludeTime=Mathf.Min(preludeTime+dt,preludeCaught?25:10);
            if(!preludeCaught)
            {
                bool ready=preludeTime>=9;
                bool l=preludeLeft.Read(Headset?xrLeft.trigger && (!xrSolo || xrSoloLeft):Mouse.current.leftButton.isPressed,
                    !Headset && Mouse.current.leftButton.wasPressedThisFrame,ready,dt);
                bool r=preludeRight.Read(Headset?xrRight.trigger:Mouse.current.rightButton.isPressed,
                    !Headset && Mouse.current.rightButton.wasPressedThisFrame,ready,dt);
                preludeCaught=l || r;
                if(Headset && preludeCaught)(l?xrLeft:xrRight).Pulse(.33f);
            }
            preludeReach=Mathf.MoveTowards(preludeReach,preludeCaught && preludeTime<12?1:0,dt*3.4f);
            ShowPrelude(preludeTime,Mathf.SmoothStep(0,1,preludeSquash),Mathf.SmoothStep(0,1,preludeReach));
            if(preludeTime>=25)FinishPrelude(key);
        }
    }
}
#endif
