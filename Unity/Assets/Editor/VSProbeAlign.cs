using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VSProbeAlign
{
    static string N(Collider c) { return c == null ? "-" : (c.name.Length > 26 ? c.name.Substring(0, 26) : c.name); }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VerticalSlice.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var boxes = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(b => b.name.StartsWith("COL_")).ToArray();
        var meshes = Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(m => !m.name.StartsWith("COL_")).ToArray();
        sb.AppendLine("boxes=" + boxes.Length + " meshcols=" + meshes.Length);
        // Sample points on the box surfaces: centre of each face, cast inward/outward against meshes only.
        System.Func<Vector3, Vector3, float, string> nearestMesh = (p, d, max) =>
        {
            float best = float.MaxValue; Collider bc = null;
            foreach (var h in Physics.RaycastAll(p, d, max, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider is MeshCollider && h.distance < best) { best = h.distance; bc = h.collider; }
            }
            foreach (var h in Physics.RaycastAll(p, -d, max, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider is MeshCollider && h.distance < best) { best = h.distance; bc = h.collider; }
            }
            return best == float.MaxValue ? "none" : best.ToString("F3") + " " + N(bc);
        };
        int shown = 0;
        foreach (var b in boxes.OrderBy(b => b.name))
        {
            var bb = b.bounds;
            Vector3 c = bb.center;
            sb.AppendLine(b.name + " center=" + c.ToString("F2") + " size=" + bb.size.ToString("F2")
                + " | mesh near +Yface: " + nearestMesh(new Vector3(c.x, bb.max.y, c.z) + Vector3.up * 0.001f, Vector3.up, 0.5f)
                + " | mesh near +Zface: " + nearestMesh(new Vector3(c.x, c.y, bb.max.z) + Vector3.forward * 0.001f, Vector3.forward, 0.5f));
            shown++;
        }
        // Where are visible renderers for floors: list mesh collider bounds of Sticky_Surfaces
        foreach (var m in meshes.Where(m => m.name.Contains("Sticky") || m.name.Contains("Floor") || m.name.Contains("Nef") || m.transform.parent != null && m.transform.parent.name == "NefTerminus"))
            sb.AppendLine("mesh " + (m.transform.parent != null ? m.transform.parent.name : "") + "/" + m.name + " " + m.bounds.min.ToString("F2") + ".." + m.bounds.max.ToString("F2"));
        File.WriteAllText("Library/VerticalSlice/probe-align.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
