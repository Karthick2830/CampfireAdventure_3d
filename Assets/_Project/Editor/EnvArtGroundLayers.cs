#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Stops the ground flickering while the camera moves. Flat pieces that lie in the same plane (path joints and segments,
// earth and mud discs, pads, water, paper on boards) fight for the same pixels. This gives every overlapping piece its own
// height, a few millimetres apart:
//   1. paths: round joints go just under the main segments, side trails go underneath both;
//   2. everything else that still shares a plane is lifted in 1.4 mm steps, larger pieces at the bottom.
// Terrain slabs and hills are never moved. Safe to run again at any time (for example after re-running a day builder):
// pieces that are already apart are left alone.
public static class EnvArtGroundLayers
{
    const float Separation = 0.0012f;   // closer than this counts as sharing a plane
    const float Step = 0.0014f;         // how far a piece is lifted each time
    const float Window = 0.06f;         // neighbours this close are remembered so a lift never creates a new clash
    const float MinArea = 0.005f;       // overlaps smaller than this (m2) cannot be seen
    const float PathTop = 0.045f;       // height of the main path surface on flat ground

    class Piece { public MeshRenderer r; public int first, count; public float area, offset; public bool fix; public LODGroup lod; }
    class Overlap { public int a, b; public float area, lo = 999f, hi = -999f; }   // lo / hi: height of a minus height of b

    [MenuItem("Tools/Environment Art/Check Ground Flicker (no changes)")]
    public static string Check() { return Report(Scan(out var pieces), pieces); }

    [MenuItem("Tools/Environment Art/Fix Ground Flicker")]
    public static string Fix()
    {
        if (Application.isPlaying) return "ABORT playing";
        var scene = EditorSceneManager.GetActiveScene();
        var log = new StringBuilder();
        log.AppendLine("before: " + Report(Scan(out var pieces0), pieces0));
        int joints = LayerPaths(log);
        int lifted = 0;
        for (int pass = 0; pass < 4; pass++)
        {
            Physics.SyncTransforms();
            var overlaps = Scan(out var pieces);
            int moved = Resolve(overlaps, pieces);
            lifted += moved;
            if (moved == 0) break;
        }
        log.AppendLine("paths layered: " + joints + " pieces; other pieces lifted: " + lifted);
        var after = Scan(out var pieces1);
        log.AppendLine("after: " + Report(after, pieces1));
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return log.ToString();
    }

    // ---------- paths ----------
    static float TopAt(Transform t, float x, float z)     // height of the piece's top face plane above the point x,z
    {
        var mesh = t.GetComponent<MeshFilter>().sharedMesh; var up = t.up;
        var p = t.TransformPoint(new Vector3(0, mesh.bounds.max.y, 0));
        return p.y - (up.x * (x - p.x) + up.z * (z - p.z)) / Mathf.Max(0.2f, up.y);
    }

    static int LayerPaths(StringBuilder log)
    {
        int n = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var t = r.transform; var parent = t.parent; if (!parent) continue;
            var m = Regex.Match(t.name, @"^(Seg|Joint)_(\d+)$"); if (!m.Success) continue;
            bool side = parent.name.StartsWith("Blocked_") || parent.name.StartsWith("Branch_");
            if (!side && !parent.name.StartsWith("Path_")) continue;
            if (r.shadowCastingMode != ShadowCastingMode.Off) { r.shadowCastingMode = ShadowCastingMode.Off; EditorUtility.SetDirty(r); }   // flush with the ground
            bool joint = m.Groups[1].Value == "Joint"; int index = int.Parse(m.Groups[2].Value);
            if (!joint && !side) continue;                                                       // main segments are handled with everything else
            // how far below the main path surface this piece belongs
            float below = !side ? new[] { 0.0110f, 0.0073f, 0.0037f }[index % 3] : (joint ? new[] { 0.0255f, 0.0220f, 0.0185f }[index % 3] : 0.0147f);
            var p = t.position; float now = TopAt(t, p.x, p.z), reference = PathTop;
            if (side) { if (Mathf.Abs(now - PathTop) > 0.035f) continue; }                     // side trails are all on flat ground
            else
            {
                // follow the neighbouring segments, so joints on slopes stay on the slope
                float sum = 0; int count = 0;
                for (int k = index - 1; k <= index; k++) { var s = parent.Find("Seg_" + k.ToString("00")); if (s) { sum += TopAt(s, p.x, p.z); count++; } }
                if (count > 0) reference = sum / count; else if (Mathf.Abs(now - PathTop) > 0.02f) continue;
                if (Mathf.Abs(reference - PathTop) < 0.02f) reference = PathTop;                // flat ground
            }
            float want = reference - below;
            if (Mathf.Abs(want - now) < 0.0004f) continue;
            if (Mathf.Abs(want - now) > 0.02f) log.AppendLine("  moved " + parent.name + "/" + t.name + " from y " + p.y.ToString("0.000") + " to " + (p.y + want - now).ToString("0.000"));
            t.position = p + Vector3.up * (want - now); EditorUtility.SetDirty(t); n++;
        }
        return n;
    }

    // ---------- finding pieces that share a plane ----------
    static List<Overlap> Scan(out List<Piece> pieces)
    {
        const float Cell = 2f;
        pieces = new List<Piece>(); var tris = new List<Vector3>(); var owner = new List<int>();
        var cache = new Dictionary<Mesh, (Vector3[], int[])>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!r.enabled || !r.sharedMaterial) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
            var mesh = mf.sharedMesh; var mn = mesh.name;
            if (mn.StartsWith("M_Cover") || mn.StartsWith("Grass_") || mn.StartsWith("Tree") || mn.StartsWith("Bush") || mn.StartsWith("Rock") || mn.StartsWith("Fence") || r.name == "DayLabel" || mesh.vertexCount > 6000) continue;
            if (r.bounds.min.y > 14f) continue;
            bool skip = false; for (var a = r.transform.parent; a; a = a.parent) if (a.name.StartsWith("Bip001") || a.name == "GreyboxTestPlayer") skip = true;
            if (skip) continue;
            if (!cache.TryGetValue(mesh, out var data)) { data = (mesh.vertices, mesh.triangles); cache[mesh] = data; }
            var mat = r.transform.localToWorldMatrix; var v = data.Item1; var t = data.Item2; bool flip = mat.determinant < 0;
            var w = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = mat.MultiplyPoint3x4(v[i]);
            int start = owner.Count; float area = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 p0 = w[t[i]], p1 = w[t[i + 1]], p2 = w[t[i + 2]]; var nrm = Vector3.Cross(p1 - p0, p2 - p0); if (flip) nrm = -nrm; float len = nrm.magnitude;
                if (len < 1e-6f || nrm.y / len < 0.97f || len * 0.5f < 0.0008f || Mathf.Max(p0.y, p1.y, p2.y) > 13f) continue;
                tris.Add(p0); tris.Add(p1); tris.Add(p2); owner.Add(pieces.Count); area += len * 0.5f;
            }
            if (owner.Count == start) continue;
            var tf = r.transform;
            bool terrain = false; for (var a = tf.parent; a; a = a.parent) if ((a.name == "Terrain" && tf.parent.name != "Transitions") || a.name == "Hills") terrain = true;
            bool childParts = tf.childCount > 0 && tf.GetComponentsInChildren<Renderer>(true).Length > 1;
            bool prefabPart = PrefabUtility.IsPartOfPrefabInstance(tf.gameObject) && !PrefabUtility.IsOutermostPrefabInstanceRoot(tf.gameObject);
            var lod = r.GetComponentInParent<LODGroup>(true);
            pieces.Add(new Piece { r = r, first = start, count = owner.Count - start, area = area, fix = terrain || childParts || prefabPart || lod, lod = lod });
        }
        var grid = new Dictionary<long, List<int>>();
        for (int k = 0; k < owner.Count; k++)
        {
            Vector3 a = tris[k * 3], b = tris[k * 3 + 1], c = tris[k * 3 + 2];
            for (int x = Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x) / Cell); x <= Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / Cell); x++)
                for (int z = Mathf.FloorToInt(Mathf.Min(a.z, b.z, c.z) / Cell); z <= Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / Cell); z++)
                { long key = ((long)x << 32) ^ (uint)z; if (!grid.TryGetValue(key, out var l)) grid[key] = l = new List<int>(); l.Add(k); }
        }
        var found = new Dictionary<long, Overlap>();
        for (int o = 0; o < pieces.Count; o++)
        {
            var me = pieces[o]; if (me.area > 400f) continue;                       // the big slabs are found from the pieces lying on them
            float spacing = Mathf.Max(0.07f, Mathf.Sqrt(me.area / (me.area > 200f ? 3000f : 140f)));
            for (int k = me.first; k < me.first + me.count; k++)
            {
                Vector3 p0 = tris[k * 3], p1 = tris[k * 3 + 1], p2 = tris[k * 3 + 2];
                float ar = 0.5f * Vector3.Cross(p1 - p0, p2 - p0).magnitude; int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(2f * ar) / spacing), 1, 40);
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n - i; j++)
                    {
                        var q = p0 + (p1 - p0) * ((i + 0.34f) / n) + (p2 - p0) * ((j + 0.31f) / n);
                        long key = ((long)Mathf.FloorToInt(q.x / Cell) << 32) ^ (uint)Mathf.FloorToInt(q.z / Cell); if (!grid.TryGetValue(key, out var l)) continue;
                        foreach (var h in l)
                        {
                            int oo = owner[h]; if (oo == o) continue; Vector3 a0 = tris[h * 3], a1 = tris[h * 3 + 1], a2 = tris[h * 3 + 2];
                            float d = (a1.z - a2.z) * (a0.x - a2.x) + (a2.x - a1.x) * (a0.z - a2.z); if (d > -1e-9f && d < 1e-9f) continue;
                            float l0 = ((a1.z - a2.z) * (q.x - a2.x) + (a2.x - a1.x) * (q.z - a2.z)) / d; if (l0 < -0.001f) continue;
                            float l1 = ((a2.z - a0.z) * (q.x - a2.x) + (a0.x - a2.x) * (q.z - a2.z)) / d; if (l1 < -0.001f || l0 + l1 > 1.001f) continue;
                            float dy = q.y - (l0 * a0.y + l1 * a1.y + (1 - l0 - l1) * a2.y); if (Mathf.Abs(dy) > Window) continue;
                            int lo = Mathf.Min(o, oo), hi = Mathf.Max(o, oo); long pk = ((long)lo << 32) | (uint)hi;
                            if (!found.TryGetValue(pk, out var rec)) found[pk] = rec = new Overlap { a = lo, b = hi };
                            if (o != lo) dy = -dy;
                            rec.lo = Mathf.Min(rec.lo, dy); rec.hi = Mathf.Max(rec.hi, dy);
                            if (Mathf.Abs(dy) < Separation) rec.area += spacing * spacing * 0.5f;
                        }
                    }
            }
        }
        var list = new List<Overlap>();
        foreach (var o in found.Values)
        {
            Piece a = pieces[o.a], b = pieces[o.b];
            if (a.lod && a.lod == b.lod) continue;                                                        // only one level of detail is drawn
            if (a.r.sharedMaterial.renderQueue >= 2900 && b.r.sharedMaterial.renderQueue >= 2900) continue;   // see-through layers do not fight
            list.Add(o);
        }
        return list;
    }

    static bool Clash(Overlap o, float shift) { return o.hi - o.lo < 0.006f && o.hi + shift > -Separation && o.lo + shift < Separation; }

    static int Resolve(List<Overlap> overlaps, List<Piece> pieces)
    {
        var near = new List<Overlap>[pieces.Count]; var involved = new bool[pieces.Count];
        foreach (var o in overlaps)
        {
            (near[o.a] ?? (near[o.a] = new List<Overlap>())).Add(o); (near[o.b] ?? (near[o.b] = new List<Overlap>())).Add(o);
            if (o.area >= MinArea && Clash(o, 0f)) { involved[o.a] = true; involved[o.b] = true; }
        }
        var order = new List<int>(); for (int i = 0; i < pieces.Count; i++) order.Add(i);
        order.Sort((x, y) => pieces[x].fix != pieces[y].fix ? (pieces[x].fix ? -1 : 1) : (pieces[x].area != pieces[y].area ? pieces[y].area.CompareTo(pieces[x].area) : x.CompareTo(y)));
        var done = new bool[pieces.Count]; int moved = 0;
        foreach (var i in order)
        {
            var me = pieces[i]; done[i] = true;
            if (me.fix || !involved[i] || near[i] == null) continue;
            float offset = 0f;
            for (int k = 0; k < 40; k++)
            {
                offset = k * Step; bool free = true;
                foreach (var o in near[i])
                {
                    int other = o.a == i ? o.b : o.a; if (!done[other]) continue;
                    // o.lo / o.hi are a minus b; turn them into "me minus other"
                    float lo = o.a == i ? o.lo : -o.hi, hi = o.a == i ? o.hi : -o.lo, shift = offset - pieces[other].offset;
                    if (hi - lo < 0.006f && hi + shift > -Separation && lo + shift < Separation) { free = false; break; }
                }
                if (free) break;
            }
            if (offset <= 0f) continue;
            me.offset = offset; me.r.transform.position += Vector3.up * offset; EditorUtility.SetDirty(me.r.transform); moved++;
        }
        return moved;
    }

    static string Report(List<Overlap> overlaps, List<Piece> pieces)
    {
        int n = 0; float area = 0; var worst = new List<Overlap>();
        foreach (var o in overlaps) if (o.area >= MinArea && Clash(o, 0f)) { n++; area += o.area; worst.Add(o); }
        worst.Sort((x, y) => y.area.CompareTo(x.area));
        var s = new StringBuilder(n + " clashing pairs, about " + area.ToString("0") + " m2");
        for (int i = 0; i < worst.Count && i < 14; i++)
        {
            Piece a = pieces[worst[i].a], b = pieces[worst[i].b];
            s.Append("\n    " + worst[i].area.ToString("0.00") + " m2  " + Name(a.r.transform) + (a.fix ? " (fixed)" : "") + "  |  " + Name(b.r.transform) + (b.fix ? " (fixed)" : ""));
        }
        return s.ToString();
    }
    static string Name(Transform t) { return (t.parent ? t.parent.name + "/" : "") + t.name; }
}
#endif
