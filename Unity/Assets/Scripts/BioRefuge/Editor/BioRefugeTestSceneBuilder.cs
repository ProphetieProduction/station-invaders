using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using StationInvaders.BioRefuge;

namespace StationInvaders.BioRefuge.EditorTools
{
    /// <summary>
    /// Construit la scène de test BioRefugeTest : un humain factice mobile (aura ~3 m),
    /// une plante Prop_BioPlant (relais ~1 m), une serre Zone_Greenhouse (~2,5 m) et une glue de 6 cm.
    /// Rejouable : Unity.exe -batchmode -executeMethod StationInvaders.BioRefuge.EditorTools.BioRefugeTestSceneBuilder.Build
    /// </summary>
    public static class BioRefugeTestSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/BioRefugeTest.unity";
        const string MatDir = "Assets/Scripts/BioRefuge/Materials";
        const string HumanFbx = "Assets/Models/Characters/Astronaut/Astronaut_Equipage.fbx";
        const string PlantFbx = "Assets/Models/Props/StationKit/Prop_BioPlant.fbx";
        const string GlueFbx = "Assets/Models/Glue/CandidatA/Glue_CandidatA.fbx";
        const string SourceModels = "../../Assets/Models";

        static void Log(string s) => Debug.Log("[BioRefugeTestSceneBuilder] " + s);

        [MenuItem("Station Invaders/BioRefuge/Construire la scène de test")]
        public static void Build()
        {
            CopyModelsIfMissing();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lumière chaude venant de la baie (ref-07).
            var lightGo = new GameObject("Lumiere_Baie_Venus");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.86f, 0.66f);
            light.intensity = 1.3f;
            lightGo.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.47f, 0.36f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.34f, 0.28f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.16f, 0.14f);

            var floorMat = Mat("BioRefuge_Sol", new Color(0.45f, 0.43f, 0.39f), false);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Sol_Test";
            floor.transform.localScale = new Vector3(16f, 0.1f, 10f);
            floor.transform.position = new Vector3(0f, -0.05f, 0f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // --- Humain factice mobile ---
            var human = new GameObject("Dummy_Astronaut");
            human.transform.position = new Vector3(-4f, 0f, 0f);
            var humanModel = InstantiateModel(HumanFbx, "Astronaut_Equipage", human.transform);
            if (humanModel == null)
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Astronaut_Equipage";
                body.transform.SetParent(human.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.875f, 0f);
                body.transform.localScale = new Vector3(0.45f, 0.875f, 0.45f);
                body.GetComponent<Renderer>().sharedMaterial = Mat("BioRefuge_Humain", new Color(0.73f, 0.67f, 0.55f), false);
            }
            var aura = BioRefugeSource.AttachToHuman(human, BioRefugeSource.HumanRadius);
            var mover = human.AddComponent<DummyAstronautMover>();
            mover.SetPath(new Vector3(-4f, 0f, 0f), new Vector3(-1f, 0f, 1.5f), 0.5f);

            // --- Plante en bocal (relais) ---
            var plant = new GameObject("Prop_BioPlant");
            plant.transform.position = new Vector3(2.5f, 0f, -1.5f);
            var plantModel = InstantiateModel(PlantFbx, "Prop_BioPlant_Modele", plant.transform);
            if (plantModel == null)
            {
                var jar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                jar.name = "Prop_BioPlant_Modele";
                jar.transform.SetParent(plant.transform, false);
                jar.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                jar.transform.localScale = new Vector3(0.18f, 0.15f, 0.18f);
                jar.GetComponent<Renderer>().sharedMaterial = Mat("BioRefuge_Plante", new Color(0.35f, 0.62f, 0.32f), false);
            }
            plant.AddComponent<BioRefugeSource>().Configure(BioRefugeKind.BioPlant);

            // --- Serre (îlot-refuge) ---
            var greenhouse = new GameObject("Zone_Greenhouse");
            greenhouse.transform.position = new Vector3(5.5f, 0f, 2.5f);
            var gh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gh.name = "Zone_Greenhouse_Volume";
            gh.transform.SetParent(greenhouse.transform, false);
            gh.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            gh.transform.localScale = new Vector3(1.2f, 1.8f, 0.8f);
            gh.GetComponent<Renderer>().sharedMaterial = Mat("BioRefuge_Serre", new Color(0.55f, 0.75f, 0.5f, 0.35f), true);
            greenhouse.AddComponent<BioRefugeSource>().Configure(BioRefugeKind.Greenhouse);

            // --- Glue ---
            var glue = new GameObject("Glue");
            glue.transform.position = new Vector3(-3.2f, 0.0f, 0.3f);
            var visual = new GameObject("Glue_Visuel").transform;
            visual.SetParent(glue.transform, false);
            var glueModel = InstantiateModel(GlueFbx, "Glue_CandidatA", visual);
            if (glueModel == null)
            {
                var blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                blob.name = "Glue_CandidatA";
                blob.transform.SetParent(visual, false);
                blob.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                blob.transform.localScale = new Vector3(0.07f, 0.06f, 0.07f);
                glueModel = blob;
            }
            foreach (var r in glueModel.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = Mat("BioRefuge_Glue", new Color(0.62f, 0.93f, 0.84f, 0.75f), true);

            var vitality = glue.AddComponent<GlueVitality>();
            var feedback = glue.AddComponent<GlueVitalityFeedback>();
            feedback.SetVisualRoot(visual);
            var audio = glue.AddComponent<AudioSource>();
            glue.AddComponent<GlueHeartbeatSynth>();
            feedback.SetHeartbeat(audio);
            glue.AddComponent<BioRefugeTestGlueDriver>();

            // --- Caméra à hauteur de glue, reculée pour voir la scène de test ---
            var camGo = new GameObject("Camera_Test");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.01f;
            cam.fieldOfView = 55f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.11f, 0.10f);
            camGo.transform.position = new Vector3(-1f, 3.2f, -7.5f);
            camGo.transform.LookAt(new Vector3(0.5f, 0.5f, 0f));
            camGo.AddComponent<AudioListener>();
            camGo.tag = "MainCamera";

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Log("Scène écrite : " + ScenePath + " (humain=" + (humanModel ? "modèle" : "capsule") +
                ", plante=" + (plantModel ? "modèle" : "cylindre") + ")");
        }

        static void CopyModelsIfMissing()
        {
            // Copie les FBX livrés par les autres tâches (lecture seule de leur dossier) dans le projet Unity.
            CopyOne(SourceModels + "/Characters/Astronaut/Astronaut_Equipage.fbx", HumanFbx);
            CopyOne(SourceModels + "/Props/StationKit/Prop_BioPlant.fbx", PlantFbx);
            CopyOne(SourceModels + "/Glue/CandidatA/Glue_CandidatA.fbx", GlueFbx);
        }

        static void CopyOne(string from, string to)
        {
            var src = Path.GetFullPath(Path.Combine(Application.dataPath, from));
            if (File.Exists(to)) return;
            if (!File.Exists(src)) { Log("Modèle absent, substitut primitif : " + src); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            File.Copy(src, to);
            Log("Copié " + src + " -> " + to);
        }

        static GameObject InstantiateModel(string path, string name, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            return go;
        }

        static Material Mat(string name, Color c, bool transparent)
        {
            Directory.CreateDirectory(MatDir);
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", transparent ? 0.85f : 0.35f);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
