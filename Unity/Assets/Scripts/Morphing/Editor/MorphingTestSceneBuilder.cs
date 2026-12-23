using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using StationInvaders.Morphing;

namespace StationInvaders.Morphing.EditorTools
{
    /// <summary>
    /// Construit la scène de test MorphingTest : glue (shape keys gonfle/ecrase), fente calibrée sous une porte,
    /// fissure, surfaces réfléchissantes marquées RF, panneau de camouflage.
    /// Le modèle de glue affiché est un support de test interchangeable : cette tâche ne choisit pas le modèle final.
    /// Rejouable : Unity.exe -batchmode -quit -projectPath Unity -executeMethod StationInvaders.Morphing.EditorTools.MorphingTestSceneBuilder.Build
    /// </summary>
    public static class MorphingTestSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/MorphingTest.unity";
        public const string MatDir = "Assets/Scripts/Morphing/Materials";
        public const string GlueFbx = "Assets/Models/Glue/CandidatA/Glue_CandidatA.fbx";
        /// <summary>Hauteur libre sous la porte : entre 4,2 cm (écrasée) et 6 cm (repos).</summary>
        public const float SlotClearance = 0.048f;

        static void Log(string s) { Debug.Log("[MorphingTestSceneBuilder] " + s); }

        [MenuItem("Station Invaders/Morphing/Construire la scène de test")]
        public static void Build()
        {
            if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Lumiere_Baie_Venus");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.86f, 0.66f);
            light.intensity = 1.3f;
            lightGo.transform.rotation = Quaternion.Euler(45f, 200f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.47f, 0.36f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.34f, 0.28f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.16f, 0.14f);

            var floor = Box("Sol_Test", new Vector3(0.6f, -0.05f, 0f), new Vector3(2.4f, 0.1f, 1.6f), Mat("Morphing_Sol", new Color(0.45f, 0.43f, 0.39f), 0.3f, 0f));

            // --- Glue ---
            var glue = new GameObject("Glue");
            glue.transform.position = Vector3.zero;
            glue.transform.rotation = Quaternion.LookRotation(Vector3.back); // dos aux surfaces RF au départ
            var rb = glue.AddComponent<Rigidbody>();
            rb.mass = 0.02f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var col = glue.AddComponent<BoxCollider>();
            col.size = new Vector3(0.045f, 0.06f, 0.045f);
            col.center = new Vector3(0f, 0.03f, 0f);

            var visualRoot = new GameObject("Visual");
            visualRoot.transform.SetParent(glue.transform, false);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(GlueFbx);
            if (model != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                inst.name = "Glue_Modele_Test";
                inst.transform.SetParent(visualRoot.transform, false);
                FitToRestHeight(inst, 0.06f);
            }
            else
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = "Glue_Modele_Test";
                Object.DestroyImmediate(s.GetComponent<Collider>());
                s.transform.SetParent(visualRoot.transform, false);
                s.transform.localScale = new Vector3(0.045f, 0.06f, 0.045f);
                s.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                s.GetComponent<Renderer>().sharedMaterial = Mat("Morphing_Glue", new Color(0.62f, 0.9f, 0.8f), 0.8f, 0f);
                Log("FBX de glue absent : sphère de remplacement.");
            }

            var keys = glue.AddComponent<GlueShapeKeys>();
            var morph = glue.AddComponent<GlueMorphController>();
            morph.visual = visualRoot.transform;
            morph.shapeKeys = keys;
            morph.bodyCollider = col;
            glue.AddComponent<GlueBuoyancy>().morph = morph;
            var startle = glue.AddComponent<GlueReflectionStartle>();
            startle.morph = morph;
            var driver = glue.AddComponent<MorphingTestDriver>();
            driver.morph = morph;
            driver.body = rb;

            var steel = Mat("Morphing_Steel", new Color(0.58f, 0.56f, 0.51f), 0.55f, 0.6f);
            var ivory = Mat("Morphing_Ivory", new Color(0.73f, 0.67f, 0.55f), 0.35f, 0f);
            var graphite = Mat("Morphing_Graphite", new Color(0.12f, 0.11f, 0.10f), 0.3f, 0f);

            // --- Porte avec fente calibrée (passage en +X) ---
            float doorX = 0.40f;
            var door = new GameObject("Porte_Fente_Calibree_4cm8");
            door.transform.position = new Vector3(doorX, 0f, 0f);
            float lintelBottom = SlotClearance;
            float lintelH = 0.16f;
            Child(door, "Linteau", new Vector3(0f, lintelBottom + lintelH * 0.5f, 0f), new Vector3(0.02f, lintelH, 0.30f), ivory);
            Child(door, "Montant_G", new Vector3(0f, 0.10f, -0.17f), new Vector3(0.02f, 0.20f, 0.04f), steel);
            Child(door, "Montant_D", new Vector3(0f, 0.10f, 0.17f), new Vector3(0.02f, 0.20f, 0.04f), steel);

            // --- Fissure étroite (parois latérales, plafond bas à 4,8 cm) sur une voie parallèle ---
            var crack = new GameObject("Fissure_Calibree_4cm8");
            crack.transform.position = new Vector3(doorX, 0f, -0.45f);
            Child(crack, "Plafond", new Vector3(0f, SlotClearance + 0.02f, 0f), new Vector3(0.16f, 0.04f, 0.14f), graphite);
            Child(crack, "Paroi_G", new Vector3(0f, 0.024f, -0.085f), new Vector3(0.16f, 0.048f, 0.03f), graphite);
            Child(crack, "Paroi_D", new Vector3(0f, 0.024f, 0.085f), new Vector3(0.16f, 0.048f, 0.03f), graphite);

            // --- Surfaces réfléchissantes RF ---
            var chrome = Mat("Morphing_Chrome_Mirror", new Color(0.78f, 0.77f, 0.72f), 0.97f, 1f);
            var darkGlass = Mat("Morphing_Glass_Dark", new Color(0.05f, 0.06f, 0.07f), 0.95f, 0.9f);
            // RF2 gobelet inox, à droite de la glue au départ (la glue le regarde quand elle est tournée vers +Z).
            var cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cup.name = "SM_REFL_RF2_Gobelet_Inox";
            cup.transform.position = new Vector3(0f, 0.06f, 0.20f);
            cup.transform.localScale = new Vector3(0.07f, 0.06f, 0.07f);
            cup.GetComponent<Renderer>().sharedMaterial = chrome;
            var rf2 = cup.AddComponent<ReflectiveSurface>();
            rf2.id = ReflectiveSurfaceId.RF2;
            rf2.doubleSided = true;
            rf2.noticeDistance = 0.40f;

            // RF4 miroir de cabine, plus loin sur +Z, derrière une zone dégagée.
            var mirror = Box("SM_REFL_RF4_Miroir_Cabine", new Vector3(0.9f, 0.12f, 0.30f), new Vector3(0.20f, 0.24f, 0.006f), chrome);
            var rf4 = mirror.AddComponent<ReflectiveSurface>();
            rf4.id = ReflectiveSurfaceId.RF4;
            rf4.doubleSided = false;
            mirror.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // face vers -Z
            rf4.noticeDistance = 0.40f;

            // RF1 écran éteint
            var screen = Box("SM_REFL_RF1_Ecran_Eteint", new Vector3(-0.35f, 0.10f, 0.30f), new Vector3(0.22f, 0.14f, 0.008f), darkGlass);
            screen.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var rf1 = screen.AddComponent<ReflectiveSurface>();
            rf1.id = ReflectiveSurfaceId.RF1;
            rf1.doubleSided = false;

            // --- Panneau de camouflage (couleur enamel) ---
            Box("Panneau_Camouflage_Enamel", new Vector3(-0.35f, 0.10f, -0.30f), new Vector3(0.24f, 0.20f, 0.01f), Mat("Morphing_Enamel", new Color(0.66f, 0.23f, 0.16f), 0.5f, 0.1f));

            // --- Caméra d'observation à l'échelle de la glue ---
            var camGo = new GameObject("Camera_Observation");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.005f;
            cam.fieldOfView = 50f;
            camGo.transform.position = new Vector3(-0.12f, 0.10f, -0.22f);
            camGo.transform.LookAt(new Vector3(0.15f, 0.04f, 0.02f));
            camGo.tag = "MainCamera";

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Log("Scène enregistrée : " + ScenePath);
        }

        static void FitToRestHeight(GameObject inst, float targetHeight)
        {
            // Les bornes de renderer englobent toutes les shape keys (gonfle comprise) : on mesure
            // les sommets de la forme de base, en espace monde, sur les maillages eux-mêmes.
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                Accum(mf.sharedMesh, mf.transform, ref minY, ref maxY);
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                Accum(smr.sharedMesh, smr.transform, ref minY, ref maxY);
            float h = maxY - minY;
            if (h > 0.0001f && h < float.MaxValue)
            {
                float k = targetHeight / h;
                if (Mathf.Abs(k - 1f) > 0.005f) inst.transform.localScale *= k;
            }
            minY = float.MaxValue; maxY = float.MinValue;
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                AccumXZ(mf.sharedMesh, mf.transform, ref minX, ref maxX, ref minY, ref maxY, ref minZ, ref maxZ);
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                AccumXZ(smr.sharedMesh, smr.transform, ref minX, ref maxX, ref minY, ref maxY, ref minZ, ref maxZ);
            var p = inst.transform.parent.position;
            inst.transform.position += new Vector3(p.x - (minX + maxX) * 0.5f, p.y - minY, p.z - (minZ + maxZ) * 0.5f);
            Log("Modèle de test : hauteur de base " + h.ToString("F4") + " m, échelle " + inst.transform.localScale.ToString("F3") + ", hauteur posée " + (maxY - minY).ToString("F4") + " m");
        }

        static void Accum(Mesh mesh, Transform t, ref float minY, ref float maxY)
        {
            if (mesh == null) return;
            foreach (var v in mesh.vertices)
            {
                float y = t.TransformPoint(v).y;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
        }

        static void AccumXZ(Mesh mesh, Transform t, ref float minX, ref float maxX, ref float minY, ref float maxY, ref float minZ, ref float maxZ)
        {
            if (mesh == null) return;
            foreach (var v in mesh.vertices)
            {
                var w = t.TransformPoint(v);
                if (w.x < minX) minX = w.x; if (w.x > maxX) maxX = w.x;
                if (w.y < minY) minY = w.y; if (w.y > maxY) maxY = w.y;
                if (w.z < minZ) minZ = w.z; if (w.z > maxZ) maxZ = w.z;
            }
        }

        static GameObject Box(string name, Vector3 pos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        static void Child(GameObject parent, string name, Vector3 localPos, Vector3 scale, Material m)
        {
            var go = Box(name, Vector3.zero, scale, m);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
        }

        static Material Mat(string name, Color c, float smoothness, float metallic)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
