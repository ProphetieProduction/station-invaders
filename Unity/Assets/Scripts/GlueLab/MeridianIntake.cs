#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using static UnityEngine.Mathf;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // During intake the passenger platform is parked. The smaller magnetic
        // carriage follows the outer guide, then feeds the elevated receiver.
        Transform intakeSled, intakePulse, deskLight, receiverHalo, deskHalo;
        bool launchedSample, dockedSample;
        static readonly Vector3 FeedSeat=new(-4.03f,1.21f,-8.52f);

        void BuildIntake()
        {
            var tower=MeridianKit.Child(transfer,"Halden • Pneumatic quick return");
            var back=FeedSeat-X*.166f;
            var top=back+Y*7.58f;
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 a=back+Z*(s*.134f);
                var b=top+Z*(s*.134f);
                kit["steel"].Beam(a-Y*1.08f,b,.049f,.053f);
                kit["gold"].Beam(a+X*.03f,b+X*.03f,.016f,.033f);
                kit["porcelain"].Beam(b,b+X*.515f,.057f,.06f);
                for(int i=0;i<23;i++)
                {
                    var p=a+X*.044f+Y*(i*.335f);
                    kit[i%3==0?"lamp":"ice"].Box(p,new Vector3(.019f,i%3==0?.081f:.014f,.052f));
                }
            }
            kit["ink"].Beam(FeedSeat-Y*.161f,back-Y*.161f,.12f,.27f);
            kit["porcelain"].Box(back-Y*.5f,new Vector3(.124f,.27f,.37f));
            kit.Bake("Guide rails",tower);
            intakeSled=MeridianKit.Child(tower,"Container lift");
            kit["porcelain"].Tube(-Y*.132f,-Y*.093f,.104f,.142f,44);
            kit["night"].Tube(-Y*.094f,-Y*.082f,.128f,.128f,44);
            kit["sun"].Arc(-Y*.092f,X*.142f,Z*.142f,.012f,0,360,48);
            kit["steel"].Box(-X*.147f-Y*.065f,new Vector3(.066f,.21f,.31f));
            for(int i=-1;i<=1;i+=2)
            {
                var p=Z*(i*.124f);
                kit["sun"].Beam(p-Y*.096f,p+Y*.173f,.019f,.019f);
                kit["gold"].Beam(p+Y*.16f,p+Y*.16f-X*.148f,.024f,.023f);
            }
            kit.Bake("Cradle",intakeSled);
            var scatter=new MeridianMesh();
            scatter.Quad(-X*.69f-Y*.69f,X*.69f-Y*.69f,X*.69f+Y*.69f,-X*.69f+Y*.69f);
            var light=kit.Own(new Material(Resources.Load<Shader>("Meridian/Halo")));
            light.SetColor("_Tint",new Color(1.65f,.675f,.12f));
            intakePulse=kit.Mount(tower,"Passenger field",scatter,light);
            deskLight=MeridianKit.Child(transfer,"Paired receivers");
            deskLight.localPosition=CupSeat-Y*.077f;
            kit["sun"].Arc(Vector3.zero,X*.109f,Z*.109f,.0027f,0,360,60);
            kit["lamp"].Arc(Vector3.zero,X*.124f,Z*.124f,.001f,0,360,64);
            kit.Bake("Return pulse",deskLight);
            // Bring the response beyond the lip of the upper deck.
            var lamp=echo.parent;
            lamp.localPosition=new Vector3(-3.17f,8.66f,-7.67f);
            lamp.localRotation=Quaternion.LookRotation(HandoffEye-lamp.localPosition,Y);
            receiverHalo=kit.Mount(lamp,"Call overhead",scatter,light);
            receiverHalo.localPosition=Z*.18f;
            deskHalo=kit.Mount(deskLight,"Call at the seat",scatter,light);
            deskHalo.localRotation=Quaternion.LookRotation(HandoffEye-deskLight.localPosition,Y);
        }

        void IntakeRide(float age)
        {
            if(!intakeSled)BuildIntake();
            float up=Ease(9.37f,10.69f,age);
            var p=FeedSeat+Y*(7.46f*up);
            var seat=Vector3.Lerp(p,new Vector3(-3.51f,8.67f,-8.52f),Ease(10.65f,11.04f,age));
            intakeSled.localPosition=seat;
            intakePulse.localPosition=seat+X*.18f;
            intakePulse.localRotation=Quaternion.LookRotation(HandoffEye-seat,Y);
            intakePulse.localScale=Vector3.one*(.33f+Sin(up*PI)*1.22f);
            intakePulse.gameObject.SetActive(age>=8.95f);
            deskLight.gameObject.SetActive(age>9 && echo.gameObject.activeSelf);
            // Echo the receiver in the vacant seat, inside a level field of
            // view. The intake does not rotate the player to face the lamp.
            float answer=emitter.localScale.x;
            receiverHalo.gameObject.SetActive(echo.gameObject.activeSelf);
            receiverHalo.localScale=Vector3.one*(1.33f+2.22f*answer);
            deskHalo.localScale=new Vector3(.51f,.14f,1)*answer;
            if(age<9.37f)return;
            if(!launchedSample)
            {
                launchedSample=true;
                sounds.Play(sounds.release,.2f,1.27f);
            }
            if(up>=1 && !dockedSample)
            {
                dockedSample=true;
                sounds.Play(sounds.grip,.12f,.73f);
            }
            sampler.localPosition=seat;
        }
    }
}
#endif
