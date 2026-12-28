#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        Transform courier,transponder;
        readonly Transform[] collectors=new Transform[6];
        float finder,contactTime;
        bool sentReply;
        bool AtFinder=>!flying && Close(SeedCases[1],.97f);
        void Observatory()
        {
            // Firefly is the ship's informal nickname for its cloud return capsule.
            courier=MeridianKit.Child(kit.root,"Firefly • atmospheric return");
            kit["ink"].Tube(-Z*1.92f,Z*.86f,1.23f,.91f,30);
            kit["shell"].Tube(-Z*2.57f,-Z*1.94f,.38f,1.27f,32);
            kit["gold"].Tube(-Z*2.08f,-Z*1.88f,1.23f,1.26f,32);
            kit["ice"].Orb(-Z*2.56f,new Vector3(.32f,.32f,.115f),24);
            for(int k=0;k<6;k++)
            {
                float angle=60*k;
                var r=Quaternion.AngleAxis(angle,Z)*Y;
                kit["steel"].Tube(r*.92f+Z*.59f,r*1.26f-Z, .234f);
                kit["gold"].Tube(r*1.26f-Z,r*1.26f-Z*1.15f,.24f);
                kit["lamp"].Orb(r*1.26f-Z*1.19f,Vector3.one*.076f);
                for(int a=0;a<6;a++)
                    kit["steel"].Arc(Z*(.4f-.21f*a),X*(1.05f+a*.03f),Y*(1.05f+a*.03f),.031f,angle,angle+58);
            }
            kit.Bake("Return capsule",courier);
            transponder=MeridianKit.Child(courier,"Handshake");
            kit["mint"].Arc(-Z*2.29f,X*.89f,Y*.89f,.087f);
            kit.Bake("Beacon",transponder);
            for(int s=0;s<6;s++)
            {
                var leaf=collectors[s]=MeridianKit.Child(courier,"Photovoltaics");
                leaf.localPosition=Quaternion.AngleAxis(60*s,Z)*Y*1.1f;
                kit["gold"].Tube(Vector3.zero,Y*4.4f,.066f);
                for(int row=0;row<7;row++)
                {
                    float width=.49f+.099f*row;
                    var p=Y*(.64f+row*.52f);
                    Slab("steel",p,new Vector3(width*2.02f,.495f,.091f));
                    for(int x=-1;x<=1;x+=2)
                    {
                        Slab("night",p+X*x*.51f*width-Z*.051f,new Vector3(width*.9f,.447f,.021f));
                        for(int j=0;j<3;j++)
                            Slab("copper",p+X*x*.51f*width-Z*.064f+Y*(j-1)*.11f,new Vector3(width*.87f,.012f,.009f));
                    }
                }
                kit["sun"].Tube(Y*4.27f-X,Y*4.27f+X,.039f);
                kit.Bake("Array",leaf);
            }
            var eye=SeedCases[1];
            Medallion(eye,"gold",.92f);
            for(int s=-1;s<=1;s+=2)
            {
                var p=eye+X*s*.91f;
                kit["steel"].Tube(p,p+Y*1.97f,.061f);
                kit["sun"].Tube(p+Y*.36f,p+Y*1.59f,.073f);
                kit["gold"].Beam(p+Y*1.95f,p+Y*2.54f-X*s*.59f,.11f,.1f);
            }
            kit.Sign("FIREFLY    /    49",eye+Y*1.85f,.12f,ivory);
            Slab("night",eye+Y*1.85f+Z*.056f,new Vector3(1.7f,.3f,.08f));
            kit.Bake("Firefly finder");
            Garden(eye+X*1.79f,.52f,1.54f);
            Garden(new Vector3(-13.87f,0,23.61f),.46f,.95f);
            Garden(new Vector3(-10.52f,0,26.02f),.44f,1.2f);
            Garden(new Vector3(-11.5f,0,31.71f),.68f,1.57f);
            Garden(new Vector3(-4.83f,0,44.43f),.49f,2.21f);
            kit.Bake("Seed library");
        }
        void TrackCourier(float dt,ref Quaternion gaze,ref float fov)
        {
            bool tracking=AtFinder && (Headset?xrObserve:Keyboard.current.oKey.isPressed);
            finder=MoveTowards(finder,tracking?1:0,dt*.76f);
            if(finder<=0)return;
            float t=Ease(0,1,finder);
            var q=Quaternion.LookRotation(courier.position-eyePosition,Y);
            gaze=Quaternion.Slerp(gaze,q,t);
            fov=Lerp(fov,19,t);
            if(!tracking || finder<.98f)return;
            contactTime+=dt;
            if(contactTime>4 && !sentReply)
            {
                sentReply=true;
                Award(12);
                sounds.Play(bay.moments[7],.63f,.86f);
            }
        }
        void FlySurvey(float t)
        {
            courier.localPosition=new Vector3(3.64f+5.9f*Sin(t*.031f),15.5f+4.69f*Sin(t*.037f),96+8*Cos(t*.029f));
            courier.localRotation=Quaternion.Euler(11,14*Cos(t*.04f),t*1.73f);
            float extension=Ease(-.95f,.4f,Sin(.096f*t));
            for(int i=0;i<6;i++)
                collectors[i].localRotation=Quaternion.Euler(0,0,60*i)*Quaternion.Euler(77*(1-extension),0,0);
            float flash=Repeat(t,5);
            transponder.gameObject.SetActive(flash<.41f || Abs(flash-1)<.095f || Abs(flash-1.44f)<.095f || finder>.9f);
        }
    }
}
#endif
