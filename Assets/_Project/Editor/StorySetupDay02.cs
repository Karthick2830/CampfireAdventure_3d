#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using CampfireAdventure.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using static StorySetupDay01;

// Wires the Day 2 mechanics into the story runner built by "Set Up Day 1 Mechanics": the action of each moment, the
// episode data and its place in the runner's list of days. Needs the Day 2 layout (Tools/Environment Art/Detail Day 2 Storyboard).
// Re-runnable. "Tools/Story/Set Up All Days" runs Day 1 and then Day 2.
public static class StorySetupDay02
{
    [MenuItem("Tools/Story/Set Up All Days")]
    public static string ApplyAll() { return StorySetupDay01.Apply() + "\n" + Apply(); }

    [MenuItem("Tools/Story/Set Up Day 2 Mechanics")]
    public static string Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "CampfireWorld_Greybox") return "open CampfireWorld_Greybox first";
        var chapter = GameObject.Find("Chapter_01_Campsite").transform;
        var day = chapter.Find("Day_02_ForgottenCampsite"); var story = day.Find("Story_Beats"); if (story == null) return "build the Day 2 storyboard layout first";
        var host = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Story"); if (host == null) return "run Set Up Day 1 Mechanics first";
        var runner = host.GetComponent<DayEpisodeRunner>();
        var day1 = chapter.Find("Day_01_PicnicEnds").GetComponent<DayEpisode>(); if (day1 == null) return "Day 1 episode missing";

        Transform T(string n) { return Need(story, n); }
        Transform S(string n) { return T("Interaction_Spots/" + n); }
        GameObject G(string n) { return T(n).gameObject; }
        Camera Shot(string n) { return Need(day, "Story_Cameras/Cam_D02_" + n).GetComponent<Camera>(); }

        const string B2 = "Beat2_ArmRaise_TangledRope/", B3 = "Beat3_Squat_ScatteredCamp/", B4 = "Beat4_SideBend_StorageBox/",
            B5 = "Beat5_LegRaise_BrokenFloor/", B6 = "Beat6_JumpingJacks_CheckpointLantern/", B7 = "Beat7_Closing_StorageBox/";

        var rope = AddAction<RopePullAction>(T("Beat2_ArmRaise_TangledRope"),
            ("standSpot", S("Spot_Beat2_Rope")), ("rope", T(B2 + "Rope")), ("prize", T(B2 + "Lantern")), ("tangle", T(B2 + "Tangle")), ("droppedCoil", T(B2 + "Dropped_Rope_Coil")));

        var collect = AddAction<CollectItemsAction>(T("Beat3_Squat_ScatteredCamp"), ("startSpot", S("Spot_Beat3_Crate")), ("dropPoint", T(B3 + "Collect_Point")));
        List(collect, "items", new[] { "Pickup_Item_1_Pan", "Pickup_Item_2_Book", "Pickup_Item_3_Bucket", "Pickup_Item_4_Pot", "Pickup_Item_5_PotLid" }.Select(n => (Object)T(B3 + n)).ToArray());

        var inspect = AddAction<InspectBoxAction>(T("Beat4_SideBend_StorageBox"));
        List(inspect, "standSpots", S("Spot_Beat4_Front"), S("Spot_Beat4_East"));
        List(inspect, "faceTargets", T(B4 + "Face_Front"), T(B4 + "Face_East"));
        List(inspect, "marks", Enumerable.Range(1, 6).Select(i => (Object)T(B4 + "Markings/Mark_" + i)).ToArray());

        var steps = AddAction<StepOverAction>(T("Beat5_LegRaise_BrokenFloor"), ("startSpot", S("Spot_Beat5_StepStart")), ("endSpot", S("Spot_Beat5_StepEnd")), ("prize", T(B5 + "Key")));
        var stepData = new SerializedObject(steps); var obstacles = stepData.FindProperty("obstacles"); obstacles.arraySize = 3;
        for (int i = 0; i < 3; i++)
        {
            var o = obstacles.GetArrayElementAtIndex(i);
            o.FindPropertyRelative("middle").objectReferenceValue = T(B5 + "Step_" + (i + 1));
            o.FindPropertyRelative("halfDepth").floatValue = 0.3f; o.FindPropertyRelative("height").floatValue = 0.1f;
            o.FindPropertyRelative("boards").objectReferenceValue = T(B5 + "Gap_" + (i + 1) + "_Boards");
            o.FindPropertyRelative("debris").objectReferenceValue = G(B5 + "Gap_" + (i + 1) + "_Debris");
        }
        stepData.ApplyModifiedPropertiesWithoutUndo();

        var jacks = AddAction<JumpingJacksAction>(T("Beat6_JumpingJacks_CheckpointLantern"), ("standSpot", S("Spot_Beat6_Jacks")), ("lantern", T(B6 + "Camp_Lantern/Lantern_Gaze")),
            ("carriedLantern", T(B2 + "Lantern")), ("hangPoint", T(B6 + "Camp_Lantern/Lantern_Hang")), ("hangStand", S("Spot_Beat6_Hang")));

        var open = AddAction<OpenBoxAction>(T("Beat7_Closing_StorageBox"),
            ("standSpot", S("Spot_Beat4_Front")), ("key", T(B5 + "Key")), ("lockPoint", T(B4 + "Lock_Point")),
            ("lid", T(B7 + "Lid_Cover")), ("hinge", T(B7 + "Lid_Hinge")), ("lidEdge", T(B7 + "Lid_Hinge/Lid_Edge")),
            ("note", T(B7 + "Note")), ("scroll", T(B7 + "Note_Scroll")), ("noteSpot", T(B7 + "Note_Spot")));

        // ---------- Day 2 episode ----------
        var episode = day.GetComponent<DayEpisode>(); if (episode == null) episode = day.gameObject.AddComponent<DayEpisode>();
        episode.dayNumber = 2; episode.dayTitle = "The Forgotten Campsite"; episode.spawn = S("Spot_Spawn");
        // evening: the sun is low and red, the sky deep dusk, so lighting a lantern makes sense
        // the pines on the near side hide the character from the usual camera, so Day 2 is seen from the other side
        episode.overrideCameraYaw = true; episode.cameraYaw = 225f;
        episode.atmosphere = new DayAtmosphere
        {
            enabled = true, sunEuler = new Vector3(11f, 118f, 0f), sunColor = new Color(1f, 0.52f, 0.26f), sunIntensity = 2.5f,
            ambientSky = new Color(0.42f, 0.35f, 0.55f), ambientEquator = new Color(0.58f, 0.4f, 0.38f), ambientGround = new Color(0.26f, 0.2f, 0.2f),
            background = new Color(0.5f, 0.32f, 0.4f),
        };
        episode.beats = new List<StoryBeat>
        {
            new StoryBeat { kind = BeatKind.Opening, title = "The forgotten campsite", shot = Shot("Opening"), spots = new[] { S("Spot_Beat1_Opening") },
                caption = "You enter a quiet clearing. An old tent, scattered camping gear and a locked storage box - someone left in a hurry." },
            new StoryBeat { kind = BeatKind.Exercise, exercise = ExerciseType.ArmRaise, reps = 5, title = "The tangled rope", action = rope,
                caption = "An old lantern hangs from a tree, tangled in a rope. Reach up and haul it down.", doneText = "The old lantern comes free. You clip it to your pack." },
            new StoryBeat { kind = BeatKind.Exercise, exercise = ExerciseType.Squat, reps = 5, title = "Scattered belongings", action = collect,
                caption = "Squat down and pick up the things scattered around the tent. Put them in the crate.", doneText = "Everything is back in the crate. Only the storage box is still locked." },
            new StoryBeat { kind = BeatKind.Exercise, exercise = ExerciseType.SideBend, reps = 6, title = "Strange markings", action = inspect,
                caption = "Lean in and look closely at the markings scratched into the storage box.", doneText = "The marks glow faintly. The box is locked - you will need a key.",
                showPerRep = Enumerable.Range(1, 6).Select(i => G(B4 + "Markings_Lit/Mark_Lit_" + i)).ToArray() },
            new StoryBeat { kind = BeatKind.Exercise, exercise = ExerciseType.LegRaise, reps = 6, title = "The broken floor", action = steps,
                caption = "The old shelter floor looks solid - but it is rotten. Lift your legs and step carefully: the boards will give way.", doneText = "Safely across. A rusty key was hanging on the post - it might open the box." },
            new StoryBeat { kind = BeatKind.Exercise, exercise = ExerciseType.JumpingJacks, reps = 6, title = "The checkpoint lantern", action = jacks,
                caption = "Hang the old lantern on the trail post, then jump to shake it back to life.", doneText = "The lantern flickers weakly, but it is not enough to light the path - yet.",
                showPerRep = new[] { G(B6 + "Camp_Lantern/Flicker_1_Weak"), G(B6 + "Camp_Lantern/Flicker_2_Strong") } },
            new StoryBeat { kind = BeatKind.Closing, title = "The note in the box", shot = Shot("Closing"), action = open,
                spots = new[] { S("Spot_Beat7_LookBack"), S("Spot_Beat7_Trail") },
                actionCaption = "Go back to the storage box and unlock it with the rusty key.",
                caption = "The note points towards the wooden bridge. You walk back to the lantern, your checkpoint for today.",
                doneText = "Night is falling, and the lantern glows steadily at last. Checkpoint reached - progress saved.",
                showAtEnd = new[] { G(B6 + "Camp_Lantern/Flicker_3_Steady") } },
        };
        EditorUtility.SetDirty(episode);

        List(runner, "episodes", day1, episode);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);

        // every spot must be reachable on foot from the spawn
        var off = new List<string>(); var path = new NavMeshPath();
        NavMesh.SamplePosition(episode.spawn.position, out var start, 2f, NavMesh.AllAreas);
        foreach (Transform t in story.Find("Interaction_Spots"))
        {
            bool ok = NavMesh.SamplePosition(t.position, out var hit, 1.5f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(start.position, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            float gap = ok ? Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(hit.position.x, hit.position.z)) : -1f;
            if (!ok || gap > 0.3f) off.Add(t.name + (ok ? " snaps " + gap.ToString("F2") : " unreachable"));
        }
        return "Day 2 mechanics ready; spot problems: " + (off.Count == 0 ? "none" : string.Join(", ", off));
    }
}
#endif
