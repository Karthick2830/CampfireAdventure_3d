#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 11 "The Old Farmer", laid out to the storyboard. The farm entrance is in the field's west
// fence: the greybox arch (which stood along the trail) is moved there and a stuck gate hung in it. No gameplay scripts
// or animations: later gameplay finds the props under Day_11_OldFarmer/Story_Beats and switches the "before / after" objects.
// Re-runnable (rebuilds "Farm_Area", "Story_Beats" and "Story_Cameras").
public static class EnvArtDay11
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Farm = "Assets/Gridness Studios/Lite Farm Pack/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    const string Tex = "Assets/_Project/Art/Textures/Story/";
    const string FarmerPrefab = "Assets/ToonyTinyPeople/TT_demo/prefabs/TT_demo_male_A.prefab";
    const float Y = 0.056f, GateX = 5.05f;
    static Vector3 C; static System.Random rng; static Transform terr, hills;
    static readonly Vector2[] Trail = { new Vector2(-33f, 31.8f), new Vector2(-16.6f, 21.1f), new Vector2(0, 0), new Vector2(-9.2f, -18.3f), new Vector2(-20.6f, -36.9f) };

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
    static void Ring(string n, Transform p, Vector3 centre, Vector3 a1, Vector3 a2, float radius, float dia, Material m, int steps = 16)
    { for (int k = 0; k < steps; k++) { float a = k * Mathf.PI * 2f / steps, b = (k + 1) * Mathf.PI * 2f / steps; Beam(n, p, centre + (a1 * Mathf.Cos(a) + a2 * Mathf.Sin(a)) * radius, centre + (a1 * Mathf.Cos(b) + a2 * Mathf.Sin(b)) * radius, dia, m); } }
    static Material Mat(string name, string shader, Color color, Texture2D map = null)
    {
        string path = Mats + "Environment/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color); if (map != null) m.SetTexture("_BaseMap", map); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(m); return m;
    }
    static Material Lit(string name, Color c, float smooth = 0.08f) { var m = Mat(name, "Universal Render Pipeline/Lit", c); m.SetFloat("_Smoothness", smooth); return m; }
    static Material Unlit(string name, Color c, string texture) { return Mat(name, "Universal Render Pipeline/Unlit", c, AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + texture)); }
    static void Transparent(Material m)
    {
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; EditorUtility.SetDirty(m);
    }
    // a board readable from both sides, centred on "centre", its arrow end towards "to"
    static void Sign(Transform p, string n, Vector3 centre, Vector3 to, float w, float h, Material face, Material wood, bool tip)
    {
        var g = Group(n, p); var rot = Quaternion.LookRotation(Vector3.Cross(to, Vector3.up));
        Prim(PrimitiveType.Cube, "Board", g, centre, new Vector3(w + 0.1f, h + 0.06f, 0.14f), rot, wood);
        if (tip) Prim(PrimitiveType.Cube, "Board_Tip", g, centre + to * (w * 0.5f + 0.03f), new Vector3(h * 0.72f, h * 0.72f, 0.13f), rot * Quaternion.Euler(0, 0, 45), wood);
        var mirrored = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Meshes/Story_MirroredQuad.asset");
        foreach (var s in new[] { 1f, -1f })
        {
            var normal = (rot * Vector3.forward) * s;
            var q = Prim(PrimitiveType.Quad, s > 0 ? "Face_A" : "Face_B", g, centre + normal * 0.075f, new Vector3(w, h, 1f), Quaternion.LookRotation(-normal), face);
            if (tip && Vector3.Dot(q.transform.right, to) < 0 && mirrored) q.GetComponent<MeshFilter>().sharedMesh = mirrored;
        }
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
    // the elderly farmer: posed (not animated), with a white beard and brows; "arms" are right upper / lower, left upper / lower
    static Transform Farmer(Transform parent, string name, Vector3 pos, float yaw, Vector3[] arms, float headDown, Material white, out Transform rightHand)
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
        var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.35f; col.height = 1.7f; col.center = new Vector3(0, 0.85f, 0);
        return t;
    }
    // one gate leaf from a hinge post reaching along "dir"
    static void Leaf(Transform p, Vector3 hinge, Vector3 dir, float length, float sag, Material rail, Material post)
    {
        var end = hinge + dir * length + Vector3.down * sag;
        foreach (var h in new[] { 0.35f, 0.78f, 1.22f }) Beam("Gate_Rail", p, hinge + Vector3.up * h, end + Vector3.up * h, 0.13f, rail);
        Beam("Gate_Brace", p, hinge + Vector3.up * 0.35f, end + Vector3.up * 1.22f, 0.1f, rail);
        foreach (var f in new[] { 0.04f, 0.5f, 0.97f }) { var q = Vector3.Lerp(hinge, end, f); Beam("Gate_Upright", p, q + Vector3.up * 0.18f, q + Vector3.up * 1.45f, 0.14f, post); }
    }

    [MenuItem("Tools/Environment Art/Detail Day 11 Old Farmer")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay11_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_11_OldFarmer").transform;
        var wp = GameObject.Find("WP_Day_11_OldFarmer"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(1111);
        foreach (var n in new[] { "Farm_Area", "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "PlayArea_Clearing" || t.name == "Farmer_Interaction_Space_Yellow" || t.name == "Farm_Sign_Yellow" || t.name == "Post_L" || t.name == "Post_R" || t.name == "Lintel" || t.name == "Handle_Yellow" || t.name == "Base" || t.name == "Body" || t.name == "Spout")
                foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;
        var area = Group("Farm_Area", day); var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var metal = M("M_Env_Metal"); var rope = M("M_Env_PathLight");
        var weather = Lit("M_Story_WeatheredWood", new Color(0.44f, 0.33f, 0.24f)); var weatherL = Lit("M_Story_WeatheredWoodLight", new Color(0.58f, 0.47f, 0.34f)); var logM = Lit("M_Story_CabinLog", new Color(0.5f, 0.35f, 0.22f));
        var stoneM = Lit("M_Story_HearthStone", new Color(0.5f, 0.47f, 0.45f));
        var orange = Lit("M_Story_VegPumpkin", new Color(0.93f, 0.45f, 0.08f)); var carrot = Lit("M_Story_VegCarrot", new Color(0.95f, 0.52f, 0.12f)); var leaf = Lit("M_Story_Moss", new Color(0.32f, 0.43f, 0.16f));
        var tomato = Lit("M_Story_EmergencyRed", new Color(0.72f, 0.1f, 0.07f)); var cabbage = Lit("M_Story_VegCabbage", new Color(0.55f, 0.76f, 0.34f)); var straw = Lit("M_Story_Straw", new Color(0.86f, 0.66f, 0.24f));
        var white = Lit("M_Story_BeardWhite", new Color(0.92f, 0.91f, 0.88f)); var iron = Lit("M_Story_PumpIron", new Color(0.2f, 0.33f, 0.3f), 0.45f);
        var rocks = new GameObject[5]; for (int i = 0; i < 5; i++) rocks[i] = P(Dir + "Env_GP_SN_Rock_0" + (i + 1) + ".prefab");
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab");

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial && r.sharedMaterial.name.Contains("Blocked") && Vector3.Distance(r.bounds.center, C) < 80f) r.sharedMaterial = r.name.Contains("Slats") ? wood : woodD;

        // the greybox arch stood along the trail with a post in it: it now frames the farm entrance in the west fence
        var arch = day.Find("Farm_Entrance_Arch");
        if (arch) { arch.position = W(GateX, 0, 0); arch.rotation = Quaternion.Euler(0, 90, 0); var s = arch.Find("Farm_Sign_Yellow"); if (s) foreach (var c in s.GetComponents<Collider>()) c.enabled = false; }
        // open the west fence between the arch posts
        var west = day.Find("Field_Fence_W");
        if (west) foreach (Transform f in west) { float z = f.position.z - C.z; if (Mathf.Abs(z) < 3.2f) { foreach (var r in f.GetComponentsInChildren<Renderer>()) r.enabled = false; foreach (var c in f.GetComponentsInChildren<Collider>()) c.enabled = false; } }
        Physics.SyncTransforms();

        // ---------- clear the entrance yard and the sight lines ----------
        var padC = new[] { new Vector2(0.4f, -0.8f), new Vector2(1.8f, 8.2f) }; var padR = new[] { new Vector2(5.6f, 6.4f), new Vector2(3.0f, 2.8f) };
        var focus = new[] { new Vector2(4.5f, 0), new Vector2(3.9f, 2.4f), new Vector2(2.2f, -3.8f), new Vector2(4.5f, 5), new Vector2(4.5f, -5), new Vector2(2, 8), new Vector2(0, 0) };
        var iso = new Vector2(-0.7071f, -0.7071f); var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            var q = new Vector2(t.position.x - C.x, t.position.z - C.z); if (Mathf.Abs(q.x) > 40 || Mathf.Abs(q.y) > 48) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.Contains("Mush") || t.name.StartsWith("Tree"); bool cut = false;
            for (int i = 0; i < 2; i++) { float m = tree ? 3.5f : -0.2f; var d = q - padC[i]; if ((d.x * d.x) / ((padR[i].x + m) * (padR[i].x + m)) + (d.y * d.y) / ((padR[i].y + m) * (padR[i].y + m)) < 1f) cut = true; }
            if (q.x > 4.0f && q.x < 20f && q.y > -13f && q.y < 13f) cut = true;                                   // the field
            if (q.x > 7f && q.x < 19f && q.y > 13f && q.y < 27f) cut = true;                                      // the barn
            if (tree)
            {
                foreach (var f in focus) { var d = q - f; float along = Vector2.Dot(d, iso); float side = Mathf.Abs(d.x * iso.y - d.y * iso.x); if (along > -1f && along < 15f && side < 4.4f) cut = true; }
                if (SegDist(q, new Vector2(-15f, 13f), new Vector2(7f, 0f)) < 6.0f) cut = true;                   // opening view
                if (SegDist(q, new Vector2(-3f, 9f), new Vector2(2.5f, -26f)) < 5.0f) cut = true;                 // the way to the market
            }
            if (cut) victims.Add(t.gameObject);
        }
        int cleared = 0; foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        Physics.SyncTransforms();

        // ---------- ground ----------
        var land = M("Greybox/GB_Landing_Dirt");
        for (int i = 0; i < 2; i++) Prim(PrimitiveType.Cylinder, i == 0 ? "Entrance_Yard_Pad" : "Pump_Pad", area, W(padC[i], Y - 0.012f - i * 0.001f), new Vector3(padR[i].x * 2f, 0.008f, padR[i].y * 2f), Quaternion.identity, land).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // ---------- the entrance frame ----------
        var frame = Group("Entrance_Frame", area);
        foreach (var z in new[] { -3f, 3f }) { Beam("Log_Post", frame, W(GateX, 0, z), W(GateX, 4.0f, z), 0.56f, logM); Prim(PrimitiveType.Cylinder, "Post_Cap", frame, W(GateX, 4.03f, z), new Vector3(0.7f, 0.07f, 0.7f), Quaternion.identity, woodD); Put(rocks[rng.Next(5)], "Post_Stone", frame, GateX - 0.5f, z + Mathf.Sign(z) * 0.2f, R(0, 360), 0.7f, false, false, 0.0f, 0.1f); }
        Beam("Lintel_Log", frame, W(GateX, 4.15f, -3.6f), W(GateX, 4.15f, 3.6f), 0.4f, logM);
        Sign(frame, "Farm_Sign", W(GateX, 4.78f, 0), Vector3.forward, 2.6f, 0.82f, Unlit("M_Story_FarmSign", new Color(0.92f, 0.88f, 0.82f), "T_Story_FarmSign.png"), wood, false);

        // ---------- Beat 1 (opening): the farmer beside the stuck gate ----------
        var b1 = Group("Beat1_Opening_Farmer", story);
        Transform hand;
        var farmer = Farmer(b1, "Farmer_At_Gate", W(3.75f, 0.06f, 2.05f), 252f,
            new[] { new Vector3(0.62f, -0.76f, 0.1f), new Vector3(0.3f, -0.88f, 0.36f), new Vector3(-0.3f, -0.95f, 0.05f), new Vector3(-0.1f, -0.96f, 0.22f) }, 5f, white, out hand);
        if (hand) { var h = hand.position + farmer.forward * 0.07f; var cane = Group("Walking_Stick", farmer); Beam("Stick", cane, h + Vector3.up * 0.08f, new Vector3(h.x + farmer.forward.x * 0.2f, 0.07f, h.z + farmer.forward.z * 0.2f), 0.06f, woodD); Beam("Stick_Grip", cane, h + Vector3.up * 0.1f - farmer.right * 0.1f, h + Vector3.up * 0.1f + farmer.right * 0.1f, 0.075f, woodD); }

        // ---------- Beat 2 (arm raise): the stuck gate and its wooden latch ----------
        var b2 = Group("Beat2_ArmRaise_GateLatch", story);
        var closed = Group("Gate_Closed_Stuck", b2);
        Leaf(closed, W(GateX, 0, -2.7f), Vector3.forward, 2.66f, 0.09f, weather, weatherL); Leaf(closed, W(GateX, 0, 2.7f), Vector3.back, 2.66f, 0.02f, weather, weatherL);
        var block = Group("Gate_Collider", closed); block.position = W(GateX, 0.85f, 0); block.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.3f, 1.7f, 5.6f);
        var latch = Group("Latch_Down", closed);
        Beam("Latch_Bar", latch, W(GateX - 0.18f, 1.05f, -0.75f), W(GateX - 0.18f, 1.02f, 0.75f), 0.17f, woodL);
        foreach (var z in new[] { -0.45f, 0.45f }) Prim(PrimitiveType.Cube, "Latch_Bracket", latch, W(GateX - 0.12f, 1.0f, z), new Vector3(0.22f, 0.3f, 0.12f), Quaternion.identity, metal);
        Ring("Latch_Rope", latch, W(GateX - 0.3f, 0.86f, 0.0f), Vector3.forward, Vector3.up, 0.15f, 0.04f, rope, 10);
        var opened = Group("Gate_Open", b2);
        Leaf(opened, W(GateX, 0, -2.7f), new Vector3(0.95f, 0, 0.31f).normalized, 2.66f, 0.04f, weather, weatherL); Leaf(opened, W(GateX, 0, 2.7f), new Vector3(0.95f, 0, -0.31f).normalized, 2.66f, 0.02f, weather, weatherL);
        Beam("Latch_Bar_Lifted", opened, W(GateX + 0.1f, 1.1f, -2.5f), W(GateX + 1.3f, 1.9f, -2.1f), 0.15f, woodL);
        opened.gameObject.SetActive(false);

        // ---------- Beat 3 (squat): a basket tipped over, vegetables on the ground ----------
        var b3 = Group("Beat3_Squat_FallenVegetables", story);
        var basket = Group("Tipped_Basket", b3); var bc = W(1.5f, 0.42f, -5.1f); var axis = new Vector3(0.7f, 0.05f, 0.7f).normalized; var ax1 = Vector3.Cross(axis, Vector3.up).normalized; var ax2 = Vector3.Cross(ax1, axis);
        for (int i = 0; i < 6; i++) Ring("Basket_Weave", basket, bc + axis * (i * 0.14f - 0.35f), ax1, ax2, 0.28f + i * 0.026f, 0.09f, i % 2 == 0 ? straw : rope, 16);
        Prim(PrimitiveType.Cylinder, "Basket_Base", basket, bc - axis * 0.4f, new Vector3(0.58f, 0.03f, 0.58f), Quaternion.FromToRotation(Vector3.up, axis), rope);
        Ring("Basket_Handle", basket, bc + axis * 0.36f, ax1, ax2, 0.46f, 0.07f, woodL, 18);
        var spots3 = new[] { new Vector2(2.9f, -4.2f), new Vector2(1.3f, -3.1f), new Vector2(3.1f, -6.1f), new Vector2(-0.1f, -5.9f) };
        for (int i = 0; i < spots3.Length; i++)
        {
            var p = Pickup(b3, "Pickup_Vegetables_" + (i + 1), spots3[i], new Vector3(1.3f, 0.7f, 1.3f));
            for (int k = 0; k < 4; k++)
            {
                var q = spots3[i] + new Vector2(R(-0.4f, 0.4f), R(-0.4f, 0.4f)); float yaw = R(0, 360);
                if (i == 0) { if (k > 1) continue; float s = R(0.42f, 0.55f); Ball("Pumpkin", p, W(q, Y + s * 0.36f), new Vector3(s, s * 0.75f, s), Quaternion.Euler(0, yaw, R(-14f, 14f)), orange); Beam("Pumpkin_Stem", p, W(q, Y + s * 0.7f), W(q, Y + s * 0.95f), 0.08f, leaf); }
                else if (i == 1) { var d = Quaternion.Euler(0, yaw, 0) * Vector3.forward; Ball("Carrot", p, W(q, Y + 0.07f), new Vector3(0.13f, 0.13f, 0.5f), Quaternion.LookRotation(d), carrot); Ball("Carrot_Top", p, W(q, Y + 0.08f) + d * 0.3f, new Vector3(0.18f, 0.08f, 0.24f), Quaternion.LookRotation(d), leaf); }
                else if (i == 2) { Ball("Tomato", p, W(q, Y + 0.11f), Vector3.one * R(0.2f, 0.27f), Quaternion.Euler(0, yaw, 0), tomato); Ball("Tomato_Leaf", p, W(q, Y + 0.23f), new Vector3(0.12f, 0.04f, 0.12f), Quaternion.Euler(0, yaw, 0), leaf); }
                else { if (k > 2) continue; float s = R(0.32f, 0.42f); Ball("Cabbage", p, W(q, Y + s * 0.42f), new Vector3(s, s * 0.85f, s), Quaternion.Euler(R(-20f, 20f), yaw, 0), cabbage); Ball("Cabbage_Leaf", p, W(q, Y + s * 0.2f), new Vector3(s * 1.35f, s * 0.35f, s * 1.1f), Quaternion.Euler(0, yaw, 12), leaf); }
            }
        }

        // ---------- Beat 4 (side bend): the fence to check on both sides of the entrance ----------
        var b4 = Group("Beat4_SideBend_CheckFence", story);
        foreach (var s in new[] { 1f, -1f })
        {
            var side = Group(s > 0 ? "Fence_Check_Left" : "Fence_Check_Right", b4); float z = s * 5.2f;
            Beam("Loose_Rail", side, W(GateX - 0.28f, 1.15f, z - s * 0.9f), W(GateX - 0.5f, 0.12f, z + s * 0.9f), 0.13f, woodL);
            Beam("Leaning_Post", side, W(GateX - 0.35f, 0.0f, z + s * 1.4f), W(GateX - 0.75f, 1.25f, z + s * 1.55f), 0.2f, weather);
            Prim(PrimitiveType.Cube, "Rag_Marker", side, W(GateX - 0.62f, 0.92f, z + s * 1.52f), new Vector3(0.28f, 0.22f, 0.06f), Quaternion.Euler(0, 90, 20), tomato);
            Put(tall, "Fence_Weed", side, GateX - 0.7f, z - s * 0.4f, R(0, 360), 1.0f, false, false, 0.02f, 0.03f);
        }

        // ---------- Beat 5 (leg raise): the muddy way in ----------
        var b5 = Group("Beat5_LegRaise_MuddyEntrance", story);
        var mud = Lit("M_Story_Mud", new Color(0.36f, 0.21f, 0.11f), 0.18f); var mudWet = Lit("M_Story_MudWet", new Color(0.24f, 0.14f, 0.08f), 0.42f);
        int mi = 0;
        for (float x = 1.7f; x <= 7.0f; x += 0.75f)
            foreach (var z in new[] { -1.2f, 0f, 1.2f })
                Prim(PrimitiveType.Cylinder, "Mud_Patch", b5, W(x + R(-0.25f, 0.25f), 0.066f + (mi++ % 5) * 0.0012f, z + R(-0.35f, 0.35f)), new Vector3(R(1.0f, 1.7f), 0.004f, R(0.9f, 1.4f)), Quaternion.Euler(0, R(0, 180), 0), mud).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (int i = 0; i < 7; i++) Prim(PrimitiveType.Cylinder, "Mud_Puddle", b5, W(R(2.0f, 6.6f), 0.0745f, R(-1.4f, 1.4f)), new Vector3(R(0.4f, 0.95f), 0.002f, R(0.3f, 0.6f)), Quaternion.Euler(0, R(0, 180), 0), mudWet);
        for (int i = 0; i < 5; i++) { float x = 2.1f + i * 1.1f; Prim(PrimitiveType.Cube, "Stepping_Plank_" + (i + 1), b5, W(x, 0.115f, i % 2 == 0 ? 0.42f : -0.42f), new Vector3(0.42f, 0.08f, 1.15f), Quaternion.Euler(0, R(-18f, 18f), R(-3f, 3f)), i % 2 == 0 ? weatherL : weather); }

        // ---------- Beat 6 (jumping jacks): the farm water pump (greybox colliders stay) ----------
        var b6 = Group("Beat6_JumpingJacks_WaterPump", story); var pump = Group("Hand_Pump", b6); var pp = new Vector2(2f, 8f); pump.position = W(pp, 0);
        Prim(PrimitiveType.Cylinder, "Plinth", pump, W(pp, 0.18f), new Vector3(1.35f, 0.18f, 1.35f), Quaternion.identity, stoneM);
        Beam("Barrel", pump, W(pp, 0.3f), W(pp, 1.55f), 0.4f, iron); Prim(PrimitiveType.Cylinder, "Collar_Low", pump, W(pp, 0.45f), new Vector3(0.52f, 0.06f, 0.52f), Quaternion.identity, iron); Prim(PrimitiveType.Cylinder, "Collar_Top", pump, W(pp, 1.58f), new Vector3(0.52f, 0.07f, 0.52f), Quaternion.identity, iron);
        Ball("Finial", pump, W(pp, 1.75f), Vector3.one * 0.24f, Quaternion.identity, iron);
        var spoutEnd = W(2.9f, 1.18f, 8f); Beam("Spout", pump, W(2.12f, 1.35f, 8f), spoutEnd + Vector3.up * 0.14f, 0.16f, iron); Beam("Spout_Mouth", pump, spoutEnd + Vector3.up * 0.16f, spoutEnd, 0.17f, iron);
        Beam("Handle", pump, W(1.85f, 1.62f, 8f), W(0.95f, 2.05f, 8f), 0.1f, iron); Beam("Handle_Grip", pump, W(0.95f, 2.05f, 7.72f), W(0.95f, 2.05f, 8.28f), 0.11f, woodL);
        var trough = Group("Water_Trough", pump); var tc = new Vector2(3.4f, 8f);
        Prim(PrimitiveType.Cube, "Trough_Base", trough, W(tc, 0.12f), new Vector3(1.4f, 0.1f, 0.85f), Quaternion.identity, weather);
        foreach (var s in new[] { -1f, 1f }) { Prim(PrimitiveType.Cube, "Trough_Side", trough, W(3.4f, 0.34f, 8f + s * 0.4f), new Vector3(1.45f, 0.4f, 0.09f), Quaternion.identity, weatherL); Prim(PrimitiveType.Cube, "Trough_End", trough, W(3.4f + s * 0.7f, 0.34f, 8f), new Vector3(0.09f, 0.4f, 0.86f), Quaternion.identity, weather); }
        var water = Lit("M_Story_PumpWater", new Color(0.35f, 0.72f, 0.95f, 0.75f), 0.9f); Transparent(water);
        var running = Group("Pump_Water_Running", b6); var splash = W(3.18f, 0.5f, 8f); var prev = spoutEnd;
        for (int i = 1; i <= 6; i++) { float t = i / 6f; var q = Vector3.Lerp(spoutEnd, splash, t) + new Vector3(0.14f * Mathf.Sin(t * Mathf.PI), 0, 0); Beam("Water_Stream", running, prev, q, 0.13f - 0.01f * i, water); prev = q; }
        Prim(PrimitiveType.Cube, "Trough_Water", running, W(tc, 0.45f), new Vector3(1.32f, 0.02f, 0.72f), Quaternion.identity, water);
        for (int i = 0; i < 14; i++) Ball("Splash_Drop", running, splash + new Vector3(R(-0.3f, 0.3f), R(0.02f, 0.38f), R(-0.28f, 0.28f)), Vector3.one * R(0.04f, 0.1f), Quaternion.identity, water);
        running.gameObject.SetActive(false);

        // ---------- Beat 7 (closing frame): the farmer points the way to the market ----------
        var b7 = Group("Beat7_Closing_PointToMarket", story);
        var toMarket = new Vector3(0.05f, 0, -1f).normalized;
        Transform h2;
        var pointing = Farmer(b7, "Farmer_Pointing", W(3.75f, 0.06f, 2.05f), 262f,
            new[] { new Vector3(0.55f, -0.83f, 0.08f), new Vector3(0.3f, -0.9f, 0.3f), new Vector3(-0.97f, 0.06f, 0.2f), new Vector3(-0.97f, 0.16f, 0.18f) }, 0f, white, out h2);
        pointing.gameObject.SetActive(false);
        var signAt = new Vector2(-4.4f, -5.0f); var mp = Group("Market_Signpost", b7); mp.position = W(signAt, 0);
        Beam("Signpost", mp, W(signAt, 0), W(signAt, 2.5f), 0.26f, weather);
        Sign(mp, "Market_Board", W(signAt, 2.1f) + toMarket * 1.2f, toMarket, 2.1f, 0.68f, Unlit("M_Story_MarketSign", new Color(0.92f, 0.88f, 0.82f), "T_Story_MarketSign.png"), wood, true);
        var pc = mp.gameObject.AddComponent<CapsuleCollider>(); pc.radius = 0.16f; pc.height = 2.5f; pc.center = new Vector3(0, 1.25f, 0);

        // ---------- farm dressing: barn, hay, scarecrow, edge planting ----------
        var dress = Group("Farm_Dressing", area);
        var barn = Put(P(Dir + "Env_House_2.prefab"), "Farm_Barn", dress, 13f, 20f, 215, 7.2f, true, true, G(13f, 20f), 0.1f);
        foreach (var v in new[] { new Vector4(8.2f, 14.6f, 0, 20), new Vector4(9.8f, 14.9f, 0, -15), new Vector4(9.0f, 14.7f, 1, 5), new Vector4(7.1f, -14.4f, 0, 70) })
        {
            var c = W(v.x, 0.55f + v.z * 0.95f, v.y); var d = Quaternion.Euler(0, v.w, 0) * Vector3.right;
            Beam("Hay_Bale", dress, c - d * 0.65f, c + d * 0.65f, 1.05f, straw); Ring("Bale_Twine", dress, c - d * 0.25f, Vector3.Cross(d, Vector3.up), Vector3.up, 0.535f, 0.05f, woodD, 14); Ring("Bale_Twine", dress, c + d * 0.25f, Vector3.Cross(d, Vector3.up), Vector3.up, 0.535f, 0.05f, woodD, 14);
        }
        var crow = Group("Scarecrow", dress); var sc = new Vector2(17.6f, 3.0f);
        Beam("Pole", crow, W(sc, 0), W(sc, 2.35f), 0.17f, weather); Beam("Arms", crow, W(17.6f, 1.75f, 2.0f), W(17.6f, 1.75f, 4.0f), 0.13f, weather);
        Prim(PrimitiveType.Cube, "Shirt", crow, W(sc, 1.5f), new Vector3(0.5f, 0.75f, 0.85f), Quaternion.identity, tomato);
        Ball("Head_Sack", crow, W(sc, 2.18f), Vector3.one * 0.55f, Quaternion.identity, rope); Prim(PrimitiveType.Cylinder, "Hat_Brim", crow, W(sc, 2.46f), new Vector3(0.9f, 0.03f, 0.9f), Quaternion.identity, straw); Prim(PrimitiveType.Cylinder, "Hat_Crown", crow, W(sc, 2.62f), new Vector3(0.46f, 0.17f, 0.46f), Quaternion.identity, straw);
        foreach (var z in new[] { 2.0f, 4.0f }) Ball("Straw_Hand", crow, W(17.6f, 1.75f, z), new Vector3(0.24f, 0.24f, 0.34f), Quaternion.identity, straw);
        Put(P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab"), "Veg_Crate", dress, 6.6f, -9.4f, 15, 1.2f, false, true, 0.05f);
        Put(P(Farm + "Tomato_Crate.prefab"), "Tomato_Crate", dress, 6.4f, -7.6f, -20, 1.1f, false, false, 0.05f);
        var plants = Group("Planting", area);
        for (int i = 0; i < 170; i++)
        {
            int k = i % 2; float a = R(0, 6.283f), d = R(0.97f, 1.32f); var q = padC[k] + new Vector2(Mathf.Cos(a) * padR[k].x * d, Mathf.Sin(a) * padR[k].y * d);
            if (TrailDist(q) < 2.4f || (q.x > 3.6f && Mathf.Abs(q.y) < 4.2f) || (q.x > 6f && Mathf.Abs(q.y) < 13f) || Vector2.Distance(q, pp) < 2.0f || Vector2.Distance(q, new Vector2(1.8f, -4.8f)) < 2.4f) continue;
            Put(i % 6 == 0 ? flowers : (i % 17 == 0 ? bushes[i % 3] : (i % 5 == 0 ? tall : tuft)), "Rim_Plant", plants, q.x, q.y, R(0, 360), R(0.6f, 1.2f), false, false, G(q.x, q.y), 0.04f);
        }
        for (float z = -12.4f; z <= 12.4f; z += 0.9f) if (Mathf.Abs(z) > 4.4f) Put((int)(z * 10) % 4 == 0 ? flowers : tuft, "Fence_Foot_Plant", plants, GateX - 0.45f + R(-0.2f, 0.1f), z, R(0, 360), R(0.6f, 1.1f), false, false, 0.01f, 0.03f);

        // ---------- interaction spots and story cameras ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_MeetFarmer", new Vector2(1.5f, 1.4f), new Vector2(3.75f, 2.05f));
        Anchor(spots, "Spot_Beat2_LiftLatch", new Vector2(3.8f, -0.35f), new Vector2(GateX, 0f));
        Anchor(spots, "Spot_Beat3_PickUpVegetables", new Vector2(0.9f, -4.5f), new Vector2(2.8f, -4.6f));
        Anchor(spots, "Spot_Beat4_Fence_Left", new Vector2(3.2f, 5.2f), new Vector2(GateX, 5.2f));
        Anchor(spots, "Spot_Beat4_Fence_Right", new Vector2(3.2f, -5.9f), new Vector2(GateX, -5.4f));
        Anchor(spots, "Spot_Beat5_MudStart", new Vector2(1.0f, 0.1f), new Vector2(8f, 0f));
        Anchor(spots, "Spot_Beat5_MudEnd", new Vector2(6.7f, 0f), new Vector2(12f, 0f));
        Anchor(spots, "Spot_Beat6_JumpingJacks", new Vector2(0.0f, 6.0f), pp);
        Anchor(spots, "Spot_Beat7_FarmerDirections", new Vector2(0.6f, 2.8f), new Vector2(3.75f, 2.05f));
        StoryCam(cams, "Cam_D11_Opening", W(-9.5f, 4.6f, 5.8f), W(5.0f, 1.3f, -0.6f), 48f);
        StoryCam(cams, "Cam_D11_Latch", W(-0.8f, 2.7f, -2.7f), W(5.0f, 1.1f, 0.5f), 45f);
        StoryCam(cams, "Cam_D11_Vegetables", W(-2.4f, 3.4f, -9.4f), W(2.0f, 0.2f, -4.4f), 45f);
        StoryCam(cams, "Cam_D11_Entrance", W(-5.8f, 4.4f, -2.4f), W(5.0f, 0.5f, 0.4f), 48f);
        StoryCam(cams, "Cam_D11_Pump", W(-1.6f, 2.9f, 3.6f), W(2.8f, 0.9f, 8.1f), 45f);
        StoryCam(cams, "Cam_D11_Closing", W(-0.4f, 2.7f, 7.6f), W(2.2f, 1.2f, -2.0f), 52f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        EnvArtSigns.Fix();
        return "day11 built; cleared=" + cleared + " areaObjects=" + area.GetComponentsInChildren<Transform>().Length + " barn=" + (barn != null);
    }
}
#endif
