#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Environment art (Phase 2 revision): re-picks the tree mix (smaller OccaSoftware + SimpleNaturePack), thins the forest slightly.
public static class EnvArtRetree
{
    static GameObject[] occaRound, occaWide, occaPine, snBroad, snConifer;

    static GameObject Load(string path) { return AssetDatabase.LoadAssetAtPath<GameObject>(path); }
    static T Pick<T>(T[] a, System.Random r) { return a[r.Next(a.Length)]; }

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

    static GameObject Choose(int zone, bool nearLocation, System.Random r, out float scaleBase, out bool unlit)
    {
        double d = r.NextDouble(); unlit = false; scaleBase = 0.85f;
        // near story locations: lean towards the cozy SimpleNature trees
        if (nearLocation && d < 0.5) { unlit = true; scaleBase = 1.5f; return r.NextDouble() < 0.75 ? Pick(snBroad, r) : Pick(snConifer, r); }
        d = r.NextDouble();
        switch (zone)
        {
            case 1:
                if (d < 0.40) return Pick(occaRound, r);
                if (d < 0.75) { unlit = true; scaleBase = 1.5f; return Pick(snBroad, r); }
                if (d < 0.88) { scaleBase = 0.75f; return Pick(occaPine, r); }
                unlit = true; scaleBase = 1.5f; return Pick(snConifer, r);
            case 2:
                if (d < 0.40) { scaleBase = 0.75f; return Pick(occaPine, r); }
                if (d < 0.65) return Pick(occaWide, r);
                if (d < 0.85) { unlit = true; scaleBase = 1.5f; return Pick(snConifer, r); }
                unlit = true; scaleBase = 1.5f; return Pick(snBroad, r);
            case 3:
            case 4:
                if (d < 0.5) { unlit = true; scaleBase = 1.5f; return Pick(snBroad, r); }
                if (d < 0.9) return Pick(occaRound, r);
                scaleBase = 0.75f; return Pick(occaPine, r);
            default:
                if (d < 0.6) { scaleBase = 0.75f; return Pick(occaPine, r); }
                if (d < 0.85) { unlit = true; scaleBase = 1.5f; return Pick(snConifer, r); }
                return Pick(occaWide, r);
        }
    }

    [MenuItem("Tools/Environment Art/Phase 2 Retree")]
    public static string Run()
    {
        string scenePath = EditorSceneManager.GetActiveScene().path;
        string backup = scenePath.Replace(".unity", "_PreRetree_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scenePath, backup);

        string d = EnvArtSetup.PrefabDir + "/";
        occaRound = new[] { Load(d + "Env_Tree_3.prefab"), Load(d + "Env_Tree_3.prefab"), Load(d + "Env_Tree_1.prefab"), Load(d + "Env_Tree_2.prefab"), Load(d + "Env_Tree_5.prefab"), Load(d + "Env_Tree_7.prefab") };
        occaWide = new[] { Load(d + "Env_Tree_4.prefab"), Load(d + "Env_Tree_6.prefab"), Load(d + "Env_Tree_8.prefab") };
        occaPine = new[] { Load(d + "Env_Pine_1.prefab"), Load(d + "Env_Pine_2.prefab"), Load(d + "Env_Pine_3.prefab"), Load(d + "Env_Pine_4.prefab"), Load(d + "Env_Pine_5.prefab") };
        snBroad = new[] { Load(d + "Env_SN_Tree_1.prefab"), Load(d + "Env_SN_Tree_3.prefab"), Load(d + "Env_SN_Tree_4.prefab") };
        snConifer = new[] { Load(d + "Env_SN_Tree_2.prefab"), Load(d + "Env_SN_Tree_5.prefab") };
        foreach (var arr in new[] { occaRound, occaWide, occaPine, snBroad, snConifer }) foreach (var g in arr) if (g == null) return "missing prefab";

        // brighten the OccaSoftware palette material a little for a cozier look
        var mat = AssetDatabase.LoadAssetAtPath<Material>(EnvArtSetup.MatDir + "/M_Env_Occa_Palette.mat");
        if (mat) { mat.SetColor("_BaseColor", new Color(1.12f, 1.18f, 1.0f)); EditorUtility.SetDirty(mat); }

        var rng = new System.Random(77);
        var old = new List<Transform>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if ((t.name.StartsWith("Env_Tree_") || t.name.StartsWith("Env_Pine_") || t.name.StartsWith("Env_SN_Tree_")) && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) old.Add(t);
        int placed = 0, removed = 0, sn1 = 0;
        foreach (var t in old)
        {
            var parent = t.parent; Vector3 pos = t.position; string tag = t.name.Substring(t.name.LastIndexOf('_') + 1);
            int zone = ZoneOf(parent);
            if ((zone == 1 || zone == 3 || zone == 4) && rng.NextDouble() < 0.0) { Object.DestroyImmediate(t.gameObject); removed++; continue; }
            bool near = parent.name == "Trees";
            float sb; bool unlit; var prefab = Choose(zone, near, rng, out sb, out unlit);
            Object.DestroyImmediate(t.gameObject);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = "Env_" + prefab.name.Replace("Env_", "") + "_" + tag;
            inst.transform.position = pos; inst.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
            float k = sb * (0.8f + (float)rng.NextDouble() * 0.5f);
            inst.transform.localScale = Vector3.one * k;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var cap = inst.AddComponent<CapsuleCollider>(); cap.radius = unlit ? 0.3f : 0.4f; cap.height = unlit ? 2.5f : 3.2f; cap.center = new Vector3(0, cap.height / 2f, 0);
            if (unlit) sn1++;
            placed++;
        }

        // landmark trees: smaller visual
        foreach (var nm in new[] { "Landmark_GreatTree", "Landmark_LargeTree" })
        {
            var root = GameObject.Find(nm); if (root == null) continue;
            var v = root.transform.Find("Visual_Occa_Tree"); if (v) v.localScale = Vector3.one * 1.25f;
        }

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "retreed=" + placed + " (SimpleNature " + sn1 + ") removed=" + removed + " backup=" + backup;
    }
}
#endif
