#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Generates tileable ground / rock / dirt / water-ripple textures procedurally (no external textures are available in the project)
// and converts the greybox ground, path and water materials to the EnvArt shaders. Colours of the chapters are kept as tints.
public static class EnvArtTerrainMaterials
{
    const string TexDir = "Assets/_Project/Art/Textures/Environment";
    const string MatDir = "Assets/_Project/Art/Materials/Greybox/";
    const int N = 512;

    // ---------- periodic value noise ----------
    static float Hash(int x, int y, int seed)
    {
        unchecked { int h = x * 374761393 + y * 668265263 + seed * 1442695041; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF; }
    }
    static float V(float u, float v, int period, int seed)
    {
        float x = u * period, y = v * period; int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int xa = ((x0 % period) + period) % period, xb = (((x0 + 1) % period) + period) % period;
        int ya = ((y0 % period) + period) % period, yb = (((y0 + 1) % period) + period) % period;
        float a = Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), fx), b = Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), fx);
        return Mathf.Lerp(a, b, fy);
    }
    static float Fbm(float u, float v, int basePeriod, int oct, int seed)
    {
        float s = 0, amp = 0.5f, norm = 0; int p = basePeriod;
        for (int i = 0; i < oct; i++) { s += amp * V(u, v, p, seed + i * 17); norm += amp; amp *= 0.5f; p *= 2; }
        return s / norm;
    }

    static Color Grass(float u, float v)
    {
        float low = Fbm(u, v, 4, 4, 11), mid = Fbm(u, v, 16, 3, 23);
        float t = Mathf.SmoothStep(0.2f, 0.8f, low * 0.65f + mid * 0.35f);
        var c = Color.Lerp(new Color(0.14f, 0.25f, 0.07f), new Color(0.46f, 0.56f, 0.20f), t);
        float hf = V(u, v, 128, 5), hf2 = V(u, v, 256, 9);
        if (hf > 0.72f) c *= 1.18f; else if (hf < 0.22f) c *= 0.80f;
        c *= 0.94f + 0.12f * hf2;
        if (V(u, v, 64, 31) > 0.88f) c = Color.Lerp(c, new Color(0.34f, 0.26f, 0.14f), 0.55f);   // bare soil flecks
        if (V(u, v, 96, 44) > 0.93f) c = Color.Lerp(c, new Color(0.62f, 0.60f, 0.30f), 0.5f);   // dry grass flecks
        c.a = 1; return c;
    }
    static Color Dirt(float u, float v)
    {
        float low = Fbm(u, v, 5, 4, 71);
        var c = new Color(0.46f, 0.34f, 0.21f) * (0.75f + 0.5f * low);
        float fine = V(u, v, 200, 3); c *= 0.92f + 0.16f * fine;
        float peb = V(u, v, 40, 88);
        if (peb > 0.86f) c = Color.Lerp(c, new Color(0.58f, 0.54f, 0.48f), 0.65f);
        else if (peb < 0.08f) c = Color.Lerp(c, new Color(0.20f, 0.14f, 0.09f), 0.5f);
        if (V(u, v, 90, 12) > 0.9f) c = Color.Lerp(c, new Color(0.30f, 0.34f, 0.16f), 0.45f);  // tiny weeds
        c.a = 1; return c;
    }
    static Color Rock(float u, float v)
    {
        float f = Fbm(u, v, 6, 5, 131); float r = 1f - Mathf.Abs(2f * f - 1f); r = Mathf.Pow(r, 1.6f);
        var c = Color.Lerp(new Color(0.24f, 0.21f, 0.19f), new Color(0.56f, 0.51f, 0.45f), r);
        float strata = Mathf.Sin((v + 0.15f * Fbm(u, v, 3, 3, 5)) * Mathf.PI * 2f * 8f) * 0.5f + 0.5f; c *= 0.88f + 0.2f * strata;
        if (Fbm(u, v, 24, 3, 77) < 0.28f) c *= 0.55f;    // cracks
        c *= 0.94f + 0.12f * V(u, v, 220, 4);
        c.a = 1; return c;
    }
    static float H(float u, float v) { return Fbm(u, v, 8, 4, 201) * 0.7f + Fbm(u, v, 24, 3, 213) * 0.3f; }
    static Color WaterNormal(float u, float v)
    {
        float e = 1f / N, s = 7f;
        float dx = (H(u - e, v) - H(u + e, v)) * s, dy = (H(u, v - e) - H(u, v + e)) * s;
        var n = new Vector3(dx, dy, 1f).normalized;
        return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1);
    }

    static Texture2D Make(string name, System.Func<float, float, Color> f, bool normal)
    {
        Directory.CreateDirectory(TexDir);
        var tex = new Texture2D(N, N, TextureFormat.RGB24, false);
        var px = new Color[N * N];
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) px[y * N + x] = f((x + 0.5f) / N, (y + 0.5f) / N);
        tex.SetPixels(px); tex.Apply();
        string path = TexDir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.sRGBTexture = !normal; imp.wrapMode = TextureWrapMode.Repeat; imp.filterMode = FilterMode.Bilinear;
        imp.mipmapEnabled = true; imp.anisoLevel = 8; imp.textureCompression = TextureImporterCompression.Compressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Color Average(Texture2D t)
    {
        var path = AssetDatabase.GetAssetPath(t); var bytes = File.ReadAllBytes(path);
        var r = new Texture2D(2, 2); r.LoadImage(bytes); var px = r.GetPixels(); Color a = Color.black; foreach (var p in px) a += p; a /= px.Length; Object.DestroyImmediate(r); return a;
    }

    [MenuItem("Tools/Environment Art/Terrain 1 Generate Textures")]
    public static string GenerateTextures()
    {
        Make("T_Ground_Grass", Grass, false); Make("T_Ground_Dirt", Dirt, false); Make("T_Ground_Rock", Rock, false); Make("T_Water_Normal", WaterNormal, true);
        AssetDatabase.SaveAssets();
        return "textures generated";
    }

    static Color Tint(Color target, Color avg)
    {
        return new Color(Mathf.Clamp(target.r / Mathf.Max(0.05f, avg.r), 0.3f, 3f), Mathf.Clamp(target.g / Mathf.Max(0.05f, avg.g), 0.3f, 3f), Mathf.Clamp(target.b / Mathf.Max(0.05f, avg.b), 0.3f, 3f), 1f);
    }

    [MenuItem("Tools/Environment Art/Terrain 2 Convert Materials")]
    public static string Convert()
    {
        var grass = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_Ground_Grass.png");
        var dirt = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_Ground_Dirt.png");
        var rock = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_Ground_Rock.png");
        var wnorm = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_Water_Normal.png");
        var groundShader = Shader.Find("EnvArt/GroundTriplanar"); var waterShader = Shader.Find("EnvArt/Water");
        if (groundShader == null || waterShader == null) return "shaders not found (compile error?)";
        var gAvg = Average(grass); var dAvg = Average(dirt);
        int g = 0, d = 0, w = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Art/Materials/Greybox" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid); var m = AssetDatabase.LoadAssetAtPath<Material>(path); string n = m.name;
            Color col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            bool isGround = n.StartsWith("GB_Ch") && (n.Contains("Forest") || n.Contains("Farmland") || n.Contains("Residential")) || n == "GB_InnerForest" || n == "GB_Grass" || n == "GB_Hill" || n == "GB_HillDark"
                            || n.StartsWith("GB_Clearing_Ch") || n.StartsWith("GB_Transition_");
            bool isPath = n == "GB_Path_Dirt" || n == "GB_Road";
            bool isWater = n == "GB_Water";
            if (isGround)
            {
                m.shader = groundShader; m.SetTexture("_BaseMap", grass); m.SetTexture("_SlopeMap", rock); m.SetColor("_BaseColor", Tint(col, gAvg));
                m.SetColor("_SlopeTint", Color.Lerp(Color.white, col * 2.2f, 0.3f)); m.SetFloat("_Tiling", 0.18f); m.SetFloat("_SlopeStart", n.Contains("Clearing") || n.StartsWith("GB_Transition") ? -1f : 0.80f);
                m.SetFloat("_MacroStrength", 0.45f); m.SetFloat("_Smoothness", 0.04f); EditorUtility.SetDirty(m); g++;
            }
            else if (isPath)
            {
                m.shader = groundShader; m.SetTexture("_BaseMap", dirt); m.SetTexture("_SlopeMap", rock); m.SetColor("_BaseColor", Tint(col, dAvg));
                m.SetFloat("_Tiling", 0.35f); m.SetFloat("_SlopeStart", -1f); m.SetFloat("_MacroStrength", 0.25f); m.SetFloat("_Smoothness", 0.03f); EditorUtility.SetDirty(m); d++;
            }
            else if (isWater)
            {
                m.shader = waterShader; m.SetTexture("_NormalMap", wnorm); EditorUtility.SetDirty(m); w++;
            }
        }
        AssetDatabase.SaveAssets();
        return "ground=" + g + " path=" + d + " water=" + w;
    }
}
#endif
