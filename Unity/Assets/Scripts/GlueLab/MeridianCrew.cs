#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using StationInvaders.BioRefuge;
using static UnityEngine.Mathf;
namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        Transform gardener, casework, dew, leafGuest;
        BioRefugeSource noorShelter;
        DeckCrew gardenerPose;
        AudioSource gardenerVoice;
        float dwell,nearNoor,inspectLeaf;
        float offer, warmDrop, sharedWalk, peek;
        Vector3 lastGuest, beckoningHand;
        int stop;
        bool bedtime,waitingToSpeak;
        readonly Vector3[] stations={
            new(-3,0,18.45f),new(-5.21f,0,21.32f),new(-4.57f,0,23.54f),new(-1.13f,0,23.54f),
            new(4.18f,0,23.54f),new(4.18f,0,27.25f),new(1.04f,0,28.79f),new(0,0,31.48f),
            new(-.74f,0,29.78f),new(-.74f,0,18.81f)
        };
        void GardenCrew()
        {
            gardener=MeridianKit.Child(kit.root,"Noor");
            gardener.localPosition=new Vector3(-2.63f,0,17.91f);
            var chest=MeridianKit.Child(gardener,"Body warmth");
            chest.localPosition=Y;
            noorShelter=chest.gameObject.AddComponent<BioRefugeSource>();
            noorShelter.Configure(BioRefugeKind.Human);
            gardenerPose=new DeckCrew(bay,2,surface,gardener);
            gardenerVoice=LocalSound(gardener);
            gardenerVoice.maxDistance=10*U;
            casework=MeridianKit.Child(kit.root,"Cutting");
            kit["gold"].Tube(Vector3.zero,Y*.14f,.06f,.074f);
            kit["porcelain"].Tube(Y*.112f,Y*.126f,.074f,.075f,16,false);
            kit["gold"].Arc(Y*.14f,X*.074f,Z*.074f,.006f,0,360,24,6);
            Fit("Fern_Cluster",Y*.13f,.204f,27,casework);
            kit.Bake("Graft",casework);
            var bead=new MeridianMesh();
            bead.Orb(Vector3.zero,new Vector3(.014f,.024f,.014f),10,6);
            dew=kit.Mount(casework,"mint",bead);
            dew.gameObject.SetActive(false);

            leafGuest=YoungGel(casework,"Between the leaves",Vector3.zero,.027f);
            leafGuest.gameObject.SetActive(false);
        }
        void BotanyShift(float step,float dt)
        {
            Vector3 p=gardener.localPosition;
            var goal=stations[stop];
            if(shift!=2 || witnessed)bedtime=false;
            if(bedtime)goal=new Vector3(-.74f,0,10.26f);
            bool present=Vector3.Distance(p,goal)<.018f;
            bool night=present && bedtime;
            gardener.gameObject.SetActive(!night);
            casework.gameObject.SetActive(!night);
            if(night)
            {
                sharedWalk=offer=warmDrop=peek=0;
                EndVisit();
                lastGuest=Here;
                return;
            }
            if(present && dwell>0)DepartureSignal(GardenReceiver,dwell,2.4f);
            if(elapsed-coilAt<3 && !bedtime)
            {
                var toward=Vector3.ProjectOnPlane(Coil-p,Y);
                if(toward.sqrMagnitude>.001f)
                    gardener.rotation=Quaternion.RotateTowards(gardener.rotation,Quaternion.LookRotation(toward),step*177);
                gardenerPose.Play("idle",step,0);
                gardenerPose.Attend(Coil*U,CheckingComp(GardenReceiver),step);
                CarryCutting(false,Vector3.zero,dt);
                return;
            }
            bool check=dwell>2.4f && dwell<8.8f;
            if(present)
            {
                if(dwell<=0 || waitingToSpeak && !heardAtIntake)
                {
                    if(dwell<=0)dwell=stop%3==0?15:10;
                    // Let the animal finish. The greeting moves, her rounds do not.
                    waitingToSpeak=stop==0 && heardAtIntake;
                    if(!waitingToSpeak && Close(p,7.7f) && !shuttle && !witnessed && step<.17f)
                    {
                        gardenerVoice.pitch=1.08f;
                        gardenerVoice.PlayOneShot(bay.voices[2+3*(stop%3)],.63f);
                    }
                }
                dwell-=step;
                if(dwell<=0)
                {
                    waitingToSpeak=false;
                    stop=(stop+1)%stations.Length;
                    if(stop==0)bedtime=shift==2 && !witnessed;
                }
            }
            Vector3 target=present?stop switch {
                0=>Coil,1=>Brine,2=>new Vector3(-3.6f,0,25.45f),4=>Thermal,5=>Aster,6=>new Vector3(1.75f,0,29.7f),
                7=>Lock,_=>p-X
            }:goal;
            Vector3 facing=Vector3.ProjectOnPlane(target-p,Y);
            // The gaze leads the shoulders, then follows the return to the coil.
            // Only use the quiet part of the first stop, before her own work.
            float cue=ReunionTime;
            float glance=present && stop==0 && !check && dwell>8.8f && !haveBrine
                ?Ease(.96f,1.54f,cue)-Ease(3.48f,4.22f,cue):0;
            var soundPoint=Vector3.Lerp(seed.localPosition,Coil+Y*.1f,Ease(2.2f,3.45f,cue));
            if(glance>0)
                facing=Vector3.Slerp(facing,Vector3.ProjectOnPlane(soundPoint-p,Y),glance*.62f);
            // Offer a side-on silhouette before turning away. The eyes lead the
            // pivot and the arm follows only once the next stop is in front.
            bool nearby=GardenSide && !arriving && !shuttle && !bedtime && step<=dt*1.1f &&
                Abs(Here.y-p.y)<1.8f && noorShelter.SignedDistance(position)<.65f*U &&
                LabHabitat.Visible(noorShelter.Center,position+Normal*(.037f*U));
            bool invite=nearby && present && !check && dwell>0 && dwell<=2.4f &&
                !(shift==2 && stop==stations.Length-1 && !witnessed);
            var leg=(stations[(stop+1)%stations.Length]-p).normalized;
            var visitor=Vector3.ProjectOnPlane(Here-p,Y);
            if(invite)facing=dwell>1.22f && visitor.sqrMagnitude>.01f?visitor.normalized+leg*.31f:leg;
            if(facing.sqrMagnitude>.001f)
                gardener.rotation=Quaternion.RotateTowards(gardener.rotation,Quaternion.LookRotation(facing),step*177);
            var q=Vector3.MoveTowards(p,goal,step*.93f);
            gardener.localPosition=q;
            gardenerPose.Play(present?(check?"idle":"standing_relax"):"walk",step,(q-p).magnitude);
            bool tending=stop==1 || stop==5 || stop==6 || stop==7;
            var tendingPoint=(target+Y*(stop==5?1.15f:.92f))*U;
            var look=Vector3.Lerp(tendingPoint,soundPoint*U,glance);
            if(invite)look=dwell>1.43f?position:(p+leg*2+Y*.34f)*U;
            gardenerPose.Attend(look,check && present && !tending,step);
            inspectLeaf=MoveTowards(inspectLeaf,check && tending && present?1:0,step*1.63f);
            gardenerPose.Reach(tendingPoint,inspectLeaf*.88f);
            // Keep the last aim relative to the shoulder as the walk takes over.
            // The stop index has already advanced during these few frames.
            offer=MoveTowards(offer,invite?1:0,step*3.2f);
            if(invite)
            {
                float point=Ease(.42f,.92f,Vector3.Dot(leg,gardener.forward))*Ease(1.15f,1.84f,2.4f-dwell);
                float curl=Sin(PI*Clamp01((2.4f-dwell-.21f)/.93f));
                var beckon=new Vector3(-.51f+.073f*curl,1.18f+.15f*curl,.18f+.06f*curl);
                var ahead=Y*1.14f+gardener.InverseTransformDirection(leg)*.52f-X*.13f;
                beckoningHand=Vector3.Lerp(beckon,ahead,point);
            }
            if(offer>0)gardenerPose.Reach(gardener.TransformPoint(beckoningHand),offer);
            if(present && check && !tending && Close(p,3.14f))ReadField(7);
            CarryCutting(nearby,q-p,dt);
            if(Close(p,2.92f))nearNoor+=dt;
            if(nearNoor>=22)Award(11);
        }

        void CarryCutting(bool nearby,Vector3 travel,float dt)
        {
            // Support the side with a bent elbow. Keep the contact under the lip
            // even when the cutting tilts or the free hand is using the slate.
            var hold=new Vector3(.30f+.044f*offer,1.14f-.061f*offer,.235f+.048f*offer);
            // Clear her hip as the young one comes up over the near rim.
            hold+=X*(peek*.085f);
            gardenerPose.SupportPot(gardener.TransformPoint(hold));
            var grip=gardenerPose.PotContact;
            var toward=Vector3.ProjectOnPlane(position-grip,Y).normalized;
            var tilt=Quaternion.FromToRotation(Y,Y+toward*(.2f*offer));
            var angle=tilt*Quaternion.Euler(3*Sin(elapsed*2),0,5*Sin(elapsed*1.4f));
            var side=Vector3.ProjectOnPlane(gardener.right,angle*Y).normalized;
            casework.SetPositionAndRotation(grip-(side*.076f+angle*Y*.096f)*U,angle);
            bool sheltered=nearby && noorShelter.Contains(position);
            var moved=Here-lastGuest;
            lastGuest=Here;
            if(!nearby || !brood || hatch<7)sharedWalk=0;
            else if(sheltered && !flying && moved.sqrMagnitude<.04f)
                sharedWalk+=Clamp(Vector3.Dot(moved,travel.normalized),0,travel.magnitude);
            warmDrop=MoveTowards(warmDrop,sheltered?1:0,dt*3);
            peek=MoveTowards(peek,sheltered && sharedWalk>=.14f?1:0,dt*1.38f);
            dew.gameObject.SetActive(nearby && (warmDrop>0 || offer>0));
            leafGuest.gameObject.SetActive(nearby && peek>0);
            if(!nearby){EndVisit();return;}
            var rim=Vector3.ProjectOnPlane(casework.InverseTransformDirection(toward),Y).normalized;
            dew.localPosition=rim*.074f+Y*(.091f+.049f*warmDrop);
            dew.localScale=Vector3.one*(.46f*offer+.83f*warmDrop);
            if(peek<=0){EndVisit();return;}

            float rise=Ease(0,1,peek);
            leafGuest.localPosition=rim*(.026f+.034f*rise)+Y*(.099f+.089f*rise+.003f*Sin(Time.time*4));
            VisitFromCutting(sheltered,rise,dt);
        }
    }
}
#endif
