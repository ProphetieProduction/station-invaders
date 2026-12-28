using System.IO;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using StationInvaders.Locomotion;

/// <summary>Builds the locomotion test scene (T-000817) and builds an Android APK of it for the PICO emulator.</summary>
public static class LocomotionTestSetup
{
    const string ScenePath = "Assets/Scenes/LocomotionTest.unity";
    const string MatDir = "Assets/Scripts/Locomotion/Materials";

    static void Log(string s) { Debug.Log("[LocomotionTestSetup] " + s); }

    static Color Hex(string hex)
    {
        Color c; ColorUtility.TryParseHtmlString(hex, out c); return c;
    }

    static Material Mat(string name, string hex, float smooth = 0.3f)
    {
        if (!AssetDatabase.IsValidFolder(MatDir))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scripts/Locomotion")) AssetDatabase.CreateFolder("Assets/Scripts", "Locomotion");
            AssetDatabase.CreateFolder("Assets/Scripts/Locomotion", "Materials");
        }
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", Hex(hex));
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Box(string name, Vector3 centre, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = centre;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        go.isStatic = true;
        return go;
    }

    [MenuItem("Station Invaders/Build Locomotion Test Scene")]
    public static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Palette of the level design (section 14).
        var ivory = Mat("Loco_Ivory", "#DED6C4", 0.25f);
        var steel = Mat("Loco_Steel", "#C8C5BD", 0.55f);
        var graphite = Mat("Loco_Graphite", "#33302D", 0.3f);
        var enamel = Mat("Loco_Enamel", "#A93926", 0.5f);
        var glueMat = Mat("Loco_Glue", "#9FE8D8", 0.9f);
        glueMat.SetFloat("_Surface", 1f); // transparent
        glueMat.SetOverrideTag("RenderType", "Transparent");
        glueMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        glueMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        glueMat.SetInt("_ZWrite", 0);
        glueMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glueMat.renderQueue = (int)RenderQueue.Transparent;
        var gc = glueMat.GetColor("_BaseColor"); gc.a = 0.72f; glueMat.SetColor("_BaseColor", gc);
        EditorUtility.SetDirty(glueMat);
        var eye = Mat("Loco_GlueEyes", "#1B1E22", 0.8f);

        var lightGo = new GameObject("Warm Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.9f, 0.75f);
        light.intensity = 1.3f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.48f, 0.38f);
        RenderSettings.ambientEquatorColor = new Color(0.4f, 0.36f, 0.3f);
        RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.16f);

        // Simple closed room: inner faces at x = +/-5, z = +/-5, floor y = 0, ceiling y = 4.
        var room = new GameObject("TestRoom");
        Box("Floor", new Vector3(0f, -0.1f, 0f), new Vector3(10.2f, 0.2f, 10.2f), ivory).transform.SetParent(room.transform);
        Box("Ceiling", new Vector3(0f, 4.1f, 0f), new Vector3(10.2f, 0.2f, 10.2f), ivory).transform.SetParent(room.transform);
        Box("Wall_PZ", new Vector3(0f, 2f, 5.1f), new Vector3(10.2f, 4.2f, 0.2f), steel).transform.SetParent(room.transform);
        Box("Wall_NZ", new Vector3(0f, 2f, -5.1f), new Vector3(10.2f, 4.2f, 0.2f), steel).transform.SetParent(room.transform);
        Box("Wall_PX", new Vector3(5.1f, 2f, 0f), new Vector3(0.2f, 4.2f, 10.2f), steel).transform.SetParent(room.transform);
        Box("Wall_NX", new Vector3(-5.1f, 2f, 0f), new Vector3(0.2f, 4.2f, 10.2f), steel).transform.SetParent(room.transform);

        // Perch platform with convex edges, a ramp and a pillar.
        Box("Platform_Perch", new Vector3(-2.5f, 0.3f, 2.5f), new Vector3(1.2f, 0.6f, 1.2f), enamel);
        var ramp = Box("Ramp", new Vector3(2.6f, 0.35f, -2.6f), new Vector3(1.6f, 0.08f, 2.2f), steel);
        ramp.transform.rotation = Quaternion.Euler(-20f, 0f, 0f);
        Box("Pillar", new Vector3(3.2f, 2f, 2.8f), new Vector3(0.5f, 4f, 0.5f), graphite);
        // Human scale reference: a plain 1.75 m post (no character, no brand).
        var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "ScaleRef_Human_1m75";
        post.transform.position = new Vector3(-3.8f, 0.875f, -3.5f);
        post.transform.localScale = new Vector3(0.25f, 0.875f, 0.25f);
        post.GetComponent<MeshRenderer>().sharedMaterial = graphite;

        // Glue rig.
        var glue = new GameObject("Glue_Player");
        glue.transform.position = new Vector3(0f, 0.024f, -1.5f);
        var loco = glue.AddComponent<GlueSurfaceLocomotion>();
        var input = glue.AddComponent<GlueLocomotionInput>();

        var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.name = "Glue_Body_6cm";
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.SetParent(glue.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.006f, 0f);
        body.transform.localScale = new Vector3(0.06f, 0.055f, 0.06f);
        body.GetComponent<MeshRenderer>().sharedMaterial = glueMat;
        for (int s = -1; s <= 1; s += 2)
        {
            var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            e.name = s < 0 ? "Glue_Eye_L" : "Glue_Eye_R";
            Object.DestroyImmediate(e.GetComponent<Collider>());
            e.transform.SetParent(glue.transform, false);
            e.transform.localPosition = new Vector3(0.013f * s, 0.02f, 0.024f);
            e.transform.localScale = Vector3.one * 0.011f;
            e.GetComponent<MeshRenderer>().sharedMaterial = eye;
        }

        // XR Origin: device tracking origin, camera at the origin = glue eyes (~5 cm above the surface).
        var originGo = new GameObject("XR Origin (Glue)");
        originGo.transform.SetParent(glue.transform, false);
        originGo.transform.localPosition = new Vector3(0f, 0.026f, 0f);
        var offset = new GameObject("Camera Offset");
        offset.transform.SetParent(originGo.transform, false);
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(offset.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.005f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.14f, 0.12f);
        camGo.AddComponent<AudioListener>();
        var tpd = camGo.AddComponent<TrackedPoseDriver>();
        tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        tpd.positionInput = new InputActionProperty(new InputAction("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
        tpd.rotationInput = new InputActionProperty(new InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
        var origin = originGo.AddComponent<XROrigin>();
        origin.Camera = cam;
        origin.CameraFloorOffsetObject = offset;
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
        originGo.AddComponent<ByteDance.PICO.XR.PXR_Manager>();

        loco.xrOrigin = originGo.transform;
        loco.viewCamera = cam;
        var comfort = camGo.AddComponent<GlueComfort>();
        comfort.locomotion = loco;
        comfort.viewCamera = cam;
        var desktop = camGo.AddComponent<GlueDesktopView>();
        desktop.viewCamera = cam;
        desktop.cameraOffset = offset.transform;
        var selfTest = glue.AddComponent<LocomotionSelfTest>();
        selfTest.glue = loco;
        selfTest.input = input;
        selfTest.viewCamera = cam;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Log("Scene saved: " + ScenePath);
    }

    public static void BuildAndroid()
    {
        string outPath = Path.GetFullPath("Builds/LocomotionTest.apk");
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };
        EditorUserBuildSettings.buildAppBundle = false;
        var report = BuildPipeline.BuildPlayer(opts);
        var s = report.summary;
        Log("Build result: " + s.result + " | errors " + s.totalErrors + " | warnings " + s.totalWarnings + " | size " + s.totalSize + " bytes | output " + s.outputPath);
        if (s.result != BuildResult.Succeeded) EditorApplication.Exit(2);
    }
}
