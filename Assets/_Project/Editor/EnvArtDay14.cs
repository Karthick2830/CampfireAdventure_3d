#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 14 "The Forgotten Letter", laid out to the storyboard: an old postbox with a high slot, the
// reading stump, the stepping path to the farmer's front door, and the bell. The farmer is the same one as
// Day 11. No gameplay scripts or animations: later gameplay finds the props under Day_14_ForgottenLetter/Story_Beats and
// switches the "before / after" objects. Re-runnable (rebuilds "Letter_Area", "Story_Beats" and "Story_Cameras").
public static class EnvArtDay14
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const string Tex = "Assets/_Project/Art/Textures/Story/";
    const string FarmerPrefab = "Assets/ToonyTinyPeople/TT_demo/prefabs/TT_demo_male_A.prefab";
    const float Y = 0.056f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;
    static readonly Vector2[] Trail = { new Vector2(30f, 32.5f), new Vector2(11.5f, 13.3f), new Vector2(0, 0), new Vector2(7.2f, -13.5f), new Vector2(26.3f, -35.5f) };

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
    // the elderly farmer: posed (not animated), with a white beard and brows; "arms" are right upper / lower, left upper / lower
    static Transform Farmer(Transform parent, string name, Vector3 pos, float yaw, Vector3[] arms, float headDown, Material white, out Transform rightHand, out Transform lh_)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(P(FarmerPrefab), parent); go.name = name; go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var an = go.GetComponentInChildren<Animator>(); var t = go.transform;
        System.Func<HumanBodyBones, Transform> bone = b => an.GetBoneTransform(b);
        System.Func<Vector3, Vector3> world = v => t.right * v.x + t.up * v.y + t.forward * v.z;
        // measure the head before it tips so the beard sits on the chin
        var head = bone(HumanBodyBones.Head); Renderer face = null; foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) if (r.name.StartsWith("head")) face = r;
        if (head && face)
        {
            var bb = face.bounds; var verts = face.GetComponent<MeshFilter>().sharedMesh.vertices; var ft = face.transform;
            // how far the face reaches forward at a given height (fraction of the head), near the middle
            System.Func<float, float> front = h =>
            {
                float y = bb.min.y + bb.size.y * h, best = 0f;
                foreach (var v in verts) { var d = ft.TransformPoint(v) - bb.center; if (Mathf.Abs(d.y + bb.center.y - y) < bb.size.y * 0.09f && Mathf.Abs(Vector3.Dot(d, t.right)) < bb.size.x * 0.22f) best = Mathf.Max(best, Vector3.Dot(d, t.forward)); }
                return best > 0f ? best : bb.size.z * 0.3f;
            };
            System.Func<float, float, Vector3> on = (h, side) => new Vector3(bb.center.x, bb.min.y + bb.size.y * h, bb.center.z) + t.forward * front(h) + t.right * side;
            var beard = Group("White_Beard", head); beard.position = on(0.16f, 0f);
            Ball("Beard_Chin", beard, on(0.12f, 0f) - t.forward * 0.02f, new Vector3(0.28f, 0.17f, 0.11f), t.rotation, white);
            foreach (var s in new[] { -1f, 1f })
            {
                Ball("Beard_Side", beard, on(0.19f, s * 0.13f) - t.forward * 0.05f, new Vector3(0.12f, 0.17f, 0.1f), t.rotation, white);
                Ball("Moustache", beard, on(0.27f, s * 0.06f) + t.forward * 0.005f, new Vector3(0.14f, 0.05f, 0.05f), t.rotation * Quaternion.Euler(0, 0, s * -18f), white);
            }
        }
        Aim(bone(HumanBodyBones.RightUpperArm), bone(HumanBodyBones.RightLowerArm), world(arms[0])); Aim(bone(HumanBodyBones.RightLowerArm), bone(HumanBodyBones.RightHand), world(arms[1]));
        Aim(bone(HumanBodyBones.LeftUpperArm), bone(HumanBodyBones.LeftLowerArm), world(arms[2])); Aim(bone(HumanBodyBones.LeftLowerArm), bone(HumanBodyBones.LeftHand), world(arms[3]));
        var spine = bone(HumanBodyBones.Spine); if (spine) spine.rotation = Quaternion.AngleAxis(7f, t.right) * spine.rotation;      // a slight stoop
        if (head) head.rotation = Quaternion.AngleAxis(headDown, t.right) * head.rotation;
        rightHand = bone(HumanBodyBones.RightHand);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("w_")) r.enabled = false;
        lh_ = bone(HumanBodyBones.LeftHand);
        var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.35f; col.height = 1.7f; col.center = new Vector3(0, 0.85f, 0);
        return t;
    }
    [MenuItem("Tools/Environment Art/Detail Day 14 Forgotten Letter")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay14_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_14_ForgottenLetter").transform;
        var wp = GameObject.Find("WP_Day_14_ForgottenLetter"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(1414);
        foreach (var n in new[] { "Letter_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
        {
            bool hide = t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || t.name == "Mailbox_Interactable_Yellow" || (t.name == "Post" && t.parent.name == "Mailbox");
            if (hide) foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;      // colliders stay: the new postbox stands in their place
        }
        var area = Group("Letter_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal"); var rope = M("M_Env_PathLight");
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var weatherL = Lit("M_Story_WeatheredWoodLight", new Color(0.58f, 0.47f, 0.34f)); var logM = Lit("M_Story_CabinLog", new Color(0.5f, 0.35f, 0.22f));
        var postRed = Lit("M_Story_PostRed", new Color(0.56f, 0.17f, 0.12f)); var rust = Lit("M_Story_StoneRust", new Color(0.45f, 0.27f, 0.16f)); var dark = Lit("M_Story_PostSlot", new Color(0.06f, 0.04f, 0.03f));
        var cream = Lit("M_Story_Paper", new Color(0.93f, 0.89f, 0.8f)); var white = Lit("M_Story_BeardWhite", new Color(0.92f, 0.91f, 0.88f)); var stone = Lit("M_Story_StepStone", new Color(0.62f, 0.6f, 0.54f));
        var brass = Lit("M_Story_Brass", new Color(0.86f, 0.62f, 0.2f)); var moss = Lit("M_Story_Moss", new Color(0.3f, 0.45f, 0.18f)); var green = Lit("M_Story_VegCabbage", new Color(0.55f, 0.76f, 0.34f)); var orange = Lit("M_Story_VegPumpkin", new Color(0.93f, 0.45f, 0.08f));
        var mud = M("Environment/M_Story_Mud"); var mudWet = Lit("M_Story_MuddyWater", new Color(0.4f, 0.37f, 0.33f)); mudWet.SetFloat("_Smoothness", 0.85f); var dirt = M("Greybox/GB_Landing_Dirt");
        var envM = Unlit("M_Story_Envelope", new Color(0.88f, 0.84f, 0.78f), "T_Story_Envelope.png");
        var fadedM = Unlit("M_Story_LetterFaded", new Color(0.86f, 0.83f, 0.78f), "T_Story_LetterFaded.png");
        var clearM = Unlit("M_Story_LetterRevealed", new Color(1.05f, 0.98f, 0.86f), "T_Story_LetterRevealed.png");
        var plateM = Unlit("M_Story_PostPlate", new Color(0.85f, 0.82f, 0.76f), "T_Story_PostPlate.png");
        var friendsM = Unlit("M_Story_OldFriends", new Color(0.9f, 0.86f, 0.8f), "T_Story_OldFriends.png");
        var glow = Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f)); var warm = Unlit("M_Story_DoorWarm", new Color(1.5f, 0.78f, 0.28f));
        var haloGold = Additive("M_Story_Halo", new Color(1.6f, 1.05f, 0.35f, 0.75f), "T_Story_Halo.png");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab");
        var lantern = P(FCP + "FCP_Lantern_Type1_Color1.prefab"); var barrel = P(FCP + "FCP_Barrel_Type1_Color1.prefab"); var bench = P(FCP + "FCP_Bench_Type1_Color1.prefab");

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;

        // ---------- places ----------
        var postAt = new Vector2(-5f, -8f); var face = new Vector3(0.53f, 0, 0.848f).normalized; var side = Vector3.Cross(Vector3.up, face);
        var stumpAt = new Vector2(-1.6f, -10.8f); var bellAt = new Vector2(-21.15f, 0.15f); const float doorZ = 2.1f;      // the house's own door, on the side the game camera sees
        var path = new[] { new Vector2(-7.0f, -7.9f), new Vector2(-10.8f, -7.4f), new Vector2(-14.8f, -6.3f), new Vector2(-18.6f, -4.8f), new Vector2(-21.4f, -2.6f), new Vector2(-22.3f, -0.2f), new Vector2(-21.8f, 1.7f) };
        System.Func<Vector2, float> pathDist = q => { float best = 999; for (int i = 0; i + 1 < path.Length; i++) best = Mathf.Min(best, SegDist(q, path[i], path[i + 1])); return best; };
        System.Func<float, float> gy = x => x < -16.2f ? -0.1f : 0.022f;      // the visible greybox ground steps down 12 cm west of x -16

        // ---------- clear the working areas and the sight lines ----------
        var focus = new[] { postAt, new Vector2(-3.5f, -8.8f), stumpAt, new Vector2(-12f, -7f), new Vector2(-16f, -5.8f), new Vector2(-20f, -3.8f), new Vector2(-21.8f, 0.5f), new Vector2(-20.5f, 3.5f) };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 36 || Mathf.Abs(q.y) > 36) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.Contains("Mush") || t.name.StartsWith("Tree"); bool cut = false; float m = tree ? 3.2f : 0.5f;
            if (Vector2.Distance(q, new Vector2(-3.8f, -8.6f)) < 4.4f + m) cut = true;                                  // postbox yard
            if (pathDist(q) < 1.3f + m * 0.7f) cut = true;                                                             // stepping path
            if (q.x > -25.2f - m && q.x < -19f && q.y > -2f - m && q.y < 6.4f + m) cut = true;                          // front door
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float sd = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 15f && sd < 4.2f) cut = true; }
                if (SegDist(q, new Vector2(2f, -1.5f), postAt) < 4.5f || SegDist(q, new Vector2(-0.4f, -6f), postAt) < 4.0f) cut = true;
                if (SegDist(q, new Vector2(-8.8f, -11.6f), new Vector2(-16f, -5.4f)) < 3.6f || SegDist(q, new Vector2(-25.5f, -3.2f), new Vector2(-20.5f, 2f)) < 3.6f || SegDist(q, new Vector2(-24.6f, 4.2f), new Vector2(-20f, 2.4f)) < 3.0f) cut = true;
                if (SegDist(q, new Vector2(-8.8f, -13.8f), new Vector2(-14.5f, -5.8f)) < 3.6f) cut = true;
            }
            if (SegDist(q, new Vector2(-9f, -13.5f), new Vector2(-13.8f, -7f)) < 2.2f) cut = true;                    // low plants in front of the path view
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // ---------- ground ----------
        var ground = Group("Ground", area);
        System.Action<string, Vector2, float, float, float, float, Material> disc = (n, at, sx, sz, yaw, y, m) => Prim(PrimitiveType.Cylinder, n, ground, W(at, y), new Vector3(sx, 0.004f, sz), Quaternion.Euler(0, yaw, 0), m).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        disc("Postbox_Yard_Pad", new Vector2(-3.7f, -8.7f), 6.6f, 5.4f, 25f, Y - 0.012f, dirt);
        var earth = Lit("M_Story_PackedEarth", new Color(0.6f, 0.42f, 0.26f));
        for (int i = 0; i < 9; i++) disc("Doorstep_Earth", new Vector2(-21.55f + (i % 3 - 1) * 0.5f, 2.05f + (i / 3 - 1) * 0.95f), R(1.0f, 1.45f), R(1.0f, 1.45f), R(0, 180), -0.09f + i * 0.0004f, earth);

        // ---------- the yard: edged vegetable beds ----------
        var beds = Group("Garden_Beds_Look", area);
        foreach (var bz in new[] { 8.05f, -2.05f })
        {
            foreach (var z in new[] { bz - 1.8f, bz + 1.8f }) Cube("Bed_Edge", beds, W(-10f, 0.22f, z), new Vector3(4.2f, 0.24f, 0.16f), Quaternion.identity, logM);
            foreach (var x in new[] { -12.05f, -7.95f }) Cube("Bed_Edge", beds, W(x, 0.22f, bz), new Vector3(0.16f, 0.24f, 3.6f), Quaternion.identity, logM);
            for (int i = 0; i < 5; i++) { var q = new Vector2(-11.5f + i * 0.75f, bz + (bz > 0 ? -1.2f : 1.2f)); Ball(i % 2 == 0 ? "Cabbage" : "Pumpkin", beds, W(q, 0.45f), new Vector3(0.45f, 0.32f, 0.45f), Quaternion.Euler(0, R(0, 90), 0), i % 2 == 0 ? green : orange); }
        }

        // ---------- dressing round the front door ----------
        var door = Group("Doorstep", area);
        Cube("Step_Flagstone", door, W(-20.98f, -0.06f, doorZ), new Vector3(0.66f, 0.16f, 1.9f), Quaternion.identity, stone);
        Cube("Lantern_Shelf", door, W(-19.52f, 1.33f, 1.02f), new Vector3(0.44f, 0.06f, 0.34f), Quaternion.identity, woodD);
        Put(lantern, "Door_Lantern", door, -19.58f, 1.02f, 0, 0.55f, true, false, 1.36f);
        var clay = Lit("M_Story_Clay", new Color(0.72f, 0.38f, 0.22f));
        foreach (var z in new[] { 0.95f, 3.8f }) { Prim(PrimitiveType.Cylinder, "Flower_Pot", door, W(-19.95f, 0.14f, z), new Vector3(0.42f, 0.24f, 0.42f), Quaternion.identity, clay); Put(flowers, "Pot_Flowers", door, -19.95f, z, R(0, 360), 0.55f, false, false, 0.35f); }
        Put(barrel, "Rain_Barrel", door, -20.05f, 5.6f, 0, 1.05f, true, true, -0.1f);

        // ---------- Beat 1 (opening): a faded letter beside the old postbox ----------
        var b1 = Group("Beat1_Opening_FadedLetter", story);
        var box = Group("Old_Postbox", b1); var rot = Quaternion.LookRotation(face); var pz = W(postAt, 0);
        System.Func<float, float, float, Vector3> onBox = (u, y, v) => pz + side * u + Vector3.up * y + face * v;
        Beam("Postbox_Post", box, pz, onBox(0, 1.4f, 0), 0.24f, weather);
        foreach (var s in new[] { -1f, 1f }) Beam("Post_Brace", box, onBox(s * 0.34f, 1.32f, 0), onBox(0, 0.85f, 0), 0.08f, weather);
        Cube("Postbox_Body", box, onBox(0, 1.8f, 0), new Vector3(0.8f, 0.96f, 0.52f), rot, postRed);
        Prim(PrimitiveType.Cylinder, "Postbox_Top", box, onBox(0, 2.28f, 0), new Vector3(0.8f, 0.26f, 0.8f), Quaternion.LookRotation(Vector3.up, face), postRed);
        Cube("Roof_Lip", box, onBox(0, 2.29f, 0.29f), new Vector3(0.86f, 0.07f, 0.08f), rot, rust);
        Cube("High_Slot_Frame", box, onBox(0, 2.1f, 0.27f), new Vector3(0.58f, 0.16f, 0.03f), rot, brass);
        Cube("High_Slot", box, onBox(0, 2.1f, 0.29f), new Vector3(0.48f, 0.07f, 0.02f), rot, dark);
        Prim(PrimitiveType.Quad, "Post_Plate", box, onBox(0, 1.76f, 0.268f), new Vector3(0.5f, 0.19f, 1), Quaternion.LookRotation(-face), plateM);
        Cube("Open_Compartment", box, onBox(0, 1.47f, 0.266f), new Vector3(0.52f, 0.2f, 0.012f), rot, dark);
        Cube("Hanging_Door", box, onBox(0.07f, 1.27f, 0.34f), new Vector3(0.54f, 0.23f, 0.04f), rot * Quaternion.Euler(-38f, 0, 9f), postRed);
        for (int i = 0; i < 5; i++) Cube("Rust_Patch", box, onBox(R(-0.3f, 0.3f), R(1.55f, 1.95f), 0.262f), new Vector3(R(0.05f, 0.14f), R(0.04f, 0.1f), 0.006f), rot * Quaternion.Euler(0, 0, R(0, 90)), rust);
        Beam("Flag_Stick", box, onBox(0.43f, 1.7f, 0), onBox(0.43f, 2.45f, 0), 0.05f, metal); Cube("Flag", box, onBox(0.43f, 2.37f, 0.14f), new Vector3(0.03f, 0.18f, 0.28f), rot, rust);
        for (int i = 0; i < 7; i++) { var a = i * 51f * Mathf.Deg2Rad; Ball("Moss", box, W(postAt.x + Mathf.Cos(a) * 0.24f, 0.1f, postAt.y + Mathf.Sin(a) * 0.24f), new Vector3(0.28f, 0.17f, 0.24f), Quaternion.Euler(0, i * 40, 0), moss); }
        System.Action<Transform, Vector3, float, float, float, Material> flat = (g, at, w, h, yaw, m) =>
        { var q = Prim(PrimitiveType.Quad, "Paper_Face", g, at, new Vector3(w, h, 1), Quaternion.Euler(90f, yaw, 0), m); q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; };
        var faded = Pickup(b1, "Faded_Letter", new Vector2(-3.85f, -8.5f), new Vector3(1.0f, 0.5f, 1.0f));
        Cube("Old_Envelope", faded, W(-3.62f, 0.062f, -8.74f), new Vector3(0.62f, 0.012f, 0.42f), Quaternion.Euler(0, 62, 0), cream); flat(faded, W(-3.62f, 0.07f, -8.74f), 0.62f, 0.42f, 62f, envM);
        Cube("Letter_Sheet", faded, W(-3.95f, 0.078f, -8.38f), new Vector3(0.62f, 0.012f, 0.84f), Quaternion.Euler(0, 212, 0), cream); flat(faded, W(-3.95f, 0.087f, -8.38f), 0.62f, 0.84f, 212f, fadedM);

        // ---------- Beat 2 (arm raise): a letter left in the high slot ----------
        var b2 = Group("Beat2_ArmRaise_HighSlot", story);
        var slot = Pickup(b2, "Pickup_HighSlotLetter", postAt, new Vector3(1.1f, 2.7f, 1.1f));
        var lq = rot * Quaternion.Euler(34f, 0, -6f); var lc = onBox(0.02f, 2.06f, 0.43f);
        Cube("Slot_Letter", slot, lc, new Vector3(0.44f, 0.02f, 0.34f), lq, cream);
        var sl = Prim(PrimitiveType.Quad, "Slot_Letter_Face", slot, lc + lq * Vector3.up * 0.013f, new Vector3(0.44f, 0.34f, 1), lq * Quaternion.Euler(90f, 180f, 0), envM);

        // ---------- Beat 3 (squat): envelopes scattered round the post ----------
        var b3 = Group("Beat3_Squat_Envelopes", story);
        var envs = new[] { new Vector2(-2.7f, -9.5f), new Vector2(-4.3f, -10.2f), new Vector2(-6.4f, -9.5f), new Vector2(-6.6f, -7.0f) };
        for (int i = 0; i < envs.Length; i++)
        {
            var g = Pickup(b3, "Pickup_Envelope_" + (i + 1), envs[i], new Vector3(0.9f, 0.5f, 0.9f));
            for (int k = 0; k < 2; k++)
            {
                var at = envs[i] + new Vector2(k * 0.34f - 0.12f, k * 0.2f - 0.08f); float yaw = R(0, 360), y = 0.064f + k * 0.022f;
                Cube("Envelope", g, W(at, y), new Vector3(0.54f, 0.014f, 0.36f), Quaternion.Euler(0, yaw, 0), cream); flat(g, W(at, y + 0.009f), 0.54f, 0.36f, yaw, envM);
            }
        }

        // ---------- Beat 4 (side bend): reading the faded writing on a stump, a lamp at each side ----------
        var b4 = Group("Beat4_SideBend_ReadLetter", story);
        var table = Group("Reading_Stump", b4);
        Prim(PrimitiveType.Cylinder, "Stump", table, W(stumpAt, 0.38f), new Vector3(1.3f, 0.38f, 1.3f), Quaternion.identity, logM);
        Prim(PrimitiveType.Cylinder, "Stump_Top", table, W(stumpAt, 0.765f), new Vector3(1.2f, 0.012f, 1.2f), Quaternion.identity, woodL);
        Ring("Stump_Grain", table, W(stumpAt, 0.775f), Vector3.right, Vector3.forward, 0.5f, 0.025f, logM);
        for (int i = 0; i < 5; i++) { var a = i * 72f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Beam("Root", table, W(stumpAt, 0.28f) + d * 0.5f, W(stumpAt, 0.03f) + d * 0.95f, 0.22f, logM); }
        var tc = table.gameObject; var sc = Group("Stump_Collider", table); sc.position = W(stumpAt, 0.45f); var scc = sc.gameObject.AddComponent<CapsuleCollider>(); scc.radius = 0.62f; scc.height = 1.3f;
        foreach (var s in new[] { -1f, 1f })
        {
            var at = stumpAt + new Vector2(s * 1.55f, 0.15f);
            Prim(PrimitiveType.Cylinder, "Lamp_Stump", table, W(at, 0.24f), new Vector3(0.46f, 0.24f, 0.46f), Quaternion.identity, logM);
            Put(lantern, "Reading_Lantern", table, at.x, at.y, s * 40f, 0.62f, true, false, 0.48f);
        }
        var fadedOnStump = Group("Writing_Faded", b4); Cube("Sheet", fadedOnStump, W(stumpAt, 0.787f), new Vector3(0.7f, 0.012f, 0.94f), Quaternion.Euler(0, 6, 0), cream); flat(fadedOnStump, W(stumpAt, 0.796f), 0.7f, 0.94f, 186f, fadedM);
        var revealed = Group("Writing_Revealed", b4); Cube("Sheet", revealed, W(stumpAt, 0.787f), new Vector3(0.7f, 0.012f, 0.94f), Quaternion.Euler(0, 6, 0), cream); flat(revealed, W(stumpAt, 0.796f), 0.7f, 0.94f, 186f, clearM);
        foreach (var s in new[] { -1f, 1f }) { Beam("Gold_Edge", revealed, W(stumpAt.x + s * 0.41f, 0.8f, stumpAt.y - 0.53f), W(stumpAt.x + s * 0.41f, 0.8f, stumpAt.y + 0.53f), 0.035f, glow); Beam("Gold_Edge", revealed, W(stumpAt.x - 0.41f, 0.8f, stumpAt.y + s * 0.53f), W(stumpAt.x + 0.41f, 0.8f, stumpAt.y + s * 0.53f), 0.035f, glow); }
        revealed.gameObject.SetActive(false);
        var bundle = Group("Envelope_Bundle", b3);
        for (int i = 0; i < 4; i++) { var c = W(stumpAt.x + 0.05f, 0.795f + i * 0.026f, stumpAt.y - 0.02f); Cube("Envelope", bundle, c, new Vector3(0.54f, 0.02f, 0.36f), Quaternion.Euler(0, 78 + i * 5, 0), cream); if (i == 3) flat(bundle, c + Vector3.up * 0.012f, 0.54f, 0.36f, 93f, envM); }
        bundle.position = Vector3.zero; foreach (Transform c in bundle) c.position += new Vector3(0.38f, 0, -0.3f);
        bundle.gameObject.SetActive(false);

        // ---------- Beat 5 (leg raise): stepping stones from the postbox round to the front door, muddy in the middle ----------
        var b5 = Group("Beat5_LegRaise_SteppingPath", story);
        var legLen = new float[path.Length - 1]; float total = 0; for (int i = 0; i < legLen.Length; i++) { legLen[i] = Vector2.Distance(path[i], path[i + 1]); total += legLen[i]; }
        System.Func<float, Vector2> onPath = d => { for (int i = 0; i < legLen.Length; i++) { if (d <= legLen[i] || i == legLen.Length - 1) return Vector2.Lerp(path[i], path[i + 1], d / legLen[i]); d -= legLen[i]; } return path[0]; };
        System.Func<float, Vector2> across = d => { var a = onPath(Mathf.Min(d + 0.3f, total)) - onPath(Mathf.Max(d - 0.3f, 0)); a.Normalize(); return new Vector2(a.y, -a.x); };
        int mi = 0;
        for (float d = 2.9f; d < 8.0f; d += 0.36f, mi++)
        {
            var q = onPath(d) + across(d) * R(-0.35f, 0.35f);
            disc("Mud_Patch", q, R(1.4f, 2.1f), R(1.4f, 2.1f), R(0, 180), gy(q.x) + 0.012f + (mi % 9) * 0.0003f, mud);
        }
        for (int i = 0; i < 12; i++)
        {
            float d = R(3.2f, 7.8f); var q = onPath(d) + across(d) * (R(0.6f, 0.9f) * (i % 2 == 0 ? -1f : 1f));
            disc("Mud_Puddle", q, R(0.35f, 0.75f), R(0.3f, 0.55f), R(0, 180), gy(q.x) + 0.019f + i * 0.0002f, mudWet);
        }
        int stones = 0;
        for (float d = 0.5f; d < total - 0.5f; d += 1.08f)
        {
            var q = onPath(d) + across(d) * (stones % 2 == 0 ? -0.2f : 0.2f);
            var g = Group("Stepping_Stone_" + (++stones), b5); g.position = W(q, 0);
            Prim(PrimitiveType.Cylinder, "Stone", g, W(q, gy(q.x) + 0.065f), new Vector3(R(0.62f, 0.74f), 0.05f, R(0.54f, 0.66f)), Quaternion.Euler(0, R(0, 180), 0), stone);
        }

        // ---------- Beat 6 (jumping jacks): the bell outside the door ----------
        var b6 = Group("Beat6_JumpingJacks_OutdoorBell", story);
        var frame = Group("Bell_Post", b6); var arm = W(bellAt.x, 2.45f, bellAt.y + 0.72f);
        Beam("Post", frame, W(bellAt, -0.12f), W(bellAt, 2.68f), 0.2f, logM); Beam("Arm", frame, W(bellAt, 2.45f), arm + new Vector3(0, 0, 0.18f), 0.14f, logM); Beam("Brace", frame, W(bellAt, 1.93f), W(bellAt.x, 2.41f, bellAt.y + 0.45f), 0.1f, logM);
        var bc = Group("Post_Collider", frame); bc.position = W(bellAt, 1.4f); var bcc = bc.gameObject.AddComponent<CapsuleCollider>(); bcc.radius = 0.12f; bcc.height = 2.8f;
        System.Func<string, float, Transform> bell = (n, tilt) =>
        {
            var g = Group(n, b6); var q = Quaternion.Euler(tilt, 0, 0); System.Func<float, Vector3> at = d => arm + q * (Vector3.down * d);
            Beam("Hanger", g, arm, at(0.14f), 0.06f, metal);
            Ball("Bell_Crown", g, at(0.27f), new Vector3(0.38f, 0.36f, 0.38f), q, brass);
            Prim(PrimitiveType.Cylinder, "Bell_Waist", g, at(0.4f), new Vector3(0.4f, 0.11f, 0.4f), q, brass);
            Prim(PrimitiveType.Cylinder, "Bell_Lip", g, at(0.52f), new Vector3(0.54f, 0.032f, 0.54f), q, brass);
            Ball("Clapper", g, at(0.6f) + q * new Vector3(0, 0, tilt * -0.003f), Vector3.one * 0.13f, q, metal);
            Beam("Bell_Rope", g, at(0.6f), W(bellAt.x + (tilt == 0 ? 0f : 0.12f), 1.1f, bellAt.y + 0.72f), 0.04f, rope);
            Ball("Rope_Knot", g, W(bellAt.x + (tilt == 0 ? 0f : 0.12f), 1.05f, bellAt.y + 0.72f), Vector3.one * 0.16f, Quaternion.identity, rope);
            return g;
        };
        bell("Bell_Still", 0f);
        var ringing = bell("Bell_Ringing", 27f); var waves = Group("Ring_Waves", ringing); var heart = arm + Vector3.down * 0.4f;
        foreach (var s in new[] { -1f, 1f }) for (int k = 0; k < 3; k++)
        {
            float r = 0.55f + k * 0.24f; Vector3 prev = Vector3.zero;
            for (int i = 0; i <= 6; i++) { float a = Mathf.Lerp(-38f, 38f, i / 6f) * Mathf.Deg2Rad; var p = heart + new Vector3(0, Mathf.Sin(a) * r, s * Mathf.Cos(a) * r); if (i > 0) Beam("Wave", waves, prev, p, 0.045f - k * 0.008f, glow); prev = p; }
        }
        Halo(ringing, heart, 1.7f, haloGold);
        ringing.gameObject.SetActive(false);

        // ---------- Beat 7 (closing): the farmer comes out and takes the letter ----------
        var b7 = Group("Beat7_Closing_FarmerReceives", story);
        var open = Group("Door_Open", b7);
        Cube("Warm_Room", open, W(-19.52f, 1.27f, doorZ), new Vector3(0.03f, 1.38f, 0.94f), Quaternion.identity, warm);
        var hingeAt = W(-19.55f, 1.27f, doorZ + 0.52f); var leafDir = new Vector3(-0.72f, 0, 0.69f).normalized; var leafRot = Quaternion.LookRotation(leafDir);
        Cube("Open_Door_Leaf", open, hingeAt + leafDir * 0.48f, new Vector3(0.07f, 1.36f, 0.94f), leafRot, wood);
        foreach (var y in new[] { -0.42f, 0.42f }) Cube("Door_Band", open, hingeAt + leafDir * 0.46f + Vector3.up * y + leafRot * Vector3.left * 0.045f, new Vector3(0.025f, 0.09f, 0.86f), leafRot, metal);
        var dl = Group("Door_Light", open); dl.position = W(-20.3f, 1.8f, doorZ); var light = dl.gameObject.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, 0.68f, 0.32f); light.range = 5f; light.intensity = 6f; light.shadows = LightShadows.None;
        open.gameObject.SetActive(false);
        Transform rh, lh;
        var farmer = Farmer(b7, "Farmer_Receiving", W(-20.1f, 0.36f, doorZ - 0.05f), 270f,
            new[] { new Vector3(0.22f, -0.78f, 0.58f), new Vector3(-0.38f, 0.12f, 0.92f), new Vector3(-0.22f, -0.78f, 0.58f), new Vector3(0.38f, 0.12f, 0.92f) }, 1f, white, out rh, out lh);
        if (rh && lh)
        {
            var held = Group("Held_Letter", farmer); var c = (rh.position + lh.position) * 0.5f + farmer.forward * 0.13f - Vector3.up * 0.04f; held.position = c;
            var q = farmer.rotation * Quaternion.Euler(-48f, 0, 0);
            Cube("Letter", held, c, new Vector3(0.36f, 0.46f, 0.012f), q, cream);
            Prim(PrimitiveType.Quad, "Letter_Back_Face", held, c + q * Vector3.back * 0.009f, new Vector3(0.36f, 0.46f, 1), q, clearM);
            Prim(PrimitiveType.Quad, "Letter_Front_Face", held, c + q * Vector3.forward * 0.009f, new Vector3(0.36f, 0.46f, 1), q * Quaternion.Euler(0, 180f, 0), envM);
        }
        farmer.gameObject.SetActive(false);
        var memory = Group("Memory_Picture", b7); var table2 = new Vector2(-20.35f, 4.55f);
        Prim(PrimitiveType.Cylinder, "Side_Table", memory, W(table2, 0.62f), new Vector3(0.75f, 0.035f, 0.75f), Quaternion.identity, woodL);
        Beam("Table_Leg", memory, W(table2, -0.12f), W(table2, 0.6f), 0.14f, logM);
        var tilt2 = Quaternion.Euler(-12f, 258f, 0); var fc = W(table2, 0.94f);
        Cube("Frame", memory, fc, new Vector3(0.62f, 0.5f, 0.05f), tilt2, woodD);
        Prim(PrimitiveType.Quad, "Old_Friends_Picture", memory, fc + tilt2 * Vector3.forward * 0.029f, new Vector3(0.52f, 0.4f, 1), tilt2 * Quaternion.Euler(0, 180f, 0), friendsM);
        var memoryGlow = Group("Memory_Glow", b7); Halo(memoryGlow, fc - tilt2 * Vector3.forward * 0.22f, 1.15f, haloGold);
        memoryGlow.gameObject.SetActive(false);

        // ---------- planting ----------
        var plants = Group("Planting", area);
        for (int i = 0; i < 170; i++)
        {
            var q = new Vector2(R(-12.5f, 0.5f), R(-15.5f, -0.5f)); float d = Vector2.Distance(q, new Vector2(-3.8f, -8.6f)); if (pathDist(q) < 1.5f || SegDist(q, new Vector2(-9f, -13.5f), new Vector2(-13.8f, -7f)) < 2.2f) continue;
            if (q.x < -5.4f && q.y > -5.6f) continue;                       // inside the garden fence
            if (d < 3.9f || d > 7.0f || TrailDist(q) < 3.0f) continue;
            if (Vector2.Distance(q, stumpAt) < 2.4f) continue;
            Put(i % 5 == 0 ? flowers : (i % 11 == 0 ? bushes[i % 3] : (i % 4 == 0 ? fern : tuft)), "Yard_Plant", plants, q.x, q.y, R(0, 360), R(0.6f, 1.2f), false, false, G(q.x, q.y), 0.04f);
        }
        foreach (var v in new[] { new Vector2(-6.2f, -8.2f), new Vector2(-5.4f, -5.9f), new Vector2(-7.7f, -8.9f), new Vector2(-8.3f, -5.9f) }) Put(flowers, "Post_Flowers", plants, v.x, v.y, R(0, 360), 0.9f, false, false, Y);
        foreach (var v in new[] { new Vector2(-6.7f, 4.3f), new Vector2(-7.7f, -0.2f), new Vector2(-10.0f, 0.1f), new Vector2(-13.2f, 0.2f), new Vector2(-9.0f, 5.5f), new Vector2(-6.8f, -0.1f) }) Put(tuft, "Yard_Tuft", plants, v.x, v.y, R(0, 360), R(0.6f, 0.9f), false, false, Y);
        for (int i = 0; i < 150; i++)
        {
            var q = new Vector2(R(-26f, -7f), R(-11f, 2f));
            float pd = pathDist(q); if (pd < 1.35f || pd > 3.0f || SegDist(q, new Vector2(-9f, -13.5f), new Vector2(-13.8f, -7f)) < 2.2f) continue;
            if ((q.x > -13.4f && q.y > -5.5f) || (q.x > -21.3f && q.x < -13.0f && q.y > -2.4f)) continue;                 // garden and house
            Put(i % 6 == 0 ? flowers : (i % 5 == 0 ? fern : tuft), "Path_Plant", plants, q.x, q.y, R(0, 360), R(0.55f, 1.0f), false, false, gy(q.x), 0.04f);
        }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_FindLetter", new Vector2(-2.5f, -7.4f), new Vector2(-3.9f, -8.5f));
        Anchor(spots, "Spot_Beat2_HighSlot", new Vector2(-4.4f, -7.0f), postAt);
        Anchor(spots, "Spot_Beat3_GatherEnvelopes", new Vector2(-4.9f, -9.3f), new Vector2(-4.3f, -10.2f));
        Anchor(spots, "Spot_Beat4_ReadLetter", new Vector2(-1.6f, -9.45f), stumpAt);
        Anchor(spots, "Spot_Beat5_StepStart", new Vector2(-8.9f, -7.75f), path[2]);
        Anchor(spots, "Spot_Beat5_StepEnd", new Vector2(-16.6f, -5.65f), path[3]);
        Anchor(spots, "Spot_Beat6_RingBell", new Vector2(-22.3f, 0.75f), new Vector2(bellAt.x, bellAt.y + 0.72f));
        Anchor(spots, "Spot_Beat7_GiveLetter", new Vector2(-21.65f, 2.15f), new Vector2(-19.4f, doorZ));
        StoryCam(cams, "Cam_D14_Opening", W(0.4f, 3.7f, -4.4f), W(-4.3f, 0.9f, -8.5f), 48f);
        StoryCam(cams, "Cam_D14_HighSlot", W(-2.7f, 2.8f, -5.5f), W(-4.9f, 1.8f, -7.9f), 44f);
        StoryCam(cams, "Cam_D14_Envelopes", W(-1.2f, 4.6f, -6.2f), W(-4.7f, 0.2f, -9.3f), 50f);
        StoryCam(cams, "Cam_D14_ReadLetter", W(-1.6f, 2.9f, -8.5f), W(-1.6f, 0.6f, -11.0f), 44f);
        StoryCam(cams, "Cam_D14_SteppingPath", W(-8.8f, 5.6f, -13.2f), W(-13.9f, -0.1f, -5.9f), 50f);
        StoryCam(cams, "Cam_D14_Bell", W(-25.0f, 2.5f, -1.9f), W(-20.6f, 1.35f, 1.5f), 46f);
        StoryCam(cams, "Cam_D14_Closing", W(-24.1f, 2.4f, 4.0f), W(-20.1f, 1.15f, 2.3f), 48f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day14 built; cleared=" + cleared;
    }
}
#endif
