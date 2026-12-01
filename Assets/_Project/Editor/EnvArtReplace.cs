#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Environment art replacement (Phase 2): swaps greybox trees, bushes, rocks and the two landmark trees for prefab instances.
public static class EnvArtReplace
{
    static Transform terrainRoot, hillsRoot;
    static GameObject[] trees, pines, bushes, rocks;

    static GameObject[] Load(string prefix, int n)
    {
        var l = new List<GameObject>();
        for (int i = 1; i <= n; i++) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(EnvArtSetup.PrefabDir + "/" + prefix + i + ".prefab"); if (g) l.Add(g); }
        return l.ToArray();
    }

    static float GroundY(float x, float z)
    {
        float best = 0f;
        foreach (var h in Physics.RaycastAll(new Vector3(x, 400f, z), Vector3.down, 800f))
            if (h.collider.transform.IsChildOf(terrainRoot) || h.collider.transform.IsChildOf(hillsRoot)) best = Mathf.Max(best, h.point.y);
        return best;
    }

    static int ZoneOf(Transform t)
    {
        for (var p = t; p != null; p = p.parent)
        {
            string n = p.name;
            if (n.StartsWith("Forest_Inner")) return 5;
            if (n.StartsWith("Forest_Ch")) return n[9] - '0';
            if (n.StartsWith("Chapter_0")) return n[9] - '0';
        }
        return 1;
    }

    static GameObject PickTree(int zone, System.Random r)
    {
        double d = r.NextDouble();
        int[] roundIdx = { 3, 3, 1, 2, 5, 7 }; int[] wideIdx = { 4, 6, 8 };
        switch (zone)
        {
            case 1: return d < 0.7 ? trees[roundIdx[r.Next(roundIdx.Length)] - 1] : pines[r.Next(2)];
            case 2: return d < 0.55 ? pines[r.Next(pines.Length)] : trees[wideIdx[r.Next(wideIdx.Length)] - 1];
            case 3: return trees[roundIdx[r.Next(roundIdx.Length)] - 1];
            case 4: return d < 0.85 ? trees[roundIdx[r.Next(roundIdx.Length)] - 1] : pines[r.Next(pines.Length)];
            default: return d < 0.75 ? pines[r.Next(pines.Length)] : trees[wideIdx[r.Next(2)] - 1];
        }
    }

    static GameObject Place(GameObject prefab, Transform parent, string name, Vector3 pos, float yaw, float scale)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name; go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = Vector3.one * scale;
        return go;
    }

    [MenuItem("Tools/Environment Art/Phase 2 Replace Trees Bushes Rocks")]
    public static string Run()
    {
        string scenePath = EditorSceneManager.GetActiveScene().path;
        string backup = scenePath.Replace(".unity", "_PrePhase2_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scenePath, backup);

        terrainRoot = GameObject.Find("Environment/Terrain").transform; hillsRoot = GameObject.Find("Environment/Hills").transform;
        trees = Load("Env_Tree_", 8); pines = Load("Env_Pine_", 5); bushes = Load("Env_Bush_", 8);
        var rl = new List<GameObject>(); rl.AddRange(Load("Env_Rock_Hard_", 6)); rl.AddRange(Load("Env_Rock_Soft_", 6)); rocks = rl.ToArray();
        if (trees.Length == 0 || pines.Length == 0 || bushes.Length == 0 || rocks.Length == 0) return "missing variants";
        Physics.SyncTransforms();
        var rng = new System.Random(2024);
        int nTrees = 0, nBush = 0, nRock = 0;

        // 1) trees: Trunk_i + Canopy_i (+ CanopyTop_i)
        var trunks = new List<Transform>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (Regex.IsMatch(t.name, @"^Trunk_\d+$")) trunks.Add(t);
        foreach (var tr in trunks)
        {
            var parent = tr.parent; string idx = tr.name.Substring(6);
            float s = Mathf.Max(0.6f, tr.lossyScale.x / 0.6f);
            Vector3 p = tr.position; float gy = GroundY(p.x, p.z);
            var prefab = PickTree(ZoneOf(parent), rng);
            bool pine = prefab.name.Contains("Pine");
            float k = (pine ? 0.8f : 0.85f) * s * (0.92f + (float)rng.NextDouble() * 0.16f);
            var inst = Place(prefab, parent, "Env_" + prefab.name.Replace("Env_", "") + "_" + idx, new Vector3(p.x, gy, p.z), (float)rng.NextDouble() * 360f, k);
            var mc = inst.GetComponent<MeshCollider>(); if (mc) mc.enabled = false;
            var cap = inst.AddComponent<CapsuleCollider>(); cap.radius = 0.35f; cap.height = 3.2f; cap.center = new Vector3(0, 1.6f, 0);
            Object.DestroyImmediate(tr.gameObject);
            var c1 = parent.Find("Canopy_" + idx); if (c1) Object.DestroyImmediate(c1.gameObject);
            var c2 = parent.Find("CanopyTop_" + idx); if (c2) Object.DestroyImmediate(c2.gameObject);
            nTrees++;
        }

        // 2) landmark trees: keep the root GameObject, hide greybox children, add a scaled prefab visual
        foreach (var nm in new[] { "Landmark_GreatTree", "Landmark_LargeTree" })
        {
            var root = GameObject.Find(nm); if (root == null) continue;
            foreach (Transform c in root.transform) c.gameObject.SetActive(false);
            var inst = Place(trees[3], root.transform, "Visual_Occa_Tree", root.transform.position, 20f, 2.1f);
            var mc = inst.GetComponent<MeshCollider>(); if (mc) mc.enabled = false;
            var cap = inst.AddComponent<CapsuleCollider>(); cap.radius = 0.45f; cap.height = 3.2f; cap.center = new Vector3(0, 1.6f, 0);
            nTrees++;
        }

        // 3) bushes
        var bl = new List<Transform>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (Regex.IsMatch(t.name, @"^Bush_\d+$")) bl.Add(t);
        foreach (var b in bl)
        {
            var parent = b.parent; Vector3 p = b.position; float gy = GroundY(p.x, p.z);
            float w = Mathf.Max(b.lossyScale.x, b.lossyScale.z);
            var prefab = bushes[rng.Next(bushes.Length)];
            Place(prefab, parent, "Env_" + prefab.name.Replace("Env_", "") + "_" + b.name.Substring(5), new Vector3(p.x, gy, p.z), (float)rng.NextDouble() * 360f, Mathf.Clamp(w / 1.4f, 1.0f, 2.8f));
            Object.DestroyImmediate(b.gameObject); nBush++;
        }

        // 4) rocks (scatter rocks, bank rocks, cluster rocks, stream boulders, lookout rock)
        var rl2 = new List<Transform>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (Regex.IsMatch(t.name, @"^(Rock|BankRock|Bank_Rock)_\d+$") || t.name.StartsWith("Stream_Rock") || t.name.StartsWith("Stream_Boulder") || t.name == "Lookout_Rock")
                if (t.GetComponent<MeshFilter>() != null) rl2.Add(t);
        foreach (var rk in rl2)
        {
            var parent = rk.parent; Vector3 p = rk.position; float gy = GroundY(p.x, p.z);
            float w = Mathf.Max(rk.lossyScale.x, rk.lossyScale.z);
            var prefab = rocks[rng.Next(rocks.Length)];
            Place(prefab, parent, "Env_" + prefab.name.Replace("Env_", "") + "_" + rk.name, new Vector3(p.x, gy - 0.05f, p.z), (float)rng.NextDouble() * 360f, Mathf.Clamp(w / 1.1f, 0.8f, 5f) * (0.9f + (float)rng.NextDouble() * 0.2f));
            Object.DestroyImmediate(rk.gameObject); nRock++;
        }

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "replaced trees=" + nTrees + " bushes=" + nBush + " rocks=" + nRock + " backup=" + backup;
    }
}
#endif
