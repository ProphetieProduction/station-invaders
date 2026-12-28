#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        static Vector3 BallisticPoint(Vector3 origin,Vector3 v,Vector3 a,float t)
            =>origin+(v+a*(.5f*t))*t;

        // Sweep the parabola in time order, stopping at the very first
        // contact. Limit the sagitta independently of horizontal speed.
        static bool SweepArc(Vector3 p,Vector3 v,Vector3 a,float seconds,out Vector3 contact)
        {
            int steps=Mathf.Max(1,Mathf.CeilToInt(seconds*Mathf.Sqrt(a.magnitude/.006f)));
            contact=p;
            for(int i=1;i<=steps;i++)
            {
                Vector3 from=contact;
                Vector3 to=BallisticPoint(p,v,a,seconds*i/steps);
                if(LabHabitat.Impact(from,to,out contact))return true;
            }
            return false;
        }

        bool ballisticRelease;
        static Vector3 DeckGravity(bool buoyant)=>Vector3.down*(buoyant?7.5f:19);
        // Split exactly at terminal speed instead of flattening the whole
        // descent when the gas bladder reaches equilibrium mid-frame.
        static bool DeckStep(Vector3 p,Vector3 v,bool buoyant,float dt,out Vector3 endSpeed,out Vector3 end)
        {
            var a=DeckGravity(buoyant);
            float free=buoyant?Mathf.Clamp((v.y+9)/7.5f,0,dt):dt;
            endSpeed=v+a*free;
            end=p;
            if(free>0 && SweepArc(p,v,a,free,out end))return true;
            if(free>=dt)return false;
            endSpeed.y=-9;
            return LabHabitat.Impact(end,end+endSpeed*(dt-free),out end);
        }

        Vector3 bodyLag,storedImpulse;
        float flightGravity,releaseWindow;
        bool armed;
        float Payload=>StationSling.Mass(chemistry.Coffee01,InGel,fuel,carrying,gas);

        bool ReadGrip(int side,out Vector3 sample)
        {
            sample=Vector3.zero;
            return Headset && (side<0?xrLeft:xrRight).device.TryGetFeatureValue(
                UnityEngine.XR.CommonUsages.devicePosition,out sample);
        }

        void CancelDraw()
        {
            armed=false;
            releaseWindow=tension=0;
            storedImpulse=Vector3.zero;
            if(sighting)AimSling(false);
        }

        // The grip positions are tracking-space metres, independent of the
        // station scale or headset lean. The stick also supports seated play.
        float Extension(Arm arm,int sign,float radial,float dt)
        {
            float target=radial;
            if(radial<.01f && arm.tracking && ReadGrip(sign,out var hand))
                target=Mathf.Clamp01((Vector3.Distance(hand,arm.drawnFrom)-.018f)/.24f);
            return Mathf.MoveTowards(arm.strain,target,dt*2.85f);
        }

        void SlingInput(UnityEngine.InputSystem.Keyboard key,float dt,bool wrapped)
        {
            if(flying)
            {
                CancelDraw();
                Fly(Vector3.zero,false,dt);
                return;
            }
            bool blocked=wrapped || Handling || stickTime>0 || listening || Fasten || disguised ||
                (Headset && (xrWaitForRelease || xrBook || !xrFocus || XRSinging));
            bool complete=Paired;
            if(Headset && !xrSolo && ((!xrLeft.trigger && !xrLeft.TriggerReleased) ||
                (!xrRight.trigger && !xrRight.TriggerReleased)))blocked=true;
            if(armed && !blocked && !complete)
            {
                // One hand may open a few frames before the other. Holding
                // one anchor beyond the window cancels without firing.
                releaseWindow+=dt;
                if(releaseWindow<=.14f && !left.held && !right.held)
                {
                    var impulse=storedImpulse;
                    CancelDraw();
                    Fly(impulse,true,dt);
                    return;
                }
                if(releaseWindow<=.14f)return;
            }
            if(!complete || blocked)
            {
                CancelDraw();
                motion=Mathf.MoveTowards(motion,0,dt*6);
                return;
            }
            releaseWindow=0;
            var axis=Headset?xrMove:Vector3.zero;
            var radial=Mathf.Clamp01(axis.magnitude);
            if(!Headset)radial=key.sKey.isPressed?1:key.wKey.isPressed?.25f:.52f;
            left.strain=Extension(left,-1,radial,dt);
            right.strain=Extension(right,1,radial,dt);
            tension=StationSling.EnergyDraw(left.strain,right.strain);
            bool ready=StationSling.Ready(complete,blocked,left.strain,right.strain);
            if(Headset && ready && !armed){xrLeft.Pulse(.16f);xrRight.Pulse(.16f);}
            armed=ready;
            var tether=(left.anchor+right.anchor)*.5f-position;
            var along=Vector3.ProjectOnPlane(tether,Normal);
            var bearing=axis.sqrMagnitude>.0001f?surfaceFrame*axis.normalized:
                along.sqrMagnitude>.0001f?along.normalized:surfaceFrame*Z;
            float loft=Headset && !xrSolo?xrRight.stick.y:0;
            float slope=StationSling.Slope(loft);
            if(axis.sqrMagnitude<.0001f && Mathf.Abs(loft)<.05f)
                slope=Mathf.Clamp(.38f+Vector3.Dot(tether,Normal)/Mathf.Max(1,along.magnitude),.08f,4);
            var mass=Payload;
            drifting=gas && spaceHeld;
            flightGravity=StationSling.Gravity(mass,drifting)*U;
            storedImpulse=(bearing+Normal*slope).normalized*(StationSling.Speed(tension,mass,chemistry.Coffee01)*U);
            heading=Quaternion.Inverse(surfaceFrame)*bearing;
            bool plume=GardenSide && Close(Thermal,1.38f) && OnGround() && drifting;
            AimSling(armed && !plume);
            if(armed && spaceHeld)
            {
                var impulse=storedImpulse;
                CancelDraw();
                Fly(impulse,true,dt);
            }
        }

        static bool SlingStep(Vector3 start,Vector3 speed,float gravity,float seconds,out Vector3 nextSpeed,out Vector3 contact)
        {
            var acceleration=Vector3.down*gravity;
            nextSpeed=speed+acceleration*seconds;
            return SweepArc(start,speed,acceleration,seconds,out contact);
        }

        readonly Transform[] glints=new Transform[21];
        bool sighting;
        float forecastAt;
        void AimSling(bool show)
        {
            if(!show && !sighting)return;
            if(show && sighting && Time.unscaledTime<forecastAt)return;
            forecastAt=Time.unscaledTime+.066f;
            sighting=show;
            var speed=storedImpulse;
            var last=position;
            float interval=Mathf.Clamp(2*speed.y/Mathf.Max(.1f,flightGravity)+.48f,.5f,12)/glints.Length;
            for(int i=0;i<glints.Length;i++)
            {
                if(!show)
                {
                    if(glints[i])glints[i].gameObject.SetActive(false);
                    continue;
                }
                if(!glints[i])
                {
                    var bead=new MeridianMesh();
                    bead.Orb(Vector3.zero,Vector3.one,8,5);
                    glints[i]=kit.Mount(bay.transform,"mint",bead);
                }
                var part=glints[i];
                bool hit=SlingStep(last,speed,flightGravity,interval,out speed,out var point);
                part.gameObject.SetActive(true);
                part.position=point;
                part.localScale=Vector3.one*(hit?.011f:.0028f+.003f*i/glints.Length);
                show=!hit;
                last=point;
            }
        }
    }
}
#endif
