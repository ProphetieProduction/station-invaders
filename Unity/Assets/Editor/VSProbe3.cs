
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VSProbe3
{
    static string H(RaycastHit h) { return h.collider.name + "@" + h.point.ToString("F2") + " n=" + h.normal.ToString("F2") + " d=" + h.distance.ToString("F2"); }
    static void Rays(StringBuilder sb, Vector3 o, string tag)
    {
        foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.down, Vector3.up, Vector3.left, Vector3.right })
        {
            var hs = Physics.RaycastAll(o, d, 6f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(3);
            sb.AppendLine(tag + " o=" + o.ToString("F2") + " dir=" + d + " : " + string.Join(" | ", hs.Select(H)));
        }
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VerticalSlice.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        // COL_Floor boxes extents
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c.name.StartsWith("COL_Floor") || c.name.StartsWith("COL_Wall") || c.name.StartsWith("COL_Bulkhead")).OrderBy(c => c.name))
            sb.AppendLine(c.name + " min=" + c.bounds.min.ToString("F2") + " max=" + c.bounds.max.ToString("F2"));
        foreach (float x in new[] { 11.5f, 10f, 8f, 6f, 4f, 2f, 0f, -2f, -4f })
        {
            Rays(sb, new Vector3(x, 0.05f, 0.03f), "low");
            Rays(sb, new Vector3(x, 0.05f, 0.6f), "floor+");
            Rays(sb, new Vector3(x, 3.9f, 0.03f), "high");
        }
        // cross sections in z at several x, heights of floor on +z side
        for (float z = 0.1f; z <= 6.5f; z += 0.4f)
        {
            var line = new StringBuilder("z=" + z.ToString("F1") + " ");
            foreach (float x in new[] { 11f, 9f, 7f, 5f, 3f, 1f, -1f, -3f, -4.2f, -6f })
            {
                var hs = Physics.RaycastAll(new Vector3(x, 3.5f, z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore).OrderByDescending(h => h.point.y).ToArray();
                line.Append("x" + x.ToString("F0") + ":" + string.Join("/", hs.Select(h => h.point.y.ToString("F1"))) + "  ");
            }
            sb.AppendLine(line.ToString());
        }
        File.WriteAllText("Library/VerticalSlice/probe3.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}

