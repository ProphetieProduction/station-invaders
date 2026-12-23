using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Opens the locomotion test scene and enters play mode; LocomotionSelfTest runs when GLUE_LOCO_TEST=1.</summary>
public static class LocomotionTestLauncher
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/LocomotionTest.unity");
        EditorApplication.EnterPlaymode();
    }
}
