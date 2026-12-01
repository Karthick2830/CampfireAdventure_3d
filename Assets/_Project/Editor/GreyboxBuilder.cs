#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// TEMPORARY editor-only tool that builds the CampfireWorld_Greybox scene from primitives.
// Safe to delete once the greybox is finished. Not used at runtime.
public static partial class GreyboxBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/Greybox/CampfireWorld_Greybox.unity";
    const string MatDir = "Assets/_Project/Art/Materials/Greybox";

    struct Hill { public float x, z, r, h; }
    static readonly List<Hill> Hills = new List<Hill>();
    static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

    // ---------- Day locations (world X,Z) ----------
    static readonly (string group, string label, int chapter, float x, float z)[] Days =
    {
        ("Day_01_PicnicEnds","01",1,-150,-160),
        ("Day_02_ForgottenCampsite","02",1,-135,-105),
        ("Day_03_WoodenBridge","03",1,-150,-60),
        ("Day_04_LostBackpack","04",1,-120,-5),
        ("Day_05_Watchtower","05",1,-155,60),
        ("Day_06_WhisperingStream","06",2,-110,122),
        ("Day_07_OldCabin","07",2,-55,155),
        ("Day_08_MissingDog","08",2,0,125),
        ("Day_09_FireflyValley","09",2,50,155),
        ("Day_10_MysteriousMap","10",2,95,125),
        ("Day_11_OldFarmer","11",3,150,75),
        ("Day_12_BrokenCart","12",3,125,25),
        ("Day_13_RiversideMarket","13",3,155,-20),
        ("Day_14_ForgottenLetter","14",3,120,-60),
        ("Day_15_RoadToHome","15",3,150,-100),
        ("Day_16_RailwayCrossing","16",4,98,-158),
        ("Day_17_StormyEvening","17",4,55,-150),
        ("Day_18_FamiliarRoad","18",4,10,-165),
        ("Day_19_LastDetour","19",4,-25,-145),
        ("Day_20_FinallyHome","20",4,-45,-85),
    };
    static readonly string[] ChapterNames =
        { "Chapter_01_Campsite", "Chapter_02_HiddenForest", "Chapter_03_VillageTrail", "Chapter_04_AlmostHome" };

    // ---------- Materials ----------
    static Material M(string name, float r, float g, float b)
    {
        if (Mats.TryGetValue(name, out var cached)) return cached;
        Directory.CreateDirectory(MatDir);
        string path = MatDir + "/GB_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", new Color(r, g, b));
        m.SetFloat("_Smoothness", 0f);
        EditorUtility.SetDirty(m);
        Mats[name] = m;
        return m;
    }

    // ---------- Helpers ----------
    static GameObject Group(string name, Transform parent = null)
    {
        var go = new GameObject(name);
        if (parent) go.transform.SetParent(parent, false);
        return go;
    }

    static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool local = false)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = name;
        if (parent) go.transform.SetParent(parent, false);
        if (local) go.transform.localPosition = pos; else go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static float HeightAt(float x, float z)
    {
        float y = 0f;
        foreach (var h in Hills)
        {
            float dx = x - h.x, dz = z - h.z;
            float d2 = (dx * dx + dz * dz) / (h.r * h.r);
            if (d2 < 1f) y = Mathf.Max(y, h.h * Mathf.Sqrt(1f - d2));
        }
        return y;
    }

    static void Slab(string name, Transform parent, float x0, float x1, float z0, float z1, float top, Material m)
    {
        Prim(PrimitiveType.Cube, name, parent, new Vector3((x0 + x1) / 2f, top - 0.5f, (z0 + z1) / 2f),
             new Vector3(x1 - x0, 1f, z1 - z0), m);
    }

    // Terrain-following path made of cube segments (+ round joints). w0 -> w1 gives width variation.
    static void Path(string name, Transform parent, Material m, float w0, float w1, params float[] xz)
    {
        var root = Group(name, parent).transform;
        var raw = new List<Vector2>();
        for (int i = 0; i < xz.Length; i += 2) raw.Add(new Vector2(xz[i], xz[i + 1]));
        for (int i = 0; i < raw.Count - 1; i++) PathSegs.Add((raw[i], raw[i + 1], Mathf.Max(w0, w1)));
        var pts = new List<Vector3>();
        for (int i = 0; i < raw.Count - 1; i++)
        {
            float len = Vector2.Distance(raw[i], raw[i + 1]);
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 4f));
            for (int k = 0; k < n; k++)
            {
                var p = Vector2.Lerp(raw[i], raw[i + 1], k / (float)n);
                pts.Add(new Vector3(p.x, 0, p.y));
            }
        }
        pts.Add(new Vector3(raw[raw.Count - 1].x, 0, raw[raw.Count - 1].y));
        for (int i = 0; i < pts.Count; i++)
        {
            float h = HeightAt(pts[i].x, pts[i].z);
            pts[i] = new Vector3(pts[i].x, h + 0.08f + (h > 0.3f ? 0.12f : 0f), pts[i].z);
        }
        float total = 0f;
        for (int i = 0; i < pts.Count - 1; i++) total += Vector3.Distance(pts[i], pts[i + 1]);
        float acc = 0f;
        const float thick = 0.3f;
        for (int i = 0; i < pts.Count - 1; i++)
        {
            float segLen = Vector3.Distance(pts[i], pts[i + 1]);
            float f = (acc + segLen * 0.5f) / Mathf.Max(total, 0.01f);
            float w = Mathf.Lerp(w0, w1, f);
            var mid = (pts[i] + pts[i + 1]) * 0.5f - Vector3.up * (thick * 0.5f);
            var dir = pts[i + 1] - pts[i];
            var seg = Prim(PrimitiveType.Cube, "Seg_" + i.ToString("00"), root, mid, new Vector3(w, thick, segLen + 0.05f), m);
            seg.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            float wj = Mathf.Lerp(w0, w1, (acc + segLen) / Mathf.Max(total, 0.01f));
            var cap = Prim(PrimitiveType.Cylinder, "Joint_" + (i + 1).ToString("00"), root,
                pts[i + 1] - Vector3.up * (thick * 0.5f), new Vector3(wj, thick * 0.5f, wj), m);
            acc += segLen;
        }
    }

    static void Water(string name, Transform parent, Material m, float width, params float[] xz)
    {
        var root = Group(name, parent).transform;
        for (int i = 0; i + 3 < xz.Length; i += 2)
        {
            var a = new Vector3(xz[i], waterTop, xz[i + 1]);
            var b = new Vector3(xz[i + 2], waterTop, xz[i + 3]);
            if (waterTop >= 0.1f) WaterSegs.Add((new Vector2(a.x, a.z), new Vector2(b.x, b.z), width));
            var dir = b - a;
            var seg = Prim(PrimitiveType.Cube, "Flow_" + (i / 2).ToString("00"), root, (a + b) * 0.5f - Vector3.up * 0.15f,
                new Vector3(width, 0.3f, dir.magnitude + 0.05f), m);
            seg.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            Prim(PrimitiveType.Cylinder, "Bend_" + (i / 2 + 1).ToString("00"), root, b - Vector3.up * 0.15f,
                new Vector3(width, 0.15f, width), m);
        }
    }

    static void AddHill(Transform parent, string name, float x, float z, float r, float h, Material m)
    {
        Hills.Add(new Hill { x = x, z = z, r = r, h = h });
        Prim(PrimitiveType.Sphere, name, parent, new Vector3(x, 0f, z), new Vector3(r * 2f, h * 2f, r * 2f), m);
    }

    static void Gate(string name, Transform parent, float x, float z, Vector2 heading, float width, Material wood, Material yellow, Material red)
    {
        float yaw = Mathf.Atan2(heading.x, heading.y) * Mathf.Rad2Deg;
        var root = Group(name, parent).transform;
        root.position = new Vector3(x, HeightAt(x, z), z);
        root.rotation = Quaternion.Euler(0, yaw, 0);
        Prim(PrimitiveType.Cylinder, "Post_L", root, new Vector3(-width / 2f, 2.5f, 0), new Vector3(0.9f, 2.5f, 0.9f), wood, true);
        Prim(PrimitiveType.Cylinder, "Post_R", root, new Vector3(width / 2f, 2.5f, 0), new Vector3(0.9f, 2.5f, 0.9f), wood, true);
        Prim(PrimitiveType.Cube, "Lintel", root, new Vector3(0, 5.2f, 0), new Vector3(width + 2.2f, 0.8f, 0.9f), wood, true);
        Prim(PrimitiveType.Cube, "ChapterSign", root, new Vector3(0, 6.4f, 0), new Vector3(3.2f, 1.4f, 0.4f), yellow, true);
        // Swung-open barrier: marks where a future "locked" gate would block the trail.
        var bar = Prim(PrimitiveType.Cube, "Barrier_Blocked_Placeholder", root, new Vector3(-width / 2f - 2.2f, 0.9f, 1.4f), new Vector3(0.35f, 1.8f, 4.2f), red, true);
        bar.transform.localRotation = Quaternion.Euler(0, 20, 0);
    }

    static void DayMarker(Transform dayGroup, string label, float x, float z, Material yellow, Material clearing)
    {
        float y = HeightAt(x, z);
        Prim(PrimitiveType.Cylinder, "PlayArea_Clearing", dayGroup, new Vector3(x, y + 0.02f - 0.05f, z), new Vector3(30f, 0.05f, 30f), clearing);
        var pole = Prim(PrimitiveType.Cylinder, "DayMarker_Pole", dayGroup, new Vector3(x, y + 4f, z), new Vector3(0.5f, 4f, 0.5f), yellow);
        Prim(PrimitiveType.Sphere, "DayMarker_Top", dayGroup, new Vector3(x, y + 8.4f, z), Vector3.one * 1.6f, yellow);
        var tgo = new GameObject("DayLabel");
        tgo.transform.SetParent(dayGroup, false);
        tgo.transform.position = new Vector3(x, y + 11.5f, z);
        var tm = tgo.AddComponent<TextMesh>();
        tm.text = "D" + label; tm.fontSize = 100; tm.characterSize = 0.35f;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = Color.black;
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tgo.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        tgo.transform.rotation = Quaternion.Euler(30, 0, 0);
    }

    // ---------- Stage 3 ----------
    [MenuItem("Tools/Greybox/Build Stage 3 (Terrain, Chapters, Paths)")]
    public static string BuildStage3()
    {
        Mats.Clear(); Hills.Clear(); PathSegs.Clear(); WaterSegs.Clear(); Occupied.Clear(); Warn.Length = 0;
        Directory.CreateDirectory(Path_Dir(ScenePath));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // colours
        var grass = M("Grass", 0.35f, 0.62f, 0.28f);
        var inner = M("InnerForest", 0.17f, 0.36f, 0.19f);
        var ch1 = M("Ch1_Forest", 0.38f, 0.66f, 0.30f);
        var ch2 = M("Ch2_DenseForest", 0.20f, 0.48f, 0.26f);
        var ch3 = M("Ch3_Farmland", 0.62f, 0.76f, 0.32f);
        var ch4 = M("Ch4_Residential", 0.50f, 0.78f, 0.45f);
        var hillM = M("Hill", 0.36f, 0.60f, 0.28f);
        var hillDark = M("HillDark", 0.16f, 0.36f, 0.20f);
        var dirt = M("Path_Dirt", 0.55f, 0.38f, 0.22f);
        var road = M("Road", 0.60f, 0.50f, 0.38f);
        var water = M("Water", 0.20f, 0.45f, 0.85f);
        var wood = M("Wood", 0.42f, 0.28f, 0.14f);
        var yellow = M("Landmark_Yellow", 1.0f, 0.85f, 0.15f);
        var red = M("Blocked_Red", 0.85f, 0.15f, 0.15f);
        var clear1 = M("Clearing_Ch1", 0.48f, 0.74f, 0.36f);
        var clear2 = M("Clearing_Ch2", 0.30f, 0.58f, 0.32f);
        var clear3 = M("Clearing_Ch3", 0.72f, 0.84f, 0.42f);
        var clear4 = M("Clearing_Ch4", 0.60f, 0.85f, 0.55f);

        // hierarchy skeleton
        var env = Group("Environment").transform;
        var terrain = Group("Terrain", env).transform;
        var ground = Group("Ground", env).transform;
        var hills = Group("Hills", env).transform;
        var waterG = Group("Water", env).transform;
        Group("Rocks", env);
        var pathsG = Group("Paths", ground).transform;
        var chapters = new Transform[4];
        for (int i = 0; i < 4; i++) chapters[i] = Group(ChapterNames[i]).transform;
        var nav = Group("Navigation").transform;
        var lighting = Group("Lighting").transform;
        var cameraG = Group("Camera").transform;
        var dayGroups = new Transform[20];
        DG = dayGroups;
        for (int i = 0; i < 20; i++) dayGroups[i] = Group(Days[i].group, chapters[Days[i].chapter - 1]).transform;

        // hills (registered before paths so paths can drape over them)
        AddHill(hills, "Hill_Watchtower_D5", -155, 62, 30, 7, hillM);
        // gentle skirt layers so trails can climb the watchtower hill (each layer's edge is only a small step)
        AddHill(hills, "Hill_Watchtower_D5_Skirt1", -155, 62, 38, 4.2f, hillM);
        AddHill(hills, "Hill_Watchtower_D5_Skirt2", -155, 62, 46, 2.2f, hillM);
        AddHill(hills, "Hill_Watchtower_D5_Skirt3", -155, 62, 54, 0.9f, hillM);
        AddHill(hills, "Hill_Shield_D1_D2", -105, -135, 24, 9, hillM);
        AddHill(hills, "Hill_Inner_West", -100, -30, 22, 10, hillM);
        AddHill(hills, "Hill_Inner_Central", 0, 25, 45, 22, hillDark);
        AddHill(hills, "Hill_Inner_East", 60, 60, 25, 12, hillDark);
        AddHill(hills, "Hill_Inner_South", 65, -75, 30, 13, hillDark);
        AddHill(hills, "Hill_D5_Backdrop", -110, 60, 22, 9, hillM);
        AddHill(hills, "Hill_D7_Backdrop", -65, 180, 22, 9, hillDark);
        AddHill(hills, "Hill_D9_Rim_North", 50, 190, 28, 14, hillDark);
        AddHill(hills, "Hill_D9_Rim_South", 45, 112, 20, 10, hillDark);
        AddHill(hills, "Hill_NE", 140, 165, 26, 12, hillM);
        AddHill(hills, "Hill_NW", -190, 160, 22, 10, hillDark);
        AddHill(hills, "Hill_Village_East", 95, -20, 25, 10, hillM);
        AddHill(hills, "Hill_SE", 170, -165, 28, 12, hillM);
        AddHill(hills, "Hill_South_West", -60, -170, 20, 8, hillM);
        var rnd = new System.Random(7);
        for (int i = 0; i < 10; i++)
        {
            float t = -225f + i * 50f;
            float[] hs = { 14, 26 };
            AddHill(hills, "Edge_N_" + i, t, 228 + rnd.Next(0, 10), 34 + rnd.Next(0, 9), hs[0] + rnd.Next(0, 12), hillDark);
            AddHill(hills, "Edge_S_" + i, t, -228 - rnd.Next(0, 10), 34 + rnd.Next(0, 9), hs[0] + rnd.Next(0, 12), hillDark);
            AddHill(hills, "Edge_E_" + i, 228 + rnd.Next(0, 10), t, 34 + rnd.Next(0, 9), hs[0] + rnd.Next(0, 12), hillDark);
            AddHill(hills, "Edge_W_" + i, -228 - rnd.Next(0, 10), t, 34 + rnd.Next(0, 9), hs[0] + rnd.Next(0, 12), hillDark);
        }

        // ground: base + one tinted slab per chapter
        Slab("Base_InnerForest", terrain, -250, 250, -250, 250, -0.1f, inner);
        Slab("Chapter1_Slab", terrain, -200, -70, -200, 95, 0f, ch1);
        Slab("Chapter2_Slab", terrain, -200, 110, 95, 200, 0f, ch2);
        Slab("Chapter3_Slab", terrain, 110, 200, -105, 200, 0f, ch3);
        Slab("Chapter4_Slab_A", terrain, -70, 200, -200, -105, 0f, ch4);
        Slab("Chapter4_Slab_B", terrain, -70, 60, -105, -45, 0f, ch4);

        // water
        Water("Stream_D3_Bridge", waterG, water, 9f, -200, -64, -175, -58, -150, -60, -120, -66, -95, -62, -86, -68);
        Prim(PrimitiveType.Cylinder, "Pond_D3_End", waterG, new Vector3(-79, -0.05f, -70), new Vector3(22, 0.15f, 22), water);
        Water("Stream_D6_Whispering", waterG, water, 6f, -175, 130, -140, 127, -106, 133, -80, 131, -62, 138);
        Water("River_D13_Riverside", waterG, water, 14f, 178, 195, 182, 150, 176, 100, 180, 50, 176, 0, 182, -40, 176, -85, 170, -105);
        Prim(PrimitiveType.Cylinder, "Pond_D15_Drainage_End", waterG, new Vector3(168, -0.05f, -113), new Vector3(24, 0.15f, 24), water);

        // connecting paths (width varies along each leg)
        Path("Path_D01_to_D02", pathsG, dirt, 5f, 4f, -150, -160, -148, -140, -138, -122, -135, -105);
        Path("Path_D02_to_D03_NarrowTrail", pathsG, dirt, 2.5f, 2.5f, -135, -105, -143, -88, -150, -70);
        Path("Path_D03_to_D04", pathsG, dirt, 3f, 3.5f, -150, -50, -140, -30, -125, -15, -120, -5);
        Path("Path_D04_to_D05_RockyTrail", pathsG, dirt, 2.5f, 3f, -120, -5, -130, 10, -145, 30, -152, 46, -160, 58);
        Path("Path_D05_to_D06", pathsG, dirt, 3f, 4f, -160, 58, -150, 72, -138, 84, -127, 95, -118, 108, -110, 122);
        Path("Path_D06_to_D07", pathsG, dirt, 3f, 3f, -110, 122, -106, 134, -95, 143, -75, 150, -55, 155);
        Path("Path_D07_to_D08_Trail", pathsG, dirt, 2.5f, 3f, -55, 155, -35, 148, -15, 135, 0, 125);
        Path("Path_D08_to_D09", pathsG, dirt, 3f, 4.5f, 0, 125, 20, 135, 35, 150, 50, 155);
        Path("Path_D09_to_D10_Valley", pathsG, dirt, 5f, 4f, 50, 155, 70, 148, 85, 135, 95, 125);
        Path("Path_D10_to_D11", pathsG, road, 3.5f, 4.5f, 95, 125, 112, 110, 135, 95, 150, 75);
        Path("Path_D11_to_D12", pathsG, road, 4.5f, 4.5f, 150, 75, 140, 55, 130, 40, 125, 25);
        Path("Path_D12_to_D13_VillageRoad", pathsG, road, 5f, 6f, 125, 25, 135, 10, 148, -5, 155, -20);
        Path("Path_D13_to_D14", pathsG, road, 5f, 4f, 155, -20, 145, -35, 130, -48, 120, -60);
        Path("Path_D14_to_D15", pathsG, road, 4f, 3.5f, 120, -60, 128, -75, 140, -88, 150, -100);
        Path("Path_D15_to_D16_CountryTrail", pathsG, road, 3.5f, 5f, 150, -100, 138, -125, 125, -148, 112, -158, 98, -158);
        Path("Path_D16_to_D17_Road", pathsG, road, 5.5f, 5f, 98, -158, 80, -155, 55, -150);
        Path("Path_D17_to_D18_Road", pathsG, road, 5f, 5f, 55, -150, 35, -155, 10, -165);
        Path("Path_D18_to_D19", pathsG, road, 5f, 5.5f, 10, -165, -5, -160, -25, -145);
        Path("Path_D19_to_D20_ResidentialRoad", pathsG, road, 6f, 7f, -25, -145, -30, -125, -40, -105, -45, -85);

        // chapter gates (entrances to chapters 2, 3, 4)
        Gate("Gate_Ch1_to_Ch2", chapters[1], -127, 95, new Vector2(12, 18), 7f, wood, yellow, red);
        Gate("Gate_Ch2_to_Ch3", chapters[2], 110, 112, new Vector2(23, -15), 7f, wood, yellow, red);
        Gate("Gate_Ch3_to_Ch4", chapters[3], 140, -118, new Vector2(-13, -23), 7f, wood, yellow, red);

        Occupied.Add(new Vector3(-79, -70, 13)); Occupied.Add(new Vector3(168, -113, 13));
        // day markers, play-area discs, navigation waypoints
        var wps = Group("Waypoints", nav).transform;
        var clears = new[] { clear1, clear2, clear3, clear4 };
        for (int i = 0; i < 20; i++)
        {
            var d = Days[i];
            DayMarker(dayGroups[i], d.label, d.x + (d.label == "03" ? 9f : 0f), d.z, yellow, clears[d.chapter - 1]);
            var wp = Group("WP_" + d.group, wps);
            wp.transform.position = new Vector3(d.x, HeightAt(d.x, d.z), d.z);
        }
        var spawn = Group("PlayerSpawn_Day01", nav);
        spawn.transform.position = new Vector3(-150, 0, -150);

        if (stage4) BuildLocations();
        if (stage5) BuildWorld();

        SetupLightingAndCameras(lighting, cameraG);

        // validation: warn if any day centre is under a steep hill or too close to another
        var report = new System.Text.StringBuilder();
        for (int i = 0; i < 20; i++)
            if (HeightAt(Days[i].x, Days[i].z) > 0.01f)
                report.Append(Days[i].group + " sits on hill height " + HeightAt(Days[i].x, Days[i].z).ToString("0.0") + "; ");

        string verify = VerifyScene();
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return "Saved " + ScenePath + ". Notes: " + report + " | WARN: " + Warn + " | VERIFY: " + verify;
    }

    static string Path_Dir(string p) { return System.IO.Path.GetDirectoryName(p); }

    static void MakeCam(Transform parent, string name, Vector3 pos, float pitch, float yaw, bool main)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        var c = go.AddComponent<Camera>();
        c.fieldOfView = 45f; c.farClipPlane = 1500f; c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.62f, 0.80f, 0.95f);
        if (main) { go.tag = "MainCamera"; go.AddComponent<AudioListener>(); }
        else go.SetActive(false);
    }

    // Renders each review camera to a PNG in <project>/Screenshots/Greybox
    public static string Capture(string suffix)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Screenshots/Greybox");
        Directory.CreateDirectory(dir);
        var cams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var outList = new System.Text.StringBuilder();
        foreach (var c in cams)
        {
            if (!c.name.StartsWith("Cam_")) continue;
            bool was = c.gameObject.activeSelf;
            c.gameObject.SetActive(true);
            var rt = new RenderTexture(1920, 1080, 24);
            c.targetTexture = rt;
            c.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(System.IO.Path.Combine(dir, c.name + suffix + ".png"), tex.EncodeToPNG());
            c.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            c.gameObject.SetActive(was);
            outList.Append(c.name + " ");
        }
        return dir + " :: " + outList;
    }
}
#endif
