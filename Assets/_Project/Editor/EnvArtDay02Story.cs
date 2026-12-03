#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static EnvArtDay01Story;

// Day 2 storyboard layout (The Forgotten Campsite): a rope in a tree, things scattered round the old tent, markings on the
// locked storage box, broken wooden flooring, the old lantern and the note in the box. The existing camp, trail and the
// storage box with its lid stay where they are; this only adds the story props, spots and cameras.
// Re-runnable (rebuilds Day_02.../Story_Beats and Story_Cameras); run "Tools/Story/Set Up Day 2 Mechanics" afterwards.
public static class EnvArtDay02Story
{
    const string FCP = "Assets/URP GanzSe Free Camping Props/Prefabs/";
    const string NFP = "Assets/Meadow Forest Props/Prefabs/";
    const string PPP = "Assets/PurePoly/Mining_Free_Assets/Prefabs/";

    static readonly List<Renderer> groundLayers = new List<Renderer>();

    // thin ground layers that are drawn (dirt pad, decals): no colliders, a few centimetres above the physics ground
    static void CollectGroundLayers()
    {
        groundLayers.Clear();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r.bounds.size.y > 0.2f || r.bounds.size.x < 1f) continue;
            var storyRoot = GameObject.Find("Day_02_ForgottenCampsite").transform.Find("Story_Beats");
            if (storyRoot != null && r.transform.IsChildOf(storyRoot)) continue;
            groundLayers.Add(r);
        }
    }

    // the surface you actually see: the physics ground or the highest thin layer over it
    static float Ground(float x, float z)
    {
        float y = Physics.Raycast(new Vector3(x, 60f, z), Vector3.down, out var hit, 120f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;
        foreach (var r in groundLayers)
        {
            var b = r.bounds;
            if (x >= b.min.x && x <= b.max.x && z >= b.min.z && z <= b.max.z) y = Mathf.Max(y, b.max.y);
        }
        return y;
    }

    static Vector3 OnGround(float x, float z, float up = 0f) { return new Vector3(x, Ground(x, z) + up, z); }

    // a box's side, found by shooting a ray at it from outside: where the surface really is, and which way it faces
    static bool Face(Vector3 centre, Vector3 outward, float height, out Vector3 point)
    {
        Vector3 from = new Vector3(centre.x, height, centre.z) + outward * 4f;
        if (Physics.Raycast(from, -outward, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore)) { point = hit.point; return true; }
        point = new Vector3(centre.x, height, centre.z) + outward * 0.9f; return false;
    }

    // the lowest solid point under a spot (the ground, even where a prop stands on it)
    static float GroundLow(float x, float z)
    {
        float low = float.MaxValue;
        foreach (var hit in Physics.RaycastAll(new Vector3(x, 60f, z), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore)) low = Mathf.Min(low, hit.point.y);
        return low == float.MaxValue ? 0f : low;
    }

    // stands a prop upright (keeping its turn) with its lowest point on the ground
    static void Tidy(Transform t)
    {
        if (t == null) return;
        t.rotation = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
        Physics.SyncTransforms();
        var b = EnvArtDay01Story.Bounds(t.gameObject);
        float visible = float.MinValue;
        foreach (var r in groundLayers) { var lb = r.bounds; if (b.center.x >= lb.min.x && b.center.x <= lb.max.x && b.center.z >= lb.min.z && b.center.z <= lb.max.z) visible = Mathf.Max(visible, lb.max.y); }
        t.position += Vector3.up * ((visible > float.MinValue ? visible : GroundLow(b.center.x, b.center.z)) - b.min.y);
        Physics.SyncTransforms();
    }

    [MenuItem("Tools/Environment Art/Detail Day 2 Storyboard")]
    public static string Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "CampfireWorld_Greybox") return "open CampfireWorld_Greybox first";
        string backup = scene.path.Replace(".unity", "_PreDay02Story_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);
        var day = GameObject.Find("Chapter_01_Campsite").transform.Find("Day_02_ForgottenCampsite");
        foreach (var n in new[] { "Story_Beats", "Story_Cameras" }) { var o = day.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
        Physics.SyncTransforms();
        CollectGroundLayers();
        Tidy(day.Find("Forgotten_Camp/Collapsed_Tent")); Tidy(day.Find("Forgotten_Camp/Bench_Fallen"));
        var story = Group("Story_Beats", day); var cams = Group("Story_Cameras", day);

        var wood = M("M_Env_Wood"); var woodD = M("M_Env_WoodDark"); var woodL = M("M_Env_WoodLight"); var rope = M("M_Env_PathLight"); var metal = M("M_Env_Metal");
        var iron = Lit("M_Story_RustKey", new Color(0.46f, 0.26f, 0.12f)); var paper = Lit("M_Story_Paper", new Color(0.94f, 0.89f, 0.74f));
        var chalk = Lit("M_Story_Chalk", new Color(0.88f, 0.82f, 0.62f)); var dark = Lit("M_Story_PostSlot", new Color(0.06f, 0.04f, 0.03f));
        var tin = Lit("M_Story_Tin", new Color(0.58f, 0.6f, 0.62f)); var leaf = Lit("M_Story_VegCabbage", new Color(0.55f, 0.76f, 0.34f));
        var markGlow = Unlit("M_Story_MarkGlow", new Color(3.2f, 1.9f, 0.4f)); var glow = Unlit("M_Story_TowerGlow", new Color(6.0f, 3.2f, 0.55f));
        var pit = Lit("M_Story_FloorPit", new Color(0.05f, 0.035f, 0.025f));

        // ---------- the existing storage box: its real faces and lid ----------
        var box = day.Find("Forgotten_Camp/Storage_Box"); var lid = day.Find("Storage_Box_Lid_Interactable");
        Vector3 bc = new Vector3(box.position.x, 0f, box.position.z);
        Quaternion boxTurn = Quaternion.Euler(0f, box.eulerAngles.y, 0f);
        Vector3 f = boxTurn * Vector3.forward, r = boxTurn * Vector3.right;   // along the box's depth and width
        Face(bc, -f, 0.8f, out var frontFace); Face(bc, r, 0.8f, out var eastFace);

        // ---------- Beat 2 (arm raise): an old rope caught in a branch, with a key tied to it ----------
        var b2 = Group("Beat2_ArmRaise_TangledRope", story);
        var tree = Group("Rope_Tree", b2);
        Vector3 trunk = OnGround(-140.9f, -107.0f, 2.62f), anchor = trunk + new Vector3(2.9f, 0.05f, 0.25f);
        Beam("Branch", tree, trunk, anchor + Vector3.up * 0.04f, 0.2f, woodD);
        Beam("Twig_A", tree, anchor - new Vector3(1.4f, 0.04f, 0.1f), anchor + new Vector3(-1.0f, 0.55f, 0.55f), 0.07f, woodD);
        float ropeTop = anchor.y - 0.08f, ropeBottom = 1.86f;
        var ropeObj = Prim(PrimitiveType.Cylinder, "Rope", b2, new Vector3(anchor.x, (ropeTop + ropeBottom) * 0.5f, anchor.z), new Vector3(0.075f, (ropeTop - ropeBottom) * 0.5f, 0.075f), Quaternion.identity, rope);
        var tangle = Group("Tangle", b2);
        foreach (var d in new[] { new Vector3(-0.35f, 0.22f, 0.15f), new Vector3(0.3f, 0.3f, -0.1f), new Vector3(0.05f, 0.4f, 0.3f) })
            Beam("Twig", tangle, anchor + new Vector3(0, -0.02f, 0), anchor + d, 0.05f, woodD);
        Prim(PrimitiveType.Sphere, "Leaves", tangle, anchor + new Vector3(0.05f, 0.28f, 0.1f), new Vector3(0.5f, 0.3f, 0.45f), Quaternion.identity, leaf);
        Prop(NFP + "NF_Prop_RopeBundle_01.prefab", "Knot_Of_Rope", tangle, anchor + new Vector3(0.05f, 0.08f, 0.05f), 0.5f, 30f); // the rope is knotted up in the branch
        var droppedCoil = Group("Dropped_Rope_Coil", b2); Prop(NFP + "NF_Prop_RopeBundle_01.prefab", "Rope_Coil", droppedCoil, OnGround(anchor.x, anchor.z - 2f), 0.55f, 0f); droppedCoil.gameObject.SetActive(false);
        // the old lantern is tied to the lower end of the rope; it is later hung on the trail post
        var lanternGroup = Group("Lantern", b2);
        Prop(PPP + "PP_Lantern_02_Yellow_Light_Iron.prefab", "Lantern_Body", lanternGroup, new Vector3(anchor.x, ropeBottom - 0.02f - 0.6f, anchor.z), 0.6f, 0f);

        // ---------- Beat 3 (squat): things scattered round the old tent, to go in a crate ----------
        var b3 = Group("Beat3_Squat_ScatteredCamp", story);
        Vector3 crateAt = OnGround(-125.6f, -98.4f);
        var crate = Prop(FCP + "FCP_WoodenCrate_Type1__Color1.prefab", "Collect_Crate", b3, crateAt, 1.0f, 20f);
        var crateBounds = EnvArtDay01Story.Bounds(crate);
        var dropPoint = At("Collect_Point", b3, new Vector3(crateBounds.center.x, crateBounds.max.y + 0.1f, crateBounds.center.z));
        var pan = Group("Pickup_Item_1_Pan", b3); Prop(NFP + "NF_Prop_CookingGear_01.prefab", "Pan", pan, OnGround(-123.1f, -96.0f), 0.5f, 60f);
        var book = Group("Pickup_Item_2_Book", b3); Prop(NFP + "NF_Prop_Book_02.prefab", "Book", book, OnGround(-124.2f, -94.6f), 0.36f, 25f);
        var bucket = Group("Pickup_Item_3_Bucket", b3); Prop(NFP + "NF_Prop_Bucket_01.prefab", "Bucket", bucket, OnGround(-126.9f, -102.4f), 0.5f, 0f);
        var pot = Group("Pickup_Item_4_Pot", b3); Prop(NFP + "NF_Prop_CookingGear_02.prefab", "Pot", pot, OnGround(-121.2f, -102.9f), 0.5f, 200f);
        var lidItem = Group("Pickup_Item_5_PotLid", b3); Prop(NFP + "NF_Prop_CookingGear_03.prefab", "Pot_Lid", lidItem, OnGround(-118.9f, -104.2f), 0.34f, 110f);

        // ---------- Beat 4 (side bend): markings scratched into the locked box ----------
        var b4 = Group("Beat4_SideBend_StorageBox", story);
        var lockAt = frontFace + (-f) * 0.012f; lockAt.y = 0.95f;
        Prim(PrimitiveType.Cube, "Lock_Plate", b4, lockAt + (-f) * 0.01f, new Vector3(0.17f, 0.24f, 0.03f), Quaternion.LookRotation(f), iron);
        Prim(PrimitiveType.Cube, "Keyhole", b4, lockAt + (-f) * 0.03f, new Vector3(0.025f, 0.07f, 0.01f), Quaternion.LookRotation(f), dark);
        var lockPoint = At("Lock_Point", b4, lockAt + (-f) * 0.035f);
        var marks = Group("Markings", b4); var glows = Group("Markings_Lit", b4);
        var faces = new[] { (frontFace, -f, r), (eastFace, r, f) };
        float[] across = { -0.33f, 0.33f, 0f }; float[][] heights = { new[] { 0.62f, 0.62f, 0.42f }, new[] { 0.58f, 0.58f, 0.4f } };
        int index = 0;
        for (int fi = 0; fi < faces.Length; fi++)
            for (int i = 0; i < 3; i++)
            {
                var face = faces[fi];
                Vector3 p = face.Item1 + face.Item3 * across[i] + face.Item2 * 0.012f; p.y = heights[fi][i];
                Glyph(marks, "Mark_" + (index + 1), p, face.Item2, index % 6, chalk, 0.01f);
                var lit = Glyph(glows, "Mark_Lit_" + (index + 1), p + face.Item2 * 0.004f, face.Item2, index % 6, markGlow, 0.014f);
                lit.gameObject.SetActive(false);
                index++;
            }

        // ---------- Beat 5 (leg raise): the old shelter floor, perfect at first; its boards give way under the steps ----------
        // The walk goes from the north edge to the south edge, so the first gap met is the northernmost.
        var b5 = Group("Beat5_LegRaise_BrokenFloor", story);
        float fx = -133.5f, zA = -103.4f, zB = -108.6f, fy = Ground(fx, -106f);
        float[] gaps = { -105.0f, -106.2f, -107.4f };
        int GapOf(float z) { for (int i = 0; i < gaps.Length; i++) if (Mathf.Abs(z - gaps[i]) < 0.3f) return i; return -1; }
        var gapBoards = new Transform[3]; var gapDebris = new Transform[3];
        for (int i = 0; i < 3; i++) { gapBoards[i] = Group("Gap_" + (i + 1) + "_Boards", b5); gapDebris[i] = Group("Gap_" + (i + 1) + "_Debris", b5); gapDebris[i].gameObject.SetActive(false); }
        int board = 0;
        for (float z = zB; z <= zA; z += 0.34f)
        {
            int gi = GapOf(z); // the boards over a future gap are their own group, so they can break
            Prim(PrimitiveType.Cube, "Board", gi >= 0 ? gapBoards[gi] : b5, V(fx, fy + 0.09f, z), new Vector3(4.4f, 0.05f, 0.3f), Quaternion.identity, (board++ % 2 == 0) ? wood : woodL);
        }
        var earth = Lit("M_Story_PackedEarth", new Color(0.6f, 0.42f, 0.26f));
        Prim(PrimitiveType.Cube, "Floor_Earth", b5, V(fx, fy + 0.006f, (zA + zB) * 0.5f), new Vector3(5.0f, 0.012f, zA - zB + 1.1f), Quaternion.identity, earth);
        foreach (var jx in new[] { -1.6f, 0f, 1.6f }) Prim(PrimitiveType.Cube, "Joist", b5, V(fx + jx, fy + 0.04f, (zA + zB) * 0.5f), new Vector3(0.12f, 0.08f, zA - zB + 0.3f), Quaternion.identity, woodD);
        foreach (var g in gaps) Prim(PrimitiveType.Cube, "Hole", b5, V(fx, fy + 0.012f, g), new Vector3(4.4f, 0.01f, 0.56f), Quaternion.identity, pit); // shows once the boards are gone

        // the shelter round it, whole: low sills (with a doorway in the middle of the long sides), corner posts, a wall rail
        Beam("Sill_W", b5, V(fx - 2.3f, fy + 0.08f, zB - 0.3f), V(fx - 2.3f, fy + 0.08f, zA + 0.3f), 0.16f, woodD);
        Beam("Sill_E", b5, V(fx + 2.3f, fy + 0.08f, zB - 0.3f), V(fx + 2.3f, fy + 0.08f, zA + 0.3f), 0.16f, woodD);
        Beam("Sill_N_W", b5, V(fx - 2.3f, fy + 0.08f, zA + 0.3f), V(fx - 0.9f, fy + 0.08f, zA + 0.3f), 0.16f, woodD);
        Beam("Sill_N_E", b5, V(fx + 0.9f, fy + 0.08f, zA + 0.3f), V(fx + 2.3f, fy + 0.08f, zA + 0.3f), 0.16f, woodD);
        Beam("Sill_S_W", b5, V(fx - 2.3f, fy + 0.08f, zB - 0.3f), V(fx - 0.9f, fy + 0.08f, zB - 0.3f), 0.16f, woodD);
        Beam("Sill_S_E", b5, V(fx + 0.9f, fy + 0.08f, zB - 0.3f), V(fx + 2.3f, fy + 0.08f, zB - 0.3f), 0.16f, woodD);
        foreach (var corner in new[] { V(fx - 2.3f, 0, zA + 0.3f), V(fx - 2.3f, 0, zB - 0.3f), V(fx + 2.3f, 0, zA + 0.3f), V(fx + 2.3f, 0, zB - 0.3f) })
            Prop(Fence("EA03_Wooden_Pin_01e_PRE"), "Post", b5, new Vector3(corner.x, fy, corner.z), 2.0f, corner.x * 37f);
        // the west wall of the shelter: four plank panels between the corner posts
        for (int k = 0; k < 4; k++)
            Prop(Fence("EA03_Fence_Plank_01a_PRE"), "Wall_Panel", b5, new Vector3(fx - 2.3f, fy, zB - 0.3f + 0.7f + k * 1.4f), 1.4f, 90f);

        // what is left lying in each gap once the boards have broken (shown by the step)
        for (int i = 0; i < 3; i++)
        {
            float g = gaps[i], sgn = i % 2 == 0 ? 1f : -1f;
            Beam("Broken_Board_A", gapDebris[i], V(fx - 0.8f * sgn, fy + 0.19f, g - 0.18f), V(fx - 0.3f * sgn, fy + 0.07f, g + 0.12f), 0.07f, wood);
            Beam("Broken_Board_B", gapDebris[i], V(fx + 1.2f * sgn, fy + 0.15f, g + 0.2f), V(fx + 0.7f * sgn, fy + 0.06f, g - 0.1f), 0.07f, woodL);
            Beam("Splinter", gapDebris[i], V(fx + 0.3f, fy + 0.1f, g + 0.15f), V(fx + 0.05f, fy + 0.05f, g - 0.05f), 0.04f, woodD);
        }
        for (int i = 0; i < 3; i++) At("Step_" + (i + 1), b5, V(fx, fy + 0.05f, gaps[i]));
        // the rusty key hangs on a post just past the floor, where the walk ends
        Vector3 kp = V(fx + 1.0f, fy, zB - 1.3f);
        Prop(Fence("EA03_Wooden_Pin_01e_PRE"), "Key_Post", b5, kp, 1.6f, 0f);
        Beam("Key_Peg", b5, kp + V(0, 1.25f, 0), kp + V(-0.12f, 1.25f, -0.1f), 0.035f, iron);
        var keyGroup = Group("Key", b5); const float K = 1.6f; Vector3 keyTop = kp + V(-0.12f, 1.22f, -0.12f);
        Prim(PrimitiveType.Cylinder, "Key_Bow", keyGroup, keyTop + Vector3.down * 0.03f * K, new Vector3(0.07f, 0.007f, 0.07f) * K, Quaternion.Euler(90f, 0, 0), iron);
        Prim(PrimitiveType.Cylinder, "Key_Hole", keyGroup, keyTop + Vector3.down * 0.03f * K, new Vector3(0.026f, 0.0075f, 0.026f) * K, Quaternion.Euler(90f, 0, 0), dark);
        Prim(PrimitiveType.Cylinder, "Key_Shaft", keyGroup, keyTop + Vector3.down * 0.125f * K, new Vector3(0.018f, 0.075f, 0.018f) * K, Quaternion.identity, iron);
        Prim(PrimitiveType.Cube, "Key_Tooth_A", keyGroup, keyTop + (Vector3.down * 0.18f + Vector3.right * 0.024f) * K, new Vector3(0.04f, 0.018f, 0.012f) * K, Quaternion.identity, iron);
        Prim(PrimitiveType.Cube, "Key_Tooth_B", keyGroup, keyTop + (Vector3.down * 0.145f + Vector3.right * 0.02f) * K, new Vector3(0.03f, 0.014f, 0.012f) * K, Quaternion.identity, iron);

        // ---------- Beat 6 (jumping jacks): the lantern is hung on the post at the trail, the final checkpoint ----------
        var b6 = Group("Beat6_JumpingJacks_CheckpointLantern", story);
        Vector3 post = OnGround(-141.4f, -96.5f);
        var lan = Group("Camp_Lantern", b6);
        Prop(Fence("EA03_Wooden_Pin_01e_PRE"), "Post", lan, post, 2.4f, 0f);
        Beam("Arm", lan, post + V(0, 2.3f, 0), post + V(-0.9f, 2.3f, 0), 0.1f, woodD);
        Beam("Hook", lan, post + V(-0.9f, 2.3f, 0), post + V(-0.9f, 2.17f, 0), 0.04f, iron);
        Vector3 flame = post + V(-0.9f, 1.84f, 0);
        At("Lantern_Hang", lan, flame);
        var settings = new[] { ("Flicker_1_Weak", 0.55f, 3f, 0.8f, 0.22f), ("Flicker_2_Strong", 0.7f, 8f, 0.6f, 0.08f), ("Flicker_3_Steady", 0.8f, 14f, 0.22f, 0f) };
        foreach (var s in settings)
        {
            var on = Group(s.Item1, lan);
            var glowObj = Prim(PrimitiveType.Sphere, "Glow", on, flame, new Vector3(0.33f, 0.44f, 0.33f) * s.Item2, Quaternion.identity, glow);
            var lamp = At("Light", on, flame + V(-0.15f, 0.1f, 0)).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point; lamp.color = new Color(1f, 0.72f, 0.3f); lamp.range = 6f + s.Item2 * 5f; lamp.intensity = s.Item3; lamp.shadows = LightShadows.None;
            var so = new SerializedObject(on.gameObject.AddComponent<CampfireAdventure.Story.LightFlicker>());
            so.FindProperty("lamp").objectReferenceValue = lamp; so.FindProperty("glow").objectReferenceValue = glowObj.transform;
            so.FindProperty("amount").floatValue = s.Item4; so.FindProperty("speed").floatValue = 10f; so.FindProperty("dropouts").floatValue = s.Item5;
            so.ApplyModifiedPropertiesWithoutUndo();
            on.gameObject.SetActive(false);
        }
        At("Lantern_Gaze", lan, flame);

        // ---------- Beat 7 (closing): key in the lock, the lid, the note ----------
        var b7 = Group("Beat7_Closing_StorageBox", story);
        // the crate's own lid is part of its model, so the story gets a lid cover of its own on top: it lifts to show the note under it
        float topY = EnvArtDay01Story.Bounds(box.gameObject).max.y; Vector3 topCentre = new Vector3(bc.x, topY, bc.z);
        const float coverW = 1.5f, coverD = 1.1f, coverT = 0.12f;
        var hinge = At("Lid_Hinge", b7, topCentre + f * (coverD * 0.5f)); hinge.rotation = boxTurn;
        var cover = Prim(PrimitiveType.Cube, "Lid_Cover", b7, topCentre + Vector3.up * (coverT * 0.5f), new Vector3(coverW, coverT, coverD), boxTurn, woodD).transform;
        foreach (var x in new[] { -0.45f, 0.45f }) Prim(PrimitiveType.Cube, "Lid_Band", cover, topCentre + r * x + Vector3.up * (coverT * 0.5f + 0.004f), new Vector3(0.1f, coverT + 0.012f, coverD + 0.012f), boxTurn, iron);
        Prim(PrimitiveType.Cube, "Inner_Tray", b7, topCentre + Vector3.up * 0.012f, new Vector3(coverW - 0.1f, 0.02f, coverD - 0.1f), boxTurn, dark);
        var edge = Group("Lid_Edge", hinge); edge.localPosition = new Vector3(0f, coverT * 0.5f, -coverD);
        var noteSpot = At("Note_Spot", b7, topCentre + Vector3.up * 0.034f + (-f) * 0.12f); noteSpot.rotation = Quaternion.Euler(90f, boxTurn.eulerAngles.y, 0f);
        var scrollGroup = Group("Note_Scroll", b7); Prop(NFP + "NF_Prop_Scroll_02.prefab", "Scroll", scrollGroup, new Vector3(noteSpot.position.x, topY + 0.022f, noteSpot.position.z), 0.34f, boxTurn.eulerAngles.y + 90f);
        var note = Group("Note", b7);
        Prim(PrimitiveType.Cube, "Paper", note, Vector3.zero, new Vector3(0.26f, 0.19f, 0.004f), Quaternion.identity, paper);
        var text = new GameObject("Text").AddComponent<TextMeshPro>(); text.transform.SetParent(note, false); text.transform.localPosition = new Vector3(0f, 0f, -0.0035f);
        text.text = "Follow the\nwooden bridge."; text.fontSize = 0.34f; text.color = new Color(0.16f, 0.1f, 0.06f); text.fontStyle = FontStyles.Bold | FontStyles.Italic;
        text.alignment = TextAlignmentOptions.Center; text.rectTransform.sizeDelta = new Vector2(0.24f, 0.17f);
        note.gameObject.SetActive(false);

        // ---------- interaction spots (position + facing) ----------
        var spots = Group("Interaction_Spots", story);
        Anchor(spots, "Spot_Spawn", OnGround(-143.6f, -118.0f, 0.05f), V(-143.5f, 0, -100f));
        Anchor(spots, "Spot_Beat1_Opening", OnGround(-137.0f, -109.5f, 0.05f), V(-130f, 0, -101f));
        Anchor(spots, "Spot_Beat2_Rope", OnGround(anchor.x - 0.15f, anchor.z - 1.05f, 0.05f), V(anchor.x, 0, anchor.z));
        Anchor(spots, "Spot_Beat3_Crate", OnGround(-123.9f, -98.4f, 0.05f), crateAt);
        Anchor(spots, "Spot_Beat4_Front", OnGround(frontFace.x - f.x * 1.1f, frontFace.z - f.z * 1.1f, 0.05f), bc);
        Anchor(spots, "Spot_Beat4_East", OnGround(eastFace.x + r.x * 1.1f, eastFace.z + r.z * 1.1f, 0.05f), bc);
        Anchor(spots, "Spot_Beat5_StepStart", V(fx, fy + 0.05f, zA + 0.9f), V(fx, 0, zA - 2f));
        Anchor(spots, "Spot_Beat5_StepEnd", V(fx, fy + 0.05f, zB - 0.9f), V(fx, 0, zB - 4f));
        Anchor(spots, "Spot_Beat6_Jacks", OnGround(-144.0f, -98.8f, 0.05f), flame);
        Anchor(spots, "Spot_Beat6_Hang", OnGround(-143.2f, -97.5f, 0.05f), flame);
        Anchor(spots, "Spot_Beat7_LookBack", OnGround(-143.8f, -94.5f, 0.05f), flame);
        Anchor(spots, "Spot_Beat7_Trail", OnGround(-144.4f, -84.0f, 0.05f), V(-144.7f, 0, -70f));
        var face1 = At("Face_Front", b4, new Vector3(bc.x, 1.0f, bc.z) + (-f) * 0.6f); var face2 = At("Face_East", b4, new Vector3(bc.x, 1.0f, bc.z) + r * 0.6f);

        // ---------- story cameras ----------
        StoryCam(cams, "Cam_D02_Opening", V(-152f, 15f, -126f), V(-130f, 0f, -102f), 50f);
        StoryCam(cams, "Cam_D02_Closing", V(-131f, 19f, -82f), V(-142.8f, 1.5f, -96.5f), 46f);

        Physics.SyncTransforms(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "Day 2 storyboard applied; box " + bc.ToString("F1") + " front face " + frontFace.ToString("F2") + " east face " + eastFace.ToString("F2") + " floor y " + fy.ToString("F2");
    }

    // a small scratched symbol made of thin blocks, facing along `normal`
    static Transform Glyph(Transform parent, string name, Vector3 at, Vector3 normal, int kind, Material m, float depth)
    {
        var g = Group(name, parent); g.position = at; g.rotation = Quaternion.LookRotation(normal); g.localScale = Vector3.one * 0.7f;
        void Bar(Vector3 local, Vector3 size, float roll) { var p = Prim(PrimitiveType.Cube, "Bar", g, Vector3.zero, size, Quaternion.identity, m); p.transform.localPosition = local; p.transform.localRotation = Quaternion.Euler(0, 0, roll); p.transform.localScale = new Vector3(size.x, size.y, depth); p.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        switch (kind)
        {
            case 0: for (int i = -1; i <= 1; i++) Bar(new Vector3(i * 0.07f, 0, 0), new Vector3(0.025f, 0.26f, 0), 0); Bar(new Vector3(0, 0.17f, 0), new Vector3(0.06f, 0.06f, 0), 45f); break;
            case 1: Bar(Vector3.zero, new Vector3(0.28f, 0.03f, 0), 0); Bar(Vector3.zero, new Vector3(0.03f, 0.28f, 0), 0); break;
            case 2: for (int i = 0; i < 4; i++) Bar(new Vector3((i - 1.5f) * 0.07f, (i % 2 == 0 ? 0.06f : -0.06f), 0), new Vector3(0.1f, 0.028f, 0), i % 2 == 0 ? 55f : -55f); break;
            case 3: Bar(new Vector3(0, -0.1f, 0), new Vector3(0.3f, 0.03f, 0), 0); Bar(new Vector3(-0.075f, 0.02f, 0), new Vector3(0.3f, 0.03f, 0), 62f); Bar(new Vector3(0.075f, 0.02f, 0), new Vector3(0.3f, 0.03f, 0), -62f); break;
            case 4: for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Bar(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.12f, new Vector3(0.1f, 0.03f, 0), a * Mathf.Rad2Deg + 90f); } Bar(Vector3.zero, new Vector3(0.05f, 0.05f, 0), 0); break;
            default: Bar(new Vector3(0, 0, 0), new Vector3(0.3f, 0.03f, 0), 0); Bar(new Vector3(0.1f, 0.06f, 0), new Vector3(0.12f, 0.03f, 0), -40f); Bar(new Vector3(0.1f, -0.06f, 0), new Vector3(0.12f, 0.03f, 0), 40f); break;
        }
        return g;
    }

}
#endif
