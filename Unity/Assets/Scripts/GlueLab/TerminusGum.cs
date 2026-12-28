#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Times are station seconds. A single wad survives cooling, a failed
        // insertion, a missed car and a return to a biological refuge.
        enum GumState { Discarded, Hard, Soft, Wedged, Ascent }
        GumState gum;
        const float PliableSeconds=65, JamSeconds=48, RideSeconds=32;
        float gumUntil,inspectionUntil;
        bool gumProbe,thrustProbe,propProbe;
        int mechanic=-1;
        static readonly Vector3 Wrapper=new Vector3(-1.05f,0,-9.92f);
        static readonly Vector3 Roller=new Vector3(-3.46f,0,-8.52f);
        static readonly Vector3 InspectionPoint=Roller+Z*.72f+X*.33f;
        Transform wad,rollerWheel,rollerLamp;
        Material gumGlaze;
        bool InGel=>gum==GumState.Hard || gum==GumState.Soft;
        bool Jammed=>gum==GumState.Wedged || gum==GumState.Ascent;
        bool AtRoller=>OnFloor && Close(Roller,.43f);
        float GumLeft=>Mathf.Max(0,gumUntil-elapsed);

        void BuildGum()
        {
            var foil=new MeridianMesh();
            foil.Box(Y*.002f,new Vector3(.16f,.003f,.072f));
            for(int i=-1;i<=1;i+=2)
                foil.Box(X*(i*.085f)+Y*.009f,new Vector3(.03f,.003f,.072f),Quaternion.Euler(0,0,28*i));
            kit.Mount(bay.transform,"Folded foil",foil,kit.Mat("shell")).localPosition=Wrapper;
            gumGlaze=kit.Own(new Material(kit.Mat("mallow")));
            var lump=new MeridianMesh();
            lump.Orb(Vector3.zero,new Vector3(.035f,.017f,.023f));
            lump.Orb(new Vector3(.019f,.004f,.009f),new Vector3(.018f,.014f,.016f));
            lump.Orb(new Vector3(-.018f,.008f,-.006f),new Vector3(.017f,.011f,.014f));
            wad=kit.Mount(bay.transform,"Chewed gum",lump,gumGlaze);
            var basePlate=MeridianKit.Child(bay.transform,"Return governor");
            basePlate.localPosition=Roller;
            var shell=new MeridianMesh();
            shell.Box(Y*.009f,new Vector3(.18f,.018f,.27f));
            shell.Box(Y*.073f-X*.054f,new Vector3(.028f,.128f,.25f));
            shell.Box(Y*.146f,new Vector3(.14f,.026f,.26f));
            kit.Mount(basePlate,"Governor housing",shell,kit.Mat("dark"));
            var drum=new MeridianMesh();
            drum.Tube(-X*.043f,X*.043f,.049f,-1,20);
            for(int i=0;i<8;i++)
            {
                var q=Quaternion.AngleAxis(i*45,X);
                drum.Box(q*Y*.05f,new Vector3(.096f,.012f,.017f),q);
            }
            rollerWheel=kit.Mount(basePlate,"Feed roller",drum,kit.Mat("honey"));
            rollerWheel.localPosition=Y*.077f;
            var marks=new MeridianMesh();
            for(int i=-1;i<=1;i++)marks.Box(Z*(i*.05f),new Vector3(.004f,.012f,.029f));
            rollerLamp=kit.Mount(basePlate,"Interlock",marks,stationInk);
            rollerLamp.localPosition=Y*.146f+X*.072f;
            SetGum(GumState.Discarded);
            powerProbe=PreviewFlag("stationPowerProbe");
            propProbe=powerProbe || PreviewFlag("stationPropProbe");
            thrustProbe=propProbe || PreviewFlag("stationThrustProbe");
            gumProbe=thrustProbe || PreviewFlag("stationGumProbe");
        }

        void SetGum(GumState next,float seconds=0)
        {
            gum=next;
            gumUntil=seconds>0?elapsed+seconds:0;
            if(!Jammed){mechanic=-1;inspectionUntil=0;}
            bool soft=next==GumState.Soft || Jammed;
            gumGlaze.color=MeridianKit.Colour(soft?"FF719B":"AD77D8");
            gumGlaze.SetColor("_EmissionColor",gumGlaze.color.linear*(soft?.75f:.32f));
            gumGlaze.SetFloat("_Smoothness",soft?.9f:.24f);
            rollerLamp.GetComponent<Renderer>().sharedMaterial=Jammed?pingInk:stationInk;
            PlaceGum();
        }

        void PlaceGum()
        {
            if(InGel)
            {
                wad.position=position+surfaceFrame*new Vector3(.019f,.021f,.032f)*U;
                wad.rotation=surfaceFrame;
                wad.localScale=Vector3.one*.45f;
            }
            else
            {
                wad.localPosition=Jammed?Roller+X*.052f+Y*.044f:Wrapper+Y*.019f;
                wad.localRotation=Quaternion.identity;
                wad.localScale=Jammed?new Vector3(1.08f,1.55f,2.6f):Vector3.one;
            }
        }

        void GumTick(float step)
        {
            if(gumUntil>0 && elapsed>=gumUntil)
            {
                bool coldWad=gum==GumState.Soft;
                SetGum(coldWad?GumState.Hard:GumState.Discarded);
                if(coldWad)Tell("Gum hardened   /   Warm it in coffee again");
                else if(!GardenSide)Tell("Roller released   /   Fresh gum on the foil");
            }
            if(!Jammed)rollerWheel.Rotate(X,145*step);
            else if(mechanic>=0 && (elapsed>=inspectionUntil ||
                !CanReceive(mechanic)))mechanic=-1;
            float beat=Mathf.Repeat(elapsed*2,1);
            rollerLamp.localScale=Jammed?new Vector3(1,1+1.8f*(1-beat),1):Vector3.one;
        }

        bool UseGum()
        {
            if(flying || carrying || shuttle || witnessed)return false;
            if(gum==GumState.Discarded && OnFloor && Close(Wrapper,.32f))
            {
                SetGum(GumState.Hard);
                sounds.Play(sounds.grip,.46f);
                Tell("Hard gum   /   Soften it in the coffee");
            }
            else if(InGel && Near(bay.coffee,.48f))
            {
                SetGum(GumState.Soft,PliableSeconds);
                chemistry.AbsorbCoffee();
                sounds.Play(sounds.swallow,.5f);
                Tell("Soft gum   /   Wedge the lift roller before it cools");
            }
            else if(InGel && AtRoller)
            {
                if(gum!=GumState.Soft || service>0)
                {
                    sounds.Play(sounds.grip,.34f,.54f);
                    Tell(gum!=GumState.Soft?"Too hard   /   Try the coffee":"Lift in service   /   Keep the gum");
                    return true;
                }
                SetGum(GumState.Wedged,JamSeconds);
                sounds.Play(sounds.grip,.55f,.73f);
                // A fault notification goes to one available person. An
                // inspection, sleep, a page or a sample transfer takes priority.
                for(int i=0;i<3;i++)
                {
                    int candidate=(Idris+i)%3;
                    if(!CanReceive(candidate) || candidate==electrician || candidate==listener || candidate==responder || candidate==heatResponder || CheckingComp(candidate))continue;
                    mechanic=candidate;
                    inspectionUntil=elapsed+policy.investigateSeconds;
                    NotifySuit(candidate,false);
                    break;
                }
                Tell("Roller stuck   /   Board the lift and press Q");
            }
            else if(gum==GumState.Wedged && Riding && liftHeight<.025f)
            {
                SetGum(GumState.Ascent,RideSeconds);
                sounds.Play(sounds.rise,.48f);
                Tell("Service return   /   Step off at R-12");
            }
            else return false;
            return true;
        }

        string GumHint()
        {
            if(gum==GumState.Discarded && Close(Wrapper,.65f))return "Q    Pick up gum on the foil";
            if(InGel && Near(bay.coffee,.48f))return "Q    Soften gum in coffee";
            if(gum==GumState.Hard && !AtRoller && !GardenSide && !Riding)return "Hard gum   /   Find the coffee";
            if(InGel && AtRoller)return "Q    Wedge lift roller";
            if(gum==GumState.Wedged)return Riding?"Q    Engage service return":
                "Board the lift    /    "+Mathf.CeilToInt(GumLeft)+" s";
            if(gum==GumState.Ascent && Riding)return liftHeight>8.3f?"Step off toward R-12":"Stay aboard";
            if(gum==GumState.Soft && !Riding)return "Lift roller    /    "+Mathf.CeilToInt(GumLeft)+" s";
            return null;
        }

        bool GumLeg(out Leg detour)
        {
            detour=default;
            if(!Jammed && (Here.y>1 || Riding))return false;
            if(gum==GumState.Ascent && Riding)detour=new Leg("R-12",bay.samples[1].position/U);
            else if(gum==GumState.Hard)detour=new Leg("Coffee",bay.coffee.position/U);
            else if(gum==GumState.Soft)detour=new Leg("Roller",Roller);
            else if(gum==GumState.Wedged)detour=new Leg("Lift",new Vector3(-4.23f,.09f,-8.52f));
            else if(gum==GumState.Discarded && Day==1 && clip && answers==1)detour=new Leg("Gum",Wrapper);
            else return false;
            return true;
        }
    }
}
#endif
