#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// TEMPORARY editor-only tool (Stage 5): world-level dressing (forest zones, blocked shortcuts, rocks, village details).
public static partial class GreyboxBuilder
{
    static bool stage5;

    [MenuItem("Tools/Greybox/Build Stage 3+4+5 (World Dressing)")]
    public static string BuildStage5() { stage5 = true; try { return BuildStage4(); } finally { stage5 = false; } }

    static bool FreeNoWater(float x, float z, float r, float pathMargin)
    {
        if (DistToPath(x, z) < pathMargin) return false;
        foreach (var o in Occupied) if (Vector2.Distance(new Vector2(x, z), new Vector2(o.x, o.y)) < o.z + r) return false;
        return true;
    }

    static void FillerTrees(Transform parent, string name, float x0, float x1, float z0, float z1, int count, Material canopy, float sMin, float sMax)
    {
        var root = Group(name, parent).transform;
        var wood = M("Wood", 0.42f, 0.28f, 0.14f);
        int placed = 0;
        for (int a = 0; a < count * 14 && placed < count; a++)
        {
            float x = Mathf.Lerp(x0, x1, (float)rng.NextDouble()), z = Mathf.Lerp(z0, z1, (float)rng.NextDouble());
            if (Mathf.Abs(x) > 188f || Mathf.Abs(z) > 188f) continue;
            float s = sMin + (float)rng.NextDouble() * (sMax - sMin);
            if (!IsFree(x, z, 2.2f * s)) continue;
            if (DistToPath(x, z) < 3.2f) continue;
            float y = HeightAt(x, z);
            Prim(PrimitiveType.Cylinder, "Trunk_" + placed, root, new Vector3(x, y + 1.1f * s, z), new Vector3(0.6f * s, 1.1f * s, 0.6f * s), wood);
            Prim(PrimitiveType.Sphere, "Canopy_" + placed, root, new Vector3(x, y + 3.8f * s, z), new Vector3(4.4f * s, 4.6f * s, 4.4f * s), canopy);
            Occupy(x, z, 1.8f * s);
            placed++;
        }
    }

    static void Blocked(Transform parent, string name, float[] stub, float bx, float bz, float yaw, Material path, Material red, Material wood)
    {
        Path(name + "_StubTrail", parent, path, 2f, 1.6f, stub);
        var r = Group(name + "_Barrier_Red", parent).transform;
        r.position = new Vector3(bx, HeightAt(bx, bz), bz); r.rotation = Quaternion.Euler(0, yaw, 0);
        L(r, PrimitiveType.Cube, "Barrier_Slats", 0, 0.9f, 0, 7f, 1.2f, 0.3f, red);
        L(r, PrimitiveType.Cube, "Barrier_Slats_Top", 0, 1.8f, 0, 7f, 0.3f, 0.3f, red);
        LC(r, "Post_L", -3.6f, 1f, 0, 0.35f, 2f, wood); LC(r, "Post_R", 3.6f, 1f, 0, 0.35f, 2f, wood);
        Occupy(bx, bz, 5f);
    }

    static void BuildWorld()
    {
        var wood = M("Wood", 0.42f, 0.28f, 0.14f); var stone = M("Stone", 0.6f, 0.6f, 0.6f); var stoneD = M("StoneDark", 0.40f, 0.40f, 0.42f);
        var red = M("Blocked_Red", 0.85f, 0.15f, 0.15f); var path = M("Path_Dirt", 0.55f, 0.38f, 0.22f);
        var soil = M("Soil", 0.40f, 0.28f, 0.18f); var crop = M("Crop", 0.35f, 0.70f, 0.20f);
        var glow = M("WindowGlow", 1f, 0.9f, 0.5f);
        var c1 = M("Tree_Ch1", 0.18f, 0.50f, 0.20f); var c2 = M("Tree_Ch2_Dense", 0.09f, 0.30f, 0.15f);
        var c3 = M("Tree_Ch3", 0.30f, 0.58f, 0.24f); var c4 = M("Tree_Ch4", 0.28f, 0.60f, 0.30f);
        var cIn = M("Tree_InnerForest", 0.07f, 0.24f, 0.12f);
        var env = GameObject.Find("Environment").transform;
        var veg = Group("Vegetation", env).transform;
        var rocksG = GameObject.Find("Environment/Rocks").transform;
        var navBlocked = Group("BlockedAreas", GameObject.Find("Navigation").transform).transform;
        rng = new System.Random(555);

        // reserve day clearings and gates so filler never lands there
        for (int i = 0; i < 20; i++) Occupy(Days[i].x, Days[i].z, 16f);
        Occupy(-127, 95, 7f); Occupy(110, 112, 7f); Occupy(140, -118, 7f);

        // 1) blocked shortcuts (red) leading off the main trail
        Blocked(navBlocked, "Blocked_D04_East", new[] { -128f, 12, -110, 18, -99, 22 }, -96, 23, 70, path, red, wood);
        Blocked(navBlocked, "Blocked_D08_South", new[] { 22f, 128, 25, 118, 27, 110 }, 27, 107, 10, path, red, wood);
        Blocked(navBlocked, "Blocked_D12_West", new[] { 140f, -4, 128, -6, 120, -8 }, 117, -8.5f, 95, path, red, wood);
        Blocked(navBlocked, "Blocked_D16_North", new[] { 82f, -148, 84, -136, 85, -127 }, 85, -124, 92, path, red, wood);
        Blocked(navBlocked, "Blocked_D19_West", new[] { -34f, -116, -48, -120, -60, -124 }, -63, -124.5f, 75, path, red, wood);
        Blocked(navBlocked, "Blocked_D01_East", new[] { -148f, -141, -137, -143, -128, -145 }, -125, -145.5f, 100, path, red, wood);

        // 2) boulder flanks funnelling the player through each chapter gate
        cur = rocksG; cx = 0; cz = 0;
        var gates = new[] { (x: -127f, z: 95f, hx: 12f, hz: 18f), (x: 110f, z: 112f, hx: 23f, hz: -15f), (x: 140f, z: -118f, hx: -13f, hz: -23f) };
        int gi = 0;
        foreach (var g in gates)
        {
            var h = new Vector2(g.hx, g.hz).normalized; var n = new Vector2(h.y, -h.x);
            foreach (var side in new[] { -1f, 1f })
                for (int k = 0; k < 3; k++)
                    RockCluster("Gate" + gi + "_Flank_" + (side < 0 ? "L" : "R") + k, g.x + n.x * side * (9f + k * 6f), g.z + n.y * side * (9f + k * 6f), 4, 3.2f, k % 2 == 0 ? stone : stoneD);
            gi++;
        }

        // 3) riverbank rocks along streams and the river
        var bank = Group("Bank_Rocks", rocksG).transform;
        int bn = 0;
        foreach (var s in WaterSegs)
        {
            var d = s.b - s.a; float len = d.magnitude; var dir = d / len; var nrm = new Vector2(dir.y, -dir.x);
            for (float t = 4f; t < len; t += 9f)
                foreach (var side in new[] { -1f, 1f })
                {
                    if (rng.NextDouble() < 0.35) continue;
                    var p = s.a + dir * t + nrm * side * (s.w * 0.5f + 0.4f);
                    if (!FreeNoWater(p.x, p.y, 1.3f, 3.5f)) continue;
                    float sc = 1.2f + (float)rng.NextDouble() * 1.6f;
                    var go = Prim(bn % 2 == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube, "BankRock_" + bn++, bank, new Vector3(p.x, 0.2f + sc * 0.25f, p.y), new Vector3(sc * 1.3f, sc * 0.7f, sc), stone);
                    go.transform.rotation = Quaternion.Euler(0, (float)(rng.NextDouble() * 180), 0);
                    Occupy(p.x, p.y, sc * 0.7f);
                }
        }

        // 4) Chapter 3 farm fields (extra farmland between trail and river)
        var ch3 = GameObject.Find("Chapter_03_VillageTrail").transform;
        var fields = Group("Extra_Farm_Fields", ch3).transform;
        var fpos = new[] { new Vector2(157, 118), new Vector2(120, 66), new Vector2(125, -85), new Vector2(150, 40) };
        int fi = 0;
        foreach (var fp in fpos)
        {
            if (!FreeNoWater(fp.x, fp.y, 10f, 9f)) { Warn.Append("field skipped " + fp + "; "); continue; }
            Prim(PrimitiveType.Cube, "Field_Soil_" + fi, fields, new Vector3(fp.x, 0.07f, fp.y), new Vector3(14, 0.1f, 18), soil);
            for (int k = 0; k < 4; k++) Prim(PrimitiveType.Cube, "Crop_Row_" + fi + "_" + k, fields, new Vector3(fp.x - 4.5f + k * 3f, 0.4f, fp.y), new Vector3(0.9f, 0.6f, 16f), crop);
            Occupy(fp.x, fp.y, 11f); fi++;
        }

        // 5) residential road details (Chapter 4): lamps and houses along Day 19 -> Day 20 road
        var ch4 = GameObject.Find("Chapter_04_AlmostHome").transform;
        var det = Group("Residential_Road_Details", ch4).transform;
        cur = det; cx = 0; cz = 0;
        var rp = new[] { new Vector2(-25, -145), new Vector2(-30, -125), new Vector2(-40, -105), new Vector2(-45, -85) };
        int hn = 0, ln = 0;
        for (int sgm = 0; sgm < rp.Length - 1; sgm++)
        {
            var d = rp[sgm + 1] - rp[sgm]; float len = d.magnitude; var dir = d / len; var nrm = new Vector2(dir.y, -dir.x);
            for (float t = 4f; t < len - 2f; t += 11f)
                foreach (var side in new[] { -1f, 1f })
                {
                    var lp = rp[sgm] + dir * t + nrm * side * 5.2f;
                    if (FreeNoWater(lp.x, lp.y, 0.6f, 2.8f))
                    {
                        Prim(PrimitiveType.Cylinder, "Lamp_Post_" + ln, det, new Vector3(lp.x, 2f, lp.y), new Vector3(0.22f, 2f, 0.22f), stoneD);
                        Prim(PrimitiveType.Sphere, "Lamp_Light_" + ln, det, new Vector3(lp.x, 4.2f, lp.y), Vector3.one * 0.7f, glow);
                        Occupy(lp.x, lp.y, 0.6f); ln++;
                    }
                }
        }
        foreach (var tt in new[] { 0.18f, 0.5f, 0.78f })
        {
            int seg = tt < 0.33f ? 0 : (tt < 0.66f ? 1 : 2);
            var d = rp[seg + 1] - rp[seg]; var dir = d.normalized; var nrm = new Vector2(dir.y, -dir.x);
            float t = (tt * 3f - seg) * d.magnitude; if (tt > 0.7f) t = d.magnitude * 0.45f;
            foreach (var side in new[] { -1f, 1f })
            {
                var hp = rp[seg] + dir * t + nrm * side * 15f;
                if (!FreeNoWater(hp.x, hp.y, 6f, 7f)) continue;
                var toRoad = -nrm * side;
                float yaw = Mathf.Atan2(-toRoad.x, -toRoad.y) * Mathf.Rad2Deg;
                cur = det; cx = 0; cz = 0;
                House("Residential_House_" + hn++, hp.x, hp.y, 7f, 6f, 3.8f, yaw, true);
            }
        }

        // 6) forest fill per zone (density gives each chapter its character)
        FillerTrees(veg, "Forest_Ch1_Campsite", -200, -70, -200, 95, 230, c1, 0.9f, 1.5f);
        FillerTrees(veg, "Forest_Ch2_HiddenDense", -200, 110, 95, 200, 330, c2, 1.0f, 1.7f);
        FillerTrees(veg, "Forest_Ch3_Village", 110, 168, -105, 200, 70, c3, 0.9f, 1.3f);
        FillerTrees(veg, "Forest_Ch4_Countryside", -70, 200, -200, -105, 150, c4, 0.9f, 1.3f);
        FillerTrees(veg, "Forest_Ch4_Residential", -70, 60, -105, -45, 40, c4, 0.9f, 1.2f);
        FillerTrees(veg, "Forest_InnerDense", -70, 110, -45, 95, 320, cIn, 1.1f, 1.9f);
        FillerTrees(veg, "Forest_InnerSouthEast", 60, 110, -105, -45, 60, cIn, 1.1f, 1.9f);
    }
}
#endif
