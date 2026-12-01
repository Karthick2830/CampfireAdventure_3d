#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 15 "The Road to Home", laid out to the storyboard: the fallen direction sign at the bend, the
// debris on the road, the stone crossing over the drainage channel, the warning lights, and the lookout towards the
// familiar hills. No gameplay scripts or animations: later gameplay finds the props under
// Day_15_RoadToHome/Story_Beats and switches the "before / after" objects. Re-runnable (rebuilds "Road_Area",
// "Familiar_Hills", "Story_Beats" and "Story_Cameras").
public static class EnvArtDay15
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
    // one arrow board: lettering reads normally on both faces, both arrows point along "dir"
    static void Board(Transform p, string name, Vector3 centre, Vector3 dir, float len, float h, Material right, Material left, Material wood, Quaternion tip)
    {
        var g = Group(name, p); var d = dir.normalized; var n = Vector3.Cross(d, Vector3.up); var rot = tip * Quaternion.LookRotation(n);
        var ax = rot * Vector3.right; var up = rot * Vector3.up; var fw = rot * Vector3.forward;
        Cube("Plank", g, centre, new Vector3(len, h, 0.09f), rot, wood);
        Cube("Point", g, centre + ax * (len * 0.5f), new Vector3(h * 0.707f, h * 0.707f, 0.085f), rot * Quaternion.Euler(0, 0, 45f), wood);
        Prim(PrimitiveType.Quad, "Face_A", g, centre - fw * 0.048f, new Vector3(len * 0.98f, h * 0.94f, 1), rot, right);
        Prim(PrimitiveType.Quad, "Face_B", g, centre + fw * 0.048f, new Vector3(len * 0.98f, h * 0.94f, 1), rot * Quaternion.Euler(0, 180f, 0), left);
    }

    [MenuItem("Tools/Environment Art/Detail Day 15 Road To Home")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay15_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_15_RoadToHome").transform;
        var wp = GameObject.Find("WP_Day_15_RoadToHome"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(1515);
        foreach (var n in new[] { "Road_Area", "Familiar_Hills", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
        {
            bool hide = t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || t.name == "Countryside_Marker_Yellow" || t.name == "Sign_Home_Arrow" || t.name == "Drainage_Culvert_Cover" || (t.parent && t.parent.name == "Direction_Sign_Home");
            if (hide) foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;      // colliders stay: the new sign and crossing stand in their place
        }
        var area = Group("Road_Area", day); var far = Group("Familiar_Hills", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal"); var rope = M("M_Env_PathLight");
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var weatherL = Lit("M_Story_WeatheredWoodLight", new Color(0.58f, 0.47f, 0.34f)); var logM = Lit("M_Story_CabinLog", new Color(0.5f, 0.35f, 0.22f));
        var stone = Lit("M_Story_StepStone", new Color(0.62f, 0.6f, 0.54f)); var stoneD = Lit("M_Story_CulvertStone", new Color(0.42f, 0.4f, 0.36f)); var white = Lit("M_Story_PaintWhite", new Color(0.9f, 0.88f, 0.82f)); var red = Lit("M_Story_PaintRed", new Color(0.68f, 0.16f, 0.1f));
        var straw = Lit("M_Story_Straw", new Color(0.86f, 0.68f, 0.28f)); var moss = Lit("M_Story_Moss", new Color(0.3f, 0.45f, 0.18f)); var rust = Lit("M_Story_StoneRust", new Color(0.45f, 0.27f, 0.16f)); var dirt = M("Greybox/GB_Landing_Dirt");
        var earth = Lit("M_Story_PackedEarth", new Color(0.6f, 0.42f, 0.26f)); var burlap = Lit("M_Story_Burlap", new Color(0.66f, 0.5f, 0.28f)); var deckM = Lit("M_Story_CrossStone", new Color(0.55f, 0.57f, 0.56f)); var lampOff = Lit("M_Story_LampOff", new Color(0.3f, 0.2f, 0.08f)); var roof = Lit("M_Story_Shingle", new Color(0.34f, 0.2f, 0.15f)); var smoke = Unlit("M_Story_FarSmoke", new Color(0.8f, 0.74f, 0.72f)); var bird = Unlit("M_Story_FarBird", new Color(0.09f, 0.06f, 0.06f));
        System.Func<string, string, Material> face = (n, tex) => Unlit(n, new Color(0.84f, 0.8f, 0.74f), tex);
        var homeR = face("M_Story_SignHome_R", "T_Story_SignHome_R.png"); var homeL = face("M_Story_SignHome_L", "T_Story_SignHome_L.png");
        var railR = face("M_Story_SignRailway_R", "T_Story_SignRailway_R.png"); var railL = face("M_Story_SignRailway_L", "T_Story_SignRailway_L.png");
        var farmR = face("M_Story_SignFarm_R", "T_Story_SignFarm_R.png"); var farmL = face("M_Story_SignFarm_L", "T_Story_SignFarm_L.png");
        var gateM = face("M_Story_GateAlmostHome", "T_Story_GateAlmostHome.png"); var mileM = face("M_Story_Milestone", "T_Story_Milestone.png"); var mapM = face("M_Story_JourneyMap", "T_Story_JourneyMap.png");
        var glow = Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f)); var warm = Unlit("M_Story_DoorWarm", new Color(1.5f, 0.78f, 0.28f));
        var haloGold = Additive("M_Story_Halo", new Color(1.6f, 1.05f, 0.35f, 0.75f), "T_Story_Halo.png"); var haloFar = Additive("M_Story_HaloFar", new Color(1.2f, 0.85f, 0.35f, 0.4f), "T_Story_Halo.png");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab"); var reed = P(Dir + "Env_Cover_Reed.prefab"); var litter = P(Dir + "Env_Cover_LeafLitter.prefab");
        var lantern = P(FCP + "FCP_Lantern_Type1_Color1.prefab"); var crate = P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab"); var sack = P(FCP + "FCP_SeedBag_Type1_Color1.prefab");
        var logPf = P(Dir + "Env_Log_1.prefab"); var oak = P(Dir + "Env_GP_SN_Tree_01.prefab"); var house = P(Dir + "Env_House_2.prefab");

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;

        // ---------- places ----------
        var signAt = new Vector2(5f, 3f);                                  // the greybox sign's own spot, so its collider matches the post
        var road = new[] { new Vector2(-24.4f, 29.5f), new Vector2(-20.8f, 23.7f), new Vector2(-11.2f, 13.3f), new Vector2(-6.3f, 7.5f), new Vector2(-1.3f, 1.5f), new Vector2(0f, 0f), new Vector2(-4.3f, -8.9f), new Vector2(-11.1f, -23.2f), new Vector2(-14.8f, -29.9f), new Vector2(-20.4f, -39.8f) };
        System.Func<Vector2, float> roadDist = q => { float best = 999; for (int i = 0; i + 1 < road.Length; i++) best = Mathf.Min(best, SegDist(q, road[i], road[i + 1])); return best; };
        var drain = new[] { new Vector2(10f, -13f), new Vector2(-2f, -11f), new Vector2(-15f, -6f), new Vector2(-30f, 0f) };
        System.Func<Vector2, float> drainDist = q => { float best = 999; for (int i = 0; i + 1 < drain.Length; i++) best = Mathf.Min(best, SegDist(q, drain[i], drain[i + 1])); return best; };
        var deckAt = new Vector2(-6.5f, -11.5f); var deckQ = Quaternion.Euler(0, 346f, 0);
        var lights = new[] { new Vector2(-1.7f, -9.0f), new Vector2(-6.6f, -6.8f), new Vector2(-8.1f, -22.6f), new Vector2(-12.5f, -20.5f) };
        var pileAt = new Vector2(1.3f, -4.7f); var lookAt = new Vector2(-12.6f, -24.8f);
        var camClose = new Vector2(-9.0f, -16.4f); var hillAt = new Vector2(-75f, -127f);

        // ---------- clear the working areas and the sight lines ----------
        var focus = new[] { new Vector2(2.5f, 1.5f), signAt, new Vector2(-0.8f, -1.8f), new Vector2(-2.6f, -5.4f), deckAt, new Vector2(-8.4f, -15.4f), new Vector2(-9.2f, -17.4f), lookAt };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>(); var viewEnd = camClose + (hillAt - camClose).normalized * 46f;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 48 || Mathf.Abs(q.y) > 58) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.Contains("Mush") || t.name.StartsWith("Tree"); bool cut = false; float m = tree ? 3.0f : 0.5f;
            if (Vector2.Distance(q, new Vector2(3.4f, 2.0f)) < 4.2f + m) cut = true;                                   // fallen sign
            if (SegDist(q, new Vector2(2.6f, 1.0f), new Vector2(0f, -0.2f)) < 1.6f + m * 0.5f) cut = true;
            if (Vector2.Distance(q, pileAt) < 1.8f + m) cut = true;
            if (Vector2.Distance(q, deckAt) < 3.8f + m) cut = true;                                                    // crossing
            if (drainDist(q) < 1.6f && q.x > -18f) cut = true;                                                        // clear channel
            if (roadDist(q) < (tree ? 4.2f : 2.6f) && q.y < 26f && q.y > -34f) cut = true;                            // open road verges
            foreach (var l in lights) if (Vector2.Distance(q, l) < 1.0f + m * 0.6f) cut = true;
            if (Vector2.Distance(q, lookAt) < 2.4f + m) cut = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float sd = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 15f && sd < 4.2f) cut = true; }
                if (SegDist(q, camClose, viewEnd) < 8.5f) cut = true;                                                  // closing view to the hills
                if (SegDist(q, new Vector2(-3f, 10f), new Vector2(0.5f, -1f)) < 4.5f) cut = true;                      // opening view
                if (SegDist(q, new Vector2(-3.5f, -2.6f), new Vector2(-7f, -13f)) < 4.0f || SegDist(q, new Vector2(-0.4f, -18.4f), deckAt) < 4.0f || SegDist(q, new Vector2(2.8f, -8.6f), new Vector2(-1.8f, -2.8f)) < 3.6f) cut = true;
            }
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // ---------- ground ----------
        var ground = Group("Ground", area);
        System.Action<string, Vector2, float, float, float, float, Material> disc = (n, at, sx, sz, yaw, y, m) => Prim(PrimitiveType.Cylinder, n, ground, W(at, y), new Vector3(sx, 0.004f, sz), Quaternion.Euler(0, yaw, 0), m).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        // ---------- the long country road: rail fences, poles and wires, hay ----------
        var verge = Group("Road_Verge", area);
        System.Action<Vector2, Vector2, float> fence = (a, b, off) =>
        {
            var d = (b - a).normalized; var nrm = new Vector2(-d.y, d.x); var s = a + nrm * off; var e = b + nrm * off; float len = Vector2.Distance(s, e); int bays = Mathf.Max(1, Mathf.RoundToInt(len / 2.0f));
            var g = Group("Rail_Fence", verge);
            for (int i = 0; i <= bays; i++) { var q = Vector2.Lerp(s, e, i / (float)bays); Beam("Fence_Post", g, W(q, -0.05f), W(q, R(0.95f, 1.08f)), 0.17f, weather); }
            foreach (var h in new[] { 0.45f, 0.82f }) for (int i = 0; i < bays; i++) Beam("Fence_Rail", g, W(Vector2.Lerp(s, e, i / (float)bays), h + R(-0.04f, 0.04f)), W(Vector2.Lerp(s, e, (i + 1) / (float)bays), h + R(-0.04f, 0.04f)), 0.09f, weatherL);
            var col = new GameObject("Fence_Collider", typeof(BoxCollider)); col.transform.SetParent(g, false); col.transform.position = W((s + e) * 0.5f, 0.55f); col.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.y)); col.GetComponent<BoxCollider>().size = new Vector3(0.2f, 1.1f, len);
        };
        fence(new Vector2(-20.8f, 23.7f), new Vector2(-12.4f, 14.6f), 3.0f); fence(new Vector2(-20.8f, 23.7f), new Vector2(-12.4f, 14.6f), -3.0f);
        fence(new Vector2(-10.4f, 12.4f), new Vector2(-5.0f, 5.9f), 3.0f); fence(new Vector2(-10.4f, 12.4f), new Vector2(-5.0f, 5.9f), -3.0f);
        fence(new Vector2(-10.6f, -22.2f), new Vector2(-14.8f, -29.9f), 3.0f); fence(new Vector2(-11.1f, -23.2f), new Vector2(-14.8f, -29.9f), -3.0f); fence(new Vector2(-15.4f, -31.0f), new Vector2(-18.8f, -37.0f), -3.0f);
        var poles = new[] { new Vector2(-14.0f, 25.2f), new Vector2(-6.6f, 17.0f), new Vector2(0.2f, 9.0f), new Vector2(7.2f, -1.4f) };
        for (int i = 0; i < poles.Length; i++)
        {
            Beam("Road_Pole", verge, W(poles[i], -0.1f), W(poles[i], 5.2f), 0.22f, logM); Cube("Pole_Arm", verge, W(poles[i], 4.95f), new Vector3(1.1f, 0.12f, 0.12f), Quaternion.Euler(0, 45f, 0), logM);
            if (i > 0) foreach (var s in new[] { -0.45f, 0.45f }) { var o = new Vector3(0.707f * s, 0, -0.707f * s); var a = W(poles[i - 1], 5.05f) + o; var b = W(poles[i], 5.05f) + o; var mid = (a + b) * 0.5f + Vector3.down * 0.4f; Beam("Wire", verge, a, mid, 0.025f, metal); Beam("Wire", verge, mid, b, 0.025f, metal); }
        }
        foreach (var h in new[] { new Vector2(-9.2f, 18.8f), new Vector2(-7.8f, 20.2f), new Vector2(7.6f, -5.4f) })
        {
            float yaw = R(0, 180); var q = Quaternion.Euler(0, yaw, 90f);
            Prim(PrimitiveType.Cylinder, "Hay_Bale", verge, W(h, 0.55f), new Vector3(1.15f, 0.55f, 1.15f), q, straw, true);
            foreach (var k in new[] { -0.28f, 0.28f }) Prim(PrimitiveType.Cylinder, "Bale_Twine", verge, W(h, 0.55f) + q * Vector3.up * k, new Vector3(1.17f, 0.025f, 1.17f), q, rust);
        }

        // ---------- the gate board (the greybox board's collider stays) ----------
        var gate = GameObject.Find("Gate_Ch3_to_Ch4");
        if (gate)
        {
            var sgn = gate.transform.Find("ChapterSign");
            if (sgn)
            {
                foreach (var r in sgn.GetComponents<Renderer>()) r.enabled = false;
                var g = Group("Gate_Board", area); var yawQ = Quaternion.Euler(0, sgn.eulerAngles.y, 0); var c = sgn.position;
                var sz = sgn.lossyScale; float w = Mathf.Max(sz.x, sz.z), thick = Mathf.Min(sz.x, sz.z);
                if (sz.z > sz.x) yawQ = yawQ * Quaternion.Euler(0, 90f, 0);
                Cube("Board", g, c, new Vector3(w, sz.y, thick), yawQ, weather);
                foreach (var s in new[] { -1f, 1f }) Prim(PrimitiveType.Quad, "Board_Face", g, c + yawQ * Vector3.forward * (s * (thick * 0.5f + 0.006f)), new Vector3(w * 0.95f, sz.y * 0.9f, 1), yawQ * Quaternion.Euler(0, s > 0 ? 180f : 0, 0), gateM);
            }
        }

        // ---------- Beat 1 (opening): the fallen sign beside the road, with the journey map ----------
        var b1 = Group("Beat1_Opening_FallenSign", story);
        var fallen = Pickup(b1, "Sign_Fallen", new Vector2(2.9f, 1.8f), new Vector3(3.2f, 0.9f, 3.0f));
        var foot = W(signAt.x - 0.35f, 0.17f, signAt.y - 0.25f); var head = W(2.05f, 0.14f, 1.05f);
        Beam("Fallen_Post", fallen, foot, head, 0.24f, logM);

        System.Action<string, Vector2, float, float, Material> lying = (n, at, yaw, y, m) =>
        {
            var g = Group(n, fallen); var q = Quaternion.Euler(0, yaw, 0);
            Cube("Plank", g, W(at, y), new Vector3(2.2f, 0.09f, 0.58f), q, weather);
            Cube("Point", g, W(at, y) + q * Vector3.right * 1.1f, new Vector3(0.41f, 0.085f, 0.41f), q * Quaternion.Euler(0, 45f, 0), weather);
            Prim(PrimitiveType.Quad, "Face_Up", g, W(at, y + 0.048f), new Vector3(2.15f, 0.54f, 1), q * Quaternion.Euler(90f, 0, 0), m);
        };
        lying("Lying_Home", new Vector2(1.95f, 2.7f), 38f, 0.2f, homeR);
        lying("Lying_Railway", new Vector2(4.0f, 0.55f), 152f, 0.12f, railR);
        for (int i = 0; i < 7; i++) Cube("Splinter", fallen, W(signAt.x - 0.4f + R(-0.5f, 0.5f), 0.07f, signAt.y - 0.3f + R(-0.5f, 0.5f)), new Vector3(R(0.18f, 0.42f), 0.05f, 0.07f), Quaternion.Euler(0, R(0, 180), 0), woodL);
        var stumpG = Group("Sign_Base", b1);
        Prim(PrimitiveType.Cylinder, "Broken_Base", stumpG, W(signAt, 0.2f), new Vector3(0.34f, 0.22f, 0.34f), Quaternion.Euler(4f, 0, -6f), logM);
        for (int i = 0; i < 6; i++) { float a = i * 60f * Mathf.Deg2Rad; Put(rocks[i % 5], "Base_Stone", stumpG, signAt.x + Mathf.Cos(a) * 0.5f, signAt.y + Mathf.Sin(a) * 0.5f, R(0, 360), R(0.3f, 0.48f), false, false, 0.02f, 0.04f); }
        var map = Group("Journey_Map", b1); var mapAt = new Vector2(-0.25f, 3.55f);
        Put(rocks[1], "Map_Rock", map, mapAt.x, mapAt.y, 30f, 1.25f, false, false, 0.0f, 0.12f);
        float mapY = B(map.gameObject).max.y + 0.012f;
        Prim(PrimitiveType.Quad, "Map_Sheet", map, W(mapAt, mapY), new Vector3(0.95f, 0.71f, 1), Quaternion.Euler(90f, 45f, 0), mapM).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // ---------- Beat 2 (arm raise): the sign lifted back upright ----------
        var b2 = Group("Beat2_ArmRaise_LiftSign", story);
        var raised = Group("Sign_Raised", b2); var sp = W(signAt, 0);
        Beam("Sign_Post", raised, sp + Vector3.down * 0.1f, sp + Vector3.up * 3.45f, 0.24f, logM);
        Ball("Post_Cap", raised, sp + Vector3.up * 3.5f, new Vector3(0.34f, 0.24f, 0.34f), Quaternion.identity, weather);
        var dHome = new Vector3(0.1f, 0, -1f).normalized; var dRail = new Vector3(-0.28f, 0, -0.96f).normalized; var dFarm = new Vector3(-0.72f, 0, 0.69f).normalized;
        var hc = sp + Vector3.up * 3.0f + dHome * 0.98f;
        Board(raised, "Board_Home", hc, dHome, 2.2f, 0.58f, homeR, homeL, weather, Quaternion.identity);
        Board(raised, "Board_Railway", sp + Vector3.up * 2.3f + dRail * 0.98f, dRail, 2.1f, 0.54f, railR, railL, weather, Quaternion.identity);
        Board(raised, "Board_Farm", sp + Vector3.up * 1.62f + dFarm * 0.95f, dFarm, 1.9f, 0.52f, farmR, farmL, weather, Quaternion.identity);
        foreach (var k in new[] { -1f, 1f }) Beam("Prop_Stake", raised, sp + new Vector3(k * 0.55f, 0.02f, -k * 0.35f), sp + Vector3.up * 0.75f, 0.1f, weatherL);
        raised.gameObject.SetActive(false);

        // ---------- Beat 3 (squat): small things to clear off the road ----------
        var b3 = Group("Beat3_Squat_RoadDebris", story);
        var debris = new[] { new Vector2(-0.35f, 0.55f), new Vector2(-1.45f, -1.3f), new Vector2(-0.75f, -3.35f), new Vector2(-2.95f, -4.45f), new Vector2(-2.35f, -6.35f) };
        for (int i = 0; i < debris.Length; i++)
        {
            var q = debris[i]; var g = Pickup(b3, "Pickup_RoadDebris_" + (i + 1), q, new Vector3(1.1f, 0.7f, 1.1f));
            if (i % 5 == 0) { for (int k = 0; k < 5; k++) Put(rocks[k], "Loose_Stone", g, q.x + R(-0.4f, 0.4f), q.y + R(-0.4f, 0.4f), R(0, 360), R(0.24f, 0.44f), false, false, 0.05f); }
            else if (i == 1) { Beam("Fallen_Branch", g, W(q.x - 0.65f, 0.12f, q.y - 0.2f), W(q.x + 0.6f, 0.1f, q.y + 0.25f), 0.12f, logM); Beam("Twig", g, W(q.x - 0.1f, 0.12f, q.y - 0.02f), W(q.x + 0.15f, 0.2f, q.y - 0.5f), 0.07f, logM); Beam("Twig", g, W(q.x + 0.25f, 0.11f, q.y + 0.12f), W(q.x + 0.15f, 0.24f, q.y + 0.55f), 0.06f, logM); Put(litter, "Leaves", g, q.x, q.y, R(0, 360), 0.9f, false, false, 0.06f); }
            else if (i == 2) { Put(crate, "Dropped_Crate", g, q.x, q.y, 28f, 0.68f, false, false, 0.05f); for (int k = 0; k < 3; k++) Cube("Broken_Slat", g, W(q.x + R(-0.55f, 0.55f), 0.08f, q.y + R(-0.55f, 0.55f)), new Vector3(0.5f, 0.045f, 0.1f), Quaternion.Euler(0, R(0, 180), 0), woodL); }
            else if (i == 3) { Ball("Dropped_Sack", g, W(q, 0.33f), new Vector3(0.62f, 0.62f, 0.52f), Quaternion.Euler(0, 35f, 24f), burlap); var neck = W(q.x - 0.2f, 0.66f, q.y + 0.1f); Beam("Sack_Neck", g, W(q.x - 0.1f, 0.5f, q.y + 0.05f), neck, 0.17f, burlap); Ball("Sack_Top", g, neck, new Vector3(0.3f, 0.16f, 0.28f), Quaternion.Euler(0, 35f, 30f), burlap); Beam("Sack_Tie", g, neck + new Vector3(-0.1f, -0.06f, -0.05f), neck + new Vector3(0.12f, -0.05f, 0.07f), 0.05f, woodD); for (int k = 0; k < 8; k++) Ball("Spilled_Grain", g, W(q.x + R(-0.45f, 0.45f), 0.09f, q.y + R(-0.45f, 0.45f)), Vector3.one * R(0.08f, 0.14f), Quaternion.identity, straw); }
            else
            {
                var wc = W(q, 0.13f); var wq = Quaternion.Euler(0, 20f, 0);
                Ring("Wheel_Rim", g, wc, wq * Vector3.right, wq * Vector3.forward, 0.42f, 0.1f, woodD);
                for (int k = 0; k < 4; k++) { var a = k * 45f * Mathf.Deg2Rad; var d = wq * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.42f; Beam("Spoke", g, wc - d, wc + d, 0.05f, woodL); }
            }
        }
        var pile = Group("Debris_Pile", b3);
        Put(crate, "Pile_Crate", pile, pileAt.x, pileAt.y, 12f, 0.7f, false, false, 0.0f);
        for (int i = 0; i < 12; i++) Put(rocks[i % 5], "Pile_Stone", pile, pileAt.x + 0.8f + R(-0.3f, 0.3f), pileAt.y + R(-0.35f, 0.35f), R(0, 360), R(0.25f, 0.45f), false, false, 0.01f + (i / 6) * 0.14f);
        for (int i = 0; i < 4; i++) Beam("Pile_Stick", pile, W(pileAt.x - 1.0f + i * 0.08f, 0.1f + i * 0.07f, pileAt.y - 0.7f), W(pileAt.x - 0.6f + i * 0.08f, 0.1f + i * 0.07f, pileAt.y + 0.65f), 0.09f, logM);
        pile.gameObject.SetActive(false);

        // ---------- Beat 4 (side bend): reading the sign from both sides ----------
        var b4 = Group("Beat4_SideBend_ReadSign", story);
        var mark = Group("Sign_Highlight_Home", b4);
        var hq = Quaternion.LookRotation(Vector3.Cross(dHome, Vector3.up));
        foreach (var s in new[] { -1f, 1f }) Cube("Gold_Edge", mark, hc + Vector3.up * (s * 0.33f), new Vector3(2.3f, 0.06f, 0.14f), hq, glow);
        Halo(mark, hc + new Vector3(0.55f, 0, 0), 2.6f, haloGold);
        mark.gameObject.SetActive(false);
        foreach (var f in new[] { new Vector2(2.2f, 4.3f), new Vector2(6.0f, 0.5f) }) { var g = Group("Reading_Mark", b4); for (int k = 0; k < 6; k++) { float a = (k * 60f + 20f) * Mathf.Deg2Rad; Put(k % 3 == 0 ? flowers : rocks[k % 5], "Mark_Edge", g, f.x + Mathf.Cos(a) * 0.8f, f.y + Mathf.Sin(a) * 0.8f, R(0, 360), k % 3 == 0 ? 0.5f : 0.24f, false, false, 0.01f, 0.03f); } }

        // ---------- Beat 5 (leg raise): the narrow drainage crossing (the greybox cover's collider stays) ----------
        var b5 = Group("Beat5_LegRaise_DrainCrossing", story); var deck = Group("Stone_Crossing", b5); var dc = W(deckAt, 0);
        System.Func<float, float, float, Vector3> onDeck = (x, y, z) => dc + deckQ * new Vector3(x, y, z);
        // solid base, left open at the corner the water runs under
        Cube("Crossing_Base", deck, onDeck(0, 0.17f, -0.75f), new Vector3(3.86f, 0.4f, 2.0f), deckQ, stoneD);
        Cube("Crossing_Base", deck, onDeck(-1.05f, 0.17f, 0.98f), new Vector3(1.76f, 0.4f, 1.5f), deckQ, stoneD);
        Cube("Corner_Pier", deck, onDeck(1.72f, 0.17f, 1.54f), new Vector3(0.44f, 0.4f, 0.4f), deckQ, stoneD);
        for (int k = 0; k < 4; k++) for (int i = 0; i < 4; i++)
        {
            float x = -1.5f + i * 1.0f, z = -1.35f + k * 0.9f;
            Cube("Paving_Slab", deck, onDeck(x, 0.43f + ((i * 3 + k) % 4) * 0.004f, z), new Vector3(0.95f, 0.13f, 0.85f), deckQ, (i + k * 2) % 5 == 0 ? stone : deckM);
        }
        foreach (var x in new[] { -1.86f, 1.86f }) for (int k = 0; k < 2; k++) Cube("Side_Block", deck, onDeck(x, 0.17f, -1.45f + k * 1.0f), new Vector3(0.34f, 0.36f, 0.82f), deckQ, k % 2 == 0 ? deckM : stone);
        Prim(PrimitiveType.Cube, "Crossing_Step", deck, onDeck(-0.45f, 0.12f, -2.06f), new Vector3(2.5f, 0.26f, 0.5f), deckQ, deckM, true);
        var stepAt = new[] { new Vector3(-4.2f, 0.17f, -8.75f), new Vector3(-4.62f, 0.27f, -9.55f), new Vector3(-5.02f, 0.38f, -10.35f) };
        for (int i = 0; i < stepAt.Length; i++)
        {
            var s = stepAt[i]; var at = W(s.x, 0, s.z);
            Prim(PrimitiveType.Cylinder, "Step_Stone", deck, at + Vector3.up * (s.y * 0.5f - 0.03f), new Vector3(1.05f, s.y * 0.5f + 0.03f, 0.72f), Quaternion.Euler(0, 115f + R(-12f, 12f), 0), i == 1 ? stone : deckM);
            var col = new GameObject("Step_Collider", typeof(BoxCollider)); col.transform.SetParent(deck, false); col.transform.position = at + Vector3.up * (s.y * 0.5f); col.transform.rotation = Quaternion.Euler(0, 26f, 0); col.GetComponent<BoxCollider>().size = new Vector3(1.0f, s.y, 0.66f);
        }
        // the narrow channel gets its own water material: the shared river one is almost all bank foam at this width
        var channel = day.Find("Drainage_Channel");
        if (channel)
        {
            string path = Mats + "Environment/M_Story_DrainWater.mat"; var src = M("Greybox/GB_Water"); var dw = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!dw) { dw = new Material(src); AssetDatabase.CreateAsset(dw, path); }
            dw.CopyPropertiesFromMaterial(src); dw.SetFloat("_BankFoamWidth", 0.16f); dw.SetColor("_ShallowColor", new Color(0.3f, 0.66f, 0.68f)); EditorUtility.SetDirty(dw);
            foreach (var r in channel.GetComponentsInChildren<Renderer>()) r.sharedMaterial = dw;
        }
        var banks = Group("Channel_Stones", area);
        for (int i = 0; i + 1 < 3; i++)
        {
            var a = drain[i]; var d = (drain[i + 1] - a).normalized; var nrm = new Vector2(-d.y, d.x); float len = Vector2.Distance(a, drain[i + 1]);
            for (float t = 0.4f; t < len; t += 0.85f) foreach (var s in new[] { -1f, 1f })
            {
                var q = a + d * (t + R(-0.2f, 0.2f)) + nrm * (s * R(1.35f, 1.8f)); if (Vector2.Distance(q, deckAt) < 3.3f || roadDist(q) < 2.3f) continue;
                Put(rocks[(int)R(0, 4.99f)], "Bank_Stone", banks, q.x, q.y, R(0, 360), R(0.28f, 0.62f), false, false, 0.03f, 0.06f);
            }
        }
        foreach (var r2 in new[] { new Vector2(-2.6f, -10.2f), new Vector2(-9.6f, -9.0f), new Vector2(-1.6f, -11.9f), new Vector2(-10.4f, -9.4f), new Vector2(-8.9f, -7.0f) }) Put(reed, "Drain_Reed", deck, r2.x, r2.y, R(0, 360), R(0.7f, 1.05f), false, false, 0.02f, 0.04f);

        // ---------- Beat 6 (jumping jacks): the road's warning lights ----------
        var b6 = Group("Beat6_JumpingJacks_WarningLights", story);
        var posts = Group("Warning_Posts", b6); var off = Group("Lamps_Off", b6); var onL = Group("Lamps_On", b6);
        foreach (var l in lights)
        {
            var at = W(l, 0);
            Prim(PrimitiveType.Cylinder, "Post_Base", posts, at + Vector3.up * 0.1f, new Vector3(0.55f, 0.1f, 0.55f), Quaternion.identity, stoneD);
            for (int k = 0; k < 6; k++) Prim(PrimitiveType.Cylinder, "Post_Band", posts, at + Vector3.up * (0.34f + k * 0.28f), new Vector3(0.2f, 0.14f, 0.2f), Quaternion.identity, k % 2 == 0 ? red : white);
            Cube("Lamp_Cage", posts, at + Vector3.up * 1.9f, new Vector3(0.42f, 0.07f, 0.42f), Quaternion.Euler(0, 45f, 0), metal); Cube("Lamp_Hood", posts, at + Vector3.up * 2.36f, new Vector3(0.52f, 0.1f, 0.52f), Quaternion.Euler(0, 45f, 0), metal);
            var col = new GameObject("Post_Collider", typeof(CapsuleCollider)); col.transform.SetParent(posts, false); col.transform.position = at; var cc = col.GetComponent<CapsuleCollider>(); cc.radius = 0.16f; cc.height = 2.3f; cc.center = Vector3.up * 1.15f;
            Ball("Lamp_Dim", off, at + Vector3.up * 2.12f, Vector3.one * 0.4f, Quaternion.identity, lampOff);
            Ball("Lamp_Lit", onL, at + Vector3.up * 2.12f, Vector3.one * 0.43f, Quaternion.identity, glow);
            Halo(onL, at + Vector3.up * 2.12f, 2.1f, haloGold);
            var li = new GameObject("Warning_Light", typeof(Light)); li.transform.SetParent(onL, false); li.transform.position = at + Vector3.up * 2.0f; var lc = li.GetComponent<Light>(); lc.type = LightType.Point; lc.color = new Color(1f, 0.62f, 0.15f); lc.range = 6.5f; lc.intensity = 7f; lc.shadows = LightShadows.None;
        }
        onL.gameObject.SetActive(false);

        // ---------- Beat 7 (closing): the lookout and the familiar hills ----------
        var b7 = Group("Beat7_Closing_FamiliarHills", story);
        var look = Group("Lookout", b7); var mile = new Vector2(-14.55f, -23.9f); var mq = Quaternion.Euler(0, 32f, 0);
        Cube("Milestone", look, W(mile, 0.45f), new Vector3(0.72f, 0.9f, 0.34f), mq, stone);
        Prim(PrimitiveType.Cylinder, "Milestone_Top", look, W(mile, 0.9f), new Vector3(0.72f, 0.17f, 0.72f), mq * Quaternion.Euler(90f, 0, 0), stone);
        Prim(PrimitiveType.Quad, "Milestone_Face", look, W(mile, 0.55f) + mq * Vector3.back * 0.175f, new Vector3(0.62f, 0.72f, 1), mq, mileM);
        for (int i = 0; i < 6; i++) Put(i % 2 == 0 ? flowers : tuft, "Milestone_Plant", look, mile.x + R(-0.8f, 0.8f), mile.y + R(0.1f, 0.8f), R(0, 360), R(0.5f, 0.8f), false, false, 0.0f, 0.03f);
        // familiar landmarks on the far ridge: a lone oak, the old windmill and a cottage with smoke (scenery only)
        System.Func<Vector2, float> hillY = q => G(q.x, q.y);
        var oakAt = new Vector2(-73f, -124f); var millAt = new Vector2(-62f, -121f); var cotAt = new Vector2(-84f, -121f);
        var o1 = Put(oak, "Lone_Oak", far, oakAt.x, oakAt.y, 20f, 11.5f, true, false, hillY(oakAt), 0.7f);
        var mill = Group("Old_Windmill", far); float my = hillY(millAt) - 0.5f;
        Prim(PrimitiveType.Cylinder, "Mill_Tower", mill, W(millAt, my + 3.4f), new Vector3(3.0f, 3.4f, 3.0f), Quaternion.identity, white);
        Ball("Mill_Cap", mill, W(millAt, my + 7.0f), new Vector3(3.5f, 2.4f, 3.5f), Quaternion.identity, red);
        var toCam = new Vector3(camClose.x - millAt.x, 0, camClose.y - millAt.y).normalized; var mr = Quaternion.LookRotation(toCam); var hub = W(millAt, my + 6.4f) + toCam * 1.95f;
        for (int k = 0; k < 4; k++) { var a = mr * Quaternion.Euler(0, 0, 22f + k * 90f) * Vector3.up; Beam("Mill_Arm", mill, hub, hub + a * 4.6f, 0.22f, woodD); Cube("Mill_Sail", mill, hub + a * 2.9f, new Vector3(1.35f, 3.0f, 0.08f), mr * Quaternion.Euler(0, 0, 22f + k * 90f), woodL); }
        var cot = Put(house, "Far_Cottage", far, cotAt.x, cotAt.y, Quaternion.LookRotation(toCam).eulerAngles.y, 8.0f, false, false, hillY(cotAt), 0.8f);
        var cb = B(cot);
        for (int k = 0; k < 5; k++) Ball("Chimney_Smoke", far, new Vector3(cb.center.x + 0.9f + k * 0.55f, cb.max.y + 0.5f + k * 1.0f, cb.center.z), Vector3.one * (0.8f + k * 0.3f), Quaternion.identity, smoke);
        foreach (var r in far.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        var seen = Group("Hills_Recognized", b7);
        var ob = B(o1); Halo(seen, ob.center + toCam * 6f, 20f, haloFar); Halo(seen, hub - toCam * 1.5f, 8f, haloFar); Halo(seen, cb.center + toCam * 6f, 10f, haloFar);
        foreach (var k in new[] { -1.9f, 0f, 1.9f }) Cube("Lit_Window", seen, cb.center + toCam * (cb.extents.x * 0.5f + 2.2f) + Vector3.Cross(Vector3.up, toCam) * k + Vector3.down * 0.9f, new Vector3(0.75f, 0.9f, 0.1f), mr, warm);
        var flock = new[] { new Vector3(-68f, 25f, -122f), new Vector3(-64f, 27f, -121f), new Vector3(-71f, 28f, -123f), new Vector3(-60f, 24.5f, -118f), new Vector3(-66f, 30f, -122f) };
        foreach (var f in flock) { var at = W(f.x, f.y, f.z); foreach (var s in new[] { -1f, 1f }) Cube("Bird_Wing", seen, at + mr * new Vector3(s * 0.55f, 0.18f, 0), new Vector3(1.2f, 0.18f, 0.1f), mr * Quaternion.Euler(0, 0, s * 20f), bird); }
        seen.gameObject.SetActive(false);

        // ---------- planting along the road ----------
        var plants = Group("Planting", area);
        for (int i = 0; i < 520; i++)
        {
            var q = new Vector2(R(-23f, 9f), R(-33f, 22f)); float rd = roadDist(q);
            if (rd < 2.35f || rd > 5.2f || drainDist(q) < 2.2f) continue;
            if (Vector2.Distance(q, new Vector2(3.2f, 1.9f)) < 3.2f || Vector2.Distance(q, pileAt) < 1.7f || Vector2.Distance(q, deckAt) < 3.4f) continue;
            if (Vector2.Distance(q, lights[2]) < 1.0f || Vector2.Distance(q, lights[3]) < 1.0f) continue;
            if (Vector2.Distance(q, mapAt) < 1.3f || Vector2.Distance(q, new Vector2(2.2f, 4.3f)) < 1.2f || Vector2.Distance(q, new Vector2(6f, 0.5f)) < 1.2f || Vector2.Distance(q, lookAt) < 1.5f || Vector2.Distance(q, mile) < 0.9f) continue;
            Put(i % 7 == 0 ? flowers : (i % 13 == 0 ? bushes[i % 3] : (i % 5 == 0 ? fern : (i % 3 == 0 ? tall : tuft))), "Verge_Plant", plants, q.x, q.y, R(0, 360), R(0.55f, 1.05f), false, false, G(q.x, q.y), 0.04f);
        }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_SeeFallenSign", new Vector2(0.35f, -0.55f), new Vector2(3f, 1.8f));
        Anchor(spots, "Spot_Beat2_LiftSign", new Vector2(3.0f, -0.35f), new Vector2(3.2f, 1.7f));
        Anchor(spots, "Spot_Beat3_ClearRoad", new Vector2(-1.9f, -3.3f), new Vector2(-0.75f, -3.35f));
        Anchor(spots, "Spot_Beat4_ReadFromLeft", new Vector2(2.2f, 4.3f), signAt);
        Anchor(spots, "Spot_Beat4_ReadFromRight", new Vector2(6.0f, 0.5f), signAt);
        Anchor(spots, "Spot_Beat5_CrossStart", new Vector2(-4.0f, -8.2f), deckAt);
        Anchor(spots, "Spot_Beat5_CrossEnd", new Vector2(-5.6f, -12.4f), new Vector2(-9.2f, -19f)); var onTop = spots.Find("Spot_Beat5_CrossEnd"); onTop.position = new Vector3(onTop.position.x, 0.53f, onTop.position.z);
        Anchor(spots, "Spot_Beat6_WarningLights", new Vector2(-10.6f, -21.4f), new Vector2(-6f, -12f));
        Anchor(spots, "Spot_Beat7_ViewHills", lookAt, hillAt);
        StoryCam(cams, "Cam_D15_Opening", W(-4.2f, 5.2f, 8.6f), W(1.4f, 0.4f, -1.2f), 50f);
        StoryCam(cams, "Cam_D15_LiftSign", W(-1.6f, 3.9f, -3.2f), W(3.8f, 1.3f, 2.2f), 48f);
        StoryCam(cams, "Cam_D15_ClearRoad", W(3.4f, 5.4f, -9.2f), W(-1.7f, 0f, -2.6f), 50f);
        StoryCam(cams, "Cam_D15_ReadSign", W(-0.9f, 2.7f, -2.1f), W(4.5f, 2.2f, 2.4f), 44f);
        StoryCam(cams, "Cam_D15_Crossing", W(-0.5f, 4.7f, -6.2f), W(-5.7f, 0.1f, -10.9f), 44f);
        StoryCam(cams, "Cam_D15_WarningLights", W(-15.8f, 6.4f, -30.6f), W(-8.0f, 1.2f, -15.0f), 46f);
        StoryCam(cams, "Cam_D15_Closing", W(-9.45f, 3.8f, -19.2f), W(-34f, 4.6f, -60f), 40f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day15 built; cleared=" + cleared;
    }
}
#endif
