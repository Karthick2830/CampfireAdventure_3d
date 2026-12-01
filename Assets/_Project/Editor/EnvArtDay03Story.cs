#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Day 3 storyboard layout: named props, interaction spots and "after" states for each story beat. No gameplay scripts;
// later gameplay can find the objects by name under Day_03_WoodenBridge/Story_Beats. Re-runnable.
public static class EnvArtDay03Story
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    static Vector3 C; static System.Random rng;

    static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); }
    static Vector3 W(float x, float y, float z) { return new Vector3(C.x + x, y, C.z + z); }
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    static Transform Group(string n, Transform p) { var g = new GameObject(n).transform; g.SetParent(p, false); return g; }
    static GameObject Prim(PrimitiveType t, string n, Transform p, Vector3 pos, Vector3 scale, Quaternion rot, Material m, bool collide)
    {
        var g = GameObject.CreatePrimitive(t); g.name = n; g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m; if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
    }
    static void Beam(string n, Transform p, Vector3 a, Vector3 b, float dia, Material m)
    { var d = b - a; Prim(PrimitiveType.Cylinder, n, p, (a + b) * 0.5f, new Vector3(dia, d.magnitude * 0.5f, dia), Quaternion.FromToRotation(Vector3.up, d.normalized), m, false); }
    static void Curve(string n, Transform p, Vector3 a, Vector3 ctrl, Vector3 b, float dia, Material m)
    {
        Vector3 prev = a;
        for (int i = 1; i <= 7; i++) { float t = i / 7f; var q = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * ctrl + t * t * b; Beam(n + "_" + i, p, prev, q, dia, m); prev = q; }
    }
    static void Anchor(Transform p, string name, Vector3 pos, Vector3 lookAt)
    { var t = Group(name, p); t.position = pos; var d = lookAt - pos; d.y = 0; if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized); }
    static void StoryCam(Transform p, string name, Vector3 pos, Vector3 look)
    {
        var go = Group(name, p).gameObject; go.transform.position = pos; go.transform.LookAt(look);
        var c = go.AddComponent<Camera>(); c.fieldOfView = 45f; c.farClipPlane = 600f; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.62f, 0.46f, 0.42f);
        var main = Camera.main; if (main) { c.backgroundColor = main.backgroundColor; }
        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true;
        go.SetActive(false);
    }

    // Joins both walk ramps to the deck (the greybox abutment collider already carries the player there): boards over the
    // abutments, beams under the ramps, and the abutment boulders sunk below the walking surface. Visual only, re-runnable.
    [MenuItem("Tools/Environment Art/Detail Day 3 Bridge Ends")]
    public static string FixBridgeEnds()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var wp = GameObject.Find("WP_Day_03_WoodenBridge"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        var restyle = GameObject.Find("Day_03_WoodenBridge").transform.Find("Damaged_Bridge/Restyle"); if (restyle == null) return "build Day 3 first";
        var old = restyle.Find("Bridge_Ends"); if (old) Object.DestroyImmediate(old.gameObject);
        var ends = Group("Bridge_Ends", restyle);
        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight");
        foreach (var s in new[] { -1f, 1f })
        {
            string tag = s < 0 ? "S" : "N";
            Prim(PrimitiveType.Cube, "Landing_Board_" + tag + "_0", ends, W(0, 0.52f, s * 9.19f), new Vector3(3.62f, 0.2f, 0.52f), Quaternion.Euler(0, 0.8f * s, 0), wood, false);
            Prim(PrimitiveType.Cube, "Landing_Board_" + tag + "_1", ends, W(0, 0.46f, s * 8.65f), new Vector3(3.74f, 0.2f, 0.5f), Quaternion.Euler(0, -1.1f * s, 0), woodL, false);
            foreach (var x in new[] { -1.55f, 1.55f })
            {
                Vector3 a = W(x, 0.23f, s * 9.5f), b = W(x, -0.2f + 0.14f, s * 13.1f), c = W(x, 0.27f, s * 8.35f);
                Prim(PrimitiveType.Cube, "Ramp_Beam_" + tag, ends, (a + b) * 0.5f, new Vector3(0.26f, 0.2f, (b - a).magnitude), Quaternion.LookRotation((b - a).normalized), woodD, false);
                Prim(PrimitiveType.Cube, "Landing_Beam_" + tag, ends, (a + c) * 0.5f, new Vector3(0.26f, 0.2f, (c - a).magnitude), Quaternion.LookRotation((c - a).normalized), woodD, false);
            }
        }
        int sunk = 0;
        foreach (Transform t in restyle)
        {
            if (t.name != "Abutment_Stone") continue; var r = t.GetComponent<Renderer>(); if (r == null) continue; var b = r.bounds;
            if (b.max.x - C.x < -1.95f || b.min.x - C.x > 1.95f || b.max.y <= 0.281f) continue;
            t.position += Vector3.down * (b.max.y - 0.28f); sunk++;
        }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "bridge ends joined; stones sunk=" + sunk;
    }

    // Keeps the story shots clean: the greybox day numbers stop rendering (objects kept) and the driftwood lies in the water.
    [MenuItem("Tools/Environment Art/Detail Day 3 Story View Cleanup")]
    public static string CleanStoryViews()
    {
        var scene = EditorSceneManager.GetActiveScene();
        int labels = 0;
        foreach (var t in Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
        { var r = t.GetComponent<Renderer>(); if (t.name == "DayLabel" && r && r.enabled) { r.enabled = false; labels++; } }
        var banks = GameObject.Find("Day_03_WoodenBridge").transform.Find("Bridge_Crossing/River_Banks");
        var log = banks ? banks.Find("Driftwood") : null; bool floated = false;
        if (log && Mathf.Abs(log.up.y) > 0.01f)
        {
            Vector3 centre = log.position, oldDir = log.up, flat = Vector3.ProjectOnPlane(oldDir, Vector3.up).normalized; const float y = 0.17f;
            foreach (var t in banks.GetComponentsInChildren<Transform>())
            {
                if (t.name != "Driftwood_Branch") continue; var d = t.position - centre;
                float along = Vector2.Dot(new Vector2(d.x, d.z), new Vector2(flat.x, flat.z));
                float oldY = centre.y + along * oldDir.y / new Vector2(oldDir.x, oldDir.z).magnitude;
                t.position += Vector3.up * (y - oldY);
            }
            log.rotation = Quaternion.FromToRotation(oldDir, flat) * log.rotation; log.position = new Vector3(centre.x, y, centre.z); floated = true;
        }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "labels hidden=" + labels + " driftwood floated=" + floated;
    }

    [MenuItem("Tools/Environment Art/Detail Day 3 Storyboard")]
    public static string Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay03Story_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_03_WoodenBridge").transform;
        var wp = GameObject.Find("WP_Day_03_WoodenBridge"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        var cross = day.Find("Bridge_Crossing"); if (cross == null) return "build Day 3 first";
        rng = new System.Random(3030);
        foreach (var n in new[] { "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);
        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var rope = M("M_Env_PathLight");

        // ---------- make room: south guide fences, blocking sign, and the water-side pick-up area ----------
        var ent = cross.Find("Bridge_Entrances"); var kill = new List<GameObject>();
        if (ent) foreach (Transform c in ent)
        {
            float x = c.position.x - C.x, z = c.position.z - C.z;
            if (c.name == "Guide_Fence" && z < 0) kill.Add(c.gameObject);                       // open the way down to the water
            if (c.name == "Entrance_Lantern" && z > 0 && x > 0) kill.Add(c.gameObject);          // replaced by the signal lantern
            if (c.name == "Sign_North") { var d = W(9.8f, c.position.y, 16.2f) - new Vector3(c.position.x, c.position.y, c.position.z); c.position += d; }
        }
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            float x = t.position.x - C.x, z = t.position.z - C.z; if (Mathf.Abs(x) > 14 || Mathf.Abs(z) > 34) continue;
            bool prop = PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject); if (!prop) continue;
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks" || p.name == "River_Banks" || p.name == "Framing_Trees") veg = true;
            if (!veg) continue; bool tree = t.name.StartsWith("Env_GPTree") || t.name.StartsWith("Frame_Tree");
            bool pickupZone = !tree && Mathf.Abs(x) > 1.8f && Mathf.Abs(x) < 8.5f && z > -10.5f && z < -4.9f;
            bool openingView = tree && Mathf.Abs(x) < 8.5f && z < -8f && z > -34f;          // nothing tall between the opening view and the bridge
            if (pickupZone || openingView) kill.Add(t.gameObject);
        }
        int cleared = 0; foreach (var k in kill) if (k != null) { Object.DestroyImmediate(k); cleared++; }

        // ---------- Beat 2 (arm raise): replacement planks by the bridge foot + the empty slots they will fill ----------
        var b2 = Group("Beat2_ArmRaise_ReplacementPlanks", story);
        for (int i = 0; i < 3; i++) Prim(PrimitiveType.Cube, "Replacement_Plank_" + (i + 1), b2, W(-4.4f, 0.14f + i * 0.17f, -10.6f), new Vector3(3.8f, 0.15f, 0.7f), Quaternion.Euler(0, 6f - i * 5f, 0), woodL, false);
        var slots = Group("Repaired_Plank_Slots", b2);
        for (int i = 0; i < 3; i++) Prim(PrimitiveType.Cube, "Gap_Slot_" + (i + 1), slots, W(0, 0.44f, -1f + i), new Vector3(4.2f, 0.18f, 0.85f), Quaternion.Euler(0, R(-2f, 2f), 0), woodL, true);
        foreach (Transform c in slots) c.gameObject.SetActive(false);

        // ---------- Beat 3 (squat): fallen wooden pieces on the bank, next to the water ----------
        var b3 = Group("Beat3_Squat_FallenPieces", story);
        var spots = new[] { new Vector3(-5.9f, -7.3f, 35f), new Vector3(-3.4f, -6.0f, -20f), new Vector3(3.6f, -6.1f, 70f), new Vector3(5.9f, -7.4f, -48f) };
        for (int i = 0; i < spots.Length; i++)
        {
            var piece = Group("Pickup_WoodPiece_" + (i + 1), b3); piece.position = W(spots[i].x, 0.06f, spots[i].y);
            Prim(PrimitiveType.Cube, "Board", piece, W(spots[i].x, 0.14f, spots[i].y), new Vector3(1.7f, 0.14f, 0.5f), Quaternion.Euler(0, spots[i].z, R(-4f, 4f)), i % 2 == 0 ? woodL : wood, false);
            Prim(PrimitiveType.Cube, "Splinter", piece, W(spots[i].x + R(-0.5f, 0.5f), 0.11f, spots[i].y + R(-0.5f, 0.5f)), new Vector3(0.8f, 0.09f, 0.18f), Quaternion.Euler(0, spots[i].z + R(30f, 80f), 0), woodD, false);
            var col = piece.gameObject.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = new Vector3(0, 0.3f, 0); col.size = new Vector3(1.8f, 0.7f, 1.8f);
        }

        // ---------- Beat 4 (side bend): loose ropes hanging within reach on both sides of the gap ----------
        var b4 = Group("Beat4_SideBend_LooseRopes", story);
        foreach (var s in new[] { -1f, 1f })
        {
            var side = Group(s < 0 ? "Loose_Rope_Left" : "Loose_Rope_Right", b4);
            Curve("Strand", side, W(s * 2.05f, 1.82f, -4f), W(s * 2.75f, 0.75f, -2.9f), W(s * 2.35f, 1.15f, -2.0f), 0.11f, rope);
            Curve("Tail", side, W(s * 2.35f, 1.15f, -2.0f), W(s * 2.5f, 0.95f, -1.7f), W(s * 2.55f, 0.2f, -1.55f), 0.09f, rope);
            Prim(PrimitiveType.Sphere, "Knot", side, W(s * 2.35f, 1.15f, -2.0f), Vector3.one * 0.24f, Quaternion.identity, rope, false);
        }
        var fixedRopes = Group("Repaired_Ropes", b4);
        foreach (var s in new[] { -1f, 1f }) { Curve("Rail_Top", fixedRopes, W(s * 2.0f, 1.8f, -4f), W(s * 2.0f, 1.35f, 0f), W(s * 2.0f, 1.8f, 4f), 0.1f, rope); Curve("Rail_Low", fixedRopes, W(s * 2.0f, 1.3f, -4f), W(s * 2.0f, 0.95f, 0f), W(s * 2.0f, 1.3f, 4f), 0.09f, rope); }
        fixedRopes.gameObject.SetActive(false);

        // ---------- Beat 5 (leg raise): narrow remaining sections to step across ----------
        var b5 = Group("Beat5_LegRaise_RemainingSections", story);
        var steps = new[] { new Vector2(-1.35f, -0.95f), new Vector2(-0.75f, 0.05f), new Vector2(-1.35f, 1.05f) };
        for (int i = 0; i < 3; i++) Prim(PrimitiveType.Cube, "Step_Section_" + (i + 1), b5, W(steps[i].x, 0.43f, steps[i].y), new Vector3(1.25f, 0.16f, 0.62f), Quaternion.Euler(0, R(-9f, 9f), R(-3f, 3f)), i == 1 ? woodD : wood, true);

        // ---------- Beat 6 (jumping jacks): the bridge's signal lantern, off now; "Lit" child is switched on later ----------
        var b6 = Group("Beat6_JumpingJacks_SignalLantern", story);
        var lan = Group("Signal_Lantern", b6); lan.position = W(3.1f, 0, 9.9f);
        Beam("Signal_Post", lan, W(3.1f, 0f, 9.9f), W(3.1f, 2.8f, 9.9f), 0.34f, woodD); Beam("Signal_Arm", lan, W(3.1f, 2.62f, 9.9f), W(2.25f, 2.62f, 9.9f), 0.17f, woodD);
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(FCP + "FCP_Lantern_Type1_Color1.prefab");
        var body = (GameObject)PrefabUtility.InstantiatePrefab(pf, lan); body.name = "Lantern_Body"; body.transform.localScale = Vector3.one * 1.9f; body.transform.position = W(2.28f, 1.55f, 9.9f);
        foreach (var col in body.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        var lit = Group("Signal_Light_Lit", lan);
        string gp = Mats + "Environment/M_Env_SignalGlow.mat"; var glow = AssetDatabase.LoadAssetAtPath<Material>(gp);
        if (glow == null) { glow = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(glow, gp); }
        glow.SetColor("_BaseColor", new Color(3.2f, 2.3f, 0.8f)); EditorUtility.SetDirty(glow);
        Prim(PrimitiveType.Sphere, "Glow", lit, W(2.28f, 2.05f, 9.9f), new Vector3(0.42f, 0.55f, 0.42f), Quaternion.identity, glow, false);
        var lg = Group("Signal_Point_Light", lit); lg.position = W(2.1f, 2.0f, 9.6f); var light = lg.gameObject.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, 0.75f, 0.3f); light.range = 11f; light.intensity = 18f; light.shadows = LightShadows.None;
        lit.gameObject.SetActive(false);
        var postCol = lan.gameObject.AddComponent<CapsuleCollider>(); postCol.radius = 0.2f; postCol.height = 2.8f; postCol.center = new Vector3(0, 1.4f, 0);

        // ---------- Closing frame: a deeper, darker forest corridor beyond the north landing ----------
        var deep = Group("ClosingFrame_DeepForest", story);
        var pines = new[] { AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "Env_GP_BV_T2_04.prefab"), AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "Env_GP_BV_T2_05.prefab"), AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "Env_GP_BV_T4_03.prefab"), AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "Env_GP_BV_T1_03.prefab") };
        var segs = new List<Transform>(); foreach (Transform leg in GameObject.Find("Environment/Ground/Paths").transform) foreach (Transform s in leg) if (s.name.StartsWith("Seg_") && Vector2.Distance(new Vector2(s.position.x, s.position.z), new Vector2(C.x + 12, C.z + 34)) < 30f) segs.Add(s);
        var placed = new List<Vector2>(); int nt = 0;
        for (int a = 0; a < 1500 && nt < 48; a++)
        {
            var p = new Vector2(C.x + R(-6f, 30f), C.z + R(22f, 50f)); float best = 999f;
            foreach (var s in segs) best = Mathf.Min(best, Vector2.Distance(p, new Vector2(s.position.x, s.position.z)) - s.localScale.x * 0.5f);
            if (best < 2.4f || best > 9.5f) continue; bool near = false; foreach (var q in placed) if (Vector2.Distance(p, q) < 2.7f) near = true; if (near) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pines[rng.Next(pines.Length)], deep); go.name = "Deep_Tree_" + nt++;
            go.transform.position = new Vector3(p.x, 0, p.y); go.transform.rotation = Quaternion.Euler(0, R(0, 360), 0); go.transform.localScale = Vector3.one * R(1.4f, 1.95f);
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false; var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.35f; cap.height = 3f; cap.center = new Vector3(0, 1.5f, 0);
            placed.Add(p);
        }

        // ---------- interaction spots (position + facing) and story cameras ----------
        var spotsG = Group("Interaction_Spots", story);
        Anchor(spotsG, "Spot_Beat1_Opening", W(1.5f, 0.06f, -18f), W(0, 0, 0));
        Anchor(spotsG, "Spot_Beat2_LiftPlanks", W(-4.4f, 0.06f, -12.4f), W(-4.4f, 0, -10.6f));
        Anchor(spotsG, "Spot_Beat2_PlacePlanks", W(0f, 0.56f, -2.5f), W(0, 0, 0));
        Anchor(spotsG, "Spot_Beat3_PickUpWood", W(4.8f, 0.06f, -8.6f), W(4.6f, 0, -6.4f));
        Anchor(spotsG, "Spot_Beat4_ReachRopes", W(0f, 0.56f, -2.2f), W(0, 0, 2f));
        Anchor(spotsG, "Spot_Beat5_StepStart", W(-1.2f, 0.56f, -1.9f), W(-1.2f, 0, 2f));
        Anchor(spotsG, "Spot_Beat5_StepEnd", W(-1.2f, 0.56f, 2.1f), W(-1.2f, 0, 5f));
        Anchor(spotsG, "Spot_Beat6_JumpingJacks", W(0f, 0.56f, 4.6f), W(2.3f, 0, 9.9f));
        Anchor(spotsG, "Spot_Beat7_ForestAhead", W(2.5f, 0.06f, 16f), W(12f, 0, 34f));
        StoryCam(cams, "Cam_D03_Opening", W(3.5f, 10.5f, -27f), W(-0.3f, 0.2f, -1.5f));
        StoryCam(cams, "Cam_D03_Repair", W(-11f, 8.5f, -13f), W(0f, 0.4f, -3f));
        StoryCam(cams, "Cam_D03_Closing", W(-2.5f, 7.0f, 6f), W(10f, 1.5f, 30f));

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "storyboard applied; cleared=" + cleared + " deepTrees=" + nt;
    }
}
#endif
