using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using StationInvaders.Locomotion;
using StationInvaders.Morphing;
using StationInvaders.Chemistry;
using StationInvaders.BioRefuge;
using StationInvaders.CleanerBot;
using StationInvaders.Crew;
using StationInvaders.Integration;
using StationInvaders.VenusSkybox;
using StationInvaders.UI;

/// <summary>Assembles the Vertical Slice scene of Station Invaders (T-000825).</summary>
public static class VerticalSliceBuilder
{
    public const string ScenePath = "Assets/Scenes/VerticalSlice.unity";
    const string NefDir = "Assets/Models/Nef";
    const string PrefabDir = "Assets/Prefabs";
    const string MatDir = "Assets/Prefabs/Materials";
    const string ReportPath = "Library/VerticalSlice/build-report.txt";

    static readonly StringBuilder report = new StringBuilder();
    static Material skyMatForAtmos;
    static void Log(string s) { report.AppendLine(s); Debug.Log("[VerticalSliceBuilder] " + s); }

    // Blender (x, y, z) with Z up -> Unity (x, z, y) with Y up.
    // FBX import mirrors the Blender axes: Unity = (-x, z, -y). Verified on perches H01..H24.
    static Vector3 U(float x, float y, float z) => new Vector3(-x, z, -y);

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Color Hex(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

    static Material Mat(string name, string hex, float smooth = 0.4f, float alpha = 1f)
    {
        EnsureFolder(MatDir);
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        var c = Hex(hex); c.a = alpha;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        if (alpha < 1f)
        {
            m.SetFloat("_Surface", 1f);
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

    static GameObject LoadModel(string path)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (go == null) Log("MISSING MODEL " + path);
        return go;
    }

    static GameObject Place(string path, string name, Transform parent, Vector3 pos, Quaternion rot)
    {
        var src = LoadModel(path);
        GameObject go = src != null ? (GameObject)PrefabUtility.InstantiatePrefab(src) : new GameObject();
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, true);
        go.transform.position = pos;
        go.transform.rotation = rot;
        return go;
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        foreach (Transform c in root)
        {
            var f = FindDeep(c, name);
            if (f != null) return f;
        }
        return null;
    }

    static List<Transform> FindAllDeep(Transform root, Func<string, bool> pred, List<Transform> acc = null)
    {
        acc = acc ?? new List<Transform>();
        if (pred(root.name)) acc.Add(root);
        foreach (Transform c in root) FindAllDeep(c, pred, acc);
        return acc;
    }

    static Bounds WorldBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

    static AudioSource AddAudio(GameObject go, string clipPath, bool loop, float volume, bool spatial)
    {
        var a = go.AddComponent<AudioSource>();
        a.clip = Clip(clipPath);
        a.loop = loop;
        a.volume = volume;
        a.spatialBlend = spatial ? 1f : 0f;
        a.playOnAwake = loop;
        if (a.clip == null) Log("MISSING AUDIO " + clipPath);
        return a;
    }

    [MenuItem("Station Invaders/Build Vertical Slice Scene")]
    public static void Build()
    {
        report.Clear();
        Directory.CreateDirectory("Library/VerticalSlice");
        try
        {
            BuildInternal();
        }
        catch (Exception e)
        {
            Log("EXCEPTION " + e);
            File.WriteAllText(ReportPath, report.ToString());
            throw;
        }
        File.WriteAllText(ReportPath, report.ToString());
    }

    static void BuildInternal()
    {
        AssetDatabase.Refresh();
        EnsureFolder(PrefabDir);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- Environment ----------
        var env = new GameObject("Environment").transform;
        var nef = Place(NefDir + "/NefTerminus.fbx", "NefTerminus", env, Vector3.zero, Quaternion.identity);
        var ext = Place(NefDir + "/Exterior_Backdrop.fbx", "Exterior_Backdrop", env, Vector3.zero, Quaternion.identity);
        var cols = Place(NefDir + "/Colliders.fbx", "Colliders", env, Vector3.zero, Quaternion.identity);

        var nb = WorldBounds(nef);
        Log("Nef bounds center " + nb.center.ToString("F2") + " size " + nb.size.ToString("F2"));
        var eb = WorldBounds(ext);
        Log("Exterior bounds center " + eb.center.ToString("F2") + " size " + eb.size.ToString("F2"));

        // Colliders: one BoxCollider per COL_ box, renderer disabled.
        int colCount = 0, colNoMesh = 0;
        foreach (var mf in cols.GetComponentsInChildren<MeshFilter>(true))
        {
            var mr = mf.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
            if (mf.sharedMesh == null) { colNoMesh++; continue; }
            var bc = mf.gameObject.GetComponent<BoxCollider>();
            if (bc == null) bc = mf.gameObject.AddComponent<BoxCollider>();
            bc.center = mf.sharedMesh.bounds.center;
            bc.size = mf.sharedMesh.bounds.size;
            colCount++;
        }
        Log("Colliders: " + colCount + " box colliders (" + colNoMesh + " without mesh)");

        // If the collider export produced nothing usable, fall back to mesh colliders on the nef.
        if (colCount == 0)
        {
            int mc = 0;
            foreach (var mf in nef.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                if (mf.GetComponent<MeshCollider>() == null) mf.gameObject.AddComponent<MeshCollider>();
                mc++;
            }
            Log("Fallback mesh colliders on nef: " + mc);
        }

        // Venus atmosphere sphere of the exterior export: its FBX material lost the cloud texture
        // (black base, white emission). Use an unlit material with the Venus cloud texture of T-000824.
        var atmos = FindDeep(ext.transform, "SM_Exterior_Backdrop_Venus_Atmosphere_01");
        if (atmos != null)
        {
            var ar = atmos.GetComponent<Renderer>();
            EnsureFolder(MatDir);
            string ap = MatDir + "/VS_Venus_Atmosphere.mat";
            var am = AssetDatabase.LoadAssetAtPath<Material>(ap);
            if (am == null) { am = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(am, ap); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/VenusSkybox/VenusClouds_Equirect_2048.png");
            am.SetTexture("_BaseMap", tex);
            am.SetColor("_BaseColor", Color.white);
            am.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(am);
            if (ar != null) { ar.sharedMaterial = am; ar.shadowCastingMode = ShadowCastingMode.Off; }
            Log("Venus atmosphere material: " + am.name + " tex=" + (tex != null));
        }
        else Log("Venus atmosphere sphere not found");

        // Mesh colliders on the visible nef geometry, so thin ledges (airlock rim H21) and props
        // missing from the box approximation are still surfaces for the glue.
        int meshCols = 0;
        foreach (var mf in nef.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            if (mf.name.StartsWith("SM_REFL_RF")) continue;
            if (mf.GetComponent<MeshCollider>() == null) { mf.gameObject.AddComponent<MeshCollider>(); meshCols++; }
        }
        Log("Mesh colliders added on nef: " + meshCols);

        // Static flags for the fixed decor.
        foreach (var t in nef.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;

        // Named landmarks.
        var airlock = FindDeep(nef.transform, "Zone_SampleAirlock");
        var r12 = FindDeep(nef.transform, "Prop_R12_Tank");
        var r12Lock = FindDeep(nef.transform, "Prop_R12_Lock");
        var silhouette = FindDeep(nef.transform, "Prop_R12_Silhouette");
        var cleanerPose = FindDeep(nef.transform, "Prop_CleanerBot_PoseNef");
        var coffee = FindDeep(nef.transform, "Prop_CoffeeStation");
        var elec = FindDeep(nef.transform, "Prop_ElecNode");
        var pip = FindDeep(nef.transform, "Char_Pip_Guardian");
        var greenhouse = FindDeep(nef.transform, "Zone_Greenhouse");
        var samplePod = FindDeep(nef.transform, "Prop_SamplePod");
        var bioPlants = FindAllDeep(nef.transform, n => n.StartsWith("Prop_BioPlant"));
        var perches = FindAllDeep(nef.transform, n => System.Text.RegularExpressions.Regex.IsMatch(n, "^H\\d\\d$"));
        var refl = FindAllDeep(nef.transform, n => n.StartsWith("SM_REFL_RF"));
        Log("Landmarks: airlock=" + P(airlock) + " r12=" + P(r12) + " r12Lock=" + P(r12Lock) + " silhouette=" + P(silhouette)
            + " cleanerPose=" + P(cleanerPose) + " coffee=" + P(coffee) + " elec=" + P(elec) + " pip=" + P(pip) + " greenhouse=" + P(greenhouse)
            + " samplePod=" + P(samplePod) + " bioPlants=" + bioPlants.Count + " perches=" + perches.Count + " RF=" + refl.Count);
        foreach (var h in perches.OrderBy(h => h.name)) Log("  perch " + h.name + " " + h.position.ToString("F2"));
        foreach (var rf in refl) Log("  refl " + rf.name + " " + rf.position.ToString("F2"));

        // ---------- Skybox and lighting ----------
        var skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/VenusSkybox/M_Venus_Clouds.mat");
        if (skyMat != null) RenderSettings.skybox = skyMat; else Log("MISSING skybox material");
        skyMatForAtmos = skyMat;
        var skyGo = new GameObject("VenusSkyEnvironment");
        var sky = skyGo.AddComponent<VenusSkyEnvironment>();
        sky.ApplySkybox();

        var sunGo = new GameObject("Warm Bay Light");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.86f, 0.66f);
        sun.intensity = 1.5f;
        sun.shadows = LightShadows.Soft;
        // Light coming from the bay (+Z in Unity if Blender +Y is the bay).
        sunGo.transform.rotation = Quaternion.LookRotation(new Vector3(0.15f, -0.55f, -1f).normalized, Vector3.up);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.52f, 0.38f);
        RenderSettings.ambientEquatorColor = new Color(0.45f, 0.38f, 0.30f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.18f, 0.15f);

        var interior = new List<Light>();
        interior.Add(PointLight("Interior_Labo", new Vector3(-8.5f, 3.2f, -0.5f), 1.1f, 12f));
        interior.Add(PointLight("Interior_CoinVie", new Vector3(3.5f, 3.2f, -3.5f), 0.9f, 12f));

        // ---------- Reflective surfaces RF1-RF5 ----------
        foreach (var rf in refl)
        {
            var rs = rf.GetComponent<ReflectiveSurface>();
            if (rs == null) rs = rf.gameObject.AddComponent<ReflectiveSurface>();
            string id = rf.name.Substring(rf.name.Length - 3);
            ReflectiveSurfaceId rid;
            if (Enum.TryParse(id, out rid)) rs.id = rid;
            rs.doubleSided = id == "RF5";
            if (rf.GetComponent<Collider>() == null)
            {
                var mf = rf.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var bc = rf.gameObject.AddComponent<BoxCollider>();
                    bc.center = mf.sharedMesh.bounds.center;
                    bc.size = mf.sharedMesh.bounds.size;
                    bc.isTrigger = true;
                }
            }
        }

        // ---------- Glue player (nuage gelatineux squishy, pas le candidat A) ----------
        var glueRoot = new GameObject("Glue_Player");
        Transform h21 = FindDeep(nef.transform, "H21");
        Vector3 glueStart = h21 != null ? h21.position : U(-11.60f, 0.00f, 1.20f);
        // Sit on the airlock rim: raycast down from the perch H21.
        glueRoot.transform.position = glueStart;
        var loco = glueRoot.AddComponent<GlueSurfaceLocomotion>();
        glueRoot.AddComponent<GlueLocomotionInput>();

        var squishyShader = Shader.Find("StationInvaders/GlueSquishy");
        if (squishyShader == null) { Log("ERROR shader StationInvaders/GlueSquishy missing"); }
        var squishyMat = new Material(squishyShader != null ? squishyShader : Shader.Find("Universal Render Pipeline/Lit"));
        squishyMat.name = "VS_Glue_Squishy";
        AssetDatabase.DeleteAsset(MatDir + "/VS_Glue_Squishy.mat");
        AssetDatabase.CreateAsset(squishyMat, MatDir + "/VS_Glue_Squishy.mat");
        var eyeMat = Mat("VS_Glue_Eye", "#1B2438", 0.15f);
        var hiMat = Mat("VS_Glue_EyeHighlight", "#FFF8EE", 0.2f);
        var mouthMat = Mat("VS_Glue_Mouth", "#C46A62", 0.35f);
        var coreMat = Mat("VS_Glue_Core", "#F6D48A", 0.4f);
        var squishyMesh = GlueSquishyVisual.BuildBodyMesh();
        AssetDatabase.DeleteAsset(PrefabDir + "/Glue_Squishy.asset");
        AssetDatabase.CreateAsset(squishyMesh, PrefabDir + "/Glue_Squishy.asset");
        var glueModel = GlueSquishyVisual.Create(glueRoot.transform, squishyMat, eyeMat, hiMat, mouthMat, coreMat, squishyMesh);
        glueModel.transform.position = glueRoot.transform.position;
        var gb = WorldBounds(glueModel);
        Log("Glue squishy bounds size " + gb.size.ToString("F3") + " at " + gb.center.ToString("F2"));

        var morph = glueRoot.AddComponent<GlueMorphController>();
        morph.visual = glueModel.transform;
        var keys = glueRoot.AddComponent<GlueShapeKeys>();
        morph.shapeKeys = keys;
        var startle = glueRoot.AddComponent<GlueReflectionStartle>();
        startle.morph = morph;
        startle.startleClip = Clip("Assets/Audio/SFX/SFX_Glue_Sursaut_Miroir.wav");

        var chem = glueRoot.AddComponent<GlueChemistry>();
        chem.visualRoot = glueModel.transform;
        chem.puddleMaterial = Mat("VS_Coffee", "#8A5A2B", 0.6f);
        glueRoot.AddComponent<GlueChargeCrackle>();

        var vit = glueRoot.AddComponent<GlueVitality>();
        var fb = glueRoot.AddComponent<GlueVitalityFeedback>();
        fb.SetVisualRoot(glueModel.transform);
        var heart = glueRoot.AddComponent<GlueHeartbeatSynth>();
        var presence = glueRoot.AddComponent<GluePresence>();
        var target = glueRoot.AddComponent<CleanerBotGlueTarget>();

        // XR Origin at glue eye height.
        var originGo = new GameObject("XR Origin (Glue)");
        originGo.transform.SetParent(glueRoot.transform, false);
        originGo.transform.localPosition = new Vector3(0f, 0.026f, 0f);
        var offset = new GameObject("Camera Offset");
        offset.transform.SetParent(originGo.transform, false);
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(offset.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.005f;
        cam.farClipPlane = 250f;
        cam.clearFlags = skyMat != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.85f, 0.66f, 0.38f);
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

        var bridge = glueRoot.AddComponent<GlueSystemsBridge>();
        bridge.locomotion = loco;
        bridge.morph = morph;
        bridge.chemistry = chem;
        bridge.vitality = vit;
        bridge.cleanerTarget = target;

        // ---------- Chemistry props ----------
        if (coffee != null)
        {
            var cs = coffee.gameObject.AddComponent<CoffeeSource>();
            var surf = new GameObject("CoffeeSurface").transform;
            surf.SetParent(coffee, true);
            var cb = WorldBounds(coffee.gameObject);
            surf.position = new Vector3(cb.center.x, cb.min.y + 0.9f, cb.center.z - 0.25f);
            cs.coffeeSurface = surf;
            cs.absorbDistance = 0.08f;
        }
        int elecCount = 0;
        foreach (var e in FindAllDeep(nef.transform, n => n.StartsWith("Prop_ElecNode")))
        {
            if (e.GetComponent<ElecNode>() == null) e.gameObject.AddComponent<ElecNode>();
            elecCount++;
        }
        Log("ElecNode components: " + elecCount);

        // ---------- R-12 lock ----------
        LockedDoor door = null;
        if (r12 != null)
        {
            var lockHost = r12Lock != null ? r12Lock.gameObject : r12.gameObject;
            var receiver = lockHost.AddComponent<ChargeReceiver>();
            receiver.receiveDistance = 0.08f;
            receiver.requiredCharge = 0.6f;
            door = r12.gameObject.AddComponent<LockedDoor>();
            door.doorLock = receiver;
            // The tank lid / hatch slides open upward.
            door.panel = r12;
            door.openOffset = new Vector3(0f, 0.25f, 0f);
            door.openSpeed = 0.08f;
        }

        // ---------- The young (KidSample) ----------
        var kidPrefabSrc = "Assets/Models/Props/KidSample/KidSample.fbx";
        Vector3 r12Pos = r12 != null ? WorldBounds(r12.gameObject).center : U(-7.5f, 1.2f, 8.5f);
        var kidInR12 = Place(kidPrefabSrc, "LePetit_R12", null, r12Pos, Quaternion.identity);
        Log("Kid capsule bounds " + WorldBounds(kidInR12).size.ToString("F3") + " (kept at source scale: capsule 6.3 cm, young 3 cm)");
        var carriedKid = Place(kidPrefabSrc, "LePetit_Transporte", null, Vector3.zero, Quaternion.identity);
        carriedKid.transform.localScale = kidInR12.transform.localScale;
        var releasePoint = new GameObject("LePetit_Liberation").transform;
        releasePoint.position = r12Pos + new Vector3(0.25f, 0.05f, -0.25f);

        // ---------- Crew ----------
        var crewRoot = new GameObject("Crew").transform;
        var poisRoot = new GameObject("CrewPointsOfInterest").transform;
        var poiDefs = new (string id, string label, Vector3 stand, Vector3 look)[]
        {
            ("POI_SasCollecte", "Sas de collecte", U(-10.8f, 0f, 0f), U(-11.8f, 0f, 0f)),
            ("POI_LaboHalden", "Labo Halden Instruments", U(-9.0f, -1.8f, 0f), U(-9.0f, -0.6f, 0f)),
            ("POI_LaboHalden_R12", "Labo, sous R-12", U(-7.6f, 0.6f, 0f), U(-7.5f, 1.2f, 0f)),
            ("POI_Cafe_Mara", "Coin vie, cafe", U(-8.9f, -5.1f, 0f), U(-8.8f, -5.6f, 0f)),
            ("POI_Cafe_SooJin", "Coin vie, cafe", U(-8.0f, -5.0f, 0f), U(-8.8f, -5.6f, 0f)),
            ("POI_PostePerso", "Poste personnel", U(-3.0f, -5.3f, 0f), U(-3.0f, -6.2f, 0f)),
            ("POI_RacksBromo", "Racks Bromo", U(4.2f, -4.8f, 0f), U(4.2f, -5.6f, 0f)),
            ("POI_Suitports", "Suitports Terminus", U(10.0f, -3.0f, 0f), U(10.8f, -3.0f, 0f)),
            ("POI_Sport_Tapis", "Sport face a la baie", U(-8.0f, 4.6f, 0f), U(-8.0f, 6.8f, 0f)),
            ("POI_Cartes_Mara", "Table de cartes", U(-7.4f, -4.2f, 0f), U(-6.9f, -4.6f, 0f)),
            ("POI_Cartes_Idris", "Table de cartes", U(-6.3f, -4.6f, 0f), U(-6.9f, -4.6f, 0f)),
            ("POI_Cartes_SooJin", "Table de cartes", U(-7.0f, -5.1f, 0f), U(-6.9f, -4.6f, 0f)),
            ("POI_Couchette_Mara", "Couchette", U(-5.6f, -4.9f, 0f), U(-5.6f, -6.9f, 0f)),
            ("POI_Couchette_SooJin", "Couchette", U(-4.4f, -4.9f, 0f), U(-4.4f, -6.9f, 0f)),
            ("POI_Ronde_Labo", "Ronde : labo", U(-8.4f, -0.4f, 0f), U(-9.0f, -0.6f, 0f)),
            ("POI_Ronde_Postes", "Ronde : postes", U(-2.6f, -4.6f, 0f), U(-3.0f, -6.2f, 0f)),
            ("POI_Ronde_Serre", "Ronde : serre", U(7.0f, -3.6f, 0f), U(7.5f, -4.6f, 0f)),
            ("POI_Ronde_Suitports", "Ronde : suitports", U(9.4f, -2.4f, 0f), U(10.8f, -3.0f, 0f)),
        };
        foreach (var d in poiDefs)
        {
            var go = new GameObject(d.id);
            go.transform.SetParent(poisRoot, false);
            go.transform.position = d.stand;
            var poi = go.AddComponent<CrewPointOfInterest>();
            poi.id = d.id;
            poi.label = d.label;
            var look = new GameObject("Look").transform;
            look.SetParent(go.transform, false);
            look.position = d.look;
            poi.lookTarget = look;
        }

        var mara = MakeCrew("Mara", CrewMemberId.Mara, "Assets/Models/Characters/Astronaut/Astronaut_Technique.fbx", crewRoot, U(10.0f, -3.0f, 0f));
        var idris = MakeCrew("Idris", CrewMemberId.Idris, "Assets/Models/Characters/Astronaut/Astronaut_Equipage.fbx", crewRoot, U(4.2f, -4.8f, 0f));
        var soojin = MakeCrew("Soojin", CrewMemberId.SooJin, "Assets/Models/Characters/Astronaut/Astronaut_Labo.fbx", crewRoot, U(-9.0f, -1.8f, 0f));

        var dirGo = new GameObject("CrewDirector");
        var director = dirGo.AddComponent<CrewDirector>();
        director.schedule = AssetDatabase.LoadAssetAtPath<CrewSchedule>("Assets/Scripts/AI/Crew/Data/CrewSchedule_3Quarts.asset");
        if (director.schedule == null) Log("MISSING crew schedule");
        director.crew = new[] { mara, idris, soojin };
        director.glue = presence;
        director.interiorLights = interior.ToArray();
        director.loopShifts = false;

        foreach (var m in new[] { mara, idris, soojin }) BioRefugeSource.AttachToHuman(m.gameObject);

        // Intro carrier: Mara carries the pod (she took part in the collection).
        var carrier = mara.transform;

        // ---------- Biological refuges: plants and greenhouse ----------
        int plantCount = 0;
        foreach (var bp in bioPlants)
        {
            var src = bp.gameObject.GetComponent<BioRefugeSource>();
            if (src == null) src = bp.gameObject.AddComponent<BioRefugeSource>();
            src.Configure(BioRefugeKind.BioPlant);
            plantCount++;
        }
        if (greenhouse != null)
        {
            var src = greenhouse.gameObject.GetComponent<BioRefugeSource>();
            if (src == null) src = greenhouse.gameObject.AddComponent<BioRefugeSource>();
            src.Configure(BioRefugeKind.Greenhouse);
        }
        // Extra plant refuge props from the station kit if the nef has none.
        if (plantCount == 0)
        {
            var p = Place("Assets/Models/Props/StationKit/Prop_BioPlant.fbx", "Prop_BioPlant_Relais", env, U(-5.0f, -5.2f, 0.6f), Quaternion.identity);
            var src = p.AddComponent<BioRefugeSource>();
            src.Configure(BioRefugeKind.BioPlant);
            plantCount++;
        }
        Log("BioPlant refuges: " + plantCount + ", greenhouse: " + (greenhouse != null));

        // ---------- Magnetic cleaner robot ----------
        if (cleanerPose != null) { cleanerPose.gameObject.SetActive(false); cleanerPose.name = "Prop_CleanerBot_PoseNef"; } // replaced by the animated cleaner model
        Vector3 botStart = cleanerPose != null ? cleanerPose.position : U(-7.5f, 1.2f, 8.0f);
        var botGo = new GameObject("Prop_CleanerBot");
        botGo.transform.position = botStart;
        var botModel = Place("Assets/Models/Props/CleanerBot/Prop_CleanerBot.fbx", "CleanerBot_Model", botGo.transform, botStart, Quaternion.identity);
        botModel.transform.SetParent(botGo.transform, true);
        var bb = WorldBounds(botModel);
        Log("Cleaner model bounds size " + bb.size.ToString("F3") + " at " + bb.center.ToString("F2"));
        float botDiam = Mathf.Max(bb.size.x, bb.size.z);
        if (botDiam > 0.001f && (botDiam > 0.7f || botDiam < 0.25f))
        {
            botModel.transform.localScale *= 0.45f / botDiam;
            Log("Cleaner model rescaled to 45 cm");
        }
        bb = WorldBounds(botModel);
        botModel.transform.position += Vector3.up * (botStart.y - bb.min.y);
        if (bb.size.y > Mathf.Min(bb.size.x, bb.size.z) * 1.5f)
        {
            botModel.transform.rotation = Quaternion.Euler(-90f, 0f, 0f) * botModel.transform.rotation;
            bb = WorldBounds(botModel);
            if (bb.size.y > Mathf.Min(bb.size.x, bb.size.z) * 1.5f) { botModel.transform.rotation = Quaternion.Euler(180f, 0f, 0f) * botModel.transform.rotation; bb = WorldBounds(botModel); }
            botModel.transform.position += Vector3.up * (botStart.y - bb.min.y);
            Log("Cleaner laid flat, bounds " + bb.size.ToString("F3"));
        }
        botModel.transform.SetParent(botGo.transform, true);
        var motor = botGo.AddComponent<CleanerBotMotor>();
        var bot = botGo.AddComponent<CleanerBot>();
        var vis = botGo.AddComponent<CleanerBotPlaceholderVisual>();
        vis.buildPlaceholder = false;
        vis.showStateLabel = false;
        botGo.AddComponent<CleanerBotChargeReceiver>();
        var wpRoot = new GameObject("CleanerPatrol").transform;
        var wps = new List<Transform>();
        Vector3[] patrol = {
            new Vector3(botStart.x - 1.2f, botStart.y, botStart.z - 0.6f),
            new Vector3(botStart.x + 1.2f, botStart.y, botStart.z - 0.6f),
            new Vector3(botStart.x + 1.2f, botStart.y, botStart.z + 0.8f),
            new Vector3(botStart.x - 1.2f, botStart.y, botStart.z + 0.8f),
        };
        for (int i = 0; i < patrol.Length; i++)
        {
            var wp = new GameObject("WP_" + (i + 1)).transform;
            wp.SetParent(wpRoot, false);
            Vector3 p = patrol[i];
            RaycastHit hit;
            if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out hit, 3f, ~0, QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
            wp.position = p;
            wps.Add(wp);
        }
        bot.patrolPoints.AddRange(wps);
        AddAudio(botGo, "Assets/Audio/SFX/SFX_RobotNettoyeur_Bourdonnement_Loop.wav", true, 0.25f, true);

        // ---------- Pip ----------
        // Char_Pip_Guardian is already part of the nef export (fixed pose). Nothing to add.

        // ---------- Audio ----------
        var ambGo = new GameObject("Ambience_Nef_Terminus");
        var amb = AddAudio(ambGo, "Assets/Audio/Ambience/AMB_Nef_Terminus_Venus_Loop.wav", true, 0.35f, false);
        var resGo = new GameObject("Resonance_R12");
        resGo.transform.position = r12Pos;
        var res = AddAudio(resGo, "Assets/Audio/SFX/SFX_R12_Resonance_Douce.wav", true, 0.3f, true);
        res.playOnAwake = false;
        res.maxDistance = 20f;
        res.rolloffMode = AudioRolloffMode.Linear;

        // ---------- Fade ----------
        var fadePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/VrFade.prefab");
        CanvasGroup fadeGroup = null;
        if (fadePrefab != null)
        {
            var fadeGo = (GameObject)PrefabUtility.InstantiatePrefab(fadePrefab);
            fadeGo.name = "VrFade";
            fadeGroup = fadeGo.GetComponentInChildren<CanvasGroup>(true);
            var fadeCanvas = fadeGo.GetComponentInChildren<Canvas>(true);
            if (fadeCanvas != null) { fadeCanvas.renderMode = RenderMode.ScreenSpaceCamera; fadeCanvas.worldCamera = cam; fadeCanvas.planeDistance = 0.2f; }
        }
        else Log("MISSING VrFade prefab");
        var arrival = new GameObject("Chapter1Arrival");
        var arr = arrival.AddComponent<Chapter1Arrival>();
        arr.fadeGroup = null; // the flow drives the fade

        // ---------- Flow ----------
        var flowGo = new GameObject("VerticalSliceFlow");
        var flow = flowGo.AddComponent<VerticalSliceFlow>();
        flow.glue = glueRoot.transform;
        flow.locomotion = loco;
        flow.bridge = bridge;
        flow.chemistry = chem;
        flow.carrier = carrier;
        flow.samplePod = samplePod;
        flow.carriedKid = carriedKid.transform;
        flow.kidInR12 = kidInR12.transform;
        flow.kidSilhouette = silhouette;
        flow.carrierStart = U(-10.8f, 0f, 0f);
        flow.carrierLab = U(-9.0f, -1.8f, 0f);
        flow.carrierR12 = U(-7.6f, 0.6f, 0f);
        flow.fade = fadeGroup;
        flow.ambience = amb;
        flow.resonance = res;
        flow.r12Door = door;
        flow.r12Lock = r12Lock;
        flow.kidReleasePoint = releasePoint;
        flow.releaseSound = res;

        // Snap glue onto the surface under H21.
        Physics.SyncTransforms();
        RaycastHit gh;
        if (Physics.Raycast(glueStart + Vector3.up * 0.3f, Vector3.down, out gh, 1.5f, ~0, QueryTriggerInteraction.Ignore))
        {
            glueRoot.transform.position = gh.point + gh.normal * 0.024f;
            Log("Glue start snapped to " + gh.collider.name + " at " + glueRoot.transform.position.ToString("F3"));
        }
        else Log("Glue start: no surface under H21, left at " + glueStart.ToString("F2"));

        // ---------- Prefabs ----------
        PrefabUtility.SaveAsPrefabAsset(glueRoot, PrefabDir + "/Glue_Player.prefab");
        PrefabUtility.SaveAsPrefabAsset(botGo, PrefabDir + "/Prop_CleanerBot.prefab");
        PrefabUtility.SaveAsPrefabAsset(mara.gameObject, PrefabDir + "/Crew_Mara.prefab");
        PrefabUtility.SaveAsPrefabAsset(idris.gameObject, PrefabDir + "/Crew_Idris.prefab");
        PrefabUtility.SaveAsPrefabAsset(soojin.gameObject, PrefabDir + "/Crew_Soojin.prefab");
        PrefabUtility.SaveAsPrefabAsset(kidInR12, PrefabDir + "/LePetit.prefab");
        PrefabUtility.SaveAsPrefabAsset(nef, PrefabDir + "/NefTerminus.prefab");

        // ---------- Missing references ----------
        int missing = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                foreach (var c in t.GetComponents<Component>())
                    if (c == null) { missing++; Log("MISSING SCRIPT on " + t.name); }
        Log("Missing scripts: " + missing);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Log("Scene saved: " + ScenePath);

        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == ScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Log("Added to build settings");
        }
    }

    static string P(Transform t) => t == null ? "ABSENT" : t.position.ToString("F2");

    static Light PointLight(string name, Vector3 pos, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.9f, 0.75f);
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    static void ScaleToHeight(GameObject go, float target, string label)
    {
        var b = WorldBounds(go);
        Log(label + " bounds size " + b.size.ToString("F3"));
        float h = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (h > 0.0001f && (h > target * 2f || h < target * 0.5f))
        {
            go.transform.localScale *= target / h;
            Log(label + " rescaled to " + target + " m");
        }
    }

    static CrewMember MakeCrew(string name, CrewMemberId id, string model, Transform parent, Vector3 pos)
    {
        var root = new GameObject("Crew_" + name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        var visual = Place(model, "Astronaut_" + name, root.transform, pos, Quaternion.identity);
        visual.transform.SetParent(root.transform, true);
        var b = WorldBounds(visual);
        Log("Astronaut " + name + " bounds size " + b.size.ToString("F2"));
        if (b.size.y > 0.01f && (b.size.y > 2.4f || b.size.y < 1.2f))
        {
            visual.transform.localScale *= 1.75f / b.size.y;
            Log("Astronaut " + name + " rescaled to 1.75 m");
        }
        b = WorldBounds(visual);
        if (b.size.z > b.size.y * 1.3f)
        {
            visual.transform.rotation = Quaternion.Euler(90f, 0f, 0f) * visual.transform.rotation;
            b = WorldBounds(visual);
            if (b.size.z > b.size.y * 1.3f) { visual.transform.rotation = Quaternion.Euler(180f, 0f, 0f) * visual.transform.rotation; b = WorldBounds(visual); }
            Log("Astronaut " + name + " rotated upright, bounds " + b.size.ToString("F2"));
        }
        visual.transform.position += Vector3.up * (pos.y - b.min.y);
        var m = root.AddComponent<CrewMember>();
        m.memberId = id;
        m.displayName = name;
        m.body = visual.transform;
        var v = root.AddComponent<CrewPlaceholderVisual>();
        v.member = m;
        return m;
    }
}
