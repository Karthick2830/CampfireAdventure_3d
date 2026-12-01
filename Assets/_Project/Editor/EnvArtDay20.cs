#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 20 "Finally Home", laid out to the storyboard: the home and the repaired pickup, the garden gate, the bag, the
// familiar garden, the final steps, the welcome lights, the glowing windows and the look back over the journey. No gameplay scripts or animations: later gameplay finds the props under
// Day_20_FinallyHome/Story_Beats and switches the "before / after" objects. Re-runnable (rebuilds "Home_Area",
// "Story_Beats" and "Story_Cameras").
public static class EnvArtDay20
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
    [MenuItem("Tools/Environment Art/Detail Day 20 Finally Home")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay20_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_20_FinallyHome").transform;
        var wp = GameObject.Find("WP_Day_20_FinallyHome"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(2020);
        foreach (var n in new[] { "Home_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
        {
            bool hide = t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || t.name == "Home_Entrance_Marker_Yellow" || t.name == "Porch_Light_Yellow" || t.name.StartsWith("Garden_Bush_") || (t.parent && t.parent.name == "Garden_Gate");
            if (hide) foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;      // colliders stay: the new gate, door and bushes stand in their places
        }
        var area = Group("Home_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal"); var rope = M("M_Env_PathLight");
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var weatherL = Lit("M_Story_WeatheredWoodLight", new Color(0.58f, 0.47f, 0.34f)); var logM = Lit("M_Story_CabinLog", new Color(0.5f, 0.35f, 0.22f));
        var stone = Lit("M_Story_StepStone", new Color(0.62f, 0.6f, 0.54f)); var stoneD = Lit("M_Story_CulvertStone", new Color(0.42f, 0.4f, 0.36f)); var white = Lit("M_Story_PaintWhite", new Color(0.9f, 0.88f, 0.82f));
        var red = Lit("M_Story_PaintRed", new Color(0.68f, 0.16f, 0.1f)); var blue = Lit("M_Story_OverallBlue", new Color(0.12f, 0.24f, 0.55f)); var yellow = Lit("M_Story_ToolYellow", new Color(0.95f, 0.7f, 0.08f)); var green = Lit("M_Story_VegCabbage", new Color(0.55f, 0.76f, 0.34f)); var orange = Lit("M_Story_VegPumpkin", new Color(0.93f, 0.45f, 0.08f));
        var brass = Lit("M_Story_Brass", new Color(0.86f, 0.62f, 0.2f)); var dark = Lit("M_Story_PostSlot", new Color(0.06f, 0.04f, 0.03f)); var iron = Lit("M_Story_IronGreen", new Color(0.23f, 0.36f, 0.31f)); var bulbOff = Lit("M_Story_BulbOff", new Color(0.42f, 0.38f, 0.3f));
        var door = Lit("M_Story_HomeDoor", new Color(0.18f, 0.36f, 0.34f)); var soil = Lit("M_Story_Soil", new Color(0.3f, 0.2f, 0.12f)); var lawn = Lit("M_Story_Lawn", new Color(0.36f, 0.52f, 0.2f)); var gravel = Lit("M_Story_Gravel", new Color(0.55f, 0.47f, 0.36f)); var gravelD = Lit("M_Story_Ballast", new Color(0.45f, 0.43f, 0.4f));
        var water = Lit("M_Story_WellWater", new Color(0.12f, 0.3f, 0.4f)); water.SetFloat("_Smoothness", 0.85f);
        System.Func<string, string, Material> face = (n, tex) => Unlit(n, new Color(0.86f, 0.82f, 0.76f), tex);
        var bannerM = face("M_Story_WelcomeBanner", "T_Story_WelcomeBanner.png"); var plateM = face("M_Story_HomePlate", "T_Story_HomePlate.png");
        var finalM = Unlit("M_Story_FinalMessage", new Color(1.05f, 1.0f, 0.94f), "T_Story_FinalMessage.png"); var doneM = Unlit("M_Story_JourneyComplete", new Color(1.05f, 1.0f, 0.94f), "T_Story_JourneyComplete.png");
        var glow = Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f)); var pane = Unlit("M_Story_HomeWindow", new Color(2.6f, 1.45f, 0.42f)); var warm = Unlit("M_Story_DoorWarm", new Color(1.5f, 0.78f, 0.28f));
        var haloGold = Additive("M_Story_Halo", new Color(1.6f, 1.05f, 0.35f, 0.75f), "T_Story_Halo.png"); var haloFar = Additive("M_Story_HaloFar", new Color(1.2f, 0.85f, 0.35f, 0.4f), "T_Story_Halo.png"); var spill = Additive("M_Story_LightSpill", new Color(1.0f, 0.55f, 0.16f, 0.5f), "T_Story_Halo.png");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab");
        var lantern = P(FCP + "FCP_Lantern_Type1_Color1.prefab"); var backpack = P(FCP + "FCP_Backpack_Type1_Color1.prefab"); var barrel = P(FCP + "FCP_Barrel_Type1_Color1.prefab"); var bench = P(FCP + "FCP_Bench_Type1_Color1.prefab");

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;
        // the greybox lawn and drive keep their shapes and colliders, with softer colours
        System.Action<string, Material> restyle = (n, m) => { var o = day.Find(n); if (o) foreach (var r in o.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m; };
        restyle("Front_Garden_Lawn", lawn); restyle("Driveway", gravel); restyle("Driveway_Connector", gravel); restyle("Parking_Pad", gravel);

        // ---------- places ----------
        var road = new[] { new Vector2(15.4f, -41.7f), new Vector2(9.2f, -28.3f), new Vector2(4.6f, -18.3f), new Vector2(0.4f, -1.7f), new Vector2(0f, 1.5f) };
        System.Func<Vector2, float> roadDist = q => { float best = 999; for (int i = 0; i + 1 < road.Length; i++) best = Mathf.Min(best, SegDist(q, road[i], road[i + 1])); return best; };
        var bagAt = new Vector2(-1.75f, 3.3f); var bagByCar = new Vector2(13.1f, 6.8f); var carAt = new Vector2(15f, 10f); const float doorX = -0.5f;
        var lookL = new Vector2(-5.6f, 4.9f); var lookR = new Vector2(5.6f, 4.9f); var wellAt = new Vector2(-7.6f, 12.6f); var mailAt = new Vector2(3.7f, 0.55f);

        // ---------- clear the garden, the drive and the sight lines ----------
        var focus = new[] { new Vector2(0, -6f), new Vector2(0.6f, 0.3f), bagAt, lookL, lookR, new Vector2(0, 7.0f), new Vector2(0, 8.8f), new Vector2(0, 5.2f), bagByCar, carAt, new Vector2(10f, 6f) };
        var views = new[] { new[] { new Vector2(13f, -10f), new Vector2(2f, 8f) }, new[] { new Vector2(13f, -10f), carAt }, new[] { new Vector2(3.8f, -3.8f), new Vector2(-0.2f, 2f) }, new[] { new Vector2(5.2f, -4.8f), new Vector2(7f, 6.5f) }, new[] { new Vector2(0, -5f), new Vector2(0, 8f) }, new[] { new Vector2(-8f, -8f), new Vector2(0, 6.5f) }, new[] { new Vector2(0.6f, -7f), new Vector2(-0.4f, 8f) } };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 34 || q.y < -34 || q.y > 28) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.Contains("Mush") || t.name.StartsWith("Tree"); bool cut = false; float m = tree ? 3.0f : 0.5f;
            if (q.x > -10.2f - m * 0.5f && q.x < 10.2f + m * 0.5f && q.y > 1.2f - m * 0.5f && q.y < 9.6f + m * 0.5f) cut = true;          // front garden
            if (q.x > 9.8f - m && q.x < 19f + m && q.y > -13f && q.y < 15.5f + m * 0.5f && (tree || (q.x > 10.4f && q.x < 18.8f && q.y > 4.4f && q.y < 15.4f))) cut = true;      // drive and parking
            if (tree && Mathf.Abs(q.x) < 17f && q.y > -22f && q.y < 1.5f) cut = true;                                               // the long view back down the road
            if (roadDist(q) < (tree ? 5.0f : 3.4f) && q.y > -24f) cut = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float sd = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 15f && sd < 4.2f) cut = true; }
                for (int i = 0; i < views.Length; i++) if (SegDist(q, views[i][0], views[i][1]) < 4.2f) cut = true;
            }
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        // flowers of the greybox garden that stood on the walk and the steps are tucked away
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
        { if (t.name != "Env_Flower") continue; var q = t.position - C; if (Mathf.Abs(q.x) < 2.3f && q.z > 2f) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.enabled = false; }
        Physics.SyncTransforms();

        // ---------- the garden: familiar things ----------
        var garden = Group("Garden", area);
        foreach (var x in new[] { -6f, 6f }) { for (int i = 0; i < 3; i++) Put(bushes[i], "Garden_Bush", garden, x + (i - 1) * 0.7f, 8f + (i % 2) * 0.55f, R(0, 360), R(1.1f, 1.5f), false, false, 0.03f, 0.08f); }
        foreach (var x in new[] { -2.0f, 2.0f }) for (int i = 0; i < 9; i++) { var q = new Vector2(x + R(-0.18f, 0.18f), 2.3f + i * 0.72f); if (Vector2.Distance(q, bagAt) < 1.0f || q.y > 7.4f) continue; Put(i % 2 == 0 ? flowers : tuft, "Walk_Flower", garden, q.x, q.y, R(0, 360), R(0.5f, 0.75f), false, false, 0.03f, 0.02f); }
        Put(bench, "Garden_Bench", garden, -7.9f, 3.6f, 90f, 1.9f, false, true, 0.04f);
        // birdhouse
        var bird = Group("Birdhouse", garden); var bh = W(7.7f, 0, 3.1f);
        Beam("Bird_Post", bird, bh, bh + Vector3.up * 1.5f, 0.12f, weather); Cube("Bird_Box", bird, bh + Vector3.up * 1.72f, new Vector3(0.46f, 0.44f, 0.4f), Quaternion.Euler(0, 30f, 0), blue);
        foreach (var s in new[] { -1f, 1f }) Cube("Bird_Roof", bird, bh + Vector3.up * 2.02f + Quaternion.Euler(0, 30f, 0) * new Vector3(s * 0.16f, 0, 0), new Vector3(0.38f, 0.07f, 0.52f), Quaternion.Euler(0, 30f, 0) * Quaternion.Euler(0, 0, -s * 36f), red);
        Ball("Bird_Hole", bird, bh + Vector3.up * 1.74f + Quaternion.Euler(0, 30f, 0) * new Vector3(0, 0, -0.2f), new Vector3(0.13f, 0.13f, 0.05f), Quaternion.Euler(0, 30f, 0), dark);
        var bcol = new GameObject("Bird_Collider", typeof(CapsuleCollider)); bcol.transform.SetParent(bird, false); bcol.transform.position = bh; var bc = bcol.GetComponent<CapsuleCollider>(); bc.radius = 0.12f; bc.height = 2f; bc.center = Vector3.up;
        // well
        var well = Group("Old_Well", garden); var wc = W(wellAt, 0);
        for (int k = 0; k < 3; k++) for (int i = 0; i < 10; i++) { float a = (i + k * 0.5f) * 36f * Mathf.Deg2Rad; Cube("Well_Stone", well, wc + new Vector3(Mathf.Cos(a) * 0.72f, 0.15f + k * 0.27f, Mathf.Sin(a) * 0.72f), new Vector3(0.28f, 0.26f, 0.48f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), (i + k) % 3 == 0 ? stoneD : stone); }
        Prim(PrimitiveType.Cylinder, "Well_Water", well, wc + Vector3.up * 0.62f, new Vector3(1.15f, 0.01f, 1.15f), Quaternion.identity, water);
        foreach (var s in new[] { -0.82f, 0.82f }) Beam("Well_Post", well, wc + new Vector3(s, 0, 0), wc + new Vector3(s, 1.9f, 0), 0.13f, weather);
        Beam("Well_Axle", well, wc + new Vector3(-0.82f, 1.55f, 0), wc + new Vector3(0.82f, 1.55f, 0), 0.09f, logM);
        foreach (var s in new[] { -1f, 1f }) Cube("Well_Roof", well, wc + new Vector3(0, 2.1f, s * 0.36f), new Vector3(2.1f, 0.08f, 0.85f), Quaternion.Euler(s * 30f, 0, 0), red);
        Beam("Well_Rope", well, wc + Vector3.up * 1.52f, wc + Vector3.up * 0.95f, 0.03f, rope); Prim(PrimitiveType.Cylinder, "Well_Bucket", well, wc + Vector3.up * 0.9f, new Vector3(0.32f, 0.13f, 0.32f), Quaternion.identity, logM);
        var wcol = new GameObject("Well_Collider", typeof(CapsuleCollider)); wcol.transform.SetParent(well, false); wcol.transform.position = wc; var wcc = wcol.GetComponent<CapsuleCollider>(); wcc.radius = 0.9f; wcc.height = 2f; wcc.center = Vector3.up * 0.7f;
        // vegetable bed
        var veg2 = Group("Vegetable_Bed", garden); var vc = new Vector2(7.2f, 12.4f);
        Cube("Bed_Soil", veg2, W(vc, 0.1f), new Vector3(3.2f, 0.16f, 2.4f), Quaternion.identity, soil);
        foreach (var z in new[] { -1.26f, 1.26f }) Cube("Bed_Edge", veg2, W(vc.x, 0.17f, vc.y + z), new Vector3(3.4f, 0.26f, 0.14f), Quaternion.identity, logM); foreach (var x in new[] { -1.64f, 1.64f }) Cube("Bed_Edge", veg2, W(vc.x + x, 0.17f, vc.y), new Vector3(0.14f, 0.26f, 2.4f), Quaternion.identity, logM);
        for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++) Ball(k == 1 ? "Pumpkin" : "Cabbage", veg2, W(vc.x - 1.1f + i * 0.74f, 0.3f, vc.y - 0.72f + k * 0.72f), new Vector3(0.42f, 0.3f, 0.42f), Quaternion.Euler(0, R(0, 90), 0), k == 1 ? orange : green);
        // mailbox by the gate
        var mail = Group("Mailbox", garden); var mp = W(mailAt, 0); var mq = Quaternion.LookRotation(new Vector3(0.35f, 0, 0.94f));
        Beam("Mail_Post", mail, mp, mp + Vector3.up * 1.0f, 0.13f, weather); Cube("Mail_Box", mail, mp + Vector3.up * 1.22f, new Vector3(0.78f, 0.46f, 0.42f), mq, red);
        Prim(PrimitiveType.Cylinder, "Mail_Top", mail, mp + Vector3.up * 1.45f, new Vector3(0.42f, 0.39f, 0.42f), mq * Quaternion.Euler(0, 0, 90f), red);
        Prim(PrimitiveType.Quad, "Mail_Plate", mail, mp + Vector3.up * 1.22f - mq * Vector3.forward * 0.216f, new Vector3(0.6f, 0.23f, 1), mq, plateM);
        var mcol = new GameObject("Mail_Collider", typeof(CapsuleCollider)); mcol.transform.SetParent(mail, false); mcol.transform.position = mp; var mcc = mcol.GetComponent<CapsuleCollider>(); mcc.radius = 0.25f; mcc.height = 1.7f; mcc.center = Vector3.up * 0.8f;

        // ---------- the side way to the parking pad (one fence length opened) ----------
        var sideWay = Group("Side_Gate", area); var fenceE = day.Find("Garden_Fence_E_Side");
        float openZ = 6f;
        if (fenceE)
        {
            Transform gap = null; float best = 99f;
            foreach (Transform c in fenceE) { float d = Mathf.Abs(c.position.z - C.z - 6f); if (d < best) { best = d; gap = c; } }
            if (gap) { openZ = gap.position.z - C.z; foreach (var r in gap.GetComponentsInChildren<Renderer>(true)) r.enabled = false; foreach (var c in gap.GetComponentsInChildren<Collider>(true)) c.enabled = false; }
        }
        foreach (var s in new[] { -0.92f, 0.92f }) { Beam("Side_Gate_Post", sideWay, W(10.05f, 0, openZ + s), W(10.05f, 1.55f, openZ + s), 0.2f, woodD); Ball("Post_Cap", sideWay, W(10.05f, 1.62f, openZ + s), Vector3.one * 0.24f, Quaternion.identity, weatherL); }
        { var hinge = W(10.15f, 0, openZ + 0.86f); var dir = new Vector3(0.94f, 0, 0.34f);
          foreach (var y in new[] { 0.45f, 0.95f }) Beam("Side_Leaf_Rail", sideWay, hinge + Vector3.up * y, hinge + dir * 1.5f + Vector3.up * y, 0.09f, wood);
          for (int i = 0; i < 5; i++) Beam("Side_Leaf_Picket", sideWay, hinge + dir * (0.15f + i * 0.32f) + Vector3.up * 0.15f, hinge + dir * (0.15f + i * 0.32f) + Vector3.up * 1.15f, 0.08f, woodL); }
        for (float x = 3.0f; x < 12.4f; x += 0.9f) Ball("Side_Stepping_Stone", sideWay, W(x, 0.04f, openZ + Mathf.Sin(x * 1.3f) * 0.16f), new Vector3(R(0.62f, 0.8f), 0.1f, R(0.55f, 0.72f)), Quaternion.Euler(0, R(0, 180), 0), stone);
        // drive edging and the pickup from Day 1, now repaired, where the greybox car stood
        var drive = Group("Drive", area);
        var greyCar = day.Find("Repaired_Vehicle_Parked/Visual_Vehicle"); if (greyCar) foreach (var r in greyCar.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        Put(P("Assets/Awbmecreations/Mobile Optimize-Free Low Poly Cars/Prefabs/Pick Up_11.prefab"), "Repaired_Pickup", drive, carAt.x, carAt.y, 180f, 4.9f, false, false, 0.1f);
        for (int i = 0; i < 240; i++)
        {
            bool pad = i % 3 == 0; var q = pad ? new Vector2(R(11.6f, 18.4f), R(5.1f, 14.9f)) : new Vector2(R(10.1f, 13.9f), R(-11.9f, 9.9f));
            Ball("Drive_Pebble", drive, W(q, 0.1f), new Vector3(R(0.08f, 0.22f), R(0.03f, 0.06f), R(0.08f, 0.22f)), Quaternion.Euler(0, R(0, 180), 0), i % 2 == 0 ? gravelD : stone);
        }
        for (float z = -11.5f; z < 4f; z += 1.1f) foreach (var x in new[] { 9.8f, 14.25f }) Put(rocks[(int)R(0, 4.99f)], "Drive_Edge_Stone", drive, x, z, R(0, 360), R(0.3f, 0.5f), false, false, 0.02f, 0.05f);

        // ---------- Beat 1 (opening): home, with the front door and steps ----------
        var b1 = Group("Beat1_Opening_Home", story);
        var front = Group("Front_Door_Frame", b1);
        Cube("Frame_Left", front, W(doorX - 0.74f, 1.27f, 9.2f), new Vector3(0.2f, 2.0f, 0.24f), Quaternion.identity, white); Cube("Frame_Right", front, W(doorX + 0.74f, 1.27f, 9.2f), new Vector3(0.2f, 2.0f, 0.24f), Quaternion.identity, white);
        Cube("Frame_Top", front, W(doorX, 2.3f, 9.2f), new Vector3(1.72f, 0.18f, 0.26f), Quaternion.identity, white); Cube("Door_Backing", front, W(doorX, 1.25f, 9.36f), new Vector3(1.3f, 1.92f, 0.06f), Quaternion.identity, dark);
        for (int i = -1; i <= 1; i += 2) Cube("Porch_Bracket", front, W(doorX + i * 1.02f, 2.33f, 9.1f), new Vector3(0.12f, 0.12f, 0.46f), Quaternion.Euler(-32f, 0, 0), woodD);
        Cube("Porch_Roof", front, W(doorX, 2.56f, 9.03f), new Vector3(2.5f, 0.1f, 0.55f), Quaternion.Euler(-20f, 0, 0), red);
        foreach (var s in new[] { -1f, 1f }) Put(flowers, "Door_Flowers", front, doorX + s * 1.75f, 8.7f, R(0, 360), 0.9f, false, false, 0.04f);
        var fcol = new GameObject("Front_Wall_Collider", typeof(BoxCollider)); fcol.transform.SetParent(front, false); fcol.transform.position = W(-0.55f, 1.8f, 9.52f); fcol.GetComponent<BoxCollider>().size = new Vector3(5.7f, 3.6f, 0.22f);
        var shut = Group("Door_Closed", b1);
        for (int i = 0; i < 5; i++) Cube("Door_Plank", shut, W(doorX - 0.5f + i * 0.25f, 1.27f, 9.24f), new Vector3(0.24f, 1.9f, 0.1f), Quaternion.identity, door);
        foreach (var y in new[] { 0.75f, 1.75f }) Cube("Door_Band", shut, W(doorX, y, 9.17f), new Vector3(1.2f, 0.09f, 0.04f), Quaternion.identity, iron);
        Ball("Door_Knob", shut, W(doorX + 0.42f, 1.22f, 9.15f), Vector3.one * 0.13f, Quaternion.identity, brass);

        // ---------- Beat 2 (arm raise): the garden gate ----------
        var b2 = Group("Beat2_ArmRaise_GardenGate", story);
        var arch = Group("Gate_Arch", b2);
        foreach (var x in new[] { -2.5f, 2.5f }) { Beam("Gate_Post", arch, W(x, -0.05f, 1.5f), W(x, 2.95f, 1.5f), 0.3f, white); Ball("Gate_Cap", arch, W(x, 3.08f, 1.5f), Vector3.one * 0.38f, Quaternion.identity, red); }
        Beam("Arch_Beam", arch, W(-2.75f, 2.86f, 1.5f), W(2.75f, 2.86f, 1.5f), 0.18f, white); foreach (var s in new[] { -1f, 1f }) Beam("Arch_Brace", arch, W(s * 2.45f, 2.3f, 1.5f), W(s * 1.75f, 2.84f, 1.5f), 0.1f, white);
        for (int i = 0; i < 16; i++) { var x = -2.5f + i * 0.333f; Ball("Climbing_Leaf", arch, W(x, 2.98f + Mathf.Sin(i * 1.7f) * 0.07f, 1.5f), new Vector3(0.34f, 0.2f, 0.28f), Quaternion.Euler(0, i * 40f, 0), green); if (i % 3 == 0) Ball("Climbing_Rose", arch, W(x, 3.07f, 1.4f), Vector3.one * 0.16f, Quaternion.identity, red); }
        System.Action<Transform, float, Vector3> leaf = (g, hingeX, dir) =>
        {
            var hinge = W(hingeX, 0, 1.5f); const float len = 2.2f;
            foreach (var y in new[] { 0.38f, 0.95f }) Beam("Leaf_Rail", g, hinge + Vector3.up * y, hinge + dir * len + Vector3.up * y, 0.1f, white);
            Beam("Leaf_Brace", g, hinge + Vector3.up * 0.4f, hinge + dir * len + Vector3.up * 0.93f, 0.07f, white);
            for (int i = 0; i < 7; i++) { var at = hinge + dir * (0.14f + i * 0.33f); var h = 1.18f + Mathf.Sin(i / 6f * Mathf.PI) * 0.16f; Beam("Leaf_Picket", g, at + Vector3.up * 0.14f, at + Vector3.up * h, 0.1f, white); Ball("Picket_Tip", g, at + Vector3.up * (h + 0.03f), Vector3.one * 0.13f, Quaternion.identity, white); }
        };
        var closed = Group("Gate_Closed", b2); leaf(closed, -2.33f, Vector3.right); leaf(closed, 2.33f, Vector3.left);
        Cube("Gate_Latch", closed, W(0, 1.02f, 1.4f), new Vector3(0.42f, 0.09f, 0.07f), Quaternion.identity, brass);
        var openG = Group("Gate_Open", b2); leaf(openG, -2.33f, new Vector3(-0.1f, 0, 0.995f)); leaf(openG, 2.33f, new Vector3(0.1f, 0, 0.995f)); openG.gameObject.SetActive(false);

        // ---------- Beat 3 (squat): the bag, carried to the vehicle ----------
        var b3 = Group("Beat3_Squat_BagToVehicle", story);
        var bag = Pickup(b3, "Pickup_Travel_Bag", bagAt, new Vector3(1.1f, 0.9f, 1.1f)); Put(backpack, "Travel_Bag", bag, bagAt.x, bagAt.y, 215f, 0.85f, true, false, 0.05f);
        var mat = Group("Bag_Place_Mark", b3); for (int k = 0; k < 7; k++) { float a = k * 51f * Mathf.Deg2Rad; Put(rocks[k % 5], "Mark_Pebble", mat, bagByCar.x + Mathf.Cos(a) * 0.62f, bagByCar.y + Mathf.Sin(a) * 0.62f, R(0, 360), 0.2f, false, false, 0.1f, 0.03f); }
        var placed = Group("Bag_By_Vehicle", b3); Put(backpack, "Travel_Bag", placed, bagByCar.x, bagByCar.y, 250f, 0.85f, true, false, 0.1f); placed.gameObject.SetActive(false);

        // ---------- Beat 4 (side bend): looking round the familiar garden ----------
        var b4 = Group("Beat4_SideBend_FamiliarHome", story);
        foreach (var v in new[] { lookL, lookR }) { var g = Group("Standing_Mark", b4); for (int k = 0; k < 6; k++) { float a = (k * 60f + 20f) * Mathf.Deg2Rad; Put(k % 2 == 0 ? flowers : rocks[k % 5], "Mark_Edge", g, v.x + Mathf.Cos(a) * 0.82f, v.y + Mathf.Sin(a) * 0.82f, R(0, 360), k % 2 == 0 ? 0.45f : 0.2f, false, false, 0.03f, 0.02f); } }
        var known = Group("Surroundings_Remembered", b4);
        Halo(known, W(-7.9f, 0.9f, 3.4f), 3.0f, haloGold); Halo(known, W(wellAt.x, 1.4f, wellAt.y - 0.9f), 3.6f, haloGold); Halo(known, bh + new Vector3(-0.3f, 1.8f, -0.4f), 2.2f, haloGold); Halo(known, W(vc.x - 0.4f, 0.8f, vc.y - 0.9f), 3.4f, haloFar); Halo(known, mp + new Vector3(-0.3f, 1.3f, -0.4f), 2.2f, haloGold);
        known.gameObject.SetActive(false);

        // ---------- Beat 5 (leg raise): the final steps up to the door ----------
        var b5 = Group("Beat5_LegRaise_FinalSteps", story); var stairs = Group("Door_Steps", b5);
        var stepZ = new[] { new Vector3(7.95f, 0.11f, 0.42f), new Vector3(8.37f, 0.22f, 0.42f), new Vector3(8.98f, 0.33f, 0.8f) };
        for (int i = 0; i < 3; i++)
        {
            var s = stepZ[i]; var w = 2.9f - i * 0.3f;
            Prim(PrimitiveType.Cube, "Home_Step", stairs, W(doorX, s.y * 0.5f, s.x), new Vector3(w, s.y, s.z), Quaternion.identity, i % 2 == 0 ? stone : stoneD, true);
            Cube("Step_Lip", stairs, W(doorX, s.y + 0.012f, s.x - s.z * 0.5f + 0.04f), new Vector3(w + 0.1f, 0.05f, 0.1f), Quaternion.identity, white);
        }
        Cube("Welcome_Mat", stairs, W(doorX, 0.345f, 8.9f), new Vector3(1.05f, 0.025f, 0.46f), Quaternion.identity, red);

        // ---------- Beat 6 (jumping jacks): garden lights and welcome-home decorations ----------
        var b6 = Group("Beat6_JumpingJacks_WelcomeLights", story);
        var fit = Group("Light_Fittings", b6); var off = Group("Lights_Off", b6); var onL = Group("Lights_On", b6); var decor = Group("Welcome_Decorations", b6);
        var lamps = new List<Vector3>();
        foreach (var x in new[] { -1.55f, 1.55f }) foreach (var z in new[] { 2.75f, 4.75f, 6.75f }) { Beam("Lamp_Stake", fit, W(x, 0, z), W(x, 0.72f, z), 0.09f, iron); Cube("Lamp_Cap", fit, W(x, 1.04f, z), new Vector3(0.32f, 0.07f, 0.32f), Quaternion.Euler(0, 45f, 0), iron); lamps.Add(W(x, 0.87f, z)); }
        foreach (var s in new[] { -1f, 1f }) { var at = W(doorX + s * 1.02f, 1.72f, 9.04f); Cube("Porch_Lamp_Cap", fit, at + Vector3.up * 0.22f, new Vector3(0.28f, 0.07f, 0.28f), Quaternion.Euler(0, 45f, 0), iron); Cube("Porch_Lamp_Tray", fit, at + Vector3.down * 0.19f, new Vector3(0.22f, 0.05f, 0.22f), Quaternion.Euler(0, 45f, 0), iron); lamps.Add(at); }
        foreach (var at in lamps) { Cube("Glass_Dim", off, at, new Vector3(0.19f, 0.3f, 0.19f), Quaternion.Euler(0, 45f, 0), bulbOff); Cube("Glass_Lit", onL, at, new Vector3(0.2f, 0.31f, 0.2f), Quaternion.Euler(0, 45f, 0), glow); Halo(onL, at, 1.35f, haloGold); }
        System.Action<Vector3, Vector3, int, float> bulbsAlong = (a, b, n, sag) =>
        {
            var prev = a;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n; var p = Vector3.Lerp(a, b, u) + Vector3.down * (Mathf.Sin(u * Mathf.PI) * sag);
                if (i > 0) Beam("Light_Wire", fit, prev, p, 0.02f, dark); prev = p;
                Ball("Bulb_Dim", off, p + Vector3.down * 0.08f, Vector3.one * 0.12f, Quaternion.identity, bulbOff); Ball("Bulb_Lit", onL, p + Vector3.down * 0.08f, Vector3.one * 0.15f, Quaternion.identity, glow); Halo(onL, p + Vector3.down * 0.08f, 0.6f, haloGold);
            }
        };
        bulbsAlong(W(-2.5f, 2.76f, 1.36f), W(2.5f, 2.76f, 1.36f), 12, 0.2f); bulbsAlong(W(doorX - 1.3f, 2.5f, 8.72f), W(doorX + 1.3f, 2.5f, 8.72f), 7, 0.07f);
        bulbsAlong(W(-9.9f, 1.55f, 1.4f), W(-2.7f, 1.55f, 1.4f), 14, 0.22f); bulbsAlong(W(2.7f, 1.55f, 1.4f), W(9.9f, 1.55f, 1.4f), 14, 0.22f);
        foreach (var at in new[] { W(0, 1.6f, 2.8f), W(0, 1.6f, 5.8f), W(doorX, 2.0f, 8.2f), W(-6f, 2.2f, 3.0f), W(6f, 2.2f, 3.0f) }) { var li = new GameObject("Garden_Light", typeof(Light)); li.transform.SetParent(onL, false); li.transform.position = at; var l = li.GetComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.68f, 0.3f); l.range = 6.5f; l.intensity = 6f; l.shadows = LightShadows.None; }
        foreach (var at in new[] { new Vector3(0f, 0.075f, 3.2f), new Vector3(0f, 0.08f, 6.2f), new Vector3(doorX, 0.38f, 8.8f), new Vector3(-6f, 0.07f, 3.0f), new Vector3(6f, 0.072f, 3.0f) }) { var q = Prim(PrimitiveType.Quad, "Light_On_Ground", onL, W(at.x, at.y, at.z), new Vector3(4.8f, 4.0f, 1), Quaternion.Euler(90f, 0, 0), spill); q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
        // banner on the gate, bunting on the fence and porch, balloons at the posts
        Cube("Banner_Cloth", decor, W(0, 2.3f, 1.34f), new Vector3(3.7f, 0.7f, 0.04f), Quaternion.identity, white);
        Prim(PrimitiveType.Quad, "Banner_Face", decor, W(0, 2.3f, 1.316f), new Vector3(3.65f, 0.68f, 1), Quaternion.identity, bannerM);
        Prim(PrimitiveType.Quad, "Banner_Back", decor, W(0, 2.3f, 1.364f), new Vector3(3.65f, 0.68f, 1), Quaternion.Euler(0, 180f, 0), bannerM);
        foreach (var s in new[] { -1f, 1f }) Beam("Banner_Tie", decor, W(s * 1.83f, 2.62f, 1.34f), W(s * 2.45f, 2.84f, 1.46f), 0.035f, rope);
        var flagM = new[] { red, yellow, green, blue };
        System.Action<Vector3, Vector3, int> bunting = (a, b, n) =>
        {
            var along = (b - a).normalized; var prev = a;
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n; var p = Vector3.Lerp(a, b, u) + Vector3.down * (Mathf.Sin(u * Mathf.PI) * 0.18f); Beam("Bunting_Cord", decor, prev, p, 0.025f, rope);
                var mid = (prev + p) * 0.5f; var q = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up));
                Cube("Flag_Top", decor, mid + Vector3.down * 0.08f, new Vector3(0.28f, 0.13f, 0.015f), q, flagM[i % 4]); Cube("Flag_Point", decor, mid + Vector3.down * 0.16f, new Vector3(0.17f, 0.17f, 0.012f), q * Quaternion.Euler(0, 0, 45f), flagM[i % 4]);
                prev = p;
            }
        };
        bunting(W(-9.9f, 1.3f, 1.3f), W(-2.7f, 1.3f, 1.3f), 17); bunting(W(2.7f, 1.3f, 1.3f), W(9.9f, 1.3f, 1.3f), 17); bunting(W(doorX - 1.5f, 2.45f, 8.74f), W(doorX + 1.5f, 2.45f, 8.74f), 8);
        foreach (var s in new[] { -1f, 1f }) for (int i = 0; i < 4; i++) { var at = W(s * 2.8f + R(-0.45f, 0.45f), 3.15f + i * 0.28f, 1.4f + R(-0.3f, 0.2f)); Ball("Balloon", decor, at, new Vector3(0.42f, 0.52f, 0.42f), Quaternion.Euler(0, 0, R(-14f, 14f)), flagM[(i + (s > 0 ? 2 : 0)) % 4]); Beam("Balloon_String", decor, at + Vector3.down * 0.25f, W(s * 2.58f, 1.9f, 1.4f), 0.012f, dark); }
        onL.gameObject.SetActive(false); decor.gameObject.SetActive(false);

        // ---------- Beat 7 (closing): the windows glow, the door opens, and the last words ----------
        var b7 = Group("Beat7_Closing_WelcomeHome", story);
        var glowG = Group("Windows_Glow", b7);
        foreach (var c in new[] { new Vector2(-0.47f, 5.47f), new Vector2(-1.86f, 3.07f), new Vector2(0.84f, 3.07f) })
        {
            foreach (var dx in new[] { -0.255f, 0.255f }) foreach (var dy in new[] { -0.263f, 0.263f }) Prim(PrimitiveType.Quad, "Warm_Pane", glowG, W(c.x + dx, c.y + dy, 9.022f), new Vector3(0.375f, 0.405f, 1), Quaternion.identity, pane).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Halo(glowG, W(c.x, c.y, 8.75f), 2.2f, haloFar);
        }
        foreach (var z in new[] { 12.4f, 15.98f })
        {
            foreach (var dz in new[] { -0.255f, 0.255f }) foreach (var dy in new[] { -0.263f, 0.263f }) Prim(PrimitiveType.Quad, "Warm_Pane", glowG, W(-3.582f, 3.06f + dy, z + dz), new Vector3(0.375f, 0.405f, 1), Quaternion.Euler(0, 90f, 0), pane).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Halo(glowG, W(-3.9f, 3.06f, z), 2.2f, haloFar);
        }
        foreach (var at in new[] { W(-0.5f, 3.2f, 8.3f), W(-4.4f, 3.0f, 14.2f) }) { var li = new GameObject("Window_Light", typeof(Light)); li.transform.SetParent(glowG, false); li.transform.position = at; var l = li.GetComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.64f, 0.26f); l.range = 6f; l.intensity = 5f; l.shadows = LightShadows.None; }
        var openD = Group("Door_Open", b7);
        Cube("Warm_Hall", openD, W(doorX, 1.27f, 9.31f), new Vector3(1.28f, 1.9f, 0.03f), Quaternion.identity, warm);
        { var hinge = W(doorX - 0.64f, 1.27f, 9.1f); var dir = new Vector3(-0.28f, 0, -0.96f);
          Cube("Open_Leaf", openD, hinge + dir * 0.56f, new Vector3(0.1f, 1.88f, 1.12f), Quaternion.LookRotation(dir), door);
          Ball("Open_Knob", openD, hinge + dir * 0.96f + new Vector3(0.08f, -0.05f, 0), Vector3.one * 0.13f, Quaternion.identity, brass); }
        Halo(openD, W(doorX, 1.3f, 8.9f), 2.6f, haloGold);
        var words = Group("Final_Message", b7);
        Prim(PrimitiveType.Quad, "Message_Card", words, W(-0.4f, 10.7f, 9.0f), new Vector3(9.6f, 2.62f, 1), Quaternion.identity, finalM).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        glowG.gameObject.SetActive(false); openD.gameObject.SetActive(false); words.gameObject.SetActive(false);

        // ---------- the campaign finale: looking back down the road at every place remembered ----------
        var fin = Group("Finale_LookBack", story); var mem = Group("Finale_Memories", fin);
        var rows = new[] { 7, 6, 6 }; int day0 = 1;
        for (int row = 0; row < 3; row++) for (int i = 0; i < rows[row]; i++, day0++)
        {
            float x = ((rows[row] - 1) * 0.5f - i) * 3.7f; var at = W(x, 2.0f + (2 - row) * 2.55f, -13.5f + x * x / 55f);
            var q = Quaternion.LookRotation(new Vector3(x * 0.035f, 0, -1f)) * Quaternion.Euler(0, 0, R(-3.5f, 3.5f));      // the picture side faces home
            var m = Unlit("M_Story_Memory_D" + day0.ToString("00"), new Color(0.98f, 0.94f, 0.88f), "T_Story_Memory_D" + day0.ToString("00") + ".png");
            var card = Group("Memory_Day_" + day0.ToString("00"), mem);
            Cube("Gold_Edge", card, at, new Vector3(3.14f, 2.18f, 0.03f), q, brass);
            foreach (var s in new[] { 1f, -1f }) Prim(PrimitiveType.Quad, "Picture", card, at - q * Vector3.forward * (0.022f * s), new Vector3(3.06f, 2.1f, 1), s > 0 ? q : q * Quaternion.Euler(0, 180f, 0), m).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Halo(card, at + q * Vector3.forward * 0.5f, 4.2f, haloFar);
        }
        Prim(PrimitiveType.Quad, "Journey_Complete_Card", mem, W(0f, 9.85f, -13.5f), new Vector3(8.4f, 2.1f, 1), Quaternion.Euler(0, 180f, 0), doneM).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        mem.gameObject.SetActive(false);

        // ---------- planting ----------
        var plants = Group("Planting", area);
        for (int i = 0; i < 560; i++)
        {
            var q = new Vector2(R(-22f, 24f), R(-22f, 20f)); float rd = roadDist(q);
            if (rd < 3.5f && q.y < 1.5f) continue;
            if (q.x > -10.4f && q.x < 10.4f && q.y > 1.0f && q.y < 19.6f) continue;                      // the garden and house
            if (q.x > 9.4f && q.x < 19.0f && q.y > -14.5f && q.y < 15.6f) continue;                     // drive and parking
            if (Vector2.Distance(q, mailAt) < 1.0f || Vector2.Distance(q, new Vector2(0, -6f)) < 2.0f) continue;
            bool near = (Mathf.Abs(q.x) < 14f && q.y > -9f && q.y < 4f);
            Put(i % 6 == 0 ? flowers : (!near && i % 13 == 0 ? bushes[i % 3] : (i % 5 == 0 ? fern : (!near && i % 3 == 0 ? tall : tuft))), "Home_Plant", plants, q.x, q.y, R(0, 360), R(0.55f, 1.0f), false, false, G(q.x, q.y), 0.04f);
        }
        for (int i = 0; i < 60; i++) { var q = new Vector2(R(-9.4f, 9.4f), R(2.2f, 8.8f)); if (Mathf.Abs(q.x) < 2.5f || Vector2.Distance(q, lookL) < 1.4f || Vector2.Distance(q, lookR) < 1.4f || Mathf.Abs(q.y - openZ) < 1.0f && q.x > 0 || q.x < -6.8f && q.y < 4.8f) continue; Put(i % 4 == 0 ? flowers : tuft, "Lawn_Tuft", plants, q.x, q.y, R(0, 360), R(0.35f, 0.6f), false, false, 0.035f, 0.02f); }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_SeeHome", new Vector2(0.6f, -6.0f), new Vector2(0, 9f));
        Anchor(spots, "Spot_Beat2_OpenGate", new Vector2(0.65f, 0.35f), new Vector2(0, 1.5f));
        Anchor(spots, "Spot_Beat3_PickBag", new Vector2(-0.55f, 3.2f), bagAt);
        Anchor(spots, "Spot_Beat3_PlaceBag", new Vector2(12.45f, 6.15f), bagByCar);
        Anchor(spots, "Spot_Beat4_LookLeft", lookL, new Vector2(-9f, 8f));
        Anchor(spots, "Spot_Beat4_LookRight", lookR, new Vector2(9f, 8f));
        Anchor(spots, "Spot_Beat5_StepsStart", new Vector2(doorX + 0.3f, 7.0f), new Vector2(doorX, 9f));
        Anchor(spots, "Spot_Beat5_StepsEnd", new Vector2(doorX, 8.74f), new Vector2(doorX, 9.4f));
        spots.Find("Spot_Beat5_StepsEnd").position = W(doorX, 0.36f, 8.74f);
        Anchor(spots, "Spot_Beat6_Lights", new Vector2(0.3f, 5.4f), new Vector2(0, 9f));
        Anchor(spots, "Spot_Beat7_ApproachHome", new Vector2(doorX + 0.2f, 6.3f), new Vector2(doorX, 9f));
        Anchor(spots, "Spot_Finale_LookBack", new Vector2(0.4f, 3.9f), new Vector2(1.5f, -20f));
        StoryCam(cams, "Cam_D20_Opening", W(13.5f, 7.6f, -10.5f), W(3.4f, 1.9f, 8.4f), 52f);
        StoryCam(cams, "Cam_D20_Gate", W(4.3f, 3.2f, -3.9f), W(-0.2f, 1.5f, 1.9f), 48f);
        StoryCam(cams, "Cam_D20_Bag", W(4.6f, 7.2f, -5.4f), W(5.8f, 0.3f, 5.8f), 58f);
        StoryCam(cams, "Cam_D20_Surroundings", W(0f, 7.4f, -5.0f), W(0f, 0.6f, 7.4f), 58f);
        StoryCam(cams, "Cam_D20_Steps", W(3.9f, 2.9f, 3.5f), W(-0.6f, 1.1f, 8.9f), 44f);
        StoryCam(cams, "Cam_D20_Lights", W(-8.6f, 5.4f, -7.8f), W(0.4f, 1.8f, 6.2f), 52f);
        StoryCam(cams, "Cam_D20_Closing", W(0.4f, 3.4f, -8.4f), W(-0.4f, 5.1f, 9f), 56f);
        StoryCam(cams, "Cam_D20_Finale", W(0.9f, 6.9f, 8.2f), W(0f, 4.6f, -13.5f), 58f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        // the greybox gate lintel sat at head height across the way in; the new arch is higher
        var lintel = day.Find("Garden_Gate/Gate_Top"); if (lintel) foreach (var c in lintel.GetComponents<Collider>()) c.enabled = false;
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day20 built; cleared=" + cleared + " sideGateZ=" + openZ.ToString("0.00");
    }
}
#endif
