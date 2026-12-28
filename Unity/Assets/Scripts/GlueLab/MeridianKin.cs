#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        Transform berry,passengerFry;
        readonly Transform[] fry=new Transform[12];
        float hatch,gratitude;
        Vector3 firstLook;
        Quaternion firstHeading;
        bool saved;
        int verdict;
        void AnswerCrew()
        {
            if(verdict==0)
            {
                Caption(Soo,"~",4.7f);
                verdict++;
            }
            else if(verdict==1 && gratitude>5)
            {
                replyAt[0]=Time.time;replyAt[1]=Time.time-.04f;
                sounds.Play(bay.moments[11],.46f);
                Speak(Mara,1);
                Caption(Mara,"~",4.5f);
                verdict++;
            }
            else if(verdict==2 && gratitude>10)
            {
                Speak(Soo,2);
                Caption(Soo,"~",3);
                verdict++;
            }
            else if(verdict==3 && gratitude>13.7f)
            {
                Speak(Mara,2);
                Caption(Mara,"~",5);
                verdict++;
            }
            else if(verdict==4 && gratitude>19)
            {
                Speak(Soo,2);
                Caption(Soo,"~",6);
                verdict++;
            }
        }
        bool CheckOnMe=>Keyboard.current!=null && Keyboard.current.bKey.isPressed && !listening;

        void MakeKin()
        {
            BindSpecies();
            // A school shares meshes and materials. No rigid bodies or separate controllers.
            BindSpecies();
            passengerFry=YoungGel(kit.root,"Passenger",Vector3.zero,.18f);
            passengerFry.gameObject.SetActive(false);
            for(int i=0;i<fry.Length;i++)
                fry[i]=Instantiate(passengerFry,kit.root);
            berry=MeridianKit.Child(kit.root,"Seed capsule");
            for(int j=0;j<3;j++)
            {
                Vector3 point=Quaternion.AngleAxis(j*120,Y)*Z*.006f;
                kit["bud"].Orb(point,Vector3.one*.004f);
                kit["leaf"].Tube(point,Y*.009f,.002f,.0006f);
            }
            kit.Bake("Tomato",berry);
            berry.gameObject.SetActive(false);
        }

        void Expression(Vector3 center,Quaternion posture,Vector3 scale,float time)
        {
            bool visible=follow>.38f && !disguised && carrier<0 && !arriving;
            berry.gameObject.SetActive(visible && picked==7);
            // The nucleus trails impacts and
            // remains inside the squashed mass even at full compression.
            float beat=1+.045f*Sin(time*3.3f)+.026f*Sin(time*6.6f);
            var drift=Vector3.ClampMagnitude(velocity*.003f+bodyLag*.3f,.14f);
            var centre=new Vector3(.055f*Sin(time*1.4f),.105f+.034f*Sin(time*2),-.06f);
            centre.y-=Min(.18f,shape.impactCompression*.44f);
            core.position=center+posture*Vector3.Scale(centre,scale)-drift;
            core.localScale=Vector3.Scale(scale,new Vector3(.44f,.69f,.405f))*beat;
            core.rotation=posture*Quaternion.Euler(-8,16,11*Sin(time*.9f));
            berry.localPosition=center/U+posture*(Y*scale.y-Z*scale.x)*.73f/U;
        }
        void KinTick(float dt)
        {
            if(brood)
            {
                // Gather once at the opening, in the direction the rescuer
                // faced. The school stays here when the player backs away.
                if(hatch==0)
                {
                    firstLook=Here;
                    firstHeading=surfaceFrame;
                }
                hatch=Min(10,hatch+dt);
                for(int i=0;i<fry.Length;i++)
                {
                    float t=Max(0,hatch-i*.27f);
                    var fish=fry[i];
                    if(t<=0)continue;
                    if(!fish.gameObject.activeSelf)fish.gameObject.SetActive(true);
                    float a=Time.time*(.44f+i*.011f)+i*2.4f;
                    Vector3 habitat=i%2==0?new Vector3(-2.35f,1.64f,43.8f):new Vector3(2.32f,1.49f,38.7f);
                    var ring=new Vector3(1.07f*Cos(a),.51f*Sin(a*2)+.22f*(i%3),Sin(a)*1.19f);
                    float swim=Ease(1.92f,6.72f,t);
                    float lane=i==0?0:(i%2==0?-1:1)*(.18f+.13f*(i/2));
                    var arc=new Vector3(lane+.03f*Sin(a),.113f+.033f*Sin(a*3)+.046f*(i%3),.47f+.061f*i);
                    Vector3 near=firstLook+firstHeading*arc;
                    var gather=Vector3.Lerp(Nursery+Y*.51f,near,Ease(0,.68f,t));
                    fish.localPosition=Vector3.Lerp(gather,habitat+ring,swim)+Y*1.21f*Sin(swim*PI);
                    var gaze=firstHeading*Quaternion.Euler(-8,Atan2(lane,arc.z)*Rad2Deg,13*Sin(a*4));
                    fish.localRotation=Quaternion.Slerp(gaze,Quaternion.Euler(8*Cos(a),a*Rad2Deg,15*Sin(a)),swim);
                    fish.localScale=Vector3.one*(.29f+.052f*(i%3))*Ease(0,.61f,t);
                }
            }
            if(!witnessed)return;
            if(!passengerFry.gameObject.activeSelf)passengerFry.gameObject.SetActive(true);
            gratitude=Min(30,gratitude+dt);
            AnswerCrew();
            LittleSwimmer(dt);
            if(!brood || saved)return;
            saved=true;
            ReadField(11);
            Tell("Three families on the return manifest. No more specimen numbers.",8);
            sounds.Play(bay.moments[11],.64f,.8f);
        }
    }
}
#endif
