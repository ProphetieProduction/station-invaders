#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using static UnityEngine.Mathf;
using ReplyPhase=StationInvaders.Lab.MeridianCall.Part;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        readonly MeridianCall little=new MeridianCall();
        float littleLift,littlePulse,joinTime;
        bool littleJoins;
        int littleVoice;

        bool ByChild=>saved && gratitude>=25.2f && !flying && !listening && carrier<0 && Near(bay.reader,.85f);
        bool PlayingCall=>ByChild && little.Active;
        string Invitation()
        {
            string use=Headset?UseLabel:"Q";
            string keys=Headset?(xrSolo?"Trigger low   Grip high":"Left low   Right high"):"J low   K high";
            switch(little.Phase)
            {
                case ReplyPhase.Teach:return "Teach a call   "+little.Index+"/3     "+keys;
                case ReplyPhase.Echo:return "The young one echoes you"+VoiceCue;
                case ReplyPhase.Ask:return "Listen for the change"+VoiceCue;
                case ReplyPhase.Answer:return "Answer   "+little.Index+"/3   "+keys+"   "+use+" replay";
                case ReplyPhase.Again:return "The little one tries again";
                case ReplyPhase.Together:return "Two voices, one call"+VoiceCue;
                default:return littleJoins?use+"   Play again   /   The little one will follow":
                    "All three families are safe     /     "+use+"   Teach a call";
            }
        }
        string VoiceCue=>Time.time-little.At<.32f?(littleVoice==1?"     •   Low":"     •   High"):"";

        void PlayWithChild(bool use,int tap)
        {
            if(!ByChild)return;
            ReplyPhase before=little.Phase;
            little.Advance(Time.time,use,tap);
            if(!little.Active)
            {
                if(before==ReplyPhase.Together)
                {
                    if(!littleJoins)
                    {
                        joinTime=Time.time;
                        Speak(Soo,1);
                        Caption(Soo,"~",4.6f);
                        Award(13);
                    }
                    littleJoins=true;
                }
                return;
            }
            if(little.Sound==0)return;
            bool player=before==ReplyPhase.Answer || before==ReplyPhase.Teach;
            bool pair=before==ReplyPhase.Together;
            littleVoice=little.Sound;
            bool high=littleVoice==2;
            if(player || pair)
            {
                sounds.Play(sounds.grip,.43f,high?1.36f:.82f);
                pulse=.32f;
            }
            if(!player)
            {
                littlePulse=1;
                sounds.Play(bay.moments[11],.41f,high?1.31f:.79f);
                if(Headset)
                {
                    if(xrSolo)(xrSoloLeft?xrLeft:xrRight).Pulse(high?.27f:.14f);
                    else (high?xrRight:xrLeft).Pulse(.22f);
                }
            }
        }

        void LittleSwimmer(float dt)
        {
            if(!ByChild && little.Active)little.Leave();
            littleLift=MoveTowards(littleLift,PlayingCall?1:0,dt*1.6f);
            littlePulse=MoveTowards(littlePulse,0,dt*3.4f);
            var plate=bay.reader.position/U;
            var path=new Vector3(.21f*Sin(Time.time),.22f+.06f*Cos(Time.time*1.6f),.27f+.16f*Cos(Time.time));
            Vector3 guest=Here-plate;guest.y=0;
            var toward=guest.sqrMagnitude>.001f?guest.normalized:Vector3.back;
            var side=Vector3.Cross(Y,toward);
            float note=littleVoice==2?1:-1;
            float glow=Sin(littlePulse*PI);
            Vector3 perch=plate+path*Ease(0,2,gratitude);
            float scale=.54f*Ease(0,1,gratitude);
            var rotation=Quaternion.Euler(0,34*Sin(Time.time),9*Cos(Time.time));
            if(littleJoins)
            {
                float settle=Ease(0,1.6f,Time.time-joinTime);
                perch=Vector3.Lerp(perch,Here+surfaceFrame*new Vector3(.079f,.068f+.013f*Sin(Time.time*3),.141f),settle);
                scale=Lerp(scale,.121f,settle);
                rotation=Quaternion.Slerp(rotation,surfaceFrame,settle);
            }
            Vector3 ask=plate+Y*(.127f+.057f*note*glow+.014f*Sin(Time.time*3))-
                toward*.13f+side*(.056f*note*glow+.045f*Sin(Time.time*1.5f));
            var face=Quaternion.LookRotation(-toward,Y)*Quaternion.Euler(-11-12*glow,0,8*note*glow);
            float w=SmoothStep(0,1,littleLift);
            passengerFry.localPosition=Vector3.Lerp(perch,ask,w);
            passengerFry.localRotation=Quaternion.Slerp(rotation,face,w);
            passengerFry.localScale=new Vector3(1-.13f*glow,1+.27f*glow,1-.13f*glow)*Lerp(scale,.38f,w);
        }
    }
}
#endif
