using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StationInvaders.Chemistry;

/// <summary>
/// Builds the chemistry test scene (T-000820): coffee cup, electrical node (Prop_ElecNode), locked door.
/// Unity.exe -batchmode -quit -projectPath &lt;Unity folder&gt; -executeMethod ChemistryTestSceneBuilder.Build -logFile Logs/chemistry-build.log
/// Does not touch EditorBuildSettings, BootTest or any other scene.
/// </summary>
public static class ChemistryTestSceneBuilder
{
    const string ChemDir = "Assets/Scripts/Chemistry";
    const string MatDir = ChemDir + "/Materials";
    public const string ScenePath = "Assets/Scenes/ChemistryTest.unity";

    static readonly Color Enamel = Hex(0xA93926);
    static readonly Color Graphite = Hex(0x33302D);
    static readonly Color Steel = Hex(0xC8C5BD);
    static readonly Color Rubber = Hex(0x272624);
    static readonly Color Ivory = Hex(0xDED6C4);
    static readonly Color Signal = Hex(0xD74724);
    static readonly Color AquaMint = new Color(0.62f, 0.91f, 0.85f, 0.72f);
    static readonly Color CoffeeBrown = new Color(0.36f, 0.22f, 0.12f);
    static readonly Color WarmGold = new Color(1.0f, 0.86f, 0.66f);
    static readonly Color OpenGreen = new Color(0.35f, 0.75f, 0.45f);

    static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
    static void Log(string s) => Debug.Log("[ChemistryTestSceneBuilder] " + s);

    public static void Build()
    {
        EnsureFolder(MatDir);
        var floor = Mat("Chem_Floor", Ivory);
        Mat("Chem_Ivory", Ivory);
        var steel = Mat("Chem_Steel", Steel);
        var graphite = Mat("Chem_Graphite", Graphite);
        var rubber = Mat("Chem_Rubber", Rubber);
        var enamel = Mat("Chem_Enamel", Enamel);
        var coffee = Mat("Chem_Coffee", CoffeeBrown);
        var glue = Mat("Chem_Glue", AquaMint, true);
        var eyes = Mat("Chem_GlueEyes", Graphite);
        var signal = Mat("Chem_Signal", Signal);
        var open = Mat("Chem_Open", OpenGreen);
        BuildScene(floor, steel, graphite, rubber, enamel, coffee, glue, eyes, signal, open);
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

    static void BuildScene(Material floor, Material steel, Material graphite, Material rubber, Material enamel, Material coffee, Material glue, Material eyes, Material signal, Material open)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Warm light from the Venus bay side (ref-07).
        var lightGo = new GameObject("Directional_BayWarm");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = WarmGold;
        light.intensity = 1.15f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(42f, 150f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.48f, 0.40f);

        var camGo = new GameObject("Camera_Test");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.86f, 0.72f, 0.48f);
        cam.nearClipPlane = 0.005f;
        cam.fieldOfView = 50f;
        camGo.transform.position = new Vector3(0.15f, 0.55f, -0.85f);
        camGo.transform.LookAt(new Vector3(0.15f, 0.02f, 0f));
        camGo.tag = "MainCamera";

        // Floor, about 2.6 m x 1.2 m, glue scale props.
        Prim(PrimitiveType.Cube, "Floor", null, new Vector3(0.2f, -0.01f, 0f), new Vector3(2.6f, 0.02f, 1.2f), floor);
        Prim(PrimitiveType.Cube, "Wall_Back", null, new Vector3(0.2f, 0.25f, 0.60f), new Vector3(2.6f, 0.5f, 0.02f), enamel);

        // Coffee cup, about 12 cm, with coffee at the rim height but a drip at glue height on the table side.
        var cup = new GameObject("Prop_CoffeeCup");
        cup.transform.position = new Vector3(-0.55f, 0f, 0.12f);
        Prim(PrimitiveType.Cylinder, "Cup_Body", cup.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.08f, 0.05f, 0.08f), ivoryOr(steel));
        Prim(PrimitiveType.Cylinder, "Cup_Coffee", cup.transform, new Vector3(0f, 0.095f, 0f), new Vector3(0.068f, 0.004f, 0.068f), coffee, false);
        var drop = Prim(PrimitiveType.Sphere, "Coffee_Drop", cup.transform, new Vector3(0.055f, 0.022f, -0.02f), new Vector3(0.03f, 0.018f, 0.03f), coffee, false);
        var source = cup.AddComponent<CoffeeSource>();
        source.coffeeSurface = drop.transform;
        source.absorbDistance = 0.045f;
        source.servings = -1;

        // Electrical node Prop_ElecNode, rack contact.
        var node = new GameObject("Prop_ElecNode");
        node.transform.position = new Vector3(0.45f, 0f, 0.14f);
        Prim(PrimitiveType.Cube, "Panel", node.transform, new Vector3(0f, 0.06f, 0.02f), new Vector3(0.10f, 0.12f, 0.02f), graphite);
        var contact = Prim(PrimitiveType.Cube, "Contact", node.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.03f, 0.03f, 0.012f), steel, false);
        Prim(PrimitiveType.Cube, "Indicator", node.transform, new Vector3(0.03f, 0.09f, 0.008f), new Vector3(0.012f, 0.012f, 0.006f), signal, false);
        var elec = node.AddComponent<ElecNode>();
        elec.contact = contact.transform;
        elec.chargeDistance = 0.055f;

        // Locked door.
        var doorRoot = new GameObject("Door_Locked");
        doorRoot.transform.position = new Vector3(1.05f, 0f, 0f);
        Prim(PrimitiveType.Cube, "Frame_Left", doorRoot.transform, new Vector3(-0.16f, 0.22f, 0f), new Vector3(0.03f, 0.44f, 0.04f), graphite);
        Prim(PrimitiveType.Cube, "Frame_Right", doorRoot.transform, new Vector3(0.16f, 0.22f, 0f), new Vector3(0.03f, 0.44f, 0.04f), graphite);
        Prim(PrimitiveType.Cube, "Frame_Top", doorRoot.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.35f, 0.03f, 0.04f), graphite);
        var panel = Prim(PrimitiveType.Cube, "Panel", doorRoot.transform, new Vector3(0f, 0.20f, 0f), new Vector3(0.28f, 0.40f, 0.02f), steel);
        var lockGo = Prim(PrimitiveType.Cube, "Lock", doorRoot.transform, new Vector3(-0.10f, 0.03f, -0.025f), new Vector3(0.035f, 0.035f, 0.02f), rubber, false);
        var lamp = Prim(PrimitiveType.Sphere, "StatusLight", doorRoot.transform, new Vector3(-0.10f, 0.06f, -0.03f), Vector3.one * 0.014f, signal, false);
        var receiver = lockGo.AddComponent<ChargeReceiver>();
        receiver.receiveDistance = 0.07f;
        receiver.requiredCharge = 0.6f;
        var door = doorRoot.AddComponent<LockedDoor>();
        door.doorLock = receiver;
        door.panel = panel.transform;
        door.openOffset = new Vector3(0f, 0.36f, 0f);
        door.statusLight = lamp.GetComponent<Renderer>();
        door.lockedMaterial = signal;
        door.openMaterial = open;

        // Glue, about 6 cm.
        var glueGo = new GameObject("Glue");
        glueGo.transform.position = new Vector3(-0.90f, 0.03f, -0.02f);
        var visual = new GameObject("GlueVisual");
        visual.transform.SetParent(glueGo.transform, false);
        var body = Prim(PrimitiveType.Sphere, "Body", visual.transform, Vector3.zero, new Vector3(0.06f, 0.045f, 0.055f), glue, false);
        Prim(PrimitiveType.Sphere, "Eye_L", visual.transform, new Vector3(-0.012f, 0.012f, 0.022f), Vector3.one * 0.012f, eyes, false);
        Prim(PrimitiveType.Sphere, "Eye_R", visual.transform, new Vector3(0.012f, 0.012f, 0.022f), Vector3.one * 0.012f, eyes, false);
        var chem = glueGo.AddComponent<GlueChemistry>();
        chem.visualRoot = visual.transform;
        chem.puddleMaterial = coffee;
        glueGo.AddComponent<GlueChargeCrackle>();
        glueGo.AddComponent<ChemistryTestGlueDriver>();
        var check = glueGo.AddComponent<ChemistryCheck>();
        check.chemistry = chem;
        check.door = door;
        check.coffee = source;
        check.node = elec;
        check.captureCamera = cam;

        EditorSceneManager.SaveScene(scene, ScenePath);
        Log("Scene saved: " + ScenePath);
    }

    static Material ivoryOr(Material fallback)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Chem_Ivory.mat");
        return m != null ? m : fallback;
    }
}
