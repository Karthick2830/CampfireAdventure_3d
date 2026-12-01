#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 10 "The Mysterious Map", laid out to the storyboard. No gameplay scripts: later gameplay finds
// the props under Day_10_MysteriousMap/Story_Beats and switches the "before / after" objects.
// Re-runnable (rebuilds "Map_Area", "Story_Beats" and "Story_Cameras"). Greybox walk colliders are kept.
public static class EnvArtDay10
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const string Tex = "Assets/_Project/Art/Textures/Story/";
    const float Y = 0.056f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;

    // where the finished map lies (the greybox pedestal) and the real village on the hill, local to the day centre
    static readonly Vector2 Pedestal = new Vector2(-8f, -9f), VillageAt = new Vector2(48f, 45f);
    static readonly Vector2[] Trail = { new Vector2(-30f, 24.8f), new Vector2(-14.5f, 13.9f), new Vector2(0, 0), new Vector2(15.6f, -13.8f), new Vector2(31.8f, -24.6f) };
    // the torn edge of the old map, in picture coordinates (0..1, up is +v); the village is on the missing top-right piece
    static readonly Vector2[] Tear = { new Vector2(0.52f, 1f), new Vector2(0.56f, 0.93f), new Vector2(0.535f, 0.86f), new Vector2(0.62f, 0.80f), new Vector2(0.63f, 0.72f), new Vector2(0.72f, 0.70f), new Vector2(0.76f, 0.62f), new Vector2(0.86f, 0.61f), new Vector2(0.88f, 0.53f), new Vector2(0.95f, 0.52f), new Vector2(1f, 0.45f) };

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
    { var t = Group(name, p); t.position = W(at, 0.07f); var d = new Vector3(look.x - at.x, 0, look.y - at.y); if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized); }
    static Transform StoryCam(Transform p, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = Group(name, p).gameObject; go.transform.position = pos; go.transform.LookAt(look);
        var c = go.AddComponent<Camera>(); c.fieldOfView = fov; c.farClipPlane = 600f; c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Camera.main ? Camera.main.backgroundColor : new Color(0.62f, 0.46f, 0.42f);
        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true;
        go.SetActive(false); return go.transform;
    }
    static Transform Pickup(Transform p, string name, Vector2 at, Vector3 size)
    {
        var g = Group(name, p); g.position = W(at, Y);
        var col = g.gameObject.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = new Vector3(0, size.y * 0.5f, 0); col.size = size; return g;
    }

    // a piece of the map cut along the tear: a 1 x 1 picture, facing -z, fanned from one corner
    static Mesh Piece(string name, bool fragment)
    {
        string path = "Assets/_Project/Art/Meshes/" + name + ".asset";
        var poly = new List<Vector2>();
        if (fragment) { poly.Add(new Vector2(1, 1)); poly.AddRange(Tear); }
        else { poly.Add(new Vector2(0, 0)); poly.Add(new Vector2(1, 0)); for (int i = Tear.Length - 1; i >= 0; i--) poly.Add(Tear[i]); poly.Add(new Vector2(0, 1)); }
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        foreach (var q in poly) { v.Add(new Vector3(q.x - 0.5f, q.y - 0.5f, 0)); uv.Add(q); }
        for (int i = 1; i + 1 < poly.Count; i++)
        {
            Vector2 a = poly[i] - poly[0], b = poly[i + 1] - poly[0]; bool ccw = a.x * b.y - a.y * b.x > 0;
            tri.Add(0); tri.Add(ccw ? i + 1 : i); tri.Add(ccw ? i : i + 1);
        }
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool fresh = m == null; if (fresh) m = new Mesh(); else m.Clear();
        m.name = name; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
        if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); return m;
    }
    static GameObject Sheet(string n, Transform p, Mesh mesh, Vector3 pos, Quaternion rot, float w, float h, Material m)
    {
        var g = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = new Vector3(w, h, 1);
        g.GetComponent<MeshFilter>().sharedMesh = mesh; var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; return g;
    }
    // the small wooden map box; "open" lifts the lid on its back hinge
    static void MapBox(Transform p, Vector2 at, float yaw, bool open, Material wood, Material dark, Material brass, Material paper)
    {
        var rot = Quaternion.Euler(0, yaw, 0); var c = W(at, Y);
        System.Func<float, float, float, Vector3> at3 = (x, y, z) => c + rot * new Vector3(x, 0, z) + Vector3.up * y;
        System.Action<string, Vector3, Vector3, Quaternion, Material> box = (n, pos, size, r, m) => Prim(PrimitiveType.Cube, n, p, pos, size, r, m);
        box("Base", at3(0, 0.05f, 0), new Vector3(1.15f, 0.1f, 0.75f), rot, dark);
        box("Front", at3(0, 0.28f, -0.34f), new Vector3(1.1f, 0.36f, 0.07f), rot, wood); box("Back", at3(0, 0.28f, 0.34f), new Vector3(1.1f, 0.36f, 0.07f), rot, wood);
        box("Side_L", at3(-0.52f, 0.28f, 0), new Vector3(0.07f, 0.36f, 0.7f), rot, wood); box("Side_R", at3(0.52f, 0.28f, 0), new Vector3(0.07f, 0.36f, 0.7f), rot, wood);
        foreach (var x in new[] { -0.36f, 0.36f }) box("Band", at3(x, 0.28f, -0.385f), new Vector3(0.1f, 0.38f, 0.03f), rot, brass);
        box("Lock_Plate", at3(0, 0.36f, -0.39f), new Vector3(0.18f, 0.17f, 0.035f), rot, brass);
        var hinge = at3(0, 0.47f, 0.36f); var tilt = rot * Quaternion.Euler(open ? 108f : 0f, 0, 0);
        System.Func<float, float, float, Vector3> lid = (x, y, z) => hinge + tilt * new Vector3(x, y, z);
        box("Lid", lid(0, 0.05f, -0.36f), new Vector3(1.18f, 0.13f, 0.78f), tilt, wood); box("Lid_Top", lid(0, 0.14f, -0.36f), new Vector3(1.0f, 0.07f, 0.52f), tilt, dark);
        foreach (var x in new[] { -0.36f, 0.36f }) box("Lid_Band", lid(x, 0.1f, -0.36f), new Vector3(0.1f, 0.17f, 0.81f), tilt, brass);
        if (open) { box("Lining", at3(0, 0.13f, 0), new Vector3(0.96f, 0.05f, 0.6f), rot, Lit("M_Story_EmergencyRed", new Color(0.72f, 0.1f, 0.07f))); box("Folded_Map", at3(-0.03f, 0.2f, 0.02f), new Vector3(0.72f, 0.07f, 0.44f), rot * Quaternion.Euler(0, 8, 0), paper); }
    }

    [MenuItem("Tools/Environment Art/Detail Day 10 Mysterious Map")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay10_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_10_MysteriousMap").transform;
        var wp = GameObject.Find("WP_Day_10_MysteriousMap"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(1010);
        foreach (var n in new[] { "Map_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || t.name == "Map_Interactable_Yellow" || t.name == "Map_Pedestal" || t.name == "Arrow_A" || t.name == "Arrow_B")
                foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;
        var yellow = day.Find("Map_Interactable_Yellow"); if (yellow) foreach (var c in yellow.GetComponents<Collider>()) c.enabled = false;
        var area = Group("Map_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal"); var rope = M("M_Env_PathLight");
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var logM = Lit("M_Story_CabinLog", new Color(0.5f, 0.35f, 0.22f));
        var stoneM = Lit("M_Story_HearthStone", new Color(0.5f, 0.47f, 0.45f)); var moss = Lit("M_Story_Moss", new Color(0.32f, 0.43f, 0.16f)); var paper = Lit("M_Story_Paper", new Color(0.93f, 0.89f, 0.8f));
        var brass = Lit("M_Story_Brass", new Color(0.92f, 0.68f, 0.22f));
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab");
        var mapPartial = Unlit("M_Story_VillageMap", new Color(0.9f, 0.87f, 0.82f), "T_Story_VillageMap.png");
        var mapFull = Unlit("M_Story_VillageMapComplete", new Color(0.95f, 0.92f, 0.86f), "T_Story_VillageMapComplete.png");
        var mapGlow = Unlit("M_Story_VillageMapLit", new Color(1.25f, 1.18f, 1.0f), "T_Story_VillageMapComplete.png");
        var torn = Piece("Story_MapMain", false); var scrap = Piece("Story_MapFragment", true);

        // red barriers nearby look like timber
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;

        // ---------- clear the clearing, the sight lines and the long view to the village ----------
        var padC = new[] { new Vector2(-1.2f, -0.6f), new Vector2(-8.4f, -9.4f), new Vector2(-9.0f, 3.6f) }; var padR = new[] { new Vector2(7.6f, 6.2f), new Vector2(3.9f, 3.6f), new Vector2(3.4f, 3.0f) };
        var focus = new[] { new Vector2(-9, 4), new Vector2(3.6f, 8.6f), new Vector2(-1.5f, -2), Pedestal, new Vector2(-1.5f, -11.5f), new Vector2(-4.5f, -5.5f), new Vector2(12, 0) };
        var iso = new Vector2(-0.7071f, -0.7071f); var view = (VillageAt - Pedestal).normalized; var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 45 || Mathf.Abs(q.y) > 45) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.Contains("Mush"); bool cut = false;
            for (int i = 0; i < 3; i++) { float m = tree ? 3.2f : -0.2f; var d = q - padC[i]; if ((d.x * d.x) / ((padR[i].x + m) * (padR[i].x + m)) + (d.y * d.y) / ((padR[i].y + m) * (padR[i].y + m)) < 1f) cut = true; }
            if (SegDist(q, new Vector2(-2f, -2.8f), Pedestal) < (tree ? 4f : 2.4f)) cut = true;
            if (Vector2.Distance(q, new Vector2(3.6f, 8.6f)) < (tree ? 4.5f : 2.0f)) cut = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float side = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 14f && side < 4.2f) cut = true; }
                if (SegDist(q, new Vector2(-19f, 12f), new Vector2(-8.5f, 3.5f)) < 4.5f) cut = true;                      // opening view
                float al = Vector2.Dot(q - Pedestal, view); if (al > -6f && al < 52f && Mathf.Abs((q.x - Pedestal.x) * view.y - (q.y - Pedestal.y) * view.x) < 4.0f + al * 0.12f) cut = true;   // village view
            }
            if (!tree && Vector2.Distance(q, new Vector2(-12.6f, 7.4f)) < 3.2f) cut = true;
            if (!tree && SegDist(q, Pedestal - view * 6f, Pedestal + view * 3f) < 2.4f) cut = true;
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // ---------- ground ----------
        var land = M("Greybox/GB_Landing_Dirt"); var padNames = new[] { "Clearing_Pad", "Marked_Spot_Pad", "Box_Pad" };
        for (int i = 0; i < 3; i++) Prim(PrimitiveType.Cylinder, padNames[i], area, W(padC[i], Y - 0.012f - i * 0.001f), new Vector3(padR[i].x * 2f, 0.008f, padR[i].y * 2f), Quaternion.identity, land).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // ---------- Beat 1 (opening) and Beat 3 (squat): the wooden map box beside the path ----------
        var b1 = Group("Beat1_Opening_MapBoxByPath", story); var boxAt = new Vector2(-9.2f, 3.4f);
        var b3 = Group("Beat3_Squat_PickUpMapBox", story); var pick = Pickup(b3, "Pickup_MapBox", boxAt, new Vector3(1.8f, 1.0f, 1.6f));
        MapBox(Group("Map_Box_Closed", pick), boxAt, 128f, false, wood, woodD, brass, paper);
        var opened = Group("Map_Box_Opened", b3); MapBox(opened, boxAt, 128f, true, wood, woodD, brass, paper); opened.gameObject.SetActive(false);
        foreach (var v in new[] { new Vector3(-8.9f, 2.2f, 0), new Vector3(-7.8f, 3.0f, 1), new Vector3(-8.2f, 4.6f, 2), new Vector3(-10.3f, 2.2f, 3) })
            Put(v.z < 2 ? fern : (v.z < 3 ? flowers : tuft), "Box_Plant", b1, v.x, v.y, R(0, 360), R(0.8f, 1.2f), false, false, 0.02f, 0.03f);

        // ---------- Beat 2 (arm raise): the missing fragment caught in a low branch under the great tree ----------
        var b2 = Group("Beat2_ArmRaise_FragmentInBranch", story);
        Vector3 root = W(7.6f, 3.1f, 11.6f), mid = W(5.6f, 2.75f, 10.1f), tip = W(3.2f, 2.35f, 8.4f);
        Beam("Limb_A", b2, root, mid, 0.42f, logM); Beam("Limb_B", b2, mid, tip, 0.22f, logM);
        Beam("Twig_A", b2, mid, mid + new Vector3(-0.2f, 0.8f, -0.7f), 0.12f, logM); Beam("Twig_B", b2, W(4.4f, 2.55f, 9.25f), W(3.6f, 3.05f, 9.6f), 0.1f, logM);
        foreach (var v in new[] { new Vector4(5.4f, 3.2f, 9.2f, 1.1f), new Vector4(3.5f, 3.0f, 9.5f, 0.8f), new Vector4(2.8f, 2.45f, 8.1f, 0.55f) }) Put(bushes[(int)(v.w * 10) % 3], "Leaves", b2, v.x, v.z, R(0, 360), v.w, false, false, v.y - v.w * 0.35f);
        var caught = Group("Fragment_In_Branch", b2);
        var hangAt = W(3.75f, 1.9f, 8.75f); var face = Quaternion.LookRotation(new Vector3(0.62f, 0.06f, 0.78f)) * Quaternion.Euler(0, 0, -12f);
        // the piece is cut from the whole picture, so shift it to hang centred where wanted, and show it on both sides
        var pieceCentre = new Vector3(0.28f, 0.28f, 0f);
        Sheet("Fragment_Front", caught, scrap, hangAt - face * Vector3.Scale(pieceCentre, new Vector3(1.7f, 1.28f, 1f)), face, 1.7f, 1.28f, mapPartial);
        var back = face * Quaternion.Euler(0, 180, 0);
        Sheet("Fragment_Back", caught, scrap, hangAt - back * Vector3.Scale(pieceCentre, new Vector3(1.7f, 1.28f, 1f)) - face * Vector3.forward * -0.006f, back, 1.7f, 1.28f, paper);
        Beam("Snag", caught, hangAt + Vector3.up * 0.3f, W(3.9f, 2.45f, 8.9f), 0.04f, rope);

        // ---------- Beat 4 (side bend): landmarks that match the map ----------
        var b4 = Group("Beat4_SideBend_CompareLandmarks", story);
        var stones = Group("Landmark_StandingStones", b4); int si = 0;
        foreach (var v in new[] { new Vector3(-3.6f, -11.6f, 2.5f), new Vector3(-1.5f, -12.3f, 3.2f), new Vector3(0.7f, -11.4f, 2.2f) })
        {
            var s = Put(rocks[(si * 2 + 1) % 5], "Standing_Stone_" + (++si), stones, v.x, v.y, si * 47f, 1.15f, false, true, 0.0f, 0.1f);
            if (s) { var b = B(s); var ls = s.transform.localScale; s.transform.localScale = new Vector3(ls.x, ls.y * v.z / Mathf.Max(0.1f, b.size.y), ls.z); s.transform.position += Vector3.up * (-0.15f - B(s).min.y); }
        }
        var symbol = Lit("M_Story_EmergencyRed", new Color(0.72f, 0.1f, 0.07f));      // painted trail mark
        for (int k = 0; k < 10; k++) { float a = k * Mathf.PI / 5f, a2 = (k + 1) * Mathf.PI / 5f; Beam("Carved_Mark", stones, W(-1.5f + Mathf.Cos(a) * 0.26f, 1.75f + Mathf.Sin(a) * 0.26f, -11.62f), W(-1.5f + Mathf.Cos(a2) * 0.26f, 1.75f + Mathf.Sin(a2) * 0.26f, -11.62f), 0.07f, symbol); }
        var post = day.Find("Village_Direction_Sign/Post");
        if (post)
        {
            var signM = Unlit("M_Story_VillageSign", new Color(0.92f, 0.88f, 0.82f), "T_Story_VillageSign.png");
            var at = post.position; var toVillage = new Vector3(0.99f, 0, -0.12f).normalized; var boardRot = Quaternion.LookRotation(Vector3.Cross(toVillage, Vector3.up));
            var centre = new Vector3(at.x, 2.45f, at.z) + toVillage * 1.4f;
            Prim(PrimitiveType.Cube, "Village_Board", b4, centre, new Vector3(2.5f, 0.8f, 0.14f), boardRot, wood);
            Prim(PrimitiveType.Cube, "Village_Board_Tip", b4, centre + toVillage * 1.25f, new Vector3(0.566f, 0.566f, 0.13f), boardRot * Quaternion.Euler(0, 0, 45), wood);
            var mirrored = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/Story_MirroredQuad.asset");
            foreach (var s in new[] { 1f, -1f })
            {
                var normal = (boardRot * Vector3.forward) * s;
                var q = Prim(PrimitiveType.Quad, s > 0 ? "Village_Face_A" : "Village_Face_B", b4, centre + normal * 0.075f, new Vector3(2.4f, 0.75f, 1f), Quaternion.LookRotation(-normal), signM);
                if (Vector3.Dot(q.transform.right, toVillage) < 0 && mirrored) q.GetComponent<MeshFilter>().sharedMesh = mirrored;
            }
        }

        // ---------- Beat 5 (leg raise): a rocky trail to the marked spot ----------
        var b5 = Group("Beat5_LegRaise_RockyTrail", story); var from = new Vector2(-2.4f, -3.0f); var to = new Vector2(-6.5f, -7.5f);
        var u = (to - from).normalized; var side2 = new Vector2(-u.y, u.x); float len = Vector2.Distance(from, to);
        for (int i = 0; i < 5; i++)
        {
            var q = from + u * (0.4f + i * (len - 0.8f) / 4f) + side2 * (i % 2 == 0 ? 0.38f : -0.38f);
            var s = Put(rocks[(i * 3) % 5], "Step_Rock_" + (i + 1), b5, q.x, q.y, R(0, 360), R(0.95f, 1.2f), false, false, Y);
            if (s) { var ls = s.transform.localScale; s.transform.localScale = new Vector3(ls.x, ls.y * Mathf.Min(1f, 0.24f / Mathf.Max(0.01f, B(s).size.y)), ls.z); s.transform.position += Vector3.up * (0.03f - B(s).min.y); }
        }
        for (int i = 0; i < 4; i++)
            foreach (var s in new[] { -1f, 1f })
            {
                var q = from + u * (0.5f + i * (len - 0.6f) / 3f) + side2 * (s * R(1.7f, 2.3f)); if (TrailDist(q) < 2.6f) continue;
                Put(rocks[rng.Next(5)], "Trail_Rock", b5, q.x, q.y, R(0, 360), R(0.8f, 1.6f), false, true, 0.0f, 0.18f);
            }
        for (int i = 0; i < 26; i++) { var q = from + u * R(0, len) + side2 * R(-1.2f, 1.2f); Put(rocks[rng.Next(5)], "Pebble", b5, q.x, q.y, R(0, 360), R(0.14f, 0.3f), false, false, Y, 0.04f); }
        foreach (var s in new[] { 45f, -45f }) Prim(PrimitiveType.Cube, "Marked_X", b5, W(-6.9f, 0.064f, -7.9f), new Vector3(1.4f, 0.012f, 0.28f), Quaternion.Euler(0, s, 0), Lit("M_Story_EmergencyRed", new Color(0.72f, 0.1f, 0.07f)));

        // ---------- the map stone at the marked spot (the greybox pedestal keeps its collider) ----------
        var table = Group("Map_Stone", area);
        for (int i = 0; i < 4; i++) { var o = Quaternion.Euler(0, i * 90 + 20, 0) * Vector3.forward * 0.5f; var s = Put(rocks[(i + 2) % 5], "Map_Stone_Base", table, Pedestal.x + o.x, Pedestal.y + o.z, i * 80f, 1.15f, false, false, 0.0f, 0.1f); if (s) { var ls = s.transform.localScale; s.transform.localScale = new Vector3(ls.x, ls.y * 1.2f / Mathf.Max(0.1f, B(s).size.y), ls.z); s.transform.position += Vector3.up * (-0.1f - B(s).min.y); } }
        var slab = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/Story_StoneSlab.asset");
        if (slab) { var g = Sheet("Map_Stone_Top", table, slab, W(Pedestal, 1.15f), Quaternion.Euler(0, 46f, 0), 1.35f, 1f, rocks[0].GetComponentInChildren<Renderer>().sharedMaterial); g.transform.localScale = new Vector3(1.5f, 1f, 1.5f); g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On; }
        // the map lies with its top towards the village
        float bearing = Mathf.Atan2(view.x, view.y) * Mathf.Rad2Deg; var flat = Quaternion.Euler(90, bearing, 0); const float mw = 2.2f, mh = 1.65f;

        // ---------- Beat 6 (jumping jacks): the signal lamp over the map ----------
        var b6 = Group("Beat6_JumpingJacks_SignalLamp", story); var lamp = Group("Signal_Lamp", b6); var postAt = new Vector2(-10.4f, -7.4f); lamp.position = W(postAt, 0);
        var aimAt = W(Pedestal, 1.3f); var headAt = W(new Vector2(-9.55f, -7.95f), 3.0f); var aim = (aimAt - headAt).normalized;
        Beam("Lamp_Post", lamp, W(postAt, 0), W(postAt, 3.15f), 0.24f, weather); Beam("Lamp_Arm", lamp, W(postAt, 3.1f), headAt + Vector3.up * 0.15f, 0.13f, weather);
        var headRot = Quaternion.FromToRotation(Vector3.up, aim);
        Prim(PrimitiveType.Cylinder, "Lamp_Hood", lamp, headAt, new Vector3(0.62f, 0.2f, 0.62f), headRot, metal);
        Prim(PrimitiveType.Sphere, "Lamp_Lens", lamp, headAt + aim * 0.2f, new Vector3(0.5f, 0.18f, 0.5f), headRot, Lit("M_Story_TowerGlassOff", new Color(0.27f, 0.33f, 0.36f)));
        var pc = lamp.gameObject.AddComponent<CapsuleCollider>(); pc.radius = 0.16f; pc.height = 3.1f; pc.center = new Vector3(0, 1.55f, 0);
        var lit = Group("Signal_Lamp_Lit", lamp);
        Prim(PrimitiveType.Sphere, "Lens_Glow", lit, headAt + aim * 0.22f, new Vector3(0.52f, 0.2f, 0.52f), headRot, Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f)));
        var halo = Additive("M_Story_Halo", new Color(1.6f, 1.05f, 0.35f, 0.75f), "T_Story_Halo.png"); Halo(lit, headAt + aim * 0.35f, 1.7f, halo);
        var pl = Group("Lamp_Light", lit); pl.position = aimAt + Vector3.up * 1.0f; var light = pl.gameObject.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, 0.78f, 0.38f); light.range = 6f; light.intensity = 9f; light.shadows = LightShadows.None;
        lit.gameObject.SetActive(false);

        // ---------- Beat 7 (closing frame): the map is put together and shows the way to the village ----------
        var b7 = Group("Beat7_Closing_CompletedMap", story);
        var partial = Group("Map_On_Stone_Torn", b7);
        Sheet("Torn_Map", partial, torn, W(Pedestal, 1.262f), flat, mw, mh, mapPartial);
        partial.gameObject.SetActive(false);
        var done = Group("Map_Completed", b7);
        Prim(PrimitiveType.Quad, "Completed_Map", done, W(Pedestal, 1.264f), new Vector3(mw, mh, 1f), flat, mapFull).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (int i = 0; i + 1 < Tear.Length; i++)       // the join stays visible where the piece was fitted back
        {
            Vector3 a = new Vector3((Tear[i].x - 0.5f) * mw, (Tear[i].y - 0.5f) * mh, -0.004f), b = new Vector3((Tear[i + 1].x - 0.5f) * mw, (Tear[i + 1].y - 0.5f) * mh, -0.004f);
            Beam("Join", done, W(Pedestal, 1.264f) + flat * a, W(Pedestal, 1.264f) + flat * b, 0.012f, woodL);
        }
        var shine = Group("Completed_Map_Highlight", done);
        Prim(PrimitiveType.Quad, "Lit_Map", shine, W(Pedestal, 1.272f), new Vector3(mw, mh, 1f), flat, mapGlow).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        shine.gameObject.SetActive(false); done.gameObject.SetActive(false);

        // ---------- planting ----------
        var plants = Group("Planting", area);
        for (int i = 0; i < 210; i++)
        {
            int k = i % 3; float a = R(0, 6.283f), d = R(0.97f, 1.32f); var q = padC[k] + new Vector2(Mathf.Cos(a) * padR[k].x * d, Mathf.Sin(a) * padR[k].y * d);
            if (TrailDist(q) < 2.4f || SegDist(q, from, to) < 1.8f || Vector2.Distance(q, postAt) < 0.8f || SegDist(q, boxAt, new Vector2(-12.6f, 6.2f)) < 1.5f) continue;
            if (i % 13 == 0 && SegDist(q, Pedestal - view * 6f, Pedestal + view * 9f) < 3.5f) continue;      // no bushes in the closing view
            Put(i % 7 == 0 ? flowers : (i % 13 == 0 ? bushes[i % 3] : (i % 9 == 0 ? fern : (i % 4 == 0 ? tall : tuft))), "Rim_Plant", plants, q.x, q.y, R(0, 360), R(0.7f, 1.4f), false, false, G(q.x, q.y), 0.04f);
        }
        for (int i = 0; i < 26; i++) { var q = new Vector2(8f, 12f) + new Vector2(R(-6f, 6f), R(-5.5f, 5.5f)); if (Vector2.Distance(q, new Vector2(3.4f, 8.4f)) < 2.0f || Vector2.Distance(q, new Vector2(8, 12)) < 2.0f) continue; Put(i % 3 == 0 ? fern : (i % 5 == 0 ? flowers : tuft), "Tree_Foot_Plant", plants, q.x, q.y, R(0, 360), R(0.8f, 1.4f), false, false, G(q.x, q.y), 0.05f); }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_Opening", new Vector2(-11.8f, 7.4f), boxAt);
        Anchor(spots, "Spot_Beat2_ReachFragment", new Vector2(2.4f, 6.8f), new Vector2(3.7f, 8.7f));
        Anchor(spots, "Spot_Beat3_PickUpBox", new Vector2(-10.55f, 4.45f), boxAt);
        Anchor(spots, "Spot_Beat4_Compare", new Vector2(-1.6f, -2.2f), new Vector2(0f, 6f));
        Anchor(spots, "Spot_Beat4_Look_GreatTree", new Vector2(-0.8f, -1.2f), new Vector2(8f, 12f));
        Anchor(spots, "Spot_Beat4_Look_Stones", new Vector2(-1.6f, -3.0f), new Vector2(-1.5f, -12f));
        Anchor(spots, "Spot_Beat5_RocksStart", from + new Vector2(0.5f, 0.5f), to);
        Anchor(spots, "Spot_Beat5_RocksEnd", to, Pedestal);
        Anchor(spots, "Spot_Beat6_JumpingJacks", new Vector2(-5.9f, -9.8f), Pedestal);
        Anchor(spots, "Spot_Beat7_ReadTheMap", Pedestal - view * 1.9f, VillageAt);
        StoryCam(cams, "Cam_D10_Opening", W(-13.3f, 3.0f, 8.2f), W(-8.7f, 0.4f, 3.0f), 45f);
        StoryCam(cams, "Cam_D10_Fragment", W(-0.8f, 2.9f, 3.6f), W(4.1f, 1.9f, 9.0f), 45f);
        StoryCam(cams, "Cam_D10_Landmarks", W(-9.5f, 6.5f, 4.5f), W(1.5f, 0.8f, -5.0f), 52f);
        StoryCam(cams, "Cam_D10_MapStone", W(-3.4f, 3.8f, -13.4f), W(-8.4f, 1.1f, -8.6f), 45f);
        var right = new Vector2(view.y, -view.x); var eye = W(Pedestal - view * 4.6f + right * 1.1f, 4.2f); var dir = Quaternion.Euler(8f, bearing - 5f, 0) * Vector3.forward;
        StoryCam(cams, "Cam_D10_Closing", eye, eye + dir * 10f, 60f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        EnvArtSigns.Fix();
        return "day10 built; cleared=" + cleared + " areaObjects=" + area.GetComponentsInChildren<Transform>().Length;
    }
}
#endif
