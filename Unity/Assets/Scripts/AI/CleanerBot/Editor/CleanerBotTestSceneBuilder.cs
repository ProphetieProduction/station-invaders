using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StationInvaders.CleanerBot;
using StationInvaders.Crew;

/// <summary>
/// Builds the cleaner robot test scene (T-000821): floor, back wall and ceiling plate for the magnetic rounds,
/// patrol waypoints, a placeholder glue and the placeholder robot Prop_CleanerBot (generic, no logo).
/// Unity.exe -batchmode -quit -projectPath &lt;Unity folder&gt; -executeMethod CleanerBotTestSceneBuilder.Build -logFile Logs/cleanerbot-build.log
/// Does not touch EditorBuildSettings, BootTest or any other scene.
/// </summary>
public static class CleanerBotTestSceneBuilder
{
    const string Dir = "Assets/Scripts/AI/CleanerBot";
    const string MatDir = Dir + "/Materials";
    public const string ScenePath = "Assets/Scenes/CleanerBotTest.unity";

    static readonly Color Ivory = Hex(0xDED6C4);
    static readonly Color Steel = Hex(0xC8C5BD);
    static readonly Color Enamel = Hex(0xA93926);
    static readonly Color Graphite = Hex(0x33302D);
    static readonly Color AquaMint = new Color(0.62f, 0.91f, 0.85f, 0.72f);
    static readonly Color CoffeeBrown = new Color(0.36f, 0.22f, 0.12f);
    static readonly Color WarmGold = new Color(1.0f, 0.86f, 0.66f);
    static readonly Color Marker = new Color(0.95f, 0.75f, 0.35f);

    static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
    static void Log(string s) => Debug.Log("[CleanerBotTestSceneBuilder] " + s);

    public static void Build()
    {
        EnsureFolder(MatDir);
        var floor = Mat("Cleaner_Floor", Ivory);
        var wall = Mat("Cleaner_Wall", Enamel);
        var steel = Mat("Cleaner_Steel", Steel);
        var graphite = Mat("Cleaner_Graphite", Graphite);
        var glue = Mat("Cleaner_Glue", AquaMint, true);
        var coffee = Mat("Cleaner_Coffee", CoffeeBrown);
        var marker = Mat("Cleaner_Waypoint", Marker);
        BuildScene(floor, wall, steel, graphite, glue, coffee, marker);
        AssetDatabase.SaveAssets();
        Log("Done.");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Material Mat(string name, Color c, bool transparent = false)
    {
        string p = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, p);
        }
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (transparent)
        {
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        if (!keepCollider)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        return go;
    }

    static Transform Waypoint(string name, Transform parent, Vector3 pos, Vector3 normal, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
        Prim(PrimitiveType.Cylinder, "Marker", go.transform, new Vector3(0f, 0.001f, 0f), new Vector3(0.05f, 0.0008f, 0.05f), mat, false);
        return go.transform;
    }

    static void BuildScene(Material floor, Material wall, Material steel, Material graphite, Material glueMat, Material coffee, Material marker)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var lightGo = new GameObject("Directional_BayWarm");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = WarmGold;
        light.intensity = 1.15f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(48f, 200f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.48f, 0.40f);

        var camGo = new GameObject("Camera_Test");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.86f, 0.72f, 0.48f);
        cam.nearClipPlane = 0.01f;
        cam.fieldOfView = 50f;
        camGo.transform.position = new Vector3(0f, 1.9f, -3.0f);
        camGo.transform.LookAt(new Vector3(0f, 0.25f, 0.3f));
        camGo.tag = "MainCamera";

        // Surfaces: floor (top at y = 0), back wall (front face at z = 1.2), ceiling plate (underside at y = 1.0).
        Prim(PrimitiveType.Cube, "Floor", null, new Vector3(0f, -0.05f, 0f), new Vector3(4.4f, 0.1f, 2.6f), floor);
        Prim(PrimitiveType.Cube, "Wall_Back", null, new Vector3(0f, 0.5f, 1.25f), new Vector3(4.4f, 1.0f, 0.1f), wall);
        Prim(PrimitiveType.Cube, "Ceiling_Plate", null, new Vector3(0f, 1.04f, 0.75f), new Vector3(4.4f, 0.08f, 1.1f), steel);
        Prim(PrimitiveType.Cube, "Prop_Crate", null, new Vector3(-1.9f, 0.15f, -1.0f), new Vector3(0.3f, 0.3f, 0.3f), graphite);

        var wps = new GameObject("PatrolWaypoints").transform;
        var list = new Transform[]
        {
            Waypoint("WP_01_Floor", wps, new Vector3(-1.3f, 0f, -0.7f), Vector3.up, marker),
            Waypoint("WP_02_Floor", wps, new Vector3(1.3f, 0f, -0.7f), Vector3.up, marker),
            Waypoint("WP_03_Floor", wps, new Vector3(1.3f, 0f, 0.9f), Vector3.up, marker),
            Waypoint("WP_04_Wall", wps, new Vector3(1.3f, 0.45f, 1.2f), Vector3.back, marker),
            Waypoint("WP_05_Wall", wps, new Vector3(-1.3f, 0.45f, 1.2f), Vector3.back, marker),
            Waypoint("WP_06_Floor", wps, new Vector3(-1.3f, 0f, 0.9f), Vector3.up, marker),
        };

        // Placeholder glue, about 6 cm.
        var glueGo = new GameObject("Glue");
        glueGo.transform.position = new Vector3(0f, 0.025f, -0.1f);
        var visual = new GameObject("GlueVisual");
        visual.transform.SetParent(glueGo.transform, false);
        Prim(PrimitiveType.Sphere, "Body", visual.transform, Vector3.zero, new Vector3(0.06f, 0.045f, 0.055f), glueMat, false);
        Prim(PrimitiveType.Sphere, "Eye_L", visual.transform, new Vector3(-0.012f, 0.012f, 0.022f), Vector3.one * 0.012f, graphite, false);
        Prim(PrimitiveType.Sphere, "Eye_R", visual.transform, new Vector3(0.012f, 0.012f, 0.022f), Vector3.one * 0.012f, graphite, false);
        var presence = glueGo.AddComponent<GluePresence>();
        presence.isInTheOpen = true;
        var target = glueGo.AddComponent<CleanerBotGlueTarget>();
        glueGo.SetActive(false);

        // Placeholder magnetic cleaner robot.
        var botGo = new GameObject("Prop_CleanerBot");
        botGo.transform.position = new Vector3(-1.3f, 0.002f, -0.7f);
        botGo.transform.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
        var motor = botGo.AddComponent<CleanerBotMotor>();
        var bot = botGo.AddComponent<CleanerBot>();
        bot.patrolPoints.AddRange(list);
        bot.glue = target;
        botGo.AddComponent<CleanerBotPlaceholderVisual>();
        var receiver = botGo.AddComponent<CleanerBotChargeReceiver>();
        receiver.bot = bot;
        receiver.receiveDistance = 0.26f;

        var checkGo = new GameObject("CleanerBotCheck");
        var check = checkGo.AddComponent<CleanerBotCheck>();
        check.bot = bot;
        check.glue = target;
        check.captureCamera = cam;
        check.coffeeMaterial = coffee;

        EditorSceneManager.SaveScene(scene, ScenePath);
        Log("Scene saved: " + ScenePath);
    }
}
