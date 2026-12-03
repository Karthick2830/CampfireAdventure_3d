using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Shows each exercise rep on the humanoid rig (the packs have no exercise clips). Runs in
    /// LateUpdate, after the Animator, and eases from the idle pose into the exercise and back.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ExercisePoseAnimator : MonoBehaviour
    {
        [SerializeField, Tooltip("Humanoid Animator whose bones are posed.")]
        private Animator animator;

        [SerializeField, Tooltip("Plays the authored clips; when it has none, the old code poses are used.")]
        private StoryClipPlayer clips;
        private bool usingClip;

        private Transform hips, spine, head, rArm, lArm, rElbow, lElbow, rLeg, lLeg, rKnee, lKnee, rFoot, lFoot;
        private ExerciseType type;
        private float startTime, duration;
        private int repIndex;

        public bool IsPlaying { get; private set; }

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (clips == null) clips = animator.GetComponent<StoryClipPlayer>();
            hips = Bone(HumanBodyBones.Hips); spine = Bone(HumanBodyBones.Spine); head = Bone(HumanBodyBones.Head);
            rArm = Bone(HumanBodyBones.RightUpperArm); lArm = Bone(HumanBodyBones.LeftUpperArm);
            rElbow = Bone(HumanBodyBones.RightLowerArm); lElbow = Bone(HumanBodyBones.LeftLowerArm);
            rLeg = Bone(HumanBodyBones.RightUpperLeg); lLeg = Bone(HumanBodyBones.LeftUpperLeg);
            rKnee = Bone(HumanBodyBones.RightLowerLeg); lKnee = Bone(HumanBodyBones.LeftLowerLeg);
            rFoot = Bone(HumanBodyBones.RightFoot); lFoot = Bone(HumanBodyBones.LeftFoot);
        }

        private Transform Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone);

        /// <summary>Plays one repetition. Odd and even reps alternate sides for side bends and leg raises.</summary>
        public void PlayRep(ExerciseType exercise, float seconds, int index)
        {
            type = exercise;
            duration = Mathf.Max(0.1f, seconds);
            repIndex = index;
            startTime = Time.time;
            IsPlaying = true;
            if (clips != null && exercise == ExerciseType.LegRaise)
                usingClip = clips.PlaySegment("Ex_LegRaise", LegStart(index), LegLength(index), Mathf.Max(duration, LegLength(index)), true, true);   // holds the pose at the end: the next step carries on from it   // one step, the other leg each rep
            else usingClip = clips != null && clips.Play(ClipFor(exercise, index), duration);
        }

        public const float LegSeconds = 1.0f;

        /// <summary>Where in Brady's walk the step with the left (even reps) or the right (odd reps) leg starts.</summary>
        public static float LegStart(int rep) => rep % 2 == 0 ? 0f : 1.5f;
        /// <summary>Seconds of the walk clip that make one whole step (foot up, over, and set down again).</summary>
        public static float LegLength(int rep) => rep % 2 == 0 ? 1.5f : 2.0f;

        /// <summary>The authored clip for an exercise; the sides alternate on every other rep.</summary>
        public static string ClipFor(ExerciseType exercise, int index)
        {
            bool right = index % 2 == 0;
            switch (exercise)
            {
                case ExerciseType.ArmRaise: return "Ex_ArmRaise";
                case ExerciseType.Squat: return "Ex_Squat";
                case ExerciseType.SideBend: return right ? "Ex_SideBend_R" : "Ex_SideBend_L";
                case ExerciseType.LegRaise: return "Ex_LegRaise";   // the walk, in place
                default: return "Ex_JumpingJacks";
            }
        }

        public void Stop()
        {
            IsPlaying = false;
            if (usingClip && clips != null) clips.Stop();
            usingClip = false;
        }

        private void LateUpdate()
        {
            if (!IsPlaying) return;
            float t = (Time.time - startTime) / duration;
            if (t >= 1f) { IsPlaying = false; usingClip = false; return; }
            if (usingClip) return;   // the clip is moving the body

            // 0 -> 1 -> 0, holding briefly at the top
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 1.25f));
            Vector3 right = animator.transform.right, forward = animator.transform.forward;
            float side = repIndex % 2 == 0 ? 1f : -1f;
            float footBefore = LowestFoot();

            switch (type)
            {
                case ExerciseType.ArmRaise:
                    // up and slightly apart, so the short arms show beside the big head
                    Rotate(rArm, -140f * w, right); Rotate(lArm, -140f * w, right);
                    Rotate(rArm, -34f * w, forward); Rotate(lArm, 34f * w, forward);
                    Rotate(head, -12f * w, right);
                    break;

                case ExerciseType.Squat:
                    Rotate(spine, 24f * w, right);
                    Rotate(rLeg, -78f * w, right); Rotate(lLeg, -78f * w, right);
                    Rotate(rKnee, 112f * w, right); Rotate(lKnee, 112f * w, right);
                    Rotate(rFoot, -34f * w, right); Rotate(lFoot, -34f * w, right);
                    Rotate(rArm, -62f * w, right); Rotate(lArm, -62f * w, right);
                    Ground(footBefore, 0f);
                    break;

                case ExerciseType.SideBend:
                    // bend one way with the opposite arm reaching over the head (+ angle about forward = toward the left)
                    Rotate(spine, -30f * side * w, forward);
                    if (side > 0f) Rotate(lArm, -128f * w, forward);
                    else Rotate(rArm, 128f * w, forward);
                    break;

                case ExerciseType.LegRaise:
                {
                    Transform leg = side > 0f ? rLeg : lLeg, knee = side > 0f ? rKnee : lKnee;
                    Rotate(leg, -82f * w, right); Rotate(knee, 84f * w, right);
                    Rotate(side > 0f ? lArm : rArm, -45f * w, right);
                    Rotate(side > 0f ? rArm : lArm, 25f * w, right);
                    break;
                }

                case ExerciseType.JumpingJacks:
                    Rotate(rArm, 126f * w, forward); Rotate(lArm, -126f * w, forward);
                    Rotate(rElbow, 8f * w, forward); Rotate(lElbow, -8f * w, forward);
                    Rotate(rLeg, 22f * w, forward); Rotate(lLeg, -22f * w, forward);
                    Ground(footBefore, 0.38f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)));
                    break;
            }
        }

        // Keeps the feet where they were (plus an optional hop) after the legs have been posed.
        private void Ground(float footBefore, float hop)
        {
            if (hips != null) hips.position += Vector3.up * (footBefore - LowestFoot() + hop);
        }

        private float LowestFoot() => rFoot != null && lFoot != null ? Mathf.Min(rFoot.position.y, lFoot.position.y) : 0f;

        private static void Rotate(Transform bone, float angle, Vector3 axis)
        {
            if (bone != null) bone.rotation = Quaternion.AngleAxis(angle, axis) * bone.rotation;
        }
    }
}
