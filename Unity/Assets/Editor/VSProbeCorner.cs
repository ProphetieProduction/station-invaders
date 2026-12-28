using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VSProbeCorner
{
    static string N(Collider c) { return c.name.Length > 22 ? c.name.Substring(0, 22) : c.name; }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VerticalSlice.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        sb.AppendLine("backfaces=" + Physics.queriesHitBackfaces);
        foreach (var c in Physics.OverlapBox(new Vector3(8.4f, 0.3f, 0.2f), new Vector3(0.6f, 0.6f, 0.6f), Quaternion.identity, ~0, QueryTriggerInteraction.Collide))
            sb.AppendLine("near " + c.transform.parent?.name + "/" + c.name + " " + c.GetType().Name + " enabled=" + c.enabled + " trigger=" + c.isTrigger + " bounds " + c.bounds.min.ToString("F3") + " .. " + c.bounds.max.ToString("F3"));
        foreach (float x in new[] { 8.45f, 7.6f, 6.5f })
        {
            sb.AppendLine("== x=" + x.ToString("F2"));
            for (float y = -0.15f; y <= 0.4001f; y += 0.025f)
            {
                var row = new StringBuilder("y=" + y.ToString("F3") + " | +z:");
                foreach (var h in Physics.RaycastAll(new Vector3(x, y, -0.6f), Vector3.forward, 1.6f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                    row.Append(" z=" + h.point.z.ToString("F3") + " " + N(h.collider) + " n=" + h.normal.ToString("F2") + ";");
                row.Append(" | -z:");
                foreach (var h in Physics.RaycastAll(new Vector3(x, y, 1.0f), Vector3.back, 1.6f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                    row.Append(" z=" + h.point.z.ToString("F3") + " " + N(h.collider) + " n=" + h.normal.ToString("F2") + ";");
                sb.AppendLine(row.ToString());
            }
            for (float z = -0.10f; z <= 0.5001f; z += 0.05f)
            {
                var row = new StringBuilder("z=" + z.ToString("F2") + " down:");
                foreach (var h in Physics.RaycastAll(new Vector3(x, 0.6f, z), Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                    row.Append(" y=" + h.point.y.ToString("F3") + " " + N(h.collider) + " n=" + h.normal.ToString("F2") + ";");
                sb.AppendLine(row.ToString());
            }
        }
        File.WriteAllText("Library/VerticalSlice/probe-corner.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
