using UnityEngine;
using StationInvaders.Chemistry;

namespace StationInvaders.CleanerBot
{
    /// <summary>
    /// Lets a charged glue short-circuit the cleaner robot by touching it (level design v3, 9.6 and 10).
    /// Uses the public ChargeReceiver of the chemistry (T-000820); the glue discharges automatically on contact.
    /// </summary>
    public class CleanerBotChargeReceiver : ChargeReceiver
    {
        public CleanerBot bot;
        public float stunSeconds = 4f;

        void Awake()
        {
            if (bot == null) bot = GetComponentInParent<CleanerBot>();
        }

        protected override void OnTriggered(float charge, GlueChemistry glue)
        {
            if (bot != null) bot.ShortCircuit(stunSeconds);
        }
    }
}
