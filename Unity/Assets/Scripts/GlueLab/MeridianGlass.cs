#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        Transform waitingMat, replyGlow;
        readonly Transform[] benchHands=new Transform[2], benchArms=new Transform[2];
        readonly float[] reaching=new float[2];
        float mirrorTime;
        bool answeredGlass;

        void BuildWaitingMat()
        {
            // The slip mat follows the sample axis, never the tracked pose.
            // Stencilled lines are large enough to read from a few cm away.
            Vector3 root=HandoffEye-.0338f*Y;
            waitingMat=MeridianKit.Child(transfer,"Return channel");
            waitingMat.localPosition=root;
            waitingMat.localRotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(CupSeat-root,Y),Y);
            var o=Z*.074f;
            kit["ink"].Box(o,new Vector3(.333f,.0012f,.233f));
            for(int j=0;j<2;j++)
            {
                float side=j*2-1;
                for(int h=0;h<3;h++)
                {
                    var lane=o+side*X*(.059f+.012f*h)+Y*.00085f;
                    kit[h==2?"gold":"steel"].Box(lane,new Vector3(h==0?.0027f:.0012f,.00025f,.226f));
                }
                for(int i=0;i<23;i++)
                {
                    float z=.005f+.008f*i;
                    float w=i%5==0?.009f:.004f;
                    kit[i%5==0?"gold":"tile"].Box(new Vector3(side*(.064f+w*.5f),.00123f,z),
                        new Vector3(w,.00033f,.00135f));
                }
                var start=Z*.038f+side*X*.012f+Y*.001f;
                var mid=start+Z*.077f;
                var next=mid+Z*.035f+side*X*.029f;
                kit["copper"].Beam(start,mid,.00092f,.0004f);
                kit["copper"].Beam(mid,next,.00092f,.0004f);
                kit["gold"].Arc(next,.004f*X,.004f*Z,.00045f,0,360,24);
                kit["ice"].Tube(next,next+Y*.00039f,.00135f,.00135f,14);

                Transform Copy(Transform t)
                {
                    var clone=Instantiate(t,waitingMat,false);
                    foreach(var part in clone.GetComponentsInChildren<Transform>(true))part.gameObject.layer=0;
                    return clone;
                }
                benchHands[j]=Copy(pads[j]);
                benchArms[j]=Copy(feelers[j]);
            }
            for(int i=0;i<27;i++)
            {
                var point=Z*(.028f+.0054f*i)+Y*.00093f;
                kit["dark"].Box(point,new Vector3(.017f,.00025f,.0032f));
            }
            kit.Bake("Engraved scale",waitingMat);

            replyGlow=MeridianKit.Child(waitingMat,"The glass answers");
            for(int j=0;j<3;j++)
            {
                kit["sun"].Box(-Z*(j*.0054f),new Vector3(.013f,.00053f,.00231f));
            }
            kit.Bake("Thermal trace",replyGlow);
        }

        void ReachAcrossGlass(float age)
        {
            if(!waitingMat)BuildWaitingMat();
            float forward=Ease(.78f,1.4f,age)*(1-Ease(3.5f,4.6f,age));
            // Pull a trigger on either side and the corresponding hand reaches
            // across the bench, following the sample just until the lift.
            float now=Time.time;
            for(int j=0;j<2;j++)
            {
                float side=j*2-1;
                bool hold=Headset?(j==0?xrLeft.trigger:xrRight.trigger):
                    Mouse.current!=null && (j==0?Mouse.current.leftButton:Mouse.current.rightButton).isPressed;
                reaching[j]=MoveTowards(reaching[j],hold?1:0,Time.deltaTime*2.17f);
                float a=forward*SmoothStep(0,1,reaching[j]);
                var start=new Vector3(.029f*side,.0065f,-.013f);
                var near=new Vector3(side*(.05f+.004f*Sin(now*2)),.011f+.0021f*Sin(now*2.31f+j),.077f);
                var high=new Vector3(side*.032f,.084f+.044f*Ease(3.07f,4.21f,age),.276f);
                var p=Vector3.Lerp(near,high,a);
                float len=(p-start).magnitude;
                var arm=benchArms[j];
                arm.localPosition=start;
                arm.localRotation=Quaternion.LookRotation(p-start,Y);
                float girth=.071f*Sqrt(.116f/len);
                arm.localScale=new Vector3(girth,girth*.52f,len);
                var tip=benchHands[j];
                tip.localPosition=p;
                tip.localRotation=Quaternion.Euler(-12-42*a,side*5,-side*11);
                tip.localScale=new Vector3(1.22f,.74f+a*.55f,1.05f)*.012f;
            }
            bool touching=forward>.90f && Max(reaching[0],reaching[1])>.87f;
            if(touching && !answeredGlass)
            {
                mirrorTime=age;
                answeredGlass=true;
                sounds.Play(sounds.chirp,.24f,1.43f);
                if(Headset)
                {
                    if(reaching[0]>.87f)xrLeft.Pulse(.13f);
                    if(reaching[1]>.87f)xrRight.Pulse(.13f);
                }
            }
            // A pulse travels towards the player at contact. The far receiver
            // repeats that signal after the sample leaves the bench.
            float after=age-(age>10?10.28f:mirrorTime);
            float phase=Repeat(after,.60f);
            replyGlow.gameObject.SetActive(after>=0 && phase<.46f &&
                (age>=10.28f || answeredGlass && after<1.15f));
            replyGlow.localPosition=new Vector3(0,.00158f,Lerp(.165f,.042f,Ease(0,.46f,phase)));
            if(touching)captiveSmile.localScale=Vector3.one;
        }
    }
}
#endif
