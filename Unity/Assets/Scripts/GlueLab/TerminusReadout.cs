#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // The front end, explicit control help and OS recovery remain in the
        // player's language. No captions or translated signs while exploring.
        bool Exploring=>!arriving && !inPrelude && !preludeRelease && !pauseOpen && !Expired &&
            !xrSuspended && !xrHelp && elapsed>=retryAfter && comfortPage==ComfortPage.Closed;
        Transform readout;
        readonly MeshFilter[] cues=new MeshFilter[3];
        readonly Transform[] meters=new Transform[3];

        void BuildReadout()
        {
            var card=kit.Own(new Material(Resources.Load<Shader>("Meridian/Inlay")){renderQueue=3975});
            card.SetFloat("_Card",1);
            card.SetFloat("_ZTest",(float)CompareFunction.Always);
            var plate=new MeridianMesh();
            plate.Quad(new Vector3(-.31f,-.108f),new Vector3(.31f,-.108f),
                new Vector3(.31f,.108f),new Vector3(-.31f,.108f));
            readout=kit.Mount(view.transform,"Senses",plate,card);
            readout.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            var ink=kit.Own(new Material(glyphMaterial){renderQueue=3976});
            ink.SetFloat("_ZTest",(float)CompareFunction.Always);
            for(int i=0;i<3;i++)
            {
                var icon=NewGlyph(readout,"Sense",Color.white);
                icon.GetComponent<Renderer>().sharedMaterial=ink;
                icon.transform.localPosition=new Vector3((i-1)*.186f,.012f,-.004f);
                icon.transform.localScale=Vector3.one*.105f;
                cues[i]=icon;
                var line=new MeridianMesh();
                line.Quad(Vector3.zero,X*.138f,X*.138f+Y*.009f,Y*.009f);
                meters[i]=kit.Mount(readout,"Reserve",line,ink);
                meters[i].localPosition=new Vector3((i-1)*.186f-.069f,-.079f,-.004f);
                var r=meters[i].GetComponent<Renderer>();
                r.shadowCastingMode=ShadowCastingMode.Off;
                TintGlyph(r,i==0?Color.cyan:Color.white);
            }
        }

        void DisplaySenses()
        {
            var k=Keyboard.current;
            bool show=(xrBook || xrGuiding) && Exploring && !MeetingSchool && !WatchingNoor && !WatchingBrine &&
                observerId<0 && carrier<0 && (Headset || k!=null && !k.tabKey.isPressed && !k.mKey.isPressed && !k.f1Key.isPressed);
            if(!show){if(readout)readout.gameObject.SetActive(false);return;}
            if(!readout)BuildReadout();
            readout.gameObject.SetActive(true);
            readout.localPosition=new Vector3(xrBook?0:.81f,xrBook?0:-.56f,1.78f);
            void Sense(int index,Mark mark,float level)
            {
                var mesh=Glyph(mark);
                if(cues[index].sharedMesh!=mesh)cues[index].sharedMesh=mesh;
                meters[index].localScale=new Vector3(Mathf.Clamp01(level),1,1);
            }
            if(xrBook)
            {
                for(int i=0;i<3;i++)
                {
                    int page=(xrPage+Pages.Length-1+i)%Pages.Length;
                    Sense(i,JournalMark(page),(page+1)/(float)Pages.Length);
                    cues[i].transform.localScale=Vector3.one*(i==1?.115f:.073f);
                }
                return;
            }
            for(int i=0;i<3;i++)cues[i].transform.localScale=Vector3.one*.105f;
            Sense(0,safe?Mark.Sprout:Mark.Air,1-cold/Buffer);
            if(AtVent || HasJet || elapsed<emptyUntil || fuel>0 && !InGel && !Jammed)
                Sense(1,Mark.Flame,fuel/(float)FuelCapacity);
            else Sense(1,InGel?Mark.Gum:Jammed?Mark.Roller:Mark.Orbit,
                gum==GumState.Soft?GumLeft/PliableSeconds:Jammed?GumLeft/(gum==GumState.Wedged?JamSeconds:RideSeconds):
                gum==GumState.Hard?0:1-elapsed/(3*DayLength));
            Mark destination=CompassMark(NextLeg().label);
            if(!GardenSide && gum==GumState.Discarded && Close(Wrapper,.7f))destination=Mark.Gum;
            if(Riding && Jammed)destination=gum==GumState.Ascent?Mark.Flask:Mark.Lift;
            if(AtVent && fuel==FuelCapacity)destination=Mark.Fly;
            if(flying && fuel>0 && Here.y>8.5f && Here.x>-3.5f)destination=Mark.Flask;
            if(elapsed<emptyUntil)destination=Mark.Wait;
            if(chasing[0] || chasing[1] || hunting)destination=Mark.Fly;
            Sense(2,destination,left.held || right.held?tension:1-Board/DayLength);
        }
    }
}
#endif
