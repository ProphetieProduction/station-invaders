using UnityEngine;

namespace StationInvaders.Morphing
{
    /// <summary>
    /// Gag comique du reflet (v3 §9.3) : quand la glue voit son reflet déformé sur une surface RF1–RF5,
    /// elle sursaute — petit bond en arrière, écrasement bref, tremblement — puis se reprend.
    /// Le sursaut est bref (moins d'une seconde) et ne se répète pas tant qu'elle regarde le même reflet.
    /// Détection légère : distance, orientation, côté réfléchissant et ligne de vue.
    /// </summary>
    [DisallowMultipleComponent]
    public class GlueReflectionStartle : MonoBehaviour
    {
        public GlueMorphController morph;
        [Tooltip("Point de vue de la glue. Vide : cet objet, à hauteur des yeux.")]
        public Transform eye;
        public float eyeHeight = 0.04f;
        [Tooltip("La glue doit regarder vers la surface : cosinus minimal entre son avant et la direction du reflet.")]
        [Range(-1f, 1f)] public float lookDot = 0.55f;
        [Tooltip("Durée totale du sursaut, en secondes.")]
        public float startleSeconds = 0.8f;
        [Tooltip("Recul du sursaut, en mètres.")]
        public float recoilDistance = 0.014f;
        [Tooltip("Bond vertical du sursaut, en mètres.")]
        public float hopHeight = 0.012f;
        public bool requireLineOfSight = true;
        public LayerMask sightMask = ~0;
        [Tooltip("Son du sursaut (optionnel, produit par le projet).")]
        public AudioClip startleClip;
        [Tooltip("Intervalle entre deux vérifications, en secondes.")]
        public float checkInterval = 0.05f;

        public int StartleCount { get; private set; }
        public bool IsStartling { get; private set; }
        public float StartleEnvelope { get; private set; }
        public float PeakOffset { get; private set; }
        public ReflectiveSurface CurrentSurface { get; private set; }
        public string LastSurfaceId { get; private set; }
        public float LastStartleDuration { get; private set; }

        ReflectiveSurface seenSurface;
        float timer;
        float checkTimer;
        AudioSource audioSource;
        readonly RaycastHit[] hits = new RaycastHit[8];

        void Awake()
        {
            if (morph == null) morph = GetComponent<GlueMorphController>();
            if (startleClip != null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1f;
                audioSource.clip = startleClip;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            checkTimer -= dt;
            if (checkTimer <= 0f)
            {
                checkTimer = checkInterval;
                CheckReflection();
            }
            Animate(dt);
        }

        Vector3 EyePosition
        {
            get { return eye != null ? eye.position : transform.position + Vector3.up * eyeHeight; }
        }

        void CheckReflection()
        {
            ReflectiveSurface found = null;
            Vector3 eyePos = EyePosition;
            Vector3 forward = transform.forward;
            float best = float.MaxValue;
            var all = ReflectiveSurface.Active;
            for (int i = 0; i < all.Count; i++)
            {
                var s = all[i];
                if (s == null || !s.reflective) continue;
                Vector3 p = s.ClosestPoint(eyePos);
                Vector3 to = p - eyePos;
                float d = to.magnitude;
                if (d > s.noticeDistance || d < 0.0005f) continue;
                if (Vector3.Dot(forward, to / d) < lookDot) continue;
                if (!s.IsOnReflectiveSide(eyePos)) continue;
                if (requireLineOfSight && !HasLineOfSight(eyePos, p, s)) continue;
                if (d < best) { best = d; found = s; }
            }

            CurrentSurface = found;
            if (found == null)
            {
                seenSurface = null;
                return;
            }
            if (found != seenSurface && !IsStartling)
            {
                seenSurface = found;
                Trigger(found);
            }
        }

        bool HasLineOfSight(Vector3 from, Vector3 to, ReflectiveSurface s)
        {
            Vector3 dir = to - from;
            float dist = dir.magnitude;
            int n = Physics.RaycastNonAlloc(from, dir / dist, hits, dist + 0.002f, sightMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c == null) continue;
                if (c.transform.IsChildOf(transform)) continue;
                if (c.transform == s.transform || c.transform.IsChildOf(s.transform)) continue;
                if (hits[i].distance < dist - 0.003f) return false;
            }
            return true;
        }

        /// <summary>Déclenche le sursaut (aussi appelable par un test).</summary>
        public void Trigger(ReflectiveSurface source)
        {
            IsStartling = true;
            timer = 0f;
            StartleCount++;
            LastSurfaceId = source != null ? source.id.ToString() : "";
            PeakOffset = 0f;
            if (source != null)
            {
                Vector3 away = transform.position - source.ClosestPoint(transform.position);
                away.y = 0f;
                recoilDir = away.sqrMagnitude > 1e-8f ? away.normalized : -transform.forward;
            }
            else recoilDir = -transform.forward;
            if (audioSource != null) audioSource.Play();
        }

        Vector3 recoilDir = Vector3.back;

        void Animate(float dt)
        {
            if (morph == null) return;
            if (!IsStartling)
            {
                StartleEnvelope = 0f;
                morph.startleOffset = Vector3.zero;
                morph.startleSquash = 0f;
                return;
            }
            timer += dt;
            float u = Mathf.Clamp01(timer / Mathf.Max(startleSeconds, 0.05f));
            // Montée très rapide (sursaut), redescente douce : une seule bosse.
            float env = u < 0.18f ? Mathf.SmoothStep(0f, 1f, u / 0.18f) : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.18f) / 0.82f);
            float tremble = u < 0.6f ? Mathf.Sin(timer * 70f) * 0.0025f * (1f - u / 0.6f) : 0f;
            StartleEnvelope = env;
            Vector3 world = recoilDir * recoilDistance * env + Vector3.up * hopHeight * env + transform.right * tremble;
            morph.startleOffset = transform.InverseTransformVector(world);
            morph.startleSquash = env;
            PeakOffset = Mathf.Max(PeakOffset, world.magnitude);
            if (u >= 1f)
            {
                IsStartling = false;
                LastStartleDuration = timer;
                StartleEnvelope = 0f;
                morph.startleOffset = Vector3.zero;
                morph.startleSquash = 0f;
            }
        }
    }
}
