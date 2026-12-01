#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 17 "The Stormy Evening", laid out to the storyboard: the roadside shelter in the rain, the lantern, the
// fallen firewood, the side windows, the puddles and branches, the warm lights and the rainbow. No gameplay scripts or animations: later gameplay finds the props under
// Day_17_StormyEvening/Story_Beats and switches the "before / after" objects. Re-runnable (rebuilds "Shelter_Area",
// "Story_Beats" and "Story_Cameras").
public static class EnvArtDay17
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const string Tex = "Assets/_Project/Art/Textures/Story/";
    const float Y = 0.056f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;

    static GameObject P(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g == null) Debug.LogWarning("Missing " + path); return g; }
    static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); }
    static Vector3 W(float x, float y, float z) { return new Vector3(C.x + x, y, C.z + z); }
    static Vector3 W(Vector2 p, float y) { return new Vector3(C.x + p.x, y, C.z + p.y); }
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    static float G(float x, float z) { float best = 0; foreach (var h in Physics.RaycastAll(new Vector3(C.x + x, 400, C.z + z), Vector3.down, 800)) if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y); return best; }
    static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = new Bounds(g.transform.position, Vector3.zero); if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); } return b; }
    static float SegDist(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); return Vector2.Distance(p, a + d * t); }
    static Transform Group(string n, Transform p) { var g = new GameObject(n).transform; g.SetParent(p, false); return g; }

    static GameObject Put(GameObject pf, string name, Transform parent, float x, float z, float yaw, float size, bool byHeight = false, bool collide = false, float y = Y, float sink = 0)
    {
        if (pf == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent); go.name = name;
        go.transform.position = W(x, y, z); go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
        var b0 = B(go); float cur = byHeight ? b0.size.y : Mathf.Max(b0.size.x, b0.size.z); if (cur > 0.001f) go.transform.localScale = Vector3.one * (size / cur);
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var b = B(go); go.transform.position += new Vector3(C.x + x - b.center.x, y - sink - b.min.y, C.z + z - b.center.z);
        if (!collide) foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        return go;
    }
    static GameObject Prim(PrimitiveType t, string n, Transform p, Vector3 pos, Vector3 scale, Quaternion rot, Material m, bool collide = false)
    {
        var g = GameObject.CreatePrimitive(t); g.name = n; g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m; if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
    }
    static GameObject Cube(string n, Transform p, Vector3 pos, Vector3 size, Quaternion rot, Material m) { return Prim(PrimitiveType.Cube, n, p, pos, size, rot, m); }
    static GameObject Ball(string n, Transform p, Vector3 pos, Vector3 scale, Quaternion rot, Material m)
    {
        var g = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = scale;
        g.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/Story_LowPolyBall.asset"); g.GetComponent<Renderer>().sharedMaterial = m; return g;
    }
    static void Beam(string n, Transform p, Vector3 a, Vector3 b, float dia, Material m)
    { var d = b - a; Prim(PrimitiveType.Cylinder, n, p, (a + b) * 0.5f, new Vector3(dia, d.magnitude * 0.5f, dia), Quaternion.FromToRotation(Vector3.up, d.normalized), m); }
    static void Ring(string n, Transform p, Vector3 centre, Vector3 a1, Vector3 a2, float radius, float dia, Material m, int steps = 14)
    { for (int k = 0; k < steps; k++) { float a = k * Mathf.PI * 2f / steps, b = (k + 1) * Mathf.PI * 2f / steps; Beam(n, p, centre + (a1 * Mathf.Cos(a) + a2 * Mathf.Sin(a)) * radius, centre + (a1 * Mathf.Cos(b) + a2 * Mathf.Sin(b)) * radius, dia, m); } }
    static Material Mat(string name, string shader, Color color, Texture2D map = null)
    {
        string path = Mats + "Environment/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color); if (map != null) m.SetTexture("_BaseMap", map); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(m); return m;
    }
    static Material Lit(string name, Color c) { return Mat(name, "Universal Render Pipeline/Lit", c); }
    static Material Unlit(string name, Color c, string texture = null) { return Mat(name, "Universal Render Pipeline/Unlit", c, texture == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + texture)); }
    static Material Additive(string name, Color c, string texture)
    {
        var m = Mat(name, "Universal Render Pipeline/Particles/Unlit", c, AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + texture));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; EditorUtility.SetDirty(m); return m;
    }
    static void Halo(Transform p, Vector3 pos, float size, Material m)
    {
        var go = new GameObject("Halo", typeof(ParticleSystem)); go.transform.SetParent(p, false); go.transform.position = pos;
        var ps = go.GetComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = true; main.prewarm = true; main.duration = 2f; main.startLifetime = 2f; main.startSpeed = 0f; main.startSize = size; main.startColor = Color.white; main.maxParticles = 4;
        var em = ps.emission; em.rateOverTime = 1f; var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.35f, 0), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0.35f, 1) }); col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; ps.Play();
    }
    static void Anchor(Transform p, string name, Vector2 at, Vector2 look)
    { var t = Group(name, p); t.position = W(at, 0.09f); var d = new Vector3(look.x - at.x, 0, look.y - at.y); if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized); }
    static void StoryCam(Transform p, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = Group(name, p).gameObject; go.transform.position = pos; go.transform.LookAt(look);
        var c = go.AddComponent<Camera>(); c.fieldOfView = fov; c.farClipPlane = 600f; c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Camera.main ? Camera.main.backgroundColor : new Color(0.62f, 0.46f, 0.42f);
        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true;
        go.SetActive(false);
    }
    static Transform Pickup(Transform p, string name, Vector2 at, Vector3 size)
    {
        var g = Group(name, p); g.position = W(at, Y);
        var col = g.gameObject.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = new Vector3(0, size.y * 0.5f, 0); col.size = size; return g;
    }
    static Material Veil(string name, Color c, string texture)
    {
        var m = Mat(name, "Universal Render Pipeline/Particles/Unlit", c, AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + texture));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; EditorUtility.SetDirty(m); return m;
    }

    [MenuItem("Tools/Environment Art/Detail Day 17 Stormy Evening")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay17_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_17_StormyEvening").transform;
        var wp = GameObject.Find("WP_Day_17_StormyEvening"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(1717);
        foreach (var n in new[] { "Shelter_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
        {
            bool hide = t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing";
            for (var p = t; p != null && p != day; p = p.parent) if (p.name == "Roadside_Shelter") hide = true;
            if (hide) foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;      // colliders stay: the new shelter stands on the same posts
        }
        var area = Group("Shelter_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal"); var rope = M("M_Env_PathLight");
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var weatherL = Lit("M_Story_WeatheredWoodLight", new Color(0.58f, 0.47f, 0.34f)); var logM = Lit("M_Story_CabinLog", new Color(0.5f, 0.35f, 0.22f));
        var roof = Lit("M_Story_Shingle", new Color(0.34f, 0.2f, 0.15f)); var roofL = Lit("M_Story_ShingleLight", new Color(0.46f, 0.27f, 0.19f)); var burlap = Lit("M_Story_Burlap", new Color(0.66f, 0.5f, 0.28f)); var cloth = Lit("M_Story_Blanket", new Color(0.55f, 0.2f, 0.16f));
        var moss = Lit("M_Story_Moss", new Color(0.3f, 0.45f, 0.18f)); var dark = Lit("M_Story_PostSlot", new Color(0.06f, 0.04f, 0.03f)); var jar = Lit("M_Story_JarGlass", new Color(0.45f, 0.68f, 0.7f)); jar.SetFloat("_Smoothness", 0.75f);
        var bark = Lit("M_Story_Bark", new Color(0.3f, 0.2f, 0.12f)); var cut = Lit("M_Story_LogEnd", new Color(0.78f, 0.58f, 0.34f)); var bulbOff = Lit("M_Story_BulbOff", new Color(0.42f, 0.38f, 0.3f));
        var cloudM = Unlit("M_Story_StormCloud", new Color(0.2f, 0.22f, 0.28f)); var cloudL = Unlit("M_Story_StormCloudLight", new Color(0.28f, 0.3f, 0.37f));
        var signM = Unlit("M_Story_ShelterSign", new Color(0.84f, 0.8f, 0.74f), "T_Story_ShelterSign.png");
        var glow = Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f)); var warm = Unlit("M_Story_DoorWarm", new Color(1.5f, 0.78f, 0.28f));
        var haloGold = Additive("M_Story_Halo", new Color(1.6f, 1.05f, 0.35f, 0.75f), "T_Story_Halo.png"); var spill = Additive("M_Story_LightSpill", new Color(1.0f, 0.55f, 0.16f, 0.5f), "T_Story_Halo.png");
        var rainM = Veil("M_Story_Rain", new Color(0.78f, 0.86f, 1.0f, 0.55f), "T_Story_RainStreak.png"); var ringM = Veil("M_Story_Splash", new Color(0.82f, 0.9f, 1.0f, 0.5f), "T_Story_SplashRing.png"); var bowM = Veil("M_Story_Rainbow", new Color(1.1f, 1.1f, 1.1f, 0.85f), "T_Story_Rainbow.png");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab"); var litter = P(Dir + "Env_Cover_LeafLitter.prefab");
        var lantern = P(FCP + "FCP_Lantern_Type1_Color1.prefab"); var crate = P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab"); var barrel = P(FCP + "FCP_Barrel_Type1_Color1.prefab");

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;

        // ---------- places ----------
        var road = new[] { new Vector2(41.2f, -7.7f), new Vector2(23.2f, -4.6f), new Vector2(1.8f, -0.4f), new Vector2(-1.7f, -0.4f), new Vector2(-18.3f, -4.6f), new Vector2(-43.2f, -14.3f) };
        System.Func<Vector2, float> roadDist = q => { float best = 999; for (int i = 0; i + 1 < road.Length; i++) best = Mathf.Min(best, SegDist(q, road[i], road[i + 1])); return best; };
        var pathA = new Vector2(-6.9f, 2.0f); var pathB = new Vector2(-2.3f, 6.0f); var signAt = new Vector2(4.8f, 3.6f); var stackAt = new Vector2(3.75f, 8.9f); var lookAt = new Vector2(2.4f, 1.6f);
        var wood3 = new[] { new Vector2(-1.1f, 6.1f), new Vector2(0.5f, 4.7f), new Vector2(2.5f, 5.9f) }; var crateAt = new Vector2(3.7f, 6.8f); var sackAt = new Vector2(-1.0f, 3.9f);

        // ---------- clear the shelter yard and the sight lines ----------
        var focus = new[] { new Vector2(0, 7.4f), new Vector2(-1.8f, 9.2f), new Vector2(1.8f, 9.2f), new Vector2(0, 5.2f), new Vector2(3.5f, 6.8f), pathA, pathB, new Vector2(-4.6f, 4.0f), lookAt, new Vector2(6.5f, 0.6f) };
        var views = new[] { new[] { new Vector2(5.4f, -6.8f), new Vector2(0, 8f) }, new[] { new Vector2(3.6f, 3.8f), new Vector2(0.5f, 9f) }, new[] { new Vector2(6f, 0.4f), new Vector2(0, 6.5f) }, new[] { new Vector2(0.2f, 1.8f), new Vector2(0, 9.4f) }, new[] { new Vector2(-11.2f, -1.6f), new Vector2(-3.4f, 4.8f) }, new[] { new Vector2(6.8f, 0.6f), new Vector2(-0.2f, 8.8f) }, new[] { new Vector2(6.4f, 18.4f), new Vector2(-1.5f, -34f) } };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            bool puddle = t.name.StartsWith("Puddle");
            if (!(veg && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) && !(puddle && veg)) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 40 || Mathf.Abs(q.y) > 42) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.Contains("Mush") || t.name.StartsWith("Tree"); bool cut2 = false; float m = tree ? 3.0f : 0.5f;
            if (q.x > -4.2f - m && q.x < 5.6f + m && q.y > 3.0f - m && q.y < 11.4f + m * 0.6f) cut2 = true;            // shelter and yard
            if (SegDist(q, pathA, pathB) < 1.8f + m * 0.6f || Vector2.Distance(q, signAt) < 1.2f + m * 0.6f || Vector2.Distance(q, stackAt) < 1.2f + m * 0.6f || Vector2.Distance(q, lookAt) < 1.8f + m) cut2 = true;
            if (roadDist(q) < (tree ? 4.4f : 2.9f) && q.x > -16f && q.x < 16f) cut2 = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float sd = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 15f && sd < 4.0f) cut2 = true; }
                for (int i = 0; i < views.Length; i++) if (SegDist(q, views[i][0], views[i][1]) < (i == views.Length - 1 ? 7.0f : 4.0f)) cut2 = true;
            }
            if (puddle) cut2 = Mathf.Abs(q.x) < 3.2f && q.y > 6.8f && q.y < 11f;
            if (cut2) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // ---------- the shelter, on the greybox posts: open timber frame in front, shingled roof over the back ----------
        var hut = Group("Old_Shelter", area);
        System.Func<float, float> roofY = z => 2.74f + (z - 7.45f) * 0.12f;
        foreach (var x in new[] { -2.4f, 2.4f }) foreach (var z in new[] { 7.7f, 10.3f })
        {
            Beam("Post", hut, W(x, -0.05f, z), W(x, roofY(z) - 0.05f, z), 0.26f, logM); Cube("Post_Foot", hut, W(x, 0.1f, z), new Vector3(0.46f, 0.2f, 0.46f), Quaternion.identity, weather);
            Beam("Brace", hut, W(x, roofY(z) - 0.6f, z), W(x - Mathf.Sign(x) * 0.55f, roofY(z) - 0.08f, z), 0.1f, weather);
        }
        foreach (var z in new[] { 7.7f, 10.3f }) Beam("Cross_Beam", hut, W(-2.75f, roofY(z), z), W(2.75f, roofY(z), z), 0.2f, weather);
        for (int i = 0; i < 6; i++) { float x = -2.75f + i * 1.1f; Beam("Rafter", hut, W(x, roofY(7.45f) + 0.08f, 7.45f), W(x, roofY(10.85f) + 0.08f, 10.85f), 0.13f, logM); }
        var slope = Quaternion.Euler(-6.9f, 0, 0);
        for (int row = 0; row < 3; row++)
        {
            float z = 9.82f + row * 0.46f;
            for (int i = 0; i < 8; i++) Cube("Shingle", hut, W(-2.68f + i * 0.766f, roofY(z) + 0.2f + row * 0.012f, z + R(-0.03f, 0.03f)), new Vector3(0.74f, 0.07f, 0.54f), slope * Quaternion.Euler(0, R(-3, 3), 0), (i + row) % 3 == 0 ? roofL : roof);
        }
        for (int i = 0; i < 5; i++) Ball("Roof_Moss", hut, W(R(-2.6f, 2.6f), roofY(10.4f) + 0.26f, R(10.1f, 10.8f)), new Vector3(R(0.3f, 0.6f), 0.1f, R(0.25f, 0.45f)), Quaternion.identity, moss);
        Cube("Loose_Board", hut, W(2.2f, roofY(8.1f) + 0.18f, 8.1f), new Vector3(0.9f, 0.06f, 0.3f), slope * Quaternion.Euler(0, 28f, 0), roof);
        for (int k = 0; k < 9; k++) Cube("Back_Plank", hut, W(0, 0.16f + k * 0.32f, 10.34f), new Vector3(5.0f, 0.3f, 0.14f), Quaternion.identity, k % 2 == 0 ? weather : logM);
        for (int i = 0; i < 12; i++) Cube("Floor_Board", hut, W(-2.2f + i * 0.4f, 0.028f, 8.95f), new Vector3(0.38f, 0.04f, 2.7f), Quaternion.identity, i % 3 == 0 ? weatherL : weather).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        foreach (var x in new[] { -2.47f, 2.47f })      // side walls with a window opening
        {
            for (int k = 0; k < 3; k++) Cube("Side_Plank", hut, W(x, 0.18f + k * 0.34f, 9.6f), new Vector3(0.13f, 0.32f, 1.5f), Quaternion.identity, k % 2 == 0 ? weather : logM);
            Cube("Side_Header", hut, W(x, 2.14f, 9.6f), new Vector3(0.13f, 0.4f, 1.5f), Quaternion.identity, weather);
            foreach (var z in new[] { 8.96f, 10.18f }) Cube("Window_Jamb", hut, W(x, 1.48f, z), new Vector3(0.16f, 0.96f, 0.24f), Quaternion.identity, logM);
            Cube("Window_Sill", hut, W(x, 1.02f, 9.57f), new Vector3(0.3f, 0.09f, 1.1f), Quaternion.identity, woodL);
            var col = new GameObject("Side_Wall_Collider", typeof(BoxCollider)); col.transform.SetParent(hut, false); col.transform.position = W(x, 1.15f, 9.6f); col.GetComponent<BoxCollider>().size = new Vector3(0.18f, 2.3f, 1.5f);
        }
        // old supplies
        var supplies = Group("Old_Supplies", area);
        Cube("Bench_Seat", supplies, W(0.1f, 0.52f, 9.86f), new Vector3(4.0f, 0.1f, 0.66f), Quaternion.identity, woodL);
        foreach (var x in new[] { -1.7f, 0.1f, 1.9f }) Cube("Bench_Leg", supplies, W(x, 0.24f, 9.86f), new Vector3(0.14f, 0.48f, 0.56f), Quaternion.identity, weather);
        Cube("Folded_Blanket", supplies, W(-1.35f, 0.68f, 9.86f), new Vector3(0.9f, 0.2f, 0.5f), Quaternion.Euler(0, 6f, 0), cloth); Cube("Blanket_Stripe", supplies, W(-1.35f, 0.79f, 9.86f), new Vector3(0.2f, 0.02f, 0.52f), Quaternion.Euler(0, 6f, 0), rope);
        Cube("Shelf", supplies, W(0.2f, 1.62f, 10.14f), new Vector3(3.2f, 0.08f, 0.3f), Quaternion.identity, woodD);
        for (int i = 0; i < 6; i++) { float x = -1.1f + i * 0.52f; if (i == 3) { Cube("Old_Tin", supplies, W(x, 1.82f, 10.13f), new Vector3(0.34f, 0.3f, 0.2f), Quaternion.Euler(0, 8f, 0), cloth); continue; } Prim(PrimitiveType.Cylinder, "Jar", supplies, W(x, 1.82f, 10.12f), new Vector3(0.2f, 0.15f, 0.2f), Quaternion.identity, i % 2 == 0 ? jar : burlap); Prim(PrimitiveType.Cylinder, "Jar_Lid", supplies, W(x, 1.99f, 10.12f), new Vector3(0.14f, 0.025f, 0.14f), Quaternion.identity, woodD); }
        Put(barrel, "Water_Barrel", supplies, -3.35f, 10.1f, 0, 1.05f, true, true, 0.0f);
        Put(crate, "Supply_Crate", supplies, 1.8f, 9.8f, 8f, 0.55f, false, false, 0.57f);
        Beam("Walking_Stick", supplies, W(-2.15f, 0.04f, 10.1f), W(-2.25f, 1.55f, 10.22f), 0.07f, woodL);
        // roadside sign
        Beam("Sign_Post", area, W(signAt, -0.1f), W(signAt, 1.35f), 0.16f, weather);
        var fq = Quaternion.LookRotation(new Vector3(-0.5f, 0, -0.866f));
        Cube("Shelter_Sign", area, W(signAt, 1.55f), new Vector3(1.5f, 0.6f, 0.09f), fq, woodD);
        foreach (var k in new[] { -1f, 1f }) Prim(PrimitiveType.Quad, "Shelter_Sign_Face", area, W(signAt, 1.55f) + fq * Vector3.forward * (0.05f * k), new Vector3(1.44f, 0.54f, 1), fq * Quaternion.Euler(0, k > 0 ? 180f : 0f, 0), signM);

        // ---------- Beat 1 (opening): rain begins to fall ----------
        var b1 = Group("Beat1_Opening_RainBegins", story);
        var rain = Group("Rain_Falling", b1);
        {
            var go = new GameObject("Rain", typeof(ParticleSystem)); go.transform.SetParent(rain, false); go.transform.position = W(-0.5f, 13f, 2.0f); go.transform.rotation = Quaternion.identity;
            var ps = go.GetComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.useAutoRandomSeed = false; ps.randomSeed = 17;
            var main = ps.main; main.loop = true; main.prewarm = true; main.duration = 4f; main.startLifetime = 0.82f; main.startSpeed = 0f; main.startSize = 0.07f; main.maxParticles = 1600; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 1300f; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(34f, 0.5f, 30f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(-2.2f); vel.y = new ParticleSystem.MinMaxCurve(-15.8f); vel.z = new ParticleSystem.MinMaxCurve(-0.8f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 10f; r.velocityScale = 0f; r.sharedMaterial = rainM; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; ps.Play();
            var sg = new GameObject("Rain_Splashes", typeof(ParticleSystem)); sg.transform.SetParent(rain, false); sg.transform.position = W(-0.5f, 0.1f, 1.0f);
            var sp = sg.GetComponent<ParticleSystem>(); sp.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); sp.useAutoRandomSeed = false; sp.randomSeed = 71;
            var sm = sp.main; sm.loop = true; sm.prewarm = true; sm.duration = 2f; sm.startLifetime = 0.45f; sm.startSpeed = 0f; sm.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f); sm.maxParticles = 260; sm.simulationSpace = ParticleSystemSimulationSpace.World;
            var se = sp.emission; se.rateOverTime = 420f; var ss = sp.shape; ss.shapeType = ParticleSystemShapeType.Box; ss.scale = new Vector3(30f, 0.01f, 11f);
            var sz = sp.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.25f, 1, 1f));
            var sc = sp.colorOverLifetime; sc.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0f, 1) }); sc.color = g;
            var sr = sg.GetComponent<ParticleSystemRenderer>(); sr.renderMode = ParticleSystemRenderMode.HorizontalBillboard; sr.sharedMaterial = ringM; sr.shadowCastingMode = ShadowCastingMode.Off; sr.receiveShadows = false; sp.Play();
        }
        var mood = Group("Storm_Mood", b1);
        {
            string path = Mats + "Environment/VP_Story_Storm.asset"; var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!profile) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
            UnityEngine.Rendering.Universal.ColorAdjustments ca;
            if (!profile.TryGet(out ca)) { ca = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true); ca.name = "ColorAdjustments"; AssetDatabase.AddObjectToAsset(ca, profile); }
            ca.postExposure.Override(-0.32f); ca.saturation.Override(-24f); ca.colorFilter.Override(new Color(0.76f, 0.84f, 1.0f)); EditorUtility.SetDirty(ca); EditorUtility.SetDirty(profile);
            var vg = new GameObject("Storm_Volume", typeof(Volume)); vg.transform.SetParent(mood, false); var v = vg.GetComponent<Volume>(); v.isGlobal = true; v.priority = 20f; v.sharedProfile = profile;
        }
        mood.gameObject.SetActive(false);      // global grade: gameplay turns it on for this day only

        // ---------- Beat 2 (arm raise): the lantern goes up inside the shelter ----------
        var b2 = Group("Beat2_ArmRaise_HangLantern", story);
        var hookTop = W(0.7f, roofY(8.9f) + 0.02f, 8.9f); var hookEnd = W(0.7f, 2.32f, 8.9f);
        Beam("Lantern_Beam", b2, W(-2.7f, roofY(8.9f) + 0.01f, 8.9f), W(2.7f, roofY(8.9f) + 0.01f, 8.9f), 0.11f, logM);
        Beam("Hook_Chain", b2, hookTop, hookEnd, 0.04f, metal); Ring("Hook", b2, hookEnd + Vector3.down * 0.06f, Vector3.right, Vector3.up, 0.07f, 0.025f, metal, 8);
        var onBench = Pickup(b2, "Pickup_Lantern", new Vector2(0.75f, 9.75f), new Vector3(0.7f, 1.3f, 0.7f));
        Put(lantern, "Lantern_On_Bench", onBench, 0.75f, 9.75f, 20f, 0.6f, true, false, 0.575f);
        var hung = Group("Lantern_Hung", b2);
        Put(lantern, "Lantern", hung, 0.7f, 8.9f, 20f, 0.62f, true, false, 1.64f);
        Ball("Lantern_Flame", hung, W(0.7f, 1.93f, 8.9f), new Vector3(0.16f, 0.22f, 0.16f), Quaternion.identity, glow); Halo(hung, W(0.7f, 1.93f, 8.9f), 1.5f, haloGold);
        { var li = new GameObject("Lantern_Light", typeof(Light)); li.transform.SetParent(hung, false); li.transform.position = W(0.7f, 1.9f, 8.7f); var l = li.GetComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.66f, 0.28f); l.range = 5f; l.intensity = 5f; l.shadows = LightShadows.None; }
        hung.gameObject.SetActive(false);

        // ---------- Beat 3 (squat): fallen firewood and supplies ----------
        var b3 = Group("Beat3_Squat_FirewoodSupplies", story);
        System.Action<Transform, Vector3, float, float, float> log = (g, at, yaw, len, dia) =>
        {
            var d = Quaternion.Euler(0, yaw, 0) * Vector3.right * (len * 0.5f); Beam("Firewood", g, at - d, at + d, dia, bark);
            foreach (var s in new[] { -1f, 1f }) Prim(PrimitiveType.Cylinder, "Log_End", g, at + d * s * 1.01f, new Vector3(dia * 0.86f, 0.012f, dia * 0.86f), Quaternion.FromToRotation(Vector3.up, d.normalized), cut);
        };
        for (int i = 0; i < wood3.Length; i++)
        {
            var q = wood3[i]; var g = Pickup(b3, "Pickup_Firewood_" + (i + 1), q, new Vector3(1.2f, 0.6f, 1.2f)); float yaw = R(0, 180);
            for (int k = 0; k < 3; k++) log(g, W(q.x + R(-0.25f, 0.25f), 0.13f + k * 0.05f, q.y + (k - 1) * 0.24f), yaw + R(-45, 45), R(0.65f, 0.9f), R(0.17f, 0.22f));
        }
        var fallenCrate = Pickup(b3, "Pickup_Supplies_Crate", crateAt, new Vector3(1.3f, 0.8f, 1.3f));
        var cg = Put(crate, "Fallen_Crate", fallenCrate, crateAt.x, crateAt.y, 34f, 0.68f, false, false, 0.03f);
        for (int i = 0; i < 4; i++) Prim(PrimitiveType.Cylinder, "Spilled_Jar", fallenCrate, W(crateAt.x + R(-0.7f, 0.2f), 0.13f, crateAt.y - R(0.3f, 0.75f)), new Vector3(0.18f, 0.14f, 0.18f), Quaternion.Euler(90f, R(0, 180), 0), i % 2 == 0 ? jar : cloth);
        var sackG = Pickup(b3, "Pickup_Supplies_Sack", sackAt, new Vector3(1.1f, 0.7f, 1.1f));
        Ball("Dropped_Sack", sackG, W(sackAt, 0.25f), new Vector3(0.7f, 0.46f, 0.52f), Quaternion.Euler(0, 25f, 6f), burlap); Beam("Sack_Neck", sackG, W(sackAt.x + 0.28f, 0.24f, sackAt.y - 0.12f), W(sackAt.x + 0.5f, 0.2f, sackAt.y - 0.22f), 0.15f, burlap); Beam("Sack_Tie", sackG, W(sackAt.x + 0.36f, 0.13f, sackAt.y - 0.24f), W(sackAt.x + 0.42f, 0.34f, sackAt.y - 0.1f), 0.045f, woodD);
        var stack = Group("Firewood_Stacked", b3);
        for (int row = 0; row < 3; row++) for (int i = 0; i < 4 - row; i++) log(stack, W(stackAt.x, 0.13f + row * 0.2f, stackAt.y - 0.4f + i * 0.24f + row * 0.12f), 0f, 1.0f, 0.22f);
        foreach (var z in new[] { -0.62f, 0.58f }) Beam("Stack_Stake", stack, W(stackAt.x, -0.05f, stackAt.y + z), W(stackAt.x, 0.7f, stackAt.y + z), 0.1f, weather);
        stack.gameObject.SetActive(false);

        // ---------- Beat 4 (side bend): the side windows ----------
        var b4 = Group("Beat4_SideBend_SideWindows", story);
        var openW = Group("Shutters_Open", b4); var shut = Group("Shutters_Closed", b4);
        foreach (var s in new[] { -1f, 1f })
        {
            float x = s * 2.47f; string side = s < 0 ? "Left" : "Right";
            var og = Group("Window_" + side, openW); var cg2 = Group("Window_" + side, shut);
            foreach (var k in new[] { -1f, 1f })
            {
                float hz = 9.57f + k * 0.5f; var swing = Quaternion.Euler(0, s * k * -128f, 0);
                var hinge = W(x + s * 0.08f, 1.5f, hz); var leafDir = Quaternion.Euler(0, s * k * 128f, 0) * new Vector3(0, 0, -k);
                var lq = Quaternion.LookRotation(leafDir); var mid = hinge + leafDir * 0.25f;
                Cube("Shutter", og, mid, new Vector3(0.07f, 0.84f, 0.48f), lq, woodL); foreach (var h in new[] { -0.28f, 0.28f }) Cube("Shutter_Batten", og, mid + Vector3.up * h, new Vector3(0.1f, 0.09f, 0.46f), lq, woodD);
                var cm = W(x, 1.5f, 9.57f + k * 0.25f);
                Cube("Shutter", cg2, cm, new Vector3(0.08f, 0.86f, 0.49f), Quaternion.identity, woodL); foreach (var h in new[] { -0.28f, 0.28f }) Cube("Shutter_Batten", cg2, cm + Vector3.up * h, new Vector3(0.12f, 0.09f, 0.47f), Quaternion.identity, woodD);
            }
            Cube("Latch", cg2, W(x - s * 0.08f, 1.5f, 9.57f), new Vector3(0.05f, 0.07f, 0.24f), Quaternion.identity, metal);
        }
        shut.gameObject.SetActive(false);

        // ---------- Beat 5 (leg raise): puddles and fallen branches on the way ----------
        var b5 = Group("Beat5_LegRaise_PuddlesBranches", story); var way = Group("Muddy_Way", b5);
        var source = day.Find("Puddle_0"); var pmf = source ? source.GetComponent<MeshFilter>() : null; var pmr = source ? source.GetComponent<MeshRenderer>() : null;
        var mud = Lit("M_Story_MudDark", new Color(0.27f, 0.19f, 0.12f)); mud.SetFloat("_Smoothness", 0.45f); var wayDir = (pathB - pathA).normalized; var across = new Vector2(-wayDir.y, wayDir.x); float plen = Vector2.Distance(pathA, pathB);
        for (int i = 0; i < 60; i++) { var q = pathA + wayDir * R(0, plen) + across * R(-0.75f, 0.75f); Prim(PrimitiveType.Cylinder, "Mud_Patch", way, W(q, 0.012f + i * 0.00012f), new Vector3(R(0.35f, 0.85f), 0.004f, R(0.35f, 0.85f)), Quaternion.Euler(0, R(0, 180), 0), mud).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
        foreach (var t in new[] { 0.1f, 0.5f, 0.9f })
        {
            var q = pathA + wayDir * (plen * t) + across * (t == 0.5f ? 0.2f : -0.15f);
            if (!pmf || !pmr) break;
            var g = new GameObject("Path_Puddle", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(way, false); g.transform.position = W(q, 0.036f); g.transform.rotation = Quaternion.Euler(source.eulerAngles.x, R(0, 360), source.eulerAngles.z);
            var sb0 = pmf.sharedMesh.bounds.size; float s = 1.7f / Mathf.Max(sb0.x, sb0.z); g.transform.localScale = new Vector3(s, Mathf.Min(s, 0.012f / Mathf.Max(sb0.y, 0.001f)), s);
            g.GetComponent<MeshFilter>().sharedMesh = pmf.sharedMesh; g.GetComponent<MeshRenderer>().sharedMaterials = pmr.sharedMaterials; g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        foreach (var t in new[] { 0.32f, 0.68f })
        {
            var q = pathA + wayDir * (plen * t); var a = q - across * 1.15f; var b = q + across * 1.1f + wayDir * 0.2f;
            Beam("Fallen_Branch", way, W(a, 0.13f), W(b, 0.17f), 0.2f, bark);
            for (int k = 0; k < 4; k++) { var s0 = Vector2.Lerp(a, b, 0.18f + k * 0.22f); var tip = s0 + wayDir * (k % 2 == 0 ? 0.55f : -0.5f) + across * R(0.1f, 0.4f); Beam("Branch_Twig", way, W(s0, 0.15f), W(tip, R(0.12f, 0.34f)), 0.07f, bark); Put(litter, "Branch_Leaves", way, tip.x, tip.y, R(0, 360), 0.55f, false, false, 0.08f); }
        }
        foreach (var t in new[] { 0.02f, 0.98f }) foreach (var s in new[] { -1f, 1f }) { var q = pathA + wayDir * (plen * t) + across * (s * 1.1f); Put(rocks[(int)R(0, 4.99f)], "Way_Stone", way, q.x, q.y, R(0, 360), R(0.32f, 0.5f), false, false, 0.02f, 0.05f); }

        // ---------- Beat 6 (jumping jacks): the shelter's warm lights ----------
        var b6 = Group("Beat6_JumpingJacks_WarmLights", story);
        var wire = Group("Light_String", b6); var off = Group("Lights_Off", b6); var onL = Group("Lights_On", b6);
        var bulbs = new List<Vector3>();
        for (int i = 0; i <= 8; i++) { float x = -2.3f + i * 0.575f; bulbs.Add(W(x, roofY(7.6f) - 0.2f - Mathf.Sin(i * Mathf.PI / 4f) * Mathf.Sin(i * Mathf.PI / 4f) * 0.14f, 7.56f)); }
        for (int i = 0; i + 1 < bulbs.Count; i++) Beam("String", wire, bulbs[i] + Vector3.up * 0.09f, bulbs[i + 1] + Vector3.up * 0.09f, 0.022f, dark);
        foreach (var x in new[] { -2.2f, 2.2f }) { bulbs.Add(W(x, 2.05f, 10.2f)); Cube("Wall_Lamp_Bracket", wire, W(x, 2.22f, 10.22f), new Vector3(0.2f, 0.06f, 0.2f), Quaternion.identity, metal); }
        foreach (var at in bulbs) { Ball("Bulb_Dim", off, at, Vector3.one * 0.11f, Quaternion.identity, bulbOff); Ball("Bulb_Lit", onL, at, Vector3.one * 0.19f, Quaternion.identity, glow); Halo(onL, at, 0.7f, haloGold); }
        foreach (var at in new[] { W(-1.5f, 2.2f, 7.9f), W(1.5f, 2.2f, 7.9f), W(-1.2f, 1.9f, 9.5f), W(1.4f, 1.9f, 9.5f) }) { var li = new GameObject("Warm_Light", typeof(Light)); li.transform.SetParent(onL, false); li.transform.position = at; var l = li.GetComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.64f, 0.26f); l.range = 5.5f; l.intensity = 6f; l.shadows = LightShadows.None; }
        foreach (var at in new[] { new Vector3(0f, 0.085f, 8.4f), new Vector3(-1.2f, 0.08f, 7.4f), new Vector3(1.4f, 0.075f, 7.2f) }) { var q = Prim(PrimitiveType.Quad, "Light_On_Ground", onL, W(at.x, at.y, at.z), new Vector3(4.4f, 3.8f, 1), Quaternion.Euler(90f, 0, 0), spill); q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
        onL.gameObject.SetActive(false);

        // ---------- Beat 7 (closing): the rain stops and a rainbow stands over the hills ----------
        var b7 = Group("Beat7_Closing_Rainbow", story);
        var bow = Group("Rainbow", b7);
        { var q = Prim(PrimitiveType.Quad, "Rainbow_Arc", bow, W(-7f, 17f, -82f), new Vector3(70f, 35f, 1), Quaternion.Euler(0, 180f + 6f, 0), bowM); q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
        bow.gameObject.SetActive(false);
        var drips = Group("Viewing_Stone", b7);
        for (int i = 0; i < 7; i++) { float a = i * 51f * Mathf.Deg2Rad; Put(i % 3 == 0 ? flowers : rocks[i % 5], "View_Edge", drips, lookAt.x + Mathf.Cos(a) * 0.95f, lookAt.y + Mathf.Sin(a) * 0.8f, R(0, 360), i % 3 == 0 ? 0.55f : 0.24f, false, false, 0.03f, 0.04f); }

        // ---------- storm clouds over the southern hills (outside the walking area) ----------
        var clouds = Group("Storm_Clouds", b1);
        for (int c = 0; c < 15; c++)
        {
            var centre = new Vector3(-62f + c * 9.2f + R(-3f, 3f), R(29f, 40f), R(-104f, -86f));
            for (int k = 0; k < 6; k++) { var at = centre + new Vector3(R(-6f, 6f), R(-1.6f, 1.8f), R(-3f, 3f)); var g = Ball("Cloud", clouds, W(at.x, at.y, at.z), new Vector3(R(8f, 13f), R(3.2f, 5.4f), R(5f, 8f)), Quaternion.Euler(0, R(0, 90), 0), k % 3 == 0 ? cloudL : cloudM); g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; g.GetComponent<Renderer>().receiveShadows = false; }
        }

        // ---------- planting ----------
        var plants = Group("Planting", area);
        for (int i = 0; i < 520; i++)
        {
            var q = new Vector2(R(-15f, 14f), R(-11f, 17f)); float rd = roadDist(q);
            if (rd < 2.9f || SegDist(q, pathA, pathB) < 1.4f) continue;
            if (q.x > -4.4f && q.x < 5.4f && q.y > 2.9f && q.y < 11.2f) continue;
            if (Vector2.Distance(q, signAt) < 1.0f || Vector2.Distance(q, lookAt) < 1.5f || Vector2.Distance(q, stackAt) < 1.1f) continue;
            bool near = rd < 5f || (q.x > -9f && q.x < 9f && q.y > 0f && q.y < 12f);
            Put(i % 7 == 0 ? flowers : (!near && i % 13 == 0 ? bushes[i % 3] : (i % 5 == 0 ? fern : (!near && i % 3 == 0 ? tall : tuft))), "Shelter_Plant", plants, q.x, q.y, R(0, 360), R(0.55f, 1.0f), false, false, G(q.x, q.y), 0.04f);
        }
        for (int i = 0; i < 14; i++) { var q = new Vector2(R(-3.8f, 5.2f), R(3.1f, 7.3f)); Put(litter, "Yard_Leaves", plants, q.x, q.y, R(0, 360), R(0.5f, 0.9f), false, false, 0.015f); }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_SpotShelter", new Vector2(6.6f, 0.4f), new Vector2(0f, 8.5f));
        Anchor(spots, "Spot_Beat2_HangLantern", new Vector2(0.7f, 8.2f), new Vector2(0.7f, 9.2f));
        Anchor(spots, "Spot_Beat3_GatherWood", new Vector2(1.4f, 5.7f), wood3[1]);
        Anchor(spots, "Spot_Beat4_LeftWindow", new Vector2(-1.6f, 9.0f), new Vector2(-2.6f, 9.57f));
        Anchor(spots, "Spot_Beat4_RightWindow", new Vector2(1.7f, 9.0f), new Vector2(2.7f, 9.57f));
        Anchor(spots, "Spot_Beat5_WayStart", pathA, pathB);
        Anchor(spots, "Spot_Beat5_WayEnd", pathB, new Vector2(0f, 8f));
        Anchor(spots, "Spot_Beat6_WarmLights", new Vector2(-0.2f, 5.9f), new Vector2(0f, 9f));
        Anchor(spots, "Spot_Beat7_SeeRainbow", lookAt, new Vector2(-5f, -40f));
        var storm = new Color(0.27f, 0.3f, 0.38f); var clear = new Color(0.5f, 0.68f, 0.86f);
        System.Action<string, Vector3, Vector3, float, Color> cam = (n, pos, look, fov, bg) => { StoryCam(cams, n, pos, look, fov); cams.Find(n).GetComponent<Camera>().backgroundColor = bg; };
        cam("Cam_D17_Opening", W(5.4f, 4.4f, -6.8f), W(-0.2f, 1.5f, 8.4f), 44f, storm);
        cam("Cam_D17_Lantern", W(3.6f, 2.9f, 3.9f), W(0.4f, 1.6f, 9.1f), 42f, storm);
        cam("Cam_D17_Firewood", W(6.2f, 4.8f, 0.2f), W(0.5f, 0.2f, 6.4f), 48f, storm);
        cam("Cam_D17_Windows", W(0.1f, 3.7f, 2.4f), W(0f, 1.2f, 9.4f), 50f, storm);
        cam("Cam_D17_Puddles", W(-11.4f, 4.4f, -1.4f), W(-3.6f, 0.3f, 4.7f), 44f, storm);
        cam("Cam_D17_WarmLights", W(2.9f, 3.6f, 0.3f), W(-0.2f, 1.4f, 8.8f), 46f, storm);
        cam("Cam_D17_Closing", W(6.6f, 4.8f, 18.6f), W(-5f, 8.0f, -60f), 52f, clear);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day17 built; cleared=" + cleared;
    }
}
#endif
