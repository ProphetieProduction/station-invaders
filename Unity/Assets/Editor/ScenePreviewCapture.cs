using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace StationInvaders.EditorTools
{
    /// <summary>
    /// Renders real URP preview screenshots of a Station Invaders scene from a temporary camera,
    /// without saving or dirtying the scene. Used by the automated QA loop.
    /// Batchmode note: run WITHOUT -nographics, otherwise there is no GPU device and frames are black.
    ///
    /// Generic batch usage (Tableau 2 etc.):
    ///   -executeMethod StationInvaders.EditorTools.ScenePreviewCapture.CaptureSceneBatch
    ///   -captureScene Assets/Scenes/Tableau02_CoinVieCafe.unity -capturePrefix tableau02 [-captureOut dir]
    /// Optional explicit shots (semicolon separated):
    ///   -captureShots "overview@px,py,pz>lx,ly,lz>fov;pov@px,py,pz>lx,ly,lz>fov"
    /// Without explicit shots, three views are framed automatically from the scene renderer bounds.
    /// </summary>
    public static class ScenePreviewCapture
    {
        public const int Width = 1280;
        public const int Height = 720;
        const string Tableau01Scene = "Assets/Scenes/Tableau01_SasDeCollecte.unity";
        const string Tableau02Scene = "Assets/Scenes/Tableau02_CoinVieCafe.unity";
        const string StationMainScene = "Assets/Scenes/StationInvaders_Main.unity";
        const string TempCameraName = "__SI_PreviewCaptureCamera";

        public struct Shot
        {
            public string fileName;
            public Vector3 position;
            public Vector3 lookAt;
            public float fov;
            /// <summary>
            /// When true, the player glue is moved for this shot only (in memory) next to the
            /// plant-in-a-jar refuge. In Tableau 1 the glue starts inside the closed sample pod
            /// on the cradle, so it is hidden from every camera there.
            /// </summary>
            public bool stageGlueAtRefuge;
            public bool stageGlueAtCoffeeCounter;

            public Shot(string fileName, Vector3 position, Vector3 lookAt, float fov = 60f, bool stageGlueAtRefuge = false, bool stageGlueAtCoffeeCounter = false)
            {
                this.fileName = fileName;
                this.position = position;
                this.lookAt = lookAt;
                this.fov = fov;
                this.stageGlueAtRefuge = stageGlueAtRefuge;
                this.stageGlueAtCoffeeCounter = stageGlueAtCoffeeCounter;
            }
        }

        // ---------- Menu & batch entry points ----------

        [MenuItem("Station Invaders/Capture Tableau 1 Previews")]
        public static void CaptureTableau01Menu()
        {
            bool ok = CaptureTableau01(DefaultOutputDir());
            if (!ok) Debug.LogError("[ScenePreviewCapture] Tableau 1 capture failed.");
        }

        public static void CaptureTableau01Batch()
        {
            bool ok = CaptureTableau01(OutputDirFromArgs());
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("Station Invaders/Capture Tableau 2 Previews")]
        public static void CaptureTableau02Menu()
        {
            bool ok = CaptureTableau02(DefaultOutputDir());
            if (!ok) Debug.LogError("[ScenePreviewCapture] Tableau 2 capture failed.");
        }

        public static void CaptureTableau02Batch()
        {
            bool ok = CaptureTableau02(OutputDirFromArgs());
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("Station Invaders/Capture Main Station Previews")]
        public static void CaptureStationMainMenu()
        {
            bool ok = CaptureStationMain(DefaultOutputDir());
            if (!ok) Debug.LogError("[ScenePreviewCapture] Main Station capture failed.");
        }

        public static void CaptureStationMainBatch()
        {
            bool ok = CaptureStationMain(OutputDirFromArgs());
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Generic entry point: see class summary for arguments.</summary>
        public static void CaptureSceneBatch()
        {
            string scene = ArgValue("-captureScene") ?? Tableau01Scene;
            string prefix = ArgValue("-capturePrefix") ?? Path.GetFileNameWithoutExtension(scene).ToLowerInvariant();
            string shotsArg = ArgValue("-captureShots");
            string outDir = OutputDirFromArgs();

            bool ok;
            if (scene == Tableau01Scene && string.IsNullOrEmpty(shotsArg))
            {
                ok = CaptureTableau01(outDir);
            }
            else if (scene == Tableau02Scene && string.IsNullOrEmpty(shotsArg))
            {
                ok = CaptureTableau02(outDir);
            }
            else
            {
                List<Shot> shots = string.IsNullOrEmpty(shotsArg) ? null : ParseShots(shotsArg, prefix);
                ok = CaptureScene(scene, prefix, shots, outDir);
            }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        // ---------- Tableau 1 shots ----------

        /// <summary>
        /// Tableau 1 layout (Unity Y-up): floor y = 0, airlock / sample cradle at x ≈ -12.3,
        /// IVA floor handrails at (-11.75, 0, ±1.5), robot patrol along x = -10.5,
        /// plant-in-a-jar refuge at (-9, 0, -1.3), Pip niche at (-11.78, 2.25, -2).
        /// The +X end of the threshold is open, so the overview looks in from +X.
        /// </summary>
        public static List<Shot> Tableau01Shots()
        {
            return new List<Shot>
            {
                new Shot("tableau01-overview.png",
                    new Vector3(-5.4f, 4.3f, 0.6f), new Vector3(-11.0f, 0.9f, -0.25f), 60f),
                new Shot("tableau01-glue-pov.png",
                    new Vector3(-12.25f, 0.06f, -0.95f), new Vector3(-9.3f, 0.12f, -1.45f), 72f),
                new Shot("tableau01-refuge-close.png",
                    new Vector3(-9.62f, 0.20f, -0.80f), new Vector3(-9.02f, 0.11f, -1.20f), 50f, stageGlueAtRefuge: true),
            };
        }

        public static bool CaptureTableau01(string outDir)
        {
            return CaptureScene(Tableau01Scene, "tableau01", Tableau01Shots(), outDir);
        }

        // ---------- Tableau 2 shots ----------

        /// <summary>
        /// Tableau 2 layout (Unity Y-up): floor y = 0, back wall at z = -6, open toward Venus bay (+Z),
        /// coffee station H22 at (-8.8, 0.9, -5.55), RF2 cup at (-8.2, 0.9, -5.45),
        /// IVA floor handrails at (-8.5, 0, -4.5) and (-5.75, 0, -4.75),
        /// cleaner robot patrol along x = -5.5 (z = -2.2..-4.2), mini-greenhouse refuge H23 at (-5, 0, -5.25).
        /// </summary>
        public static List<Shot> Tableau02Shots()
        {
            return new List<Shot>
            {
                new Shot("tableau02-overview.png",
                    new Vector3(-6.75f, 3.60f, 0.80f), new Vector3(-6.80f, 0.75f, -4.60f), 60f),
                new Shot("tableau02-glue-pov.png",
                    new Vector3(-8.85f, 0.14f, -3.10f), new Vector3(-6.10f, 0.48f, -4.80f), 68f),
                new Shot("tableau02-coffee-refuge.png",
                    new Vector3(-9.25f, 1.25f, -4.45f), new Vector3(-7.30f, 0.92f, -5.38f), 58f, stageGlueAtCoffeeCounter: true),
            };
        }

        public static bool CaptureTableau02(string outDir)
        {
            return CaptureScene(Tableau02Scene, "tableau02", Tableau02Shots(), outDir);
        }

        // ---------- Main Station (Continuous Enclosed 21m x 5m x 3.8m) shots ----------

        public static List<Shot> StationMainShots()
        {
            return new List<Shot>
            {
                new Shot("station-main-corridor.png",
                    new Vector3(-1.10f, 1.65f, -0.75f), new Vector3(12.00f, 1.40f, 0.35f), 64f),
                new Shot("station-main-glue-pov.png",
                    new Vector3(-0.65f, 0.16f, -1.10f), new Vector3(1.50f, 0.28f, -1.05f), 62f, stageGlueAtRefuge: true),
                new Shot("station-main-galley-coffee.png",
                    new Vector3(4.05f, 1.38f, 0.65f), new Vector3(7.45f, 0.98f, -0.90f), 64f, stageGlueAtCoffeeCounter: true),
                new Shot("station-main-halden-r12.png",
                    new Vector3(11.15f, 1.55f, 0.95f), new Vector3(15.80f, 1.20f, -0.45f), 64f),
            };
        }

        public static bool CaptureStationMain(string outDir)
        {
            return CaptureScene(StationMainScene, "station-main", StationMainShots(), outDir);
        }

        // ---------- Core ----------

        public static bool CaptureScene(string scenePath, string prefix, List<Shot> shots, string outDir)
        {
            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", scenePath));
            if (!File.Exists(full))
            {
                Debug.LogError("[ScenePreviewCapture] Scene not found: " + scenePath);
                return false;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[ScenePreviewCapture] Could not open scene: " + scenePath);
                return false;
            }

            if (shots == null || shots.Count == 0) shots = AutoShots(prefix);

            Directory.CreateDirectory(outDir);
            Debug.Log("[ScenePreviewCapture] graphicsDeviceType=" + SystemInfo.graphicsDeviceType
                + " device=" + SystemInfo.graphicsDeviceName
                + " pipeline=" + (GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "Built-in"));

            bool allOk = true;
            GameObject camGo = null;
            Transform glue = FindGlue();
            Vector3 gluePos = glue != null ? glue.position : Vector3.zero;
            Quaternion glueRot = glue != null ? glue.rotation : Quaternion.identity;
            try
            {
                camGo = new GameObject(TempCameraName) { hideFlags = HideFlags.HideAndDontSave };
                Camera cam = camGo.AddComponent<Camera>();
                var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
                camData.renderPostProcessing = false;
                camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                camData.antialiasingQuality = AntialiasingQuality.High;
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.nearClipPlane = 0.005f;
                cam.farClipPlane = 200f;
                cam.allowHDR = true;
                cam.allowMSAA = true;
                cam.enabled = false; // rendered explicitly, never as part of the editor loop

                // Warm up URP SRP Batcher & shader variants on frame 0 before capturing shots.
                if (shots.Count > 0)
                {
                    camGo.transform.position = shots[0].position;
                    Vector3 wdir = shots[0].lookAt - shots[0].position;
                    if (wdir.sqrMagnitude < 1e-6f) wdir = Vector3.forward;
                    camGo.transform.rotation = Quaternion.LookRotation(wdir.normalized, Vector3.up);
                    cam.fieldOfView = shots[0].fov;
                    WarmupRender(cam);
                }

                foreach (Shot shot in shots)
                {
                    if (glue != null)
                    {
                        glue.position = gluePos;
                        glue.rotation = glueRot;
                        if (shot.stageGlueAtRefuge) StageGlueNearRefuge(glue);
                        if (shot.stageGlueAtCoffeeCounter) StageGlueAtCoffeeCounter(glue);
                    }

                    camGo.transform.position = shot.position;
                    Vector3 dir = shot.lookAt - shot.position;
                    if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
                    camGo.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    cam.fieldOfView = shot.fov;

                    string path = Path.Combine(outDir, shot.fileName);
                    float mean, std;
                    bool rendered = RenderToPng(cam, path, out mean, out std);
                    bool nonBlack = rendered && std > 0.01f && mean > 0.01f;
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[ScenePreviewCapture] {0}: pos={1} lookAt={2} fov={3} mean={4:F4} std={5:F4} -> {6}",
                        shot.fileName, shot.position.ToString("F3"), shot.lookAt.ToString("F3"), shot.fov, mean, std,
                        nonBlack ? "OK" : "FAIL (black or empty)"));
                    if (!nonBlack) allOk = false;
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[ScenePreviewCapture] Exception: " + e);
                allOk = false;
            }
            finally
            {
                if (glue != null)
                {
                    glue.position = gluePos;
                    glue.rotation = glueRot;
                }
                if (camGo != null) UnityEngine.Object.DestroyImmediate(camGo);
                // Drop any in-memory change so the scene asset on disk is never touched.
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }

            Debug.Log("[ScenePreviewCapture] " + (allOk ? "PASS" : "FAIL") + " — " + shots.Count + " shots in " + outDir);
            return allOk;
        }

        static Transform FindGlue()
        {
            GameObject glue = GameObject.Find("Glue_Player");
            return glue != null ? glue.transform : null;
        }

        static void StageGlueAtCoffeeCounter(Transform glue)
        {
            GameObject cup = GameObject.Find("T2_coffee_cup_RF2");
            Vector3 cupPos = cup != null ? cup.transform.position : new Vector3(-8.2f, 0.9f, -5.45f);
            glue.position = new Vector3(cupPos.x - 0.28f, cupPos.y + 0.032f, cupPos.z + 0.08f);
            glue.rotation = Quaternion.identity;
        }

        static void StageGlueNearRefuge(Transform glue)
        {
            GameObject plant = GameObject.Find("T1_bioplant");
            Vector3 plantPos = plant != null ? plant.transform.position : new Vector3(-9f, 0f, -1.3f);
            // On the floor, just in front of the jar, facing the camera side (+Z).
            glue.position = new Vector3(plantPos.x - 0.02f, 0f, plantPos.z + 0.24f);
            glue.rotation = Quaternion.Euler(0f, 25f, 0f);
            Debug.Log("[ScenePreviewCapture] Staged glue next to the plant refuge at " + glue.position.ToString("F3") + " (restored after capture).");
        }

        static void WarmupRender(Camera cam)
        {
            var desc = new RenderTextureDescriptor(256, 144, RenderTextureFormat.ARGB32, 24)
            {
                sRGB = QualitySettings.activeColorSpace == ColorSpace.Linear,
                msaaSamples = 1
            };
            RenderTexture rt = RenderTexture.GetTemporary(desc);
            try
            {
                var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, req))
                    RenderPipeline.SubmitRenderRequest(cam, req);
                else
                {
                    cam.targetTexture = rt;
                    cam.Render();
                    cam.targetTexture = null;
                }
            }
            finally
            {
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        static bool RenderToPng(Camera cam, string path, out float mean, out float std)
        {
            mean = 0f;
            std = 0f;
            var desc = new RenderTextureDescriptor(Width, Height, RenderTextureFormat.ARGB32, 24)
            {
                sRGB = QualitySettings.activeColorSpace == ColorSpace.Linear,
                msaaSamples = 1
            };
            RenderTexture rt = RenderTexture.GetTemporary(desc);
            RenderTexture previousActive = RenderTexture.active;
            Texture2D tex = null;
            try
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, request))
                {
                    RenderPipeline.SubmitRenderRequest(cam, request);
                }
                else
                {
                    cam.targetTexture = rt;
                    cam.Render();
                    cam.targetTexture = null;
                }

                RenderTexture.active = rt;
                tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();

                Color32[] px = tex.GetPixels32();
                double sum = 0, sumSq = 0;
                for (int i = 0; i < px.Length; i++)
                {
                    double l = (0.2126 * px[i].r + 0.7152 * px[i].g + 0.0722 * px[i].b) / 255.0;
                    sum += l;
                    sumSq += l * l;
                }
                mean = (float)(sum / px.Length);
                std = (float)Math.Sqrt(Math.Max(0.0, sumSq / px.Length - (sum / px.Length) * (sum / px.Length)));

                File.WriteAllBytes(path, tex.EncodeToPNG());
                return File.Exists(path);
            }
            finally
            {
                RenderTexture.active = previousActive;
                if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        // ---------- Automatic framing for other scenes ----------

        static List<Shot> AutoShots(string prefix)
        {
            Bounds b = new Bounds(Vector3.zero, Vector3.one);
            bool any = false;
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || r is LineRenderer || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }

            Vector3 c = b.center;
            float radius = Mathf.Max(b.extents.x, b.extents.z, 1f);
            float floorY = b.min.y;
            return new List<Shot>
            {
                new Shot(prefix + "-overview.png",
                    new Vector3(b.max.x + radius * 0.35f, floorY + radius * 0.9f, b.max.z + radius * 0.55f),
                    new Vector3(c.x, floorY + 0.6f, c.z), 58f),
                new Shot(prefix + "-glue-pov.png",
                    new Vector3(c.x, floorY + 0.06f, c.z),
                    new Vector3(c.x + radius * 0.6f, floorY + 0.12f, c.z - radius * 0.2f), 72f),
                new Shot(prefix + "-close.png",
                    new Vector3(c.x + 0.35f, floorY + 0.25f, c.z + 0.35f),
                    new Vector3(c.x, floorY + 0.1f, c.z), 50f),
            };
        }

        static List<Shot> ParseShots(string arg, string prefix)
        {
            var list = new List<Shot>();
            foreach (string part in arg.Split(';'))
            {
                if (string.IsNullOrWhiteSpace(part)) continue;
                string[] halves = part.Split('@');
                string name = halves.Length > 1 ? halves[0].Trim() : "shot" + list.Count;
                string body = halves.Length > 1 ? halves[1] : halves[0];
                string[] segs = body.Split('>');
                if (segs.Length < 2) continue;
                Vector3 pos = ParseVec(segs[0]);
                Vector3 look = ParseVec(segs[1]);
                float fov = segs.Length > 2 ? float.Parse(segs[2], CultureInfo.InvariantCulture) : 60f;
                if (!name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) name = prefix + "-" + name + ".png";
                list.Add(new Shot(name, pos, look, fov));
            }
            return list;
        }

        static Vector3 ParseVec(string s)
        {
            string[] v = s.Split(',');
            return new Vector3(
                float.Parse(v[0], CultureInfo.InvariantCulture),
                float.Parse(v[1], CultureInfo.InvariantCulture),
                float.Parse(v[2], CultureInfo.InvariantCulture));
        }

        // ---------- Paths & args ----------

        static string DefaultOutputDir()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures"));
        }

        static string OutputDirFromArgs()
        {
            string o = ArgValue("-captureOut");
            return string.IsNullOrEmpty(o) ? DefaultOutputDir() : Path.GetFullPath(o);
        }

        static string ArgValue(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }
    }
}
