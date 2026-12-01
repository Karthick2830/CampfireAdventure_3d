#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// TEMPORARY editor-only tool (Stage 4): builds the 20 episode locations from primitives.
public static partial class GreyboxBuilder
{
    static bool stage4;
    static Transform[] DG;
    static float waterTop = 0.1f;
    static readonly List<(Vector2 a, Vector2 b, float w)> PathSegs = new List<(Vector2, Vector2, float)>();
    static readonly List<(Vector2 a, Vector2 b, float w)> WaterSegs = new List<(Vector2, Vector2, float)>();
    static readonly List<Vector3> Occupied = new List<Vector3>();
    static readonly System.Text.StringBuilder Warn = new System.Text.StringBuilder();
    static Transform cur;
    static float cx, cz;
    static bool allowOverlap;
    static System.Random rng = new System.Random(1);

    [MenuItem("Tools/Greybox/Build Stage 3+4 (Locations)")]
    public static string BuildStage4() { stage4 = true; try { return BuildStage3(); } finally { stage4 = false; } }

    // ---------- geometry queries ----------
    static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
        return Vector2.Distance(p, a + ab * t);
    }
    static float DistToPath(float x, float z)
    {
        float best = 999f; var p = new Vector2(x, z);
        foreach (var s in PathSegs) { float d = DistSeg(p, s.a, s.b) - s.w * 0.5f; if (d < best) best = d; }
        return best;
    }
    static float DistToWater(float x, float z)
    {
        float best = 999f; var p = new Vector2(x, z);
        foreach (var s in WaterSegs) { float d = DistSeg(p, s.a, s.b) - s.w * 0.5f; if (d < best) best = d; }
        return best;
    }
    static bool IsFree(float x, float z, float r)
    {
        if (DistToPath(x, z) < r) return false;
        if (DistToWater(x, z) < r) return false;
        foreach (var o in Occupied) if (Vector2.Distance(new Vector2(x, z), new Vector2(o.x, o.y)) < o.z + r) return false;
        return true;
    }
    static void Occupy(float x, float z, float r) { Occupied.Add(new Vector3(x, z, r)); }
    static void Check(string n, float x, float z, float r)
    {
        if (allowOverlap) return;
        if (DistToPath(x, z) < r * 0.8f) Warn.Append(n + " near path; ");
        if (DistToWater(x, z) < r * 0.8f) Warn.Append(n + " in water; ");
    }

    // ---------- placement helpers (offsets are relative to the current day centre) ----------
    static Vector3 W(float ox, float oz) { float x = cx + ox, z = cz + oz; return new Vector3(x, HeightAt(x, z), z); }

    static GameObject Box(string n, float ox, float oz, float w, float h, float d, Material m, float yaw = 0, float lift = 0, bool occ = true)
    {
        var p = W(ox, oz);
        var go = Prim(PrimitiveType.Cube, n, cur, new Vector3(p.x, p.y + lift + h / 2f, p.z), new Vector3(w, h, d), m);
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        if (occ) { float r = Mathf.Max(w, d) * 0.5f; Check(n, p.x, p.z, r); Occupy(p.x, p.z, r); }
        return go;
    }
    static GameObject Cyl(string n, float ox, float oz, float dia, float h, Material m, float lift = 0, bool occ = true)
    {
        var p = W(ox, oz);
        var go = Prim(PrimitiveType.Cylinder, n, cur, new Vector3(p.x, p.y + lift + h / 2f, p.z), new Vector3(dia, h / 2f, dia), m);
        if (occ) { Check(n, p.x, p.z, dia * 0.5f); Occupy(p.x, p.z, dia * 0.5f); }
        return go;
    }
    static GameObject Log(string n, float ox, float oz, float dia, float len, float yaw, Material m, float lift = 0)
    {
        var p = W(ox, oz);
        var go = Prim(PrimitiveType.Cylinder, n, cur, new Vector3(p.x, p.y + lift + dia / 2f, p.z), new Vector3(dia, len / 2f, dia), m);
        go.transform.rotation = Quaternion.Euler(90, yaw, 0);
        Check(n, p.x, p.z, len * 0.3f); Occupy(p.x, p.z, len * 0.4f);
        return go;
    }
    static GameObject Sph(string n, float ox, float oz, float dx, float dy, float dz, Material m, float lift = 0, bool occ = false)
    {
        var p = W(ox, oz);
        var go = Prim(PrimitiveType.Sphere, n, cur, new Vector3(p.x, p.y + lift + dy / 2f, p.z), new Vector3(dx, dy, dz), m);
        if (occ) { Check(n, p.x, p.z, dx * 0.5f); Occupy(p.x, p.z, dx * 0.5f); }
        return go;
    }
    static Transform Root(string n, float ox, float oz, float yaw, float occRadius = 0f)
    {
        var g = Group(n, cur);
        var p = W(ox, oz);
        g.transform.position = p; g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        if (occRadius > 0) { Check(n, p.x, p.z, occRadius); Occupy(p.x, p.z, occRadius); }
        return g.transform;
    }
    static GameObject L(Transform par, PrimitiveType t, string n, float lx, float ly, float lz, float sx, float sy, float sz, Material m, float rx = 0, float ry = 0, float rz = 0)
    {
        var g = Prim(t, n, par, new Vector3(lx, ly, lz), new Vector3(sx, sy, sz), m, true);
        g.transform.localRotation = Quaternion.Euler(rx, ry, rz);
        return g;
    }
    static GameObject LC(Transform par, string n, float lx, float ly, float lz, float dia, float h, Material m, float rx = 0, float ry = 0, float rz = 0)
    {
        return L(par, PrimitiveType.Cylinder, n, lx, ly, lz, dia, h / 2f, dia, m, rx, ry, rz);
    }

    // gable roof over a w x d footprint starting at height baseY, rising 'h'
    static void Gable(Transform par, float w, float d, float baseY, float h, Material m, float thick = 0.25f)
    {
        float ang = Mathf.Atan2(h, w / 2f);
        float len = Mathf.Sqrt((w / 2f) * (w / 2f) + h * h) + 0.5f;
        float deg = ang * Mathf.Rad2Deg;
        L(par, PrimitiveType.Cube, "Roof_L", -w / 4f, baseY + h / 2f, 0, len, thick, d + 0.8f, m, 0, 0, deg);
        L(par, PrimitiveType.Cube, "Roof_R", w / 4f, baseY + h / 2f, 0, len, thick, d + 0.8f, m, 0, 0, -deg);
    }

    static Transform House(string n, float ox, float oz, float w, float d, float h, float yaw, bool windowsGlow = false)
    {
        var wall = M("Wall", 0.88f, 0.82f, 0.68f); var roof = M("Roof", 0.50f, 0.25f, 0.18f);
        var door = M("WoodDark", 0.30f, 0.19f, 0.10f); var glass = windowsGlow ? M("WindowGlow", 1f, 0.9f, 0.5f) : M("WindowBlue", 0.6f, 0.8f, 0.95f);
        var stone = M("Stone", 0.6f, 0.6f, 0.6f);
        var r = Root(n, ox, oz, yaw, Mathf.Max(w, d) * 0.55f);
        L(r, PrimitiveType.Cube, "Walls", 0, h / 2f, 0, w, h, d, wall);
        Gable(r, w, d, h, w * 0.32f, roof);
        L(r, PrimitiveType.Cube, "Door", 0, 1.1f, -d / 2f - 0.05f, 1.3f, 2.2f, 0.15f, door);
        L(r, PrimitiveType.Cube, "Window_L", -w * 0.3f, h * 0.6f, -d / 2f - 0.05f, 1.3f, 1.1f, 0.12f, glass);
        L(r, PrimitiveType.Cube, "Window_R", w * 0.3f, h * 0.6f, -d / 2f - 0.05f, 1.3f, 1.1f, 0.12f, glass);
        L(r, PrimitiveType.Cube, "Chimney", w * 0.3f, h + w * 0.25f, d * 0.2f, 0.9f, 2.2f, 0.9f, stone);
        return r;
    }

    static Transform Tent(string n, float ox, float oz, float yaw, float w, float d, float h, Material m, float tilt = 0)
    {
        var r = Root(n, ox, oz, yaw, Mathf.Max(w, d) * 0.55f);
        Gable(r, w, d, 0f, h, m, 0.12f);
        L(r, PrimitiveType.Cube, "Entrance_Flap", 0, h * 0.35f, -d / 2f - 0.05f, w * 0.35f, h * 0.7f, 0.1f, M("WoodDark", 0.30f, 0.19f, 0.10f));
        r.rotation = Quaternion.Euler(tilt, yaw, tilt * 0.5f);
        return r;
    }

    static Transform Vehicle(string n, float ox, float oz, float yaw, Material body, bool broken)
    {
        var black = M("Black", 0.12f, 0.12f, 0.12f); var glass = M("WindowBlue", 0.6f, 0.8f, 0.95f);
        var r = Root(n, ox, oz, yaw, 3.2f);
        L(r, PrimitiveType.Cube, "Body", 0, 1.1f, 0, 5f, 1.2f, 2.4f, body);
        L(r, PrimitiveType.Cube, "Cabin", -0.4f, 2.1f, 0, 2.6f, 1.0f, 2.2f, body);
        L(r, PrimitiveType.Cube, "Windows", -0.4f, 2.15f, 0, 2.62f, 0.55f, 2.25f, glass);
        for (int i = 0; i < 4; i++)
        {
            float x = i < 2 ? 1.7f : -1.7f, z = (i % 2 == 0) ? 1.25f : -1.25f;
            if (broken && i == 3) { L(r, PrimitiveType.Cylinder, "Wheel_Detached", -3.8f, 0.2f, -2.6f, 1f, 0.2f, 1f, black, 0, 0, 0); continue; }
            L(r, PrimitiveType.Cylinder, "Wheel_" + i, x, 0.5f, z, 1f, 0.2f, 1f, black, 90, 0, 0);
        }
        if (broken)
        {
            L(r, PrimitiveType.Cube, "Hood_Open", 2.1f, 2.0f, 0, 1.8f, 0.12f, 2.2f, body, 0, 0, 65f);
            L(r, PrimitiveType.Cube, "Vehicle_Interactable_Marker", 1.4f, 1.1f + 0.6f + 0.35f, 0, 0.5f, 0.5f, 0.5f, M("Landmark_Yellow", 1f, 0.85f, 0.15f));
            r.rotation = Quaternion.Euler(0, yaw, 3f);
        }
        return r;
    }

    static Transform Stall(string n, float ox, float oz, float yaw, Material canopy)
    {
        var wood = M("Wood", 0.42f, 0.28f, 0.14f); var crate = M("WoodDark", 0.30f, 0.19f, 0.10f);
        var r = Root(n, ox, oz, yaw, 2.0f);
        L(r, PrimitiveType.Cube, "Table", 0, 0.45f, 0, 2.6f, 0.9f, 1.2f, wood);
        foreach (var sx in new[] { -1.3f, 1.3f }) foreach (var sz in new[] { -0.9f, 0.9f })
            LC(r, "Post", sx, 1.35f, sz, 0.18f, 2.7f, wood);
        L(r, PrimitiveType.Cube, "Canopy", 0, 2.75f, 0, 3.2f, 0.12f, 2.4f, canopy);
        L(r, PrimitiveType.Cube, "Goods_A", -0.6f, 1.1f, 0, 0.6f, 0.5f, 0.6f, crate);
        L(r, PrimitiveType.Sphere, "Goods_B", 0.5f, 1.05f, 0, 0.5f, 0.5f, 0.5f, M("Orange", 0.95f, 0.55f, 0.15f));
        return r;
    }

    static void Signpost(string n, float ox, float oz, float yaw)
    {
        var wood = M("Wood", 0.42f, 0.28f, 0.14f); var yel = M("Landmark_Yellow", 1f, 0.85f, 0.15f);
        var r = Root(n, ox, oz, yaw, 0.8f);
        LC(r, "Post", 0, 1.6f, 0, 0.25f, 3.2f, wood);
        L(r, PrimitiveType.Cube, "Arrow_A", 0.8f, 2.7f, -0.2f, 1.8f, 0.4f, 0.1f, yel);
        L(r, PrimitiveType.Cube, "Arrow_B", -0.7f, 2.1f, -0.2f, 1.6f, 0.4f, 0.1f, wood, 0, 0, 0);
    }

    static void Fence(string n, float x0, float z0, float x1, float z1)
    {
        var wood = M("Wood", 0.42f, 0.28f, 0.14f);
        var root = Group(n, cur).transform;
        var a = W(x0, z0); var b = W(x1, z1);
        float len = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        int posts = Mathf.Max(2, Mathf.CeilToInt(len / 2.5f) + 1);
        for (int i = 0; i < posts; i++)
        {
            float t = i / (float)(posts - 1);
            float x = Mathf.Lerp(a.x, b.x, t), z = Mathf.Lerp(a.z, b.z, t);
            Prim(PrimitiveType.Cube, "Post_" + i, root, new Vector3(x, HeightAt(x, z) + 0.6f, z), new Vector3(0.22f, 1.2f, 0.22f), wood);
        }
        var dir = new Vector3(b.x - a.x, 0, b.z - a.z);
        foreach (var yy in new[] { 0.45f, 0.95f })
        {
            var mid = (a + b) * 0.5f; mid.y = HeightAt(mid.x, mid.z) + yy;
            var rail = Prim(PrimitiveType.Cube, "Rail", root, mid, new Vector3(0.1f, 0.12f, dir.magnitude), wood);
            rail.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }
    }

    // steps from ground up to 'rise' total; direction = yaw (0 => +Z)
    static void Stairs(string n, float ox, float oz, float yaw, int steps, float run, float rise, float width, Material m, float topOverride = -1f)
    {
        var root = Group(n, cur).transform;
        var start = W(ox, oz);
        var dir = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad));
        for (int i = 0; i < steps; i++)
        {
            var p = start + dir * (run * (i + 0.5f));
            float g = HeightAt(p.x, p.z);
            float top = start.y + rise * (i + 1);
            float h = Mathf.Max(0.1f, top - g);
            var s = Prim(PrimitiveType.Cube, "Step_" + i.ToString("00"), root, new Vector3(p.x, g + h / 2f, p.z), new Vector3(width, h, run), m);
            s.transform.rotation = Quaternion.Euler(0, yaw, 0);
        }
    }

    static void RockCluster(string n, float ox, float oz, int count, float size, Material m)
    {
        var g = Root(n, ox, oz, 0, size * 1.4f);
        for (int i = 0; i < count; i++)
        {
            float a = (float)(rng.NextDouble() * 6.28), d = (float)(rng.NextDouble() * size);
            float s = size * (0.45f + (float)rng.NextDouble() * 0.6f);
            var r = L(g, (i % 2 == 0) ? PrimitiveType.Sphere : PrimitiveType.Cube, "Rock_" + i, Mathf.Cos(a) * d, s * 0.35f, Mathf.Sin(a) * d, s, s * 0.7f, s * 0.9f, m, 0, (float)(rng.NextDouble() * 90), 0);
        }
    }

    // ---------- scatter: trees / bushes / rocks ----------
    static void ScatterTrees(string n, int count, float r0, float r1, Material canopy, float sMin = 0.9f, float sMax = 1.5f)
    {
        var root = Group(n, cur).transform;
        var wood = M("Wood", 0.42f, 0.28f, 0.14f);
        int placed = 0;
        for (int a = 0; a < count * 12 && placed < count; a++)
        {
            float ang = (float)(rng.NextDouble() * 6.2832), rad = r0 + (float)rng.NextDouble() * (r1 - r0);
            float x = cx + Mathf.Cos(ang) * rad, z = cz + Mathf.Sin(ang) * rad;
            float s = sMin + (float)rng.NextDouble() * (sMax - sMin);
            if (!IsFree(x, z, 1.8f * s)) continue;
            float y = HeightAt(x, z);
            Prim(PrimitiveType.Cylinder, "Trunk_" + placed, root, new Vector3(x, y + 1.1f * s, z), new Vector3(0.6f * s, 1.1f * s, 0.6f * s), wood);
            Prim(PrimitiveType.Sphere, "Canopy_" + placed, root, new Vector3(x, y + 3.6f * s, z), new Vector3(4.2f * s, 3.8f * s, 4.2f * s), canopy);
            Prim(PrimitiveType.Sphere, "CanopyTop_" + placed, root, new Vector3(x, y + 5.4f * s, z), new Vector3(2.8f * s, 2.6f * s, 2.8f * s), canopy);
            Occupy(x, z, 1.5f * s);
            placed++;
        }
    }
    static void ScatterBushes(string n, int count, float r0, float r1, Material m)
    {
        var root = Group(n, cur).transform;
        int placed = 0;
        for (int a = 0; a < count * 10 && placed < count; a++)
        {
            float ang = (float)(rng.NextDouble() * 6.2832), rad = r0 + (float)rng.NextDouble() * (r1 - r0);
            float x = cx + Mathf.Cos(ang) * rad, z = cz + Mathf.Sin(ang) * rad;
            float s = 1.3f + (float)rng.NextDouble() * 1.3f;
            if (!IsFree(x, z, s * 0.7f)) continue;
            Prim(PrimitiveType.Sphere, "Bush_" + placed, root, new Vector3(x, HeightAt(x, z) + s * 0.3f, z), new Vector3(s * 1.4f, s * 0.9f, s * 1.4f), m);
            Occupy(x, z, s * 0.6f);
            placed++;
        }
    }
    static void ScatterRocks(string n, int count, float r0, float r1, Material m)
    {
        var root = Group(n, cur).transform;
        int placed = 0;
        for (int a = 0; a < count * 10 && placed < count; a++)
        {
            float ang = (float)(rng.NextDouble() * 6.2832), rad = r0 + (float)rng.NextDouble() * (r1 - r0);
            float x = cx + Mathf.Cos(ang) * rad, z = cz + Mathf.Sin(ang) * rad;
            float s = 0.8f + (float)rng.NextDouble() * 1.6f;
            if (!IsFree(x, z, s * 0.8f)) continue;
            var g = Prim(placed % 2 == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube, "Rock_" + placed, root, new Vector3(x, HeightAt(x, z) + s * 0.3f, z), new Vector3(s * 1.3f, s * 0.7f, s), m);
            g.transform.rotation = Quaternion.Euler(0, (float)(rng.NextDouble() * 180), 0);
            Occupy(x, z, s * 0.7f);
            placed++;
        }
    }

    // ---------- the 20 locations ----------
    static void BuildLocations()
    {
        var wood = M("Wood", 0.42f, 0.28f, 0.14f); var woodD = M("WoodDark", 0.30f, 0.19f, 0.10f);
        var stone = M("Stone", 0.6f, 0.6f, 0.6f); var stoneD = M("StoneDark", 0.40f, 0.40f, 0.42f);
        var yel = M("Landmark_Yellow", 1f, 0.85f, 0.15f); var red = M("Blocked_Red", 0.85f, 0.15f, 0.15f);
        var water = M("Water", 0.20f, 0.45f, 0.85f); var black = M("Black", 0.12f, 0.12f, 0.12f);
        var cloth = M("Cloth", 0.95f, 0.45f, 0.35f); var tentM = M("Tent", 0.90f, 0.55f, 0.20f);
        var tentOld = M("TentFaded", 0.55f, 0.60f, 0.45f);
        var vehicle = M("Vehicle_Body", 0.35f, 0.50f, 0.70f); var vehicleOk = M("Vehicle_Repaired", 0.30f, 0.70f, 0.50f);
        var bush = M("Bush", 0.10f, 0.40f, 0.15f);
        var cn = new[] { M("Tree_Ch1", 0.18f, 0.50f, 0.20f), M("Tree_Ch2_Dense", 0.09f, 0.30f, 0.15f), M("Tree_Ch3", 0.30f, 0.58f, 0.24f), M("Tree_Ch4", 0.28f, 0.60f, 0.30f) };
        var soil = M("Soil", 0.40f, 0.28f, 0.18f); var crop = M("Crop", 0.35f, 0.70f, 0.20f);
        var tan = M("Tan", 0.80f, 0.72f, 0.55f); var pave = M("Pavement", 0.70f, 0.66f, 0.58f);
        var asphalt = M("Asphalt", 0.38f, 0.38f, 0.40f); var rail = M("Rail", 0.30f, 0.30f, 0.34f);
        var orange = M("Orange", 0.95f, 0.55f, 0.15f); var glass = M("WindowBlue", 0.6f, 0.8f, 0.95f);
        var path = M("Path_Dirt", 0.55f, 0.38f, 0.22f); var roadM = M("Road", 0.60f, 0.50f, 0.38f);
        var gardenG = M("Garden", 0.45f, 0.75f, 0.35f); var wall = M("Wall", 0.88f, 0.82f, 0.68f);
        var dogArea = M("Clearing_Dog", 0.55f, 0.80f, 0.45f);
        var canopyTmp = new Material[] { };
        var flowerCols = new[] { M("FlowerPink", 1f, 0.5f, 0.65f), M("FlowerViolet", 0.7f, 0.5f, 1f), M("FlowerWhite", 0.95f, 0.95f, 0.95f) };

        for (int i = 0; i < 20; i++)
        {
            cur = DG[i]; cx = Days[i].x; cz = Days[i].z; rng = new System.Random(100 + i);
            allowOverlap = false;
            var ch = Days[i].chapter - 1;
            int trees = 24, bushes = 8, rocks = 6; float tr0 = 17, tr1 = 26;
            switch (i + 1)
            {
                case 1: // Picnic Ends
                    Box("Picnic_Blanket", -8, -1, 5, 0.08f, 4, cloth, 15, 0, false);
                    Box("Picnic_Basket_Interactable", -8, -1, 0.9f, 0.7f, 0.7f, yel, 15, 0.08f);
                    Box("Picnic_Table", -12, 5, 3.2f, 0.9f, 1.6f, wood, 90);
                    Box("Bench_A", -10.2f, 5, 0.6f, 0.5f, 3f, wood, 90);
                    Box("Bench_B", -13.8f, 5, 0.6f, 0.5f, 3f, wood, 90);
                    Vehicle("Broken_Vehicle", 10, -4, -25, vehicle, true);
                    Tent("Camp_Tent", -9, -11, 20, 3.6f, 3.2f, 2.2f, tentM);
                    Cyl("Campfire_StoneRing", 0, -7, 2.6f, 0.4f, stone);
                    Cyl("Campfire_Ash", 0, -7, 1.5f, 0.45f, black, 0, false);
                    var te = Root("Trail_Entrance", 0, 17, 0, 0f);
                    LC(te, "Post_L", -3.5f, 2.2f, 0, 0.8f, 4.4f, wood); LC(te, "Post_R", 3.5f, 2.2f, 0, 0.8f, 4.4f, wood);
                    L(te, PrimitiveType.Cube, "Lintel", 0, 4.6f, 0, 8f, 0.6f, 0.8f, wood);
                    L(te, PrimitiveType.Cube, "Trail_Sign_Yellow", 0, 5.6f, 0, 3f, 1.1f, 0.3f, yel);
                    var sp = GameObject.Find("PlayerSpawn_Day01"); if (sp) sp.transform.position = W(0, -2);
                    tr0 = 17; tr1 = 27; trees = 30; break;
                case 2: // Forgotten Campsite
                    Tent("Small_Tent_Faded", 10, -3, 30, 3f, 2.6f, 1.7f, tentOld, 6f);
                    Box("Storage_Box", -9, 2, 1.8f, 1.1f, 1.2f, wood, 15);
                    Box("Storage_Box_Lid_Interactable", -9, 2, 1.9f, 0.2f, 1.3f, yel, 15, 1.1f, false);
                    Log("Fallen_Log_A", -8, -8, 0.9f, 6f, 70, woodD);
                    Log("Fallen_Log_B", 9, 8, 0.8f, 5f, -30, woodD);
                    Log("Fallen_Log_C", -12, 10, 1f, 7f, 10, woodD);
                    Cyl("Dead_Fire_Ring", 8, -9, 2.2f, 0.35f, stoneD);
                    Cyl("Dead_Fire_Ash", 8, -9, 1.3f, 0.38f, black, 0, false);
                    trees = 46; tr0 = 6; tr1 = 22; bushes = 14; break;
                case 3: // Wooden Bridge (stream runs along local X, z centre ~0)
                {
                    allowOverlap = true;
                    var rb = Root("Damaged_Bridge", 0, 0, 0, 0f);
                    for (int k = 0; k < 17; k++)
                    {
                        if (k >= 7 && k <= 9) continue; // damaged gap
                        float tilt = k == 6 ? -14f : (k == 10 ? 16f : 0f);
                        L(rb, PrimitiveType.Cube, "Plank_" + k.ToString("00"), 0, 0.44f, -8f + k, 4.2f, 0.18f, 0.85f, wood, tilt);
                    }
                    L(rb, PrimitiveType.Cube, "Beam_Left", -1.7f, 0.22f, 0, 0.4f, 0.4f, 18f, woodD);
                    L(rb, PrimitiveType.Cube, "Beam_Right_Broken", 1.7f, 0.22f, -4f, 0.4f, 0.4f, 9f, woodD);
                    for (int k = 0; k < 5; k++)
                    {
                        L(rb, PrimitiveType.Cube, "Rail_Post_L" + k, -2.0f, 1.0f, -8f + k * 4f, 0.2f, 1.4f, 0.2f, wood);
                        if (k != 2) L(rb, PrimitiveType.Cube, "Rail_Post_R" + k, 2.0f, 1.0f, -8f + k * 4f, 0.2f, 1.4f, 0.2f, wood, 0, 0, k == 3 ? 20f : 0f);
                    }
                    L(rb, PrimitiveType.Cube, "Rail_Left", -2.0f, 1.55f, 0, 0.12f, 0.14f, 17f, wood);
                    L(rb, PrimitiveType.Cube, "Rail_Right_Short", 2.0f, 1.55f, -4.5f, 0.12f, 0.14f, 8f, wood);
                    LC(rb, "Pile_A", -1.8f, 0.4f, -4f, 0.5f, 1.4f, woodD); LC(rb, "Pile_B", -1.8f, 0.4f, 4f, 0.5f, 1.4f, woodD);
                    L(rb, PrimitiveType.Cube, "Broken_Plank_InWater", 1.4f, 0.12f, 0.5f, 3.8f, 0.14f, 0.7f, wood, 0, 35, 0);
                    L(rb, PrimitiveType.Cube, "Abutment_S", 0, 0.28f, -9.2f, 4.8f, 0.56f, 1.2f, stone);
                    L(rb, PrimitiveType.Cube, "Abutment_N", 0, 0.28f, 9.2f, 4.8f, 0.56f, 1.2f, stone);
                    var rs = L(rb, PrimitiveType.Cube, "Ramp_S", 0, 0.34f, -11.5f, 3.6f, 0.25f, 4.2f, path, -7f);
                    var rn = L(rb, PrimitiveType.Cube, "Ramp_N", 0, 0.34f, 11.5f, 3.6f, 0.25f, 4.2f, path, 7f);
                    // bridge sits at stream, path bank points are at z=-10 and +10 of centre
                    Box("Bridge_Sign_Yellow", -4, -12, 0.3f, 2.2f, 0.3f, yel);
                    for (int k = 0; k < 8; k++)
                    {
                        float ang = k * 0.9f; float ox = (k % 2 == 0 ? -1 : 1) * (6 + k * 2.2f); float oz = (k % 3 == 0 ? 5.5f : -5.5f);
                        Sph("Bank_Rock_" + k, ox, oz, 2f + k % 3, 1.3f, 1.8f + k % 2, stone);
                    }
                    Sph("Stream_Rock_A", -6, 0.5f, 1.8f, 1f, 1.6f, stone, 0, false); Sph("Stream_Rock_B", 7, -1f, 2.2f, 1.2f, 1.8f, stone, 0, false);
                    allowOverlap = false;
                    trees = 26; tr0 = 11; tr1 = 26; rocks = 10; break;
                }
                case 4: // Lost Backpack
                    Box("Backpack_Interactable", 8, 3, 0.8f, 1f, 0.5f, yel, 20);
                    Box("Backpack_Pocket", 8.2f, 2.6f, 0.6f, 0.4f, 0.2f, orange, 20, 0.1f, false);
                    Log("Fallen_Tree", 10, 11, 1.2f, 13f, 80, woodD);
                    Sph("Fallen_Tree_RootBall", 16.4f, 12.1f, 3f, 2.6f, 3f, woodD, 0, true);
                    RockCluster("Landmark_Boulders", 14, -9, 4, 4f, stone);
                    Cyl("Landmark_StonePillar", -12, -8, 2.2f, 6f, stoneD);
                    Cyl("Landmark_SplitStump", 16, 2, 2f, 3f, woodD);
                    trees = 24; tr0 = 10; tr1 = 22; rocks = 16; break;
                case 5: // Watchtower (hill summit)
                {
                    var T = W(8, -4); float y0 = T.y;
                    var rt = Root("Watchtower", 8, -4, 0, 7f);
                    float top = 8f;
                    foreach (var sx in new[] { -3f, 3f }) foreach (var sz in new[] { -3f, 3f }) LC(rt, "Leg", sx, top / 2f, sz, 0.7f, top, wood);
                    foreach (var yy in new[] { 3f, 6f })
                    {
                        L(rt, PrimitiveType.Cube, "Brace_N", 0, yy, 3f, 6f, 0.25f, 0.25f, woodD); L(rt, PrimitiveType.Cube, "Brace_S", 0, yy, -3f, 6f, 0.25f, 0.25f, woodD);
                        L(rt, PrimitiveType.Cube, "Brace_E", 3f, yy, 0, 0.25f, 0.25f, 6f, woodD); L(rt, PrimitiveType.Cube, "Brace_W", -3f, yy, 0, 0.25f, 0.25f, 6f, woodD);
                    }
                    L(rt, PrimitiveType.Cube, "Platform_Deck", 0, top - 0.2f, 0, 8f, 0.4f, 8f, wood);
                    L(rt, PrimitiveType.Cube, "Viewpoint_Extension", 0, top - 0.2f, 5.5f, 4f, 0.4f, 3f, wood);
                    L(rt, PrimitiveType.Cylinder, "Viewpoint_Marker_Yellow", 0, top + 0.6f, 5.8f, 1f, 0.6f, 1f, yel);
                    foreach (var sx in new[] { -3.8f, 3.8f }) foreach (var sz in new[] { -3.8f, 3.8f }) LC(rt, "Roof_Post", sx, top + 1.6f, sz, 0.3f, 3.2f, wood);
                    L(rt, PrimitiveType.Cube, "Roof", 0, top + 3.3f, 0, 9f, 0.3f, 9f, woodD);
                    L(rt, PrimitiveType.Cube, "Rail_W", -3.9f, top + 0.9f, 0, 0.12f, 0.15f, 7.8f, wood); L(rt, PrimitiveType.Cube, "Rail_E", 3.9f, top + 0.9f, 0, 0.12f, 0.15f, 7.8f, wood);
                    L(rt, PrimitiveType.Cube, "Rail_S", 0, top + 0.9f, -3.9f, 7.8f, 0.15f, 0.12f, wood);
                    Stairs("Watchtower_Stairs", 8, -4 - 4f - 16 * 0.6f, 0, 16, 0.6f, (y0 + top - W(8, -4 - 4f - 16 * 0.6f).y) / 16f, 2.4f, woodD);
                    Box("Lookout_Rock", 16, 4, 3f, 1.2f, 2.2f, stone, 20);
                    trees = 22; tr0 = 17; tr1 = 28; rocks = 8; break;
                }
                case 6: // Whispering Stream (stream local z 8..14)
                    allowOverlap = true;
                    float[] stx = { 3.6f, 4.8f, 3.5f, 4.9f, 3.8f }; float[] stz = { 8.6f, 10.2f, 11.6f, 13f, 14.4f };
                    for (int k = 0; k < 5; k++) Cyl("Stepping_Stone_" + k, stx[k], stz[k], 1.7f, 0.5f, stone);
                    Sph("Whisper_Stone_Interactable", -6, 12.5f, 0.9f, 0.9f, 0.9f, yel, 0, true);
                    Sph("Stream_Boulder_A", -8, 8.5f, 3f, 1.8f, 2.4f, stone, 0, true);
                    Sph("Stream_Boulder_B", 10, 14f, 2.6f, 1.6f, 2.2f, stone, 0, true);
                    allowOverlap = false;
                    trees = 30; tr0 = 7; tr1 = 20; bushes = 18; rocks = 10; break;
                case 7: // Old Cabin
                {
                    var cab = Root("Old_Cabin", 14, 11, 0, 6f);
                    var cabWall = M("CabinWood", 0.45f, 0.30f, 0.18f);
                    L(cab, PrimitiveType.Cube, "Walls", 0, 1.8f, 0, 9f, 3.6f, 6.5f, cabWall);
                    Gable(cab, 9f, 6.5f, 3.6f, 2.6f, woodD);
                    L(cab, PrimitiveType.Cube, "Door", 0, 1.1f, -3.3f, 1.3f, 2.2f, 0.15f, woodD);
                    L(cab, PrimitiveType.Cube, "Window_L", -2.8f, 2.2f, -3.3f, 1.3f, 1.1f, 0.12f, glass);
                    L(cab, PrimitiveType.Cube, "Window_R", 2.8f, 2.2f, -3.3f, 1.3f, 1.1f, 0.12f, glass);
                    L(cab, PrimitiveType.Cube, "Porch", 0, 0.15f, -4.8f, 4f, 0.3f, 2f, wood);
                    L(cab, PrimitiveType.Cube, "Chimney", 3f, 5.6f, 1f, 0.9f, 2.4f, 0.9f, stone);
                    Fence("Yard_Fence_S_Left", 3, 4, 11, 4); Fence("Yard_Fence_S_Right", 17, 4, 25, 4);
                    Fence("Yard_Fence_W", 3, 4, 3, 19); Fence("Yard_Fence_E", 25, 4, 25, 19); Fence("Yard_Fence_N", 3, 19, 25, 19);
                    for (int k = 0; k < 7; k++) Cyl("Footprint_" + k.ToString("00"), 6 + k * 1.1f + (k % 2 == 0 ? 0.3f : -0.3f), 2.5f + k * 0.9f, 0.7f, 0.06f, woodD, 0.02f, false);
                    Box("Trail_Marker_A", 5, 3, 0.3f, 1.5f, 0.3f, yel); Box("Trail_Marker_B", 10, 8, 0.3f, 1.5f, 0.3f, yel);
                    trees = 40; tr0 = 7; tr1 = 26; bushes = 16; break;
                }
                case 8: // Missing Dog
                {
                    Path("Branch_A_DeadEnd", cur, path, 2.2f, 1.8f, cx, cz, cx - 8, cz - 13, cx - 14, cz - 25);
                    Path("Branch_B_DeadEnd", cur, path, 2.2f, 1.8f, cx - 15, cz + 10, cx - 28, cz + 3, cx - 36, cz - 7);
                    Path("Branch_C_DogTrail", cur, path, 2.2f, 2.6f, cx, cz, cx + 4, cz + 15, cx + 2, cz + 26);
                    Box("Dead_End_Barrier_A", -14.5f, -26.5f, 3f, 1.2f, 0.3f, red, 20, 0, false);
                    Box("Dead_End_Barrier_B", -37, -8, 3f, 1.2f, 0.3f, red, 70, 0, false);
                    Cyl("Dog_Appearance_Clearing", 2, 30, 14f, 0.05f, dogArea, 0.01f, false);
                    Cyl("Dog_Spot_Marker_Yellow", 2, 30, 1.4f, 0.12f, yel, 0.06f, false);
                    Occupy(cx + 2, cz + 30, 7f);
                    Log("Search_Log", 8, -8, 0.8f, 4f, 40, woodD);
                    trees = 50; tr0 = 5; tr1 = 24; bushes = 34; rocks = 8; break;
                }
                case 9: // Firefly Valley
                {
                    allowOverlap = false;
                    Box("Platform_A_Stone", 10, -21, 8f, 2.5f, 8f, stone);
                    Stairs("Platform_A_Stairs", 10, -21 - 4f - 5f, 0, 5, 1f, 2.5f, 3f, stoneD);
                    Box("Platform_B_Wood", -20, 11, 7f, 2f, 7f, wood);
                    Stairs("Platform_B_Stairs", -20 + 3.5f + 5f, 11, -90, 5, 1f, 2f, 3f, woodD);
                    RockCluster("Rock_Formation_West", -14, -17, 6, 5f, stone);
                    RockCluster("Rock_Formation_East", 22, 13, 6, 5f, stone);
                    RockCluster("Rock_Formation_Mid", -3, -13, 4, 4f, stoneD);
                    // valley gate across the trail
                    var vg = Root("Valley_Gate", 12, -3.5f, 70f, 0f);
                    LC(vg, "Post_L", -4f, 2.5f, 0, 0.9f, 5f, wood); LC(vg, "Post_R", 4f, 2.5f, 0, 0.9f, 5f, wood);
                    L(vg, PrimitiveType.Cube, "Lintel", 0, 5.2f, 0, 9.4f, 0.8f, 0.9f, wood);
                    L(vg, PrimitiveType.Cube, "Gate_Sign_Yellow", 0, 6.3f, 0, 3f, 1.2f, 0.35f, yel);
                    for (int k = 0; k < 8; k++)
                        Sph("Firefly_Placeholder_" + k, (float)(rng.NextDouble() * 20 - 10), (float)(rng.NextDouble() * 20 - 8), 0.45f, 0.45f, 0.45f, yel, 1.5f + (float)rng.NextDouble() * 2.5f);
                    trees = 14; tr0 = 15; tr1 = 28; rocks = 12; break;
                }
                case 10: // Mysterious Map
                {
                    var bt = Root("Landmark_GreatTree", 8, 12, 0, 8f);
                    LC(bt, "Trunk", 0, 6f, 0, 3f, 12f, wood);
                    L(bt, PrimitiveType.Sphere, "Canopy_Main", 0, 16f, 0, 16f, 11f, 16f, cn[1]);
                    L(bt, PrimitiveType.Sphere, "Canopy_Side_A", 5f, 13f, 2f, 9f, 7f, 9f, cn[1]);
                    L(bt, PrimitiveType.Sphere, "Canopy_Side_B", -5f, 13.5f, -2f, 9f, 7f, 9f, cn[1]);
                    Cyl("Map_Pedestal", -8, -9, 2f, 1.2f, stone);
                    Box("Map_Interactable_Yellow", -8, -9, 1.3f, 0.12f, 0.95f, yel, 20, 1.2f, false);
                    RockCluster("Rock_Formation_NW", -14, -4, 5, 4.5f, stone);
                    RockCluster("Rock_Formation_NE", 15, 10, 4, 4f, stoneD);
                    Signpost("Village_Direction_Sign", 12, 0, 150);
                    trees = 24; tr0 = 14; tr1 = 24; rocks = 10; break;
                }
                case 11: // Old Farmer
                {
                    var fa = Root("Farm_Entrance_Arch", -4, 6, 37, 0f);
                    LC(fa, "Post_L", -3f, 2f, 0, 0.7f, 4f, wood); LC(fa, "Post_R", 3f, 2f, 0, 0.7f, 4f, wood);
                    L(fa, PrimitiveType.Cube, "Lintel", 0, 4.2f, 0, 7f, 0.5f, 0.7f, wood);
                    L(fa, PrimitiveType.Cube, "Farm_Sign_Yellow", 0, 5.1f, 0, 2.6f, 1f, 0.3f, yel);
                    Box("Field_Soil", 13, 0, 12f, 0.1f, 22f, soil, 0, 0, false); Occupy(cx + 13, cz, 12f);
                    for (int k = 0; k < 5; k++) Box("Crop_Row_" + k, 8.5f + k * 2f, 0, 0.9f, 0.6f, 20f, crop, 0, 0.1f, false);
                    Fence("Field_Fence_W", 5, -12, 5, 12); Fence("Field_Fence_N", 5, 12, 19, 12); Fence("Field_Fence_S", 5, -12, 19, -12);
                    var pump = Root("Water_Pump", 2, 8, 0, 1f);
                    L(pump, PrimitiveType.Cube, "Base", 0, 0.3f, 0, 1.2f, 0.6f, 1.2f, stone);
                    LC(pump, "Body", 0, 1f, 0, 0.5f, 1.4f, stoneD);
                    L(pump, PrimitiveType.Cube, "Spout", 0.5f, 1.5f, 0, 0.8f, 0.2f, 0.2f, stoneD);
                    L(pump, PrimitiveType.Cube, "Handle_Yellow", -0.5f, 2f, 0, 0.9f, 0.15f, 0.15f, yel, 0, 0, 25);
                    Cyl("Farmer_Interaction_Space_Yellow", 4, 16, 5f, 0.06f, yel, 0.03f, false); Occupy(cx + 4, cz + 16, 3f);
                    trees = 10; tr0 = 17; tr1 = 27; rocks = 4; break;
                }
                case 12: // Broken Cart
                {
                    var cart = Root("Broken_Cart", 7, -1, 30, 2.8f);
                    L(cart, PrimitiveType.Cube, "Bed", 0, 1.1f, 0, 3.2f, 0.5f, 1.8f, wood);
                    L(cart, PrimitiveType.Cube, "Side_L", 0, 1.7f, -0.9f, 3.2f, 0.7f, 0.12f, woodD); L(cart, PrimitiveType.Cube, "Side_R", 0, 1.7f, 0.9f, 3.2f, 0.7f, 0.12f, woodD, 0, 0, 0);
                    LC(cart, "Wheel_Intact", 0.3f, 0.8f, 1.1f, 1.6f, 0.2f, woodD, 90);
                    LC(cart, "Wheel_Broken_Lying", -2.6f, 0.1f, 2.4f, 1.6f, 0.2f, woodD);
                    L(cart, PrimitiveType.Cube, "Shaft_L", 3.2f, 0.9f, -0.6f, 3.5f, 0.18f, 0.18f, woodD, 0, 0, -12); L(cart, PrimitiveType.Cube, "Shaft_R", 3.2f, 0.9f, 0.6f, 3.5f, 0.18f, 0.18f, woodD, 0, 0, -12);
                    L(cart, PrimitiveType.Cube, "Cart_Interactable_Yellow", 0, 1.7f, 0, 0.8f, 0.6f, 0.8f, yel);
                    cart.rotation = Quaternion.Euler(0, 30, 6f);
                    for (int k = 0; k < 4; k++) Box("Storage_Crate_" + k, 8 + (k % 2) * 1.3f, 8 + (k / 2) * 1.3f, 1.2f, 1.1f, 1.2f, k % 2 == 0 ? wood : woodD, k * 12, 0);
                    Box("Storage_Crate_Stacked", 8.6f, 8.6f, 1.1f, 1.0f, 1.1f, wood, 20, 1.1f, false);
                    for (int k = 0; k < 3; k++) Cyl("Barrel_" + k, 12 + k * 1.1f, 9, 0.9f, 1.2f, woodD);
                    House("Village_House_West", -14, 6, 7f, 6f, 3.8f, -90);
                    House("Village_House_East", 16, 12, 7f, 6f, 3.8f, 90);
                    trees = 10; tr0 = 15; tr1 = 25; rocks = 4; break;
                }
                case 13: // Riverside Market
                {
                    Box("Market_Square", 5, 0, 20f, 0.05f, 20f, pave, 0, 0, false); Occupy(cx + 8, cz, 8f);
                    Color_Stall("Stall_01", 4, 7, 0, yel, cloth, wood, stone);
                    Stall("Vendor_Stall_02", 8, 7, 0, M("CanopyBlue", 0.35f, 0.55f, 0.9f));
                    Stall("Vendor_Stall_03", 12, 7, 0, M("CanopyGreen", 0.45f, 0.75f, 0.4f));
                    Stall("Vendor_Stall_04", 12, -6, 90, cloth);
                    Stall("Vendor_Stall_05", 12, 0, 90, M("CanopyWhite", 0.92f, 0.92f, 0.88f));
                    Box("Crate_A", 7, -6, 1.2f, 1.0f, 1.2f, woodD, 10); Box("Crate_B", 8.4f, -6.5f, 1f, 0.9f, 1f, wood, 30); Box("Crate_C", 6.8f, -7.6f, 1.1f, 1.1f, 1.1f, wood, 0);
                    Box("Market_Table_Center", 7, -1, 2.4f, 0.9f, 1.2f, wood);
                    allowOverlap = true;
                    Box("Riverside_Dock", 21f, -2, 14f, 0.25f, 2.6f, wood, 0, 0.35f, false);
                    Box("Dock_Marker_Yellow", 26, -2, 0.8f, 1.2f, 0.8f, yel, 0, 0.6f, false);
                    allowOverlap = false;
                    trees = 8; tr0 = 15; tr1 = 22; rocks = 6; break;
                }
                case 14: // Forgotten Letter
                {
                    House("Farmers_House", -17, 3, 10f, 7f, 4.2f, -90, true);
                    Box("Garden_Bed_A", -10, 8, 4f, 0.25f, 3.5f, soil, 0, 0, false); Box("Garden_Bed_B", -10, -2, 4f, 0.25f, 3.5f, soil, 0, 0, false);
                    for (int k = 0; k < 12; k++) Sph("Flower_" + k, -11.5f + (k % 4) * 1.1f, (k < 6 ? 6.8f : -3.2f) + (k % 3) * 0.9f, 0.6f, 0.6f, 0.6f, flowerCols[k % 3], 0.2f);
                    Fence("Garden_Fence_W", -6, -5, -6, 11); Fence("Garden_Fence_S", -6, -5, -13, -5); Fence("Garden_Fence_NW", -6, 11, -13, 11);
                    var mb = Root("Mailbox", -5, -8, 0, 0.8f);
                    LC(mb, "Post", 0, 0.7f, 0, 0.2f, 1.4f, wood);
                    L(mb, PrimitiveType.Cube, "Mailbox_Interactable_Yellow", 0, 1.6f, 0, 0.9f, 0.6f, 0.5f, yel);
                    House("Neighbor_House", 16, -12, 7f, 6f, 3.8f, 90);
                    Path("Path_D14_HouseWalk", cur, path, 1.8f, 1.8f, cx - 2, cz + 0.5f, cx - 9, cz + 1.5f, cx - 12.5f, cz + 3);
                    trees = 10; tr0 = 16; tr1 = 26; rocks = 4; break;
                }
                case 15: // Road to Home
                {
                    Signpost("Direction_Sign_Home", 5, 3, 200);
                    Box("Sign_Home_Arrow", 5, 3, 1.8f, 0.45f, 0.12f, yel, 200 + 40, 2.5f, false);
                    allowOverlap = true;
                    waterTop = 0.05f; Water("Drainage_StoneEdge", cur, stone, 3.8f, 160, -113, 148, -111, 135, -106, 120, -100); waterTop = 0.1f;
                    Water("Drainage_Channel", cur, water, 2.2f, 160, -113, 148, -111, 135, -106, 120, -100);
                    Box("Drainage_Culvert_Cover", -6.5f, -11.5f, 4f, 0.5f, 3.6f, stone, -14, 0, false);
                    allowOverlap = false;
                    Cyl("Countryside_Marker_Yellow", -3, -12, 1.2f, 0.12f, yel, 0.05f, false);
                    trees = 16; tr0 = 11; tr1 = 24; rocks = 8; break;
                }
                case 16: // Railway Crossing
                {
                    allowOverlap = true;
                    Box("Rail_Bed", 0, 0, 4f, 0.1f, 82f, stoneD, 0, 0, false).transform.position = new Vector3(cx, 0.05f, cz - 1f);
                    Box("Rail_Left", -0.75f, 0, 0.18f, 0.22f, 82f, rail, 0, 0.1f, false).transform.position = new Vector3(cx - 0.75f, 0.21f, cz - 1f);
                    Box("Rail_Right", 0.75f, 0, 0.18f, 0.22f, 82f, rail, 0, 0.1f, false).transform.position = new Vector3(cx + 0.75f, 0.21f, cz - 1f);
                    var sl = Group("Sleepers", cur).transform;
                    for (int k = 0; k < 52; k++) Prim(PrimitiveType.Cube, "Sleeper_" + k.ToString("00"), sl, new Vector3(cx, 0.15f, cz - 40f + k * 1.55f), new Vector3(2.6f, 0.12f, 0.4f), wood);
                    foreach (var side in new[] { -1, 1 })
                    {
                        var pivot = Root(side < 0 ? "Crossing_Barrier_West_Lowered" : "Crossing_Barrier_East_Raised", side * 5f, 3.6f, 0, 0f);
                        LC(pivot, "Barrier_Post", 0, 0.6f, 0, 0.5f, 1.2f, stoneD);
                        var arm = L(pivot, PrimitiveType.Cube, "Barrier_Arm", 0, 1.3f, -2.6f, 0.2f, 0.2f, 5.2f, red);
                        arm.transform.SetParent(pivot, false);
                        if (side > 0) { arm.transform.localPosition = new Vector3(0, 1.3f + 2.2f, -1.2f); arm.transform.localRotation = Quaternion.Euler(65, 0, 0); }
                    }
                    var sg = Root("Signal_Tower", 6.5f, -5.8f, 0, 0f);
                    LC(sg, "Pole", 0, 2.4f, 0, 0.3f, 4.8f, stoneD);
                    L(sg, PrimitiveType.Cube, "Lamp_Housing", 0, 5.1f, 0, 0.8f, 1.7f, 0.5f, black);
                    L(sg, PrimitiveType.Sphere, "Lamp_Red", 0, 5.5f, -0.3f, 0.45f, 0.45f, 0.2f, red);
                    L(sg, PrimitiveType.Sphere, "Lamp_Yellow", 0, 4.8f, -0.3f, 0.45f, 0.45f, 0.2f, yel);
                    L(sg, PrimitiveType.Cube, "Crossbuck_A", 0, 3.6f, -0.2f, 2.4f, 0.3f, 0.1f, yel, 0, 0, 40);
                    L(sg, PrimitiveType.Cube, "Crossbuck_B", 0, 3.6f, -0.2f, 2.4f, 0.3f, 0.1f, yel, 0, 0, -40);
                    allowOverlap = false;
                    trees = 10; tr0 = 14; tr1 = 26; rocks = 6; break;
                }
                case 17: // Stormy Evening
                {
                    var sh = Root("Roadside_Shelter", 0, 9, 0, 4.5f);
                    foreach (var sx in new[] { -2.4f, 2.4f }) foreach (var sz in new[] { -1.3f, 1.3f }) LC(sh, "Post", sx, 1.4f, sz, 0.25f, 2.8f, wood);
                    L(sh, PrimitiveType.Cube, "Roof", 0, 2.95f, 0, 6.4f, 0.22f, 3.8f, woodD, -6, 0, 0);
                    L(sh, PrimitiveType.Cube, "Back_Wall", 0, 1.4f, 1.3f, 5f, 2.8f, 0.2f, wood);
                    L(sh, PrimitiveType.Cube, "Bench", 0, 0.5f, 0.8f, 4.4f, 0.1f, 0.8f, woodD);
                    L(sh, PrimitiveType.Cube, "Shelter_Sign_Yellow", 2.9f, 1.7f, 0, 0.1f, 0.8f, 1f, yel);
                    float[,] pud = { { -4, 1 }, { 6, -1.5f }, { 12, 4 }, { -12, -1 }, { 3, -9 }, { -7, 8 }, { 15, -6 } };
                    for (int k = 0; k < 7; k++) Cyl("Puddle_" + k, pud[k, 0], pud[k, 1], 2.2f + (k % 3) * 0.9f, 0.04f, water, 0.08f, false);
                    trees = 24; tr0 = 8; tr1 = 25; rocks = 12; bushes = 10; break;
                }
                case 18: // Familiar Road
                {
                    var gt = Root("Landmark_LargeTree", -6, 16, 0, 8f);
                    LC(gt, "Trunk", 0, 7f, 0, 3.4f, 14f, wood);
                    L(gt, PrimitiveType.Sphere, "Canopy_Main", 0, 18f, 0, 18f, 12f, 18f, cn[3]);
                    L(gt, PrimitiveType.Sphere, "Canopy_Side_A", 6f, 15f, 2f, 10f, 8f, 10f, cn[3]);
                    L(gt, PrimitiveType.Sphere, "Canopy_Side_B", -6f, 15.5f, -2f, 10f, 8f, 10f, cn[3]);
                    allowOverlap = true;
                    Cyl("Small_Pond", 16, 16, 12f, 0.12f, water, 0, false); Occupy(cx + 16, cz + 16, 7f);
                    allowOverlap = false;
                    Fence("Roadside_Fence", -4, -6, 26, -6);
                    for (int k = 0; k < 5; k++) House("Distant_House_" + k, -15 + k * 14, 52 + (k % 2) * 3, 5f, 4f, 3.4f, 0);
                    trees = 12; tr0 = 14; tr1 = 24; rocks = 6; break;
                }
                case 19: // Last Detour
                {
                    var ws = Root("Workshop_Garage", -17, -5, -90, 7f);
                    var wsWall = M("WorkshopWall", 0.55f, 0.60f, 0.70f);
                    L(ws, PrimitiveType.Cube, "Walls", 0, 2.75f, 0, 10f, 5.5f, 7f, wsWall);
                    L(ws, PrimitiveType.Cube, "Roof_Flat", 0, 5.7f, 0, 11f, 0.4f, 8f, woodD);
                    L(ws, PrimitiveType.Cube, "Entrance_Opening", 0, 2.0f, -3.55f, 6f, 4f, 0.2f, black);
                    L(ws, PrimitiveType.Cube, "Entrance_Frame_L", -3.2f, 2.1f, -3.65f, 0.4f, 4.2f, 0.4f, yel);
                    L(ws, PrimitiveType.Cube, "Entrance_Frame_R", 3.2f, 2.1f, -3.65f, 0.4f, 4.2f, 0.4f, yel);
                    L(ws, PrimitiveType.Cube, "Entrance_Frame_Top", 0, 4.2f, -3.65f, 6.8f, 0.4f, 0.4f, yel);
                    L(ws, PrimitiveType.Cube, "Workshop_Sign", 0, 5.1f, -3.7f, 4f, 0.8f, 0.2f, orange);
                    Vehicle("Repaired_Vehicle", -7, -10, 0, vehicleOk, false);
                    Box("Workbench", -8, 3, 3.2f, 1f, 1.2f, wood, 90);
                    Box("Toolbox_Interactable_Yellow", -8, 3, 0.8f, 0.4f, 0.5f, yel, 90, 1f, false);
                    for (int k = 0; k < 3; k++) Cyl("Tyre_" + k, -8, 8, 1.1f, 0.35f, black, k * 0.35f, k == 0);
                    Cyl("Oil_Drum_A", -16, 7, 0.9f, 1.1f, orange); Cyl("Oil_Drum_B", -17.2f, 7.4f, 0.9f, 1.1f, orange);
                    Box("Parts_Crate", -12, 6, 1.2f, 0.9f, 1.2f, woodD, 15);
                    trees = 10; tr0 = 13; tr1 = 24; rocks = 6; break;
                }
                default: // 20 Finally Home
                {
                    House("Home_House", 0, 14, 11f, 7f, 4.5f, 0, true);
                    Box("Home_Entrance_Marker_Yellow", 0, 9.4f, 2.2f, 0.06f, 1.4f, yel, 0, 0, false);
                    Box("Front_Steps", 0, 10.4f, 3f, 0.3f, 1f, stone, 0, 0, false);
                    Sph("Porch_Light_Yellow", 1.4f, 10.8f, 0.5f, 0.5f, 0.5f, yel, 3.2f);
                    Box("Front_Garden_Lawn", 0, 6, 20f, 0.04f, 10f, gardenG, 0, 0, false); Occupy(cx, cz + 6, 7f);
                    Path("Path_D20_FrontWalk", cur, roadM, 2.2f, 2.2f, cx, cz + 1.5f, cx, cz + 10);
                    for (int k = 0; k < 16; k++) Sph("Front_Flower_" + k, (k % 8 - 3.5f) * 2.2f, 3.5f + (k / 8) * 5f + (k % 3) * 0.5f, 0.6f, 0.6f, 0.6f, flowerCols[k % 3], 0.2f);
                    Sph("Garden_Bush_L", -6, 8, 2.2f, 1.6f, 2.2f, bush, 0, false); Sph("Garden_Bush_R", 6, 8, 2.2f, 1.6f, 2.2f, bush, 0, false);
                    var gg = Root("Garden_Gate", 0, 1.5f, 0, 0f);
                    LC(gg, "Gate_Post_L", -2.5f, 0.8f, 0, 0.4f, 1.6f, wood); LC(gg, "Gate_Post_R", 2.5f, 0.8f, 0, 0.4f, 1.6f, wood);
                    L(gg, PrimitiveType.Cube, "Gate_Top", 0, 1.5f, 0, 5f, 0.2f, 0.2f, wood);
                    Fence("Garden_Fence_W_Front", -10, 1.5f, -3, 1.5f); Fence("Garden_Fence_E_Front", 3, 1.5f, 10, 1.5f);
                    Fence("Garden_Fence_W_Side", -10, 1.5f, -10, 18); Fence("Garden_Fence_E_Side", 10, 1.5f, 10, 18);
                    Box("Driveway_Connector", 6, -12, 14f, 0.07f, 4f, asphalt, 0, 0, false);
                    Box("Driveway", 12, -1, 4f, 0.07f, 22f, asphalt, 0, 0, false);
                    Box("Parking_Pad", 15, 10, 7f, 0.07f, 10f, asphalt, 0, 0, false); Occupy(cx + 14, cz + 6, 8f);
                    Vehicle("Repaired_Vehicle_Parked", 15, 10, 90, vehicleOk, false);
                    trees = 12; tr0 = 17; tr1 = 26; rocks = 4; bushes = 10; break;
                }
            }
            ScatterTrees("Trees", trees, tr0, tr1, cn[ch]);
            ScatterBushes("Bushes", bushes, tr0 - 8, tr1 - 2, bush);
            ScatterRocks("Rocks", rocks, tr0 - 6, tr1, stone);
        }
    }

    static void Color_Stall(string n, float ox, float oz, float yaw, Material marker, Material canopy, Material wood, Material stone)
    {
        var r = Stall(n + "_Interactable", ox, oz, yaw, canopy);
        L(r, PrimitiveType.Cube, "Stall_Marker_Yellow", 0, 3.2f, 0, 0.9f, 0.5f, 0.9f, marker);
    }

    // Renders a close-up of a day to <project>/Screenshots/Greybox/Days/DXX.png
    public static string CaptureDay(int dayIndex1)
    {
        var d = Days[dayIndex1 - 1];
        string dir = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Screenshots/Greybox/Days");
        Directory.CreateDirectory(dir);
        var go = new GameObject("TmpCam"); var c = go.AddComponent<Camera>();
        float y = HeightAt(d.x, d.z);
        c.fieldOfView = 50; c.farClipPlane = 1500;
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.62f, 0.8f, 0.95f);
        go.transform.position = new Vector3(d.x, y + 32f, d.z - 34f);
        go.transform.LookAt(new Vector3(d.x, y + 1f, d.z + 2f));
        var rt = new RenderTexture(1600, 900, 24); c.targetTexture = rt; c.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
        string file = System.IO.Path.Combine(dir, "D" + dayIndex1.ToString("00") + ".png");
        File.WriteAllBytes(file, tex.EncodeToPNG());
        c.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go);
        return file;
    }
}
#endif
