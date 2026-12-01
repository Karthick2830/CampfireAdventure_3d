#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 13 "The Riverside Market", laid out to the storyboard: the greybox stalls get timber counters
// and striped awnings over their kept colliders. No gameplay scripts or animations: later gameplay finds the props under
// Day_13_RiversideMarket/Story_Beats and switches the "before / after" objects.
// Re-runnable (rebuilds "Market_Area", "Story_Beats" and "Story_Cameras").
public static class EnvArtDay13
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const string Tex = "Assets/_Project/Art/Textures/Story/";
    const string VendorPrefab = "Assets/ToonyTinyPeople/TT_demo/prefabs/TT_demo_male_B.prefab";
    const float Y = 0.056f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;
    static readonly Vector2[] Trail = { new Vector2(-25f, 37.5f), new Vector2(-8.3f, 16.5f), new Vector2(0, 0), new Vector2(-9f, -13.5f), new Vector2(-28.8f, -32.5f) };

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
    static void Aim(Transform bone, Transform child, Vector3 dir) { if (bone && child) bone.rotation = Quaternion.FromToRotation(child.position - bone.position, dir.normalized) * bone.rotation; }
    // the vendor: posed (not animated), in an apron and straw hat; "arms" are right upper / lower, left upper / lower
    static Transform Vendor(Transform parent, string name, Vector3 pos, float yaw, Vector3[] arms, float headDown, Material apron, Material straw, Material band, out Transform rightHand, out Transform leftHand)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(P(VendorPrefab), parent); go.name = name; go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var an = go.GetComponentInChildren<Animator>(); var t = go.transform;
        System.Func<HumanBodyBones, Transform> bone = b => an.GetBoneTransform(b);
        System.Func<Vector3, Vector3> world = v => t.right * v.x + t.up * v.y + t.forward * v.z;
        var head = bone(HumanBodyBones.Head); Renderer skull = null; foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) if (r.name.StartsWith("head")) skull = r;
        if (head && skull)
        {
            var b = skull.bounds; var hat = Group("Straw_Hat", head); var crown = new Vector3(b.center.x, b.max.y - b.size.y * 0.12f, b.center.z) - t.forward * 0.03f; hat.position = crown;
            Prim(PrimitiveType.Cylinder, "Brim", hat, crown, new Vector3(b.size.x * 1.55f, 0.018f, b.size.x * 1.55f), t.rotation, straw);
            Prim(PrimitiveType.Cylinder, "Crown", hat, crown + Vector3.up * 0.11f, new Vector3(b.size.x * 0.92f, 0.11f, b.size.x * 0.92f), t.rotation, straw);
            Prim(PrimitiveType.Cylinder, "Band", hat, crown + Vector3.up * 0.05f, new Vector3(b.size.x * 0.95f, 0.028f, b.size.x * 0.95f), t.rotation, band);
        }
        var chest = bone(HumanBodyBones.Spine);
        if (chest)
        {
            var body = go.GetComponentInChildren<SkinnedMeshRenderer>().bounds; var a = Group("Apron", chest); float y = pos.y + 0.6f; a.position = W(0, 0, 0);
            float front = 0.19f; var c = new Vector3(pos.x, y, pos.z) + t.forward * front;
            Cube("Apron_Front", a, c, new Vector3(0.44f, 0.42f, 0.04f), t.rotation, apron); Cube("Apron_Pocket", a, c + t.forward * 0.025f + Vector3.down * 0.07f, new Vector3(0.24f, 0.11f, 0.02f), t.rotation, straw);
        }
        Aim(bone(HumanBodyBones.RightUpperArm), bone(HumanBodyBones.RightLowerArm), world(arms[0])); Aim(bone(HumanBodyBones.RightLowerArm), bone(HumanBodyBones.RightHand), world(arms[1]));
        Aim(bone(HumanBodyBones.LeftUpperArm), bone(HumanBodyBones.LeftLowerArm), world(arms[2])); Aim(bone(HumanBodyBones.LeftLowerArm), bone(HumanBodyBones.LeftHand), world(arms[3]));
        if (head) head.rotation = Quaternion.AngleAxis(headDown, t.right) * head.rotation;
        rightHand = bone(HumanBodyBones.RightHand); leftHand = bone(HumanBodyBones.LeftHand);
        var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.35f; col.height = 1.7f; col.center = new Vector3(0, 0.85f, 0);
        return t;
    }
    // a round basket heaped with one kind of fruit
    static void Basket(Transform p, Vector3 at, float r, Material weave, Material rim, Material fruit)
    {
        var g = Group("Fruit_Basket", p); g.position = at;
        Prim(PrimitiveType.Cylinder, "Basket", g, at + Vector3.up * r * 0.38f, new Vector3(r * 1.8f, r * 0.38f, r * 1.8f), Quaternion.identity, weave);
        Ring("Basket_Rim", g, at + Vector3.up * r * 0.78f, Vector3.right, Vector3.forward, r * 0.92f, r * 0.2f, rim, 12);
        for (int i = 0; i < 7; i++) { float a = i * Mathf.PI / 3f; var o = i == 6 ? Vector3.up * r * 0.3f : new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * 0.52f; Ball("Fruit", g, at + Vector3.up * r * 0.9f + o, Vector3.one * r * 0.62f, Quaternion.Euler(0, i * 40, 0), fruit); }
    }

    [MenuItem("Tools/Environment Art/Detail Day 13 Riverside Market")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay13_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_13_RiversideMarket").transform;
        var wp = GameObject.Find("WP_Day_13_RiversideMarket"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(1313);
        foreach (var n in new[] { "Market_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
        {
            bool hide = t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || t.name == "Stall_Marker_Yellow" || t.name == "Dock_Marker_Yellow";
            if (hide) foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;
            if (t.name == "Stall_Marker_Yellow" || t.name == "Dock_Marker_Yellow") foreach (var c in t.GetComponents<Collider>()) c.enabled = false;
        }
        var area = Group("Market_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal"); var rope = M("M_Env_PathLight");
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var weatherL = Lit("M_Story_WeatheredWoodLight", new Color(0.58f, 0.47f, 0.34f)); var logM = Lit("M_Story_CabinLog", new Color(0.5f, 0.35f, 0.22f));
        var red = Lit("M_Story_EmergencyRed", new Color(0.72f, 0.1f, 0.07f)); var green = Lit("M_Story_VegCabbage", new Color(0.55f, 0.76f, 0.34f)); var orange = Lit("M_Story_VegPumpkin", new Color(0.93f, 0.45f, 0.08f)); var bread = Lit("M_Story_Bread", new Color(0.85f, 0.58f, 0.24f));
        var cream = Lit("M_Story_Paper", new Color(0.93f, 0.89f, 0.8f)); var blue = Lit("M_Story_StoneBlue", new Color(0.38f, 0.5f, 0.62f)); var straw = Lit("M_Story_Straw", new Color(0.86f, 0.66f, 0.24f)); var burlap = Lit("M_Story_Burlap", new Color(0.66f, 0.52f, 0.32f));
        var plum = Lit("M_Story_Plum", new Color(0.48f, 0.2f, 0.45f)); var teal = Lit("M_Story_AwningTeal", new Color(0.16f, 0.55f, 0.55f)); var clay = Lit("M_Story_Clay", new Color(0.72f, 0.38f, 0.22f));
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var reed = P(Dir + "Env_Cover_Reed.prefab");
        var crate = P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab"); var barrel = P(FCP + "FCP_Barrel_Type1_Color1.prefab"); var sack = P(FCP + "FCP_SeedBag_Type1_Color1.prefab"); var lantern = P(FCP + "FCP_Lantern_Type1_Color1.prefab");
        System.Action<GameObject, Material> paint = (g, m) => { if (!g) return; foreach (var r in g.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = m; r.sharedMaterials = ms; } };

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;

        // ---------- clear the square and the sight lines ----------
        var focus = new[] { new Vector2(6, 4), new Vector2(10, 0), new Vector2(11, -6), new Vector2(3, -4), new Vector2(0, 0), new Vector2(6, -1), new Vector2(-4, -10) };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 36 || Mathf.Abs(q.y) > 40) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.Contains("Mush") || t.name.StartsWith("Tree"); bool cut = false;
            float m = tree ? 4f : 0.4f; if (q.x > -5.2f - m && q.x < 15.2f + m && q.y > -10.4f - m && q.y < 10.4f + m) cut = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float side = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 15f && side < 4.4f) cut = true; }
                if (SegDist(q, new Vector2(-14f, 10f), new Vector2(6f, 0f)) < 6.0f) cut = true;           // opening view
                if (SegDist(q, new Vector2(6f, 4f), new Vector2(-10f, -15f)) < 5.0f) cut = true;          // closing view
            }
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // ---------- ground: cobbled square with a timber edge, joined to the trail ----------
        var sq = day.Find("Market_Square");
        var cobbles = Lit("M_Story_Cobbles", new Color(0.94f, 0.88f, 0.8f)); cobbles.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_Story_Cobbles.png")); cobbles.SetTextureScale("_BaseMap", new Vector2(5f, 5f));
        if (sq) sq.GetComponent<Renderer>().sharedMaterial = cobbles;
        var edge = Group("Square_Edge", area);
        for (float x = -4.6f; x <= 14.8f; x += 1.3f) foreach (var z in new[] { -10.15f, 10.15f }) if (TrailDist(new Vector2(x, z)) > 3.2f) Cube("Kerb", edge, W(x, 0.09f, z), new Vector3(1.2f, 0.14f, 0.36f), Quaternion.Euler(0, R(-3, 3), 0), logM);
        for (float z = -9.4f; z <= 9.6f; z += 1.3f) foreach (var x in new[] { -5.15f, 15.15f }) if (TrailDist(new Vector2(x, z)) > 3.2f) Cube("Kerb", edge, W(x, 0.09f, z), new Vector3(0.36f, 0.14f, 1.2f), Quaternion.Euler(0, R(-3, 3), 0), logM);

        // ---------- stalls: plank counters, a lower shelf and striped awnings over the greybox colliders ----------
        var stalls = Group("Stall_Dressing", area);
        var spec = new[] { new { name = "Stall_01_Interactable", face = Vector3.back, a = red, goods = 0 }, new { name = "Vendor_Stall_02", face = Vector3.back, a = teal, goods = 1 }, new { name = "Vendor_Stall_03", face = Vector3.back, a = green, goods = 2 }, new { name = "Vendor_Stall_04", face = Vector3.left, a = plum, goods = 3 }, new { name = "Vendor_Stall_05", face = Vector3.left, a = orange, goods = 4 } };
        foreach (var sp in spec)
        {
            var s = day.Find(sp.name); if (!s) continue;
            foreach (Transform c in s) { var r = c.GetComponent<Renderer>(); if (r && (c.name == "Table" || c.name == "Canopy" || c.name == "Post")) r.enabled = false; }
            var g = Group(sp.name + "_Look", stalls); var f = sp.face; var side = Vector3.Cross(Vector3.up, f); var rot = Quaternion.LookRotation(f); var o = new Vector3(s.position.x, 0, s.position.z);
            System.Func<float, float, float, Vector3> at = (u, y, v) => o + side * u + Vector3.up * y + f * v;
            for (int i = 0; i < 8; i++) Cube("Counter_Plank", g, at(-1.14f + i * 0.325f, 0.46f, 0.52f), new Vector3(0.3f, 0.84f, 0.08f), rot, i % 2 == 0 ? weather : weatherL);
            Cube("Counter_Top", g, at(0, 0.93f, 0.02f), new Vector3(2.75f, 0.1f, 1.3f), rot, wood);
            foreach (var u in new[] { -1.27f, 1.27f }) Cube("Counter_End", g, at(u, 0.46f, -0.02f), new Vector3(0.08f, 0.84f, 1.1f), rot, weather);
            Cube("Lower_Shelf", g, at(0, 0.34f, 0.84f), new Vector3(2.6f, 0.07f, 0.55f), rot, weatherL); foreach (var u in new[] { -1.2f, 1.2f }) Beam("Shelf_Leg", g, at(u, 0f, 1.02f), at(u, 0.32f, 1.02f), 0.09f, weather);
            foreach (var u in new[] { -1.3f, 1.3f }) { Beam("Post_Back", g, at(u, 0, -0.9f), at(u, 3.0f, -0.9f), 0.17f, logM); Beam("Post_Front", g, at(u, 0, 0.9f), at(u, 2.5f, 0.9f), 0.17f, logM); }
            bool rolled = sp.goods == 2;      // this stall is already being packed away
            for (int i = 0; i < 8; i++)
            {
                float u = -1.47f + i * 0.42f; var m = i % 2 == 0 ? sp.a : cream;
                if (rolled) { Beam("Rolled_Awning", g, at(u - 0.2f, 3.0f, -0.85f), at(u + 0.2f, 3.0f, -0.85f), 0.42f, m); continue; }
                Vector3 back = at(u, 3.15f, -1.1f), front = at(u, 2.55f, 1.25f); var d = front - back;
                Cube("Awning_Stripe", g, (back + front) * 0.5f, new Vector3(0.42f, 0.07f, d.magnitude), Quaternion.LookRotation(d.normalized), m);
                Ball("Awning_Scallop", g, front + Vector3.down * 0.07f, new Vector3(0.4f, 0.26f, 0.08f), rot, m);
            }
            // remaining goods on the counter
            for (int i = 0; i < 4; i++)
            {
                var q = at(-0.95f + i * 0.62f, 0.98f, 0.12f);
                if (sp.goods == 0) Basket(g, q, 0.23f, straw, woodL, i % 2 == 0 ? red : green);
                else if (sp.goods == 1) { Ball("Loaf", g, q + Vector3.up * 0.1f, new Vector3(0.44f, 0.2f, 0.24f), rot * Quaternion.Euler(0, R(-30, 30), 0), bread); if (i % 2 == 0) Ball("Loaf", g, q + new Vector3(0.05f, 0.26f, 0), new Vector3(0.38f, 0.17f, 0.2f), rot * Quaternion.Euler(0, R(-40, 40), 0), bread); }
                else if (sp.goods == 2) { if (i > 1) continue; var c = Put(crate, "Packed_Crate", g, q.x - C.x, q.z - C.z, R(-15, 15), 0.6f, false, false, 0.98f); }
                else if (sp.goods == 3) { Ball("Pot", g, q + Vector3.up * 0.17f, new Vector3(0.34f, 0.36f, 0.34f), Quaternion.Euler(0, R(0, 90), 0), i % 2 == 0 ? clay : blue); Prim(PrimitiveType.Cylinder, "Pot_Neck", g, q + Vector3.up * 0.37f, new Vector3(0.16f, 0.05f, 0.16f), Quaternion.identity, i % 2 == 0 ? clay : blue); }
                else Basket(g, q, 0.22f, straw, woodL, i % 2 == 0 ? orange : plum);
            }
        }
        // goods packed up beside the rolled-up stall
        var packed = Group("Packed_Goods", area);
        var p0 = Put(crate, "Stacked_Crate", packed, 14.0f, 3.8f, 8, 1.0f, false, true); if (p0) { Put(crate, "Stacked_Crate_Top", packed, 14.0f, 3.8f, -20, 0.85f, false, false, B(p0).max.y - 0.02f); }
        Cube("Covering_Cloth", packed, W(14.0f, 1.52f, 3.8f), new Vector3(1.0f, 0.07f, 0.8f), Quaternion.Euler(6, 28, -5), cream);
        foreach (var v in new[] { new Vector2(14.2f, 5.3f), new Vector2(13.3f, 4.7f) }) paint(Put(sack, "Packed_Sack", packed, v.x, v.y, R(0, 360), 0.75f, true), burlap);

        var table = day.Find("Market_Table_Center");
        if (table)
        {
            table.GetComponent<Renderer>().enabled = false; var g = Group("Centre_Table_Look", stalls);
            for (int i = 0; i < 4; i++) Cube("Top_Plank", g, W(7f, 0.86f, -1.45f + i * 0.3f), new Vector3(2.45f, 0.08f, 0.28f), Quaternion.identity, i % 2 == 0 ? weather : weatherL);
            foreach (var x in new[] { 5.95f, 8.05f }) foreach (var z in new[] { -1.45f, -0.55f }) Beam("Table_Leg", g, W(x, 0, z), W(x, 0.85f, z), 0.14f, logM);
            Cube("Table_Runner", g, W(7f, 0.905f, -1f), new Vector3(0.7f, 0.015f, 1.28f), Quaternion.identity, red); foreach (var z in new[] { -1.65f, -0.35f }) Cube("Runner_Drop", g, W(7f, 0.74f, z), new Vector3(0.7f, 0.34f, 0.02f), Quaternion.identity, red);
            Basket(g, W(6.25f, 0.9f, -1.05f), 0.24f, straw, woodL, orange); Basket(g, W(7.75f, 0.9f, -0.9f), 0.22f, straw, woodL, plum);
            for (int i = 0; i < 3; i++) Ball("Melon", g, W(6.85f + i * 0.22f, 1.04f + (i == 1 ? 0.06f : 0f), -1.1f + (i % 2) * 0.28f), new Vector3(0.28f, 0.25f, 0.28f), Quaternion.Euler(0, i * 50, 0), i == 1 ? orange : green);
        }

        // ---------- Beat 1 (opening): the vendor packing away the remaining goods ----------
        var b1 = Group("Beat1_Opening_Vendor", story); Transform rh, lh;
        var vendor = Vendor(b1, "Vendor_Packing", W(6.3f, 0.07f, 2.4f), 286f,
            new[] { new Vector3(0.3f, -0.62f, 0.72f), new Vector3(-0.2f, 0.02f, 0.98f), new Vector3(-0.3f, -0.62f, 0.72f), new Vector3(0.2f, 0.02f, 0.98f) }, 8f, teal, straw, red, out rh, out lh);
        if (rh && lh)
        {
            var box = Group("Carried_Box", vendor); var mid = (rh.position + lh.position) * 0.5f + vendor.forward * 0.16f; box.position = mid;
            Cube("Box", box, mid, new Vector3(0.62f, 0.3f, 0.42f), vendor.rotation, weatherL); Cube("Box_Rim", box, mid + Vector3.up * 0.15f, new Vector3(0.66f, 0.05f, 0.46f), vendor.rotation, woodD);
            for (int i = 0; i < 5; i++) Ball("Fruit", box, mid + Vector3.up * 0.22f + vendor.right * (-0.22f + i * 0.11f) + vendor.forward * R(-0.08f, 0.08f), Vector3.one * 0.15f, Quaternion.identity, i % 2 == 0 ? red : green);
        }

        // ---------- Beat 2 (arm raise): the market banner waiting to be hung ----------
        var b2 = Group("Beat2_ArmRaise_MarketBanner", story); var frame = Group("Banner_Posts", b2);
        const float bz = 4.5f;
        foreach (var x in new[] { 2.2f, 9.8f }) { Beam("Banner_Post", frame, W(x, 0, bz), W(x, 3.9f, bz), 0.2f, logM); Ball("Post_Knob", frame, W(x, 3.98f, bz), Vector3.one * 0.3f, Quaternion.identity, straw); var pc = Group("Post_Collider", frame); pc.position = W(x, 1.5f, bz); var cc = pc.gameObject.AddComponent<CapsuleCollider>(); cc.radius = 0.12f; cc.height = 3f; }
        var bannerM = Unlit("M_Story_MarketBanner", new Color(0.92f, 0.88f, 0.84f), "T_Story_MarketBanner.png");
        System.Action<Transform, Vector3, float, float, float> banner = (g, centre, w, h, roll) =>
        {
            foreach (var s in new[] { 1f, -1f })
            {
                var q = Prim(PrimitiveType.Quad, s > 0 ? "Banner_Front" : "Banner_Back", g, centre + new Vector3(0, 0, -0.012f * s), new Vector3(w, h, 1), Quaternion.Euler(0, s > 0 ? 0 : 180, s > 0 ? roll : -roll), bannerM);
                q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        };
        var loose = Group("Banner_Loose", b2);
        // still tied at the right post, sagging down towards the left
        var tie = W(9.65f, 3.55f, bz); const float bw = 6.6f, bh = 1.15f; const float droop = 19f; var sag = Quaternion.Euler(0, 0, droop) * Vector3.left; var downDir = Quaternion.Euler(0, 0, droop) * Vector3.down;
        banner(loose, tie + sag * (bw * 0.5f) + downDir * (bh * 0.5f), bw, bh, droop);
        Beam("Tie_Cord", loose, W(9.8f, 3.7f, bz), tie, 0.04f, rope); Beam("Loose_Cord", loose, tie + sag * bw, tie + sag * (bw + 0.1f) + Vector3.down * 0.7f, 0.04f, rope); Beam("Spare_Cord", loose, W(2.2f, 3.75f, bz), W(2.35f, 2.7f, bz - 0.05f), 0.04f, rope);
        var hung = Group("Banner_Hung", b2); banner(hung, W(6f, 2.98f, bz), 6.9f, 1.15f, 0f);
        foreach (var x in new[] { -1f, 1f }) Beam("Tie_Cord", hung, W(6f + x * 3.8f, 3.72f, bz), W(6f + x * 3.42f, 3.52f, bz), 0.04f, rope);
        hung.gameObject.SetActive(false);

        // ---------- Beat 3 (squat): fruit baskets to arrange on the lower shelf ----------
        var b3 = Group("Beat3_Squat_FruitBaskets", story);
        var spots3 = new[] { new Vector2(9.4f, 1.7f), new Vector2(9.3f, 0.45f), new Vector2(9.5f, -0.8f) };
        var fruit = new[] { red, green, orange };
        for (int i = 0; i < 3; i++) Basket(Pickup(b3, "Pickup_FruitBasket_" + (i + 1), spots3[i], new Vector3(1.0f, 0.8f, 1.0f)), W(spots3[i], 0.07f), 0.32f, straw, woodL, fruit[i]);
        var arranged = Group("Shelf_Arranged", b3);
        for (int i = 0; i < 3; i++) Basket(arranged, W(11.16f, 0.38f, 0.82f - i * 0.82f), 0.28f, straw, woodL, fruit[i]);
        arranged.gameObject.SetActive(false);

        // ---------- Beat 4 (side bend): goods hanging on both sides of the pottery stall ----------
        var b4 = Group("Beat4_SideBend_InspectStall", story);
        foreach (var s in new[] { -1f, 1f })
        {
            var g = Group(s > 0 ? "Side_Goods_Left" : "Side_Goods_Right", b4); float z = -6f + s * 1.75f; var top = W(10.9f, 2.35f, z);
            Beam("Hanging_Rail", g, W(11.15f, 2.4f, -6f + s * 1.35f), top + Vector3.up * 0.05f, 0.08f, woodD);
            if (s > 0) { Beam("String", g, top, top + Vector3.down * 1.0f, 0.04f, rope); for (int i = 0; i < 7; i++) Ball("Onion", g, top + new Vector3(i % 2 == 0 ? 0.07f : -0.07f, -0.28f - i * 0.12f, 0), new Vector3(0.2f, 0.18f, 0.2f), Quaternion.identity, i % 3 == 0 ? plum : cream); }
            else for (int i = 0; i < 3; i++) { var c = top + Vector3.down * (0.4f + i * 0.38f) + new Vector3(0, 0, (i - 1) * 0.16f); Beam("String", g, top, c, 0.025f, rope); Prim(PrimitiveType.Cylinder, "Hanging_Pan", g, c, new Vector3(0.38f, 0.035f, 0.38f), Quaternion.Euler(0, 0, 90), i == 1 ? clay : metal); }
        }

        // ---------- Beat 5 (leg raise): boxes and goods in the way across the square ----------
        var b5 = Group("Beat5_LegRaise_BoxesAndGoods", story); var from = new Vector2(1.2f, -2.6f); var to = new Vector2(4.8f, -7.6f);
        var u2 = (to - from).normalized; float len = Vector2.Distance(from, to); var yaw2 = Mathf.Atan2(u2.x, u2.y) * Mathf.Rad2Deg;
        for (int i = 0; i < 5; i++)
        {
            var q = from + u2 * (0.6f + i * (len - 1.2f) / 4f); var rot = Quaternion.Euler(0, yaw2 + R(-16f, 16f), 0); var g = Group("Obstacle_" + (i + 1), b5); g.position = W(q, 0);
            if (i % 3 == 0) { Cube("Flat_Box", g, W(q, 0.22f), new Vector3(1.35f, 0.28f, 0.5f), rot, weatherL); foreach (var e in new[] { -0.55f, 0.55f }) Cube("Box_Band", g, W(q, 0.22f) + rot * new Vector3(e, 0, 0), new Vector3(0.1f, 0.31f, 0.53f), rot, woodD); }
            else if (i % 3 == 1) { var side = rot * Vector3.right * 0.7f; Beam("Rolled_Rug", g, W(q, 0.22f) - side, W(q, 0.22f) + side, 0.34f, i == 1 ? red : teal); foreach (var e in new[] { -0.45f, 0.45f }) Ring("Rug_Tie", g, W(q, 0.22f) + rot * new Vector3(e, 0, 0), Vector3.up, rot * Vector3.forward, 0.178f, 0.03f, rope, 10); }
            else for (int k = -2; k <= 2; k++) Ball("Melon", g, W(q, 0.2f) + rot * new Vector3(k * 0.29f, 0, R(-0.06f, 0.06f)), new Vector3(0.3f, 0.27f, 0.3f), rot, k % 2 == 0 ? green : orange);
        }

        // ---------- Beat 6 (jumping jacks): the market's decorative lights ----------
        var b6 = Group("Beat6_JumpingJacks_MarketLights", story); var strings = Group("Light_Strings", b6); var on = Group("Market_Lights_Lit", b6);
        var posts = new[] { new Vector2(-3.8f, -9.2f), new Vector2(13.9f, -9.3f), new Vector2(13.9f, 9.2f), new Vector2(1.0f, 9.4f) };
        foreach (var q in posts) { Beam("Light_Post", strings, W(q, 0), W(q, 4.9f), 0.18f, logM); var pc = Group("Post_Collider", strings); pc.position = W(q, 1.6f); var cc = pc.gameObject.AddComponent<CapsuleCollider>(); cc.radius = 0.11f; cc.height = 3.2f; }
        var runs = new[] { new[] { 0, 2 }, new[] { 1, 3 }, new[] { 0, 1 } };
        var dim = Lit("M_Story_BulbOff", new Color(0.78f, 0.74f, 0.58f));
        var glows = new[] { Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f)), Unlit("M_Story_PartyRed", new Color(4.5f, 0.5f, 0.4f)), Unlit("M_Story_MarketGreen", new Color(0.55f, 2.6f, 0.35f)) };
        var haloGold = Additive("M_Story_Halo", new Color(1.6f, 1.05f, 0.35f, 0.75f), "T_Story_Halo.png");
        int bulbs = 0;
        foreach (var run in runs)
        {
            Vector3 a = W(posts[run[0]], 4.8f), b = W(posts[run[1]], 4.8f); var prev = a; int n = Mathf.RoundToInt(Vector3.Distance(a, b) / 1.35f);
            for (int i = 1; i <= n; i++)
            {
                float t = (float)i / n; var q = Vector3.Lerp(a, b, t) + Vector3.down * (0.7f * 4f * t * (1 - t));
                Beam("Wire", strings, prev, q, 0.028f, woodD); prev = q; if (i == n) break;
                var c = q + Vector3.down * 0.17f; Ball("Bulb", strings, c, new Vector3(0.15f, 0.2f, 0.15f), Quaternion.identity, dim);
                Ball("Bulb_Glow", on, c, new Vector3(0.23f, 0.3f, 0.23f), Quaternion.identity, glows[bulbs % 3]); if (bulbs % 3 == 0) Halo(on, c, 1.1f, haloGold); bulbs++;
            }
        }
        var ml = Group("Market_Light", on); ml.position = W(5f, 3.2f, -1f); var light = ml.gameObject.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, 0.76f, 0.4f); light.range = 13f; light.intensity = 16f; light.shadows = LightShadows.None;
        on.gameObject.SetActive(false);

        // ---------- Beat 7 (closing frame): the vendor points the way to the old countryside road ----------
        var b7 = Group("Beat7_Closing_Directions", story);
        var point = Vendor(b7, "Vendor_Pointing", W(1.7f, 0.07f, -2.7f), 318f,
            new[] { new Vector3(0.5f, -0.84f, 0.15f), new Vector3(0.25f, -0.9f, 0.35f), new Vector3(-0.97f, 0.1f, 0.2f), new Vector3(-0.97f, 0.18f, 0.16f) }, 0f, teal, straw, red, out rh, out lh);
        point.gameObject.SetActive(false);
        var signAt = new Vector2(-0.7f, -7.0f); var toRoad = new Vector3(-0.9f, 0, -0.43f).normalized; var sp0 = Group("OldRoad_Signpost", b7); sp0.position = W(signAt, 0);
        Beam("Signpost", sp0, W(signAt, 0), W(signAt, 2.5f), 0.26f, weather);
        var signM = Unlit("M_Story_OldRoadSign", new Color(0.92f, 0.88f, 0.82f), "T_Story_OldRoadSign.png");
        var boardRot = Quaternion.LookRotation(Vector3.Cross(toRoad, Vector3.up)); var centreS = W(signAt, 2.1f) + toRoad * 1.2f;
        Cube("Board", sp0, centreS, new Vector3(2.2f, 0.74f, 0.14f), boardRot, wood); Cube("Board_Tip", sp0, centreS + toRoad * 1.1f, new Vector3(0.52f, 0.52f, 0.13f), boardRot * Quaternion.Euler(0, 0, 45), wood);
        var mirrored = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/Story_MirroredQuad.asset");
        foreach (var s in new[] { 1f, -1f })
        {
            var normal = (boardRot * Vector3.forward) * s; var q = Prim(PrimitiveType.Quad, s > 0 ? "Face_A" : "Face_B", sp0, centreS + normal * 0.075f, new Vector3(2.1f, 0.68f, 1f), Quaternion.LookRotation(-normal), signM);
            if (Vector3.Dot(q.transform.right, toRoad) < 0 && mirrored) q.GetComponent<MeshFilter>().sharedMesh = mirrored;      // swapped for the back texture below
        }
        var sc = sp0.gameObject.AddComponent<CapsuleCollider>(); sc.radius = 0.16f; sc.height = 2.5f; sc.center = new Vector3(0, 1.25f, 0);

        // ---------- the riverside: dock planks, posts and goods ----------
        var dock = day.Find("Riverside_Dock");
        if (dock)
        {
            dock.GetComponent<Renderer>().sharedMaterial = woodD; var dd = Group("Dock_Dressing", area);
            for (int i = 0; i < 24; i++) Cube("Dock_Plank", dd, W(14.4f + i * 0.58f, 0.595f, -2f + R(-0.05f, 0.05f)), new Vector3(0.52f, 0.06f, 2.7f), Quaternion.Euler(0, R(-2, 2), 0), i % 3 == 0 ? weatherL : weather);
            for (int i = 0; i < 6; i++) foreach (var z in new[] { -3.45f, -0.55f }) { var x = 15f + i * 2.5f; Beam("Dock_Post", dd, W(x, -0.2f, z), W(x, 1.15f, z), 0.26f, logM); if (i > 0) Beam("Dock_Rope", dd, W(x - 2.5f, 1.0f, z), W(x, 1.0f, z), 0.05f, rope); }
            Put(barrel, "Dock_Barrel", dd, 17.2f, -2.9f, 0, 1.0f, true, false, 0.62f); Put(crate, "Dock_Crate", dd, 24.6f, -1.2f, 14, 0.9f, false, false, 0.62f);
            var l = Put(lantern, "Dock_Lantern", dd, 27.4f, -0.55f, 0, 0.75f, true, false, 1.15f);
        }
        var bank = Group("River_Edge", area);
        for (float z = -17f; z <= 17f; z += 1.0f) { if (z > -4.8f && z < 0.8f) continue; float x = 15.8f + R(0f, 1.4f) + Mathf.Max(0, z - 6f) * -0.12f; Put(rng.NextDouble() < 0.55 ? reed : tall, "River_Plant", bank, x, z, R(0, 360), R(0.7f, 1.4f), false, false, G(x, z), 0.05f); }
        var plants = Group("Planting", area);
        for (int i = 0; i < 150; i++)
        {
            var q = new Vector2(R(-11f, 15f), R(-18f, 17f)); if (q.x > -5.8f && q.x < 15.6f && Mathf.Abs(q.y) < 10.9f) continue;
            if (TrailDist(q) < 3.6f || Vector2.Distance(q, signAt) < 1.2f) continue;
            Put(i % 6 == 0 ? flowers : (i % 13 == 0 ? bushes[i % 3] : (i % 5 == 0 ? tall : tuft)), "Edge_Plant", plants, q.x, q.y, R(0, 360), R(0.7f, 1.3f), false, false, G(q.x, q.y), 0.04f);
        }
        for (int i = 0; i < 4; i++) { var x = -3.9f; var z = 5.6f + i * 1.15f; if (TrailDist(new Vector2(x, z)) < 3.0f) continue; Put(flowers, "Square_Flowers", plants, x, z, R(0, 360), 0.9f, false, false, 0.07f); }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_Arrive", new Vector2(-2.6f, 3.0f), new Vector2(6.3f, 2.4f));
        Anchor(spots, "Spot_Beat2_HangBanner", new Vector2(2.9f, 3.2f), new Vector2(2.9f, 5f));
        Anchor(spots, "Spot_Beat3_ArrangeBaskets", new Vector2(8.15f, 0.6f), new Vector2(11f, 0f));
        Anchor(spots, "Spot_Beat4_InspectStall", new Vector2(10.0f, -6.0f), new Vector2(12f, -6f));
        Anchor(spots, "Spot_Beat5_BoxesStart", from + new Vector2(-0.2f, 0.5f), to);
        Anchor(spots, "Spot_Beat5_BoxesEnd", to + new Vector2(0.15f, -0.35f), new Vector2(10f, -8f));
        Anchor(spots, "Spot_Beat6_JumpingJacks", new Vector2(4.0f, 1.0f), new Vector2(-2f, -4f));
        Anchor(spots, "Spot_Beat7_AskDirections", new Vector2(0.1f, -0.9f), new Vector2(1.7f, -2.7f));
        StoryCam(cams, "Cam_D13_Opening", W(-7.6f, 5.6f, -1.6f), W(8.0f, 0.8f, 0.6f), 55f);
        StoryCam(cams, "Cam_D13_Banner", W(0.6f, 3.0f, -4.4f), W(6.0f, 2.4f, 4.6f), 50f);
        StoryCam(cams, "Cam_D13_Baskets", W(6.6f, 3.0f, 3.5f), W(10.4f, 0.3f, -0.1f), 48f);
        StoryCam(cams, "Cam_D13_Stall", W(6.5f, 3.4f, -4.1f), W(11.4f, 1.2f, -6.0f), 46f);
        StoryCam(cams, "Cam_D13_Boxes", W(-2.6f, 3.6f, -2.2f), W(3.8f, 0.2f, -5.8f), 46f);
        StoryCam(cams, "Cam_D13_Lights", W(-8.5f, 5.5f, -4.5f), W(7.0f, 2.2f, 0.0f), 55f);
        StoryCam(cams, "Cam_D13_Closing", W(1.2f, 2.9f, 3.4f), W(-2.4f, 1.1f, -5.0f), 52f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        EnvArtSigns.Fix();
        return "day13 built; cleared=" + cleared + " bulbs=" + bulbs;
    }
}
#endif
