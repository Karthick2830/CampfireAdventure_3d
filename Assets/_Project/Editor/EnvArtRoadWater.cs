#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Realistic trail edges (ragged dirt->grass blend, pebbles, grass fringe) + flowing river water + closer player camera.
public static class EnvArtRoadWater
{
    const string TexDir = "Assets/_Project/Art/Textures/Environment";
    const string MatDir = "Assets/_Project/Art/Materials/Greybox/";
    const string PfbDir = EnvArtSetup.PrefabDir + "/";

    // --- periodic noise for the foam texture ---
    static float Hash(int x, int y, int seed) { unchecked { int h = x * 374761393 + y * 668265263 + seed * 1442695041; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF; } }
    static float V(float u, float v, int period, int seed)
    {
        float x = u * period, y = v * period; int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float fx = x - x0, fy = y - y0; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int xa = ((x0 % period) + period) % period, xb = (((x0 + 1) % period) + period) % period, ya = ((y0 % period) + period) % period, yb = (((y0 + 1) % period) + period) % period;
        return Mathf.Lerp(Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), fx), Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), fx), fy);
    }
    static float Fbm(float u, float v, int bp, int oct, int seed) { float s = 0, a = 0.5f, nm = 0; int p = bp; for (int i = 0; i < oct; i++) { s += a * V(u, v, p, seed + i * 13); nm += a; a *= 0.5f; p *= 2; } return s / nm; }

    [MenuItem("Tools/Environment Art/RoadWater 1 Foam Texture")]
    public static string FoamTexture()
    {
        int N = 512; var tex = new Texture2D(N, N, TextureFormat.RGB24, false); var px = new Color[N * N];
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            float u = (x + 0.5f) / N, v = (y + 0.5f) / N;
            float r1 = 1f - Mathf.Abs(2f * Fbm(u, v, 6, 5, 301) - 1f); r1 = Mathf.Pow(r1, 2.2f);                  // ridged -> foam streaks
            float g1 = Fbm(u, v, 10, 4, 411) * 0.6f + (1f - Mathf.Abs(2f * Fbm(u, v, 20, 3, 433) - 1f)) * 0.4f;    // bank foam breakup
            px[y * N + x] = new Color(r1, g1, Fbm(u, v, 4, 3, 477), 1);
        }
        tex.SetPixels(px); tex.Apply(); string path = TexDir + "/T_Water_Foam.png"; File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path); imp.sRGBTexture = false; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.anisoLevel = 4; imp.SaveAndReimport();
        return "foam texture ok";
    }

    static Material Mat(string name, Shader sh)
    {
        string p = MatDir + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } else m.shader = sh; return m;
    }

    [MenuItem("Tools/Environment Art/RoadWater 2 Materials And Scene")]
    public static string Apply()
    {
        string scenePath = EditorSceneManager.GetActiveScene().path;
        string backup = scenePath.Replace(".unity", "_PreRoadWater_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scenePath, backup);

        var pathShader = Shader.Find("EnvArt/PathEdge"); var waterShader = Shader.Find("EnvArt/WaterFlow");
        if (pathShader == null || waterShader == null) return "shader not found";
        var dirtTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_Ground_Dirt.png"); var grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_Ground_Grass.png");
        var wnorm = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_Water_Normal.png"); var foam = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_Water_Foam.png");
        var grassRef = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "GB_Grass.mat");     // already tinted for the ground
        Color grassTint = grassRef != null && grassRef.HasProperty("_BaseColor") ? grassRef.GetColor("_BaseColor") : Color.white;

        // ---- trail materials ----
        var pathMats = new Dictionary<string, (Material seg, Material joint)>();
        foreach (var n in new[] { "GB_Path_Dirt", "GB_Road" })
        {
            var seg = AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat"); if (seg == null) continue;
            Color tint = seg.HasProperty("_BaseColor") ? seg.GetColor("_BaseColor") : Color.white; var oldMap = seg.HasProperty("_BaseMap") ? seg.GetTexture("_BaseMap") : dirtTex;
            seg.shader = pathShader; seg.SetTexture("_BaseMap", dirtTex); seg.SetTexture("_GrassMap", grassTex); seg.SetColor("_BaseColor", tint); seg.SetColor("_GrassTint", grassTint);
            seg.SetFloat("_EdgeMode", 0); seg.SetFloat("_EdgeWidth", 0.9f); seg.SetFloat("_EdgeNoise", 1.0f); seg.SetFloat("_Tiling", 0.35f); seg.SetFloat("_GrassTiling", 0.18f); seg.SetFloat("_Smoothness", 0.03f);
            var joint = Mat(n + "_Joint", pathShader); joint.CopyPropertiesFromMaterial(seg); joint.SetFloat("_EdgeMode", 1);
            EditorUtility.SetDirty(seg); EditorUtility.SetDirty(joint); pathMats[n] = (seg, joint);
        }
        // ---- water materials ----
        var river = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "GB_Water.mat");
        river.shader = waterShader; river.SetTexture("_NormalMap", wnorm); river.SetTexture("_FoamMap", foam); river.SetFloat("_Mode", 0);
        var pond = Mat("GB_Water_Pond", waterShader); pond.CopyPropertiesFromMaterial(river); pond.SetFloat("_Mode", 1);
        var bend = Mat("GB_Water_Bend", waterShader); bend.CopyPropertiesFromMaterial(river); bend.SetFloat("_Mode", 2);
        EditorUtility.SetDirty(river); EditorUtility.SetDirty(pond); EditorUtility.SetDirty(bend);
        AssetDatabase.SaveAssets();

        // ---- scene: path joints get the radial-edge material, segments sink a little ----
        int joints = 0, segsN = 0;
        var pathsRoot = GameObject.Find("Environment/Ground/Paths");
        var allPathRoots = new List<Transform>(); allPathRoots.Add(pathsRoot.transform);
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (r.sharedMaterial == null) continue; string mn = r.sharedMaterial.name;
            if (!pathMats.ContainsKey(mn) && !mn.EndsWith("_Joint")) continue;
            if (r.name.StartsWith("Joint_")) { string key = mn.Replace("_Joint", ""); if (pathMats.ContainsKey(key)) { r.sharedMaterial = pathMats[key].joint; joints++; } }
            if (r.name.StartsWith("Seg_") || r.name.StartsWith("Joint_")) { if (!r.name.EndsWith("*")) { r.transform.position += Vector3.down * 0.035f; segsN++; } }
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        // ---- scene: bends follow the flow, ponds radial ----
        int bends = 0, ponds = 0;
        foreach (Transform grp in GameObject.Find("Environment/Water").transform)
        {
            var flows = new List<Transform>(); foreach (Transform c in grp) if (c.name.StartsWith("Flow_")) flows.Add(c);
            foreach (Transform c in grp)
            {
                var rr = c.GetComponent<MeshRenderer>(); if (rr == null) continue;
                if (c.name.StartsWith("Bend_"))
                {
                    int k; if (int.TryParse(c.name.Substring(5), out k) && k >= 1 && k <= flows.Count)
                    {
                        var a = flows[k - 1].forward; var b = k < flows.Count ? flows[k].forward : a; var avg = new Vector3(a.x + b.x, 0, a.z + b.z); if (avg.sqrMagnitude < 1e-4f) avg = a;
                        c.rotation = Quaternion.LookRotation(avg.normalized, Vector3.up);
                    }
                    rr.sharedMaterial = bend; bends++;
                }
            }
        }
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.StartsWith("Pond_")) { var rr = t.GetComponent<MeshRenderer>(); if (rr) { rr.sharedMaterial = pond; ponds++; } }

        // ---- trail edge details: pebbles + a grass fringe ----
        var veg = GameObject.Find("Environment/Vegetation").transform;
        var oldD = veg.Find("PathEdgeDetails"); if (oldD) Object.DestroyImmediate(oldD.gameObject);
        var det = new GameObject("PathEdgeDetails").transform; det.SetParent(veg, false);
        var terr = GameObject.Find("Environment/Terrain").transform; var hills = GameObject.Find("Environment/Hills").transform;
        Physics.SyncTransforms();
        var rng = new System.Random(2718);
        var pebbles = new List<GameObject>(); for (int i = 1; i <= 6; i++) { pebbles.Add(AssetDatabase.LoadAssetAtPath<GameObject>(PfbDir + "Env_Rock_Soft_" + i + ".prefab")); pebbles.Add(AssetDatabase.LoadAssetAtPath<GameObject>(PfbDir + "Env_Rock_Hard_" + i + ".prefab")); }
        var tuft = AssetDatabase.LoadAssetAtPath<GameObject>(PfbDir + "Env_Cover_GrassTuft.prefab"); var tall = AssetDatabase.LoadAssetAtPath<GameObject>(PfbDir + "Env_Cover_TallGrass.prefab");
        int nPeb = 0, nGr = 0;
        var segList = new List<Transform>(); foreach (Transform leg in pathsRoot.transform) foreach (Transform s in leg) if (s.name.StartsWith("Seg_")) segList.Add(s);
        System.Func<Vector3, float, bool> free = (p, rad) => { foreach (var c in Physics.OverlapSphere(p + Vector3.up * 0.3f, rad)) { var tr = c.transform; if (tr.IsChildOf(terr) || tr.IsChildOf(hills) || tr.IsChildOf(pathsRoot.transform)) continue; return false; } return true; };
        System.Func<float, float, float> groundY = (x, z) => { float best = 0; foreach (var h in Physics.RaycastAll(new Vector3(x, 400, z), Vector3.down, 800f)) if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y); return best; };
        foreach (var s in segList)
        {
            float w = s.localScale.x; var right = s.right; var fwd = s.forward;
            foreach (var side in new[] { -1f, 1f })
            {
                for (int k = 0; k < 2; k++)
                {
                    if (rng.NextDouble() < 0.42) continue;
                    var p = s.position + right * side * (w * 0.5f - 0.15f + (float)rng.NextDouble() * 0.7f) + fwd * ((float)rng.NextDouble() - 0.5f) * 3.6f; p.y = groundY(p.x, p.z);
                    if (!free(p, 0.35f)) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(pebbles[rng.Next(pebbles.Count)], det); go.name = "Pebble"; go.transform.position = p - Vector3.up * 0.03f;
                    go.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0); go.transform.localScale = Vector3.one * (0.22f + (float)rng.NextDouble() * 0.34f);
                    foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false; foreach (var rd in go.GetComponentsInChildren<Renderer>(true)) rd.shadowCastingMode = ShadowCastingMode.Off;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic); nPeb++;
                }
                if (rng.NextDouble() < 0.75)
                {
                    var p = s.position + right * side * (w * 0.5f + 0.35f + (float)rng.NextDouble() * 1.1f) + fwd * ((float)rng.NextDouble() - 0.5f) * 3.6f; p.y = groundY(p.x, p.z);
                    if (!free(p, 0.3f)) continue;
                    var pf = rng.NextDouble() < 0.75 ? tuft : tall;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, det); go.name = "EdgeGrass"; go.transform.position = p - Vector3.up * 0.03f; go.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                    go.transform.localScale = Vector3.one * (0.7f + (float)rng.NextDouble() * 0.7f); GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic); nGr++;
                }
            }
        }

        // ---- player camera: closer ----
        string camMsg = "no player cam";
        var camGo = GameObject.Find("Cam_Iso_Player");
        if (camGo != null)
        {
            var iso = camGo.GetComponent<CampfireAdventure.CameraSystem.IsometricCameraController>();
            if (iso != null) { var so = new SerializedObject(iso); so.FindProperty("orthographicSize").floatValue = 10.5f; so.ApplyModifiedPropertiesWithoutUndo(); }
            camGo.GetComponent<Camera>().orthographicSize = 10.5f; camMsg = "camera ortho size 10.5";
        }

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "joints=" + joints + " pathPieces=" + segsN + " bends=" + bends + " ponds=" + ponds + " pebbles=" + nPeb + " edgeGrass=" + nGr + " | " + camMsg;
    }
}
#endif
