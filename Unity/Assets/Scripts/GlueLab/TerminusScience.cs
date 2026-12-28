#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Mara favours the approved cycle. Soo-jin wants a second measurement.
        // Nothing here grants an answer, freezes the clock or blocks a page.
        bool Review => !witnessed && call<=0 && shift==0 &&
                       (Day==1 ? Board<25 : Day==2 ? Board>=105 && Board<139 : Board<95);
        string Duty(int i,string id)
        {
            if(i==1 && overrideTime>0) return "POI_RacksBromo";
            if(i==2 && (witnessed || call>0)) return "POI_LaboHalden";
            if(i==0 && (Review || witnessed)) return "POI_Ronde_Labo";
            if(i==Mara && ((Day==2 && Board<105) || Board>=52 && Board<101)) return "POI_Ronde_Serre";
            if(i==Mara && Day!=3 && Board>=158 && Board<222) return "B manifold";
            if(i==Idris && Board>=175 && Board<214) return "B seal";
            if(i==0 && Day==3 && Board>=140 && Board<240) return "POI_LaboHalden";
            if(i==2 && Day==3 && shift==1 && Board<350) return "POI_LaboHalden_R12";
            return id;
        }
        Vector3 StationPoint(int i,string id)
        {
            if(id=="B manifold")return new Vector3(1.6f,0,4.05f);
            if(id=="B seal")return new Vector3(2.76f,0,4.19f);
            var point=ports[id];
            if(i==Mara && id=="POI_Ronde_Serre")point.x+=.85f;
            if(i==0 && id=="POI_Ronde_Labo") point.z+=1.05f;
            return point;
        }

        readonly Transform[,] young=new Transform[2,2];
        readonly Light[] pulseLamps=new Light[2];
        readonly float[] replyAt={-10,-10};
        void InitInstruments()
        {
            for(int i=0;i<2;i++)
            {
                var sample=bay.samples[i];
                young[i,0]=FitCulture(sample,"Slide",1);
                young[i,1]=FitCulture(sample,"Projection",7.4f);
                var lamp=pulseLamps[i]=new GameObject("Pulse").AddComponent<Light>();
                lamp.transform.SetParent(sample,false);
                lamp.transform.localPosition=new Vector3(.025f,.08f,-.058f);
                lamp.color=new Color(.28f,1,.73f);
                lamp.range=.93f*U;
                lamp.intensity=0;
            }
        }
        void Breathe(int i)
        {
            float t=Time.time-replyAt[i];
            float cycle=t<2?t:Mathf.Repeat(t,3.4f);
            float Envelope(float onset)=>Mathf.Exp(-Mathf.Pow((cycle-onset)/.12f,2));
            float amount=Envelope(.21f)+(i==1?Envelope(.75f):0);
            pulseLamps[i].intensity=(.006f+amount*(t<2?.32f:.05f))*U*U;
            float stretch=1+.04f*Mathf.Sin(Time.time*3+i)+.18f*amount;
            float radial=1/Mathf.Sqrt(stretch);
            for(int k=0;k<2;k++)young[i,k].localScale=new Vector3(radial,stretch,radial);
        }
    }
}
#endif
