#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        static readonly Vector3 Berth=new(0,0,14.6f), Coil=new(-4,0,17), Brine=new(-6,0,22),
            Thermal=new(5.25f,0,24.65f), Aster=new(5.25f,3.79f,30.28f), Lock=new(0,0,32.8f),
            Nursery=new(0,0,43.74f), ReturnPort=new(0,0,40.5f);
        bool arriving=true;
        float arrivalTime,newGameHold;
        void OpenMeridian()
        {
            FindCheckpoint();
            LoadComfort();
            view.nearClipPlane=.046f;
            PositionTitle();
            if(loadOnArrival)
            {
                loadOnArrival=false;
                if(checkpoint!=null){EnterStation(true,true);RetryWindow();}
                else retryPurge=false;
            }
        }
        void PositionTitle()
        {
            if(Headset){XRTitle();return;}
            Vector3 p=new Vector3(.63f*Sin(arrivalTime*.091f),4.68f+.68f*Sin(arrivalTime*.14f),13.52f+.65f*Sin(arrivalTime*.1f));
            view.transform.position=p*U;
            view.transform.LookAt(new Vector3(0,6.07f,31.25f)*U);
            view.fieldOfView=60;
            view.cullingMask=~(1<<InteriorLayer);
        }
        bool Arrival(Keyboard k,float dt)
        {
            if(inPrelude || preludeRelease)
            {
                PlayPrelude(k,dt);
                return true;
            }
            MeridianTime(dt);
            if(!arriving)return false;
            arrivalTime+=dt;
            PositionTitle();
            var main=xrSoloLeft?xrLeft:xrRight;
            bool triggerTap=false;
            if(Headset && ComfortInput(main,out triggerTap))return true;
            bool resume=checkpoint!=null && (Headset?triggerTap || xrStart && main.trigger:k.cKey.isPressed);
            bool start=triggerTap || resume || (Headset?xrStart:k.enterKey.isPressed);
            bool lab=Headset?xrLab:k.lKey.isPressed;
            bool observe=Headset?xrObserve:k.oKey.isPressed;
            if(checkpoint!=null && !resume)
            {
                newGameHold=start?newGameHold+Time.unscaledDeltaTime:0;
                if(start && newGameHold<1.2f)return true;
            }
            if(!start && !lab && !observe)
            {
                if(SelectPrelude(k,dt))BeginPrelude();
                return true;
            }
            EnterStation(start && !signalProbe,resume && !signalProbe);
            return lab && !observe;
        }
        void EnterStation(bool start,bool resume=false)
        {
            arriving=false;
            if(Headset)Debug.Log($"[Comfort] playing snap={snapDegrees} reduced={reducedMotion}");
            if(start)
            {
                position=rest=Berth*U;
                firstPerson=true;
                Tell("Station Invaders   /   R-12 Lab",4);
                BeginCampaign(resume);
            }
            ResetEye();
            // UpdateView also polls the mouse wheel and V. A held control
            // must not flip the view while the prologue is being dismissed.
            if(preludeRelease && !Headset)UpdateEye(0);
            else UpdateView(0);
        }
        bool MeridianUI(float w,float h,GUIStyle body)
        {
            if(inPrelude)return true;
            if(preludeRelease)
            {
                GUI.Label(new Rect(0,h-54,w,32),"Release the controls to play",body);
                return true;
            }
            if(!arriving)return FieldUI(w,h,body);
            var title=new GUIStyle(body){fontSize=56,fontStyle=FontStyle.Bold};
            GUI.color=new Color(.009f,.045f,.077f,.87f);
            GUI.DrawTexture(new Rect(0,h-196,w,196),Texture2D.whiteTexture);
            GUI.color=ivory;
            GUI.Label(new Rect(0,h-188,w,28),"P R O P H É T I E      /      V E N U S      •      2 0 4 9",body);
            GUI.color=Color.white;
            GUI.Label(new Rect(0,h-167,w,78),"STATION INVADERS",title);
            GUI.Label(new Rect(0,h-88,w,32),"I   Prologue     /     Shift   Flatten     /     Click   Catch the ring     /     Enter   Skip",body);
            GUI.color=aqua;
            GUI.Label(new Rect(0,h-54,w,32),(checkpoint==null?"":"C   "+ContinueLabel+"     /     ")+(checkpoint==null?"ENTER   New Game":"Hold ENTER   Replace save")+"     /     L   Halden lab     /     O   Watch the crew",body);
            GUI.color=Color.white;
            return true;
        }
        Transform brineArm;
        Quaternion foldedArm;
        float heardCall=-1,listenWeight;

        Transform Familiar(string name,Vector3 p,string colour,int wings)
        {
            var t=MeridianKit.Child(kit.root,name);
            t.localPosition=p;
            string skin=wings==9?"lagoon":wings==6?"mallow":"honey";
            kit[skin].Orb(Vector3.zero,new Vector3(.198f,.177f,.173f),30,18);
            for(int s=-1;s<=1;s+=2)
            {
                var eye=new Vector3(.076f*s,.02f,-.153f);
                kit["night"].Orb(eye,new Vector3(.045f,.061f,.032f));
                kit["lamp"].Orb(eye+new Vector3(.01f,.029f,-.026f),.012f*Vector3.one);
                kit["bud"].Orb(new Vector3(.124f*s,-.04f,-.122f),new Vector3(.031f,.016f,.026f));
            }
            void Limb(int j,bool moves=false)
            {
                var r=Quaternion.AngleAxis(j*360f/wings,Y)*X;
                var basePoint=r*.11f-Y*.04f;
                var tip=r*(wings==6?.36f:.241f)+Y*(wings==6?.089f:-.193f);
                var joint=Vector3.Lerp(r*.11f,tip,.48f)-Y*.07f;
                if(moves)
                {
                    // The one front lobe pivots at the skin. Local Z runs down
                    // its length, so a reach never enlarges its luminous tip.
                    brineArm=MeridianKit.Child(t,"Brine's reaching arm");
                    foldedArm=Quaternion.LookRotation(tip-basePoint,Y);
                    brineArm.SetLocalPositionAndRotation(basePoint,foldedArm);
                    joint=Quaternion.Inverse(foldedArm)*(joint-basePoint);
                    tip=Quaternion.Inverse(foldedArm)*(tip-basePoint);
                    basePoint=Vector3.zero;
                }
                kit[skin].Tube(basePoint,joint,.052f,.042f);
                kit[skin].Tube(joint,tip,.043f,.013f);
                kit[colour].Orb(joint,Vector3.one*.035f);
                if(wings==6)kit["mallow"].Orb(r*.172f+Y*.082f,new Vector3(.055f,.103f,.055f));
                kit["sun"].Orb(tip,.022f*Vector3.one);
            }
            for(int j=0;j<wings;j++)
                if(wings!=9 || j!=2)Limb(j);
            kit["iris"].Arc(new Vector3(0,-.012f,-.175f),X*.022f,Y*.021f,.0048f,198,342,14);
            for(int i=0;i<9;i++)
            {
                var a=i*2.4f;
                kit[colour].Orb(new Vector3(.132f*Cos(a),.137f,.117f*Sin(a)),Vector3.one*(.01f+.004f*Sin(i)));
            }
            kit["gold"].Arc(Y*.148f,X*.129f,Z*.129f,.011f,0,360,24);
            kit.Bake(name,t);
            if(wings==9)
            {
                Limb(2,true);
                kit.Bake("Brine's hand",brineArm);
            }
            return t;
        }
        void BrineReply(float dt,ref Vector3 point,ref Quaternion turn,ref Vector3 size)
        {
            float cue=ReunionTime;
            bool active=cue>=0 && !haveBrine;
            if(active)heardCall=cue;
            else if(listenWeight<=0)return;
            // If the player leaves the berth early, let the pose settle back
            // without playing the rest of the answer.
            listenWeight=MoveTowards(listenWeight,active?1:0,dt*4);
            float a=heardCall;
            float beat=listenWeight*(1-Ease(3.52f,4.41f,a));
            float startle=Ease(.26f,.49f,a)-Ease(.49f,.79f,a);
            float second=Ease(.83f,1.08f,a)-Ease(1.08f,1.41f,a);
            float inhale=Ease(1.16f,1.49f,a)-Ease(1.49f,1.72f,a);
            float reply=Ease(1.46f,1.72f,a)-Ease(1.72f,2.29f,a);
            float lean=Ease(.26f,1.32f,a)*beat;
            float reach=(Ease(1.64f,2.15f,a)-Ease(2.43f,3.27f,a))*beat;
            // Clear Noor's silhouette from the low viewpoint at the berth.
            point+=(X*.72f+Z*.22f)*lean+Y*(.115f*lean+beat*(.13f*startle+.19f*second-.1f*inhale+.18f*reply));
            float stretch=1+beat*(.13f*startle+.16f*second-.25f*inhale+.26f*reply);
            size=Vector3.Scale(size,new Vector3(1/Sqrt(stretch),stretch,1/Sqrt(stretch)));
            var source=Vector3.Lerp(bay.samples[1].position/U,Coil,Ease(1.23f,1.93f,a));
            // A familiar faces local -Z, its arm points along local +Z.
            var attentive=Quaternion.LookRotation(point-source,Y)*Quaternion.Euler(0,0,11*startle-13*second+16*reach);
            turn=Quaternion.Slerp(turn,attentive,Ease(.27f,.76f,a)*beat);
            var direction=Quaternion.Inverse(turn)*(Coil-point);
            brineArm.localRotation=Quaternion.Slerp(foldedArm,Quaternion.LookRotation(direction,Y),reach);
            brineArm.localScale=new Vector3(1-.21f*reach,1-.21f*reach,1+1.28f*reach);
        }
        void LifeForms()
        {
            seed=Familiar("Brine",Brine+Y,"ice",9);
            glider=Familiar("Aster",Aster+Y,"violet",6);
            MakeKin();
            buoy=YoungGel(kit.root,"Bud",Nursery+Y,.18f);
            PrepQuest();
        }
        void MeridianTime(float dt)
        {
            float t=Time.time;
            KinTick(dt);
            FlySurvey(t);
            wheel.localRotation=Quaternion.AngleAxis(-t*1.47f,Z);
            aurora.SetFloat("_Orbit",elapsed/DayLength);
            aurora.SetFloat("_Day",shift==2?.06f:shift==1?.67f:1);
            void Escort(Transform friend,Vector3 home,bool free,float side,float rate)
            {
                var point=home+Y*(1+.1f*Sin(t*rate));
                if(free)
                {
                    float dir=side<0?-1:1;
                    Vector3 wing=new Vector3(.128f*dir,.11f+.04f*Sin(t*2+side),-.16f);
                    point=Here+surfaceFrame*wing;
                    if(!opened && Close(Lock,2))point=Lock+new Vector3(side*.56f,.84f+.16f*Sin(t*3),.51f);
                }
                float size=free && (point-Here).magnitude<.5f?.18f:1;
                var scale=new Vector3(size,size*(1+.078f*Sin(t*rate)),size);
                var rotation=Quaternion.Euler(0,14*Sin(t*.85f+side),7*Sin(t*rate));
                if(friend==seed)BrineReply(dt,ref point,ref rotation,ref scale);
                float response=friend==seed?listenWeight:0;
                friend.localPosition=Vector3.Lerp(friend.localPosition,point,1-Exp(-dt*Lerp(free?5:3,15,response)));
                friend.localScale=Vector3.Lerp(friend.localScale,scale,1-Exp(-dt*Lerp(7,16,response)));
                friend.localRotation=rotation;
            }
            Escort(seed,Brine,haveBrine,-1,2.1f);
            Escort(glider,Aster,haveAster,1,2.6f);
            buoy.localPosition=Nursery+Y*(1+.12f*Sin(1.7f*t));
        }
    }
}
#endif
