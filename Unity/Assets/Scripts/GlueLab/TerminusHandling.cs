#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using UnityEngine.InputSystem;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        Vector3 ReturnSocket=>BenchPoint(-.28f,0,-.34f);
        bool ReturnEquipment()
        {
            if(!OnFloor || !Close(ReturnSocket,.145f))return false;
            for(int i=0;i<assemblies.Length;i++)
            {
                disturbed[i]=-10;
                ResetPropGroup(i);
            }
            sounds.Play(sounds.chirp,.32f,1.34f);
            return true;
        }

        bool Handling=>left.load || right.load;
        Rigidbody footing;
        Vector3 foothold,footPosition;
        readonly float[] disturbed={-10,-10,-10,-10,-10};
        int listener=-1;
        Vector3 clatter;
        float listenUntil,ringAt=-10;
        Transform soundWave;
        AudioClip[] knocks;

        // Short, inharmonic contact transients. The body controls both pitch
        // and decay. A hard tool strike travels farther than a soft cable tap.
        AudioClip Knock(float hz,float decay)
        {
            const int rate=24000;
            var data=new float[(int)(rate*decay*5)];
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate,a=t*hz*2*Mathf.PI;
                data[i]=Mathf.Exp(-t/decay)*(.49f*Mathf.Sin(a)+.29f*Mathf.Sin(2.71f*a)+
                    .2f*Mathf.Sin(5.19f*a)*Mathf.Exp(-t*87));
            }
            var sound=kit.Own(AudioClip.Create("Contact",data.Length,1,rate,false));
            sound.SetData(data,0);
            return sound;
        }

        void InitHandling()
        {
            knocks=new[]{Knock(122,.031f),Knock(823,.11f),Knock(248,.025f),Knock(484,.085f),Knock(1351,.126f)};
            soundWave=kit.Beacon(bay.transform,"Impact rings",false);
            soundWave.GetComponent<Renderer>().sharedMaterial=stationInk;
            soundWave.gameObject.SetActive(false);
        }

        internal void Strike(int index,Vector3 point,float speed)
        {
            int group=propGroups[index];
            if(arriving || pauseOpen || Expired || elapsed-disturbed[group]>3 || elapsed-ringAt<.22f)return;
            float energy=.5f*props[index].mass*Mathf.Pow(speed/U,2);
            if(energy<.00009f)return;
            var source=propSounds[index];
            float strength=Mathf.Clamp01(Mathf.Sqrt(energy/.012f));
            source.PlayOneShot(knocks[group],.18f+.69f*strength);
            if(listener>=0 || energy<.00055f)return;
            ringAt=elapsed;
            clatter=point/U;
            float best=3+strength*13;
            for(int i=0;i<3;i++)
            {
                if(i==electrician || i==mechanic || i==heatResponder || i==responder || !CanReceive(i) || CheckingComp(i))continue;
                float d=Vector3.Distance(bay.crew[i].localPosition,clatter);
                if(d>=best)continue;
                best=d;
                listener=i;
            }
            if(listener>=0)listenUntil=elapsed+policy.investigateSeconds;
        }

        void ListenForImpact()
        {
            if(listener>=0 && (elapsed>=listenUntil || !CanReceive(listener)))listener=-1;
            float age=elapsed-ringAt;
            bool show=age>=0 && age<1.24f;
            if(soundWave.gameObject.activeSelf!=show)soundWave.gameObject.SetActive(show);
            if(!show)return;
            soundWave.localPosition=clatter+Y*.009f;
            float size=.047f+.27f*Mathf.Repeat(age/.62f,1);
            soundWave.localScale=new Vector3(size,.09f,size);
        }

        void ReleaseProps()
        {
            void Drop(Arm a)
            {
                if(!a.load)return;
                a.load=null;
                a.held=false;
                a.locked=true;
                a.strain=a.spread=0;
            }
            Drop(left);
            Drop(right);
            footing=null;
        }

        void GripProp(Arm a,Vector3 point)
        {
            if(carrying || wrap>0 || Vector3.Distance(point,position)>.39f*U)return;
            var b=LabHabitat.Touch(point,.009f*U);
            if(!b || b==footing)return;
            UnseatContact(propGroups[props.IndexOf(b)]);
            a.load=b;
            a.grip=b.transform.InverseTransformPoint(point);
            a.goal=point;
            a.gripHeight=Vector3.Dot(point-position,Normal);
            b.WakeUp();
        }

        void MoveGrip(Arm a,Vector3 cursor)
        {
            var anchor=a.load.transform.TransformPoint(a.grip);
            if((anchor-position).sqrMagnitude>.57f*.57f*U*U)
            {
                a.held=false;a.locked=true;a.load=null;
                return;
            }
            // A trigger drags at the original reach. Use raises the contact
            // point while the stick still drives the gel, including backwards.
            var direction=Vector3.ProjectOnPlane(cursor-position,Normal);
            if(direction.sqrMagnitude<.001f)direction=surfaceFrame*Z;
            bool lift=Headset?xrUse:Keyboard.current.qKey.isPressed;
            float reach=Mathf.Clamp(a.restLength,.075f*U,.36f*U);
            a.goal=position+direction.normalized*reach+Normal*(a.gripHeight+(lift?.205f*U:0));
            a.anchor=anchor;
            a.normal=LabHabitat.Normal(anchor);
            a.strain=Mathf.Clamp01(Vector3.Distance(anchor,a.goal)/(.2f*U));
        }

        void PullProp(Arm a)
        {
            if(!a.held || !a.load)return;
            var body=a.load;
            var at=body.transform.TransformPoint(a.grip);
            disturbed[propGroups[props.IndexOf(body)]]=elapsed;
            float stiffness=Mathf.Min(130,18/body.mass);
            var force=body.mass*((a.goal-at)*stiffness-body.GetPointVelocity(at)*8);
            // A fixed tendon force budget gives heavy objects more lag. Limit
            // acceleration separately for the individual lightweight links.
            body.AddForceAtPosition(Vector3.ClampMagnitude(force,Mathf.Min(13,body.mass*125)),at);
        }

        void FixedUpdate()
        {
            if(!looseRoot || pauseOpen || Expired)return;
            foreach(var body in props)
                if(!body.IsSleeping())body.AddForce(-Y*19,ForceMode.Acceleration);
            PullProp(left);
            PullProp(right);
        }

        void CarryOnSurface()
        {
            if(!footing || flying || disguised || Fasten || shuttle || carrier>=0)return;
            var next=footing.transform.TransformPoint(foothold);
            var delta=next-footPosition;
            if(delta.sqrMagnitude<.09f*U*U)position+=delta;
            else footing=null;
        }

        void TrackFooting()
        {
            footing=flying || arriving || disguised || Fasten || shuttle?null:LabHabitat.Touch(position,.004f*U);
            if(!footing)return;
            footPosition=position;
            foothold=footing.transform.InverseTransformPoint(position);
        }
    }
}
#endif
