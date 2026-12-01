#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 8 "The Missing Dog", laid out to the storyboard. The traveller waits outside the Day 7 cabin;
// the search happens in the Day 8 forest and ends in the dog clearing. No gameplay scripts or animations: later gameplay
// finds the props under Day_08_MissingDog/Story_Beats and switches the "before / after" objects.
// Re-runnable (rebuilds "Search_Area", "Story_Beats" and "Story_Cameras"). Greybox walk colliders are kept.
public static class EnvArtDay08
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const string Tex = "Assets/_Project/Art/Textures/Story/";
    const string TravellerPrefab = "Assets/ToonyTinyPeople/TT_demo/prefabs/TT_demo_male_B.prefab";
    const float Y = 0.056f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;

    // main trail (west to north-east) and the dog trail going north, local to the day centre
    static readonly Vector2[] Trail = { new Vector2(-26.7f, 17.6f), new Vector2(-10.5f, 7f), new Vector2(0, 0), new Vector2(18.3f, 9.2f), new Vector2(26.3f, 16.3f) };
    static readonly Vector2[] DogTrail = { new Vector2(0, 0), new Vector2(2f, 7.5f), new Vector2(4f, 15f), new Vector2(3f, 20.5f), new Vector2(2f, 26f) };

    static GameObject P(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g == null) Debug.LogWarning("Missing " + path); return g; }
    static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); }
    static Vector3 W(float x, float y, float z) { return new Vector3(C.x + x, y, C.z + z); }
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    static float G(float x, float z) { float best = 0; foreach (var h in Physics.RaycastAll(new Vector3(C.x + x, 400, C.z + z), Vector3.down, 800)) if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y); return best; }
    static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = new Bounds(g.transform.position, Vector3.zero); if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); } return b; }
    static float SegDist(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); return Vector2.Distance(p, a + d * t); }
    static float PathDist(Vector2[] path, float x, float z) { float best = 999; for (int i = 0; i + 1 < path.Length; i++) best = Mathf.Min(best, SegDist(new Vector2(x, z), path[i], path[i + 1])); return best; }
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
    static void Log(string n, Transform p, Vector3 a, Vector3 b, float dia, Material bark, Material end)
    { Beam(n, p, a, b, dia, bark); var d = (b - a).normalized; Beam(n + "_End", p, a - d * 0.012f, a + d * 0.01f, dia * 0.78f, end); Beam(n + "_End", p, b - d * 0.01f, b + d * 0.012f, dia * 0.78f, end); }
    static Material Mat(string name, string shader, Color color, Texture2D map = null)
    {
        string path = Mats + "Environment/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color); if (map != null) m.SetTexture("_BaseMap", map); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(m); return m;
    }
    static Material Lit(string name, Color c) { return Mat(name, "Universal Render Pipeline/Lit", c); }
    static Material Unlit(string name, Color c, Texture2D map = null) { return Mat(name, "Universal Render Pipeline/Unlit", c, map); }
    static void Anchor(Transform p, string name, float x, float y, float z, float lookX, float lookZ)
    { var t = Group(name, p); t.position = W(x, y, z); var d = new Vector3(lookX - x, 0, lookZ - z); if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized); }
    static void StoryCam(Transform p, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = Group(name, p).gameObject; go.transform.position = pos; go.transform.LookAt(look);
        var c = go.AddComponent<Camera>(); c.fieldOfView = fov; c.farClipPlane = 600f; c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Camera.main ? Camera.main.backgroundColor : new Color(0.62f, 0.46f, 0.42f);
        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true;
        go.SetActive(false);
    }
    static Transform Pickup(Transform p, string name, float x, float z, Vector3 size)
    {
        var g = Group(name, p); g.position = W(x, Y, z);
        var col = g.gameObject.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = new Vector3(0, size.y * 0.5f, 0); col.size = size; return g;
    }

    // a faceted ball (icosphere, flat shaded, 1 m across) for the low-poly dog
    static Mesh Ball()
    {
        const string path = "Assets/_Project/Art/Meshes/Story_LowPolyBall.asset";
        var have = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (have) return have;
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        var p = new[] { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
        int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        var v = new List<Vector3>(); var tri = new List<int>();
        System.Action<Vector3, Vector3, Vector3> add = (a, b, c) => { for (int i = 0; i < 3; i++) tri.Add(v.Count + i); v.Add(a * 0.5f); v.Add(b * 0.5f); v.Add(c * 0.5f); };
        for (int i = 0; i < f.Length; i += 3)
        {
            Vector3 a = p[f[i]].normalized, b = p[f[i + 1]].normalized, c = p[f[i + 2]].normalized;
            Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
            add(a, ab, ca); add(b, bc, ab); add(c, ca, bc); add(ab, bc, ca);
        }
        var m = new Mesh { name = "Story_LowPolyBall" }; m.SetVertices(v); m.SetTriangles(tri, 0); m.uv = new Vector2[v.Count]; m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path); return m;
    }

    // the dog from the Day 4 photograph: tan, brown hanging ears, white blaze, red collar with a gold tag. Faces its +z.
    static Transform Dog(Transform parent)
    {
        var tan = Lit("M_Story_DogTan", new Color(0.82f, 0.55f, 0.28f)); var brown = Lit("M_Story_DogBrown", new Color(0.46f, 0.27f, 0.14f)); var cream = Lit("M_Story_DogCream", new Color(0.97f, 0.9f, 0.74f));
        var black = Lit("M_Story_DogBlack", new Color(0.08f, 0.055f, 0.045f)); var red = Lit("M_Story_EmergencyRed", new Color(0.72f, 0.1f, 0.07f)); var gold = Lit("M_Story_Brass", new Color(0.92f, 0.68f, 0.22f)); var pink = Lit("M_Story_DogTongue", new Color(0.92f, 0.45f, 0.5f));
        var dog = Group("Dog", parent); var ball = Ball();
        System.Func<string, Vector3, Vector3, Vector3, Material, Transform> part = (n, pos, size, euler, m) =>
        {
            var g = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(dog, false); g.transform.localPosition = pos; g.transform.localScale = size; g.transform.localRotation = Quaternion.Euler(euler);
            g.GetComponent<MeshFilter>().sharedMesh = ball; g.GetComponent<Renderer>().sharedMaterial = m; return g.transform;
        };
        part("Body", new Vector3(0, 0.47f, -0.04f), new Vector3(0.44f, 0.42f, 0.78f), Vector3.zero, tan);
        part("Hips", new Vector3(0, 0.48f, -0.28f), new Vector3(0.48f, 0.46f, 0.4f), Vector3.zero, tan);
        part("Chest", new Vector3(0, 0.46f, 0.23f), new Vector3(0.36f, 0.42f, 0.34f), Vector3.zero, cream);
        foreach (var x in new[] { -0.15f, 0.15f })
            foreach (var z in new[] { 0.22f, -0.3f })
            {
                Beam("Leg", dog, new Vector3(x, 0.45f, z), new Vector3(x, 0.07f, z + 0.02f), 0.13f, tan);
                part("Paw", new Vector3(x, 0.06f, z + 0.06f), new Vector3(0.18f, 0.13f, 0.23f), Vector3.zero, cream);
            }
        part("Neck", new Vector3(0, 0.67f, 0.3f), new Vector3(0.28f, 0.4f, 0.28f), new Vector3(30, 0, 0), tan);
        var head = Group("Head", dog); head.localPosition = new Vector3(0, 0.9f, 0.42f);
        System.Action<string, Vector3, Vector3, Vector3, Material> onHead = (n, pos, size, euler, m) => { var tr = part(n, Vector3.zero, size, euler, m); tr.SetParent(head, false); tr.localPosition = pos; };
        onHead("Skull", Vector3.zero, new Vector3(0.48f, 0.46f, 0.44f), Vector3.zero, tan);
        onHead("Blaze", new Vector3(0, 0.08f, 0.19f), new Vector3(0.11f, 0.28f, 0.1f), new Vector3(-18, 0, 0), cream);
        onHead("Muzzle", new Vector3(0, -0.09f, 0.21f), new Vector3(0.28f, 0.2f, 0.28f), Vector3.zero, cream);
        onHead("Nose", new Vector3(0, -0.045f, 0.35f), new Vector3(0.11f, 0.085f, 0.08f), Vector3.zero, black);
        onHead("Tongue", new Vector3(0, -0.2f, 0.28f), new Vector3(0.09f, 0.04f, 0.13f), new Vector3(28, 0, 0), pink);
        foreach (var s in new[] { -1f, 1f })
        {
            onHead("Eye", new Vector3(s * 0.11f, 0.055f, 0.2f), new Vector3(0.08f, 0.095f, 0.06f), Vector3.zero, black);
            onHead("Eye_Glint", new Vector3(s * 0.095f, 0.08f, 0.235f), Vector3.one * 0.024f, Vector3.zero, cream);
            onHead("Ear", new Vector3(s * 0.26f, -0.02f, -0.02f), new Vector3(0.13f, 0.4f, 0.24f), new Vector3(0, 0, s * 22f), brown);
        }
        head.localRotation = Quaternion.Euler(4, 0, 9);                       // a curious head tilt
        for (int k = 0; k < 14; k++)
        {
            float a = k * Mathf.PI / 7f, a2 = (k + 1) * Mathf.PI / 7f; var tilt = Quaternion.Euler(28, 0, 0); var c = new Vector3(0, 0.69f, 0.33f);
            Beam("Collar", dog, c + tilt * new Vector3(Mathf.Cos(a) * 0.155f, 0, Mathf.Sin(a) * 0.155f), c + tilt * new Vector3(Mathf.Cos(a2) * 0.155f, 0, Mathf.Sin(a2) * 0.155f), 0.055f, red);
        }
        part("Collar_Tag", new Vector3(0, 0.57f, 0.47f), new Vector3(0.09f, 0.1f, 0.05f), Vector3.zero, gold);
        Beam("Tail_A", dog, new Vector3(0, 0.56f, -0.44f), new Vector3(0, 0.76f, -0.62f), 0.11f, tan);
        Beam("Tail_B", dog, new Vector3(0, 0.76f, -0.62f), new Vector3(0.07f, 0.96f, -0.62f), 0.09f, brown);
        part("Tail_Tip", new Vector3(0.075f, 0.98f, -0.62f), Vector3.one * 0.11f, Vector3.zero, cream);
        return dog;
    }

    // turns a bone so that the line to its child points along "dir"
    static void Aim(Transform bone, Transform child, Vector3 dir) { if (bone && child) bone.rotation = Quaternion.FromToRotation(child.position - bone.position, dir.normalized) * bone.rotation; }
    // a posed (not animated) person; "arms" are upper / lower directions for the right arm then the left, in the person's own space
    static Transform Traveller(Transform parent, string name, Vector3 pos, float yaw, Vector3[] arms, float headDown, out Transform rightHand, out Transform leftHand)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(P(TravellerPrefab), parent); go.name = name; go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var an = go.GetComponentInChildren<Animator>(); var t = go.transform;
        System.Func<HumanBodyBones, Transform> bone = b => an.GetBoneTransform(b);
        System.Func<Vector3, Vector3> world = v => t.right * v.x + t.up * v.y + t.forward * v.z;
        Aim(bone(HumanBodyBones.RightUpperArm), bone(HumanBodyBones.RightLowerArm), world(arms[0])); Aim(bone(HumanBodyBones.RightLowerArm), bone(HumanBodyBones.RightHand), world(arms[1]));
        Aim(bone(HumanBodyBones.LeftUpperArm), bone(HumanBodyBones.LeftLowerArm), world(arms[2])); Aim(bone(HumanBodyBones.LeftLowerArm), bone(HumanBodyBones.LeftHand), world(arms[3]));
        var head = bone(HumanBodyBones.Head); if (head) head.rotation = Quaternion.AngleAxis(headDown, t.right) * head.rotation;
        rightHand = bone(HumanBodyBones.RightHand); leftHand = bone(HumanBodyBones.LeftHand);
        // a travelling pack on the back
        var chest = bone(HumanBodyBones.Spine);
        if (chest) { var pack = Put(P(FCP + "FCP_Backpack_Type1_Color1.prefab"), "Travel_Pack", t, pos.x - C.x, pos.z - C.z, yaw, 0.72f, true); if (pack) { var b = B(pack); pack.transform.position += (new Vector3(chest.position.x, chest.position.y + 0.08f, chest.position.z) - t.forward * 0.34f) - b.center; pack.transform.SetParent(chest, true); } }
        var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.35f; col.height = 1.7f; col.center = new Vector3(0, 0.85f, 0);
        return t;
    }

    static void Paw(Transform p, float x, float z, float yaw, float s, Material m)
    {
        var rot = Quaternion.Euler(0, yaw, 0); var c = W(x, 0.062f, z);
        Prim(PrimitiveType.Cylinder, "Paw_Pad", p, c, new Vector3(0.2f * s, 0.004f, 0.17f * s), rot, m);
        foreach (var t in new[] { new Vector2(-0.13f, 0.1f), new Vector2(-0.05f, 0.17f), new Vector2(0.05f, 0.17f), new Vector2(0.13f, 0.1f) })
            Prim(PrimitiveType.Cylinder, "Paw_Toe", p, c + rot * new Vector3(t.x * s, 0, t.y * s), new Vector3(0.075f * s, 0.004f, 0.095f * s), rot, m);
    }

    [MenuItem("Tools/Environment Art/Detail Day 8 Missing Dog")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay08_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_08_MissingDog").transform;
        var wp = GameObject.Find("WP_Day_08_MissingDog"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(808);
        foreach (var n in new[] { "Search_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || t.name == "Dog_Appearance_Clearing" || t.name == "Dog_Spot_Marker_Yellow" || t.name == "Search_Log") foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;
        var area = Group("Search_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var rope = M("M_Env_PathLight");
        var bark = Lit("M_Story_CabinLog", new Color(0.5f, 0.35f, 0.22f)); var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f));
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab");

        // dead-end barriers look like timber instead of red greybox
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;

        // ---------- clear the clearings, the dog trail and the sight lines ----------
        var padC = new[] { new Vector2(-1.0f, 3.2f), new Vector2(7.8f, -6.2f), new Vector2(2.0f, 30.0f) }; var padR = new[] { new Vector2(6.8f, 4.8f), new Vector2(6.0f, 4.4f), new Vector2(6.8f, 5.6f) };
        var focus = new[] { new Vector2(-4.8f, 5.8f), new Vector2(1.8f, 5.4f), new Vector2(7, -4), new Vector2(10.5f, -7), new Vector2(5, -9), new Vector2(3, 11), new Vector2(4, 16), new Vector2(3, 21), new Vector2(-1.8f, 23.8f), new Vector2(2, 30), new Vector2(4.5f, 31.5f), new Vector2(-34.5f, 31f) };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (q.x < -45 || q.x > 40 || q.y < -35 || q.y > 48) continue;
            bool tree = t.name.StartsWith("Env_GPTree"); bool cut = false;
            for (int i = 0; i < 3; i++) { float m = tree ? 3.0f : -0.2f; var d = q - padC[i]; if ((d.x * d.x) / ((padR[i].x + m) * (padR[i].x + m)) + (d.y * d.y) / ((padR[i].y + m) * (padR[i].y + m)) < 1f) cut = true; }
            if (PathDist(DogTrail, q.x, q.y) < (tree ? 3.6f : 1.3f)) cut = true;
            if (Vector2.Distance(q, new Vector2(-34.5f, 31f)) < (tree ? 5f : 1.8f)) cut = true;
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float side = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 14f && side < 4.0f) cut = true; }
                if (SegDist(q, new Vector2(-28f, 26f), new Vector2(-40f, 34f)) < 4.5f) cut = true;          // opening view
                if (SegDist(q, new Vector2(-2.5f, 23f), new Vector2(4f, 31.5f)) < 4.5f) cut = true;         // closing view
            }
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // ---------- ground ----------
        var land = M("Greybox/GB_Landing_Dirt"); var padNames = new[] { "Junction_Pad", "Search_Pad", "Dog_Clearing_Pad" };
        for (int i = 0; i < 3; i++) Prim(PrimitiveType.Cylinder, padNames[i], area, W(padC[i].x, Y - 0.012f - i * 0.001f, padC[i].y), new Vector3(padR[i].x * 2f, 0.008f, padR[i].y * 2f), Quaternion.identity, land).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        // the greybox search log becomes a real fallen log (its collider stays)
        var slog = day.Find("Search_Log");
        if (slog) { var c = slog.position; var d = Quaternion.Euler(0, 40, 0) * Vector3.forward * 2.0f; Log("Fallen_Search_Log", area, new Vector3(c.x - d.x, 0.36f, c.z - d.z), new Vector3(c.x + d.x, 0.36f, c.z + d.z), 0.74f, bark, woodL); Beam("Log_Stub", area, c + Vector3.up * 0.2f, c + new Vector3(0.5f, 0.8f, -0.4f), 0.22f, bark); }

        // ---------- Beat 1 (opening): the worried traveller outside the cabin, looking at a photograph ----------
        var b1 = Group("Beat1_Opening_Traveller", story);
        var photo = Unlit("M_Story_DogPhoto", new Color(0.92f, 0.9f, 0.86f), AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_Story_DogPhoto.png")); var paper = Lit("M_Story_Paper", new Color(0.93f, 0.89f, 0.8f));
        Transform rh, lh;
        var worried = Traveller(b1, "Traveller_At_Cabin", W(-34.5f, 0.06f, 31f), 152f,
            new[] { new Vector3(0.22f, -0.8f, 0.45f), new Vector3(-0.42f, 0.4f, 0.82f), new Vector3(-0.28f, -0.96f, 0.02f), new Vector3(-0.12f, -0.97f, 0.2f) }, 16f, out rh, out lh);
        if (rh)
        {
            var held = Group("Held_Photograph", worried); held.position = rh.position + worried.forward * 0.09f + Vector3.up * 0.13f - worried.right * 0.06f;
            held.rotation = Quaternion.LookRotation(worried.forward + Vector3.down * 0.25f);
            Prim(PrimitiveType.Cube, "Card", held, held.position, new Vector3(0.31f, 0.37f, 0.012f), held.rotation, paper);
            // the picture shows on both sides, so it reads from the story camera and over the traveller's shoulder
            Prim(PrimitiveType.Quad, "Picture_Back", held, held.position - held.forward * 0.008f, new Vector3(0.29f, 0.35f, 1f), held.rotation, photo);
            Prim(PrimitiveType.Quad, "Picture_Front", held, held.position + held.forward * 0.008f, new Vector3(0.29f, 0.35f, 1f), held.rotation * Quaternion.Euler(0, 180, 0), photo);
        }
        var red = Lit("M_Story_EmergencyRed", new Color(0.72f, 0.1f, 0.07f));
        if (lh)
        {
            var leash = Group("Held_Leash", worried); var h = lh.position + Vector3.down * 0.05f;
            for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6f, a2 = (k + 1) * Mathf.PI / 6f; Beam("Leash_Loop", leash, h + worried.right * (Mathf.Sin(a) * 0.16f) + Vector3.up * (Mathf.Cos(a) * 0.24f - 0.24f), h + worried.right * (Mathf.Sin(a2) * 0.16f) + Vector3.up * (Mathf.Cos(a2) * 0.24f - 0.24f), 0.04f, red); }
        }

        // ---------- Beat 2 (arm raise): the hanging bell ----------
        var b2 = Group("Beat2_ArmRaise_HangingBell", story);
        var brass = Lit("M_Story_Brass", new Color(0.92f, 0.68f, 0.22f)); brass.SetFloat("_Smoothness", 0.55f); brass.SetFloat("_Metallic", 0.5f);
        var frame = Group("Bell_Post", b2); frame.position = W(-4.8f, 0, 6.6f);
        Beam("Post", frame, W(-4.8f, 0, 6.6f), W(-4.8f, 3.0f, 6.6f), 0.26f, weather); Beam("Arm", frame, W(-4.8f, 2.85f, 6.75f), W(-4.8f, 2.85f, 5.35f), 0.17f, weather); Beam("Brace", frame, W(-4.8f, 2.2f, 6.55f), W(-4.8f, 2.8f, 5.95f), 0.1f, weather);
        var pc = frame.gameObject.AddComponent<CapsuleCollider>(); pc.radius = 0.18f; pc.height = 3f; pc.center = new Vector3(0, 1.5f, 0);
        var bell = Group("Bell", b2); bell.position = W(-4.8f, 2.78f, 5.5f);
        Beam("Bell_Hanger", bell, W(-4.8f, 2.8f, 5.5f), W(-4.8f, 2.55f, 5.5f), 0.07f, woodD);
        Prim(PrimitiveType.Sphere, "Bell_Crown", bell, W(-4.8f, 2.4f, 5.5f), new Vector3(0.36f, 0.34f, 0.36f), Quaternion.identity, brass);
        Prim(PrimitiveType.Cylinder, "Bell_Body", bell, W(-4.8f, 2.27f, 5.5f), new Vector3(0.38f, 0.13f, 0.38f), Quaternion.identity, brass);
        Prim(PrimitiveType.Cylinder, "Bell_Lip", bell, W(-4.8f, 2.13f, 5.5f), new Vector3(0.52f, 0.035f, 0.52f), Quaternion.identity, brass);
        Prim(PrimitiveType.Sphere, "Bell_Clapper", bell, W(-4.8f, 2.05f, 5.5f), Vector3.one * 0.12f, Quaternion.identity, woodD);
        Beam("Pull_Rope", bell, W(-4.8f, 2.05f, 5.5f), W(-4.8f, 1.55f, 5.4f), 0.05f, rope); Prim(PrimitiveType.Sphere, "Pull_Knot", bell, W(-4.8f, 1.5f, 5.39f), Vector3.one * 0.15f, Quaternion.identity, rope);

        // ---------- Beat 3 (squat): paw prints to examine ----------
        var b3 = Group("Beat3_Squat_PawPrints", story); var print = Lit("M_Story_Footprint", new Color(0.4f, 0.24f, 0.13f));
        var look = Pickup(b3, "Paw_Prints_Examine", 0.6f, 4.6f, new Vector3(2.4f, 0.6f, 2.4f));
        foreach (var v in new[] { new Vector3(-0.5f, 3.6f, 20f), new Vector3(0.35f, 4.2f, 38f), new Vector3(0.1f, 5.0f, 12f), new Vector3(1.05f, 5.4f, 30f), new Vector3(1.0f, 6.3f, 14f) }) Paw(look, v.x, v.y, v.z, 1.35f, print);

        // ---------- Beat 4 (side bend): bushes and a tree to search around ----------
        var b4 = Group("Beat4_SideBend_SearchBushes", story);
        var spots4 = new[] { new Vector2(6.2f, -3.2f), new Vector2(11.6f, -5.6f), new Vector2(5.0f, -9.4f) };
        for (int i = 0; i < spots4.Length; i++)
        {
            var p = Pickup(b4, "Search_Bush_" + (i + 1), spots4[i].x, spots4[i].y, new Vector3(2.4f, 1.4f, 2.4f));
            Put(bushes[(i + 1) % 3], "Bush", p, spots4[i].x, spots4[i].y, R(0, 360), 2.2f, false, false, 0.0f, 0.12f);
            Put(fern, "Bush_Fern", p, spots4[i].x + 1.2f, spots4[i].y - 0.3f, R(0, 360), 1.2f, false, false, 0.0f, 0.04f);
            Put(flowers, "Bush_Flowers", p, spots4[i].x - 1.1f, spots4[i].y + 0.4f, R(0, 360), 1.0f, false, false, 0.0f, 0.04f);
        }
        var st = (GameObject)PrefabUtility.InstantiatePrefab(P(Dir + "Env_GP_SN_Tree_01.prefab"), b4); st.name = "Search_Tree"; st.transform.position = W(13.4f, 0, -9.6f); st.transform.localScale = Vector3.one * 1.5f;
        foreach (var c in st.GetComponentsInChildren<Collider>(true)) c.enabled = false; var sc = st.AddComponent<CapsuleCollider>(); sc.radius = 0.4f; sc.height = 3f; sc.center = new Vector3(0, 1.5f, 0);
        // a tuft of the dog's fur snagged on one bush is the lead
        var clue = Group("Found_Clue_Fur", b4); var fur = Lit("M_Story_DogTan", new Color(0.82f, 0.55f, 0.28f));
        for (int i = 0; i < 7; i++) Prim(PrimitiveType.Sphere, "Fur_Tuft", clue, W(6.2f + R(-0.2f, 0.2f), 0.95f + R(-0.1f, 0.15f), -4.28f + R(-0.08f, 0.08f)), new Vector3(0.16f, 0.07f, 0.07f), Quaternion.Euler(R(-40f, 40f), R(0, 360), R(-40f, 40f)), fur);
        clue.gameObject.SetActive(false);

        // ---------- Beat 5 (leg raise): paw prints leading north over roots, logs and stones ----------
        var b5 = Group("Beat5_LegRaise_FootprintTrail", story); var prints = Group("Footprint_Trail", b5);
        int step = 0;
        for (int i = 0; i + 1 < DogTrail.Length; i++)
        {
            var a = DogTrail[i]; var b = DogTrail[i + 1]; var walk = (b - a).normalized; var across = new Vector2(walk.y, -walk.x); float len = Vector2.Distance(a, b); float yaw = Mathf.Atan2(walk.x, walk.y) * Mathf.Rad2Deg;
            for (float d = 0.3f; d < len; d += 0.95f, step++)
            {
                var q = a + walk * d + across * ((step % 2 == 0 ? 0.28f : -0.28f) + Mathf.Sin(step * 0.55f) * 0.35f); if (q.y < 7.2f) continue;
                Paw(prints, q.x, q.y, yaw + R(-12f, 12f), 1.15f, print);
            }
        }
        var rough = Group("Uneven_Ground", b5);
        foreach (var v in new[] { new Vector2(2.3f, 9.0f), new Vector2(3.4f, 12.6f), new Vector2(3.8f, 16.4f), new Vector2(2.8f, 19.8f) })
        {
            float yaw = R(-24f, 24f); var side = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            Vector3 c = W(v.x, 0.1f, v.y), a = c - side * 1.35f, b = c + side * 1.35f;
            Beam("Root_A", rough, a + Vector3.down * 0.08f, c + new Vector3(0, 0.05f, 0.18f), 0.2f, bark); Beam("Root_B", rough, c + new Vector3(0, 0.05f, 0.18f), b + Vector3.down * 0.08f, 0.16f, bark);
            for (int k = 0; k < 4; k++) { var s = Put(rocks[rng.Next(5)], "Step_Rock", rough, v.x + R(-1.1f, 1.1f), v.y + R(0.7f, 2.3f), R(0, 360), R(0.4f, 0.8f), false, false, 0.0f, 0.1f); }
        }
        Log("Small_Fallen_Log", rough, W(1.9f, 0.14f, 14.4f), W(5.4f, 0.14f, 13.8f), 0.3f, bark, woodL);

        // ---------- Beat 6 (jumping jacks): the small light from Day 4 signals the dog ----------
        var b6 = Group("Beat6_JumpingJacks_SignalLight", story);
        var source = GameObject.Find("Day_04_LostBackpack").transform.Find("Story_Beats/Beat6_JumpingJacks_EmergencyLight/Emergency_Light");
        if (source)
        {
            var lamp = Object.Instantiate(source.gameObject, b6).transform; lamp.name = "Signal_Light";
            lamp.position = W(-1.7f, 0, 23.9f); lamp.rotation = Quaternion.FromToRotation(new Vector3(-0.6f, 0, 0.8f).normalized, new Vector3(0.62f, 0, 0.78f).normalized) * source.rotation;
            var lit = lamp.Find("Signal_Light_Lit"); if (lit) lit.gameObject.SetActive(false);
        }

        // ---------- Beat 7 (closing frame): the dog comes out from behind a bush; the traveller is relieved ----------
        var b7 = Group("Beat7_Closing_DogFound", story);
        Put(bushes[0], "Hiding_Bush", b7, 5.4f, 32.4f, 40, 2.7f, false, false, 0.0f, 0.15f);
        Put(bushes[2], "Hiding_Bush_Side", b7, 6.2f, 30.6f, 190, 1.7f, false, false, 0.0f, 0.1f);
        var found = Group("Dog_Appears", b7);
        var dog = Dog(found); dog.position = W(3.75f, 0.06f, 31.1f); dog.rotation = Quaternion.LookRotation(new Vector3(-0.8f, 0, -0.6f)); dog.localScale = Vector3.one * 1.05f;
        var relieved = Traveller(found, "Traveller_Relieved", W(0.9f, 0.06f, 30.4f), 80f,
            new[] { new Vector3(0.55f, -0.55f, 0.62f), new Vector3(0.12f, 0.15f, 0.98f), new Vector3(-0.55f, -0.55f, 0.62f), new Vector3(-0.12f, 0.15f, 0.98f) }, 14f, out rh, out lh);
        var heart = Group("Relief_Hearts", found);
        foreach (var v in new[] { new Vector4(2.4f, 2.15f, 30.9f, 0.17f), new Vector4(2.9f, 2.5f, 30.8f, 0.12f) })
        {
            var c = W(v.x, v.y, v.z); var pink = Unlit("M_Story_Heart", new Color(2.2f, 0.35f, 0.4f)); var facing = Quaternion.LookRotation(new Vector3(0.45f, 0, 0.9f));
            foreach (var s in new[] { -1f, 1f }) Prim(PrimitiveType.Sphere, "Heart_Lobe", heart, c + facing * new Vector3(s * v.w * 0.42f, v.w * 0.3f, 0), new Vector3(v.w, v.w, v.w * 0.5f), facing, pink);
            Prim(PrimitiveType.Cube, "Heart_Point", heart, c + facing * new Vector3(0, -v.w * 0.06f, 0), new Vector3(v.w * 0.82f, v.w * 0.82f, v.w * 0.45f), facing * Quaternion.Euler(0, 0, 45), pink);
        }
        found.gameObject.SetActive(false);

        // ---------- planting ----------
        var plants = Group("Planting", area);
        for (int i = 0; i < 230; i++)
        {
            int k = i % 3; float a = R(0, 6.283f), d = R(0.97f, 1.3f); float x = padC[k].x + Mathf.Cos(a) * padR[k].x * d, z = padC[k].y + Mathf.Sin(a) * padR[k].y * d;
            if (PathDist(Trail, x, z) < 2.2f || PathDist(DogTrail, x, z) < 1.7f) continue;
            Put((i % 7 == 0 || (k == 2 && i % 4 == 2)) ? flowers : (i % 11 == 0 ? bushes[i % 3] : (i % 9 == 0 ? fern : (i % 4 == 0 ? tall : tuft))), "Rim_Plant", plants, x, z, R(0, 360), R(0.7f, 1.5f), false, false, G(x, z), 0.04f);
        }
        for (int i = 0; i < 44; i++)
        {
            float z = R(8f, 24f), side = i % 2 == 0 ? -1f : 1f, x = 3f + side * R(2.4f, 4.6f);
            if (PathDist(DogTrail, x, z) < 2.0f || Vector2.Distance(new Vector2(x, z), new Vector2(-1.7f, 23.9f)) < 1.6f) continue;
            Put(i % 6 == 0 ? bushes[i % 3] : (i % 3 == 0 ? fern : tall), "Trail_Side_Plant", plants, x, z, R(0, 360), R(0.9f, 1.7f), false, false, G(x, z), 0.05f);
        }

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_MeetTraveller", -36.4f, 0.07f, 29.4f, -34.5f, 31f);
        Anchor(spots, "Spot_Beat2_RingBell", -4.8f, 0.07f, 4.4f, -4.8f, 6.6f);
        Anchor(spots, "Spot_Beat3_ExaminePrints", -0.7f, 0.07f, 4.9f, 0.8f, 5.0f);
        Anchor(spots, "Spot_Beat4_SearchAround", 8.2f, 0.07f, -5.4f, 6.2f, -3.2f);
        Anchor(spots, "Spot_Beat5_TrailStart", 1.9f, 0.07f, 7.6f, 4f, 15f);
        Anchor(spots, "Spot_Beat5_TrailEnd", 2.4f, 0.07f, 23.4f, 2f, 30f);
        Anchor(spots, "Spot_Beat6_JumpingJacks", 0.4f, 0.07f, 24.6f, 5f, 31.5f);
        Anchor(spots, "Spot_Beat7_Reunion", 1.2f, 0.07f, 27.6f, 3.4f, 31f);
        StoryCam(cams, "Cam_D08_Opening", W(-30.2f, 2.5f, 25.8f), W(-37.6f, 1.35f, 33.4f), 42f);
        StoryCam(cams, "Cam_D08_Bell", W(-1.4f, 3.0f, 0.4f), W(-4.2f, 1.8f, 5.8f), 45f);
        StoryCam(cams, "Cam_D08_Search", W(-0.8f, 5.8f, -6.0f), W(9.2f, 0.4f, -6.8f), 48f);
        StoryCam(cams, "Cam_D08_Trail", W(-0.6f, 4.2f, 2.0f), W(3.6f, 0.3f, 15.0f), 45f);
        StoryCam(cams, "Cam_D08_Closing", W(-0.6f, 2.5f, 26.2f), W(3.0f, 0.95f, 31.3f), 46f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day8 built; cleared=" + cleared + " areaObjects=" + area.GetComponentsInChildren<Transform>().Length;
    }
}
#endif
