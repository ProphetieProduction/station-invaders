using System.Collections;
using UnityEngine;
using StationInvaders.Chemistry;
using StationInvaders.Locomotion;
using StationInvaders.Crew;

namespace StationInvaders.Integration
{
    public enum SlicePhase { IntroNuages, IntroTransport, Libre, PetitLibere }

    /// <summary>
    /// Slice loop (T-000825), no text: the glue arrives in the sample-collection airlock, sees the crew
    /// carry the sample pod with its young to the Halden lab and lock it in R-12, then plays freely.
    /// R-12 opens when the charged glue discharges into its lock (LockedDoor + ChargeReceiver);
    /// the young is then freed. End of slice.
    /// </summary>
    public class VerticalSliceFlow : MonoBehaviour
    {
        [Header("Glue")]
        public Transform glue;
        public GlueSurfaceLocomotion locomotion;
        public GlueSystemsBridge bridge;
        public GlueChemistry chemistry;

        [Header("Intro")]
        public Transform carrier;
        public Transform samplePod;
        public Transform carriedKid;
        public Transform kidInR12;
        public Transform kidSilhouette;
        public Transform podCradle;
        public Vector3 carrierStart;
        public Vector3 carrierLab;
        public Vector3 carrierR12;
        public float cloudsSeconds = 4f;
        public float carrySeconds = 14f;
        public float lockSeconds = 4f;
        public CanvasGroup fade;
        public AudioSource ambience;
        public AudioSource resonance;

        [Header("R-12")]
        public LockedDoor r12Door;
        public Transform r12Lock;
        public Transform kidReleasePoint;
        public AudioSource releaseSound;

        public SlicePhase Phase { get; private set; }
        public bool PlayerControlEnabled => Phase == SlicePhase.Libre || Phase == SlicePhase.PetitLibere;
        public float IntroElapsed { get; private set; }

        Vector3 podLocalInCarrier;
        bool subscribed;

        void Start()
        {
            StartCoroutine(Run());
        }

        void OnDestroy()
        {
            if (subscribed && r12Door != null && r12Door.doorLock != null) r12Door.doorLock.Triggered -= OnR12Unlocked;
        }

        void SubscribeLock()
        {
            if (subscribed || r12Door == null) return;
            if (r12Door.doorLock == null) r12Door.doorLock = r12Door.GetComponentInChildren<ChargeReceiver>();
            if (r12Door.doorLock == null) return;
            r12Door.doorLock.Triggered += OnR12Unlocked;
            subscribed = true;
        }

        IEnumerator Run()
        {
            Phase = SlicePhase.IntroNuages;
            SetControl(false);
            if (kidInR12 != null) kidInR12.gameObject.SetActive(false);
            if (carrier != null) carrier.position = carrierStart;
            if (samplePod != null && carrier != null)
            {
                samplePod.position = carrier.position + carrier.forward * 0.45f + Vector3.up * 1.05f;
            }
            if (carriedKid != null && samplePod != null)
            {
                carriedKid.gameObject.SetActive(true);
                carriedKid.position = samplePod.position;
            }

            // Fade in from black.
            if (fade != null) fade.alpha = 1f;
            float t = 0f;
            while (t < cloudsSeconds)
            {
                t += Time.deltaTime;
                IntroElapsed += Time.deltaTime;
                if (fade != null) fade.alpha = 1f - Mathf.Clamp01(t / Mathf.Max(0.1f, cloudsSeconds * 0.6f));
                yield return null;
            }
            if (fade != null) fade.alpha = 0f;

            // The crew carries the pod from the sample airlock to the Halden lab, then up to R-12.
            Phase = SlicePhase.IntroTransport;
            if (carrier != null)
            {
                yield return MoveCarrier(carrierStart, carrierLab, carrySeconds * 0.7f);
                yield return MoveCarrier(carrierLab, carrierR12, carrySeconds * 0.3f);
            }
            float l = 0f;
            while (l < lockSeconds)
            {
                l += Time.deltaTime;
                IntroElapsed += Time.deltaTime;
                yield return null;
            }
            if (carriedKid != null) carriedKid.gameObject.SetActive(false);
            if (kidInR12 != null) kidInR12.gameObject.SetActive(true);
            if (kidSilhouette != null) kidSilhouette.gameObject.SetActive(true);
            if (resonance != null) { resonance.loop = true; resonance.Play(); }
            if (carrier != null) yield return MoveCarrier(carrier.position, carrierLab, carrySeconds * 0.25f);

            SubscribeLock();
            Phase = SlicePhase.Libre;
            SetControl(true);
            Debug.Log("[VerticalSlice] Intro finished: the glue is free to look for its young in R-12.");
        }

        IEnumerator MoveCarrier(Vector3 from, Vector3 to, float seconds)
        {
            if (carrier == null) yield break;
            float t = 0f;
            Vector3 flat = to - from; flat.y = 0f;
            if (flat.sqrMagnitude > 0.0001f) carrier.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            while (t < seconds)
            {
                t += Time.deltaTime;
                IntroElapsed += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, seconds)));
                carrier.position = Vector3.Lerp(from, to, k);
                Vector3 podPos = carrier.position + carrier.forward * 0.45f + Vector3.up * 1.05f;
                if (samplePod != null) samplePod.position = podPos;
                if (carriedKid != null) carriedKid.position = podPos;
                yield return null;
            }
            carrier.position = to;
        }

        void SetControl(bool on)
        {
            if (locomotion != null) locomotion.enabled = on;
            if (bridge != null) bridge.InputLocked = !on;
        }

        void OnR12Unlocked(float charge)
        {
            if (Phase == SlicePhase.PetitLibere) return;
            StartCoroutine(ReleaseKid());
        }

        IEnumerator ReleaseKid()
        {
            Phase = SlicePhase.PetitLibere;
            Debug.Log("[VerticalSlice] R-12 unlocked: the young is freed. End of slice.");
            if (releaseSound != null) releaseSound.Play();
            Transform kid = kidInR12 != null ? kidInR12 : kidSilhouette;
            if (kid != null)
            {
                kid.gameObject.SetActive(true);
                Vector3 from = kid.position;
                Vector3 to = kidReleasePoint != null ? kidReleasePoint.position : from + Vector3.up * 0.15f + Vector3.forward * 0.2f;
                float t = 0f;
                while (t < 3f)
                {
                    t += Time.deltaTime;
                    float k = Mathf.SmoothStep(0f, 1f, t / 3f);
                    kid.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.05f;
                    yield return null;
                }
            }
            if (kidSilhouette != null && kidSilhouette != kid) kidSilhouette.gameObject.SetActive(false);
        }

        /// <summary>Verification helper: jump to the free-play phase.</summary>
        public void SkipIntro()
        {
            StopAllCoroutines();
            if (fade != null) fade.alpha = 0f;
            if (carriedKid != null) carriedKid.gameObject.SetActive(false);
            if (kidInR12 != null) kidInR12.gameObject.SetActive(true);
            SubscribeLock();
            Phase = SlicePhase.Libre;
            SetControl(true);
        }
    }
}
