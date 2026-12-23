using UnityEngine;

namespace StationInvaders.Crew
{
    /// <summary>
    /// Readable placeholder cues, without any astronaut model:
    /// - a small activity prop (tablet, cup, cards, strap) shown while the activity plays;
    /// - a status ring on the floor whose colour announces the departure tell, the walk and the greeting;
    /// - a small hovering marker above the head during the departure tell, so the player can anticipate
    ///   that this human, and the biological bubble around them, is about to leave.
    /// Colours come from the station palette (signal orange for controls/tells, aqua-mint for the glue greeting).
    /// </summary>
    [RequireComponent(typeof(CrewMember))]
    public class CrewPlaceholderVisual : MonoBehaviour
    {
        public CrewMember member;
        public Renderer statusRing;
        public Transform departureMarker;
        public GameObject propTravail;
        public GameObject propCafe;
        public GameObject propSport;
        public GameObject propCartes;
        public GameObject propSommeil;

        static readonly Color Calm = new Color(0.784f, 0.773f, 0.741f);      // steel
        static readonly Color Tell = new Color(0.843f, 0.278f, 0.141f);      // signal
        static readonly Color Moving = new Color(0.871f, 0.839f, 0.769f);    // ivory
        static readonly Color Greet = new Color(0.62f, 0.93f, 0.84f);        // aqua-mint

        MaterialPropertyBlock block;

        void Awake()
        {
            if (member == null) member = GetComponent<CrewMember>();
            block = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            if (member == null) return;
            bool tell = member.IsPreparingToLeave;

            if (departureMarker != null)
            {
                departureMarker.gameObject.SetActive(tell);
                if (tell)
                {
                    departureMarker.localPosition = new Vector3(0f, 2.05f + Mathf.Sin(Time.time * 5f) * 0.06f, 0f);
                    departureMarker.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
                }
            }

            if (statusRing != null)
            {
                Color c = member.IsGreeting ? Greet : tell ? Tell : member.IsMoving ? Moving : Calm;
                statusRing.GetPropertyBlock(block);
                block.SetColor("_BaseColor", c);
                block.SetColor("_Color", c);
                statusRing.SetPropertyBlock(block);
                float s = tell ? 1.25f + Mathf.Sin(Time.time * 6f) * 0.12f : 1f;
                statusRing.transform.localScale = new Vector3(0.9f * s, 0.01f, 0.9f * s);
            }

            bool show = member.ShowProp && !member.IsGreeting;
            Set(propTravail, show && member.CurrentActivity == CrewActivity.Travail);
            Set(propCafe, show && member.CurrentActivity == CrewActivity.Cafe);
            Set(propSport, show && member.CurrentActivity == CrewActivity.Sport);
            Set(propCartes, show && member.CurrentActivity == CrewActivity.Cartes);
            Set(propSommeil, show && member.CurrentActivity == CrewActivity.Sommeil);
        }

        static void Set(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on) go.SetActive(on);
        }
    }
}
