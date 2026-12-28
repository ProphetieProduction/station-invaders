#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        enum PauseAction { Resume, Save, Load, Settings, MainMenu, Quit }
        static readonly string[] PauseNames={"Resume","Save","Load","Settings","Main Menu","Quit"};
        static bool loadOnArrival;
        bool pauseOpen,pauseWait,pausePressed,pauseConfirm,pauseClosing,pauseProbe,pauseDiscard;
        float pausePressAt,pauseOpenedAt;
        Vector3 pauseOrigin, pauseCrew;
        PauseAction pauseChoice;
        string pauseNote;

        // The official emulator can inject a trigger but no Menu button.
        // Only the isolated preview can opt into this alternate binding.
        static bool PreviewFlag(string key)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if(Application.identifier.EndsWith(".preview",System.StringComparison.Ordinal))
            {
                using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent=activity.Call<AndroidJavaObject>("getIntent");
                return intent.Call<bool>("getBooleanExtra",key,false);
            }
#endif
            return false;
        }

        string PauseCaption()
        {
            if(pauseClosing)return "Resume   /   Release buttons and center sticks";
            if(pauseConfirm)
            {
                string effect=pauseDiscard?"Save failed. Leave without saving?":
                    pauseChoice==PauseAction.Load?"Return to the saved refuge and discard later changes.":
                    campaign && !Expired?"Save at the last fixed refuge before leaving.":"Leave this session.";
                return PauseNames[(int)pauseChoice]+"?\n"+effect+"\nHold trigger to confirm   /   Tap to cancel";
            }
            string Row(PauseAction item)=>item==pauseChoice?">  "+PauseNames[(int)item]+"  <":PauseNames[(int)item];
            return "PAUSED     /     DAY "+Day+"     /     "+(GardenSide?"GARDEN":"HALDEN")+"\n"+
                Row(PauseAction.Resume)+"\n"+Row(PauseAction.Save)+"\n"+Row(PauseAction.Load)+"\n"+
                Row(PauseAction.Settings)+"\n"+Row(PauseAction.MainMenu)+"\n"+Row(PauseAction.Quit)+"\n"+
                (pauseNote==null?"":pauseNote+"\n")+
                "Stick or tap trigger   Next     Hold trigger   Select\n"+
                JumpLabel+"   Select       "+UseLabel+"   Back";
        }

        void OpenPause()
        {
            pauseOpen=true;
            pauseChoice=PauseAction.Resume;
            pauseNote=null;
            pauseDiscard=pauseConfirm=pauseClosing=false;
            CancelXRInput();
            SetXRClock(true);
            xrLeftDot.gameObject.SetActive(false);
            xrRightDot.gameObject.SetActive(false);
            if(xrGuideRoot)xrGuideRoot.gameObject.SetActive(false);
            pauseOpenedAt=Time.unscaledTime;
            pauseOrigin=position;
            pauseCrew=bay.crew[Mara].position;
            xrPanelTime=0;
            Debug.Log(System.FormattableString.Invariant($"[Pause] opened time={elapsed:F2} cold={cold:F2}"));
        }

        void ResumeAfterRelease()
        {
            Debug.Log(System.FormattableString.Invariant($"[Pause] frozen time={elapsed:F2} cold={cold:F2} stationary={position==pauseOrigin && pauseCrew==bay.crew[Mara].position} scale={Time.timeScale} muted={AudioListener.pause} duration={Time.unscaledTime-pauseOpenedAt:F2}"));
            pauseOpen=pauseClosing=false;
            CancelXRInput();
            SetXRClock(false);
            xrPanelTime=0;
            Debug.Log(System.FormattableString.Invariant($"[Pause] resumed time={elapsed:F2} cold={cold:F2}"));
        }

        bool SaveFromPause()
        {
            if(!campaign || Expired)
            {
                pauseNote="Save is available in an active campaign.";
                return false;
            }
            var previous=checkpoint;
            SaveCampaign(true);
            if(checkpoint==previous)
            {
                pauseNote="Save failed. Check free space and try again.";
                return false;
            }
            pauseNote="Saved at the last fixed refuge.";
            Debug.Log($"[Pause] saved {checkpoint.sequence}");
            return true;
        }

        void SelectPauseAction()
        {
            if(pauseChoice==PauseAction.Load && checkpoint==null)
            {
                pauseNote="No saved campaign.";
                return;
            }
            if(!pauseConfirm && pauseChoice is PauseAction.Load or PauseAction.MainMenu or PauseAction.Quit)
            {
                pauseConfirm=true;
                return;
            }
            pauseConfirm=false;
            switch(pauseChoice)
            {
                case PauseAction.Resume:
                    pauseClosing=true;
                    break;
                case PauseAction.Save:
                    if(SaveFromPause())pauseChoice=PauseAction.Resume;
                    break;
                case PauseAction.Settings:
                    OpenComfort();
                    pauseChoice=PauseAction.Resume;
                    break;
                case PauseAction.MainMenu:
                case PauseAction.Quit:
                    if(!pauseDiscard && campaign && !Expired && !SaveFromPause())
                    {
                        pauseDiscard=pauseConfirm=true;
                        return;
                    }
                    campaign=false;
                    if(pauseChoice==PauseAction.Quit)
                    {
                        Debug.Log("[Pause] quit confirmed");
                        Application.Quit();
                    }
                    else SceneManager.LoadScene(gameObject.scene.name);
                    break;
                case PauseAction.Load:
                    // Rebuild the complete scene to remove in-flight effects,
                    // opened doors and crew state acquired after the checkpoint.
                    campaign=false;
                    loadOnArrival=true;
                    SceneManager.LoadScene(gameObject.scene.name);
                    break;
            }
        }

        void PauseInput(XRHand hand,bool idle,bool menu)
        {
            if(pauseWait)
            {
                if(!idle)return;
                pauseWait=false;
                if(pauseClosing)ResumeAfterRelease();
                return;
            }
            if(menu || hand.secondary)
            {
                if(comfortPage!=ComfortPage.Closed)comfortPage=ComfortPage.Closed;
                else if(pauseConfirm)pauseDiscard=pauseConfirm=false;
                else pauseClosing=true;
                CancelXRInput();
                return;
            }
            if(comfortPage!=ComfortPage.Closed)
            {
                ComfortInput(hand,out _);
                if(comfortPage==ComfortPage.Closed)
                {
                    pauseNote="Comfort settings saved.";
                    pauseWait=true;
                }
                return;
            }
            bool select=hand.primary;
            if(hand.trigger)
            {
                if(!pausePressed){pausePressed=true;pausePressAt=Time.unscaledTime;}
                if(Time.unscaledTime-pausePressAt<1f)return;
                select=true;
            }
            bool tap=pausePressed && hand.TriggerReleased;
            if(!select && !tap && Mathf.Abs(hand.stick.y)<.65f)return;
            pausePressed=false;
            pauseWait=true;
            pauseNote=null;
            hand.Pulse(.15f);
            if(select)SelectPauseAction();
            else if(pauseConfirm)pauseDiscard=pauseConfirm=false;
            else
            {
                int step=tap || hand.stick.y<0?1:-1;
                pauseChoice=(PauseAction)(((int)pauseChoice+step+PauseNames.Length)%PauseNames.Length);
            }
            xrPanelTime=0;
        }
    }
}
#endif
