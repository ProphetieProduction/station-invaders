#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        bool haveBrine,haveAster,opened,brood,updraft,shuttle;
        Quaternion departureView;
        float openingIris,charge,boost,flightTime;
        Vector3 origin;
        bool north;
        int echoStep,picked,awards,logs;
        float lastNote,diaryUntil,phrase;
        int echoTone=-1;
        string reward;
        bool GardenSide=>Here.z>12;
        static readonly string[] Medals={
            "Wet circuit","Ride the plume","A duet for three","Return the young",
            "One small step","The tomato route","Field naturalist","The long way home",
            "Three days early","The witness","Lucky cap","A small constellation","Firefly’s eye","She changed the ending",
            "Peekaboo"
        };
        const string BadgeKey="StationInvaders.Terminus.1.badges";
        static readonly Vector3[] SeedCases={new(-11.48f,0,29.91f),new(10.93f,4.2f,32.35f),new(-5.55f,0,46)};
        float Buffer=>StationCampaign.Buffer(picked,brood);
        int BitCount(int bits)
        {
            int n=0;
            while(bits>0){n+=bits&1;bits>>=1;}
            return n;
        }
        void Award(int i)
        {
            int bit=1<<i;
            if((awards&bit)!=0)return;
            awards|=bit;
            if(!gumProbe && !Application.isBatchMode){PlayerPrefs.SetInt(BadgeKey,awards);PlayerPrefs.Save();}
            reward=Medals[i];diaryUntil=Time.time+(Headset && i==3?8:4);
            sounds.Play(bay.moments[11],.4f,1.23f);
        }
        bool Close(Vector3 v,float r=1.12f)=>Vector3.Distance(Here,v)<r;
        Vector3 Waypoint=>!haveBrine?(charge<=0?Coil:Brine):!haveAster?(Here.y>3.1f?Aster:Thermal):
            !opened?Lock:!brood?Nursery:ReturnPort;
        string DistanceTo(Vector3 target)
        {
            var offset=target-Here;
            Vector3 local=Quaternion.Inverse(surfaceFrame)*offset;
            string arrow=local.z<-Abs(local.x)?"Behind":Abs(local.x)>Abs(local.z)?local.x>0?"Right":"Left":"Ahead";
            return arrow+"   "+offset.magnitude.ToString("0.0")+" m";
        }
        string RouteHint()
        {
            if(shuttle)return north?"Garden line    /    Meridian":"Lab line    /    Halden";
            if(GardenSide && Close(scarab.localPosition,3.45f) && stun<=0 && !hunting && !flying && Here.y<.36f && shape.flatten01<.6f)return haveBrine && cooldown<=0?"Sweeper    /    Q   Discharge Brine":"Sweeper   /    Hold Shift to slip past";
            if(AtFinder)return "Hold O    /    Track Firefly over Venus";
            if(hunting)return "SWEEPER    /    Flatten with Shift or jump away";
            if(Time.time<until)return notice;
            if(!haveBrine && charge<=0 && Close(Berth,1.52f) && elapsed<16)
                return "Life shelters you. Stay near plants or Noor.     /     Both anchors   Pull and release      M   Map      B   Look back";
            if(Close(ReturnPort,1.32f) || Close(Berth,1.1f) && brood || Close(SouthPort,1.05f))
                return "Q    Board the pollen line";
            if(Close(Coil) && !haveBrine)return "Q    Charge your salt film    /    Reach Brine before it dries";
            if(Close(Brine) && !haveBrine)return charge>0?"Q    Bridge the wet contacts":"The terminals need a conductor. Find the blue coil.";
            if(Close(Aster,1.45f) && !haveAster)return "Q    Let Aster breathe";
            if(Close(Thermal,1.38f))return gas?"Hold Space    /    Ride to Aster. Steer left or right to explore.":"Q    Fill the bladder from the plume";
            if(Close(Lock,1.38f) && !opened)return haveAster && haveBrine?
                "Answer the lights    /    J  low     K  high      "+echoStep+" of 3":"The seal needs two living voices";
            if(Close(Nursery,1.29f))return !opened?"Sing at the seal with Brine and Aster":brood?"The nursery is safe    /    Return to the lab":"Q    Give the colony your membrane";
            if(!GardenSide)return "";
            string aim=!haveBrine?(charge>0?"Brine    /    "+CeilToInt(charge)+" s":"Salt coil    /    Blue"):
                !haveAster?(Here.y>3.1f?"Aster    /    Violet":"Thermal plume    /    Violet"):
                !opened?"Two voices    /    Vault seal":!brood?"The nursery":"Pollen line to Halden";
            return aim+"      "+DistanceTo(Waypoint);
        }

        static readonly Vector3 SouthPort=new Vector3(0,0,9.42f);
        float stun;
        bool hunting;
        float cooldown;
        Transform[] relays=new Transform[3];

        void Connect()
        {
            if(Close(Coil) && !haveBrine)
            {
                if(charge<=0 && !bedtime && Close(gardener.localPosition,6))
                {
                    coilAt=elapsed;
                    NotifySuit(GardenReceiver,false);
                }
                charge=26;
                sounds.Play(coilSound,.49f);
                Tell("Brine film charged    /    26 s to find the blue vessel",3);
                return;
            }
            if(Close(Brine) && !haveBrine)
            {
                if(charge<=0){Tell("No current. Try the salt coil.",2.2f);return;}
                haveBrine=true;charge=0;
                Tell("Brine joined you    /    Q shorts a nearby sweeper");
                Award(0);ReadField(0);sounds.Play(arc,.49f);
                return;
            }
            if(!gas && OnGround() && Close(Thermal,1.38f))
            {
                FillBladder();
                return;
            }
            if(Close(Aster,1.45f) && !haveAster)
            {
                haveAster=true;
                Tell("Aster joined you");
                Award(1);ReadField(1);return;
            }
            if(Close(Nursery,1.29f) && opened && !brood)
            {
                brood=true;Award(3);ReadField(2);
                Tell("The seed vault is alive. Take its pulse to the red plate.",Headset?10.5f:6);
                sounds.Play(bay.moments[11],.65f);
                return;
            }
            if((Close(ReturnPort,1.32f) && opened || Close(Berth) && brood || Close(SouthPort,1.05f)) && OnFloor)
            {
                origin=Here;
                north=Close(SouthPort,1.05f);
                shuttle=flying=true;flightTime=0;
                velocity=Vector3.zero;left.held=right.held=false;
                departureView=surfaceFrame;
                sounds.Play(sounds.rise,.42f);
                Tell("Pollen express   /   Latch engaged",2);
                return;
            }
            if(haveBrine && GardenSide && Vector3.Distance(Here,scarab.localPosition)<3.55f && cooldown<=0)
            {
                stun=9;cooldown=22;hunting=false;
                sounds.Play(arc,.4f);Tell("Charge spent   /   Sweeper resting for 9 s",2.7f);
                return;
            }
            if(Close(Lock,1.38f) && !opened)
            {
                echoStep=0;phrase=0;
                Tell("Brine sings once. Aster sings twice.",3);
            }
        }

        void Chord(int tap)
        {
            if(!Close(Lock,1.38f) || !haveBrine || !haveAster || opened)return;
            if(Time.time-lastNote>3.7f)echoStep=0;
            if(tap<=0)return;
            lastNote=Time.time;
            sounds.Play(bay.moments[11],.5f,tap==1?.79f:1.31f);
            pulse=.28f;
            if(tap!=(echoStep==0?1:2))
            {
                echoStep=0;
                Tell("Hear the pair again    /    low, high, high",2);
                return;
            }
            if(++echoStep<3)return;
            opened=true;Award(2);ReadField(3);
            Tell("The three of you open the vault",3.5f);
        }
        bool BoardSkiff(float dt)
        {
            if(!shuttle)return false;
            flightTime+=dt;
            // A courier runs from the vault to the wet sensor cabinet. It bends after
            // the isolation wall, under the crosswalk. Empty return from the lab lock.
            Vector3 dest=north?Berth:new Vector3(4.095f,0,-3.98f);
            float t=flightTime/(north?4.56f:24.85f);
            float w=Ease(0,1,t);
            Vector3 p=Vector3.Lerp(origin,dest,w);
            p.x=Lerp(origin.x,0,Ease(0,.14f,w))+dest.x*Ease(5,.3f,p.z);
            p.y=(north?.57f:1.24f)*Sin(w*PI);
            var forward=Quaternion.Euler(0,north?0:180*(1-Ease(.78f,1,t)),0);
            surfaceFrame=Quaternion.Slerp(departureView,forward,Ease(0,1.89f,flightTime));
            var delta=p*U-position;
            position=p*U;
            eyePosition+=delta;
            skiff.localPosition=p-Y*.021f;
            skiff.gameObject.SetActive(true);
            if(t>=1)
            {
                position=rest=dest*U;shuttle=flying=false;stickTime=.2f;
                skiff.gameObject.SetActive(false);
                Tell(north?"Meridian    /    Biological garden":"Halden    /    R-12 Lab",4);
            }
            return true;
        }

        void JumpGarden(ref Vector3 speed)
        {
            if(!GardenSide)return;
            boost=0;updraft=false;
            if(gas && Close(Thermal,1.38f) && spaceHeld && OnGround())
            {
                updraft=true;
                speed=new Vector3(0,1.86f,.15f)*U;
                sounds.Play(sounds.rise,.69f);
                Tell("On the plume    /    Hold Space to coast, release to descend",3.2f);
            }
        }
        bool OnGround()=>Here.y<.12f && Normal.y>.91f;
        void FloatGarden(float dt)
        {
            // Habitat coordinates form a local tangent to the rotating rim.
            // 80 m radius. Rim acceleration agrees with the lab's 19 internal units/s².
            const float omega=.08897565f;
            float gravity=omega*omega*Max(0,80-Here.y);
            var v=velocity/U;
            float lift=0;
            boost+=dt;
            if(updraft && !spaceHeld) updraft=false;
            if(updraft)
            {
                lift=gravity+Clamp((4.62f-Here.y)*4-v.y*3,-2,2);
                if(Here.y>=4.12f)
                {
                    v.z=MoveTowards(v.z,Clamp((Aster.z-Here.z)*1.65f,0,1.66f),dt*3.5f);
                    if(Here.z>29.75f && v.z<.88f){updraft=false;lift=0;v.z=.28f;}
                }
            }
            if(drifting && !updraft) gravity*=.38f;
            v+=new Vector3(2*omega*v.y,lift-gravity-2*omega*v.x,0)*dt;
            var key=Keyboard.current;
            var steer=surfaceFrame*(Headset?xrMove:new Vector3(key.dKey.ReadValue()-key.aKey.ReadValue(),0,key.wKey.ReadValue()-key.sKey.ReadValue()));
            var control=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(steer,Y),1);
            if(updraft || boost<6 && drifting)
            {
                if(updraft)
                {
                    v.x=MoveTowards(v.x,Clamp((Thermal.x-Here.x)*1.89f,-.9f,.9f)+control.x,dt*2.4f);
                    if(Here.y<4.12f)v.z=MoveTowards(v.z,.15f+.12f*control.z,dt*1.7f);
                }
                else v+=control*dt*.54f;
            }
            if(drifting)v.y=Max(-.49f,v.y);
            velocity=v*U;
        }

        int patrol;
        static readonly Vector3[] RouteNodes={new(-7.4f,0,18.3f),new(-7.4f,0,26.7f),new(3.6f,0,26.7f),new(3.6f,0,18.3f)};
        AudioClip arc,coilSound;
        AudioSource brush;
        void PrepQuest()
        {
            awards=PlayerPrefs.GetInt(BadgeKey,0);
            arc=Resources.Load<AudioClip>("Meridian/Arc");
            coilSound=Resources.Load<AudioClip>("Meridian/Charge");
            // The GLB importer normalizes all floor pivots. Put the Guardian
            // back on its optical centre and retain the sweepers' patrol scale.
            Fit("Pip_Guardian",new Vector3(0,-.15833f,.00934f),parent:bay.pip);
            foreach(var bot in bay.cleaners)
            {
                var chassis=Fit("CleanerBot",Vector3.zero,parent:bot);
                chassis.localScale=Vector3.one*(.45f/chassis.GetComponent<MeshFilter>().sharedMesh.bounds.size.y);
            }
            scarab=Instantiate(bay.cleaners[0],kit.root);
            scarab.name="Salt recovery drone";
            scarab.localPosition=RouteNodes[3];
            foreach(var box in scarab.GetComponentsInChildren<BoxCollider>())box.enabled=false;
            brush=LocalSound(scarab);
            brush.clip=bay.voices[9];
            brush.loop=true;brush.volume=.19f;brush.maxDistance=7*U;brush.Play();
            skiff=MeridianKit.Child(kit.root,"Pollination sled");
            kit["copper"].Tube(-Y*.09f,Vector3.zero,.18f,.23f,22);
            kit["mint"].Arc(-Y*.021f,X*.23f,Z*.23f,.011f);
            kit.Bake("Sled",skiff);
            skiff.gameObject.SetActive(false);
            Medallion(SouthPort,"mint",.85f);
            kit.Bake("Pollen landing");
            Warm(SouthPort,1.11f);
            for(int i=0;i<3;i++)
            {
                var node=MeridianKit.Child(kit.root,"Witness");
                relays[i]=node;
                node.localPosition=Lock+Y*.52f+X*(i-1)*.26f;
                kit[i==0?"ice":"violet"].Orb(Vector3.zero,.07f*Vector3.one);
                kit.Bake("Echo",node);
                var p=SeedCases[i];
                grain[i]=MeridianKit.Child(kit.root,"Svalbard");
                grain[i].localPosition=p+Y*.24f;
                kit["gold"].Arc(Vector3.zero,X*.184f,Y*.184f,.016f);
                kit["sun"].Orb(Vector3.zero,new Vector3(.057f,.124f,.057f));
                kit.Bake("Seed",grain[i]);
                Warm(p,1.18f);
            }
            for(int i=0;i<11;i++)
            {
                var p=MeridianKit.Child(kit.root,"Gas pocket");
                winds[i]=p;
                kit["violet"].Arc(Vector3.zero,X*.56f,Z*.56f,.011f,i*31,i*31+114,28);
                kit.Bake("Thermal",p);
            }
            RestoreRecords();
        }
        readonly Transform[] winds=new Transform[11];
        void Patrol(float dt,float step)
        {
            stun=Max(0,stun-dt);cooldown=Max(0,cooldown-dt);
            Vector3 p=scarab.localPosition;
            float pressure=witnessed?0:Day-1;
            bool chase=!flying && Here.y<.36f && shape.flatten01<.6f && protection<=0 &&
                !disguised && Here.z>15.4f && Here.z<29.48f && Abs(Here.x)<8.14f && !witnessed &&
                Close(p,(shift==2?3.2f:2.32f)+.23f*pressure) && LabHabitat.Visible((p+Y*.28f)*U,position+Y*(U*.14f));
            hunting=stun<=0 && chase;
            brush.pitch=stun>0?.26f:hunting?1.65f:.83f;
            if(stun>0)return;
            var destination=hunting?Here:RouteNodes[patrol];
            destination.y=0;
            if(hunting && (destination-p).magnitude<.29f)
            {
                ReturnTo(LivingPerch(),"Rinsed!   /   Shift to hide or Q to discharge");
                stun=6;charge=0;
                return;
            }
            if(!hunting && (destination-p).magnitude<.05f)patrol=(patrol+1)%RouteNodes.Length;
            var next=Vector3.MoveTowards(p,destination,(hunting?.44f+.035f*pressure:.217f+.043f*pressure)*step);
            if(LabHabitat.Visible((p+Y*.15f)*U,(next+Y*.15f+(destination-p).normalized*.28f)*U))scarab.localPosition=next;
            else {if(!hunting)patrol=(patrol+1)%RouteNodes.Length;}
        }
        void SetIris(float amount)
        {
            openingIris=amount;
            gate.localPosition=new Vector3(0,2.1f+Ease(0,1,openingIris)*4.23f,34);
            LabHabitat.Refresh(bay);
        }
        void QuestTick(float step,float dt)
        {
            HearReunion(dt);
            charge=Max(0,charge-step);
            float amount=MoveTowards(openingIris,opened?1:0,step*.38f);
            if(amount!=openingIris)SetIris(amount);
            // Let the player hear an unprompted demonstration, then leave space for a reply.
            bool demonstrate=!opened && haveBrine && haveAster && Close(Lock,2.5f) && echoStep==0 && Time.time-lastNote>1;
            phrase=demonstrate?Repeat(phrase+dt,5.64f):0;
            int cue=!demonstrate || phrase<.25f?-1:phrase<.93f?0:phrase<1.61f?1:phrase<2.29f?2:-1;
            if(cue>=0 && cue!=echoTone)sounds.Play(bay.moments[11],.32f,cue==0?.79f:1.31f);
            echoTone=cue;
            for(int i=0;i<3;i++)
            {
                bool lit=i==0?haveBrine:haveAster;
                relays[i].gameObject.SetActive(lit && !opened);
                float a=(demonstrate?phrase-.25f:Repeat(elapsed,5))-i*.68f;
                relays[i].localScale=Vector3.one*(echoStep>i?1.46f:1+1.06f*Exp(-14*a*a));
                if((picked&(1<<i))!=0)continue;
                grain[i].localRotation=Quaternion.Euler(0,elapsed*62,0);
                if(!Close(SeedCases[i],.79f))continue;
                grain[i].gameObject.SetActive(false);picked|=1<<i;
                ReadField(4+i);
                sounds.Play(sounds.grip,.65f);
                Tell("Heirloom seed    /    "+BitCount(picked)+" of 3    /    Tab   Journal");
                if(picked==7){Award(5);Tell("A living tomato sprout    /    Six more seconds between refuges",5);}
            }
            for(int i=0;i<winds.Length;i++)
            {
                float a=Repeat(i*.39f+elapsed*.91f,4.29f);
                winds[i].localPosition=Thermal+Y*a;
                winds[i].localRotation=Quaternion.Euler(0,elapsed*31+i*17,0);
                winds[i].localScale=Vector3.one*(1.7f-.16f*a);
            }
            if(!updraft && flying && Here.y>3.5f && Here.z>28 && Close(Aster,1.35f))Award(4);
            Patrol(dt,step);
            BotanyShift(step,dt);
            if(witnessed)
            {
                Award(9);
                if(brood)Award(7);
                if(Day==1)Award(8);
            }
            if(listening && Board>=596 && Board<607)ReadField(8);
            if(listening && Board>65 && Board<83)ReadField(9);
            if(listening && Board>=398 && Board<445)ReadField(10);
            if(listening && Board>377 && Board<389)Award(10);
        }
    }
}
#endif
