using UnityEngine;

namespace StationInvaders.Locomotion
{
    /// <summary>
    /// VR comfort for the glue (level design section 11): a soft vignette during throws, drifts and snap turns,
    /// and snap turn / smooth turn choice. The vignette is a small quad parented to the camera, so it works in stereo.
    /// </summary>
    public class GlueComfort : MonoBehaviour
    {
        public GlueSurfaceLocomotion locomotion;
        public Camera viewCamera;
        [Tooltip("Enable the comfort vignette.")]
        public bool vignetteEnabled = true;
        [Range(0f, 1f)] public float flightVignette = 0.75f;
        [Range(0f, 1f)] public float snapVignette = 0.45f;
        [Range(0f, 1f)] public float chargeVignette = 0.2f;
        public float fadeSpeed = 3.5f;
        [Tooltip("Distance of the vignette quad in front of the eyes (m). Must be beyond the near clip (0.5 cm).")]
        public float quadDistance = 0.03f;

        public float CurrentStrength { get; private set; }

        Transform quad;
        Material mat;
        static readonly int StrengthId = Shader.PropertyToID("_Strength");

        void Start()
        {
            if (viewCamera == null) viewCamera = Camera.main;
            if (locomotion == null) locomotion = GetComponentInParent<GlueSurfaceLocomotion>();
            if (viewCamera == null) return;
            var shader = Shader.Find("StationInvaders/ComfortVignette");
            if (shader == null) { Debug.LogWarning("[GlueComfort] vignette shader missing"); return; }
            mat = new Material(shader);
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "ComfortVignette";
            Destroy(go.GetComponent<Collider>());
            quad = go.transform; go.layer = 2;
            quad.SetParent(viewCamera.transform, false);
            quad.localPosition = new Vector3(0f, 0f, quadDistance);
            quad.localRotation = Quaternion.identity;
            quad.localScale = new Vector3(quadDistance * 4f, quadDistance * 4f, 1f);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            mat.SetFloat(StrengthId, 0f);
        }

        void LateUpdate()
        {
            if (mat == null || locomotion == null) return;
            float target = 0f;
            if (vignetteEnabled)
            {
                if (locomotion.State == GlueLocomotionState.Flying) target = flightVignette;
                else if (locomotion.State == GlueLocomotionState.Reattaching) target = flightVignette * 0.4f;
                if (locomotion.SnapInProgress) target = Mathf.Max(target, snapVignette);
                if (locomotion.IsCharging) target = Mathf.Max(target, chargeVignette * locomotion.Charge01);
            }
            CurrentStrength = Mathf.MoveTowards(CurrentStrength, target, fadeSpeed * Time.deltaTime);
            mat.SetFloat(StrengthId, CurrentStrength);
        }
    }

}
