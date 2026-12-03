using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Authors the story movements as real humanoid AnimationClips (assets in Animations/Story) so they can be opened and
/// edited in the Animation window. Each clip is a handful of key poses, written as bone rotations on the character's
/// rig and stored as muscle keys. The movements are one repetition long (1 second); the story plays them faster or slower.
/// </summary>
public static class StoryClipBuilder
{
    public const string Dir = "Assets/_Project/Animations/Characters/Brady_Story";
    public const string ControllerPath = "Assets/_Project/Animations/Characters/Brady_Character.controller";
    public const string BradyDir = "Assets/_Project/Animations/Characters/Brady/";
    public const string BradyModel = BradyDir + "Ch09_nonPBR@Breathing Idle.fbx";

    // the clips that came with Brady, copied into the story folder under the names the story uses
    private static readonly (string source, string name, bool loop)[] Provided =
    {
        ("Breathing Idle", "Idle", true), ("Running", "Run", true),
        ("Jumping Jacks", "Ex_JumpingJacks", false), ("Texting While Standing", "Act_PhoneCheck", false),
        ("Picking Up", "Pickup", false), ("Walking", "Ex_LegRaise", false), ("Turn To Running", "TurnToRun", false),
    };

    // ---------------------------------------------------------------- the rig used while authoring

    public sealed class Rig
    {
        public GameObject go; public Animator an; public AnimationClip idle;
        public Transform hips, spine, chest, head, rArm, lArm, rElbow, lElbow, rHand, lHand, rLeg, lLeg, rKnee, lKnee, rFoot, lFoot, rToe, lToe;
        public Vector3 right, forward, up;
        public float footBase, lift, unitsToMetres = 1f;

        /// <summary>Height of the lowest point of the feet (ankles and toes).</summary>
        public float Lowest()
        {
            float low = Mathf.Min(rFoot.position.y, lFoot.position.y);
            if (rToe != null) low = Mathf.Min(low, rToe.position.y);
            if (lToe != null) low = Mathf.Min(low, lToe.position.y);
            return low;
        }

        public void Rest()
        {
            idle.SampleAnimation(go, 0f);
            footBase = Lowest(); lift = 0f;
        }
        public static void Rot(Transform bone, float degrees, Vector3 axis) { if (bone != null) bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation; }
        public void Pitch(Transform bone, float degrees) => Rot(bone, degrees, right);    // negative: forward / up in front
        public void Roll(Transform bone, float degrees) => Rot(bone, degrees, forward);   // about the facing axis (sideways)
        public void Yaw(Transform bone, float degrees) => Rot(bone, degrees, up);
        /// <summary>Keeps the lowest foot on the floor after the legs were bent, plus an optional lift.</summary>
        public void Ground(float lift = 0f) { this.lift = lift; hips.position += up * (footBase - Lowest() + lift); }
    }

    private delegate void PoseFn(Rig r);

    private sealed class Clip
    {
        public string name; public float length = 1f; public bool loop;
        public List<(float t, PoseFn pose)> keys = new List<(float, PoseFn)>();
        public Clip(string n) { name = n; }
        public Clip Key(float t, PoseFn p) { keys.Add((t, p)); return this; }
    }

    // ---------------------------------------------------------------- the movements

    // 0 at rest, up to the full pose; every clip starts and ends at the idle stance
    private static void Rest(Rig r) { }

    private static List<Clip> Library()
    {
        var list = new List<Clip>();

        // ---- the five exercises (the side ones in left/right versions) ----
        list.Add(Rep("Ex_ArmRaise", ArmRaise));
        list.Add(Rep("Ex_Squat", Squat));
        list.Add(Rep("Ex_SideBend_L", (r, w) => SideBend(r, w, -1f)));
        list.Add(Rep("Ex_SideBend_R", (r, w) => SideBend(r, w, 1f)));
        // (the leg raise is Brady's own walk, in place: one leg and then the other)
        // (jumping jacks and the phone texting come with Brady)

        // ---- the hands-on moments of the story days ----
        list.Add(Rep("Act_ReachFloor", ReachFloor));       // picking something up off the ground
        list.Add(Rep("Act_ReachLow", ReachLow));           // picking something up from a crate, a blanket, a low shelf
        list.Add(Rep("Act_ReachFront", ReachFront));       // one hand out in front: a tin, a key, a mark on the wall
        list.Add(Rep("Act_ReachBoth", ReachBoth));         // both hands: the bag, the bonnet, the lid
        list.Add(Rep("Act_OpenLid", OpenLid));             // crouch a little and lift a lid or pull a wall panel
        list.Add(Rep("Act_Inspect", Inspect));             // lean in and rub or wipe a mark
        list.Add(Rep("Act_CarryUp", CarryUp));             // bring the item up in front of the chest
        list.Add(Rep("Act_ShoulderBag", ShoulderBag));     // swing the bag up on the shoulder
        list.Add(Rep("Act_PhoneSearch", PhoneSearch));     // hold the phone up high looking for a signal
        list.Add(Rep("Act_RopePull", RopePull));           // reach up, grab and pull down
        list.Add(Rep("Act_HangLantern", HangLantern));     // up on the toes, hang it high
        list.Add(Rep("Act_StepOver", StepOver));           // lift the knee and step across
        list.Add(Rep("Act_Cheer", Cheer));                 // arms up after a finished job
        return list;
    }

    // a rep: rest -> pose -> hold -> rest (weights 0, 0.75, 1, 1, 0.75, 0)
    private static Clip Rep(string name, Action<Rig, float> pose)
    {
        var c = new Clip(name);
        float[] t = { 0f, 0.22f, 0.42f, 0.62f, 0.82f, 1f };
        float[] w = { 0f, 0.8f, 1f, 1f, 0.8f, 0f };
        for (int i = 0; i < t.Length; i++) { float wi = w[i]; c.Key(t[i], r => pose(r, wi)); }
        return c;
    }

    private static void ArmRaise(Rig r, float w)
    {
        // both arms up beside the head, a little apart, head tipping back
        r.Pitch(r.rArm, -138f * w); r.Pitch(r.lArm, -138f * w);
        r.Roll(r.rArm, -26f * w); r.Roll(r.lArm, 26f * w);
        r.Pitch(r.chest, -8f * w); r.Pitch(r.head, -10f * w);
    }

    private static void Squat(Rig r, float w)
    {
        r.Pitch(r.spine, 20f * w);
        r.Pitch(r.rLeg, -76f * w); r.Pitch(r.lLeg, -76f * w);
        r.Pitch(r.rKnee, 110f * w); r.Pitch(r.lKnee, 110f * w);
        r.Pitch(r.rFoot, -34f * w); r.Pitch(r.lFoot, -34f * w);
        r.Pitch(r.rArm, -72f * w); r.Pitch(r.lArm, -72f * w);   // arms out in front for balance
        r.Pitch(r.head, -14f * w);
        r.Ground();
    }

    private static void SideBend(Rig r, float w, float side)
    {
        // side > 0 bends to the character's right; the far arm reaches over the head
        r.Roll(r.spine, 14f * side * w); r.Roll(r.chest, 16f * side * w);
        if (side > 0f) { r.Roll(r.lArm, -132f * w); r.Roll(r.rArm, 8f * w); }
        else { r.Roll(r.rArm, 132f * w); r.Roll(r.lArm, -8f * w); }
        r.Roll(r.head, -8f * side * w);
    }

    private static void LegRaise(Rig r, float w, bool right)
    {
        var leg = right ? r.rLeg : r.lLeg; var knee = right ? r.rKnee : r.lKnee; var foot = right ? r.rFoot : r.lFoot;
        r.Pitch(r.spine, -3f * w);
        r.Pitch(leg, -84f * w); r.Pitch(knee, 88f * w); r.Pitch(foot, 20f * w);
        r.Pitch(right ? r.lArm : r.rArm, -48f * w); r.Pitch(right ? r.rArm : r.lArm, 26f * w);   // arms swing opposite
        r.Ground();
    }

    private static Clip JumpingJacks()
    {
        // arms and legs out, with a hop at the open position, then closed again
        var c = new Clip("Ex_JumpingJacks");
        float[] t = { 0f, 0.15f, 0.3f, 0.5f, 0.65f, 0.8f, 1f };
        float[] open = { 0f, 0.6f, 1f, 1f, 0.5f, 0f, 0f };
        float[] hop = { 0f, 0.5f, 1f, 0.2f, 0.3f, 0f, 0f };
        for (int i = 0; i < t.Length; i++)
        {
            float w = open[i], h = hop[i];
            c.Key(t[i], r =>
            {
                r.Roll(r.rArm, 124f * w); r.Roll(r.lArm, -124f * w);
                r.Roll(r.rElbow, 6f * w); r.Roll(r.lElbow, -6f * w);
                r.Roll(r.rLeg, 20f * w); r.Roll(r.lLeg, -20f * w);
                r.Pitch(r.head, -6f * w);
                r.Ground(0.30f * h);
            });
        }
        return c;
    }

    private static void ReachFloor(Rig r, float w)
    {
        // knees bent, back tilted, right hand down to the ground in front of the feet
        r.Pitch(r.spine, 30f * w); r.Pitch(r.chest, 12f * w);
        r.Pitch(r.rLeg, -58f * w); r.Pitch(r.lLeg, -58f * w);
        r.Pitch(r.rKnee, 86f * w); r.Pitch(r.lKnee, 86f * w);
        r.Pitch(r.rFoot, -26f * w); r.Pitch(r.lFoot, -26f * w);
        r.Pitch(r.rArm, -62f * w); r.Pitch(r.rElbow, 14f * w);
        r.Pitch(r.lArm, 12f * w);
        r.Pitch(r.head, -26f * w);
        r.Ground();
    }

    private static void ReachLow(Rig r, float w)
    {
        r.Pitch(r.spine, 16f * w); r.Pitch(r.chest, 8f * w);
        r.Pitch(r.rLeg, -22f * w); r.Pitch(r.lLeg, -22f * w); r.Pitch(r.rKnee, 34f * w); r.Pitch(r.lKnee, 34f * w);
        r.Pitch(r.rFoot, -12f * w); r.Pitch(r.lFoot, -12f * w);
        r.Pitch(r.rArm, -52f * w); r.Pitch(r.rElbow, 20f * w);
        r.Pitch(r.head, -14f * w);
        r.Ground();
    }

    private static void ReachFront(Rig r, float w)
    {
        r.Pitch(r.spine, 8f * w);
        r.Pitch(r.rArm, -78f * w); r.Roll(r.rArm, -8f * w); r.Pitch(r.rElbow, 12f * w);
        r.Pitch(r.lArm, 10f * w);
        r.Pitch(r.head, -8f * w);
    }

    private static void ReachBoth(Rig r, float w)
    {
        r.Pitch(r.spine, 10f * w); r.Pitch(r.chest, 6f * w);
        r.Pitch(r.rArm, -76f * w); r.Pitch(r.lArm, -76f * w);
        r.Roll(r.rArm, -12f * w); r.Roll(r.lArm, 12f * w);
        r.Pitch(r.rElbow, 14f * w); r.Pitch(r.lElbow, 14f * w);
        r.Pitch(r.head, -8f * w);
    }

    private static void OpenLid(Rig r, float w)
    {
        r.Pitch(r.spine, 18f * w);
        r.Pitch(r.rLeg, -30f * w); r.Pitch(r.lLeg, -30f * w); r.Pitch(r.rKnee, 44f * w); r.Pitch(r.lKnee, 44f * w);
        r.Pitch(r.rFoot, -14f * w); r.Pitch(r.lFoot, -14f * w);
        r.Pitch(r.rArm, -60f * w); r.Pitch(r.lArm, -60f * w);
        r.Roll(r.rArm, -14f * w); r.Roll(r.lArm, 14f * w);
        r.Pitch(r.rElbow, 26f * w); r.Pitch(r.lElbow, 26f * w);
        r.Pitch(r.head, -18f * w);
        r.Ground();
    }

    private static void Inspect(Rig r, float w)
    {
        r.Pitch(r.spine, 14f * w); r.Pitch(r.chest, 8f * w); r.Roll(r.chest, 6f * w);
        r.Pitch(r.rArm, -58f * w); r.Pitch(r.rElbow, 52f * w);
        r.Pitch(r.lArm, 8f * w);
        r.Pitch(r.head, -22f * w);
    }

    private static void CarryUp(Rig r, float w)
    {
        r.Pitch(r.rArm, -46f * w); r.Pitch(r.lArm, -46f * w);
        r.Roll(r.rArm, -14f * w); r.Roll(r.lArm, 14f * w);
        r.Pitch(r.rElbow, 82f * w); r.Pitch(r.lElbow, 82f * w);
        r.Pitch(r.spine, -4f * w);
    }

    private static void ShoulderBag(Rig r, float w)
    {
        // both hands lift the bag, the right arm then loops it up over the shoulder
        r.Pitch(r.spine, 8f * w);
        r.Pitch(r.lArm, -66f * w); r.Pitch(r.lElbow, 40f * w);
        r.Pitch(r.rArm, -96f * w); r.Roll(r.rArm, 18f * w); r.Pitch(r.rElbow, 76f * w);
        r.Roll(r.spine, -6f * w);
        r.Pitch(r.head, -6f * w);
    }

    private static void PhoneCheck(Rig r, float w)
    {
        r.Pitch(r.rArm, -62f * w); r.Pitch(r.rElbow, 96f * w); r.Roll(r.rArm, 14f * w);
        r.Pitch(r.lArm, -20f * w); r.Pitch(r.lElbow, 40f * w);
        r.Pitch(r.head, 16f * w); r.Pitch(r.spine, 4f * w);
    }

    private static void PhoneSearch(Rig r, float w)
    {
        r.Pitch(r.rArm, -112f * w); r.Pitch(r.rElbow, 40f * w); r.Roll(r.rArm, 18f * w);
        r.Pitch(r.chest, -6f * w); r.Pitch(r.head, -24f * w);
        r.Pitch(r.lArm, 8f * w);
    }

    private static void RopePull(Rig r, float w)
    {
        // reach up for the rope (first half of the weight) then haul down: w goes 0 -> 1 in the pose, the pull is in Key times
        r.Pitch(r.rArm, -150f * w); r.Pitch(r.lArm, -150f * w);
        r.Roll(r.rArm, -10f * w); r.Roll(r.lArm, 10f * w);
        r.Pitch(r.chest, -10f * w); r.Pitch(r.head, -22f * w);
        r.Pitch(r.rLeg, -14f * w); r.Pitch(r.lLeg, -14f * w); r.Pitch(r.rKnee, 22f * w); r.Pitch(r.lKnee, 22f * w);
        r.Ground();
    }

    private static void HangLantern(Rig r, float w)
    {
        r.Pitch(r.rArm, -158f * w); r.Pitch(r.lArm, -150f * w);
        r.Roll(r.rArm, -8f * w); r.Roll(r.lArm, 14f * w);
        r.Pitch(r.chest, -12f * w); r.Pitch(r.head, -28f * w);
        r.Pitch(r.rFoot, 42f * w); r.Pitch(r.lFoot, 42f * w);   // up on the toes
        r.Ground(0.06f * w);
    }

    private static void StepOver(Rig r, float w)
    {
        r.Pitch(r.spine, 6f * w);
        r.Pitch(r.rLeg, -80f * w); r.Pitch(r.rKnee, 74f * w); r.Pitch(r.rFoot, 18f * w);
        r.Pitch(r.lArm, -36f * w); r.Pitch(r.rArm, 20f * w);
        r.Pitch(r.head, 10f * w);
        r.Ground();
    }

    private static void Cheer(Rig r, float w)
    {
        r.Roll(r.rArm, 150f * w); r.Roll(r.lArm, -150f * w);
        r.Pitch(r.rArm, -20f * w); r.Pitch(r.lArm, -20f * w);
        r.Pitch(r.head, -14f * w); r.Pitch(r.chest, -6f * w);
        r.Ground(0.12f * w);
    }

    // ---------------------------------------------------------------- building

    [MenuItem("Campfire/Story/Build movement clips")]
    public static void BuildMenu() => Debug.Log(Build());

    public static string Build()
    {
        var src = UnityEngine.Object.FindFirstObjectByType<CampfireAdventure.Story.StoryStage>(FindObjectsInactive.Include);
        if (src == null) return "No StoryStage in the open scene.";
        var bradyT = src.Character.Find("Brady");
        if (bradyT == null) return "Put Brady on the story character first (Campfire > Story > Use Brady).";
        var srcAnimator = bradyT.GetComponent<Animator>();
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        var go = UnityEngine.Object.Instantiate(srcAnimator.gameObject);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.SetActive(true); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        try
        {
            var rig = MakeRig(go, srcAnimator);
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/_Project/Animations/Characters", "Brady_Story");
            CopyProvided();
            foreach (var old in new[] { "Ex_LegRaise_L", "Ex_LegRaise_R" }) AssetDatabase.DeleteAsset(Dir + "/" + old + ".anim");
            var handler = new HumanPoseHandler(rig.an.avatar, go.transform);
            int made = 0;
            foreach (var c in Library()) { Write(rig, handler, c); made++; }
            handler.Dispose();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            return "Built " + made + " movement clips in " + Dir + ". " + BuildController();
        }
        finally { UnityEngine.Object.DestroyImmediate(go); UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
    }

    public static Rig MakeRig(GameObject go, Animator template)
    {
        var an = go.GetComponent<Animator>();
        var rig = new Rig { go = go, an = an };
        Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
        rig.hips = B(HumanBodyBones.Hips); rig.spine = B(HumanBodyBones.Spine); rig.chest = B(HumanBodyBones.Chest) ?? B(HumanBodyBones.Spine); rig.head = B(HumanBodyBones.Head);
        rig.rArm = B(HumanBodyBones.RightUpperArm); rig.lArm = B(HumanBodyBones.LeftUpperArm);
        rig.rElbow = B(HumanBodyBones.RightLowerArm); rig.lElbow = B(HumanBodyBones.LeftLowerArm);
        rig.rHand = B(HumanBodyBones.RightHand); rig.lHand = B(HumanBodyBones.LeftHand);
        rig.rLeg = B(HumanBodyBones.RightUpperLeg); rig.lLeg = B(HumanBodyBones.LeftUpperLeg);
        rig.rKnee = B(HumanBodyBones.RightLowerLeg); rig.lKnee = B(HumanBodyBones.LeftLowerLeg);
        rig.rFoot = B(HumanBodyBones.RightFoot); rig.lFoot = B(HumanBodyBones.LeftFoot);
        rig.rToe = B(HumanBodyBones.RightToes); rig.lToe = B(HumanBodyBones.LeftToes);
        rig.right = go.transform.right; rig.forward = go.transform.forward; rig.up = Vector3.up;
        rig.idle = Provided_Clip("Breathing Idle");
        return rig;
    }

    // how many metres the feet move for one unit of body height in a human pose
    private static float Probe(Rig rig, HumanPoseHandler handler, HumanPose hp)
    {
        handler.SetHumanPose(ref hp);
        float before = rig.Lowest();
        var moved = hp; moved.bodyPosition.y += 0.1f;
        handler.SetHumanPose(ref moved);
        float factor = (rig.Lowest() - before) / 0.1f;
        handler.SetHumanPose(ref hp);
        return Mathf.Abs(factor) > 0.01f ? factor : 1f;
    }

    private static AnimationClip Provided_Clip(string source)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(BradyDir + "Ch09_nonPBR@" + source + ".fbx"))
            if (o is AnimationClip c && !c.name.StartsWith("__preview")) return c;
        return null;
    }

    // editable copies of Brady's own clips, so every state of the controller has its own clip asset
    private static void CopyProvided()
    {
        foreach (var (source, name, loop) in Provided)
        {
            var clip = Provided_Clip(source);
            if (clip == null) continue;
            string path = Dir + "/" + name + ".anim";
            var copy = UnityEngine.Object.Instantiate(clip); copy.name = name;
            var st = AnimationUtility.GetAnimationClipSettings(copy); st.loopTime = loop; st.loopBlendOrientation = true; st.loopBlendPositionY = true; st.loopBlendPositionXZ = name != "Ex_LegRaise";   // the leg raise keeps the walk's own forward travel (root motion) so it carries the body over the obstacle AnimationUtility.SetAnimationClipSettings(copy, st);
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null) { EditorUtility.CopySerialized(copy, existing); UnityEngine.Object.DestroyImmediate(copy); EditorUtility.SetDirty(existing); }
            else AssetDatabase.CreateAsset(copy, path);
        }
    }

    private static void Write(Rig rig, HumanPoseHandler handler, Clip c)
    {
        var poses = new List<HumanPose>();
        foreach (var k in c.keys)
        {
            rig.Rest();
            k.pose(rig);
            var hp = new HumanPose();
            handler.GetHumanPose(ref hp);
            // the muscles limit some bends, so the legs end up a little different from the bones just set: put the feet back on the floor
            if (rig.unitsToMetres == 1f) rig.unitsToMetres = Probe(rig, handler, hp);
            for (int pass = 0; pass < 4; pass++)
            {
                handler.SetHumanPose(ref hp);
                float err = rig.footBase + rig.lift - rig.Lowest();
                if (Mathf.Abs(err) < 0.002f) break;
                hp.bodyPosition.y += err / rig.unitsToMetres;
            }
            poses.Add(hp);
        }

        var clip = new AnimationClip { name = c.name, frameRate = 30f };
        int count = HumanTrait.MuscleCount;
        for (int m = 0; m < count; m++)
        {
            var curve = new AnimationCurve();
            for (int i = 0; i < c.keys.Count; i++) curve.AddKey(new Keyframe(c.keys[i].t * c.length, poses[i].muscles[m]));
            Smooth(curve);
            clip.SetCurve("", typeof(Animator), ClipName(HumanTrait.MuscleName[m]), curve);
        }
        string[] tn = { "RootT.x", "RootT.y", "RootT.z" }, qn = { "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
        var t = new AnimationCurve[3]; var q = new AnimationCurve[4];
        for (int i = 0; i < 3; i++) t[i] = new AnimationCurve(); for (int i = 0; i < 4; i++) q[i] = new AnimationCurve();
        Quaternion prev = poses[0].bodyRotation;
        for (int i = 0; i < poses.Count; i++)
        {
            float time = c.keys[i].t * c.length;
            Vector3 p = poses[i].bodyPosition; Quaternion rot = poses[i].bodyRotation;
            if (Quaternion.Dot(prev, rot) < 0f) rot = new Quaternion(-rot.x, -rot.y, -rot.z, -rot.w);
            prev = rot;
            t[0].AddKey(time, p.x); t[1].AddKey(time, p.y); t[2].AddKey(time, p.z);
            q[0].AddKey(time, rot.x); q[1].AddKey(time, rot.y); q[2].AddKey(time, rot.z); q[3].AddKey(time, rot.w);
        }
        for (int i = 0; i < 3; i++) { Smooth(t[i]); clip.SetCurve("", typeof(Animator), tn[i], t[i]); }
        for (int i = 0; i < 4; i++) { Smooth(q[i]); clip.SetCurve("", typeof(Animator), qn[i], q[i]); }

        // the end-effector goals (feet and hands) are copied from the idle clip's first frame
        foreach (var b in AnimationUtility.GetCurveBindings(rig.idle))
            if (b.propertyName.EndsWith("T.x") || b.propertyName.EndsWith("T.y") || b.propertyName.EndsWith("T.z") || b.propertyName.Contains("Q."))
                if (b.propertyName.StartsWith("Left") || b.propertyName.StartsWith("Right"))
                {
                    float v = AnimationUtility.GetEditorCurve(rig.idle, b).Evaluate(0f);
                    var goal = new AnimationCurve(new Keyframe(0f, v), new Keyframe(c.length, v));
                    clip.SetCurve("", typeof(Animator), b.propertyName, goal);
                }

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = c.loop;
        settings.keepOriginalOrientation = true; settings.keepOriginalPositionY = true; settings.keepOriginalPositionXZ = true;
        settings.orientationOffsetY = 0f; settings.level = 0f;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string path = Dir + "/" + c.name + ".anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing != null) { EditorUtility.CopySerialized(clip, existing); UnityEngine.Object.DestroyImmediate(clip); EditorUtility.SetDirty(existing); }
        else AssetDatabase.CreateAsset(clip, path);
    }

    // a clip names the finger muscles like "LeftHand.Thumb.1 Stretched", not like HumanTrait does ("Left Thumb 1 Stretched")
    private static string ClipName(string muscle)
    {
        foreach (var side in new[] { "Left", "Right" })
            foreach (var finger in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })
            {
                string head = side + " " + finger + " ";
                if (muscle.StartsWith(head)) return side + "Hand." + finger + "." + muscle.Substring(head.Length);
            }
        return muscle;
    }

    private static void Smooth(AnimationCurve curve)
    {
        for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0f);
    }

    // ---------------------------------------------------------------- putting it on the story character

    /// <summary>Gives the story character the controller with the movement clips and the player that runs them.</summary>
    public static string Wire()
    {
        StoryBradySetup.Apply();   // Brady is the story character
        var stage = UnityEngine.Object.FindFirstObjectByType<CampfireAdventure.Story.StoryStage>(FindObjectsInactive.Include);
        if (stage == null) return "No StoryStage.";
        var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        if (ctrl == null) return "Build the clips first (Campfire > Story > Build movement clips).";
        var bradyT = stage.Character.Find("Brady");
        var an = bradyT != null ? bradyT.GetComponent<Animator>() : stage.Character.GetComponentInChildren<Animator>(true);
        an.runtimeAnimatorController = ctrl;
        var player = an.GetComponent<CampfireAdventure.Story.StoryClipPlayer>() ?? an.gameObject.AddComponent<CampfireAdventure.Story.StoryClipPlayer>();
        var so = new SerializedObject(player); so.FindProperty("animator").objectReferenceValue = an;
        // the leg raise's own forward travel (the walk's root curve, in metres for this character's size)
        var leg = AssetDatabase.LoadAssetAtPath<AnimationClip>(Dir + "/Ex_LegRaise.anim");
        if (leg != null)
            foreach (var b in AnimationUtility.GetCurveBindings(leg))
                if (b.propertyName == "RootT.z")
                {
                    var src = AnimationUtility.GetEditorCurve(leg, b); var travel = new AnimationCurve();
                    for (float t = 0f; t <= leg.length + 0.001f; t += 1f / 30f) travel.AddKey(t, src.Evaluate(t) * an.humanScale * an.transform.lossyScale.y);
                    for (int k = 0; k < travel.length; k++) travel.SmoothTangents(k, 0f);
                    so.FindProperty("travelCurve").animationCurveValue = travel;
                    Debug.Log("[StoryClipBuilder] leg-raise travel: right step " + (travel.Evaluate(3.4f) - travel.Evaluate(1.9f)).ToString("F2") + " m, left step " + (travel.Evaluate(1.1f) - travel.Evaluate(0f)).ToString("F2") + " m; whole clip " + (travel.Evaluate(leg.length) - travel.Evaluate(0f)).ToString("F2") + " m over the clip (humanScale " + an.humanScale.ToString("F2") + ").");
                }
        so.ApplyModifiedPropertiesWithoutUndo();
        var pose = UnityEngine.Object.FindFirstObjectByType<CampfireAdventure.Story.ExercisePoseAnimator>(FindObjectsInactive.Include);
        if (pose != null) { var ps = new SerializedObject(pose); ps.FindProperty("clips").objectReferenceValue = player; ps.FindProperty("animator").objectReferenceValue = an; ps.ApplyModifiedPropertiesWithoutUndo(); }
        var drv = stage.Character.GetComponent<CampfireAdventure.Player.PlayerAnimationDriver>();
        if (drv != null) { var ds = new SerializedObject(drv); ds.FindProperty("animator").objectReferenceValue = an; ds.ApplyModifiedPropertiesWithoutUndo(); }
        EditorUtility.SetDirty(an); EditorUtility.SetDirty(player);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(stage.gameObject.scene);
        return "Movement clips wired to " + an.name + ".";
    }

    // ---------------------------------------------------------------- the animator controller

    public static string BuildController()
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null) AssetDatabase.DeleteAsset(ControllerPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter(new AnimatorControllerParameter { name = "ClipSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        foreach (var trigger in new[] { "Pickup", "Victory", "Wave" }) ctrl.AddParameter(trigger, AnimatorControllerParameterType.Trigger);   // used by the campfire game's driver
        var layers0 = ctrl.layers; layers0[0].iKPass = true; ctrl.layers = layers0;   // the feet are pinned through the IK pass
        var sm = ctrl.layers[0].stateMachine;
        AnimationClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AnimationClip>(Dir + "/" + n + ".anim");

        var tree = new BlendTree { name = "Locomotion", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
        tree.AddChild(Clip("Idle"), 0f); tree.AddChild(Clip("Run"), 3.8f);   // the Walking clip is only for the leg raise
        AssetDatabase.AddObjectToAsset(tree, ctrl);
        var locomotion = sm.AddState("Locomotion", new Vector3(260f, 60f, 0f));
        locomotion.motion = tree; sm.defaultState = locomotion;

        int added = 0, i = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { Dir }))
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(guid));
            if (clip.name == "Idle" || clip.name == "Run") continue;
            var state = sm.AddState(clip.name, new Vector3(520f + (i % 3) * 210f, 20f + (i / 3) * 52f, 0f));
            var back = state.AddTransition(locomotion);
            back.hasExitTime = true; back.exitTime = 0.98f; back.duration = 0.2f; back.hasFixedDuration = true;
            state.motion = clip; state.speedParameterActive = true; state.speedParameter = "ClipSpeed";
            added++; i++;
        }
        EditorUtility.SetDirty(ctrl); AssetDatabase.SaveAssets();
        return "Controller " + ControllerPath + " (" + added + " movement states).";
    }
}
