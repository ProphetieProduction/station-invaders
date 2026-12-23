using UnityEngine;

namespace StationInvaders.Chemistry
{
    /// <summary>
    /// Small crackle inside the glue body while it holds an electric charge (level design 9.6).
    /// A few short line segments flicker; no particles, cheap for PICO OS 6.
    /// </summary>
    [RequireComponent(typeof(GlueChemistry))]
    public class GlueChargeCrackle : MonoBehaviour
    {
        public int segments = 3;
        public float radius = 0.018f;
        public Color color = new Color(0.75f, 0.92f, 1f, 1f);

        GlueChemistry chemistry;
        LineRenderer[] lines;
        Material mat;

        void Awake()
        {
            chemistry = GetComponent<GlueChemistry>();
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            lines = new LineRenderer[Mathf.Max(1, segments)];
            for (int i = 0; i < lines.Length; i++)
            {
                var go = new GameObject("Crackle_" + i);
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.positionCount = 3;
                lr.startWidth = 0.0012f;
                lr.endWidth = 0.0006f;
                lr.sharedMaterial = mat;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.enabled = false;
                lines[i] = lr;
            }
        }

        void LateUpdate()
        {
            float c = chemistry != null ? chemistry.Crackle01 : 0f;
            bool on = c > 0.02f;
            for (int i = 0; i < lines.Length; i++)
            {
                var lr = lines[i];
                bool flicker = on && Random.value < 0.35f + 0.6f * c;
                lr.enabled = flicker;
                if (!flicker) continue;
                Vector3 a = Random.insideUnitSphere * radius;
                Vector3 b = a + Random.insideUnitSphere * radius * 0.6f;
                Vector3 d = b + Random.insideUnitSphere * radius * 0.6f;
                lr.SetPosition(0, a);
                lr.SetPosition(1, b);
                lr.SetPosition(2, d);
            }
        }
    }
}
