#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // A pair of distant calls, answered by the animal at the salt contacts.
        // Time starts with the first free step. Never take control of the eye.
        internal float ReunionTime {get; private set;} = -1;
        bool heardAtIntake;
        Transform signalBed;
        Material resonance;
        AudioSource fromIntake, brineVoice, saltPing;
        bool WatchingBrine=>ReunionTime>=0 && !Expired && safe && !hunting && !flying &&
            !left.held && !right.held && !Fasten && !listening && !xrHelp && !xrBook && !xrGuiding &&
            Time.unscaledTime>=xrGuideUntil && Time.time>=diaryUntil && (!showWords || Time.time>=captionUntil);

        void MakeResonance()
        {
            if(signalBed)return;
            var dots=new MeridianMesh();
            var notes=new List<Vector4>();
            // One additive batch. A bead stores its arrival time, duration,
            // colour and strength in the second UV channel. No particle update.
            void Dot(Vector3 p,float r,float time,float width,float blue,float gain)
            {
                dots.Quad(p-X*r-Y*r,p+X*r-Y*r,p+X*r+Y*r,p-X*r+Y*r);
                var note=new Vector4(time,width,blue,gain);
                for(int k=0;k<4;k++)notes.Add(note);
            }
            var start=Berth+Z*.87f+Y*.028f;
            var ear=Brine+new Vector3(.72f,1.25f,.46f);
            var salt=Coil+Y*.83f+Z*.37f;
            for(int i=0;i<96;i++)
            {
                float u=i/96f,a=2*PI*u;
                var radial=Cos(a)*X+Sin(a)*Z;
                Dot(Berth+.9f*radial+Y*.015f,.053f,.23f+.11f*radial.z,.18f,0,.57f);
                // At a glue's eye height, the coil is just outside the left
                // edge of a level headset view. Its reflection passes through
                // the same boarding ring the child lit up a few seconds ago.
                Dot(Berth+.9f*radial+Y*.021f,.067f,3.54f+.25f*radial.x,.23f,1,.79f);
                var turn=X*Cos(a)+Y*Sin(a);
                Dot(ear+turn*.44f,.23f,1.71f+.15f*(1-Cos(a)),.21f,1,.69f);
                Dot(salt+turn*.75f,.195f,3.38f+.26f*(1-Cos(a)),.34f,1,.78f);
            }
            // The coil sits to the left of a level gaze. The last glints
            // trace its footing for a player too low to see the whole arch.
            for(int i=0;i<60;i++)
            {
                float a=PI*(i/59f-.45f);
                Dot(Coil+Y*.049f+.89f*(X*Cos(a)+Z*Sin(a)),.143f,3.54f+.26f*Cos(a),.34f,1,.66f);
            }
            // The first wake swerves around the gardener's feet and climbs
            // from the deck. The return wave curls over the wet conductor.
            for(int i=0;i<=84;i++)
            {
                float u=i/84f,arc=Sin(PI*u);
                var p=Vector3.Lerp(start,ear+X*.33f,u)+arc*(X*1.34f+Y*(.22f+.24f*Sin(PI*2*u)));
                float radius=.043f+.19f*u;
                Dot(p,radius,.35f+.87f*u,.128f,0,1.46f);
                Dot(p+Y*arc*.13f*Sin(5*PI*u),radius*.46f,.41f+.87f*u,.15f,0,1.84f);
                var q=Vector3.Lerp(ear,salt,u)+arc*(X*2.98f-Y*.75f-Z*1.5f);
                Dot(q,.124f,2.19f+1.23f*u,.24f,1,1.13f);
                Dot(q+Y*arc*.14f*Sin(4*PI*u),.074f,2.34f+1.37f*u,.28f,1,1.36f);
            }
            Dot(ear,.92f,1.72f,.31f,1,1.06f);
            Dot(salt,1.32f,3.49f,.51f,1,1.9f);
            resonance=kit.Own(new Material(Resources.Load<Shader>("Meridian/Signal")));
            signalBed=kit.Mount(kit.root,"Salt bridge",dots,resonance);
            signalBed.GetComponent<MeshFilter>().sharedMesh.SetUVs(1,notes);
            signalBed.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            AudioSource Voice(Vector3 p)
            {
                var point=MeridianKit.Child(signalBed,"Echo");
                point.localPosition=p;
                return LocalSound(point);
            }
            fromIntake=Voice(Berth-Z*3+Y*2);
            brineVoice=Voice(ear);
            saltPing=Voice(salt);
            signalBed.gameObject.SetActive(false);
        }

        void SilenceReunion()
        {
            heardAtIntake=false;
            ReunionTime=-1;
            if(signalBed)signalBed.gameObject.SetActive(false);
        }

        void HearReunion(float dt)
        {
            if(!heardAtIntake)return;
            float before=Max(0,ReunionTime);
            float now=before+dt;
            if(now>=4.5f || !Close(Berth,2) || charge>0 || haveBrine)
            {
                SilenceReunion();
                return;
            }
            if(ReunionTime<0)signalBed.gameObject.SetActive(true);
            ReunionTime=now;
            resonance.SetFloat("_Age",now);
            void Note(float time,AudioSource source,AudioClip clip,float pitch,float gain)
            {
                if(before>=time || now<time)return;
                source.pitch=pitch;
                source.PlayOneShot(clip,gain);
            }
            Note(.25f,fromIntake,bay.moments[11],1.31f,.38f);
            Note(.82f,fromIntake,bay.moments[11],1.31f,.46f);
            Note(1.65f,brineVoice,bay.moments[11],.79f,.63f);
            Note(3.45f,saltPing,sounds.grip,1.44f,.19f);
        }
    }
}
#endif
