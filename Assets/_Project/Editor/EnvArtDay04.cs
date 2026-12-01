#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 4 "The Lost Backpack", laid out to the storyboard. No gameplay scripts: later gameplay finds
// the props by name under Day_04_LostBackpack/Story_Beats and switches the inactive "after" states on.
// Re-runnable (rebuilds "Lost_Backpack_Area", "Story_Beats" and "Story_Cameras").
public static class EnvArtDay04
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const string Tex = "Assets/_Project/Art/Textures/Story/";
    const float Y = 0.056f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;

    // trail through the day, local to the day centre (south to north)
    static readonly Vector2[] Trail = { new Vector2(-16, -21), new Vector2(-10, -15), new Vector2(-5, -10), new Vector2(0, 0), new Vector2(-5, 7.5f), new Vector2(-10, 15), new Vector2(-16.4f, 23.6f), new Vector2(-21, 30) };

    static GameObject P(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g == null) Debug.LogWarning("Missing " + path); return g; }
    static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); }
    static Vector3 W(float x, float y, float z) { return new Vector3(C.x + x, y, C.z + z); }
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    static float Ground(float x, float z) { float best = 0; foreach (var h in Physics.RaycastAll(new Vector3(C.x + x, 400, C.z + z), Vector3.down, 800)) if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y); return best; }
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
    static void Beam(string n, Transform p, Vector3 a, Vector3 b, float dia, Material m)
    { var d = b - a; Prim(PrimitiveType.Cylinder, n, p, (a + b) * 0.5f, new Vector3(dia, d.magnitude * 0.5f, dia), Quaternion.FromToRotation(Vector3.up, d.normalized), m); }
    static Material Mat(string path, string shader, Color color, Texture2D map = null)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color); if (map != null) m.SetTexture("_BaseMap", map); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(m); return m;
    }
    // a flat picture (map / photograph) with a paper backing; lies on the ground when rot is identity
    static Transform Picture(string n, Transform p, Vector3 pos, float w, float h, float yaw, Material face, Material back)
    {
        var g = Group(n, p); g.position = pos; g.rotation = Quaternion.Euler(0, yaw, 0);
        Prim(PrimitiveType.Cube, "Paper", g, pos, new Vector3(w * 1.04f, 0.02f, h * 1.04f), g.rotation, back);
        var q = Prim(PrimitiveType.Quad, "Face", g, pos + Vector3.up * 0.013f, new Vector3(w, h, 1), g.rotation * Quaternion.Euler(90, 0, 0), face);
        q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; return g;
    }
    static void Anchor(Transform p, string name, float x, float z, float lookX, float lookZ)
    { var t = Group(name, p); t.position = W(x, 0.06f, z); var d = new Vector3(lookX - x, 0, lookZ - z); if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized); }
    static Transform StoryCam(Transform p, string name, Vector3 pos, Vector3 look, float fov = 45f)
    {
        var go = Group(name, p).gameObject; go.transform.position = pos; go.transform.LookAt(look);
        var c = go.AddComponent<Camera>(); c.fieldOfView = fov; c.farClipPlane = 600f; c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Camera.main ? Camera.main.backgroundColor : new Color(0.62f, 0.46f, 0.42f);
        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true;
        go.SetActive(false); return go.transform;
    }
    static void Branch(Transform p, Vector3 root, Vector3 mid, Vector3 tip, Material wood, GameObject[] leaves)
    {
        Beam("Limb_A", p, root, mid, 0.26f, wood); Beam("Limb_B", p, mid, tip, 0.18f, wood);
        Beam("Twig_A", p, mid, mid + new Vector3(-0.5f, 0.5f, 0.45f), 0.1f, wood); Beam("Twig_B", p, Vector3.Lerp(mid, tip, 0.55f), Vector3.Lerp(mid, tip, 0.55f) + new Vector3(0.55f, 0.15f, -0.6f), 0.09f, wood);
        var at = new[] { tip, mid + new Vector3(0.15f, 0.2f, -0.1f), Vector3.Lerp(mid, tip, 0.8f) + new Vector3(-0.2f, 0.25f, 0.15f) };
        var size = new[] { 0.8f, 0.85f, 0.55f };
        for (int i = 0; i < at.Length; i++) Put(leaves[i % leaves.Length], "Leaves_" + i, p, at[i].x - C.x, at[i].z - C.z, i * 110f, size[i], false, false, at[i].y - size[i] * 0.4f);
    }

    // low-poly irregular stone slab, flat on top (y = +0.09), about 2.2 x 1.6 m
    static Mesh Slab()
    {
        const string path = "Assets/_Project/Art/Meshes/Story_StoneSlab.asset";
        var have = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (have) return have;
        float[] k = { 1.0f, 0.9f, 1.05f, 0.88f, 1.02f, 0.93f, 1.06f, 0.86f, 0.98f }; int n = k.Length;
        var top = new Vector3[n]; var low = new Vector3[n];
        for (int i = 0; i < n; i++) { float a = -i * Mathf.PI * 2f / n; var d = new Vector3(Mathf.Cos(a) * 1.1f * k[i], 0, Mathf.Sin(a) * 0.8f * k[(i + 3) % n]); top[i] = d + Vector3.up * 0.09f; low[i] = d * 0.82f + Vector3.down * 0.16f; }
        var v = new List<Vector3>(); var tr = new List<int>();
        System.Action<Vector3, Vector3, Vector3> tri = (a, b, c) => { for (int i = 0; i < 3; i++) tr.Add(v.Count + i); v.Add(a); v.Add(b); v.Add(c); };
        for (int i = 0; i < n; i++) { int j = (i + 1) % n; tri(Vector3.up * 0.09f, top[i], top[j]); tri(top[i], low[i], low[j]); tri(top[i], low[j], top[j]); }
        var m = new Mesh { name = "Story_StoneSlab" }; m.SetVertices(v); m.SetTriangles(tr, 0);
        var uv = new Vector2[v.Count]; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(0.5f, 0.5f); m.uv = uv; m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path); return m;
    }

    [MenuItem("Tools/Environment Art/Detail Day 4 Lost Backpack")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay04_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_04_LostBackpack").transform;
        var wp = GameObject.Find("WP_Day_04_LostBackpack"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(404);
        foreach (var n in new[] { "Lost_Backpack_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing") foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;
        var area = Group("Lost_Backpack_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark");
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var flowers = new[] { P(Dir + "Env_Cover_Flowers.prefab"), P(Dir + "Env_GP_SN_Flowers_01.prefab"), P(Dir + "Env_GP_SN_Flowers_02.prefab") };
        var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab");

        // ---------- clear the clearing, the rocky passage and the sight lines ----------
        var padC = new[] { new Vector2(3.8f, 1.6f), new Vector2(-10.8f, 17.2f) }; var padR = new[] { new Vector2(9.2f, 7.6f), new Vector2(4.2f, 3.8f) };
        var focus = new[] { new Vector2(8, 3), new Vector2(4.4f, 5.6f), new Vector2(-3, 5), new Vector2(-6, 9), new Vector2(-9, 13.5f), new Vector2(-9, 17.7f), new Vector2(0, 0), new Vector2(2, -2.5f), new Vector2(5.5f, -1.5f), new Vector2(-12, -8) };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks" || p.name == "ClosingFrame_DeepForest") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 34 || Mathf.Abs(q.y) > 40) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.StartsWith("Deep_Tree"); bool cut = false;
            for (int i = 0; i < 2; i++) { float m = tree ? 3.2f : 0f; var d = q - padC[i]; if ((d.x * d.x) / ((padR[i].x + m) * (padR[i].x + m)) + (d.y * d.y) / ((padR[i].y + m) * (padR[i].y + m)) < 1f) cut = true; }
            if (SegDist(q, new Vector2(-3, 4.5f), new Vector2(-9, 13.5f)) < (tree ? 5.5f : 4.2f)) cut = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float side = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 15f && side < 4.4f) cut = true; }
                if (SegDist(q, new Vector2(-7, -10), new Vector2(7, 2)) < 4.5f) cut = true;      // opening view
                if (SegDist(q, new Vector2(-8, 12), new Vector2(-15, 23)) < 4.2f) cut = true;    // closing view
            }
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }

        // ---------- ground: clearing pads and gravel through the rocky passage ----------
        var land = M("Greybox/GB_Landing_Dirt");
        for (int i = 0; i < 2; i++) Prim(PrimitiveType.Cylinder, i == 0 ? "Clearing_Pad" : "Signal_Pad", area, W(padC[i].x, Y - 0.011f - i * 0.001f, padC[i].y), new Vector3(padR[i].x * 2f, 0.008f, padR[i].y * 2f), Quaternion.identity, land).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var a0 = new Vector2(-3, 4.5f); var a1 = new Vector2(-9, 13.5f); var u = (a1 - a0).normalized; var side2 = new Vector2(u.y, -u.x); float len = Vector2.Distance(a0, a1);

        // greybox leftovers near this clearing: bigger backpack, muted fallen log, red barrier restyled as timber
        var pack = day.Find("Backpack_Interactable/Visual_Backpack");
        if (pack) { var b = B(pack.gameObject); pack.localScale *= 1.35f / Mathf.Max(0.01f, b.size.y); b = B(pack.gameObject); pack.position += new Vector3(C.x + 8f - b.center.x, Y - b.min.y, C.z + 3f - b.center.z); }
        var log = day.Find("Env_Fallen_Tree");
        if (log) { var lr = log.GetComponent<Renderer>(); var src = M("Environment/M_Env_Panda_URP"); var muted = Mat(Mats + "Environment/M_Story_LogMuted.mat", src.shader.name, new Color(0.5f, 0.52f, 0.5f), (Texture2D)src.GetTexture("_BaseMap")); lr.sharedMaterial = muted;
            foreach (var r in GameObject.Find("Environment/Vegetation/ExtraRocks").GetComponentsInChildren<Renderer>()) if (r.name == "Log" && Vector3.Distance(r.bounds.center, C) < 45f) r.sharedMaterial = muted; }
        var barrier = GameObject.Find("Navigation/BlockedAreas/Blocked_D04_East_Barrier_Red");
        if (barrier) foreach (var r in barrier.GetComponentsInChildren<Renderer>()) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;

        // the round path joints on the climb to Day 5 stood up as steps: lean each one with its neighbouring segments (visual only)
        var climb = GameObject.Find("Environment/Ground/Paths/Path_D04_to_D05_RockyTrail"); int tilted = 0;
        if (climb)
            foreach (Transform j in climb.transform)
            {
                if (!j.name.StartsWith("Joint_")) continue; int n; if (!int.TryParse(j.name.Substring(6), out n)) continue;
                var up = Vector3.zero; foreach (var sn in new[] { "Seg_" + (n - 1).ToString("00"), "Seg_" + n.ToString("00") }) { var sg = climb.transform.Find(sn); if (sg) up += sg.up; }
                if (up.sqrMagnitude < 0.5f) continue; j.rotation = Quaternion.FromToRotation(Vector3.up, up.normalized); tilted++;
            }

        // ---------- the backpack: beside rocks and flowers (opening frame) ----------
        Put(rocks[0], "Hiding_Rock_Big", area, 9.9f, 3.9f, 40, 2.5f, false, true, 0.0f, 0.2f);
        Put(rocks[2], "Hiding_Rock_East", area, 9.9f, 1.7f, 120, 1.5f, false, true, 0.0f, 0.15f);
        Put(rocks[3], "Hiding_Rock_North", area, 8.0f, 4.8f, 250, 1.4f, false, true, 0.0f, 0.15f);
        Put(rocks[4], "Hiding_Rock_Small", area, 9.0f, 0.5f, 10, 0.7f, false, false, 0.0f, 0.08f);
        int placed = 0;
        for (int i = 0; i < 400 && placed < 60; i++)
        {
            float a = R(0, 6.283f), d = R(0.9f, 3.9f); float x = 8.6f + Mathf.Cos(a) * d, z = 3.0f + Mathf.Sin(a) * d;
            if ((x < 7.2f && z < 3.0f) || SegDist(new Vector2(x, z), new Vector2(6.6f, 1.7f), new Vector2(8.5f, 1.6f)) < 1.15f) continue; if (Vector2.Distance(new Vector2(x, z), new Vector2(8, 3)) < 0.85f) continue;     // keep the kneeling side open
            Put(flowers[placed % 3], "Backpack_Flowers", area, x, z, R(0, 360), R(0.5f, 1.1f), false, false, 0.03f, 0.03f); placed++;
        }
        foreach (var v in new[] { new Vector2(11.4f, 3.0f), new Vector2(10.6f, 5.8f), new Vector2(6.6f, 6.4f) }) Put(fern, "Backpack_Fern", area, v.x, v.y, R(0, 360), R(1.3f, 1.8f), false, false, 0.02f, 0.04f);

        // ---------- Beat 2 (arm raise): the branch that covers the backpack, and its lifted state ----------
        var b2 = Group("Beat2_ArmRaise_CoveringBranch", story);
        Put(P(Dir + "Env_GP_SN_Stump_01.prefab"), "Branch_Stump", b2, 10.75f, 0.85f, 25, 1.75f, true, true, 0.0f, 0.05f);
        Branch(Group("Covering_Branch", b2), W(10.65f, 1.45f, 0.95f), W(9.0f, 1.5f, 1.95f), W(6.85f, 0.95f, 3.0f), woodD, bushes);
        var lifted = Group("Covering_Branch_Lifted", b2);
        Branch(lifted, W(10.65f, 1.45f, 0.95f), W(9.9f, 2.8f, 1.25f), W(8.9f, 4.0f, 1.6f), woodD, bushes); lifted.gameObject.SetActive(false);

        // ---------- Beat 3 (squat): picked up and opened - map, water bottle, dog photograph ----------
        var paper = Mat(Mats + "Environment/M_Story_Paper.mat", "Universal Render Pipeline/Lit", new Color(0.93f, 0.89f, 0.8f));
        var photoM = Mat(Mats + "Environment/M_Story_DogPhoto.mat", "Universal Render Pipeline/Unlit", new Color(0.92f, 0.9f, 0.86f), AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_Story_DogPhoto.png"));
        var mapM = Mat(Mats + "Environment/M_Story_TrailMap.mat", "Universal Render Pipeline/Unlit", new Color(0.88f, 0.84f, 0.78f), AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_Story_TrailMap.png"));
        var b3 = Group("Beat3_Squat_OpenBackpack", story);
        var opened = Group("Backpack_Opened", b3);
        Picture("Map", opened, W(7.25f, 0.075f, 1.45f), 1.15f, 0.86f, 28, mapM, paper);
        Picture("Dog_Photograph", opened, W(6.5f, 0.09f, 2.35f), 0.5f, 0.6f, 46, photoM, paper);
        Put(P(FCP + "FCP__Bottle_Type1_Color1.prefab"), "Water_Bottle", opened, 8.35f, 1.8f, 30, 0.75f, true);
        opened.gameObject.SetActive(false);

        // ---------- Beat 4 (side bend): a flat rock to study the photograph and map on, with landmarks around ----------
        var b4 = Group("Beat4_SideBend_StudyClues", story);
        var table = Group("Study_Rock", b4);
        for (int i = 0; i < 3; i++) {
                var s = Put(rocks[(i + 1) % 5], "Study_Rock_Base", table, 4.4f + (i - 1) * 0.55f, 5.7f + (i % 2) * 0.2f, i * 125f, 1.0f, false, false, 0.0f, 0.1f); if (!s) continue;
                var ls = s.transform.localScale; s.transform.localScale = new Vector3(ls.x, ls.y * Mathf.Min(1f, 0.68f / Mathf.Max(0.01f, B(s).size.y)), ls.z); s.transform.position += Vector3.up * (-0.06f - B(s).min.y);
            }
        var slab = new GameObject("Study_Rock_Top", typeof(MeshFilter), typeof(MeshRenderer)); slab.transform.SetParent(table, false); slab.transform.position = W(4.4f, 0.7f, 5.7f); slab.transform.rotation = Quaternion.Euler(0, 8, 0);
        slab.GetComponent<MeshFilter>().sharedMesh = Slab(); slab.GetComponent<Renderer>().sharedMaterial = rocks[0].GetComponentInChildren<Renderer>().sharedMaterial;
        var col = table.gameObject.AddComponent<BoxCollider>(); col.center = W(4.4f, 0.4f, 5.7f); col.size = new Vector3(1.9f, 0.8f, 1.3f);
        var studyItems = Group("Study_Items", b4);
        Picture("Map_On_Rock", studyItems, W(4.0f, 0.805f, 5.75f), 1.05f, 0.79f, -6, mapM, paper);
        Picture("Photograph_On_Rock", studyItems, W(5.05f, 0.82f, 5.55f), 0.46f, 0.55f, 14, photoM, paper);
        studyItems.gameObject.SetActive(false);

        // the greybox stone pillar becomes a stacked-stone cairn (its collider stays)
        var pillar = day.Find("Landmark_StonePillar");
        if (pillar)
        {
            var r = pillar.GetComponent<Renderer>(); if (r) r.enabled = false; var cairn = Group("Landmark_Cairn", area); float top = 0f;
            float[] w = { 2.5f, 2.1f, 1.7f, 1.3f, 0.9f };
            for (int i = 0; i < w.Length; i++) { var s = Put(rocks[i % 5], "Cairn_Stone_" + i, cairn, pillar.position.x - C.x + R(-0.1f, 0.1f), pillar.position.z - C.z + R(-0.1f, 0.1f), R(0, 360), w[i], false, false, top, i == 0 ? 0.15f : 0.18f); if (s) top = B(s).max.y; }
        }

        // ---------- Beat 5 (leg raise): the narrow rocky section on the way north ----------
        var b5 = Group("Beat5_LegRaise_RockyPassage", story);
        var walls = Group("Passage_Rocks", b5);
        for (int i = 0; i < 6; i++)
            foreach (var s in new[] { -1f, 1f })
            {
                bool far = (side2 * s).x + (side2 * s).y > 0;      // keep the camera side (south-west) low so the passage stays visible
                float size = far ? R(1.6f, 2.5f) : R(0.9f, 1.35f);
                var q = a0 + u * (0.6f + i * (len - 1.2f) / 5f + R(-0.3f, 0.3f)) + side2 * s * (1.25f + size * 0.5f + R(0f, 0.2f));
                Put(rocks[rng.Next(5)], "Passage_Rock", walls, q.x, q.y, R(0, 360), size, false, true, 0.0f, size * 0.14f);
            }
        var stones = Group("Step_Stones", b5);
        for (int i = 0; i < 8; i++)
        {
            var q = a0 + u * (0.9f + i * (len - 1.8f) / 7f) + side2 * (i % 2 == 0 ? -0.5f : 0.5f);
            var s = Put(rocks[(i * 2) % 5], "Step_Stone_" + (i + 1), stones, q.x, q.y, R(0, 360), R(1.15f, 1.45f), false, false, Y);
            if (!s) continue; var b = B(s); var ls = s.transform.localScale; s.transform.localScale = new Vector3(ls.x, ls.y * Mathf.Min(1f, 0.24f / Mathf.Max(0.01f, b.size.y)), ls.z);
            s.transform.position += Vector3.up * (0.03f - B(s).min.y);
        }
        for (int i = 0; i < 40; i++) { var q = a0 + u * R(0, len) + side2 * R(-1.5f, 1.5f); Put(rocks[rng.Next(5)], "Passage_Pebble", stones, q.x, q.y, R(0, 360), R(0.14f, 0.34f), false, false, Y, 0.04f); }

        // ---------- Beat 6 (jumping jacks): small emergency light that signals along the trail ----------
        var b6 = Group("Beat6_JumpingJacks_EmergencyLight", story);
        var red = Mat(Mats + "Environment/M_Story_EmergencyRed.mat", "Universal Render Pipeline/Lit", new Color(0.72f, 0.1f, 0.07f));
        var lensOff = Mat(Mats + "Environment/M_Story_LensOff.mat", "Universal Render Pipeline/Lit", new Color(0.75f, 0.72f, 0.62f));
        var lamp = Group("Emergency_Light", b6); lamp.position = W(-8.6f, 0, 18.0f);
        var seat = Put(rocks[1], "Light_Rock", lamp, -8.6f, 18.0f, 70, 1.5f, false, true, 0.0f, 0.1f);
        if (seat) { var ls = seat.transform.localScale; seat.transform.localScale = new Vector3(ls.x, ls.y * Mathf.Min(1f, 0.55f / Mathf.Max(0.01f, B(seat).size.y)), ls.z); seat.transform.position += Vector3.up * (-0.05f - B(seat).min.y); }
        float lt = seat ? B(seat).max.y - 0.04f : 0.5f;
        var aim = new Vector3(-0.6f, 0, 0.8f).normalized; var rot = Quaternion.LookRotation(aim); var c0 = W(-8.6f, lt + 0.22f, 18.0f); var right = rot * Vector3.right;
        Prim(PrimitiveType.Cube, "Light_Case", lamp, c0, new Vector3(0.62f, 0.44f, 0.46f), rot, red);
        Prim(PrimitiveType.Cylinder, "Light_Bezel", lamp, c0 + aim * 0.25f, new Vector3(0.38f, 0.04f, 0.38f), rot * Quaternion.Euler(90, 0, 0), woodD);
        Prim(PrimitiveType.Sphere, "Light_Lens", lamp, c0 + aim * 0.27f, new Vector3(0.3f, 0.3f, 0.12f), rot, lensOff);
        Prim(PrimitiveType.Sphere, "Light_Beacon", lamp, c0 + Vector3.up * 0.27f, new Vector3(0.24f, 0.2f, 0.24f), rot, lensOff);
        Beam("Light_Handle_L", lamp, c0 - right * 0.24f + Vector3.up * 0.2f, c0 - right * 0.17f + Vector3.up * 0.5f, 0.06f, woodD);
        Beam("Light_Handle_R", lamp, c0 + right * 0.24f + Vector3.up * 0.2f, c0 + right * 0.17f + Vector3.up * 0.5f, 0.06f, woodD);
        Beam("Light_Handle_Top", lamp, c0 - right * 0.17f + Vector3.up * 0.5f, c0 + right * 0.17f + Vector3.up * 0.5f, 0.07f, woodD);
        var lit = Group("Signal_Light_Lit", lamp);
        var glow = M("Environment/M_Env_SignalGlow");
        Prim(PrimitiveType.Sphere, "Lens_Glow", lit, c0 + aim * 0.29f, new Vector3(0.34f, 0.34f, 0.15f), rot, glow);
        var redGlow = Mat(Mats + "Environment/M_Story_BeaconGlow.mat", "Universal Render Pipeline/Unlit", new Color(4.0f, 0.45f, 0.1f));
        Prim(PrimitiveType.Sphere, "Beacon_Glow", lit, c0 + Vector3.up * 0.29f, new Vector3(0.34f, 0.3f, 0.34f), rot, redGlow);
        var pl = Group("Signal_Point_Light", lit); pl.position = c0 + Vector3.up * 0.7f; var l = pl.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.5f, 0.25f); l.range = 11f; l.intensity = 30f; l.shadows = LightShadows.None;
        var sp = Group("Signal_Beam_Along_Trail", lit); sp.position = c0 + aim * 0.4f; sp.LookAt(W(-13.0f, 0.0f, 21.0f)); var s2 = sp.gameObject.AddComponent<Light>(); s2.type = LightType.Spot; s2.color = new Color(1f, 0.82f, 0.45f); s2.range = 26f; s2.spotAngle = 55f; s2.innerSpotAngle = 25f; s2.intensity = 700f; s2.shadows = LightShadows.None;
        lit.gameObject.SetActive(false);

        // ---------- framing trees, bushes and grass around the clearing ----------
        var frame = Group("Framing", area);
        var trees = new[] { P(Dir + "Env_GP_SN_Tree_03.prefab"), P(Dir + "Env_GP_BV_T2_04.prefab"), P(Dir + "Env_GP_BV_T4_03.prefab"), P(Dir + "Env_GP_SN_Tree_01.prefab") };
        int ti = 0;
        foreach (var v in new[] { new Vector2(15.5f, 5.0f), new Vector2(13.8f, 13.8f), new Vector2(1.5f, 15.5f), new Vector2(-1.0f, 21.5f), new Vector2(-7.5f, 25.5f), new Vector2(-22.5f, 22.0f), new Vector2(13.5f, -4.5f) })
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(trees[ti % trees.Length], frame); go.name = "Frame_Tree_" + ti++;
            go.transform.position = W(v.x, Ground(v.x, v.y), v.y); go.transform.rotation = Quaternion.Euler(0, R(0, 360), 0); go.transform.localScale = Vector3.one * R(1.1f, 1.4f);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false; var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.4f; cap.height = 3f; cap.center = new Vector3(0, 1.5f, 0);
        }
        for (int i = 0; i < 150; i++)
        {
            int k = i % 4 == 0 ? 1 : 0; float a = R(0, 6.283f), d = R(0.98f, 1.25f); float x = padC[k].x + Mathf.Cos(a) * padR[k].x * d, z = padC[k].y + Mathf.Sin(a) * padR[k].y * d;
            if (TrailDist(x, z) < 2.1f) continue;
            Put(i % 6 == 0 ? flowers[i % 3] : (i % 13 == 0 ? bushes[i % 3] : tuft), "Rim_Plant", frame, x, z, R(0, 360), R(0.7f, 1.5f), false, false, Ground(x, z), 0.04f);
        }
        for (int i = 0; i < 26; i++) { float x = 3.8f + R(-8f, 8f), z = 1.6f + R(-6.5f, 6.5f); if (TrailDist(x, z) < 1.8f || Vector2.Distance(new Vector2(x, z), new Vector2(7.2f, 2.0f)) < 2.2f) continue; Put(rocks[rng.Next(5)], "Pebble", frame, x, z, R(0, 360), R(0.14f, 0.34f), false, false, Y, 0.04f); }

        // ---------- Beat 7 (closing frame): the dog photograph stays in view as the character walks on ----------
        var camOpen = StoryCam(cams, "Cam_D04_Opening", W(-1.6f, 4.9f, -5.4f), W(7.0f, 0.5f, 2.8f));
        StoryCam(cams, "Cam_D04_Backpack", W(2.2f, 3.6f, -2.6f), W(8.0f, 0.8f, 2.9f), 40f);
        var camEnd = StoryCam(cams, "Cam_D04_Closing", W(-6.4f, 4.4f, 11.0f), W(-17.0f, 1.0f, 26.0f));
        var b7 = Group("Beat7_Closing_DogPhotograph", story);
        var held = Group("Closing_Photograph", b7);
        var at = camEnd.position + camEnd.forward * 3.0f + camEnd.right * 1.25f - camEnd.up * 0.5f;
        var pic = Picture("Held_Photograph", held, at, 0.74f, 0.89f, 0, photoM, paper);
        pic.rotation = camEnd.rotation * Quaternion.Euler(0, 0, -8f) * Quaternion.Euler(-90, 0, 0);
        held.gameObject.SetActive(false);

        // ---------- interaction spots (position + facing) ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_Opening", -3.6f, -6.4f, 8f, 3f);
        Anchor(spots, "Spot_Beat2_LiftBranch", 5.9f, 1.0f, 8f, 3f);
        Anchor(spots, "Spot_Beat3_PickUpBackpack", 6.4f, 0.8f, 8f, 3f);
        Anchor(spots, "Spot_Beat4_StudyClues", 4.4f, 3.6f, 4.4f, 5.7f);
        Anchor(spots, "Spot_Beat5_RocksStart", -2.6f, 3.9f, a1.x, a1.y);
        Anchor(spots, "Spot_Beat5_RocksEnd", -9.4f, 14.1f, -15f, 22f);
        Anchor(spots, "Spot_Beat6_JumpingJacks", -11.0f, 16.5f, -17f, 25f);
        Anchor(spots, "Spot_Beat7_ContinueAhead", -13.2f, 19.3f, -18f, 26f);
        var last = spots.Find("Spot_Beat7_ContinueAhead"); RaycastHit hit;          // the trail starts climbing here
        Physics.SyncTransforms(); if (Physics.Raycast(last.position + Vector3.up * 5f, Vector3.down, out hit, 10f, ~0, QueryTriggerInteraction.Ignore)) last.position = hit.point + Vector3.up * 0.01f;

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day4 built; cleared=" + cleared + " jointsLeaned=" + tilted + " areaObjects=" + area.GetComponentsInChildren<Transform>().Length + " storyObjects=" + story.GetComponentsInChildren<Transform>(true).Length;
    }
}
#endif
