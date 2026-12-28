#if UNITY_EDITOR_WIN || UNITY_ANDROID
using System.IO;
using System.IO.Compression;
using System.Linq;
using ByteDance.PICO.XR;
using StationInvaders.Lab;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

// Unity -batchmode -nographics -quit -projectPath <Unity> -buildTarget Android
//       -executeMethod MeridianPicoBuild.Check   (or .Preview for a separate app, .Build for the project ID)
// Select the platform on the command line so Unity imports for Android before
// invoking the method.
public static class MeridianPicoBuild
{
    [System.Serializable]
    class Variant
    {
        public string file, id, title;
        public string Output => Path.Combine("Builds", file);
    }

    [System.Serializable]
    class Packages
    {
        public Variant Build, Preview, Trial;
    }

    static Packages ReadPackages()
    {
        var packages = JsonUtility.FromJson<Packages>(File.ReadAllText("PicoBuild.json"));
        var variants = new[] { packages.Build, packages.Preview, packages.Trial };
        Require(variants.All(v => v != null && !string.IsNullOrEmpty(v.id) && !string.IsNullOrEmpty(v.title)
                && !string.IsNullOrEmpty(v.file) && Path.GetFileName(v.file) == v.file && v.file.EndsWith(".apk"))
            && variants.Select(v => v.id).Distinct().Count() == variants.Length
            && variants.Select(v => v.file).Distinct(System.StringComparer.OrdinalIgnoreCase).Count() == variants.Length,
            "Expected distinct Android packages and APK filenames in PicoBuild.json.");
        Require(PlayerSettings.productName == packages.Build.title &&
            PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) == packages.Build.id,
            "Restore the production Android identity before building.");
        return packages;
    }

    const string Prefix = "[StationInvaders PICO] ";

    static void Require(bool valid, string problem)
    {
        if (!valid) throw new BuildFailedException(Prefix + problem);
    }

    public static void Check()
    {
        Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android,
            "Pass -buildTarget Android before invoking this method.");
        Require(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android),
            "Unity Android Build Support is missing.");
        Require(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP &&
            PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64, "Expected IL2CPP for ARM64.");
        Require(PlayerSettings.Android.applicationEntry == AndroidApplicationEntry.Activity,
            "The PICO SDK requires Android Activity.");
        Require((int)PlayerSettings.Android.minSdkVersion >= 29, "Minimum Android API must be at least 29.");
        Require(PlayerSettings.GetGraphicsAPIs(BuildTarget.Android).FirstOrDefault() == GraphicsDeviceType.Vulkan &&
            PlayerSettings.colorSpace == ColorSpace.Linear, "Expected Vulkan and linear colour.");

        EditorBuildSettings.TryGetConfigObject<XRGeneralSettingsPerBuildTarget>(
            XRGeneralSettings.k_SettingsKey, out var xr);
        var android = xr ? xr.SettingsForBuildTarget(BuildTargetGroup.Android) : null;
        Require(android && android.InitManagerOnStart && android.Manager &&
            android.Manager.activeLoaders.OfType<PXR_Loader>().Any(), "Missing automatic Android PICO XR loader.");
        EditorBuildSettings.TryGetConfigObject<PXR_Settings>("ByteDance.PICO.XR.Settings", out var settings);
        Require(settings && settings.appMode == PXR_Settings.AppMode.XR, "Missing PICO XR app configuration.");

        // Validate the exact serialized scene used by the build without calling a
        // generator, changing open scenes, or saving project or editor settings.
        string scenePath = GlueLabBuild.PlayerScenes()[0];
        var scene = EditorSceneManager.OpenPreviewScene(scenePath);
        try
        {
            var labs = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<GlueLab>()).ToArray();
            Require(labs.Length == 1 && labs[0].enabled, "Expected one active glue in " + scenePath);
            var lab = labs[0];
            Require(lab.station && lab.gel && lab.surface && lab.GetComponent<GlueLabAudio>(),
                "Missing station, shaders or audio on the glue.");
            var bay = lab.station;
            Require(bay.schedule && bay.pip && bay.crew.Length == 3 && bay.samples.Length == 2 &&
                bay.flights.Length == 2 && bay.flights.All(t => t), "Incomplete crew, samples or animation data.");
            foreach (string item in new[] { "Venus.png", "Arcadia.png", "Pearl.png", "Arc.wav", "Charge.wav",
                "MorningStar.shader", "GlassDeck.shader", "Halo.shader", "Inlay.shader", "Contact.shader" })
                Require(AssetDatabase.LoadMainAssetAtPath("Assets/Resources/Meridian/" + item),
                    "Missing Meridian resource " + item);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        var sdk = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(PXR_Loader).Assembly);
        Debug.Log(Prefix + $"Preflight OK | {scenePath} | {PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)}" +
            $" | SDK {sdk?.version} | {settings.stereoRenderingModeAndroid} | Android {PlayerSettings.Android.minSdkVersion}" +
            $" | ARM64 IL2CPP | Vulkan | custom keystore {PlayerSettings.Android.useCustomKeystore}");
    }

    public static void Build()
    {
        Check();
        BuildApk(ReadPackages().Build.Output);
    }

    public static void Preview() => BuildVariant(false);
    public static void Trial() => BuildVariant(true);

    static void BuildVariant(bool trial)
    {
        var packages = ReadPackages();
        var variant = trial ? packages.Trial : packages.Preview;
        var android = NamedBuildTarget.Android;
        string originalName = PlayerSettings.productName;
        string originalId = PlayerSettings.GetApplicationIdentifier(android);
        void Verify(string name, string id, string phase)
        {
            Require(PlayerSettings.productName == name && PlayerSettings.GetApplicationIdentifier(android) == id,
                $"Unexpected Android identity {phase}. Expected {name} ({id}).");
            Debug.Log(Prefix + $"Identity {phase} | {name} | {id}");
        }
        try
        {
            PlayerSettings.productName = variant.title;
            PlayerSettings.SetApplicationIdentifier(android, variant.id);
            Verify(variant.title, variant.id, "before preflight");
            Check();
            Verify(variant.title, variant.id, "after preflight");
            BuildApk(variant.Output, trial, measure: true);
            Verify(variant.title, variant.id, "after build");
        }
        finally
        {
            PlayerSettings.productName = originalName;
            PlayerSettings.SetApplicationIdentifier(android, originalId);
            Verify(originalName, originalId, "restored");
        }
    }

    static void BuildApk(string output, bool trial = false, bool measure = false)
    {
        string path = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        bool bundle = EditorUserBuildSettings.buildAppBundle;
        bool export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
        bool timings = PlayerSettings.enableFrameTimingStats;
        bool splash = PlayerSettings.SplashScreen.show;
        bool logo = PlayerSettings.SplashScreen.showUnityLogo;
        try
        {
            if (measure) PlayerSettings.enableFrameTimingStats = true;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.show = false;
            var summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = GlueLabBuild.PlayerScenes(),
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                extraScriptingDefines = trial ? new[] { "MERIDIAN_ROUTE_QA" } : System.Array.Empty<string>(),
                options = BuildOptions.None
            }).summary;
            Require(summary.result == BuildResult.Succeeded && summary.totalErrors == 0 && File.Exists(path),
                $"Build failed ({summary.result}, {summary.totalErrors} errors). Check the Unity log.");
            using var archive = new ZipArchive(File.OpenRead(path), ZipArchiveMode.Read);
            foreach (string entry in new[] { "AndroidManifest.xml", "lib/arm64-v8a/libil2cpp.so",
                "lib/arm64-v8a/libunity.so", "lib/arm64-v8a/libopenxr_loader.so" })
                Require(archive.GetEntry(entry)?.Length > 0, "Missing APK entry " + entry);
            Debug.Log(Prefix + $"APK verified | {new FileInfo(path).Length} bytes | {summary.totalWarnings} warnings | {path}");
        }
        finally
        {
            if (measure) PlayerSettings.enableFrameTimingStats = timings;
            PlayerSettings.SplashScreen.show = splash;
            PlayerSettings.SplashScreen.showUnityLogo = logo;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
            EditorUserBuildSettings.buildAppBundle = bundle;
        }
    }
}
// Bake into the build copy only, including Android builds from Build Settings.
sealed class CrewDetailBake : IProcessSceneWithReport
{
    public int callbackOrder => 0;
    public void OnProcessScene(UnityEngine.SceneManagement.Scene scene,BuildReport report)
    {
        if(report==null || report.summary.platform!=BuildTarget.Android)return;
        foreach(var root in scene.GetRootGameObjects())
            foreach(var lab in root.GetComponentsInChildren<GlueLab>(true))
                lab.BakeCrewDetail();
    }
}
#endif
