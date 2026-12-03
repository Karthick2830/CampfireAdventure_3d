#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Ground cover: procedurally generated grass / fern / flower / reed / leaf-litter / lily-pad cards (alpha-cut, cheap) + extra rocks,
// logs and mushrooms scattered across the world. No external textures exist for this in the project, so they are generated here.
public static class EnvArtCover
{
    const string TexDir = "Assets/_Project/Art/Textures/Environment";
    const string MeshDir = "Assets/_Project/Art/Meshes";
    const string MatDir = "Assets/_Project/Art/Materials/Environment";
    const string PfbDir = EnvArtSetup.PrefabDir;

    // ---------------- texture painting ----------------
    class Canvas
    {
        public int w, h; public Color[] px;
        public Canvas(int w, int h) { this.w = w; this.h = h; px = new Color[w * h]; }
        public void Plot(int x, int y, Color c) { if (x < 0 || y < 0 || x >= w || y >= h) return; px[y * w + x] = c; }
        public void Disc(float cx, float cy, float r, Color c) { for (int y = Mathf.FloorToInt(cy - r); y <= cy + r; y++) for (int x = Mathf.FloorToInt(cx - r); x <= cx + r; x++) if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) Plot(x, y, c); }
        // curved tapered blade from (x0,0) upwards
        public void Blade(float x0, float height, float bend, float w0, Color baseC, Color tipC, System.Random r, float yBase = 0f)
        {
            int steps = Mathf.CeilToInt(height * 1.4f);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps; float y = yBase + t * height; float x = x0 + bend * t * t * height; float hw = Mathf.Max(0.4f, w0 * Mathf.Pow(1f - t, 0.7f));
                var c = Color.Lerp(baseC, tipC, t); c *= 0.9f + 0.2f * (float)r.NextDouble() * 0.5f; c.a = 1;
                for (int xx = Mathf.FloorToInt(x - hw); xx <= Mathf.CeilToInt(x + hw); xx++) { float edge = Mathf.Abs(xx - x) / (hw + 0.01f); Plot(xx, Mathf.RoundToInt(y), edge > 0.8f ? c * 0.85f : c); Plot(xx, Mathf.RoundToInt(y) + 1, edge > 0.8f ? c * 0.85f : c); }
            }
        }
        // lanceolate leaf along an arc
        public void Leaf(float x0, float y0, float len, float angleDeg, float curve, float width, Color c1, Color c2)
        {
            float a0 = angleDeg * Mathf.Deg2Rad; int steps = Mathf.CeilToInt(len * 1.5f);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps; float a = a0 + curve * t;
                float x = x0 + Mathf.Sin(a0) * len * t + curve * 0.5f * len * t * t * Mathf.Cos(a0), y = y0 + Mathf.Cos(a0) * len * t - Mathf.Abs(curve) * 0.35f * len * t * t;
                float hw = width * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f)) + 0.5f;
                var c = Color.Lerp(c1, c2, t); c.a = 1;
                float nx = Mathf.Cos(a), ny = -Mathf.Sin(a);
                for (float k = -hw; k <= hw; k += 0.5f) { var cc = Mathf.Abs(k) < 0.7f ? c * 0.8f : c; cc.a = 1; Plot(Mathf.RoundToInt(x + nx * k), Mathf.RoundToInt(y + ny * k), cc); }
            }
        }
        public Texture2D Save(string name)
        {
            Directory.CreateDirectory(TexDir);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.SetPixels(px); t.Apply();
            // dilate colour into transparent pixels so mip-mapping does not bleed dark fringes
            string path = TexDir + "/" + name + ".png"; File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default; imp.alphaIsTransparency = true; imp.mipmapEnabled = true; imp.wrapMode = TextureWrapMode.Clamp; imp.anisoLevel = 4;
            imp.textureCompression = TextureImporterCompression.Compressed; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }

    static Color G(float r, float g, float b) { return new Color(r, g, b, 1); }

    static Texture2D TexTuft()
    {
        var c = new Canvas(256, 256); var r = new System.Random(5);
        for (int i = 0; i < 22; i++) c.Blade(40 + (float)r.NextDouble() * 176, 90 + (float)r.NextDouble() * 140, ((float)r.NextDouble() - 0.5f) * 0.35f, 3.5f + (float)r.NextDouble() * 2f, G(0.10f, 0.22f, 0.06f), G(0.45f, 0.60f, 0.20f), r);
        return c.Save("T_Cover_GrassTuft");
    }
    static Texture2D TexTall()
    {
        var c = new Canvas(256, 256); var r = new System.Random(9);
        for (int i = 0; i < 14; i++)
        {
            float x = 50 + (float)r.NextDouble() * 156, hgt = 150 + (float)r.NextDouble() * 100;
            c.Blade(x, hgt, ((float)r.NextDouble() - 0.5f) * 0.3f, 2.5f + (float)r.NextDouble() * 1.5f, G(0.14f, 0.24f, 0.07f), G(0.62f, 0.66f, 0.28f), r);
            if (i % 4 == 0) { float tipX = x + 0.0f; c.Disc(tipX, hgt - 4, 3.2f, G(0.72f, 0.62f, 0.32f)); }
        }
        return c.Save("T_Cover_TallGrass");
    }
    static Texture2D TexFern()
    {
        var c = new Canvas(256, 256); var r = new System.Random(21);
        for (int i = 0; i < 9; i++)
        {
            float ang = -75 + i * 18.75f + ((float)r.NextDouble() - 0.5f) * 8f; float len = 120 + (float)r.NextDouble() * 70;
            c.Leaf(128 + ang * 0.15f, 4, len, ang, ang < 0 ? -0.5f : 0.5f, 9 + (float)r.NextDouble() * 4, G(0.07f, 0.20f, 0.06f), G(0.30f, 0.50f, 0.16f));
        }
        return c.Save("T_Cover_Fern");
    }
    static Texture2D TexFlowers()
    {
        var c = new Canvas(256, 256); var r = new System.Random(33);
        for (int i = 0; i < 12; i++) c.Blade(40 + (float)r.NextDouble() * 176, 70 + (float)r.NextDouble() * 90, ((float)r.NextDouble() - 0.5f) * 0.3f, 3f, G(0.10f, 0.22f, 0.06f), G(0.42f, 0.58f, 0.2f), r);
        Color[] pet = { G(0.96f, 0.96f, 0.92f), G(0.98f, 0.82f, 0.18f), G(0.62f, 0.38f, 0.85f), G(0.95f, 0.45f, 0.58f), G(0.95f, 0.55f, 0.15f) };
        for (int i = 0; i < 7; i++)
        {
            float x = 45 + (float)r.NextDouble() * 166, hgt = 110 + (float)r.NextDouble() * 110; var col = pet[r.Next(pet.Length)];
            c.Blade(x, hgt, ((float)r.NextDouble() - 0.5f) * 0.2f, 1.3f, G(0.15f, 0.32f, 0.08f), G(0.30f, 0.50f, 0.14f), r);
            for (int k = 0; k < 6; k++) { float a = k * 1.047f; c.Disc(x + Mathf.Cos(a) * 5.5f, hgt + Mathf.Sin(a) * 5.5f, 4.2f, col); }
            c.Disc(x, hgt, 3f, G(0.90f, 0.72f, 0.12f));
        }
        return c.Save("T_Cover_Flowers");
    }
    static Texture2D TexReed()
    {
        var c = new Canvas(256, 256); var r = new System.Random(47);
        for (int i = 0; i < 12; i++) c.Blade(50 + (float)r.NextDouble() * 156, 150 + (float)r.NextDouble() * 100, ((float)r.NextDouble() - 0.5f) * 0.18f, 2.8f, G(0.14f, 0.26f, 0.08f), G(0.46f, 0.58f, 0.24f), r);
        for (int i = 0; i < 4; i++)
        {
            float x = 70 + (float)r.NextDouble() * 116, hgt = 150 + (float)r.NextDouble() * 60;
            c.Blade(x, hgt, 0.02f, 1.2f, G(0.28f, 0.38f, 0.15f), G(0.32f, 0.40f, 0.17f), r);
            for (int y = 0; y < 26; y++) for (int xx = -3; xx <= 3; xx++) c.Plot((int)(x + xx), (int)(hgt + y), G(0.36f, 0.20f, 0.10f));
        }
        return c.Save("T_Cover_Reed");
    }
    static Texture2D TexLily()
    {
        var c = new Canvas(256, 256); var cen = new Vector2(128, 128);
        for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
        {
            var d = new Vector2(x, y) - cen; float rr = d.magnitude; float ang = Mathf.Atan2(d.y, d.x);
            if (rr < 112 && !(Mathf.Abs(ang) < 0.18f && rr > 8))
            { float v = 0.5f + 0.5f * Mathf.Sin(ang * 22f); var col = Color.Lerp(G(0.12f, 0.34f, 0.12f), G(0.26f, 0.52f, 0.20f), (rr / 112f) * 0.7f + 0.15f * v); if (rr > 106) col *= 0.8f; col.a = 1; c.Plot(x, y, col); }
        }
        return c.Save("T_Cover_LilyPad");
    }
    static Texture2D TexLitter()
    {
        var c = new Canvas(512, 512); var r = new System.Random(61);
        Color[] cols = { G(0.45f, 0.26f, 0.10f), G(0.55f, 0.34f, 0.12f), G(0.38f, 0.22f, 0.08f), G(0.60f, 0.45f, 0.16f), G(0.32f, 0.30f, 0.10f), G(0.50f, 0.20f, 0.08f) };
        for (int i = 0; i < 520; i++)
        {
            float cx = 20 + (float)r.NextDouble() * 472, cy = 20 + (float)r.NextDouble() * 472; float ang = (float)r.NextDouble() * 6.283f; float len = 8 + (float)r.NextDouble() * 9, wd = 3 + (float)r.NextDouble() * 3;
            var col = cols[r.Next(cols.Length)]; float dist = Vector2.Distance(new Vector2(cx, cy), new Vector2(256, 256));
            if (dist > 238 + 20 * (float)r.NextDouble()) continue;     // fade towards the card edge
            for (float t = -1; t <= 1; t += 0.08f) for (float s = -1; s <= 1; s += 0.2f)
            { float rad = Mathf.Sqrt(Mathf.Max(0, 1 - t * t)); if (Mathf.Abs(s) > rad) continue; float x = cx + Mathf.Cos(ang) * t * len - Mathf.Sin(ang) * s * wd, y = cy + Mathf.Sin(ang) * t * len + Mathf.Cos(ang) * s * wd; var cc = col * (0.85f + 0.2f * (float)r.NextDouble()); cc.a = 1; c.Plot(Mathf.RoundToInt(x), Mathf.RoundToInt(y), cc); c.Plot(Mathf.RoundToInt(x) + 1, Mathf.RoundToInt(y), cc); }
        }
        return c.Save("T_Cover_LeafLitter");
    }

    // ---------------- meshes / materials / prefabs ----------------
    static Mesh CrossedCards(string name, int planes, float width, float height)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>();
        for (int p = 0; p < planes; p++)
        {
            float a = Mathf.PI * p / planes; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (width / 2f);
            for (int side = 0; side < 2; side++)
            {
                int b = v.Count;
                v.Add(-dir); v.Add(dir); v.Add(dir + Vector3.up * height); v.Add(-dir + Vector3.up * height);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                for (int k = 0; k < 4; k++) n.Add(Vector3.up);
                if (side == 0) t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 }); else t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
        }
        var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
        Directory.CreateDirectory(MeshDir); AssetDatabase.CreateAsset(m, MeshDir + "/" + name + ".asset"); return m;
    }
    static Mesh FlatCard(string name, float size)
    {
        var m = new Mesh { name = name };
        m.SetVertices(new[] { new Vector3(-size / 2, 0, -size / 2), new Vector3(size / 2, 0, -size / 2), new Vector3(size / 2, 0, size / 2), new Vector3(-size / 2, 0, size / 2) });
        m.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
        m.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }); m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0); m.RecalculateBounds();
        Directory.CreateDirectory(MeshDir); AssetDatabase.CreateAsset(m, MeshDir + "/" + name + ".asset"); return m;
    }
    static Material CutoutMat(string name, Texture2D tex, float cutoff)
    {
        string p = MatDir + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("EnvArt/SwayCutout") ?? Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
        m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0f); m.SetFloat("_Metallic", 0f);
        m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", cutoff); m.SetFloat("_Cull", 0f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_SpecularHighlights", 0f); m.SetFloat("_EnvironmentReflections", 0f);
        m.renderQueue = 2450; m.SetOverrideTag("RenderType", "TransparentCutout"); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
    }
    static GameObject MakePrefab(string name, Mesh mesh, Material mat)
    {
        Directory.CreateDirectory(PfbDir);
        var go = new GameObject(name); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true;
        var pf = PrefabUtility.SaveAsPrefabAsset(go, PfbDir + "/" + name + ".prefab"); Object.DestroyImmediate(go); return pf;
    }

    [MenuItem("Tools/Environment Art/Cover 1 Create Assets")]
    public static string CreateAssets()
    {
        var tuft = TexTuft(); var tall = TexTall(); var fern = TexFern(); var fl = TexFlowers(); var reed = TexReed(); var lily = TexLily(); var lit = TexLitter();
        var m3 = CrossedCards("M_Cover_Cards3", 3, 1.3f, 0.95f); var mTall = CrossedCards("M_Cover_TallCards", 3, 1.2f, 1.5f); var mFern = CrossedCards("M_Cover_FernCards", 3, 1.6f, 1.1f);
        var mReed = CrossedCards("M_Cover_ReedCards", 3, 1.3f, 2.0f); var flat = FlatCard("M_Cover_FlatCard", 1f);
        MakePrefab("Env_Cover_GrassTuft", m3, CutoutMat("M_Cover_GrassTuft", tuft, 0.5f));
        MakePrefab("Env_Cover_TallGrass", mTall, CutoutMat("M_Cover_TallGrass", tall, 0.5f));
        MakePrefab("Env_Cover_Fern", mFern, CutoutMat("M_Cover_Fern", fern, 0.5f));
        MakePrefab("Env_Cover_Flowers", m3, CutoutMat("M_Cover_Flowers", fl, 0.5f));
        MakePrefab("Env_Cover_Reed", mReed, CutoutMat("M_Cover_Reed", reed, 0.5f));
        MakePrefab("Env_Cover_LilyPad", flat, CutoutMat("M_Cover_LilyPad", lily, 0.5f));
        MakePrefab("Env_Cover_LeafLitter", flat, CutoutMat("M_Cover_LeafLitter", lit, 0.45f));
        // mushrooms from the Pandazole pack with the URP material copy
        var panda = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Env_Panda_URP.mat"); string e = "";
        foreach (var n in new[] { "01", "08", "15" })
        {
            var s = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pandazole_Ultimate_Pack/Pandazole Nature Environment Pack/Prefabs/Mashroom_" + n + ".prefab"); if (s == null) { e += "missing mush " + n; continue; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(s); foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) { var mm = r.sharedMaterials; for (int i = 0; i < mm.Length; i++) mm[i] = panda; r.sharedMaterials = mm; }
            PrefabUtility.SaveAsPrefabAsset(inst, PfbDir + "/Env_Mush_" + n + ".prefab"); Object.DestroyImmediate(inst);
        }
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        return "cover assets created " + e;
    }

    // ---------------- scattering ----------------
    static Transform terrainRoot, hillsRoot; static List<Transform> segs = new List<Transform>(); static List<(Vector2 a, Vector2 b, float w)> waters = new List<(Vector2, Vector2, float)>();
    static float GroundY(float x, float z)
    {
        float best = 0f;
        foreach (var h in Physics.RaycastAll(new Vector3(x, 400f, z), Vector3.down, 800f)) if (h.collider.transform.IsChildOf(terrainRoot) || h.collider.transform.IsChildOf(hillsRoot)) best = Mathf.Max(best, h.point.y);
        return best;
    }
    // plants are kept below the player's shoulder height (the character is about 1.85 m tall)
    static float CoverHeight(string prefab) => prefab.Contains("TallGrass") ? 0.58f : prefab.Contains("GrassTuft") ? 0.62f : prefab.Contains("Fern") ? 0.7f : prefab.Contains("Flowers") ? 0.8f : 1f;
    static float DistPath(Vector3 p) { float b = 999; foreach (var s in segs) { float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(s.position.x, s.position.z)) - s.localScale.x * 0.5f; if (d < b) b = d; } return b; }
    static bool Free(Vector3 p, float r)
    {
        foreach (var c in Physics.OverlapSphere(p + Vector3.up * 0.5f, r)) if (!(c.transform.IsChildOf(terrainRoot) || c.transform.IsChildOf(hillsRoot))) return false;
        return true;
    }
    static GameObject Put(GameObject pf, Transform parent, string name, Vector3 pos, float yaw, float scale, bool statik = true)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent); go.name = name; go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = new Vector3(scale, scale * CoverHeight(pf.name), scale);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        if (statik) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        return go;
    }
    static GameObject L(string n) { return AssetDatabase.LoadAssetAtPath<GameObject>(PfbDir + "/" + n + ".prefab"); }

    [MenuItem("Tools/Environment Art/Cover 2 Scatter")]
    public static string Scatter()
    {
        string scenePath = EditorSceneManager.GetActiveScene().path;
        string backup = scenePath.Replace(".unity", "_PreCover_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scenePath, backup);
        terrainRoot = GameObject.Find("Environment/Terrain").transform; hillsRoot = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        segs.Clear(); foreach (Transform leg in GameObject.Find("Environment/Ground/Paths").transform) foreach (Transform s in leg) if (s.name.StartsWith("Seg_")) segs.Add(s);
        waters.Clear(); foreach (Transform grp in GameObject.Find("Environment/Water").transform) foreach (Transform f in grp) if (f.name.StartsWith("Flow_")) { var d = f.forward * f.localScale.z * 0.5f; waters.Add((new Vector2(f.position.x - d.x, f.position.z - d.z), new Vector2(f.position.x + d.x, f.position.z + d.z), f.localScale.x)); }
        var rng = new System.Random(8080);
        var veg = GameObject.Find("Environment/Vegetation").transform;
        foreach (var n in new[] { "GroundCover", "ExtraRocks", "WaterPlants", "ForestFloor" }) { var o = veg.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        var cover = new GameObject("GroundCover").transform; cover.SetParent(veg, false);
        var rocksG = new GameObject("ExtraRocks").transform; rocksG.SetParent(veg, false);
        var waterG = new GameObject("WaterPlants").transform; waterG.SetParent(veg, false);
        var floorG = new GameObject("ForestFloor").transform; floorG.SetParent(veg, false);

        var tuft = L("Env_Cover_GrassTuft"); var tall = L("Env_Cover_TallGrass"); var fern = L("Env_Cover_Fern"); var flowers = L("Env_Cover_Flowers");
        var reed = L("Env_Cover_Reed"); var lily = L("Env_Cover_LilyPad"); var litter = L("Env_Cover_LeafLitter");
        var mush = new[] { L("Env_Mush_01"), L("Env_Mush_08"), L("Env_Mush_15") };
        var rockPf = new List<GameObject>(); foreach (var n in new[] { "Env_GP_SN_Rock_01", "Env_GP_SN_Rock_02", "Env_GP_SN_Rock_03", "Env_GP_SN_Rock_04", "Env_GP_SN_Rock_05" }) rockPf.Add(L(n));
        for (int i = 1; i <= 6; i++) { rockPf.Add(L("Env_Rock_Hard_" + i)); rockPf.Add(L("Env_Rock_Soft_" + i)); }
        var logPf = new[] { L("Env_Log_1"), L("Env_Log_2"), L("Env_Log_3") }; var stump = L("Env_GP_SN_Stump_01");

        // zone table: rect + counts (tuft, tall, fern, flowers, litter)
        var zones = new[] {
            (name: "Ch1", x0: -195f, x1: -75f, z0: -196f, z1: 90f, t: 1100, ta: 320, fe: 200, fl: 140, li: 120),
            (name: "Ch2", x0: -195f, x1: 105f, z0: 98f, z1: 195f, t: 600, ta: 160, fe: 700, fl: 50, li: 280),
            (name: "Inner", x0: -66f, x1: 106f, z0: -42f, z1: 92f, t: 450, ta: 120, fe: 450, fl: 30, li: 320),
            (name: "Ch3", x0: 112f, x1: 168f, z0: -100f, z1: 190f, t: 900, ta: 600, fe: 60, fl: 380, li: 40),
            (name: "Ch4", x0: -66f, x1: 195f, z0: -196f, z1: -108f, t: 1000, ta: 420, fe: 90, fl: 340, li: 30),
            (name: "Ch4B", x0: -66f, x1: 56f, z0: -102f, z1: -48f, t: 260, ta: 80, fe: 20, fl: 140, li: 10),
        };
        int total = 0;
        foreach (var z in zones)
        {
            var g = new GameObject(z.name).transform; g.SetParent(cover, false);
            var kinds = new[] { (tuft, z.t, 0.8f, 1.5f, false), (tall, z.ta, 0.8f, 1.4f, false), (fern, z.fe, 0.8f, 1.5f, false), (flowers, z.fl, 0.8f, 1.4f, false) };
            foreach (var k in kinds)
            {
                int placed = 0, tries = 0;
                while (placed < k.Item2 && tries++ < k.Item2 * 10)
                {
                    float x = Mathf.Lerp(z.x0, z.x1, (float)rng.NextDouble()), zz = Mathf.Lerp(z.z0, z.z1, (float)rng.NextDouble());
                    var p = new Vector3(x, 0, zz); p.y = GroundY(x, zz);
                    if (DistPath(p) < 1.4f || !Free(p, 0.5f)) continue;
                    Put(k.Item1, g, k.Item1.name.Replace("Env_Cover_", ""), p - Vector3.up * 0.03f, (float)rng.NextDouble() * 360f, k.Item3 + (float)rng.NextDouble() * (k.Item4 - k.Item3));
                    placed++; total++;
                }
            }
            // leaf litter cards under the forest canopy
            int pl = 0, tr = 0;
            while (pl < z.li && tr++ < z.li * 10)
            {
                float x = Mathf.Lerp(z.x0, z.x1, (float)rng.NextDouble()), zz = Mathf.Lerp(z.z0, z.z1, (float)rng.NextDouble());
                var p = new Vector3(x, 0, zz); p.y = GroundY(x, zz) + 0.03f; if (DistPath(p) < 1.0f || !Free(p, 0.3f)) continue;
                Put(litter, floorG, "LeafLitter", p, (float)rng.NextDouble() * 360f, 3.0f + (float)rng.NextDouble() * 3f); pl++; total++;
            }
        }

        // rocks: clusters near paths + in forests + boulders
        int nRock = 0;
        for (int c = 0; c < 110; c++)
        {
            float cx = Mathf.Lerp(-195, 195, (float)rng.NextDouble()), cz = Mathf.Lerp(-195, 195, (float)rng.NextDouble());
            var cp = new Vector3(cx, 0, cz); cp.y = GroundY(cx, cz); if (DistPath(cp) < 3.5f || !Free(cp, 2.0f)) continue;
            int cnt = 3 + rng.Next(4); float big = rng.NextDouble() < 0.18 ? 2.2f : 1f;
            for (int k = 0; k < cnt; k++)
            {
                float a = (float)(rng.NextDouble() * 6.283), d = (float)rng.NextDouble() * 2.6f; var p = cp + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); p.y = GroundY(p.x, p.z);
                if (DistPath(p) < 2.5f) continue;
                float s = (0.7f + (float)rng.NextDouble() * 2.0f) * big * (k == 0 ? 1.3f : 1f);
                var go = Put(rockPf[rng.Next(rockPf.Count)], rocksG, "Rock", p - Vector3.up * 0.1f, (float)rng.NextDouble() * 360f, s, false);
                if (s > 2.2f) foreach (var col in go.GetComponentsInChildren<Collider>(true)) col.enabled = true;
                nRock++; total++;
            }
        }
        // logs, stumps, mushrooms in the forested zones
        int nLog = 0, nMush = 0;
        for (int i = 0; i < 900 && (nLog < 70 || nMush < 160); i++)
        {
            float x = Mathf.Lerp(-195, 105, (float)rng.NextDouble()), zz = Mathf.Lerp(-196, 195, (float)rng.NextDouble());
            bool forest = (x < -75 && zz > -196) || (zz > 95) || (x > -66 && x < 106 && zz > -42 && zz < 92); if (!forest) continue;
            var p = new Vector3(x, 0, zz); p.y = GroundY(x, zz); if (DistPath(p) < 2.2f || !Free(p, 0.8f)) continue;
            if (rng.NextDouble() < 0.3 && nLog < 70) { Put(rng.NextDouble() < 0.7 ? logPf[rng.Next(3)] : stump, rocksG, "Log", p, (float)rng.NextDouble() * 360f, 1.4f + (float)rng.NextDouble() * 1.4f, false); nLog++; total++; }
            else if (nMush < 160) { Put(mush[rng.Next(3)], rocksG, "Mushroom", p, (float)rng.NextDouble() * 360f, 2.2f + (float)rng.NextDouble() * 1.8f); nMush++; total++; }
        }
        // water edge: reeds along banks, lily pads on the surface
        int nReed = 0, nLily = 0;
        foreach (var w in waters)
        {
            var d = w.b - w.a; float len = d.magnitude; if (len < 1f) continue; var dir = d / len; var nrm = new Vector2(dir.y, -dir.x);
            for (float t = 0; t < len; t += 3.2f)
                foreach (var side in new[] { -1f, 1f })
                {
                    if (rng.NextDouble() < 0.4) continue;
                    var q = w.a + dir * t + nrm * side * (w.w * 0.5f + 0.2f + (float)rng.NextDouble() * 0.8f); var p = new Vector3(q.x, GroundY(q.x, q.y), q.y);
                    if (DistPath(p) < 3.2f) continue;
                    foreach (var piece in new[] { 0, 1 }) { var pp = p + new Vector3((float)(rng.NextDouble() - 0.5) * 1.4f, 0, (float)(rng.NextDouble() - 0.5) * 1.4f); Put(reed, waterG, "Reed", pp - Vector3.up * 0.05f, (float)rng.NextDouble() * 360f, 0.9f + (float)rng.NextDouble() * 0.9f); nReed++; total++; }
                }
            if (w.w > 8f) for (float t = 0; t < len; t += 7f)
            {
                if (rng.NextDouble() < 0.5) continue; var q = w.a + dir * t + nrm * ((float)rng.NextDouble() - 0.5f) * (w.w * 0.7f); var p = new Vector3(q.x, 0.115f, q.y);
                if (DistPath(p) < 5.5f) continue; Put(lily, waterG, "LilyPad", p, (float)rng.NextDouble() * 360f, 0.9f + (float)rng.NextDouble() * 0.9f); nLily++; total++;
            }
        }
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "total=" + total + " rocks=" + nRock + " logs=" + nLog + " mushrooms=" + nMush + " reeds=" + nReed + " lilypads=" + nLily;
    }

    [MenuItem("Tools/Environment Art/Cover 3 Dense Clusters")]
    public static string DenseClusters()
    {
        terrainRoot = GameObject.Find("Environment/Terrain").transform; hillsRoot = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        segs.Clear(); foreach (Transform leg in GameObject.Find("Environment/Ground/Paths").transform) foreach (Transform sg in leg) if (sg.name.StartsWith("Seg_")) segs.Add(sg);
        var rng = new System.Random(5150);
        var veg = GameObject.Find("Environment/Vegetation").transform;
        var old = veg.Find("DenseCover"); if (old) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("DenseCover").transform; root.SetParent(veg, false);
        var kinds = new[] { L("Env_Cover_GrassTuft"), L("Env_Cover_TallGrass"), L("Env_Cover_Flowers"), L("Env_Cover_Fern") };
        float[] w = { 0.58f, 0.20f, 0.14f, 0.08f };
        int count = 0;
        System.Action<Vector3, int, float> cluster = (cen, n, rad) =>
        {
            for (int k = 0; k < n; k++)
            {
                float a = (float)(rng.NextDouble() * 6.283), d = Mathf.Sqrt((float)rng.NextDouble()) * rad; var p = cen + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); p.y = GroundY(p.x, p.z);
                if (DistPath(p) < 1.2f || !Free(p, 0.4f)) continue;
                double r = rng.NextDouble(); int idx = r < w[0] ? 0 : (r < w[0] + w[1] ? 1 : (r < w[0] + w[1] + w[2] ? 2 : 3));
                Put(kinds[idx], root, kinds[idx].name.Replace("Env_Cover_", ""), p - Vector3.up * 0.03f, (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.8f); count++;
            }
        };
        foreach (Transform wp in GameObject.Find("Waypoints").transform)
            for (int c = 0; c < 20; c++)
            {
                float a = (float)(rng.NextDouble() * 6.283), d = 4f + (float)rng.NextDouble() * 22f; var cen = wp.position + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); cen.y = GroundY(cen.x, cen.z);
                cluster(cen, 16, 2.8f);
            }
        for (int i = 0; i < segs.Count; i += 2)
        {
            var sg = segs[i]; var side = sg.right * (((i / 2) % 2 == 0) ? 1f : -1f); var cen = sg.position + side * (sg.localScale.x * 0.5f + 1.8f + (float)rng.NextDouble() * 2.5f); cen.y = GroundY(cen.x, cen.z);
            cluster(cen, 9, 1.8f);
        }
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "denseCover=" + count;
    }
}
#endif
