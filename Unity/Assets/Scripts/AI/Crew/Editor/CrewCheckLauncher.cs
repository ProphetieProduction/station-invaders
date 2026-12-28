using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Runs the crew test scene in play mode for the automatic check (T-000822).
/// Unity.exe -batchmode -projectPath &lt;Unity folder&gt; -executeMethod CrewCheckLauncher.Run -crewCheck -logFile Logs/crew-check.log
/// CrewRoutineCheck writes the report and quits play mode and the editor.
/// </summary>
[InitializeOnLoad]
public static class CrewCheckLauncher
{
    const string ScenePath = "Assets/Scenes/CrewRoutineTest.unity";
    const string Key = "CrewCheckLauncher.Active";

    static double startedAt;

    static CrewCheckLauncher()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.update += Watch;
    }

    // Safety net: close the editor if play mode never returns to edit mode.
    static void Watch()
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (startedAt <= 0) startedAt = EditorApplication.timeSinceStartup;
        if (EditorApplication.timeSinceStartup - startedAt > 900)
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

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Key, false))
        {
            SessionState.SetBool(Key, false);
            EditorApplication.Exit(0);
        }
    }
}
