#if MERIDIAN_ROUTE_QA && UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace StationInvaders.Lab
{
    // Only in the .trial application. Supply controller samples and a pointing
    // direction. ReadXR, contact, movement, clocks and story run unmodified.
    public partial class GlueLab
    {
        sealed class Step
        {
            public int ticks;
            public string[] tokens;
            public float turn;
        }

        readonly List<Step> route=new();
        int routeIndex,routeTick,routeRemaining;
        Vector3? routePoint;
        Vector3 routePrev;
        bool routeFinished,routeStarted,routeHome,routeSolo,routePinSeen,routeDrawSeen;
        float routeMax;
        string routeState;
        SamplingTrial samplingQA;
        NoorWalk noorQA;
        HitchhikerWalk hitchQA;

        // A separate post-hatch observation, ending in the garden. This reads
        // the previous simulation frame. The only inputs come from the tape.
        sealed class HitchhikerWalk
        {
            readonly string prefix;
            bool met,walked,peak,late,approached,hidden,played,hop;
            int peakFrame;
            float closest=float.PositiveInfinity;
            public HitchhikerWalk(bool capture)
            {
                if(capture)prefix="Guest-"+System.DateTime.UtcNow.Ticks.ToString("X")+"-";
            }
            void Photo(string stage,bool right=false)
            {
                if(prefix==null)return;
                var file=prefix+stage+".png";
                ScreenCapture.CaptureScreenshot(file,right?ScreenCapture.StereoScreenCaptureMode.RightEye:
                    ScreenCapture.StereoScreenCaptureMode.LeftEye);
                Debug.Log("[Orbit QA] GUEST photo="+file);
            }
            public void Observe(GlueLab lab,Vector3 p)
            {
                bool tail=lab.routeIndex==lab.route.Count;
                if(!lab.brood)
                {
                    if(tail)lab.RouteEnd("FAIL Hitchhiker missing colony");
                    return;
                }
                if(lab.shuttle || lab.flying || lab.left.held || lab.right.held || lab.xrWait)
                {lab.RouteEnd("FAIL Hitchhiker left the walking route");return;}
                int n=lab.routeTick;
                Vector3 feet=lab.gardener.localPosition;
                float stopGap=Vector3.Distance(feet,lab.stations[7]);
                float playerGap=Vector3.Distance(p,lab.stations[7]);
                var source=lab.noorShelter;
                bool inside=source.Contains(lab.position);
                bool clear=LabHabitat.Visible(source.Center,lab.position+lab.Normal*(.037f*U));
                float edge=source.SignedDistance(lab.position)/U;
                if(lab.stop==7)closest=Mathf.Min(closest,edge);
                var projected=lab.view.WorldToViewportPoint(lab.leafGuest.position,lab.view.stereoEnabled?
                    Camera.MonoOrStereoscopicEye.Left:Camera.MonoOrStereoscopicEye.Mono);
                bool visible=lab.leafGuest.gameObject.activeInHierarchy && projected.z>0 &&
                    projected.x>0 && projected.x<1 && projected.y>0 && projected.y<1;
                bool full=visible && inside && clear && lab.hatch>=7 && lab.sharedWalk>=.14f && lab.peek>=.999f;
                void Report(string stage)
                {
                    float guestDistance=Vector3.Distance(lab.view.transform.position,lab.leafGuest.position)/U;
                    Debug.Log($"[Orbit QA] GUEST {stage} n={n} t={lab.elapsed:F2} player={p:F3} stop={lab.stop} noor={feet:F3} playerTo7={playerGap:F3} noorTo7={stopGap:F3} edge={edge:F3} inside={inside} clear={clear} cold={lab.cold:F1} hatch={lab.hatch:F2} shared={lab.sharedWalk:F3} peek={lab.peek:F2} visible={visible} eye={projected:F3} guestDistance={guestDistance:F3} near={lab.guestNear:F2} hide={lab.guestHide:F2} played={lab.guestPlayed}");
                }
                if(playerGap<4 && n%30==0)Report("Approach");
                if(!met && lab.stop==7 && stopGap<.02f && inside && clear)
                {met=true;Report("Meeting");}
                if(met && !walked && lab.stop==8 && lab.xrMove.z>.9f && inside && clear && lab.sharedWalk>=.14f)
                {walked=true;Report("Together");}
                if(!peak && walked && full)
                {peak=true;peakFrame=n;Report("Peak");Photo("PeakLeft");}
                if(peak && n==peakFrame+10 && full && lab.view.stereoEnabled)
                {Report("OtherEye");Photo("PeakRight",true);}
                if(!approached && lab.guestNear>.94f)
                {approached=true;Report("Near");Photo("NearLeft");}
                if(!hidden && lab.guestHide>.88f)
                {hidden=true;Report("Hide");Photo("HideLeft");}
                if(!played && lab.guestPlayed)
                {played=true;Report("Reply");Photo("ReplyLeft");}
                if(!hop && played && lab.visit.hop>.30f && lab.visit.hop<.50f)
                {hop=true;Report("Hop");Photo("HopLeft");}
                if(!tail)return;
                // Leave one second of recorded time for Android to write the last PNG.
                if(lab.routeRemaining==30)
                {late=visible;Report("End");Photo("EndLeft");}
                if(lab.routeRemaining!=0)return;
                bool ok=met && walked && peak;
                lab.RouteEnd($"{(ok?"PASS":"FAIL")} Hitchhiker met={met} together={walked} peak={peak} late={late} minEdge7={closest:F3}m near={approached} hidden={hidden} played={played}");
            }
        }

        // Observer only. Read the live shelter, wrist, bead and player motion
        // after the previous Update, without moving the camera or the player.
        sealed class NoorWalk
        {
            readonly string prefix;
            bool entered,raised,invited,pointed,alone,chilled,along,arrived;
            int together;
            float low,walk;
            public NoorWalk(bool capture)
            {
                if(capture)prefix="Noor-"+System.DateTime.UtcNow.Ticks.ToString("X")+"-";
            }
            void Photo(string name)
            {
                if(prefix==null)return;
                string path=prefix+name+".png";
                ScreenCapture.CaptureScreenshot(path,ScreenCapture.StereoScreenCaptureMode.LeftEye);
                Debug.Log("[Orbit QA] NOOR photo="+path);
            }
            public void Observe(GlueLab lab, Vector3 p)
            {
                int n=lab.routeTick;
                if(lab.left.held || lab.right.held || lab.xrGrabLeft || lab.xrGrabRight ||
                    lab.xrFlat || lab.xrWait || lab.flying || lab.shuttle || lab.Fasten)
                {
                    lab.RouteEnd("FAIL Noor requires unassisted walking with free hands");
                    return;
                }
                var source=lab.noorShelter;
                bool inside=source.Contains(lab.position);
                var feet=lab.gardener.localPosition;
                bool walking=lab.stop==1 && Vector3.Distance(feet,lab.stations[0])>.001f &&
                    Vector3.Distance(feet,lab.stations[1])>.018f;
                bool advancing=lab.xrMove.z>.9f && lab.xrTurn==0;
                if(walking && advancing && inside && lab.safe)
                {
                    float step=Vector3.Dot(p-lab.routePrev,(lab.stations[1]-lab.stations[0]).normalized);
                    if(step>0){walk+=step;together++;}
                    if(!alone)
                    {
                        bool overlap=false;
                        foreach(var other in BioRefuge.BioRefugeSource.ActiveSources)
                            if(other && other!=source && other.Contains(lab.position)){overlap=true;break;}
                        alone=!overlap;
                    }
                }
                var eye=lab.view.stereoEnabled?Camera.MonoOrStereoscopicEye.Left:Camera.MonoOrStereoscopicEye.Mono;
                var palm=lab.view.WorldToViewportPoint(lab.gardenerPose.Palm,eye);
                var bead=lab.view.WorldToViewportPoint(lab.dew.position,eye);
                bool InFrame(Vector3 v)=>v.z>0 && v.x>0 && v.x<1 && v.y>0 && v.y<1;
                void Mark(string stage)
                {
                    Debug.Log($"[Orbit QA] NOOR {stage} n={n} t={lab.elapsed:F2} distance={source.SignedDistance(lab.position)/U:F3} inside={inside} safe={lab.safe} only={alone} palm={palm:F2} dew={bead:F2} height={lab.dew.localPosition.y:F3} cold={lab.cold:F2}");
                    Photo(stage);
                }
                if(inside && lab.dew.gameObject.activeInHierarchy && InFrame(bead))
                {
                    if(!entered && lab.warmDrop>0 && lab.warmDrop<.5f)
                    {entered=true;low=lab.dew.localPosition.y;Mark("Entry");}
                    if(!raised && entered && lab.warmDrop>.95f && lab.dew.localPosition.y-low>.03f)
                    {raised=true;Mark("Dew");}
                }
                if(inside && lab.offer>.92f && InFrame(palm))
                {
                    if(!invited){invited=true;Mark("Hand");}
                    if(!pointed && lab.dwell<.65f){pointed=true;Mark("Point");}
                }
                if(!along && walk>.33f){along=true;Mark("Along");}
                if(!chilled && entered && !inside && !lab.safe && lab.cold>.5f){chilled=true;Mark("Cold");}
                if(!arrived && lab.stop==1 && !walking && Vector3.Distance(feet,lab.stations[1])<=.018f)
                {arrived=true;Mark("Stop");}
                if(lab.routeIndex!=lab.route.Count || lab.routeRemaining!=0)return;
                bool ok=entered && raised && invited && alone && along && arrived;
                lab.RouteEnd($"{(ok?"PASS":"FAIL")} Noor walk={walk:F2}m together={together/30f:F2}s alone={alone} dew={raised} hand={invited} pointed={pointed} cold={chilled} finishSheltered={inside}");
            }
        }

        CloudPassage cloudQA;
        bool routeSawClouds,routeCheckedDirect;

        // Only the QA player has this observer. The frame before ReadXR is the
        // last completed game frame. Nothing here writes to the guide or to the clock.
        sealed class CloudPassage
        {
            readonly string prefix;
            bool family,squeeze,wait,grab,labScene,released,exit,glass;
            bool walked,reunion,wave,rightWave,reply,quiet;
            float lastSignal=-1;
            public CloudPassage(bool capture)
            {
                if(capture)prefix="Cloud-"+System.DateTime.UtcNow.Ticks.ToString("X")+"-";
            }
            public void Observe(GlueLab lab,Vector3 p)
            {
                int n=lab.routeTick;
                bool gate=lab.preludeRelease;
                float t=lab.preludeTime;
                float signal=lab.ReunionTime;
                bool active=lab.signalBed && lab.signalBed.gameObject.activeInHierarchy;
                if(active!=(signal>=0))
                {lab.RouteEnd("FAIL Clouds reunion object and clock disagree");return;}
                if((lab.inPrelude || gate) && (lab.elapsed>0 || lab.cold>0))
                {lab.RouteEnd("FAIL Clouds mission already ticking");return;}
                if(t>1 && t<5 && lab.cloudYoung && lab.cloudYoung.gameObject.activeInHierarchy)family=true;
                if(t<5 && lab.echoFlat>.94f)squeeze=true;
                if(n==379 && lab.inPrelude && t==10 && !lab.preludeCaught)wait=true;
                if(lab.preludeReach>.97f)grab=true;
                if(t>17 && lab.transfer && lab.transfer.gameObject.activeInHierarchy)labScene=true;
                if(t>14 && t<17 && lab.answeredGlass)glass=true;
                if(gate && (p-Berth).sqrMagnitude<.001f)released=true;
                if(released && !gate && !lab.inPrelude && !lab.arriving && !lab.clouds &&
                    lab.transfer && !lab.transfer.gameObject.activeInHierarchy && lab.restingSuit.activeSelf)exit=true;
                void Mark(string tag,bool right=false)
                {
                    Debug.Log($"[Orbit QA] CLOUD {tag} n={n} scene={t:F2} clock={lab.elapsed:F2} flat={lab.echoFlat:F2} grip={lab.preludeReach:F2} gate={gate} pos={p:F2} reunion={signal:F2}");
                    if(prefix==null)return;
                    var name=prefix+tag+".png";
                    ScreenCapture.CaptureScreenshot(name,right?ScreenCapture.StereoScreenCaptureMode.RightEye:ScreenCapture.StereoScreenCaptureMode.LeftEye);
                    Debug.Log("[Orbit QA] CLOUD photo="+name);
                }
                if(signal>=0)
                {
                    var renderer=lab.signalBed.GetComponent<Renderer>();
                    if(!renderer || !renderer.enabled || renderer.forceRenderingOff)
                    {lab.RouteEnd("FAIL Clouds reunion renderer disabled");return;}
                    if(!released || gate || lab.inPrelude || lab.arriving || quiet || signal<lastSignal ||
                        signal>4.55f || Mathf.Abs(signal-lab.elapsed)>.10f)
                    {lab.RouteEnd("FAIL Clouds misplaced reunion");return;}
                    if(lastSignal<0)
                    {
                        if(signal>.10f){lab.RouteEnd("FAIL Clouds late reunion");return;}
                        Debug.Log($"[Orbit QA] REUNION Start n={n} age={signal:F2} clock={lab.elapsed:F2}");
                    }
                    if(!reunion && signal>=1.75f){reunion=true;Mark("Reunion");}
                    if(!wave && signal>=2.77f){wave=true;Mark("Wake");}
                    if(!rightWave && signal>=2.87f){rightWave=true;Mark("WakeRight",true);}
                    if(!reply && signal>=3.45f){reply=true;Mark("Reply");}
                    lastSignal=signal;
                }
                else if(lastSignal>=0 && !quiet)
                {
                    if(!reply || lastSignal<4.40f || signal!=-1)
                    {lab.RouteEnd("FAIL Clouds early reunion end");return;}
                    quiet=true;
                    Debug.Log($"[Orbit QA] REUNION End n={n} last={lastSignal:F2} clock={lab.elapsed:F2}");
                }
                switch(n)
                {
                    case 98:Mark("Family");break;
                    case 101:Mark("FamilyRight",true);break;
                    case 164:Mark("Echo");break;
                    case 271:Mark("Intake");break;
                    case 365:Mark("Ring");break;
                    case 369:Mark("RingRight",true);break;
                    case 401:Mark("Hold");break;
                    case 404:Mark("HoldRight",true);break;
                    case 526:Mark("Bench");break;
                    case 530:Mark("BenchRight",true);break;
                    case 582:Mark("Hand");break;
                    case 615:Mark("Lift");break;
                    case 667:Mark("Walk");break;
                    case 730:Mark("Signal");break;
                    case 793:Mark("Answer");break;
                    case 843:Mark("Release");break;
                    case 893:Mark("Entry");break;
                    case 924:walked=p.z>14.96f && lab.elapsed>1 && lab.elapsed<3;break;
                }
                if(lab.routeIndex!=lab.route.Count || lab.routeRemaining!=0)return;
                bool pass=family && squeeze && wait && grab && labScene && glass && released && exit && walked &&
                    reunion && reply && quiet && signal==-1 && (p-Berth).sqrMagnitude<4 &&
                    !lab.flying && !lab.left.held && !lab.right.held && lab.elapsed>4.55f && lab.elapsed<5.1f;
                lab.RouteEnd($"{(pass?"PASS":"FAIL")} Clouds family={family} squeeze={squeeze} pause={wait} grip={grab} carry={labScene} touch={glass} release={released} clean={exit}");
            }
        }

        // Trial only. Measure from Update to the next Update, retaining the
        // original route tick. Flush once at the verdict, outside measured play.
        enum RoutePhase { Logic, Late, Detail, Visibility }
        sealed class CrewProfile
        {
            struct Sample
            {
                public int tick,collections;
                public double start,frame,update,late,crew,visibility;
                public FrameTiming timing;
            }
            readonly Sample[] samples=new Sample[20000];
            readonly FrameTiming[] latest=new FrameTiming[1];
            int count;
            ulong lastStamp;
            public readonly bool full;
            readonly bool compareHull;
            public CrewProfile(string mode) { full=mode=="profile-full";compareHull=mode=="profile-hull"; }
            // Symmetric 60-frame blocks with normal crew detail.
            static bool FilterAt(int tick)=>tick/60%4 is 0 or 3;
            public bool FilterHull=>!compareHull || count==0 || FilterAt(samples[count-1].tick);
            static double Now=>Time.realtimeSinceStartupAsDouble*1000;
            public void Begin(int tick)
            {
                double now=Now;
                if(count>0)samples[count-1].frame=now-samples[count-1].start;
                if(count==samples.Length)throw new System.InvalidOperationException("Crew profile capacity exceeded");
                ref var row=ref samples[count++];
                row.start=now;
                row.tick=tick;
                row.collections=System.GC.CollectionCount(0);
                // Unity returns delayed samples. Never count one timestamp twice.
                FrameTimingManager.CaptureFrameTimings();
                if(FrameTimingManager.GetLatestTimings(1,latest)>0 && latest[0].frameStartTimestamp!=lastStamp)
                {
                    row.timing=latest[0];
                    lastStamp=row.timing.frameStartTimestamp;
                }
            }
            public readonly struct Span : System.IDisposable
            {
                readonly CrewProfile owner;
                readonly int index;
                readonly RoutePhase phase;
                readonly double start;
                public Span(CrewProfile crewProfile,RoutePhase phase)
                {
                    owner=crewProfile;index=owner.count-1;this.phase=phase;start=Now;
                }
                public void Dispose()
                {
                    if(owner==null || index<0)return;
                    double ms=Now-start;
                    ref var row=ref owner.samples[index];
                    if(phase==RoutePhase.Logic)row.update=ms;
                    else if(phase==RoutePhase.Late)row.late=ms;
                    else if(phase==RoutePhase.Detail)row.crew=ms;
                    else row.visibility=ms;
                }
            }
            public void Save()
            {
                using var file=new StreamWriter(Path.Combine(Application.persistentDataPath,"CrewFrames.csv"));
                file.WriteLine("mode,tick,frame,update,late,crew,visibility,gc,cpu,main,wait,render,gpu");
                for(int i=0;i<count-1;i++)
                {
                    var r=samples[i];var t=r.timing;
                    string mode=compareHull?(FilterAt(r.tick)?"HullOn":"HullOff"):full?"Full":"Auto";
                    file.WriteLine(System.FormattableString.Invariant(
                        $"{mode},{r.tick},{r.frame:F4},{r.update:F4},{r.late:F4},{r.crew:F4},{r.visibility:F4},{samples[i+1].collections-r.collections},{t.cpuFrameTime:F4},{t.cpuMainThreadFrameTime:F4},{t.cpuMainThreadPresentWaitTime:F4},{t.cpuRenderThreadFrameTime:F4},{t.gpuFrameTime:F4}"));
                }
            }
        }
        CrewProfile crewProfile;
        CrewProfile.Span MeasurePhase(RoutePhase phase)=>crewProfile==null || routeFinished?default:new CrewProfile.Span(crewProfile,phase);

        void RouteLoad(string path)
        {
            foreach(string raw in File.ReadAllLines(path))
            {
                var line=raw.Trim();
                if(line.Length==0 || line.StartsWith("#"))continue;
                if(route.Count==0 && (line=="profile-auto" || line=="profile-full" || line=="profile-hull"))
                {
                    crewProfile=new CrewProfile(line);
                    Debug.Log("[Meridian] "+line);
                    continue;
                }
                if(route.Count==0 && (line=="sampling" || line=="sampling capture"))
                {samplingQA=new SamplingTrial(line=="sampling capture");continue;}
                if(line=="solo-right" && route.Count==0){routeSolo=true;continue;}
                if(route.Count==0 && (line=="follow-noor" || line=="follow-noor capture"))
                {noorQA=new NoorWalk(line=="follow-noor capture");continue;}
                if(route.Count==0 && (line=="hitchhiker" || line=="hitchhiker capture"))
                {hitchQA=new HitchhikerWalk(line=="hitchhiker capture");continue;}
                if(route.Count==0 && (line=="clouds" || line=="clouds capture"))
                {cloudQA=new CloudPassage(line=="clouds capture");continue;}
                var t=line.Split(' ',System.StringSplitOptions.RemoveEmptyEntries);
                if(t[0]=="shot" || t[0]=="photo")continue;
                int ticks=t[0]=="home"?0:int.Parse(t[0]);
                var input=new Step {ticks=ticks,tokens=t};
                if((routeSolo || noorQA!=null || hitchQA!=null) && t.Length==2 && t[1].StartsWith("Turn:"))
                {
                    // Constant stick deflection followed by a neutral coast. The
                    // same acceleration and braking ramps as in player control.
                    float angle=float.Parse(t[1].Substring(5),CultureInfo.InvariantCulture);
                    input.turn=angle*30/(ticks*68);
                    if(ticks<=0 || float.IsNaN(input.turn) || Mathf.Abs(input.turn)>1)
                        throw new InvalidDataException("Unreachable stick turn: "+line);
                }
                route.Add(input);
            }
            // Keep all 924 original samples and their photo times. Only the
            // short Clouds observer waits at the berth to see the reply fade.
            if(cloudQA!=null)route.Add(new Step{ticks=74,tokens=new[]{"74"}});
            // PC arrows turn at 105 deg/s. Take time from adjacent pauses so
            // the 68 deg/s stick has the same total angle after deceleration.
            for(int i=1;i+1<route.Count;i++)
            {
                var step=route[i];
                if(step.tokens.Length!=2 || step.tokens[1]!="RightArrow")continue;
                int ticks=Mathf.CeilToInt(step.ticks*105f/68);
                int more=ticks-step.ticks;
                var before=route[i-1];
                var after=route[i+1];
                int pre=before.tokens.Length==1?Mathf.Min(before.ticks-1,more):0;
                if(after.tokens.Length!=1 || after.ticks-(more-pre)<6)
                    throw new InvalidDataException("Turn needs longer pauses");
                before.ticks-=pre;
                after.ticks-=more-pre;
                step.turn=step.ticks*105f/(ticks*68);
                step.ticks=ticks;
            }
            Time.captureFramerate=30;
            Debug.Log("[Orbit QA] 30 Hz replay, steps="+route.Count+(routeSolo?" solo-right":""));
        }

        void RouteEnd(string reason)
        {
            routeFinished=true;
            crewProfile?.Save();
            Debug.Log($"[Orbit QA] {reason} n={routeTick} t={elapsed:F2} max={routeMax:F4}m");
        }

        void RouteInput()
        {
            xrRight=new XRHand {connected=true};
            xrLeft=routeSolo?default:xrRight;
            if(routeFinished)return;
            if(route.Count==0)
            {
                var path=Path.Combine(Application.persistentDataPath,"MeridianTraversal.txt");
                if(!File.Exists(path))return;
                RouteLoad(path);
                if(routeSolo)xrLeft=default;
            }
            if(samplingQA!=null){samplingQA.Input(this);return;}
            // These are the outputs of the previous frame, never overrides.
            if(routeSolo && routeTick>0 && (!xrSolo || xrSoloLeft))
            { RouteEnd("FAIL expected only the right controller");return; }
            var p=position/U;
            routeSawClouds|=inPrelude;
            if(!routeSawClouds)
            {
                if(ReunionTime!=-1 || (signalBed && signalBed.gameObject.activeInHierarchy))
                {RouteEnd("FAIL unexpected reunion without prologue");return;}
                if(!arriving && !routeCheckedDirect && elapsed>=4.5f)
                {
                    routeCheckedDirect=true;
                    Debug.Log($"[Orbit QA] REUNION Direct n={routeTick} age=-1 clock={elapsed:F2}");
                }
            }
            if(!arriving)
            {
                float delta=routeStarted?Vector3.Distance(p,routePrev):Vector3.Distance(p,Berth);
                routeMax=Mathf.Max(routeMax,delta);
                routeStarted=true;
                if(delta>.15f || carrier>=0 || protection>0 || Expired)
                {
                    RouteEnd($"FAIL at {p} jump={delta} carrier={carrier} protection={protection} expired={Expired}");
                    return;
                }
            }
            if(cloudQA!=null)
            {
                cloudQA.Observe(this,p);
                if(routeFinished)return;
            }
            if(noorQA!=null && !arriving)
            {
                noorQA.Observe(this,p);
                if(routeFinished)return;
            }
            if(hitchQA!=null && !arriving)
            {
                hitchQA.Observe(this,p);
                if(routeFinished)return;
            }
            routePrev=p;
            var state=$"{haveBrine}/{haveAster}/{opened}/{brood}/{gas}/{clip}/{answers}/{witnessed}/{verdict}/{little.Phase}/{littleJoins}";
            if(state!=routeState || routeTick%180==0 || routeRemaining==0)
            {
                Debug.Log($"[Orbit QA] {routeTick} t={elapsed:F2} {p:F3} fwd={surfaceFrame*Z:F2} cold={cold:F1} draw={tension:F2} {state}");
                routeState=state;
            }
            if(hitchQA==null && witnessed && saved && verdict==5 && routeHome && brood && littleJoins)
            {
                if(routeSolo && (!routePinSeen || !routeDrawSeen))
                { RouteEnd("FAIL no solo sling");return; }
                RouteEnd("PASS witnessed and answered");
                return;
            }
            while(routeRemaining==0)
            {
                if(routeIndex==route.Count){RouteEnd("FAIL missing verdict or passenger");return;}
                var step=route[routeIndex++];
                if(step.tokens[0]=="home")
                {
                    if(!haveBrine || !haveAster || !opened || !brood || shuttle || p.z>=12)
                    { RouteEnd("FAIL missing family at Halden");return; }
                    routeHome=true;
                    Debug.Log("[Orbit QA] Nursery to Halden "+routeTick);
                    continue;
                }
                routeRemaining=step.ticks;
                routePoint=null;
                foreach(var token in step.tokens)
                {
                    if(!token.StartsWith("@"))continue;
                    var xyz=token.Substring(1).Split(',');
                    float V(int i)=>float.Parse(xyz[i],CultureInfo.InvariantCulture);
                    routePoint=new Vector3(V(0),V(1),V(2))*U;
                }
            }
            var current=route[routeIndex-1];
            bool Has(string t)=>System.Array.IndexOf(current.tokens,t)>=0;
            if(routeSolo)
            {
                // The pin is a neutral stick tap. Only its release, processed by
                // MeridianStick and ReadXR, can secure the other end of the sling.
                if(xrPin && left.held && !routePinSeen)
                {
                    routePinSeen=true;
                    Debug.Log("[Orbit QA] SOLO pinned at "+routeTick);
                }
                if(xrPin && Paired && tension>.9f && Has("Space") && Has("!R"))
                {
                    routeDrawSeen=true;
                    Debug.Log("[Orbit QA] SOLO paired launch at "+routeTick);
                }
                bool wait=Has("T"),guide=Has("Guide");
                float side=Has("D")?1:Has("A")?-1:0;
                float axis=wait?-1:guide?1:Has("W")?1:Has("S")?-1:0;
                xrRight.stick=new Vector2(side!=0?side:current.turn,axis);
                xrRight.click=wait || guide || Has("Pin");
                xrRight.primary=Has("Space") || Has("Enter");
                xrRight.secondary=Has("Q");
                xrRight.grip=Has("LeftShift") || Has("K");
                xrRight.trigger=Has("!R") || Has("J");
                routeTick++;
                routeRemaining--;
                return;
            }
            xrLeft.stick=new Vector2(Has("D")?1:Has("A")?-1:0,Has("W")?1:Has("S")?-1:0);
            xrRight.stick.x=current.turn;
            xrRight.primary=Has("Space") || Has("Enter");
            xrRight.secondary=Has("Q");
            xrLeft.primary=Has("T");
            xrLeft.grip=Has("LeftShift");
            xrLeft.trigger=Has("!L") || Has("J");
            xrRight.trigger=Has("!R") || Has("K");
            xrLeft.click=Has("Guide");
            routeTick++;
            routeRemaining--;
        }
    }
}
#endif
