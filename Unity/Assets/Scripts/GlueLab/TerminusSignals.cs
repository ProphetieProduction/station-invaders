#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // The station grants notifications only. No personal memories or
        // commands to a crew member are available to the orb or the gel.
        [System.Serializable]
        sealed class SignalPolicy
        {
            public string crewComp,pip;
            public bool hasBioBubble;
            public float echoRange,glowRange,listenSeconds,investigateSeconds,rechargeSeconds,rackSeconds;
        }
        const string CompanionId="CP-01", GuardianId="CP-04";
        const int GardenReceiver=3;
        SignalPolicy policy;
        sealed class Receiver
        {
            public Transform lamp, footprint;
            public AudioSource chime;
            public float at=-100, nextTell;
            public bool echo;
            public int notes;
        }
        readonly Receiver[] receivers=new Receiver[4];
        Transform orbWave,rackWave;
        Material pingInk,stationInk;
        bool orbUsable;
        float nextOrbCheck;
        int responder=-1;
        float investigateUntil,echoReady,rackAt=-100,orbAt=-100,coilAt=-100;
        Vector3 pingPoint;

        // Retain the physical signal geometry during station detail culling.
        // Shared lens finishes draw after focus, with the original depth test.
        internal bool IsSignal(Transform t)
        {
            if(lesson && t==lesson.transform)return true;
            if(t==pipSignal || t==iceRing || t==finalFront || t==retryMark)return true;
            if(t==faultSymbol || t==railFault || t==chargeDial || t==discharge)return true;
            if(t==soundWave || t==plume || t==ventDial)return true;
            foreach(var beacon in thermalIndicators)if(t==beacon)return true;
            if(t==orbWave || t==rackWave)return true;
            foreach(var r in receivers)
                if(r!=null && (t==r.lamp || t==r.footprint))return true;
            return false;
        }

        void FitReceivers()
        {
            policy=JsonUtility.FromJson<SignalPolicy>(Resources.Load<TextAsset>("StationSignals").text);
            if(policy.crewComp!=CompanionId || policy.pip!=GuardianId || policy.hasBioBubble ||
                policy.glowRange<=policy.echoRange ||
                pip.GetComponentInChildren<StationInvaders.BioRefuge.BioRefugeSource>(true))
                throw new System.InvalidOperationException("Unexpected station Comp profile");
            pingInk=kit.Own(new Material(kit.Mat("ice")){renderQueue=2910});
            stationInk=kit.Own(new Material(kit.Mat("sun")){renderQueue=2910});
            for(int i=0;i<receivers.Length;i++)
            {
                var actor=i==GardenReceiver?gardener:bay.crew[i];
                var bone=(i==GardenReceiver?gardenerPose:poses[i]).CompMount;
                var lens=kit.Beacon(bone,policy.crewComp,true);
                lens.localPosition=DeckCrew.ReceiverCentre+Z*.014f;
                var wave=kit.Beacon(actor,"Suit return",false);
                wave.localPosition=Y*.016f;
                lens.GetComponent<Renderer>().sharedMaterial=stationInk;
                wave.GetComponent<Renderer>().sharedMaterial=stationInk;
                receivers[i]=new Receiver { lamp=lens,footprint=wave,chime=LocalSound(lens) };
                receivers[i].chime.maxDistance=9*U;
            }
            // Flank the optical housing with interrupted arcs. The old
            // horizontal ring crossed the lens edge-on at creature height.
            var fins=new MeridianMesh();
            for(int j=0;j<2;j++)
            {
                float a=180*j;
                fins.Arc(Vector3.zero,X,Y,.014f,a-37,a+22,28,8);
                fins.Arc(Vector3.zero,X,Y,.012f,a+29,a+39,6,8);
            }
            orbWave=kit.Mount(pip,policy.pip,fins,pingInk);
            orbWave.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            rackWave=kit.Beacon(bay.transform,"Rack return",false);
            rackWave.localPosition=bay.lure.localPosition+Y*.023f;
            rackWave.GetComponent<Renderer>().sharedMaterial=stationInk;
            BuildLessons();
            SignalLights(true);
            signalProbe=PreviewFlag("stationCompProbe");
            Debug.Log($"[Comp] receivers={receivers.Length} {policy.crewComp} orb={policy.pip} bio={policy.hasBioBubble}");
        }

        void NotifySuit(int i,bool echo)
        {
            var r=receivers[i];
            r.at=elapsed;
            r.notes=0;
            r.echo=echo;
            var ink=echo?pingInk:stationInk;
            r.lamp.GetComponent<Renderer>().sharedMaterial=ink;
            r.footprint.GetComponent<Renderer>().sharedMaterial=ink;
        }

        // Two spaced pulses from Pip, three quick ones from station equipment.
        // Mirror the chest signal low on the deck so it reads from six cm.
        void SignalLights(bool fast)
        {
            for(int i=0;i<receivers.Length;i++)
            {
                var r=receivers[i];
                float age=elapsed-r.at;
                float interval=r.echo?.58f:.32f;
                int beat=(int)(age/interval);
                bool lit=beat<(r.echo?2:3) && (i==GardenReceiver?!bedtime:!sleeping[i]);
                if(r.lamp.gameObject.activeSelf!=lit)
                {
                    r.footprint.gameObject.SetActive(lit);
                    r.lamp.gameObject.SetActive(lit);
                }
                if(!lit)continue;
                float phase=age/interval-beat;
                r.lamp.localScale=Vector3.one*(1.45f-.9f*phase);
                // Keep the ring thick enough to read edge-on, clear of the floor.
                float radius=.24f+.34f*phase;
                r.footprint.localScale=new Vector3(radius,.38f,radius);
                if(beat>=r.notes)
                {
                    r.notes=beat+1;
                    if(fast)continue;
                    r.chime.pitch=r.echo?1.32f-.32f*beat:.76f+.13f*beat;
                    r.chime.PlayOneShot(sounds.grip,.26f);
                }
            }
            float orbAge=elapsed-orbAt, rackAge=elapsed-rackAt;
            bool local=orbAge<1.16f || elapsed>=echoReady && Near(pip,policy.glowRange);
            if(orbWave.gameObject.activeSelf!=local)orbWave.gameObject.SetActive(local);
            if(local)
            {
                // A narrow halo leads the gel toward Pip. A wider breathing ring
                // signals that someone can respond. Only the live ping beats twice.
                if(elapsed>=nextOrbCheck)
                {
                    nextOrbCheck=elapsed+.15f;
                    orbUsable=!carrying && !shuttle && carrier<0 && !disguised && EchoListener()>=0;
                }
                float radius=orbAge<1.16f?.28f+.26f*Mathf.Repeat(orbAge/.58f,1):
                    orbUsable?.34f+.04f*Mathf.Sin(elapsed*3):.22f;
                orbWave.localScale=Vector3.one*(.119f+.29f*radius);
                Vector3 toward=view.transform.position-orbWave.position;
                if(toward.sqrMagnitude>.00001f)
                    orbWave.rotation=Quaternion.LookRotation(toward,view.transform.up);
            }
            bool ready=rackAge<.96f || overrideTime<=0;
            if(rackWave.gameObject.activeSelf!=ready)rackWave.gameObject.SetActive(ready);
            if(ready)rackWave.localScale=Vector3.one*(rackAge<.96f?.19f+.35f*Mathf.Repeat(rackAge/.32f,1):
                .16f+.02f*Mathf.Sin(elapsed*4));
        }

        void DepartureSignal(int i,float remaining,float lead)
        {
            var r=receivers[i];
            if(remaining<=0 || remaining>lead || elapsed<r.nextTell || elapsed-r.at<2)return;
            r.nextTell=elapsed+remaining+.2f;
            NotifySuit(i,false);
        }

        bool CanReceive(int i) => !witnessed && !sleeping[i] && i!=carrier && i!=observerId &&
            !(i==Soo && (call>0 || Review)) && !(i==Idris && overrideTime>0) &&
            !(i!=Soo && ExchangeFilter) && bay.crew[i].localPosition.y<.32f;

        // The listener investigates the location of the sound. Pip may move
        // on and the gel can slip away. Never track the player through a wall.
        bool NearOrb(int i)=>Vector3.Distance(bay.crew[i].position,pip.position)<4*U;
        int EchoListener()
        {
            if(elapsed<echoReady || GardenSide || !OnFloor || Riding || Fasten ||
                !Near(pip,policy.echoRange) || pip.localPosition.y>3 ||
                !LabHabitat.Visible(position+Normal*(.05f*U),pip.position))return -1;
            float best=10;
            int listener=-1;
            for(int i=0;i<3;i++)
            {
                if(i==electrician || i==this.listener || i==mechanic || i==heatResponder || !CanReceive(i))continue;
                float distance=Vector3.Distance(bay.crew[i].position,pip.position)/U;
                if(distance>=best)continue;
                listener=i;
                best=distance;
            }
            return listener;
        }

        void EchoPip()
        {
            // Resolve again on Use even if the cached halo is still wide.
            int listener=EchoListener();
            if(listener<0)return;
            responder=listener;
            pingPoint=pip.localPosition;
            orbAt=elapsed;
            investigateUntil=elapsed+policy.investigateSeconds;
            echoReady=elapsed+policy.rechargeSeconds;
            pipVoice.PlayOneShot(bay.moments[6],.28f);
            NotifySuit(listener,true);
        }

        void RackAlert()
        {
            if(flying || electrician==Idris || listener==Idris || mechanic==Idris || heatResponder==Idris || overrideTime>0 || !CanReceive(Idris))return;
            if(responder==Idris)responder=-1;
            rackAt=elapsed;
            overrideTime=policy.rackSeconds;
            NotifySuit(Idris,false);
        }

        bool Investigating(int i,string duty)
        {
            if(i!=responder)return false;
            if(elapsed<investigateUntil && CanReceive(i) && !duty.Contains("Couchette"))return true;
            responder=-1;
            return false;
        }

        bool CheckingComp(int i) => elapsed-receivers[i].at<policy.listenSeconds;
    }
}
#endif
