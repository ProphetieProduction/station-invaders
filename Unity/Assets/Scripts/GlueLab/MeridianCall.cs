#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
namespace StationInvaders.Lab
{
    // A short exchange in the animals' existing low/high vocabulary. Each
    // utterance is an edge from Experiment. The listener owns its reply time.
    internal sealed class MeridianCall
    {
        internal enum Part { Rest, Teach, Echo, Ask, Answer, Again, Together }
        internal Part Phase { get; private set; }
        internal int Index { get; private set; }
        internal int Sound { get; private set; }
        internal float At { get; private set; }
        internal bool Active => Phase!=Part.Rest;
        internal bool Receiving => Phase==Part.Teach || Phase==Part.Answer;
        readonly int[] voice=new int[3];
        readonly float[] spacing=new float[3];
        float due;

        void Start(Part next,float when)
        {
            Index=0;
            Phase=next;
            due=when;
        }
        internal void Leave() => Start(Part.Rest,0);

        // The youngster changes the final syllable, even if all three calls
        // are the same. Waiting or missing it always lets the player hear it again.
        int Question(int step) => step==2?3-voice[step]:voice[step];

        internal void Advance(float now,bool use,int tap)
        {
            Sound=0;
            if(!Active)
            {
                if(use)Start(Part.Teach,now);
                return;
            }
            if(Receiving)
            {
                if(Phase==Part.Answer && (now>=due || use))
                {
                    Start(Part.Ask,now+.4f);
                    return;
                }
                if(tap==0)return;
                if(Phase==Part.Teach)
                {
                    voice[Index]=tap;
                    spacing[Index]=System.Math.Max(.35f,System.Math.Min(1.1f,now-At));
                }
                bool correct=Phase==Part.Teach || tap==Question(Index);
                Sound=tap;
                At=now;
                if(!correct){ Start(Part.Again,now+1.25f);return; }
                due=now+6;
                if(++Index==3)Start(Phase==Part.Teach?Part.Echo:Part.Together,now+.83f);
                return;
            }
            if(now<due)return;
            if(Phase==Part.Again){Start(Part.Ask,now+.15f);return;}
            if(Index==3)
            {
                if(Phase==Part.Together)Leave();
                else if(Phase==Part.Echo)Start(Part.Ask,now+.64f);
                else Start(Part.Answer,now+6);
                return;
            }
            Sound=Phase==Part.Echo?voice[Index]:Question(Index);
            At=now;
            Index++;
            due=now+(Index==3?.94f:spacing[Index]);
        }
    }
}
#endif
