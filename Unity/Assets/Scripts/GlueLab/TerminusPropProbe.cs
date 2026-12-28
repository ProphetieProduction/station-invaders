#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Preview-only stereo checks. Use the live joint solver, trigger
        // handling and contact callbacks. A missed impact cannot pass.
        bool propPass=true;
        int propFrame,heardBy=-1;
        float handlingStart,highPoint;
        Vector3 toolStart,earStart;

        void CheckEquipment(bool ok,string test)
        {
            propPass&=ok;
            Debug.Log($"[Equipment] {test} ok={ok}");
        }

        void CheckSpan(Rigidbody part,string label)
        {
            // Sweep a falling foot onto the surface, then crawl along it.
            Vector3 middle=part.position;
            var forward=part.rotation*Z;
            var start=middle-forward*(.058f*U);
            bool landed=LabHabitat.Impact(start+Y*.19f*U,start-Y*.06f*U,out var foot);
            var frame=part.rotation;
            float bottom=foot.y;
            bool contact=LabHabitat.Touch(foot,.006f*U)==part;
            LabHabitat.Advance(ref foot,ref frame,Z*(.105f*U));
            float gain=(foot.y-bottom)/U;
            CheckEquipment(landed && contact && LabHabitat.Touch(foot,.006f*U)==part && gain>.009f,
                $"{label} climb={gain:F3}");
        }

        void CheckPropDisk()
        {
            // Offset every assembly as a unit so a default placement cannot
            // masquerade as a successful restore, even for a resting object.
            foreach(var b in props)b.transform.position+=Y*(.014f*U);
            SyncPropPlacement();
            var saved=CaptureProps();
            SaveCampaign(true);
            int sequence=checkpoint?.sequence??0;
            checkpoint=null;
            for(int g=0;g<assemblies.Length;g++)ResetPropGroup(g);
            FindCheckpoint();
            if(checkpoint!=null)BeginCampaign(true);
            bool restored=sequence>0 && checkpoint?.sequence==sequence;
            for(int g=0;g<assemblies.Length;g++)
                for(int i=0;i<assemblies[g].Length;i++)
                {
                    var pose=saved[g].bodies[i];
                    var part=assemblies[g][i];
                    restored&=(part.position-pose.position).sqrMagnitude<.001f &&
                        Quaternion.Angle(part.rotation,pose.rotation)<.2f;
                }
            CheckEquipment(restored && !Handling,"reload all groups");
            var before=wrench.position;
            assemblies[2][3].position=-Y*U;
            RecoverProps();
            bool fixedLink=true;
            for(int i=0;i<assemblies[2].Length;i++)
                fixedLink&=Vector3.Distance(assemblies[2][i].position,propHomes[2].bodies[i].position)<.002f;
            CheckEquipment(fixedLink && (before-wrench.position).sqrMagnitude<.001f,"isolated cable recovery");
        }

        void ProbeEquipment()
        {
            if(propFrame>330)return;
            int f=propFrame++;
            const float dt=1f/60;
            void Pose(Vector3 eye,Vector3 target)
            {
                xrRoot.SetPositionAndRotation(eye*U,Quaternion.LookRotation(target-eye,Y));
            }
            void Photo(string name)=>ScreenCapture.CaptureScreenshot("Props"+name+".png",
                ScreenCapture.StereoScreenCaptureMode.LeftEye);
            if(f==0)
            {
                campaign=true;
                ReturnTo(wrench.position-Z*.205f*U-Y*wrench.position.y,"");
                surfaceFrame=Quaternion.identity;
                left.tip=right.tip=position;
                toolStart=wrench.position;
                ResetEye();
                CheckEquipment(props.Count==13 && cover.GetComponent<HingeJoint>() &&
                    assemblies[2][7].GetComponent<CharacterJoint>(),"five assemblies");
                CheckSpan(cover,"book");
                CheckSpan(trayBody,"tray");
                var centre=cup.position;
                var eye=centre-X*1.25f*U+Y*1.56f*U;
                var hidden=centre+X*.071f*U+Y*.018f*U;
                CheckEquipment(!LabHabitat.Visible(eye,hidden) &&
                    LabHabitat.Visible(eye-Z*.29f*U,hidden-Z*.29f*U),"cup occlusion");
            }
            if(f==48)handlingStart=Time.fixedTime;
            bool drag=f>=48 && Time.fixedTime-handlingStart<1.1f && f<155;
            xrUse=drag;
            xrFlat=false;
            xrMove=Vector3.zero;
            if(f<292)
            {
                var hit=LabHabitat.Aim(new Ray(toolStart+Y*.18f*U,-Y));
                Control(right,1,null,drag,hit,dt);
                Watch(null,dt);
                highPoint=Mathf.Max(highPoint,(wrench.position.y-toolStart.y)/U);
                if(listener>=0 && heardBy<0)
                {
                    heardBy=listener;
                    earStart=bay.crew[heardBy].position;
                    Debug.Log($"[Equipment] heard={heardBy} at={clatter:F3}");
                }
            }
            if(f==57)CheckEquipment(right.load==wrench,"tool grip");
            if(f==291)
            {
                float travel=heardBy<0?0:Vector3.Distance(earStart,bay.crew[heardBy].position)/U;
                CheckEquipment(highPoint>.06f && travel>.12f && listener==heardBy && heardBy>=0,
                    $"impact diversion lift={highPoint:F3} travel={travel:F3}");
                CheckPropDisk();
                campaign=false;
            }
            if(f<291)
            {
                left.tip=position-X*.56f+Y*.22f;
                Deform();
            }
            XREye(0);
            if(f>=11 && f<=16)
            {
                Pose(BenchPoint(-.52f,.54f,-.38f),BenchPoint(0,.086f,.31f));
                if(f==14)Photo("Kit");
            }
            if(f>=24 && f<=29)
            {
                Pose(BenchPoint(-.43f,.242f,.065f),BenchPoint(0,.116f,.31f));
                if(f==27)Photo("Bridge");
            }
            if(f>=36 && f<=41)
            {
                Pose(cup.position/U-X*.2f+Y*.046f,cup.position/U+Y*.062f);
                if(f==39)Photo("Cover");
            }
            if(f>=74 && f<=79)
            {
                Pose(toolStart/U-X*.26f+Y*.15f-Z*.182f,wrench.position/U-Y*.032f);
                if(f==77)Photo("Grip");
            }
            if(f>=257 && f<=262)
            {
                Pose(BenchPoint(.32f,.075f,.55f),BenchPoint(.32f,.41f,-.43f));
                if(f==260)Photo("Sound");
            }
            if(f==330)Debug.Log($"[Equipment] complete pass={propPass}");
        }
    }
}
#endif
