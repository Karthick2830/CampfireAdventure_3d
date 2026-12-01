#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 1 camp: trampled dirt pad, two tents, campfire with cooking tripod and flames, log seats,
// wood piles and sticks, supplies, a partial fence and ground details. Re-runnable (rebuilds the "Camp_Detail" group).
public static class EnvArtCampDetail
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    public static float TentYawOffset = 0f;     // turn if tent entrances face the wrong way

    static Transform root; static Vector3 C; const float PadTop = 0.036f;
    static System.Random rng;

    static GameObject P(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g == null) Debug.LogWarning("Missing " + path); return g; }
    static Vector3 W(float x, float z, float y = PadTop) { return new Vector3(C.x + x, y, C.z + z); }
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

    static Bounds B(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>(); var b = new Bounds(g.transform.position, Vector3.zero);
        if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); }
        return b;
    }
    // instantiate, scale so the largest horizontal size (or height) equals target, centre on (x,z) and sit on y
    static GameObject Put(GameObject pf, string name, float x, float z, float yaw, float target, bool byHeight = false, bool collide = true, float y = PadTop, Transform parent = null)
    {
        if (pf == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent != null ? parent : root); go.name = name;
        go.transform.position = W(x, z, y); go.transform.rotation = Quaternion.Euler(0, 0, 0); go.transform.localScale = Vector3.one;
        var b0 = B(go); float cur = byHeight ? b0.size.y : Mathf.Max(b0.size.x, b0.size.z); if (cur > 0.001f) go.transform.localScale = Vector3.one * (target / cur);
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var b = B(go); go.transform.position += new Vector3(C.x + x - b.center.x, y - b.min.y, C.z + z - b.center.z);
        if (!collide) foreach (var col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        return go;
    }
    static void Disc(string name, float x, float z, float dx, float dz, float top, Material m, float yaw = 0)
    {
        var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder); d.name = name; d.transform.SetParent(root, false);
        d.transform.position = W(x, z, top - 0.008f); d.transform.localScale = new Vector3(dx, 0.008f, dz); d.transform.rotation = Quaternion.Euler(0, yaw, 0);
        Object.DestroyImmediate(d.GetComponent<Collider>()); var r = d.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
    }
    static void FenceLine(GameObject fence, Transform parent, float x0, float z0, float x1, float z1)
    {
        var a = W(x0, z0, 0.02f); var b = W(x1, z1, 0.02f); var d = b - a; float len = d.magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.8f)); float seg = len / n;
        float yaw = -Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg;
        for (int i = 0; i < n; i++)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(fence, parent); go.name = "Camp_Fence_" + i;
            go.transform.position = a + d.normalized * (seg * (i + 0.5f)); go.transform.rotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = new Vector3(seg / 1.8f, 1f, 1f);
        }
    }
    static float SegDist(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude); return Vector2.Distance(p, a + ab * t); }

    [MenuItem("Tools/Environment Art/Detail Day 1 Camp")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreCampDetail_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_01_PicnicEnds").transform;
        var wp = GameObject.Find("WP_Day_01_PicnicEnds"); C = wp ? new Vector3(wp.transform.position.x, 0, wp.transform.position.z) : new Vector3(-150, 0, -160);
        rng = new System.Random(101);
        var old = day.Find("Camp_Detail"); if (old) Object.DestroyImmediate(old.gameObject);
        root = new GameObject("Camp_Detail").transform; root.SetParent(day, false);

        // replace the single tent and the old campfire
        foreach (var n in new[] { "Camp_Tent", "Env_Campfire_StoneRing" }) { var t = day.Find(n); if (t) Object.DestroyImmediate(t.gameObject); }

        // fence segments (local to the camp centre); the north side stays open for the trail
        var fences = new[] { new Vector4(-16, 2, -16.5f, -10), new Vector4(-15, -15, -9, -19.5f), new Vector4(-6, -20.5f, 3, -21), new Vector4(7, -20.5f, 13, -17), new Vector4(16.5f, -11, 16.5f, -1) };

        // ---- clear vegetation from the camp footprint ----
        int cleared = 0;
        var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) { if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true; }
            if (!veg) continue;
            float x = t.position.x - C.x, z = t.position.z - C.z; if (Mathf.Abs(x) > 24 || z > 14 || z < -28) continue;
            bool tree = t.name.StartsWith("Env_GPTree") || t.name.StartsWith("Env_Tree");
            float rx = tree ? 20f : 16.5f, rz = tree ? 17f : 13.5f;
            bool inside = (x * x) / (rx * rx) + ((z + 7) * (z + 7)) / (rz * rz) < 1f;
            foreach (var f in fences) if (SegDist(new Vector2(x, z), new Vector2(f.x, f.y), new Vector2(f.z, f.w)) < (tree ? 3f : 1.2f)) inside = true;
            if (inside) victims.Add(t.gameObject);
        }
        foreach (var v in victims) { Object.DestroyImmediate(v); cleared++; }

        // ---- materials ----
        var dirtDark = AssetDatabase.LoadAssetAtPath<Material>(Mats + "M_Env_DirtDark.mat");
        var pathDark = AssetDatabase.LoadAssetAtPath<Material>(Mats + "M_Env_PathDark.mat");
        var pathLight = AssetDatabase.LoadAssetAtPath<Material>(Mats + "M_Env_PathLight.mat");
        var joint = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Greybox/GB_Path_Dirt_Joint.mat");
        string padPath = Mats + "Greybox/GB_Camp_Dirt.mat";
        var pad = AssetDatabase.LoadAssetAtPath<Material>(padPath);
        if (pad == null) { pad = new Material(joint); AssetDatabase.CreateAsset(pad, padPath); }
        pad.shader = joint.shader; pad.CopyPropertiesFromMaterial(joint); pad.SetFloat("_EdgeSize", 1.5f); pad.SetFloat("_FootAmount", 0f); pad.SetFloat("_RutAmount", 0f); EditorUtility.SetDirty(pad);

        // ---- ground: trampled dirt pad with patches and worn spots ----
        Disc("Camp_DirtPad", 0, -7, 31f, 25f, PadTop - 0.002f, pad);
        Disc("Camp_AshRing", -1, -9, 5.4f, 5.0f, PadTop + 0.002f, dirtDark);
        Disc("Camp_Worn_ToTentA", -5.6f, -8.4f, 5.5f, 2.2f, PadTop + 0.0035f, pathLight, -6);
        Disc("Camp_Worn_ToTentB", 3.4f, -11.2f, 6.0f, 2.2f, PadTop + 0.0045f, pathLight, 24);
        Disc("Camp_Worn_ToTrail", -0.4f, -3.6f, 3.2f, 6.5f, PadTop + 0.0025f, pathLight, 8);
        for (int i = 0; i < 26; i++)
        {
            float a = R(0, 6.283f), d = Mathf.Sqrt(R(0.05f, 0.8f)); float x = Mathf.Cos(a) * 14f * d, z = -7 + Mathf.Sin(a) * 11f * d; float s = R(0.7f, 2.4f);
            Disc("Camp_Patch_" + i, x, z, s, s * R(0.6f, 1f), PadTop + 0.001f + i * 0.00003f, i % 2 == 0 ? pathLight : pathDark, R(0, 180));
        }

        var fireGroup = new GameObject("Campfire").transform; fireGroup.SetParent(root, false);
        // ---- campfire: logs, stone ring, flames, light, cooking tripod ----
        Put(P(FCP + "FCP_Campfire_Type1_Color1.prefab"), "Campfire_Logs", -1, -9, 20, 2.5f, false, true, PadTop, fireGroup);
        var rockPf = new[] { P(Dir + "Env_GP_SN_Rock_01.prefab"), P(Dir + "Env_GP_SN_Rock_02.prefab"), P(Dir + "Env_GP_SN_Rock_04.prefab") };
        for (int i = 0; i < 12; i++) { float a = i * Mathf.PI * 2f / 12f; Put(rockPf[i % 3], "Fire_Stone_" + i, -1 + Mathf.Cos(a) * 1.75f, -9 + Mathf.Sin(a) * 1.75f, R(0, 360), R(0.55f, 0.8f), false, false, PadTop - 0.05f, fireGroup); }
        var flameMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/VFX/Flame_LowPoly.asset");
        if (flameMesh != null)
        {
            string[] fm = { "M_Flame_Outer", "M_Flame_Mid", "M_Flame_Core" }; float[] hts = { 1.5f, 1.1f, 0.7f }; float[] wds = { 0.95f, 0.65f, 0.4f };
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("Flame_" + i); go.transform.SetParent(fireGroup, false); go.AddComponent<MeshFilter>().sharedMesh = flameMesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Mats + fm[i] + ".mat"); r.shadowCastingMode = ShadowCastingMode.Off;
                var s = flameMesh.bounds.size; go.transform.localScale = new Vector3(wds[i] / Mathf.Max(0.01f, s.x), hts[i] / Mathf.Max(0.01f, s.y), wds[i] / Mathf.Max(0.01f, s.z));
                go.transform.position = W(-1 + (i - 1) * 0.06f, -9, PadTop + 0.2f); go.transform.rotation = Quaternion.Euler(0, i * 47, 0);
                var b = r.bounds; go.transform.position += Vector3.up * (PadTop + 0.2f - b.min.y);
            }
        }
        var lg = new GameObject("Campfire_Light"); lg.transform.SetParent(fireGroup, false); lg.transform.position = W(-1, -9, 1.5f);
        var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.2f); l.range = 11f; l.intensity = 14f; l.shadows = LightShadows.None;
        Put(P(FCP + "FCP_CampCookingSetup_Type1_Color1.prefab"), "Cooking_Tripod", -1, -9, 8, 3.2f, false, false, PadTop, fireGroup);

        // ---- two tents facing the fire, each with a bedroll ----
        var tent = P(FCP + "FCP_Tent_Type1_Color1.prefab");
        System.Func<float, float, float> toFire = (x, z) => Mathf.Atan2(-1 - x, -9 - z) * Mathf.Rad2Deg;
        Put(tent, "Tent_A", -10.5f, -8.5f, toFire(-10.5f, -8.5f) + TentYawOffset, 5.6f);
        Put(tent, "Tent_B", 8.2f, -14f, toFire(8.2f, -14f) + TentYawOffset, 5.6f);
        var bed = P(FCP + "FCP_Bedroll_Type1_Color1.prefab");
        Put(bed, "Bedroll_A", -8.2f, -3.8f, 55, 2.1f, false, false);
        Put(bed, "Bedroll_B", 3.6f, -17f, -70, 2.1f, false, false);

        // ---- log seats and stools around the fire ----
        var logs = new[] { P(Dir + "Env_Log_1.prefab"), P(Dir + "Env_Log_2.prefab"), P(Dir + "Env_Log_3.prefab") };
        Put(logs[1], "LogSeat_West", -5.2f, -10.2f, 8, 2.8f);
        Put(logs[1], "LogSeat_South", -1.4f, -13.4f, 95, 2.8f);
        Put(logs[1], "LogSeat_East", 3.2f, -9.4f, -6, 2.6f);
        var stool = P(FCP + "FCP_CampStool_Type1_Color1.prefab");
        Put(stool, "Stool_A", 1.9f, -6.2f, 25, 0.8f, true); Put(stool, "Stool_B", -4.0f, -6.4f, -35, 0.8f, true);
        Put(P(FCP + "FCP_MeatOnStick_Type1_Color1.prefab"), "Roasting_Stick", 0.9f, -10.6f, 130, 1.5f, false, false, PadTop + 0.15f);

        // ---- wood store: bundles, stacked logs, chopping stump with axe ----
        var bundle = P(FCP + "FCP_BundleOfWood_Type1_Color1.prefab");
        var wood = new GameObject("Wood_Store").transform; wood.SetParent(root, false);
        Put(bundle, "Bundle_A", -5.9f, -16.2f, 10, 1.4f, false, true, PadTop, wood); Put(bundle, "Bundle_B", -4.3f, -16.5f, -20, 1.4f, false, true, PadTop, wood);
        Put(bundle, "Bundle_Top", -5.1f, -16.35f, 80, 1.25f, false, false, PadTop + 0.75f, wood); Put(bundle, "Bundle_ByFire", 2.0f, -12.6f, 35, 1.1f, false, true, PadTop, wood);
        for (int i = 0; i < 3; i++) Put(logs[0], "Stacked_Log_" + i, -11.2f + (i == 2 ? 0.45f : i * 0.9f), -14.6f, 4, 2.2f, false, i < 2, PadTop + (i == 2 ? 0.55f : 0f), wood);
        var stump = P(Dir + "Env_GP_SN_Stump_01.prefab");
        var st = Put(stump, "Chopping_Stump", -8.4f, -16.4f, 0, 1.0f, true, true, PadTop, wood);
        if (st) Put(P(FCP + "FCP__WoodcuttingAxe_Type1_Color1.prefab"), "Axe", -8.4f, -16.4f, 40, 1.2f, false, false, B(st).max.y - 0.05f, wood);
        // loose sticks around the wood store and the fire
        var branchMat = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Nature/SimpleNaturePack_Texture_01_93ca_Lit.mat");
        string branchPath = Dir + "Env_GP_SN_Branch_01.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(branchPath) == null)
        {
            var src = P("Assets/SimpleNaturePack/Prefabs/Branch_01.prefab"); var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) m[i] = branchMat; r.sharedMaterials = m; }
            PrefabUtility.SaveAsPrefabAsset(inst, branchPath); Object.DestroyImmediate(inst);
        }
        var branch = P(branchPath);
        var sticks = new GameObject("Sticks").transform; sticks.SetParent(root, false);
        for (int i = 0; i < 46; i++)
        {
            float x, z;
            if (i < 22) { x = R(-10.5f, -2.5f); z = R(-18f, -13.5f); }
            else if (i < 34) { float a = R(0, 6.283f), d = R(2.4f, 4.4f); x = -1 + Mathf.Cos(a) * d; z = -9 + Mathf.Sin(a) * d; }
            else { x = R(-14f, 14f); z = R(-19f, -2f); }
            Put(branch, "Stick_" + i, x, z, R(0, 360), R(0.7f, 1.5f), false, false, PadTop - 0.02f, sticks);
        }

        // ---- supplies ----
        var crate = P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab"); var barrel = P(FCP + "FCP_Barrel_Type1_Color1.prefab"); var lantern = P(FCP + "FCP_Lantern_Type1_Color1.prefab");
        var c1 = Put(crate, "Crate_A", 12.4f, -10.4f, 15, 1.3f); Put(crate, "Crate_B", 13.4f, -12.0f, -25, 1.2f);
        Put(barrel, "Barrel_A", 11.4f, -8.3f, 0, 1.15f, true); Put(barrel, "Barrel_B", 13.1f, -8.7f, 40, 1.05f, true);
        Put(P(FCP + "FCP_SeedBag_Type1_Color1.prefab"), "Supply_Sack", 11.2f, -11.8f, 30, 0.8f, true, false);
        Put(P(FCP + "FCP_Backpack_Type1_Color1.prefab"), "Camp_Backpack", -7.4f, -12.4f, 60, 1.0f, true);
        if (c1) Put(lantern, "Lantern_OnCrate", 12.4f, -10.4f, 0, 0.7f, true, false, B(c1).max.y);
        Put(lantern, "Lantern_TentA", -6.9f, -5.9f, 20, 0.8f, true, false); Put(lantern, "Lantern_Trail", -3.9f, 1.6f, 0, 0.8f, true, false);
        foreach (var p in new[] { new Vector2(-6.9f, -5.9f), new Vector2(12.4f, -10.4f) })
        { var g = new GameObject("Lantern_Light"); g.transform.SetParent(root, false); g.transform.position = W(p.x, p.y, 1.6f); var li = g.AddComponent<Light>(); li.type = LightType.Point; li.color = new Color(1f, 0.72f, 0.38f); li.range = 6f; li.intensity = 5f; li.shadows = LightShadows.None; }
        Put(P(FCP + "FCP_CampSign_Type1_Color1.prefab"), "Camp_Sign", 4.6f, 2.2f, 195, 1.7f, true);

        // ---- partial fence ----
        var fence = P("Assets/Gridness Studios/Lite Farm Pack/Prefabs/Fence_Middle.prefab");
        var fg = new GameObject("Camp_Fence").transform; fg.SetParent(root, false);
        foreach (var f in fences) FenceLine(fence, fg, f.x, f.y, f.z, f.w);

        // ---- ground details ----
        var det = new GameObject("Ground_Details").transform; det.SetParent(root, false);
        for (int i = 0; i < 90; i++)
        {
            float x = R(-14.5f, 14.5f), z = R(-18.5f, 3f); if ((x + 1) * (x + 1) + (z + 9) * (z + 9) < 6.5f) continue; if (z > -1 && Mathf.Abs(x - z * 0.1f) < 2.4f) continue;
            Put(rockPf[rng.Next(3)], "Pebble_" + i, x, z, R(0, 360), R(0.14f, 0.38f), false, false, PadTop - 0.03f, det);
        }
        var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var gp = P(Dir + "Env_GP_SN_Grass_01.prefab");
        for (int i = 0; i < 170; i++)
        {
            float a = R(0, 6.283f), d = R(1.0f, 1.2f); float x = Mathf.Cos(a) * 16f * d, z = -7 + Mathf.Sin(a) * 13f * d; if (z > -1 && Mathf.Abs(x) < 4.5f) continue;
            Put(i % 6 == 0 ? flowers : tuft, "Rim_Grass_" + i, x, z, R(0, 360), R(0.8f, 1.7f), false, false, 0.0f, det);
        }
        foreach (var f in fences)
            for (int i = 0; i < 12; i++) { float t = R(0, 1); float x = Mathf.Lerp(f.x, f.z, t) + R(-0.5f, 0.5f), z = Mathf.Lerp(f.y, f.w, t) + R(-0.5f, 0.5f); Put(i % 4 == 0 ? flowers : (i % 3 == 0 ? gp : tuft), "Fence_Grass", x, z, R(0, 360), R(0.6f, 1.1f), false, false, 0.02f, det); }
        var mush = P(Dir + "Env_Mush_15.prefab");
        foreach (var p in new[] { new Vector2(-15.2f, -13.5f), new Vector2(-14.4f, -14.4f), new Vector2(14.6f, -16.2f), new Vector2(-15.4f, 0.8f), new Vector2(5.2f, -19.8f) }) Put(mush, "Mushroom", p.x, p.y, R(0, 360), R(0.5f, 0.8f), true, false, 0.02f, det);

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "camp built; vegetation cleared=" + cleared + " children=" + root.GetComponentsInChildren<Transform>().Length;
    }
}
#endif
