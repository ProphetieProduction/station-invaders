#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using StationInvaders.BioRefuge;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Preview only. Cross each deadline through the live accelerated rest
        // input, then read the alternating disk slots with no cached checkpoint.
        void VerifyDaySaves()
        {
            if(!survivalProbe)return;
            var firstBed=new Vector3(5.85f,0,3.08f)*U;
            bool Matches(int mask)
            {
                if(sealedMask!=mask)return false;
                foreach(var c in cells)
                    if(c.solid.enabled!=((mask&(1<<c.pass))!=0))return false;
                foreach(var (life,pass) in beds)
                    if(life.RefugeActive!=((mask&(1<<pass))==0))return false;
                return true;
            }
            bool Reload(int sequence,float time)
            {
                checkpoint=null;
                FindCheckpoint();
                if(checkpoint==null || checkpoint.sequence!=sequence)return false;
                elapsed=0;
                ApplySectors();
                BeginCampaign(true);
                return Mathf.Abs(elapsed-time)<.005f && !Expired;
            }

            try
            {
                campaign=true;
                witnessed=false;
                xrFlat=xrUse=xrJump=false;
                SetGum(GumState.Discarded);
                FindCheckpoint();
                for(int i=0;i<4;i++)
                {
                    int before=(1<<i)-1,after=(1<<(i+1))-1;
                    int day=i<2?2:3;
                    float boundary=DayLength*(1+i*.5f);
                    elapsed=boundary-.25f;
                    ApplySectors();
                    ReturnTo(bay.launch.position,"");
                    habitatRest=i==0?firstBed:bay.launch.position;
                    SaveCampaign(true);
                    int initial=checkpoint?.sequence??0;
                    CheckSurvival(initial>0 && Matches(before) &&
                        (i!=0 || Vector3.Distance(checkpoint.refuge,firstBed)<.01f),
                        $"open before sector {i+1}");
                    safe=BioRefugeField.IsInsideRefuge(position);
                    xrWait=true;
                    Watch(null,.05f);
                    xrWait=false;
                    float crossed=elapsed;
                    // The cached return site can predate the sector closure.
                    if(i==0)habitatRest=firstBed;
                    SaveCampaign();
                    int saved=checkpoint?.sequence??0;
                    CheckSurvival(crossed>boundary && saved>initial && Day==day &&
                        Matches(after),$"accelerated rest sector {i+1}");
                    bool ok=Reload(saved,crossed);
                    CheckSurvival(ok && Day==day && Matches(after) &&
                        shift==bay.schedule.ShiftAt(Board) && Vector3.Distance(position,OpenRefuge(position))<.01f,
                        $"reload day {day} sector {i+1}");
                    if(!ok)return;
                    if(i==0)
                    {
                        // Also exercise a pre-closure v1 save that still points
                        // to a now sealed planter. Do not alter its disk image.
                        CheckSurvival(Vector3.Distance(checkpoint.refuge,firstBed)>U*.1f,"save safe fallback");
                        checkpoint.refuge=firstBed;
                        checkpoint.objects[4].bodies[0].position=firstBed+Y*(.012f*U);
                        BeginCampaign(true);
                        CheckSurvival(Vector3.Distance(position,firstBed)>U*.1f &&
                            Vector3.Distance(habitatRest,position)<.01f &&
                            Vector3.Distance(wrench.position,propHomes[4].bodies[0].position)<.01f,
                            "legacy refuge and trapped gear fallback");
                    }
                }

                float last=3*DayLength-.25f;
                elapsed=last;
                SaveCampaign(true);
                int generation=checkpoint?.sequence??0;
                elapsed=3*DayLength;
                SaveCampaign(true);
                CheckSurvival(Expired && generation>0 && Reload(generation,last) &&
                    Day==3 && Matches(15),"expiry preserves last playable sector");
            }
            finally
            {
                xrWait=false;
                campaign=false;
            }
        }
    }
}
#endif
