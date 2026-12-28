using UnityEngine;

namespace StationInvaders.Morphing
{
    public enum GlueMorphMode { Repos, Gonfle, Ecrase, Camouflage }

    /// <summary>
    /// Changement de forme de la glue (level design v3, §9.2 et §9.4) :
    /// gonfler (vessie de flottaison), s'aplatir et se tordre (porte, fissure de 2–4 cm),
    /// se faire un peu petite ou grosse (−30 % à +40 %), se camoufler (se mouler à la surface).
    /// Pilote les shape keys standard via <see cref="GlueShapeKeys"/> ; si le modèle n'en a pas,
    /// repli par échelle du visuel. Le collider suit la forme pour que la physique décide du passage.
    /// Ne gère pas la locomotion de base.
    /// </summary>
    [DisallowMultipleComponent]
    public class GlueMorphController : MonoBehaviour
    {
        [Header("Modèle")]
        [Tooltip("Racine visuelle de la glue. Vide : le premier enfant, sinon cet objet.")]
        public Transform visual;
        public GlueShapeKeys shapeKeys;
        [Tooltip("Collider (boîte) redimensionné selon la forme. Vide : celui de cet objet.")]
        public BoxCollider bodyCollider;

        [Header("Dimensions au repos (m)")]
        public float restHeight = 0.060f;
        public float restWidth = 0.045f;
        [Tooltip("Hauteur relative de la forme « ecrase » (2,0 cm / 6,0 cm = 1/3 pour passer sous les poignées IVA de 3,8 cm).")]
        public float squashHeightFactor = 1f / 3f;
        [Tooltip("Élargissement relatif de la forme « ecrase » à volume constant (sqrt(3) ≈ 1,7321).")]
        public float squashWidthFactor = 1.7320508f;
        [Tooltip("Hauteur relative de la forme « gonfle » (8,4 cm / 6 cm = 1,40).")]
        public float inflateHeightFactor = 1.40f;
        public float inflateWidthFactor = 1.40f;

        [Header("Taille (−30 % à +40 %)")]
        public float minSize = 0.70f;
        public float maxSize = 1.40f;

        [Header("Torsion et camouflage")]
        [Tooltip("Angle maximal de torsion autour de l'axe avant, en degrés.")]
        public float maxTwistAngle = 40f;
        [Tooltip("Aplatissement ajouté par le camouflage (se mouler contre la surface).")]
        [Range(0f, 1f)] public float camouflageFlatten = 0.55f;
        [Tooltip("Part de la couleur de la surface prise par le camouflage.")]
        [Range(0f, 1f)] public float camouflageTint = 0.75f;
        public float camouflageProbeDistance = 0.08f;
        public LayerMask surfaceMask = ~0;

        [Header("Douceur")]
        [Tooltip("Vitesse de transition des formes (unités par seconde).")]
        public float morphSpeed = 2.2f;
        public float twistSpeed = 3f;

        [Header("Cibles (pilotées par le joueur, l'IA ou le test)")]
        [Range(0f, 1f)] public float inflateTarget;
        [Range(0f, 1f)] public float flattenTarget;
        [Range(-1f, 1f)] public float twistTarget;
        [Range(0.7f, 1.4f)] public float sizeTarget = 1f;
        public bool camouflageTarget;

        public float Inflate01 { get; private set; }
        public float Flatten01 { get; private set; }
        public float Twist { get; private set; }
        public float SizeScale { get; private set; }
        public float Camouflage01 { get; private set; }
        /// <summary>Hauteur physique actuelle de la glue (collider), en mètres.</summary>
        public float CurrentHeight { get; private set; }
        public float CurrentWidth { get; private set; }
        /// <summary>Rapport de volume courant (w^2 * h / volume repos) ; proche de 1 en aplatissement 2 cm.</summary>
        public float CurrentVolumeRatio { get; private set; } = 1f;
        /// <summary>Vrai si la hauteur physique actuelle passe sous le dégagement indiqué (ex. 0,038 m sous poignée IVA).</summary>
        public bool CanPassUnderClearance(float clearanceMeters, float safetyMargin = 0.002f) => CurrentHeight + safetyMargin <= clearanceMeters;
        public bool UsedFallbackScale { get; private set; }
        public Color CamouflageSurfaceColor { get; private set; }
        public bool CamouflageSurfaceFound { get; private set; }

        /// <summary>Décalage et écrasement ajoutés par le sursaut (lus par <see cref="GlueReflectionStartle"/>).</summary>
        [HideInInspector] public Vector3 startleOffset;
        [HideInInspector] public float startleSquash;

        public GlueMorphMode Mode
        {
            get
            {
                if (Inflate01 > 0.5f) return GlueMorphMode.Gonfle;
                if (Camouflage01 > 0.5f) return GlueMorphMode.Camouflage;
                if (Flatten01 > 0.5f) return GlueMorphMode.Ecrase;
                return GlueMorphMode.Repos;
            }
        }

        Vector3 visualBaseScale = Vector3.one;
        Vector3 visualBasePosition;
        Quaternion visualBaseRotation = Quaternion.identity;
        Renderer[] visualRenderers;
        MaterialPropertyBlock block;
        Color lastTint = Color.clear;
        float lastTintAmount = -1f;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        void Awake()
        {
            if (visual == null) visual = transform.childCount > 0 ? transform.GetChild(0) : transform;
            if (shapeKeys == null) shapeKeys = GetComponent<GlueShapeKeys>();
            if (shapeKeys == null) shapeKeys = gameObject.AddComponent<GlueShapeKeys>();
            if (bodyCollider == null) bodyCollider = GetComponent<BoxCollider>();
            visualBaseScale = visual.localScale;
            visualBasePosition = visual.localPosition;
            visualBaseRotation = visual.localRotation;
            SizeScale = 1f;
            visualRenderers = visual.GetComponentsInChildren<Renderer>(true);
            block = new MaterialPropertyBlock();
            ApplyShape(true);
        }

        // ---- API ----
        public void SetInflate(float v) { inflateTarget = Mathf.Clamp01(v); if (inflateTarget > 0f) { flattenTarget = 0f; camouflageTarget = false; } }
        public void Inflate() { SetInflate(1f); }
        public void Deflate() { inflateTarget = 0f; }
        public void SetFlatten(float v) { flattenTarget = Mathf.Clamp01(v); if (flattenTarget > 0f) inflateTarget = 0f; }
        public void Flatten() { SetFlatten(1f); }
        public void SetTwist(float v) { twistTarget = Mathf.Clamp(v, -1f, 1f); }
        /// <summary>Taille voulue, en facteur (0,70 = −30 %, 1,40 = +40 %).</summary>
        public void SetSize(float scale) { sizeTarget = Mathf.Clamp(scale, minSize, maxSize); }
        public void SetCamouflage(bool on) { camouflageTarget = on; if (on) inflateTarget = 0f; }
        public void ResetShape() { inflateTarget = 0f; flattenTarget = 0f; twistTarget = 0f; sizeTarget = 1f; camouflageTarget = false; }

        void Update()
        {
            float dt = Time.deltaTime;
            Inflate01 = Mathf.MoveTowards(Inflate01, inflateTarget, morphSpeed * dt);
            Flatten01 = Mathf.MoveTowards(Flatten01, flattenTarget, morphSpeed * dt);
            Camouflage01 = Mathf.MoveTowards(Camouflage01, camouflageTarget ? 1f : 0f, morphSpeed * dt);
            Twist = Mathf.MoveTowards(Twist, twistTarget, twistSpeed * dt);
            SizeScale = Mathf.MoveTowards(SizeScale, Mathf.Clamp(sizeTarget, minSize, maxSize), morphSpeed * 0.5f * dt);
            ApplyShape(false);
        }

        void LateUpdate()
        {
            // Le sursaut peut changer après Update ; on repose le visuel à chaque image.
            PoseVisual();
        }

        void ApplyShape(bool instant)
        {
            if (instant)
            {
                Inflate01 = inflateTarget;
                Flatten01 = flattenTarget;
                Camouflage01 = camouflageTarget ? 1f : 0f;
                SizeScale = Mathf.Clamp(sizeTarget, minSize, maxSize);
                Twist = twistTarget;
            }

            float squash = Mathf.Max(Flatten01, Camouflage01 * camouflageFlatten);
            float inflate = Inflate01 * (1f - squash);
            shapeKeys.Apply(inflate, squash);
            UsedFallbackScale = !shapeKeys.HasShapeKeys;

            float hRatio = Mathf.Lerp(1f, squashHeightFactor, squash);
            // Volume-preserving horizontal spread during flatten-to-2cm: w^2 * h == 1.
            float wRatio = squash > 0.0001f ? (1f / Mathf.Sqrt(Mathf.Max(0.15f, hRatio))) : 1f;
            float h = hRatio * Mathf.Lerp(1f, inflateHeightFactor, inflate) * SizeScale;
            float w = wRatio * Mathf.Lerp(1f, inflateWidthFactor, inflate) * SizeScale;
            CurrentVolumeRatio = wRatio * wRatio * hRatio;
            // La torsion affine un peu la silhouette de face : aide à se faufiler, sans changer la hauteur.
            w *= Mathf.Lerp(1f, 0.9f, Mathf.Abs(Twist));
            CurrentHeight = restHeight * h;
            CurrentWidth = restWidth * w;

            if (bodyCollider != null)
            {
                bodyCollider.size = new Vector3(restWidth * w, restHeight * h, restWidth * w);
                bodyCollider.center = new Vector3(0f, restHeight * h * 0.5f, 0f);
            }
            PoseVisual();
            ApplyTint();
        }

        void PoseVisual()
        {
            if (visual == null) return;
            float squash = Mathf.Max(Flatten01, Camouflage01 * camouflageFlatten);
            float inflate = Inflate01 * (1f - squash);
            Vector3 s = visualBaseScale * SizeScale;
            if (UsedFallbackScale || (shapeKeys != null && !shapeKeys.HasShapeKeys))
            {
                s = Vector3.Scale(s, new Vector3(
                    Mathf.Lerp(1f, squashWidthFactor, squash) * Mathf.Lerp(1f, inflateWidthFactor, inflate),
                    Mathf.Lerp(1f, squashHeightFactor, squash) * Mathf.Lerp(1f, inflateHeightFactor, inflate),
                    Mathf.Lerp(1f, squashWidthFactor, squash) * Mathf.Lerp(1f, inflateWidthFactor, inflate)));
            }
            // Écrasement bref du sursaut.
            float st = Mathf.Clamp01(startleSquash);
            s = Vector3.Scale(s, new Vector3(1f + 0.18f * st, 1f - 0.22f * st, 1f + 0.18f * st));

            // La torsion se fait autour de l'axe avant de la glue, et penche légèrement le corps.
            Quaternion twistRot = Quaternion.AngleAxis(Twist * maxTwistAngle, Vector3.forward)
                                  * Quaternion.AngleAxis(Twist * maxTwistAngle * 0.35f, Vector3.up);
            if (visual == transform)
            {
                visual.localScale = s;
                return;
            }
            visual.localScale = s;
            visual.localRotation = visualBaseRotation * twistRot;
            visual.localPosition = visualBasePosition + startleOffset;
        }

        void ApplyTint()
        {
            if (visualRenderers == null) return;
            Color tint = Color.white;
            float amount = 0f;
            if (Camouflage01 > 0.001f)
            {
                Color c;
                CamouflageSurfaceFound = ProbeSurfaceColor(out c);
                if (CamouflageSurfaceFound) CamouflageSurfaceColor = c;
                tint = CamouflageSurfaceFound ? CamouflageSurfaceColor : Color.white;
                amount = Camouflage01 * camouflageTint;
            }
            if (Mathf.Abs(amount - lastTintAmount) < 0.002f && tint == lastTint) return;
            lastTintAmount = amount;
            lastTint = tint;
            foreach (var r in visualRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                Color baseColor = Color.white;
                var m = r.sharedMaterial;
                if (m != null)
                {
                    if (m.HasProperty(BaseColorId)) baseColor = m.GetColor(BaseColorId);
                    else if (m.HasProperty(ColorId)) baseColor = m.GetColor(ColorId);
                }
                Color result = Color.Lerp(baseColor, new Color(tint.r, tint.g, tint.b, baseColor.a), amount);
                block.SetColor(BaseColorId, result);
                block.SetColor(ColorId, result);
                r.SetPropertyBlock(block);
            }
        }

        bool ProbeSurfaceColor(out Color color)
        {
            color = Color.white;
            Vector3 origin = transform.position + Vector3.up * restHeight * 0.5f;
            RaycastHit hit;
            Vector3[] dirs = { -transform.up, transform.forward, -transform.forward, transform.right, -transform.right };
            float best = float.MaxValue;
            bool found = false;
            foreach (var d in dirs)
            {
                if (!Physics.Raycast(origin, d, out hit, camouflageProbeDistance + restHeight, surfaceMask, QueryTriggerInteraction.Ignore)) continue;
                if (hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.distance >= best) continue;
                var rend = hit.collider.GetComponent<Renderer>();
                if (rend == null || rend.sharedMaterial == null) continue;
                var m = rend.sharedMaterial;
                if (m.HasProperty(BaseColorId)) color = m.GetColor(BaseColorId);
                else if (m.HasProperty(ColorId)) color = m.GetColor(ColorId);
                else continue;
                best = hit.distance;
                found = true;
            }
            return found;
        }
    }
}
