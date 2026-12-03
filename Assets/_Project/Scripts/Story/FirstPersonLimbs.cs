using System;
using UnityEngine;

namespace CampfireAdventure.Story
{
    public enum Side
    {
        Left = 0,
        Right = 1,
    }

    /// <summary>One two-bone limb (arm or leg) of a first-person model.</summary>
    [Serializable]
    public sealed class IkLimb
    {
        public Transform upper;
        public Transform lower;
        public Transform end;
        [Tooltip("Arms only: the point in the hand that touches and holds things.")]
        public Transform grip;
    }

    /// <summary>
    /// The arms and legs seen in first person. Hands and feet are placed on real points in the world
    /// (two-bone IK), so they meet the things the story is about.
    /// </summary>
    [DefaultExecutionOrder(60)]
    [DisallowMultipleComponent]
    public sealed class FirstPersonLimbs : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField, Tooltip("Character the legs stand under.")] private Transform body;

        [Header("Arms (child of the view camera)")]
        [SerializeField] private Transform armsModel;
        [SerializeField] private IkLimb leftArm = new IkLimb();
        [SerializeField] private IkLimb rightArm = new IkLimb();
        [SerializeField, Tooltip("Middle of the shoulders, relative to the camera.")]
        private Vector3 shoulderAnchor = new Vector3(0f, -0.28f, -0.03f);
        [SerializeField, Tooltip("Resting place of the right hand, relative to the camera (left is mirrored).")]
        private Vector3 restHand = new Vector3(0.34f, -0.5f, 0.34f);
        [SerializeField, Min(1f)] private float handSharpness = 12f;

        [Header("Legs")]
        [SerializeField] private Transform legsModel;
        [SerializeField] private Transform hips;
        [SerializeField] private IkLimb leftLeg = new IkLimb();
        [SerializeField] private IkLimb rightLeg = new IkLimb();
        [SerializeField] private float hipHeight = 0.72f;
        [SerializeField] private float ankleHeight = 0.1f;
        [SerializeField] private float footSpread = 0.15f;
        [SerializeField, Tooltip("How far ahead of the character the feet stand.")] private float legsForward = 0.12f;
        [SerializeField, Tooltip("Hips sit behind the eyes, so the top of the legs stays out of view.")] private float hipsForward = -0.12f;

        private sealed class Hand
        {
            public IkLimb limb;
            public Vector3? reach;
            public Vector3 current; // camera space
            public StoryItem held;
            public Quaternion heldRotation;
        }

        private readonly Hand[] hands = { new Hand(), new Hand() };
        private readonly Vector3[] feet = new Vector3[2];
        private Quaternion[] bindPose;
        private Transform[] posed;
        private Quaternion leftFootBind, rightFootBind;
        private StoryItem carried;
        private Vector3 carryPoint;
        private float carryHalfWidth;
        private bool carryLeftOnly;
        private Quaternion carryRotation;

        // ---- body mode: the isometric view shows the character's own arms instead of the first-person ones ----
        private const float BodyScale = 0.55f;   // the character is small: first-person distances shrink to fit
        private const float ChestHeight = 0.8f;  // where the eyes of the first-person rig map to on the body
        private bool bodyMode;
        private readonly IkLimb[] bodyArms = new IkLimb[2];
        private readonly float[] bodyWeight = new float[2];
        private readonly Vector3[] bodyHandAt = new Vector3[2];
        private readonly float[] bodyStretch = { 1f, 1f };
        private readonly Vector3[] upperScale = new Vector3[2], handScale = new Vector3[2];
        private const float MaxStretch = 1.7f; // the character is small: its arms reach a little further than they look

        public bool BodyMode => bodyMode;

        /// <summary>
        /// On: hands and carried things use the character's own arms and the view points of the story
        /// actions are mapped onto the body (isometric view). Off: the first-person arms and legs.
        /// </summary>
        public void SetBodyMode(bool on, Animator animator = null)
        {
            if (on && bodyArms[0] == null && animator != null)
            {
                bodyArms[0] = new IkLimb
                {
                    upper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), lower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm),
                    end = animator.GetBoneTransform(HumanBodyBones.LeftHand),
                };
                bodyArms[1] = new IkLimb
                {
                    upper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm), lower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm),
                    end = animator.GetBoneTransform(HumanBodyBones.RightHand),
                };
            }
            if (bodyArms[0] != null && upperScale[0] == Vector3.zero)
                for (int i = 0; i < 2; i++) { upperScale[i] = bodyArms[i].upper.localScale; handScale[i] = bodyArms[i].end.localScale; }
            bodyMode = on && bodyArms[0] != null;
            if (!bodyMode && bodyArms[0] != null) for (int i = 0; i < 2; i++) { bodyStretch[i] = 1f; ApplyStretch(i); }
        }

        private void ApplyStretch(int i)
        {
            if (upperScale[i] == Vector3.zero) return;
            bodyArms[i].upper.localScale = upperScale[i] * bodyStretch[i];
            bodyArms[i].end.localScale = handScale[i] / bodyStretch[i]; // the hand keeps its size
        }

        public bool LegsVisible => legsModel.gameObject.activeSelf;

        private void Awake()
        {
            hands[0].limb = leftArm;
            hands[1].limb = rightArm;
            posed = new[] { leftArm.upper, leftArm.lower, rightArm.upper, rightArm.lower, leftLeg.upper, leftLeg.lower, rightLeg.upper, rightLeg.lower };
            bindPose = new Quaternion[posed.Length];
            for (int i = 0; i < posed.Length; i++) bindPose[i] = posed[i].localRotation;
            leftFootBind = Quaternion.Inverse(legsModel.rotation) * leftLeg.end.rotation;
            rightFootBind = Quaternion.Inverse(legsModel.rotation) * rightLeg.end.rotation;

            // hang the arms model so that its shoulders sit just under the eyes
            Vector3 shoulders = (leftArm.upper.position + rightArm.upper.position) * 0.5f;
            armsModel.position += view.transform.TransformPoint(shoulderAnchor) - shoulders;
            ResetLimbs();
        }

        // ---------- hands ----------

        /// <summary>World position of a point given relative to the camera.</summary>
        public Vector3 FromView(Vector3 local) => bodyMode
            ? body.TransformPoint(new Vector3(local.x * BodyScale, ChestHeight + local.y * BodyScale, local.z * BodyScale))
            : view.transform.TransformPoint(local);

        public Vector3 ToView(Vector3 world)
        {
            if (!bodyMode) return view.transform.InverseTransformPoint(world);
            var l = body.InverseTransformPoint(world);
            return new Vector3(l.x / BodyScale, (l.y - ChestHeight) / BodyScale, l.z / BodyScale);
        }

        /// <summary>Sends a hand to a world point; it stays there until <see cref="Rest"/>.</summary>
        public void Reach(Side side, Vector3 worldPoint) => hands[(int)side].reach = worldPoint;

        public void Rest(Side side) => hands[(int)side].reach = null;

        public Vector3 Grip(Side side) => bodyMode ? bodyArms[(int)side].end.position : hands[(int)side].limb.grip.position;

        /// <summary>Keeps an item in a hand until <see cref="Drop"/>.</summary>
        public void Hold(Side side, StoryItem item)
        {
            var hand = hands[(int)side];
            hand.held = item;
            hand.heldRotation = Quaternion.Inverse(Yaw()) * item.Transform.rotation;
        }

        public void Drop(Side side) => hands[(int)side].held = null;

        /// <summary>
        /// Holds an item in front of the camera with both hands on its sides (or the left hand only).
        /// Call again to move it; <see cref="StopCarrying"/> leaves it where it is.
        /// </summary>
        public void Carry(StoryItem item, Vector3 viewPoint, float halfWidth, bool leftHandOnly = false)
        {
            carryLeftOnly = leftHandOnly;
            if (carried != item)
            {
                carried = item;
                carryRotation = Quaternion.Inverse(Yaw()) * item.Transform.rotation;
            }
            carryPoint = viewPoint;
            carryHalfWidth = halfWidth;
        }

        public void StopCarrying()
        {
            if (carried == null) return;
            carried = null;
            Rest(Side.Left);
            if (!carryLeftOnly) Rest(Side.Right);
        }

        // ---------- feet ----------

        public void ShowLegs(bool visible)
        {
            if (bodyMode) return; // the character's own legs are seen
            legsModel.gameObject.SetActive(visible);
            if (visible) PlantFeet();
        }

        /// <summary>Where a foot rests when standing at the given body position.</summary>
        public Vector3 StandingFoot(Side side, Vector3 bodyPosition, Vector3 forward)
        {
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            return bodyPosition + right * (side == Side.Right ? footSpread : -footSpread) + forward * legsForward;
        }

        public void PlantFeet()
        {
            SetFoot(Side.Left, StandingFoot(Side.Left, body.position, body.forward));
            SetFoot(Side.Right, StandingFoot(Side.Right, body.position, body.forward));
        }

        public Vector3 Foot(Side side) => feet[(int)side];

        /// <summary>Places the sole of a foot on (or above) a world point.</summary>
        public void SetFoot(Side side, Vector3 solePosition) => feet[(int)side] = solePosition;

        public void ResetLimbs()
        {
            carried = null;
            for (int i = 0; i < hands.Length; i++)
            {
                hands[i].reach = null;
                hands[i].held = null;
                hands[i].current = RestPoint(i);
                bodyWeight[i] = 0f;
            }
            legsModel.gameObject.SetActive(false);
        }

        // ---------- posing ----------

        private void LateUpdate()
        {
            if (bodyMode) { PoseBody(); return; }
            if (!view.gameObject.activeInHierarchy) return;
            for (int i = 0; i < posed.Length; i++) posed[i].localRotation = bindPose[i];

            if (carried != null) PoseCarry();
            for (int i = 0; i < hands.Length; i++) PoseArm(i);
            if (LegsVisible) PoseLegs();
        }

        private void PoseCarry()
        {
            carried.MoveTo(FromView(carryPoint), Yaw() * carryRotation);
            hands[0].reach = FromView(carryPoint + new Vector3(-carryHalfWidth, -0.02f, -0.03f));
            if (!carryLeftOnly) hands[1].reach = FromView(carryPoint + new Vector3(carryHalfWidth, -0.02f, -0.03f));
        }

        private void PoseArm(int index)
        {
            var hand = hands[index];
            Vector3 wanted = hand.reach.HasValue ? ToView(hand.reach.Value) : RestPoint(index);
            // carried things must not slide out of the hands, so no easing then
            bool carrying = carried != null && (index == (int)Side.Left || !carryLeftOnly);
            hand.current = carrying ? wanted : Vector3.Lerp(hand.current, wanted, 1f - Mathf.Exp(-handSharpness * Time.deltaTime));

            var limb = hand.limb;
            Vector3 target = FromView(hand.current);
            float handLength = Vector3.Distance(limb.end.position, limb.grip.position);
            target -= (target - limb.upper.position).normalized * handLength; // the grip, not the wrist, meets the point
            float outward = index == (int)Side.Right ? 1f : -1f;
            Solve(limb, target, view.transform.TransformDirection(new Vector3(0.8f * outward, -1f, -0.2f)));

            if (hand.held != null) hand.held.MoveTo(limb.grip.position, Yaw() * hand.heldRotation);
        }

        // The character's own arms reach for whatever the hands are sent to, and hold things at the hand.
        // They only take over while a hand is busy; otherwise the animation (and the exercise pose) stays.
        private void PoseBody()
        {
            if (carried != null) PoseCarry();
            for (int i = 0; i < 2; i++)
            {
                var hand = hands[i];
                var arm = bodyArms[i];
                bool busy = hand.reach.HasValue || (carried != null && (i == (int)Side.Left || !carryLeftOnly));
                if (busy && bodyWeight[i] <= 0f) bodyHandAt[i] = arm.end.position; // start from where the hand is
                bodyWeight[i] = Mathf.MoveTowards(bodyWeight[i], busy ? 1f : 0f, 5f * Time.deltaTime);

                if (bodyWeight[i] > 0f)
                {
                    Vector3 wanted = hand.reach.HasValue ? hand.reach.Value : bodyHandAt[i];
                    bool carrying = carried != null && (i == (int)Side.Left || !carryLeftOnly);
                    bodyHandAt[i] = carrying ? wanted : Vector3.Lerp(bodyHandAt[i], wanted, 1f - Mathf.Exp(-handSharpness * Time.deltaTime));

                    // out of reach: the arm lengthens a little to get there
                    float natural = (Vector3.Distance(arm.upper.position, arm.lower.position) + Vector3.Distance(arm.lower.position, arm.end.position)) / bodyStretch[i];
                    float need = Vector3.Distance(arm.upper.position, bodyHandAt[i]) / (natural * 0.92f);
                    bodyStretch[i] = Mathf.Lerp(bodyStretch[i], Mathf.Clamp(need, 1f, MaxStretch), 1f - Mathf.Exp(-10f * Time.deltaTime));
                    ApplyStretch(i);

                    Quaternion upperAnim = arm.upper.localRotation, lowerAnim = arm.lower.localRotation;
                    float outward = i == (int)Side.Right ? 1f : -1f;
                    Solve(arm, bodyHandAt[i], body.TransformDirection(new Vector3(0.8f * outward, -1f, -0.2f)));
                    if (bodyWeight[i] < 1f)
                    {
                        arm.upper.localRotation = Quaternion.Slerp(upperAnim, arm.upper.localRotation, bodyWeight[i]);
                        arm.lower.localRotation = Quaternion.Slerp(lowerAnim, arm.lower.localRotation, bodyWeight[i]);
                    }
                }
                else if (bodyStretch[i] != 1f) { bodyStretch[i] = Mathf.MoveTowards(bodyStretch[i], 1f, 4f * Time.deltaTime); ApplyStretch(i); }
                if (hand.held != null) hand.held.MoveTo(arm.end.position, Yaw() * hand.heldRotation);
            }
        }

        private void PoseLegs()
        {
            Quaternion facing = Quaternion.Euler(0f, body.eulerAngles.y, 0f);
            legsModel.rotation = facing;
            Vector3 hipsWanted = body.position + Vector3.up * hipHeight + body.forward * hipsForward;
            legsModel.position += hipsWanted - hips.position;

            Solve(leftLeg, feet[0] + Vector3.up * ankleHeight, body.forward);
            Solve(rightLeg, feet[1] + Vector3.up * ankleHeight, body.forward);
            leftLeg.end.rotation = facing * leftFootBind;
            rightLeg.end.rotation = facing * rightFootBind;
        }

        private Vector3 RestPoint(int index) =>
            index == (int)Side.Right ? restHand : new Vector3(-restHand.x, restHand.y, restHand.z);

        private Quaternion Yaw() => Quaternion.Euler(0f, (bodyMode ? body : view.transform).eulerAngles.y, 0f);

        private static void Solve(IkLimb limb, Vector3 target, Vector3 pole)
        {
            Vector3 root = limb.upper.position;
            float a = Vector3.Distance(root, limb.lower.position);
            float b = Vector3.Distance(limb.lower.position, limb.end.position);
            Vector3 toTarget = target - root;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
            Vector3 direction = toTarget.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(pole, direction).normalized;
            float cos = Mathf.Clamp((a * a + distance * distance - b * b) / (2f * a * distance), -1f, 1f);
            Vector3 joint = root + direction * (cos * a) + bend * (Mathf.Sqrt(1f - cos * cos) * a);

            limb.upper.rotation = Quaternion.FromToRotation(limb.lower.position - root, joint - root) * limb.upper.rotation;
            Vector3 reached = root + direction * distance;
            limb.lower.rotation = Quaternion.FromToRotation(limb.end.position - limb.lower.position, reached - limb.lower.position) * limb.lower.rotation;
        }
    }
}
