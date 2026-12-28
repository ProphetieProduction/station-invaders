// Compiled by Test-MeridianTapes.ps1. Run every recorded input frame, including
// the final idle tail after the real trial would have detected its verdict.
namespace StationInvaders.Lab
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;

    public partial class ControlCheck
    {
        /*DRIVER*/

        // Timing and CSV output are measured in the player. Check that the
        // real parser consumes the marker without spending a controller tick.
        sealed class CrewProfile
        {
            public readonly string marker;
            public CrewProfile(string mode){marker=mode;}
            public void Save(){}
        }
        public string ProfileMarker=>crewProfile?.marker;

        static class Application { public static string persistentDataPath=""; }
        static class File
        {
            public static string[] lines;
            public static string[] ReadAllLines(string path)=>lines;
            public static bool Exists(string path)=>true;
        }
        int verdict;
        bool littleJoins;
        class Child { public int Phase; }
        Child little=new();
        float protection;
        Vector3 Z=new(0,0,1);

        // Input tapes start directly in the garden. The separate Clouds
        // observer checks the live drawing and timing in the Android player.
        float ReunionTime=>-1;
        sealed class Signal
        {
            public static implicit operator bool(Signal value)=>value!=null;
            public Signal gameObject=>this;
            public bool activeInHierarchy=>false;
        }
        Signal signalBed=>null;

        class SamplingTrial
        {
            public SamplingTrial(bool capture){}
            public void Input(ControlCheck lab)=>throw new InvalidOperationException("Sampling needs the live scene");
        }
        class CloudPassage
        {
            public CloudPassage(bool capture){}
            public void Observe(ControlCheck lab,Vector3 p){}
        }

        class NoorWalk
        {
            public readonly bool capture;
            public NoorWalk(bool capture){this.capture=capture;}
            public void Observe(ControlCheck lab,Vector3 p){}
        }

        class HitchhikerWalk
        {
            public readonly bool capture;
            public HitchhikerWalk(bool capture){this.capture=capture;}
            public void Observe(ControlCheck lab,Vector3 p){}
        }

        public string Walk(string tape,bool solo)
        {
            File.lines=tape.Split('\n');
            Time.unscaledTime=0;
            arriving=true;
            float speed=0,yaw=0;
            for(int tick=0;tick<648;tick++)
            {
                Time.unscaledTime+=1f/30;
                ReadXR();
                if(xrStart)arriving=false;
                if(routeTick!=tick+1 || xrSolo!=solo || xrSoloLeft || xrSuspended || xrGrabLeft ||
                    xrGrabRight || xrJump || xrWait || xrFlat || xrBook || xrUse || xrMove.x!=0 ||
                    xrMove.z!=(tick>=193?1:0))throw new Exception("Unexpected Noor input at "+tick);
                speed+=Math.Clamp(xrTurn*68-speed,-12,12);
                yaw+=speed/30;
                if(tick>=193 && Math.Abs(yaw+31.5f)>.01f)throw new Exception("Noor heading "+yaw);
            }
            if(arriving || noorQA==null || noorQA.capture!=solo || routeRemaining!=0 || routeIndex!=route.Count)
                throw new Exception("Noor route incomplete");
            return $"solo={solo} Noor walk inputs={routeTick} heading={yaw:F1} hands free";
        }

        // Photo instructions have no duration. In solo mode -PrepareOnly
        // removes camera instructions but must keep the surrounding movement.
        void CheckPortraits(bool solo)
        {
            var photos=new List<int>();
            int frame=0;
            foreach(var line in File.lines)
            {
                if(line.StartsWith("photo ") && frame>=371 && frame<=1071)photos.Add(frame);
                if(int.TryParse(line.Split(' ')[0],out int ticks))frame+=ticks;
            }
            string actual=string.Join(",",photos);
            if(actual!=(solo?"":"463,483,501,533"))
                throw new Exception("Noor portrait timings changed at "+actual);
        }

        public string Replay(string tape,bool solo,bool early,bool visit)
        {
            File.lines=tape.Split('\n');
            CheckPortraits(solo);
            Time.unscaledTime=0;
            Time.captureFramerate=0;
            Debug.lines.Clear();
            arriving=true;
            int frames=visit?8027:solo?14570:14417;
            int total=0,pins=0,uses=0,noor=0;
            string notes="";
            float yaw=0,speed=0;
            bool useHeld=false,noteHeld=false;
            for(int tick=0;tick<frames;tick++)
            {
                void Require(bool ok,string label)
                {
                    if(!ok)throw new Exception($"solo={solo}, releaseLift={early}, frame={tick}: {label}");
                }
                // Set up the scene states needed by the input decoder. The
                // fixture cannot establish successful travel, contacts or story.
                if(routeRemaining==0 && routeIndex<route.Count && route[routeIndex].tokens[0]=="home")
                {
                    Here=routePrev=new(4.095f,0,-3.98f);
                    haveBrine=haveAster=opened=brood=true;
                }
                int labTick=tick-(solo?153:0);
                flying=labTick==10794;
                PlayingCall=tick>4200 && tick<4500 || labTick>=13087 && labTick<13120 || labTick>=14008;
                Time.unscaledTime+=1f/30;
                ReadXR();
                Require(!routeFinished && !xrSuspended && !xrBook && routeTick==tick+1,"dropped or repeated frame");
                Require(xrSolo==solo && !xrSoloLeft && xrRight.connected && xrLeft.connected!=solo,"controller mode");
                Require(xrRight.stick.magnitude<=1.0001f && xrLeft.stick.magnitude<=1.0001f,"impossible stick value");
                if(tick==40){Require(xrStart,"start");arriving=false;}
                var step=route[routeIndex-1];
                bool Has(string token)=>Array.IndexOf(step.tokens,token)>=0;
                Require(Has("K")==xrHigher && Has("J")==xrLower,"note binding");
                Require(Has("T")==xrWait && Has("Q")==xrUse && Has("Space")==xrJump,"wait, use or jump");
                if(xrUse && !useHeld)uses++;
                useHeld=xrUse;
                if(!noteHeld && (xrHigher || xrLower))notes+=xrHigher?"H":"L";
                noteHeld=xrHigher || xrLower;
                if(xrPin)pins++;
                if(tick>=371 && tick<1071)
                {
                    Require(xrFlat && xrMove.x==-1 && xrMove.z==0 && xrTurn==0 && !xrWait &&
                        !xrJump && !xrUse && total==tick,"Noor sidestep interrupted");
                    noor++;
                }
                if(tick==1071)Require(total==1071 && xrWait && xrMove.magnitude==0,"Noor exit");
                if(Has("!R"))Require(xrGrabLeft && xrGrabRight,"paired draw");
                if(routePoint.HasValue)Require(xrGrabLeft,"first arm");
                left.held=xrGrabLeft;
                right.held=xrGrabRight;
                Paired=left.held && right.held;
                tension=Paired && Has("S")?1:0;
                // Integrate only the yaw input, without collision or launch forces.
                speed+=Math.Clamp(xrTurn*68-speed,-12,12);
                yaw+=speed/30;
                if(tick==3035 || tick==(solo?4525:4517))Require(Math.Abs(yaw)<.01f,"garden heading");
                if(tick==3802)Require(Math.Abs(yaw-(solo?-90:0))<.01f,"Aster heading");
                if(visit && tick>=6042)
                {
                    Require(!xrJump && !xrUse && !xrWait && !xrGrabLeft && !xrGrabRight,"on foot without anchors");
                    float z=tick<(solo?6692:6734)?-1:tick>=7648 && tick<7742?1:0;
                    Require(xrMove.z==z && xrMove.x==0,"rendezvous input");
                    if(tick>=6840)Require(Math.Abs(yaw+170)<.01f && !xrGuiding,"facing Noor with compass folded");
                    Require(xrFlat==(tick>=7842 && tick<7882),"hide and release");
                }
                if(labTick==10793)
                    Require(Math.Abs(yaw-(solo?-146.5f:213.5f))<.01f && total==29918 && xrJump,"sling timing or heading");
                if(labTick==11542)Require(xrUse==early,"lift release");
                total+=xrWait?18:1;
            }
            if(visit)
            {
                if(hitchQA==null || hitchQA.capture!=solo || routeHome || routeRemaining!=0 || routeIndex!=route.Count ||
                    total!=8979 || uses!=4 || notes!="LHH" || pins!=0 || noor!=700 || xrGuiding)
                    throw new Exception($"Unexpected visit end. ticks={total} uses={uses} notes={notes}");
                return $"solo={solo} Hitchhiker inputs={frames} advance=94 neutral=100 flatten=40 release=145";
            }
            if(Time.captureFramerate!=30 || !xrGuiding || !routeHome || routeRemaining!=0 || routeIndex!=route.Count ||
                total!=33542 || noor!=700 || notes!="LHHLHHHLLHLH" || uses!=(early?11:10) ||
                pins!=(solo?116:0) || solo && !(routePinSeen && routeDrawSeen))
                throw new Exception($"Unexpected tape end. ticks={total} Noor={noor} notes={notes} uses={uses} pin={pins}");
            return $"solo={solo} releaseLift={early} frames={frames} weightedTicks={total} Noor={noor} notes={notes.Length} pin={pins}";
        }
    }
}
