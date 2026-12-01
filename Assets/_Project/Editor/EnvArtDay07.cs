#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 7 "The Old Forest Cabin", laid out to the storyboard: an abandoned log cabin on the greybox
// cabin's footprint, with a real interior behind a stuck door. No gameplay scripts: later gameplay finds the props under
// Day_07_OldCabin/Story_Beats and switches the "before / after" objects.
// Re-runnable (rebuilds "Cabin_Area", "Story_Beats" and "Story_Cameras").
public static class EnvArtDay07
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const string Tex = "Assets/_Project/Art/Textures/Story/";
    const float Y = 0.056f, Floor = 0.16f;
    // cabin footprint, local to the day centre (same as the greybox walls): door in the south face
    const float X0 = 9.5f, X1 = 18.5f, Z0 = 7.75f, Z1 = 14.25f, Eave = 3.3f, Ridge = 6.0f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;

    static readonly Vector2[] Trail = { new Vector2(-28.3f, -7.9f), new Vector2(-15, -3.8f), new Vector2(0, 0), new Vector2(15, -5.3f), new Vector2(25, -10.3f) };

    static GameObject P(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g == null) Debug.LogWarning("Missing " + path); return g; }
    static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); }
    static Vector3 W(float x, float y, float z) { return new Vector3(C.x + x, y, C.z + z); }
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    static float G(float x, float z) { float best = 0; foreach (var h in Physics.RaycastAll(new Vector3(C.x + x, 400, C.z + z), Vector3.down, 800)) if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y); return best; }
    static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = new Bounds(g.transform.position, Vector3.zero); if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); } return b; }
    static float SegDist(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); return Vector2.Distance(p, a + d * t); }
    static float TrailDist(float x, float z) { float best = 999; for (int i = 0; i + 1 < Trail.Length; i++) best = Mathf.Min(best, SegDist(new Vector2(x, z), Trail[i], Trail[i + 1])); return best; }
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
    static GameObject Box(string n, Transform p, float x, float y, float z, float sx, float sy, float sz, Material m, float yaw = 0, float roll = 0)
    { return Prim(PrimitiveType.Cube, n, p, W(x, y, z), new Vector3(sx, sy, sz), Quaternion.Euler(0, yaw, roll), m); }
    static void Solid(string n, Transform p, float x, float y, float z, float sx, float sy, float sz)
    { var g = Group(n, p); g.position = W(x, y, z); g.gameObject.AddComponent<BoxCollider>().size = new Vector3(sx, sy, sz); }
    static GameObject Beam(string n, Transform p, Vector3 a, Vector3 b, float dia, Material m)
    { var d = b - a; return Prim(PrimitiveType.Cylinder, n, p, (a + b) * 0.5f, new Vector3(dia, d.magnitude * 0.5f, dia), Quaternion.FromToRotation(Vector3.up, d.normalized), m); }
    // a log with pale cut ends
    static void Log(string n, Transform p, Vector3 a, Vector3 b, float dia, Material bark, Material end)
    {
        Beam(n, p, a, b, dia, bark); var d = (b - a).normalized;
        Beam(n + "_End", p, a - d * 0.012f, a + d * 0.01f, dia * 0.78f, end); Beam(n + "_End", p, b - d * 0.01f, b + d * 0.012f, dia * 0.78f, end);
    }
    static Material Mat(string name, string shader, Color color, Texture2D map = null)
    {
        string path = Mats + "Environment/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color); if (map != null) m.SetTexture("_BaseMap", map); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(m); return m;
    }
    static Material Lit(string name, Color c) { return Mat(name, "Universal Render Pipeline/Lit", c); }
    static Material Unlit(string name, Color c, Texture2D map = null) { return Mat(name, "Universal Render Pipeline/Unlit", c, map); }
    static void Transparent(Material m, BlendMode destination)
    {
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", destination == BlendMode.One ? 2f : 0f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)destination); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; EditorUtility.SetDirty(m);
    }
    static void Halo(Transform p, Vector3 pos, float size, Material m)
    {
        var go = new GameObject("Halo", typeof(ParticleSystem)); go.transform.SetParent(p, false); go.transform.position = pos;
        var ps = go.GetComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = true; main.prewarm = true; main.duration = 2f; main.startLifetime = 2f; main.startSpeed = 0f; main.startSize = size; main.startColor = Color.white; main.maxParticles = 4;
        var em = ps.emission; em.rateOverTime = 1f; var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.35f, 0), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0.35f, 1) }); col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
    }
    static Light Point(string n, Transform p, Vector3 pos, Color c, float range, float intensity)
    { var g = Group(n, p); g.position = pos; var l = g.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None; return l; }
    static void Anchor(Transform p, string name, float x, float y, float z, float lookX, float lookZ)
    { var t = Group(name, p); t.position = W(x, y, z); var d = new Vector3(lookX - x, 0, lookZ - z); if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized); }
    static void StoryCam(Transform p, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = Group(name, p).gameObject; go.transform.position = pos; go.transform.LookAt(look);
        var c = go.AddComponent<Camera>(); c.fieldOfView = fov; c.farClipPlane = 600f; c.nearClipPlane = 0.1f; c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Camera.main ? Camera.main.backgroundColor : new Color(0.62f, 0.46f, 0.42f);
        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true;
        go.SetActive(false);
    }
    static Transform Pickup(Transform p, string name, float x, float y, float z, Vector3 size)
    {
        var g = Group(name, p); g.position = W(x, y, z);
        var col = g.gameObject.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = new Vector3(0, size.y * 0.5f, 0); col.size = size; return g;
    }
    // a wall of stacked logs between two ground points, leaving openings (u0, u1, y0, y1) measured along the wall
    static void LogWall(Transform p, string n, Vector3 a, Vector3 b, float lift, Vector4[] holes, Material[] bark, Material end)
    {
        float len = Vector3.Distance(a, b); var d = (b - a) / len; int row = 0;
        for (float y = Floor + 0.12f + lift; y < Eave; y += 0.4f, row++)
        {
            var cuts = new List<Vector2>();
            if (holes != null) foreach (var h in holes) if (y + 0.16f > h.z && y - 0.16f < h.w) cuts.Add(new Vector2(h.x, h.y));
            cuts.Sort((s, t) => s.x.CompareTo(t.x));
            float from = -R(0.18f, 0.34f);
            foreach (var c in cuts) { Log(n + "_Log", p, a + d * from + Vector3.up * y, a + d * c.x + Vector3.up * y, R(0.4f, 0.44f), bark[row % 2], end); from = c.y; }
            Log(n + "_Log", p, a + d * from + Vector3.up * y, a + d * (len + R(0.18f, 0.34f)) + Vector3.up * y, R(0.4f, 0.44f), bark[row % 2], end);
        }
    }

    [MenuItem("Tools/Environment Art/Detail Day 7 Cabin")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay07_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_07_OldCabin").transform;
        var wp = GameObject.Find("WP_Day_07_OldCabin"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(707);
        foreach (var n in new[] { "Cabin_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || t.name.StartsWith("Footprint_") || t.name.StartsWith("Trail_Marker_"))
            { foreach (var r in t.GetComponents<Renderer>()) r.enabled = false; if (t.name.StartsWith("Trail_Marker_")) foreach (var c in t.GetComponents<Collider>()) c.enabled = false; }
        // the placeholder house is hidden (object kept); its solid box would close off the new interior
        var old = day.Find("Old_Cabin");
        if (old) { foreach (var r in old.GetComponentsInChildren<Renderer>()) r.enabled = false; foreach (var c in old.GetComponentsInChildren<Collider>()) c.enabled = false; }
        foreach (var n in new[] { "Yard_Fence_S_Left", "Yard_Fence_S_Right" })
        {
            var fence = day.Find(n); if (!fence) continue;
            foreach (var r in fence.GetComponentsInChildren<Renderer>(true))
            {
                float x = r.bounds.center.x - C.x; if (!((x > 6.4f && x < 12.0f) || (x > 16.0f && x < 22.6f))) continue;
                r.enabled = false; foreach (var c in r.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                var up = r.transform.parent; if (up && up != fence) foreach (var c in up.GetComponents<Collider>()) c.enabled = false;
            }
        }
        var area = Group("Cabin_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal"); var rope = M("M_Env_PathLight");
        var logA = Lit("M_Story_CabinLog", new Color(0.5f, 0.35f, 0.22f)); var logB = Lit("M_Story_CabinLogGrey", new Color(0.55f, 0.43f, 0.31f)); var bark = new[] { logA, logB };
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var weatherL = Lit("M_Story_WeatheredWoodLight", new Color(0.58f, 0.47f, 0.34f));
        var roofA = Lit("M_Story_Shingle", new Color(0.34f, 0.2f, 0.15f)); var roofB = Lit("M_Story_ShingleWarm", new Color(0.43f, 0.24f, 0.16f)); var moss = Lit("M_Story_Moss", new Color(0.32f, 0.43f, 0.16f));
        var stone = Lit("M_Story_HearthStone", new Color(0.5f, 0.47f, 0.45f));
        var glass = Lit("M_Story_CabinGlass", new Color(0.22f, 0.34f, 0.4f, 0.5f)); Transparent(glass, BlendMode.OneMinusSrcAlpha); glass.SetFloat("_Smoothness", 0.8f);
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab");
        var trees = new[] { P(Dir + "Env_GP_BV_T2_04.prefab"), P(Dir + "Env_GP_BV_T4_03.prefab"), P(Dir + "Env_GP_SN_Tree_03.prefab"), P(Dir + "Env_GP_BV_T3_03.prefab") };

        // ---------- clear the yard, the cabin footprint and the sight lines ----------
        var pad = new Vector2(14f, 3.3f); var padR = new Vector2(9.0f, 4.4f);
        var focus = new[] { new Vector2(11.2f, 5.4f), new Vector2(8.8f, 5.0f), new Vector2(14, 4.5f), new Vector2(14, 7.5f), new Vector2(19.2f, 4.6f), new Vector2(5, 1) };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 40 || Mathf.Abs(q.y) > 40) continue;
            bool tree = t.name.StartsWith("Env_GPTree"); bool cut = false;
            float m = tree ? 3.2f : -0.2f; var dp = q - pad; if ((dp.x * dp.x) / ((padR.x + m) * (padR.x + m)) + (dp.y * dp.y) / ((padR.y + m) * (padR.y + m)) < 1f) cut = true;
            float mm = tree ? 4.0f : 1.4f; if (q.x > X0 - mm && q.x < X1 + mm + 1.5f && q.y > Z0 - 3.0f - mm && q.y < Z1 + mm) cut = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float side = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 17f && side < 4.6f) cut = true; }
                if (SegDist(q, new Vector2(-1f, -9f), new Vector2(14f, 8f)) < 5.5f) cut = true;       // opening view
                if (SegDist(q, new Vector2(23f, -7f), new Vector2(17f, 3f)) < 5.0f) cut = true;       // yard view
            }
            if (t.name.Contains("Mush") && Vector2.Distance(q, new Vector2(18f, 8f)) < 9.5f) cut = true;
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // ---------- ground ----------
        var land = M("Greybox/GB_Landing_Dirt");
        Prim(PrimitiveType.Cylinder, "Yard_Pad", area, W(pad.x, Y - 0.012f, pad.y), new Vector3(padR.x * 2f, 0.008f, padR.y * 2f), Quaternion.identity, land).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // ---------- the cabin ----------
        var cab = Group("Log_Cabin", area); float xm = (X0 + X1) * 0.5f, zm = (Z0 + Z1) * 0.5f;
        var south = new[] { new Vector4(3.75f, 5.25f, 0f, 2.62f), new Vector4(1.05f, 2.35f, 1.15f, 2.3f), new Vector4(6.65f, 7.95f, 1.15f, 2.3f) };
        LogWall(cab, "Wall_South", W(X0, 0, Z0), W(X1, 0, Z0), 0f, south, bark, woodL);
        LogWall(cab, "Wall_North", W(X0, 0, Z1), W(X1, 0, Z1), 0f, null, bark, woodL);
        LogWall(cab, "Wall_West", W(X0, 0, Z0), W(X0, 0, Z1), 0.2f, null, bark, woodL);
        LogWall(cab, "Wall_East", W(X1, 0, Z0), W(X1, 0, Z1), 0.2f, null, bark, woodL);
        foreach (var x in new[] { X0, X1 })
            for (float y = Eave + 0.1f; y < Ridge - 0.35f; y += 0.34f) { float half = (Z1 - Z0) * 0.5f * (1f - (y - Eave) / (Ridge - Eave)); Box("Gable_Board", cab, x, y, zm, 0.3f, 0.32f, half * 2f, y % 0.68f < 0.34f ? weather : weatherL); }
        float run = (Z1 - Z0) * 0.5f + 0.75f, rise = Ridge - Eave + 0.35f, slope = Mathf.Sqrt(run * run + rise * rise), pitch = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
        foreach (var s in new[] { -1f, 1f })
        {
            var rot = Quaternion.Euler(s * pitch, 0, 0);      // south slope falls towards -z, north slope towards +z
            for (int k = 0; k < 7; k++)
            {
                float f = (k + 0.5f) / 7f; var c = W(xm, Ridge + 0.14f - f * rise + (6 - k) * 0.004f, zm + s * f * run);
                Prim(PrimitiveType.Cube, "Roof_Course", cab, c, new Vector3(X1 - X0 + 1.3f - (k % 2) * 0.12f, 0.16f, slope / 7f + 0.14f), rot, k % 3 == 1 ? roofB : roofA);
            }
            for (int k = 0; k < 4; k++)
            {
                float f = R(0.45f, 0.95f), x = R(X0 - 0.2f, X1 + 0.2f);
                for (int j = 0; j < 5; j++) { float fj = f + R(-0.05f, 0.05f); Prim(PrimitiveType.Sphere, "Roof_Moss", cab, W(x + R(-0.55f, 0.55f), Ridge + 0.22f - fj * rise, zm + s * fj * run), new Vector3(R(0.25f, 0.6f), 0.11f, R(0.18f, 0.4f)), rot, moss); }
            }
        }
        Log("Ridge_Log", cab, W(X0 - 0.75f, Ridge + 0.2f, zm), W(X1 + 0.75f, Ridge + 0.2f, zm), 0.34f, logA, woodL);
        // chimney on the east end
        var chimney = Group("Chimney", cab);
        for (int i = 0; i < 17; i++) { float y = 0.2f + i * 0.4f; float w = y < 3.2f ? 1.7f : 1.05f; for (int k = 0; k < 2; k++) Box("Chimney_Stone", chimney, X1 + 0.65f + R(-0.04f, 0.04f), y, zm + (k - 0.5f) * w * 0.5f + R(-0.04f, 0.04f), R(0.72f, 0.84f), 0.37f, w * 0.5f - 0.04f, stone, R(-5f, 5f)); }
        // floor, wall colliders
        for (int i = 0; i < 15; i++) Box("Floor_Board", cab, X0 + 0.3f + i * 0.6f, Floor - 0.05f, zm, 0.57f, 0.1f, Z1 - Z0 - 0.2f, i % 2 == 0 ? weather : weatherL);
        Box("Floor_Underlay", cab, xm, 0.055f, zm, X1 - X0 - 0.2f, 0.07f, Z1 - Z0 - 0.1f, woodD);
        Box("Threshold", cab, 14f, 0.12f, Z0 - 0.05f, 1.6f, 0.12f, 0.6f, weather);
        var walls = Group("Cabin_Colliders", cab);
        Solid("Floor", walls, xm, Floor * 0.5f, zm, X1 - X0, Floor, Z1 - Z0);
        Solid("South_Left", walls, (X0 + 13.25f) * 0.5f, 1.7f, Z0, 13.25f - X0, 3.2f, 0.42f); Solid("South_Right", walls, (14.75f + X1) * 0.5f, 1.7f, Z0, X1 - 14.75f, 3.2f, 0.42f);
        Solid("North", walls, xm, 1.7f, Z1, X1 - X0, 3.2f, 0.42f); Solid("West", walls, X0, 1.7f, zm, 0.42f, 3.2f, Z1 - Z0); Solid("East", walls, X1, 1.7f, zm, 0.42f, 3.2f, Z1 - Z0);
        // door frame
        foreach (var x in new[] { 13.18f, 14.82f }) Box("Door_Frame", cab, x, 1.38f, Z0 - 0.05f, 0.18f, 2.5f, 0.54f, woodD);
        Box("Door_Lintel", cab, 14f, 2.7f, Z0 - 0.05f, 2.0f, 0.22f, 0.56f, woodD);

        // porch: low deck, two leaning posts and the beam of a roof that has long gone
        var porch = Group("Porch", cab);
        for (int i = 0; i < 13; i++) if (i != 8) Box("Porch_Board", porch, 10.3f + i * 0.62f, 0.11f, 6.55f + R(-0.04f, 0.04f), 0.58f, 0.1f, 2.25f, i % 3 == 0 ? weatherL : weather, R(-1.2f, 1.2f));
        Box("Porch_Front_Beam", porch, 14f, 0.06f, 5.46f, 8.1f, 0.1f, 0.18f, woodD);
        Solid("Porch_Collider", porch, 14f, 0.08f, 6.55f, 8.1f, 0.16f, 2.25f);
        foreach (var x in new[] { 11.2f, 17.4f }) { Beam("Porch_Post", porch, W(x, 0, 5.4f), W(x + (x > 14 ? 0.16f : 0f), 2.9f, 5.4f), 0.28f, weather); Solid("Porch_Post_Collider", porch, x, 1.4f, 5.4f, 0.3f, 2.8f, 0.3f); }
        Log("Porch_Beam", porch, W(10.7f, 2.92f, 5.4f), W(13.1f, 2.86f, 5.4f), 0.2f, logB, woodL);
        Log("Porch_Beam_Fallen", porch, W(17.6f, 2.8f, 5.4f), W(19.3f, 0.3f, 5.1f), 0.2f, logB, woodL);

        // ---------- the interior (seen through the door and in the closing frame) ----------
        var room = Group("Interior", cab);
        Box("Table_Top", room, 14f, 0.98f, 13.45f, 2.0f, 0.1f, 0.85f, wood);
        foreach (var x in new[] { 13.15f, 14.85f }) foreach (var z in new[] { 13.15f, 13.75f }) Beam("Table_Leg", room, W(x, Floor, z), W(x, 0.95f, z), 0.12f, woodD);
        Solid("Table_Collider", room, 14f, 0.6f, 13.45f, 2.0f, 0.85f, 0.85f);
        Put(P(FCP + "FCP_CampStool_Type1_Color1.prefab"), "Stool", room, 15.45f, 12.6f, 30, 0.7f, false, false, Floor);
        Beam("Candle", room, W(14.72f, 1.03f, 13.4f), W(14.72f, 1.3f, 13.4f), 0.1f, Lit("M_Story_Paper", new Color(0.93f, 0.89f, 0.8f)));
        var flame = Unlit("M_Story_CandleFlame", new Color(5f, 2.6f, 0.6f)); Prim(PrimitiveType.Sphere, "Candle_Flame", room, W(14.72f, 1.38f, 13.4f), new Vector3(0.08f, 0.15f, 0.08f), Quaternion.identity, flame);
        Put(P(FCP + "FCP__Bottle_Type1_Color1.prefab"), "Table_Bottle", room, 13.3f, 13.5f, 0, 0.45f, true, false, 1.03f);
        for (int i = 0; i < 3; i++) Beam("Crayon", room, W(13.75f + i * 0.14f, 1.055f, 13.2f), W(13.95f + i * 0.14f, 1.055f, 13.33f), 0.05f, i == 0 ? Lit("M_Story_EmergencyRed", new Color(0.72f, 0.1f, 0.07f)) : (i == 1 ? Lit("M_Story_Brass", new Color(0.92f, 0.68f, 0.22f)) : Lit("M_Story_StoneBlue", new Color(0.38f, 0.5f, 0.62f))));
        Put(P(FCP + "FCP_Bedroll_Type1_Color1.prefab"), "Old_Bedroll", room, 10.7f, 12.4f, 4, 2.2f, false, false, Floor);
        Put(P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab"), "Room_Crate", room, 17.4f, 13.2f, -12, 1.1f, false, false, Floor);
        Put(P(FCP + "FCP_Barrel_Type1_Color1.prefab"), "Room_Barrel", room, 10.5f, 9.0f, 0, 1.1f, true, false, Floor);
        Box("Shelf", room, 11.4f, 1.95f, 13.92f, 1.8f, 0.09f, 0.34f, weather);
        for (int i = 0; i < 3; i++) Put(P(FCP + "FCP__Bottle_Type1_Color1.prefab"), "Shelf_Bottle", room, 10.85f + i * 0.5f, 13.9f, i * 40, 0.4f + i * 0.05f, true, false, 2.0f);
        for (int i = 0; i < 9; i++) Box("Hearth_Stone", room, 17.9f, 0.34f + (i / 3) * 0.34f, 10.2f + (i % 3) * 0.62f, 0.6f, 0.31f, 0.58f, stone, R(-4f, 4f));
        Box("Hearth_Mouth", room, 17.58f, 0.5f, 10.82f, 0.06f, 0.6f, 0.9f, M("M_Env_WoodDark"));
        Box("Old_Rug", room, 14f, Floor + 0.012f, 11.0f, 3.0f, 0.02f, 2.0f, Lit("M_Story_Burlap", new Color(0.66f, 0.52f, 0.32f)), 3);
        Point("Candle_Light", room, W(14.5f, 2.0f, 12.7f), new Color(1f, 0.68f, 0.36f), 7.5f, 9f);
        Point("Window_Fill_Light", room, W(13.0f, 2.4f, 9.3f), new Color(1f, 0.82f, 0.62f), 7f, 3.5f);

        Point("Porch_Soft_Fill", cab, W(13.2f, 3.4f, 2.6f), new Color(1f, 0.8f, 0.62f), 11f, 11f);

        // ---------- Beat 1 (opening): fresh boot prints coming up to the door ----------
        var b1 = Group("Beat1_Opening_FreshFootprints", story);
        var print = Lit("M_Story_Footprint", new Color(0.4f, 0.24f, 0.13f));
        var route = new[] { new Vector2(3.6f, 0.2f), new Vector2(7.4f, 1.0f), new Vector2(10.8f, 2.4f), new Vector2(13.2f, 3.6f), new Vector2(14.0f, 5.2f) }; int step = 0;
        for (int i = 0; i + 1 < route.Length; i++)
        {
            var walk = (route[i + 1] - route[i]).normalized; var across = new Vector2(-walk.y, walk.x); float yaw = Mathf.Atan2(walk.x, walk.y) * Mathf.Rad2Deg; float len = Vector2.Distance(route[i], route[i + 1]);
            for (float d = 0.2f; d < len; d += 0.72f, step++)
            {
                var q = route[i] + walk * d + across * (step % 2 == 0 ? 0.2f : -0.2f); var sole = q + walk * 0.1f; var heel = q - walk * 0.21f;
                Prim(PrimitiveType.Cylinder, "Boot_Sole", b1, W(sole.x, 0.062f, sole.y), new Vector3(0.22f, 0.004f, 0.32f), Quaternion.Euler(0, yaw, 0), print);
                Prim(PrimitiveType.Cylinder, "Boot_Heel", b1, W(heel.x, 0.062f, heel.y), new Vector3(0.17f, 0.004f, 0.17f), Quaternion.Euler(0, yaw, 0), print);
            }
        }

        // ---------- Beat 2 (arm raise): the key hanging from a hook on the porch post ----------
        var b2 = Group("Beat2_ArmRaise_HangingKey", story);
        var brass = Lit("M_Story_Brass", new Color(0.92f, 0.68f, 0.22f)); brass.SetFloat("_Smoothness", 0.55f); brass.SetFloat("_Metallic", 0.5f);
        Beam("Hook_Arm", b2, W(11.2f, 2.32f, 5.28f), W(11.2f, 2.32f, 4.98f), 0.08f, metal); Beam("Hook_Tip", b2, W(11.2f, 2.32f, 4.99f), W(11.2f, 2.46f, 4.96f), 0.07f, metal);
        var key = Group("Key_On_Hook", b2); float kz = 5.04f;
        Beam("Key_String", key, W(11.2f, 2.31f, kz), W(11.2f, 2.06f, kz), 0.03f, rope);
        for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6f, a2 = (k + 1) * Mathf.PI / 6f; Beam("Key_Ring", key, W(11.2f + Mathf.Cos(a) * 0.14f, 1.93f + Mathf.Sin(a) * 0.14f, kz), W(11.2f + Mathf.Cos(a2) * 0.14f, 1.93f + Mathf.Sin(a2) * 0.14f, kz), 0.06f, brass); }
        Beam("Key_Shaft", key, W(11.2f, 1.8f, kz), W(11.2f, 1.38f, kz), 0.075f, brass);
        Box("Key_Tooth_A", key, 11.29f, 1.42f, kz, 0.16f, 0.07f, 0.05f, brass); Box("Key_Tooth_B", key, 11.27f, 1.55f, kz, 0.12f, 0.06f, 0.05f, brass);

        key.localScale = Vector3.one * 0.82f; key.position += new Vector3(C.x + 11.2f, 2.31f, C.z + kz) * (1f - 0.82f);

        // ---------- Beat 3 (squat): scattered firewood in the yard ----------
        var b3 = Group("Beat3_Squat_ScatteredFirewood", story);
        var wood3 = new[] { new Vector2(8.4f, 3.8f), new Vector2(10.5f, 1.4f), new Vector2(18.0f, 3.0f), new Vector2(20.6f, 5.4f) };
        for (int i = 0; i < wood3.Length; i++)
        {
            var p = Pickup(b3, "Pickup_Firewood_" + (i + 1), wood3[i].x, Y, wood3[i].y, new Vector3(1.5f, 0.8f, 1.5f));
            for (int k = 0; k < 3; k++)
            {
                float a = R(0, 3.14f); var c = W(wood3[i].x + R(-0.35f, 0.35f), Y + 0.11f + (k == 2 ? 0.16f : 0f), wood3[i].y + R(-0.35f, 0.35f)); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R(0.34f, 0.46f);
                Log("Split_Log", p, c - d, c + d, R(0.2f, 0.26f), logA, woodL);
            }
        }
        var pile = Group("Wood_Pile", area);
        for (int i = 0; i < 9; i++) { int row = i < 4 ? 0 : (i < 7 ? 1 : 2); int col = i - (row == 0 ? 0 : (row == 1 ? 4 : 7)); float z = 9.2f + col * 0.4f + row * 0.2f; Log("Stacked_Log", pile, W(20.7f, 0.2f + row * 0.34f, z), W(22.1f, 0.2f + row * 0.34f, z), 0.38f, logA, woodL); }
        Solid("Wood_Pile_Collider", pile, 21.4f, 0.55f, 9.85f, 1.5f, 1.1f, 1.7f);
        var stump = Put(P(Dir + "Env_GP_SN_Stump_01.prefab"), "Chop_Stump", pile, 21.2f, 6.9f, 20, 1.0f, true, true);
        if (stump) Put(P(FCP + "FCP__WoodcuttingAxe_Type1_Color1.prefab"), "Axe", pile, 21.2f, 6.9f, 40, 1.1f, false, false, B(stump).max.y - 0.05f);

        // ---------- Beat 4 (side bend): the two windows and the stuck door ----------
        var b4 = Group("Beat4_SideBend_WindowsAndDoor", story);
        for (int w = 0; w < 2; w++)
        {
            float x = w == 0 ? 11.2f : 16.8f; var g = Group(w == 0 ? "Window_Left" : "Window_Right", b4); float z = Z0 - 0.16f;
            Box("Glass", g, x, 1.72f, Z0, 1.3f, 1.12f, 0.05f, glass);
            foreach (var sx in new[] { -0.7f, 0.7f }) Box("Frame_Side", g, x + sx, 1.72f, z, 0.14f, 1.34f, 0.2f, weatherL);
            foreach (var sy in new[] { -0.62f, 0.62f }) Box("Frame_Rail", g, x, 1.72f + sy, z, 1.54f, 0.14f, 0.24f, weatherL);
            Box("Mullion_V", g, x, 1.72f, z + 0.05f, 0.07f, 1.1f, 0.07f, weatherL); Box("Mullion_H", g, x, 1.72f, z + 0.05f, 1.28f, 0.07f, 0.07f, weatherL);
            if (w == 1) { Box("Nailed_Board", g, x, 1.9f, z - 0.12f, 1.7f, 0.2f, 0.07f, weather, 0, 16f); Box("Nailed_Board", g, x + 0.05f, 1.5f, z - 0.13f, 1.65f, 0.18f, 0.07f, weather, 0, -11f); }
            Box("Hanging_Shutter", g, x + (w == 0 ? -1.12f : 1.12f), w == 0 ? 1.6f : 1.72f, z - 0.05f, 0.7f, 1.2f, 0.09f, weather, 0, w == 0 ? 14f : 0f);
        }
        var closed = Group("Door_Closed_Stuck", b4);
        for (int i = 0; i < 4; i++) Box("Door_Board", closed, 13.45f + i * 0.37f, 1.37f - (i == 3 ? 0.03f : 0f), Z0 - 0.08f, 0.355f, 2.4f, 0.12f, i % 2 == 0 ? wood : weather, 0, 1.2f);
        Box("Door_Brace", closed, 14f, 1.4f, Z0 - 0.17f, 0.16f, 2.3f, 0.06f, woodD, 0, -34f);
        foreach (var y in new[] { 0.55f, 2.15f }) Box("Door_Band", closed, 14f, y, Z0 - 0.17f, 1.45f, 0.17f, 0.07f, woodD, 0, 1.2f);
        Beam("Door_Handle", closed, W(14.5f, 1.12f, Z0 - 0.25f), W(14.5f, 1.45f, Z0 - 0.25f), 0.08f, metal);
        Box("Wedged_Plank", closed, 13.85f, 0.55f, Z0 - 0.34f, 2.1f, 0.2f, 0.12f, weatherL, 4, 21f);
        Solid("Door_Collider", closed, 14f, 1.4f, Z0, 1.5f, 2.5f, 0.3f);
        var openDoor = Group("Door_Open", b4); var hinge = new Vector3(13.3f, 0, Z0 + 0.1f); var swing = Quaternion.Euler(0, -96f, 0);
        for (int i = 0; i < 4; i++) { var local = new Vector3(0.18f + i * 0.37f, 1.37f, 0f); var p = hinge + swing * new Vector3(local.x, 0, 0) + Vector3.up * local.y; Prim(PrimitiveType.Cube, "Door_Board", openDoor, W(p.x, p.y, p.z), new Vector3(0.355f, 2.4f, 0.12f), swing, i % 2 == 0 ? wood : weather); }
        openDoor.gameObject.SetActive(false);

        // ---------- Beat 5 (leg raise): broken boards across the way up to the porch ----------
        var b5 = Group("Beat5_LegRaise_BrokenBoards", story);
        var boards = new[] { new Vector4(13.4f, 3.7f, 8f, 2.2f), new Vector4(14.9f, 4.2f, -17f, 1.7f), new Vector4(13.0f, 4.7f, -6f, 1.5f), new Vector4(14.3f, 5.05f, 23f, 1.9f), new Vector4(15.6f, 3.2f, 41f, 1.1f), new Vector4(12.5f, 3.0f, -52f, 1.0f) };
        for (int i = 0; i < boards.Length; i++)
        {
            var v = boards[i]; Box("Broken_Board_" + (i + 1), b5, v.x, 0.12f + (i % 3) * 0.035f, v.y, v.w, 0.09f, 0.34f, i % 2 == 0 ? weather : weatherL, v.z, R(-4f, 4f));
            var dir = Quaternion.Euler(0, v.z, 0) * Vector3.right;
            for (int k = 0; k < 2; k++) { var c = W(v.x, 0.13f + (i % 3) * 0.035f, v.y) + dir * (v.w * 0.5f + 0.1f) + Vector3.forward * (k * 0.16f - 0.08f); Prim(PrimitiveType.Cube, "Splinter", b5, c, new Vector3(0.34f, 0.07f, 0.07f), Quaternion.Euler(0, v.z + (k * 22f - 11f), 0), weatherL); }
        }
        // the gap left in the porch
        Box("Snapped_Porch_Board", b5, 15.28f, 0.14f, 5.95f, 0.5f, 0.09f, 1.1f, weatherL, 14, 11f);

        // ---------- Beat 6 (jumping jacks): the outdoor lantern ----------
        var b6 = Group("Beat6_JumpingJacks_OutdoorLantern", story);
        var lamp = Group("Outdoor_Lantern", b6); float lx = 19.3f, lz = 3.9f; lamp.position = W(lx, 0, lz);
        Beam("Post", lamp, W(lx, 0, lz), W(lx, 2.75f, lz), 0.26f, weather); Beam("Arm", lamp, W(lx, 2.62f, lz), W(lx - 0.8f, 2.62f, lz), 0.14f, weather);
        var body = Put(P(FCP + "FCP_Lantern_Type1_Color1.prefab"), "Lantern_Body", lamp, lx - 0.75f, lz, 0, 0.95f, true, false, 1.55f);
        Solid("Post_Collider", lamp, lx, 1.3f, lz, 0.3f, 2.7f, 0.3f);
        var lit = Group("Lantern_Lit", lamp); var glow = Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f));
        var centre = body ? B(body).center + Vector3.down * 0.08f : W(lx - 0.75f, 1.95f, lz);
        Prim(PrimitiveType.Sphere, "Glow", lit, centre, new Vector3(0.36f, 0.46f, 0.36f), Quaternion.identity, glow);
        var halo = M("Environment/M_Story_Halo"); Halo(lit, centre, 2.8f, halo);
        Point("Lantern_Light", lit, centre + new Vector3(-0.2f, 0.3f, -0.3f), new Color(1f, 0.7f, 0.3f), 10f, 22f);
        lit.gameObject.SetActive(false);

        // ---------- Beat 7 (closing frame): the drawing of a dog pinned above the table ----------
        var b7 = Group("Beat7_Closing_DogDrawing", story);
        var art = Group("Dog_Drawing", b7); float az = Z1 - 0.24f;
        var drawing = Unlit("M_Story_DogDrawing", new Color(0.9f, 0.86f, 0.8f), AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_Story_DogDrawing.png"));
        Box("Backing", art, 14f, 1.98f, az + 0.015f, 1.14f, 1.34f, 0.02f, woodL, 0, -2.5f);
        var quad = Prim(PrimitiveType.Quad, "Drawing", art, W(14f, 1.98f, az), new Vector3(1.08f, 1.28f, 1f), Quaternion.Euler(0, 0, -2.5f), drawing); quad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        foreach (var v in new[] { new Vector2(-0.47f, 0.6f), new Vector2(0.52f, 0.55f) }) Prim(PrimitiveType.Sphere, "Pin", art, W(14f + v.x, 1.98f + v.y, az - 0.02f), Vector3.one * 0.07f, Quaternion.identity, brass);

        // ---------- an abandoned yard: trees all round, weeds against the walls ----------
        var frame = Group("Framing_Trees", area); int ti = 0;
        foreach (var v in new[] { new Vector2(10.5f, 19.8f), new Vector2(16.5f, 21.2f), new Vector2(22.8f, 17.6f), new Vector2(26.5f, 10.5f), new Vector2(25.8f, 2.0f), new Vector2(5.8f, 19.5f), new Vector2(21.0f, 24.5f), new Vector2(4.0f, 24.0f), new Vector2(28.0f, 17.0f) })
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(trees[ti % trees.Length], frame); go.name = "Cabin_Tree_" + ti++;
            go.transform.position = W(v.x, G(v.x, v.y), v.y); go.transform.rotation = Quaternion.Euler(0, R(0, 360), 0); go.transform.localScale = Vector3.one * R(1.35f, 1.75f);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false; var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.4f; cap.height = 3f; cap.center = new Vector3(0, 1.5f, 0);
        }
        var weeds = Group("Overgrowth", area);
        for (float x = X0 - 0.4f; x <= X1 + 1.4f; x += 0.75f)
            foreach (var z in new[] { Z0 - 0.55f, Z1 + 0.55f })
            {
                if (z < Z0 && x > 9.9f && x < 18.2f) continue;      // the porch
                Put(rng.NextDouble() < 0.2 ? fern : (rng.NextDouble() < 0.5 ? tall : tuft), "Wall_Weed", weeds, x + R(-0.25f, 0.25f), z + R(-0.15f, 0.15f), R(0, 360), R(0.8f, 1.6f), false, false, G(x, z), 0.05f);
            }
        for (float z = Z0; z <= Z1; z += 0.8f) { Put(tall, "Wall_Weed", weeds, X0 - 0.6f, z, R(0, 360), R(0.9f, 1.5f), false, false, G(X0 - 0.6f, z), 0.05f); if (z < 9.6f || z > 12.6f) Put(tuft, "Wall_Weed", weeds, X1 + 0.7f, z, R(0, 360), R(0.8f, 1.3f), false, false, 0.0f, 0.05f); }
        // creeper climbing the west corner
        for (int i = 0; i < 70; i++) { float h = R(0.2f, 3.1f); Prim(PrimitiveType.Sphere, "Creeper_Leaf", weeds, W(X0 - 0.2f + R(-0.12f, 0.2f + (3.2f - h) * 0.22f), h, Z0 - R(0.22f, 0.3f)), new Vector3(R(0.14f, 0.26f), R(0.1f, 0.18f), 0.07f), Quaternion.Euler(0, 0, R(-60f, 60f)), moss); }
        for (int i = 0; i < 150; i++)
        {
            float a = R(0, 6.283f), d = R(0.98f, 1.3f); float x = pad.x + Mathf.Cos(a) * padR.x * d, z = pad.y + Mathf.Sin(a) * padR.y * d;
            if (TrailDist(x, z) < 2.0f || (x > X0 - 0.5f && x < X1 + 1.5f && z > 5.0f)) continue;
            Put(i % 8 == 0 ? flowers : (i % 13 == 0 ? bushes[i % 3] : (i % 4 == 0 ? tall : tuft)), "Yard_Plant", weeds, x, z, R(0, 360), R(0.7f, 1.5f), false, false, G(x, z), 0.04f);
        }
        for (int i = 0; i < 22; i++) { float x = pad.x + R(-8f, 8f), z = pad.y + R(-3.6f, 1.8f); if (TrailDist(x, z) < 1.8f || (x > 12f && x < 16.2f && z > 2.4f)) continue; Put(rocks[rng.Next(5)], "Pebble", weeds, x, z, R(0, 360), R(0.14f, 0.3f), false, false, Y, 0.03f); }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_Opening", 3.0f, 0.07f, -0.8f, 14f, 8f);
        Anchor(spots, "Spot_Beat2_ReachKey", 11.2f, 0.07f, 3.9f, 11.2f, 5.4f);
        Anchor(spots, "Spot_Beat3_CollectFirewood", 8.8f, 0.07f, 2.2f, 8.4f, 3.8f);
        Anchor(spots, "Spot_Beat4_StuckDoor", 14f, Floor + 0.01f, 6.4f, 14f, 8f);
        Anchor(spots, "Spot_Beat4_Window_Left", 12.2f, Floor + 0.01f, 6.4f, 11.2f, 8f);
        Anchor(spots, "Spot_Beat4_Window_Right", 16.2f, Floor + 0.01f, 6.4f, 16.8f, 8f);
        Anchor(spots, "Spot_Beat5_BoardsStart", 14f, 0.07f, 1.8f, 14f, 6f);
        Anchor(spots, "Spot_Beat5_BoardsEnd", 14f, Floor + 0.01f, 6.1f, 14f, 8f);
        Anchor(spots, "Spot_Beat6_JumpingJacks", 17.2f, 0.07f, 2.0f, 19f, 3.9f);
        Anchor(spots, "Spot_Beat7_SeeDrawing", 14f, Floor + 0.01f, 11.2f, 14f, 14f);
        StoryCam(cams, "Cam_D07_Opening", W(-0.5f, 5.4f, -8.5f), W(13.8f, 2.2f, 9.0f), 45f);
        StoryCam(cams, "Cam_D07_Key", W(8.4f, 2.9f, 1.4f), W(11.6f, 1.8f, 5.6f), 40f);
        StoryCam(cams, "Cam_D07_Door", W(14.2f, 3.2f, -1.2f), W(14.0f, 1.4f, 7.8f), 48f);
        StoryCam(cams, "Cam_D07_Yard", W(22.5f, 5.4f, -5.5f), W(15.0f, 1.0f, 5.2f), 48f);
        StoryCam(cams, "Cam_D07_Closing", W(13.6f, 2.35f, 8.7f), W(14.1f, 1.65f, 14.2f), 50f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day7 built; cleared=" + cleared + " areaObjects=" + area.GetComponentsInChildren<Transform>().Length + " boots=" + step;
    }
}
#endif
