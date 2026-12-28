// pwsh -NoProfile -File QA/Test-MeridianControls.ps1 -Strict -Prelude
// Production Arrival, EnterStation, ReadXR and Prelude. Render calls are probes.
namespace StationInvaders.Lab
{
    public partial class ControlCheck
    {
        float xrPanelTime,lastTime,lastSquash,lastReach;
        Vector3 rest;
        // Fresh profile with the comfort menu already closed. Model only its
        // short-tap edge, independent from the persistence and menu tests.
        float snapDegrees=0;
        bool reducedMotion=false,signalProbe=false;
        bool ComfortInput(XRHand hand,out bool tap)
        {
            tap=comfortPressed && hand.TriggerReleased;
            if(hand.trigger)comfortPressed=true;
            if(tap)comfortPressed=false;
            return comfortPressed;
        }
        void BeginCampaign(bool resume)
        {
            if(resume)throw new System.Exception("Fresh pilot resumed a previous save");
        }
        int sceneFrames,closes,ticks,eyeResets;
        void ShowPrelude(float t,float squash,float reach)
        {
            if(!inPrelude || !arriving || t<lastTime || t>25 || squash<0 || squash>1 || reach<0 || reach>1)
                throw new System.Exception("Invalid prologue frame");
            sceneFrames++;
            lastTime=t;lastSquash=squash;lastReach=reach;
        }
        void ClosePrelude()=>closes++;
        void PositionTitle(){}
        void MeridianTime(float dt)=>ticks++;
        void ResetEye()=>eyeResets++;
        void UpdateEye(float dt){}
        void UpdateView(float dt)
        {
            if(preludeRelease && !Headset)throw new System.Exception("Desktop controls read during release guard");
        }
        Keyboard keys;
        bool dualHands;
        static Keyboard TitleKeys()=>new(){enterKey=new(),oKey=new(),lKey=new(),iKey=new(),
            leftShiftKey=new(),rightShiftKey=new(),anyKey=new()};
        void Step(float y=0,bool squash=false,bool grab=false,bool skip=false)
        {
            if(Headset)Frame(y:y,grip:squash,trigger:grab,jump:skip,dual:dualHands);
            else
            {
                keys.leftShiftKey.isPressed=squash;
                keys.enterKey.isPressed=skip;
                keys.anyKey.isPressed=squash || skip;
                Mouse.current.leftButton.isPressed=grab;
            }
            if(!xrSuspended && !Arrival(keys,1f/fps))throw new System.Exception("Unexpected entry into game");
        }

        int TryPrelude(int rate,int mode,bool skip)
        {
            fps=rate;
            Headset=mode!=0;
            dualHands=mode==3;
            leftHand=mode==2 || dualHands;
            arriving=true;
            Here=Vector3.zero;
            if(Headset)
            {
                Mouse.current=null;
                for(int i=0;i<fps;i++)Step(1);
                Check(!inPrelude && xrSuspended && XRCaption()==xrResumeHint,"Wait for neutral stick");
                Step();
                Check(!xrSuspended && XRCaption().Contains("prologue"),"Offer prologue after centering");
                for(int i=0;i<fps/3;i++)Step(1);
                Step();
                for(int i=0;i<fps/3;i++)Step(1);
                Check(!inPrelude,"Broken forward hold");
                for(int i=0;i<fps/3 && !inPrelude;i++)Step(1);
            }
            else
            {
                Mouse.current=new(){leftButton=new(),rightButton=new(),middleButton=new(),scroll=new(){y=new()}};
                keys=TitleKeys();
                keys.iKey.wasPressedThisFrame=skip;
                keys.iKey.isPressed=!skip;
                Step(grab:true);
                keys.iKey.wasPressedThisFrame=keys.iKey.isPressed=false;
            }
            Check(inPrelude && preludeTime==0 && sceneFrames==1 && !preludeCaught,"Enter at frame zero");
            Check(!Headset || XRCaption()=="","No text in prologue");
            int atStart=ticks;
            for(int i=0;i<fps;i++)Step(squash:true,grab:!Headset);
            Check(lastSquash==1 && lastReach==0,"Imitate family");
            if(skip)
            {
                if(dualHands)leftHand=false;
                Step(y:1,squash:true,skip:true,grab:true);
                Check(!xrForceSolo && preludeRelease && lastTime<2,"Skip without changing mode");
            }
            else
            {
                bool early=Headset && mode==1;
                for(int i=0;i<(early?10:11)*fps;i++)
                {
                    Step(grab:!Headset || early && preludeTime>8);
                    if(early && preludeTime>=9 && preludeTime<9.12f-1f/fps && preludeCaught)
                        throw new System.Exception("Early squeeze accepted too soon");
                }
                Check(lastSquash==0,"Release shape");
                if(early)
                    Check(preludeCaught && lastTime>10 && lastReach==1,"Sustained early squeeze");
                else
                {
                    Check(lastTime==10 && !preludeCaught && lastReach==0,"Wait indefinitely for a new press");
                    OnApplicationFocus(false);
                    Step(grab:true);
                    OnApplicationFocus(true);
                    for(int i=0;i<fps;i++)Step(grab:true);
                    Check(!preludeCaught && lastTime==10,"Return requires release");
                    Step();
                    if(!Headset)Mouse.current.rightButton.wasPressedThisFrame=true;
                    Step(grab:Headset);
                    if(!Headset)Mouse.current.rightButton.wasPressedThisFrame=false;
                    Check(preludeCaught,"Single press");
                    for(int i=0;i<fps;i++)Step();
                    Check(lastReach==1 && lastTime>10,"Arm extends to sampling ring");
                }
                for(int i=0;i<fps*16 && inPrelude;i++)Step(grab:true);
                Check(lastTime==25 && lastReach==0 && preludeRelease,"Complete and wait for release");
            }
            Check(!arriving && !inPrelude && preludeTime==0 && !preludeCaught && closes==1 &&
                firstPerson && (position-Berth*U).magnitude<.001f && rest.z==Berth.z*U && eyeResets==1,
                "Garden spawn and resets");
            for(int i=0;i<fps;i++)Step(grab:true);
            Check(preludeRelease && ticks==atStart && Quiet,"Held input cannot advance station");
            Step();
            Check(!preludeRelease && ticks==atStart && Quiet,"Release frame");
            if(Headset)Frame(dual:dualHands);
            Check(!Arrival(keys,1f/fps) && ticks==atStart+1 && Quiet,"Ordinary play resumes");
            return checks;
        }

        int DirectStart(int mode,int option)
        {
            fps=72;
            Headset=mode!=0;
            arriving=true;
            Here=Vector3.zero;
            bool pip=option==2,lab=option==1;
            if(Headset)
            {
                dualHands=mode==3;
                leftHand=mode==2 || dualHands && pip;
                Frame(dual:dualHands);
                Arrival(null,1f/fps);
                Frame(dual:dualHands,jump:option==0,use:lab || dualHands && pip,
                    click:!dualHands && pip,trigger:option==3);
                if(option==3)
                {
                    Check(Arrival(null,1f/fps) && arriving,"Consume trigger until release");
                    Frame(dual:dualHands);
                }
            }
            else
            {
                keys=TitleKeys();
                keys.iKey.isPressed=true; // The original shortcut takes precedence.
                keys.enterKey.isPressed=option==0;
                keys.lKey.isPressed=lab;
                keys.oKey.isPressed=pip;
            }
            Check(Arrival(keys,1f/fps)==lab && !arriving && !inPrelude && !preludeRelease &&
                sceneFrames==0 && closes==0 && firstPerson==(!lab && !pip) && (!Headset || xrObserve==pip),
                "Preserve direct starts");
            return checks;
        }

        public static string CheckPrelude()
        {
            int assertions=0;
            foreach(int rate in new[]{30,72,90})
                for(int mode=0;mode<4;mode++)
                    foreach(bool skip in new[]{false,true})
                        assertions+=new ControlCheck().TryPrelude(rate,mode,skip);
            for(int mode=0;mode<4;mode++)
                for(int option=0;option<(mode==0?3:4);option++)
                    assertions+=new ControlCheck().DirectStart(mode,option);
            return $"{assertions} prologue assertions, 24 runs (PC, right, left, dual at 30, 72, 90 Hz), 15 direct starts.";
        }
    }
}
