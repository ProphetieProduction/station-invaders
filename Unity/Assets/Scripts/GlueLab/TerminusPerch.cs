#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.InputSystem;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // A passenger on Pip still has a body. Keep both hands and the eye with it.
        bool oHeld, zHeld, yHeld, iHeld, muteFeed;
        bool listening, requested, showWords=true;
        float transit, framing, lens;
        Vector3 pickup;
        Quaternion departure;
        int portrait=-1;
        bool AtDock => !flying && !carrying && wrap<=0 && carrier<0 && OnFloor && Near(bay.launch,.56f);
        bool UnderRoof => !GardenSide && !flying && Normal.y<-.92f && Here.y>3;
        bool Fasten => transit>0 || requested;
        Vector3 Dock => pickup+Vector3.up*.238f;

        void EndPerch()
        {
            listening=requested=false;
            portrait=-1;
            transit=framing=lens=0;
        }
        void PerchInput(Keyboard key,Mouse mouse)
        {
            bool observe=Headset?xrObserve:key.oKey.isPressed;
            bool toggle=observe && !oHeld;
            if(!Headset && key.yKey.isPressed && !yHeld) showWords=!showWords;
            if(!Headset && listening && key.zKey.isPressed && !zHeld)
            {
                do portrait=(portrait+2)%4-1;
                while(portrait>=0 && sleeping[portrait]);
            }
            if(!Headset)
            {
                if(listening && key.iKey.isPressed && !iHeld)muteFeed=!muteFeed;
                iHeld=key.iKey.isPressed;zHeld=key.zKey.isPressed;yHeld=key.yKey.isPressed;
            }
            oHeld=observe;
            if(toggle)
            {
                if(UnderRoof) {listening=!listening;portrait=-1;}
                else if(AtDock && !disguised && !Fasten && !Expired)
                {
                    pickup=Here;
                    departure=surfaceFrame;
                    requested=true;
                    firstPerson=true;
                    Tell("Pip   /   Ride to the algae beds",3);
                }
            }
            bool move=Headset?xrMove.sqrMagnitude>.01f || xrJump || xrGrabRight || xrGrabLeft:key.aKey.isPressed || key.dKey.isPressed || key.wKey.isPressed || key.sKey.isPressed ||
                key.spaceKey.isPressed || key.vKey.isPressed || mouse.leftButton.isPressed || mouse.rightButton.isPressed ||
                mouse.middleButton.isPressed || key.leftArrowKey.isPressed || key.rightArrowKey.isPressed || mouse.scroll.y.ReadValue()!=0;
            if(move || carrier>=0 || Expired || !UnderRoof) {listening=false;portrait=-1;}
            if(requested && (move || !AtDock || disguised || Expired)) requested=false;
        }

        bool Ride(float dt)
        {
            if(requested && (bay.pip.localPosition-Dock).magnitude<.025f)
            {
                requested=false;
                transit=.001f;
                flying=true;
                velocity=Vector3.zero;
                left.held=right.held=false;
                left.spread=right.spread=tension=aimYaw=motion=0;
                pipVoice.PlayOneShot(bay.moments[6],.17f);
            }
            if(transit<=0)return false;
            // Clear the rear galleries before climbing. Cross the arch under its lower edge.
            float t=transit+=dt;
            Vector3 top=bay.canopy.localPosition;
            Vector3 landing=new Vector3(0,11.1f,top.z);
            Vector3 approach=new Vector3(0,.85f,-8.77f);
            Vector3 high=new Vector3(0,11.1f,-8.77f);
            Vector3 p=t<2.2f?Vector3.Lerp(pickup,approach,Ease(0,2.2f,t)):
                t<8?Vector3.Lerp(approach,high,Ease(2.2f,8,t)):
                t<12?Vector3.Lerp(high,landing,Ease(8,12,t)):Vector3.Lerp(landing,top,Ease(12,13.6f,t));
            // Pip rolls the passenger around its rim to the top of the orb.
            surfaceFrame=Quaternion.AngleAxis(180*Ease(8,11.8f,t),Vector3.right)*
                         Quaternion.Slerp(departure,Quaternion.identity,Ease(0,5,t));
            bay.pip.localPosition=p+Normal*.238f;
            var delta=p*U-position;
            position+=delta;
            eyePosition+=delta;
            left.tip+=delta;
            right.tip+=delta;
            if(t>=13.6f)
            {
                transit=0;
                flying=false;
                stickTime=.22f;
                impactFrame=surfaceFrame;
                listening=true;
                sounds.Play(sounds.grip,.4f);
                until=0;
            }
            return true;
        }
        void FramePerch(float dt,ref Quaternion gaze,ref float fov)
        {
            // Keep the eye at the glue. Only rotate the neck and change the field of view.
            framing=Mathf.MoveTowards(framing,listening || transit>7?1:0,dt*.78f);
            lens=Mathf.MoveTowards(lens,portrait>=0?1:0,dt*.82f);
            TrackCourier(dt,ref gaze,ref fov);
            if(framing<=0)return;
            Vector3 centre=new Vector3(0,0,-1.5f)*U;
            if(portrait>=0 && sleeping[portrait])portrait=-1;
            if(portrait>=0) centre=Vector3.Lerp(centre,bay.crew[portrait].position+Vector3.up*(U*1.07f),Ease(0,1,lens));
            Vector3 axis=centre-eyePosition;
            if(axis.sqrMagnitude<.01f) return;
            Quaternion overhead=Quaternion.LookRotation(axis,Vector3.left);
            float blend=Ease(0,1,framing);
            gaze=Quaternion.Slerp(gaze,overhead,blend);
            fov=Mathf.Lerp(fov,Mathf.Lerp(64,22,Ease(0,1,lens)),blend);
        }

        // Local security feeds on the return duct. They never steer the player's eye.
        Camera relay;
        RenderTexture monitor;
        string channel;
        float link, refresh;
        void UpdateRelay()
        {
            channel=null;
            if(!listening || portrait>=0 || muteFeed || Expired || witnessed || call>0 || Keyboard.current==null ||
               Keyboard.current.tKey.isPressed || Keyboard.current.mKey.isPressed || Keyboard.current.f1Key.isPressed)return;
            float time=Board;
            void Feed(string title,float start,float stop,Vector3 eye,Vector3 mark,float fov)
            {
                if(time<start || time>=stop)return;
                channel=title;
                link=Ease(start,start+.85f,time)*(1-Ease(stop-.85f,stop,time));
                if(!relay)
                {
                    relay=new GameObject("Service camera").AddComponent<Camera>();
                    relay.CopyFrom(view);
                    relay.enabled=false;
                    monitor=new RenderTexture(640,360,24);
                    relay.targetTexture=monitor;
                    relay.aspect=16f/9;
                }
                if(Time.time<refresh)return;
                relay.transform.position=eye*U;
                relay.transform.LookAt(mark*U);
                relay.fieldOfView=fov;
                relay.Render();
                refresh=Time.time+1/20f;
            }
            if(Day!=3)Feed("BROMO",62,102,new Vector3(-.85f,1.92f,8.12f),new Vector3(-3.1f,1.23f,6.68f),48);
            Feed("R-12",157,186,new Vector3(-2.44f,10.08f,-7.92f),new Vector3(-4.39f,9.35f,-6.75f),54);
            if(Day!=3)Feed("B   /   AIRLOCK",189,213,new Vector3(2.15f,1.79f,1.93f),new Vector3(2.15f,1.27f,4.15f),55);
            if(workout)Feed("TRAINING",274,296,new Vector3(4.07f,2.02f,-3.53f),new Vector3(4.97f,1.32f,-6),54);
            Feed("GALLEY",301,332,new Vector3(-1,1.76f,-2.45f),new Vector3(-2.87f,.99f,-.8f),60);
            if(NearTable(Idris))Feed("MESS",367,391,new Vector3(-5.38f,2.23f,-.65f),new Vector3(-3.4f,1.12f,-.67f),68);
            if(deals>0)Feed("MESS",395,446,new Vector3(-5.04f,2.79f,-1.08f),new Vector3(-3.48f,1.03f,-.68f),63);
            Feed("NIGHT WATCH",526,555,new Vector3(-2.39f,1.84f,3.9f),new Vector3(-4.12f,1.26f,1.73f),50);
            Feed("ISOLATION",592,613,new Vector3(3.81f,1.35f,6.41f),new Vector3(5,.71f,7.72f),48);
        }
        void ShowRelay(float w,float h)
        {
            if(channel==null || !monitor)return;
            float width=Mathf.Min(378,w*.30f), height=width*9/16;
            float x=w-width-20, y=h-height-100;
            GUI.color=new Color(.032f,.085f,.11f,.92f*link);
            GUI.DrawTexture(new Rect(x-2,y-28,width+4,height+30),Texture2D.whiteTexture);
            GUI.color=new Color(.62f,1,.91f,link);
            GUI.DrawTexture(new Rect(x+4,y-27,27,27),Stamp(Mark.Orbit));
            GUI.color=new Color(1,1,1,link);
            GUI.DrawTexture(new Rect(x,y,width,height),monitor);
            GUI.color=Color.white;
        }

        void EndRelay()
        {
            if(relay) {relay.targetTexture=null; Destroy(relay.gameObject);}
            if(monitor){monitor.Release(); Destroy(monitor);}
        }
    }
}
#endif
