#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using StationInvaders.Chemistry;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // The service loop interrupts the magnetic rail of the south sweeper.
        Vector3 Generator=>BenchPoint(-.54f,0,-.32f);
        Vector3 Coupler(int link)=>BenchPoint(-.54f,.014f,.067f*link-.09f);
        Vector3 Shunt=>BenchPoint(.36f,.011f,.535f);
        bool powerProbe,wired,bridged;
        bool ClosedLoop=>wired && bridged;
        const float TripSeconds=17;
        float tripUntil,arcAt=-100,insulatedUntil;
        int electrician=-1;
        bool PowerDown=>elapsed<tripUntil;
        float Outage=>PowerDown?Ease(0,1.65f,TripSeconds-(tripUntil-elapsed))*Ease(0,3,tripUntil-elapsed):0;
        bool AtGenerator=>!flying && !disguised && carrier<0 && Close(Generator,.126f);

        void UnseatContact(int group)
        {
            if(group==2 && wired)wired=false;
            else if(group==4 && bridged)bridged=false;
            else return;
            foreach(var b in assemblies[group])
            {
                b.constraints=RigidbodyConstraints.None;
                b.WakeUp();
            }
        }

        void SeatContact(Rigidbody part,bool restoring=false)
        {
            int group=propGroups[props.IndexOf(part)];
            if(group!=2 && group!=4)return;
            var parts=assemblies[group];
            foreach(var b in parts)if(b==left.load || b==right.load)return;
            // Polarised magnetic cradle. Guide one ferrule into its socket and
            // draw the other along the groove only if still within cable reach.
            float gap=restoring?.006f:.083f;
            if(group==2)
            {
                float a=Vector3.Distance(parts[0].position/U,Coupler(0));
                float b=Vector3.Distance(parts[7].position/U,Coupler(7));
                if(Mathf.Min(a,b)>gap || Mathf.Max(a,b)>(restoring?gap:.29f))return;
                wired=true;
            }
            else
            {
                if(Vector3.Distance(part.position/U,Shunt)>gap)return;
                bridged=true;
            }
            for(int j=0;j<parts.Length;j++)
            {
                var b=parts[j];
                b.linearVelocity=b.angularVelocity=Vector3.zero;
                b.constraints=RigidbodyConstraints.FreezeAll;
                b.transform.SetPositionAndRotation((group==2?Coupler(j):Shunt)*U,East);
            }
            SyncPropPlacement();
            if(!restoring)sounds.Play(sounds.chirp,.29f,ClosedLoop?1.6f:1.1f);
        }

        void PowerTick(float dt)
        {
            if(!PowerDown)electrician=-1;
            else if(electrician<0 || !CanReceive(electrician))DispatchRepair();
            voices[3].mute=PowerDown;
            bool charging=AtGenerator && !PowerDown && elapsed>=insulatedUntil;
            bool full=chemistry.HasCharge;
            chemistry.AdvanceCharge(charging,dt);
            if(!full && chemistry.HasCharge)sounds.Play(sounds.chirp,.25f,1.75f);
            if(chemistry.Charge01>.01f && !charging && carrier<0 &&
                (CoffeePuddleRegistry.IsInsideAnyPuddle(position) || (!bridged && Close(Shunt,.1f))))
                ArcTo(Here+surfaceFrame*Z*.074f,false);
        }

        bool UsePower()
        {
            if(!AtGenerator)return false;
            if(PowerDown || elapsed<insulatedUntil)return true;
            if(chemistry.Charge01>0)
                ArcTo(ClosedLoop?Coupler(0):Generator+X*.09f,ClosedLoop && chemistry.HasCharge);
            return true;
        }

        void ArcTo(Vector3 target,bool trip)
        {
            chemistry.DrainCharge();
            arcAt=elapsed;
            arcTarget=target;
            insulatedUntil=elapsed+(trip?TripSeconds:1.6f);
            sounds.Play(arc?arc:sounds.chirp,.46f,trip?.87f:1.38f);
            if(!trip)return;
            tripUntil=insulatedUntil;
            chasing[0]=false;
            voices[3].mute=true;
            DispatchRepair();
        }

        void DispatchRepair()
        {
            electrician=-1;
            float best=float.PositiveInfinity;
            for(int i=0;i<3;i++)
            {
                if(i==mechanic || i==responder || i==heatResponder || !CanReceive(i))continue;
                float distance=(bay.crew[i].localPosition-Generator).sqrMagnitude;
                if(distance>=best)continue;
                best=distance;
                electrician=i;
            }
            if(electrician<0)return;
            if(listener==electrician)listener=-1;
            NotifySuit(electrician,false);
        }
    }
}
#endif
