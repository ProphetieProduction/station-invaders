using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Opens the chemistry test scene in play mode for the automatic check (T-000820).
/// Unity.exe -batchmode -projectPath &lt;Unity folder&gt; -executeMethod ChemistryCheckLauncher.Run -chemistryCheck -logFile Logs/chemistry-check.log
/// ChemistryCheck writes the report and quits the editor.
/// </summary>
[InitializeOnLoad]
public static class ChemistryCheckLauncher
{
    const string ScenePath = "Assets/Scenes/ChemistryTest.unity";
    const string Key = "ChemistryCheckLauncher.Active";
    static double startedAt;

    static ChemistryCheckLauncher()
    {
        EditorApplication.update += Watch;
    }

    static void Watch()
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (startedAt <= 0) startedAt = EditorApplication.timeSinceStartup;
        if (EditorApplication.timeSinceStartup - startedAt > 600)
        {
            SessionState.SetBool(Key, false);
            EditorApplication.Exit(4);
        }
    }

    public static void Run()
    {
        SessionState.SetBool(Key, true);
        EditorApplication.ExitPlaymode();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }
}
