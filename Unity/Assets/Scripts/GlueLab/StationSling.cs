using System;

namespace StationInvaders.Lab
{
    // SI units. Mass is relative to a hydrated 6 cm body. Both bands store
    // 1/2 k x² independently. The bladder displaces air only when deployed.
    internal static class StationSling
    {
        internal const float RimGravity=19f/30f, FullSpeed=4.38f;
        internal static float Mass(float coffee,bool gum,int fuel,bool cargo,bool gas)
            =>1+.24f*coffee+(gum?.31f:0)+.034f*fuel+(cargo?.55f:0)+(gas?.012f:0);
        internal static float Gravity(float mass,bool inflated)
            =>RimGravity*(1-(inflated?.61f/mass:0));
        internal static float EnergyDraw(float left,float right)
            =>MathF.Sqrt((left*left+right*right)*.5f);
        internal static float Speed(float extension,float mass,float coffee)
            =>FullSpeed*extension*(1+.19f*coffee)/MathF.Sqrt(mass);
        internal static float Slope(float control)=>.45f*MathF.Exp(2.95f*control);
        internal static float Pitch(float slope)=>MathF.Log(slope/.45f)/2.95f;
        internal static bool Ready(bool paired,bool blocked,float a,float b)
            =>paired && !blocked && a>=.045f && b>=.045f;
        // Invert the same arc for the controller rehearsal. The apex is
        // specified above the higher end, not above the floor.
        internal static float FlightTime(float height,float apex,float gravity)
            =>MathF.Sqrt(2*(apex+MathF.Max(0,height))/gravity)
              +MathF.Sqrt(2*(apex+MathF.Max(0,-height))/gravity);
    }
}
