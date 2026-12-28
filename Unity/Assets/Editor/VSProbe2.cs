
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VSProbe2
{
    static string H(RaycastHit h) { return h.collider.name + "@" + h.point.ToString("F2") + " n=" + h.normal.ToString("F2") + " d=" + h.distance.ToString("F2"); }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VerticalSlice.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        foreach (float y in new[] { 1.25f, 1.30f, 1.45f })
        foreach (float x in new[] { 11.6f, 11f, 10f, 9f, 8f, 7f, 6f, 5f, 4f, 3f, 2.5f })
        {
            var o = new Vector3(x, y, 0.024f);
            foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.down, Vector3.up, Vector3.left, Vector3.right })
            {
                var hs = Physics.RaycastAll(o, d, 8f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(3);
                sb.AppendLine("y=" + y.ToString("F2") + " x=" + x.ToString("F1") + " dir=" + d + " : " + string.Join(" | ", hs.Select(H)));
            }
        }
        // Elec node and R12 lock surroundings
        foreach (var p in new[] { new Vector3(-4.2f, 1.6f, 5.3f), new Vector3(7.55f, 8.6f, -1.46f) })
        {
            sb.AppendLine("== around " + p);
            foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.down, Vector3.up, Vector3.left, Vector3.right })
            {
                var hs = Physics.RaycastAll(p, d, 6f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(4);
                sb.AppendLine("  dir=" + d + " : " + string.Join(" | ", hs.Select(H)));
            }
            foreach (var c in Physics.OverlapSphere(p, 1.2f, ~0, QueryTriggerInteraction.Collide))
                sb.AppendLine("  near " + c.name + " c=" + c.bounds.center.ToString("F2") + " s=" + c.bounds.size.ToString("F2"));
        }
        File.WriteAllText("Library/VerticalSlice/probe2.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}

