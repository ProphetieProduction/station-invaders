using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StationInvaders.UI
{
    /// <summary>
    /// VR main menu of Station Invaders, following the Game Template (sections 1, 2, 4, 5, 14) and the
    /// deviations recorded in Docs/BRIEF.md (D-03: menus in VR, navigated with the headset controllers).
    /// The panel is a world-space canvas built by MainMenuSceneBuilder. Navigation: thumbstick up/down,
    /// left/right to change a value, trigger or A to confirm, B to go back. Keyboard fallback for the editor.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        public const string Title = "Station Invaders";
        public const string Chapter1Scene = "VerticalSlice";

        [Header("Panels (world-space canvas children)")]
        public Text titleText;
        public Text subtitleText;
        public RectTransform entriesRoot;
        public Text helpText;
        public GameObject confirmBox;
        public Text confirmText;
        public Text confirmYes;
        public Text confirmNo;
        public RectTransform creditsRoot;
        public Text creditsText;
        public CanvasGroup fadeGroup;
        public Font font;

        [Header("Style")]
        public Color ivory = new Color(0.871f, 0.839f, 0.769f);
        public Color selected = new Color(0.843f, 0.278f, 0.141f);
        public Color dim = new Color(0.62f, 0.60f, 0.56f);

        [Header("Flow")]
        public float fadeSeconds = 1.2f;

        enum Page { Main, Settings, Credits, Confirm }
        enum ConfirmKind { None, NewGame, Quit }

        class Entry
        {
            public string label;
            public Func<string> value;
            public Action confirm;
            public Action<int> adjust;
            public string help;
            public Text text;
        }

        readonly List<Entry> entries = new List<Entry>();
        Page page = Page.Main;
        Page confirmReturn = Page.Main;
        ConfirmKind confirmKind = ConfirmKind.None;
        int index;
        int confirmIndex = 1; // default on "No" for destructive actions
        bool starting;
        bool stickArmed = true;
        float creditsScroll;

        public string CurrentPage { get { return page.ToString(); } }
        public string SelectedLabel { get { return page == Page.Confirm ? (confirmIndex == 0 ? "Yes" : "No") : (index >= 0 && index < entries.Count ? entries[index].label : ""); } }
        public bool ChapterRequested { get; private set; }

        /// <summary>Optional save probe. No save system exists yet, so Continue and Load stay hidden (template: unimplemented features stay out of menus).</summary>
        public static Func<bool> SaveExists = () => false;

        void Start()
        {
            if (titleText != null) titleText.text = Title;
            ShowMain();
            StartCoroutine(Fade(1f, 0f, ComfortSettings.ReducedMotion ? 0.2f : fadeSeconds));
        }

        // ---------------------------------------------------------------- pages

        void ClearEntries()
        {
            foreach (var e in entries) if (e.text != null) Destroy(e.text.gameObject);
            entries.Clear();
        }

        void Add(string label, Action confirm, string help, Func<string> value = null, Action<int> adjust = null)
        {
            var e = new Entry { label = label, confirm = confirm, help = help, value = value, adjust = adjust };
            var go = new GameObject("Entry_" + label, typeof(RectTransform));
            go.transform.SetParent(entriesRoot, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = 44;
            t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(0f, 64f);
            rt.anchoredPosition = new Vector2(0f, -entries.Count * 70f);
            e.text = t;
            entries.Add(e);
        }

        void ShowMain()
        {
            page = Page.Main;
            ClearEntries();
            if (confirmBox != null) confirmBox.SetActive(false);
            if (creditsRoot != null) creditsRoot.gameObject.SetActive(false);
            if (entriesRoot != null) entriesRoot.gameObject.SetActive(true);
            bool save = SaveExists != null && SaveExists();
            if (save) Add("Continue", ContinueGame, "Resume your most recent game.");
            Add("New game", RequestNewGame, "Begin Chapter 1: the sample-collection airlock.");
            if (save) Add("Load", () => { }, "Choose a saved game.");
            Add("Settings", ShowSettings, "VR comfort options.");
            Add("Credits", ShowCredits, "Prophétie Production.");
            Add("Quit", RequestQuit, "Leave the game.");
            index = 0;
            Refresh();
        }

        void ShowSettings()
        {
            page = Page.Settings;
            ClearEntries();
            Add("Comfort vignette", () => { ComfortSettings.Vignette = !ComfortSettings.Vignette; Changed(); },
                "Soft vignette during throws, drifts and snap turns.", () => OnOff(ComfortSettings.Vignette),
                d => { ComfortSettings.Vignette = !ComfortSettings.Vignette; Changed(); });
            Add("Turning", () => { ComfortSettings.SnapTurn = !ComfortSettings.SnapTurn; Changed(); },
                "Snap turn turns in steps; smooth turn turns continuously.", () => ComfortSettings.SnapTurn ? "Snap" : "Smooth",
                d => { ComfortSettings.SnapTurn = !ComfortSettings.SnapTurn; Changed(); });
            Add("Snap angle", () => StepSnap(1), "Size of each snap turn step.",
                () => Mathf.RoundToInt(ComfortSettings.SnapAngle) + "°", StepSnap);
            Add("Horizon realignment", () => { ComfortSettings.HorizonRealign = !ComfortSettings.HorizonRealign; Changed(); },
                "Progressive realignment of the horizon when the glue changes surface.", () => OnOff(ComfortSettings.HorizonRealign),
                d => { ComfortSettings.HorizonRealign = !ComfortSettings.HorizonRealign; Changed(); });
            Add("Reduced motion", () => { ComfortSettings.ReducedMotion = !ComfortSettings.ReducedMotion; Changed(); },
                "Removes menu animations and uses short fades.", () => OnOff(ComfortSettings.ReducedMotion),
                d => { ComfortSettings.ReducedMotion = !ComfortSettings.ReducedMotion; Changed(); });
            Add("Restore defaults", () => { ComfortSettings.RestoreDefaults(); Refresh(); }, "Return every comfort option to its default.");
            Add("Back", ShowMain, "Return to the main menu.");
            index = 0;
            Refresh();
        }

        void ShowCredits()
        {
            page = Page.Credits;
            ClearEntries();
            if (entriesRoot != null) entriesRoot.gameObject.SetActive(false);
            if (creditsRoot != null) creditsRoot.gameObject.SetActive(true);
            if (creditsText != null) creditsText.text = CreditsContent.Text;
            creditsScroll = 0f;
            if (creditsText != null) creditsText.rectTransform.anchoredPosition = Vector2.zero;
            if (helpText != null) helpText.text = "B: back";
        }

        static string OnOff(bool b) { return b ? "On" : "Off"; }

        void StepSnap(int d)
        {
            var a = ComfortSettings.SnapAngles;
            int i = 0;
            for (int k = 0; k < a.Length; k++) if (Mathf.Approximately(a[k], ComfortSettings.SnapAngle)) i = k;
            i = Mathf.Clamp(i + (d >= 0 ? 1 : -1), 0, a.Length - 1);
            ComfortSettings.SnapAngle = a[i];
            Changed();
        }

        void Changed()
        {
            ComfortSettings.Save();
            ComfortSettings.ApplyToScene();
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                bool sel = i == index;
                string v = e.value != null ? "   <  " + e.value() + "  >" : "";
                e.text.text = (sel ? "> " : "   ") + e.label + v;
                e.text.color = sel ? selected : ivory;
                e.text.fontStyle = sel ? FontStyle.Bold : FontStyle.Normal;
            }
            if (helpText != null)
                helpText.text = entries.Count > 0 && index < entries.Count ? entries[index].help : "";
        }

        // ---------------------------------------------------------------- actions

        void ContinueGame() { StartChapter(); }

        void RequestNewGame()
        {
            if (SaveExists != null && SaveExists()) OpenConfirm(ConfirmKind.NewGame, "Start a new game? Your saved game stays until the new game saves.");
            else StartChapter();
        }

        void RequestQuit() { OpenConfirm(ConfirmKind.Quit, "Quit Station Invaders?"); }

        void OpenConfirm(ConfirmKind kind, string message)
        {
            confirmReturn = page;
            confirmKind = kind;
            page = Page.Confirm;
            confirmIndex = 1;
            if (confirmBox != null) confirmBox.SetActive(true);
            if (confirmText != null) confirmText.text = message;
            RefreshConfirm();
        }

        void RefreshConfirm()
        {
            if (confirmYes != null) { confirmYes.text = (confirmIndex == 0 ? "> " : "   ") + "Yes"; confirmYes.color = confirmIndex == 0 ? selected : ivory; }
            if (confirmNo != null) { confirmNo.text = (confirmIndex == 1 ? "> " : "   ") + "No"; confirmNo.color = confirmIndex == 1 ? selected : ivory; }
            if (helpText != null) helpText.text = "A: confirm    B: cancel";
        }

        void CloseConfirm()
        {
            if (confirmBox != null) confirmBox.SetActive(false);
            confirmKind = ConfirmKind.None;
            page = confirmReturn;
            Refresh();
        }

        void AcceptConfirm()
        {
            var kind = confirmKind;
            if (confirmIndex != 0) { CloseConfirm(); return; }
            CloseConfirm();
            if (kind == ConfirmKind.NewGame) StartChapter();
            else if (kind == ConfirmKind.Quit) QuitGame();
        }

        public void StartChapter()
        {
            if (starting) return; // repeated confirmation never starts two sessions (MENU-01)
            starting = true;
            ChapterRequested = true;
            StartCoroutine(LoadChapter());
        }

        IEnumerator LoadChapter()
        {
            yield return Fade(0f, 1f, ComfortSettings.ReducedMotion ? 0.3f : fadeSeconds);
            if (Application.CanStreamedLevelBeLoaded(Chapter1Scene))
            {
                var op = SceneManager.LoadSceneAsync(Chapter1Scene);
                while (op != null && !op.isDone) yield return null;
            }
            else
            {
                Debug.LogError("[MainMenu] Chapter 1 scene '" + Chapter1Scene + "' is not in the build.");
                starting = false;
                yield return Fade(1f, 0f, 0.3f);
            }
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        IEnumerator Fade(float from, float to, float seconds)
        {
            if (fadeGroup == null) yield break;
            fadeGroup.alpha = from;
            fadeGroup.blocksRaycasts = to > 0.5f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                fadeGroup.alpha = Mathf.Lerp(from, to, seconds <= 0f ? 1f : t / seconds);
                yield return null;
            }
            fadeGroup.alpha = to;
        }

        // ---------------------------------------------------------------- navigation (public so checks can drive it)

        public void Move(int delta)
        {
            if (starting) return;
            if (page == Page.Credits) { creditsScroll = Mathf.Max(0f, creditsScroll + delta * 60f); return; }
            if (page == Page.Confirm)
            {
                confirmIndex = Mathf.Clamp(confirmIndex + delta, 0, 1);
                RefreshConfirm();
                return;
            }
            if (entries.Count == 0) return;
            index = (index + delta + entries.Count) % entries.Count;
            Refresh();
        }

        public void Adjust(int delta)
        {
            if (starting || page != Page.Settings) return;
            var e = entries[index];
            if (e.adjust != null) e.adjust(delta);
        }

        public void Confirm()
        {
            if (starting) return;
            if (page == Page.Confirm) { AcceptConfirm(); return; }
            if (page == Page.Credits) return;
            if (index >= 0 && index < entries.Count && entries[index].confirm != null) entries[index].confirm();
        }

        public void Back()
        {
            if (starting) return;
            if (page == Page.Confirm) { CloseConfirm(); return; }
            if (page == Page.Settings || page == Page.Credits) ShowMain();
        }

        public void SelectLabel(string label)
        {
            for (int i = 0; i < entries.Count; i++) if (entries[i].label == label) { index = i; Refresh(); return; }
        }

        void Update()
        {
            if (page == Page.Credits && creditsText != null && !ComfortSettings.ReducedMotion)
            {
                creditsScroll += 28f * Time.unscaledDeltaTime;
                float max = Mathf.Max(0f, creditsText.preferredHeight - 40f);
                if (creditsScroll > max + 200f) creditsScroll = 0f;
                creditsText.rectTransform.anchoredPosition = new Vector2(0f, creditsScroll);
            }
            else if (page == Page.Credits && creditsText != null)
            {
                creditsText.rectTransform.anchoredPosition = new Vector2(0f, creditsScroll);
            }

            Vector2 stick = Vector2.zero;
            var rh = InputDevices_Thumbstick(UnityEngine.XR.XRNode.RightHand);
            var lh = InputDevices_Thumbstick(UnityEngine.XR.XRNode.LeftHand);
            stick = rh.sqrMagnitude > lh.sqrMagnitude ? rh : lh;
            if (stickArmed)
            {
                if (stick.y > 0.6f) { Move(-1); stickArmed = false; }
                else if (stick.y < -0.6f) { Move(1); stickArmed = false; }
                else if (stick.x > 0.6f) { Adjust(1); stickArmed = false; }
                else if (stick.x < -0.6f) { Adjust(-1); stickArmed = false; }
            }
            else if (stick.magnitude < 0.3f) stickArmed = true;

            if (Pressed(UnityEngine.XR.XRNode.RightHand, UnityEngine.XR.CommonUsages.triggerButton) ||
                Pressed(UnityEngine.XR.XRNode.LeftHand, UnityEngine.XR.CommonUsages.triggerButton) ||
                Pressed(UnityEngine.XR.XRNode.RightHand, UnityEngine.XR.CommonUsages.primaryButton) ||
                Pressed(UnityEngine.XR.XRNode.LeftHand, UnityEngine.XR.CommonUsages.primaryButton))
                Confirm();
            if (Pressed(UnityEngine.XR.XRNode.RightHand, UnityEngine.XR.CommonUsages.secondaryButton) ||
                Pressed(UnityEngine.XR.XRNode.LeftHand, UnityEngine.XR.CommonUsages.secondaryButton))
                Back();

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Move(-1);
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Move(1);
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Adjust(1);
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Adjust(-1);
                if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) Confirm();
                if (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) Back();
            }
        }

        static Vector2 InputDevices_Thumbstick(UnityEngine.XR.XRNode node)
        {
            var d = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
            Vector2 v;
            if (d.isValid && d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out v)) return v;
            return Vector2.zero;
        }

        readonly Dictionary<string, bool> prevButtons = new Dictionary<string, bool>();

        bool Pressed(UnityEngine.XR.XRNode node, UnityEngine.XR.InputFeatureUsage<bool> usage)
        {
            var d = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
            bool now = false;
            if (d.isValid) d.TryGetFeatureValue(usage, out now);
            string key = node + ":" + usage.name;
            bool was;
            prevButtons.TryGetValue(key, out was);
            prevButtons[key] = now;
            return now && !was;
        }
    }

    /// <summary>Credits text. Only Prophétie Production and in-universe names; no third-party brand, logo or tool name.</summary>
    public static class CreditsContent
    {
        public const string Text =
            "A Prophétie Production game\n\n" +
            "Created by\nSteve Martineau\n\n" +
            "Prophétie Production\n\n" +
            "Terminus relay station, above the clouds of Venus\n\n" +
            "Acknowledgments\n" +
            "Thank you to everyone who played.";
    }
}
