// pwsh -NoProfile -File QA/Test-MeridianControls.ps1 -Strict -TriggerGuard
// Synthetic PICO samples. The game interprets every input and advances Arrival.
namespace StationInvaders.Lab
{
    public partial class ControlCheck
    {
        enum Gate { Garden, Overlay, Prelude, Both }
        int SampleGap(int channels,bool dual,bool leftSide,Gate gate)
        {
            fps=30;
            arriving=true;
            leftHand=leftSide;
            bool trigger=channels!=0;
            bool introduction=gate==Gate.Prelude || gate==Gate.Both;
            bool overlay=gate==Gate.Overlay || gate==Gate.Both;
            string caseName=$"{gate} channels={channels} dual={dual}";
            void Poll(bool pressed=false,bool lost=false,float forward=0)
            {
                var hand=new Device{
                    isValid=true,primary=pressed && !trigger,trigger=pressed && trigger,pull=pressed && trigger?1:0,
                    noTriggerAxis=lost || (channels&1)==0,noTriggerButton=lost || (channels&2)==0
                };
                var other=new Device{isValid=dual};
                InputDevices.left=leftSide?hand:other;
                InputDevices.right=leftSide?other:hand;
                if(dual || leftSide)InputDevices.left.stick.y=forward;
                else InputDevices.right.stick.y=forward;
                ReadXR();
                if(!xrSuspended)Arrival(null,1f/fps);
            }
            Poll();
            if(introduction)
            {
                for(int i=0;i<330;i++)Poll(forward:i<20?1:0);
                Check(inPrelude && preludeTime==10 && !preludeCaught,caseName+" ring");
                Poll(pressed:true);
                if(trigger)
                {
                    Check(preludeCaught,caseName+" caught");
                    for(int i=0;i<460 && inPrelude;i++)Poll(pressed:true);
                }
                Check(!inPrelude && preludeRelease && !arriving,caseName+" release pending");
            }
            else
            {
                Poll(pressed:true);
                if(trigger)
                {
                    Check(arriving && comfortPressed,caseName+" start waits for tap release");
                    for(int i=0;i<3;i++)Poll(pressed:true,lost:true);
                    Check(arriving && comfortPressed,caseName+" missing channel is not a release");
                    Poll();
                }
                Check(!arriving && firstPerson,caseName+" direct garden");
                if(overlay)Poll();
            }
            if(overlay)
            {
                OnApplicationFocus(false);
                OnApplicationFocus(true);
            }
            int before=ticks;
            for(int i=0;i<3;i++)Poll(pressed:trigger,lost:true);
            Check(xrSolo!=dual && xrSoloLeft==(!dual && leftSide) && !xrForceSolo,
                caseName+" missing features do not change hands");
            Check(xrSuspended==(trigger && overlay) && preludeRelease==(trigger && introduction),
                caseName+" distinguish unavailable data from no trigger");
            if(trigger && (overlay || introduction))
            {
                Poll(pressed:true);
                Check(!xrGrabLeft && !xrGrabRight && !xrJump && (!introduction && !overlay || ticks==before),
                    caseName+" held trigger must not leak");
            }
            Poll();
            Check(!preludeRelease && !xrSuspended && Quiet,caseName+" neutral profile resumes");
            Poll(pressed:true);
            Check(trigger?xrGrabLeft==leftSide && xrGrabRight!=leftSide:xrJump,caseName+" fresh gesture works");
            return checks;
        }

        int ReplaceHand()
        {
            fps=72;
            Frame(trigger:true);
            OnApplicationPause(true);
            OnApplicationPause(false);
            InputDevices.right=default;
            ReadXR();
            InputDevices.right=new Device{isValid=true,noTriggerButton=true,noTriggerAxis=true};
            ReadXR();
            Check(xrSuspended && Quiet,"Same device after empty sample needs a trigger read");
            InputDevices.right.id=7;
            ReadXR();
            Check(!xrSuspended && Quiet && xrSolo && !xrSoloLeft,"Replacement profile has its own capabilities");
            return checks;
        }

        public static string CheckTriggerGuard()
        {
            int count=0;
            foreach(bool dual in new[]{false,true})
                foreach(bool left in new[]{false,true})
                    foreach(Gate gate in System.Enum.GetValues<Gate>())
                        for(int channels=0;channels<4;channels++)
                        {
                            // On a two-hand title the left trigger means Pip, and X means wait.
                            if(dual && left && (channels==0 || gate==Gate.Garden || gate==Gate.Overlay))continue;
                            count+=new ControlCheck().SampleGap(channels,dual,left,gate);
                        }
            count+=new ControlCheck().ReplaceHand();
            return $"{count} trigger assertions (axis, button, both, neither, profile replacement).";
        }
    }
}
