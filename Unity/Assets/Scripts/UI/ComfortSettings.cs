using UnityEngine;
using StationInvaders.Locomotion;

namespace StationInvaders.UI
{
    /// <summary>
    /// VR comfort options chosen in the main menu (level design v3, section 11: vignette during throws and drifts,
    /// snap turning, progressive horizon realignment). Stored in PlayerPrefs, separate from any saved game
    /// (Game Template section 6), and applied to the glue systems when a scene loads.
    /// </summary>
    public static class ComfortSettings
    {
        const string KeyConfigured = "StationInvaders.Comfort.Configured";
        public static bool Configured
        {
            get { return PlayerPrefs.GetInt(KeyConfigured, 0) == 1; }
            set { PlayerPrefs.SetInt(KeyConfigured, value ? 1 : 0); }
        }

        const string KeyVignette = "StationInvaders.Comfort.Vignette";
        const string KeySnapTurn = "StationInvaders.Comfort.SnapTurn";
        const string KeySnapAngle = "StationInvaders.Comfort.SnapAngle";
        const string KeyHorizon = "StationInvaders.Comfort.HorizonRealign";
        const string KeyReducedMotion = "StationInvaders.Comfort.ReducedMotion";

        public const float DefaultRealignSpeed = 75f;
        public static readonly float[] SnapAngles = { 15f, 30f, 45f };

        public static bool Vignette
        {
            get { return PlayerPrefs.GetInt(KeyVignette, 1) == 1; }
            set { PlayerPrefs.SetInt(KeyVignette, value ? 1 : 0); }
        }

        /// <summary>True: snap turn (default). False: smooth turn.</summary>
        public static bool SnapTurn
        {
            get { return PlayerPrefs.GetInt(KeySnapTurn, 1) == 1; }
            set { PlayerPrefs.SetInt(KeySnapTurn, value ? 1 : 0); }
        }

        public static float SnapAngle
        {
            get
            {
                float a = PlayerPrefs.GetFloat(KeySnapAngle, 30f);
                foreach (var s in SnapAngles) if (Mathf.Approximately(s, a)) return a;
                return 30f;
            }
            set { PlayerPrefs.SetFloat(KeySnapAngle, value); }
        }

        public static bool HorizonRealign
        {
            get { return PlayerPrefs.GetInt(KeyHorizon, 1) == 1; }
            set { PlayerPrefs.SetInt(KeyHorizon, value ? 1 : 0); }
        }

        public static bool ReducedMotion
        {
            get { return PlayerPrefs.GetInt(KeyReducedMotion, 0) == 1; }
            set { PlayerPrefs.SetInt(KeyReducedMotion, value ? 1 : 0); }
        }

        public static void Save() { PlayerPrefs.Save(); }

        public static void RestoreDefaults()
        {
            PlayerPrefs.DeleteKey(KeyVignette);
            PlayerPrefs.DeleteKey(KeySnapTurn);
            PlayerPrefs.DeleteKey(KeySnapAngle);
            PlayerPrefs.DeleteKey(KeyHorizon);
            PlayerPrefs.DeleteKey(KeyReducedMotion);
            PlayerPrefs.Save();
            ApplyToScene();
        }

        /// <summary>Applies the saved options to every glue comfort / locomotion component in the loaded scenes.</summary>
        public static int ApplyToScene()
        {
            int n = 0;
            foreach (var c in Object.FindObjectsByType<GlueComfort>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                c.vignetteEnabled = Vignette;
                n++;
            }
            foreach (var l in Object.FindObjectsByType<GlueSurfaceLocomotion>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                l.snapTurn = SnapTurn;
                l.snapAngle = SnapAngle;
                // Progressive realignment on: limited angular speed. Off: the body follows the surface at once.
                l.maxRealignSpeed = HorizonRealign ? DefaultRealignSpeed : 100000f;
                n++;
            }
            return n;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            ApplyToScene();
        }

        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
        {
            ApplyToScene();
        }
    }
}
