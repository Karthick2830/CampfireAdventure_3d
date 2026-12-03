#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using CampfireAdventure.CameraSystem;
using CampfireAdventure.Gathering;
using CampfireAdventure.Player;
using CampfireAdventure.Story;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Wires the Day 1 mechanics into the greybox world: navigation mesh, story character, first-person view with
// its arms and legs, the action of each moment, episode data and runner.
// Re-runnable. Needs the Day 1 storyboard layout (Tools/Environment Art/Detail Day 1 Storyboard).
public static class StorySetupDay01
{
    const string PlayerPrefab = "Assets/_Project/Prefabs/Characters/Player.prefab";
    const string NavAsset = "Assets/_Project/Scenes/Greybox/NavMesh_CampfireWorld_Greybox.asset";
    const string MeshFolder = "Assets/_Project/Art/Meshes/Story";
    const float ArmScale = 1.9f, LegScale = 2.7f; // the character's limbs are short; in first person they are lengthened

    [MenuItem("Tools/Story/Set Up Day 1 Mechanics")]
    public static string Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "CampfireWorld_Greybox") return "open CampfireWorld_Greybox first";
        var day = GameObject.Find("Chapter_01_Campsite").transform.Find("Day_01_PicnicEnds");
        var story = day.Find("Story_Beats"); if (story == null) return "build the Day 1 storyboard layout first";
        string backup = scene.path.Replace(".unity", "_PreStoryMechanics_Backup.unity");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(scene.path, backup);

        var navigationRoot = Root(scene, "Navigation").transform;
        var capsule = navigationRoot.Find("GreyboxTestPlayer").gameObject;
        var spawn = navigationRoot.Find("PlayerSpawn_Day01");
        var existing = navigationRoot.Find("StoryPlayer"); if (existing) Object.DestroyImmediate(existing.gameObject);

        // ---------- navigation mesh (baked with both characters out of the way) ----------
        capsule.SetActive(false);
        StorySetupSolids.Apply(); // posts, fence panels and crates are solid, so the character walks round them
        var surfaceT = navigationRoot.Find("Story_NavMesh");
        if (surfaceT == null) { surfaceT = new GameObject("Story_NavMesh").transform; surfaceT.SetParent(navigationRoot, false); }
        var surface = surfaceT.GetComponent<NavMeshSurface>(); if (surface == null) surface = surfaceT.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        var data = surface.navMeshData;
        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(NavAsset) != null) AssetDatabase.DeleteAsset(NavAsset);
        surface.RemoveData();
        AssetDatabase.CreateAsset(data, NavAsset);
        surface.navMeshData = data; surface.AddData(); EditorUtility.SetDirty(surface);

        // ---------- the story character ----------
        var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab), navigationRoot);
        player.name = "StoryPlayer";
        player.transform.SetPositionAndRotation(new Vector3(spawn.position.x, 0.05f, spawn.position.z), Quaternion.identity);
        var carried = player.GetComponent<CarriedResourcesView>(); if (carried) carried.enabled = false; // campfire-game inventory only
        foreach (var c in player.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        var agent = player.GetComponent<NavMeshAgent>(); agent.speed = 3.2f; agent.acceleration = 14f; agent.enabled = false; // an easy walking pace for the first-person view
       
        var poses = player.AddComponent<ExercisePoseAnimator>();
        var animator = player.GetComponentInChildren<Animator>(); Set(poses, "animator", animator);
        var body = player.GetComponentInChildren<SkinnedMeshRenderer>();
        var backpack = player.GetComponentsInChildren<Transform>(true).First(t => t.name == "Backpack").gameObject;

        backpack.transform.position += player.transform.forward * 0.17f; // the campfire game's backpack sits clear of the back
        var cam = Root(scene, "Camera").transform.Find("Cam_Iso_Player").GetComponent<Camera>();
        var follow = cam.GetComponent<IsometricCameraController>(); Set(follow, "target", player.transform);

        // ---------- Day 1 episode data ----------
        var episode = day.GetComponent<DayEpisode>(); if (episode == null) episode = day.gameObject.AddComponent<DayEpisode>();
        episode.dayNumber = 1; episode.dayTitle = "The Picnic Ends"; episode.spawn = spawn;

        Transform T(string n) { return Need(story, n); }
        Transform S(string n) { return T("Interaction_Spots/" + n); }
        GameObject G(string n) { return T(n).gameObject; }
        Camera Shot(string n) { return Need(day, "Story_Cameras/Cam_D01_" + n).GetComponent<Camera>(); }
        GameObject[] Many(params string[] names) { return names.Select(G).ToArray(); }

        const string B2 = "Beat2_ArmRaise_HangingBackpack/", B3 = "Beat3_Squat_PicnicSupplies/", B4 = "Beat4_SideBend_BrokenVehicle/",
            B5 = "Beat5_LegRaise_BlockedTrail/", B6 = "Beat6_JumpingJacks_TrailLantern/";

        // what the hands and feet do in each moment
        var reach = AddAction<BackpackReachAction>(T("Beat2_ArmRaise_HangingBackpack"),
            ("standSpot", S("Spot_Beat2_ReachBackpack")), ("hangingGroup", T(B2 + "Hanging_Backpack")), ("bag", T(B2 + "Hanging_Backpack/Backpack")),
            ("strap", T(B2 + "Hanging_Backpack/Strap")), ("bagOnBlanket", T(B3 + "Bag_On_Blanket")));
        var gather = AddAction<GatherSuppliesAction>(T("Beat3_Squat_PicnicSupplies"), ("bag", T(B3 + "Bag_On_Blanket")));
        List(gather, "supplies", new[] { "Pickup_Supply_1_Bottle", "Pickup_Supply_3_Bread", "Pickup_Supply_4_Fruit", "Pickup_Supply_5_Flask", "Pickup_Supply_2_Plates" }
            .Select(n => (Object)T(B3 + n)).ToArray());
        // the bag is picked up again beside the vehicle and put on there, before the walk to the trail
        var shoulder = AddAction<ShoulderBagAction>(T("Beat4_SideBend_BrokenVehicle"), ("standSpot", S("Spot_Beat4_BagStand")), ("bag", T(B3 + "Bag_On_Blanket")));
        var vehicle = AddAction<VehicleCheckAction>(T("Beat4_SideBend_BrokenVehicle"),
            ("bag", T(B3 + "Bag_On_Blanket")), ("bagDown", T(B4 + "Bag_Down")), ("shoulder", shoulder),
            ("leftSpot", S("Spot_Beat4_LookLeft")), ("rightSpot", S("Spot_Beat4_LookRight")), ("frontSpot", S("Spot_Beat4_Front")),
            ("leftWindow", T(B4 + "Vehicle_Left_Window")), ("rightWindow", T(B4 + "Vehicle_Right_Window")), ("engine", T(B4 + "Vehicle_Engine")),
            ("hoodHinge", T(B4 + "Engine_Bay/Hood_Hinge")), ("hoodEdge", T(B4 + "Engine_Bay/Hood_Hinge/Hood_Edge")), ("smoke", G(B4 + "Engine_Trouble")),
            ("phone", T(B4 + "Phone")), ("searchingScreen", G(B4 + "Phone/Searching")), ("noSignalScreen", G(B4 + "Phone/No_Signal")), ("trailPoint", T(B4 + "Trail_Gaze")));
        var step = AddAction<StepOverAction>(T("Beat5_LegRaise_BlockedTrail"), ("startSpot", S("Spot_Beat5_StepStart")), ("endSpot", S("Spot_Beat5_StepEnd")));
        var stepData = new SerializedObject(step); var obstacles = stepData.FindProperty("obstacles"); obstacles.arraySize = 3;
        var sizes = new[] { new Vector2(0.24f, 0.44f), new Vector2(0.34f, 0.22f), new Vector2(0.22f, 0.4f) }; // half depth, height
        for (int i = 0; i < 3; i++)
        {
            var o = obstacles.GetArrayElementAtIndex(i);
            o.FindPropertyRelative("middle").objectReferenceValue = T(B5 + "Step_" + (i + 1));
            o.FindPropertyRelative("halfDepth").floatValue = sizes[i].x; o.FindPropertyRelative("height").floatValue = sizes[i].y;
        }
        stepData.ApplyModifiedPropertiesWithoutUndo();
        var jacks = AddAction<JumpingJacksAction>(T("Beat6_JumpingJacks_TrailLantern"), ("standSpot", S("Spot_Beat6_JumpingJacks")), ("lantern", T(B6 + "Trail_Lantern/Lantern_Gaze")));

        episode.beats = new List<StoryBeat>
        {
            new StoryBeat { kind = BeatKind.Opening, title = "The picnic ends", shot = Shot("Opening"), spots = new[] { S("Spot_Beat1_Opening") },
                caption = "The picnic is over. You walk over to the vehicle - but first, there is packing to do." },
            new StoryBeat { kind = BeatKind.Exercise, exercise = ExerciseType.ArmRaise, reps = 5, title = "The hanging backpack", action = reach,
                caption = "Your backpack is hanging from a branch. Reach up and pull it down.", doneText = "Got it. The bag is down on the blanket." },
            new StoryBeat { kind = BeatKind.Exercise, exercise = ExerciseType.Squat, reps = 5, title = "Pack the picnic", action = gather,
                caption = "Squat down, pick up the picnic things and put them in the bag.", doneText = "Everything is packed. Pick up the bag - it comes with you to the vehicle." },
            new StoryBeat { kind = BeatKind.Exercise, exercise = ExerciseType.SideBend, reps = 6, title = "The engine will not start", action = vehicle,
                caption = "Carry the bag to the vehicle, set it down and check it: bend and look in from both sides, then under the bonnet.",
                doneText = "It cannot be driven, and the phone has no signal. An old trail leads into the forest - time to walk." },
            new StoryBeat { kind = BeatKind.Exercise, exercise = ExerciseType.LegRaise, reps = 6, title = "The blocked trail", action = step,
                caption = "Logs and camping gear block the trail. Lift your legs and step over them.", doneText = "You are over. The trail gate is just ahead." },
            new StoryBeat { kind = BeatKind.Exercise, exercise = ExerciseType.JumpingJacks, reps = 6, title = "The trail lantern", action = jacks,
                caption = "The forest is getting dim. Jump to wake the trail lantern.", doneText = "The lantern glows and lights the path into the forest.",
                showPerRep = Many(B6 + "Trail_Lantern/Trail_Light_Lit", B6 + "Path_Lights/Path_Light_1", B6 + "Path_Lights/Path_Light_2", B6 + "Path_Lights/Path_Light_3", B6 + "Path_Lights/Path_Light_4", B6 + "Path_Lights/Path_Light_5") },
            new StoryBeat { kind = BeatKind.Closing, title = "The journey begins", shot = Shot("Closing"),
                spots = new[] { S("Spot_Beat7_LookBack"), S("Spot_Beat7_ForestTrail") },
                caption = "With the backpack on your shoulders, you look back at the campsite one last time.",
                doneText = "The journey begins. The forest trail is the next destination." },
        };
        EditorUtility.SetDirty(episode);

        // ---------- first-person view, character staging and runner ----------
        var host = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Story"); if (host != null) Object.DestroyImmediate(host);
        host = new GameObject("Story");
        var keys = host.AddComponent<KeyboardExerciseSource>(); var overlay = host.AddComponent<StoryOverlay>();
        var stage = host.AddComponent<StoryStage>(); var runner = host.AddComponent<DayEpisodeRunner>(); var hud = host.AddComponent<ExerciseHud>(); var complete = host.AddComponent<DayCompleteScreen>();
        var (viewCamera, rig, limbs) = BuildFirstPerson(host.transform, player.transform, body, cam);

        Set(stage, "navigation", player.GetComponent<AutoNavigationController>()); Set(stage, "agent", agent); Set(stage, "body", body);
        Set(stage, "carriedBackpack", backpack); Set(stage, "followCamera", cam); Set(stage, "follow", follow);
        Set(stage, "viewCamera", viewCamera); Set(stage, "view", rig); Set(stage, "limbs", limbs); Set(stage, "overlay", overlay);
        Set(runner, "episode", episode); Set(runner, "stage", stage); Set(runner, "poses", poses); Set(runner, "overlay", overlay); Set(runner, "hud", hud); Set(runner, "completeScreen", complete);
        List(runner, "inputSources", keys);
        backpack.SetActive(false);

        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);

        // every spot must be reachable on foot from the spawn
        var off = new List<string>(); var path = new NavMeshPath();
        NavMesh.SamplePosition(spawn.position, out var start, 2f, NavMesh.AllAreas);
        foreach (Transform t in story.Find("Interaction_Spots"))
        {
            bool ok = NavMesh.SamplePosition(t.position, out var hit, 1.5f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(start.position, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            float gap = ok ? Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(hit.position.x, hit.position.z)) : -1f;
            if (!ok || gap > 0.3f) off.Add(t.name + (ok ? " snaps " + gap.ToString("F2") : " unreachable"));
        }
        return "Day 1 mechanics ready; navmesh vertices=" + NavMesh.CalculateTriangulation().vertices.Length + "; spot problems: " + (off.Count == 0 ? "none" : string.Join(", ", off));
    }

    // The eye-level camera, with arms and legs cut from the character's own model.
    static (Camera, FirstPersonRig, FirstPersonLimbs) BuildFirstPerson(Transform host, Transform player, SkinnedMeshRenderer body, Camera main)
    {
        var root = new GameObject("FirstPerson").transform; root.SetParent(host, false);

        var cameraObject = new GameObject("Cam_FirstPerson"); cameraObject.transform.SetParent(root, false);
        var camera = cameraObject.AddComponent<Camera>(); camera.fieldOfView = 64f; camera.nearClipPlane = 0.03f; camera.farClipPlane = 600f;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = main.backgroundColor;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var rig = cameraObject.AddComponent<FirstPersonRig>(); Set(rig, "body", player);

        var limbs = root.gameObject.AddComponent<FirstPersonLimbs>(); Set(limbs, "view", camera); Set(limbs, "body", player);
        var source = player.GetComponentInChildren<Animator>().transform;

        // arms: hung from the camera
        var arms = ViewModel("Arms_View", source, cameraObject.transform, ArmScale, out var armBone);
        Cut(arms, body, "Story_Arms", new Transform[0], armBone(HumanBodyBones.LeftShoulder), armBone(HumanBodyBones.RightShoulder));
        Set(limbs, "armsModel", arms);
        foreach (var left in new[] { true, false })
        {
            var hand = armBone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            var grip = hand.Find(left ? "L_hand_grap_point" : "R_hand_grap_point");
            string p = left ? "leftArm." : "rightArm.";
            Set(limbs, p + "upper", armBone(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm));
            Set(limbs, p + "lower", armBone(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm));
            Set(limbs, p + "end", hand); Set(limbs, p + "grip", grip);
        }

        // legs: stood under the character
        var legs = ViewModel("Legs_View", source, root, LegScale, out var legBone);
        Cut(legs, body, "Story_Legs", new[] { legBone(HumanBodyBones.Hips), legBone(HumanBodyBones.Spine) }, legBone(HumanBodyBones.LeftUpperLeg), legBone(HumanBodyBones.RightUpperLeg));
        var hips = legBone(HumanBodyBones.Hips); var leftFoot = legBone(HumanBodyBones.LeftFoot);
        Set(limbs, "legsModel", legs); Set(limbs, "hips", hips);
        foreach (var left in new[] { true, false })
        {
            string p = left ? "leftLeg." : "rightLeg.";
            Set(limbs, p + "upper", legBone(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg));
            Set(limbs, p + "lower", legBone(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg));
            Set(limbs, p + "end", legBone(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot));
        }
        var so = new SerializedObject(limbs);
        so.FindProperty("hipHeight").floatValue = (hips.position.y - legs.position.y) * 0.97f;
        so.FindProperty("ankleHeight").floatValue = leftFoot.position.y - legs.position.y;
        so.ApplyModifiedPropertiesWithoutUndo();
        legs.gameObject.SetActive(false);
        cameraObject.SetActive(false);
        return (camera, rig, limbs);
    }

    // A bare copy of the character's skeleton and mesh, without its animator, scripts or props.
    static Transform ViewModel(string name, Transform source, Transform parent, float scale, out System.Func<HumanBodyBones, Transform> bone)
    {
        var copy = Object.Instantiate(source.gameObject, parent); copy.name = name;
        copy.transform.localPosition = Vector3.zero; copy.transform.localRotation = Quaternion.identity; copy.transform.localScale = Vector3.one * scale;
        var animator = copy.GetComponent<Animator>();
        var bones = new Dictionary<HumanBodyBones, Transform>();
        foreach (HumanBodyBones b in System.Enum.GetValues(typeof(HumanBodyBones)))
            if (b != HumanBodyBones.LastBone) bones[b] = animator.GetBoneTransform(b);
        foreach (var script in copy.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(script);
        Object.DestroyImmediate(animator);
        foreach (var extra in copy.GetComponentsInChildren<Transform>(true).Where(t => t != null && (t.name == "Carried" || t.name == "AxeProp")).ToArray())
            Object.DestroyImmediate(extra.gameObject);
        bone = b => bones[b];
        return copy.transform;
    }

    // Keeps only the triangles skinned to the `alone` bones and to `branches` with their children, saved as a new mesh asset.
    static void Cut(Transform model, SkinnedMeshRenderer original, string name, Transform[] alone, params Transform[] branches)
    {
        var renderer = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
        var mesh = original.sharedMesh;
        var wanted = new HashSet<int>();
        for (int i = 0; i < renderer.bones.Length; i++)
        {
            var b = renderer.bones[i];
            if (alone.Contains(b) || branches.Any(r => b.IsChildOf(r))) wanted.Add(i);
        }
        var weights = mesh.boneWeights;
        bool Keep(int v)
        {
            var w = weights[v]; float sum = 0f;
            if (wanted.Contains(w.boneIndex0)) sum += w.weight0;
            if (wanted.Contains(w.boneIndex1)) sum += w.weight1;
            if (wanted.Contains(w.boneIndex2)) sum += w.weight2;
            if (wanted.Contains(w.boneIndex3)) sum += w.weight3;
            return sum > 0.5f;
        }
        var cut = new Mesh { name = name, vertices = mesh.vertices, normals = mesh.normals, tangents = mesh.tangents, uv = mesh.uv, colors32 = mesh.colors32, boneWeights = weights, bindposes = mesh.bindposes, subMeshCount = mesh.subMeshCount };
        for (int sub = 0; sub < mesh.subMeshCount; sub++)
        {
            var tris = mesh.GetTriangles(sub); var kept = new List<int>();
            for (int i = 0; i < tris.Length; i += 3)
                if (Keep(tris[i]) && Keep(tris[i + 1]) && Keep(tris[i + 2])) { kept.Add(tris[i]); kept.Add(tris[i + 1]); kept.Add(tris[i + 2]); }
            cut.SetTriangles(kept, sub);
        }
        cut.RecalculateBounds();
        if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/_Project/Art/Meshes", "Story");
        string path = MeshFolder + "/" + name + ".asset";
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved == null) { AssetDatabase.CreateAsset(cut, path); saved = cut; }
        else { EditorUtility.CopySerialized(cut, saved); Object.DestroyImmediate(cut); }
        renderer.sharedMesh = saved; renderer.sharedMaterials = original.sharedMaterials;
        renderer.updateWhenOffscreen = true; renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    internal static TAction AddAction<TAction>(Transform host, params (string property, Object value)[] values) where TAction : StoryAction
    {
        var action = host.GetComponent<TAction>(); if (action == null) action = host.gameObject.AddComponent<TAction>();
        foreach (var (property, value) in values) Set(action, property, value);
        return action;
    }

    internal static void List(Object target, string property, params Object[] values)
    {
        var so = new SerializedObject(target); var array = so.FindProperty(property); array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("Tools/Story/Switch Between Story Player And Test Capsule")]
    public static string TogglePlayer()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var navigationRoot = Root(scene, "Navigation").transform;
        var capsule = navigationRoot.Find("GreyboxTestPlayer").gameObject; var player = navigationRoot.Find("StoryPlayer").gameObject;
        bool toCapsule = !capsule.activeSelf;
        capsule.SetActive(toCapsule); player.SetActive(!toCapsule);
        scene.GetRootGameObjects().First(g => g.name == "Story").SetActive(!toCapsule);
        var follow = Root(scene, "Camera").transform.Find("Cam_Iso_Player").GetComponent<IsometricCameraController>();
        Set(follow, "target", toCapsule ? capsule.transform : player.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        string now = toCapsule ? "test capsule (free roam)" : "story character (Day 1 episode)";
        Debug.Log("Play mode now uses the " + now + ".");
        return now;
    }

    internal static GameObject Root(UnityEngine.SceneManagement.Scene scene, string name) { return scene.GetRootGameObjects().First(g => g.name == name); }

    internal static Transform Need(Transform parent, string path)
    {
        var t = parent.Find(path);
        if (t == null) throw new System.InvalidOperationException("Missing " + path + " under " + parent.name);
        return t;
    }

    internal static void Set(Object target, string property, Object value)
    {
        var so = new SerializedObject(target); var p = so.FindProperty(property);
        if (p == null) throw new System.InvalidOperationException(target.GetType().Name + " has no field " + property);
        p.objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
