using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using ByteDance.PICO.XR;
using Unity.XR.CoreUtils;

public static class BootTestSetup
{
    const string ScenePath = "Assets/Scenes/BootTest.unity";
    const string LoaderType = "ByteDance.PICO.XR.PXR_Loader";

    static void Log(string s) { Debug.Log("[BootTestSetup] " + s); }

    public static void Configure()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            bool ok = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            Log("Switch to Android: " + ok);
        }

        PlayerSettings.companyName = "Prophetie Production";
        PlayerSettings.productName = "Station Invaders";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.prophetieproduction.stationinvaders");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
        PlayerSettings.colorSpace = ColorSpace.Linear;
        // PICO SDK validation: "Please use Activity instead of GameActivity!"
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;

        ConfigureXRLoader();
        RegisterPXRSettings();
        AssignMobileURPForAndroid();
        CreateScene();

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Log("Configuration done.");
    }

    static void ConfigureXRLoader()
    {
        XRGeneralSettingsPerBuildTarget perTarget;
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out perTarget);
        if (perTarget == null)
        {
            perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            if (!AssetDatabase.IsValidFolder("Assets/XR")) AssetDatabase.CreateFolder("Assets", "XR");
            AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            Log("Created XRGeneralSettingsPerBuildTarget");
        }
        if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))
            perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);
        var settings = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
        settings.InitManagerOnStart = true;
        bool assigned = XRPackageMetadataStore.AssignLoader(settings.Manager, LoaderType, BuildTargetGroup.Android);
        Log("PICO loader assigned: " + assigned);
        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(settings.Manager);
        EditorUtility.SetDirty(perTarget);
        AssetDatabase.SaveAssets();
        var loaders = settings.Manager.activeLoaders.Select(l => l.GetType().FullName);
        Log("Active Android XR loaders: " + string.Join(", ", loaders));
    }

    static void RegisterPXRSettings()
    {
        // The PICO build processor reads its settings through this EditorBuildSettings config object.
        // Without it, PXR_BuildProcessor / PXR_Manifest throw NullReferenceException and skip the PICO manifest entries.
        const string key = "ByteDance.PICO.XR.Settings";
        PXR_Settings existing;
        if (EditorBuildSettings.TryGetConfigObject(key, out existing) && existing != null)
        {
            Log("PXR settings already registered: " + AssetDatabase.GetAssetPath(existing));
            return;
        }
        var settings = AssetDatabase.LoadAssetAtPath<PXR_Settings>("Assets/XR/Settings/PXR_Settings.asset");
        if (settings == null)
        {
            var guids = AssetDatabase.FindAssets("t:PXR_Settings");
            if (guids.Length > 0) settings = AssetDatabase.LoadAssetAtPath<PXR_Settings>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
        if (settings == null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/XR")) AssetDatabase.CreateFolder("Assets", "XR");
            if (!AssetDatabase.IsValidFolder("Assets/XR/Settings")) AssetDatabase.CreateFolder("Assets/XR", "Settings");
            settings = ScriptableObject.CreateInstance<PXR_Settings>();
            AssetDatabase.CreateAsset(settings, "Assets/XR/Settings/PXR_Settings.asset");
        }
        EditorBuildSettings.AddConfigObject(key, settings, true);
        AssetDatabase.SaveAssets();
        Log("PXR settings registered: " + AssetDatabase.GetAssetPath(settings));
    }

    static void AssignMobileURPForAndroid()
    {
        var mobile = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
        if (mobile == null) { Log("Mobile_RPAsset not found"); return; }
        int android = QualitySettings.names.ToList().FindIndex(n => n.IndexOf("Mobile", StringComparison.OrdinalIgnoreCase) >= 0);
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            if (i == android || android < 0) QualitySettings.renderPipeline = mobile;
        }
        QualitySettings.SetQualityLevel(android >= 0 ? android : current, false);
        if (android >= 0)
        {
            var qs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset").FirstOrDefault();
            if (qs != null)
            {
                var so = new SerializedObject(qs);
                var perPlatform = so.FindProperty("m_PerPlatformDefaultQuality");
                if (perPlatform != null)
                {
                    bool found = false;
                    for (int i = 0; i < perPlatform.arraySize; i++)
                    {
                        var e = perPlatform.GetArrayElementAtIndex(i);
                        if (e.FindPropertyRelative("first").stringValue == "Android") { e.FindPropertyRelative("second").intValue = android; found = true; }
                    }
                    if (!found)
                    {
                        perPlatform.InsertArrayElementAtIndex(perPlatform.arraySize);
                        var e = perPlatform.GetArrayElementAtIndex(perPlatform.arraySize - 1);
                        e.FindPropertyRelative("first").stringValue = "Android";
                        e.FindPropertyRelative("second").intValue = android;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }
        Log("Quality levels: " + string.Join(", ", QualitySettings.names) + " | mobile index " + android);
    }

    static void CreateScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.position = Vector3.zero;

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Cube";
        cube.transform.localScale = Vector3.one * 0.5f;
        cube.transform.position = new Vector3(0f, 0.25f, 2f);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.9f, 0.45f, 0.1f);
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        AssetDatabase.CreateAsset(mat, "Assets/Materials/BootTest_Cube.mat");
        cube.GetComponent<Renderer>().sharedMaterial = mat;

        var originGo = new GameObject("XR Origin (PICO)");
        var origin = originGo.AddComponent<XROrigin>();
        var offset = new GameObject("Camera Offset");
        offset.transform.SetParent(originGo.transform, false);
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(offset.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.clearFlags = CameraClearFlags.Skybox;
        camGo.AddComponent<AudioListener>();
        var tpd = camGo.AddComponent<TrackedPoseDriver>();
        tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        tpd.positionInput = new InputActionProperty(new InputAction("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
        tpd.rotationInput = new InputActionProperty(new InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
        origin.Camera = cam;
        origin.CameraFloorOffsetObject = offset;
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
        origin.CameraYOffset = 1.6f;
        originGo.AddComponent<PXR_Manager>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Log("Scene saved: " + ScenePath);
    }

    public static void BuildAndroid()
    {
        string outPath = Path.GetFullPath("Builds/BootTest.apk");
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
        Log("Build result: " + s.result + " | errors " + s.totalErrors + " | warnings " + s.totalWarnings + " | size " + s.totalSize + " bytes | time " + s.totalTime + " | output " + s.outputPath);
        if (s.result != BuildResult.Succeeded) EditorApplication.Exit(2);
    }
}
