#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 5 "The Forest Watchtower", laid out to the storyboard. The greybox tower keeps its walk
// colliders and gets a weathered timber look; a distant village with chimney smoke is visible from the platform.
// No gameplay scripts: later gameplay finds the props under Day_05_Watchtower/Story_Beats and switches the inactive
// "after" states on. Re-runnable (rebuilds "Watchtower_Area", "Distant_Village", "Story_Beats" and "Story_Cameras").
public static class EnvArtDay05
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const float Deck = 14.6f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;
    public static readonly Vector3 Village = new Vector3(143f, 0f, 170f);   // world position, in the village chapter beyond the forest

    // trail over the summit, local to the day centre
    static readonly Vector2[] Trail = { new Vector2(9.3f, -28.4f), new Vector2(6.5f, -22), new Vector2(3.7f, -15.6f), new Vector2(0, -9.5f), new Vector2(-4, -3.5f), new Vector2(-4, -0.6f), new Vector2(4, 10.6f), new Vector2(11, 18), new Vector2(18.4f, 25.4f) };

    static GameObject P(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g == null) Debug.LogWarning("Missing " + path); return g; }
    static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); }
    static Vector3 W(float x, float y, float z) { return new Vector3(C.x + x, y, C.z + z); }
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    static float GroundW(float x, float z) { float best = 0; foreach (var h in Physics.RaycastAll(new Vector3(x, 400, z), Vector3.down, 800)) if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y); return best; }
    static float G(float x, float z) { return GroundW(C.x + x, C.z + z); }
    static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = new Bounds(g.transform.position, Vector3.zero); if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); } return b; }
    static float SegDist(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); return Vector2.Distance(p, a + d * t); }
    static float TrailDist(float x, float z) { float best = 999; for (int i = 0; i + 1 < Trail.Length; i++) best = Mathf.Min(best, SegDist(new Vector2(x, z), Trail[i], Trail[i + 1])); return best; }
    static Transform Group(string n, Transform p) { var g = new GameObject(n).transform; g.SetParent(p, false); return g; }

    // places a prefab so that its bounds are centred on (x,z), stand on height y and measure "size" (width, or height)
    static GameObject Put(GameObject pf, string name, Transform parent, float x, float z, float yaw, float size, float y, bool byHeight = false, bool collide = false, float sink = 0)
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
    static GameObject Box(string n, Transform p, float x, float y, float z, float sx, float sy, float sz, Material m, float yaw = 0, bool collide = false)
    { return Prim(PrimitiveType.Cube, n, p, W(x, y, z), new Vector3(sx, sy, sz), Quaternion.Euler(0, yaw, 0), m, collide); }
    static void Beam(string n, Transform p, Vector3 a, Vector3 b, float dia, Material m)
    { var d = b - a; Prim(PrimitiveType.Cylinder, n, p, (a + b) * 0.5f, new Vector3(dia, d.magnitude * 0.5f, dia), Quaternion.FromToRotation(Vector3.up, d.normalized), m); }
    static void Plank(string n, Transform p, Vector3 a, Vector3 b, float w, float h, Material m)
    { var d = b - a; Prim(PrimitiveType.Cube, n, p, (a + b) * 0.5f, new Vector3(w, h, d.magnitude), Quaternion.LookRotation(d.normalized), m); }
    static Material Mat(string path, string shader, Color color, Texture2D map = null)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color); if (map != null) m.SetTexture("_BaseMap", map); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(m); return m;
    }
    static void Transparent(Material m, BlendMode destination)
    {
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", destination == BlendMode.One ? 2f : 0f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)destination); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; EditorUtility.SetDirty(m);
    }
    static void Anchor(Transform p, string name, float x, float y, float z, float lookX, float lookZ)
    { var t = Group(name, p); t.position = W(x, y, z); var d = new Vector3(lookX - x, 0, lookZ - z); if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized); }
    static void StoryCam(Transform p, string name, Vector3 pos, Vector3 look, float fov, float far = 600f)
    {
        var go = Group(name, p).gameObject; go.transform.position = pos; go.transform.LookAt(look);
        var c = go.AddComponent<Camera>(); c.fieldOfView = fov; c.farClipPlane = far; c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Camera.main ? Camera.main.backgroundColor : new Color(0.62f, 0.46f, 0.42f);
        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true;
        go.SetActive(false);
    }

    static Mesh SaveMesh(string name, List<Vector3> v, List<int> t)
    {
        string path = "Assets/_Project/Art/Meshes/" + name + ".asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool fresh = m == null; if (fresh) m = new Mesh(); else m.Clear();
        m.name = name; m.SetVertices(v); m.SetTriangles(t, 0); var uv = new Vector2[v.Count]; m.uv = uv; m.RecalculateNormals(); m.RecalculateBounds();
        if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); return m;
    }
    // low-poly shingled pyramid roof: unit base (1 x 1), unit height, in overlapping tiers
    static Mesh Roof()
    {
        var v = new List<Vector3>(); var t = new List<int>();
        System.Action<Vector3, Vector3, Vector3> tri = (a, b, c) => { for (int i = 0; i < 3; i++) t.Add(v.Count + i); v.Add(a); v.Add(b); v.Add(c); };
        const int tiers = 5;
        for (int k = 0; k < tiers; k++)
        {
            float y0 = (float)k / tiers, y1 = (float)(k + 1) / tiers + 0.05f; float r0 = 0.5f * (1f - y0) + 0.025f, r1 = Mathf.Max(0.0f, 0.5f * (1f - y1));
            var lo = new[] { new Vector3(-r0, y0, -r0), new Vector3(-r0, y0, r0), new Vector3(r0, y0, r0), new Vector3(r0, y0, -r0) };
            var hi = new[] { new Vector3(-r1, y1, -r1), new Vector3(-r1, y1, r1), new Vector3(r1, y1, r1), new Vector3(r1, y1, -r1) };
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; tri(lo[i], hi[j], hi[i]); tri(lo[i], lo[j], hi[j]); }
            tri(lo[0], lo[3], lo[2]); tri(lo[0], lo[2], lo[1]);
        }
        return SaveMesh("Story_ShingleRoof", v, t);
    }
    static GameObject MeshObj(string n, Transform p, Mesh mesh, Vector3 pos, Vector3 scale, Quaternion rot, Material m)
    {
        var g = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = scale;
        g.GetComponent<MeshFilter>().sharedMesh = mesh; g.GetComponent<Renderer>().sharedMaterial = m; return g;
    }
    // a round dirt patch that follows the slope (drawn by the path shader's round-joint mode, which expects radius 0.5)
    static void Drape(string name, Transform p, Vector3 centre, float diameter, Material m, float lift)
    {
        const int rings = 14, sides = 56; var v = new List<Vector3>(); var t = new List<int>(); float cy = GroundW(centre.x, centre.z);
        for (int r = 0; r <= rings; r++)
            for (int s = 0; s < sides; s++)
            {
                float rad = 0.5f * r / rings, a = s * Mathf.PI * 2f / sides; float lx = Mathf.Cos(a) * rad, lz = Mathf.Sin(a) * rad;
                v.Add(new Vector3(lx, GroundW(centre.x + lx * diameter, centre.z + lz * diameter) - cy + lift, lz));
            }
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < sides; s++) { int a = r * sides + s, b = r * sides + (s + 1) % sides, c = a + sides, d = b + sides; t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(d); t.Add(c); }
        var g = MeshObj(name, p, SaveMesh("Story_" + name, v, t), new Vector3(centre.x, cy, centre.z), new Vector3(diameter, 1f, diameter), Quaternion.identity, m);
        g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }
    static void Ladder(Transform p, Vector3 foot, Vector3 head, Material rail, Material rung)
    {
        var side = Vector3.forward * 0.42f; Plank("Ladder_Rail_A", p, foot - side, head - side, 0.12f, 0.14f, rail); Plank("Ladder_Rail_B", p, foot + side, head + side, 0.12f, 0.14f, rail);
        int n = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(foot, head) / 0.42f));
        for (int i = 0; i < n; i++) { var c = Vector3.Lerp(foot, head, (i + 0.5f) / n); Beam("Rung_" + i, p, c - side, c + side, 0.09f, rung); }
    }
    static Transform Supply(Transform p, int n, float x, float z)
    {
        var g = Group("Pickup_Supply_" + n, p); g.position = W(x, G(x, z), z);
        var col = g.gameObject.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = new Vector3(0, 0.45f, 0); col.size = new Vector3(1.5f, 0.9f, 1.5f); return g;
    }

    [MenuItem("Tools/Environment Art/Detail Day 5 Watchtower")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay05_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_05_Watchtower").transform; var tower = day.Find("Watchtower"); var stairs = day.Find("Watchtower_Stairs");
        var wp = GameObject.Find("WP_Day_05_Watchtower"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(505);
        foreach (var n in new[] { "Watchtower_Area", "Distant_Village", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
            if (t.name == "PlayArea_Clearing") foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;
        // the greybox day posts of every day show up in the long view from the tower (renderers only; objects stay)
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.name.StartsWith("DayMarker_") || r.name == "DayLabel") r.enabled = false;
        var area = Group("Watchtower_Area", day); var village = Group("Distant_Village", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var rope = M("M_Env_PathLight");
        var old = Mat(Mats + "Environment/M_Story_WeatheredWood.mat", "Universal Render Pipeline/Lit", new Color(0.44f, 0.33f, 0.24f));
        var oldL = Mat(Mats + "Environment/M_Story_WeatheredWoodLight.mat", "Universal Render Pipeline/Lit", new Color(0.58f, 0.47f, 0.34f));
        var roofM = Mat(Mats + "Environment/M_Story_Shingle.mat", "Universal Render Pipeline/Lit", new Color(0.34f, 0.2f, 0.15f));
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab");

        // ---------- clear the tower yard, the camera sight lines and the village site ----------
        var yard = new Vector2(4.8f, -5.0f); const float yardR = 6.8f;      // stops at the trail edge
        var focus = new[] { new Vector2(2, -4), new Vector2(3, -9), new Vector2(8, -14), new Vector2(8, -19), new Vector2(8, -4) };
        var iso = new Vector2(-0.7071f, -0.7071f); var vlocal = new Vector2(Village.x - C.x, Village.z - C.z); var toTower = -(vlocal - new Vector2(8, -4)).normalized;
        var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); bool tree = t.name.StartsWith("Env_GPTree"); bool cut = false;
            var dv = q - vlocal; float al = Vector2.Dot(dv, toTower);
            if (dv.magnitude < 30f || (tree && al > 0 && al < 55f && Mathf.Abs(dv.x * toTower.y - dv.y * toTower.x) < 26f)) cut = true;
            if (Mathf.Abs(q.x) < 40 && Mathf.Abs(q.y) < 45)
            {
                if (Vector2.Distance(q, yard) < yardR + (tree ? 5.5f : -0.3f)) cut = true;
                if (q.x > 3f && q.x < 13.5f && q.y > -20f && q.y < 4.5f) cut = true;                         // tower footprint and stairs
                if (tree)
                {
                    foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float side = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 17f && side < 4.6f) cut = true; }
                    if (SegDist(q, new Vector2(-9, -23), new Vector2(7, -6)) < 5.5f) cut = true;              // opening view
                }
            }
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // round trail joints on the descent to Day 6 lean with their neighbouring segments (visual only)
        var down = GameObject.Find("Environment/Ground/Paths/Path_D05_to_D06");
        if (down)
            foreach (Transform j in down.transform)
            {
                if (!j.name.StartsWith("Joint_")) continue; int n; if (!int.TryParse(j.name.Substring(6), out n)) continue;
                var up = Vector3.zero; foreach (var sn in new[] { "Seg_" + (n - 1).ToString("00"), "Seg_" + n.ToString("00") }) { var sg = down.transform.Find(sn); if (sg) up += sg.up; }
                if (up.sqrMagnitude > 0.5f) j.rotation = Quaternion.FromToRotation(Vector3.up, up.normalized);
            }

        // red blocking barriers seen from the tower get the timber look (colliders stay)
        var blocked = GameObject.Find("Navigation/BlockedAreas");
        if (blocked) foreach (var r in blocked.GetComponentsInChildren<Renderer>())
            if (Vector3.Distance(r.bounds.center, C) < 120f && r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked")) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;

        // ---------- ground: dirt yard around the tower entrance ----------
        var land = M("Greybox/GB_Landing_Dirt");
        Drape("Tower_Yard", area, W(yard.x, 0, yard.y), yardR * 2f, land, 0.045f);

        // ---------- weathered timber look over the greybox tower (colliders stay) ----------
        foreach (Transform c in tower)
        {
            var r = c.GetComponent<Renderer>(); if (r == null || c.name == "Platform_Lantern") continue;
            if (c.name == "Platform_Deck" || c.name == "Viewpoint_Extension") r.sharedMaterial = woodD;
            else r.enabled = false;
        }
        var marker = tower.Find("Viewpoint_Marker_Yellow"); if (marker) { var mc = marker.GetComponent<Collider>(); if (mc) mc.enabled = false; }   // hidden marker must not block the platform
        var timber = Group("Tower_Timber", area);
        foreach (var x in new[] { 5f, 11f }) foreach (var z in new[] { -7f, -1f })
        {
            float g = G(x, z) - 0.1f; Beam("Log_Leg", timber, W(x, g, z), W(x, Deck - 0.3f, z), 0.72f, old);
            Put(rocks[rng.Next(5)], "Leg_Footing", timber, x, z, R(0, 360), 1.3f, g, false, false, 0.15f);
        }
        foreach (var y in new[] { 9.6f, 12.6f })
        {
            Plank("Brace_N", timber, W(5, y, -1), W(11, y, -1), 0.22f, 0.26f, woodD); Plank("Brace_S", timber, W(5, y, -7), W(11, y, -7), 0.22f, 0.26f, woodD);
            Plank("Brace_E", timber, W(11, y, -7), W(11, y, -1), 0.22f, 0.26f, woodD); Plank("Brace_W", timber, W(5, y, -7), W(5, y, -1), 0.22f, 0.26f, woodD);
        }
        foreach (var span in new[] { new Vector2(7.3f, 9.5f), new Vector2(9.8f, 12.4f) })
        {
            Plank("Cross_N1", timber, W(5, span.x, -0.92f), W(11, span.y, -0.92f), 0.14f, 0.18f, oldL); Plank("Cross_N2", timber, W(11, span.x, -1.08f), W(5, span.y, -1.08f), 0.14f, 0.18f, oldL);
            Plank("Cross_E1", timber, W(11.08f, span.x, -7), W(11.08f, span.y, -1), 0.14f, 0.18f, oldL); Plank("Cross_E2", timber, W(10.92f, span.x, -1), W(10.92f, span.y, -7), 0.14f, 0.18f, oldL);
            Plank("Cross_W1", timber, W(4.92f, span.x, -7), W(4.92f, span.y, -1), 0.14f, 0.18f, oldL); Plank("Cross_W2", timber, W(5.08f, span.x, -1), W(5.08f, span.y, -7), 0.14f, 0.18f, oldL);
        }
        foreach (var z in new[] { -8.0f, 0.0f }) Box("Deck_Trim", timber, 8, Deck - 0.22f, z, 8.3f, 0.34f, 0.18f, old);
        foreach (var x in new[] { 4.0f, 12.0f }) Box("Deck_Trim", timber, x, Deck - 0.22f, -4, 0.18f, 0.34f, 8.3f, old);
        for (int i = 0; i < 12; i++) Box("Deck_Board", timber, 4.37f + i * 0.66f, Deck + 0.012f, -4f + R(-0.04f, 0.04f), 0.6f, 0.025f, 7.8f, rng.NextDouble() < 0.5 ? old : oldL);
        for (int i = 0; i < 6; i++) Box("Extension_Board", timber, 6.35f + i * 0.66f, Deck + 0.012f, 1.5f + R(-0.04f, 0.04f), 0.6f, 0.025f, 2.95f, rng.NextDouble() < 0.5 ? old : oldL);
        foreach (var x in new[] { 4.2f, 11.8f }) foreach (var z in new[] { -7.8f, -0.2f }) Beam("Roof_Log_Post", timber, W(x, Deck, z), W(x, 17.85f, z), 0.34f, old);
        MeshObj("Shingle_Roof", timber, Roof(), W(8, 17.7f, -4), new Vector3(10.4f, 2.7f, 10.4f), Quaternion.identity, roofM);
        foreach (var z in new[] { -8.55f, 0.55f }) Box("Eave", timber, 8, 17.72f, z, 10.1f, 0.22f, 0.16f, woodD);
        foreach (var x in new[] { 3.45f, 12.55f }) Box("Eave", timber, x, 17.72f, -4, 0.16f, 0.22f, 10.1f, woodD);

        // extension rails (new, with colliders so the viewpoint is safe to stand on)
        foreach (var x in new[] { 6.05f, 9.95f })
        {
            Box("Extension_Rail", timber, x, Deck + 0.9f, 1.5f, 0.14f, 0.16f, 3.0f, wood, 0, true);
            foreach (var z in new[] { 0.15f, 1.5f, 2.9f }) Beam("Extension_Post", timber, W(x, Deck, z), W(x, Deck + 0.98f, z), 0.16f, old);
        }
        Box("Extension_Rail_End", timber, 8f, Deck + 0.9f, 2.95f, 4.0f, 0.16f, 0.14f, wood, 0, true);
        foreach (var x in new[] { 7.35f, 8.65f }) Beam("Extension_Post", timber, W(x, Deck, 2.95f), W(x, Deck + 0.98f, 2.95f), 0.16f, old);

        // stairs: open timber treads, stringers and hand rails over the (hidden) greybox step blocks
        var sw = Group("Tower_Steps", area); var tops = new List<Vector3>();
        foreach (Transform s in stairs)
        {
            var r = s.GetComponent<Renderer>(); if (r == null) continue; var b = s.GetComponent<Collider>().bounds; r.enabled = false;
            var top = new Vector3(b.center.x, b.max.y, b.center.z); tops.Add(top);
            Prim(PrimitiveType.Cube, "Tread_" + tops.Count, sw, top + Vector3.down * 0.07f, new Vector3(2.55f, 0.14f, 0.68f), Quaternion.Euler(0, R(-1.5f, 1.5f), 0), tops.Count % 3 == 0 ? oldL : old);
        }
        var first = tops[0]; var last = tops[tops.Count - 1];
        // each greybox step rises more than the player can step up (the first one from the ground too): an invisible ramp
        // through the step tops, from the ground to the deck, makes the climb walkable
        float slope = (last.y - first.y) / (last.z - first.z), foot = G(8f, -18.1f) - 0.05f;
        var low = new Vector3(first.x, foot, first.z - (first.y - foot) / slope); var high = new Vector3(first.x, W(0, Deck, 0).y, first.z + (Deck - first.y) / slope);
        var ramp = Group("Stair_Walk_Ramp", sw); var dir = (high - low).normalized; ramp.rotation = Quaternion.LookRotation(dir); ramp.position = (low + high) * 0.5f - ramp.up * 0.1f;
        ramp.gameObject.AddComponent<BoxCollider>().size = new Vector3(2.4f, 0.2f, Vector3.Distance(low, high));
        foreach (var sx in new[] { -1.24f, 1.24f })
        {
            var off = new Vector3(sx, 0, 0);
            Plank("Stringer", sw, first + off + new Vector3(0, -0.45f, -0.35f), last + off + new Vector3(0, -0.45f, 0.35f), 0.18f, 0.42f, woodD);
            Plank("Hand_Rail", sw, first + off + new Vector3(0, 1.05f, -0.2f), last + off + new Vector3(0, 1.05f, 0.35f), 0.13f, 0.15f, wood);
            for (int i = 0; i < tops.Count; i += 3) Beam("Rail_Post", sw, tops[i] + off + Vector3.down * 0.3f, tops[i] + off + Vector3.up * 1.1f, 0.15f, old);
            foreach (int i in new[] { 4, 9, 14 }) { var t = tops[i] + off; Beam("Stair_Support", sw, new Vector3(t.x, GroundW(t.x, t.z) - 0.1f, t.z), t + Vector3.down * 0.45f, 0.28f, old); }
        }

        // ---------- Beat 2 (arm raise): pull-down ladder on the trail side ----------
        var b2 = Group("Beat2_ArmRaise_PullDownLadder", story); float lg = G(2.4f, -4f);
        var raised = Group("Ladder_Raised", b2);
        Ladder(raised, W(3.78f, lg + 4.3f, -4f), W(3.78f, Deck + 0.6f, -4f), old, wood);
        Beam("Pull_Rope", raised, W(3.74f, lg + 4.35f, -4f), W(3.3f, lg + 2.35f, -4f), 0.08f, rope);
        for (int k = 0; k < 10; k++) { float a = k * Mathf.PI * 0.2f, a2 = (k + 1) * Mathf.PI * 0.2f; Beam("Pull_Ring", raised, W(3.3f, lg + 2.08f + Mathf.Sin(a) * 0.27f, -4f + Mathf.Cos(a) * 0.27f), W(3.3f, lg + 2.08f + Mathf.Sin(a2) * 0.27f, -4f + Mathf.Cos(a2) * 0.27f), 0.1f, rope); }
        var lowered = Group("Ladder_Lowered", b2); Ladder(lowered, W(2.35f, lg + 0.03f, -4f), W(3.8f, Deck + 0.6f, -4f), old, wood); lowered.gameObject.SetActive(false);

        // ---------- Beat 3 (squat): old supplies left near the entrance ----------
        var b3 = Group("Beat3_Squat_OldSupplies", story);
        var s1 = Supply(b3, 1, 1.7f, -7.4f); float y1 = G(1.7f, -7.4f);
        for (int i = 0; i < 4; i++) for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6f, a2 = (k + 1) * Mathf.PI / 6f, rad = 0.46f - i * 0.045f; Beam("Rope_Coil", s1, W(1.7f + Mathf.Cos(a) * rad, y1 + 0.1f + i * 0.08f, -7.4f + Mathf.Sin(a) * rad), W(1.7f + Mathf.Cos(a2) * rad, y1 + 0.1f + i * 0.08f, -7.4f + Mathf.Sin(a2) * rad), 0.1f, rope); }
        var s2 = Supply(b3, 2, 3.5f, -6.2f); var sack = Put(P(FCP + "FCP_SeedBag_Type1_Color1.prefab"), "Supply_Sack", s2, 3.5f, -6.2f, 35, 1.0f, G(3.5f, -6.2f) + 0.04f, true);
        var burlap = Mat(Mats + "Environment/M_Story_Burlap.mat", "Universal Render Pipeline/Lit", new Color(0.66f, 0.52f, 0.32f));
        if (sack) foreach (var r in sack.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = burlap; r.sharedMaterials = ms; }
        var s3 = Supply(b3, 3, 2.9f, -9.4f); Put(P(FCP + "FCP__Bottle_Type1_Color1.prefab"), "Supply_Bottle_A", s3, 2.7f, -9.3f, 0, 0.9f, G(2.7f, -9.3f) + 0.04f, true); Put(P(FCP + "FCP__Bottle_Type1_Color1.prefab"), "Supply_Bottle_B", s3, 3.15f, -9.55f, 80, 0.75f, G(3.15f, -9.55f) + 0.04f, true);
        var s4 = Supply(b3, 4, 4.9f, -8.9f); Put(P(FCP + "FCP_Lantern_Type1_Color1.prefab"), "Supply_Old_Lantern", s4, 4.9f, -8.9f, 20, 1.05f, G(4.9f, -8.9f) + 0.04f, true);
        var kit = Group("Supply_Cache", b3); var crate = P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab");
        Put(crate, "Supply_Crate", kit, 4.2f, -1.3f, 14, 1.35f, G(4.2f, -1.3f), false, true, 0.05f);
        Put(P(FCP + "FCP_Barrel_Type1_Color1.prefab"), "Old_Barrel", kit, 9.8f, -2.4f, 0, 1.3f, G(9.8f, -2.4f), true, true, 0.05f);
        Put(crate, "Old_Crate_Under_Tower", kit, 7.2f, -2.6f, -28, 1.5f, G(7.2f, -2.6f), false, true, 0.08f);
        Put(P(FCP + "FCP_BundleOfWood_Type1_Color1.prefab"), "Old_Firewood", kit, 9.4f, -5.4f, 60, 1.4f, G(9.4f, -5.4f), false, true, 0.05f);
        for (int i = 0; i < 4; i++) Box("Fallen_Board", kit, 6.6f + R(-0.8f, 1.6f), G(7.2f, -5.2f) + 0.1f + i * 0.015f, -5.2f + R(-1f, 1f), 1.7f, 0.1f, 0.34f, i % 2 == 0 ? old : oldL, R(0, 180));

        // ---------- Beat 4 (side bend): viewing windows around the platform ----------
        var b4 = Group("Beat4_SideBend_ViewingWindows", story);
        System.Action<string, Vector3, Vector3, bool> window = (name, a, b, solid) =>
        {
            var g = Group(name, b4); var d = b - a; float len = d.magnitude; var mid = (a + b) * 0.5f; var rot = Quaternion.LookRotation(d.normalized);
            int boards = Mathf.Max(2, Mathf.RoundToInt(len / 0.55f));
            for (int i = 0; i < boards; i++) { var c = a + d * ((i + 0.5f) / boards); Prim(PrimitiveType.Cube, "Wall_Board", g, c + Vector3.up * (0.43f + R(-0.015f, 0.015f)), new Vector3(0.13f, 0.86f, len / boards - 0.05f), rot, i % 3 == 0 ? oldL : old); }
            Plank("Sill", g, a + Vector3.up * 0.92f, b + Vector3.up * 0.92f, 0.28f, 0.12f, wood);
            Plank("Header", g, a + Vector3.up * 2.45f, b + Vector3.up * 2.45f, 0.18f, 0.22f, woodD);
            int posts = len > 5f ? 4 : 2;
            for (int i = 0; i < posts; i++) { var c = Vector3.Lerp(a, b, posts == 1 ? 0.5f : (float)i / (posts - 1)); Beam("Frame_Post", g, c + Vector3.up * 0.9f, c + Vector3.up * 2.5f, 0.16f, woodD); }
            if (solid) { var bc = Prim(PrimitiveType.Cube, "Wall_Collider", g, mid + Vector3.up * 0.5f, new Vector3(0.16f, 1.0f, len), rot, old, true); bc.GetComponent<Renderer>().enabled = false; }
        };
        window("Window_West", W(4.1f, Deck, -7.8f), W(4.1f, Deck, -0.2f), false);
        window("Window_East", W(11.9f, Deck, -7.8f), W(11.9f, Deck, -0.2f), false);
        window("Window_North_Left", W(4.2f, Deck, -0.12f), W(5.95f, Deck, -0.12f), true);
        window("Window_North_Right", W(10.05f, Deck, -0.12f), W(11.8f, Deck, -0.12f), true);
        window("Window_South_Left", W(4.2f, Deck, -7.88f), W(6.6f, Deck, -7.88f), true);       // the gap between the south walls is the stair entrance
        window("Window_South_Right", W(9.4f, Deck, -7.88f), W(11.8f, Deck, -7.88f), true);
        var southRail = tower.Find("Rail_S"); if (southRail) { var rc = southRail.GetComponent<Collider>(); if (rc) rc.enabled = false; }   // it blocked the top of the stairs

        // ---------- Beat 6 (jumping jacks): the old signal light above the tower ----------
        var b6 = Group("Beat6_JumpingJacks_TowerSignalLight", story);
        var lamp = Group("Signal_Light", b6); lamp.position = W(8, 20.3f, -4);
        var metal = M("M_Env_Metal"); var lens = Mat(Mats + "Environment/M_Story_TowerGlassOff.mat", "Universal Render Pipeline/Lit", new Color(0.27f, 0.33f, 0.36f));
        Beam("Mast", lamp, W(8, 19.9f, -4), W(8, 20.95f, -4), 0.3f, woodD);
        Prim(PrimitiveType.Cylinder, "Lamp_Base", lamp, W(8, 21.0f, -4), new Vector3(1.35f, 0.09f, 1.35f), Quaternion.identity, metal);
        Prim(PrimitiveType.Cylinder, "Lamp_Glass", lamp, W(8, 21.55f, -4), new Vector3(0.88f, 0.47f, 0.88f), Quaternion.identity, lens);
        for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; var o = new Vector3(Mathf.Cos(a) * 0.52f, 0, Mathf.Sin(a) * 0.52f); Beam("Cage_Bar", lamp, W(8, 21.0f, -4) + o, W(8, 22.1f, -4) + o, 0.08f, metal); }
        Prim(PrimitiveType.Cylinder, "Lamp_Cap", lamp, W(8, 22.15f, -4), new Vector3(1.45f, 0.08f, 1.45f), Quaternion.identity, metal);
        MeshObj("Lamp_Hat", lamp, Roof(), W(8, 22.2f, -4), new Vector3(1.1f, 0.55f, 1.1f), Quaternion.identity, roofM);
        var lit = Group("Signal_Light_Lit", lamp); var glow = Mat(Mats + "Environment/M_Story_TowerGlow.mat", "Universal Render Pipeline/Unlit", new Color(6.0f, 3.2f, 0.55f));
        Prim(PrimitiveType.Cylinder, "Glow", lit, W(8, 21.55f, -4), new Vector3(0.94f, 0.48f, 0.94f), Quaternion.identity, glow);
        var pl = Group("Signal_Point_Light", lit); pl.position = W(8, 22.7f, -4); var l = pl.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.72f, 0.3f); l.range = 22f; l.intensity = 60f; l.shadows = LightShadows.None;
        // soft golden halo so the light reads from the ground in daylight
        var haloM = Mat(Mats + "Environment/M_Story_Halo.mat", "Universal Render Pipeline/Particles/Unlit", new Color(1.6f, 1.05f, 0.35f, 0.75f), AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Story/T_Story_Halo.png"));
        Transparent(haloM, BlendMode.One);
        var halo = new GameObject("Halo", typeof(ParticleSystem)); halo.transform.SetParent(lit, false); halo.transform.position = W(8, 21.55f, -4);
        var hs = halo.GetComponent<ParticleSystem>(); hs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var hm = hs.main; hm.loop = true; hm.prewarm = true; hm.duration = 2f; hm.startLifetime = 2f; hm.startSpeed = 0f; hm.startSize = 6.5f; hm.startColor = Color.white; hm.maxParticles = 4;
        var he = hs.emission; he.rateOverTime = 1f; var hsh = hs.shape; hsh.enabled = false;
        var hcol = hs.colorOverLifetime; hcol.enabled = true; var hg = new Gradient(); hg.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.35f, 0), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0.35f, 1) }); hcol.color = hg;
        var hr = halo.GetComponent<ParticleSystemRenderer>(); hr.sharedMaterial = haloM; hr.shadowCastingMode = ShadowCastingMode.Off; hr.receiveShadows = false;
        lit.gameObject.SetActive(false);

        // ---------- Beat 7 (closing frame): the village far beyond the forest, with chimney smoke ----------
        float vg = GroundW(Village.x, Village.z);
        var vland = M("Greybox/GB_Landing_Dirt"); Drape("Village_Green", village, Village, 40f, vland, 0.12f);
        var houses = new[] { P(Dir + "Env_House_1.prefab"), P(Dir + "Env_House_2.prefab"), P(Dir + "Env_House_3.prefab") };
        var smokeTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Story/T_Story_SmokePuff.png");
        string sp = Mats + "Environment/M_Story_Smoke.mat"; var smoke = Mat(sp, "Universal Render Pipeline/Particles/Unlit", Color.white, smokeTex);
        Transparent(smoke, BlendMode.OneMinusSrcAlpha);
        var plots = new[] { new Vector3(-13, -6, 8.5f), new Vector3(-3, -13, 7.5f), new Vector3(9, -9, 9f), new Vector3(15, 2, 7.5f), new Vector3(3, 3, 10.5f), new Vector3(-10, 8, 8f), new Vector3(-1, 15, 7f), new Vector3(12, 13, 8f), new Vector3(-17, 4, 6.5f) };
        for (int i = 0; i < plots.Length; i++)
        {
            float x = Village.x + plots[i].x, z = Village.z + plots[i].y; float g = GroundW(x, z);
            var h = Put(houses[i % 3], "Village_House_" + (i + 1), village, x - C.x, z - C.z, R(0, 360), plots[i].z, g, true, false, 0.2f);
            if (h == null || (i % 2 != 0 && i != 5)) continue;
            var top = B(h).max.y;
            var go = new GameObject("Chimney_Smoke_" + (i + 1), typeof(ParticleSystem)); go.transform.SetParent(village, false); go.transform.position = new Vector3(x, top - 0.6f, z); go.transform.rotation = Quaternion.Euler(-90, 0, 0);
            var ps = go.GetComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed = false; ps.randomSeed = (uint)(51 + i);
            var main = ps.main; main.loop = true; main.prewarm = true; main.duration = 20f; main.startLifetime = 17f; main.startSpeed = new ParticleSystem.MinMaxCurve(1.9f, 2.4f); main.startSize = new ParticleSystem.MinMaxCurve(2.6f, 3.4f); main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); main.startColor = new Color(0.93f, 0.91f, 0.88f, 0.8f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 200;
            var em = ps.emission; em.rateOverTime = 2.4f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 3f; sh.radius = 0.4f;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.6f), new Keyframe(1, 3.2f)));
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(0.55f); vel.y = new ParticleSystem.MinMaxCurve(0f); vel.z = new ParticleSystem.MinMaxCurve(-0.25f);
            var color = ps.colorOverLifetime; color.enabled = true; var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.85f, 0.84f, 0.86f), 1) }, new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.55f, 0.6f), new GradientAlphaKey(0f, 1) }); color.color = grad;
            var pr = go.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = smoke; pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false;
            ps.Play();
        }
        // a bell tower so the cluster reads as a village from far away
        float bx = Village.x - 4f - C.x, bz = Village.z + 4f - C.z; float bg = G(bx, bz);
        var wall = Mat(Mats + "Environment/M_Story_VillageWall.mat", "Universal Render Pipeline/Lit", new Color(0.87f, 0.78f, 0.62f));
        var tile = Mat(Mats + "Environment/M_Story_VillageTile.mat", "Universal Render Pipeline/Lit", new Color(0.78f, 0.28f, 0.14f));
        Box("Bell_Tower_Wall", village, bx, bg + 6.5f, bz, 4.2f, 13.4f, 4.2f, wall, 20);
        Box("Bell_Tower_Window", village, bx, bg + 11f, bz, 4.35f, 1.8f, 1.2f, woodD, 20); Box("Bell_Tower_Window_B", village, bx, bg + 11f, bz, 1.2f, 1.8f, 4.35f, woodD, 20);
        MeshObj("Bell_Tower_Roof", village, Roof(), W(bx, bg + 13.1f, bz), new Vector3(5.8f, 6f, 5.8f), Quaternion.Euler(0, 20, 0), tile);

        // ---------- planting around the yard and the tower feet ----------
        var plants = Group("Planting", area);
        for (int i = 0; i < 130; i++)
        {
            float a = R(0, 6.283f), d = R(0.97f, 1.28f); float x = yard.x + Mathf.Cos(a) * yardR * d, z = yard.y + Mathf.Sin(a) * yardR * d;
            if (TrailDist(x, z) < 2.2f || (x > 5.5f && x < 10.5f && z < -7f)) continue;
            Put(i % 7 == 0 ? flowers : (i % 11 == 0 ? bushes[i % 3] : (i % 4 == 0 ? tall : tuft)), "Yard_Plant", plants, x, z, R(0, 360), R(0.7f, 1.5f), G(x, z), false, false, 0.05f);
        }
        foreach (var v in new[] { new Vector2(11.9f, -0.4f), new Vector2(11.6f, -7.7f), new Vector2(5.2f, 0.2f), new Vector2(10.6f, -11.5f), new Vector2(5.4f, -17.2f), new Vector2(12.4f, -4.4f) })
        { Put(fern, "Overgrown_Fern", plants, v.x, v.y, R(0, 360), R(1.5f, 2.2f), G(v.x, v.y), false, false, 0.05f); Put(tall, "Overgrown_Grass", plants, v.x + R(-0.9f, 0.9f), v.y + R(-0.9f, 0.9f), R(0, 360), R(1.2f, 1.8f), G(v.x, v.y), false, false, 0.05f); }
        for (int i = 0; i < 22; i++) { float x = yard.x + R(-7f, 7f), z = yard.y + R(-7f, 7f); if (TrailDist(x, z) < 1.8f) continue; Put(rocks[rng.Next(5)], "Pebble", plants, x, z, R(0, 360), R(0.14f, 0.34f), G(x, z), false, false, 0.03f); }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_Opening", -1.2f, G(-1.2f, -10.5f) + 0.07f, -10.5f, 8f, -5f);
        Anchor(spots, "Spot_Beat2_PullLadder", 2.2f, G(2.2f, -3.3f) + 0.07f, -3.3f, 3.8f, -4f);
        Anchor(spots, "Spot_Beat3_CollectSupplies", 3.0f, G(3.0f, -7.8f) + 0.07f, -7.8f, 1.7f, -7.4f);
        Anchor(spots, "Spot_Beat4_Windows", 8f, Deck + 0.04f, -4f, 8f, 4f);
        Anchor(spots, "Spot_Beat4_Look_East", 10.8f, Deck + 0.04f, -4f, 20f, -4f);
        Anchor(spots, "Spot_Beat4_Look_West", 5.2f, Deck + 0.04f, -4f, -10f, -4f);
        Anchor(spots, "Spot_Beat5_StepsBottom", 8f, G(8f, -18.6f) + 0.07f, -18.6f, 8f, 0f);
        Anchor(spots, "Spot_Beat5_StepsTop", 8f, Deck + 0.04f, -6.8f, 8f, 4f);
        Anchor(spots, "Spot_Beat6_JumpingJacks", 8f, Deck + 0.04f, 1.5f, 8f, -4f);
        Anchor(spots, "Spot_Beat7_VillageView", 10.6f, Deck + 0.04f, -1.4f, vlocal.x, vlocal.y);
        StoryCam(cams, "Cam_D05_Opening", W(-9.5f, 8.6f, -23f), W(6.5f, 12.8f, -5f), 50f);
        StoryCam(cams, "Cam_D05_Yard", W(-8.5f, 12.5f, -14f), W(4f, 7.8f, -5f), 45f);
        StoryCam(cams, "Cam_D05_Windows", W(5.0f, 16.5f, -6.9f), W(14f, 15.6f, 1.5f), 60f);
        StoryCam(cams, "Cam_D05_Signal", W(-13f, 19f, -19f), W(8f, 17.8f, -4f), 42f);
        var eye = W(13.4f, 17.2f, 1.2f);
        StoryCam(cams, "Cam_D05_Closing", eye, new Vector3(Village.x, vg + 4f, Village.z), 30f, 900f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day5 built; cleared=" + cleared + " villageGround=" + vg.ToString("0.0") + " areaObjects=" + area.GetComponentsInChildren<Transform>().Length;
    }
}
#endif
