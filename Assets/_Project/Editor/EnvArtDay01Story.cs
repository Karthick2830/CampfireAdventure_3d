#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Day 1 storyboard layout: props sized for the first-person view, interaction spots, look points, "after" states and story cameras.
// The camp, vehicle, trail gate and paths stay where they are. Re-runnable (rebuilds Story_Beats and Story_Cameras);
// run "Tools/Story/Set Up Day 1 Mechanics" again afterwards so the episode points at the new objects.
public static class EnvArtDay01Story
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Nature = "Assets/Pandazole_Ultimate_Pack/Pandazole Nature Environment Pack/Prefabs/";
    const string Bread = "Assets/Yodah_the_Cat/Stylized bread serving/Prefabs/";
    const string Mats ="Assets/_Project/Art/Materials/";
    const string Fruits = "Assets/R&M Studios/Simple Fruits Package - LITE VERSION (Stylized, Hand-painted, 3D) #1/URP - Universal Render Pipeline/Prefabs/";
    internal static Vector3 C; // Day 1 waypoint on the ground; positions below are world x/z

    internal static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); }
    internal static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    internal static Transform Group(string n, Transform p) { var g = new GameObject(n).transform; g.SetParent(p, false); return g; }
    internal static Transform At(string n, Transform p, Vector3 pos) { var g = Group(n, p); g.position = pos; return g; }

    // Materials shared with other days are used as they are; the colour is only set when a material is first created.
    internal static Material Mat(string name, string shader, Color color)
    {
        string path = Mats + "Environment/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find(shader)); m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", 0.15f);
        AssetDatabase.CreateAsset(m, path); return m;
    }

    internal static Material Lit(string name, Color color) { return Mat(name, "Universal Render Pipeline/Lit", color); }
    internal static Material Unlit(string name, Color color) { return Mat(name, "Universal Render Pipeline/Unlit", color); }

    internal static GameObject Prim(PrimitiveType t, string n, Transform p, Vector3 pos, Vector3 scale, Quaternion rot, Material m)
    {
        var g = GameObject.CreatePrimitive(t); g.name = n; g.transform.SetParent(p, false);
        g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m; Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
    }

    internal static void Beam(string n, Transform p, Vector3 a, Vector3 b, float dia, Material m)
    { var d = b - a; Prim(PrimitiveType.Cylinder, n, p, (a + b) * 0.5f, new Vector3(dia, d.magnitude * 0.5f, dia), Quaternion.FromToRotation(Vector3.up, d.normalized), m); }

    // A pack prefab used as pure decoration: scaled so its largest side is `size`, resting with its base at `pos`, no colliders.
    internal static GameObject Prop(string path, string n, Transform p, Vector3 pos, float size, float yaw)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (pf == null) { Debug.LogError("Missing prefab " + path); return new GameObject(n); }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, p); go.name = n;
        go.transform.rotation = Quaternion.Euler(0, yaw, 0); go.transform.position = pos;
        var b = MeshBounds(go); float largest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (largest > 0.001f) go.transform.localScale *= size / largest;
        b = MeshBounds(go); go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        return go;
    }

    // a prefab of the fences pack (EmaceArt) by name, wherever it sits in the pack's folders
    internal static string Fence(string name)
    {
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/EmaceArt" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return path;
        }
        Debug.LogError("Missing fence prefab " + name); return "";
    }

    // world bounds from the meshes themselves (renderer bounds can lag behind a change of scale in the editor)
    internal static Bounds MeshBounds(GameObject go)
    {
        bool any = false; var bounds = new Bounds(go.transform.position, Vector3.zero);
        foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null) continue;
            var mesh = filter.sharedMesh.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var offset = Vector3.Scale(mesh.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                var point = filter.transform.TransformPoint(mesh.center + offset);
                if (!any) { bounds = new Bounds(point, Vector3.zero); any = true; } else bounds.Encapsulate(point);
            }
        }
        return bounds;
    }

    internal static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    internal static void Anchor(Transform p, string name, Vector3 pos, Vector3 lookAt)
    { var t = At(name, p, pos); var d = lookAt - pos; d.y = 0; if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized); }

    internal static void StoryCam(Transform p, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = At(name, p, pos).gameObject; go.transform.LookAt(look);
        var c = go.AddComponent<Camera>(); c.fieldOfView = fov; c.farClipPlane = 600f; c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.62f, 0.46f, 0.42f); if (Camera.main) c.backgroundColor = Camera.main.backgroundColor;
        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing = true;
        go.SetActive(false);
    }

    internal static void PointLight(Transform p, string name, Vector3 pos, float range, float intensity)
    {
        var l = At(name, p, pos).gameObject.AddComponent<Light>(); l.type = LightType.Point;
        l.color = new Color(1f, 0.75f, 0.32f); l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
    }

    // soft grey puffs rising from the bonnet (reuses the chimney-smoke material of the Day 5 village)
    internal static void Smoke(string name, Transform p, Vector3 pos)
    {
        var go = new GameObject(name, typeof(ParticleSystem)); go.transform.SetParent(p, false); go.transform.position = pos; go.transform.rotation = Quaternion.Euler(-90, 0, 0);
        var ps = go.GetComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.useAutoRandomSeed = false; ps.randomSeed = 101;
        var main = ps.main; main.loop = true; main.prewarm = true; main.duration = 4f; main.startLifetime = 3.2f; main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.65f); main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); main.startColor = new Color(0.66f, 0.66f, 0.7f, 0.6f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 60;
        var emission = ps.emission; emission.rateOverTime = 12f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 8f; shape.radius = 0.14f;
        var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.7f), new Keyframe(1, 2.3f)));
        var colour = ps.colorOverLifetime; colour.enabled = true; var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1) }); colour.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = M("Environment/M_Story_Smoke"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        ps.Play();
    }

    internal static void Label(Transform p, string name, string text, Vector3 local, float size, Color color)
    {
        var go = new GameObject(name); go.transform.SetParent(p, false); go.transform.localPosition = local;
        var t = go.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = size; t.color = color; t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center; t.rectTransform.sizeDelta = new Vector2(0.096f, 0.04f);
    }

    internal static void Box(Transform p, string name, Vector3 local, Vector3 scale, float roll, Material m)
    {
        var g = Prim(PrimitiveType.Cube, name, p, Vector3.zero, scale, Quaternion.identity, m);
        g.transform.localPosition = local; g.transform.localRotation = Quaternion.Euler(0, 0, roll);
        g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    [MenuItem("Tools/Environment Art/Detail Day 1 Storyboard")]
    public static string Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "CampfireWorld_Greybox") return "open CampfireWorld_Greybox first";
        string backup = scene.path.Replace(".unity", "_PreDay01Story_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Chapter_01_Campsite").transform.Find("Day_01_PicnicEnds");
        var wp = GameObject.Find("WP_Day_01_PicnicEnds"); C = new Vector3(wp.transform.position.x, 0, wp.transform.position.z);
        foreach (var n in new[] { "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var rope = M("M_Env_PathLight"); var metal = M("M_Env_Metal");
        var cloth = Lit("M_Story_PicnicRed", new Color(0.74f, 0.2f, 0.14f)); var white = Lit("M_Story_PaintWhite", new Color(0.9f, 0.88f, 0.82f));
        var blue = Lit("M_Story_OverallBlue", new Color(0.12f, 0.24f, 0.55f));        var dark = Lit("M_Story_PostSlot", new Color(0.06f, 0.04f, 0.03f));
        var glow = Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f)); var screen = Unlit("M_Story_PhoneScreen", new Color(0.03f, 0.06f, 0.11f));
        var icon = Unlit("M_Story_PhoneIcon", new Color(0.85f, 0.92f, 1f)); var iconDim = Unlit("M_Story_PhoneIconDim", new Color(0.16f, 0.2f, 0.26f));
        var paint = Lit("M_Story_HoodOrange", new Color(0.78f, 0.42f, 0.04f));
        screen.SetColor("_BaseColor", new Color(0.03f, 0.06f, 0.11f)); paint.SetColor("_BaseColor", new Color(0.89f, 0.56f, 0.05f));
        EditorUtility.SetDirty(screen); EditorUtility.SetDirty(paint);
        var warn = Unlit("M_Story_PhoneWarning", new Color(1.8f, 0.25f, 0.12f));

        // ---------- Beat 1 (opening): the picnic spot on the blanket, with stripes so it reads as a picnic ----------
        var b1 = Group("Beat1_Opening_PicnicEnds", story);
        var blanket = day.Find("Picnic_Blanket"); Vector3 bc = new Vector3(blanket.position.x, 0, blanket.position.z);
        Bounds bb = blanket.GetComponent<Renderer>().bounds; float top = bb.max.y;
        var turn = Quaternion.Euler(0, blanket.eulerAngles.y, 0); Vector3 size = blanket.localScale;
        var stripes = Group("Blanket_Stripes", b1);
        for (int i = -2; i <= 2; i++)
        {
            Prim(PrimitiveType.Cube, "Stripe_A", stripes, V(bc.x, top + 0.006f, bc.z) + turn * V(i * size.x * 0.2f, 0, 0), new Vector3(0.28f, 0.01f, size.z), turn, white);
            if (Mathf.Abs(i) < 2) Prim(PrimitiveType.Cube, "Stripe_B", stripes, V(bc.x, top + 0.016f, bc.z) + turn * V(0, 0, i * size.z * 0.27f), new Vector3(size.x, 0.01f, 0.22f), turn, cloth);
        }

        // ---------- Beat 2 (arm raise): the backpack hanging from a tree branch beside the picnic ----------
        var b2 = Group("Beat2_ArmRaise_HangingBackpack", story);
        var tree = Group("Backpack_Tree", b2); Vector3 trunk = V(-167.6f, 0, -156.6f);
        var crown = new[] { V(0f, 3.7f, 0f), V(-1.0f, 3.2f, 0.5f), V(0.3f, 3.3f, 1.1f), V(-0.2f, 4.6f, 0.3f) };
        for (int i = 0; i < crown.Length; i++) Prop("Assets/_Project/Prefabs/Environment/Env_GP_SN_Bush_0" + (1 + i % 3) + ".prefab", "Crown_" + i, tree, trunk + crown[i], i == 0 ? 3.6f : 2.5f, i * 80f);
        Beam("Trunk", tree, trunk, trunk + V(0, 4.4f, 0), 0.55f, woodD);
        Beam("Branch", tree, trunk + V(0, 2.05f, 0), V(-164.4f, 2.2f, -157.7f), 0.2f, woodD);
        Beam("Twig", tree, V(-165.8f, 2.14f, -157.25f), V(-165.5f, 2.7f, -156.7f), 0.08f, woodD);
        var hang = Group("Hanging_Backpack", b2); Vector3 hook = V(-164.9f, 2.17f, -157.55f);
        Beam("Strap", hang, hook, hook + V(0, -0.42f, 0), 0.035f, rope);
        Prop(FCP + "FCP_Backpack_Type1_Color1.prefab", "Backpack", hang, V(hook.x, 1.28f, hook.z), 0.48f, 200f);

        // ---------- Beat 3 (squat): picnic supplies scattered around the blanket, packed into the bag ----------
        var b3 = Group("Beat3_Squat_PicnicSupplies", story);
        var bottle = Group("Pickup_Supply_1_Bottle", b3);
        Prop(FCP + "FCP__Bottle_Type1_Color1.prefab", "Bottle", bottle, V(bc.x + 1.7f, top, bc.z + 1.5f), 0.4f, 20f);
        var plate = Group("Pickup_Supply_2_Plates", b3);
        for (int i = 0; i < 3; i++) Prim(PrimitiveType.Cylinder, "Plate", plate, V(bc.x - 0.2f + i * 0.015f, top + 0.015f + i * 0.028f, bc.z + 1.9f), new Vector3(0.36f - i * 0.02f, 0.012f, 0.36f - i * 0.02f), Quaternion.identity, white);
        var loaf = Group("Pickup_Supply_3_Bread", b3);
        // height of whatever the blanket has under a point: the plain cloth or one of the stripes laid on it
        float Surface(Vector3 p)
        {
            var local = Quaternion.Inverse(turn) * (p - bc); float h = top;
            for (int i = -2; i <= 2; i++) if (Mathf.Abs(local.x - i * size.x * 0.2f) < 0.14f) h = top + 0.011f;
            for (int i = -1; i <= 1; i++) if (Mathf.Abs(local.z - i * size.z * 0.27f) < 0.11f) h = top + 0.021f;
            return h;
        }
        var loafAt = V(bc.x + 1.9f, 0, bc.z - 0.1f);
        Prop(Bread + "Loaf.prefab", "Loaf", loaf, V(loafAt.x, Surface(loafAt), loafAt.z), 0.26f, 35f);
        foreach (var s in new[] { (new Vector3(0.27f, 0, 0.17f), 20f), (new Vector3(0.22f, 0, -0.07f), -25f) })
        { var at = loafAt + s.Item1; Prop(Bread + "LoafSlice.prefab", "Slice", loaf, V(at.x, Surface(at), at.z), 0.11f, s.Item2); }
        var fruit = Group("Pickup_Supply_4_Fruit", b3);
        // a tight heap, so it reads as one handful: three oranges (one unripe) with a fourth on top, resting on the stripes
        var heap = new[] { ("orange", V(0f, 0f, 0f), 0.16f, 15f), ("orange", V(0.155f, 0f, 0.01f), 0.155f, 140f), ("orangeUnripe", V(0.075f, 0f, 0.135f), 0.147f, 250f), ("orange", V(0.077f, 0.075f, 0.048f), 0.15f, 70f) };
        var along = Quaternion.Inverse(turn) * V(1.47f, 0, -1.45f); along.z = -size.z * 0.27f; // centred on a cross stripe, so every fruit touches it
        var middle = V(bc.x, top + 0.02f, bc.z) + turn * along;
        foreach (var f in heap) Prop(Fruits + f.Item1 + ".prefab", f.Item1, fruit, middle + turn * (f.Item2 - V(0.077f, 0, 0.048f)), f.Item3, f.Item4);
        var flask = Group("Pickup_Supply_5_Flask", b3);
        Prim(PrimitiveType.Cylinder, "Flask_Body", flask, V(bc.x - 0.4f, top + 0.15f, bc.z - 1.8f), new Vector3(0.15f, 0.15f, 0.15f), Quaternion.identity, blue);
        Prim(PrimitiveType.Cylinder, "Flask_Cup", flask, V(bc.x - 0.4f, top + 0.34f, bc.z - 1.8f), new Vector3(0.12f, 0.04f, 0.12f), Quaternion.identity, metal);

        var bag = Group("Bag_On_Blanket", b3); // appears once the backpack is taken down
        Prop(FCP + "FCP_Backpack_Type1_Color1.prefab", "Backpack", bag, V(bc.x - 0.3f, top, bc.z + 0.1f), 0.48f, 155f);
        bag.gameObject.SetActive(false);

        // ---------- Beat 4 (side bend): checking both sides of the vehicle; it will not start and there is no signal ----------
        var b4 = Group("Beat4_SideBend_BrokenVehicle", story);
        var vehicle = day.Find("Broken_Vehicle/Visual_Vehicle"); Vector3 vf = vehicle.forward; vf.y = 0; vf.Normalize();
        Vector3 vc = new Vector3(-133.4f, 0, -163.9f), nose = vc + vf * 2.0f, vr = Vector3.Cross(Vector3.up, vf);
        // a point on the bonnet: `a` metres ahead of the vehicle's middle, `side` to its right, `h` above the paint
        Vector3 Hood(float a, float side, float h) { return vc + vf * a + vr * side + V(0, 1.13f - (a - 1.4f) * 0.18f + h, 0); }
        var slope = Quaternion.LookRotation(vf) * Quaternion.Euler(10.2f, 0, 0);

        var engine = Group("Engine_Bay", b4); // hidden inside the closed bonnet until it is lifted
        Prim(PrimitiveType.Cube, "Bay", engine, Hood(1.71f, 0, 0.008f), new Vector3(1.22f, 0.012f, 1.04f), slope, dark);
        Prim(PrimitiveType.Cube, "Block", engine, Hood(1.7f, 0, 0.03f), new Vector3(0.5f, 0.04f, 0.5f), slope, metal);
        foreach (var s in new[] { -0.12f, 0.12f }) Prim(PrimitiveType.Cylinder, "Cover", engine, Hood(1.7f, s, 0.05f), new Vector3(0.11f, 0.22f, 0.03f), slope * Quaternion.Euler(90f, 0, 0), blue);
        Prim(PrimitiveType.Cube, "Battery", engine, Hood(1.5f, 0.42f, 0.036f), new Vector3(0.22f, 0.05f, 0.17f), slope, woodD);
        Prim(PrimitiveType.Sphere, "Cap", engine, Hood(1.5f, 0.38f, 0.064f), Vector3.one * 0.045f, slope, cloth);
        Prim(PrimitiveType.Cylinder, "Filler_Cap", engine, Hood(2.0f, -0.36f, 0.045f), new Vector3(0.16f, 0.02f, 0.16f), slope, white);
        Beam("Hose_A", engine, Hood(1.5f, 0.38f, 0.055f), Hood(1.75f, 0.14f, 0.055f), 0.035f, cloth);
        Beam("Hose_B", engine, Hood(2.0f, -0.36f, 0.05f), Hood(1.85f, -0.13f, 0.055f), 0.05f, dark);
        Beam("Hose_C", engine, Hood(2.1f, 0.42f, 0.045f), Hood(1.9f, 0.14f, 0.05f), 0.04f, rope);

        var hinge = Group("Hood_Hinge", engine); hinge.position = Hood(1.15f, 0, 0.045f); hinge.rotation = slope;
        var panel = Prim(PrimitiveType.Cube, "Hood_Panel", hinge, Vector3.zero, new Vector3(1.36f, 0.075f, 1.14f), slope, paint).transform;
        panel.localPosition = V(0, 0, 0.57f);
        var edge = Group("Hood_Edge", hinge); edge.localPosition = V(0, 0, 1.12f);

        var trouble = Group("Engine_Trouble", b4); // smoke from the engine once the character has tried it
        Smoke("Engine_Smoke", trouble, Hood(1.75f, 0.05f, 0.1f));
        trouble.gameObject.SetActive(false);

        // the phone, held in the hand: its screen faces local -z, back toward the eyes
        var phone = Group("Phone", b4); phone.position = vc + V(0, 1.2f, 0);
        Box(phone, "Body", Vector3.zero, new Vector3(0.115f, 0.215f, 0.014f), 0, dark);
        Box(phone, "Screen", V(0, 0, -0.0078f), new Vector3(0.1f, 0.196f, 0.001f), 0, screen);
        var searching = Group("Searching", phone); var none = Group("No_Signal", phone);
        for (int i = 0; i < 4; i++)
        {
            var at = V(-0.027f + i * 0.018f, 0.026f + i * 0.0065f, -0.0092f); var bar = new Vector3(0.012f, 0.016f + i * 0.013f, 0.001f);
            Box(searching, "Signal_Bar_" + (i + 1), at, bar, 0, icon);
            Box(none, "Signal_Bar_" + (i + 1), at, bar, 0, iconDim);
        }
        foreach (var s in new[] { -1f, 1f }) Box(none, "Cross", V(0, -0.012f, -0.0095f), new Vector3(0.05f, 0.009f, 0.001f), 45f * s, warn);
        Label(searching, "Text", "Searching...", V(0, -0.045f, -0.0095f), 0.13f, Color.white);
        Label(none, "Text", "NO SIGNAL", V(0, -0.045f, -0.0095f), 0.14f, new Color(1f, 0.45f, 0.35f));
        none.gameObject.SetActive(false);
        phone.gameObject.SetActive(false);

        // where the eyes go
        At("Vehicle_Left_Window", b4, vc + vf * 0.4f - vr * 0.75f + V(0, 1.38f, 0));
        At("Vehicle_Right_Window", b4, vc + vf * 0.4f + vr * 0.75f + V(0, 1.38f, 0));
        At("Vehicle_Engine", b4, Hood(1.8f, 0, 0.05f));
        At("Trail_Gaze", b4, V(-148.6f, 1.6f, -146f));
        At("Bag_Down", b4, vc + vf * 0.9f - vr * 1.75f); // the packed bag is set down here, beside the left side of the vehicle

        // ---------- Beat 5 (leg raise): logs and camping gear lying across the trail ----------
        var b5 = Group("Beat5_LegRaise_BlockedTrail", story);
        var o1 = Group("Obstacle_1_Log", b5); Prop("Assets/Meadow Forest Props/Prefabs/NF_Prop_Branch_02.prefab", "Fallen_Branch", o1, V(-149.5f, 0f, -154.3f), 2.9f, 90f);
        var o2 = Group("Obstacle_2_CampGear", b5);
        Prop(FCP + "FCP_Bedroll_Type1_Color1.prefab", "Bedroll", o2, V(-149.25f, 0, -151.2f), 1.35f, 98f);
        Prop(FCP + "FCP_WoodenCrate_Type1__Color1.prefab", "Crate", o2, V(-147.6f, 0, -151.4f), 1.0f, 25f);
        Prop(FCP + "FCP_CampStool_Type1_Color1.prefab", "Fallen_Stool", o2, V(-151.5f, 0, -150.9f), 0.8f, 70f);
        var o3 = Group("Obstacle_3_Branch", b5); Prop("Assets/Meadow Forest Props/Prefabs/NF_Prop_Branch_03.prefab", "Fallen_Branch", o3, V(-148.9f, 0f, -148.1f), 3.8f, 100f);

        // middle of each obstacle on the walking line, used to time the steps over them
        At("Step_1", b5, V(-149.45f, 0.05f, -154.3f)); At("Step_2", b5, V(-149.21f, 0.05f, -151.2f)); At("Step_3", b5, V(-148.97f, 0.05f, -148.1f));

        // ---------- Beat 6 (jumping jacks): the trail lantern by the gate, then small lights along the forest path ----------
        var b6 = Group("Beat6_JumpingJacks_TrailLantern", story);
        var lan = Group("Trail_Lantern", b6); Vector3 post = V(-145.3f, 0, -145.0f);
        Prop(Fence("EA03_Wooden_Pin_01e_PRE"), "Post", lan, post, 2.9f, 0f); Beam("Arm", lan, post + V(0, 2.75f, 0), post + V(-0.95f, 2.75f, 0), 0.15f, woodD);
        Prop("Assets/PurePoly/Mining_Free_Assets/Prefabs/PP_Lantern_02_Yellow_Light_Iron.prefab", "Lantern_Body", lan, post + V(-0.92f, 1.55f, 0), 1.1f, 0f);
        var lit = Group("Trail_Light_Lit", lan);
        Prim(PrimitiveType.Sphere, "Glow", lit, post + V(-0.92f, 2.02f, 0), new Vector3(0.4f, 0.52f, 0.4f), Quaternion.identity, glow);
        PointLight(lit, "Trail_Point_Light", post + V(-1.1f, 2.0f, -0.3f), 11f, 18f);
        lit.gameObject.SetActive(false);
        At("Lantern_Gaze", lan, post + V(-0.92f, 1.95f, 0));
        var path = Group("Path_Lights", b6);
        var lights = new[] { V(-146.1f, 0, -140.6f), V(-150.4f, 0, -138.0f), V(-143.6f, 0, -135.2f), V(-148.0f, 0, -131.6f), V(-140.4f, 0, -129.2f) };
        for (int i = 0; i < lights.Length; i++)
        {
            Beam("Light_Stake_" + (i + 1), path, lights[i], lights[i] + V(0, 0.75f, 0), 0.14f, woodD);
            var on = Group("Path_Light_" + (i + 1), path);
            Prim(PrimitiveType.Sphere, "Glow", on, lights[i] + V(0, 0.92f, 0), Vector3.one * 0.34f, Quaternion.identity, glow);
            PointLight(on, "Light", lights[i] + V(0, 1.1f, 0), 5.5f, 6f);
            on.gameObject.SetActive(false);
        }

        Group("Beat7_Closing_ShoulderBag", story);

        // the trail gate: the stone archway with a tiled roof replaces the block arch (which is kept, just switched off)
        var entrance = day.Find("Trail_Entrance");
        if (entrance != null)
        {
            foreach (var n in new[] { "Post_L", "Post_R", "Lintel" })
            {
                var part = entrance.Find(n); if (part == null) continue;
                foreach (var r in part.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                foreach (var c in part.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }
            var oldArch = entrance.Find("Trail_Arch_Stone"); if (oldArch) Object.DestroyImmediate(oldArch.gameObject);
            var archGroup = Group("Trail_Arch_Stone", entrance);
            var arch = Prop(Fence("EA03_Fence_RockGate_01a_PRE"), "RockGate", archGroup, V(entrance.position.x, 0f, entrance.position.z), 6.6f, 0f);
            var sign = entrance.Find("Trail_Sign_Yellow");
            if (sign != null) sign.position = new Vector3(entrance.position.x, MeshBounds(arch).max.y + 0.15f, entrance.position.z - 0.2f); // sits on the peak of the roof
        }

        // ---------- interaction spots (position + facing) ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Beat1_Opening", V(-137.6f, 0.05f, -159.6f), vc);
        Anchor(spots, "Spot_Beat2_ReachBackpack", V(-164.82f, 0.05f, -158.1f), V(-164.9f, 0, -157.55f));
        Anchor(spots, "Spot_Beat4_LookLeft", vc + vf * 0.4f - vr * 1.5f + V(0, 0.05f, 0), vc + vf * 0.4f);
        Anchor(spots, "Spot_Beat4_LookRight", vc + vf * 0.4f + vr * 1.5f + V(0, 0.05f, 0), vc + vf * 0.4f);
        Anchor(spots, "Spot_Beat4_Front", vc + vf * 2.95f + V(0, 0.05f, 0), vc);
        Anchor(spots, "Spot_Beat5_StepStart", V(-149.6f, 0.05f, -156.3f), V(-149.3f, 0, -150f));
        Anchor(spots, "Spot_Beat5_StepEnd", V(-148.8f, 0.05f, -145.9f), V(-148.5f, 0, -140f));
        Anchor(spots, "Spot_Beat6_JumpingJacks", V(-148.3f, 0.05f, -145.2f), V(-145.8f, 0, -143.6f));
        Anchor(spots, "Spot_Beat4_BagStand", vc + vf * 2.0f - vr * 1.75f + V(0, 0.05f, 0), vc + vf * 0.9f - vr * 1.75f);
        Anchor(spots, "Spot_Beat7_LookBack", V(-148.9f, 0.05f, -141.0f), V(-150f, 0, -168f));
        Anchor(spots, "Spot_Beat7_ForestTrail", V(-143.6f, 0.05f, -131.8f), V(-139f, 0, -122f));

        // ---------- story cameras ----------
        StoryCam(cams, "Cam_D01_Opening", V(-146f, 17f, -190f), V(-147f, 0f, -160f), 50f);
        StoryCam(cams, "Cam_D01_Backpack", V(-158.6f, 3.9f, -161.4f), V(-165.0f, 1.2f, -158.2f), 40f);
        StoryCam(cams, "Cam_D01_Picnic", V(-159.2f, 7.2f, -171.0f), V(-165.4f, 0.4f, -162.6f), 40f);
        StoryCam(cams, "Cam_D01_Vehicle", V(-140.0f, 9.2f, -172.0f), V(-133.6f, 1.2f, -163.6f), 36f);
        StoryCam(cams, "Cam_D01_Trail", V(-139.8f, 8.0f, -162.5f), V(-149.3f, 0.6f, -150.4f), 40f);
        StoryCam(cams, "Cam_D01_Lantern", V(-154.6f, 5.2f, -154.5f), V(-146.4f, 1.6f, -142.8f), 44f);
        StoryCam(cams, "Cam_D01_Closing", V(-141.8f, 7.6f, -129.0f), V(-149.4f, 1.2f, -148.5f), 46f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "Day 1 storyboard applied; blanket " + bc.ToString("F1") + " size " + bb.size.ToString("F2") + " nose " + nose.ToString("F1");
    }
}
#endif
