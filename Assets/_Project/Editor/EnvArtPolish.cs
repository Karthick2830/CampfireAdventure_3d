#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Environment art Phase 4: ground colours, clearing transitions, meadow detail, shadow/perf trimming.
public static class EnvArtPolish
{
    const string Dir = EnvArtSetup.PrefabDir + "/";
    static Transform terrainRoot, hillsRoot;
    static List<Transform> segs = new List<Transform>();

    static void Col(string name, float r, float g, float b)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Greybox/" + name + ".mat");
        if (m == null) return; m.SetColor("_BaseColor", new Color(r, g, b)); EditorUtility.SetDirty(m);
    }
    static float GroundY(float x, float z)
    {
        float best = 0f;
        foreach (var h in Physics.RaycastAll(new Vector3(x, 400f, z), Vector3.down, 800f))
            if (h.collider.transform.IsChildOf(terrainRoot) || h.collider.transform.IsChildOf(hillsRoot)) best = Mathf.Max(best, h.point.y);
        return best;
    }
    static float DistPath(Vector3 p)
    {
        float b = 999; foreach (var s in segs) { float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(s.position.x, s.position.z)) - s.localScale.x * 0.5f; if (d < b) b = d; }
        return b;
    }
    static bool Free(Vector3 p, float r)
    {
        foreach (var c in Physics.OverlapSphere(p + Vector3.up * 0.5f, r))
            if (!(c.transform.IsChildOf(terrainRoot) || c.transform.IsChildOf(hillsRoot))) return false;
        return true;
    }
    static GameObject Place(GameObject prefab, Transform parent, string name, Vector3 pos, float yaw, float scale)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name; go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = Vector3.one * scale;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    [MenuItem("Tools/Environment Art/Phase 4 Polish")]
    public static string Run()
    {
        string scenePath = EditorSceneManager.GetActiveScene().path;
        string backup = scenePath.Replace(".unity", "_PrePhase4_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scenePath, backup);
        terrainRoot = GameObject.Find("Environment/Terrain").transform; hillsRoot = GameObject.Find("Environment/Hills").transform;
        Physics.SyncTransforms();
        var rng = new System.Random(31337);

        // 1) ground colours: calmer, olive-leaning greens that sit with the warm light
        Col("GB_Ch1_Forest", 0.33f, 0.52f, 0.24f); Col("GB_Ch2_DenseForest", 0.22f, 0.40f, 0.22f);
        Col("GB_Ch3_Farmland", 0.45f, 0.60f, 0.26f); Col("GB_Ch4_Residential", 0.42f, 0.62f, 0.30f);
        Col("GB_InnerForest", 0.19f, 0.32f, 0.18f); Col("GB_Grass", 0.30f, 0.48f, 0.24f);
        Col("GB_Clearing_Ch1", 0.42f, 0.60f, 0.30f); Col("GB_Clearing_Ch2", 0.30f, 0.48f, 0.27f);
        Col("GB_Clearing_Ch3", 0.52f, 0.66f, 0.32f); Col("GB_Clearing_Ch4", 0.50f, 0.68f, 0.38f);
        Col("GB_Hill", 0.32f, 0.50f, 0.24f); Col("GB_HillDark", 0.17f, 0.30f, 0.17f);
        Col("GB_Path_Dirt", 0.58f, 0.42f, 0.26f); Col("GB_Road", 0.62f, 0.52f, 0.38f);
        AssetDatabase.SaveAssets();

        // 2) shadow trimming on small / flat things (big GPU win, invisible)
        int shadowOff = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            string n = r.name; var p = r.transform.parent; string pn = p ? p.name : "";
            bool small = n.StartsWith("Seg_") || n.StartsWith("Joint_") || n.StartsWith("Flow_") || n.StartsWith("Bend_") || n.StartsWith("Footprint") || n.StartsWith("Puddle")
                || n.EndsWith("_Slab") || n.StartsWith("Chapter") || n.StartsWith("Base_") || n.StartsWith("PlayArea") || pn == "Undergrowth" || n.StartsWith("Env_GPBush_") || n.StartsWith("Sleeper_")
                || n.StartsWith("Field_Soil") || n.StartsWith("Market_Square") || n.StartsWith("Front_Garden_Lawn") || n.StartsWith("Driveway") || n.StartsWith("Parking_Pad");
            if (small && r.shadowCastingMode != ShadowCastingMode.Off) { r.shadowCastingMode = ShadowCastingMode.Off; shadowOff++; }
        }
        // bush instances are prefab roots: switch off their renderers
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.StartsWith("Env_GPBush_") || t.name.StartsWith("Env_Flower")) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) if (r.shadowCastingMode != ShadowCastingMode.Off) { r.shadowCastingMode = ShadowCastingMode.Off; shadowOff++; }

        // 3) thin the heaviest decoration: flowers cost ~600 tris each
        int thinned = 0;
        var ug = GameObject.Find("Environment/Vegetation/Undergrowth");
        if (ug)
        {
            var kill = new List<GameObject>();
            foreach (Transform c in ug.transform)
            {
                var src = PrefabUtility.GetCorrespondingObjectFromSource(c.gameObject);
                if (src != null && src.name.Contains("Flowers") && rng.NextDouble() < 0.5) kill.Add(c.gameObject);
            }
            foreach (var g in kill) { Object.DestroyImmediate(g); thinned++; }
        }

        // path segment list for avoidance
        segs.Clear();
        foreach (Transform leg in GameObject.Find("Environment/Ground/Paths").transform) foreach (Transform s in leg) if (s.name.StartsWith("Seg_")) segs.Add(s);

        // 4) clearing transitions: soft ring of bushes + grass where open clearings meet the forest
        var veg = GameObject.Find("Environment/Vegetation").transform;
        var oldEdge = veg.Find("ClearingEdges"); if (oldEdge) Object.DestroyImmediate(oldEdge.gameObject);
        var edge = new GameObject("ClearingEdges").transform; edge.SetParent(veg, false);
        var bushes = new[] { AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "Env_GP_SN_Bush_01.prefab"), AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "Env_GP_SN_Bush_02.prefab"), AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "Env_GP_SN_Bush_03.prefab") };
        var grass = new[] { AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "Env_GP_SN_Grass_01.prefab"), AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "Env_GP_SN_Grass_02.prefab") };
        int nEdge = 0;
        foreach (Transform wp in GameObject.Find("Waypoints").transform)
        {
            for (int i = 0; i < 26; i++)
            {
                float a = (float)(rng.NextDouble() * 6.283), r = 14f + (float)rng.NextDouble() * 4.5f;
                var p = wp.position + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); p.y = GroundY(p.x, p.z);
                if (DistPath(p) < 3.2f || !Free(p, 1.0f)) continue;
                var pf = rng.NextDouble() < 0.45 ? bushes[rng.Next(3)] : grass[rng.Next(2)];
                bool isB = pf == bushes[0] || pf == bushes[1] || pf == bushes[2];
                Place(pf, edge, "Edge_" + (nEdge++), p, (float)rng.NextDouble() * 360f, isB ? 2.0f + (float)rng.NextDouble() * 1.2f : 2.6f + (float)rng.NextDouble() * 1.4f);
            }
        }

        // 5) meadow grass in the open chapters (ground detail so the grass doesn't read as flat colour)
        var meadow = veg.Find("MeadowGrass"); if (meadow) Object.DestroyImmediate(meadow.gameObject);
        var mg = new GameObject("MeadowGrass").transform; mg.SetParent(veg, false);
        var zones = new[] { (x0: 112f, x1: 168f, z0: -100f, z1: 190f, n: 220), (x0: -66f, x1: 195f, z0: -196f, z1: -108f, n: 260), (x0: -195f, x1: -75f, z0: -196f, z1: 90f, n: 160) };
        int nMeadow = 0;
        foreach (var z in zones)
        {
            int placed = 0;
            for (int a = 0; a < z.n * 8 && placed < z.n; a++)
            {
                float x = Mathf.Lerp(z.x0, z.x1, (float)rng.NextDouble()), zz = Mathf.Lerp(z.z0, z.z1, (float)rng.NextDouble());
                var p = new Vector3(x, 0, zz); p.y = GroundY(x, zz);
                if (DistPath(p) < 1.8f || !Free(p, 0.6f)) continue;
                Place(grass[rng.Next(2)], mg, "Meadow_" + (nMeadow++), p, (float)rng.NextDouble() * 360f, 2.4f + (float)rng.NextDouble() * 1.8f);
                placed++;
            }
        }

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "shadowOff=" + shadowOff + " flowersThinned=" + thinned + " clearingEdge=" + nEdge + " meadowGrass=" + nMeadow;
    }

    static Material TMat(string name, float r, float g, float b)
    {
        string path = "Assets/_Project/Art/Materials/Greybox/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", new Color(r, g, b)); m.SetFloat("_Smoothness", 0f); EditorUtility.SetDirty(m); return m;
    }

    [MenuItem("Tools/Environment Art/Phase 4 Ground Transitions")]
    public static string Transitions()
    {
        var terr = GameObject.Find("Environment/Terrain").transform;
        var old = terr.Find("Transitions"); if (old) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("Transitions").transform; root.SetParent(terr, false);
        // (name, x0, x1, z0, z1, colour) soft bands where two chapter ground colours meet
        var bands = new[] {
            ("Ch3_Inner", 104f, 116f, -105f, 95f, new Color(0.32f, 0.46f, 0.22f)),
            ("Ch1_Inner", -76f, -64f, -45f, 95f, new Color(0.26f, 0.42f, 0.21f)),
            ("Ch4A_Inner", 60f, 110f, -111f, -99f, new Color(0.30f, 0.47f, 0.24f)),
            ("Ch4B_Inner_E", 54f, 66f, -105f, -45f, new Color(0.30f, 0.47f, 0.24f)),
            ("Ch4B_Inner_N", -70f, 60f, -51f, -39f, new Color(0.30f, 0.47f, 0.24f)),
            ("Ch1_Ch4", -76f, -64f, -200f, -105f, new Color(0.375f, 0.57f, 0.27f)),
            ("Ch1_Ch2", -200f, -70f, 89f, 101f, new Color(0.275f, 0.46f, 0.23f)),
            ("Ch2_Ch3", 104f, 116f, 95f, 200f, new Color(0.335f, 0.50f, 0.24f)),
        };
        foreach (var b in bands)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = "Transition_" + b.Item1; go.transform.SetParent(root, false);
            go.transform.position = new Vector3((b.Item2 + b.Item3) / 2f, -0.48f, (b.Item4 + b.Item5) / 2f);
            go.transform.localScale = new Vector3(b.Item3 - b.Item2, 1f, b.Item5 - b.Item4);
            go.GetComponent<Renderer>().sharedMaterial = TMat("GB_Transition_" + b.Item1, b.Item6.r, b.Item6.g, b.Item6.b);
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "transition bands=" + bands.Length;
    }
}
#endif
