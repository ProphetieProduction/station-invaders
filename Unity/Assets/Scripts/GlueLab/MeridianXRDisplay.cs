#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.Rendering;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        TextMesh xrText,xrShade;
        Transform xrCard;
        int xrPage;
        float xrPanelTime;
        string xrLine;
        string JumpLabel=>xrSoloLeft?"X":"A";
        string UseLabel=>xrSoloLeft?"Y":"B";
        void BuildXRPanel()
        {
            // World text at a fixed binocular depth. IMGUI is never submitted to a single eye.
            TextMesh Label(string label,Color color,int order)
            {
                var text=kit.Sign(label,Vector3.zero,.036f,color);
                text.transform.SetParent(view.transform,false);
                text.transform.localScale=Vector3.one;
                text.fontSize=68;
                text.characterSize=.0067f;
                text.lineSpacing=1.12f;
                var renderer=text.GetComponent<Renderer>();
                var ink=kit.Own(new Material(renderer.sharedMaterial));
                ink.SetFloat("_ZTest",(float)CompareFunction.Always);
                ink.renderQueue=order;
                renderer.sharedMaterial=ink;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                return text;
            }
            var material=kit.Own(new Material(Resources.Load<Shader>("Meridian/Inlay")){renderQueue=3979});
            material.SetFloat("_Card",1);
            material.SetFloat("_ZTest",(float)CompareFunction.Always);
            var panel=new MeridianMesh();
            panel.Quad(new Vector3(-.5f,-.5f),new Vector3(.5f,-.5f),new Vector3(.5f,.5f),new Vector3(-.5f,.5f));
            xrCard=kit.Mount(view.transform,"Nav display",panel,material);
            xrCard.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            xrShade=Label("",new Color(.013f,.047f,.065f),3980);
            xrText=Label("",new Color(.95f,1,.88f),3981);
            // Only the cloud layer is visible in the opening. Keep controller
            // recovery legible if the virtual hand drops out above Venus.
            xrText.gameObject.layer=xrShade.gameObject.layer=xrCard.gameObject.layer=CloudLayer;
        }
        static string WrapXR(string line,int width)
        {
            var text=new System.Text.StringBuilder();
            foreach(var row in line.Split('\n'))
            {
                int start=0;
                while(row.Length-start>width)
                {
                    int end=row.LastIndexOf(' ',start+width,width);
                    if(end<=start)end=start+width;
                    text.Append(row,start,end-start).Append('\n');
                    start=end+(row[end]==' '?1:0);
                }
                text.Append(row,start,row.Length-start).Append('\n');
            }
            return text.ToString().TrimEnd();
        }

        string XRCaption()
        {
            if(xrSuspended)return xrResumeHint;
            if(comfortPage!=ComfortPage.Closed)return ComfortCaption();
            if(pauseOpen)return PauseCaption();
            if(preludeRelease)return "Release buttons and center sticks to play";
            if(inPrelude)return "";
            if(arriving)
            {
                string start=(checkpoint==null?JumpLabel+" or tap trigger   New Game":
                    "Tap trigger   "+ContinueLabel+"\nHold "+JumpLabel+"   Replace save with New Game")+
                    "\n"+UseLabel+"   Lab     "+(xrSolo?"Stick click":"Y")+"   Ride with Pip";
                string intro=xrSolo?"Hold stick forward for prologue":"Hold left stick forward for prologue";
                if(checkpoint!=null)return "STATION INVADERS   /   VENUS 2049\n"+start+"\n"+intro+" (restarts game)\nHold trigger   Settings";
                return "STATION INVADERS   /   VENUS 2049\n"+intro+"\nHold trigger   Settings"+
                    "\nGrip   Flatten     Trigger   Catch ring     "+JumpLabel+"   Skip\n"+start+
                    (xrSolo?"\nPin and draw with the stick. Hold grip to flatten.":"\nGrip + A   Single right controller");
            }
            if(elapsed<retryAfter)return "Checkpoint unavailable. Check free space.";
            if(Expired)return string.Empty;
            if(carrier>=0)return notice;
            if(xrHelp)
                return "A   Jump or float      B   Use      X   Wait near life\n"+
                    "Trigger   Drag     Add Use   Lift     Grip + Use   Reset held item\nGrip + Use   Jet     Use at flame   Refill\nTrigger   Anchor      Grip   Flatten      Y   Observe\n"+
                    "Pull both grips back and release both triggers.\n"+
                    "Tap left stick for compass. Hold right for journal.\nMenu or A + B   Pause\n"+XRGoal();
            return "";
        }

        string XRGoal()
        {
            if(ByChild)return Invitation();
            if(saved && gratitude<25.2f)return gratitude<4?"Sterilization cancelled":"Three families safe";
            if(XRSinging)return (xrSolo?"Trigger   Low      Grip   High":"Left trigger   Low      Right trigger   High")+
                "       "+(GardenSide?echoStep:beat)+" / 3";
            if(AtFinder)return (xrSolo?"Grip":"Y")+"   Track Firefly";
            if(requested)return "Pip is on the way    /    Stay still for pickup";
            if(UnderRoof)return (xrSolo?"Grip":"Y")+"   Listen from the ceiling";
            if(AtDock && !Fasten)return (xrSolo?"Grip":"Y")+"   Ride with Pip    /    Stay still for pickup";
            if(carrying)return UseLabel+"    Roll the bead";
            if(!haveBrine && charge<=0 && Close(Berth,1.52f) && elapsed<16)
                return xrSolo?"Stick   Draw / turn     Trigger   Anchor     "+UseLabel+"   Use":
                    "Both triggers   Pull and release     Left   Draw     Right   Pitch / turn     B   Use";
            return Goal().Replace("Shift","grip").Replace("Space",JumpLabel).Replace("Q ",UseLabel+" ")
                .Replace("with Q","with "+UseLabel)
                .Replace("Hold M for the deck plan",xrSolo?"Hold stick click for compass":"Tap left stick for compass")
                .Replace("Hold T in warmth",xrSolo?"Stick down + click to wait":"Hold X in warmth")
                .Replace("WASD","stick").Replace("Tab   Journal","Journal");
        }
        // Give the newly hatched school a clear sightline. The player keeps
        // control and can always interrupt the pause with help or an action.
        bool MeetingSchool=>brood && hatch<4.5f && !arriving && !Expired && GardenSide &&
            !xrHelp && !xrBook && !flying && !left.held && !right.held && !shuttle && safe;

        void ShowXRPanel()
        {
            if(!xrText || Time.unscaledTime<xrPanelTime)return;
            xrPanelTime=Time.unscaledTime+.1f;
            bool hide=Expired || Exploring || !pauseOpen && (observerId>=0 || carrier>=0 || inPrelude || MeetingSchool || WatchingNoor || WatchingBrine) && !xrSuspended;
            if(hide==xrCard.gameObject.activeSelf)
            {
                xrCard.gameObject.SetActive(!hide);
                xrText.gameObject.SetActive(!hide);
                xrShade.gameObject.SetActive(!hide);
            }
            if(hide)return;
            string words=XRCaption();
            if(words==xrLine)return;
            xrLine=words;
            xrText.text=xrShade.text=WrapXR(words,57);
            float y=arriving?-.39f:pauseOpen || xrBook || xrHelp || Expired?.04f:ByChild?-.51f:.54f;
            var extent=xrText.GetComponent<Renderer>().localBounds.size;
            xrCard.localScale=new Vector3(Mathf.Max(.68f,extent.x+.12f),Mathf.Max(.14f,extent.y+.068f),1);
            xrCard.localPosition=new Vector3(0,y,1.775f);
            xrText.transform.localPosition=new Vector3(0,y,1.77f);
            xrShade.transform.localPosition=new Vector3(.002f,y-.002f,1.77f);
        }
    }
}
#endif
