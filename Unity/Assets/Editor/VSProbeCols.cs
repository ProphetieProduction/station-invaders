using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VSProbeCols
{
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/VerticalSlice.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var colsRoot = all.FirstOrDefault(t => t.name == "Colliders");
        if (colsRoot != null)
        {
            sb.AppendLine("Colliders root pos=" + colsRoot.position.ToString("F3") + " rot=" + colsRoot.rotation.eulerAngles.ToString("F2") + " scale=" + colsRoot.lossyScale.ToString("F3") + " parent=" + (colsRoot.parent != null ? colsRoot.parent.name : "-"));
            var p = colsRoot.parent;
            while (p != null) { sb.AppendLine("  ancestor " + p.name + " rot=" + p.rotation.eulerAngles.ToString("F2") + " scale=" + p.lossyScale.ToString("F3")); p = p.parent; }
        }
        var nef = all.FirstOrDefault(t => t.name == "NefTerminus");
        if (nef != null) sb.AppendLine("Nef root rot=" + nef.rotation.eulerAngles.ToString("F2") + " scale=" + nef.lossyScale.ToString("F3"));
        var groups = new Dictionary<string, List<BoxCollider>>();
        foreach (var bc in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string n = bc.name;
            string key = n.StartsWith("COL_") ? string.Join("_", n.Split('_').Take(2)) : "other:" + n;
            if (!groups.ContainsKey(key)) groups[key] = new List<BoxCollider>();
            groups[key].Add(bc);
        }
        foreach (var kv in groups.OrderBy(k => k.Key))
        {
            var b = kv.Value[0];
            sb.AppendLine(kv.Key + " x" + kv.Value.Count + " enabled=" + kv.Value.Count(c => c.enabled) + " e.g. " + b.name + " bounds " + b.bounds.min.ToString("F2") + ".." + b.bounds.max.ToString("F2") + " localRot=" + b.transform.localRotation.eulerAngles.ToString("F1") + " parent=" + (b.transform.parent != null ? b.transform.parent.name : "-"));
        }
        // Compare: for each COL box, is there visible geometry? Just union bounds of renderers vs colliders
        Bounds rb = new Bounds(); bool first = true;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.enabled) continue;
            if (first) { rb = r.bounds; first = false; } else rb.Encapsulate(r.bounds);
        }
        sb.AppendLine("visible renderer union " + rb.min.ToString("F2") + ".." + rb.max.ToString("F2"));
        Bounds cb = new Bounds(); first = true;
        foreach (var bc in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!bc.name.StartsWith("COL_")) continue;
            if (first) { cb = bc.bounds; first = false; } else cb.Encapsulate(bc.bounds);
        }
        sb.AppendLine("COL union " + cb.min.ToString("F2") + ".." + cb.max.ToString("F2"));
        File.WriteAllText("Library/VerticalSlice/probe-cols.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
