#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using static UnityEngine.Mathf;

namespace StationInvaders.Lab
{
    // The visitor offers a bow and waits for a reply. A full flatten and
    // release is distinct from stepping off a ledge or briefly tapping grip.
    internal struct CuttingVisit
    {
        public float near,hide,hop,age;
        public bool played;
        float onset,still;
        bool tucked,ready;

        public bool Tick(bool welcome,float flat,float dt)
        {
            onset=welcome?onset+dt:0;
            near=MoveTowards(near,onset>.68f?1:0,dt*(welcome?.61f:1.16f));
            hop=Max(0,hop-dt);
            if(near<.96f || !welcome)
            {
                still=age=hop=0;
                tucked=ready=false;
                hide=MoveTowards(hide,0,dt*3);
                return false;
            }
            age+=dt;
            if(flat<.18f)ready=true;
            still=ready && flat>.65f?still+dt:0;
            if(still>.24f)tucked=true;
            if(tucked && flat<.25f && hide>.6f)
            {
                played=true;
                ready=tucked=false;
                hop=.84f;
                return true;
            }
            if(flat<.25f)tucked=false;
            float bow=Repeat(age,4.3f);
            bool ask=!played && bow>.37f && bow<1.03f;
            hide=MoveTowards(hide,tucked?1:ask?.66f:0,dt*3.6f);
            return false;
        }
    }

    public partial class GlueLab
    {
        CuttingVisit visit;
        Vector3 guestPerch, guestLaunch, guestHeading;
        float guestNear=>visit.near;
        float guestHide=>visit.hide;
        bool guestPlayed=>visit.played;

        // Leave room for gestures. Let the player call up the compass or
        // follow a robot warning at any time. Keep the landing in sight.
        bool WatchingNoor=>!arriving && !Expired && !shuttle && GardenSide && !xrHelp && !xrBook &&
            !left.held && !right.held && !flying && !listening && !Fasten && safe && !hunting &&
            !xrGuiding && Time.unscaledTime>=xrGuideUntil && charge<=0 && !XRSinging &&
            (peek>.05f || Time.time>=diaryUntil && (!showWords || Time.time>=captionUntil) &&
                (offer>.05f || warmDrop>.9f && walkingShelter && OnFloor &&
                    (gardener.position-position).sqrMagnitude<9*U*U));

        void EndVisit()
        {
            visit=default;
            guestPerch=default;
        }

        void VisitFromCutting(bool sheltered,float rise,float dt)
        {
            // The face on the rim and the visitor are the same mesh. The
            // perch is on the deck between us, independent of head direction.
            Vector3 rim=leafGuest.position/U;
            bool open=sheltered && peek>.94f && OnFloor && !shuttle && !left.held && !right.held;
            if(guestNear==0 && open)
            {
                // Commit to the direction of the person as we leave the rim.
                // Her hand can turn away during the descent. Both the target
                // and the start of the arc must stay independent of that turn.
                var along=Vector3.ProjectOnPlane(gardener.position/U-Here,Y);
                if(along.sqrMagnitude<.55f*.55f)open=false;
                else
                {
                    guestLaunch=rim;
                    guestHeading=along.normalized;
                    guestPerch=Here+guestHeading*.54f;
                }
            }
            // The player can still cover half a metre while watching the
            // flight. Track those final steps until the visitor touches down.
            if(guestNear>0 && guestNear<.94f && open)
                guestPerch=Vector3.MoveTowards(guestPerch,Here+guestHeading*.54f,1.2f*dt);
            if(guestNear>0 && (Here-guestPerch).sqrMagnitude>1.22f*1.22f)open=false;
            float last=guestNear;
            bool reply=visit.Tick(open,shape.flatten01,dt);
            if(last<=0 && guestNear>0)sounds.Play(sounds.rise,.13f,1.32f);
            if(reply)
            {
                if((awards&(1<<14))==0)Award(14);
                else sounds.Play(bay.moments[11],.29f,1.23f);
                if(Headset){xrLeft.Pulse(.12f);xrRight.Pulse(.12f);}
            }
            float glide=Ease(0,1,guestNear);
            float bounce=4*glide*(1-glide);
            float u=visit.hop/.84f, hop=4*u*(1-u);
            float breath=Sin(Time.time*4);
            float squash=Ease(0,1,guestHide);
            float height=1-.69f*squash+.09f*hop+.025f*breath;
            var size=new Vector3(1.13f-.13f*rise+.36f*squash,(.61f+.39f*rise)*height,1+.28f*squash);
            leafGuest.localScale=size*rise;
            var seat=guestPerch+Y*(.045f*height+.003f+.127f*hop);
            if(!open && guestNear>0)
                guestLaunch=Vector3.Lerp(guestLaunch,rim,1-Exp(-dt*8));
            var start=guestNear>0?guestLaunch:rim;
            var spot=Vector3.Lerp(start,seat,glide);
            var across=Vector3.Cross(Y,guestHeading);
            spot+=bounce*(Y*.075f+across*.13f);
            var away=spot-(Here+Y*.054f);
            if(away.sqrMagnitude>.00001f)
            {
                var gaze=Quaternion.LookRotation(away);
                var flat=Vector3.ProjectOnPlane(away,Y);
                if(flat.sqrMagnitude>.00001f)
                    gaze=Quaternion.Slerp(gaze,Quaternion.LookRotation(flat),glide);
                leafGuest.rotation=gaze*Quaternion.Euler(0,0,Sin(Time.time*2.7f)*(8+8*hop-5*squash));
            }
            leafGuest.position=spot*U;
        }
    }
}
#endif
