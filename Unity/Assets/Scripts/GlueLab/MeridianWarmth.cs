#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using StationInvaders.BioRefuge;
using static UnityEngine.Mathf;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        readonly BioRefugeSource[] walkers=new BioRefugeSource[4];
        readonly Vector3[] lastChest=new Vector3[4];
        Vector3 toEscort,fieldDirection;
        Vector3 gardenRest,habitatRest;
        float warmthBloom,nextRelief,fieldStrength;
        bool walkingShelter;
        static readonly int LifeFlow=Shader.PropertyToID("_LifeFlow");

        void RememberCrew()
        {
            for(int i=0;i<walkers.Length;i++)
            {
                var actor=i<3?bay.crew[i]:gardener;
                walkers[i]=actor.GetComponentInChildren<BioRefugeSource>(true);
                if(walkers[i])lastChest[i]=walkers[i].Center/U;
            }
            gardenRest=Berth*U;
            habitatRest=bay.launch.position;
        }

        void ListenForLife(BioRefugeSample sample,float dt,bool waiting)
        {
            float best=float.PositiveInfinity;
            walkingShelter=false;
            for(int i=0;i<walkers.Length;i++)
            {
                var chest=walkers[i];
                if(!chest)continue;
                Vector3 now=chest.Center/U;
                var delta=now-lastChest[i];
                lastChest[i]=now;
                if(dt<=0 || !safe || waiting || flying || shuttle || disguised || carrier>=0 ||
                    !chest.isActiveAndEnabled || !chest.RefugeActive || (i<3 && sleeping[i]))continue;
                Vector3 offset=now-Here;
                float d=offset.sqrMagnitude;
                if(d>=best || d*U*U>chest.Radius*chest.Radius || delta.sqrMagnitude<.00000001f)continue;
                if(!LabHabitat.Visible(chest.Center,position+Normal*(.037f*U)))continue;
                walkingShelter=true;
                toEscort=Vector3.ProjectOnPlane(offset,Y);
                best=d;
            }

            // A soft wash comes back through the membrane on reaching actual
            // tissue. The pulse is a response to cold, not a constant vibration.
            bool returning=safe && cold>=4f && !shuttle && !waiting && !disguised && !listening;
            warmthBloom=MoveTowards(warmthBloom,0,dt*.85f);
            if(returning && Time.time>=nextRelief)
            {
                nextRelief=Time.time+7;
                warmthBloom=1;
                if(!witnessed && !XRSinging)sounds.Play(sounds.rise,.115f,1.07f);
                if(Headset && !left.held && !right.held)
                {
                    xrLeft.Pulse(.17f);
                    xrRight.Pulse(.17f);
                }
            }
            var toward=walkingShelter?toEscort:(sample.nearestCenter-position)/U;
            float amount=walkingShelter?.67f:(!safe && sample.nearest?Ease(1.5f,6,cold)*.55f:0);
            float pull=1-Exp(-dt*5);
            fieldDirection=Vector3.Lerp(fieldDirection,toward.normalized,pull);
            fieldStrength=Lerp(fieldStrength,shuttle || disguised?0:amount,pull);
        }

        void PaintWarmth(float time)
        {
            // Object-space material parameter, resolved against a world normal.
            // Both eyes see the same patch. Nothing is parented to the camera.
            float shimmer=.78f+.22f*Sin(time*4.1f);
            Vector3 flow=fieldDirection*(fieldStrength*shimmer);
            skin.SetVector(LifeFlow,new Vector4(flow.x,flow.y,flow.z,warmthBloom));
        }

        void RememberRefuge(BioRefugeSample warmth)
        {
            rest=position;
            // A human can leave before a retry. Keep a fixed backup for each
            // deck, including when a crew member walked over a planter.
            if(warmth.nearest && warmth.nearest.Kind==BioRefugeKind.Human)
            {
                var sources=BioRefugeSource.ActiveSources;
                for(int j=0;j<sources.Count;j++)
                {
                    var s=sources[j];
                    if(!s || s.Kind==BioRefugeKind.Human || !s.Contains(position))continue;
                    if(GardenSide)gardenRest=position;else habitatRest=position;
                    return;
                }
                return;
            }
            if(GardenSide)gardenRest=position;else habitatRest=position;
        }

        Vector3 LivingPerch()
        {
            if(!Quarantined(rest/U) && (rest.z>12*U)==GardenSide && BioRefugeField.IsInsideRefuge(rest))return rest;
            Vector3 backup=GardenSide?gardenRest:habitatRest;
            return OpenRefuge(backup);
        }
    }
}
#endif
