namespace StationInvaders.Lab
{
    // No Unity clock or scene queries. The player and CPU replay share these transitions.
    internal static class StationCampaign
    {
        internal static float Buffer(int seeds,bool nursery)=>20+(seeds==7?6:0)+(nursery?4:0);
        internal static float Exposure(float cold,float dt,bool sheltered,bool aboard)
            =>aboard?0:sheltered?System.Math.Max(0,cold-dt*5):cold+dt;

        internal enum Reaction { Inspect, Sample, Sort }
        internal static Reaction Inspect(float still,float flat,float moving)
            =>moving>=.45f?Reaction.Sort:flat>=.65f || still>=1.3f?Reaction.Sample:Reaction.Inspect;

        // The wet film inside the induction clip primes on a paired ballistic
        // landing. Actual contact dimensions matter, never speed on a wall.
        internal static bool Prime(bool pairedArc,bool wetClip,float rise,float span)
            =>pairedArc && wetClip && rise>=.35f && span>=2;
        internal static bool RequestLift(int answers,bool primed,bool jammed)
            =>!jammed && ((answers&2)!=0 || (answers&1)!=0 && primed);
        internal static bool ReadUpper(int answers,bool primed)
            =>(answers&1)!=0 && primed;
    }
}
