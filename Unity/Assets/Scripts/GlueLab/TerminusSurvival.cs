#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using StationInvaders.BioRefuge;
using UnityEngine.InputSystem;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Half-day passes share one clock with the crew, the fast wait and
        // the save slots. Each pass isolates side bays, never the central spine.
        sealed class Cell
        {
            public readonly int pass;
            public readonly Bounds box;
            public Transform sleeve,lockMark,warning;
            public BoxCollider solid;
            public Cell(int pass,float x,float z,float width,float depth,float height)
            {
                this.pass=pass;
                box=new Bounds(new Vector3(x,height*.5f,z),new Vector3(width,height,depth));
            }
        }
        readonly Cell[] cells={
            new(0,5.96f,3.35f,1.95f,1.62f,3.82f),
            new(1,-5.59f,7.84f,2.79f,4.62f,3.82f),
            new(2,4.02f,-7.71f,1.32f,1.25f,1.85f),
            new(3,6.33f,8,1.17f,2.4f,3.12f),
            new(0,2.5f,19,1.72f,1.72f,3.25f),
            new(2,-3.6f,25.45f,1.58f,1.58f,2.65f)
        };
        readonly System.Collections.Generic.List<(BioRefugeSource life,int pass)> beds=new();
        int sealedMask=-1;
        bool survivalProbe;
        float Deadline(int pass)=>DayLength*(1+.5f*pass);
        int SectorMask(float seconds)
        {
            if(witnessed)return 0;
            int bits=0;
            for(int i=0;i<4;i++)if(seconds>=Deadline(i))bits|=1<<i;
            return bits;
        }

        bool Quarantined(Vector3 metres)
        {
            foreach(var c in cells)
                if((sealedMask&(1<<c.pass))!=0 && c.box.SqrDistance(metres)<.085f*.085f)return true;
            return false;
        }

        Vector3 OpenRefuge(Vector3 spot)
        {
            if(!Quarantined(spot/U))
                foreach(var source in BioRefugeSource.ActiveSources)
                    if(source && source.Kind!=BioRefugeKind.Human && source.Contains(spot))return spot;
            return spot.z>12*U?Berth*U:bay.launch.position;
        }

        void ApplySectors()
        {
            sealedMask=SectorMask(elapsed);
            foreach(var (life,pass) in beds)life.RefugeActive=(sealedMask&(1<<pass))==0;
            foreach(var c in cells)
            {
                bool shut=(sealedMask&(1<<c.pass))!=0;
                c.solid.transform.localPosition=shut?c.box.center:Y*40;
                c.solid.enabled=shut;
                c.sleeve.localScale=new Vector3(1,shut?1:.045f,1);
                c.lockMark.gameObject.SetActive(shut);
            }
            SyncPropPlacement();
            habitatRest=OpenRefuge(habitatRest);
            gardenRest=OpenRefuge(gardenRest);
            rest=OpenRefuge(rest);
        }

        void ClearTrappedGear()
        {
            for(int g=0;g<assemblies.Length;g++)
                foreach(var part in assemblies[g])
                    if(Quarantined(part.position/U)){ResetPropGroup(g);break;}
        }

        float FinalWave=>witnessed?0:Ease(0,45,elapsed-3*DayLength+45);
        float Emergency=>witnessed?0:Mathf.Max(FinalWave,.32f*Ease(-6,4,elapsed-DayLength)+.46f*Ease(-6,4,elapsed-2*DayLength));
        bool PipAlarm=>!witnessed && !Expired && !requested && !listening && transit<=0 && !shuttle &&
            (FinalWave>0 || pendingPass>=0);
        int pendingPass=-1;

        void Sterilize()
        {
            int next=SectorMask(elapsed);
            if(next!=sealedMask)
            {
                bool closing=(next&~sealedMask)!=0;
                ApplySectors();
                ClearTrappedGear();
                if(closing)
                {
                    sounds.Play(bulkhead,.44f,.78f);
                    if(carrier<0 && !Fasten && !shuttle && Quarantined(Here))ReturnTo(LivingPerch(),"");
                    for(int i=0;i<2;i++)
                    {
                        docked[i]=0;
                        sweep[i]=i==0?1:3;
                    }
                }
            }
            pendingPass=-1;
            if(witnessed)
            {
                foreach(var cell in cells)cell.warning.gameObject.SetActive(false);
                return;
            }
            foreach(var c in cells)
            {
                float left=Deadline(c.pass)-elapsed;
                bool imminent=!witnessed && left>0 && left<=28;
                if(imminent || left<=0 && left>-7)pendingPass=c.pass;
                if(c.warning.gameObject.activeSelf!=imminent)c.warning.gameObject.SetActive(imminent);
                if(left>0)
                {
                    float down=.045f+.955f*Ease(-3,0,-left);
                    // Hold the lower lip above a creature still inside until
                    // evacuation. Never drive a panel through a tracked eye.
                    if(c.box.SqrDistance(Here)<.12f*.12f)
                        down=Mathf.Min(down,Mathf.Max(.045f,1-(Here.y+.15f)/c.box.size.y));
                    c.sleeve.localScale=new Vector3(1,down,1);
                }
            }
        }

        // After a terminal purge, an explicit retry keeps earned progress and
        // all four closures. Ordinary Continue still respects the exact clock.
        static bool retryPurge;
        void RetryWindow()
        {
            if(!retryPurge)return;
            retryPurge=false;
            float rewind=Mathf.Max(0,elapsed-DayLength*2.65f);
            if(rewind<=0)return;
            elapsed-=rewind;
            shift=bay.schedule.ShiftAt(Board);
            gumUntil=Mathf.Max(0,gumUntil-rewind);
            inspectionUntil=Mathf.Max(0,inspectionUntil-rewind);
            heatUntil=Mathf.Max(0,heatUntil-rewind);
            nozzleReady=Mathf.Max(0,nozzleReady-rewind);
            tripUntil=Mathf.Max(0,tripUntil-rewind);
            insulatedUntil=Mathf.Max(0,insulatedUntil-rewind);
            nextPropCheck=elapsed;
            ApplySectors();
            SaveCampaign(true);
        }

        float failureAge;
        bool retryReleased;
        void EndOfShift(Keyboard key,float dt)
        {
            if(failureAge==0)
            {
                ReleaseProps();
                sounds.Play(ventSound,.48f,.61f);
                xrBook=xrHelp=false;
                foreach(var voice in voices)voice.Stop();
            }
            failureAge+=dt;
            bool press=Headset?xrJump:key!=null && key.enterKey.isPressed;
            if(!press)retryReleased=true;
            if(!press || !retryReleased || failureAge<3)return;
            retryPurge=loadOnArrival=checkpoint!=null;
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
        }
    }
}
#endif
