using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VSFixColliders
{
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/VerticalSlice.unity", OpenSceneMode.Single);
        var sb = new StringBuilder();
        var root = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Colliders");
        if (root == null) { sb.AppendLine("Colliders root absent"); File.WriteAllText("Library/VerticalSlice/fix-colliders.txt", sb.ToString()); EditorApplication.Exit(2); return; }
        sb.AppendLine("before rot=" + root.localRotation.eulerAngles.ToString("F2"));
        root.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        Physics.SyncTransforms();
        foreach (var b in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(b => b.name.StartsWith("COL_Floor") || b.name.StartsWith("COL_Roof") || b.name.StartsWith("COL_R12") || b.name.StartsWith("COL_Side") || b.name.StartsWith("COL_OuterHatch")).OrderBy(b => b.name))
            sb.AppendLine(b.name + " " + b.bounds.min.ToString("F2") + ".." + b.bounds.max.ToString("F2"));
        // Compare floor boxes with sticky floor mesh along a line
        for (float x = -10f; x <= 10.01f; x += 4f)
        {
            var hits = Physics.RaycastAll(new Vector3(x, 0.6f, 1.0f), Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
            sb.AppendLine("x=" + x.ToString("F1") + " z=1 down: " + string.Join(" ; ", hits.Select(h => h.collider.name + "@y=" + h.point.y.ToString("F3") + " n=" + h.normal.ToString("F2"))));
        }
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        sb.AppendLine("after rot=" + root.localRotation.eulerAngles.ToString("F2") + " saved=" + saved);
        File.WriteAllText("Library/VerticalSlice/fix-colliders.txt", sb.ToString());
        EditorApplication.Exit(saved ? 0 : 3);
    }
}
