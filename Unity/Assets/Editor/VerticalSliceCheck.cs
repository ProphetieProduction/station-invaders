using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StationInvaders.Integration;
using StationInvaders.Chemistry;
using StationInvaders.Locomotion;

/// <summary>Inspection, captures and play-mode check of the Vertical Slice scene (T-000825).</summary>
public static class VerticalSliceCheck
{
    const string ScenePath = "Assets/Scenes/VerticalSlice.unity";
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string OutDir = "Library/VerticalSlice";
    const string PlayKey = "VerticalSliceCheck.Play";

    static string Abs(string p) => Path.GetFullPath(p);

    [MenuItem("Station Invaders/Inspect Vertical Slice Scene")]
    public static void Inspect()
    {
        Directory.CreateDirectory(OutDir);
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Physics.SyncTransforms();

        int missing = 0, missingRefs = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                foreach (var c in t.GetComponents<Component>())
                {
                    if (c == null) { missing++; sb.AppendLine("MISSING SCRIPT on " + PathOf(t)); continue; }
                    var so = new SerializedObject(c);
                    var it = so.GetIterator();
                    while (it.NextVisible(true))
                    {
                        if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == null && it.objectReferenceInstanceIDValue != 0)
                        {
                            missingRefs++;
                            sb.AppendLine("MISSING REF " + PathOf(t) + " :: " + c.GetType().Name + "." + it.propertyPath);
                        }
                    }
                }
            }
        }
        sb.AppendLine("Missing scripts: " + missing + ", missing references: " + missingRefs);

        var glue = GameObject.Find("Glue_Player");
        sb.AppendLine("Glue at " + (glue != null ? glue.transform.position.ToString("F3") : "ABSENT"));
        if (glue != null)
        {
            var cols = Physics.OverlapSphere(glue.transform.position, 1.5f, ~0, QueryTriggerInteraction.Collide);
            sb.AppendLine("Colliders within 1.5 m of glue: " + cols.Length);
            foreach (var c in cols.OrderBy(c => Vector3.Distance(c.bounds.center, glue.transform.position)).Take(12))
                sb.AppendLine("  " + PathOf(c.transform) + " bounds " + c.bounds.center.ToString("F2") + " size " + c.bounds.size.ToString("F2") + (c.isTrigger ? " trigger" : ""));
            RaycastHit hit;
            foreach (var d in new[] { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                bool h = Physics.Raycast(glue.transform.position, d, out hit, 3f, ~0, QueryTriggerInteraction.Ignore);
                sb.AppendLine("  ray " + d + " -> " + (h ? PathOf(hit.collider.transform) + " d=" + hit.distance.ToString("F3") : "none"));
            }
            var smr = glue.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var mr = glue.GetComponentsInChildren<MeshRenderer>(true);
            sb.AppendLine("Glue renderers: skinned " + smr.Length + ", mesh " + mr.Length);
            foreach (var s in smr) sb.AppendLine("  skinned " + s.name + " shapes " + s.sharedMesh.blendShapeCount + " bounds " + s.bounds.size.ToString("F3") + " mats " + string.Join(",", s.sharedMaterials.Select(m => m != null ? m.name + "/" + m.shader.name : "null")));
            foreach (var s in mr) sb.AppendLine("  mesh " + s.name + " bounds " + s.bounds.size.ToString("F3"));
        }

        foreach (var name in new[] { "Crew_Mara", "Crew_Idris", "Crew_Soojin", "Prop_CleanerBot", "LePetit_R12", "LePetit_Transporte", "Prop_R12_Tank", "Prop_R12_Lock", "Zone_SampleAirlock", "Char_Pip_Guardian", "Prop_CoffeeStation" })
        {
            var go = FindInactive(name);
            if (go == null) { sb.AppendLine(name + ": ABSENT"); continue; }
            var rs = go.GetComponentsInChildren<Renderer>(true);
            Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            sb.AppendLine(name + ": active=" + go.activeInHierarchy + " pos=" + go.transform.position.ToString("F2") + " rot=" + go.transform.eulerAngles.ToString("F0") + " bounds center=" + b.center.ToString("F2") + " size=" + b.size.ToString("F2") + " renderers=" + rs.Length);
            foreach (Transform ch in go.transform) sb.AppendLine("   child " + ch.name + " rot " + ch.eulerAngles.ToString("F0") + " scale " + ch.localScale.ToString("F3"));
        }

        // Materials with missing shaders or pink.
        int badMat = 0;
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            foreach (var m in r.sharedMaterials)
                if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader") { badMat++; sb.AppendLine("BAD MATERIAL on " + PathOf(r.transform)); }
        sb.AppendLine("Bad materials: " + badMat);
        sb.AppendLine("Skybox: " + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "none"));

        // Collider list summary near airlock
        var cols2 = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        sb.AppendLine("Total colliders: " + cols2.Length);

        // Captures
        var camGo = new GameObject("VS_CaptureCam");
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 400f;
        cam.clearFlags = CameraClearFlags.Skybox;
        Shot(cam, "cap-01-sas-glue", glue != null ? glue.transform.position + new Vector3(-0.35f, 0.12f, -0.25f) : Vector3.zero, glue != null ? glue.transform.position : Vector3.zero, 60f);
        Shot(cam, "cap-02-nef-ensemble", new Vector3(10.5f, 3.0f, -3.5f), new Vector3(-4f, 3f, 1f), 75f);
        var r12 = FindInactive("Prop_R12_Tank");
        if (r12 != null) Shot(cam, "cap-03-r12", r12.transform.position + new Vector3(-1.2f, -0.6f, 1.4f), RendererCenter(r12), 55f);
        var mara = FindInactive("Crew_Mara");
        if (mara != null) Shot(cam, "cap-04-mara", mara.transform.position + new Vector3(-2.5f, 1.4f, -2.5f), mara.transform.position + Vector3.up * 0.9f, 50f);
        Shot(cam, "cap-05-baie", new Vector3(0f, 2.5f, 2f), new Vector3(0f, 4f, -8f), 70f);
        var bot = FindInactive("Prop_CleanerBot");
        if (bot != null) Shot(cam, "cap-06-nettoyeur", RendererCenter(bot) + new Vector3(-0.6f, 0.4f, 0.6f), RendererCenter(bot), 50f);
        var maraGo = FindInactive("Crew_Mara");
        if (maraGo != null) Shot(cam, "cap-07-mara-face", maraGo.transform.position + new Vector3(1.6f, 1.3f, -2.6f), maraGo.transform.position + Vector3.up * 1.0f, 45f);
        var idrisGo = FindInactive("Crew_Idris");
        if (idrisGo != null) Shot(cam, "cap-08-idris", idrisGo.transform.position + new Vector3(2.2f, 1.4f, -2.2f), idrisGo.transform.position + Vector3.up * 1.0f, 45f);
        var sooGo = FindInactive("Crew_Soojin");
        if (sooGo != null) Shot(cam, "cap-09-soojin", sooGo.transform.position + new Vector3(-2.4f, 1.4f, -1.6f), sooGo.transform.position + Vector3.up * 1.0f, 45f);
        if (bot != null) Shot(cam, "cap-10-nettoyeur", RendererCenter(bot) + new Vector3(-0.7f, 0.5f, 0.7f), RendererCenter(bot), 45f);
        if (r12 != null) Shot(cam, "cap-11-r12", RendererCenter(r12) + new Vector3(-1.6f, -0.3f, 1.8f), RendererCenter(r12), 50f);
        if (glue != null) Shot(cam, "cap-12-glue", glue.transform.position + new Vector3(-0.12f, 0.06f, -0.10f), glue.transform.position + Vector3.up * 0.03f, 50f);
        UnityEngine.Object.DestroyImmediate(camGo);

        File.WriteAllText(Abs(OutDir + "/inspect-report.txt"), sb.ToString());
        Debug.Log("[VerticalSliceCheck]\n" + sb.ToString());
    }

    static Vector3 RendererCenter(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return go.transform.position;
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b.center;
    }

    static void Shot(Camera cam, string name, Vector3 pos, Vector3 look, float fov)
    {
        cam.transform.position = pos;
        cam.transform.LookAt(look);
        cam.fieldOfView = fov;
        int w = 1280, h = 720;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var prev = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = prev;
        File.WriteAllBytes(Abs(OutDir + "/" + name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
    }

    static GameObject FindInactive(string name)
    {
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == name) return t.gameObject;
        return null;
    }

    static string PathOf(Transform t)
    {
        string s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    // ---------- Play mode check ----------
    public static void RunPlay()
    {
        SessionState.SetBool(PlayKey, true);
        EditorApplication.ExitPlaymode();
        // Start from the main menu: the check presses New game and follows the load into VerticalSlice.
        EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        var host = new GameObject("VerticalSlicePlayCheck");
        host.AddComponent<VerticalSlicePlayCheck>();
        EditorApplication.EnterPlaymode();
    }
}

public class VerticalSlicePlayCheck : MonoBehaviour
{
    readonly StringBuilder sb = new StringBuilder();
    readonly List<string> errors = new List<string>();
    float t0;
    int step;
    float stepAt;
    VerticalSliceFlow flow;
    GameObject glue;
    bool sawIntroTransport;

    void OnEnable() { Application.logMessageReceived += OnLog; }
    void OnDisable() { Application.logMessageReceived -= OnLog; }

    void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            errors.Add(type + ": " + msg);
    }

    void Start()
    {
        DontDestroyOnLoad(gameObject);
        t0 = Time.time;
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MainMenu")
        {
            fromMenu = true;
            step = -2;
            sb.AppendLine("Play check start in scene MainMenu (Nouvelle partie / New game).");
            return;
        }
        Bind();
        sb.AppendLine("Play check start. flow=" + (flow != null) + " glue=" + (glue != null));
    }

    bool fromMenu;

    void Bind()
    {
        flow = FindFirstObjectByType<VerticalSliceFlow>();
        glue = GameObject.Find("Glue_Player");
    }

    void MenuStep(float t)
    {
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (step == -2 && t > 2f)
        {
            var menu = FindFirstObjectByType<StationInvaders.UI.MainMenuController>();
            if (menu == null)
            {
                sb.AppendLine("FAIL MainMenuController absent in " + scene);
                Finish(false); step = 99; return;
            }
            sb.AppendLine("t=" + t.ToString("F1") + " menu scene=" + scene + " page=" + menu.CurrentPage + " selected=" + menu.SelectedLabel + " Chapter1Scene=" + StationInvaders.UI.MainMenuController.Chapter1Scene);
            menu.SelectLabel("New game");
            menu.Confirm();
            sb.AppendLine("t=" + t.ToString("F1") + " New game pressed, page=" + menu.CurrentPage + " chapterRequested=" + menu.ChapterRequested);
            if (menu.CurrentPage == "Confirm") { menu.Confirm(); sb.AppendLine("confirm accepted"); }
            step = -1;
            return;
        }
        if (step == -1)
        {
            if (scene == "VerticalSlice")
            {
                Bind();
                if (flow != null && glue != null)
                {
                    sb.AppendLine("t=" + t.ToString("F1") + " MainMenu loaded scene " + scene + " flow=True glue=" + glue.name);
                    bool squishy = false, candA = false;
                    foreach (var tr in glue.GetComponentsInChildren<Transform>(true)) { if (tr.name == "Glue_Squishy") squishy = true; if (tr.name.StartsWith("Glue_Candidat")) candA = true; }
                    sb.AppendLine("Glue visual: " + (squishy ? "Glue_Squishy present" : "Glue_Squishy ABSENT") + ", candidat A/B/C present: " + candA);
                    t0 = Time.time;
                    step = 0;
                    return;
                }
            }
            if (t > 40f)
            {
                sb.AppendLine("FAIL menu did not open VerticalSlice in 40 s, scene=" + scene);
                Finish(false); step = 99;
            }
        }
    }

    void Update()
    {
        float t = Time.time - t0;
        if (step < 0) { MenuStep(t); return; }
        if (flow != null && flow.Phase == SlicePhase.IntroTransport) sawIntroTransport = true;
        if (step == 0 && t > 3f)
        {
            sb.AppendLine((fromMenu ? "after menu, " : "") + "t=3 phase=" + (flow != null ? flow.Phase.ToString() : "?") + " glue=" + Pos());
            step = 1;
        }
        if (step == 1 && flow != null && flow.Phase == SlicePhase.Libre)
        {
            var loco = glue.GetComponent<GlueSurfaceLocomotion>();
            sb.AppendLine("Intro finished at t=" + t.ToString("F1") + " sawTransport=" + sawIntroTransport + " locoEnabled=" + loco.enabled + " state=" + loco.State + " glue=" + Pos());
            var carrier = flow.carrier;
            sb.AppendLine("Carrier at " + (carrier != null ? carrier.position.ToString("F2") : "?"));
            var kid = flow.kidInR12;
            sb.AppendLine("Kid in R12 active=" + (kid != null && kid.gameObject.activeInHierarchy) + " pos=" + (kid != null ? kid.position.ToString("F2") : "?"));
            step = 2;
            stepAt = t;
        }
        if (step == 1 && t > 60f)
        {
            sb.AppendLine("FAIL intro did not reach Libre in 60 s, phase=" + flow.Phase);
            Finish(false);
            step = 99;
        }
        if (step == 2 && t > stepAt + 2f)
        {
            var brOff = glue.GetComponent<GlueSystemsBridge>(); if (brOff != null && File.Exists("Library/VerticalSlice/nobridge")) { brOff.enabled = false; sb.AppendLine("TEST bridge disabled"); }
            input = glue.GetComponent<GlueLocomotionInput>();
            loco = glue.GetComponent<GlueSurfaceLocomotion>();
            cam = loco != null ? loco.viewCamera : null;
            var node = FindFirstObjectByType<ElecNode>();
            navGoal = node != null ? node.ContactPoint : glue.transform.position;
            navName = "ElecNode";
            lastPos = glue.transform.position;
            lastProgressAt = t;
            sb.AppendLine("Drive start toward " + navName + " " + navGoal.ToString("F2") + " from " + Pos() + " (locomotion input, no teleport)");
            LoadRoute("Library/VerticalSlice/path-node.txt", navGoal);
            step = 3;
            stepAt = t;
        }
        if (step == 3 || step == 5)
        {
            FollowRoute(t);
            float dist = Vector3.Distance(glue.transform.position, navGoal);
            if (t > nextSample)
            {
                sb.AppendLine("t=" + t.ToString("F1") + " drive " + navName + " dist=" + dist.ToString("F3") + " glue=" + Pos() + " state=" + loco.State + " travelled=" + travelled.ToString("F2") + " jumps=" + jumps);
                nextSample = t + 8f;
            }
            bool reached = (step == 3 ? dist <= 0.046f : dist <= 0.052f) || (routeDone && dist <= (step == 3 ? 0.05f : 0.06f));
            if (reached)
            {
                StopDrive();
                if (step == 3)
                {
                    sb.AppendLine("Reached ElecNode by crawling at t=" + t.ToString("F1") + " dist=" + dist.ToString("F3") + " glue=" + Pos());
                    step = 4;
                    stepAt = t;
                }
                else
                {
                    sb.AppendLine("Reached R-12 lock by crawling at t=" + t.ToString("F1") + " dist=" + dist.ToString("F3") + " glue=" + Pos());
                    step = 6;
                    stepAt = t;
                }
            }
            else if (t > stepAt + 420f)
            {
                StopDrive();
                sb.AppendLine("FAIL drive to " + navName + " timed out, dist=" + dist.ToString("F3") + " glue=" + Pos() + " travelled=" + travelled.ToString("F2"));
                Finish(false);
                step = 99;
            }
        }
        if (step == 4 && t > stepAt + 3.5f)
        {
            var chem = glue.GetComponent<GlueChemistry>();
            sb.AppendLine("Charge at ElecNode: " + chem.Charge01.ToString("F3"));
            var lockT = flow.r12Lock != null ? flow.r12Lock : flow.r12Door.transform;
            var recv = flow.r12Door != null ? flow.r12Door.doorLock : null;
            navGoal = recv != null ? recv.ContactPoint : lockT.position;
            navName = "R-12 lock";
            lastPos = glue.transform.position;
            lastProgressAt = t;
            sb.AppendLine("Drive toward " + navName + " " + navGoal.ToString("F2") + " from " + Pos());
            LoadRoute("Library/VerticalSlice/path-lock.txt", navGoal);
            step = 5;
            stepAt = t;
        }
        if (step == 6 && t > stepAt + 3.5f)
        {
            var chem = glue.GetComponent<GlueChemistry>();
            var door = flow.r12Door;
            sb.AppendLine("At lock: charge=" + chem.Charge01.ToString("F3") + " discharges=" + chem.DischargeCount + " doorLocked=" + door.IsLocked + " doorOpen=" + door.IsOpen + " phase=" + flow.Phase + " travelled=" + travelled.ToString("F2") + " jumps=" + jumps);
            step = 7;
            stepAt = t;
        }
        if (step == 7 && t > stepAt + 4f)
        {
            var kid = flow.kidInR12;
            sb.AppendLine("End: phase=" + flow.Phase + " kid=" + (kid != null ? kid.position.ToString("F2") : "?") + " doorOpen=" + flow.r12Door.IsOpen + " travelled=" + travelled.ToString("F2") + " jumps=" + jumps);
            bool ok = flow.Phase == SlicePhase.PetitLibere && jumps == 0;
            Finish(ok);
            step = 99;
        }
    }

    GlueLocomotionInput input;
    GlueSurfaceLocomotion loco;
    Camera cam;
    Vector3 navGoal;
    string navName;
    Vector3 lastPos;
    float lastProgressAt;
    float nextSample;
    float travelled;
    int jumps;
    int strafeSign = 1;
    float bestDist = 999f;
    float nextDbg;
    Vector3 lastDriveGoal = new Vector3(9999f, 9999f, 9999f);

    readonly List<Vector3> route = new List<Vector3>();
    int routeIdx;
    bool routeDone;
    float routeBest;
    float routeProgressAt;
    float captureAt;
    int captureIdx;
    Camera observer;
    readonly List<Vector3> trace = new List<Vector3>(); readonly List<Vector3> traceN = new List<Vector3>();

    void LoadRoute(string file, Vector3 finalGoal)
    {
        route.Clear(); routeIdx = 0; routeDone = false; routeBest = 999f;
        if (File.Exists(file))
        {
            foreach (var line in File.ReadAllLines(file))
            {
                var p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 3) continue;
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                route.Add(new Vector3(float.Parse(p[0], ci), float.Parse(p[1], ci), float.Parse(p[2], ci)));
            }
        }
        route.Add(finalGoal);
        // Skip leading waypoints already behind the glue.
        while (routeIdx < route.Count - 1 && Vector3.Distance(glue.transform.position, route[routeIdx]) < 0.08f) routeIdx++;
        sb.AppendLine("Route loaded: " + route.Count + " waypoints from " + file);
        routeProgressAt = Time.time - t0;
    }

    void FollowRoute(float t)
    {
        if (glue == null || loco == null) return;
        Vector3 pos = glue.transform.position;
        if (trace.Count == 0 || Vector3.Distance(trace[trace.Count - 1], pos) > 0.1f) trace.Add(pos); traceN.Add(loco.SurfaceNormal);
        while (routeIdx < route.Count - 1 && Vector3.Distance(pos, route[routeIdx]) < 0.09f) { routeIdx++; routeBest = 999f; routeProgressAt = t; }
        if (routeIdx >= route.Count - 1 && Vector3.Distance(pos, route[route.Count - 1]) < 0.09f) routeDone = true;
        Vector3 target = route[Mathf.Min(routeIdx, route.Count - 1)];
        float d = Vector3.Distance(pos, target);
        if (d < routeBest - 0.02f) { routeBest = d; routeProgressAt = t; }
        navGoalForDrive = target;
        if (t - routeProgressAt > 6f && routeIdx < route.Count - 1)
        {
            sb.AppendLine("t=" + t.ToString("F1") + " waypoint " + routeIdx + " stalled at d=" + d.ToString("F3") + " glue=" + Pos() + ", skipping");
            routeIdx++; routeBest = 999f; routeProgressAt = t;
            target = route[routeIdx];
        }
        DriveToward(target, t);
        if (t >= nextDbg)
        {
            nextDbg = t + 1f;
            var br = glue.GetComponent<GlueSystemsBridge>();
            var mo = glue.GetComponent<StationInvaders.Morphing.GlueMorphController>();
            sb.AppendLine("  dbg t=" + t.ToString("F1") + " idx=" + routeIdx + " target=" + target.ToString("F3") + " glue=" + Pos() + " n=" + loco.SurfaceNormal.ToString("F2") + " state=" + loco.State + " ev=" + loco.LastEvent + " camF=" + (cam != null ? cam.transform.forward.ToString("F2") : "?") + " head=" + loco.Heading.ToString("F2") + " bridgeMoves=" + (br != null ? br.ExternalMoves : -1) + " inflate=" + (mo != null ? mo.Inflate01.ToString("F2") : "?") + " up=" + glue.transform.up.ToString("F2"));
        }
        if (t > captureAt)
        {
            captureAt = t + 12f;
            Capture(t);
        }
    }
    Vector3 navGoalForDrive;

    void Capture(float t)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        if (observer == null)
        {
            var go = new GameObject("VS_Observer");
            observer = go.AddComponent<Camera>();
            observer.nearClipPlane = 0.01f; observer.farClipPlane = 300f;
            observer.clearFlags = CameraClearFlags.Skybox;
        }
        Vector3 gp = glue.transform.position;
        Vector3 n = loco.SurfaceNormal;
        Vector3 side = Vector3.Cross(n, Vector3.up);
        if (side.sqrMagnitude < 0.01f) side = Vector3.Cross(n, Vector3.forward);
        side.Normalize();
        Vector3 eye = gp + n * 0.22f + side * 0.16f + Vector3.up * 0.05f;
        observer.transform.position = eye;
        observer.transform.LookAt(gp);
        observer.fieldOfView = 45f;
        int w = 960, h = 540;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        observer.targetTexture = rt;
        observer.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        observer.targetTexture = null;
        Directory.CreateDirectory("Library/VerticalSlice/play");
        File.WriteAllBytes(Path.GetFullPath("Library/VerticalSlice/play/route-" + captureIdx.ToString("D2") + "-t" + Mathf.RoundToInt(t) + ".png"), tex.EncodeToPNG());
        Destroy(tex); rt.Release(); Destroy(rt);
        captureIdx++;
    }
    void DriveToward(Vector3 goal, float t)
    {
        if (input == null || loco == null || glue == null) return;
        if ((goal - lastDriveGoal).sqrMagnitude > 0.0001f)
        {
            // New waypoint: forget the best distance reached toward the previous one,
            // otherwise the driver strafes sideways forever once a later waypoint is farther away.
            lastDriveGoal = goal;
            bestDist = 999f;
            lastProgressAt = t;
        }
        Vector3 pos = glue.transform.position;
        float moved = Vector3.Distance(pos, lastPos);
        if (moved > 0.35f) jumps++;
        else travelled += moved;
        lastPos = pos;

        Vector3 normal = loco.SurfaceNormal;
        Vector3 to = Vector3.ProjectOnPlane(goal - pos, normal);
        float dist = Vector3.Distance(pos, goal);
        if (dist < bestDist - 0.03f) { bestDist = dist; lastProgressAt = t; }
        if (t - lastProgressAt > 2.5f)
        {
            strafeSign = -strafeSign;
            lastProgressAt = t;
            to = Vector3.Cross(normal, to.sqrMagnitude > 1e-5f ? to.normalized : loco.Heading) * strafeSign;
        }
        if (to.sqrMagnitude < 1e-6f) to = loco.Heading;
        to.Normalize();

        Vector3 viewF = cam != null ? cam.transform.forward : loco.Heading;
        Vector3 fwd = Vector3.ProjectOnPlane(viewF, normal);
        if (fwd.sqrMagnitude < 0.04f) fwd = Vector3.ProjectOnPlane(loco.Heading, normal);
        if (fwd.sqrMagnitude < 1e-6f) fwd = loco.Heading;
        fwd.Normalize();
        Vector3 right = Vector3.Cross(normal, fwd).normalized;
        var intent = new GlueLocomotionInput.Intent();
        intent.move = new Vector2(Vector3.Dot(to, right), Vector3.Dot(to, fwd));
        if (intent.move.sqrMagnitude > 1f) intent.move.Normalize();
        input.InjectForTest(intent);
    }

    void StopDrive()
    {
        if (input == null) return;
        var intent = new GlueLocomotionInput.Intent();
        intent.move = Vector2.zero;
        input.InjectForTest(intent);
    }
    string Pos() => glue != null ? glue.transform.position.ToString("F3") : "?";

    void Finish(bool ok)
    {
        sb.AppendLine("Trace (" + trace.Count + " points, every >= 0.1 m):");
        var tl = new StringBuilder(); for (int q = 0; q < trace.Count; q++) tl.Append(trace[q].ToString("F2") + "n" + traceN[q].ToString("F1") + " "); sb.AppendLine(tl.ToString());
        sb.AppendLine("Errors/exceptions logged: " + errors.Count);
        foreach (var e in errors.Distinct().Take(20)) sb.AppendLine("  " + e);
        sb.AppendLine(ok ? "RESULT PASS" : "RESULT FAIL");
        Directory.CreateDirectory("Library/VerticalSlice");
        File.WriteAllText(Path.GetFullPath("Library/VerticalSlice/play-report.txt"), sb.ToString());
        Debug.Log("[VerticalSlicePlayCheck]\n" + sb.ToString());
        EditorApplication.Exit(ok && errors.Count == 0 ? 0 : 3);
    }
}

