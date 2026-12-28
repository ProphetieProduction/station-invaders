
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VSProbe4
{
    static string H(RaycastHit h) { return h.collider.name + "@" + h.point.ToString("F3") + " n=" + h.normal.ToString("F2") + " d=" + h.distance.ToString("F3"); }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VerticalSlice.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c.name.Contains("Sticky") || c.name.StartsWith("COL_Floor_0")).OrderBy(c => c.name))
        {
            var mc = c as MeshCollider;
            sb.AppendLine(c.name + " bounds min=" + c.bounds.min.ToString("F3") + " max=" + c.bounds.max.ToString("F3") + (mc != null && mc.sharedMesh != null ? " meshBounds " + mc.sharedMesh.bounds.ToString("F3") + " verts " + mc.sharedMesh.vertexCount + " convex=" + mc.convex : ""));
        }
        // vertical rays near the drop
        for (float x = 8.6f; x >= 6.6f; x -= 0.1f)
        foreach (float z in new[] { 0.3f, 0.5f, 0.7f, 0.8f, 0.9f })
        {
            var down = Physics.RaycastAll(new Vector3(x, 1.0f, z), Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(4);
            var up = Physics.RaycastAll(new Vector3(x, -1.0f, z), Vector3.up, 3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(3);
            sb.AppendLine("x=" + x.ToString("F1") + " z=" + z.ToString("F1") + " DOWN: " + string.Join(" | ", down.Select(H)) + "   UP: " + string.Join(" | ", up.Select(H)));
        }
        File.WriteAllText("Library/VerticalSlice/probe4.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}

