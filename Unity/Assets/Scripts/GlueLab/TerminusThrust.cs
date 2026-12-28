#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using StationInvaders.Morphing;
using UnityEngine.InputSystem;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Separate from the buoyancy bladder. The open shaft beside the
        // comparator has no invisible rail, landing trigger or scripted lift.
        static readonly Vector3 VentPad=new Vector3(-2.17f,0,-6.94f);
        const int FuelCapacity=2;
        const float JetLife=.87f;
        int fuel,heatResponder=-1;
        float nozzleReady,jetAt=-100,heatUntil,emptyUntil;
        Vector3 exhaust,heatPoint;
        bool Hot=>elapsed<heatUntil;
        bool AtVent=>OnFloor && Close(VentPad,.38f);
        float JetAge=>elapsed-jetAt;
        bool HasJet=>JetAge>=0 && JetAge<JetLife;

        bool UseThrust(Keyboard key)
        {
            if(carrying || wrap>0 || shuttle || listening || updraft || Riding || LabHabitat.Passing ||
                ByChild || GardenSide || XRSinging)return false;
            bool fire=Headset?xrFlat:key.leftShiftKey.isPressed || key.rightShiftKey.isPressed;
            if(!fire)
            {
                if(!AtVent)return false;
                if(elapsed>=nozzleReady && fuel<FuelCapacity)
                {
                    fuel=FuelCapacity;
                    nozzleReady=elapsed+6;
                    emptyUntil=0;
                    sounds.Play(sounds.swallow,.48f,1.19f);
                    if(Headset)(xrSoloLeft?xrLeft:xrRight).Pulse(.23f);
                }
                else if(fuel<FuelCapacity)DryClick();
                return true;
            }
            if(fuel==0)
            {
                if(!AtVent && !flying)return false;
                DryClick();
                return true;
            }
            if(JetAge<JetLife)return true;
            Vector3 input=Headset?xrMove:new Vector3(key.dKey.ReadValue()-key.aKey.ReadValue(),0,
                key.wKey.ReadValue()-key.sKey.ReadValue());
            Burn(input);
            return true;
        }

        void DryClick()
        {
            emptyUntil=elapsed+.65f;
            sounds.Play(sounds.grip,.34f,.55f);
        }

        void Burn(Vector3 input)
        {
            bool liftOff=!flying;
            var tangent=surfaceFrame*Vector3.ClampMagnitude(input,1);
            if(liftOff)
            {
                // Rim gravity is 19/U. A neutral burst peaks just below 10 m.
                // A held stick trades clearance for range, including off walls.
                var impulse=Normal*3.54f+tangent*.88f;
                velocity=impulse*U;
                shotStart=position;
                stickTime=motion=0;
                CancelDraw();
                flying=true;
                exhaust=-impulse.normalized;
            }
            else
            {
                // Apply momentum, never replace the existing fall or snap the head.
                Vector3 aim=tangent.sqrMagnitude>.08f?tangent:view.transform.forward;
                aim=Vector3.ProjectOnPlane(aim,Y)+Y*Mathf.Clamp(aim.y,-.45f,.45f);
                aim=aim.normalized;
                // At the apex this covers about 2 m before deck contact.
                // Leave room to face the sample instead of sticking to its wall.
                velocity=Vector3.ClampMagnitude(velocity+aim*(.96f*U),4.25f*U);
                exhaust=-aim;
            }
            left.held=right.held=false;
            left.locked=right.locked=true;
            tension=0;
            fuel--;
            jetAt=elapsed;
            emptyUntil=0;
            ballisticRelease=false;
            GlueViscoelasticSolver.RegisterLaunch(ref shape,physics,velocity.magnitude);
            cushion=.24f;
            sounds.Play(sounds.release,.62f,.62f);
            sounds.Play(sounds.rise,.35f,1.27f);
            if(Headset)
            {
                float kick=reducedMotion?.31f:.69f;
                xrLeft.Pulse(kick);
                xrRight.Pulse(kick);
            }
            AlertHeat();
        }

        void AlertHeat()
        {
            // The first sensor fixes the location. Later bursts within the
            // same alarm must not lead the crew straight to the creature.
            if(Hot)return;
            heatUntil=elapsed+policy.investigateSeconds;
            heatPoint=new Vector3(Mathf.Clamp(Here.x,-5,5),0,Mathf.Clamp(Here.z,-10,10));
            heatResponder=-1;
            float best=float.PositiveInfinity;
            for(int i=0;i<3;i++)
            {
                if(i==electrician || i==listener || i==mechanic || i==responder || !CanReceive(i) || CheckingComp(i))continue;
                float d=(bay.crew[i].localPosition-heatPoint).sqrMagnitude;
                if(d>=best)continue;
                best=d;
                heatResponder=i;
            }
            if(heatResponder>=0)NotifySuit(heatResponder,false);
            sounds.Play(sounds.chirp,.33f,.68f);
        }

        void HeatDuty()
        {
            if(heatResponder>=0 && (!Hot || !CanReceive(heatResponder)))heatResponder=-1;
        }

        bool ThrustLeg(out Leg leg)
        {
            leg=default;
            if(GardenSide || Jammed || InGel || Riding || (answers&2)!=0)return false;
            if(flying && (HasJet || fuel>0) && Here.y>7.9f)
                leg=new Leg("R-12",bay.samples[1].position/U);
            else if(AtVent || fuel==0 && clip && answers==1 && Here.y<1 &&
                (Here-VentPad).sqrMagnitude<(Here-Wrapper).sqrMagnitude)
                leg=new Leg("Jet",VentPad);
            else return false;
            return true;
        }
    }
}
#endif
