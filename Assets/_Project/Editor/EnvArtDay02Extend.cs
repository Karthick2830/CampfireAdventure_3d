#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Day 2 adjustment: widens the forgotten campsite and spreads its props so there is room to walk around and interact.
// Run once on top of EnvArtDay02.Build() (a marker object prevents running it twice).
public static class EnvArtDay02Extend
{
    const float KX = 1.38f, KZ = 1.25f;

    [MenuItem("Tools/Environment Art/Detail Day 2 Extend Space")]
    public static string Extend()
    {
        var day = GameObject.Find("Day_02_ForgottenCampsite").transform;
        var root = day.Find("Forgotten_Camp"); if (root == null) return "build Day 2 first";
        if (root.Find("Extended_Marker") != null) return "already extended";
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay02Extend_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var wp = GameObject.Find("WP_Day_02_ForgottenCampsite"); var C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        var terr = GameObject.Find("Environment/Terrain").transform; var hills = GameObject.Find("Environment/Hills").transform;
        Physics.SyncTransforms();
        System.Func<float, float, float> ground = (x, z) => { float best = 0; foreach (var h in Physics.RaycastAll(new Vector3(x, 400, z), Vector3.down, 800)) if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y); return best; };
        // new position of a point: pushed away from the trail side so the clearing opens up
        System.Func<Vector3, Vector3> S = p => new Vector3(C.x + 3f + (p.x - C.x - 3f) * KX, p.y, C.z + 0.6f + (p.z - C.z + 0.5f) * KZ);
        System.Action<List<Transform>, Vector3> shift = (items, anchor) =>
        {
            var to = S(anchor); var d = new Vector3(to.x - anchor.x, 0, to.z - anchor.z);
            float rise = ground(to.x, to.z) - ground(anchor.x, anchor.z);
            foreach (var t in items) t.position += d + Vector3.up * rise;
        };
        System.Func<Transform, List<Transform>> kids = g => { var l = new List<Transform>(); foreach (Transform c in g) l.Add(c); return l; };

        int moved = 0;
        foreach (var child in kids(root))
        {
            string n = child.name;
            if (n == "Old_Pad" || n == "Old_Worn_Spur")
            {
                var to = S(child.position); child.position = to; var s = child.localScale; child.localScale = new Vector3(s.x * KX, s.y, s.z * KZ); moved++;
            }
            else if (n == "Cold_Fire_Pit" || n == "Tent_Remains")
            {
                var list = kids(child); var centre = Vector3.zero; foreach (var t in list) centre += t.position; centre /= Mathf.Max(1, list.Count);
                if (n == "Cold_Fire_Pit") { var ash = child.Find("Ash"); if (ash) centre = ash.position; }
                shift(list, centre); moved += list.Count;
            }
            else if (n == "Fallen_Logs")
            {
                var groups = new Dictionary<string, List<Transform>>();
                foreach (var t in kids(child)) { string key = t.name.Replace("_End", "").Replace("_Stub", ""); if (!groups.ContainsKey(key)) groups[key] = new List<Transform>(); groups[key].Add(t); }
                foreach (var g in groups) { if (g.Key.Contains("Trailside")) continue; Transform main = g.Value.Find(t => t.name == g.Key); shift(g.Value, main ? main.position : g.Value[0].position); moved += g.Value.Count; }
            }
            else if (n == "Broken_Fence")
            {
                foreach (var t in kids(child)) { shift(new List<Transform> { t }, t.position); t.localScale = new Vector3(t.localScale.x * 1.3f, t.localScale.y, t.localScale.z); moved++; }
            }
            else if (n == "Overgrowth")
            {
                foreach (var t in kids(child)) { if (t.position.x - C.x < 1.5f) continue; shift(new List<Transform> { t }, t.position); moved++; }
            }
            else if (n == "Narrow_Trail_Trees") continue;
            else { shift(new List<Transform> { child }, child.position); moved++; }
        }
        var marker = day.Find("Storage_Box_Lid_Interactable"); var box = root.Find("Storage_Box");
        if (marker && box) marker.position = new Vector3(box.position.x, marker.position.y, box.position.z);

        // extra weeds around the new, wider rim
        var rng = new System.Random(2020); var grow = root.Find("Overgrowth");
        var tuft = AssetDatabase.LoadAssetAtPath<GameObject>(EnvArtSetup.PrefabDir + "/Env_Cover_GrassTuft.prefab"); var tall = AssetDatabase.LoadAssetAtPath<GameObject>(EnvArtSetup.PrefabDir + "/Env_Cover_TallGrass.prefab");
        float cx = 3f + 7f * KX, cz = 0.6f, rx = 9.2f * KX, rz = 11f * KZ;

        // clear trees, bushes, rocks and grass that now fall inside the clearing
        int cleared = 0; var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks" || p.name == "Narrow_Trail_Trees") veg = true;
            if (!veg || !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
            float x = t.position.x - C.x, z = t.position.z - C.z; if (Mathf.Abs(x - cx) > 28 || Mathf.Abs(z - cz) > 28) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.StartsWith("Trail_Tree"); float m = tree ? 3f : -0.3f;
            if (((x - cx) * (x - cx)) / ((rx + m) * (rx + m)) + ((z - cz) * (z - cz)) / ((rz + m) * (rz + m)) < 1f) victims.Add(t.gameObject);
        }
        foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        for (int i = 0; i < 90; i++)
        {
            float a = (float)(rng.NextDouble() * 6.283), d = 0.93f + (float)rng.NextDouble() * 0.22f; float x = cx + Mathf.Cos(a) * rx * d, z = cz + Mathf.Sin(a) * rz * d; if (x < 2.6f) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(i % 3 == 0 ? tall : tuft, grow); go.name = "Rim_Weed_" + i;
            go.transform.position = new Vector3(C.x + x, ground(C.x + x, C.z + z), C.z + z); go.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0); go.transform.localScale = Vector3.one * (0.8f + (float)rng.NextDouble() * 0.9f);
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        }
        new GameObject("Extended_Marker").transform.SetParent(root, false);
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "moved=" + moved + " cleared=" + cleared + " clearing " + (rx * 2f).ToString("0.0") + " x " + (rz * 2f).ToString("0.0") + " m";
    }
}
#endif
