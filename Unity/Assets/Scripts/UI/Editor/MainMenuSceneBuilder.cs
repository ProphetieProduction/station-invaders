using System.IO;
using System.Linq;
using ByteDance.PICO.XR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using StationInvaders.UI;

namespace StationInvaders.UI.EditorTools
{
    /// <summary>Builds the MainMenu and Chapter1 scenes and the UI prefabs (T-000823). Re-runnable.</summary>
    public static class MainMenuSceneBuilder
    {
        const string MenuScene = "Assets/Scenes/MainMenu.unity";
        const string ChapterScene = "Assets/Scenes/Chapter1.unity";
        const string Nef = "Assets/UI/Backdrop/NefTerminus.fbx";
        const string Exterior = "Assets/UI/Backdrop/Exterior_Backdrop.fbx";
        const string Glue = "Assets/Models/Glue/CandidatA/Glue_CandidatA.fbx";
        const string MatDir = "Assets/UI/Materials";

        static void Log(string s) { Debug.Log("[MainMenuSceneBuilder] " + s); }

        static readonly Color Ivory = Hex("#DED6C4");
        static readonly Color Graphite = Hex("#33302D");
        static readonly Color Enamel = Hex("#A93926");
        static readonly Color Steel = Hex("#C8C5BD");

        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }

        [MenuItem("Station Invaders/Build Main Menu")]
        public static void Build()
        {
            Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();
            BuildMenu();
            BuildChapter();
            RegisterScenes();
            AssetDatabase.SaveAssets();
            Log("BUILD DONE");
        }

        static Font UiFont()
        {
            var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        static GameObject CreateRig(float nearClip)
        {
            var originGo = new GameObject("XR Origin (PICO)");
            var origin = originGo.AddComponent<XROrigin>();
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originGo.transform, false);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(offset.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = nearClip;
            cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            var tpd = camGo.AddComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            tpd.positionInput = new InputActionProperty(new InputAction("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
            tpd.rotationInput = new InputActionProperty(new InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
            camGo.AddComponent<DesktopEyeHeight>();
            origin.Camera = cam;
            origin.CameraFloorOffsetObject = offset;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            origin.CameraYOffset = 1.6f;
            originGo.AddComponent<PXR_Manager>();
            return originGo;
        }

        static GameObject PlaceModel(string path, string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) { Log("MISSING MODEL " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.name = name;
            return go;
        }

        static void WarmLight()
        {
            var lightGo = new GameObject("Warm Bay Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.86f, 0.66f);
            light.intensity = 1.3f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(28f, 200f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.85f, 0.72f, 0.52f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.50f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.20f, 0.17f);
        }

        static Bounds RendererBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static CanvasGroup CreateFade(Transform cam)
        {
            var go = new GameObject("VrFade", typeof(RectTransform));
            go.transform.SetParent(cam, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var group = go.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = false;
            group.interactable = false;
            var imgGo = new GameObject("Black", typeof(RectTransform));
            imgGo.transform.SetParent(go.transform, false);
            var img = imgGo.AddComponent<Image>();
            img.color = Color.black;
            img.raycastTarget = false;
            var irt = img.rectTransform;
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
            var fade = go.AddComponent<VrFade>();
            fade.group = group;
            fade.image = img;
            return group;
        }

        static Text MakeText(Transform parent, string name, string content, int size, Color color, TextAnchor anchor, Vector2 pos, Vector2 dim, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = UiFont();
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(dim.x, dim.y);
            rt.anchoredPosition = pos;
            return t;
        }

        static Image MakePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return img;
        }

        static void BuildMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            WarmLight();
            var nef = PlaceModel(Nef, "Backdrop_NefTerminus");
            var ext = PlaceModel(Exterior, "Backdrop_Exterior_Venus");
            var rig = CreateRig(0.05f);

            // Stand in the nave, on the floor, looking toward the panoramic bay (+Y in Blender).
            if (nef != null)
            {
                var b = RendererBounds(nef);
                Log("Nef bounds center " + b.center.ToString("F2") + " size " + b.size.ToString("F2"));
                rig.transform.position = new Vector3(b.center.x - 2f, b.min.y, b.center.z);
                // Face the long side that holds the bay: choose the horizontal axis closest to the bay side by looking at +Z or -Z / X.
                rig.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            }
            if (ext != null) Log("Exterior bounds " + RendererBounds(ext).ToString("F2"));

            // Decorative glue on a nearby surface is optional; the menu itself stays readable.

            var cam = rig.GetComponentInChildren<Camera>();
            var fade = CreateFade(cam.transform);

            // World-space menu panel, placed in front of the head at start.
            var panel = new GameObject("MainMenuPanel", typeof(RectTransform));
            var canvas = panel.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            panel.AddComponent<CanvasScaler>();
            var prt = panel.GetComponent<RectTransform>();
            prt.sizeDelta = new Vector2(1100f, 900f);
            prt.localScale = Vector3.one * 0.0016f; // ~1.76 m x 1.44 m at 2.2 m
            var place = panel.AddComponent<PlaceInFrontOfHead>();
            place.head = cam.transform;
            place.distance = 2.2f;

            // Frame: enamel border, graphite plate, ivory trim. Not a flat gray box.
            var border = MakePanel(panel.transform, "Frame_Enamel", Enamel);
            border.rectTransform.offsetMin = Vector2.zero;
            var plate = MakePanel(panel.transform, "Plate_Graphite", new Color(Graphite.r, Graphite.g, Graphite.b, 0.90f));
            plate.rectTransform.offsetMin = new Vector2(14f, 14f);
            plate.rectTransform.offsetMax = new Vector2(-14f, -14f);
            var trim = MakePanel(panel.transform, "Trim_Ivory", new Color(Ivory.r, Ivory.g, Ivory.b, 0.0f));

            var ctrl = panel.AddComponent<MainMenuController>();
            ctrl.font = UiFont();
            ctrl.fadeGroup = fade;
            ctrl.titleText = MakeText(panel.transform, "Title", "Station Invaders", 110, Ivory, TextAnchor.MiddleCenter, new Vector2(0f, -50f), new Vector2(-80f, 140f), FontStyle.Bold);
            ctrl.subtitleText = MakeText(panel.transform, "Subtitle", "Prophétie Production", 36, Steel, TextAnchor.MiddleCenter, new Vector2(0f, -190f), new Vector2(-80f, 50f));

            var entries = new GameObject("Entries", typeof(RectTransform));
            entries.transform.SetParent(panel.transform, false);
            var ert = entries.GetComponent<RectTransform>();
            ert.anchorMin = new Vector2(0f, 1f); ert.anchorMax = new Vector2(1f, 1f); ert.pivot = new Vector2(0.5f, 1f);
            ert.offsetMin = new Vector2(260f, 0f); ert.offsetMax = new Vector2(-80f, 0f);
            ert.sizeDelta = new Vector2(-340f, 460f);
            ert.anchoredPosition = new Vector2(90f, -280f);
            ctrl.entriesRoot = ert;

            ctrl.helpText = MakeText(panel.transform, "Help", "", 30, Steel, TextAnchor.MiddleCenter, new Vector2(0f, -800f), new Vector2(-100f, 60f));

            // Confirmation box in the game's style.
            var box = new GameObject("ConfirmBox", typeof(RectTransform));
            box.transform.SetParent(panel.transform, false);
            var brt = box.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0.5f); brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(820f, 360f);
            brt.anchoredPosition = new Vector2(0f, -60f);
            var boxBorder = MakePanel(box.transform, "Frame_Enamel", Enamel);
            var boxPlate = MakePanel(box.transform, "Plate_Graphite", new Color(0.12f, 0.11f, 0.10f, 0.98f));
            boxPlate.rectTransform.offsetMin = new Vector2(10f, 10f);
            boxPlate.rectTransform.offsetMax = new Vector2(-10f, -10f);
            ctrl.confirmText = MakeText(box.transform, "Message", "", 40, Ivory, TextAnchor.MiddleCenter, new Vector2(0f, -40f), new Vector2(-80f, 150f));
            ctrl.confirmYes = MakeText(box.transform, "Yes", "Yes", 46, Ivory, TextAnchor.MiddleCenter, new Vector2(-180f, -220f), new Vector2(-560f, 70f));
            ctrl.confirmNo = MakeText(box.transform, "No", "No", 46, Ivory, TextAnchor.MiddleCenter, new Vector2(180f, -220f), new Vector2(-560f, 70f));
            box.SetActive(false);
            ctrl.confirmBox = box;

            // Credits, scrolling.
            var credits = new GameObject("Credits", typeof(RectTransform));
            credits.transform.SetParent(panel.transform, false);
            var crt = credits.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 0f); crt.anchorMax = new Vector2(1f, 1f);
            crt.offsetMin = new Vector2(60f, 110f); crt.offsetMax = new Vector2(-60f, -300f);
            credits.AddComponent<RectMask2D>();
            ctrl.creditsRoot = crt;
            ctrl.creditsText = MakeText(credits.transform, "CreditsText", CreditsContent.Text, 40, Ivory, TextAnchor.UpperCenter, Vector2.zero, new Vector2(0f, 900f));
            credits.SetActive(false);

            Directory.CreateDirectory("Assets/UI");
            PrefabUtility.SaveAsPrefabAssetAndConnect(panel, "Assets/UI/MainMenuPanel.prefab", InteractionMode.AutomatedAction);
            var fadeRoot = fade.gameObject;
            PrefabUtility.SaveAsPrefabAsset(fadeRoot, "Assets/UI/VrFade.prefab");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MenuScene);
            Log("Saved " + MenuScene);
        }

        static void BuildChapter()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            WarmLight();
            var nef = PlaceModel(Nef, "NefTerminus");
            PlaceModel(Exterior, "Exterior_Backdrop");
            var rig = CreateRig(0.005f); // glue-scale near clip ~0.5 cm (brief)

            // Sample-collection airlock: end -X, low level. H21 inner rim (-11.60, 0.00, 1.20) in Blender (Z up).
            Vector3 h21 = new Vector3(11.60f, 1.20f, 0.00f); // FBX import mirrored X: the airlock is at +X in Unity
            if (nef != null)
            {
                var b = RendererBounds(nef);
                Log("Chapter nef bounds center " + b.center.ToString("F2") + " size " + b.size.ToString("F2") + " min " + b.min.ToString("F2"));
                // Find an object named like the airlock to confirm placement.
                foreach (var t in nef.GetComponentsInChildren<Transform>())
                    if (t.name.IndexOf("Airlock", System.StringComparison.OrdinalIgnoreCase) >= 0 || t.name.IndexOf("Sample", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        Log("Airlock object " + t.name + " at " + t.position.ToString("F2"));
            }
            // Glue-scale viewpoint: the XR rig is scaled so a standing player sees the world as a 6 cm glue
            // (eye ~5 cm above the surface). Scale = 0.05 / 1.6.
            float s = 0.05f / 1.6f;
            rig.transform.localScale = Vector3.one * s;
            rig.transform.position = h21 + Vector3.up * 0.08f + Vector3.left * 0.6f; // just inside the rim, eye ~8 cm above it
            rig.transform.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up); // looking into the nave (-X)

            var cam = rig.GetComponentInChildren<Camera>();
            var fade = CreateFade(cam.transform);
            var arrivalGo = new GameObject("Chapter1Arrival");
            var arrival = arrivalGo.AddComponent<Chapter1Arrival>();
            arrival.fadeGroup = fade;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ChapterScene);
            Log("Saved " + ChapterScene);
        }

        static void RegisterScenes()
        {
            var list = EditorBuildSettings.scenes.ToList();
            list.RemoveAll(x => x.path == MenuScene || x.path == ChapterScene);
            list.Insert(0, new EditorBuildSettingsScene(ChapterScene, true));
            list.Insert(0, new EditorBuildSettingsScene(MenuScene, true));
            EditorBuildSettings.scenes = list.ToArray();
            Log("Build scenes: " + string.Join(", ", EditorBuildSettings.scenes.Select(x => x.path)));
        }
    }
}
