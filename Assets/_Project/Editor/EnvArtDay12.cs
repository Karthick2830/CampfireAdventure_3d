#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 12 "The Broken Cart", laid out to the storyboard: the greybox wagon bed is raised onto wheels,
// tipped on the corner that lost one. No gameplay scripts or animations: later gameplay finds the props under
// Day_12_BrokenCart/Story_Beats and switches the "before / after" objects.
// Re-runnable (rebuilds "Cart_Area", "Story_Beats" and "Story_Cameras"). Greybox colliders are kept.
public static class EnvArtDay12
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const string Tex = "Assets/_Project/Art/Textures/Story/";
    const string VillagerPrefab = "Assets/ToonyTinyPeople/TT_demo/prefabs/TT_demo_female.prefab";
    const float Y = 0.056f, Lift = 0.52f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;
    static readonly Vector2 CartAt = new Vector2(7f, -1f);
    static readonly Vector2[] Trail = { new Vector2(19.2f, 38.3f), new Vector2(6f, 16.5f), new Vector2(0, 0), new Vector2(9f, -13.5f), new Vector2(26.5f, -37.5f) };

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
    static Material Unlit(string name, Color c) { return Mat(name, "Universal Render Pipeline/Unlit", c); }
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
    // a posed (not animated) villager; "arms" are right upper / lower, left upper / lower in the person's own space
    static Transform Villager(Transform parent, string name, Vector3 pos, float yaw, Vector3[] arms, float headDown, float lean, out Transform rightHand, out Transform leftHand)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(P(VillagerPrefab), parent); go.name = name; go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("w_")) r.gameObject.SetActive(false);      // the model comes holding a knife
        var an = go.GetComponentInChildren<Animator>(); var t = go.transform;
        System.Func<HumanBodyBones, Transform> bone = b => an.GetBoneTransform(b);
        System.Func<Vector3, Vector3> world = v => t.right * v.x + t.up * v.y + t.forward * v.z;
        var spine = bone(HumanBodyBones.Spine); if (spine) spine.rotation = Quaternion.AngleAxis(lean, t.right) * spine.rotation;
        Aim(bone(HumanBodyBones.RightUpperArm), bone(HumanBodyBones.RightLowerArm), world(arms[0])); Aim(bone(HumanBodyBones.RightLowerArm), bone(HumanBodyBones.RightHand), world(arms[1]));
        Aim(bone(HumanBodyBones.LeftUpperArm), bone(HumanBodyBones.LeftLowerArm), world(arms[2])); Aim(bone(HumanBodyBones.LeftLowerArm), bone(HumanBodyBones.LeftHand), world(arms[3]));
        var head = bone(HumanBodyBones.Head); if (head) head.rotation = Quaternion.AngleAxis(headDown, t.right) * head.rotation;
        rightHand = bone(HumanBodyBones.RightHand); leftHand = bone(HumanBodyBones.LeftHand);
        var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.35f; col.height = 1.7f; col.center = new Vector3(0, 0.85f, 0);
        return t;
    }

    [MenuItem("Tools/Environment Art/Detail Day 12 Broken Cart")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay12_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_12_BrokenCart").transform;
        var wp = GameObject.Find("WP_Day_12_BrokenCart"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(1212);
        foreach (var n in new[] { "Cart_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || t.name == "Cart_Interactable_Yellow")
            { foreach (var r in t.GetComponents<Renderer>()) r.enabled = false; if (t.name == "Cart_Interactable_Yellow") foreach (var c in t.GetComponents<Collider>()) c.enabled = false; }
        var area = Group("Cart_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal"); var rope = M("M_Env_PathLight");
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var weatherL = Lit("M_Story_WeatheredWoodLight", new Color(0.58f, 0.47f, 0.34f));
        var red = Lit("M_Story_EmergencyRed", new Color(0.72f, 0.1f, 0.07f)); var apple = Lit("M_Story_VegCabbage", new Color(0.55f, 0.76f, 0.34f)); var bread = Lit("M_Story_Bread", new Color(0.85f, 0.58f, 0.24f));
        var cloth = Lit("M_Story_Paper", new Color(0.93f, 0.89f, 0.8f)); var blue = Lit("M_Story_StoneBlue", new Color(0.38f, 0.5f, 0.62f)); var brass = Lit("M_Story_Brass", new Color(0.92f, 0.68f, 0.22f));
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab");
        var sack = P(FCP + "FCP_SeedBag_Type1_Color1.prefab"); var crate = P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab"); var bottle = P(FCP + "FCP__Bottle_Type1_Color1.prefab"); var wheelPf = P(FCP + "FCP_WagonWheel_Type1_Color1.prefab");
        var burlap = Lit("M_Story_Burlap", new Color(0.66f, 0.52f, 0.32f));
        System.Action<GameObject, Material> paint = (g, m) => { if (!g) return; foreach (var r in g.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = m; r.sharedMaterials = ms; } };

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;

        // ---------- clear the roadside and the sight lines ----------
        var padC = new Vector2(5.4f, -0.8f); var padR = new Vector2(6.6f, 6.8f);
        var focus = new[] { CartAt, new Vector2(5.7f, 0.9f), new Vector2(4.5f, -2.5f), new Vector2(2.5f, -3.5f), new Vector2(9.5f, 1.5f), new Vector2(10.2f, -2.5f), new Vector2(9f, 3.5f) };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 36 || Mathf.Abs(q.y) > 40) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.Contains("Mush") || t.name.StartsWith("Tree"); bool cut = false;
            float m = tree ? 3.8f : -0.2f; var dp = q - padC; if ((dp.x * dp.x) / ((padR.x + m) * (padR.x + m)) + (dp.y * dp.y) / ((padR.y + m) * (padR.y + m)) < 1f) cut = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float side = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 15f && side < 4.4f) cut = true; }
                if (SegDist(q, new Vector2(-7f, -11f), new Vector2(7f, 0f)) < 5.5f) cut = true;            // opening view
                if (SegDist(q, new Vector2(-3f, -3f), new Vector2(10f, 3f)) < 4.5f) cut = true;            // closing view
            }
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        Prim(PrimitiveType.Cylinder, "Roadside_Pad", area, W(padC, Y - 0.012f), new Vector3(padR.x * 2f, 0.008f, padR.y * 2f), Quaternion.identity, M("Greybox/GB_Landing_Dirt")).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // ---------- the cart: bed on three wheels, tipped on the corner that lost the fourth ----------
        var cart = day.Find("Broken_Cart"); var bed = cart ? cart.Find("Visual_Wagon") : null; var lying = cart ? cart.Find("Visual_Wheel_Lying") : null;
        var yawR = Quaternion.Euler(0, 120f, 0); Vector3 ax = yawR * Vector3.right, az = yawR * Vector3.forward;        // bed length and width axes
        var at = W(CartAt, 0);
        var tilt = yawR * Quaternion.Euler(-8f, 0f, -6.5f);                   // low at the +length, -width corner
        if (bed) { bed.rotation = tilt; bed.position = at + Vector3.up * (Lift - 0.06f); }
        System.Func<float, float, float, Vector3> onBed = (x, y, z) => at + Vector3.up * (Lift - 0.06f) + tilt * new Vector3(x, y, z);
        var wheels = Group("Cart_Wheels", area);
        foreach (var v in new[] { new Vector2(1.35f, 1.52f), new Vector2(-1.35f, 1.52f), new Vector2(-1.35f, -1.52f) })
        {
            var w = (GameObject)PrefabUtility.InstantiatePrefab(wheelPf, wheels); w.name = "Wheel"; var hub = at + ax * v.x + az * v.y + Vector3.up * 0.63f; w.transform.SetPositionAndRotation(hub, yawR);
            foreach (var c in w.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            Beam("Axle", wheels, hub, onBed(v.x, 0.25f, v.y * 0.6f), 0.14f, woodD);
        }
        var stub = onBed(1.35f, 0.1f, -1.2f);
        Beam("Bare_Axle", wheels, onBed(1.35f, 0.2f, -0.6f), stub + (-az) * 0.5f + Vector3.down * 0.08f, 0.16f, woodD); Ring("Axle_Band", wheels, stub + (-az) * 0.36f + Vector3.down * 0.06f, ax, Vector3.up, 0.12f, 0.05f, metal, 10);
        var prop = onBed(1.7f, 0f, -0.9f); Put(rocks[1], "Resting_Stone", wheels, prop.x - C.x, prop.z - C.z, 30, 0.75f, false, false, 0.0f, 0.1f);
        // load still on the bed
        foreach (var v in new[] { new Vector3(-1.1f, 0.4f, 0.25f), new Vector3(-0.2f, 0.45f, -0.35f) }) { var g = Put(crate, "Cart_Load", wheels, 0, 0, 0, 0.9f); if (g) { g.transform.rotation = tilt * Quaternion.Euler(0, R(-20, 20), 0); var b = B(g); g.transform.position += onBed(v.x, v.y + 0.25f, v.z) - b.center; } }
        var bagOn = Put(sack, "Cart_Sack", wheels, 0, 0, 0, 0.8f, true); if (bagOn) { paint(bagOn, burlap); var b = B(bagOn); bagOn.transform.position += onBed(0.75f, 0.75f, 0.3f) - b.center; bagOn.transform.rotation = tilt * Quaternion.Euler(0, 40, 22); }

        // ---------- Beat 1 (opening): the villager struggling beside the cart ----------
        var b1 = Group("Beat1_Opening_Villager", story); Transform rh, lh;
        var struggle = Villager(b1, "Villager_Struggling", W(5.35f, 0.06f, 1.45f), 190f,
            new[] { new Vector3(0.3f, -0.45f, 0.85f), new Vector3(0.0f, -0.15f, 0.99f), new Vector3(-0.75f, 0.15f, 0.45f), new Vector3(0.45f, 0.85f, 0.1f) }, 10f, 9f, out rh, out lh);

        // ---------- Beat 2 (arm raise): the loose handle ----------
        var b2 = Group("Beat2_ArmRaise_LooseHandle", story);
        var down = Group("Handle_Loose", b2); var lifted = Group("Handle_Lifted", b2);
        var rootL = onBed(-2.05f, 0.25f, 0.55f); var rootR = onBed(-2.05f, 0.25f, -0.55f); var north = -ax;
        Beam("Shaft_Fixed", area, rootL, rootL + north * 1.9f + Vector3.up * 0.06f, 0.15f, weather);
        var endDown = rootR + north * 1.75f; endDown.y = 0.14f; Beam("Shaft", down, rootR, endDown, 0.16f, weatherL); Beam("Grip", down, endDown - az * 0.35f, endDown + az * 0.35f, 0.13f, woodD);
        Ring("Broken_Strap", down, rootR + north * 0.12f, az, Vector3.up, 0.16f, 0.045f, rope, 10); Beam("Strap_End", down, rootR + north * 0.12f + Vector3.down * 0.15f, rootR + north * 0.3f + Vector3.down * 0.62f, 0.04f, rope);
        var endUp = rootR + north * 1.9f + Vector3.up * 0.06f; Beam("Shaft", lifted, rootR, endUp, 0.16f, weatherL); Beam("Grip", lifted, (rootL + north * 1.9f + Vector3.up * 0.06f), endUp, 0.13f, woodD);
        lifted.gameObject.SetActive(false);

        // ---------- Beat 3 (squat): supplies spilled onto the road ----------
        var b3 = Group("Beat3_Squat_SpilledSupplies", story);
        var spots3 = new[] { new Vector2(2.7f, -5.2f), new Vector2(1.9f, -1.5f), new Vector2(2.9f, 0.5f), new Vector2(0.9f, -6.7f) };
        var s1 = Pickup(b3, "Pickup_Supply_1_Sacks", spots3[0], new Vector3(1.4f, 0.8f, 1.4f));
        var a1 = Put(sack, "Sack", s1, spots3[0].x, spots3[0].y, 30, 0.75f, true); paint(a1, burlap); var a2 = Put(sack, "Sack_Tipped", s1, spots3[0].x + 0.55f, spots3[0].y - 0.35f, 120, 0.6f, true); paint(a2, burlap); if (a2) { a2.transform.rotation = Quaternion.Euler(78, 120, 0); var b = B(a2); a2.transform.position += Vector3.up * (Y - b.min.y); }
        var s2 = Pickup(b3, "Pickup_Supply_2_Fruit", spots3[1], new Vector3(1.4f, 0.6f, 1.4f));
        for (int i = 0; i < 9; i++) { var q = spots3[1] + new Vector2(R(-0.55f, 0.55f), R(-0.55f, 0.55f)); Ball("Apple", s2, W(q, Y + 0.12f), Vector3.one * R(0.2f, 0.27f), Quaternion.Euler(0, R(0, 360), 0), i % 3 == 0 ? apple : red); Beam("Apple_Stem", s2, W(q, Y + 0.22f), W(q, Y + 0.3f), 0.03f, woodD); }
        var s3 = Pickup(b3, "Pickup_Supply_3_Bread", spots3[2], new Vector3(1.4f, 0.6f, 1.4f));
        for (int i = 0; i < 4; i++) { var q = spots3[2] + new Vector2(R(-0.45f, 0.45f), R(-0.45f, 0.45f)); var rot = Quaternion.Euler(0, R(0, 360), R(-10, 10)); Ball("Loaf", s3, W(q, Y + 0.13f), new Vector3(0.58f, 0.24f, 0.28f), rot, bread); for (int k = -1; k <= 1; k++) Beam("Loaf_Cut", s3, W(q, Y + 0.25f) + rot * new Vector3(k * 0.14f - 0.03f, 0, -0.08f), W(q, Y + 0.25f) + rot * new Vector3(k * 0.14f + 0.03f, 0, 0.08f), 0.022f, M("M_Env_WoodDark")); }
        var s4 = Pickup(b3, "Pickup_Supply_4_Crate", spots3[3], new Vector3(1.4f, 0.9f, 1.4f));
        var fallen = Put(crate, "Fallen_Crate", s4, spots3[3].x, spots3[3].y, 22, 0.95f); if (fallen) { fallen.transform.rotation = Quaternion.Euler(0, 22, 68); var b = B(fallen); fallen.transform.position += Vector3.up * (Y - b.min.y); }
        for (int i = 0; i < 3; i++) { var g = Put(bottle, "Bottle", s4, spots3[3].x - 0.4f + i * 0.38f, spots3[3].y - 0.7f, 0, 0.55f, true); if (g) { g.transform.rotation = Quaternion.Euler(90, R(0, 180), 0); var b = B(g); g.transform.position += Vector3.up * (Y - b.min.y); } }

        // ---------- Beat 4 (side bend): the damaged wheel ----------
        var b4 = Group("Beat4_SideBend_DamagedWheel", story); var wheelAt = new Vector2(3.75f, -2.75f);
        if (lying) foreach (var r in lying.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var snapped = Group("Snapped_Wheel", b4); var lean = Quaternion.Euler(14f, 35f, 0f); var hubAt = W(wheelAt, 0.3f);
        System.Func<float, float, float, Vector3> onWheel = (deg, rad, lift) => hubAt + lean * new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad) * rad, lift, Mathf.Sin(deg * Mathf.Deg2Rad) * rad);
        for (int i = 0; i < 12; i++)
        {
            if (i == 1 || i == 2) continue;                                   // the missing piece of rim
            float shift = i == 3 ? 0.16f : 0f;
            Beam("Rim", snapped, onWheel(i * 30f, 0.72f, 0), onWheel((i + 1) * 30f, 0.72f + shift, shift), 0.19f, woodD);
        }
        Beam("Rim_Piece", snapped, W(wheelAt.x - 0.2f, 0.14f, wheelAt.y - 1.35f), W(wheelAt.x + 0.55f, 0.14f, wheelAt.y - 1.2f), 0.18f, woodD);
        for (int i = 0; i < 6; i++)
        {
            bool cracked = i == 0 || i == 1; var end = onWheel(i * 60f + 15f, cracked ? 0.34f : 0.7f, cracked ? 0.12f : 0f);
            Beam("Spoke", snapped, hubAt, end, 0.13f, weather);
            if (cracked) for (int k = -1; k <= 1; k += 2) Beam("Splintered_End", snapped, end, onWheel(i * 60f + 15f + k * 11f, 0.5f, 0.17f), 0.045f, weatherL);
        }
        Ball("Hub", snapped, hubAt, new Vector3(0.38f, 0.28f, 0.38f), lean, weatherL); Ring("Hub_Band", snapped, hubAt, lean * Vector3.right, lean * Vector3.forward, 0.2f, 0.05f, metal, 12);
        var broken = Group("Broken_Spokes", b4); broken.position = W(wheelAt, 0);
        for (int i = 0; i < 6; i++) { var a = W(wheelAt, Y + 0.06f) + new Vector3(R(-0.9f, 0.9f), 0, R(-0.9f, 0.9f)); var d = Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward; Beam("Splinter", broken, a, a + d * R(0.22f, 0.5f), 0.07f, weatherL); }
        Ring("Bent_Rim_Band", broken, W(wheelAt.x - 0.9f, Y + 0.05f, wheelAt.y - 0.5f), Vector3.right, new Vector3(0, 0.25f, 0.97f), 0.34f, 0.05f, metal, 9);

        // ---------- Beat 5 (leg raise): around the cart to its other side ----------
        var b5 = Group("Beat5_LegRaise_AroundTheCart", story);
        var route = new[] { new Vector2(4.2f, -5.2f), new Vector2(7.0f, -5.4f), new Vector2(9.4f, -4.2f), new Vector2(10.4f, -1.9f) };
        int ob = 0;
        for (int k = 0; k + 1 < route.Length; k++)
        {
            var dir = (route[k + 1] - route[k]).normalized; float len = Vector2.Distance(route[k], route[k + 1]); var mid = route[k] + dir * (len * 0.55f);
            var across = new Vector3(-dir.y, 0, dir.x);
            Beam("Obstacle_Plank_" + (++ob), b5, W(mid, 0.14f) - across * 0.8f, W(mid, 0.1f) + across * 0.8f, 0.17f, k % 2 == 0 ? weather : weatherL);
        }
        var logAt = route[1] + new Vector2(0.9f, -0.1f); var rolled = Put(sack, "Rolled_Sack", b5, logAt.x, logAt.y, 70, 0.5f, true); paint(rolled, burlap);

        // ---------- Beat 6 (jumping jacks): the cart's signal bell and lamps ----------
        var b6 = Group("Beat6_JumpingJacks_CartSignal", story); var sig = Group("Cart_Signal", b6);
        var foot = onBed(-1.95f, 0.4f, 1.15f); var top = foot + Vector3.up * 2.35f; sig.position = foot;
        Beam("Signal_Pole", sig, foot, top, 0.13f, woodD); Beam("Signal_Arm", sig, top, top + (-az) * 0.75f, 0.09f, woodD);
        var bell = top + (-az) * 0.72f + Vector3.down * 0.2f;
        Beam("Bell_Hanger", sig, bell + Vector3.up * 0.2f, bell + Vector3.up * 0.05f, 0.05f, metal);
        Ball("Bell_Crown", sig, bell, new Vector3(0.3f, 0.3f, 0.3f), Quaternion.identity, brass); Prim(PrimitiveType.Cylinder, "Bell_Lip", sig, bell + Vector3.down * 0.15f, new Vector3(0.4f, 0.03f, 0.4f), Quaternion.identity, brass); Ball("Clapper", sig, bell + Vector3.down * 0.23f, Vector3.one * 0.09f, Quaternion.identity, woodD);
        var dim = Lit("M_Story_TowerGlassOff", new Color(0.27f, 0.33f, 0.36f));
        var lamps = new[] { top + Vector3.up * 0.2f, onBed(2.05f, 1.62f, -1.2f) };
        foreach (var l in lamps) { Prim(PrimitiveType.Cylinder, "Lamp_Base", sig, l + Vector3.down * 0.15f, new Vector3(0.26f, 0.035f, 0.26f), Quaternion.identity, metal); Ball("Lamp_Glass", sig, l, new Vector3(0.26f, 0.3f, 0.26f), Quaternion.identity, dim); Prim(PrimitiveType.Cylinder, "Lamp_Cap", sig, l + Vector3.up * 0.16f, new Vector3(0.32f, 0.03f, 0.32f), Quaternion.identity, metal); }
        var on = Group("Signal_Lit", b6); var glow = Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f)); var halo = Additive("M_Story_Halo", new Color(1.6f, 1.05f, 0.35f, 0.75f), "T_Story_Halo.png");
        foreach (var l in lamps) { Ball("Lamp_Glow", on, l, new Vector3(0.29f, 0.33f, 0.29f), Quaternion.identity, glow); Halo(on, l, 1.5f, halo); }
        var ringM = Unlit("M_Story_ValleyGlow", new Color(0.08f, 1.25f, 1.0f)); var ringGold = Unlit("M_Story_SignalRing", new Color(2.6f, 1.7f, 0.4f));
        foreach (var rad in new[] { 0.55f, 0.82f }) foreach (var s in new[] { -1f, 1f }) { for (int k = -3; k < 3; k++) { float a = k * 0.2f, c = (k + 1) * 0.2f; Beam("Ring_Wave", on, bell + (-az) * (s * Mathf.Cos(a) * rad) + Vector3.up * (Mathf.Sin(a) * rad), bell + (-az) * (s * Mathf.Cos(c) * rad) + Vector3.up * (Mathf.Sin(c) * rad), 0.045f, ringGold); } }
        on.gameObject.SetActive(false);

        // ---------- Beat 7 (closing frame): thanks, and a small food parcel ----------
        var b7 = Group("Beat7_Closing_FoodParcel", story);
        var thank = Villager(b7, "Villager_Thanking", W(3.7f, 0.06f, 0.55f), 252f,
            new[] { new Vector3(0.28f, -0.72f, 0.62f), new Vector3(-0.25f, 0.12f, 0.96f), new Vector3(-0.28f, -0.72f, 0.62f), new Vector3(0.25f, 0.12f, 0.96f) }, -4f, 0f, out rh, out lh);
        if (rh && lh)
        {
            var parcel = Group("Food_Parcel", thank); var mid = (rh.position + lh.position) * 0.5f + thank.forward * 0.14f + Vector3.up * 0.04f; parcel.position = mid; var rot = thank.rotation;
            Prim(PrimitiveType.Cube, "Wrap", parcel, mid, new Vector3(0.46f, 0.26f, 0.32f), rot, cloth);
            Prim(PrimitiveType.Cube, "Tie_Long", parcel, mid, new Vector3(0.48f, 0.275f, 0.05f), rot, red); Prim(PrimitiveType.Cube, "Tie_Cross", parcel, mid, new Vector3(0.05f, 0.278f, 0.34f), rot, red);
            Ball("Knot", parcel, mid + Vector3.up * 0.16f, new Vector3(0.14f, 0.08f, 0.1f), rot, red);
            Ball("Bread_End", parcel, mid + Vector3.up * 0.16f + rot * new Vector3(0.12f, 0, -0.04f), new Vector3(0.18f, 0.1f, 0.12f), rot * Quaternion.Euler(0, 0, 22), bread);
        }
        thank.gameObject.SetActive(false);

        // ---------- planting ----------
        var plants = Group("Planting", area);
        for (int i = 0; i < 160; i++)
        {
            float a = R(0, 6.283f), d = R(0.97f, 1.32f); var q = padC + new Vector2(Mathf.Cos(a) * padR.x * d, Mathf.Sin(a) * padR.y * d);
            if (TrailDist(q) < 3.1f || Vector2.Distance(q, new Vector2(8.7f, 8.7f)) < 2.2f || Vector2.Distance(q, new Vector2(9.2f, 2.6f)) < 1.6f) continue;
            Put(i % 6 == 0 ? flowers : (i % 17 == 0 ? bushes[i % 3] : (i % 5 == 0 ? tall : tuft)), "Rim_Plant", plants, q.x, q.y, R(0, 360), R(0.6f, 1.2f), false, false, G(q.x, q.y), 0.04f);
        }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_OfferHelp", new Vector2(2.4f, 2.3f), new Vector2(5.35f, 1.45f));
        Anchor(spots, "Spot_Beat2_LiftHandle", new Vector2(9.75f, 3.55f), new Vector2(8.6f, 1.6f));
        Anchor(spots, "Spot_Beat3_PickUpSupplies", new Vector2(1.0f, -3.1f), new Vector2(3.0f, -2.6f));
        Anchor(spots, "Spot_Beat4_InspectWheel", new Vector2(2.4f, -3.2f), wheelAt);
        Anchor(spots, "Spot_Beat5_AroundStart", route[0] + new Vector2(-0.6f, 0.1f), route[1]);
        Anchor(spots, "Spot_Beat5_AroundEnd", route[3] + new Vector2(0.1f, 0.4f), CartAt);
        Anchor(spots, "Spot_Beat6_JumpingJacks", new Vector2(11.1f, 1.7f), new Vector2(8.6f, 0.4f));
        Anchor(spots, "Spot_Beat7_ReceiveParcel", new Vector2(1.9f, -0.05f), new Vector2(3.7f, 0.55f));
        StoryCam(cams, "Cam_D12_Opening", W(-3.2f, 3.8f, -6.8f), W(5.6f, 0.8f, -0.4f), 46f);
        StoryCam(cams, "Cam_D12_Handle", W(12.6f, 3.2f, 6.2f), W(8.5f, 0.8f, 1.4f), 45f);
        StoryCam(cams, "Cam_D12_Supplies", W(-2.4f, 3.2f, -5.4f), W(2.8f, 0.2f, -2.4f), 45f);
        StoryCam(cams, "Cam_D12_Around", W(5.6f, 5.0f, -11.6f), W(7.8f, 0.5f, -3.0f), 45f);
        StoryCam(cams, "Cam_D12_Signal", W(1.2f, 3.2f, 5.4f), W(8.0f, 2.1f, 0.0f), 46f);
        StoryCam(cams, "Cam_D12_Closing", W(0.2f, 2.2f, -1.7f), W(5.0f, 1.0f, 0.8f), 48f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day12 built; cleared=" + cleared + " bed=" + (bed != null) + " wheel=" + (lying != null);
    }
}
#endif
