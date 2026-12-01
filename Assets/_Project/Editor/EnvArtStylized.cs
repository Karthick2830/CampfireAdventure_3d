#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Stylised river, separate pond/puddle water, richer trail detail (ruts, worn centre, wet rim, set-in stones) and many more puddles.
public static class EnvArtStylized
{
    const string MatDir = "Assets/_Project/Art/Materials/Greybox/";
    const string TexDir = "Assets/_Project/Art/Textures/Environment";
    const string PfbDir = EnvArtSetup.PrefabDir + "/";

    static Material Get(string name, Shader sh)
    {
        string p = MatDir + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } else m.shader = sh; return m;
    }

    [MenuItem("Tools/Environment Art/Stylized Water And Trails")]
    public static string Apply()
    {
        string scenePath = EditorSceneManager.GetActiveScene().path;
        string backup = scenePath.Replace(".unity", "_PreStylized_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scenePath, backup);
        var riverSh = Shader.Find("EnvArt/StylizedRiver"); var stillSh = Shader.Find("EnvArt/StillWater");
        if (riverSh == null || stillSh == null) return "shader not found";
        var foam = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_Water_Foam.png");

        // ---- materials ----
        var river = Get("GB_Water", riverSh); river.SetTexture("_FoamMap", foam); river.SetFloat("_Mode", 0);
        var bend = Get("GB_Water_Bend", riverSh); bend.CopyPropertiesFromMaterial(river); bend.SetFloat("_Mode", 2);
        var pond = Get("GB_Water_Pond", stillSh); pond.SetFloat("_Mode", 0); pond.SetFloat("_EdgeNoise", 0.16f); pond.SetFloat("_ShoreWidth", 0.32f);
        var puddle = Get("GB_Water_Puddle", stillSh); puddle.SetFloat("_Mode", 1); puddle.SetFloat("_EdgeNoise", 0.22f); puddle.SetFloat("_ShoreWidth", 0.45f);
        puddle.SetColor("_ShallowColor", new Color(0.55f, 0.62f, 0.66f)); puddle.SetColor("_DeepColor", new Color(0.20f, 0.30f, 0.40f));
        foreach (var m in new[] { river, bend, pond, puddle }) EditorUtility.SetDirty(m);
        // trail look
        var road = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "GB_Road.mat"); var dirt = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "GB_Path_Dirt.mat");
        foreach (var n in new[] { "GB_Road", "GB_Road_Joint" }) { var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat"); if (m) { m.SetFloat("_RutAmount", 0.7f); m.SetFloat("_WornAmount", 0.7f); m.SetFloat("_RimWet", 0.75f); EditorUtility.SetDirty(m); } }
        foreach (var n in new[] { "GB_Path_Dirt", "GB_Path_Dirt_Joint" }) { var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat"); if (m) { m.SetFloat("_RutAmount", 0.32f); m.SetFloat("_WornAmount", 0.55f); m.SetFloat("_RimWet", 0.7f); EditorUtility.SetDirty(m); } }
        AssetDatabase.SaveAssets();

        // ---- existing puddles use the puddle shader; randomise their shapes ----
        var rng = new System.Random(909);
        int oldPud = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.StartsWith("Puddle_") && t.GetComponent<MeshRenderer>() != null)
            {
                var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = puddle; r.shadowCastingMode = ShadowCastingMode.Off;
                float a = 1.8f + (float)rng.NextDouble() * 2.4f, b = a * (0.55f + (float)rng.NextDouble() * 0.4f);
                t.localScale = new Vector3(a, t.localScale.y, b); t.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0); oldPud++;
            }

        // ---- terrain helpers ----
        var terr = GameObject.Find("Environment/Terrain").transform; var hills = GameObject.Find("Environment/Hills").transform; var pathsRoot = GameObject.Find("Environment/Ground/Paths").transform;
        Physics.SyncTransforms();
        System.Func<float, float, float> groundY = (x, z) => { float best = 0; foreach (var h in Physics.RaycastAll(new Vector3(x, 400, z), Vector3.down, 800f)) if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y); return best; };
        System.Func<Vector3, float, bool> free = (p, rad) => { foreach (var c in Physics.OverlapSphere(p + Vector3.up * 0.3f, rad)) { var tr = c.transform; if (tr.IsChildOf(terr) || tr.IsChildOf(hills) || tr.IsChildOf(pathsRoot)) continue; return false; } return true; };

        // ---- many more puddles along the countryside / rainy chapter trails ----
        var veg = GameObject.Find("Environment/Vegetation").transform;
        foreach (var n in new[] { "Puddles", "PathStones" }) { var o = veg.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        var pg = new GameObject("Puddles").transform; pg.SetParent(veg, false);
        var sg = new GameObject("PathStones").transform; sg.SetParent(veg, false);
        int nPud = 0;
        foreach (Transform leg in pathsRoot)
        {
            bool wet = leg.name.Contains("D15_") || leg.name.Contains("D16_") || leg.name.Contains("D17_") || leg.name.Contains("D18_") || leg.name.Contains("D19_");
            float chance = wet ? 0.5f : 0.07f;
            foreach (Transform s in leg)
            {
                if (!s.name.StartsWith("Seg_")) continue;
                if (rng.NextDouble() > chance) continue;
                float w = s.localScale.x;
                bool onPath = rng.NextDouble() < 0.72;
                Vector3 pos; float y;
                if (onPath) { pos = s.position + s.right * ((float)(rng.NextDouble() - 0.5) * w * 0.7f) + s.forward * ((float)(rng.NextDouble() - 0.5) * 3.2f); y = s.position.y + s.localScale.y * 0.5f + 0.012f; }
                else { float side = rng.NextDouble() < 0.5 ? -1f : 1f; pos = s.position + s.right * side * (w * 0.5f + 0.8f + (float)rng.NextDouble() * 2.2f) + s.forward * ((float)(rng.NextDouble() - 0.5) * 3.2f); y = groundY(pos.x, pos.z) + 0.03f; if (!free(pos, 0.8f)) continue; }
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name = "Puddle_x" + nPud++; go.transform.SetParent(pg, false);
                float a = (onPath ? 1.2f : 1.0f) + (float)rng.NextDouble() * (onPath ? 3.0f : 2.4f), b = a * (0.5f + (float)rng.NextDouble() * 0.45f);
                go.transform.position = new Vector3(pos.x, y, pos.z); go.transform.rotation = Quaternion.Euler(0, s.eulerAngles.y + ((float)rng.NextDouble() - 0.5f) * 50f, 0);
                go.transform.localScale = new Vector3(a, 0.01f, b);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                var rr = go.GetComponent<MeshRenderer>(); rr.sharedMaterial = puddle; rr.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }
        }

        // ---- larger stones set into the trail edges ----
        var stones = new List<GameObject>();
        for (int i = 1; i <= 5; i++) stones.Add(AssetDatabase.LoadAssetAtPath<GameObject>(PfbDir + "Env_GP_SN_Rock_0" + i + ".prefab"));
        for (int i = 1; i <= 6; i++) { stones.Add(AssetDatabase.LoadAssetAtPath<GameObject>(PfbDir + "Env_Rock_Soft_" + i + ".prefab")); stones.Add(AssetDatabase.LoadAssetAtPath<GameObject>(PfbDir + "Env_Rock_Hard_" + i + ".prefab")); }
        int nSt = 0;
        foreach (Transform leg in pathsRoot) foreach (Transform s in leg)
        {
            if (!s.name.StartsWith("Seg_")) continue; float w = s.localScale.x;
            foreach (var side in new[] { -1f, 1f })
            {
                if (rng.NextDouble() > 0.30) continue;
                var p = s.position + s.right * side * (w * 0.5f - 0.1f + (float)rng.NextDouble() * 0.3f) + s.forward * ((float)(rng.NextDouble() - 0.5) * 3.4f); p.y = groundY(p.x, p.z);
                if (!free(p, 0.5f)) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(stones[rng.Next(stones.Count)], sg); go.name = "EdgeStone";
                float sc = 0.5f + (float)rng.NextDouble() * 0.55f; go.transform.position = p - Vector3.up * (0.16f * sc / 0.5f);
                go.transform.rotation = Quaternion.Euler((float)(rng.NextDouble() - 0.5) * 18f, (float)rng.NextDouble() * 360f, (float)(rng.NextDouble() - 0.5) * 18f); go.transform.localScale = Vector3.one * sc;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false; foreach (var rd in go.GetComponentsInChildren<Renderer>(true)) rd.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic); nSt++;
            }
        }

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "oldPuddles=" + oldPud + " newPuddles=" + nPud + " edgeStones=" + nSt;
    }
}
#endif
