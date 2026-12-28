#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
namespace StationInvaders.Lab
{
    // A directional click and a tap share a physical switch. Resolve the direction
    // before arming a pin. A long inspection must never shoot an arm across the room.
    internal struct MeridianStick
    {
        internal enum Action { None, Pending, Compass, Help, Journal, Wait, Pin, Release }
        Action held;
        bool wasSolo;
        float started;
        internal Action Read(bool enabled,bool solo,bool down,float x,float y,float now)
        {
            if(!enabled || held!=Action.None && solo!=wasSolo)
                held=down?Action.Release:Action.None;
            wasSolo=solo;
            if(!down)
            {
                bool tap=held==Action.Pending;
                held=Action.None;
                return tap?(solo?Action.Pin:Action.Compass):Action.None;
            }
            if(held==Action.None)
            {
                started=now;
                held=Action.Pending;
            }
            if(held!=Action.Pending)return held;
            // Latch the gesture until release, including when the stick springs
            // back to neutral a frame before the switch opens.
            if(solo && y<-.58f)return held=Action.Wait;
            if(solo && (x>.64f || x<-.64f))return held=Action.Journal;
            if(solo && y>.58f || now-started>=.55f)
            {
                if(!solo)return held=Action.Help;
                held=Action.Release;
                return Action.Compass;
            }
            return Action.Pending;
        }
    }
}
#endif
