using UnityEngine;

namespace StationInvaders.BioRefuge
{
    /// <summary>
    /// Retour diégétique du malaise hors refuge : la glue ternit (couleur désaturée et refroidie,
    /// lueur interne atténuée), tremble et son battement organique ralentit et faiblit.
    /// Aucun HUD : tout passe par le corps de la glue et le son.
    /// </summary>
    [RequireComponent(typeof(GlueVitality))]
    public class GlueVitalityFeedback : MonoBehaviour
    {
        [Header("Corps de la glue")]
        [Tooltip("Rendus de la glue. Vide = tous les rendus enfants.")]
        [SerializeField] Renderer[] bodyRenderers;
        [Tooltip("Objet visuel qui tremble (enfant). Vide = pas de tremblement de position.")]
        [SerializeField] Transform visualRoot;
        [SerializeField] Color dullColor = new Color(0.42f, 0.45f, 0.47f, 1f);
        [SerializeField] float trembleAmplitude = 0.0025f;
        [SerializeField] float trembleFrequency = 23f;

        [Header("Son organique")]
        [SerializeField] AudioSource heartbeat;
        [SerializeField] float healthyBeatPitch = 1f;
        [SerializeField] float exhaustedBeatPitch = 0.55f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        GlueVitality vitality;
        MaterialPropertyBlock block;
        Color[] healthyColors;
        Color[] healthyEmission;
        Vector3 visualBaseLocalPos;
        float smoothDistress;

        public float AppliedDistress => smoothDistress;
        public Color CurrentBodyColor { get; private set; }
        public float CurrentBeatPitch => heartbeat != null ? heartbeat.pitch : 0f;

        void Awake()
        {
            vitality = GetComponent<GlueVitality>();
            if (bodyRenderers == null || bodyRenderers.Length == 0)
                bodyRenderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            healthyColors = new Color[bodyRenderers.Length];
            healthyEmission = new Color[bodyRenderers.Length];
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                var m = bodyRenderers[i].sharedMaterial;
                healthyColors[i] = m != null && m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId)
                    : m != null && m.HasProperty(ColorId) ? m.GetColor(ColorId) : Color.white;
                healthyEmission[i] = m != null && m.HasProperty(EmissionId) ? m.GetColor(EmissionId) : Color.black;
            }
            if (visualRoot != null) visualBaseLocalPos = visualRoot.localPosition;
        }

        void LateUpdate()
        {
            smoothDistress = Mathf.MoveTowards(smoothDistress, vitality.Distress, Time.deltaTime * 0.8f);
            ApplyBody(smoothDistress);
            ApplyTremble(smoothDistress);
            ApplySound(smoothDistress);
        }

        void ApplyBody(float d)
        {
            float dull = Mathf.SmoothStep(0f, 1f, d);
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                var r = bodyRenderers[i];
                if (r == null) continue;
                Color c = Color.Lerp(healthyColors[i], dullColor, dull * 0.85f);
                c.a = healthyColors[i].a;
                CurrentBodyColor = c;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                block.SetColor(ColorId, c);
                block.SetColor(EmissionId, healthyEmission[i] * (1f - dull));
                r.SetPropertyBlock(block);
            }
        }

        void ApplyTremble(float d)
        {
            if (visualRoot == null) return;
            // Le tremblement ne commence qu'une fois le malaise sensible.
            float amp = trembleAmplitude * Mathf.Clamp01((d - 0.15f) / 0.85f);
            float t = Time.time * trembleFrequency;
            Vector3 jitter = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f,
                                         Mathf.PerlinNoise(0.7f, t) - 0.5f,
                                         Mathf.PerlinNoise(t, t) - 0.5f) * (2f * amp);
            visualRoot.localPosition = visualBaseLocalPos + jitter;
        }

        void ApplySound(float d)
        {
            if (heartbeat == null) return;
            heartbeat.pitch = Mathf.Lerp(healthyBeatPitch, exhaustedBeatPitch, d);
            heartbeat.volume = Mathf.Lerp(0.8f, 0.25f, d);
        }

        public void SetHeartbeat(AudioSource src) => heartbeat = src;
        public void SetVisualRoot(Transform t) { visualRoot = t; if (t != null) visualBaseLocalPos = t.localPosition; }
    }
}
