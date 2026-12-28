#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.IO;
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        [System.Serializable]
        sealed class Checkpoint
        {
            public int version, sequence, picked, answers;
            public float elapsed;
            public float capacitor,tripUntil,insulatedUntil;
            public int repairWorker;
            public bool wired,bridged,reunited;
            public GumState gum;
            public int fuel,heatWorker;
            public float nozzleReady,heatUntil;
            public Vector3 heatPoint;
            public float gumUntil,inspectionUntil;
            public int inspector; // zero in legacy saves, otherwise crew index + 1
            public Vector3 refuge;
            public SavedProp[] objects;
            public bool brine, aster, opened, brood, gas, clip, primed, witnessed;
        }

        Checkpoint checkpoint;
        bool campaign;
        float retryAfter;
        string Slot(int sequence)
        {
            string prefix=gumProbe?"gum-test-":"terminus-";
#if UNITY_ANDROID && !UNITY_EDITOR
            if(campaignProbe)prefix="campaign-test-";
            if(survivalProbe)prefix="survival-test-";
#endif
            return Path.Combine(Application.persistentDataPath,prefix+(sequence & 1)+".sav");
        }

        void FindCheckpoint()
        {
#if !MERIDIAN_ROUTE_QA && !UNITY_EDITOR
            if(Application.isBatchMode)return;
            for(int i=0;i<2;i++)
            {
                try
                {
                    string path=Slot(i);
                    if(!File.Exists(path))continue;
                    string data=File.ReadAllText(path);
                    if(data.Length<=32 || Hash128.Compute(data.Substring(32)).ToString()!=data.Substring(0,32))
                    {
                        Debug.LogWarning("Damaged checkpoint in slot "+i);
                        continue;
                    }
                    var c=JsonUtility.FromJson<Checkpoint>(data.Substring(32));
                    if(c==null || c.version!=1 || c.sequence<=0 || (c.sequence&1)!=i ||
                        !(c.elapsed>=0 && c.elapsed<3*DayLength) || !float.IsFinite(c.refuge.sqrMagnitude) ||
                        c.picked<0 || c.picked>7 || c.answers<0 || c.answers>3 ||
                        !(c.capacitor>=0 && c.capacitor<=1) || (uint)c.repairWorker>3 ||
                        !(c.tripUntil>=0 && c.tripUntil<=c.elapsed+TripSeconds+.01f) ||
                        !(c.insulatedUntil>=0 && c.insulatedUntil<=c.elapsed+TripSeconds+.01f) ||
                        (uint)c.fuel>FuelCapacity || (uint)c.heatWorker>3 || !float.IsFinite(c.heatPoint.sqrMagnitude) ||
                        !float.IsFinite(c.nozzleReady) || c.nozzleReady>c.elapsed+6.01f ||
                        !float.IsFinite(c.heatUntil) || c.heatUntil>c.elapsed+policy.investigateSeconds+.01f ||
                        (uint)c.gum>(uint)GumState.Ascent || (uint)c.inspector>3 ||
                        !float.IsFinite(c.inspectionUntil) || !float.IsFinite(c.gumUntil) ||
                        c.gum>=GumState.Soft && c.gumUntil<=c.elapsed ||
                        c.gumUntil>c.elapsed+PliableSeconds+.01f || c.inspectionUntil>c.elapsed+policy.investigateSeconds+.01f)continue;
                    if(checkpoint==null || c.sequence>checkpoint.sequence)checkpoint=c;
                }
                catch(System.Exception e){Debug.LogWarning("Cannot read checkpoint: "+e.Message);}
            }
#endif
        }

        string ContinueLabel => "Continue   /   Day "+(1+(int)(checkpoint.elapsed/DayLength))+
            (checkpoint.refuge.z>12*U?"   Garden":"   Halden");

        void SaveCampaign(bool force=false)
        {
            if(!campaign || Expired || (!force && elapsed<retryAfter))return;
            // A sector transition is a checkpoint even during accelerated rest.
            // Derive the closures from station time to keep legacy saves valid.
            if(checkpoint!=null && !force && elapsed-checkpoint.elapsed<15 &&
                SectorMask(elapsed)==SectorMask(checkpoint.elapsed) && picked==checkpoint.picked &&
                answers==checkpoint.answers && haveBrine==checkpoint.brine && haveAster==checkpoint.aster &&
                opened==checkpoint.opened && brood==checkpoint.brood && gas==checkpoint.gas &&
                clip==checkpoint.clip && primedClip==checkpoint.primed && witnessed==checkpoint.witnessed && gum==checkpoint.gum &&
                fuel==checkpoint.fuel && nozzleReady==checkpoint.nozzleReady && heatUntil==checkpoint.heatUntil &&
                heatResponder+1==checkpoint.heatWorker && gumUntil==checkpoint.gumUntil && mechanic+1==checkpoint.inspector &&
                littleJoins==checkpoint.reunited && wired==checkpoint.wired && bridged==checkpoint.bridged && tripUntil==checkpoint.tripUntil &&
                insulatedUntil==checkpoint.insulatedUntil && electrician+1==checkpoint.repairWorker &&
                chemistry.HasCharge==(checkpoint.capacitor>=chemistry.dischargeThreshold) &&
                !PropsSettledSince(checkpoint))return;
            // Alternate generations. A torn write never touches the last good slot.
            var c=new Checkpoint {
                version=1,sequence=(checkpoint?.sequence??0)+1,elapsed=elapsed,
                refuge=OpenRefuge(GardenSide?gardenRest:habitatRest),picked=picked,answers=answers,
                objects=CaptureProps(),
                reunited=littleJoins,wired=wired,bridged=bridged,capacitor=chemistry.Charge01,tripUntil=tripUntil,
                insulatedUntil=insulatedUntil,repairWorker=electrician+1,
                brine=haveBrine,aster=haveAster,opened=opened,brood=brood,
                gas=gas,clip=clip,primed=primedClip,witnessed=witnessed,
                fuel=fuel,nozzleReady=nozzleReady,heatUntil=heatUntil,heatPoint=heatPoint,heatWorker=heatResponder+1,
                gum=gum,gumUntil=gumUntil,inspectionUntil=inspectionUntil,inspector=mechanic+1
            };
            try
            {
                string data=JsonUtility.ToJson(c);
                File.WriteAllText(Slot(c.sequence),Hash128.Compute(data).ToString()+data);
                checkpoint=c;
                retryAfter=0;
                Debug.Log($"[Checkpoint] saved {c.sequence} time={elapsed:F2} refuge={c.refuge}");
            }
            catch(System.Exception e)
            {
                Debug.LogWarning("Cannot save checkpoint: "+e.Message);
                Tell("Checkpoint unavailable. Check free space.");
                retryAfter=elapsed+15;
            }
        }

        void BeginCampaign(bool resume)
        {
#if !MERIDIAN_ROUTE_QA && !UNITY_EDITOR
            campaign=!Application.isBatchMode;
#endif
            if(!resume)
            {
                SaveCampaign(true);
                return;
            }
            var c=checkpoint;
            elapsed=c.elapsed;
            shift=bay.schedule.ShiftAt(Board);
            picked=c.picked;
            answers=c.answers;
            haveBrine=c.brine;
            haveAster=c.aster;
            opened=c.opened;
            brood=c.brood;
            gas=c.gas;
            fuel=c.fuel;
            nozzleReady=c.nozzleReady;
            heatUntil=c.heatUntil;
            heatPoint=c.heatPoint;
            heatResponder=Hot?c.heatWorker-1:-1;
            clip=c.clip;
            primedClip=c.primed || (c.answers&2)!=0; // legacy saves already above the bank
            witnessed=c.witnessed;
            SetGum(c.gum,Mathf.Max(0,c.gumUntil-elapsed));
            if(Jammed && c.inspector>0 && c.inspectionUntil>elapsed)
            {
                mechanic=c.inspector-1;
                inspectionUntil=c.inspectionUntil;
            }
            if(gum==GumState.Ascent)Lift(Mathf.Max(0,RideSeconds-GumLeft));
            if(clip)bay.tool.gameObject.SetActive(false);
            if(gas)bay.gas.gameObject.SetActive(false);
            for(int i=0;i<grain.Length;i++)
                if((picked&(1<<i))!=0)grain[i].gameObject.SetActive(false);
            if(witnessed)LightSignal();
            if(witnessed && brood && c.reunited)
            {
                saved=littleJoins=true;
                verdict=5;
                gratitude=30;
                joinTime=Time.time-2;
            }
            if(opened)SetIris(1);
            ApplySectors();
            rest=OpenRefuge(c.refuge);
            if(rest.z>12*U)gardenRest=rest;else habitatRest=rest;
            ReturnTo(rest,"Day "+Day+"   /   Back at the refuge");
            RestoreProps(c.objects);
            ClearTrappedGear();
            if(c.wired)SeatContact(assemblies[2][0],true);
            if(c.bridged)SeatContact(wrench,true);
            chemistry.RestoreCharge(c.capacitor);
            arcAt=-100;
            tripUntil=c.tripUntil;
            insulatedUntil=c.insulatedUntil;
            electrician=PowerDown?c.repairWorker-1:-1;
            voices[3].mute=PowerDown;
            if(electrician>=0)NotifySuit(electrician,false);
            Debug.Log($"[Checkpoint] restored {c.sequence} time={elapsed:F2} refuge={position}");
        }

        void OnApplicationQuit() => SaveCampaign(true);
    }
}
#endif
