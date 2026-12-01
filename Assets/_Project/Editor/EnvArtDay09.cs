#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 9 "The Firefly Valley", laid out to the storyboard. No gameplay scripts: later gameplay finds
// the props under Day_09_FireflyValley/Story_Beats and switches the "before / after" objects.
// The closed gate's blocking collider is left disabled so the trail stays walkable until gameplay can open the gate.
// Re-runnable (rebuilds "Valley_Area", "Story_Beats" and "Story_Cameras").
public static class EnvArtDay09
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const string Tex = "Assets/_Project/Art/Textures/Story/";
    const float Y = 0.056f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;

    // the greybox gate: centre, the axis along the gate (towards Post_R) and the way through it
    static readonly Vector2 Gate = new Vector2(12f, -3.5f), Along = new Vector2(0.342f, -0.94f), Through = new Vector2(0.94f, 0.342f);
    static Vector2 L(float u, float v) { return Gate + Along * u + Through * v; }
    static readonly Vector2[] Trail = { new Vector2(-31.7f, -20.8f), new Vector2(-16.3f, -6.3f), new Vector2(0, 0), new Vector2(11.7f, -4.1f), new Vector2(18.3f, -6.4f), new Vector2(33.5f, -18.7f) };

    static GameObject P(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g == null) Debug.LogWarning("Missing " + path); return g; }
    static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); }
    static Vector3 W(float x, float y, float z) { return new Vector3(C.x + x, y, C.z + z); }
    static Vector3 W(Vector2 p, float y) { return new Vector3(C.x + p.x, y, C.z + p.y); }
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    static float G(float x, float z) { float best = 0; foreach (var h in Physics.RaycastAll(new Vector3(C.x + x, 400, C.z + z), Vector3.down, 800)) if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y); return best; }
    static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = new Bounds(g.transform.position, Vector3.zero); if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); } return b; }
    static float SegDist(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); return Vector2.Distance(p, a + d * t); }
    static float TrailDist(Vector2 q) { float best = 999; for (int i = 0; i + 1 < Trail.Length; i++) best = Mathf.Min(best, SegDist(q, Trail[i], Trail[i + 1])); return best; }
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
    static GameObject Prim(PrimitiveType t, string n, Transform p, Vector3 pos, Vector3 scale, Quaternion rot, Material m, bool collide = false)
    {
        var g = GameObject.CreatePrimitive(t); g.name = n; g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m; if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
    }
    static void Beam(string n, Transform p, Vector3 a, Vector3 b, float dia, Material m)
    { var d = b - a; Prim(PrimitiveType.Cylinder, n, p, (a + b) * 0.5f, new Vector3(dia, d.magnitude * 0.5f, dia), Quaternion.FromToRotation(Vector3.up, d.normalized), m); }
    static void Ring(string n, Transform p, Vector3 centre, Vector3 axisA, Vector3 axisB, float radius, float dia, Material m, int steps = 16)
    { for (int k = 0; k < steps; k++) { float a = k * Mathf.PI * 2f / steps, a2 = (k + 1) * Mathf.PI * 2f / steps; Beam(n, p, centre + (axisA * Mathf.Cos(a) + axisB * Mathf.Sin(a)) * radius, centre + (axisA * Mathf.Cos(a2) + axisB * Mathf.Sin(a2)) * radius, dia, m); } }
    static Material Mat(string name, string shader, Color color, Texture2D map = null)
    {
        string path = Mats + "Environment/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color); if (map != null) m.SetTexture("_BaseMap", map); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(m); return m;
    }
    static Material Lit(string name, Color c) { return Mat(name, "Universal Render Pipeline/Lit", c); }
    static Material Unlit(string name, Color c) { return Mat(name, "Universal Render Pipeline/Unlit", c); }
    static Material Additive(string name, Color c, string texture)
    {
        var m = Mat(name, "Universal Render Pipeline/Particles/Unlit", c, AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + texture));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; EditorUtility.SetDirty(m); return m;
    }
    static ParticleSystem Particles(string n, Transform p, Vector3 pos, Material m)
    {
        var go = new GameObject(n, typeof(ParticleSystem)); go.transform.SetParent(p, false); go.transform.position = pos;
        var ps = go.GetComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.useAutoRandomSeed = false; ps.randomSeed = (uint)(900 + rng.Next(5000));
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return ps;
    }
    static void Halo(Transform p, Vector3 pos, float size, Material m)
    {
        var ps = Particles("Halo", p, pos, m);
        var main = ps.main; main.loop = true; main.prewarm = true; main.duration = 2f; main.startLifetime = 2f; main.startSpeed = 0f; main.startSize = size; main.startColor = Color.white; main.maxParticles = 4;
        var em = ps.emission; em.rateOverTime = 1f; var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.35f, 0), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0.35f, 1) }); col.color = g;
        ps.Play();
    }
    // fireflies drifting inside a box, blinking slowly
    static void Swarm(string n, Transform p, Vector3 centre, Vector3 box, float yaw, int count, float size, Material m)
    {
        var ps = Particles(n, p, centre, m); ps.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var main = ps.main; main.loop = true; main.prewarm = true; main.duration = 7f; main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f); main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f); main.startColor = Color.white; main.maxParticles = count * 2; main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = count / 6.5f;
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box;
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.35f; noise.scrollSpeed = 0.15f; noise.damping = true;
        var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.35f, 0.38f), new GradientAlphaKey(1f, 0.58f), new GradientAlphaKey(0.4f, 0.8f), new GradientAlphaKey(0f, 1) });
        col.color = g; ps.Play();
    }
    static void Anchor(Transform p, string name, Vector2 at, Vector2 look)
    { var t = Group(name, p); t.position = W(at, 0.07f); var d = new Vector3(look.x - at.x, 0, look.y - at.y); if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized); }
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
    static void Pool(Transform p, Vector3 pos, float size, Material m)
    { var q = Prim(PrimitiveType.Quad, "Ground_Glow", p, pos, new Vector3(size, size, 1f), Quaternion.Euler(90, 0, 0), m); var r = q.GetComponent<Renderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
    // a faceted glowing crystal
    static void Crystal(Transform p, Vector3 pos, float s, Material m, float tilt)
    {
        var ball = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/Story_LowPolyBall.asset");
        var g = new GameObject("Glow_Stone", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(tilt, R(0, 360), tilt * 0.5f); g.transform.localScale = new Vector3(s, s * R(0.9f, 1.4f), s * R(0.7f, 1f));
        g.GetComponent<MeshFilter>().sharedMesh = ball; g.GetComponent<Renderer>().sharedMaterial = m; g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }
    // one gate leaf of vertical boards, hinged at "hinge", reaching "length" along "dir"
    static void Leaf(Transform p, Vector3 hinge, Vector3 dir, float length, Material a, Material b, Material brace)
    {
        var rot = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up), Vector3.up); const int boards = 8; float w = length / boards;
        for (int i = 0; i < boards; i++)
        {
            float f = (i + 0.5f) / boards; float h = 3.0f + 0.7f * f;          // the two leaves rise to a shallow arch in the middle
            var c = hinge + dir * (w * (i + 0.5f)) + Vector3.up * (0.1f + h * 0.5f);
            Prim(PrimitiveType.Cube, "Gate_Board", p, c, new Vector3(w - 0.05f, h, 0.16f), rot, i % 2 == 0 ? a : b);
            Prim(PrimitiveType.Cube, "Gate_Point", p, c + Vector3.up * (h * 0.5f), new Vector3((w - 0.05f) * 0.7f, (w - 0.05f) * 0.7f, 0.15f), rot * Quaternion.Euler(0, 0, 45), i % 2 == 0 ? a : b);
        }
        var face = Vector3.Cross(dir, Vector3.up).normalized;
        foreach (var s in new[] { -0.12f, 0.12f })
        {
            foreach (var y in new[] { 0.75f, 2.55f }) Beam("Gate_Rail", p, hinge + face * s + Vector3.up * y + dir * 0.1f, hinge + face * s + Vector3.up * y + dir * (length - 0.1f), 0.17f, brace);
            Beam("Gate_Diagonal", p, hinge + face * s + Vector3.up * 0.75f + dir * 0.15f, hinge + face * s + Vector3.up * 2.55f + dir * (length - 0.15f), 0.14f, brace);
        }
    }

    [MenuItem("Tools/Environment Art/Detail Day 9 Firefly Valley")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay09_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_09_FireflyValley").transform;
        var wp = GameObject.Find("WP_Day_09_FireflyValley"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(909);
        foreach (var n in new[] { "Valley_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || t.name.StartsWith("Firefly_Placeholder") || t.name == "Gate_Sign_Yellow" || t.name == "Post_L" || t.name == "Post_R" || t.name == "Lintel")
                foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;
        var sign = day.Find("Valley_Gate/Gate_Sign_Yellow"); if (sign) foreach (var c in sign.GetComponents<Collider>()) c.enabled = false;
        foreach (Transform t in day) if (t.name.StartsWith("Firefly_Placeholder")) foreach (var c in t.GetComponents<Collider>()) c.enabled = false;     // hidden placeholders must not block
        var area = Group("Valley_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal"); var rope = M("M_Env_PathLight");
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var logM = Lit("M_Story_CabinLog", new Color(0.5f, 0.35f, 0.22f));
        var stoneM = Lit("M_Story_HearthStone", new Color(0.5f, 0.47f, 0.45f)); var moss = Lit("M_Story_Moss", new Color(0.32f, 0.43f, 0.16f));
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab"); var reed = P(Dir + "Env_Cover_Reed.prefab");
        var firefly = Additive("M_Story_Firefly", new Color(2.6f, 2.9f, 0.7f, 1f), "T_Story_Firefly.png");
        var haloTeal = Additive("M_Story_ValleyHalo", new Color(0.08f, 0.85f, 0.72f, 0.7f), "T_Story_Halo.png");
        var haloGold = Additive("M_Story_Halo", new Color(1.6f, 1.05f, 0.35f, 0.75f), "T_Story_Halo.png");
        var teal = Unlit("M_Story_ValleyGlow", new Color(0.08f, 1.25f, 1.0f)); var gold = Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f));
        var dim = Lit("M_Story_TowerGlassOff", new Color(0.27f, 0.33f, 0.36f));

        // ---------- the greybox side platforms: stone / timber look, and stairs that match their height ----------
        foreach (var info in new[] { new { stairs = "Platform_A_Stairs", platform = "Platform_A_Stone", top = 2.5f, mat = M("M_Env_StoneBlock") }, new { stairs = "Platform_B_Stairs", platform = "Platform_B_Wood", top = 2.0f, mat = weather } })
        {
            var plat = day.Find(info.platform); if (plat) plat.GetComponent<Renderer>().sharedMaterial = info.mat;
            var st = day.Find(info.stairs); if (!st) continue;
            foreach (Transform s in st)
            {
                int i; if (!int.TryParse(s.name.Substring(5), out i)) continue; float h = info.top * (i + 1) / 5f;
                s.position = new Vector3(s.position.x, h * 0.5f, s.position.z); s.localScale = new Vector3(s.localScale.x, h, s.localScale.z); s.GetComponent<Renderer>().sharedMaterial = info.mat;
            }
        }
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;
        Physics.SyncTransforms();

        // ---------- clear the gate yard, the pool and the sight lines ----------
        var pool = new Vector2(3.6f, -1.5f); var yard = L(0f, -3.4f);
        var focus = new[] { L(0, 0), L(-4.8f, -1.4f), L(4.8f, -1.4f), L(0, -4), pool, new Vector2(0, 0), L(0, 5), L(0, 10) };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 40 || Mathf.Abs(q.y) > 40) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.Contains("Mush"); bool cut = false;
            if (Vector2.Distance(q, yard) < (tree ? 10f : 6.6f) || Vector2.Distance(q, pool) < (tree ? 8.5f : 5.4f)) cut = true;
            for (int k = -1; k <= 1; k++) if (Vector2.Distance(q, L(k * 6f, 0f)) < (tree ? 6f : 2.2f)) cut = true;
            if (SegDist(q, L(0, 0), L(0, 9f)) < (tree ? 4.0f : 2.0f)) cut = true;                       // behind the gate
            if (SegDist(q, Gate, new Vector2(27f, -12.8f)) < (tree ? 5.0f : 2.6f)) cut = true;          // the path beyond the gate
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float side = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 14f && side < 4.2f) cut = true; }
                if (SegDist(q, new Vector2(-12f, -6f), new Vector2(10f, -3.5f)) < 6.0f) cut = true;     // opening view
            }
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // ---------- ground and valley walls ----------
        var land = M("Greybox/GB_Landing_Dirt");
        Prim(PrimitiveType.Cylinder, "Gate_Yard_Pad", area, W(yard, Y - 0.012f), new Vector3(11.5f, 0.008f, 12.5f), Quaternion.identity, land).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var walls = Group("Gate_Walls", area);
        foreach (var s in new[] { -1f, 1f })
            for (int i = 0; i < 9; i++)
            {
                // the camera side (south) stays lower so the gate remains in view
                bool south = s > 0; var q = L(s * (5.9f + i * 1.15f) + R(-0.3f, 0.3f), 0.5f + R(-0.5f, 0.9f));
                float size = south ? R(1.6f, 2.6f) : R(2.6f, 4.2f);
                Put(rocks[rng.Next(5)], "Wall_Rock", walls, q.x, q.y, R(0, 360), size, false, true, G(q.x, q.y), size * 0.14f);
                var q2 = L(s * (5.3f + i * 1.2f) + R(-0.4f, 0.4f), -0.7f + R(-0.2f, 0.4f));
                if (TrailDist(q2) > 2.8f && i > 0) Put(i % 3 == 0 ? fern : bushes[rng.Next(3)], "Wall_Bush", walls, q2.x, q2.y, R(0, 360), R(0.9f, 1.7f), false, false, G(q2.x, q2.y), 0.1f);
            }

        var ledge = Group("Rock_Ledge_Dressing", area);
        for (int side = 0; side < 4; side++)
            for (int i = 0; i < 4; i++)
            {
                float t = -3.0f + i * 2.0f + R(-0.3f, 0.3f); var q = side == 0 ? new Vector2(10f + t, -16.9f) : side == 1 ? new Vector2(14.1f, -21f + t) : side == 2 ? new Vector2(5.9f, -21f + t) : new Vector2(10f + t, -25.1f);
                if (side == 3 && q.x > 7.4f && q.x < 12.6f) continue;       // the stairs
                var s = Put(rocks[rng.Next(5)], "Ledge_Rock", ledge, q.x, q.y, R(0, 360), R(2.2f, 3.0f), false, false, 0.0f, 0.1f);
                if (s) { var b = B(s); var ls = s.transform.localScale; s.transform.localScale = new Vector3(ls.x, ls.y * R(2.1f, 2.7f) / Mathf.Max(0.1f, b.size.y), ls.z); s.transform.position += Vector3.up * (-0.1f - B(s).min.y); }
            }
        for (int i = 0; i < 16; i++) Prim(PrimitiveType.Sphere, "Ledge_Moss", ledge, W(10f + R(-3.4f, 3.4f), 2.5f, -21f + R(-3.4f, 3.4f)), new Vector3(R(0.8f, 2.2f), 0.1f, R(0.7f, 1.8f)), Quaternion.Euler(0, R(0, 180), 0), moss);
        for (int i = 0; i < 7; i++) Put(i % 2 == 0 ? fern : tuft, "Ledge_Plant", ledge, 10f + R(-3.2f, 3.2f), -21f + R(-3.2f, 3.2f), R(0, 360), R(0.8f, 1.4f), false, false, 2.5f, 0.05f);
        var deck = Group("Timber_Deck_Dressing", area);
        for (int i = 0; i < 12; i++) Prim(PrimitiveType.Cube, "Deck_Board", deck, W(-23.2f + i * 0.58f, 2.02f, 11f), new Vector3(0.52f, 0.05f, 6.9f), Quaternion.identity, i % 2 == 0 ? logM : weather);
        foreach (var x in new[] { -23.5f, -16.5f }) foreach (var z in new[] { 7.5f, 14.5f }) { Beam("Deck_Post", deck, W(x, 0, z), W(x, 3.0f, z), 0.36f, logM); Prim(PrimitiveType.Cylinder, "Deck_Post_Cap", deck, W(x, 3.02f, z), new Vector3(0.46f, 0.05f, 0.46f), Quaternion.identity, woodD); }
        foreach (var z in new[] { 7.4f, 14.6f }) { Beam("Deck_Rail", deck, W(-23.5f, 2.75f, z), W(-16.5f, 2.75f, z), 0.14f, weather); Beam("Deck_Brace", deck, W(-23.5f, 0.2f, z), W(-20f, 1.8f, z), 0.18f, woodD); Beam("Deck_Brace", deck, W(-16.5f, 0.2f, z), W(-20f, 1.8f, z), 0.18f, woodD); }

        // ---------- the gate frame: log posts on stone footings, a heavy lintel hung with unlit orbs ----------
        var frame = Group("Gate_Frame", area); var along3 = new Vector3(Along.x, 0, Along.y); var through3 = new Vector3(Through.x, 0, Through.y);
        foreach (var s in new[] { -1f, 1f })
        {
            var q = L(s * 4f, 0);
            Beam("Gate_Log_Post", frame, W(q, 0), W(q, 5.3f), 0.95f, logM); Prim(PrimitiveType.Cylinder, "Post_Cap", frame, W(q, 5.33f), new Vector3(1.15f, 0.12f, 1.15f), Quaternion.identity, woodD);
            for (int i = 0; i < 4; i++) { var o = Quaternion.Euler(0, i * 90 + 30, 0) * Vector3.forward * 0.62f; Put(rocks[rng.Next(5)], "Post_Footing", frame, q.x + o.x, q.y + o.z, R(0, 360), R(0.7f, 1.0f), false, false, 0.0f, 0.12f); }
            for (int i = 0; i < 12; i++) { var o = Quaternion.Euler(0, i * 61f, 0) * Vector3.forward * 0.49f; Prim(PrimitiveType.Sphere, "Vine_Leaf", frame, W(q, 0.5f + i * 0.39f) + o, new Vector3(0.32f, 0.22f, 0.14f), Quaternion.LookRotation(o), moss); }
        }
        Beam("Gate_Lintel", frame, W(L(-4.9f, 0), 5.15f), W(L(4.9f, 0), 5.15f), 0.75f, logM); Beam("Gate_Lintel_Top", frame, W(L(-3.6f, 0), 5.75f), W(L(3.6f, 0), 5.75f), 0.4f, weather);
        foreach (var s in new[] { -1f, 1f }) Beam("Gate_Brace", frame, W(L(s * 3.65f, 0), 3.9f), W(L(s * 2.5f, 0), 4.9f), 0.26f, weather);

        // ---------- Beat 1 (opening): the valley glows with fireflies ----------
        var b1 = Group("Beat1_Opening_Fireflies", story);
        Swarm("Valley_Fireflies", b1, W(1f, 2.2f, -1f), new Vector3(30f, 3.2f, 20f), 10f, 190, 0.34f, firefly);
        Swarm("Gate_Fireflies", b1, W(L(0, -1.5f), 2.6f), new Vector3(11f, 4.0f, 5f), 70f, 60, 0.3f, firefly);
        Swarm("Hidden_Path_Fireflies", b1, W(21f, 1.8f, -8.8f), new Vector3(15f, 2.8f, 7f), 30f, 70, 0.32f, firefly);

        // ---------- Beat 2 (arm raise): the hanging mechanism on the left post ----------
        var b2 = Group("Beat2_ArmRaise_HangingMechanism", story); var mech = Group("Gate_Mechanism", b2);
        var wheel = W(L(-2.72f, -0.78f), 3.35f);
        Ring("Wheel_Rim", mech, wheel, along3, Vector3.up, 0.78f, 0.17f, woodD); Ring("Wheel_Inner", mech, wheel, along3, Vector3.up, 0.42f, 0.09f, metal);
        for (int k = 0; k < 6; k++) { float a = k * Mathf.PI / 3f; var o = (along3 * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)); Beam("Wheel_Spoke", mech, wheel, wheel + o * 0.76f, 0.09f, weather); Beam("Wheel_Cog", mech, wheel + o * 0.8f, wheel + o * 0.98f, 0.17f, woodD); }
        Beam("Wheel_Axle", mech, wheel + through3 * 0.45f, wheel - through3 * 0.12f, 0.24f, metal);
        var hang = W(L(-1.94f, -0.9f), 3.35f);
        Beam("Chain", mech, hang, hang + Vector3.down * 1.2f, 0.07f, metal);
        for (int i = 0; i < 6; i++) Ring("Chain_Link", mech, hang + Vector3.down * (0.12f + i * 0.2f), i % 2 == 0 ? along3 : through3, Vector3.up, 0.09f, 0.035f, metal, 8);
        Ring("Pull_Handle", mech, hang + Vector3.down * 1.46f, along3, Vector3.up, 0.27f, 0.1f, Lit("M_Story_Brass", new Color(0.92f, 0.68f, 0.22f)));
        var core = W(L(-2.72f, -1.0f), 3.35f); Prim(PrimitiveType.Sphere, "Power_Core_Dim", mech, core, Vector3.one * 0.36f, Quaternion.identity, dim);

        // ---------- Beat 3 (squat): glowing stones near the gate ----------
        var b3 = Group("Beat3_Squat_GlowingStones", story);
        var spots3 = new[] { L(-1.9f, -2.6f), L(1.7f, -2.3f), L(-0.6f, -4.3f), L(3.2f, -4.0f) };
        for (int i = 0; i < spots3.Length; i++)
        {
            var p = Pickup(b3, "Pickup_GlowStone_" + (i + 1), spots3[i], new Vector3(1.3f, 0.8f, 1.3f));
            Crystal(p, W(spots3[i], Y + 0.19f), 0.4f, teal, R(-12f, 12f));
            for (int k = 0; k < 3; k++) { var q = spots3[i] + new Vector2(R(-0.38f, 0.38f), R(-0.38f, 0.38f)); Crystal(p, W(q, Y + 0.08f), R(0.14f, 0.22f), teal, R(-30f, 30f)); }
            Pool(p, W(spots3[i], Y + 0.012f), 2.0f, haloTeal); Halo(p, W(spots3[i], Y + 0.45f), 0.9f, haloTeal);
        }

        // ---------- Beat 4 (side bend): a switch on each side of the mechanism ----------
        var b4 = Group("Beat4_SideBend_Switches", story); var on = Group("Switch_Indicators_On", b4);
        foreach (var s in new[] { -1f, 1f })
        {
            var q = L(s * 4.9f, -1.7f); var sw = Group(s < 0 ? "Switch_Left" : "Switch_Right", b4); sw.position = W(q, 0);
            Beam("Pedestal", sw, W(q, 0), W(q, 1.05f), 0.55f, stoneM); Prim(PrimitiveType.Cube, "Switch_Box", sw, W(q, 1.28f), new Vector3(0.75f, 0.45f, 0.55f), Quaternion.LookRotation(through3), weather);
            var top = W(q, 1.5f) + along3 * (s * 0.12f); Beam("Lever", sw, top, top + (-through3 * 0.32f + Vector3.up * 0.62f), 0.1f, metal); Prim(PrimitiveType.Sphere, "Lever_Grip", sw, top + (-through3 * 0.32f + Vector3.up * 0.64f), Vector3.one * 0.2f, Quaternion.identity, Lit("M_Story_EmergencyRed", new Color(0.72f, 0.1f, 0.07f)));
            var bulb = W(q, 1.3f) - through3 * 0.31f; Prim(PrimitiveType.Sphere, "Indicator", sw, bulb, Vector3.one * 0.2f, Quaternion.identity, dim);
            var col = sw.gameObject.AddComponent<CapsuleCollider>(); col.radius = 0.35f; col.height = 1.6f; col.center = new Vector3(0, 0.8f, 0);
            Prim(PrimitiveType.Sphere, "Indicator_Glow", on, bulb - through3 * 0.02f, Vector3.one * 0.23f, Quaternion.identity, teal); Halo(on, bulb - through3 * 0.08f, 1.1f, haloTeal);
        }
        on.gameObject.SetActive(false);

        // ---------- Beat 5 (leg raise): glowing stepping platforms over a shallow pool ----------
        var b5 = Group("Beat5_LegRaise_GlowingPlatforms", story);
        var water = M("Greybox/GB_Water_Pond");
        Prim(PrimitiveType.Cylinder, "Shallow_Pool", b5, W(pool, 0.062f), new Vector3(9.6f, 0.004f, 6.4f), Quaternion.Euler(0, 19f, 0), water).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var walk = new Vector2(0.944f, -0.33f); var across = new Vector2(0.33f, 0.944f);
        for (int i = 0; i < 6; i++)
        {
            var q = new Vector2(0.2f, -0.28f) + walk * (i * 1.42f) + across * (i % 2 == 0 ? 0.42f : -0.42f); var p = Group("Glow_Platform_" + (i + 1), b5); p.position = W(q, 0);
            Prim(PrimitiveType.Cylinder, "Glow_Rim", p, W(q, 0.09f), new Vector3(1.42f, 0.025f, 1.42f), Quaternion.identity, teal).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Prim(PrimitiveType.Cylinder, "Platform_Stone", p, W(q, 0.13f), new Vector3(1.18f, 0.055f, 1.18f), Quaternion.Euler(0, R(0, 90), 0), stoneM);
            Prim(PrimitiveType.Cylinder, "Platform_Mark", p, W(q, 0.188f), new Vector3(0.42f, 0.004f, 0.42f), Quaternion.identity, teal);
            Pool(p, W(q, 0.085f), 2.5f, haloTeal);
        }
        for (int i = 0; i < 34; i++)
        {
            float a = R(0, 6.283f); var q = pool + (Vector2)(Quaternion.Euler(0, 0, -19f) * new Vector2(Mathf.Cos(a) * 5.0f, Mathf.Sin(a) * 3.35f)); if (TrailDist(q) < 1.9f) continue;
            Put(i % 3 == 0 ? reed : (i % 3 == 1 ? rocks[rng.Next(5)] : tuft), "Pool_Edge", b5, q.x, q.y, R(0, 360), i % 3 == 1 ? R(0.35f, 0.9f) : R(0.7f, 1.3f), false, false, 0.0f, 0.06f);
        }

        // ---------- Beat 6 (jumping jacks): the firefly-powered gate lights ----------
        var b6 = Group("Beat6_JumpingJacks_GateLights", story); var lamps = Group("Gate_Lamps", b6); var lit = Group("Gate_Lights_Lit", b6);
        for (int i = 0; i < 5; i++)
        {
            float u = -2.8f + i * 1.4f, drop = 0.55f + (i % 2) * 0.3f; var a = W(L(u, 0), 4.85f); var c = a + Vector3.down * drop;
            Beam("Orb_Cord", lamps, a, c, 0.05f, rope); Prim(PrimitiveType.Sphere, "Orb", lamps, c, new Vector3(0.38f, 0.44f, 0.38f), Quaternion.identity, dim); Prim(PrimitiveType.Cylinder, "Orb_Cap", lamps, c + Vector3.up * 0.23f, new Vector3(0.24f, 0.03f, 0.24f), Quaternion.identity, metal);
            Prim(PrimitiveType.Sphere, "Orb_Glow", lit, c, new Vector3(0.41f, 0.47f, 0.41f), Quaternion.identity, gold); Halo(lit, c, 1.8f, haloGold);
        }
        var lantern = P(FCP + "FCP_Lantern_Type1_Color1.prefab");
        foreach (var s in new[] { -1f, 1f })
        {
            var q = L(s * 4.0f, -0.78f); Beam("Lamp_Arm", lamps, W(L(s * 4.0f, -0.3f), 4.25f), W(q, 4.25f), 0.14f, woodD);
            var body = Put(lantern, "Post_Lantern", lamps, q.x, q.y, 70, 0.9f, true, false, 3.25f);
            var c = body ? B(body).center + Vector3.down * 0.08f : W(q, 3.6f);
            Prim(PrimitiveType.Sphere, "Lantern_Glow", lit, c, new Vector3(0.36f, 0.46f, 0.36f), Quaternion.identity, gold); Halo(lit, c, 2.6f, haloGold);
        }
        Prim(PrimitiveType.Sphere, "Power_Core_Glow", lit, core, Vector3.one * 0.39f, Quaternion.identity, teal); Halo(lit, core - through3 * 0.1f, 1.6f, haloTeal);
        var gl = Group("Gate_Light", lit); gl.position = W(L(0, -1.8f), 3.8f); var light = gl.gameObject.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, 0.76f, 0.35f); light.range = 12f; light.intensity = 26f; light.shadows = LightShadows.None;
        Swarm("Gathering_Fireflies", lit, W(L(0, -0.9f), 3.6f), new Vector3(9f, 2.6f, 1.6f), 70f, 70, 0.34f, firefly);
        lit.gameObject.SetActive(false);

        // ---------- Beat 7 (closing frame): the gate opens onto the hidden path ----------
        var b7 = Group("Beat7_Closing_GateOpens", story);
        var closed = Group("Gate_Closed", b7); var open = Group("Gate_Open", b7);
        foreach (var s in new[] { -1f, 1f })
        {
            var hinge = W(L(s * 3.5f, 0), 0); var shut = along3 * -s;
            Leaf(closed, hinge, shut, 3.47f, weather, logM, woodD);
            // swings away from the player, towards the hidden path
            float turn = (s > 0 ? 118f : 80f) * Mathf.Deg2Rad;      // the right leaf folds further back, clear of the trail
            Leaf(open, hinge, shut * Mathf.Cos(turn) + through3 * Mathf.Sin(turn), 3.47f, weather, logM, woodD);
        }
        var block = Group("Gate_Collider", closed); block.position = W(L(0, 0), 1.7f); block.rotation = Quaternion.LookRotation(through3);
        var bc = block.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(7.1f, 3.4f, 0.35f); bc.enabled = false;      // gameplay enables this while the gate is shut
        open.gameObject.SetActive(false);
        var hidden = Group("Hidden_Path_Dressing", b7);
        var route = new[] { new Vector2(13.6f, -4.7f), new Vector2(18.3f, -6.4f), new Vector2(24.5f, -10.9f), new Vector2(30.5f, -16.1f) };
        int glowN = 0;
        for (int k = 0; k + 1 < route.Length; k++)
        {
            var dir = (route[k + 1] - route[k]).normalized; var side = new Vector2(-dir.y, dir.x); float len = Vector2.Distance(route[k], route[k + 1]);
            for (float d = 0.8f; d < len; d += 2.1f)
                foreach (var s in new[] { -1f, 1f })
                {
                    var q = route[k] + dir * d + side * (s * (2.75f + R(-0.15f, 0.35f)));
                    if (Mathf.Abs(Vector2.Dot(q - Gate, Through)) < 1.3f) continue;
                    var p = Group("Path_Glow_" + (++glowN), hidden); p.position = W(q, 0); Crystal(p, W(q, G(q.x, q.y) + 0.16f), R(0.22f, 0.32f), teal, R(-20f, 20f)); Pool(p, W(q, Y + 0.02f), 1.3f, haloTeal);
                    var q2 = q + side * (s * R(0.7f, 1.4f)); Put(glowN % 2 == 0 ? flowers : fern, "Path_Plant", hidden, q2.x, q2.y, R(0, 360), R(0.8f, 1.4f), false, false, G(q2.x, q2.y), 0.04f);
                }
        }

        // ---------- valley planting ----------
        var plants = Group("Planting", area);
        for (int i = 0; i < 260; i++)
        {
            var q = new Vector2(R(-18f, 22f), R(-16f, 12f));
            if (TrailDist(q) < 2.9f || Vector2.Distance(q, yard) < 6.2f || Vector2.Distance(q, pool) < 5.2f || Mathf.Abs(Vector2.Dot(q - Gate, Through)) < 1.6f) continue;
            Put(i % 5 == 0 ? flowers : (i % 13 == 0 ? bushes[i % 3] : (i % 7 == 0 ? fern : (i % 3 == 0 ? tall : tuft))), "Valley_Plant", plants, q.x, q.y, R(0, 360), R(0.7f, 1.6f), false, false, G(q.x, q.y), 0.05f);
        }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_Opening", new Vector2(-5.5f, -2.1f), Gate);
        Anchor(spots, "Spot_Beat2_ReachMechanism", L(-1.9f, -2.1f), L(-2.0f, 0f));
        Anchor(spots, "Spot_Beat3_CollectStones", L(0.4f, -3.0f), L(0f, 0f));
        Anchor(spots, "Spot_Beat4_Switch_Left", L(-4.8f, -3.0f), L(-4.9f, -1.7f));
        Anchor(spots, "Spot_Beat4_Switch_Right", L(4.8f, -3.0f), L(4.9f, -1.7f));
        Anchor(spots, "Spot_Beat5_PlatformsStart", new Vector2(-1.4f, 0.4f), new Vector2(8f, -2.9f));
        Anchor(spots, "Spot_Beat5_PlatformsEnd", new Vector2(8.6f, -3.1f), Gate);
        Anchor(spots, "Spot_Beat6_JumpingJacks", L(0f, -4.8f), Gate);
        Anchor(spots, "Spot_Beat7_ThroughTheGate", L(0f, -2.2f), L(0f, 8f));
        StoryCam(cams, "Cam_D09_Opening", W(-9.0f, 5.2f, -5.6f), W(L(0, 0), 2.2f), 46f);
        StoryCam(cams, "Cam_D09_Mechanism", W(L(-0.4f, -6.4f), 3.4f), W(L(-2.8f, -0.4f), 2.4f), 45f);
        StoryCam(cams, "Cam_D09_Platforms", W(-2.6f, 4.6f, -7.2f), W(4.4f, 0.1f, -1.0f), 48f);
        StoryCam(cams, "Cam_D09_Gate", W(L(0.6f, -12.5f), 4.2f), W(L(0, 0), 2.4f), 46f);
        StoryCam(cams, "Cam_D09_Closing", W(L(0f, -9.2f), 3.5f), W(17.4f, 1.3f, -5.8f), 52f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day9 built; cleared=" + cleared + " areaObjects=" + area.GetComponentsInChildren<Transform>().Length;
    }
}
#endif
