#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using StationInvaders.Chemistry;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        readonly bool[] settled=new bool[3];
        readonly bool[] sleeping=new bool[3];
        readonly float[] gestureEnd=new float[3];
        readonly Inflection[] gesture=new Inflection[3];
        readonly Transform[] mugs=new Transform[3];
        readonly Transform[] cards=new Transform[12];
        readonly Light[] cabinLight=new Light[2];
        readonly AudioSource[] radio=new AudioSource[3];
        readonly AudioSource[] machines=new AudioSource[2];
        readonly Light[] consoles=new Light[3];
        Transform pip, filterCap;
        readonly Transform[] coffeeDrops=new Transform[7];
        Light workLight;
        AudioSource pipVoice, pump;
        float inspectUntil;
        bool Monitoring => listening || transit>0;
        static string NameTag(int i)=>i==Mara?"Mara":i==Idris?"Idris":i==Soo?"Soo-jin":"Pip";
        int speaker=-1, nextCue, watchDay, spoken, deals, spills, cleared, pulses;
        float focusUntil, captionUntil, ping, pumpOff, sweepingUntil;
        string exchange;
        CoffeePuddle spill;
        static readonly Vector3 Table=new Vector3(-4,.755f,-.7f);
        static readonly Vector3 DropPoint=new Vector3(-2.45f,.003f,-1.08f);

        Light TaskLight(Transform parent,Vector3 location,Color color,float range)
        {
            var lamp=new GameObject("Task light").AddComponent<Light>();
            lamp.transform.SetParent(parent,false);
            lamp.transform.localPosition=location;
            lamp.color=color;
            lamp.type=LightType.Point;
            lamp.range=range*U;
            lamp.intensity=0;
            return lamp;
        }

        AudioSource LocalSound(Transform anchor)
        {
            var source=anchor.gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.rolloffMode=AudioRolloffMode.Linear;
            source.minDistance=2*U;
            source.maxDistance=20*U;
            source.dopplerLevel=0;
            source.spatialBlend=.93f;
            return source;
        }

        void CrewLife()
        {
            pip=bay.pip;
            pipVoice=LocalSound(pip);
            pump=LocalSound(bay.hatch);
            pump.clip=bay.voices[9];
            pump.loop=true;
            pump.pitch=.61f;
            pump.volume=0;
            pump.Play();
            workLight=TaskLight(pip,Vector3.down*.19f,new Color(.6f,.92f,1),3.3f);
            var colours=new[]{new Color(1,.84f,.73f),new Color(1,.88f,.72f),new Color(.82f,.94f,1)};
            var paint=new[]{Paint("EB652D"),Paint("F8BC55"),Paint("3DDAC1")};
            var paper=Paint("F7EDD2");
            var metal=Paint("6B8498");
            var rubber=Paint("2B4659");
            filterCap=new GameObject("Bromo bypass cap").transform;
            filterCap.SetParent(bay.transform,false);
            void Collar(float height,float radius,float width,Material finish)
            {
                var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(ring.GetComponent<Collider>());
                ring.transform.SetParent(filterCap,false);
                ring.transform.localPosition=Vector3.up*height;
                ring.transform.localScale=new Vector3(radius,width*.5f,radius);
                ring.GetComponent<Renderer>().sharedMaterial=finish;
            }
            Collar(0,.092f,.16f,metal);
            Collar(-.07f,.117f,.026f,rubber);
            Collar(.045f,.12f,.036f,rubber);
            Collar(.07f,.117f,.016f,paper);
            filterCap.gameObject.SetActive(false);
            var coffee=Paint("643A29");
            for(int i=0;i<coffeeDrops.Length;i++)
            {
                var drop=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(drop.GetComponent<Collider>());
                drop.GetComponent<Renderer>().sharedMaterial=coffee;
                coffeeDrops[i]=drop.transform;
                coffeeDrops[i].SetParent(bay.transform,false);
                coffeeDrops[i].localScale=new Vector3(.025f,.066f,.025f);
                drop.SetActive(false);
            }
            for(int i=0;i<3;i++)
            {
                // Contact microphone on the air return, blended with the local voices.
                radio[i]=bay.crew[i].gameObject.AddComponent<AudioSource>();
                radio[i].playOnAwake=false;
                radio[i].spatialBlend=.24f;
                radio[i].dopplerLevel=0;
                radio[i].maxDistance=28*U;
                radio[i].rolloffMode=AudioRolloffMode.Linear;
                radio[i].volume=0;
                voices[i].dopplerLevel=0;
                var anchor=bay.crew[i];
                consoles[i]=TaskLight(anchor,new Vector3(0,1.29f,.37f),colours[i],1.25f);
                mugs[i]=Instantiate(bay.mimic,bay.transform);
                mugs[i].name="Crew cup "+i;
                mugs[i].GetComponent<Renderer>().sharedMaterial=paint[i];
                mugs[i].localScale=Vector3.one;
            }
            for(int i=0;i<2;i++)
            {
                cabinLight[i]=TaskLight(bay.transform,new Vector3(-4.36f,1.68f,i==0?-5.4f:-3.2f),colours[i*2],1.25f);
                machines[i]=LocalSound(bay.samples[i]);
            }
            for(int k=0;k<cards.Length;k++)
            {
                var tile=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(tile.GetComponent<Collider>());
                tile.name="Magnetic tile "+k;
                tile.GetComponent<Renderer>().sharedMaterial=paint[k%3];
                cards[k]=tile.transform;
                cards[k].SetParent(bay.transform,false);
                cards[k].localScale=new Vector3(.114f,.007f,.077f);
                for(int j=0;j<=k%3;j++)
                {
                    var mark=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(mark.GetComponent<Collider>());
                    mark.transform.SetParent(cards[k],false);
                    mark.transform.localPosition=new Vector3(-.23f+.22f*j,.53f,0);
                    mark.transform.localScale=new Vector3(.11f,.17f,.55f);
                    mark.GetComponent<Renderer>().sharedMaterial=paper;
                }
                tile.SetActive(false);
            }
        }

        void Say(int i,AudioClip clip,float gain,float pitch)
        {
            voices[i].pitch=radio[i].pitch=pitch;
            voices[i].PlayOneShot(clip,gain);
            radio[i].PlayOneShot(clip,gain);
        }

        void Speak(int i,int line)
        {
            Say(i,bay.voices[i+line*3],.65f,1);
            speaker=i;
            focusUntil=elapsed+3;
        }

        void Caption(int i,string words,float duration) // Canon: zero human dialogue captions
        {
            if(i!=Pip)return; bool close=Near(pip,7.5f);
            if((!Monitoring && !close) || carrier>=0)return;
            exchange=NameTag(i)+"    "+words;
            captionUntil=Time.time+duration;
        }

        void Perform(Cue cue,bool accelerated)
        {
            int i=cue.who;
            if(witnessed || call>0 || i==carrier || i!=Pip && sleeping[i])return;
            if(i==Idris && overrideTime>0 && shift==1)return;
            string words=Day==1?cue.one:Day==2?cue.two:cue.three;
            if(string.IsNullOrEmpty(words))return;
            bool here=i==Pip || settled[i];
            switch(cue.job)
            {
                case Business.Inspect:
                    inspectUntil=elapsed+6;
                    break;
                case Business.Pump:
                    pumpOff=cue.at<90?elapsed+31:0;
                    break;
                case Business.Tap:
                case Business.Echo:
                    int index=cue.at>=150 && cue.at<185 || cue.at==412 || cue.at==645 ?1:0;
                    replyAt[index]=Time.time;
                    pulses++;
                    if(!accelerated)machines[index].PlayOneShot(bay.moments[11],.45f);
                    if(cue.at==603)replyAt[1]=Time.time-.04f;
                    break;
                case Business.Spill:
                    if(here && NearTable(Mara)) SpilledCoffee(accelerated);
                    else return;
                    break;
                case Business.Deal:
                    if(!here || !NearTable(Idris))return;
                    deals++;
                    break;
                case Business.Flip:
                    if(!NearTable(i) || deals==0)return;
                    break;
            }
            if(accelerated)return;
            if(cue.at==193 && (answers&1)!=0)words="The sensor's already logged a reply from B.";
            if(cue.at==278 && clip)words="Did anyone put the pulse clip back?";
            if(cue.at==431 && answers==3)words="Both traces! All we need now is the red plate.";
            if(cue.at==316 && !spill)return;
            if(cue.at==614 && answers==3)words="It's logged both. Someone should call Soo-jin.";
            ping=Time.time+1.3f;
            speaker=i;
            focusUntil=elapsed+4.3f;
            if(i==Pip)
            {
                if(cue.job==Business.Bell || cue.job==Business.Inspect)
                {
                    orbAt=elapsed;
                    for(int j=0;j<3;j++)
                        if(CanReceive(j) && NearOrb(j) && !CheckingComp(j))NotifySuit(j,true);
                }
                pipVoice.PlayOneShot(bay.moments[cue.job==Business.Bell?7:6+(cue.at+Day)%4],.18f);
            }
            else
            {
                var sound=cue.tone switch {
                    Inflection.Question=>bay.voices[3+i],
                    Inflection.Warm=>bay.voices[6+i],
                    Inflection.Laugh=>bay.moments[i],
                    Inflection.Tired=>bay.moments[3+i],
                    _=>bay.voices[i]
                };
                gesture[i]=cue.tone;
                gestureEnd[i]=elapsed+Mathf.Clamp(sound.length+.74f,2,4);
                Say(i,sound,.76f,.93f+.035f*((cue.at+Day*2)%5));
                spoken++;
            }
            Caption(i,words,Mathf.Clamp(1.45f+words.Length*.054f,2.6f,4.5f));
        }

        bool NearTable(int i)=>Vector3.Distance(bay.crew[i].localPosition,Table)<2.1f;
        void SpilledCoffee(bool accelerated)
        {
            if(CoffeePuddleRegistry.Count>=chemistry.maxPuddles)return;
            spills++;
            var drop=new GameObject("Spilt coffee");
            drop.transform.position=DropPoint*U;
            var disc=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(drop.transform,false);
            disc.GetComponent<Renderer>().sharedMaterial=chemistry.puddleMaterial;
            spill=drop.AddComponent<CoffeePuddle>();
            spill.Init(Vector3.up,.18f*U,85,null,disc.transform);
            if(!accelerated)voices[Mara].PlayOneShot(bay.moments[10],.72f);
        }
        void CleanCup(int bot)
        {
            cleared++;
            sweepingUntil=elapsed+8;
            if(Time.time>=captionUntil && listening)
                Caption(Pip,"[~]",2.7f);
            voices[3+bot].PlayOneShot(bay.moments[7],.12f);
        }

        void Conversation(float step,bool fast)
        {
            if(watchDay!=Day)
            {
                watchDay=Day;nextCue=deals=0;
            }
            if(fast)captionUntil=0;
            while(nextCue<Routine.Length && Board>=Routine[nextCue].at)
                Perform(Routine[nextCue++],fast);
            for(int i=0;i<3;i++)
                radio[i].volume=Mathf.MoveTowards(radio[i].volume,Monitoring && !fast?
                    .64f*Mathf.InverseLerp(2,8,Vector3.Distance(position,bay.crew[i].position)/U):0,Time.deltaTime*3);
            pump.volume=Mathf.MoveTowards(pump.volume,pumpOff>elapsed?0:.19f,step*.34f);
            FollowPip(step);
            RememberPulse(fast);
            SocialProps(step);
        }
        void FollowPip(float step)
        {
            TeachFlight(out var lessonTarget);
            if(transit>0)return;
            Vector3 at=pip.localPosition;
            Vector3 target;
            bool contact=elapsed<focusUntil && speaker>=0 && speaker<Pip && !sleeping[speaker];
            int host=shift==2 || Board>=274 && Board<302?Idris:contact?speaker:Board<45?Soo:Board<120?Mara:Board<240?Idris:Board<350?Mara:Soo;
            if(sleeping[host])host=Idris;
            var person=bay.crew[host].localPosition;
            if(PipAlarm)
            {
                // Dip twice, then lean towards the clear spine. Remain a
                // signalling machine, never a moving source of biomass.
                var aisle=GardenSide?Berth:new Vector3(0,0,Here.z);
                var inward=Vector3.ProjectOnPlane(aisle-Here,Y).normalized;
                if(inward.sqrMagnitude<.01f)inward=Z;
                float wave=reducedMotion?0:Mathf.Sin(elapsed*4.5f);
                target=Here+inward*(.75f+.17f*wave)+Y*(.59f+.13f*wave);
                target.y=Mathf.Clamp(target.y,.43f,GardenSide?17:11.42f);
            }
            else if(teaching)target=lessonTarget;
            else if(requested) target=Dock;
            else if(Board<18 && Day==1) target=new Vector3(.43f,.6f,-9.64f);
            else if(sweepingUntil>elapsed || spill)target=DropPoint+new Vector3(1,1.05f,0);
            else if(Board>=361 && Board<469) target=Table+new Vector3(.12f,.74f,-.92f);
            else if(Board>=269 && Board<302)target=person+new Vector3(.22f,1.35f,-.92f);
            else if(Board>=52 && Board<105)target=new Vector3(-3.08f,1.52f,7.89f);
            else if(Board>=516 && Board<562)target=person+new Vector3(.08f,1.39f,-.81f);
            else if(Board>=592 && Board<612)target=new Vector3(5,1.51f,6.9f);
            else if((Board>=221 && Board<233 || Board>=635 && Board<656) && listening)
                target=new Vector3(.34f,10.3f,-2.15f);
            else target=person+new Vector3(person.x>0?-.88f:.88f,1.74f,.44f);

            // Clear the intermediate deck before crossing between heights, and use
            // the open B doorway when the isolation chamber is on night service.
            Vector3 goal=target;
            if(at.y<3.2f && at.z>5.05f && at.x>3 && target.z<5)
                goal=new Vector3(5,1.55f,4.69f);
            else if(target.z>5.1f && target.x>3 && at.z<4.9f)
                goal=new Vector3(5,1.55f,4.92f);
            if(Mathf.Abs(at.y-target.y)>1.5f && (at.y>3 || target.y>3))
            {
                Vector3 shaft=new Vector3(0,at.y,-2.71f);
                goal=Vector3.Distance(at,shaft)>.1f?shaft:new Vector3(0,target.y,-2.71f);
            }
            if(at.y<3 && goal.y<3 && at.x<2.98f && goal.x<2.98f && Mathf.Abs(goal.z-at.z)>3.5f && Mathf.Abs(at.x)>.71f)
                goal=new Vector3(.5f,1.98f,at.z);
            if((PipAlarm || teaching) && (at.z-12)*(target.z-12)<0)
            {
                // Cross through the open pressure neck, even when called
                // from a high perch on the opposite side of the habitat.
                goal=new Vector3(0,1.55f,12+Mathf.Sign(at.z-12)*.76f);
                if(Mathf.Abs(at.x)<1.45f && at.y<2.75f && Mathf.Abs(at.z-12)<1.1f)
                    goal.z=12+Mathf.Sign(target.z-12)*.76f;
            }
            if(!requested)goal.y+=.057f*Mathf.Sin(elapsed*2.34f);
            var next=Vector3.MoveTowards(at,goal,step*(requested || PipAlarm?3.9f:2.17f));
            pip.localPosition=next;
            Vector3 look=(PipAlarm || teaching?Here:requested?pickup:listening && target.y>10?Here:person+Vector3.up*1.3f)-next;
            if(look.sqrMagnitude>.0001f)
                pip.rotation=Quaternion.RotateTowards(pip.rotation,Quaternion.LookRotation(-look)*Quaternion.Euler(0,0,PipAlarm && !reducedMotion?23*Mathf.Sin(elapsed*4.5f):teaching?lessonRoll:0),step*145);
            float flash=Mathf.Clamp01((ping-Time.time)*2);
            if(PipAlarm)
            {
                workLight.color=new Color(1,.32f,.053f);
                workLight.intensity=U*U*(reducedMotion?.53f:.46f+.29f*Mathf.Cos(elapsed*4.5f));
                return;
            }
            workLight.color=spill?new Color(1,.52f,.2f):new Color(.82f,.94f,1);
            bool dim=Board>=539 && Board<553 && Day!=3;
            workLight.intensity=dim?0:(.23f+(shift==2?.62f:0)+(elapsed<inspectUntil?.68f:0)+flash*.82f)*U*U;
        }

        bool ExchangeFilter => Day==1 && Board>=61 && Board<88 && settled[Mara] && settled[Idris] &&
            carrier<0 && Vector3.Distance(bay.crew[Mara].localPosition,bay.crew[Idris].localPosition)<1.5f;
        void WorkHands(int i)
        {
            if(!settled[i] || sleeping[i] || carrier==i)return;
            Transform actor=bay.crew[i];
            float time=Board;
            Vector3 FromChest(float x,float y,float z) => actor.TransformPoint(new Vector3(x,y,z));
            float Hold(float start,float end,float fade) => Ease(start,start+fade,time)*(1-Ease(end-fade,end,time));
            if(i!=Soo && ExchangeFilter)
            {
                var middle=(bay.crew[Mara].position+bay.crew[Idris].position)*.5f+Vector3.up*(1.24f*U);
                Vector3 handoff=middle-actor.forward*(.07f*U);
                Vector3 own=FromChest(-.14f,1.2f,.25f);
                poses[i].Reach(Vector3.Lerp(own,handoff,Hold(71,75,1.6f)),i==Idris?Hold(65,76,1.5f):Hold(70,84,1.4f));
            }
            else if(i==Soo && actor.localPosition.y>8)
            {
                float tap=Hold(161.8f,165.6f,1.35f);
                var pad=FromChest(-.08f,1.04f,.36f+tap*.055f);
                poses[i].Reach(pad,tap);
            }
            else if(i==Idris && NearTable(i) && time>365 && time<379)
            {
                float flick=Mathf.Sin((time-369)*Mathf.PI*2/.49f);
                poses[i].Reach(FromChest(-.14f,1.18f,.31f+.05f*flick),Hold(367,376,1.2f));
            }
            else if(i!=Idris && NearTable(i) && time>=258 && time<348)
            {
                float sip=i==Mara?Hold(288,293,1.74f):Hold(278,283,1.7f)+Hold(300,305,1.6f);
                Vector3 pos=Vector3.Lerp(FromChest(-.18f,1.18f,.3f),FromChest(-.06f,1.452f,.11f),sip);
                poses[i].Reach(pos,Hold(258,348,1.1f));
            }
        }

        void SocialProps(float dt)
        {
            float time=Board;
            bool passing=ExchangeFilter && time>=65.7f && time<83;
            filterCap.gameObject.SetActive(passing);
            if(passing)
            {
                Vector3 Grip(int i) => poses[i].Palm+bay.crew[i].forward*(.078f*U);
                filterCap.position=Vector3.Lerp(Grip(Idris),Grip(Mara),Ease(72.65f,73.35f,time));
                filterCap.localRotation=Quaternion.Euler(0,0,-28+Ease(71,76,time)*47);
            }
            for(int i=0;i<3;i++)
            {
                var actor=bay.crew[i];
                bool cup=time>=258 && time<348 && NearTable(i) && i!=carrier && i!=Idris && !sleeping[i];
                mugs[i].gameObject.SetActive(cup);
                if(cup)
                {
                    var pos=poses[i].Palm+actor.forward*(.076f*U);
                    float tipping=i==Mara?Ease(307.9f,309,time)*(1-Ease(309,310.8f,time)):0;
                    mugs[i].position=pos+Vector3.up*.014f*U;
                    mugs[i].rotation=actor.rotation*Quaternion.Euler(81*tipping,0,0);
                }
                float monitor=settled[i] && !sleeping[i] && shift!=1?.21f:0;
                if(gestureEnd[i]>elapsed)monitor+=.24f;
                consoles[i].intensity=monitor*U*U;
                if(i!=Idris)
                {
                    var l=cabinLight[i/2];
                    l.intensity=Mathf.MoveTowards(l.intensity,sleeping[i]?.048f*U*U:.45f*U*U,dt*.27f*U*U);
                }
            }
            for(int k=0;k<coffeeDrops.Length;k++)
            {
                float fall=(time-308.5f-k*.041f)/.5f;
                bool visible=fall>=0 && fall<1 && mugs[Mara].gameObject.activeSelf;
                coffeeDrops[k].gameObject.SetActive(visible);
                if(!visible)continue;
                Vector3 p=mugs[Mara].localPosition+Vector3.up*.06f;
                Vector3 hit=DropPoint+new Vector3(.08f*Mathf.Cos(k*3),0,.06f*Mathf.Sin(k*5));
                var point=Vector3.Lerp(p,hit,fall);
                point.y=Mathf.Lerp(p.y,0,fall*fall);
                coffeeDrops[k].localPosition=point;
            }
            for(int k=0;k<cards.Length;k++)
            {
                if(k==0 && souvenir.Kept)continue;
                int player=k%3;
                var card=cards[k];
                float draw=369+k*.49f;
                bool show=deals>0 && time>=draw && time<466+k*.32f;
                card.gameObject.SetActive(show);
                if(!show)continue;
                float deal=Ease(draw,draw+.46f,time);
                float turn=player==Soo?396:player==Idris?404:431;
                if(k>=3)turn=451+(k-3)*1.32f;
                float play=Ease(turn,turn+.77f,time);
                float pack=Ease(465+k*.32f,466+k*.32f,time);
                Vector3 hand=Table+new Vector3(-.157f-.132f*(k/3),.004f,(player-1)*.24f);
                Vector3 face=Table+new Vector3(-.405f+.056f*(k%2),.012f+k*.009f,(player-1)*.065f);
                Vector3 dealt=Vector3.Lerp(poses[Idris].Palm/U,hand,deal);
                var p=Vector3.Lerp(dealt,face,play);
                p.y+=Mathf.Sin(play*Mathf.PI)*.21f+Mathf.Sin(deal*Mathf.PI)*.075f;
                card.localPosition=Vector3.Lerp(p,Table+new Vector3(-.5f,.034f,.21f),pack);
                card.localRotation=Quaternion.Euler(0,player*14-9+play*(k*9-20),180*(1-play));
            }
        }

        bool Reading(int i)
        {
            if(WatchingTile(i))return false;
            if(!settled[i] || sleeping[i] || i==carrier || gestureEnd[i]>elapsed || witnessed || call>0 && i==Soo)return false;
            if(shift==1 || i!=Soo && ExchangeFilter || i==Soo && Board>=160 && Board<172 || (Board>539 && Board<553 && Day!=3))return false;
            return Mathf.Repeat(Board+7*i,24)<10;
        }
        Vector3 Attention(int i,Vector3 forward)
        {
            var person=bay.crew[i];
            if(!settled[i] || sleeping[i] || carrier==i)return forward;
            if(i==Soo && (call>0 || witnessed))return bay.reader.position-person.position;
            if(i==Idris && workout)return forward;
            if(shift==1 && NearTable(i))
            {
                if(Board>=306 && Board<311 || spill || sweepingUntil>elapsed)return DropPoint*U-person.position;
                if(Board>350 && elapsed>=focusUntil)return Table*U-person.position;
            }
            if(elapsed<focusUntil && speaker>=0 && speaker!=i)
            {
                Transform other=speaker==Pip?pip:bay.crew[speaker];
                if(Vector3.Distance(other.position,person.position)<3.8f*U)return other.position-person.position;
            }
            if(Board>60 && Board<100 && i!=Soo)return bay.crew[1-i].position-person.position;
            if(Board>191 && Board<214 && i!=Soo && Day!=3)return bay.crew[1-i].position-person.position;
            if(i==Soo && person.localPosition.y>8)return bay.samples[1].position-person.position;
            if(i==Mara && Mathf.Abs(person.localPosition.z)>9)return Vector3.forward*Mathf.Sign(person.localPosition.z);
            return forward;
        }
        void LookAtWork(int i,float dt)
        {
            Transform person=bay.crew[i];
            Vector3 head=person.position+Vector3.up*(1.5f*U);
            Vector3 sight=head+person.forward*U;
            if(settled[i])
            {
                if(i==Soo && (witnessed || call>0))sight=bay.reader.position;
                else if(i==Soo && person.localPosition.y>8)sight=bay.samples[1].position;
                else if((Board>=306 && Board<311 || spill || sweepingUntil>elapsed) && NearTable(i))sight=DropPoint*U;
                else if(Board>350 && shift==1 && NearTable(i) && elapsed>=focusUntil)sight=Table*U;
                else if(elapsed<focusUntil && speaker>=0 && speaker!=i)
                {
                    var t=speaker==Pip?pip:bay.crew[speaker];
                    if(Vector3.Distance(person.position,t.position)<4.5f*U)
                        sight=t.position+Vector3.up*(speaker==Pip?0:1.5f*U);
                }
                else if(shift==2 && i==Idris)sight=pip.position;
                else sight+=person.right*(U*.3f*Mathf.Sin(elapsed*.83f+i*2));
            }
            if(WatchingTile(i))
            {
                PointOutTile(i,dt);
                return;
            }
            poses[i].Attend(sight,Reading(i),dt);
            WorkHands(i);
        }
    }
}
#endif
