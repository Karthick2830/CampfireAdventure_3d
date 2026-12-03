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

        private Transform hips, spine, head, rArm, lArm, rElbow, lElbow, rLeg, lLeg, rKnee, lKnee, rFoot, lFoot;
        private ExerciseType type;
        private float startTime, duration;
        private int repIndex;

        public bool IsPlaying { get; private set; }

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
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
        }

        public void Stop() => IsPlaying = false;

        private void LateUpdate()
        {
            if (!IsPlaying) return;
            float t = (Time.time - startTime) / duration;
            if (t >= 1f) { IsPlaying = false; return; }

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
