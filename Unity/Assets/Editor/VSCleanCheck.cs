using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VSCleanCheck
{
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/VerticalSlice.unity", OpenSceneMode.Single);
        var sb = new StringBuilder();
        int removed = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "VerticalSlicePlayCheck" || root.name == "VS_CaptureCam" || root.name == "VS_Observer")
            {
                sb.AppendLine("Removing " + root.name);
                Object.DestroyImmediate(root);
                removed++;
            }
        }
        if (removed > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        sb.AppendLine("removed=" + removed);
        File.WriteAllText("Library/VerticalSlice/clean-check.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
