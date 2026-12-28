#define UNITY_ANDROID
#pragma warning disable CS0649, CS0169, CS0414
// Compiled by Test-MeridianControls.ps1. Hardware samples, scene geometry and
// clocks are fixtures. The game decides how to interpret them.
// This is an input and guidance regression test, not a physics or headset test.
namespace StationInvaders.Lab
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;
    using static Mathf;
    using Choice = MeridianStick.Action;

    static class Mathf
    {
        internal static float Abs(float x)=>Math.Abs(x);
        internal static float Max(float x,float y)=>Math.Max(x,y);
        internal static int Min(int x,int y)=>Math.Min(x,y);
        internal static float Min(float x,float y)=>Math.Min(x,y);
        internal static float MoveTowards(float a,float b,float d)=>a+Math.Clamp(b-a,-d,d);
        internal static float SmoothStep(float a,float b,float x)=>a+(b-a)*x*x*(3-2*x);
        internal static int CeilToInt(float x)=>(int)Math.Ceiling(x);
        internal static int RoundToInt(float x)=>(int)Math.Round(x);
        internal static float InverseLerp(float a,float b,float x)=>Math.Clamp((x-a)/(b-a),0,1);
    }

    public partial class ControlCheck
    {
        void CancelDraw(){}
        /*LIVE*/

        struct Vector2
        {
            public float x,y;
            public Vector2(float x,float y){this.x=x;this.y=y;}
            public float magnitude=>MathF.Sqrt(x*x+y*y);
            public Vector2 normalized=>magnitude>0?this*(1/magnitude):default;
            public static Vector2 operator *(Vector2 v,float f)=>new(){x=v.x*f,y=v.y*f};
        }
        struct Vector3
        {
            public float x,y,z;
            public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
            public float sqrMagnitude=>x*x+y*y+z*z;
            public float magnitude=>MathF.Sqrt(sqrMagnitude);
            public static Vector3 zero=>default;
            public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;
            public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
            public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
            public static Vector3 operator *(Vector3 a,float k)=>new(a.x*k,a.y*k,a.z*k);
            public static Vector3 operator /(Vector3 a,float k)=>new(a.x/k,a.y/k,a.z/k);
        }
        struct Quaternion
        {
            public static Quaternion Inverse(Quaternion q)=>q;
            public static Vector3 operator *(Quaternion q,Vector3 p)=>p;
        }
        enum XRNode { LeftHand,RightHand }
        record InputFeatureUsage<T>(Func<Device,T> Value);
        static class Feature
        {
            public static InputFeatureUsage<bool> menuButton=new(d=>false),primaryButton=new(d=>d.primary),secondaryButton=new(d=>d.secondary),
                triggerButton=new(d=>d.trigger),gripButton=new(d=>d.grip),primary2DAxisClick=new(d=>d.click);
            public static InputFeatureUsage<float> trigger=new(d=>d.pull),grip=new(d=>d.squeeze);
            public static InputFeatureUsage<Vector2> primary2DAxis=new(d=>d.stick);
        }
        struct Device
        {
            public bool isValid,primary,secondary,trigger,grip,click,missing;
            public bool noTriggerButton,noTriggerAxis;
            public int id;
            public bool Equals(Device other)=>id==other.id;
            public float pull,squeeze;
            public Vector2 stick;
            public bool TryGetFeatureValue<T>(InputFeatureUsage<T> feature,out T value)
            {
                bool readable=!missing && !(noTriggerButton && ReferenceEquals(feature,Feature.triggerButton)) &&
                    !(noTriggerAxis && ReferenceEquals(feature,Feature.trigger));
                value=readable?feature.Value(this):default;
                return readable;
            }
            public struct Capabilities { public bool supportsImpulse; }
            public bool TryGetHapticCapabilities(out Capabilities caps){caps=default;return false;}
            public void SendHapticImpulse(int channel,float strength,float duration){}
        }
        static class InputDevices
        {
            public static Device left,right;
            public static Device GetDeviceAtXRNode(XRNode side)=>side==XRNode.LeftHand?left:right;
        }
        static class Time { public static int captureFramerate; public static float time=100,unscaledTime,timeScale=1,unscaledDeltaTime=1f/30; }
        static class AudioListener { public static bool pause; }
        static class Debug
        {
            public static List<string> lines=new();
            public static void Log(string text)=>lines.Add(text);
        }
        static class PXR_Plugin
        {
            public static class System { public static Action FocusStateLost,FocusStateAcquired; }
        }
        float arrowSpeed;
        void ShowXRPanel(){}
        // The offline controller fixture has no menu, persistence or scene objects.
        bool pauseOpen,pauseWait,pausePressed,comfortPressed,comfortRelease,snapLatched;
        bool campaignProbe=false,pauseProbe=false;
        enum ComfortPage { Closed }
        ComfortPage comfortPage=ComfortPage.Closed;
        object checkpoint=null;
        float retryAfter=0;
        string ContinueLabel=>"Continue";
        void SaveCampaign(bool force){}
        void CampaignInput()=>throw new InvalidOperationException();
        void PauseInput(XRHand hand,bool idle,bool menu){}
        void OpenPause()=>pauseOpen=true;
        string PauseCaption()=>"";
        string ComfortCaption()=>"";
        string GumHint()=>null;
        bool AtLaunchLane=>false;
        bool Jammed=>false;
        bool primedClip;
        Vector3 castSite=default,upperStop=new Vector3(-4.23f,8.5f,-8.52f);
        bool ThrustLeg(out Leg result){result=default;return false;}
        bool GumLeg(out Leg result){result=default;return false;}
        void CalibrateXR(){}
        Vector3 aimPoint;
        Vector3 AimXR(XRHand hand,Transform dot,bool active)=>active?aimPoint:default;

        // Deck positions in metres, converted to scene coordinates for Near().
        const float U=30;
        const int Soo=2;
        class Transform
        {
            public string name;
            public Vector3 position,localPosition;
            public Transform transform=>this;
            public Transform(float x=100,float y=100,float z=100)
            {
                localPosition=new(x,y,z);
                position=localPosition*U;
            }
        }
        class Bay
        {
            public Transform reader=new(-3.55f,.012f,-7),tool=new(4.05f,.968f,-4),isolation=new(5,1.2f,5),
                lift=new(-4.23f,.045f,-8.52f),lure=new(),coffee=new(),launch=new();
            public Transform[] samples={new(5,.55f,7.75f),new(-4.6f,8.69f,-7.25f)};
            public Transform[] crew={new(),new(),new(-3.55f,.1f,-7)};
        }
        Bay bay=new();
        Transform scarab=new();
        class Arm { public bool held,locked; }
        Arm left=new(),right=new();
        class Shape { public float flatten01; }
        Shape shape=new();
        Vector3 Here=Berth,Y=new(0,1,0);
        Vector3 position { get=>Here*U; set=>Here=value/U; }
        Quaternion surfaceFrame;
        // Null desktop inputs intentionally fail if the XR branch reads them.
        bool Headset=true;
        class Keyboard
        {
            public Keyboard oKey,yKey,zKey,iKey,aKey,dKey,wKey,sKey,spaceKey,vKey,leftArrowKey,rightArrowKey;
            public Keyboard enterKey,lKey,cKey,leftShiftKey,rightShiftKey,anyKey;
            public bool isPressed,wasPressedThisFrame;
        }
        class Mouse
        {
            public static Mouse current;
            public Keyboard leftButton,rightButton,middleButton;
            public Mouse scroll,y;
            public float ReadValue()=>0;
        }
        Vector3 pickup;
        Quaternion departure;
        bool firstPerson,oHeld,zHeld,yHeld,iHeld,muteFeed,requested;
        bool[] sleeping=new bool[3];
        int portrait;
        float transit;
        bool arriving,Expired,AtDock,UnderRoof,AtFinder,PlayingCall,listening,disguised,drifting,xrGuiding;
        bool haveBrine,haveAster,updraft,opened,brood,witnessed,clip,flying,shuttle,north,hunting,gas;
        bool ByChild,saved,carrying,safe=true,showWords,Paired;
        bool[] chasing=new bool[2];
        string[] Pages=new string[12],Notes=new string[12];
        int answers,echoStep,beat,Day=2,xrPage,carrier=-1,logs;
        float xrGuideUntil,call,charge,tray,opening,service,liftHeight,stun,cooldown,until,gratitude,elapsed=40;
        float captionUntil,Buffer=20,cold,tension,diaryUntil;
        string notice,exchange,reward;
        string Invitation()=>"";

        int count;
        void LegAt(float x,float y,float z,string expected)
        {
            Here=new Vector3(x,y,z);
            var target=NextLeg();
            if(target.label!=expected)throw new Exception(count+" expected "+expected+" got "+target.label);
            if(!float.IsFinite(target.point.magnitude))throw new Exception("Invalid target " + expected);
            if((expected=="R-12" || expected=="Lift down") && target.point.y<8)
                throw new Exception("Expected upper deck for "+expected);
            if(expected=="Red plate" && target.point.y>1)throw new Exception("Expected lower deck");
            count++;
        }
        int VerifyGuide()
        {
            service=0; opening=0; flying=false;
            LegAt(0,0,-10.85f,"Basil lane");
            LegAt(.35f,0,-8.81f,"Basil");
            LegAt(3.47f,0,-8.84f,"Tray lane");
            LegAt(0,0,14.6f,"Salt coil");
            charge=26;
            LegAt(-4,0,17,"Brine");
            charge=0;
            LegAt(-6,0,22,"Salt coil");
            haveBrine=true;
            LegAt(-6,0,22,"Plume");
            updraft=true;
            LegAt(5.25f,1,24.6f,"Aster");
            updraft=false;
            LegAt(5.25f,3.79f,30.28f,"Aster");
            haveAster=true;
            LegAt(5.25f,3.79f,30.28f,"Echo seal");
            opened=true;
            LegAt(5,0,31,"Vault entry");
            LegAt(0,0,32.8f,"Nursery");
            brood=true;
            LegAt(0,0,43.74f,"Lab sled");
            LegAt(0,0,14.6f,"South sled");
            LegAt(4.095f,0,-4,"Wait here");
            tray=1;
            LegAt(4.095f,0,-4,"Open tray");
            clip=true;
            LegAt(4.095f,.93f,-4,"B approach");
            LegAt(4.095f,0,4.27f,"Align B");
            LegAt(5,0,4.43f,"Flatten");
            opening=1;
            LegAt(5,0,4.43f,"B entry");
            LegAt(5,0,5.47f,"Culture B");
            LegAt(5,.36f,7.47f,"Culture B");
            answers=1;
            LegAt(5,.36f,7.47f,"B exit");
            LegAt(5,0,4.44f,"Launch");
            LegAt(4.18f,0,3.82f,"Lift");

            service=32;
            LegAt(-4.2f,.09f,-8.51f,"R-12");
            liftHeight=8.41f; bay.lift.position+=Y*(liftHeight*U);
            LegAt(-4.2f,8.5f,-8.51f,"R-12");
            answers=3;
            LegAt(-4.2f,8.5f,-7.58f,"Lift down");

            LegAt(-4.2f,8.5f,-8.51f,"Red plate");
            liftHeight=0;
            LegAt(-4.2f,.09f,-8.51f,"Red plate");
            witnessed=true;
            LegAt(-3.86f,.02f,-6.95f,"Families");
            brood=false;
            LegAt(-3.86f,.02f,-6.95f,"Garden sled");
            return count;
        }

        class CheckStick
        {
            int count;
            MeridianStick stick;
            void Step(Choice expected,bool solo,bool pressed,float t,float x=0,float y=0,bool enabled=true) {
                Choice actual=stick.Read(enabled,solo,pressed,x,y,t);
                if(actual!=expected)throw new Exception(count+" expected "+expected+" got "+actual);
                count++;
            }
            public int Verify()
            {
                Step(Choice.Pending,true,true,0);
                Step(Choice.Pin,true,false,.08f);
                Step(Choice.None,true,false,.12f);
                Step(Choice.Pending,true,true,1);
                Step(Choice.Compass,true,true,1.61f);
                Step(Choice.Release,true,true,2);
                Step(Choice.None,true,false,2.1f);
                Step(Choice.Compass,true,true,3,0,1);
                Step(Choice.None,true,false,3.2f);
                Step(Choice.Wait,true,true,4,0,-1);
                Step(Choice.Wait,true,true,4.68f);
                Step(Choice.None,true,false,5);
                Step(Choice.Journal,true,true,6,1,0);
                Step(Choice.Journal,true,true,7,-1,0);
                Step(Choice.None,true,false,8);
                Step(Choice.Pending,false,true,9);
                Step(Choice.Compass,false,false,9.22f);
                Step(Choice.Pending,false,true,10);
                Step(Choice.Help,false,true,11);
                Step(Choice.None,false,false,12);
                Step(Choice.Pending,true,true,13);
                Step(Choice.None,true,false,14,0,0,false);
                Step(Choice.Release,true,true,15,0,0,false);
                Step(Choice.None,true,false,16);
                Step(Choice.Pending,true,true,17);
                Step(Choice.Release,false,true,18);
                Step(Choice.None,false,false,19);
                return count;
            }
        }

        // Feed raw controller feature values through XRHand.Sample and ReadXR.
        // The two synthetic aim points represent different, reachable ray hits.
        bool leftHand;
        int fps,checks;
        void Frame(float x=0,float y=0,bool click=false,bool jump=false,bool use=false,bool grip=false,
            bool trigger=false,float pull=0,float squeeze=0,bool dual=false)
        {
            Time.unscaledTime+=1f/fps;
            var main=new Device { isValid=true,stick=new(){x=x,y=y},click=click,primary=jump,secondary=use,
                grip=grip,trigger=trigger,pull=pull,squeeze=squeeze };
            var other=new Device { isValid=dual };
            InputDevices.left=leftHand?main:other;
            InputDevices.right=leftHand?other:main;
            ReadXR();
        }
        void Check(bool ok,string label)
        {
            if(!ok)throw new Exception($"{label}, {(leftHand?"left":"right")} at {fps} Hz");
            checks++;
        }
        int Play(bool leftSide,int rate)
        {
            leftHand=leftSide;
            fps=rate;
            Time.unscaledTime=0;
            arriving=true;
            Frame(jump:true,trigger:true);
            Check(!xrStart && !xrJump,"Reject held input on connection");
            Frame();
            Frame(jump:true,trigger:true);
            Check(xrSolo && xrSoloLeft==leftHand && xrStart && !xrJump,"Start");
            Check(JumpLabel==(leftHand?"X":"A") && UseLabel==(leftHand?"Y":"B"),"Printed buttons");
            arriving=false;
            Frame(jump:true,trigger:true);
            Check(!xrJump && !xrGrabLeft && !xrGrabRight,"No accidental launch or grab on spawn");
            Frame();
            Frame(use:true);
            Check(xrUse && !xrJump,"Use");
            Frame(.179f,pull:.54f,squeeze:.54f);
            Check(xrTurn==0 && !xrFlat && !xrGrabLeft && !xrGrabRight,"Stick and analog dead zones");
            Frame(.96f);
            Check(xrTurn>.99f && xrMove.magnitude==0,"Turn in place");
            Frame(.96f,squeeze:.56f);
            Check(xrFlat && xrMove.x>.99f && xrTurn==0,"Flatten to strafe under seal");
            flying=updraft=true;
            Frame(-1);
            Check(xrMove.x<-.99f && xrTurn==0,"Steer in plume");
            flying=updraft=false;

            aimPoint=new(1,0,0);
            Frame(click:true);
            Check(!xrGrabLeft && !xrGrabRight && !xrPin,"Pin pending");
            Frame();
            Check(xrPin && xrGrabLeft!=leftHand && xrGrabRight==leftHand,"Pin opposite arm");
            aimPoint=new(-1,0,0);
            Frame(y:-1,pull:.56f);
            Check(xrGrabLeft && xrGrabRight && xrMove.z<-.99f && !xrJump,"Draw with both arms");
            Check(xrLeftAim.x==(leftHand?-1:1) && xrRightAim.x==-xrLeftAim.x,"Two distinct anchors");
            Frame(y:-1,trigger:true,jump:true);
            Check(xrJump && xrGrabLeft && xrGrabRight,"Launch while drawing");
            flying=true;
            Frame();
            Check(!xrPin && !xrGrabLeft && !xrGrabRight,"Clear pin in flight");
            flying=false;

            for(int i=0;i<rate;i++)Frame(click:true);
            Frame();
            Check(xrGuiding && !xrPin,"Long click toggles once, no release pin");
            Frame(y:1,click:true);
            Check(!xrGuiding && xrMove.magnitude==0,"Up click toggles compass");
            Frame();
            Frame(y:-1,click:true);
            Check(xrWait && !xrPin && xrMove.magnitude==0,"Wait without retreat");
            Frame(click:true);
            Check(xrWait,"Wait latched at neutral");
            Frame();
            Frame(1,click:true);
            Check(xrBook && xrPage==0 && xrTurn==0,"Journal opens without paging");
            Frame(click:true);
            Frame(1,click:true);
            Frame(1,click:true);
            Check(xrPage==1 && xrTurn==0,"One page per flick");
            Frame();
            Check(!xrBook && !xrPin,"Journal release");
            Frame(click:true);
            xrFocus=false;
            Frame();
            xrFocus=true;
            Frame();
            Check(!xrPin && !xrGrabLeft && !xrGrabRight,"Focus interruption cancels tap");

            AtDock=true;
            Frame(grip:true);
            Check(xrObserve && !xrFlat,"Pip at dock");
            PerchInput(null,null);
            Check(requested,"Wait for Pip");
            Frame();
            PerchInput(null,null);
            Check(requested,"Pickup survives grip release");
            Frame(y:1);
            PerchInput(null,null);
            Check(!requested,"Moving cancels pickup");
            AtDock=false;
            UnderRoof=true;
            Frame(grip:true);
            PerchInput(null,null);
            Check(listening && !xrFlat,"Perch on ceiling");
            Frame();
            PerchInput(null,null);
            Check(listening,"Listen hands-free");
            Frame(grip:true);
            PerchInput(null,null);
            Check(!listening,"Dismiss perch");
            UnderRoof=false;
            AtFinder=true;
            Frame(grip:true);
            Check(xrObserve && !xrFlat,"Firefly viewer");
            AtFinder=false;
            haveAster=haveBrine=true;
            Here=Lock;
            for(int stage=0;stage<2;stage++)
            {
                Frame(trigger:true);
                Check(xrLower && !xrHigher && !xrGrabLeft && !xrGrabRight,"Sing low");
                Frame();
                Frame(grip:true);
                Check(!xrLower && xrHigher && !xrFlat,"Sing high");
                Frame();
                opened=true;
                Here=bay.reader.position/U;
                answers=3;
                call=10;
            }
            return checks;
        }

        int CheckTransitions(List<string> problems)
        {
            fps=72;
            arriving=true;
            Frame(dual:true);
            Check(!xrSolo,"Both controllers present");
            Frame(dual:true,grip:true,jump:true);
            arriving=false;
            Frame(dual:true);
            Check(xrSolo && !xrSoloLeft,"Emulator forced right hand");
            Frame(dual:true,click:true);
            Frame(dual:true);
            Check(xrGrabLeft && !xrGrabRight,"Emulator pin");
            xrForceSolo=false;
            Frame(dual:true);
            Check(!xrPin && !xrSolo,"Changing mode clears pin");
            Frame();
            Frame(click:true);
            leftHand=true;
            Frame();
            Check(xrSolo && xrSoloLeft,"Hot swap right to left");
            if(xrPin || xrGrabLeft || xrGrabRight)
                problems.Add("One-frame controller swap completed a pending click on the new hand");
            return checks;
        }


        void ClockProbe()
        {
            /*UPDATE*/
            // Count entry into the rest of the station independently of timeScale.
            elapsed++;
        }
        bool Quiet=>!xrStart && !xrLab && !xrJump && !xrObserve && !xrUse && !xrHigher && !xrLower &&
            !xrWait && !xrFlat && !xrBook && !xrHelp && !xrGrabLeft && !xrGrabRight && !xrPin &&
            xrMove.magnitude==0 && xrTurn==0 && arrowSpeed==0;

        int CheckRecovery(bool leftSide,bool dual)
        {
            leftHand=leftSide;
            fps=72;
            OnEnable();
            Frame(dual:dual);
            var neutral=new Device { isValid=true };
            void Hold(Device held)
            {
                held.isValid=true;
                InputDevices.left=leftHand?held:dual?neutral:default;
                InputDevices.right=leftHand?(dual?neutral:default):held;
            }
            int cases=0;
            foreach(var held in new Device[] {
                new(){primary=true},new(){secondary=true},new(){trigger=true},new(){grip=true},
                new(){click=true},new(){stick=new(){x=.9f}},new(){stick=new(){y=1}},
                new(){click=true,stick=new(){y=-1}},new(){click=true,stick=new(){x=.9f}},
                new(){pull=.8f},new(){squeeze=.8f},new(){pull=.4f,squeeze=.2f},
                new(){primary=true,secondary=true,trigger=true,click=true,grip=true}
            })
            {
                elapsed=123.25f;
                Time.timeScale=.5f;
                Debug.lines.Clear();
                xrCentered=true;
                arrowSpeed=60;
                arriving=cases%2==0;
                Hold(held);
                OnApplicationPause(true);
                PXR_Plugin.System.FocusStateLost();
                OnApplicationFocus(false);
                ClockProbe();
                Check(!xrCentered && xrSuspended && Quiet && elapsed==123.25f,"Stop on loss");
                Check(Time.timeScale==0 && AudioListener.pause,"Scaled clocks and sound frozen");
                if(cases++%2==0)OnApplicationPause(false);
                else PXR_Plugin.System.FocusStateAcquired();
                OnApplicationFocus(true);
                ClockProbe();
                Check(xrSuspended && elapsed==123.25f,"Partial resume cannot advance station");
                OnApplicationPause(false);
                PXR_Plugin.System.FocusStateAcquired();
                Time.unscaledTime+=30;
                ClockProbe();
                Check(xrSuspended && Quiet && elapsed==123.25f && XRCaption().Contains("Release"),
                    "Held controls on resume");
                Check(Debug.lines.Count==1 && Debug.lines[0]=="[Meridian XR] suspended time=123.25",
                    "One suspension, stable time");
                Hold(neutral);
                ClockProbe();
                Check(!xrSuspended && Quiet && !xrGuiding && elapsed==124.25f,"Release resumes without gestures");
                Check(Time.timeScale==.5f && !AudioListener.pause && Debug.lines.Count==2 &&
                    Debug.lines[1]=="[Meridian XR] resumed time=123.25","Restore original clocks exactly once");
            }
            arriving=false;
            Frame(jump:true,dual:dual);
            Check(dual && leftHand?xrWait && !xrJump:xrJump && !xrWait,"Fresh button after resume");
            Frame(dual:dual);
            OnDisable();
            Time.timeScale=1;
            return checks;
        }

        int CheckDisconnect()
        {
            fps=72;
            OnEnable();
            Frame(click:true);
            // Some system overlays close without a single intervening Update.
            PXR_Plugin.System.FocusStateLost();
            PXR_Plugin.System.FocusStateAcquired();
            Frame();
            Check(Quiet && !xrSuspended && !xrGuiding,"Pending click forgotten even without background frames");
            InputDevices.right=new Device { isValid=true,missing=true };
            ClockProbe();
            Check(xrSuspended && Quiet && XRCaption().Contains("Connect"),"No controller samples");
            leftHand=true;
            Frame(jump:true,trigger:true);
            Check(xrSuspended && Quiet,"Held buttons on the replacement hand");
            Frame();
            Check(!xrSuspended && xrSoloLeft && Quiet,"Neutral left controller accepted");
            Frame(dual:true);
            Frame(dual:true,jump:true);
            Check(xrWait,"X means wait with both controllers");
            Frame(jump:true);
            Check(xrSuspended && Quiet,"Losing right hand cannot turn wait into jump");
            Frame();
            Frame(jump:true);
            Check(xrJump && !xrWait,"X works again after release");
            Frame();
            InputDevices.left=new Device{isValid=true,id=9,trigger=true};
            ClockProbe();
            Check(xrSuspended && Quiet,"Replacing the same hand cancels a held trigger");
            Frame();
            AudioListener.pause=true;
            OnApplicationPause(true);
            OnDisable();
            Check(Time.timeScale==1 && AudioListener.pause && PXR_Plugin.System.FocusStateLost==null &&
                PXR_Plugin.System.FocusStateAcquired==null,"Unload restores clocks and removes SDK callbacks");
            AudioListener.pause=false;
            return checks;
        }
        int CheckHints(bool leftSide,string[] notices,List<string> problems)
        {
            leftHand=leftSide;
            fps=72;
            Frame();
            void Hint(string point)
            {
                var text=XRCaption();
                if(Regex.IsMatch(text,@"\b(WASD|Space|Shift|Tab|Q|J|K|M|T)\b"))
                    problems.Add(point+" displays a keyboard key: "+text.Replace('\n',' '));
                checks++;
            }
            Here=Coil;
            Hint("Salt coil");
            // A returning player can have a saved badge and no new reward.
            diaryUntil=Time.time+4;
            reward=null;
            Hint("Repeated rescue without a badge caption");
            diaryUntil=0;
            Check(XRGoal().Contains(UseLabel+" "),"Coil uses correct hand");
            Here=Thermal;
            Hint("Thermal");
            Check(XRGoal().Contains(UseLabel+" "),"Collect gas at the thermal");
            gas=true;
            Check(XRGoal().Contains(JumpLabel+" "),"Plume uses correct hand");
            Here=new(0,0,-9);
            AtDock=true;
            Hint("Pip dock");
            if(Regex.IsMatch(XRGoal(),@"(?i)crawl forward to start"))
                problems.Add(UseLabel+" hand: moving forward cancels pickup at the Pip dock");
            requested=true;
            Hint("Waiting for pickup");
            if(!Regex.IsMatch(XRGoal(),@"(?i)\b(Pip|pickup|wait|still)\b"))
                problems.Add(UseLabel+" hand: no waiting cue while pickup is pending");
            requested=false;
            AtDock=false;
            UnderRoof=true;
            Hint("Ceiling");
            Check(string.IsNullOrEmpty(XRCaption()),"No debug panel during ordinary play");
            xrHelp=true;
            if(!XRCaption().Contains("Grip"))
                problems.Add(UseLabel+" hand: grip for ceiling observation is undisclosed");
            xrHelp=false;
            UnderRoof=false;
            Check(notices.Length>0,"Real notices loaded");
            foreach(string message in notices)
            {
                Tell(message);
                Hint("Notice");
            }
            until=0;
            Hint("Drawer");
            clip=true;
            answers=1;
            Here=new(-4.23f,.09f,-8.52f);
            Check(!XRGoal().Contains("Service lift"),"Day two cannot unlock the lift by itself");
            primedClip=true;
            Check(Riding && XRGoal().Contains(UseLabel+" "),"Manual lift");
            liftHeight=8.41f;
            service=23;
            Here=new(-4.23f,8.5f,-8.52f);
            answers=3;
            Check(Riding && NextLeg().label=="Red plate","Return from R-12");
            if(XRGoal().Contains("to R-12"))problems.Add("Lift points back to R-12 after both readings");
            Hint("Lift after scan");
            Here=bay.reader.position/U;
            Hint("Red plate");
            Check(XRGoal().Contains(UseLabel+" "),"Call Soo-jin with correct hand");
            call=10;
            Hint("Reply");
            Check(XRGoal().Contains("Trigger") && XRGoal().Contains("Grip"),"Sing at red plate");
            return checks;
        }
        public static string Run(string[] notices,bool strict)
        {
            int gestures=new CheckStick().Verify(),states=new ControlCheck().VerifyGuide();
            var problems=new List<string>();
            int inputs=new ControlCheck().CheckTransitions(problems),hints=0;
            int resume=new ControlCheck().CheckDisconnect();
            foreach(bool left in new[]{false,true})
            {
                foreach(int rate in new[]{30,72,90})inputs+=new ControlCheck().Play(left,rate);
                foreach(bool dual in new[]{false,true})resume+=new ControlCheck().CheckRecovery(left,dual);
                hints+=new ControlCheck().CheckHints(left,notices,problems);
            }
            string report=$"{gestures} stick frames, {states} guide states, {inputs} input assertions (L/R at 30, 72, 90 Hz), {resume} recovery assertions, {hints} caption checks. Issues: {problems.Count}.";
            if(problems.Count>0)
            {
                report+="\n"+string.Join("\n",problems);
                if(strict)throw new Exception(report);
            }
            return report;
        }
    }
}
