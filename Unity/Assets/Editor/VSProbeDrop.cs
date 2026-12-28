using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VSProbeDrop
{
    static string H(RaycastHit h) { return h.collider.name + "@" + h.point.ToString("F3") + " n=" + h.normal.ToString("F2"); }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VerticalSlice.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        sb.AppendLine("backfaces=" + Physics.queriesHitBackfaces);
        for (float z = 0.60f; z <= 1.0001f; z += 0.025f)
        {
            var row = new StringBuilder("z=" + z.ToString("F3") + " ");
            for (float x = 7.60f; x >= 6.799f; x -= 0.05f)
            {
                var down = Physics.RaycastAll(new Vector3(x, 0.6f, z), Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToArray();
                row.Append(x.ToString("F2") + ":" + (down.Length == 0 ? "none" : string.Join("/", down.Select(h => h.point.y.ToString("F3") + h.collider.name.Substring(0, 4)))) + "  ");
            }
            sb.AppendLine(row.ToString());
        }
        File.WriteAllText("Library/VerticalSlice/probe-drop2.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
