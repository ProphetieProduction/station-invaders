using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using StationInvaders.VenusSkybox;

/// <summary>
/// Builds the Venus skybox assets, lighting profiles, URP mobile VR profile, test scene and PNG captures (T-000824).
/// Unity.exe -batchmode -quit -projectPath &lt;Unity folder&gt; -executeMethod VenusSkyboxBuilder.Build -logFile Logs/venus-skybox-build.log
/// Writes only inside Assets/Art/VenusSkybox/. Does not touch Blender/, Docs/, settings of the socle or other scenes.
/// </summary>
public static class VenusSkyboxBuilder
{
    public const string Dir = "Assets/Art/VenusSkybox";
    public const string TexPath = Dir + "/VenusClouds_Equirect_2048.png";
    public const string ShaderName = "StationInvaders/VenusSkybox";
    public const string SkyMatPath = Dir + "/M_Venus_Clouds.mat";
    public const string ScenePath = Dir + "/VenusSkyboxTest.unity";
    public const string UrpPath = Dir + "/VenusSkybox_URP_MobileVR.asset";
    public const string RendererPath = Dir + "/VenusSkybox_URP_MobileVR_Renderer.asset";
    public const string LightingPath = Dir + "/VenusSkybox_LightingSettings.lighting";
    const string MobileUrp = "Assets/Settings/Mobile_RPAsset.asset";
    const string MobileRenderer = "Assets/Settings/Mobile_Renderer.asset";

    static readonly Color Enamel = Hex(0xA93926);
    static readonly Color Graphite = Hex(0x33302D);
    static readonly Color Steel = Hex(0xC8C5BD);
    static readonly Color Rubber = Hex(0x272624);
    static readonly Color Ivory = Hex(0xDED6C4);
    static readonly Color WarmGold = new Color(1.0f, 0.86f, 0.66f);

    static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
    static void Log(string s) => Debug.Log("[VenusSkyboxBuilder] " + s);
    static string Abs(string assetPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));

    public static void Build()
    {
        try
        {
            EnsureFolder(Dir);
            EnsureFolder(Dir + "/Captures");
            EnsureFolder(Dir + "/Materials");
            AssetDatabase.Refresh();

            ConfigureTexture();
            var sky = BuildSkyMaterial();
            var urp = BuildUrpProfile();
            var lighting = BuildLightingSettings();
            var profiles = BuildVolumeProfiles();
            var mats = BuildPlaceholderMaterials();
            BuildScene(sky, lighting, profiles, mats);
            AssetDatabase.SaveAssets();
            Capture(sky, profiles);
            Log("Done.");
        }
        catch (Exception e)
        {
            Debug.LogError("[VenusSkyboxBuilder] FAILED: " + e);
            EditorApplication.Exit(2);
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void ConfigureTexture()
    {
        var imp = AssetImporter.GetAtPath(TexPath) as TextureImporter;
        if (imp == null) throw new Exception("Texture missing: " + TexPath);
        imp.textureShape = TextureImporterShape.Texture2D;
        imp.sRGBTexture = true;
        imp.mipmapEnabled = true;
        imp.wrapModeU = TextureWrapMode.Repeat;
        imp.wrapModeV = TextureWrapMode.Clamp;
        imp.filterMode = FilterMode.Trilinear;
        imp.anisoLevel = 2;
        imp.maxTextureSize = 2048;
        imp.textureCompression = TextureImporterCompression.Compressed;
        imp.isReadable = false;
        var android = imp.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.maxTextureSize = 2048;
        android.format = TextureImporterFormat.ASTC_6x6;
        imp.SetPlatformTextureSettings(android);
        imp.SaveAndReimport();
        Log("Texture configured: " + TexPath);
    }

    static Material BuildSkyMaterial()
    {
        var shader = Shader.Find(ShaderName);
        if (shader == null) throw new Exception("Shader not found: " + ShaderName);
        var m = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, SkyMatPath);
        }
        m.shader = shader;
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath));
        m.SetColor("_Tint", new Color(1f, 0.97f, 0.92f, 1f));
        m.SetFloat("_Exposure", 1.0f);
        m.SetFloat("_Rotation", 0f);
        m.SetFloat("_DriftDegrees", 0f);
        m.SetFloat("_Breathe", 1f);
        EditorUtility.SetDirty(m);
        Log("Sky material: " + SkyMatPath);
        return m;
    }

    static UniversalRenderPipelineAsset BuildUrpProfile()
    {
        if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath) == null)
        {
            if (!AssetDatabase.CopyAsset(MobileRenderer, RendererPath)) throw new Exception("copy renderer failed");
            if (!AssetDatabase.CopyAsset(MobileUrp, UrpPath)) throw new Exception("copy urp failed");
        }
        var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPath);
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath);
        var so = new SerializedObject(urp);
        var list = so.FindProperty("m_RendererDataList");
        if (list != null && list.arraySize > 0)
            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Mobile VR settings for PICO OS 6 (documented in VenusSkybox.md).
        urp.supportsHDR = true;
        urp.msaaSampleCount = 4;
        urp.renderScale = 1.0f;
        urp.shadowDistance = 25f;
        urp.shadowCascadeCount = 1;
        urp.supportsCameraDepthTexture = false;
        urp.supportsCameraOpaqueTexture = false;
        var so2 = new SerializedObject(urp);
        SetInt(so2, "m_MainLightShadowsSupported", 1);
        SetInt(so2, "m_MainLightShadowmapResolution", 2048);
        SetInt(so2, "m_AdditionalLightsRenderingMode", 1);
        SetInt(so2, "m_AdditionalLightsPerObjectLimit", 2);
        SetInt(so2, "m_AdditionalLightShadowsSupported", 0);
        SetInt(so2, "m_SoftShadowsSupported", 0);
        SetInt(so2, "m_UseSRPBatcher", 1);
        SetInt(so2, "m_ColorGradingMode", 0); // LDR grading: cheaper on mobile
        SetInt(so2, "m_ColorGradingLutSize", 32);
        so2.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(urp);
        EditorUtility.SetDirty(renderer);
        Log("URP profile: " + UrpPath);
        return urp;
    }

    static void SetInt(SerializedObject so, string name, int v)
    {
        var p = so.FindProperty(name);
        if (p == null) { Log("URP property not found: " + name); return; }
        if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0;
        else p.intValue = v;
    }

    static LightingSettings BuildLightingSettings()
    {
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingPath);
        if (ls == null)
        {
            ls = new LightingSettings();
            AssetDatabase.CreateAsset(ls, LightingPath);
        }
        ls.bakedGI = true;
        ls.realtimeGI = false;
        ls.mixedBakeMode = MixedLightingMode.Shadowmask;
        ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        ls.lightmapResolution = 8f;
        ls.lightmapMaxSize = 1024;
        ls.ao = true;
        ls.aoMaxDistance = 1.5f;
        ls.directSampleCount = 32;
        ls.indirectSampleCount = 256;
        ls.environmentSampleCount = 128;
        ls.directionalityMode = LightmapsMode.NonDirectional;
        EditorUtility.SetDirty(ls);
        Log("Lighting settings: " + LightingPath);
        return ls;
    }

    static VolumeProfile MakeProfile(string name, float exposure, float contrast, float saturation, float temperature, float tint, Color colorFilter)
    {
        string path = Dir + "/" + name + ".asset";
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (p == null)
        {
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
        }
        T Get<T>() where T : VolumeComponent
        {
            if (p.TryGet(out T c)) return c;
            c = p.Add<T>(true);
            c.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, p);
            return c;
        }
        var tone = Get<Tonemapping>();
        tone.mode.overrideState = true;
        tone.mode.value = TonemappingMode.Neutral; // cheaper than ACES, keeps warm highlights

        var ca = Get<ColorAdjustments>();
        ca.postExposure.overrideState = true; ca.postExposure.value = exposure;
        ca.contrast.overrideState = true; ca.contrast.value = contrast;
        ca.saturation.overrideState = true; ca.saturation.value = saturation;
        ca.colorFilter.overrideState = true; ca.colorFilter.value = colorFilter;

        var wb = Get<WhiteBalance>();
        wb.temperature.overrideState = true; wb.temperature.value = temperature;
        wb.tint.overrideState = true; wb.tint.value = tint;

        var bloom = Get<Bloom>();
        bloom.intensity.overrideState = true; bloom.intensity.value = 0.12f;
        bloom.threshold.overrideState = true; bloom.threshold.value = 1.2f;
        bloom.highQualityFiltering.overrideState = true; bloom.highQualityFiltering.value = false;
        bloom.maxIterations.overrideState = true; bloom.maxIterations.value = 4;

        EditorUtility.SetDirty(p);
        return p;
    }

    static Dictionary<VenusWatch, VolumeProfile> BuildVolumeProfiles()
    {
        var d = new Dictionary<VenusWatch, VolumeProfile>();
        // +10 % saturation from the art direction; warm white balance.
        d[VenusWatch.Travail] = MakeProfile("VenusLighting_Quart1_Travail", 0.0f, 6f, 10f, 12f, 2f, Color.white);
        d[VenusWatch.Pause] = MakeProfile("VenusLighting_Quart2_Pause", 0.05f, 4f, 12f, 16f, 3f, Color.white);
        d[VenusWatch.Veille] = MakeProfile("VenusLighting_Quart3_Veille", -0.35f, 8f, 6f, 8f, 0f, new Color(1f, 0.95f, 0.90f));
        Log("Volume profiles created.");
        return d;
    }

    static Material Mat(string name, Color c, float smoothness = 0.35f, float metallic = 0f, bool transparent = false)
    {
        string p = Dir + "/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, p);
        }
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        if (transparent)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Dictionary<string, Material> BuildPlaceholderMaterials()
    {
        var d = new Dictionary<string, Material>();
        d["ivory"] = Mat("Placeholder_Ivory", Ivory, 0.3f);
        d["graphite"] = Mat("Placeholder_Graphite", Graphite, 0.35f);
        d["steel"] = Mat("Placeholder_Steel", Steel, 0.55f, 0.8f);
        d["enamel"] = Mat("Placeholder_Enamel", Enamel, 0.6f);
        d["rubber"] = Mat("Placeholder_Rubber", Rubber, 0.2f);
        d["glass"] = Mat("Placeholder_BayGlass_RF5", new Color(0.85f, 0.80f, 0.70f, 0.10f), 0.95f, 0f, true);
        return d;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        return go;
    }

    static void BuildScene(Material sky, LightingSettings lighting, Dictionary<VenusWatch, VolumeProfile> profiles, Dictionary<string, Material> mats)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Placeholder of the great nave (24 x 14 x 12 m, +Y toward the bay) until the nave of T-000804 arrives.
        var root = new GameObject("Placeholder_Nef_EnAttente_T000804");
        var t = root.transform;
        Box("SM_Placeholder_Floor", t, new Vector3(0, -0.1f, 0), new Vector3(24, 0.2f, 14), mats["graphite"]);
        Box("SM_Placeholder_Vault", t, new Vector3(0, 12.1f, 0), new Vector3(24, 0.2f, 14), mats["ivory"]);
        Box("SM_Placeholder_Wall_NegY", t, new Vector3(0, 6, -7.1f), new Vector3(24, 12, 0.2f), mats["ivory"]);
        Box("SM_Placeholder_Wall_NegX", t, new Vector3(-12.1f, 6, 0), new Vector3(0.2f, 12, 14), mats["ivory"]);
        Box("SM_Placeholder_Wall_PosX", t, new Vector3(12.1f, 6, 0), new Vector3(0.2f, 12, 14), mats["ivory"]);
        // Bay wall on +Y with an opening 18 x 7 m (z = 2..9)
        Box("SM_Placeholder_BayWall_Below", t, new Vector3(0, 1.0f, 7.1f), new Vector3(24, 2.0f, 0.2f), mats["ivory"]);
        Box("SM_Placeholder_BayWall_Above", t, new Vector3(0, 10.5f, 7.1f), new Vector3(24, 3.0f, 0.2f), mats["ivory"]);
        Box("SM_Placeholder_BayWall_NegX", t, new Vector3(-10.5f, 5.5f, 7.1f), new Vector3(3.0f, 7.0f, 0.2f), mats["ivory"]);
        Box("SM_Placeholder_BayWall_PosX", t, new Vector3(10.5f, 5.5f, 7.1f), new Vector3(3.0f, 7.0f, 0.2f), mats["ivory"]);
        Box("SM_Placeholder_BayFrame_Sill", t, new Vector3(0, 2.0f, 6.95f), new Vector3(18.4f, 0.25f, 0.3f), mats["steel"]);
        Box("SM_Placeholder_BayFrame_Lintel", t, new Vector3(0, 9.0f, 6.95f), new Vector3(18.4f, 0.25f, 0.3f), mats["steel"]);
        Box("SM_REFL_RF5_BayGlass", t, new Vector3(0, 5.5f, 7.0f), new Vector3(18f, 7f, 0.04f), mats["glass"]);
        // Middle catwalk facing the bay and a few props to read the warm light
        Box("SM_Placeholder_Catwalk_Mid", t, new Vector3(0, 3.9f, 4.5f), new Vector3(20f, 0.15f, 1.4f), mats["steel"]);
        Box("SM_Placeholder_Rail", t, new Vector3(0, 4.9f, 5.15f), new Vector3(20f, 0.06f, 0.06f), mats["steel"]);
        for (int i = 0; i < 6; i++)
            Box("SM_Placeholder_RailPost_" + i, t, new Vector3(-10f + i * 4f, 4.45f, 5.15f), new Vector3(0.06f, 1.0f, 0.06f), mats["steel"]);
        Box("Prop_Placeholder_Seat_Talla", t, new Vector3(-6f, 0.45f, -4.5f), new Vector3(0.9f, 0.9f, 0.9f), mats["enamel"]);
        Box("Prop_Placeholder_Seat_Talla_2", t, new Vector3(-4.6f, 0.45f, -4.5f), new Vector3(0.9f, 0.9f, 0.9f), mats["enamel"]);
        Box("Prop_Placeholder_Rack", t, new Vector3(5f, 1.1f, -5.8f), new Vector3(1.2f, 2.2f, 0.8f), mats["graphite"]);
        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "Ref_Steel_Sphere_PBR";
        sphere.transform.SetParent(t, false);
        sphere.transform.localPosition = new Vector3(2.5f, 0.6f, 1.5f);
        sphere.transform.localScale = Vector3.one * 1.2f;
        sphere.GetComponent<MeshRenderer>().sharedMaterial = mats["steel"];
        var rubberSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rubberSphere.name = "Ref_Ivory_Sphere_PBR";
        rubberSphere.transform.SetParent(t, false);
        rubberSphere.transform.localPosition = new Vector3(0.6f, 0.5f, 1.2f);
        rubberSphere.GetComponent<MeshRenderer>().sharedMaterial = mats["ivory"];

        // Anchor where the nave of T-000804 will be placed (origin at the centre of the floor).
        var anchor = new GameObject("Anchor_Nef_T000804");
        anchor.transform.position = Vector3.zero;

        // Warm directional light from the bay: travels from +Y toward -Y, slightly downward.
        var lightGo = new GameObject("Light_Bay_VenusWarm_Directional");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = WarmGold;
        light.intensity = 1.6f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.75f;
        lightGo.transform.rotation = Quaternion.LookRotation(new Vector3(0.15f, -0.35f, -1f).normalized, Vector3.up);
        light.lightmapBakeType = LightmapBakeType.Mixed;

        // Environment
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.0f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.defaultReflectionResolution = 128;
        RenderSettings.fog = false;
        Lightmapping.lightingSettings = lighting;

        // Global lighting volume
        var volGo = new GameObject("Volume_VenusLighting");
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;
        vol.sharedProfile = profiles[VenusWatch.Travail];

        // Cameras
        MakeCamera("Cam_Baie_CommeRef07", new Vector3(-4.5f, 5.4f, -1.0f), new Vector3(1.5f, 3.6f, 9f), 58f);
        MakeCamera("Cam_Ciel_Bas", new Vector3(0f, 5.5f, 6.2f), new Vector3(0f, 0.5f, 30f), 65f);
        MakeCamera("Cam_Ciel_Horizon", new Vector3(0f, 5.5f, 6.2f), new Vector3(0f, 6.5f, 30f), 65f);
        MakeCamera("Cam_Ciel_Haut", new Vector3(0f, 5.5f, 6.2f), new Vector3(0f, 16f, 24f), 65f);
        MakeCamera("Cam_Interieur_LumiereChaude", new Vector3(8f, 1.8f, 5.5f), new Vector3(-6f, 2.5f, -6f), 70f);

        var envGo = new GameObject("VenusSkyEnvironment");
        var env = envGo.AddComponent<VenusSkyEnvironment>();
        env.skyboxMaterial = sky;
        env.bayLight = light;
        env.lightingVolume = vol;
        env.watch = VenusWatch.Travail;
        env.watchProfiles = new[]
        {
            new VenusWatchProfile { watch = VenusWatch.Travail, bayLightColor = WarmGold, bayLightIntensity = 1.6f, ambientIntensity = 1.0f, volumeProfile = profiles[VenusWatch.Travail] },
            new VenusWatchProfile { watch = VenusWatch.Pause, bayLightColor = new Color(1f, 0.84f, 0.62f), bayLightIntensity = 1.5f, ambientIntensity = 1.0f, volumeProfile = profiles[VenusWatch.Pause] },
            new VenusWatchProfile { watch = VenusWatch.Veille, bayLightColor = new Color(1f, 0.82f, 0.62f), bayLightIntensity = 1.1f, ambientIntensity = 0.7f, volumeProfile = profiles[VenusWatch.Veille] },
        };

        EditorSceneManager.SaveScene(scene, ScenePath);
        Log("Scene saved: " + ScenePath);
    }

    static Camera MakeCamera(string name, Vector3 pos, Vector3 lookAt, float fov)
    {
        var go = new GameObject(name);
        var cam = go.AddComponent<Camera>();
        go.transform.position = pos;
        go.transform.LookAt(lookAt);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 500f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.allowHDR = true;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        return cam;
    }

    static void Capture(Material sky, Dictionary<VenusWatch, VolumeProfile> profiles)
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        DynamicGI.UpdateEnvironment();
        var env = UnityEngine.Object.FindFirstObjectByType<VenusSkyEnvironment>();
        var sb = new StringBuilder();
        sb.AppendLine("VenusSkybox captures - T-000824 - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        string[] cams = { "Cam_Baie_CommeRef07", "Cam_Ciel_Bas", "Cam_Ciel_Horizon", "Cam_Ciel_Haut", "Cam_Interieur_LumiereChaude" };
        string[] outs = { "capture-01-baie-comme-ref07.png", "capture-02-ciel-bas-billows.png", "capture-03-ciel-horizon.png", "capture-04-ciel-haut-bandes.png", "capture-05-interieur-lumiere-chaude.png" };
        env.ApplyWatch(VenusWatch.Travail);
        for (int i = 0; i < cams.Length; i++)
        {
            var cam = GameObject.Find(cams[i]).GetComponent<Camera>();
            Render(cam, Dir + "/Captures/" + outs[i], 1920, 1080);
            sb.AppendLine(outs[i] + " <- " + cams[i] + " (quart 1)");
        }
        env.ApplyWatch(VenusWatch.Veille);
        Render(GameObject.Find("Cam_Interieur_LumiereChaude").GetComponent<Camera>(), Dir + "/Captures/capture-06-interieur-quart3-veille.png", 1920, 1080);
        sb.AppendLine("capture-06-interieur-quart3-veille.png <- Cam_Interieur_LumiereChaude (quart 3)");
        env.ApplyWatch(VenusWatch.Travail);

        // Checks
        var sh = sky.shader;
        sb.AppendLine("Shader: " + sh.name + " supported=" + sh.isSupported + " passes=" + sh.passCount);
        sb.AppendLine("Skybox assigned: " + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "none"));
        sb.AppendLine("Ambient mode: " + RenderSettings.ambientMode);
        int tris = 0, renderers = 0;
        foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (mf.sharedMesh == null) continue;
            tris += mf.sharedMesh.triangles.Length / 3;
            renderers++;
        }
        int lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
        sb.AppendLine("Placeholder triangles: " + tris + " in " + renderers + " renderers; lights: " + lights);
        sb.AppendLine("Active colour space: " + QualitySettings.activeColorSpace);
        File.WriteAllText(Abs(Dir + "/Captures/capture-report.txt"), sb.ToString());
        AssetDatabase.Refresh();
        Log(sb.ToString());
    }

    static void Render(Camera cam, string assetPath, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rt.antiAliasing = 4;
        var prev = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = prev;
        File.WriteAllBytes(Abs(assetPath), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
    }
}
