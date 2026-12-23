using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using StationInvaders.UI;
using StationInvaders.Locomotion;

namespace StationInvaders.UI.EditorTools
{
    /// <summary>
    /// Play-mode check of the main menu (T-000823). Launch WITHOUT -quit:
    /// Unity.exe -batchmode -projectPath Unity -executeMethod StationInvaders.UI.EditorTools.MainMenuCheck.Run -logFile Logs/ui-check.log
    /// </summary>
    [InitializeOnLoad]
    public static class MainMenuCheck
    {
        const string Key = "StationInvaders.MainMenuCheck.Active";
        static readonly StringBuilder report = new StringBuilder();
        static int failures;
        static int step;
        static double next;
        static string shotDir;

        static MainMenuCheck()
        {
            if (SessionState.GetBool(Key, false))
                EditorApplication.update += Update;
        }

        public static void Run()
        {
            SessionState.SetBool(Key, true);
            SessionState.SetInt(Key + ".step", 0);
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            EditorApplication.update += Update;
            EditorApplication.EnterPlaymode();
        }

        static void Check(bool ok, string what)
        {
            report.AppendLine((ok ? "PASS " : "FAIL ") + what);
            if (!ok) failures++;
        }

        static MainMenuController Menu() { return UnityEngine.Object.FindFirstObjectByType<MainMenuController>(); }

        static void Shot(string name)
        {
            var cam = Camera.main;
            if (cam == null) return;
            int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = prev;
            RenderTexture.active = null;
            Directory.CreateDirectory(shotDir);
            File.WriteAllBytes(Path.Combine(shotDir, name + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(rt);
        }

        static void Update()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (EditorApplication.timeSinceStartup < next) return;
            step = SessionState.GetInt(Key + ".step", 0);
            shotDir = Path.GetFullPath("Logs/ui-check");
            try
            {
                Tick();
            }
            catch (Exception e)
            {
                Check(false, "exception at step " + step + ": " + e);
                Finish();
            }
        }

        static void Next(double delay)
        {
            step++;
            SessionState.SetInt(Key + ".step", step);
            next = EditorApplication.timeSinceStartup + delay;
        }

        static void Tick()
        {
            var scene = SceneManager.GetActiveScene().name;
            switch (step)
            {
                case 0:
                    Next(3.0);
                    break;
                case 1:
                {
                    Check(scene == "MainMenu", "MainMenu scene is playing (active: " + scene + ")");
                    var m = Menu();
                    Check(m != null, "MainMenuController present");
                    if (m == null) { Finish(); break; }
                    Check(m.titleText != null && m.titleText.text == "Station Invaders", "title text is exactly 'Station Invaders' (got '" + (m.titleText ? m.titleText.text : "null") + "')");
                    Check(m.titleText != null && m.titleText.enabled && m.titleText.gameObject.activeInHierarchy, "title is visible");
                    Check(Camera.main != null, "camera present");
                    var rig = UnityEngine.Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
                    Check(rig != null, "XR Origin (VR rig) present");
                    Check(m.SelectedLabel == "New game", "first selection is New game when no save exists (got '" + m.SelectedLabel + "')");
                    var labels = m.entriesRoot.GetComponentsInChildren<UnityEngine.UI.Text>().Select(t => t.text.Trim(' ', '>')).ToArray();
                    report.AppendLine("INFO entries: " + string.Join(" | ", labels));
                    Check(!labels.Any(l => l.StartsWith("Continue") || l.StartsWith("Load")), "Continue and Load hidden without a save");
                    var rends = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
                    Check(rends.Any(r => r.transform.root.name.Contains("NefTerminus")), "backdrop uses the station nave (not a solid colour)");
                                foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var cg = c.GetComponent<CanvasGroup>();
                report.AppendLine("INFO canvas " + c.name + " mode=" + c.renderMode + " pos=" + c.transform.position.ToString("F2") + " rot=" + c.transform.eulerAngles.ToString("F0") + " scale=" + c.transform.lossyScale.ToString("F4") + " alpha=" + (cg ? cg.alpha.ToString("F2") : "-") + " active=" + c.gameObject.activeInHierarchy);
            }
            if (Camera.main != null) report.AppendLine("INFO cam pos=" + Camera.main.transform.position.ToString("F2") + " fwd=" + Camera.main.transform.forward.ToString("F2") + " near=" + Camera.main.nearClipPlane);            Shot("01-main-menu");
                    Next(0.5);
                    break;
                }
                case 2:
                {
                    var m = Menu();
                    m.SelectLabel("Settings");
                    m.Confirm();
                    Check(m.CurrentPage == "Settings", "Settings opens the comfort options (page " + m.CurrentPage + ")");
                    Next(0.5);
                    break;
                }
                case 3:
                {
                    var m = Menu();
                    ComfortSettings.RestoreDefaults();
                    // Add temporary glue comfort components to prove the options reach the gameplay systems.
                    var probe = new GameObject("ComfortProbe");
                    probe.AddComponent<GlueSurfaceLocomotion>();
                    probe.AddComponent<GlueComfort>();

                    m.SelectLabel("Comfort vignette");
                    Check(ComfortSettings.Vignette, "vignette default On");
                    m.Confirm();
                    Check(!ComfortSettings.Vignette, "vignette toggled Off");
                    Check(!probe.GetComponent<GlueComfort>().vignetteEnabled, "vignette Off applied to GlueComfort");

                    m.SelectLabel("Turning");
                    m.Confirm();
                    Check(!ComfortSettings.SnapTurn, "turning switched to Smooth");
                    Check(!probe.GetComponent<GlueSurfaceLocomotion>().snapTurn, "smooth turn applied to GlueSurfaceLocomotion");

                    m.SelectLabel("Snap angle");
                    m.Adjust(1);
                    Check(Mathf.Approximately(ComfortSettings.SnapAngle, 45f), "snap angle stepped to 45 (got " + ComfortSettings.SnapAngle + ")");
                    Check(Mathf.Approximately(probe.GetComponent<GlueSurfaceLocomotion>().snapAngle, 45f), "snap angle applied to locomotion");

                    m.SelectLabel("Horizon realignment");
                    m.Confirm();
                    Check(!ComfortSettings.HorizonRealign, "horizon realignment toggled Off");
                    Check(probe.GetComponent<GlueSurfaceLocomotion>().maxRealignSpeed > 1000f, "horizon realignment Off applied");

                    m.SelectLabel("Reduced motion");
                    m.Confirm();
                    Check(ComfortSettings.ReducedMotion, "reduced motion toggled On");

                    PlayerPrefs.Save();
                    Check(PlayerPrefs.GetInt("StationInvaders.Comfort.Vignette", 1) == 0, "vignette choice saved to PlayerPrefs");
                    Shot("02-settings");

                    m.SelectLabel("Restore defaults");
                    m.Confirm();
                    Check(ComfortSettings.Vignette && ComfortSettings.SnapTurn && ComfortSettings.HorizonRealign && !ComfortSettings.ReducedMotion && Mathf.Approximately(ComfortSettings.SnapAngle, 30f), "restore defaults resets every comfort option");
                    Check(probe.GetComponent<GlueComfort>().vignetteEnabled && probe.GetComponent<GlueSurfaceLocomotion>().snapTurn, "defaults re-applied to gameplay components");
                    UnityEngine.Object.Destroy(probe);
                    Next(0.5);
                    break;
                }
                case 4:
                {
                    var m = Menu();
                    m.Back();
                    Check(m.CurrentPage == "Main", "Back from Settings returns to the main menu");
                    m.SelectLabel("Credits");
                    m.Confirm();
                    Check(m.CurrentPage == "Credits", "Credits opens (page " + m.CurrentPage + ")");
                    Next(0.5);
                    break;
                }
                case 5:
                {
                    var m = Menu();
                    var texts = m.creditsRoot.GetComponentsInChildren<UnityEngine.UI.Text>(true).Select(t => t.text).ToList();
                    string all = string.Join("\n", texts);
                    report.AppendLine("INFO credits:\n" + all);
                    Check(all.Contains("Prophétie Production"), "credits name Prophétie Production");
                    string[] banned = { "SpaceX", "Tesla", "Starlink", "Grok", "Roo" + "mba", "Unity", "PICO", "Blender", "Meta", "Oculus", "Quest", "Valve", "Android" };
                    var hits = banned.Where(b => all.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
                    Check(hits.Length == 0, "credits contain no third-party brand" + (hits.Length > 0 ? " (found " + string.Join(",", hits) + ")" : ""));
                    var visible = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None).Select(t => t.text);
                    string vis = string.Join("\n", visible);
                    var hits2 = new[] { "SpaceX", "Tesla", "Starlink", "Grok Work", "Roo" + "mba" }.Where(b => vis.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
                    Check(hits2.Length == 0, "no forbidden brand anywhere in the menu text");
                    Shot("03-credits");
                    Next(0.5);
                    break;
                }
                case 6:
                {
                    var m = Menu();
                    m.Back();
                    Check(m.CurrentPage == "Main", "Back from Credits returns to the main menu");
                    m.SelectLabel("Quit");
                    m.Confirm();
                    Check(m.CurrentPage == "Confirm", "Quit asks for confirmation");
                    Check(m.SelectedLabel == "No", "confirmation defaults to No");
                    m.Back();
                    Check(m.CurrentPage == "Main", "cancelling Quit returns to the menu");
                    m.SelectLabel("New game");
                    m.Confirm();
                    Check(m.ChapterRequested, "New game starts the transition to Chapter 1");
                    Next(4.0);
                    break;
                }
                case 7:
                {
                    Check(scene == "Chapter1", "Chapter 1 scene loaded after New game (active: " + scene + ")");
                    var a = UnityEngine.Object.FindFirstObjectByType<Chapter1Arrival>();
                    Check(a != null && Chapter1Arrival.Started, "Chapter 1 arrival ran");
                    Check(a != null && a.FadeDone, "fade-in to Chapter 1 finished");
                    var texts = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None).Where(t => !string.IsNullOrWhiteSpace(t.text)).ToArray();
                    Check(texts.Length == 0, "no tutorial text in Chapter 1 (" + texts.Length + " text elements)");
                    Check(UnityEngine.Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>() != null, "VR rig present in Chapter 1");
                    Shot("04-chapter1");
                    Next(0.5);
                    break;
                }
                default:
                    Finish();
                    break;
            }
        }

        static void Finish()
        {
            report.AppendLine("RESULT failures=" + failures);
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/ui-check-report.txt", report.ToString());
            Debug.Log("[MainMenuCheck]\n" + report);
            SessionState.SetBool(Key, false);
            EditorApplication.update -= Update;
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }
    }
}
