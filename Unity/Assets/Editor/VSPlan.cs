
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StationInvaders.Chemistry;

public static class VSPlan
{
    const float Ride = 0.024f;
    const float Radius = 0.02f;
    static List<Vector3> pts = new List<Vector3>();
    static List<Vector3> nrm = new List<Vector3>();
    static Dictionary<long, List<int>> hash = new Dictionary<long, List<int>>();
    const float Cell = 0.08f;

    static long Key(int x, int y, int z) { return ((long)(x + 1000)) * 4000000L + ((long)(y + 1000)) * 2000L + (z + 1000); }
    static void Add(Vector3 p, Vector3 n)
    {
        int cx = Mathf.FloorToInt(p.x / Cell), cy = Mathf.FloorToInt(p.y / Cell), cz = Mathf.FloorToInt(p.z / Cell);
        for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) for (int dz = -1; dz <= 1; dz++)
        {
            List<int> l;
            if (hash.TryGetValue(Key(cx + dx, cy + dy, cz + dz), out l))
                foreach (int i in l) if ((pts[i] - p).sqrMagnitude < 0.03f * 0.03f && Vector3.Dot(nrm[i], n) > 0.9f) return;
        }
        int idx = pts.Count; pts.Add(p); nrm.Add(n);
        long k = Key(cx, cy, cz); List<int> ll;
        if (!hash.TryGetValue(k, out ll)) { ll = new List<int>(); hash[k] = ll; }
        ll.Add(idx);
    }
    static List<int> Near(Vector3 p, float r)
    {
        var res = new List<int>();
        int cx = Mathf.FloorToInt(p.x / Cell), cy = Mathf.FloorToInt(p.y / Cell), cz = Mathf.FloorToInt(p.z / Cell);
        int R = Mathf.CeilToInt(r / Cell) + 1;
        for (int dx = -R; dx <= R; dx++) for (int dy = -R; dy <= R; dy++) for (int dz = -R; dz <= R; dz++)
        {
            List<int> l;
            if (hash.TryGetValue(Key(cx + dx, cy + dy, cz + dz), out l))
                foreach (int i in l) if ((pts[i] - p).sqrMagnitude <= r * r) res.Add(i);
        }
        return res;
    }

    static bool Clear(Vector3 p, Collider surface)
    {
        var ov = Physics.OverlapSphere(p, Radius, ~0, QueryTriggerInteraction.Ignore);
        foreach (var c in ov) if (c != surface) return false;
        return true;
    }

    static void Sample(Collider col, Vector3 c, Vector3 half, Vector3 dir)
    {
        // march from outside
        float ext = Mathf.Abs(dir.x) * half.x + Mathf.Abs(dir.y) * half.y + Mathf.Abs(dir.z) * half.z;
        Vector3 o = c - dir * (ext + 0.05f);
        RaycastHit h;
        if (col.Raycast(new Ray(o, dir), out h, ext * 2f + 0.1f))
        {
            Vector3 p = h.point + h.normal * Ride;
            if (Clear(p, col)) Add(p, h.normal);
        }
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VerticalSlice.unity", OpenSceneMode.Single);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var cols = Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => !c.isTrigger).ToArray();
        float step = 0.05f;
        var dirs = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (var col in cols)
        {
            Bounds b = col.bounds;
            Vector3 mn = b.min - Vector3.one * 0.01f, mx = b.max + Vector3.one * 0.01f;
            for (int a = 0; a < 6; a++)
            {
                Vector3 d = dirs[a];
                // axes perpendicular
                int ax = Mathf.Abs(d.x) > 0.5f ? 0 : Mathf.Abs(d.y) > 0.5f ? 1 : 2;
                int u = (ax + 1) % 3, v = (ax + 2) % 3;
                for (float su = mn[u]; su <= mx[u]; su += step)
                for (float sv = mn[v]; sv <= mx[v]; sv += step)
                {
                    Vector3 c = Vector3.zero; c[u] = su; c[v] = sv; c[ax] = b.center[ax];
                    Vector3 half = b.extents + Vector3.one * 0.01f;
                    Sample(col, c, half, d);
                }
            }
        }
        sb.AppendLine("samples " + pts.Count);

        var glue = GameObject.Find("Glue_Player");
        var node = Object.FindFirstObjectByType<ElecNode>();
        Vector3 start = glue.transform.position;
        Vector3 goal = node.ContactPoint;
        int s = Nearest(start), g = Nearest(goal);
        sb.AppendLine("start " + start.ToString("F3") + " -> node " + pts[s].ToString("F3"));
        sb.AppendLine("goal " + goal.ToString("F3") + " -> node " + pts[g].ToString("F3") + " d=" + Vector3.Distance(goal, pts[g]).ToString("F3"));

        // also list samples within 0.08 of goal
        foreach (int i in Near(goal, 0.12f)) sb.AppendLine("  near goal " + pts[i].ToString("F3") + " n=" + nrm[i].ToString("F2") + " d=" + Vector3.Distance(goal, pts[i]).ToString("F3"));

        var path = AStar(s, g);
        sb.AppendLine("path nodes " + (path == null ? -1 : path.Count)); { var seen = new bool[pts.Count]; var q = new Queue<int>(); q.Enqueue(s); seen[s] = true; int cnt = 0; var bb = new Bounds(pts[s], Vector3.zero); float bestG = float.MaxValue; Vector3 bestP = Vector3.zero; while (q.Count > 0) { int cur = q.Dequeue(); cnt++; bb.Encapsulate(pts[cur]); float dg = Vector3.Distance(pts[cur], goal); if (dg < bestG) { bestG = dg; bestP = pts[cur]; } foreach (int j in Near(pts[cur], 0.15f)) { if (!seen[j] && Vector3.Angle(nrm[cur], nrm[j]) <= 100f) { seen[j] = true; q.Enqueue(j); } } } sb.AppendLine("flood " + cnt + " bounds " + bb.min.ToString("F2") + " .. " + bb.max.ToString("F2") + " closest to goal " + bestP.ToString("F2") + " d=" + bestG.ToString("F3")); }
        if (path != null)
        {
            var file = new StringBuilder();
            Vector3 last = pts[path[0]];
            file.AppendLine(last.x.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " " + last.y.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " " + last.z.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
            for (int k = 1; k < path.Count; k++)
            {
                Vector3 p = pts[path[k]];
                if (k == path.Count - 1 || Vector3.Distance(p, last) > 0.25f || Vector3.Dot(nrm[path[k]], nrm[path[k - 1]]) < 0.95f)
                {
                    sb.AppendLine("  " + p.ToString("F2") + " n=" + nrm[path[k]].ToString("F1"));
                    file.AppendLine(p.x.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " " + p.y.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " " + p.z.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
                    last = p;
                }
            }
            File.WriteAllText("Library/VerticalSlice/path-node.txt", file.ToString());
        }
                {
            var flow = Object.FindFirstObjectByType<StationInvaders.Integration.VerticalSliceFlow>();
            var recv = flow != null && flow.r12Door != null ? flow.r12Door.doorLock : null;
            Vector3 goal2 = recv != null ? recv.ContactPoint : (flow != null && flow.r12Lock != null ? flow.r12Lock.position : Vector3.zero);
            int s2 = Nearest(goal), g2 = Nearest(goal2);
            sb.AppendLine("LEG2 lock goal " + goal2.ToString("F3") + " -> node " + pts[g2].ToString("F3") + " d=" + Vector3.Distance(goal2, pts[g2]).ToString("F3") + " recv=" + (recv != null));
            foreach (int i in Near(goal2, 0.10f)) sb.AppendLine("  near lock " + pts[i].ToString("F3") + " n=" + nrm[i].ToString("F2") + " d=" + Vector3.Distance(goal2, pts[i]).ToString("F3"));
            var path2 = AStar(s2, g2);
sb.AppendLine("path2 nodes " + (path2 == null ? -1 : path2.Count)); { var seen = new bool[pts.Count]; var q = new Queue<int>(); q.Enqueue(g2); seen[g2] = true; int cnt = 0; while (q.Count > 0) { int cur = q.Dequeue(); cnt++; foreach (int j in Near(pts[cur], 0.15f)) { if (!seen[j] && Vector3.Angle(nrm[cur], nrm[j]) <= 100f) { seen[j] = true; q.Enqueue(j); } } } var isl = new List<int>(); for (int i = 0; i < pts.Count; i++) if (seen[i]) isl.Add(i); sb.AppendLine("island size " + cnt); float[] radii = new float[] { 0.5f, 1f, 2f, 3f, 4f, 6f, 8f }; foreach (float R in radii) { float best = float.MaxValue; int bi = -1, bj = -1; foreach (int i in isl) { foreach (int j in Near(pts[i], R)) { if (seen[j]) continue; float d = Vector3.Distance(pts[i], pts[j]); if (d < best) { best = d; bi = i; bj = j; } } } if (bi >= 0) { sb.AppendLine("gap R=" + R + " best " + best.ToString("F3") + " island " + pts[bi].ToString("F2") + " n=" + nrm[bi].ToString("F1") + " <-> main " + pts[bj].ToString("F2") + " n=" + nrm[bj].ToString("F1")); break; } }  { var pairs = new List<string>(); var cnts = new int[4]; float[] rr = new float[] { 0.15f, 0.25f, 0.4f, 0.6f }; var seenPair = new HashSet<long>(); foreach (int i in isl) { foreach (int j in Near(pts[i], 0.6f)) { if (seen[j]) continue; float d = Vector3.Distance(pts[i], pts[j]); Vector3 dir = (pts[j] - pts[i]).normalized; bool blocked = false; RaycastHit hh; if (Physics.Raycast(pts[i], dir, out hh, d, ~0, QueryTriggerInteraction.Ignore)) blocked = true; if (Physics.Raycast(pts[j], -dir, out hh, d, ~0, QueryTriggerInteraction.Ignore)) blocked = true; for (int k = 0; k < 4; k++) if (d <= rr[k] && !blocked) cnts[k]++; if (d <= 0.6f && !blocked) { long pk = ((long)Mathf.FloorToInt(pts[i].x * 4) + 500) * 1000000L + ((long)Mathf.FloorToInt(pts[i].y * 4) + 500) * 1000L + (Mathf.FloorToInt(pts[i].z * 4) + 500); if (seenPair.Add(pk)) pairs.Add("  link d=" + d.ToString("F3") + " island " + pts[i].ToString("F2") + " n=" + nrm[i].ToString("F1") + " <-> main " + pts[j].ToString("F2") + " n=" + nrm[j].ToString("F1")); } } } sb.AppendLine("unblocked links <=0.15/0.25/0.4/0.6: " + string.Join("/", cnts)); foreach (var pp in pairs.Take(60)) sb.AppendLine(pp); } }
            if (path2 != null)
            {
                var file = new StringBuilder();
                Vector3 last = pts[path2[0]];
                file.AppendLine(F(last));
                for (int k = 1; k < path2.Count; k++)
                {
                    Vector3 p = pts[path2[k]];
                    if (k == path2.Count - 1 || Vector3.Distance(p, last) > 0.25f || Vector3.Dot(nrm[path2[k]], nrm[path2[k - 1]]) < 0.95f)
                    {
                        sb.AppendLine("  " + p.ToString("F2") + " n=" + nrm[path2[k]].ToString("F1"));
                        file.AppendLine(F(p));
                        last = p;
                    }
                }
                File.WriteAllText("Library/VerticalSlice/path-lock.txt", file.ToString());
            }
        }
        File.WriteAllText("Library/VerticalSlice/plan.txt", sb.ToString());
        EditorApplication.Exit(0);
    }

    static string F(Vector3 p) { var ci = System.Globalization.CultureInfo.InvariantCulture; return p.x.ToString("F3", ci) + " " + p.y.ToString("F3", ci) + " " + p.z.ToString("F3", ci); }
    static int Nearest(Vector3 p)
    {
        int best = 0; float bd = float.MaxValue;
        for (int i = 0; i < pts.Count; i++) { float d = (pts[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
        return best;
    }

    static List<int> AStar(int s, int g)
    {
        int n = pts.Count;
        var gs = new float[n]; var prev = new int[n]; var closed = new bool[n];
        for (int i = 0; i < n; i++) { gs[i] = float.MaxValue; prev[i] = -1; }
        gs[s] = 0;
        var open = new SortedSet<long>();
        System.Func<int, long> key = i => { long f = (long)((gs[i] + Vector3.Distance(pts[i], pts[g])) * 10000f); return f * 10000000L + i; };
        var keys = new long[n];
        keys[s] = key(s); open.Add(keys[s]);
        var inOpen = new bool[n]; inOpen[s] = true;
        int iter = 0;
        while (open.Count > 0)
        {
            long kk = open.Min; open.Remove(kk);
            int cur = (int)(kk % 10000000L);
            if (closed[cur]) continue;
            closed[cur] = true;
            if (cur == g)
            {
                var path = new List<int>();
                for (int i = g; i != -1; i = prev[i]) path.Add(i);
                path.Reverse(); return path;
            }
            foreach (int j in Near(pts[cur], 0.15f))
            {
                if (closed[j] || j == cur) continue;
                float ang = Vector3.Angle(nrm[cur], nrm[j]);
                if (ang > 100f) continue;
                float ng = gs[cur] + Vector3.Distance(pts[cur], pts[j]) + ang * 0.0005f;
                if (ng < gs[j])
                {
                    if (inOpen[j]) open.Remove(keys[j]);
                    gs[j] = ng; prev[j] = cur; keys[j] = key(j); open.Add(keys[j]); inOpen[j] = true;
                }
            }
            iter++;
        }
        return null;
    }
}








