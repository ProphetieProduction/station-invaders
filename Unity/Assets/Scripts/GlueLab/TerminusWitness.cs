namespace StationInvaders.Lab
{
    // The log only contains a pulse after a successful reading with the clip.
    // Remember it through the following watch, even when time runs at 18x.
    internal sealed class TerminusWitness
    {
        internal enum Part { Table, Carry, Show, Fall, Listen, Display, Compare, Left }
        internal Part Phase { get; private set; }
        internal float Age { get; private set; }
        internal bool Kept => Phase!=Part.Table;
        float start;
        int night;

        void Set(Part part,float now)
        {
            Phase=part;
            start=now;
            Age=0;
        }

        internal void Step(float now,int day,float board,bool logged,bool atTable,bool atReader,
                           bool bothReviewing,bool interrupted)
        {
            Age=now-start;
            switch(Phase)
            {
                case Part.Table:
                    if(logged && atTable && !interrupted && board>=461 && board<465)
                    {
                        night=day;
                        Set(Part.Carry,now);
                    }
                    break;
                case Part.Carry:
                    if(interrupted || day!=night || board>=501)Set(Part.Table,now);
                    else if(atReader && board>=492)Set(Part.Show,now);
                    break;
                case Part.Show:
                    if(interrupted || !atReader)Set(Part.Table,now);
                    else if(Age>=5)Set(Part.Fall,now);
                    break;
                case Part.Fall:
                    // Once released the card lands even if the player calls Soo-jin.
                    if(Age>=2)Set(Part.Listen,now);
                    break;
                case Part.Listen:
                    if(Age>=4 || interrupted || !atReader)Set(Part.Display,now);
                    break;
                case Part.Display:
                    if(day>night && bothReviewing && !interrupted && board>=24 && board<127)
                        Set(Part.Compare,now);
                    break;
                case Part.Compare:
                    if(Age>=11 || interrupted || !bothReviewing)Set(Part.Left,now);
                    break;
            }
        }
    }
}

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
namespace StationInvaders.Lab
{
    using UnityEngine;
    using Tile = TerminusWitness.Part;

    public partial class GlueLab
    {
        readonly TerminusWitness souvenir=new();
        Vector3 tileFrom;
        Quaternion tileTurn;
        // A 77 mm tile leans on the near side of the right-hand lamp. Its lower
        // edge sits on the rim, clear of both the status face and the red plate.
        Vector3 TileSpot => bay.reader.localPosition+new Vector3(.21f,.036f,.356f);
        static readonly Quaternion TileRest=Quaternion.Euler(33,180,0);
        bool TileInterrupted => witnessed || call>0 || carrier>=0;

        bool WatchingTile(int i)
        {
            if(!souvenir.Kept || TileInterrupted || !settled[i] || sleeping[i])return false;
            if(i!=Idris)return souvenir.Phase==Tile.Compare && Review;
            if(overrideTime>0)return false;
            return (souvenir.Phase==Tile.Carry && Board<480) ||
                   souvenir.Phase==Tile.Show || souvenir.Phase==Tile.Fall || souvenir.Phase==Tile.Listen;
        }

        string TileGesture(int i)
        {
            float age=souvenir.Age;
            if(i==Mara)return age<4.3f?"fold_arms":age<8.9f?"idle":"standing_relax";
            if(i==Soo)return age<4.6f?"idle":"standing_relax";
            return souvenir.Phase==Tile.Listen?"look_around":"idle";
        }

        void PointOutTile(int i,float dt)
        {
            var person=bay.crew[i];
            var pose=poses[i];
            float age=souvenir.Age;
            if(i==Idris)
            {
                bool take=souvenir.Phase==Tile.Carry;
                var aim=take?cards[0].position:TileSpot*U;
                pose.Attend(aim,false,dt);
                float extend=take?1-Ease(1,3,age):souvenir.Phase==Tile.Show?Ease(1.5f,4.7f,age):1;
                float reach=take?Ease(0,1.3f,age):souvenir.Phase==Tile.Listen?1-Ease(0,1.7f,age):1;
                var touch=person.TransformPoint(new Vector3(-.13f,1.27f-.25f*extend,.24f+.18f*extend));
                pose.Reach(touch,reach);
                return;
            }

            // Soo-jin points first. Mara starts to reach, pauses and withdraws.
            float turn=i==Soo?0:4.4f;
            float point=Ease(turn,turn+1.5f,age)*(1-Ease(turn+3,turn+4.4f,age));
            var colleague=bay.crew[i==Mara?Soo:Mara].position+Vector3.up*1.54f*U;
            var look=age>turn+3.2f?colleague:TileSpot*U;
            pose.Attend(look,false,dt);
            var shoulder=person.TransformPoint(new Vector3(-.15f,1.4f,0));
            pose.Reach(Vector3.Lerp(shoulder,TileSpot*U,.34f),point);
        }

        void RememberPulse(bool fast)
        {
            if((answers&1)==0 || souvenir.Phase==Tile.Left)return;
            bool free=settled[Idris] && overrideTime<=0 && !sleeping[Idris];
            bool desk=free && shift==2 && Vector3.Distance(bay.crew[Idris].localPosition,TileSpot)<.9f;
            bool together=Review && settled[Soo] && settled[Mara];
            Tile previous=souvenir.Phase;
            souvenir.Step(elapsed,Day,Board,(answers&1)!=0,
                free && deals>0 && NearTable(Idris),desk,together,TileInterrupted || (overrideTime>0 && shift==2));
            if(!souvenir.Kept)return;
            var tile=cards[0];
            float age=souvenir.Age;
            Tile stage=souvenir.Phase;
            if(previous!=stage)
            {
                tileFrom=tile.localPosition;
                tileTurn=tile.localRotation;
                if(stage==Tile.Listen && !fast && !TileInterrupted)
                    voices[Idris].PlayOneShot(bay.moments[11],.32f);
                if(stage==Tile.Display)
                {
                    // Reflect B on the one pip. Reuse the existing luminous ink
                    // without advancing the assay, adding a light or editing its HUD.
                    var mark=tile.GetChild(0);
                    mark.localPosition=new Vector3(0,.53f,0);
                    mark.localScale=new Vector3(.34f,.17f,.63f);
                    mark.GetComponent<Renderer>().sharedMaterial=bay.samples[0].GetComponent<Renderer>().sharedMaterial;
                    if(!TileInterrupted && desk)
                    {
                        replyAt[0]=Time.time;
                        if(!fast)machines[0].PlayOneShot(bay.moments[11],.45f);
                    }
                }
            }
            if(stage==Tile.Carry || stage==Tile.Show)
            {
                // Hold one corner between thumb and index. Leave the marked
                // face on the free side and keep that contact as the host turns.
                var turn=bay.crew[Idris].localRotation*poses[Idris].CardTurn;
                var hand=poses[Idris].CardContact/U+turn*new Vector3(.050f,.009f,-.024f);
                float catchUp=stage==Tile.Show?1:Ease(.64f,2.14f,age);
                var at=Vector3.Lerp(tileFrom,hand,catchUp);
                at.y+=.09f*Mathf.Sin(catchUp*Mathf.PI);
                tile.localPosition=at;
                tile.localRotation=Quaternion.Slerp(tileTurn,turn,catchUp);
                return;
            }
            if(stage==Tile.Fall)
            {
                // A two-second fall from the hand in the rotating habitat.
                float t=Mathf.Clamp01(age*.5f);
                var at=Vector3.Lerp(tileFrom,TileSpot,t);
                at.y+=.5f*.63f*4*t*(1-t);
                tile.localPosition=at;
                tile.localRotation=Quaternion.Slerp(tileTurn,TileRest,t);
                return;
            }
            tile.localPosition=TileSpot;
            tile.localRotation=TileRest;
        }

    }
}
#endif
