#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Environment art Phase 3: story-location buildings and props. Greybox roots / interactables / collision proxies are preserved;
// only the visual primitives are replaced by prefab instances.
public static class EnvArtBuildings
{
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Occa = "Assets/OccaSoftware/Low Poly Fantasy Village/Prefabs/";
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Cars = "Assets/Awbmecreations/Mobile Optimize-Free Low Poly Cars/Prefabs/";
    const string Farm = "Assets/Gridness Studios/Lite Farm Pack/Prefabs/";
    const string Panda = "Assets/Pandazole_Ultimate_Pack/Pandazole Nature Environment Pack/Prefabs/";

    public static float HouseYaw = 0f;      // adjust if the house door faces the wrong way
    static System.Text.StringBuilder log = new System.Text.StringBuilder();
    static int swapped;

    static GameObject P(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g == null) log.Append("MISSING " + path + "; "); return g; }

    static string MakeVariant(string src, string name, Material mat)
    {
        var s = AssetDatabase.LoadAssetAtPath<GameObject>(src); if (s == null) return "MISSING " + src + "; ";
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(s);
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) m[i] = mat; r.sharedMaterials = m; }
        PrefabUtility.SaveAsPrefabAsset(inst, Dir + name + ".prefab"); Object.DestroyImmediate(inst); return "";
    }

    [MenuItem("Tools/Environment Art/Phase 3 Create Variants")]
    public static string CreateVariants()
    {
        var occa = AssetDatabase.LoadAssetAtPath<Material>(EnvArtSetup.MatDir + "/M_Env_Occa_Palette.mat");
        var panda = AssetDatabase.LoadAssetAtPath<Material>(EnvArtSetup.MatDir + "/M_Env_Panda_URP.mat");
        string e = "";
        for (int i = 1; i <= 3; i++) e += MakeVariant(Occa + "House_" + i + ".prefab", "Env_House_" + i, occa);
        e += MakeVariant(Occa + "Bridge.prefab", "Env_Bridge", occa);
        e += MakeVariant(Occa + "Lantern.prefab", "Env_Lantern", occa);
        e += MakeVariant(Occa + "Boat.prefab", "Env_Boat", occa);
        e += MakeVariant(Occa + "Bench.prefab", "Env_Bench", occa);
        for (int i = 1; i <= 4; i++) e += MakeVariant(Panda + "Log_0" + i + ".prefab", "Env_Log_" + i, panda);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        return "ok " + e;
    }

    // ---------- helpers ----------
    static Transform Find(string path) { var g = GameObject.Find(path); if (g == null) { log.Append("NOTFOUND " + path + "; "); return null; } return g.transform; }

    static GameObject Add(Transform parent, GameObject prefab, string name, Vector3 worldPos, float yaw, Vector3 scale, bool keepColliders = false)
    {
        if (prefab == null || parent == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name; go.transform.position = worldPos; go.transform.rotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = scale;
        if (!keepColliders) foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        swapped++;
        return go;
    }
    static GameObject Add(Transform parent, GameObject prefab, string name, Vector3 worldPos, float yaw, float scale, bool keepColliders = false)
    { return Add(parent, prefab, name, worldPos, yaw, Vector3.one * scale, keepColliders); }

    static Bounds RendBounds(GameObject g)
    {
        Bounds b = new Bounds(g.transform.position, Vector3.zero); bool first = true;
        foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        return b;
    }
    // centre horizontally on 'center' and sit the bottom on 'groundY'
    static void Fit(GameObject g, Vector3 center, float groundY)
    {
        var b = RendBounds(g);
        g.transform.position += new Vector3(center.x - b.center.x, groundY - b.min.y, center.z - b.center.z);
    }

    static void HideRenderers(Transform t, bool alsoChildren = true)
    {
        foreach (var r in (alsoChildren ? t.GetComponentsInChildren<Renderer>(true) : t.GetComponents<Renderer>())) r.enabled = false;
    }
    // remove greybox visual children of a composite root; keep named ones (renderer disabled for "Walls"/"Body"/"Bed" collision proxies)
    static void StripComposite(Transform root, string[] keepVisible, string[] collisionProxy)
    {
        var kill = new List<GameObject>();
        foreach (Transform c in root)
        {
            if (System.Array.IndexOf(keepVisible, c.name) >= 0) continue;
            if (System.Array.IndexOf(collisionProxy, c.name) >= 0) { HideRenderers(c); continue; }
            if (c.name.StartsWith("Visual_") || c.name.StartsWith("Env_")) continue;
            kill.Add(c.gameObject);
        }
        foreach (var g in kill) Object.DestroyImmediate(g);
    }

    static void House(Transform root, GameObject prefab)
    {
        if (root == null || prefab == null) return;
        var walls = root.Find("Walls"); float w = walls ? walls.localScale.x : 7f;
        float s = w / 16f;
        StripComposite(root, new string[0], new[] { "Walls" });
        var v = Add(root, prefab, "Visual_House", root.position, root.eulerAngles.y + HouseYaw, s);
        Fit(v, root.position, root.position.y);
    }

    static void ReplacePrimitive(Transform obj, GameObject prefab, float scale, float yawOffset = 0f, bool keepCollider = false, Vector3? nonUniform = null)
    {
        if (obj == null || prefab == null) return;
        var parent = obj.parent; var pos = obj.position; var rot = obj.eulerAngles.y;
        var go = Add(parent, prefab, "Env_" + obj.name, pos, rot + yawOffset, nonUniform ?? Vector3.one * scale, true);
        if (go != null) Fit(go, pos, GroundOf(obj));
        Object.DestroyImmediate(obj.gameObject);
    }
    static float GroundOf(Transform obj)
    {
        var c = obj.GetComponent<Collider>(); float y = c ? c.bounds.min.y : obj.position.y - obj.lossyScale.y * 0.5f;
        return Mathf.Max(y, GroundBelow(obj.position));
    }
    static float GroundBelow(Vector3 p)
    {
        float best = 0f; var terr = GameObject.Find("Environment/Terrain").transform; var hills = GameObject.Find("Environment/Hills").transform;
        foreach (var h in Physics.RaycastAll(new Vector3(p.x, 400f, p.z), Vector3.down, 800f))
            if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y);
        return best;
    }

    static void FenceGroup(Transform g, GameObject fence)
    {
        if (g == null || fence == null) return;
        Transform first = null, last = null; int bi = int.MaxValue, bj = -1;
        foreach (Transform c in g)
        {
            if (!c.name.StartsWith("Post_")) continue;
            int i; if (!int.TryParse(c.name.Substring(5), out i)) continue;
            if (i < bi) { bi = i; first = c; } if (i > bj) { bj = i; last = c; }
        }
        if (first == null || last == null || first == last) return;
        Vector3 a = first.position, b = last.position; a.y = GroundBelow(a); b.y = GroundBelow(b);
        var kill = new List<GameObject>(); foreach (Transform c in g) kill.Add(c.gameObject);
        foreach (var k in kill) Object.DestroyImmediate(k);
        Vector3 d = b - a; d.y = 0; float len = d.magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.8f)); float seg = len / n;
        float yaw = -Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg;
        for (int i = 0; i < n; i++)
        {
            var mid = a + d.normalized * (seg * (i + 0.5f)); mid.y = GroundBelow(mid);
            Add(g, fence, "Fence_" + i.ToString("00"), mid, yaw, new Vector3(seg / 1.8f, 1f, 1f), true);
        }
    }

    // ---------- main ----------
    [MenuItem("Tools/Environment Art/Phase 3 Replace Buildings And Props")]
    public static string Run()
    {
        log.Length = 0; swapped = 0;
        string scenePath = EditorSceneManager.GetActiveScene().path;
        string backup = scenePath.Replace(".unity", "_PrePhase3_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scenePath, backup);
        Physics.SyncTransforms();

        var h1 = P(Dir + "Env_House_1.prefab"); var h2 = P(Dir + "Env_House_2.prefab"); var h3 = P(Dir + "Env_House_3.prefab");
        var lantern = P(Dir + "Env_Lantern.prefab"); var boat = P(Dir + "Env_Boat.prefab"); var bench = P(Dir + "Env_Bench.prefab"); var bridge = P(Dir + "Env_Bridge.prefab");
        var tent = P(FCP + "FCP_Tent_Type1_Color1.prefab"); var campfire = P(FCP + "FCP_Campfire_Type1_Color1.prefab"); var crate = P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab");
        var barrel = P(FCP + "FCP_Barrel_Type1_Color1.prefab"); var backpack = P(FCP + "FCP_Backpack_Type1_Color1.prefab"); var wagon = P(FCP + "FCP_Wagon_Type1_Color1.prefab");
        var wheel = P(FCP + "FCP_WagonWheel_Type1_Color1.prefab"); var fcpBench = P(FCP + "FCP_Bench_Type1_Color1.prefab"); var fcpLantern = P(FCP + "FCP_Lantern_Type1_Color1.prefab");
        var bunting = P(FCP + "FCP_FlagBunting_Type1_Color1.prefab"); var banner = P(FCP + "FCP_BannerStand_Type1_Color1.prefab");
        var seedBag = P(FCP + "FCP_SeedBag_Type1_Color1.prefab"); var potion = P(FCP + "FCP_Potion_Type1_Color1.prefab");
        var pickup = P(Cars + "Pick Up_11.prefab"); var hatch = P(Cars + "Hatchback Car_15.prefab");
        var fence = P(Farm + "Fence_Middle.prefab"); var tillage = P(Farm + "Tillage_6x1.prefab"); var plant = P(Farm + "Plant_Medium.prefab"); var waterCan = P(Farm + "WaterCan.prefab");
        var logs = new[] { P(Dir + "Env_Log_1.prefab"), P(Dir + "Env_Log_2.prefab"), P(Dir + "Env_Log_3.prefab") };
        var flowers = new[] { P(Dir + "Env_GP_SN_Flowers_01.prefab"), P(Dir + "Env_GP_SN_Flowers_02.prefab") };
        var stump = P(Dir + "Env_GP_SN_Stump_01.prefab");
        var houses = new[] { h1, h2, h3 };

        // ----- Day 1 -----
        var d1 = Find("Day_01_PicnicEnds");
        foreach (var n in new[] { "Picnic_Table", "Bench_A", "Bench_B" }) { var t = d1.Find(n); if (t) ReplacePrimitive(t, bench, 1.35f, 90f); }
        foreach (var n in new[] { "Campfire_StoneRing" }) { var t = d1.Find(n); if (t) ReplacePrimitive(t, campfire, 2.1f); }
        var ash = d1.Find("Campfire_Ash"); if (ash) Object.DestroyImmediate(ash.gameObject);
        TentSwap(d1.Find("Camp_Tent"), tent, 0.5f);
        VehicleSwap(d1.Find("Broken_Vehicle"), pickup, 0.85f, new[] { "Vehicle_Interactable_Marker" });

        // ----- Day 2 -----
        var d2 = Find("Day_02_ForgottenCampsite");
        TentSwap(d2.Find("Small_Tent_Faded"), tent, 0.38f);
        var sb2 = d2.Find("Storage_Box"); if (sb2) ReplacePrimitive(sb2, crate, 1.9f);
        int li = 0; foreach (var n in new[] { "Fallen_Log_A", "Fallen_Log_B", "Fallen_Log_C" }) { var t = d2.Find(n); if (t) LogSwap(t, logs[li++ % logs.Length]); }
        var dfr = d2.Find("Dead_Fire_Ring"); if (dfr) ReplacePrimitive(dfr, campfire, 1.8f);
        var dfa = d2.Find("Dead_Fire_Ash"); if (dfa) Object.DestroyImmediate(dfa.gameObject);

        // ----- Day 3 (bridge stays damaged; intact bridge added disabled for the future repaired state) -----
        var br = Find("Day_03_WoodenBridge/Damaged_Bridge");
        if (br != null && bridge != null)
        {
            var v = Add(br, bridge, "Repaired_Bridge_Visual_Disabled", br.position, br.eulerAngles.y, new Vector3(1.15f, 1.15f, 1.3f));
            Fit(v, br.position, br.position.y); v.SetActive(false);
        }

        // ----- Day 4 -----
        var d4 = Find("Day_04_LostBackpack");
        var bp = d4.Find("Backpack_Interactable");
        if (bp != null && backpack != null)
        {
            HideRenderers(bp, false);
            var v = Add(bp, backpack, "Visual_Backpack", bp.position, bp.eulerAngles.y, 1.1f); Fit(v, bp.position, GroundBelow(bp.position));
        }
        var bpp = d4.Find("Backpack_Pocket"); if (bpp) Object.DestroyImmediate(bpp.gameObject);
        var ft = d4.Find("Fallen_Tree"); if (ft) LogSwap(ft, logs[3 % logs.Length], 1.3f);
        var frb = d4.Find("Fallen_Tree_RootBall"); if (frb) Object.DestroyImmediate(frb.gameObject);
        var stp = d4.Find("Landmark_SplitStump"); if (stp) ReplacePrimitive(stp, stump, 4f);

        // ----- Day 5 (tower kept; lanterns + bunting on the platform) -----
        var tw = Find("Day_05_Watchtower/Watchtower");
        if (tw != null)
        {
            var deck = tw.Find("Platform_Deck"); float top = deck ? deck.position.y + 0.2f : tw.position.y + 8f;
            foreach (var c in new[] { new Vector2(-3.6f, 3.6f), new Vector2(3.6f, 3.6f), new Vector2(-3.6f, -3.6f), new Vector2(3.6f, -3.6f) })
            { var wp = tw.TransformPoint(new Vector3(c.x, top - tw.position.y, c.y)); Add(tw, fcpLantern, "Platform_Lantern", wp, 0, 1.6f); }
        }

        // ----- Day 7 cabin -----
        var d7 = Find("Day_07_OldCabin"); House(d7.Find("Old_Cabin"), h1);

        // ----- Day 11 farm -----
        var d11 = Find("Day_11_OldFarmer");
        for (int k = 0; k < 5; k++) { var row = d11.Find("Crop_Row_" + k); if (row) CropRow(row, tillage, plant); }
        var pump = d11.Find("Water_Pump"); if (pump != null && waterCan != null) { var v = Add(d11, waterCan, "WaterCan_Prop", pump.position + new Vector3(1.2f, 0, 0.6f), 40f, 1.6f); Fit(v, v.transform.position, GroundBelow(v.transform.position)); }
        var extra = GameObject.Find("Extra_Farm_Fields"); if (extra) foreach (Transform c in extra.transform) if (c.name.StartsWith("Crop_Row_")) CropRow(c, tillage, plant);

        // ----- Day 12 -----
        var d12 = Find("Day_12_BrokenCart");
        var cart = d12.Find("Broken_Cart");
        if (cart != null && wagon != null)
        {
            StripComposite(cart, new[] { "Cart_Interactable_Yellow" }, new[] { "Bed" });
            var v = Add(cart, wagon, "Visual_Wagon", cart.position, cart.eulerAngles.y + 90f, 1.0f); Fit(v, cart.position, GroundBelow(cart.position));
            var wv = Add(cart, wheel, "Visual_Wheel_Lying", cart.TransformPoint(new Vector3(-2.8f, 0.2f, 2.6f)), cart.eulerAngles.y, 1.4f);
            if (wv) { wv.transform.rotation = Quaternion.Euler(90, cart.eulerAngles.y, 0); Fit(wv, wv.transform.position, GroundBelow(wv.transform.position)); }
        }
        for (int k = 0; k < 4; k++) { var t = d12.Find("Storage_Crate_" + k); if (t) ReplacePrimitive(t, crate, 1.5f); }
        var scs = d12.Find("Storage_Crate_Stacked"); if (scs) Object.DestroyImmediate(scs.gameObject);
        for (int k = 0; k < 3; k++) { var t = d12.Find("Barrel_" + k); if (t) ReplacePrimitive(t, barrel, 1.0f); }
        House(d12.Find("Village_House_West"), h3); House(d12.Find("Village_House_East"), h2);

        // ----- Day 13 market -----
        var d13 = Find("Day_13_RiversideMarket");
        foreach (var n in new[] { "Crate_A", "Crate_B", "Crate_C" }) { var t = d13.Find(n); if (t) ReplacePrimitive(t, crate, 1.5f); }
        foreach (var n in new[] { "Stall_01_Interactable", "Vendor_Stall_02", "Vendor_Stall_03", "Vendor_Stall_04", "Vendor_Stall_05" })
        {
            var s = d13.Find(n); if (s == null) continue;
            foreach (var gname in new[] { "Goods_A", "Goods_B" }) { var gch = s.Find(gname); if (gch) Object.DestroyImmediate(gch.gameObject); }
            var top = s.TransformPoint(new Vector3(-0.6f, 0.9f, 0)); Add(s, seedBag, "Prop_SeedBag", top, s.eulerAngles.y, 1.1f);
            Add(s, potion, "Prop_Potion", s.TransformPoint(new Vector3(0.5f, 0.9f, 0.1f)), s.eulerAngles.y + 30f, 1.3f);
            Add(s, crate, "Prop_Crate", s.TransformPoint(new Vector3(1.8f, 0, -0.2f)), s.eulerAngles.y + 15f, 1.2f, true);
        }
        var dock = d13.Find("Riverside_Dock");
        if (dock != null && boat != null) { var v = Add(d13, boat, "Env_Boat", dock.position + dock.right * 9f + new Vector3(0, 0, 4f), 80f, 1.2f); Fit(v, v.transform.position, 0.0f); }
        var mkt = d13.Find("Market_Square");
        if (mkt != null) { Add(d13, bunting, "Market_Bunting", mkt.position + new Vector3(0, 3.0f, 7.5f), 0f, new Vector3(2.0f, 2.0f, 2.0f)); Add(d13, banner, "Market_Banner", mkt.position + new Vector3(-6, 0, 6), 20f, 1.5f); }

        // ----- Day 14 -----
        var d14 = Find("Day_14_ForgottenLetter");
        House(d14.Find("Farmers_House"), h2); House(d14.Find("Neighbor_House"), h3);
        for (int k = 0; k < 12; k++) { var t = d14.Find("Flower_" + k); if (t) FlowerSwap(t, flowers[k % 2]); }

        // ----- Day 17 shelter -----
        var sh = Find("Day_17_StormyEvening/Roadside_Shelter");
        if (sh != null) { Add(sh, fcpLantern, "Shelter_Lantern", sh.TransformPoint(new Vector3(2.0f, 2.3f, 0.8f)), 0, 1.8f); }

        // ----- Day 18 -----
        var d18 = Find("Day_18_FamiliarRoad");
        for (int k = 0; k < 5; k++) House(d18.Find("Distant_House_" + k), houses[k % 3]);

        // ----- Day 19 -----
        var d19 = Find("Day_19_LastDetour");
        VehicleSwap(d19.Find("Repaired_Vehicle"), hatch, 1.1f, new string[0]);
        foreach (var n in new[] { "Oil_Drum_A", "Oil_Drum_B" }) { var t = d19.Find(n); if (t) ReplacePrimitive(t, barrel, 1.0f); }
        var pc = d19.Find("Parts_Crate"); if (pc) ReplacePrimitive(pc, crate, 1.4f);

        // ----- Day 20 -----
        var d20 = Find("Day_20_FinallyHome");
        House(d20.Find("Home_House"), h1);
        VehicleSwap(d20.Find("Repaired_Vehicle_Parked"), hatch, 1.1f, new string[0]);
        for (int k = 0; k < 16; k++) { var t = d20.Find("Front_Flower_" + k); if (t) FlowerSwap(t, flowers[k % 2]); }
        var pl = d20.Find("Porch_Light_Yellow"); if (pl != null) { Add(d20, fcpLantern, "Porch_Lantern", pl.position, 0, 2.0f); }

        // ----- residential road details (Chapter 4) -----
        var det = GameObject.Find("Residential_Road_Details");
        if (det != null)
        {
            var kill = new List<Transform>(); var hs = new List<Transform>();
            foreach (Transform c in det.transform) { if (c.name.StartsWith("Lamp_Post_")) kill.Add(c); else if (c.name.StartsWith("Residential_House_")) hs.Add(c); }
            int idx = 0;
            foreach (var h in hs) House(h, houses[idx++ % 3]);
            foreach (var lp in kill)
            {
                var pos = lp.position; Object.DestroyImmediate(lp.gameObject);
                var v = Add(det.transform, lantern, "Env_Lamp", pos, 0, 0.9f); Fit(v, pos, GroundBelow(pos));
            }
            foreach (Transform c in det.transform) if (c.name.StartsWith("Lamp_Light_")) c.gameObject.SetActive(false);
        }

        // ----- all fences -----
        var fenceGroups = new List<Transform>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.Contains("Fence") && t.childCount > 0 && t.Find("Post_0") != null) fenceGroups.Add(t);
        foreach (var f in fenceGroups) FenceGroup(f, fence);

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "swapped=" + swapped + " fenceGroups=" + fenceGroups.Count + " | " + log;
    }

    static void TentSwap(Transform root, GameObject prefab, float scale)
    {
        if (root == null || prefab == null) return;
        StripComposite(root, new string[0], new string[0]);
        var v = Add(root, prefab, "Visual_Tent", root.position, root.eulerAngles.y, scale, true);
        Fit(v, root.position, GroundBelow(root.position));
    }
    static void VehicleSwap(Transform root, GameObject prefab, float scale, string[] keep)
    {
        if (root == null || prefab == null) return;
        StripComposite(root, keep, new[] { "Body" });
        var v = Add(root, prefab, "Visual_Vehicle", root.position, root.eulerAngles.y + 90f, scale);
        Fit(v, root.position, GroundBelow(root.position));
    }
    static void LogSwap(Transform obj, GameObject prefab, float thickness = 0f)
    {
        if (obj == null || prefab == null) return;
        float dia = obj.lossyScale.x, len = obj.lossyScale.y * 2f; float th = thickness > 0 ? thickness : Mathf.Max(0.8f, dia / 1.0f);
        var go = Add(obj.parent, prefab, "Env_" + obj.name, obj.position, obj.eulerAngles.y, new Vector3(th, th, len / 2.3f), true);
        if (go != null) Fit(go, obj.position, GroundBelow(obj.position));
        Object.DestroyImmediate(obj.gameObject);
    }
    static void FlowerSwap(Transform t, GameObject prefab)
    {
        if (prefab == null) return;
        var pos = t.position; var parent = t.parent; Object.DestroyImmediate(t.gameObject);
        var v = Add(parent, prefab, "Env_Flower", pos, Random.value * 360f, 3f); Fit(v, pos, GroundBelow(pos));
    }
    static void CropRow(Transform row, GameObject tillage, GameObject plant)
    {
        if (tillage == null || plant == null) return;
        var pos = row.position; float len = row.lossyScale.z; var parent = row.parent; string nm = row.name;
        var fwd = row.forward; float yaw = row.eulerAngles.y;
        Object.DestroyImmediate(row.gameObject);
        var grp = new GameObject(nm).transform; grp.SetParent(parent, false); grp.position = pos;
        int nt = Mathf.Max(1, Mathf.RoundToInt(len / 6f));
        for (int i = 0; i < nt; i++) { var p = pos + fwd * ((i - (nt - 1) / 2f) * 6f); var v = Add(grp, tillage, "Tillage_" + i, p, yaw + 90f, 1f); Fit(v, p, GroundBelow(p)); }
        int np = Mathf.RoundToInt(len / 1.6f);
        for (int i = 0; i < np; i++) { var p = pos + fwd * ((i - (np - 1) / 2f) * 1.6f); var v = Add(grp, plant, "Plant_" + i, p, Random.value * 360f, 1.2f); Fit(v, p, GroundBelow(p) + 0.1f); }
    }
}
#endif
