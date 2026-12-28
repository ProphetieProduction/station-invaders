
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VSProbe
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VerticalSlice.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var cols = Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        sb.AppendLine("colliders " + cols.Length);
        foreach (var c in cols.Where(c => !c.name.StartsWith("COL_")).OrderBy(c => c.name))
            sb.AppendLine("MESH " + c.name + " type=" + c.GetType().Name + " trig=" + c.isTrigger + " c=" + c.bounds.center.ToString("F2") + " s=" + c.bounds.size.ToString("F2") + " layer=" + c.gameObject.layer);
        // occupancy grid: for each (x,z) sample, surfaces found by rays
        sb.AppendLine("GRID: x from -12 to 13 step 0.5 ; z from -7 to 7 step 0.5 ; chars: '.' none, 'f' floor hit from above at y<0.3, digits = count of upward surfaces");
        for (float z = -7f; z <= 7.01f; z += 0.5f)
        {
            var line = new StringBuilder();
            for (float x = -12f; x <= 13.01f; x += 0.5f)
            {
                var hs = Physics.RaycastAll(new Vector3(x, 12.5f, z), Vector3.down, 13f, ~0, QueryTriggerInteraction.Ignore);
                int n = hs.Length;
                line.Append(n == 0 ? '.' : (char)('0' + Mathf.Min(n, 9)));
            }
            sb.AppendLine("z=" + z.ToString("F1") + " " + line.ToString());
        }
        // surfaces along the line z = 0.0 : list hit heights
        foreach (float z in new[] { 0f, 0.3f, -0.3f })
        {
            for (float x = 12f; x >= -6f; x -= 0.5f)
            {
                var hs = Physics.RaycastAll(new Vector3(x, 12.5f, z), Vector3.down, 13f, ~0, QueryTriggerInteraction.Ignore).OrderByDescending(h => h.point.y);
                sb.AppendLine("down x=" + x.ToString("F1") + " z=" + z.ToString("F1") + " : " + string.Join(" | ", hs.Select(h => h.collider.name + "@" + h.point.y.ToString("F2") + " n=" + h.normal.ToString("F1"))));
            }
        }
        Directory.CreateDirectory("Library/VerticalSlice");
        File.WriteAllText("Library/VerticalSlice/probe.txt", sb.ToString());
        Debug.Log("probe done");
    }
}

