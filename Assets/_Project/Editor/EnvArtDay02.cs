#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 2 "The Forgotten Campsite": an abandoned, overgrown version of the camp beside a narrow forest trail.
// Re-runnable (rebuilds the "Forgotten_Camp" group). Story objects are kept; yellow greybox markers are only hidden.
public static class EnvArtDay02
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    static Transform root; static Vector3 C; const float Y = 0.056f; static System.Random rng;

    static GameObject P(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g == null) Debug.LogWarning("Missing " + path); return g; }
    static Vector3 W(float x, float z, float y = Y) { return new Vector3(C.x + x, y, C.z + z); }
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = new Bounds(g.transform.position, Vector3.zero); if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); } return b; }

    // size to 'target' (largest horizontal side, or height), rotate (tilt allowed), centre on (x,z), rest on y minus sink
    static GameObject Put(GameObject pf, string name, float x, float z, float yaw, float target, bool byHeight = false, Material mat = null,
                          float rx = 0, float rz = 0, float sink = 0, bool collide = true, float y = Y, Transform parent = null)
    {
        if (pf == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent != null ? parent : root); go.name = name;
        go.transform.position = W(x, z, y); go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
        var b0 = B(go); float cur = byHeight ? b0.size.y : Mathf.Max(b0.size.x, b0.size.z); if (cur > 0.001f) go.transform.localScale = Vector3.one * (target / cur);
        go.transform.rotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(rx, 0, rz);
        var b = B(go); go.transform.position += new Vector3(C.x + x - b.center.x, y - sink - b.min.y, C.z + z - b.center.z);
        if (mat != null) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) m[i] = mat; r.sharedMaterials = m; }
        if (!collide) foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        return go;
    }
    static GameObject Prim(PrimitiveType t, string name, float x, float z, float y, Vector3 scale, Quaternion rot, Material m, bool collide, Transform parent = null)
    {
        var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent != null ? parent : root, false);
        g.transform.position = W(x, z, y); g.transform.rotation = rot; g.transform.localScale = scale; g.GetComponent<Renderer>().sharedMaterial = m;
        if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static Material Mat(string name, Color c, Material copyFrom = null)
    {
        string p = Mats + "Environment/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = copyFrom != null ? new Material(copyFrom) : new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0f); EditorUtility.SetDirty(m); return m;
    }

    [MenuItem("Tools/Environment Art/Detail Day 2 Forgotten Camp")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay02_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_02_ForgottenCampsite").transform;
        var wp = GameObject.Find("WP_Day_02_ForgottenCampsite"); C = wp ? new Vector3(wp.transform.position.x, 0, wp.transform.position.z) : new Vector3(-135, 0, -105);
        rng = new System.Random(202);
        var old = day.Find("Forgotten_Camp"); if (old) Object.DestroyImmediate(old.gameObject);
        root = new GameObject("Forgotten_Camp").transform; root.SetParent(day, false);

        // ---- remove the earlier simple props, hide greybox markers ----
        var kill = new List<GameObject>();
        foreach (Transform c in day) if (c.name == "Small_Tent_Faded" || c.name.StartsWith("Env_Storage_Box") || c.name.StartsWith("Env_Fallen_Log") || c.name.StartsWith("Env_Dead_Fire") || c.name.StartsWith("Fallen_Log") || c.name == "Storage_Box") kill.Add(c.gameObject);
        foreach (var k in kill) Object.DestroyImmediate(k);
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "Storage_Box_Lid_Interactable") foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;

        // the clearing sits east of the trail
        const float cx = 10f, cz = -0.5f, rx = 9.2f, rz = 11f;

        // ---- clear vegetation inside the clearing ----
        int cleared = 0; var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
            float x = t.position.x - C.x, z = t.position.z - C.z; if (Mathf.Abs(x - cx) > 20 || Mathf.Abs(z - cz) > 20) continue;
            float m = t.name.StartsWith("Env_GPTree") ? 3f : 0f;
            if (((x - cx) * (x - cx)) / ((rx + m) * (rx + m)) + ((z - cz) * (z - cz)) / ((rz + m) * (rz + m)) < 1f) victims.Add(t.gameObject);
        }
        foreach (var v in victims) { Object.DestroyImmediate(v); cleared++; }

        // ---- materials ----
        var basePal = AssetDatabase.LoadAssetAtPath<Material>("Assets/URP GanzSe Free Camping Props/Material/Base Palette Material URP.mat");
        var weathered = Mat("M_Env_Weathered", new Color(0.62f, 0.66f, 0.56f), basePal);
        var charcoal = Mat("M_Env_Charcoal", new Color(0.10f, 0.08f, 0.07f));
        var ash = Mat("M_Env_Ash", new Color(0.36f, 0.34f, 0.32f));
        var wood = AssetDatabase.LoadAssetAtPath<Material>(Mats + "M_Env_Wood.mat"); var woodD = AssetDatabase.LoadAssetAtPath<Material>(Mats + "M_Env_WoodDark.mat");
        var dirtDark = AssetDatabase.LoadAssetAtPath<Material>(Mats + "M_Env_DirtDark.mat");
        var joint = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Greybox/GB_Path_Dirt_Joint.mat");
        string padPath = Mats + "Greybox/GB_Camp_Dirt_Old.mat"; var pad = AssetDatabase.LoadAssetAtPath<Material>(padPath);
        if (pad == null) { pad = new Material(joint); AssetDatabase.CreateAsset(pad, padPath); }
        pad.shader = joint.shader; pad.CopyPropertiesFromMaterial(joint);
        pad.SetColor("_BaseColor", new Color(0.50f, 0.44f, 0.31f)); pad.SetColor("_LightColor", new Color(0.56f, 0.50f, 0.35f)); pad.SetColor("_DarkColor", new Color(0.40f, 0.36f, 0.25f));
        pad.SetFloat("_EdgeSize", 2.0f); pad.SetFloat("_FootAmount", 0f); pad.SetFloat("_RutAmount", 0f); EditorUtility.SetDirty(pad);

        // ---- faded, overgrown ground ----
        Prim(PrimitiveType.Cylinder, "Old_Pad", cx, cz, Y - 0.01f, new Vector3(rx * 2f, 0.008f, rz * 2f), Quaternion.identity, pad, false).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Prim(PrimitiveType.Cylinder, "Old_Worn_Spur", 4.2f, -1.5f, Y - 0.006f, new Vector3(7.5f, 0.006f, 3.2f), Quaternion.Euler(0, 8, 0), pad, false).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // ---- cold fire pit ----
        var pit = new GameObject("Cold_Fire_Pit").transform; pit.SetParent(root, false);
        float fx = 8f, fz = -2f;
        Prim(PrimitiveType.Cylinder, "Scorch", fx, fz, Y - 0.001f, new Vector3(4.0f, 0.005f, 3.7f), Quaternion.identity, dirtDark, false, pit);
        Prim(PrimitiveType.Cylinder, "Ash", fx, fz, Y + 0.004f, new Vector3(2.0f, 0.006f, 1.8f), Quaternion.identity, ash, false, pit);
        var rocks = new[] { P(Dir + "Env_GP_SN_Rock_01.prefab"), P(Dir + "Env_GP_SN_Rock_02.prefab"), P(Dir + "Env_GP_SN_Rock_04.prefab") };
        for (int i = 0; i < 11; i++) { if (i == 3 || i == 4) continue; float a = i * Mathf.PI * 2f / 11f; Put(rocks[i % 3], "Pit_Stone_" + i, fx + Mathf.Cos(a) * 1.45f, fz + Mathf.Sin(a) * 1.45f, R(0, 360), R(0.5f, 0.75f), false, null, 0, 0, 0.07f, false, Y, pit); }
        Put(rocks[0], "Pit_Stone_Rolled", fx + 2.4f, fz + 1.5f, R(0, 360), 0.6f, false, null, 0, 0, 0.05f, false, Y, pit);
        for (int i = 0; i < 6; i++) Prim(PrimitiveType.Cylinder, "Charred_Log_" + i, fx + R(-0.55f, 0.55f), fz + R(-0.5f, 0.5f), Y + 0.13f + i * 0.012f, new Vector3(0.2f, R(0.38f, 0.65f), 0.2f), Quaternion.Euler(90f + R(-8f, 8f), i * 63f, 0), charcoal, false, pit);

        // ---- collapsed tent, and the remains of a second one ----
        var tent = P(FCP + "FCP_Tent_Type1_Color1.prefab");
        Put(tent, "Collapsed_Tent", 12.8f, 4.6f, 215, 5.2f, false, weathered, 13f, -17f, 0.7f);
        var rem = new GameObject("Tent_Remains").transform; rem.SetParent(root, false);
        Prim(PrimitiveType.Cylinder, "Pole_Standing", 13.4f, -6.2f, Y + 1.0f, new Vector3(0.14f, 1.05f, 0.14f), Quaternion.Euler(9, 0, -14), woodD, true, rem);
        Prim(PrimitiveType.Cylinder, "Pole_Leaning", 12.2f, -5.4f, Y + 0.62f, new Vector3(0.13f, 1.0f, 0.13f), Quaternion.Euler(54, 35, 0), woodD, false, rem);
        Prim(PrimitiveType.Cylinder, "Pole_Fallen", 12.6f, -7.6f, Y + 0.09f, new Vector3(0.13f, 1.15f, 0.13f), Quaternion.Euler(90, 70, 0), woodD, false, rem);
        var bed = P(FCP + "FCP_Bedroll_Type1_Color1.prefab");
        Put(bed, "Torn_Canvas", 12.9f, -6.6f, 24, 3.2f, false, weathered, 0, 0, 0.12f, false, Y, rem);
        Put(bed, "Old_Bedroll", 6.2f, 6.6f, -48, 1.9f, false, weathered, 0, 4, 0.04f, false);

        // ---- knocked-over camp furniture and supplies ----
        var crate = P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab"); var barrel = P(FCP + "FCP_Barrel_Type1_Color1.prefab"); var stool = P(FCP + "FCP_CampStool_Type1_Color1.prefab");
        var box = Put(crate, "Storage_Box", 5.4f, 3.4f, 18, 1.9f, false, weathered);
        var marker = day.Find("Storage_Box_Lid_Interactable"); if (marker != null && box != null) marker.position = new Vector3(box.transform.position.x, B(box).max.y + 0.1f, box.transform.position.z);
        Put(crate, "Broken_Crate", 15.0f, -2.4f, -35, 1.3f, false, weathered, 24, 12, 0.18f);
        Put(barrel, "Barrel_Tipped", 15.2f, 0.4f, 70, 1.15f, true, weathered, 90, 0, 0.1f);
        Put(barrel, "Barrel_Standing", 16.0f, 2.0f, 0, 1.15f, true, weathered, 0, 5);
        Put(P(FCP + "FCP_WagonWheel_Type1_Color1.prefab"), "Broken_Wheel", 3.9f, 4.2f, 105, 1.5f, true, weathered, 0, 24, 0.12f);
        Put(stool, "Stool_Tipped", 10.4f, -3.9f, 20, 0.8f, true, weathered, 94, 0, 0.05f, false);
        Put(stool, "Stool_Left", 5.6f, -0.2f, -30, 0.8f, true, weathered);
        Put(P(FCP + "FCP_Bench_Type1_Color1.prefab"), "Bench_Fallen", 8.6f, 1.9f, -12, 2.6f, false, weathered, 0, 17, 0.1f);
        Put(P(FCP + "FCP_CampCookingSetup_Type1_Color1.prefab"), "Cooking_Frame_Fallen", 5.3f, -5.0f, 55, 2.6f, false, weathered, 72, 0, 0.06f, false);
        Put(P(FCP + "FCP_Backpack_Type1_Color1.prefab"), "Left_Behind_Backpack", 9.6f, 7.8f, 150, 1.0f, true, weathered, 0, 28, 0.12f);
        Put(P(FCP + "FCP_Lantern_Type1_Color1.prefab"), "Dead_Lantern", 6.4f, 1.0f, 40, 0.75f, true, weathered, 82, 0, 0.04f, false);
        Put(P(FCP + "FCP_CampSign_Type1_Color1.prefab"), "Leaning_Sign", 2.9f, -8.4f, 250, 1.7f, true, weathered, 6, -19, 0.2f);

        // ---- fallen logs ----
        var logs = new GameObject("Fallen_Logs").transform; logs.SetParent(root, false);
        System.Action<string, float, float, float, float, float> log = (n, x, z, yaw, len, dia) =>
        {
            Prim(PrimitiveType.Cylinder, n, x, z, Y + dia * 0.42f, new Vector3(dia, len * 0.5f, dia), Quaternion.Euler(90, yaw, 0), wood, true, logs);
            var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            foreach (var s in new[] { -1f, 1f }) Prim(PrimitiveType.Cylinder, n + "_End", x + dir.x * len * 0.5f * s, z + dir.z * len * 0.5f * s, Y + dia * 0.42f, new Vector3(dia * 0.8f, 0.03f, dia * 0.8f), Quaternion.Euler(90, yaw, 0), woodD, false, logs);
            Prim(PrimitiveType.Cylinder, n + "_Stub", x + dir.x * len * 0.18f, z + dir.z * len * 0.18f, Y + dia * 0.85f, new Vector3(dia * 0.32f, dia * 0.45f, dia * 0.32f), Quaternion.Euler(28, yaw + 90, 0), woodD, false, logs);
        };
        log("Fallen_Log_Across", 14.2f, -10.2f, 58, 7.0f, 0.95f);
        log("Fallen_Log_North", 7.0f, 10.6f, 96, 5.6f, 0.8f);
        log("Fallen_Log_Trailside", -6.6f, -7.0f, 22, 6.2f, 0.9f);
        log("Fallen_Log_Seat", 10.9f, -0.6f, 4, 2.8f, 0.6f);

        // ---- broken fence ----
        var fencePf = P("Assets/Gridness Studios/Lite Farm Pack/Prefabs/Fence_Middle.prefab"); var fg = new GameObject("Broken_Fence").transform; fg.SetParent(root, false);
        var lines = new[] { new Vector4(19f, -6f, 19.4f, 7f), new Vector4(5f, -12.6f, 13.5f, -13.4f), new Vector4(8f, 12.8f, 15f, 10.2f) };
        int fi = 0;
        foreach (var ln in lines)
        {
            var a = new Vector2(ln.x, ln.y); var b = new Vector2(ln.z, ln.w); var d = b - a; float len = d.magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.8f)); float yaw = -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            for (int i = 0; i < n; i++, fi++)
            {
                if (fi % 5 == 2) continue;                               // missing section
                var m = a + d.normalized * (len / n * (i + 0.5f)); bool flat = fi % 7 == 4;
                Put(fencePf, "Old_Fence_" + fi, m.x, m.y, yaw + R(-9f, 9f), 1.8f, false, null, flat ? 82f : R(-6f, 6f), flat ? 0 : R(-15f, 15f), flat ? 0.02f : 0.08f, !flat, 0.02f, fg);
            }
        }

        // ---- overgrowth reclaiming the site ----
        var grow = new GameObject("Overgrowth").transform; grow.SetParent(root, false);
        var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var tall = P(Dir + "Env_Cover_TallGrass.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab"); var litter = P(Dir + "Env_Cover_LeafLitter.prefab");
        for (int i = 0; i < 190; i++)
        {
            float a = R(0, 6.283f), d = i < 130 ? R(0.82f, 1.18f) : R(0.15f, 0.8f); float x = cx + Mathf.Cos(a) * rx * d, z = cz + Mathf.Sin(a) * rz * d;
            if (x < 2.6f) continue; if ((x - fx) * (x - fx) + (z - fz) * (z - fz) < 5f) continue;
            var pf = i % 7 == 0 ? fern : (i % 3 == 0 ? tall : tuft);
            Put(pf, "Weed_" + i, x, z, R(0, 360), R(0.7f, d > 0.8f ? 1.8f : 1.1f), false, null, 0, 0, 0.04f, false, Y - 0.02f, grow);
        }
        for (int i = 0; i < 18; i++) { float a = R(0, 6.283f), d = R(0.2f, 1.0f); float x = cx + Mathf.Cos(a) * rx * d, z = cz + Mathf.Sin(a) * rz * d; if (x < 2.6f) continue; Put(litter, "Leaves_" + i, x, z, R(0, 360), R(1.6f, 3.2f), false, null, 0, 0, 0, false, Y + 0.012f + i * 0.0004f, grow); }
        var bushes = new[] { P(Dir + "Env_GP_SN_Bush_01.prefab"), P(Dir + "Env_GP_SN_Bush_02.prefab"), P(Dir + "Env_GP_SN_Bush_03.prefab") };
        foreach (var v in new[] { new Vector2(17.6f, 8.4f), new Vector2(18.4f, -9.4f), new Vector2(3.4f, 10.8f), new Vector2(15.6f, 7.6f), new Vector2(3.6f, -12.2f), new Vector2(18.8f, -2.6f), new Vector2(11.5f, 12.4f) })
            Put(bushes[rng.Next(3)], "Creeping_Bush", v.x, v.y, R(0, 360), R(1.8f, 3.2f), false, null, 0, 0, 0.1f, false, 0.0f, grow);
        var m1 = P(Dir + "Env_Mush_01.prefab"); var m2 = P(Dir + "Env_Mush_15.prefab");
        foreach (var v in new[] { new Vector2(13.0f, -11.6f), new Vector2(13.7f, -11.2f), new Vector2(15.9f, -9.2f), new Vector2(5.4f, 11.6f), new Vector2(8.9f, 11.4f), new Vector2(-5.6f, -8.4f), new Vector2(-7.6f, -4.6f), new Vector2(14.8f, 5.9f), new Vector2(11.9f, 6.7f), new Vector2(-6.0f, -9.3f) })
            Put(rng.Next(2) == 0 ? m1 : m2, "Mushroom", v.x, v.y, R(0, 360), R(0.28f, 0.6f), true, null, 0, 0, 0.02f, false, 0.03f, grow);
        var branch = P(Dir + "Env_GP_SN_Branch_01.prefab");
        for (int i = 0; i < 34; i++) { float a = R(0, 6.283f), d = R(0.1f, 1.05f); float x = cx + Mathf.Cos(a) * rx * d, z = cz + Mathf.Sin(a) * rz * d; if (x < 2.4f) continue; Put(branch, "Stick_" + i, x, z, R(0, 360), R(0.6f, 1.5f), false, null, 0, 0, 0.02f, false, Y, grow); }
        for (int i = 0; i < 26; i++) { float x = R(2.5f, 17.5f), z = R(-10f, 10f); Put(rocks[rng.Next(3)], "Pebble_" + i, x, z, R(0, 360), R(0.14f, 0.36f), false, null, 0, 0, 0.04f, false, Y, grow); }

        // ---- close the trees in around the trail so it feels narrow ----
        var narrow = new GameObject("Narrow_Trail_Trees").transform; narrow.SetParent(root, false);
        var trees = new[] { P(Dir + "Env_GP_BV_T2_04.prefab"), P(Dir + "Env_GP_BV_T2_03.prefab"), P(Dir + "Env_GP_BV_T4_03.prefab"), P(Dir + "Env_GP_BV_T1_03.prefab"), P(Dir + "Env_GP_BV_T3_03.prefab") };
        var pathSegs = new List<Transform>(); foreach (Transform leg in GameObject.Find("Environment/Ground/Paths").transform) foreach (Transform s in leg) if (s.name.StartsWith("Seg_") && Vector3.Distance(s.position, new Vector3(C.x, s.position.y, C.z)) < 26f) pathSegs.Add(s);
        var placed = new List<Vector2>(); int nt = 0;
        for (int a = 0; a < 900 && nt < 34; a++)
        {
            float x = R(-14f, 19f), z = R(-21f, 20f);
            if (((x - cx) * (x - cx)) / ((rx + 3.2f) * (rx + 3.2f)) + ((z - cz) * (z - cz)) / ((rz + 3.2f) * (rz + 3.2f)) < 1f) continue;
            float best = 999f; var wpnt = W(x, z); foreach (var s in pathSegs) best = Mathf.Min(best, Vector2.Distance(new Vector2(wpnt.x, wpnt.z), new Vector2(s.position.x, s.position.z)) - s.localScale.x * 0.5f);
            if (best < 2.6f || best > 8f) continue;
            bool near = false; foreach (var q in placed) if (Vector2.Distance(q, new Vector2(x, z)) < 3.2f) near = true; if (near) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(trees[rng.Next(trees.Length)], narrow); go.name = "Trail_Tree_" + nt;
            go.transform.position = W(x, z, 0f); go.transform.rotation = Quaternion.Euler(0, R(0, 360), 0); go.transform.localScale = Vector3.one * R(1.0f, 1.4f);
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.4f; cap.height = 3f; cap.center = new Vector3(0, 1.5f, 0);
            placed.Add(new Vector2(x, z)); nt++;
        }

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day2 built; cleared=" + cleared + " trailTrees=" + nt + " objects=" + root.GetComponentsInChildren<Transform>().Length;
    }
}
#endif
