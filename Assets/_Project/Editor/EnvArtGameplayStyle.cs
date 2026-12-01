#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Environment art: matches the look of Gameplay.unity (same tree/bush/rock/grass prefabs + the project's own lit materials,
// warm golden-hour lighting, same post-processing volume). Source packs are not modified.
public static class EnvArtGameplayStyle
{
    const string NatureMats = "Assets/_Project/Art/Materials/Nature/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    static Transform terrainRoot, hillsRoot;

    static string Variant(string srcPath, string name, Material mat)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(srcPath);
        if (src == null) return "MISSING " + srcPath + "; ";
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) m[i] = mat; r.sharedMaterials = m; }
        PrefabUtility.SaveAsPrefabAsset(inst, Dir + name + ".prefab");
        Object.DestroyImmediate(inst);
        return "";
    }

    [MenuItem("Tools/Environment Art/GameplayStyle 1 Create Variants")]
    public static string CreateVariants()
    {
        var bvMat = AssetDatabase.LoadAssetAtPath<Material>(NatureMats + "Normal_fe3e_Lit.mat");
        var snMat = AssetDatabase.LoadAssetAtPath<Material>(NatureMats + "SimpleNaturePack_Texture_01_93ca_Lit.mat");
        if (bvMat == null || snMat == null) return "missing project nature materials";
        string e = "";
        string bv = "Assets/BrokenVector/LowPolyTreePack/Prefabs/Tree Type";
        foreach (var k in new[] { "1 03", "1 04", "2 03", "2 04", "2 05", "3 03", "4 03", "5 03" })
            e += Variant(bv + k + ".prefab", "Env_GP_BV_T" + k.Replace(" ", "_"), bvMat);
        string sn = "Assets/SimpleNaturePack/Prefabs/";
        foreach (var n in new[] { "Tree_01", "Tree_03", "Bush_01", "Bush_02", "Bush_03", "Rock_01", "Rock_02", "Rock_03", "Rock_04", "Rock_05",
                                  "Grass_01", "Grass_02", "Flowers_01", "Flowers_02", "Mushroom_01", "Stump_01" })
            e += Variant(sn + n + ".prefab", "Env_GP_SN_" + n, snMat);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        return "variants=" + Directory.GetFiles(Dir, "Env_GP_*.prefab").Length + " " + e;
    }

    [MenuItem("Tools/Environment Art/GameplayStyle 2 Lighting")]
    public static string ApplyLighting()
    {
        // sun
        var lightingRoot = GameObject.Find("Lighting");
        var sunGo = GameObject.Find("Sun_Directional_Warm");
        if (sunGo == null) { sunGo = new GameObject("Sun_Directional_Warm"); sunGo.transform.SetParent(lightingRoot.transform, false); sunGo.AddComponent<Light>(); }
        sunGo.transform.rotation = Quaternion.Euler(31, 118, 0);
        var l = sunGo.GetComponent<Light>(); l.type = LightType.Directional; l.color = new Color(1f, 0.68f, 0.42f); l.intensity = 3.1f; l.shadows = LightShadows.Soft;
        RenderSettings.sun = l;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.52f, 0.66f);
        RenderSettings.ambientEquatorColor = new Color(0.68f, 0.50f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.32f, 0.25f, 0.22f);
        RenderSettings.fog = false;
        // same post-processing profile as the gameplay scene
        var vg = GameObject.Find("Global_Volume");
        if (vg == null) { vg = new GameObject("Global_Volume"); vg.transform.SetParent(lightingRoot.transform, false); }
        var vol = vg.GetComponent<Volume>() ?? vg.AddComponent<Volume>();
        vol.isGlobal = true; vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Settings/Gameplay_VolumeProfile.asset");
        // cameras: post-processing on, warm background
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true;
            c.backgroundColor = new Color(0.62f, 0.46f, 0.42f);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return "lighting applied; volumeProfile=" + (vol.sharedProfile ? vol.sharedProfile.name : "none");
    }

    // ---------- replacement ----------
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
    static GameObject Load(string name) { return AssetDatabase.LoadAssetAtPath<GameObject>(Dir + name + ".prefab"); }
    static GameObject Place(GameObject prefab, Transform parent, string name, Vector3 pos, float yaw, float scale)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name; go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = Vector3.one * scale;
        return go;
    }
    static float NativeWidth(GameObject prefab)
    {
        var mf = prefab.GetComponentInChildren<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return 1f;
        var s = mf.sharedMesh.bounds.size; return Mathf.Max(0.3f, Mathf.Max(s.x, s.z));
    }

    [MenuItem("Tools/Environment Art/GameplayStyle 3 Replace Vegetation")]
    public static string ReplaceVegetation()
    {
        string scenePath = EditorSceneManager.GetActiveScene().path;
        string backup = scenePath.Replace(".unity", "_PreGameplayStyle_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scenePath, backup);
        terrainRoot = GameObject.Find("Environment/Terrain").transform; hillsRoot = GameObject.Find("Environment/Hills").transform;
        Physics.SyncTransforms();
        var rng = new System.Random(4242);

        // tree table: same set + frequencies as Gameplay.unity
        var names = new[] { "BV_T2_04", "BV_T2_03", "GRID", "BV_T4_03", "SN_Tree_01", "BV_T5_03", "BV_T3_03", "BV_T1_03", "BV_T2_05", "SN_Tree_03", "BV_T1_04" };
        var wts = new float[] { 29, 26, 24, 22, 20, 20, 18, 17, 15, 15, 10 };
        var prefabs = new GameObject[names.Length];
        for (int i = 0; i < names.Length; i++)
            prefabs[i] = names[i] == "GRID" ? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gridness Studios/Lite Farm Pack/Prefabs/Tree.prefab")
                        : Load(names[i].StartsWith("BV") ? "Env_GP_" + names[i].Replace("BV_", "BV_") : "Env_GP_" + names[i].Replace("SN_", "SN_"));
        for (int i = 0; i < prefabs.Length; i++) if (prefabs[i] == null) return "missing prefab " + names[i];

        var old = new List<Transform>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if ((t.name.StartsWith("Env_Tree_") || t.name.StartsWith("Env_Pine_") || t.name.StartsWith("Env_SN_Tree_") || t.name.StartsWith("Env_GPTree_"))
                && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) && !t.name.StartsWith("Visual")) old.Add(t);
        int nTrees = 0;
        foreach (var t in old)
        {
            var parent = t.parent; Vector3 pos = t.position; string tag = t.name.Substring(t.name.LastIndexOf('_') + 1);
            int zone = ZoneOf(parent);
            var w = (float[])wts.Clone();
            for (int i = 0; i < w.Length; i++)
            {
                bool bv = names[i].StartsWith("BV");
                if (zone == 3 || zone == 4) w[i] *= bv ? 0.6f : 1.8f;
                else if (zone == 2 || zone == 5) w[i] *= bv ? 1.4f : 0.6f;
            }
            float sum = 0; foreach (var x in w) sum += x; double pick = rng.NextDouble() * sum; int idx = 0;
            for (; idx < w.Length - 1; idx++) { pick -= w[idx]; if (pick <= 0) break; }
            var prefab = prefabs[idx];
            Object.DestroyImmediate(t.gameObject);
            var inst = Place(prefab, parent, "Env_GPTree_" + names[idx] + "_" + tag, pos, (float)rng.NextDouble() * 360f, 1.0f + (float)rng.NextDouble() * 0.35f);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var cap = inst.AddComponent<CapsuleCollider>(); cap.radius = 0.4f; cap.height = 3f; cap.center = new Vector3(0, 1.5f, 0);
            nTrees++;
        }
        // landmark trees: smaller conifer-free broad tree visual (keep root GameObject)
        foreach (var nm in new[] { "Landmark_GreatTree", "Landmark_LargeTree" })
        {
            var root = GameObject.Find(nm); if (root == null) continue;
            var v = root.transform.Find("Visual_Occa_Tree"); if (v) Object.DestroyImmediate(v.gameObject);
            var inst = Place(Load("Env_GP_SN_Tree_03"), root.transform, "Visual_Tree", root.transform.position, 20f, 2.6f);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var cap = inst.AddComponent<CapsuleCollider>(); cap.radius = 0.5f; cap.height = 3f; cap.center = new Vector3(0, 1.5f, 0);
        }

        // bushes -> SimpleNature bushes (scale 2.4-3.8 like the gameplay scene)
        var bushPrefabs = new[] { Load("Env_GP_SN_Bush_01"), Load("Env_GP_SN_Bush_02"), Load("Env_GP_SN_Bush_03") };
        var oldB = new List<Transform>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.StartsWith("Env_Bush_") && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) oldB.Add(t);
        int nBush = 0;
        foreach (var t in oldB)
        {
            var parent = t.parent; Vector3 pos = t.position; string tag = t.name.Substring(t.name.LastIndexOf('_') + 1);
            Object.DestroyImmediate(t.gameObject);
            var pf = bushPrefabs[rng.Next(3)];
            Place(pf, parent, "Env_GPBush_" + tag, pos, (float)rng.NextDouble() * 360f, 2.4f + (float)rng.NextDouble() * 1.4f);
            nBush++;
        }

        // rocks -> SimpleNature rocks, sized to the previous rock
        var rockPrefabs = new List<GameObject>(); foreach (var n in new[] { "Env_GP_SN_Rock_01", "Env_GP_SN_Rock_02", "Env_GP_SN_Rock_03", "Env_GP_SN_Rock_04", "Env_GP_SN_Rock_05" }) rockPrefabs.Add(Load(n));
        var oldR = new List<Transform>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.StartsWith("Env_Rock_") && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) oldR.Add(t);
        int nRock = 0;
        foreach (var t in oldR)
        {
            var parent = t.parent; Vector3 pos = t.position; float width = NativeWidth(t.gameObject) * t.lossyScale.x; string tag = t.name.Substring(5);
            var pf = rockPrefabs[rng.Next(rockPrefabs.Count)];
            Object.DestroyImmediate(t.gameObject);
            float k = Mathf.Clamp(width / NativeWidth(pf), 0.8f, 5f);
            Place(pf, parent, "Env_GPRock_" + tag, new Vector3(pos.x, pos.y, pos.z), (float)rng.NextDouble() * 360f, k);
            nRock++;
        }

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "trees=" + nTrees + " bushes=" + nBush + " rocks=" + nRock;
    }

    [MenuItem("Tools/Environment Art/GameplayStyle 4 Undergrowth")]
    public static string Undergrowth()
    {
        terrainRoot = GameObject.Find("Environment/Terrain").transform; hillsRoot = GameObject.Find("Environment/Hills").transform;
        var rng = new System.Random(99);
        var veg = GameObject.Find("Environment/Vegetation").transform;
        var old = veg.Find("Undergrowth"); if (old) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("Undergrowth").transform; root.SetParent(veg, false);
        var grass = new[] { Load("Env_GP_SN_Grass_01"), Load("Env_GP_SN_Grass_02") };
        var flowers = new[] { Load("Env_GP_SN_Flowers_01"), Load("Env_GP_SN_Flowers_02") };
        var misc = new[] { Load("Env_GP_SN_Mushroom_01"), Load("Env_GP_SN_Stump_01") };
        // path segment centres for avoidance and path-edge detail
        var segs = new List<Transform>();
        var pathsRoot = GameObject.Find("Environment/Ground/Paths").transform;
        foreach (Transform leg in pathsRoot) foreach (Transform s in leg) if (s.name.StartsWith("Seg_")) segs.Add(s);
        System.Func<Vector3, float> distPath = p => { float b = 999; foreach (var s in segs) { float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(s.position.x, s.position.z)) - s.localScale.x * 0.5f; if (d < b) b = d; } return b; };
        int count = 0;
        // 1) around every story location
        var wps = GameObject.Find("Waypoints").transform;
        foreach (Transform wp in wps)
        {
            for (int i = 0; i < 70; i++)
            {
                float a = (float)(rng.NextDouble() * 6.283), r = 5f + (float)rng.NextDouble() * 17f;
                var p = wp.position + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); p.y = GroundY(p.x, p.z);
                if (distPath(p) < 1.6f) continue;
                if (Physics.CheckSphere(p + Vector3.up * 0.7f, 0.5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    bool onlyGround = true;
                    foreach (var c in Physics.OverlapSphere(p + Vector3.up * 0.7f, 0.5f)) if (!(c.transform.IsChildOf(terrainRoot) || c.transform.IsChildOf(hillsRoot))) onlyGround = false;
                    if (!onlyGround) continue;
                }
                double d = rng.NextDouble();
                GameObject pf = d < 0.62 ? grass[rng.Next(2)] : (d < 0.9 ? flowers[rng.Next(2)] : misc[rng.Next(2)]);
                float s = pf == misc[1] ? 1.6f : 2.4f + (float)rng.NextDouble() * 1.5f;
                var go = Place(pf, root, "Undergrowth_" + (count++), p, (float)rng.NextDouble() * 360f, s);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }
        }
        // 2) soft detail along trail edges
        for (int i = 0; i < segs.Count; i += 2)
        {
            var s = segs[i]; var side = s.right * (((i / 2) % 2 == 0) ? 1f : -1f);
            var p = s.position + side * (s.localScale.x * 0.5f + 0.9f + (float)rng.NextDouble() * 2.2f); p.y = GroundY(p.x, p.z);
            if (distPath(p) < 0.7f) continue;
            var pf = rng.NextDouble() < 0.7 ? grass[rng.Next(2)] : flowers[rng.Next(2)];
            var go = Place(pf, root, "Undergrowth_" + (count++), p, (float)rng.NextDouble() * 360f, 2.4f + (float)rng.NextDouble() * 1.4f);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        }
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "undergrowth=" + count;
    }
}
#endif
