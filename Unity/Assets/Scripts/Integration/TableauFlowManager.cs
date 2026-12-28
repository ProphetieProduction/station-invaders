using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using StationInvaders.Tableau01;
using StationInvaders.Tableau02;

namespace StationInvaders.Integration
{
    /// <summary>
    /// Clean scene progression controller linking Tableau 1 (Tableau01_SasDeCollecte)
    /// -> Tableau 2 (Tableau02_CoinVieCafe) -> future Tableau 3 (Labo Halden / R-12).
    /// Supports both automatic exit-zone progression after tableau completion and explicit API calls.
    /// </summary>
    [DisallowMultipleComponent]
    public class TableauFlowManager : MonoBehaviour
    {
        public const string Tableau01SceneName = "Tableau01_SasDeCollecte";
        public const string Tableau02SceneName = "Tableau02_CoinVieCafe";
        public const string Tableau01ScenePath = "Assets/Scenes/Tableau01_SasDeCollecte.unity";
        public const string Tableau02ScenePath = "Assets/Scenes/Tableau02_CoinVieCafe.unity";

        public static readonly string[] OrderedTableauSceneNames =
        {
            Tableau01SceneName,
            Tableau02SceneName
        };

        public static readonly string[] OrderedTableauScenePaths =
        {
            Tableau01ScenePath,
            Tableau02ScenePath
        };

        [Header("Progression")]
        [Tooltip("1-based index of the tableau hosted by this scene (1 = Sas de collecte, 2 = Coin vie & Café).")]
        public int currentTableauNumber = 1;
        [Tooltip("Optional exit trigger transform (e.g. T1_exit_door or Tableau 2 Halden exit).")]
        public Transform exitTriggerPoint;
        [Tooltip("Player glue transform (auto-resolved at Start if left unassigned).")]
        public Transform playerGlue;
        [Tooltip("Distance to exitTriggerPoint required to trigger scene progression once completed.")]
        public float exitTriggerRadius = 0.75f;
        [Tooltip("When true, reaching the exit trigger after tableau completion automatically loads the next tableau.")]
        public bool autoLoadNextOnExit = true;

        public bool TransitionRequested { get; private set; }
        public string NextSceneName => GetNextSceneName(currentTableauNumber);

        public event Action<string> OnSceneTransitionRequested;

        Tableau01Director tableau01Director;
        Tableau02Director tableau02Director;

        void Start()
        {
            tableau01Director = FindFirstObjectByType<Tableau01Director>();
            tableau02Director = FindFirstObjectByType<Tableau02Director>();

            if (playerGlue == null)
            {
                if (tableau01Director != null && tableau01Director.playerGlue != null)
                    playerGlue = tableau01Director.playerGlue;
                else if (tableau02Director != null && tableau02Director.playerGlue != null)
                    playerGlue = tableau02Director.playerGlue;
            }
        }

        void Update()
        {
            if (TransitionRequested || !autoLoadNextOnExit || exitTriggerPoint == null || playerGlue == null)
                return;

            if (!IsCurrentTableauCompleted())
                return;

            if (Vector3.Distance(playerGlue.position, exitTriggerPoint.position) <= exitTriggerRadius)
            {
                LoadNextTableau();
            }
        }

        public bool IsCurrentTableauCompleted()
        {
            if (tableau01Director != null) return tableau01Director.TableauCompleted;
            if (tableau02Director != null) return tableau02Director.TableauCompleted;
            return false;
        }

        /// <summary>
        /// Returns the next tableau scene name in progression order, or empty string if at the last built tableau.
        /// </summary>
        public static string GetNextSceneName(int tableauNumber)
        {
            int nextIndex = tableauNumber; // 1-based -> 0-based next index
            if (nextIndex >= 0 && nextIndex < OrderedTableauSceneNames.Length)
                return OrderedTableauSceneNames[nextIndex];
            return string.Empty;
        }

        /// <summary>
        /// Loads the next tableau scene if one is registered in Build Settings.
        /// </summary>
        public bool LoadNextTableau()
        {
            string next = NextSceneName;
            if (string.IsNullOrEmpty(next)) return false;
            return LoadSceneByName(next);
        }

        /// <summary>
        /// Loads a specific tableau by 1-based number (1 = Tableau 1, 2 = Tableau 2).
        /// </summary>
        public bool LoadTableau(int tableauNumber)
        {
            int idx = tableauNumber - 1;
            if (idx < 0 || idx >= OrderedTableauSceneNames.Length) return false;
            return LoadSceneByName(OrderedTableauSceneNames[idx]);
        }

        public bool LoadSceneByName(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning($"[TableauFlowManager] Scene '{sceneName}' is not registered in Build Settings.");
                return false;
            }

            TransitionRequested = true;
            OnSceneTransitionRequested?.Invoke(sceneName);
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            return true;
        }
    }
}
