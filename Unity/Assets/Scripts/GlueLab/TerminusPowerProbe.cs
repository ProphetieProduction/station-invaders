#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        int powerFrame,repairWitness;
        Vector3 repairOrigin,stoppedBot;
        bool powerPass=true;

        void CheckPower(bool ok,string label)
        {
            powerPass&=ok;
            Debug.Log($"[Power] {label} ok={ok} stored={chemistry.Charge01:F2} trip={tripUntil-elapsed:F2} worker={electrician}");
        }

        void ProbePower()
        {
            if(powerFrame>550)return;
            int f=powerFrame++;
            const float dt=.05f;
            void Stand(Vector3 p)
            {
                ReturnTo(p*U,"");
                surfaceFrame=East;
                ResetEye();
            }
            // Stage the last few centimetres of each placement. Exercise the
            // same trigger, contact lookup, release and socket as live play.
            void DropAt(int group,Vector3 p)
            {
                Stand(Vector3.ProjectOnPlane(p,Y)-X*.19f);
                var set=assemblies[group];
                var delta=(p+Z*.037f)*U-set[0].position;
                foreach(var b in set)b.transform.position+=delta;
                SyncPropPlacement();
                var tip=LabHabitat.Aim(new Ray(set[0].position+Y*.12f*U,-Y));
                Control(right,1,null,true,tip,dt);
                CheckPower(right.load==set[0],"grip "+group);
                Control(right,1,null,false,tip,dt);
            }
            if(f==0)
            {
                ResetPropGroup(2);
                ResetPropGroup(4);
                Stand(Generator);
            }
            if(f==55)
            {
                CheckPower(chemistry.HasCharge && !ClosedLoop,"open circuit");
                Stand(Vector3.ProjectOnPlane(Shunt,Y));
            }
            if(f==56)CheckPower(chemistry.Charge01==0 && !PowerDown && insulatedUntil>elapsed,"accidental ground");
            if(f==65)
            {
                DropAt(2,Coupler(0));
                CheckPower(wired && !ClosedLoop,"cable alone");
            }
            if(f==72)
            {
                DropAt(4,Shunt);
                CheckPower(ClosedLoop,"bridge");
                Stand(Generator);
            }
            xrFlat=false;
            xrUse=f==158;
            protection=6;
            Watch(null,dt);
            if(f==154)CheckPower(chemistry.HasCharge && ClosedLoop,"recharged");
            if(f==159)
            {
                repairWitness=electrician;
                stoppedBot=bay.cleaners[0].position;
                if(electrician>=0)repairOrigin=bay.crew[electrician].position;
                CheckPower(PowerDown && chemistry.Charge01==0 && electrician>=0 && CheckingComp(electrician)
                    && receivers[electrician].lamp.gameObject.activeInHierarchy,CompanionId);
            }
            if(f==250)
            {
                float travel=repairWitness<0?0:Vector3.Distance(repairOrigin,bay.crew[repairWitness].position)/U;
                CheckPower(travel>.12f && electrician==repairWitness,$"repair travel={travel:F2}");
                CheckPower(Outage>.95f && softbox.intensity<.16f && rescueLight.intensity>0 &&
                    (stoppedBot-bay.cleaners[0].position).sqrMagnitude<.0001f && voices[3].mute,"dark and isolated");
                campaign=true;
                SaveCampaign(true);
                float untilTrip=tripUntil;
                int sequence=checkpoint?.sequence??0;
                checkpoint=null;
                ResetPropGroup(2);
                ResetPropGroup(4);
                tripUntil=0;
                FindCheckpoint();
                if(checkpoint!=null)BeginCampaign(true);
                CheckPower(sequence>0 && checkpoint?.sequence==sequence && ClosedLoop && PowerDown &&
                    Mathf.Abs(tripUntil-untilTrip)<.01f,"disk restore");
                campaign=false;
                Stand(Generator);
            }
            left.tip=position+East*new Vector3(-.55f,.21f,0);
            right.tip=position+East*new Vector3(.55f,.21f,0);
            bool eyes=f>=183 && f<193;
            follow=eyes?0:1;
            Deform();
            XREye(0);
            void Pose(Vector3 eye,Vector3 target)
            {
                xrRoot.SetPositionAndRotation(eye*U,Quaternion.LookRotation(target-eye,Y));
                view.cullingMask=-1;
                skin.SetFloat("_Eye",0);
            }
            if(eyes) { /* Retain both live eye poses. */ }
            else if(f>=235 && f<248)Pose(stoppedBot/U+new Vector3(.53f,.31f,-.6f),stoppedBot/U+Y*.29f);
            else if(f<118)Pose(BenchPoint(-.71f,.81f,-.26f),BenchPoint(-.09f,0,.19f));
            else if(f<180)Pose(Generator+new Vector3(-.058f,.082f,-.177f),Generator+new Vector3(.062f,.032f,0));
            else if(f>=217 && f<235)Pose(new Vector3(3.9f,1.29f,-4.33f),new Vector3(7,2.16f,-3.34f));
            else Pose(Generator+new Vector3(-.31f,.112f,-.125f),Generator+new Vector3(.14f,.147f,.05f));
            string shot=f switch {
                95=>"Circuit",145=>"Charged",160=>"Arc",162=>"ArcRight",188=>"Eyes",211=>"Blackout",240=>"Bot",226=>"Venus",535=>"Restored",_=>null
            };
            if(shot!=null)ScreenCapture.CaptureScreenshot("Power"+shot+".png",f==162?
                ScreenCapture.StereoScreenCaptureMode.RightEye:ScreenCapture.StereoScreenCaptureMode.LeftEye);
            if(f==550)
            {
                CheckPower(!PowerDown && electrician<0 && !voices[3].mute && softbox.intensity>.2f &&
                    !xrText.gameObject.activeInHierarchy && !xrCard.gameObject.activeInHierarchy,"recovery and clear view");
                Debug.Log($"[Power] complete pass={powerPass}");
            }
        }
    }
}
#endif
