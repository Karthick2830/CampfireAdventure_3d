#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 19 "The Last Detour", laid out to the storyboard: the open workshop and its mechanic, the hanging key, the
// tools, the repair notice, the uneven entrance, the outside lights and the note about the vehicle. No gameplay scripts or animations: later gameplay finds the props under
// Day_19_LastDetour/Story_Beats and switches the "before / after" objects. Re-runnable (rebuilds "Workshop_Area",
// "Story_Beats" and "Story_Cameras").
public static class EnvArtDay19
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
    const string MechanicPrefab = "Assets/ToonyTinyPeople/TT_demo/prefabs/TT_demo_male_A.prefab";
    static void Aim(Transform bone, Transform child, Vector3 dir) { if (bone && child) bone.rotation = Quaternion.FromToRotation(child.position - bone.position, dir.normalized) * bone.rotation; }

    // the mechanic: posed (not animated), in blue bib overalls; "arms" are right upper / lower, left upper / lower
    static Transform Mechanic(Transform parent, string name, Vector3 pos, float yaw, Vector3[] arms, float headDown, Material overall, Material button, out Transform rightHand)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(P(MechanicPrefab), parent); go.name = name; go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var an = go.GetComponentInChildren<Animator>(); var t = go.transform;
        System.Func<HumanBodyBones, Transform> bone = b => an.GetBoneTransform(b);
        System.Func<Vector3, Vector3> world = v => t.right * v.x + t.up * v.y + t.forward * v.z;
        var chest = bone(HumanBodyBones.Spine);
        if (chest)
        {
            var o = Group("Overalls", chest); System.Func<float, float, float, Vector3> at = (x, y, z) => pos + t.right * x + Vector3.up * y + t.forward * z;
            // the torso of these short characters reaches about 0.27 forward between hip and neck
            Cube("Bib", o, at(0, 0.68f, 0.28f), new Vector3(0.38f, 0.34f, 0.05f), t.rotation, overall); Cube("Bib_Pocket", o, at(0, 0.66f, 0.312f), new Vector3(0.2f, 0.12f, 0.02f), t.rotation, button);
            Cube("Waist_Front", o, at(0, 0.48f, 0.26f), new Vector3(0.52f, 0.14f, 0.07f), t.rotation, overall); Cube("Waist_Back", o, at(0, 0.48f, -0.28f), new Vector3(0.5f, 0.14f, 0.07f), t.rotation, overall);
            foreach (var side in new[] { -1f, 1f }) { Cube("Waist_Side", o, at(side * 0.25f, 0.48f, -0.01f), new Vector3(0.07f, 0.14f, 0.54f), t.rotation, overall); Cube("Strap", o, at(side * 0.14f, 0.9f, 0.235f), new Vector3(0.08f, 0.18f, 0.04f), t.rotation * Quaternion.Euler(-24f, 0, 0), overall); Ball("Strap_Button", o, at(side * 0.14f, 0.83f, 0.31f), Vector3.one * 0.07f, t.rotation, button); }
        }
        Aim(bone(HumanBodyBones.RightUpperArm), bone(HumanBodyBones.RightLowerArm), world(arms[0])); Aim(bone(HumanBodyBones.RightLowerArm), bone(HumanBodyBones.RightHand), world(arms[1]));
        Aim(bone(HumanBodyBones.LeftUpperArm), bone(HumanBodyBones.LeftLowerArm), world(arms[2])); Aim(bone(HumanBodyBones.LeftLowerArm), bone(HumanBodyBones.LeftHand), world(arms[3]));
        var head = bone(HumanBodyBones.Head); if (head) head.rotation = Quaternion.AngleAxis(headDown, t.right) * head.rotation;
        rightHand = bone(HumanBodyBones.RightHand);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("w_")) r.enabled = false;
        var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.35f; col.height = 1.7f; col.center = new Vector3(0, 0.85f, 0);
        return t;
    }

    [MenuItem("Tools/Environment Art/Detail Day 19 Last Detour")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay19_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_19_LastDetour").transform;
        var wp = GameObject.Find("WP_Day_19_LastDetour"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(1919);
        foreach (var n in new[] { "Workshop_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
        {
            bool hide = t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || t.name.StartsWith("Tyre_") || t.name == "Workbench" || t.name == "Toolbox_Interactable_Yellow" || (t.parent && t.parent.name == "Workshop_Garage");
            if (hide) foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;      // colliders stay: the new workshop, bench and tyres stand in their places
        }
        var area = Group("Workshop_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal");
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var weatherL = Lit("M_Story_WeatheredWoodLight", new Color(0.58f, 0.47f, 0.34f)); var logM = Lit("M_Story_CabinLog", new Color(0.5f, 0.35f, 0.22f));
        var stone = Lit("M_Story_StepStone", new Color(0.62f, 0.6f, 0.54f)); var concrete = Lit("M_Story_Concrete", new Color(0.55f, 0.54f, 0.5f)); var concreteD = Lit("M_Story_ConcreteDark", new Color(0.42f, 0.42f, 0.4f));
        var corrA = Lit("M_Story_CorrugatedA", new Color(0.42f, 0.55f, 0.6f)); var corrB = Lit("M_Story_CorrugatedB", new Color(0.33f, 0.45f, 0.5f)); corrA.SetFloat("_Smoothness", 0.35f); corrB.SetFloat("_Smoothness", 0.35f);
        var red = Lit("M_Story_PaintRed", new Color(0.68f, 0.16f, 0.1f)); var blue = Lit("M_Story_OverallBlue", new Color(0.12f, 0.24f, 0.55f)); var yellow = Lit("M_Story_ToolYellow", new Color(0.95f, 0.7f, 0.08f)); var brass = Lit("M_Story_Brass", new Color(0.86f, 0.62f, 0.2f)); brass.SetFloat("_Smoothness", 0.6f);
        var rubber = Lit("M_Story_Cable", new Color(0.07f, 0.07f, 0.08f)); var steel = Lit("M_Story_RailSteel", new Color(0.36f, 0.34f, 0.35f)); var rust = Lit("M_Story_StoneRust", new Color(0.45f, 0.27f, 0.16f)); var dark = Lit("M_Story_PostSlot", new Color(0.06f, 0.04f, 0.03f)); var oil = Lit("M_Story_OilStain", new Color(0.13f, 0.11f, 0.09f)); oil.SetFloat("_Smoothness", 0.22f);
        var cream = Lit("M_Story_Paper", new Color(0.93f, 0.89f, 0.8f)); var iron = Lit("M_Story_IronGreen", new Color(0.23f, 0.36f, 0.31f)); var bulbOff = Lit("M_Story_BulbOff", new Color(0.42f, 0.38f, 0.3f));
        System.Func<string, string, Material> face = (n, tex) => Unlit(n, new Color(0.84f, 0.8f, 0.74f), tex);
        var shopM = face("M_Story_WorkshopSign", "T_Story_WorkshopSign.png"); var garageM = face("M_Story_GarageSign", "T_Story_GarageSign.png"); var noticeM = face("M_Story_RepairNotice", "T_Story_RepairNotice.png"); var noteM = face("M_Story_VehicleNote", "T_Story_VehicleNote.png"); var homeR = face("M_Story_SignHomeNear_R", "T_Story_SignHomeNear_R.png"); var homeL = face("M_Story_SignHomeNear_L", "T_Story_SignHomeNear_L.png");
        var glow = Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f));
        var haloGold = Additive("M_Story_Halo", new Color(1.6f, 1.05f, 0.35f, 0.75f), "T_Story_Halo.png"); var spill = Additive("M_Story_LightSpill", new Color(1.0f, 0.55f, 0.16f, 0.5f), "T_Story_Halo.png");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab");
        var lantern = P(FCP + "FCP_Lantern_Type1_Color1.prefab"); var crate = P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab"); var barrel = P(FCP + "FCP_Barrel_Type1_Color1.prefab"); var bench = P(FCP + "FCP_Bench_Type1_Color1.prefab");

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;

        // ---------- places ----------
        var road = new[] { new Vector2(33.1f, -19.4f), new Vector2(18.6f, -13.9f), new Vector2(1.4f, -1.1f), new Vector2(-0.4f, 1.7f), new Vector2(-4.6f, 18.3f), new Vector2(-15.4f, 41.7f) };
        System.Func<Vector2, float> roadDist = q => { float best = 999; for (int i = 0; i + 1 < road.Length; i++) best = Mathf.Min(best, SegDist(q, road[i], road[i + 1])); return best; };
        var wayA = new Vector2(-2.4f, -2.9f); var wayB = new Vector2(-11.4f, -5.7f); var keyAt = new Vector2(-15.4f, -9.75f); var chestAt = new Vector2(-19.2f, -9.35f); var noticeAt = new Vector2(-10.6f, -2.2f); var signAt = new Vector2(-6.4f, 0.9f); var homeAt = new Vector2(3.4f, 5.6f);
        var face3 = new Vector3(-0.707f, 0, -0.707f); var faceQ = Quaternion.LookRotation(face3); var faceSide = faceQ * Vector3.right;      // props turn towards the game camera
        var noticeL = noticeAt + new Vector2(-1.7f, -0.28f); var noticeR = noticeAt + new Vector2(-0.28f, -1.7f); var jackSpot = new Vector2(-11.9f, -14.0f);

        // ---------- clear the yard and the sight lines ----------
        var tools = new[] { new Vector2(-18.1f, -11.7f), new Vector2(-16.7f, -12.7f), new Vector2(-14.3f, -11.5f), new Vector2(-13.1f, -12.5f), new Vector2(-17.9f, -13.6f) };
        var focus = new[] { new Vector2(-17f, -5f), new Vector2(-15.4f, -10.7f), new Vector2(-15.6f, -12f), new Vector2(-19.2f, -10.2f), noticeL, noticeR, wayA, wayB, new Vector2(-7f, -4.4f), jackSpot, new Vector2(-7f, -10f), new Vector2(-12.6f, -5f), new Vector2(0f, -0.6f) };
        var views = new[] { new[] { new Vector2(-1.6f, -3.5f), new Vector2(-14f, -5.3f) }, new[] { new Vector2(-12.2f, -14.6f), keyAt }, new[] { new Vector2(-10.4f, -17.4f), new Vector2(-16.2f, -11.3f) }, new[] { new Vector2(-14.4f, -7.4f), noticeAt }, new[] { new Vector2(-1.4f, 3.2f), new Vector2(-8.5f, -5.2f) }, new[] { new Vector2(-5.6f, -19.4f), new Vector2(-14f, -6.5f) }, new[] { new Vector2(-6.6f, -1.6f), new Vector2(-11.8f, -5.7f) } };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (q.x < -40 || q.x > 22 || q.y < -36 || q.y > 24) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.Contains("Mush") || t.name.StartsWith("Tree"); bool cut = false; float m = tree ? 3.0f : 0.5f;
            if (q.x > -22.6f - m && q.x < -2.6f + m * 0.5f && q.y > -15.6f - m * 0.5f && q.y < 1.6f + m * 0.5f) cut = true;      // workshop, garage and yard
            if (SegDist(q, wayA, wayB) < 1.8f + m * 0.6f || Vector2.Distance(q, noticeAt) < 2.4f + m || Vector2.Distance(q, signAt) < 1.2f + m * 0.6f || Vector2.Distance(q, homeAt) < 1.4f + m * 0.6f) cut = true;
            if (roadDist(q) < (tree ? 4.6f : 3.2f) && q.x > -9f && q.x < 12f) cut = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float sd = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 16f && sd < 4.2f) cut = true; }
                for (int i = 0; i < views.Length; i++) if (SegDist(q, views[i][0], views[i][1]) < 4.0f) cut = true;
            }
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // ---------- the workshop: open to the south and east over the greybox block (its colliders stay) ----------
        var shop = Group("Open_Workshop", area);
        for (int i = 0; i < 8; i++) for (int k = 0; k < 12; k++) Cube("Floor_Slab", shop, W(-20.45f + i * 0.94f, 0.012f + ((i * 5 + k) % 3) * 0.002f, -10.65f + k * 0.94f), new Vector3(0.92f, 0.05f, 0.92f), Quaternion.identity, (i + k * 3) % 5 == 0 ? concreteD : concrete).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (int i = 0; i < 7; i++) Prim(PrimitiveType.Cylinder, "Oil_Stain", shop, W(R(-18.8f, -13.8f), 0.043f + i * 0.0004f, R(-10.8f, -2.5f)), new Vector3(R(0.4f, 1.0f), 0.003f, R(0.35f, 0.8f)), Quaternion.Euler(0, R(0, 180), 0), oil).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        foreach (var q in new[] { new Vector2(-20.7f, -9.9f), new Vector2(-13.6f, -9.9f), new Vector2(-20.7f, -4.9f), new Vector2(-20.7f, 0.1f), new Vector2(-13.6f, 0.1f), new Vector2(-13.4f, -8.2f), new Vector2(-13.4f, -1.8f) })
        { Beam("Post", shop, W(q, -0.05f), W(q, 3.95f), 0.28f, logM); Cube("Post_Foot", shop, W(q, 0.1f), new Vector3(0.46f, 0.2f, 0.46f), Quaternion.identity, concreteD); }
        foreach (var z in new[] { -9.9f, 0.1f }) Beam("Eaves_Beam", shop, W(-20.95f, 3.9f, z), W(-13.35f, 3.9f, z), 0.22f, weather);
        foreach (var x in new[] { -20.7f, -13.5f }) Beam("Side_Beam", shop, W(x, 3.9f, -10.15f), W(x, 3.9f, 0.35f), 0.22f, weather);
        foreach (var z in new[] { -7.4f, -4.9f, -2.4f }) { Beam("Truss", shop, W(-20.7f, 3.93f, z), W(-13.5f, 3.93f, z), 0.13f, weather); Beam("Truss_Brace", shop, W(-20.7f, 3.2f, z), W(-19.8f, 3.9f, z), 0.1f, weather); }
        for (int i = 0; i < 22; i++) Cube("West_Sheet", shop, W(-20.8f + (i % 2) * 0.05f, 1.85f, -9.75f + i * 0.455f), new Vector3(0.1f, 3.7f, 0.47f), Quaternion.identity, i % 2 == 0 ? corrA : corrB);
        for (int i = 0; i < 15; i++) Cube("North_Sheet", shop, W(-20.45f + i * 0.47f, 1.85f, 0.18f - (i % 2) * 0.05f), new Vector3(0.485f, 3.7f, 0.1f), Quaternion.identity, i % 2 == 0 ? corrA : corrB);
        for (int i = 0; i < 9; i++) Cube("Back_Roof", shop, W(-20.5f + i * 0.87f, 4.08f + (i % 2) * 0.025f, -0.3f), new Vector3(0.9f, 0.07f, 1.7f), Quaternion.Euler(-5f, 0, 0), i % 2 == 0 ? rust : steel);
        for (int i = 0; i < 11; i++) Cube("Side_Roof", shop, W(-20.5f, 4.09f + (i % 2) * 0.025f, -9.7f + i * 0.88f), new Vector3(1.3f, 0.07f, 0.9f), Quaternion.Euler(0, 0, 5f), i % 2 == 0 ? steel : rust);
        // inside: lift, engine, bench, shelves, pegboard, tyres
        var inside = Group("Workshop_Inside", area);
        foreach (var z in new[] { -6.9f, -3.7f }) { Cube("Lift_Foot", inside, W(-17.8f, 0.1f, z), new Vector3(0.8f, 0.14f, 0.6f), Quaternion.identity, steel); Cube("Lift_Column", inside, W(-17.8f, 1.2f, z), new Vector3(0.28f, 2.3f, 0.32f), Quaternion.identity, blue); Cube("Lift_Arm", inside, W(-17.05f, 0.62f, z + (z < -5f ? 0.3f : -0.3f)), new Vector3(1.5f, 0.12f, 0.18f), Quaternion.Euler(0, z < -5f ? -18f : 18f, 0), yellow); }
        var eng = W(-15.4f, 0, -4.3f);
        foreach (var s in new[] { -0.35f, 0.35f }) { Beam("Stand_Leg", inside, eng + new Vector3(s, 0.05f, -0.35f), eng + new Vector3(s, 0.75f, 0), 0.08f, red); Beam("Stand_Leg", inside, eng + new Vector3(s, 0.05f, 0.35f), eng + new Vector3(s, 0.75f, 0), 0.08f, red); }
        Cube("Engine_Block", inside, eng + Vector3.up * 0.98f, new Vector3(0.85f, 0.48f, 0.56f), Quaternion.Euler(0, 12f, 0), steel);
        for (int i = 0; i < 4; i++) Prim(PrimitiveType.Cylinder, "Engine_Cylinder", inside, eng + new Vector3(-0.28f + i * 0.19f, 1.3f, -0.04f + i * 0.012f), new Vector3(0.15f, 0.09f, 0.15f), Quaternion.identity, metal);
        Prim(PrimitiveType.Cylinder, "Engine_Pulley", inside, eng + new Vector3(0.48f, 0.98f, -0.1f), new Vector3(0.34f, 0.05f, 0.34f), Quaternion.Euler(0, 12f, 90f), rubber);
        Cube("Bench_Top", inside, W(-17.3f, 0.92f, -0.45f), new Vector3(3.8f, 0.12f, 0.85f), Quaternion.identity, woodL); foreach (var x in new[] { -19.0f, -17.3f, -15.6f }) Cube("Bench_Leg", inside, W(x, 0.43f, -0.45f), new Vector3(0.14f, 0.9f, 0.75f), Quaternion.identity, weather);
        Cube("Vice", inside, W(-15.9f, 1.09f, -0.7f), new Vector3(0.28f, 0.22f, 0.3f), Quaternion.identity, steel);
        foreach (var y in new[] { 1.75f, 2.45f }) { Cube("Shelf", inside, W(-17.3f, y, -0.08f), new Vector3(3.6f, 0.08f, 0.38f), Quaternion.identity, woodD); for (int i = 0; i < 7; i++) { var x = -18.8f + i * 0.52f; if (i % 3 == 2) Cube("Parts_Box", inside, W(x, y + 0.19f, -0.12f), new Vector3(0.38f, 0.3f, 0.26f), Quaternion.identity, burlapOr(rust, weatherL, i)); else Prim(PrimitiveType.Cylinder, "Tin", inside, W(x, y + 0.18f, -0.12f), new Vector3(0.24f, 0.15f, 0.24f), Quaternion.identity, i % 2 == 0 ? red : (i % 3 == 0 ? yellow : blue)); } }
        Cube("Peg_Board", inside, W(-20.66f, 1.95f, -5.2f), new Vector3(0.08f, 1.4f, 3.0f), Quaternion.identity, weatherL);
        for (int i = 0; i < 7; i++) { float z = -6.4f + i * 0.4f; var a = W(-20.58f, 2.4f, z); Beam("Hung_Tool", inside, a, a + new Vector3(0, -R(0.45f, 0.85f), R(-0.06f, 0.06f)), 0.07f, i % 2 == 0 ? metal : woodD); if (i % 2 == 0) Ring("Tool_Head", inside, a, Vector3.forward, Vector3.up, 0.09f, 0.045f, metal, 8); else Cube("Tool_Head", inside, a + Vector3.down * 0.04f, new Vector3(0.08f, 0.14f, 0.26f), Quaternion.identity, steel); }
        System.Action<Transform, Vector3, int> tyres = (g, at, count) => { for (int i = 0; i < count; i++) { var c = at + Vector3.up * (0.16f + i * 0.28f); Ring("Tyre", g, c, Vector3.right, Vector3.forward, 0.4f, 0.26f, rubber, 14); Prim(PrimitiveType.Cylinder, "Wheel_Hub", g, c, new Vector3(0.42f, 0.07f, 0.42f), Quaternion.identity, steel); } };
        tyres(inside, W(-19.8f, 0.04f, -1.7f), 3);
        // the storage chest for the tools
        var chest = Group("Tool_Chest", area); var cp = W(chestAt, 0);
        Cube("Chest_Body", chest, cp + Vector3.up * 0.55f, new Vector3(1.5f, 0.95f, 0.75f), Quaternion.identity, red);
        for (int i = 0; i < 3; i++) { Cube("Drawer", chest, cp + new Vector3(0, 0.28f + i * 0.3f, -0.39f), new Vector3(1.34f, 0.25f, 0.04f), Quaternion.identity, red); Cube("Drawer_Handle", chest, cp + new Vector3(0, 0.34f + i * 0.3f, -0.43f), new Vector3(0.6f, 0.05f, 0.05f), Quaternion.identity, metal); }
        foreach (var x in new[] { -0.62f, 0.62f }) Prim(PrimitiveType.Cylinder, "Castor", chest, cp + new Vector3(x, 0.08f, -0.25f), new Vector3(0.16f, 0.05f, 0.16f), Quaternion.Euler(0, 0, 90f), rubber);
        Cube("Chest_Tray", chest, cp + Vector3.up * 1.05f, new Vector3(1.4f, 0.06f, 0.65f), Quaternion.identity, dark);
        // signs, bench, tyre stack and supplies in the yard (the bench and tyres stand where the greybox ones were)
        var yard = Group("Yard", area);
        System.Action<Transform, Vector2, Vector3, float, float, Material> board = (g, at, dir, w, h, m) =>
        {
            var q = Quaternion.LookRotation(dir); var right = q * Vector3.right;
            foreach (var s in new[] { -1f, 1f }) Beam("Sign_Leg", g, W(at, -0.1f) + right * (s * w * 0.4f), W(at, 1.2f) + right * (s * w * 0.4f), 0.12f, weather);
            Cube("Sign_Board", g, W(at, 1.2f + h * 0.5f), new Vector3(w + 0.1f, h + 0.1f, 0.09f), q, woodD);
            Prim(PrimitiveType.Quad, "Sign_Face", g, W(at, 1.2f + h * 0.5f) + dir.normalized * 0.052f, new Vector3(w, h, 1), q * Quaternion.Euler(0, 180f, 0), m);
        };
        board(yard, signAt, face3, 1.9f, 0.72f, shopM);
        Prim(PrimitiveType.Quad, "Sign_Back_Face", yard, W(signAt, 1.56f) - face3 * 0.052f, new Vector3(1.9f, 0.72f, 1), faceQ, shopM);
        Cube("Bench_Top", yard, W(-8f, 0.95f, 3f), new Vector3(1.2f, 0.12f, 3.2f), Quaternion.identity, woodL);
        foreach (var x in new[] { -0.48f, 0.48f }) foreach (var z in new[] { -1.4f, 1.4f }) Cube("Bench_Leg", yard, W(-8f + x, 0.45f, 3f + z), new Vector3(0.14f, 0.92f, 0.14f), Quaternion.identity, weather);
        Cube("Red_Toolbox", yard, W(-8.05f, 1.19f, 3f), new Vector3(0.5f, 0.34f, 0.8f), Quaternion.identity, red); Beam("Toolbox_Handle", yard, W(-8.05f, 1.46f, 2.75f), W(-8.05f, 1.46f, 3.25f), 0.06f, metal);
        foreach (var z in new[] { 2.75f, 3.25f }) Beam("Handle_Post", yard, W(-8.05f, 1.34f, z), W(-8.05f, 1.47f, z), 0.05f, metal);
        tyres(yard, W(-8f, 0.0f, 8f), 4);
        Put(crate, "Parts_Crate", yard, -21.4f, -11.4f, 20f, 0.9f, false, true, 0.0f); Put(barrel, "Water_Barrel", yard, -12.5f, 0.7f, 0, 1.05f, true, true, 0.0f);

        // ---------- the nearby garage over the repaired vehicle ----------
        var garage = Group("Nearby_Garage", area);
        foreach (var x in new[] { -10.2f, -3.8f }) foreach (var z in new[] { -12.2f, -7.8f })
        { Beam("Garage_Post", garage, W(x, -0.05f, z), W(x, 2.95f, z), 0.2f, weather); var col = new GameObject("Garage_Post_Collider", typeof(CapsuleCollider)); col.transform.SetParent(garage, false); col.transform.position = W(x, 0, z); var cc = col.GetComponent<CapsuleCollider>(); cc.radius = 0.13f; cc.height = 3f; cc.center = Vector3.up * 1.5f; }
        foreach (var z in new[] { -12.2f, -7.8f }) Beam("Garage_Beam", garage, W(-10.4f, 2.95f, z), W(-3.6f, 2.95f, z), 0.17f, weather);
        for (int i = 0; i < 5; i++) { float x = -10.2f + i * 1.6f; Beam("Garage_Rafter", garage, W(x, 3.02f, -12.4f), W(x, 3.02f, -7.6f), 0.11f, logM); }
        for (int i = 0; i < 13; i++) Cube("Garage_Back", garage, W(-9.95f + i * 0.5f, 1.1f, -7.78f - (i % 2) * 0.05f), new Vector3(0.52f, 2.2f, 0.09f), Quaternion.identity, i % 2 == 0 ? corrA : corrB);
        var gc = new GameObject("Garage_Back_Collider", typeof(BoxCollider)); gc.transform.SetParent(garage, false); gc.transform.position = W(-7f, 1.1f, -7.8f); gc.GetComponent<BoxCollider>().size = new Vector3(6.4f, 2.2f, 0.18f);
        Cube("Garage_Sign_Board", garage, W(-7f, 2.57f, -7.86f), new Vector3(1.9f, 0.72f, 0.08f), Quaternion.identity, woodD);
        Prim(PrimitiveType.Quad, "Garage_Sign_Face", garage, W(-7f, 2.57f, -7.912f), new Vector3(1.82f, 0.66f, 1), Quaternion.identity, garageM);

        // the story says it is the pickup from Day 1: show that model here (the greybox car's object and collider stay)
        var greyCar = day.Find("Repaired_Vehicle/Visual_Vehicle");
        if (greyCar) foreach (var r in greyCar.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        Put(P("Assets/Awbmecreations/Mobile Optimize-Free Low Poly Cars/Prefabs/Pick Up_11.prefab"), "Repaired_Pickup", garage, -7f, -10f, 90f, 4.9f, false, false, 0.0f);

        // ---------- Beat 1 (opening): the mechanic steps outside ----------
        var b1 = Group("Beat1_Opening_MechanicStepsOut", story);
        var greetAt = new Vector2(-12.55f, -4.6f); Transform hand;
        var greet = Mechanic(b1, "Mechanic_Greeting", W(greetAt, 0.04f), 118f, new[] { new Vector3(0.7f, 0.25f, 0.2f), new Vector3(0.1f, 1f, 0.2f), new Vector3(-0.22f, -1f, 0.05f), new Vector3(-0.12f, -1f, 0.18f) }, -4f, blue, brass, out hand);

        // ---------- Beat 2 (arm raise): the key hanging inside the workshop ----------
        var b2 = Group("Beat2_ArmRaise_GarageKey", story);
        var kb = Group("Key_Board", b2);
        Beam("Key_Board_Post", kb, W(keyAt.x - 0.62f, 0, keyAt.y), W(keyAt.x - 0.62f, 2.55f, keyAt.y), 0.12f, weather); Beam("Key_Board_Post", kb, W(keyAt.x + 0.62f, 0, keyAt.y), W(keyAt.x + 0.62f, 2.55f, keyAt.y), 0.12f, weather);
        Cube("Board", kb, W(keyAt.x, 2.1f, keyAt.y), new Vector3(1.36f, 0.82f, 0.08f), Quaternion.identity, woodL); Cube("Board_Cap", kb, W(keyAt.x, 2.55f, keyAt.y), new Vector3(1.5f, 0.1f, 0.2f), Quaternion.identity, woodD);
        System.Action<Transform, Vector3, Material, float> key = (g, at, tag, s) =>
        {
            Ring("Key_Ring", g, at, Vector3.right, Vector3.up, 0.085f * s, 0.032f * s, brass, 10);
            Cube("Key_Shank", g, at + Vector3.down * (0.2f * s), new Vector3(0.045f, 0.23f, 0.025f) * s, Quaternion.identity, brass);
            foreach (var k in new[] { 0.25f, 0.31f }) Cube("Key_Tooth", g, at + new Vector3(0.045f * s, -k * s, 0), new Vector3(0.07f, 0.035f, 0.025f) * s, Quaternion.identity, brass);
            Cube("Key_Tag", g, at + new Vector3(-0.09f * s, -0.17f * s, -0.012f), new Vector3(0.11f, 0.17f, 0.02f) * s, Quaternion.Euler(0, 0, -16f), tag);
        };
        for (int i = 0; i < 3; i++) { var x = keyAt.x + (i == 0 ? -0.48f : (i == 1 ? 0.3f : 0.52f)); Ball("Hook", kb, W(x, 2.38f, keyAt.y - 0.07f), Vector3.one * 0.05f, Quaternion.identity, metal); key(kb, W(x, 2.29f, keyAt.y - 0.09f), i == 1 ? blue : weather, 0.75f); }
        Ball("Hook", kb, W(keyAt.x - 0.1f, 2.4f, keyAt.y - 0.08f), Vector3.one * 0.07f, Quaternion.identity, metal);
        var kp = Pickup(b2, "Pickup_Garage_Key", new Vector2(keyAt.x - 0.1f, keyAt.y - 0.2f), new Vector3(0.8f, 2.6f, 0.7f));
        key(kp, W(keyAt.x - 0.1f, 2.3f, keyAt.y - 0.13f), red, 1.35f);

        // ---------- Beat 3 (squat): tools to gather back into the chest ----------
        var b3 = Group("Beat3_Squat_ReturnTools", story);
        var toolNames = new[] { "Wrench", "Hammer", "Screwdriver", "Jack", "OilCan" };
        for (int i = 0; i < tools.Length; i++)
        {
            var q = tools[i]; var g = Pickup(b3, "Pickup_Tool_" + toolNames[i], q, new Vector3(1.0f, 0.6f, 1.0f)); var c = W(q, 0.12f); var tq = Quaternion.Euler(0, R(0, 360), 0); var ax = tq * Vector3.right; var az = tq * Vector3.forward;
            if (i == 0) { Beam("Handle", g, c - ax * 0.34f, c + ax * 0.34f, 0.11f, metal); Ring("Jaw", g, c + ax * 0.47f, ax, az, 0.15f, 0.09f, metal, 9); Ring("Eye", g, c - ax * 0.45f, ax, az, 0.11f, 0.08f, metal, 9); }
            else if (i == 1) { Beam("Handle", g, c - ax * 0.4f, c + ax * 0.32f, 0.11f, woodL); Cube("Head", g, c + ax * 0.37f + Vector3.up * 0.03f, new Vector3(0.2f, 0.2f, 0.48f), tq, steel); Cube("Grip", g, c - ax * 0.28f, new Vector3(0.28f, 0.13f, 0.13f), tq, red); }
            else if (i == 2) { Beam("Handle", g, c - ax * 0.38f, c - ax * 0.02f, 0.17f, yellow); Beam("Shaft", g, c - ax * 0.04f, c + ax * 0.46f, 0.065f, metal); Cube("Tip", g, c + ax * 0.49f, new Vector3(0.09f, 0.025f, 0.08f), tq, metal); }
            else if (i == 3) { Cube("Jack_Base", g, W(q, 0.09f), new Vector3(0.85f, 0.1f, 0.42f), tq, red); foreach (var s in new[] { -1f, 1f }) Beam("Jack_Arm", g, W(q, 0.12f) + ax * (s * 0.35f), W(q, 0.42f), 0.09f, red); Cube("Jack_Pad", g, W(q, 0.47f), new Vector3(0.26f, 0.07f, 0.26f), tq, steel); Beam("Jack_Bar", g, W(q, 0.14f) + ax * 0.4f, W(q, 0.1f) + ax * 0.95f + az * 0.1f, 0.06f, metal); }
            else { Prim(PrimitiveType.Cylinder, "Can", g, W(q, 0.23f), new Vector3(0.36f, 0.19f, 0.36f), Quaternion.identity, blue); Prim(PrimitiveType.Cylinder, "Cap", g, W(q, 0.45f), new Vector3(0.15f, 0.04f, 0.15f), Quaternion.identity, metal); Beam("Spout", g, W(q, 0.36f) + ax * 0.13f, W(q, 0.62f) + ax * 0.5f, 0.05f, metal); Ring("Can_Grip", g, W(q, 0.44f) - ax * 0.13f, ax, Vector3.up, 0.13f, 0.035f, metal, 8); }
        }
        var stored = Group("Tools_Stored", b3);
        Beam("Stored_Wrench", stored, cp + new Vector3(-0.55f, 1.13f, -0.16f), cp + new Vector3(0.05f, 1.13f, -0.22f), 0.09f, metal); Ring("Stored_Jaw", stored, cp + new Vector3(0.15f, 1.13f, -0.23f), Vector3.right, Vector3.forward, 0.11f, 0.07f, metal, 9);
        Beam("Stored_Hammer", stored, cp + new Vector3(-0.5f, 1.14f, 0.08f), cp + new Vector3(0.15f, 1.14f, 0.12f), 0.09f, woodL); Cube("Stored_Head", stored, cp + new Vector3(0.22f, 1.16f, 0.12f), new Vector3(0.15f, 0.15f, 0.34f), Quaternion.identity, steel);
        Beam("Stored_Driver", stored, cp + new Vector3(0.3f, 1.13f, -0.2f), cp + new Vector3(0.62f, 1.13f, -0.14f), 0.12f, yellow);
        Prim(PrimitiveType.Cylinder, "Stored_Can", stored, cp + new Vector3(0.5f, 1.24f, 0.16f), new Vector3(0.28f, 0.15f, 0.28f), Quaternion.identity, blue);
        Cube("Stored_Jack", stored, W(chestAt.x + 1.25f, 0.17f, chestAt.y), new Vector3(0.7f, 0.24f, 0.4f), Quaternion.identity, red);
        stored.gameObject.SetActive(false);

        // ---------- Beat 4 (side bend): the repair notice ----------
        var b4 = Group("Beat4_SideBend_RepairNotice", story);
        board(Group("Notice_Board", b4), noticeAt, face3, 1.6f, 1.2f, noticeM);
        Cube("Notice_Roof", b4, W(noticeAt, 2.55f), new Vector3(1.95f, 0.09f, 0.42f), faceQ, woodD);
        foreach (var v in new[] { noticeL, noticeR }) { var g = Group("Reading_Mark", b4); for (int k = 0; k < 6; k++) { float a = (k * 60f + 15f) * Mathf.Deg2Rad; Put(rocks[k % 5], "Mark_Pebble", g, v.x + Mathf.Cos(a) * 0.72f, v.y + Mathf.Sin(a) * 0.72f, R(0, 360), 0.22f, false, false, 0.01f, 0.03f); } }

        // ---------- Beat 5 (leg raise): the uneven way into the workshop ----------
        var b5 = Group("Beat5_LegRaise_UnevenEntrance", story); var way = Group("Broken_Entrance", b5);
        var wayDir = (wayB - wayA).normalized; var across = new Vector2(-wayDir.y, wayDir.x); float wlen = Vector2.Distance(wayA, wayB); var wq = Quaternion.LookRotation(new Vector3(wayDir.x, 0, wayDir.y));
        for (float d = 0.3f; d < wlen; d += 0.78f) foreach (var s in new[] { -0.46f, 0.46f })
        { var q = wayA + wayDir * (d + R(-0.1f, 0.1f)) + across * (s + R(-0.1f, 0.1f)); Cube("Broken_Slab", way, W(q, 0.035f + R(0, 0.035f)), new Vector3(R(0.62f, 0.82f), 0.09f, R(0.5f, 0.68f)), wq * Quaternion.Euler(R(-6, 6), R(-18, 18), R(-6, 6)), rng.Next(3) == 0 ? concreteD : concrete); }
        { var q = wayA + wayDir * (wlen * 0.2f); Beam("Drain_Pipe", way, W(q - across * 1.35f, 0.17f), W(q + across * 1.35f, 0.17f), 0.27f, rust); foreach (var s in new[] { -1f, 1f }) Ring("Pipe_Collar", way, W(q + across * (s * 1.1f), 0.17f), new Vector3(across.y, 0, -across.x) * -1f, Vector3.up, 0.15f, 0.06f, steel, 8); }
        { var q = wayA + wayDir * (wlen * 0.44f); Cube("Raised_Kerb", way, W(q, 0.13f), new Vector3(2.3f, 0.2f, 0.32f), wq, stone); }
        { var q = wayA + wayDir * (wlen * 0.66f); var prev = W(q - across * 1.5f, 0.1f); for (int k = 1; k <= 9; k++) { var next = W(q - across * 1.5f + across * (k * 0.34f) + wayDir * (Mathf.Sin(k * 1.15f) * 0.22f), 0.1f); Beam("Air_Hose", way, prev, next, 0.13f, rubber); prev = next; } }
        { var q = wayA + wayDir * (wlen * 0.86f); Cube("Loose_Plank", way, W(q, 0.15f), new Vector3(2.2f, 0.1f, 0.4f), wq * Quaternion.Euler(0, 7f, 5f), weatherL); foreach (var s in new[] { -0.75f, 0.8f }) Put(rocks[(int)R(0, 4.99f)], "Wedge_Stone", way, q.x + across.x * s, q.y + across.y * s, R(0, 360), 0.36f, false, false, 0.0f, 0.05f); }
        foreach (var t in new[] { 0.08f, 0.94f }) foreach (var s in new[] { -1f, 1f }) { var q = wayA + wayDir * (wlen * t) + across * (s * 1.35f); Beam("Marker_Post", way, W(q, -0.05f), W(q, 0.62f), 0.13f, yellow); Cube("Marker_Cap", way, W(q, 0.68f), new Vector3(0.16f, 0.12f, 0.16f), Quaternion.identity, rubber); }

        // ---------- Beat 6 (jumping jacks): the outside lights ----------
        var b6 = Group("Beat6_JumpingJacks_ExteriorLights", story);
        var fit = Group("Light_Fittings", b6); var off = Group("Lights_Off", b6); var onL = Group("Lights_On", b6);
        var bulbs = new List<Vector3>();
        for (int i = 0; i <= 10; i++) { float u = i / 10f; bulbs.Add(W(Mathf.Lerp(-20.5f, -13.7f, u), 3.62f - Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.2f, -10.12f)); }
        for (int i = 1; i <= 10; i++) { float u = i / 10f; bulbs.Add(W(-13.28f, 3.62f - Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.2f, Mathf.Lerp(-10.0f, 0.1f, u))); }
        for (int i = 0; i + 1 < bulbs.Count; i++) Beam("String", fit, bulbs[i] + Vector3.up * 0.1f, bulbs[i + 1] + Vector3.up * 0.1f, 0.025f, dark);
        foreach (var at in bulbs) { Ball("Bulb_Dim", off, at, Vector3.one * 0.15f, Quaternion.identity, bulbOff); Ball("Bulb_Lit", onL, at, Vector3.one * 0.18f, Quaternion.identity, glow); Halo(onL, at, 0.75f, haloGold); }
        var lampsAt = new[] { new Vector3(-13.6f, 2.75f, -10.1f), new Vector3(-13.2f, 2.75f, -1.8f), new Vector3(-10.2f, 2.5f, -12.4f), new Vector3(-3.8f, 2.5f, -12.4f) };
        foreach (var l in lampsAt)
        {
            var at = W(l.x, l.y, l.z); Cube("Lamp_Bracket", fit, at + Vector3.up * 0.28f, new Vector3(0.36f, 0.07f, 0.36f), Quaternion.Euler(0, 45f, 0), iron); Cube("Lamp_Tray", fit, at + Vector3.down * 0.2f, new Vector3(0.26f, 0.06f, 0.26f), Quaternion.Euler(0, 45f, 0), iron);
            Cube("Glass_Dim", off, at, new Vector3(0.22f, 0.34f, 0.22f), Quaternion.Euler(0, 45f, 0), bulbOff); Cube("Glass_Lit", onL, at, new Vector3(0.23f, 0.35f, 0.23f), Quaternion.Euler(0, 45f, 0), glow); Halo(onL, at, 1.8f, haloGold);
        }
        foreach (var at in new[] { W(-16.8f, 3.1f, -10.8f), W(-12.7f, 2.9f, -5.0f), W(-17f, 3.0f, -4.5f), W(-7f, 2.6f, -12.6f) }) { var li = new GameObject("Workshop_Light", typeof(Light)); li.transform.SetParent(onL, false); li.transform.position = at; var l = li.GetComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.68f, 0.3f); l.range = 7f; l.intensity = 7f; l.shadows = LightShadows.None; }
        foreach (var at in new[] { new Vector3(-16.8f, 0.095f, -11.4f), new Vector3(-12.4f, 0.09f, -5.2f), new Vector3(-16.6f, 0.1f, -5.6f), new Vector3(-7f, 0.085f, -12.8f) }) { var q = Prim(PrimitiveType.Quad, "Light_On_Ground", onL, W(at.x, at.y, at.z), new Vector3(5.2f, 4.6f, 1), Quaternion.Euler(90f, 0, 0), spill); q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
        onL.gameObject.SetActive(false);

        // ---------- Beat 7 (closing): the note that says the vehicle is ready ----------
        var b7 = Group("Beat7_Closing_VehicleNote", story);
        var noteAt = new Vector2(-12.2f, -5.25f);
        var give = Mechanic(b7, "Mechanic_HandingNote", W(noteAt, 0.04f), 106f, new[] { new Vector3(0.16f, -0.62f, 0.7f), new Vector3(-0.12f, 0.02f, 1f), new Vector3(-0.22f, -1f, 0.05f), new Vector3(-0.12f, -1f, 0.18f) }, 8f, blue, brass, out hand);
        if (hand)
        {
            var held = Group("Note_VehicleReady", give); var c = hand.position + give.forward * 0.2f + Vector3.up * 0.03f; var q = Quaternion.LookRotation(new Vector3(0.5f, 0.28f, -0.86f).normalized);
            Cube("Note_Sheet", held, c, new Vector3(0.36f, 0.45f, 0.012f), q, cream);
            Prim(PrimitiveType.Quad, "Note_Face", held, c + q * Vector3.forward * 0.009f, new Vector3(0.35f, 0.44f, 1), q * Quaternion.Euler(0, 180f, 0), noteM);
            Prim(PrimitiveType.Quad, "Note_Back_Face", held, c + q * Vector3.back * 0.009f, new Vector3(0.35f, 0.44f, 1), q, noteM);
        }
        give.gameObject.SetActive(false);
        var wayHome = Group("Way_Home_Sign", b7); var hp = W(homeAt, 0);
        Beam("Sign_Post", wayHome, hp + Vector3.down * 0.1f, hp + Vector3.up * 2.35f, 0.18f, logM);
        { var dir = new Vector3(-0.32f, 0, 0.95f).normalized; var q = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up)); var c = hp + Vector3.up * 2.0f + dir * 0.75f;
          Cube("Plank", wayHome, c, new Vector3(1.8f, 0.48f, 0.09f), q, weather); Cube("Point", wayHome, c + q * Vector3.right * 0.9f, new Vector3(0.34f, 0.34f, 0.085f), q * Quaternion.Euler(0, 0, 45f), weather);
          Prim(PrimitiveType.Quad, "Face_A", wayHome, c - q * Vector3.forward * 0.048f, new Vector3(1.76f, 0.45f, 1), q, homeR); Prim(PrimitiveType.Quad, "Face_B", wayHome, c + q * Vector3.forward * 0.048f, new Vector3(1.76f, 0.45f, 1), q * Quaternion.Euler(0, 180f, 0), homeL); }

        // ---------- planting ----------
        var plants = Group("Planting", area);
        for (int i = 0; i < 640; i++)
        {
            var q = new Vector2(R(-27f, 9f), R(-23f, 13f)); float rd = roadDist(q);
            if (rd < 3.2f || SegDist(q, wayA, wayB) < 1.7f) continue;
            if (q.x > -22.4f && q.x < -2.8f && q.y > -15.2f && q.y < 1.4f) continue;                                      // workshop, garage and yard
            if (Vector2.Distance(q, noticeAt) < 2.2f || Vector2.Distance(q, signAt) < 1.4f || Vector2.Distance(q, homeAt) < 1.0f || Vector2.Distance(q, new Vector2(-8f, 3f)) < 2.2f || Vector2.Distance(q, new Vector2(-8f, 8f)) < 1.2f || Vector2.Distance(q, new Vector2(-16.6f, 7.2f)) < 1.8f || Vector2.Distance(q, new Vector2(-12f, 6f)) < 1.3f) continue;
            bool near = rd < 5f || (q.x > -24f && q.x < 0f && q.y > -19f && q.y < 4f);
            Put(i % 7 == 0 ? flowers : (!near && i % 13 == 0 ? bushes[i % 3] : (i % 5 == 0 ? fern : (!near && i % 3 == 0 ? tall : tuft))), "Yard_Plant", plants, q.x, q.y, R(0, 360), R(0.55f, 1.0f), false, false, G(q.x, q.y), 0.04f);
        }
        for (int i = 0; i < 170; i++) { var q = new Vector2(R(-22.2f, -2.8f), R(-15f, -10.9f)); Ball("Yard_Gravel", plants, W(q, 0.008f), new Vector3(R(0.1f, 0.28f), R(0.03f, 0.07f), R(0.1f, 0.28f)), Quaternion.Euler(0, R(0, 180), 0), i % 3 == 0 ? concreteD : concrete); }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_ArriveWorkshop", new Vector2(1.35f, -1.65f), greetAt);
        Anchor(spots, "Spot_Beat2_TakeKey", new Vector2(keyAt.x - 0.1f, -10.85f), keyAt);
        Anchor(spots, "Spot_Beat3_GatherTools", new Vector2(-15.5f, -11.9f), tools[1]);
        Anchor(spots, "Spot_Beat3_StoreTools", new Vector2(-19.2f, -10.75f), chestAt);
        Anchor(spots, "Spot_Beat4_ReadLeft", noticeL, noticeAt);
        Anchor(spots, "Spot_Beat4_ReadRight", noticeR, noticeAt);
        Anchor(spots, "Spot_Beat5_EntranceStart", wayA, wayB);
        Anchor(spots, "Spot_Beat5_EntranceEnd", wayB, greetAt);
        Anchor(spots, "Spot_Beat6_Lights", jackSpot, new Vector2(-15f, -6f));
        Anchor(spots, "Spot_Beat7_TakeNote", new Vector2(-11.0f, -5.55f), noteAt);
        StoryCam(cams, "Cam_D19_Opening", W(-1.6f, 4.8f, -3.5f), W(-13.8f, 1.3f, -5.3f), 50f);
        StoryCam(cams, "Cam_D19_Key", W(-13.2f, 3.2f, -14.0f), W(-15.5f, 1.9f, -9.7f), 40f);
        StoryCam(cams, "Cam_D19_Tools", W(-11.0f, 5.2f, -17.6f), W(-16.4f, 0.4f, -11.0f), 46f);
        StoryCam(cams, "Cam_D19_Notice", W(-13.15f, 2.7f, -3.75f), W(-10.6f, 1.7f, -2.2f), 48f);
        StoryCam(cams, "Cam_D19_Entrance", W(1.8f, 4.7f, -6.4f), W(-8.0f, 0.1f, -4.0f), 46f);
        StoryCam(cams, "Cam_D19_Lights", W(-5.8f, 6.0f, -21.0f), W(-14.0f, 1.4f, -7.4f), 50f);
        StoryCam(cams, "Cam_D19_Closing", W(-9.0f, 2.3f, -7.35f), W(-12.2f, 0.95f, -5.2f), 44f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day19 built; cleared=" + cleared;
    }
    static Material burlapOr(Material a, Material b, int i) { return i % 2 == 0 ? a : b; }
}
#endif
