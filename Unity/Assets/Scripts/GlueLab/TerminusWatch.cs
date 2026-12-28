#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using StationInvaders.Crew;
using StationInvaders.Chemistry;
using StationInvaders.BioRefuge;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        const float U = LabHabitat.Units;
        readonly Dictionary<string,Vector3> ports = new Dictionary<string,Vector3>();
        readonly List<CrewScheduleEntry>[] plans = new List<CrewScheduleEntry>[3];
        readonly AudioSource[] voices = new AudioSource[5];
        readonly Mark[] tasks = new Mark[3];
        readonly int[] sweep = new int[2];
        readonly float[] docked = new float[2];
        readonly bool[] chasing = new bool[2];
        Light softbox;
        GlueChemistry chemistry;
        float elapsed, cold, protection, tray, opening, call, pulse, gripTime;
        Vector3 rest;
        int shift, carrier=-1, answers, beat;
        bool gas, clip, witnessed, disguised, drifting, safe, workout;
        string notice;
        float until;
        float DayLength => bay.schedule.TotalDuration;
        float Board => elapsed%DayLength;
        int Day => Mathf.Min(3,1+(int)(elapsed/DayLength));
        bool Expired => elapsed >= 3*DayLength && !witnessed;
        Vector3 Here => position/U;
        bool Near(Transform t,float r) => Vector3.Distance(t.position,position)<r*U;
        void Tell(string text,float seconds=4) { notice=text; until=Time.time+seconds; }

        readonly DeckCrew[] poses=new DeckCrew[3];
        Renderer[] legends;
        void LateUpdate()
        {
#if MERIDIAN_ROUTE_QA && UNITY_ANDROID && !UNITY_EDITOR
            using var lateScope=MeasurePhase(RoutePhase.Late);
#endif
            DisplaySenses();
            if(pauseOpen)return;
            TrackFooting();
            ShowHeat();
            ShowPower();
            ShowSurvival();
            if(signalProbe)RunSignalProbe();
            if(InGel)PlaceGum();
            SaveCampaign();
            ReflectDeck();
            UpdateRelay();
            if(legends==null) return;
            for(int i=0;i<legends.Length;i++)
            {
                var t=legends[i];
                Vector3 aim=t.transform.position-view.transform.position;
                if(!Readable(i,aim.magnitude/U)){t.enabled=false;continue;}
                if(t.name=="Inlay")
                {
                    t.enabled=Vector3.Dot(aim,t.transform.forward)>0 && aim.magnitude<32*U &&
                        aim.magnitude>.42f*U && LabHabitat.Visible(view.transform.position,t.transform.position-t.transform.forward*(.15f*U));
                    continue;
                }
                t.enabled=!arriving && !GardenSide && !t.name.Contains("PULSE") && !t.name.Contains("COLLECTION") && !t.name.Contains("TERMINUS") && aim.magnitude>1.1f*U && aim.magnitude<14*U && Vector3.Dot(aim,t.transform.forward)>0 &&
                    LabHabitat.Visible(view.transform.position,t.transform.position);
            }
        }

        void InitWatch(Light light)
        {
            softbox=light;
            LightDeck(light);
            InitInstruments();
            legends=InstallGlyphs();
            var strip=new Material(bay.dayStrip);
            foreach(var r in bay.GetComponentsInChildren<Renderer>())
                if(r.sharedMaterial==bay.dayStrip) r.sharedMaterial=strip;
            bay.dayStrip=strip;
            rest=bay.launch.position;
            foreach(var source in bay.GetComponentsInChildren<BioRefugeSource>()) source.Radius*=U;
            foreach(var port in bay.ports) ports.Add(port.name,port.localPosition);
            for(int i=0;i<5;i++)
            {
                Transform actor=i<3?bay.crew[i]:bay.cleaners[i-3];
                var sound=voices[i]=actor.gameObject.AddComponent<AudioSource>();
                sound.spatialBlend=.94f;
                sound.rolloffMode=AudioRolloffMode.Linear;
                sound.minDistance=U;
                sound.maxDistance=U*(i<3?8:4);
                if(i<3)
                {
                    poses[i]=new DeckCrew(bay,i,surface);
                    plans[i]=bay.schedule.EntriesFor((CrewMemberId)i);
                    actor.localPosition=StationPoint(i,Duty(i,plans[i][0].poiId));
                }
                else
                {
                    actor.localPosition=new Vector3(i==3?1.7f:-1.7f,0,i==3?-3:9);
                    sound.clip=bay.voices[9];
                    sound.loop=true;
                    sound.volume=.14f;
                    sound.Play();
                }
            }
            CrewLife();
            FitReceivers();
            BuildGum();
            BuildFlare();
            BuildProps();
            InitHandling();
            bay.mimic.gameObject.SetActive(false);
            RememberCrew();
            var point=new GameObject("Metabolism");
            point.transform.SetParent(transform,false);
            chemistry=point.AddComponent<GlueChemistry>();
            chemistry.driveLocomotion=false;
            chemistry.ExternalContacts=true;
            BuildPower();
            chemistry.bodyRadius*=U;
            chemistry.puddleRadius*=U;
            chemistry.puddleSpacing*=U;
            chemistry.puddleDropCost=.006f;
            chemistry.puddleMaterial=Paint("84422B");
            Tell("Sterilization in three days   /   Hold M for the deck plan",8);
        }

        // Via the clear central aisle. The travelling sample lift stops on both decks.
        static Vector3 Route(Vector3 p,Vector3 target)
        {
            Vector3 lift=new Vector3(-4.23f,p.y,-8.52f);
            if(Mathf.Abs(p.y-target.y)>.4f || (p.y>.35f && target.y==0) || (p.y>.31f && p.y<8.49f))
            {
                if(Vector3.Distance(p,lift)<.01f || (p.y>.31f && p.y<8.49f))
                    return new Vector3(lift.x,target.y,lift.z);
                target=lift;
            }
            float lane=Mathf.Sign(p.x)*.48f;
            if(p.y<.4f && Mathf.Abs(target.z-p.z)>.02f && Mathf.Abs(p.x-target.x)>.02f)
                return Mathf.Abs(p.x)>.51f ? new Vector3(lane,0,p.z) : new Vector3(lane,0,target.z);
            return target;
        }

        int CrewStep(float step,bool waiting)
        {
            int observer=-1;
            workout=false;
            for(int i=0;i<3;i++)
            {
                Transform person=bay.crew[i];
                var list=plans[i];
                int index=bay.schedule.ActiveEntryIndex(list,Board);
                var entry=list[index];
                var nextDuty=list[(index+1)%list.Count];
                float remaining=bay.schedule.EntryStart(nextDuty)-Board;
                if(remaining<=0)remaining+=DayLength;
                string id=entry.poiId;
                if(entry.activity==CrewActivity.Ronde)
                {
                    int k=(int)((Board-bay.schedule.EntryStart(entry))/(entry.patrolDwellSeconds+24))%(entry.patrolPoiIds.Length+1);
                    if(k>0) id=entry.patrolPoiIds[k-1];
                }
                id=Duty(i,id);
                Vector3 goal=StationPoint(i,id), p=person.localPosition;
                bool inspecting=i==observerId;
                bool diverted=Investigating(i,id);
                if(i==electrician)
                {
                    id="Breaker";
                    goal=Generator-X*.52f;
                }
                else if(i==mechanic)
                {
                    id="Governor";
                    goal=InspectionPoint;
                }
                else if(i==heatResponder)
                {
                    id="Heat";
                    goal=heatPoint+X*(heatPoint.x<0?.49f:-.49f);
                }
                else if(i==listener)
                {
                    id="Impact";
                    goal=new Vector3(clatter.x+(clatter.x>0?-.52f:.52f),0,clatter.z);
                }
                else if(diverted)
                {
                    id="Signal";
                    goal=new Vector3(pingPoint.x<0?-.48f:.48f,0,Mathf.Clamp(pingPoint.z,-10,10));
                }
                else if(i==Idris && elapsed-rackAt<9 && overrideTime>0)
                    goal=bay.lure.localPosition+new Vector3(.75f,-bay.lure.localPosition.y,0);
                else if(CanReceive(i) && !id.Contains("Couchette"))
                    DepartureSignal(i,remaining,nextDuty.departureTellSeconds);
                bool readingSignal=!inspecting && i!=carrier && !witnessed && !(i==Soo && call>0) &&
                    !id.Contains("Couchette") && CheckingComp(i);
                if(i==carrier) goal=gripTime<Raised?p:DeliveryStand;
                else if(inspecting) goal=p;
                else if(readingSignal)goal=p;
                bool arrived=Vector3.Distance(goal,p)<.02f;
                bool sleep=!inspecting && arrived && id.Contains("Couchette") && i!=carrier;
                bool sport=!readingSignal && !inspecting && arrived && id.Contains("Sport") && i!=carrier;
                settled[i]=arrived && !readingSignal && !inspecting && i!=carrier;
                sleeping[i]=sleep;
                if(sport) workout=true;
                tasks[i]=i==electrician?Mark.Bolt:i==listener?Mark.Bell:i==heatResponder?Mark.Flame:i==mechanic?Mark.Roller:readingSignal?Mark.Bell:inspecting?Mark.Crew:
                    i==carrier?Mark.Flask:sleep?Mark.Wait:sport?Mark.Tray:
                    id.Contains("R12") || id.Contains("Halden")?Mark.Flask:id.Contains("Cafe")?Mark.Coffee:
                    id.Contains("Suitports")?Mark.Air:id.Contains("Bromo")?Mark.Cargo:Mark.Habitat;

                person.GetChild(0).gameObject.SetActive(!sleep);
                if(sleep) continue;
                Vector3 next=Route(p,goal);
                Vector3 facing=arrived?Vector3.right*Mathf.Sign(goal.x):next-p;
                if(arrived && id.Contains("Cartes")) facing=new Vector3(-4,0,-.7f)-p;
                if(arrived && (Review || witnessed) && i!=1 && !diverted)
                    facing=(witnessed?bay.reader.localPosition:bay.crew[2-i].localPosition)-p;
                if(inspecting) facing=Here-p;
                else if(i==carrier && arrived) facing=gripTime<Raised?pickupPoint/U-p:DeliveryPoint/U-p;
                else if(i==listener && arrived)facing=clatter-p;
                else if(i==electrician && arrived)facing=Generator-p;
                else if(i==heatResponder && arrived)facing=heatPoint-p;
                else if(i==mechanic && arrived)facing=Roller-p;
                else if(diverted && (arrived || readingSignal))facing=pingPoint-p;
                else if(i==Idris && elapsed-rackAt<9 && arrived)facing=bay.lure.localPosition-p;
                else facing=Attention(i,facing);
                facing.y=0;
                if(facing.sqrMagnitude>.0001f)
                    person.rotation=Quaternion.RotateTowards(person.rotation,Quaternion.LookRotation(facing),step*220);
                person.localPosition=Vector3.MoveTowards(p,next,step*bay.schedule.walkSpeed);
                Activity(i,id,arrived,sport,step,Vector3.Distance(p,person.localPosition));
                if(inspecting || i==carrier) SamplePose(i,step);
                else if(readingSignal)poses[i].Attend(poses[i].Palm,true,step);
                else if(i==listener && arrived)poses[i].Attend(clatter*U,false,step);
                else if(i==electrician && arrived)poses[i].Attend(Generator*U,false,step);
                else if(i==heatResponder && arrived)poses[i].Attend(heatPoint*U,false,step);
                else if(i==mechanic && arrived)poses[i].Attend(Roller*U,false,step);
                else if(diverted && arrived)poses[i].Attend(pingPoint*U,false,step);
                else LookAtWork(i,step);
                if(readingSignal)continue;
                Vector3 eye=person.position+Vector3.up*1.56f*U;
                Vector3 to=position+Normal*.55f-eye;
                if(protection>0 || flying || Fasten || shuttle || carrier>=0 || witnessed || (call>0 && Near(bay.reader,.85f))) continue;
                if(to.magnitude<2.9f*U && Vector3.Dot(to.normalized,(person.forward-Vector3.up*.94f).normalized)>.79f &&
                    LabHabitat.Visible(eye,eye+to) && (observer<0 || i==observerId)) observer=i;
            }
            Conversation(step,waiting);
            return observer;
        }

        float overrideTime, service, liftHeight;
        bool Riding => !flying && Mathf.Abs(Here.x+4.23f)<.59f && Mathf.Abs(Here.z+8.52f)<.435f &&
                       Mathf.Abs(Here.y-liftHeight-.09f)<.025f;
        void Lift(float step)
        {
            overrideTime=Mathf.Max(0,overrideTime-step);
            service=Mathf.Max(0,service-step);
            var tech=bay.crew[2].localPosition;
            float destination=gum==GumState.Wedged?0:gum==GumState.Ascent || service>0?8.41f:Mathf.Clamp(tech.y-.09f,0,8.41f);
            float height=Mathf.MoveTowards(liftHeight,destination,step*1.1f);
            if(height==liftHeight) return;
            if(Riding) position+=Vector3.up*((height-liftHeight)*U);
            liftHeight=height;
            bay.lift.localPosition=new Vector3(-4.23f,height+.045f,-8.52f);
            LabHabitat.Refresh(bay);
        }

        void Activity(int i,string id,bool idle,bool sport,float dt,float distance)
        {
            string action="idle";
            if(!idle)action="walk";
            else if(i==observerId || i==carrier)action="idle";
            else if(sport)action="run";
            else if(i==2 && witnessed) action=gratitude<4?"greet_01":"standing_relax";
            else if(i==0 && witnessed) action=gratitude<4?"fold_arms":gratitude<9?"agree":"standing_relax";
            else if(WatchingTile(i)) action=TileGesture(i);
            else if(id.Contains("Cafe") && Board>=258 && Board<348 || i!=Soo && ExchangeFilter)
                action="standing_relax";
            else if(gestureEnd[i]>elapsed)
                action=gesture[i] switch {
                    Inflection.Warm=>"greet_01",Inflection.Laugh=>"agree",Inflection.Question=>"look_around",
                    Inflection.Tired=>"standing_relax",_=>i==Mara?"fold_arms":"agree"
                };
            else if(Reading(i)) action="idle";
            else if(Review && i!=1) action=i==0?(Day==3?"agree":"fold_arms"):"look_around";
            else if(i==2 && call>0) action="look_around";
            else if(id.Contains("Cartes") || id.Contains("Cafe"))
                action=Mathf.Repeat(elapsed+i*3,16)<4?"agree":i==Mara?"fold_arms":"standing_relax";
            else if(id.Contains("Ronde"))action="look_around";
            else if(i==1 || i==2)action="standing_relax";
            poses[i].Play(action,dt,distance);
        }

        void Signal()
        {
            var light=bay.samples[0].GetComponent<Renderer>().sharedMaterial;
            var dark=bay.reader.GetComponent<Renderer>().sharedMaterial;
            var warning=bay.signal.GetComponent<Renderer>().sharedMaterial;
            bool flash=call<=0 && !witnessed && (pumpOff>elapsed || ping>Time.time && speaker==Pip);
            for(int i=0;i<3;i++)
            {
                bool alarm=flash && (int)(Board*4)%3==i;
                var state=alarm?(pumpOff>elapsed?warning:light):
                    beat>i?light:call>0 && (int)(Time.time*2)%5==i?warning:dark;
                bay.indicators[i].GetComponent<Renderer>().sharedMaterial=state;
                pulseHeads[i].SetColor("_EmissionColor",state==dark?Color.black:
                    state==light?new Color(.16f,1.58f,.76f):new Color(1.9f,.32f,.06f));
            }
            bay.hatch.GetComponent<Renderer>().sharedMaterial=opening>.9f?light:Day==3 || pumpOff>elapsed?warning:bay.dayStrip;
        }

        void Hardware(float dt)
        {
            // A body under the seal or inside the drawer holds the mechanism.
            bool threshold=Mathf.Abs(Here.x-5)<.67f && Mathf.Abs(Here.z-5)<.22f && Here.y<.95f;
            float next=Mathf.MoveTowards(opening,shift==2 && (sealedMask&8)==0 || threshold && opening>.1f?1:0,dt);
            // Hold the full swept volume while the gel crosses the lower
            // face, rounded edge or cabinet wall. The pickup itself can be
            // out of reach when the crew turns away to read a Comp.
            var clearance=bay.drawer.bounds;
            clearance.Expand(new Vector3(.18f,.24f,.18f)*U);
            clearance.Encapsulate(new Vector3(clearance.max.x,0,clearance.max.z));
            bool occupied=tray>.9f && (clearance.Contains(position) || Near(bay.tool,.58f));
            float extension=Mathf.MoveTowards(tray,workout || occupied?1:0,dt);
            if(next==opening && extension==tray) return;
            if(!threshold && Mathf.Abs(Here.z-5)<.17f && Mathf.Abs(Here.x-5)<.69f && Here.y>.04f && Here.y<2.5f)
                position+=Vector3.up*((next-opening)*U*.93f);
            if(Near(bay.tool,.45f) && Here.y>.92f && !flying)
                position+=Vector3.left*((extension-tray)*U*.95f);
            opening=next; tray=extension;
            bay.isolation.transform.localPosition=new Vector3(5,1.2f+StationBay.Gap/2+opening*.93f,5);
            bay.drawer.transform.localPosition=new Vector3(5.22f-tray*.95f,.89f,-4);
            LabHabitat.Refresh(bay);
        }

        void ReturnTo(Vector3 spot,string reason)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if(campaignProbe)Debug.Log($"[Campaign] recovery={reason} from={Here:F3} reserve={Buffer-cold:F2}");
#endif
            ResetLab();
            position=spot;
            surfaceFrame=Quaternion.FromToRotation(Vector3.up,LabHabitat.Normal(spot));
            ResetEye();
            cold=0;
            carrier=-1;
            protection=7;
            Tell(reason);
        }

        void Sweep(float dt)
        {
            for(int i=0;i<2;i++)
            {
                var bot=bay.cleaners[i];
                if(i==0 && PowerDown){chasing[i]=false;continue;}
                Vector3 p=bot.localPosition;
                docked[i]-=dt;
                if(docked[i]>0) { chasing[i]=false; continue; }
                var dirt=CoffeePuddleRegistry.FindNearest(bot.position,U*5);
                if(dirt!=null && (dirt.Position.y>.15f*U ||
                    !LabHabitat.Visible(bot.position+Vector3.up*.24f*U,dirt.Position+Vector3.up*.24f*U))) dirt=null;
                int k=sweep[i];
                // Each pass pushes the north sweep towards the umbilical
                // and the south sweep towards the sample lift.
                float push=witnessed?0:Day-1;
                float z=(i==0?-5:5)+(k<2?4:-4);
                if(i==1 && k<2)z+=.86f*push;
                if(i==0 && k>=2)z+=.27f*push;
                Vector3 end=new Vector3(k==1||k==2?-1.8f:1.8f,0,z);
                if(i==0 && k==2)end.x-=.53f*push;
                Vector3 sensor=bot.position+Vector3.up*.24f*U;
                chasing[i]=dirt==null && protection<=0 && !disguised && Here.y<.34f && Near(bot,(shift==2?2.9f:2.2f)+.26f*push)
                    && LabHabitat.Visible(sensor,position+Vector3.up*.55f);
                if(dirt!=null) end=dirt.Position/U;
                else if(chasing[i]) end=Here;
                end.y=0;
                voices[3+i].pitch=chasing[i]?1.55f:1;
                Vector3 next=Vector3.MoveTowards(p,end,dt*(chasing[i]?.46f+.038f*push:.22f+.066f*push));
                if(!LabHabitat.Visible(sensor,next*U+Vector3.up*.24f*U+(end-p).normalized*7))
                {
                    sweep[i]=(k+1)%4;
                    continue;
                }
                bot.localPosition=next;
                if((end-next).magnitude>.24f) continue;
                if(dirt!=null)
                {
                    if(ReferenceEquals(dirt,spill)) CleanCup(i);
                    dirt.Clean(); docked[i]=12;
                }
                else if(chasing[i])
                {
                    docked[i]=8;
                    ReturnTo(LivingPerch(),"Vacuumed!   /   Back at the last warm perch");
                }
                else { sweep[i]=(k+1)%4; docked[i]=k==(i==0?3:1)?18-6*push:3-push; }
            }
        }
        bool Watch(Keyboard key,float dt)
        {
            if(Expired)
            {
                EndOfShift(key,dt);
                return true;
            }
            bool waiting=FinalWave<=0 && (Headset?xrWait:key.tKey.isPressed) && !Fasten && safe && !flying && carrier<0 && observerId<0;
            float step=dt*(waiting?18:1);
            elapsed=witnessed?Mathf.Min(elapsed+step,DayLength*3-.01f):Mathf.Min(elapsed+step,DayLength*3);
            Sterilize();
            if(Expired){EndOfShift(key,dt);return true;}
            shift=bay.schedule.ShiftAt(Board);
            var preset=bay.schedule.shifts[shift];
            float level=preset.interiorLightLevel;
            PowerTick(step);
            SetLighting(level*(1-.975f*Outage)*(1-.83f*Emergency),step);
            bay.dayStrip.SetColor("_EmissionColor",bay.dayStrip.color*softbox.intensity);
            protection-=dt;
            call=Mathf.Max(0,call-step);
            GumTick(step);
            HeatDuty();
            RecoverProps();
            ListenForImpact();
            int who=CrewStep(step,waiting);
            QuestTick(step,dt);
            SignalLights(waiting);
            Lift(step);
            Hardware(step);
            Signal();
            if(carrier>=0) { TransferSample(dt); return true; }
            InspectSpill(who,dt);
            if(carrier>=0)return true;
            chemistry.maxTrailStep=OnFloor && !disguised ? U*.30f : 0;
            chemistry.transform.position=position+Normal*chemistry.bodyRadius;
            var warmth=BioRefugeField.Sample(position);
            safe=warmth.inside;
            ListenForLife(warmth,dt,waiting);
            cold=StationCampaign.Exposure(cold,dt,safe,shuttle);
            if(safe && !disguised && !Fasten && !flying && !Riding && !LabHabitat.Passing && !Near(bay.tool,1) && !Near(bay.isolation.transform,2)) RememberRefuge(warmth);
            if(cold>=Buffer) ReturnTo(LivingPerch(),"Fading   /   Back to the last living refuge");
            if(!witnessed && !shuttle) Sweep(step);
            if(!disguised && !Fasten && !shuttle) Experiment(key,dt);
            return disguised;
        }

        void FillBladder()
        {
            gas=true;
            bay.gas.gameObject.SetActive(false);
            sounds.Play(sounds.rise,.48f);
            if(Headset)xrRight.Pulse(.26f);
            Tell("Gas bladder   /   Press Space with both anchors drawn to float");
        }

        bool used,jDown,kDown;
        void Experiment(Keyboard key,float dt)
        {
            bool useHeld=Headset?xrUse:key.qKey.isPressed;
            if(signalProbe)useHeld=ProbePress();
            bool low=Headset?xrLower:key.jKey.isPressed;
            bool high=Headset?xrHigher:key.kKey.isPressed;
            bool use=useHeld && !used;
            used=useHeld;
            int tap=low && !jDown?1:high && !kDown?2:0;
            jDown=low;
            kDown=high;
            if(Handling)
            {
                if(use && (Headset?xrFlat:key.leftShiftKey.isPressed))
                    ResetPropGroup(propGroups[props.IndexOf(right.load?right.load:left.load)]);
                return;
            }
            if(use && (ReturnEquipment() || UsePower() || UseThrust(key) || UseGum()))return;
            if(ByChild)PlayWithChild(use,tap);
            else if(use && !flying)Connect();
            Chord(tap);
            if(use && Near(bay.lure,.52f))RackAlert();
            else if(use && !ByChild && !carrying && !shuttle && !Near(bay.coffee,.48f) &&
                !Near(bay.reader,.85f) && !Near(bay.samples[0],.74f) && !Near(bay.samples[1],.74f))
                EchoPip();
            if(use && Riding && StationCampaign.RequestLift(answers,primedClip,Jammed))
            {
                if((answers&2)!=0 && liftHeight>.25f && service>0)
                {
                    service=0;
                    Tell("Service released    /    Stay aboard for the descent");
                }
                else if((answers&2)==0 || liftHeight<.25f && answers!=3)
                {
                    service=32;
                    Tell("Lift to R-12   /   Step off toward the culture");
                }
            }
            if(use && !gas && Near(bay.gas,.48f))FillBladder();
            if(Near(bay.coffee,.48f) && use)
            {
                chemistry.AbsorbCoffee();
                sounds.Play(sounds.swallow,.5f);
                Tell("Coffee   /   Faster for 15 s. Sweepers prefer the trail.");
            }
            var underBelt=bay.belt.InverseTransformPoint(position);
            if(workout && OnFloor && Mathf.Abs(underBelt.x)<.49f && Mathf.Abs(underBelt.z)<.45f)
                position+=Vector3.left*U*dt*.44f;
            if(!clip && tray>.86f && Here.y>.924f && Near(bay.tool,.37f))
            {
                clip=true;
                bay.tool.gameObject.SetActive(false);
                sounds.Play(sounds.grip,.48f);
                Tell("Pulse clip   /   Touch both cultures with Q");
            }
            for(int i=0;i<2;i++)
            {
                var sample=bay.samples[i];
                Breathe(i);
                if(!use || !Near(sample,.74f)) continue;
                if(!clip) { Tell("The sensor tray opens during exercise"); continue; }
                if(i==1 && !StationCampaign.ReadUpper(answers,primedClip))
                {
                    Tell("Scan B and prime the wet clip with a two-arm flight");
                    sounds.Play(sounds.grip,.35f,.65f);
                    continue;
                }
                if(i==0 && Here.y<.35f) { Tell("Climb to the rim to meet B"); continue; }
                // A successful upper scan hails the empty car for a pilot who
                // came up under thrust. The player still has to step aboard.
                if(i==1 && liftHeight<7.9f && !Jammed)service=32;
                replyAt[i]=Time.time;
                answers|=1<<i;
                sounds.Play(sounds.chirp,.4f,i==0?.85f:1.3f);
                Tell(i==0?"B replies once   /   Left":"R-12 replies twice   /   Right, right");
            }
            if(witnessed || !Near(bay.reader,.85f) || answers!=3) { beat=0; return; }
            if(use && call<=0)
            {
                call=110;
                Tell("Soo-jin paged   /   Stay on the red plate");
            }
            if(call<=0 || !Near(bay.crew[2],1.9f) || carrier>=0) return;
            if(tap==0) return;
            if(tap!=(beat==0?1:2))
            {
                beat=0;
                Tell("Try again   /   B then R-12");
                return;
            }
            sounds.Play(sounds.grip,.5f,tap==1?.82f:1.36f);
            pulse=.32f;
            if(++beat<3) return;
            witnessed=true;
            LightSignal();
            Speak(2,2);
        }

        void LightSignal()
        {
            bay.signal.GetComponent<Renderer>().sharedMaterial=bay.samples[0].GetComponent<Renderer>().sharedMaterial;
            if(comparatorSurface)comparatorSurface.SetColor("_EmissionColor",new Color(.14f,.5f,.65f));
        }

        string Goal()
        {
            if((GardenSide || shuttle || Close(SouthPort,1.05f)) && !Expired)return RouteHint();
            if(ByChild)return Invitation();
            if(witnessed && brood)return "STERILIZATION CANCELLED    /    All three families will go home";
            if(witnessed) return "STERILIZATION CANCELLED     /     Soo-jin logged two living cultures";
            if(carrier>=0) return notice;
            if(chasing[0]||chasing[1]) return "SWEEPER    /    Climb or launch";
            if(call>0 && Near(bay.reader,.85f))
                return Near(bay.crew[2],1.9f)?"Answer her    /    J   K   K      "+beat+" of 3":"Waiting for Soo-jin";
            if(Time.time<until) return notice;
            string gumHint=GumHint();
            if(gumHint!=null)return gumHint;
            if(Riding && (answers&2)!=0)
            {
                if(liftHeight>.25f)return service>0?"Q    Release lift early    /    Or wait aboard":"Stay aboard to descend with the crew lift";
                return answers==3?"Step off toward the red plate    /    Call Soo-jin":"Return to Isolation B";
            }
            if(Riding && service>0)return liftHeight>8.3f?"Step off toward R-12":"Stay aboard for R-12";
            if(Riding) return StationCampaign.RequestLift(answers,primedClip,Jammed)?"Q    Service lift to R-12":"Scan B and prime the clip in flight";
            if(Near(bay.coffee,.48f)) return "Q    Absorb coffee";
            if(Near(bay.samples[0],.74f) && Here.y<.35f) return "Climb onto the slide to meet B";
            if(Near(bay.samples[0],.74f)||Near(bay.samples[1],.74f)) return "Q    Read pulse";
            if(!gas && !clip && Near(bay.launch,3)) return "01    Slip under the blue seal for gas   /   Optional";
            if(!clip) return tray>.86f?"02    Sensor tray open   /   Land on the green clip":"02    Idris opens the tray at exercise   /   Hold T in warmth";
            if(answers==3) return "01    Red plate at Halden    /    Q to call Soo-jin";
            return (answers&1)==0?"05    Isolation B   /   Shift under the seal or enter at night":"01    R-12   /   Follow the orange lift to 8.5 m";
        }
    }
}
#endif
