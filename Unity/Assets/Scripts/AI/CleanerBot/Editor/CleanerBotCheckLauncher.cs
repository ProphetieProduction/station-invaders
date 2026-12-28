using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Opens the cleaner robot test scene in play mode for the automatic check (T-000821).
/// Unity.exe -batchmode -projectPath &lt;Unity folder&gt; -executeMethod CleanerBotCheckLauncher.Run -cleanerBotCheck -logFile Logs/cleanerbot-check.log
/// CleanerBotCheck writes the report and quits the editor.
/// </summary>
[InitializeOnLoad]
public static class CleanerBotCheckLauncher
{
    const string ScenePath = "Assets/Scenes/CleanerBotTest.unity";
    const string Key = "CleanerBotCheckLauncher.Active";
    static double startedAt;

    static CleanerBotCheckLauncher()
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
