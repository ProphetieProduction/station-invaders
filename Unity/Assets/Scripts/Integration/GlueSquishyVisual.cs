using UnityEngine;

namespace StationInvaders.Integration
{
    /// <summary>
    /// Visuel de la glue jouable : petit nuage gelatineux venusien, creme-peche, translucide,
    /// avec les shape keys gonfle / ecrase attendues par GlueShapeKeys. Pas le candidat A.
    /// </summary>
    public static class GlueSquishyVisual
    {
        public static GameObject Create(Transform parent, Material body, Material eye, Material highlight, Material mouth, Material core, Mesh mesh)
        {
            var root = new GameObject("Glue_Squishy");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;

            var bodyGo = new GameObject("Glue_Body");
            bodyGo.transform.SetParent(root.transform, false);
            var smr = bodyGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.sharedMaterial = body;
            smr.updateWhenOffscreen = true;

            AddSphere(root.transform, "Glue_Core", core, new Vector3(0f, 0.028f, 0.002f), new Vector3(0.026f, 0.022f, 0.024f));
            AddSphere(root.transform, "Glue_Eye_L", eye, new Vector3(-0.011f, 0.034f, 0.019f), new Vector3(0.011f, 0.015f, 0.008f));
            AddSphere(root.transform, "Glue_Eye_R", eye, new Vector3(0.011f, 0.034f, 0.019f), new Vector3(0.011f, 0.015f, 0.008f));
            AddSphere(root.transform, "Glue_EyeHighlight_L", highlight, new Vector3(-0.0086f, 0.0385f, 0.023f), new Vector3(0.0034f, 0.0044f, 0.0024f));
            AddSphere(root.transform, "Glue_EyeHighlight_R", highlight, new Vector3(0.0134f, 0.0385f, 0.023f), new Vector3(0.0034f, 0.0044f, 0.0024f));
            AddSphere(root.transform, "Glue_Mouth", mouth, new Vector3(0f, 0.022f, 0.0235f), new Vector3(0.011f, 0.0026f, 0.003f));
            AddSphere(root.transform, "Glue_Cheek_L", mouth, new Vector3(-0.017f, 0.026f, 0.019f), new Vector3(0.0055f, 0.0032f, 0.0022f));
            AddSphere(root.transform, "Glue_Cheek_R", mouth, new Vector3(0.017f, 0.026f, 0.019f), new Vector3(0.0055f, 0.0032f, 0.0022f));
            return root;
        }

        static void AddSphere(Transform parent, string name, Material mat, Vector3 localPos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        public static Mesh BuildBodyMesh()
        {
            const int seg = 32;
            const int rings = 20;
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            for (int y = 0; y <= rings; y++)
            {
                float v = y / (float)rings;
                float phi = v * Mathf.PI;
                for (int x = 0; x <= seg; x++)
                {
                    float u = x / (float)seg;
                    float th = u * Mathf.PI * 2f;
                    float sx = Mathf.Sin(phi) * Mathf.Cos(th);
                    float sy = Mathf.Cos(phi);
                    float sz = Mathf.Sin(phi) * Mathf.Sin(th);
                    Vector3 p = new Vector3(sx * 0.031f, (sy * 0.5f + 0.5f) * 0.060f, sz * 0.029f);
                    if (p.y < 0.014f)
                    {
                        float k = Mathf.InverseLerp(0.014f, 0f, p.y);
                        p.x *= 1f + 0.06f * k;
                        p.z *= 1f + 0.06f * k;
                        p.y = Mathf.Lerp(p.y, 0.004f, k * 0.35f);
                    }
                    verts.Add(p);
                }
            }
            int stride = seg + 1;
            for (int y = 0; y < rings; y++)
            {
                for (int x = 0; x < seg; x++)
                {
                    int a = y * stride + x;
                    int b = a + stride;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            }
            var mesh = new Mesh { name = "Glue_Squishy" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var gonfle = new Vector3[verts.Count];
            var ecrase = new Vector3[verts.Count];
            var zero = new Vector3[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 p = verts[i];
                Vector3 g = new Vector3(p.x * 1.34f, p.y * 1.40f, p.z * 1.34f);
                gonfle[i] = g - p;
                Vector3 e = new Vector3(p.x * 1.30f, 0.004f + (p.y - 0.004f) * 0.70f, p.z * 1.30f);
                ecrase[i] = e - p;
            }
            mesh.AddBlendShapeFrame("gonfle", 100f, gonfle, zero, zero);
            mesh.AddBlendShapeFrame("ecrase", 100f, ecrase, zero, zero);
            return mesh;
        }
    }
}
