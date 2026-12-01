#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 6 "The Whispering Stream", laid out to the storyboard. No gameplay scripts: later gameplay finds
// the props under Day_06_WhisperingStream/Story_Beats and switches the inactive "after" states on.
// Re-runnable (rebuilds "Stream_Area", "Story_Beats" and "Story_Cameras"). Greybox walk colliders are kept.
public static class EnvArtDay06
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const string Tex = "Assets/_Project/Art/Textures/Story/";
    const float Y = 0.056f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;

    // trail through the day, local to the day centre (it crosses the stream on the stepping stones)
    static readonly Vector2[] Trail = { new Vector2(-18.4f, -28.4f), new Vector2(-9.1f, -15.6f), new Vector2(0, 0), new Vector2(3.5f, 10.5f), new Vector2(8.1f, 15.4f), new Vector2(13.6f, 19.9f), new Vector2(23.3f, 23.9f), new Vector2(32, 26.5f) };

    static GameObject P(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g == null) Debug.LogWarning("Missing " + path); return g; }
    static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); }
    static Vector3 W(float x, float y, float z) { return new Vector3(C.x + x, y, C.z + z); }
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    static float G(float x, float z) { float best = 0; foreach (var h in Physics.RaycastAll(new Vector3(C.x + x, 400, C.z + z), Vector3.down, 800)) if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y); return best; }
    static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = new Bounds(g.transform.position, Vector3.zero); if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); } return b; }
    static float SegDist(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); return Vector2.Distance(p, a + d * t); }
    static float TrailDist(float x, float z) { float best = 999; for (int i = 0; i + 1 < Trail.Length; i++) best = Mathf.Min(best, SegDist(new Vector2(x, z), Trail[i], Trail[i + 1])); return best; }
    // middle of the stream at local x (it is about 6 m wide)
    static float StreamZ(float x) { return x < 4f ? Mathf.Lerp(5f, 11f, Mathf.InverseLerp(-30f, 4f, x)) : Mathf.Lerp(11f, 9f, Mathf.InverseLerp(4f, 30f, x)); }
    static Transform Group(string n, Transform p) { var g = new GameObject(n).transform; g.SetParent(p, false); return g; }

    // places a prefab so that its bounds are centred on (x,z), stand on height y and measure "size" (width, or height)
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
    // squashes a placed rock to a given height and sets the height of its top
    static void Flatten(GameObject s, float height, float top)
    {
        if (s == null) return; var ls = s.transform.localScale; s.transform.localScale = new Vector3(ls.x, ls.y * height / Mathf.Max(0.01f, B(s).size.y), ls.z);
        s.transform.position += Vector3.up * (top - B(s).max.y);
    }
    static GameObject Prim(PrimitiveType t, string n, Transform p, Vector3 pos, Vector3 scale, Quaternion rot, Material m, bool collide = false)
    {
        var g = GameObject.CreatePrimitive(t); g.name = n; g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m; if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
    }
    static void Beam(string n, Transform p, Vector3 a, Vector3 b, float dia, Material m)
    { var d = b - a; Prim(PrimitiveType.Cylinder, n, p, (a + b) * 0.5f, new Vector3(dia, d.magnitude * 0.5f, dia), Quaternion.FromToRotation(Vector3.up, d.normalized), m); }
    static Material Mat(string name, string shader, Color color, Texture2D map = null)
    {
        string path = Mats + "Environment/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color); if (map != null) m.SetTexture("_BaseMap", map); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(m); return m;
    }
    static Material Lit(string name, Color c) { return Mat(name, "Universal Render Pipeline/Lit", c); }
    static Material Unlit(string name, Color c, Texture2D map = null) { return Mat(name, "Universal Render Pipeline/Unlit", c, map); }
    static void Transparent(Material m, BlendMode destination)
    {
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", destination == BlendMode.One ? 2f : 0f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)destination); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; EditorUtility.SetDirty(m);
    }
    // a soft glow that always faces the camera
    static void Halo(Transform p, Vector3 pos, float size, Material m)
    {
        var go = new GameObject("Halo", typeof(ParticleSystem)); go.transform.SetParent(p, false); go.transform.position = pos;
        var ps = go.GetComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = true; main.prewarm = true; main.duration = 2f; main.startLifetime = 2f; main.startSpeed = 0f; main.startSize = size; main.startColor = Color.white; main.maxParticles = 4;
        var em = ps.emission; em.rateOverTime = 1f; var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.35f, 0), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0.35f, 1) }); col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
    }
    // a flat picture with a paper backing; lies on the ground when only yawed
    static Transform Picture(string n, Transform p, Vector3 pos, float w, float h, float yaw, Material face, Material back)
    {
        var g = Group(n, p); g.position = pos; g.rotation = Quaternion.Euler(0, yaw, 0);
        Prim(PrimitiveType.Cube, "Paper", g, pos, new Vector3(w * 1.04f, 0.02f, h * 1.04f), g.rotation, back);
        var q = Prim(PrimitiveType.Quad, "Face", g, pos + Vector3.up * 0.013f, new Vector3(w, h, 1), g.rotation * Quaternion.Euler(90, 0, 0), face);
        q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; return g;
    }
    // a corked glass bottle with a rolled message inside, centred on pos, neck along "axis"
    static Transform Bottle(string n, Transform p, Vector3 pos, Vector3 axis, Material glass, Material paper, Material cork, Material cord)
    {
        var g = Group(n, p); g.position = pos; var a = axis.normalized; var rot = Quaternion.FromToRotation(Vector3.up, a);
        Prim(PrimitiveType.Cylinder, "Message_Roll", g, pos - a * 0.03f, new Vector3(0.17f, 0.25f, 0.17f), rot * Quaternion.Euler(0, 0, 8), paper);
        Prim(PrimitiveType.Cylinder, "Roll_Tie", g, pos - a * 0.03f, new Vector3(0.19f, 0.025f, 0.19f), rot * Quaternion.Euler(0, 0, 8), cord);
        Prim(PrimitiveType.Cylinder, "Glass_Body", g, pos - a * 0.04f, new Vector3(0.36f, 0.31f, 0.36f), rot, glass);
        Prim(PrimitiveType.Sphere, "Glass_Shoulder", g, pos + a * 0.27f, new Vector3(0.36f, 0.2f, 0.36f), rot, glass);
        Prim(PrimitiveType.Cylinder, "Glass_Neck", g, pos + a * 0.44f, new Vector3(0.13f, 0.12f, 0.13f), rot, glass);
        Prim(PrimitiveType.Cylinder, "Cork", g, pos + a * 0.6f, new Vector3(0.15f, 0.055f, 0.15f), rot, cork);
        return g;
    }
    static void Anchor(Transform p, string name, float x, float y, float z, float lookX, float lookZ)
    { var t = Group(name, p); t.position = W(x, y, z); var d = new Vector3(lookX - x, 0, lookZ - z); if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized); }
    static void StoryCam(Transform p, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = Group(name, p).gameObject; go.transform.position = pos; go.transform.LookAt(look);
        var c = go.AddComponent<Camera>(); c.fieldOfView = fov; c.farClipPlane = 600f; c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Camera.main ? Camera.main.backgroundColor : new Color(0.62f, 0.46f, 0.42f);
        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true;
        go.SetActive(false);
    }
    static Transform Pickup(Transform p, string name, float x, float z, Vector3 size)
    {
        var g = Group(name, p); g.position = W(x, Y, z);
        var col = g.gameObject.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = new Vector3(0, size.y * 0.5f, 0); col.size = size; return g;
    }

    [MenuItem("Tools/Environment Art/Detail Day 6 Whispering Stream")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay06_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_06_WhisperingStream").transform;
        var wp = GameObject.Find("WP_Day_06_WhisperingStream"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(606);
        foreach (var n in new[] { "Stream_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || t.name.StartsWith("Stepping_Stone_") || t.name == "Whisper_Stone_Interactable") foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;
        var area = Group("Stream_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark");
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab");
        var reed = P(Dir + "Env_Cover_Reed.prefab"); var lily = P(Dir + "Env_Cover_LilyPad.prefab");
        var trees = new[] { P(Dir + "Env_GP_SN_Tree_01.prefab"), P(Dir + "Env_GP_SN_Tree_03.prefab"), P(Dir + "Env_GP_BV_T3_03.prefab"), P(Dir + "Env_GP_BV_T2_04.prefab") };

        // ---------- clear the banks, the crossing and the sight lines ----------
        var padC = new[] { new Vector2(0.5f, 1.4f), new Vector2(6.6f, 18.0f) }; var padR = new[] { new Vector2(13.5f, 5.0f), new Vector2(6.4f, 3.8f) };
        var focus = new[] { new Vector2(-6.4f, 3.4f), new Vector2(-2.2f, 5.8f), new Vector2(3.5f, 10.5f), new Vector2(11, 5.5f), new Vector2(4.5f, 16.5f), new Vector2(10, 20), new Vector2(0, 0) };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 36 || Mathf.Abs(q.y) > 40) continue;
            bool tree = t.name.StartsWith("Env_GPTree"); bool cut = false;
            for (int i = 0; i < 2; i++) { float m = tree ? 3.2f : 0f; var d = q - padC[i]; if ((d.x * d.x) / ((padR[i].x + m) * (padR[i].x + m)) + (d.y * d.y) / ((padR[i].y + m) * (padR[i].y + m)) < 1f) cut = true; }
            if (Mathf.Abs(q.y - StreamZ(q.x)) < (tree ? 5.0f : 2.6f) && q.x > -16f && q.x < 18f) cut = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float side = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 15f && side < 4.4f) cut = true; }
                if (SegDist(q, new Vector2(-8, -12), new Vector2(0, 9)) < 5.0f) cut = true;           // opening view
                if (SegDist(q, new Vector2(2, 13), new Vector2(18, 25)) < 4.2f) cut = true;           // closing view
            }
            if (!tree && Vector2.Distance(q, new Vector2(-4.5f, -7.5f)) < 4.5f) cut = true;
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        var muted = M("Environment/M_Story_LogMuted");
        if (muted) foreach (var r in GameObject.Find("Environment/Vegetation/ExtraRocks").GetComponentsInChildren<Renderer>()) if (r.name == "Log" && Vector3.Distance(r.bounds.center, C) < 60f) r.sharedMaterial = muted;

        // ---------- ground: a dirt bank on each side of the crossing ----------
        var land = M("Greybox/GB_Landing_Dirt");
        for (int i = 0; i < 2; i++) Prim(PrimitiveType.Cylinder, i == 0 ? "South_Bank_Pad" : "North_Bank_Pad", area, W(padC[i].x, Y - 0.012f - i * 0.001f, padC[i].y), new Vector3(padR[i].x * 2f, 0.008f, padR[i].y * 2f), Quaternion.identity, land).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // ---------- shade: big overhanging trees behind and beside the clearing ----------
        var shade = Group("Shade_Trees", area); int ti = 0;
        foreach (var v in new[] { new Vector2(-15.5f, 1.0f), new Vector2(-14.5f, 14.5f), new Vector2(-9.0f, 18.5f), new Vector2(-3.5f, 21.5f), new Vector2(-15.0f, 23.0f), new Vector2(1.0f, 25.5f), new Vector2(16.5f, 1.5f), new Vector2(18.5f, 15.0f), new Vector2(7.5f, 27.5f), new Vector2(-8.5f, 26.0f), new Vector2(21.5f, 8.0f), new Vector2(13.0f, -5.5f), new Vector2(-20.0f, 8.0f) })
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(trees[ti % trees.Length], shade); go.name = "Shade_Tree_" + ti++;
            go.transform.position = W(v.x, G(v.x, v.y), v.y); go.transform.rotation = Quaternion.Euler(0, R(0, 360), 0); go.transform.localScale = Vector3.one * R(1.35f, 1.75f);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false; var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.4f; cap.height = 3f; cap.center = new Vector3(0, 1.5f, 0);
        }

        // ---------- Beat 2 (arm raise): a bottle caught in a low branch ----------
        var b2 = Group("Beat2_ArmRaise_BottleInBranch", story);
        Put(trees[0], "Branch_Tree", b2, -10.6f, 4.4f, 200, 6.0f, true, true, 0.0f, 0.05f);
        var branch = Group("Low_Branch", b2);
        Vector3 root = W(-10.4f, 2.7f, 4.3f), mid = W(-8.3f, 2.35f, 3.9f), tip = W(-5.5f, 2.05f, 3.2f);
        Beam("Limb_A", branch, root, mid, 0.3f, woodD); Beam("Limb_B", branch, mid, tip, 0.18f, woodD);
        Beam("Twig_A", branch, W(-6.7f, 2.17f, 3.5f), W(-6.1f, 2.65f, 4.0f), 0.1f, woodD); Beam("Twig_B", branch, W(-7.3f, 2.22f, 3.65f), W(-7.0f, 1.75f, 3.0f), 0.09f, woodD);
        foreach (var l in new[] { new Vector4(-8.6f, 2.3f, 4.2f, 1.3f), new Vector4(-4.9f, 1.95f, 3.35f, 0.8f), new Vector4(-6.0f, 2.5f, 4.2f, 0.75f) }) Put(bushes[(int)(l.w * 10) % 3], "Leaves", branch, l.x, l.z, R(0, 360), l.w, false, false, l.y, 0.05f);
        var glass = Lit("M_Story_BottleGlass", new Color(0.3f, 0.88f, 0.72f, 0.52f)); Transparent(glass, BlendMode.OneMinusSrcAlpha); glass.SetFloat("_Smoothness", 0.85f);
        var paper = Lit("M_Story_Paper", new Color(0.93f, 0.89f, 0.8f)); var cork = Lit("M_Story_Cork", new Color(0.55f, 0.37f, 0.2f)); var red = Lit("M_Story_EmergencyRed", new Color(0.72f, 0.1f, 0.07f));
        var held = Bottle("Bottle_In_Branch", b2, W(-6.05f, 1.74f, 3.22f), new Vector3(0.62f, 0.72f, -0.2f), glass, paper, cork, red);
        held.localScale = Vector3.one * 1.35f; held.position += Vector3.down * 0.1f;
        Beam("Snag_Cord", held, W(-6.05f, 2.17f, 3.34f), W(-5.7f, 1.98f, 3.14f), 0.035f, M("M_Env_PathLight"));
        var note = Unlit("M_Story_BottleNote", new Color(0.93f, 0.9f, 0.84f), AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_Story_BottleNote.png"));
        var opened = Group("Message_Opened", b2);
        Bottle("Empty_Bottle", opened, W(-4.7f, Y + 0.19f, 3.0f), new Vector3(0.9f, 0f, -0.4f), glass, glass, cork, glass);
        Picture("Message_Note", opened, W(-5.95f, Y + 0.03f, 3.0f), 1.0f, 1.25f, 24, note, paper);
        opened.gameObject.SetActive(false);

        // ---------- Beat 3 (squat): smooth stones to pick up at the water's edge ----------
        var b3 = Group("Beat3_Squat_StreamStones", story);
        var stoneC = new[] { Lit("M_Story_StoneBlue", new Color(0.38f, 0.5f, 0.62f)), Lit("M_Story_StoneWhite", new Color(0.86f, 0.85f, 0.8f)), Lit("M_Story_StoneRust", new Color(0.64f, 0.38f, 0.26f)) };
        var spots3 = new[] { new Vector2(-3.9f, 5.9f), new Vector2(-2.3f, 6.5f), new Vector2(-0.9f, 5.8f), new Vector2(-2.7f, 4.6f) };
        for (int i = 0; i < spots3.Length; i++)
        {
            var p = Pickup(b3, "Pickup_Stone_" + (i + 1), spots3[i].x, spots3[i].y, new Vector3(1.2f, 0.7f, 1.2f));
            for (int k = 0; k < 3; k++)
            {
                float x = spots3[i].x + R(-0.32f, 0.32f), z = spots3[i].y + R(-0.32f, 0.32f); float s = k == 0 ? R(0.64f, 0.76f) : R(0.32f, 0.44f);
                Prim(PrimitiveType.Sphere, "Smooth_Stone", p, W(x, Y + s * 0.2f, z), new Vector3(s, s * 0.5f, s * R(0.7f, 0.95f)), Quaternion.Euler(0, R(0, 360), R(-8f, 8f)), stoneC[(i + k) % 3]);
            }
        }

        // ---------- Beat 4 (side bend): streamside bushes with the clue underneath ----------
        var b4 = Group("Beat4_SideBend_SearchBushes", story);
        var spots4 = new[] { new Vector2(7.6f, 5.4f), new Vector2(10.8f, 5.9f), new Vector2(13.9f, 4.9f) };
        for (int i = 0; i < spots4.Length; i++)
        {
            var p = Pickup(b4, "Search_Bush_" + (i + 1), spots4[i].x, spots4[i].y, new Vector3(2.4f, 1.4f, 2.4f));
            Put(bushes[i % 3], "Bush", p, spots4[i].x, spots4[i].y, R(0, 360), 2.1f, false, false, 0.0f, 0.12f);
            Put(fern, "Bush_Fern", p, spots4[i].x + 1.2f, spots4[i].y - 0.2f, R(0, 360), 1.2f, false, false, 0.0f, 0.04f);
            Put(flowers, "Bush_Flowers", p, spots4[i].x - 1.15f, spots4[i].y + 0.35f, R(0, 360), 1.0f, false, false, 0.0f, 0.04f);
        }
        var clue = Group("Hidden_Clue", b4);
        var cabinSign = Unlit("M_Story_CabinSign", new Color(0.92f, 0.88f, 0.82f), AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_Story_CabinSign.png"));
        Picture("Carved_Cabin_Token", clue, W(10.6f, Y + 0.05f, 4.0f), 1.35f, 0.42f, -14, cabinSign, woodD);
        var print = Lit("M_Story_Footprint", new Color(0.4f, 0.24f, 0.13f));
        var from = new Vector2(9.3f, 3.4f); var to = new Vector2(5.0f, 4.2f); var walk = (to - from).normalized; var across = new Vector2(-walk.y, walk.x); float yaw = Mathf.Atan2(walk.x, walk.y) * Mathf.Rad2Deg;
        for (int i = 0; i < 7; i++)
        {
            var q = Vector2.Lerp(from, to, i / 6f) + across * (i % 2 == 0 ? 0.2f : -0.2f);
            var sole = q + walk * 0.1f; var heel = q - walk * 0.21f;
            Prim(PrimitiveType.Cylinder, "Boot_Sole", clue, W(sole.x, Y + 0.004f, sole.y), new Vector3(0.22f, 0.004f, 0.32f), Quaternion.Euler(0, yaw, 0), print);
            Prim(PrimitiveType.Cylinder, "Boot_Heel", clue, W(heel.x, Y + 0.004f, heel.y), new Vector3(0.17f, 0.004f, 0.17f), Quaternion.Euler(0, yaw, 0), print);
        }
        clue.gameObject.SetActive(false);

        // ---------- Beat 5 (leg raise): the stepping stones (the greybox stones keep the walk colliders) ----------
        var b5 = Group("Beat5_LegRaise_SteppingStones", story);
        int si = 0;
        foreach (Transform t in day)
        {
            if (!t.name.StartsWith("Stepping_Stone_")) continue; var b = t.GetComponent<Collider>().bounds; float x = b.center.x - C.x, z = b.center.z - C.z;
            var s = Put(rocks[(si * 2) % 5], "Stone_" + (si + 1), b5, x, z, si * 67f, 1.8f, false, false, 0.0f); Flatten(s, 0.75f, b.max.y + 0.02f); si++;
            for (int k = 0; k < 3; k++) { float a = R(0, 6.283f); Put(rocks[rng.Next(5)], "Stone_Skirt", b5, x + Mathf.Cos(a) * 1.15f, z + Mathf.Sin(a) * 0.75f, R(0, 360), R(0.3f, 0.55f), false, false, 0.0f, 0.05f); }
        }
        var whisper = day.Find("Whisper_Stone_Interactable");
        if (whisper) { var s = Put(rocks[3], "Whisper_Stone", area, whisper.position.x - C.x, whisper.position.z - C.z, 35, 1.5f, false, false, 0.0f, 0.15f); }

        // ---------- Beat 6 (jumping jacks): small lights along the stream that reveal the path ----------
        var b6 = Group("Beat6_JumpingJacks_StreamLights", story);
        var posts = Group("Light_Posts", b6); var lit = Group("Stream_Lights_Lit", b6);
        var lensOff = Lit("M_Story_TowerGlassOff", new Color(0.27f, 0.33f, 0.36f)); var glow = Unlit("M_Story_StreamGlow", new Color(1.2f, 4.2f, 2.6f));
        var halo = Mat("M_Story_StreamHalo", "Universal Render Pipeline/Particles/Unlit", new Color(0.35f, 1.4f, 0.85f, 0.85f), AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_Story_Halo.png")); Transparent(halo, BlendMode.One);
        var lights = new[] {
            new Vector2(-7.5f, StreamZ(-7.5f) + 3.9f), new Vector2(-3.2f, StreamZ(-3.2f) + 3.8f), new Vector2(0.6f, 14.2f), new Vector2(6.9f, 13.0f), new Vector2(4.2f, 18.9f),
            new Vector2(10.9f, 15.0f), new Vector2(8.9f, 21.2f), new Vector2(15.2f, 18.2f), new Vector2(13.4f, 23.4f), new Vector2(19.8f, 20.2f), new Vector2(18.4f, 25.2f), new Vector2(24.4f, 21.6f) };
        for (int i = 0; i < lights.Length; i++)
        {
            float x = lights[i].x, z = lights[i].y, h = 0.78f + (i % 3) * 0.09f;
            var p = Group("Stream_Light_" + (i + 1).ToString("00"), posts); p.position = W(x, 0, z);
            Beam("Stake", p, W(x, 0, z), W(x, h, z), 0.12f, woodD);
            Prim(PrimitiveType.Sphere, "Bulb", p, W(x, h + 0.17f, z), new Vector3(0.34f, 0.38f, 0.34f), Quaternion.identity, lensOff);
            Prim(PrimitiveType.Cylinder, "Hood", p, W(x, h + 0.39f, z), new Vector3(0.42f, 0.035f, 0.42f), Quaternion.identity, woodD);
            var g = Group("Glow_" + (i + 1).ToString("00"), lit); g.position = W(x, h + 0.17f, z);
            Prim(PrimitiveType.Sphere, "Glow", g, g.position, new Vector3(0.37f, 0.41f, 0.37f), Quaternion.identity, glow);
            Halo(g, g.position, 1.9f, halo);
            if (i % 3 == 2) { var l = g.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.45f, 1f, 0.7f); l.range = 6f; l.intensity = 9f; l.shadows = LightShadows.None; }
        }
        lit.gameObject.SetActive(false);

        // ---------- Beat 7 (closing frame): direction marker pointing along the trail to the old cabin ----------
        var b7 = Group("Beat7_Closing_CabinMarker", story);
        var marker = Group("Direction_Marker", b7); var at = new Vector2(10.4f, 21.0f); marker.position = W(at.x, 0, at.y);
        var toCabin = new Vector3(0.99f, 0, 0.12f).normalized;            // roughly towards Day 7, turned to be readable from the approach
        var boardRot = Quaternion.LookRotation(Vector3.Cross(toCabin, Vector3.up));    // board length lies along the way to go
        Beam("Marker_Post", marker, W(at.x, 0, at.y), W(at.x, 2.55f, at.y), 0.3f, woodD);
        var centre = W(at.x, 2.05f, at.y) + toCabin * 1.4f;
        Prim(PrimitiveType.Cube, "Board", marker, centre, new Vector3(2.5f, 0.8f, 0.14f), boardRot, wood);
        // pointed tip at the cabin end
        Prim(PrimitiveType.Cube, "Board_Tip", marker, centre + toCabin * 1.25f, new Vector3(0.566f, 0.566f, 0.13f), boardRot * Quaternion.Euler(0, 0, 45), wood);
        // both faces readable: the texture's arrow has to point towards the cabin on each side
        foreach (var side in new[] { 1f, -1f })
        {
            var normal = (boardRot * Vector3.forward) * side;
            var q = Prim(PrimitiveType.Quad, side > 0 ? "Face_A" : "Face_B", marker, centre + normal * 0.075f, new Vector3(2.4f, 0.75f, 1f), Quaternion.LookRotation(-normal), cabinSign);
            if (Vector3.Dot(q.transform.right, toCabin) < 0) q.GetComponent<MeshFilter>().sharedMesh = Mirrored(q.GetComponent<MeshFilter>().sharedMesh);
        }
        var mc = marker.gameObject.AddComponent<CapsuleCollider>(); mc.radius = 0.18f; mc.height = 2.6f; mc.center = new Vector3(0, 1.3f, 0);
        foreach (var v in new[] { new Vector2(-0.5f, 0.35f), new Vector2(0.45f, 0.5f), new Vector2(0.05f, -0.45f) }) Put(rocks[rng.Next(5)], "Marker_Stone", marker, at.x + v.x, at.y + v.y, R(0, 360), R(0.4f, 0.6f), false, false, 0.0f, 0.05f);

        // ---------- stream banks and planting ----------
        var banks = Group("Banks", area);
        for (float x = -22f; x <= 24f; x += 1.15f)
            foreach (var s in new[] { -1f, 1f })
            {
                float z = StreamZ(x) + s * R(3.0f, 3.9f); if (TrailDist(x, z) < 2.4f) continue;
                bool play = s < 0 && x > -6f && x < 1.5f;                                             // keep the stone-picking edge open
                bool seen = s < 0 && x > -12f && x < 16f;                                              // low plants on the near bank
                if (rng.NextDouble() < 0.55) Put(rocks[rng.Next(5)], "Bank_Stone", banks, x + R(-0.4f, 0.4f), z, R(0, 360), R(0.35f, play || seen ? 0.6f : 1.3f), false, false, 0.0f, 0.1f);
                if (play) continue;
                if (rng.NextDouble() < (seen ? 0.2 : 0.65)) Put(reed, "Bank_Reed", banks, x + R(-0.5f, 0.5f), StreamZ(x) + s * R(2.7f, 3.4f), R(0, 360), R(0.9f, seen ? 1.1f : 1.9f), false, false, 0.0f, 0.05f);
                if (rng.NextDouble() < 0.5) Put(rng.NextDouble() < 0.3 ? fern : (rng.NextDouble() < 0.3 ? flowers : tuft), "Bank_Plant", banks, x + R(-0.5f, 0.5f), StreamZ(x) + s * R(3.9f, 5.2f), R(0, 360), R(0.7f, 1.5f), false, false, 0.0f, 0.04f);
            }
        for (int i = 0; i < 16; i++) { float x = R(-18f, 22f); if (x > -2f && x < 9f) continue; Put(lily, "Lily", banks, x, StreamZ(x) + R(-2.1f, 2.1f), R(0, 360), R(0.7f, 1.3f), false, false, 0.07f); }
        foreach (var v in new[] { new Vector2(-12.5f, -1.6f), new Vector2(-6.5f, 1.2f), new Vector2(-2.0f, -2.1f), new Vector2(8.6f, 1.4f), new Vector2(13.5f, -1.8f), new Vector2(-17.5f, 1.8f), new Vector2(17.0f, -1.2f) })
            Put(rocks[rng.Next(5)], "Stream_Rock", banks, v.x, StreamZ(v.x) + v.y, R(0, 360), R(0.8f, 1.5f), false, false, 0.0f, 0.2f);
        var rim = Group("Clearing_Rim", area);
        for (int i = 0; i < 200; i++)
        {
            int k = i % 3 == 0 ? 1 : 0; float a = R(0, 6.283f), d = R(0.98f, 1.3f); float x = padC[k].x + Mathf.Cos(a) * padR[k].x * d, z = padC[k].y + Mathf.Sin(a) * padR[k].y * d;
            if (TrailDist(x, z) < 2.3f || Mathf.Abs(z - StreamZ(x)) < 3.6f) continue;
            Put(i % 8 == 0 ? flowers : (i % 11 == 0 ? bushes[i % 3] : (i % 9 == 0 ? fern : tuft)), "Rim_Plant", rim, x, z, R(0, 360), R(0.7f, 1.5f), false, false, G(x, z), 0.04f);
        }
        for (int i = 0; i < 24; i++) { float x = padC[0].x + R(-11f, 11f), z = padC[0].y + R(-4f, 3f); if (TrailDist(x, z) < 2.0f || Vector2.Distance(new Vector2(x, z), new Vector2(-5.4f, 3.0f)) < 1.7f || SegDist(new Vector2(x, z), new Vector2(4.8f, 4.3f), new Vector2(10.8f, 3.8f)) < 0.9f) continue; Put(rocks[rng.Next(5)], "Pebble", rim, x, z, R(0, 360), R(0.14f, 0.32f), false, false, Y, 0.03f); }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_Opening", -3.2f, 0.07f, -5.0f, 0f, 9f);
        Anchor(spots, "Spot_Beat2_ReachBottle", -5.4f, 0.07f, 1.7f, -6.0f, 3.3f);
        Anchor(spots, "Spot_Beat3_PickUpStones", -1.5f, 0.07f, 3.6f, -2.5f, 6.3f);
        Anchor(spots, "Spot_Beat4_SearchBushes", 10.6f, 0.07f, 2.4f, 10.8f, 5.9f);
        Anchor(spots, "Spot_Beat5_StonesStart", 3.0f, 0.07f, 6.0f, 4.2f, 11f);
        Anchor(spots, "Spot_Beat5_StonesEnd", 4.6f, 0.07f, 16.4f, 9f, 20f);
        Anchor(spots, "Spot_Beat6_JumpingJacks", 5.6f, 0.07f, 17.4f, 16f, 21f);
        Anchor(spots, "Spot_Beat7_CabinThisWay", 9.8f, 0.07f, 18.4f, 18f, 23.5f);
        StoryCam(cams, "Cam_D06_Opening", W(-6.5f, 5.6f, -11.0f), W(0.0f, 0.4f, 8.0f), 48f);
        StoryCam(cams, "Cam_D06_Bottle", W(-3.3f, 2.8f, 0.2f), W(-6.3f, 1.55f, 3.4f), 40f);
        StoryCam(cams, "Cam_D06_Bushes", W(5.0f, 4.8f, -3.5f), W(10.2f, 0.6f, 5.2f), 42f);
        StoryCam(cams, "Cam_D06_Crossing", W(-4.5f, 5.2f, 1.0f), W(5.0f, 0.2f, 12.5f), 45f);
        StoryCam(cams, "Cam_D06_Lights", W(-3.5f, 6.2f, 8.5f), W(12.0f, 0.4f, 20.0f), 48f);
        StoryCam(cams, "Cam_D06_Closing", W(6.5f, 3.7f, 11.2f), W(15.6f, 1.8f, 21.8f), 45f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        EnvArtSigns.Fix();
        return "day6 built; cleared=" + cleared + " areaObjects=" + area.GetComponentsInChildren<Transform>().Length + " stones=" + si;
    }

    // the built-in quad with its texture flipped left to right
    static Mesh Mirrored(Mesh quad)
    {
        const string path = "Assets/_Project/Art/Meshes/Story_MirroredQuad.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (m) return m;
        m = Object.Instantiate(quad); m.name = "Story_MirroredQuad"; var uv = m.uv; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(1f - uv[i].x, uv[i].y); m.uv = uv;
        AssetDatabase.CreateAsset(m, path); return m;
    }
}
#endif
