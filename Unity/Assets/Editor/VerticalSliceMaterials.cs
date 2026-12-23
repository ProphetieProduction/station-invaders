using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VerticalSliceMaterials
{
    public static void Dump()
    {
        var sb = new StringBuilder();
        EditorSceneManager.OpenScene("Assets/Scenes/VerticalSlice.unity", OpenSceneMode.Single);
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string path = r.name; var t = r.transform.parent; while (t != null) { path = t.name + "/" + path; t = t.parent; }
            if (!(path.Contains("Exterior") || r.name.Contains("Bay") || r.name.Contains("RF5") || r.name.Contains("Glass") || path.Contains("Astronaut") || path.Contains("Cleaner") || path.Contains("Pip"))) continue;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) { sb.AppendLine(path + " : NULL"); continue; }
                string tex = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null ? m.GetTexture("_BaseMap").name : "-";
                string col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F2") : "-";
                string em = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor").ToString("F2") : "-";
                sb.AppendLine(path + " : " + m.name + " shader=" + m.shader.name + " base=" + col + " tex=" + tex + " emis=" + em + " surf=" + (m.HasProperty("_Surface") ? m.GetFloat("_Surface").ToString() : "-") + " queue=" + m.renderQueue + " cull=" + (m.HasProperty("_Cull") ? m.GetFloat("_Cull").ToString() : "-"));
            }
        }
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r.name.StartsWith("SM_") || r.name.StartsWith("Zone") || r.name.StartsWith("Prop_") || r.name.StartsWith("Char_"))
                sb.AppendLine("R " + r.name + " c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2") + " enabled=" + r.enabled);
        }
        Directory.CreateDirectory("Library/VerticalSlice");
        File.WriteAllText(Path.GetFullPath("Library/VerticalSlice/materials.txt"), sb.ToString());
    }
}
