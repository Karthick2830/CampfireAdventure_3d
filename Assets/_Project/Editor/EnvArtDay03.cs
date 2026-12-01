#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Location detailing - Day 3 "The Wooden Bridge": restyled damaged bridge (varied planks, log posts, rope rails, stone
// abutments), roomy landing areas on both banks for interaction, a bridge-repair work spot, and rich river banks.
// Colliders of the greybox bridge are kept. Re-runnable (rebuilds "Bridge_Crossing"; the restyle is applied once).
public static class EnvArtDay03
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string Dir = EnvArtSetup.PrefabDir + "/";
    const string Mats = "Assets/_Project/Art/Materials/";
    static Transform root; static Vector3 C; const float Y = 0.056f; static System.Random rng;
    static Transform terr, hills;

    static GameObject P(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (g == null) Debug.LogWarning("Missing " + path); return g; }
    static Material M(string n) { return AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); }
    static Vector3 W(float x, float z, float y = Y) { return new Vector3(C.x + x, y, C.z + z); }
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
    static float Ground(float x, float z) { float best = 0; foreach (var h in Physics.RaycastAll(new Vector3(C.x + x, 400, C.z + z), Vector3.down, 800)) if (h.collider.transform.IsChildOf(terr) || h.collider.transform.IsChildOf(hills)) best = Mathf.Max(best, h.point.y); return best; }
    static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = new Bounds(g.transform.position, Vector3.zero); if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); } return b; }

    static GameObject Put(GameObject pf, string name, float x, float z, float yaw, float target, bool byHeight = false, bool collide = true, float y = Y, Transform parent = null, float sink = 0)
    {
        if (pf == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent != null ? parent : root); go.name = name;
        go.transform.position = W(x, z, y); go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
        var b0 = B(go); float cur = byHeight ? b0.size.y : Mathf.Max(b0.size.x, b0.size.z); if (cur > 0.001f) go.transform.localScale = Vector3.one * (target / cur);
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var b = B(go); go.transform.position += new Vector3(C.x + x - b.center.x, y - sink - b.min.y, C.z + z - b.center.z);
        if (!collide) foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        return go;
    }
    static GameObject Prim(PrimitiveType t, string name, Vector3 world, Vector3 scale, Quaternion rot, Material m, bool collide, Transform parent)
    {
        var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent, false);
        g.transform.position = world; g.transform.rotation = rot; g.transform.localScale = scale; g.GetComponent<Renderer>().sharedMaterial = m;
        if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static void Beam(string name, Vector3 a, Vector3 b, float dia, Material m, Transform parent)
    {
        var d = b - a; Prim(PrimitiveType.Cylinder, name, (a + b) * 0.5f, new Vector3(dia, d.magnitude * 0.5f, dia), Quaternion.FromToRotation(Vector3.up, d.normalized), m, false, parent);
    }
    static void Rope(string name, Vector3 a, Vector3 b, float sag, Material m, Transform parent)
    {
        Vector3 prev = a;
        for (int i = 1; i <= 5; i++) { float t = i / 5f; var p = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1 - t)); Beam(name + "_" + i, prev, p, 0.09f, m, parent); prev = p; }
    }

    // Path of the stream near the bridge, local to the day centre
    static float StreamZ(float x)
    {
        var pts = new[] { new Vector2(-50, -4), new Vector2(-25, 2), new Vector2(0, 0), new Vector2(30, -6), new Vector2(55, -2) };
        for (int i = 0; i < pts.Length - 1; i++) if (x <= pts[i + 1].x) return Mathf.Lerp(pts[i].y, pts[i + 1].y, Mathf.InverseLerp(pts[i].x, pts[i + 1].x, x));
        return pts[pts.Length - 1].y;
    }

    [MenuItem("Tools/Environment Art/Detail Day 3 Bridge")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string backup = scene.path.Replace(".unity", "_PreDay03_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Day_03_WoodenBridge").transform;
        var wp = GameObject.Find("WP_Day_03_WoodenBridge"); C = wp ? new Vector3(wp.transform.position.x, 0, wp.transform.position.z) : new Vector3(-150, 0, -60);
        terr = GameObject.Find("Environment/Terrain").transform; hills = GameObject.Find("Environment/Hills").transform; Physics.SyncTransforms();
        rng = new System.Random(303);
        var old = day.Find("Bridge_Crossing"); if (old) Object.DestroyImmediate(old.gameObject);
        root = new GameObject("Bridge_Crossing").transform; root.SetParent(day, false);
        foreach (var t in day.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("DayMarker_") || t.name == "DayLabel" || t.name == "Bridge_Sign_Yellow") foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var rope = M("M_Env_PathLight");
        var gravA = M("M_Env_GravelA"); var gravC = M("M_Env_GravelC");
        var rocks = new[] { P(Dir + "Env_GP_SN_Rock_01.prefab"), P(Dir + "Env_GP_SN_Rock_02.prefab"), P(Dir + "Env_GP_SN_Rock_03.prefab"), P(Dir + "Env_GP_SN_Rock_04.prefab"), P(Dir + "Env_GP_SN_Rock_05.prefab") };

        // ---- landing areas (south and north), clear of vegetation ----
        float[] padZ = { -15.5f, 15.5f }; const float prx = 10.5f, prz = 7.5f;
        int cleared = 0; var victims = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool veg = false; for (var p = t.parent; p != null; p = p.parent) if (p.name == "Vegetation" || p.name == "Trees" || p.name == "Bushes" || p.name == "Rocks" || p.name == "ExtraRocks") veg = true;
            if (!veg || !(PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) || t.name.StartsWith("Puddle"))) continue;
            float x = t.position.x - C.x, z = t.position.z - C.z; if (Mathf.Abs(x) > 28 || Mathf.Abs(z) > 30) continue;
            bool tree = t.name.StartsWith("Env_GPTree"); float m = tree ? 3.5f : 0f; bool inside = false;
            foreach (var pz in padZ) if ((x * x) / ((prx + m) * (prx + m)) + ((z - pz) * (z - pz)) / ((prz + m) * (prz + m)) < 1f) inside = true;
            if (Mathf.Abs(x) < (tree ? 8f : 3.6f) && Mathf.Abs(z) < 16f) inside = true;
            if (inside) victims.Add(t.gameObject);
        }
        foreach (var v in victims) if (v != null) { Object.DestroyImmediate(v); cleared++; }
        var joint = M("Greybox/GB_Path_Dirt_Joint"); string lp = Mats + "Greybox/GB_Landing_Dirt.mat"; var land = AssetDatabase.LoadAssetAtPath<Material>(lp);
        if (land == null) { land = new Material(joint); AssetDatabase.CreateAsset(land, lp); }
        land.shader = joint.shader; land.CopyPropertiesFromMaterial(joint); land.SetFloat("_EdgeSize", 1.6f); land.SetFloat("_FootAmount", 0f); land.SetFloat("_RutAmount", 0f); EditorUtility.SetDirty(land);
        for (int i = 0; i < 2; i++) Prim(PrimitiveType.Cylinder, i == 0 ? "Landing_South" : "Landing_North", W(0, padZ[i], Y - 0.01f), new Vector3(prx * 2f, 0.008f, prz * 2f), Quaternion.identity, land, false, root).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // ---- restyle the damaged bridge (colliders untouched) ----
        var br = day.Find("Damaged_Bridge"); string restyle = "bridge already restyled";
        if (br != null && br.Find("Restyle") == null)
        {
            var deco = new GameObject("Restyle").transform; deco.SetParent(br, false);
            var parts = new List<Transform>(); foreach (Transform c in br) if (c != deco) parts.Add(c);
            var postL = new List<Vector3>(); var postR = new Dictionary<int, Vector3>();
            foreach (var c in parts)
            {
                string n = c.name; var r = c.GetComponent<Renderer>(); if (r == null) continue;
                if (n.StartsWith("Plank_"))
                {
                    r.sharedMaterial = rng.NextDouble() < 0.45 ? wood : (rng.NextDouble() < 0.6 ? woodL : woodD);
                    c.localRotation *= Quaternion.Euler(0, R(-3.5f, 3.5f), R(-1.2f, 1.2f)); c.localScale = new Vector3(c.localScale.x * R(0.94f, 1.06f), c.localScale.y, c.localScale.z * R(0.88f, 1.02f)); c.localPosition += new Vector3(R(-0.09f, 0.09f), R(-0.01f, 0.015f), 0);
                    foreach (var sx in new[] { -1.55f, 1.55f }) Prim(PrimitiveType.Cylinder, "Peg", c.position + c.right * sx + Vector3.up * 0.1f, new Vector3(0.12f, 0.025f, 0.12f), Quaternion.identity, woodD, false, deco);
                }
                else if (n.StartsWith("Beam") || n.StartsWith("Pile")) r.sharedMaterial = woodD;
                else if (n.StartsWith("Broken_Plank")) r.sharedMaterial = wood;
                else if (n.StartsWith("Ramp")) r.sharedMaterial = wood;
                else if (n.StartsWith("Rail_Post"))
                {
                    r.enabled = false; var basePos = c.position - c.up * 0.7f; var top = c.position + c.up * 0.78f;
                    Beam("Log_Post", basePos, top, 0.28f, wood, deco); Prim(PrimitiveType.Cylinder, "Post_Cap", top, new Vector3(0.34f, 0.05f, 0.34f), c.rotation, woodD, false, deco);
                    int k = n[n.Length - 1] - '0'; if (n.Contains("_L")) postL.Add(top); else postR[k] = top;
                }
                else if (n.StartsWith("Rail_")) r.enabled = false;
                else if (n.StartsWith("Abutment"))
                {
                    r.enabled = false;
                    for (int i = 0; i < 11; i++)
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(rocks[rng.Next(5)], deco); go.name = "Abutment_Stone";
                        float s = R(0.55f, 0.95f); go.transform.position = c.position + new Vector3(-2.6f + i * 0.52f, -0.34f + R(-0.04f, 0.05f), R(-0.35f, 0.35f)); go.transform.rotation = Quaternion.Euler(0, R(0, 360), 0); go.transform.localScale = Vector3.one * s;
                        foreach (var col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                    }
                }
            }
            postL.Sort((a, b) => a.z.CompareTo(b.z));
            for (int i = 0; i + 1 < postL.Count; i++) { Rope("Rope_L_Top", postL[i] + Vector3.down * 0.12f, postL[i + 1] + Vector3.down * 0.12f, 0.2f, rope, deco); Rope("Rope_L_Low", postL[i] + Vector3.down * 0.62f, postL[i + 1] + Vector3.down * 0.62f, 0.14f, rope, deco); }
            if (postR.ContainsKey(0) && postR.ContainsKey(1)) { Rope("Rope_R_Top", postR[0] + Vector3.down * 0.12f, postR[1] + Vector3.down * 0.12f, 0.22f, rope, deco); Rope("Rope_R_Snapped", postR[1] + Vector3.down * 0.12f, new Vector3(postR[1].x + 0.7f, 0.14f, postR[1].z + 1.7f), 0.05f, rope, deco); }
            if (postR.ContainsKey(3) && postR.ContainsKey(4)) Rope("Rope_R_Far", postR[3] + Vector3.down * 0.14f, postR[4] + Vector3.down * 0.12f, 0.34f, rope, deco);
            foreach (var z in new[] { -4f, 4f }) { Beam("Pile_East", W(1.8f, z, -0.1f), W(1.8f, z, 0.35f), 0.46f, woodD, deco); Beam("Cross_Brace", W(-1.8f, z, 0.05f), W(1.8f, z, 0.3f), 0.18f, woodD, deco); }
            restyle = "bridge restyled";
        }

        // ---- entrances: posts with lanterns, guide fences, signs ----
        var lantern = P(FCP + "FCP_Lantern_Type1_Color1.prefab"); var sign = P(FCP + "FCP_CampSign_Type1_Color1.prefab");
        var fence = P("Assets/Gridness Studios/Lite Farm Pack/Prefabs/Fence_Middle.prefab"); var ent = new GameObject("Bridge_Entrances").transform; ent.SetParent(root, false);
        foreach (var s in new[] { -1f, 1f })
        {
            foreach (var sx in new[] { -2.9f, 2.9f })
            {
                Beam("Entrance_Post", W(sx, s * 13.6f, 0f), W(sx, s * 13.6f, 2.1f), 0.36f, wood, ent); Prim(PrimitiveType.Cylinder, "Entrance_Cap", W(sx, s * 13.6f, 2.12f), new Vector3(0.48f, 0.06f, 0.48f), Quaternion.identity, woodD, false, ent);
                Prim(PrimitiveType.Cylinder, "Entrance_Post_Collider", W(sx, s * 13.6f, 1f), new Vector3(0.36f, 1f, 0.36f), Quaternion.identity, wood, true, ent).GetComponent<Renderer>().enabled = false;
                Put(lantern, "Entrance_Lantern", sx, s * 13.6f, 0, 0.65f, true, false, 2.18f, ent);
                for (int k = 0; k < 3; k++) Put(fence, "Guide_Fence", sx * (1.25f + k * 0.58f), s * (13.6f + k * 0.12f), sx > 0 ? -8f * s : 8f * s, 1.8f, false, true, Y - 0.03f, ent);
            }
        }
        Put(sign, "Sign_South", -5.6f, -20.2f, 20, 1.8f, true, true, Y, ent); Put(sign, "Sign_North", 5.6f, 20.4f, 200, 1.8f, true, true, Y, ent);

        // ---- bridge-repair work spot on the south bank (interaction area stays open in the middle) ----
        var work = new GameObject("Repair_Spot").transform; work.SetParent(root, false);
        for (int i = 0; i < 9; i++) Prim(PrimitiveType.Cube, "Spare_Plank_" + i, W(-7.2f + R(-0.06f, 0.06f), -16.2f + (i % 3) * 0.52f, Y + 0.08f + (i / 3) * 0.15f), new Vector3(3.2f, 0.13f, 0.46f), Quaternion.Euler(0, R(-4f, 4f), 0), i % 2 == 0 ? woodL : wood, i < 3, work);
        foreach (var sx in new[] { -1f, 1f }) { var c0 = W(-6.2f + sx * 1.0f, -11.8f, 0); Beam("Sawhorse_LegA", c0 + new Vector3(-0.15f, Y, -0.45f), c0 + new Vector3(0, 0.8f, 0), 0.13f, woodD, work); Beam("Sawhorse_LegB", c0 + new Vector3(-0.15f, Y, 0.45f), c0 + new Vector3(0, 0.8f, 0), 0.13f, woodD, work); }
        Beam("Sawhorse_Beam", W(-7.4f, -11.8f, 0.8f), W(-5.0f, -11.8f, 0.8f), 0.17f, wood, work);
        Prim(PrimitiveType.Cube, "Plank_On_Sawhorse", W(-6.2f, -11.8f, 0.93f), new Vector3(3.0f, 0.11f, 0.42f), Quaternion.Euler(0, 9, 0), woodL, false, work);
        for (int i = 0; i < 5; i++) { float lx = 7.0f + (i % 3) * 0.55f + (i / 3) * 0.28f, ly = Y + 0.26f + (i / 3) * 0.45f; Beam("Timber_" + i, W(lx, -19.0f, ly), W(lx, -15.8f, ly), 0.52f, wood, work); Prim(PrimitiveType.Cylinder, "Timber_End_" + i, W(lx, -15.78f, ly), new Vector3(0.42f, 0.03f, 0.42f), Quaternion.Euler(90, 0, 0), woodL, false, work); }
        Prim(PrimitiveType.Cube, "Timber_Collider", W(7.7f, -17.4f, 0.4f), new Vector3(1.8f, 0.8f, 3.2f), Quaternion.identity, wood, true, work).GetComponent<Renderer>().enabled = false;
        for (int i = 0; i < 5; i++) for (int k = 0; k < 14; k++) { float a = k * Mathf.PI * 2f / 14f, a2 = (k + 1) * Mathf.PI * 2f / 14f, rad = 0.55f - i * 0.04f; Beam("Rope_Coil", W(-4.3f + Mathf.Cos(a) * rad, -14.2f + Mathf.Sin(a) * rad, Y + 0.06f + i * 0.085f), W(-4.3f + Mathf.Cos(a2) * rad, -14.2f + Mathf.Sin(a2) * rad, Y + 0.06f + i * 0.085f), 0.1f, rope, work); }
        var crate = Put(P(FCP + "FCP_WoodenCrate_Type1__Color1.prefab"), "Tool_Crate", 7.6f, -12.4f, -20, 1.4f, false, true, Y, work);
        Put(P(FCP + "FCP_Barrel_Type1_Color1.prefab"), "Nail_Barrel", 8.9f, -13.8f, 0, 1.1f, true, true, Y, work);
        var stump = Put(P(Dir + "Env_GP_SN_Stump_01.prefab"), "Chop_Stump", 4.4f, -20.2f, 0, 1.0f, true, true, Y, work);
        if (stump) Put(P(FCP + "FCP__WoodcuttingAxe_Type1_Color1.prefab"), "Axe", 4.4f, -20.2f, 55, 1.2f, false, false, B(stump).max.y - 0.05f, work);
        // resting spot on the north bank
        Put(P(FCP + "FCP_Bench_Type1_Color1.prefab"), "Rest_Bench", -6.6f, 17.4f, 35, 2.6f, false, true, Y);
        Put(P(FCP + "FCP_Backpack_Type1_Color1.prefab"), "Resting_Pack", -4.7f, 18.6f, 150, 0.9f, true, false, Y);
        Put(P(FCP + "FCP_BundleOfWood_Type1_Color1.prefab"), "Wood_Bundle_North", 7.2f, 13.2f, 70, 1.3f, false, true, Y);

        // ---- river banks: gravel, rocks, boulders, reeds, driftwood ----
        var bank = new GameObject("River_Banks").transform; bank.SetParent(root, false);
        var reed = P(Dir + "Env_Cover_Reed.prefab"); var tuft = P(Dir + "Env_Cover_GrassTuft.prefab"); var flowers = P(Dir + "Env_Cover_Flowers.prefab"); var lily = P(Dir + "Env_Cover_LilyPad.prefab"); var fern = P(Dir + "Env_Cover_Fern.prefab");
        int gi = 0;
        for (float x = -24f; x <= 24f; x += 1.7f)
            foreach (var s in new[] { -1f, 1f })
            {
                if (Mathf.Abs(x) < 2.6f) continue;
                float zz = StreamZ(x) + s * R(4.7f, 5.7f);
                var d = Prim(PrimitiveType.Cylinder, "Gravel_" + gi, W(x + R(-0.5f, 0.5f), zz, 0.012f + (gi % 5) * 0.002f), new Vector3(R(1.8f, 3.2f), 0.008f, R(1.2f, 2.2f)), Quaternion.Euler(0, R(-30, 30), 0), gi % 3 == 0 ? gravA : gravC, false, bank); d.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; gi++;
                if (rng.NextDouble() < 0.8) Put(rocks[rng.Next(5)], "Bank_Stone", x + R(-0.7f, 0.7f), StreamZ(x) + s * R(4.5f, 6.8f), R(0, 360), R(0.45f, 1.7f), false, false, 0.0f, bank, 0.12f);
                if (rng.NextDouble() < 0.5) Put(reed, "Bank_Reed", x + R(-0.6f, 0.6f), StreamZ(x) + s * R(4.3f, 5.2f), R(0, 360), R(1.0f, 2.2f), false, false, 0.0f, bank, 0.05f);
                float gz = StreamZ(x) + s * R(6.4f, 9.5f); if (Mathf.Abs(x) > 5f || Mathf.Abs(gz) < 8f) Put(rng.NextDouble() < 0.18 ? flowers : (rng.NextDouble() < 0.2 ? fern : tuft), "Bank_Plant", x + R(-0.7f, 0.7f), gz, R(0, 360), R(0.9f, 1.9f), false, false, 0.0f, bank, 0.04f);
            }
        foreach (var v in new[] { new Vector2(-19, 7.2f), new Vector2(-13.5f, -6.6f), new Vector2(-9.5f, 6.4f), new Vector2(11.5f, -7.4f), new Vector2(15, 5.4f), new Vector2(21, -6.8f) })
            Put(rocks[rng.Next(5)], "Boulder", v.x, StreamZ(v.x) + v.y, R(0, 360), R(2.4f, 3.8f), false, true, 0.0f, bank, 0.35f);
        foreach (var v in new[] { new Vector2(-16, -2.6f), new Vector2(-10.5f, 1.9f), new Vector2(-6.2f, -1.4f), new Vector2(6.8f, 2.4f), new Vector2(9.6f, -1.8f), new Vector2(17.5f, 1.2f), new Vector2(-21, 1.0f) })
            Put(rocks[rng.Next(5)], "River_Rock", v.x, StreamZ(v.x) + v.y, R(0, 360), R(0.8f, 1.8f), false, true, 0.0f, bank, 0.25f);
        for (int i = 0; i < 14; i++) { float x = R(6f, 22f) * (i % 2 == 0 ? -1 : 1); Put(lily, "Lily_" + i, x, StreamZ(x) + R(-2.8f, 2.8f), R(0, 360), R(0.8f, 1.5f), false, false, 0.115f, bank); }
        Beam("Driftwood", W(11.4f, StreamZ(11.4f) + 4.2f, 0.5f), W(15.8f, StreamZ(15.8f) - 1.2f, 0.16f), 0.55f, woodD, bank); Beam("Driftwood_Branch", W(13.4f, StreamZ(13.4f) + 1.6f, 0.4f), W(14.9f, StreamZ(14.9f) + 2.6f, 1.1f), 0.22f, woodD, bank);

        // ---- framing trees and soft grass around the landings ----
        var frame = new GameObject("Framing_Trees").transform; frame.SetParent(root, false);
        var trees = new[] { P(Dir + "Env_GP_SN_Tree_01.prefab"), P(Dir + "Env_GP_SN_Tree_03.prefab"), P(Dir + "Env_GP_BV_T2_04.prefab"), P(Dir + "Env_GP_BV_T4_03.prefab") };
        int ti = 0;
        foreach (var v in new[] { new Vector2(-15.5f, -20f), new Vector2(15.8f, -22f), new Vector2(-16.5f, 12.5f), new Vector2(16f, 14f), new Vector2(-12.5f, 25f), new Vector2(12f, -27f), new Vector2(19f, -10.5f), new Vector2(-20f, -10f) })
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(trees[ti % trees.Length], frame); go.name = "Frame_Tree_" + ti++;
            go.transform.position = W(v.x, v.y, Ground(v.x, v.y)); go.transform.rotation = Quaternion.Euler(0, R(0, 360), 0); go.transform.localScale = Vector3.one * R(1.15f, 1.45f);
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false; var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.4f; cap.height = 3f; cap.center = new Vector3(0, 1.5f, 0);
        }
        for (int i = 0; i < 120; i++)
        {
            float pz = padZ[i % 2], a = R(0, 6.283f), d = R(1.0f, 1.28f); float x = Mathf.Cos(a) * prx * d, z = pz + Mathf.Sin(a) * prz * d; if (Mathf.Abs(x) < 3.4f || Mathf.Abs(z) < 8.8f) continue;
            Put(i % 7 == 0 ? flowers : tuft, "Rim_Grass", x, z, R(0, 360), R(0.8f, 1.6f), false, false, 0.0f, frame, 0.04f);
        }
        for (int i = 0; i < 36; i++) { float pz = padZ[i % 2]; Put(rocks[rng.Next(5)], "Pebble", R(-9f, 9f), pz + R(-6f, 6f), R(0, 360), R(0.14f, 0.34f), false, false, Y, frame, 0.04f); }

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "day3 built; " + restyle + "; cleared=" + cleared + " objects=" + root.GetComponentsInChildren<Transform>().Length;
    }
}
#endif
