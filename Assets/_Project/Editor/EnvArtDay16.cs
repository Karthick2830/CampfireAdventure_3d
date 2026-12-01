#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 16 "The Railway Crossing", laid out to the storyboard: the stuck barrier, the crossing signal, the
// maintenance box and its tools, the loose cable, the uneven path beside the line and the warning lights. No gameplay scripts or animations: later gameplay finds the props under
// Day_16_RailwayCrossing/Story_Beats and switches the "before / after" objects. Re-runnable (rebuilds "Crossing_Area",
// "Story_Beats" and "Story_Cameras").
public static class EnvArtDay16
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
    [MenuItem("Tools/Environment Art/Detail Day 16 Railway Crossing")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay16_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_16_RailwayCrossing").transform;
        var wp = GameObject.Find("WP_Day_16_RailwayCrossing"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(1616);
        foreach (var n in new[] { "Crossing_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
        {
            bool hide = t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || (t.parent && (t.parent.name == "Signal_Tower" || t.parent.name.StartsWith("Crossing_Barrier_")));
            if (hide) foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;      // colliders stay: the new barriers and signal stand in their place
        }
        var area = Group("Crossing_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal");
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var weatherL = Lit("M_Story_WeatheredWoodLight", new Color(0.58f, 0.47f, 0.34f)); var logM = Lit("M_Story_CabinLog", new Color(0.5f, 0.35f, 0.22f));
        var stone = Lit("M_Story_StepStone", new Color(0.62f, 0.6f, 0.54f)); var stoneD = Lit("M_Story_CulvertStone", new Color(0.42f, 0.4f, 0.36f)); var white = Lit("M_Story_PaintWhite", new Color(0.9f, 0.88f, 0.82f)); var red = Lit("M_Story_PaintRed", new Color(0.68f, 0.16f, 0.1f));
        var rust = Lit("M_Story_StoneRust", new Color(0.45f, 0.27f, 0.16f)); var burlap = Lit("M_Story_Burlap", new Color(0.66f, 0.5f, 0.28f)); var roof = Lit("M_Story_Shingle", new Color(0.34f, 0.2f, 0.15f));
        var ballast = Lit("M_Story_Ballast", new Color(0.45f, 0.43f, 0.4f)); var ballastL = Lit("M_Story_BallastLight", new Color(0.6f, 0.57f, 0.52f)); var steel = Lit("M_Story_RailSteel", new Color(0.36f, 0.34f, 0.35f)); var sleeper = Lit("M_Story_SleeperWood", new Color(0.27f, 0.19f, 0.13f));
        steel.SetFloat("_Smoothness", 0.55f); steel.SetFloat("_Metallic", 0.55f);
        var iron = Lit("M_Story_IronGreen", new Color(0.23f, 0.36f, 0.31f)); var dark = Lit("M_Story_PostSlot", new Color(0.06f, 0.04f, 0.03f)); var rubber = Lit("M_Story_Cable", new Color(0.07f, 0.07f, 0.08f)); var copper = Lit("M_Story_Copper", new Color(0.93f, 0.5f, 0.2f));
        var lensRed = Lit("M_Story_LensRedOff", new Color(0.28f, 0.06f, 0.05f)); var wireBlue = Lit("M_Story_WireBlue", new Color(0.1f, 0.35f, 0.75f)); var yellow = Lit("M_Story_ToolYellow", new Color(0.95f, 0.7f, 0.08f));
        System.Func<string, string, Material> face = (n, tex) => Unlit(n, new Color(0.84f, 0.8f, 0.74f), tex);
        var cbR = face("M_Story_CrossbuckRailway", "T_Story_Crossbuck_Railway.png"); var cbC = face("M_Story_CrossbuckCrossing", "T_Story_Crossbuck_Crossing.png");
        var sllM = face("M_Story_StopLookListen", "T_Story_StopLookListen.png"); var maintM = face("M_Story_MaintenanceLabel", "T_Story_MaintenanceLabel.png"); var mileM = face("M_Story_Milestone2", "T_Story_Milestone2.png");
        var glow = Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f)); var glowRed = Unlit("M_Story_SignalRed", new Color(5.5f, 0.28f, 0.12f)); var glowGreen = Unlit("M_Story_SignalGreen", new Color(0.4f, 4.0f, 0.7f)); var warm = Unlit("M_Story_DoorWarm", new Color(1.5f, 0.78f, 0.28f));
        var haloGold = Additive("M_Story_Halo", new Color(1.6f, 1.05f, 0.35f, 0.75f), "T_Story_Halo.png"); var haloRed = Additive("M_Story_HaloRed", new Color(2.0f, 0.2f, 0.1f, 0.8f), "T_Story_Halo.png");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab");
        var lantern = P(FCP + "FCP_Lantern_Type1_Color1.prefab"); var crate = P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab"); var barrel = P(FCP + "FCP_Barrel_Type1_Color1.prefab"); var bench = P(FCP + "FCP_Bench_Type1_Color1.prefab");

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;
        // the greybox track keeps its shape and colliders, with rail, sleeper and ballast colours
        System.Action<string, Material> restyle = (n, m) => { var o = day.Find(n); if (o) foreach (var r in o.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m; };
        restyle("Rail_Bed", ballast); restyle("Rail_Left", steel); restyle("Rail_Right", steel); restyle("Sleepers", sleeper);

        // ---------- places ----------
        var road = new[] { new Vector2(35.4f, 24.8f), new Vector2(29.8f, 14.9f), new Vector2(25.7f, 9f), new Vector2(15.3f, 1f), new Vector2(12.3f, 0f), new Vector2(-1.8f, 0.2f), new Vector2(-19.8f, 3.4f), new Vector2(-41.2f, 7.6f) };
        System.Func<Vector2, float> roadDist = q => { float best = 999; for (int i = 0; i + 1 < road.Length; i++) best = Mathf.Min(best, SegDist(q, road[i], road[i + 1])); return best; };
        var sigAt = new Vector2(6.5f, -5.8f); var boxAt = new Vector2(9.8f, -8.7f); var jAt = new Vector2(3.6f, -11.7f); var westAt = new Vector2(-7.6f, 4.6f);
        var pathA = new Vector2(3.35f, -9.4f); var pathB = new Vector2(3.4f, -3.0f); var hutAt = new Vector2(11.6f, 8.6f); var boardAt = new Vector2(12.6f, 3.9f); var mileAt = new Vector2(-12.6f, -1.9f); var lookAt = new Vector2(-10.6f, 1.6f);
        var face3 = new Vector3(-0.707f, 0, -0.707f); var faceQ = Quaternion.LookRotation(face3); var faceSide = faceQ * Vector3.right;      // props turn towards the game camera

        // ---------- clear the working areas and the sight lines ----------
        var focus = new[] { new Vector2(7.5f, -0.5f), new Vector2(5f, 1.5f), new Vector2(-5f, 1.5f), sigAt, new Vector2(5.4f, -6.9f), boxAt, new Vector2(8.6f, -9.6f), jAt, new Vector2(4.7f, -12.6f), pathA, pathB, new Vector2(3.3f, -6.2f), lookAt, westAt };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        var views = new[] { new[] { new Vector2(15.5f, -4.8f), new Vector2(2f, -0.5f) }, new[] { new Vector2(2.4f, -10.4f), sigAt }, new[] { new Vector2(5.4f, -13.2f), boxAt }, new[] { new Vector2(0.4f, -15.4f), jAt }, new[] { new Vector2(7.4f, 1.0f), new Vector2(3f, -7f) }, new[] { new Vector2(13.2f, -11.2f), new Vector2(2.5f, -0.5f) }, new[] { new Vector2(12.6f, -2.8f), new Vector2(-14f, 2.4f) } };
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 40 || Mathf.Abs(q.y) > 46) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.Contains("Mush") || t.name.StartsWith("Tree"); bool cut = false; float m = tree ? 3.0f : 0.5f;
            if (Mathf.Abs(q.x) < (tree ? 4.6f : 2.9f) && q.y > -43f && q.y < 41f) cut = true;                          // the track
            if (q.x > -22f && q.x < 17f && roadDist(q) < (tree ? 4.6f : 2.9f) && !t.name.StartsWith("Puddle")) cut = true;
            if (Vector2.Distance(q, sigAt) < 2.6f + m || Vector2.Distance(q, boxAt) < 2.6f + m || Vector2.Distance(q, jAt) < 2.2f + m) cut = true;
            if (SegDist(q, pathA, pathB) < 1.5f + m * 0.6f || SegDist(q, jAt, new Vector2(8.6f, -9.4f)) < 1.6f + m * 0.6f) cut = true;
            if (Vector2.Distance(q, hutAt) < 2.8f + m * 0.6f || Vector2.Distance(q, boardAt) < 1.4f + m * 0.6f || Vector2.Distance(q, westAt) < 1.4f + m * 0.6f || Vector2.Distance(q, mileAt) < 1.2f + m * 0.6f) cut = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float sd = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 15f && sd < 4.0f) cut = true; }
                foreach (var v in views) if (SegDist(q, v[0], v[1]) < 4.2f) cut = true;
            }
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // ---------- the track: crossing boards, ballast stones, buffer stop, tunnel mouth, hand trolley ----------
        var track = Group("Track_Dressing", area);
        foreach (var b in new[] { new Vector2(-1.5f, 0.94f), new Vector2(0f, 1.2f), new Vector2(1.5f, 0.94f) })
        {
            for (int i = 0; i < 6; i++) Cube("Crossing_Plank", track, W(b.x, 0.285f, -2.2f + i * 0.88f), new Vector3(b.y, 0.07f, 0.84f), Quaternion.Euler(0, R(-0.8f, 0.8f), 0), i % 2 == 0 ? weather : weatherL);
            var col = new GameObject("Crossing_Board_Collider", typeof(BoxCollider)); col.transform.SetParent(track, false); col.transform.position = W(b.x, 0.215f, 0); col.GetComponent<BoxCollider>().size = new Vector3(b.y, 0.21f, 5.25f);
        }
        for (float z = -39f; z < 39.5f; z += 0.55f) foreach (var s in new[] { -1f, 1f })
        {
            var q = new Vector2(s * R(1.75f, 2.35f), z + R(-0.2f, 0.2f)); if (Mathf.Abs(q.y) < 3.1f) continue;
            Ball("Ballast_Stone", track, W(q, R(0.03f, 0.09f)), new Vector3(R(0.18f, 0.34f), R(0.1f, 0.18f), R(0.18f, 0.32f)), Quaternion.Euler(0, R(0, 180), 0), rng.Next(3) == 0 ? ballastL : ballast);
        }
        var buffer = Group("Buffer_Stop", track);
        foreach (var x in new[] { -0.75f, 0.75f }) { Beam("Buffer_Leg", buffer, W(x, 0.1f, 38.4f), W(x, 1.2f, 39.5f), 0.22f, rust); Beam("Buffer_Upright", buffer, W(x, 0.1f, 39.5f), W(x, 1.35f, 39.5f), 0.24f, rust); }
        Cube("Buffer_Beam", buffer, W(0, 1.15f, 39.35f), new Vector3(2.5f, 0.36f, 0.3f), Quaternion.identity, red);
        var tunnel = Group("Tunnel_Mouth", track);
        foreach (var x in new[] { -2.7f, 2.7f }) for (int k = 0; k < 5; k++) Cube("Portal_Block", tunnel, W(x + R(-0.05f, 0.05f), 0.4f + k * 0.78f, -39.6f), new Vector3(1.2f, 0.74f, 1.2f), Quaternion.Euler(0, R(-3, 3), 0), k % 2 == 0 ? stoneD : stone);
        for (int k = 0; k <= 8; k++) { float a = Mathf.PI * k / 8f; Cube("Arch_Stone", tunnel, W(-Mathf.Cos(a) * 2.7f, 3.75f + Mathf.Sin(a) * 1.35f, -39.6f), new Vector3(1.15f, 0.8f, 1.2f), Quaternion.Euler(0, 0, 90f - k * 22.5f), k % 2 == 0 ? stone : stoneD); }
        Cube("Tunnel_Dark", tunnel, W(0, 2.2f, -40.7f), new Vector3(4.9f, 4.4f, 1.2f), Quaternion.identity, dark);
        Ball("Tunnel_Dark_Top", tunnel, W(0, 4.1f, -40.7f), new Vector3(4.6f, 2.2f, 1.2f), Quaternion.identity, dark);
        for (int i = 0; i < 14; i++) { float s2 = i % 2 == 0 ? -1f : 1f; float x = s2 * R(3.6f, 6.4f); Put(rocks[i % 5], "Portal_Rock", tunnel, x, R(-40.2f, -38.9f), R(0, 360), R(0.8f, 2.2f) * (Mathf.Abs(x) < 4.8f ? 1f : 0.7f), false, false, 0.0f, 0.2f); }
        var trolley = Group("Hand_Trolley", track); float tz = 15.5f;
        Cube("Trolley_Deck", trolley, W(0, 0.72f, tz), new Vector3(1.9f, 0.14f, 2.1f), Quaternion.identity, weather);
        foreach (var x in new[] { -0.8f, 0.8f }) foreach (var z in new[] { -0.7f, 0.7f }) Prim(PrimitiveType.Cylinder, "Trolley_Wheel", trolley, W(x, 0.56f, tz + z), new Vector3(0.5f, 0.06f, 0.5f), Quaternion.Euler(0, 0, 90f), rust);
        Beam("Pump_Stand", trolley, W(0, 0.78f, tz), W(0, 1.55f, tz), 0.2f, rust); Beam("Pump_Handle", trolley, W(0, 1.42f, tz - 0.85f), W(0, 1.7f, tz + 0.85f), 0.1f, metal);
        foreach (var z in new[] { -0.85f, 0.85f }) Beam("Pump_Grip", trolley, W(-0.4f, 1.56f + z * 0.16f, tz + z), W(0.4f, 1.56f + z * 0.16f, tz + z), 0.08f, weatherL);
        var tcol = new GameObject("Trolley_Collider", typeof(BoxCollider)); tcol.transform.SetParent(trolley, false); tcol.transform.position = W(0, 0.8f, tz); tcol.GetComponent<BoxCollider>().size = new Vector3(2f, 1.2f, 2.2f);

        // ---------- a quiet crossing: keeper's hut, warning board, telegraph line ----------
        var side = Group("Crossing_Side", area);
        var hut = Group("Keeper_Hut", side); var hq = Quaternion.Euler(0, 25f, 0); var hp = W(hutAt, 0);
        System.Func<float, float, float, Vector3> onHut = (x, y, z) => hp + hq * new Vector3(x, y, z);
        for (int k = 0; k < 8; k++) Cube("Hut_Plank", hut, onHut(0, 0.17f + k * 0.31f, 0), new Vector3(3.0f, 0.3f, 2.4f), hq, k % 2 == 0 ? logM : weather);
        foreach (var s in new[] { -1f, 1f }) Cube("Hut_Roof", hut, onHut(0, 2.95f, s * 0.72f), new Vector3(3.5f, 0.14f, 1.75f), hq * Quaternion.Euler(s * 28f, 0, 0), roof);
        Cube("Hut_Gable", hut, onHut(0, 2.72f, 0), new Vector3(2.96f, 0.5f, 1.2f), hq, weather);
        Cube("Hut_Door", hut, onHut(-0.65f, 0.98f, -1.22f), new Vector3(0.85f, 1.9f, 0.06f), hq, woodD); Ball("Door_Knob", hut, onHut(-0.38f, 0.98f, -1.28f), Vector3.one * 0.1f, hq, metal);
        Cube("Window_Frame", hut, onHut(0.7f, 1.45f, -1.22f), new Vector3(0.95f, 0.8f, 0.06f), hq, woodL); Cube("Window", hut, onHut(0.7f, 1.45f, -1.25f), new Vector3(0.8f, 0.66f, 0.04f), hq, dark);
        Cube("Window_Bar", hut, onHut(0.7f, 1.45f, -1.28f), new Vector3(0.06f, 0.66f, 0.02f), hq, woodL); Cube("Window_Bar", hut, onHut(0.7f, 1.45f, -1.28f), new Vector3(0.8f, 0.06f, 0.02f), hq, woodL);
        var hcol = new GameObject("Hut_Collider", typeof(BoxCollider)); hcol.transform.SetParent(hut, false); hcol.transform.position = onHut(0, 1.4f, 0); hcol.transform.rotation = hq; hcol.GetComponent<BoxCollider>().size = new Vector3(3.1f, 2.8f, 2.5f);
        Put(bench, "Keeper_Bench", side, 9.0f, 7.0f, 25f, 1.6f, false, true, 0.0f);
        Put(barrel, "Keeper_Barrel", side, 13.8f, 7.9f, 0, 1.0f, true, true, 0.0f);
        Put(lantern, "Keeper_Lantern", side, 10.6f, 6.7f, 0, 0.6f, true, false, 0.0f);
        Beam("Board_Post", side, W(boardAt, -0.1f), W(boardAt, 1.5f), 0.16f, weather);
        Cube("Warning_Board", side, W(boardAt, 1.75f), new Vector3(1.25f, 1.25f, 0.1f), faceQ, woodD);
        Prim(PrimitiveType.Quad, "Warning_Board_Face", side, W(boardAt, 1.75f) + face3 * 0.056f, new Vector3(1.18f, 1.18f, 1), faceQ * Quaternion.Euler(0, 180f, 0), sllM);
        var poles = new[] { -31f, -21f, -11f, 11f, 21f, 31f };
        for (int i = 0; i < poles.Length; i++)
        {
            var at = new Vector2(-4.6f, poles[i]); Beam("Telegraph_Pole", side, W(at, -0.1f), W(at, 6.4f), 0.22f, logM); Cube("Pole_Arm", side, W(at, 6.15f), new Vector3(1.2f, 0.12f, 0.12f), Quaternion.identity, logM);
            if (i > 0) foreach (var x in new[] { -0.5f, 0.5f }) { var a = W(-4.6f + x, 6.25f, poles[i - 1]); var b = W(-4.6f + x, 6.25f, poles[i]); var mid = (a + b) * 0.5f + Vector3.down * (poles[i] - poles[i - 1] > 15f ? 0.7f : 0.35f); Beam("Wire", side, a, mid, 0.025f, metal); Beam("Wire", side, mid, b, 0.025f, metal); }
        }

        // ---------- Beat 1 (opening): the quiet crossing with its barrier stuck ----------
        var b1 = Group("Beat1_Opening_StuckBarrier", story);
        var postsG = Group("Barrier_Posts", b1);
        foreach (var x in new[] { -5f, 5f })
        {
            Cube("Post_Base", postsG, W(x, 0.08f, 3.65f), new Vector3(0.85f, 0.16f, 0.85f), Quaternion.identity, stoneD);
            Cube("Post_Column", postsG, W(x, 0.65f, 3.65f), new Vector3(0.46f, 1.15f, 0.46f), Quaternion.identity, white);
            Cube("Post_Band", postsG, W(x, 0.7f, 3.65f), new Vector3(0.48f, 0.3f, 0.48f), Quaternion.identity, red);
            Prim(PrimitiveType.Cylinder, "Pivot", postsG, W(x, 1.32f, 3.5f), new Vector3(0.28f, 0.3f, 0.28f), Quaternion.Euler(0, 0, 90f), rust);
        }
        System.Action<Transform, float, float> arm = (g, x, angle) =>
        {
            var pivot = W(x, 1.32f, 3.5f); var d = new Vector3(0, Mathf.Sin(angle * Mathf.Deg2Rad), -Mathf.Cos(angle * Mathf.Deg2Rad)); var q = Quaternion.LookRotation(d); var off = Vector3.right * (x < 0 ? 0.36f : -0.36f);
            for (int k = 0; k < 7; k++) Cube("Arm_Stripe", g, pivot + off + d * (0.2f + k * 0.76f + 0.38f), new Vector3(0.16f, 0.24f - k * 0.012f, 0.76f), q, k % 2 == 0 ? red : white);
            Cube("Arm_Tail", g, pivot + off - d * 0.3f, new Vector3(0.14f, 0.18f, 0.9f), q, rust); Cube("Counterweight", g, pivot + off - d * 0.75f, new Vector3(0.36f, 0.5f, 0.42f), q, dark);
        };
        var stuck = Group("Barrier_Stuck", b1); arm(stuck, 5f, 5f); arm(stuck, -5f, 12f);
        Beam("Jammed_Branch", stuck, W(5.9f, 0.08f, 5.0f), W(4.55f, 1.35f, 3.95f), 0.17f, logM); Beam("Jammed_Twig", stuck, W(5.3f, 0.65f, 4.55f), W(5.75f, 1.25f, 4.3f), 0.08f, logM);
        for (int i = 0; i < 5; i++) Ring("Slack_Chain", stuck, W(5.32f, 0.95f - i * 0.17f, 3.42f), i % 2 == 0 ? Vector3.up : Vector3.forward, Vector3.right, 0.09f, 0.035f, rust, 8);

        // ---------- Beat 2 (arm raise): the crossing signal and its inspection box ----------
        var b2 = Group("Beat2_ArmRaise_Signal", story);
        var sig = Group("Crossing_Signal", b2); var sp = W(sigAt, 0);
        Cube("Signal_Base", sig, sp + Vector3.up * 0.12f, new Vector3(0.9f, 0.24f, 0.9f), faceQ, stoneD);
        Beam("Signal_Pole", sig, sp, sp + Vector3.up * 5.35f, 0.24f, white);
        for (int k = 0; k < 4; k++) Prim(PrimitiveType.Cylinder, "Pole_Band", sig, sp + Vector3.up * (0.45f + k * 0.32f), new Vector3(0.255f, 0.08f, 0.255f), Quaternion.identity, dark);
        Cube("Lamp_Board", sig, sp + Vector3.up * 4.75f + face3 * 0.16f, new Vector3(1.55f, 0.66f, 0.18f), faceQ, dark);
        var lamps = new List<Vector3>();
        foreach (var s in new[] { -0.42f, 0.42f })
        {
            var at = sp + Vector3.up * 4.75f + face3 * 0.27f + faceSide * s; lamps.Add(at);
            Prim(PrimitiveType.Cylinder, "Lamp_Rim", sig, at - face3 * 0.01f, new Vector3(0.52f, 0.025f, 0.52f), Quaternion.LookRotation(Vector3.up, face3), metal);
            Cube("Lamp_Hood", sig, at + Vector3.up * 0.29f + face3 * 0.1f, new Vector3(0.54f, 0.06f, 0.26f), faceQ * Quaternion.Euler(12f, 0, 0), dark);
        }
        foreach (var k in new[] { 0, 1 })
        {
            var q = faceQ * Quaternion.Euler(0, 0, k == 0 ? 34f : -34f); var at = sp + Vector3.up * 3.55f + face3 * (0.17f + k * 0.07f);
            Cube("Crossbuck_Board", sig, at, new Vector3(2.15f, 0.42f, 0.06f), q, white);
            Prim(PrimitiveType.Quad, "Crossbuck_Face", sig, at + face3 * 0.034f, new Vector3(2.13f, 0.41f, 1), q * Quaternion.Euler(0, 180f, 0), k == 0 ? cbR : cbC);
        }
        var hatch = sp + Vector3.up * 2.05f + face3 * 0.24f;
        Cube("Inspection_Box", sig, hatch - face3 * 0.04f, new Vector3(0.62f, 0.72f, 0.24f), faceQ, iron);
        var shut = Group("Signal_Hatch_Closed", b2);
        Cube("Hatch_Door", shut, hatch + face3 * 0.1f, new Vector3(0.54f, 0.64f, 0.05f), faceQ, iron); Cube("Hatch_Handle", shut, hatch + face3 * 0.14f + faceSide * 0.15f, new Vector3(0.07f, 0.18f, 0.05f), faceQ, metal);
        for (int i = 0; i < 3; i++) Cube("Hatch_Rust", shut, hatch + face3 * 0.128f + faceSide * R(-0.2f, 0.1f) + Vector3.up * R(-0.26f, 0.2f), new Vector3(R(0.07f, 0.16f), R(0.05f, 0.1f), 0.008f), faceQ * Quaternion.Euler(0, 0, R(0, 90)), rust);
        var open = Group("Signal_Hatch_Open", b2);
        Cube("Hatch_Inside", open, hatch + face3 * 0.085f, new Vector3(0.52f, 0.62f, 0.02f), faceQ, dark);
        var hinge = hatch + face3 * 0.1f - faceSide * 0.27f; var swing = faceQ * Quaternion.Euler(0, 108f, 0);
        Cube("Open_Door", open, hinge + swing * Vector3.right * 0.27f, new Vector3(0.54f, 0.64f, 0.05f), swing, iron);
        for (int i = 0; i < 4; i++) { var x = faceSide * (-0.18f + i * 0.12f); var m = i % 3 == 0 ? red : (i % 3 == 1 ? yellow : wireBlue); Beam("Inside_Wire", open, hatch + face3 * 0.11f + x + Vector3.up * 0.22f, hatch + face3 * 0.15f + x * 0.4f, 0.03f, m); Beam("Inside_Wire", open, hatch + face3 * 0.15f + x * 0.4f, hatch + face3 * 0.11f + x + Vector3.down * 0.24f, 0.03f, m); }
        open.gameObject.SetActive(false);

        // ---------- Beat 3 (squat): the maintenance box and the tools around it ----------
        var b3 = Group("Beat3_Squat_MaintenanceTools", story);
        var mbox = Group("Maintenance_Box", b3); var bp = W(boxAt, 0);
        Cube("Box_Body", mbox, bp + Vector3.up * 0.46f, new Vector3(1.75f, 0.84f, 0.85f), faceQ, iron);
        foreach (var s in new[] { -0.8f, 0.8f }) Cube("Box_Strap", mbox, bp + Vector3.up * 0.46f + faceSide * s, new Vector3(0.1f, 0.88f, 0.89f), faceQ, rust);
        Cube("Box_Inside", mbox, bp + Vector3.up * 0.885f, new Vector3(1.56f, 0.02f, 0.68f), faceQ, dark);
        var lidDir = (Vector3.up * 0.97f - face3 * 0.24f).normalized;
        Cube("Box_Lid", mbox, bp + Vector3.up * 0.89f - face3 * 0.43f + lidDir * 0.42f, new Vector3(1.75f, 0.08f, 0.85f), Quaternion.LookRotation(lidDir, face3), iron);
        Prim(PrimitiveType.Quad, "Box_Label", mbox, bp + Vector3.up * 0.5f + face3 * 0.432f, new Vector3(1.15f, 0.29f, 1), faceQ * Quaternion.Euler(0, 180f, 0), maintM);
        Beam("Stored_Rod", mbox, bp + Vector3.up * 0.92f + faceSide * 0.5f, bp + Vector3.up * 1.3f - face3 * 0.25f + faceSide * 0.62f, 0.07f, weatherL);
        var mcol = new GameObject("Box_Collider", typeof(BoxCollider)); mcol.transform.SetParent(mbox, false); mcol.transform.position = bp + Vector3.up * 0.55f; mcol.transform.rotation = faceQ; mcol.GetComponent<BoxCollider>().size = new Vector3(1.8f, 1.1f, 0.9f);
        var tools = new[] { new Vector2(7.9f, -8.5f), new Vector2(8.3f, -10.4f), new Vector2(10.0f, -10.6f), new Vector2(11.4f, -9.9f), new Vector2(6.9f, -10.0f) };
        var toolNames = new[] { "Wrench", "Hammer", "WireCoil", "OilCan", "Pliers" };
        for (int i = 0; i < tools.Length; i++)
        {
            var q = tools[i]; var g = Pickup(b3, "Pickup_Tool_" + toolNames[i], q, new Vector3(1.0f, 0.6f, 1.0f)); var c = W(q, 0.11f); var tq = Quaternion.Euler(0, R(0, 360), 0); var ax = tq * Vector3.right; var az = tq * Vector3.forward;
            if (i == 0) { Beam("Handle", g, c - ax * 0.3f, c + ax * 0.3f, 0.1f, metal); Ring("Jaw", g, c + ax * 0.42f, ax, az, 0.13f, 0.08f, metal, 9); Ring("Eye", g, c - ax * 0.4f, ax, az, 0.1f, 0.07f, metal, 9); }
            else if (i == 1) { Beam("Handle", g, c - ax * 0.36f, c + ax * 0.3f, 0.1f, woodL); Cube("Head", g, c + ax * 0.34f + Vector3.up * 0.03f, new Vector3(0.18f, 0.18f, 0.44f), tq, metal); Cube("Grip", g, c - ax * 0.25f, new Vector3(0.24f, 0.12f, 0.12f), tq, red); }
            else if (i == 2) { for (int k = 0; k < 4; k++) Ring("Coil", g, c + Vector3.up * (k * 0.035f - 0.03f), ax, az, 0.3f - k * 0.025f, 0.055f, copper); Beam("Coil_End", g, c + ax * 0.28f, c + ax * 0.55f + az * 0.15f, 0.045f, copper); }
            else if (i == 3) { Prim(PrimitiveType.Cylinder, "Can", g, W(q, 0.22f), new Vector3(0.34f, 0.18f, 0.34f), Quaternion.identity, red); Prim(PrimitiveType.Cylinder, "Cap", g, W(q, 0.43f), new Vector3(0.14f, 0.04f, 0.14f), Quaternion.identity, metal); Beam("Spout", g, W(q, 0.34f) + ax * 0.12f, W(q, 0.58f) + ax * 0.48f, 0.05f, metal); Ring("Can_Grip", g, W(q, 0.42f) - ax * 0.12f, ax, Vector3.up, 0.12f, 0.035f, metal, 8); }
            else { foreach (var s in new[] { -1f, 1f }) { Beam("Jaw", g, c + Vector3.up * (s * 0.02f), c + ax * 0.26f + az * (s * 0.09f), 0.07f, metal); Beam("Grip", g, c + Vector3.up * (s * 0.02f), c - ax * 0.34f - az * (s * 0.17f), 0.09f, yellow); } Ball("Pivot", g, c, Vector3.one * 0.12f, tq, dark); }
        }
        var bag = Group("Toolbag_Packed", b3); var bagAt = new Vector2(8.7f, -8.0f);
        Ball("Bag", bag, W(bagAt, 0.24f), new Vector3(0.8f, 0.48f, 0.5f), faceQ, burlap); Ring("Bag_Handle", bag, W(bagAt, 0.5f), faceSide, Vector3.up, 0.22f, 0.05f, woodD, 10);
        Beam("Bag_Tool", bag, W(bagAt, 0.38f) + faceSide * 0.15f, W(bagAt, 0.78f) + faceSide * 0.34f, 0.07f, woodL); Beam("Bag_Tool", bag, W(bagAt, 0.38f) - faceSide * 0.1f, W(bagAt, 0.74f) - faceSide * 0.28f, 0.07f, metal);
        bag.gameObject.SetActive(false);

        // ---------- Beat 4 (side bend): the cables and the signal connection ----------
        var b4 = Group("Beat4_SideBend_Cables", story);
        var junction = Group("Junction_Post", b4); var jp = W(jAt, 0);
        Beam("Junction_Leg", junction, jp, jp + Vector3.up * 0.85f, 0.2f, weather);
        Cube("Junction_Box", junction, jp + Vector3.up * 1.02f, new Vector3(0.72f, 0.5f, 0.32f), faceQ, iron);
        Cube("Junction_Panel", junction, jp + Vector3.up * 1.02f + face3 * 0.17f, new Vector3(0.58f, 0.36f, 0.02f), faceQ, dark);
        foreach (var s in new[] { -0.17f, 0f, 0.17f }) Ball("Terminal", junction, jp + Vector3.up * 1.04f + face3 * 0.19f + faceSide * s, Vector3.one * 0.09f, faceQ, copper);
        var jcol = new GameObject("Junction_Collider", typeof(CapsuleCollider)); jcol.transform.SetParent(junction, false); jcol.transform.position = jp; var jc = jcol.GetComponent<CapsuleCollider>(); jc.radius = 0.28f; jc.height = 1.4f; jc.center = Vector3.up * 0.7f;
        System.Action<Transform, string, Vector3[], float, Material> run = (g, n, pts, dia, m) => { for (int i = 0; i + 1 < pts.Length; i++) { Beam(n, g, pts[i], pts[i + 1], dia, m); if (i > 0) Ball(n + "_Bend", g, pts[i], Vector3.one * dia, Quaternion.identity, m); } };
        var wires = Group("Cable_Runs", b4);
        var cableEnd = W(4.55f, 0.07f, -10.35f);
        run(wires, "Signal_Cable", new[] { W(6.35f, 0.9f, -6.0f), W(6.1f, 0.07f, -6.5f), W(5.5f, 0.07f, -7.7f), W(5.5f, 0.07f, -8.8f), W(5.05f, 0.07f, -9.7f), cableEnd }, 0.1f, rubber);
        run(wires, "Box_Cable", new[] { W(8.95f, 0.07f, -9.0f), W(7.6f, 0.07f, -9.35f), W(6.0f, 0.07f, -11.5f), W(4.6f, 0.07f, -12.3f), W(3.85f, 0.07f, -11.95f), W(3.7f, 0.82f, -11.75f) }, 0.08f, rubber);
        run(wires, "Rail_Lead", new[] { W(3.45f, 0.82f, -11.75f), W(2.7f, 0.07f, -12.3f), W(1.95f, 0.16f, -12.5f), W(0.84f, 0.24f, -12.65f) }, 0.07f, rubber);
        var port = jp + Vector3.up * 0.82f + face3 * 0.12f + faceSide * 0.12f;
        var loose = Group("Cable_Loose", b4);
        var tipA = cableEnd + new Vector3(-0.32f, 0.03f, -0.3f);
        run(loose, "Loose_End", new[] { cableEnd, tipA }, 0.1f, rubber);
        var tipB = jp + Vector3.up * 0.42f + face3 * 0.42f + faceSide * 0.3f;
        run(loose, "Dangling_Lead", new[] { port, port + face3 * 0.22f + Vector3.down * 0.12f + faceSide * 0.12f, tipB }, 0.09f, rubber);
        foreach (var tip in new[] { tipA, tipB })
        {
            for (int k = 0; k < 4; k++) Beam("Frayed_Strand", loose, tip, tip + new Vector3(R(-0.16f, 0.16f), R(-0.14f, 0.06f), R(-0.16f, 0.16f)), 0.022f, copper);
            for (int k = 0; k < 4; k++) Cube("Spark", loose, tip + new Vector3(R(-0.2f, 0.2f), R(0.02f, 0.24f), R(-0.2f, 0.2f)), new Vector3(0.025f, R(0.07f, 0.13f), 0.025f), Quaternion.Euler(R(-60, 60), R(0, 180), R(-60, 60)), glow);
        }
        Halo(loose, tipA + Vector3.up * 0.12f, 0.85f, haloGold); Halo(loose, tipB + Vector3.up * 0.08f, 0.75f, haloGold);
        var joined = Group("Cable_Connected", b4);
        run(joined, "Joined_Lead", new[] { cableEnd, W(4.05f, 0.07f, -11.15f), W(3.85f, 0.2f, -11.55f), port }, 0.1f, rubber);
        Ball("Status_Lamp", joined, jp + Vector3.up * 1.36f, Vector3.one * 0.2f, Quaternion.identity, glowGreen); Halo(joined, jp + Vector3.up * 1.36f + face3 * 0.1f, 0.9f, haloGold);
        joined.gameObject.SetActive(false);

        // ---------- Beat 5 (leg raise): the uneven path beside the line ----------
        var b5 = Group("Beat5_LegRaise_RailsidePath", story); var rough = Group("Uneven_Path", b5);
        for (int i = 0; i < 150; i++)
        {
            var q = Vector2.Lerp(pathA, pathB, R(-0.05f, 1.05f)) + new Vector2(R(-0.85f, 1.0f), 0);
            Ball("Path_Gravel", rough, W(q, R(0.0f, 0.03f)), new Vector3(R(0.16f, 0.4f), R(0.05f, 0.1f), R(0.16f, 0.4f)), Quaternion.Euler(0, R(0, 180), 0), rng.Next(3) == 0 ? ballast : ballastL);
        }
        var obstacles = new[] { new Vector2(3.35f, -8.3f), new Vector2(3.4f, -6.9f), new Vector2(3.3f, -5.5f), new Vector2(3.45f, -4.1f) };
        Cube("Old_Sleeper", rough, W(obstacles[0], 0.14f), new Vector3(1.9f, 0.2f, 0.38f), Quaternion.Euler(4f, 17f, 5f), sleeper);
        for (int i = 0; i < 6; i++) Put(rocks[i % 5], "Loose_Rock", rough, obstacles[1].x + R(-0.65f, 0.65f), obstacles[1].y + R(-0.22f, 0.22f), R(0, 360), R(0.3f, 0.55f), false, false, 0.02f, 0.03f);
        Cube("Broken_Plank", rough, W(obstacles[2].x - 0.38f, 0.16f, obstacles[2].y + 0.1f), new Vector3(1.0f, 0.1f, 0.34f), Quaternion.Euler(0, -14f, 13f), weatherL);
        Cube("Broken_Plank", rough, W(obstacles[2].x + 0.55f, 0.1f, obstacles[2].y - 0.12f), new Vector3(0.75f, 0.1f, 0.34f), Quaternion.Euler(6f, 9f, -8f), weatherL);
        Beam("Rail_Offcut", rough, W(obstacles[3].x - 0.85f, 0.16f, obstacles[3].y - 0.22f), W(obstacles[3].x + 0.85f, 0.2f, obstacles[3].y + 0.2f), 0.17f, rust);
        foreach (var o in obstacles) { var peg = new Vector2(4.5f, o.y); Beam("Marker_Peg", rough, W(peg, -0.05f), W(peg, 0.55f), 0.11f, weather); Cube("Peg_Cap", rough, W(peg, 0.6f), new Vector3(0.14f, 0.1f, 0.14f), Quaternion.identity, white); }

        // ---------- Beat 6 (jumping jacks): the warning lights ----------
        var b6 = Group("Beat6_JumpingJacks_WarningLights", story);
        var fix = Group("Lamp_Fittings", b6); var off = Group("Lamps_Off", b6); var onL = Group("Lamps_On", b6);
        var wsp = W(westAt, 0);
        Beam("West_Signal_Pole", fix, wsp, wsp + Vector3.up * 2.75f, 0.2f, white); Cube("West_Lamp_Board", fix, wsp + Vector3.up * 2.95f + face3 * 0.08f, new Vector3(1.15f, 0.5f, 0.16f), faceQ, dark);
        var wcol = new GameObject("West_Signal_Collider", typeof(CapsuleCollider)); wcol.transform.SetParent(fix, false); wcol.transform.position = wsp; var wc = wcol.GetComponent<CapsuleCollider>(); wc.radius = 0.18f; wc.height = 2.8f; wc.center = Vector3.up * 1.4f;
        var all = new List<KeyValuePair<Vector3, float>>();
        foreach (var l in lamps) all.Add(new KeyValuePair<Vector3, float>(l + face3 * 0.03f, 0.42f));
        foreach (var s in new[] { -0.3f, 0.3f }) all.Add(new KeyValuePair<Vector3, float>(wsp + Vector3.up * 2.95f + face3 * 0.19f + faceSide * s, 0.32f));
        foreach (var x in new[] { -5f, 5f }) { var at = W(x, 1.87f, 3.65f); Prim(PrimitiveType.Cylinder, "Post_Lamp_Seat", fix, at + Vector3.down * 0.17f, new Vector3(0.34f, 0.05f, 0.34f), Quaternion.identity, dark); all.Add(new KeyValuePair<Vector3, float>(at, 0.34f)); }
        for (int i = 0; i < all.Count; i++)
        {
            var at = all[i].Key; var s = all[i].Value; var flat = i < 4 ? new Vector3(s, s, s * 0.45f) : Vector3.one * s; var q = i < 4 ? faceQ : Quaternion.identity;
            Ball("Lens_Dim", off, at, flat, q, lensRed);
            Ball("Lens_Lit", onL, at, flat * 1.06f, q, glowRed);
            Halo(onL, at + (i < 4 ? face3 * 0.25f : Vector3.zero), s * 4.2f, haloRed);
        }
        foreach (var at in new[] { lamps[0] + faceSide * 0.42f + face3 * 0.8f, wsp + Vector3.up * 2.9f + face3 * 0.7f, W(5f, 2.4f, 3.3f), W(-5f, 2.4f, 3.3f) })
        { var li = new GameObject("Warning_Light", typeof(Light)); li.transform.SetParent(onL, false); li.transform.position = at; var lc = li.GetComponent<Light>(); lc.type = LightType.Point; lc.color = new Color(1f, 0.16f, 0.08f); lc.range = 6.5f; lc.intensity = 7f; lc.shadows = LightShadows.None; }
        onL.gameObject.SetActive(false);

        // ---------- Beat 7 (closing): the barrier lifts and the road carries on ----------
        var b7 = Group("Beat7_Closing_PassCrossing", story);
        var lifted = Group("Barrier_Open", b7); arm(lifted, 5f, 80f); arm(lifted, -5f, 80f); lifted.gameObject.SetActive(false);
        var beyond = Group("Beyond_Crossing", b7); var mq = faceQ * Quaternion.Euler(0, 180f, 0);
        Cube("Milestone", beyond, W(mileAt, 0.45f), new Vector3(0.72f, 0.9f, 0.34f), mq, stone);
        Prim(PrimitiveType.Cylinder, "Milestone_Top", beyond, W(mileAt, 0.9f), new Vector3(0.72f, 0.17f, 0.72f), mq * Quaternion.Euler(90f, 0, 0), stone);
        Prim(PrimitiveType.Quad, "Milestone_Face", beyond, W(mileAt, 0.55f) + mq * Vector3.back * 0.175f, new Vector3(0.62f, 0.72f, 1), mq, mileM);
        for (int i = 0; i < 6; i++) Put(i % 2 == 0 ? flowers : tuft, "Milestone_Plant", beyond, mileAt.x + R(-0.9f, 0.9f), mileAt.y - R(0.3f, 0.9f), R(0, 360), R(0.5f, 0.8f), false, false, 0.0f, 0.03f);

        // ---------- ground and planting ----------
        var plants = Group("Planting", area);
        for (int i = 0; i < 130; i++)
        {
            var q = new Vector2(R(2.6f, 13f), R(-15f, -3f));
            if (SegDist(q, pathA, pathB) < 1.5f || SegDist(q, jAt, new Vector2(8.8f, -9.4f)) < 2.2f || Vector2.Distance(q, sigAt) < 2.2f || Vector2.Distance(q, boxAt) < 2.6f || Vector2.Distance(q, jAt) < 1.8f || roadDist(q) < 3.0f) continue;
            Ball("Yard_Gravel", plants, W(q, 0.01f), new Vector3(R(0.12f, 0.3f), R(0.04f, 0.09f), R(0.12f, 0.3f)), Quaternion.Euler(0, R(0, 180), 0), ballastL);
        }
        for (int i = 0; i < 90; i++)
        {
            var q = new Vector2(R(4.5f, 11.5f), R(-13.5f, -4.5f)); if (SegDist(q, pathA, pathB) < 1.2f) continue;
            Ball("Yard_Gravel", plants, W(q, 0.005f), new Vector3(R(0.1f, 0.24f), R(0.03f, 0.07f), R(0.1f, 0.24f)), Quaternion.Euler(0, R(0, 180), 0), ballast);
        }
        for (int i = 0; i < 620; i++)
        {
            var q = new Vector2(R(-17f, 18f), R(-20f, 14f)); float rd = roadDist(q);
            if (rd < 2.9f || Mathf.Abs(q.x) < 2.8f) continue;
            if (q.x > 2f && q.x < 12.6f && q.y > -14f && q.y < -3f) continue;                                                // the signal yard
            if (Vector2.Distance(q, hutAt) < 2.8f || Vector2.Distance(q, boardAt) < 1.0f || Vector2.Distance(q, westAt) < 1.1f || Vector2.Distance(q, mileAt) < 1.0f || Vector2.Distance(q, new Vector2(9f, 7f)) < 1.3f) continue;
            bool near = rd < 5.5f;
            Put(i % 7 == 0 ? flowers : (!near && i % 13 == 0 ? bushes[i % 3] : (i % 5 == 0 ? fern : (i % 3 == 0 ? tall : tuft))), "Crossing_Plant", plants, q.x, q.y, R(0, 360), R(0.55f, 1.0f), false, false, G(q.x, q.y), 0.04f);
        }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_ArriveCrossing", new Vector2(9.6f, 0.2f), new Vector2(0f, 0f));
        Anchor(spots, "Spot_Beat2_CheckSignal", new Vector2(5.35f, -6.95f), sigAt);
        Anchor(spots, "Spot_Beat3_CollectTools", new Vector2(8.75f, -9.6f), boxAt);
        Anchor(spots, "Spot_Beat4_InspectLeft", new Vector2(2.55f, -10.55f), jAt);
        Anchor(spots, "Spot_Beat4_InspectRight", new Vector2(4.75f, -13.0f), jAt);
        Anchor(spots, "Spot_Beat5_PathStart", pathA, pathB);
        Anchor(spots, "Spot_Beat5_PathEnd", pathB, new Vector2(8f, -0.5f));
        Anchor(spots, "Spot_Beat6_WarningLights", new Vector2(8.2f, -1.0f), new Vector2(3f, -2f));
        Anchor(spots, "Spot_Beat7_RoadBeyond", lookAt, new Vector2(-20f, 3.4f));
        StoryCam(cams, "Cam_D16_Opening", W(16.4f, 5.6f, -1.7f), W(1.5f, 1.2f, 0.4f), 48f);
        StoryCam(cams, "Cam_D16_Signal", W(1.9f, 3.3f, -10.9f), W(6.4f, 3.1f, -5.9f), 48f);
        StoryCam(cams, "Cam_D16_Tools", W(6.3f, 4.2f, -13.5f), W(9.2f, 0.2f, -9.2f), 50f);
        StoryCam(cams, "Cam_D16_Cables", W(1.4f, 3.0f, -15.2f), W(4.4f, 0.4f, -10.9f), 46f);
        StoryCam(cams, "Cam_D16_RailsidePath", W(6.9f, 4.3f, -12.4f), W(2.9f, 0.0f, -5.6f), 48f);
        StoryCam(cams, "Cam_D16_WarningLights", W(0.2f, 4.3f, -14.8f), W(1.2f, 2.3f, -1.5f), 50f);
        StoryCam(cams, "Cam_D16_Closing", W(12.6f, 5.0f, -0.6f), W(-9f, 0.9f, 1.8f), 44f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day16 built; cleared=" + cleared;
    }
}
#endif
