using CampfireAdventure.Core;
using UnityEngine;

namespace CampfireAdventure.Player
{
    /// <summary>
    /// Feeds the Animator: planar speed for the idle/walk/run blend and triggers for one-shot actions.
    /// Does not decide when to play anything; <see cref="GameActionController"/> calls <see cref="Play"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerAnimationDriver : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int PickupHash = Animator.StringToHash("Pickup");
        private static readonly int VictoryHash = Animator.StringToHash("Victory");
        private static readonly int WaveHash = Animator.StringToHash("Wave");

        [SerializeField, Tooltip("Animator on the visual model (child of the player).")]
        private Animator animator;

        [SerializeField, Tooltip("Source of the current movement speed.")]
        private AutoNavigationController navigation;

        [SerializeField, Tooltip("Procedural axe swing used for the AxeChop animation (optional).")]
        private AxeSwingAnimator axeSwing;

        [SerializeField, Min(0f), Tooltip("Smoothing time for the speed parameter.")]
        private float speedDamping = 0.08f;

        private void Reset()
        {
            animator = GetComponentInChildren<Animator>();
            navigation = GetComponent<AutoNavigationController>();
            axeSwing = GetComponent<AxeSwingAnimator>();
        }

        [Header("Story: feet that match the ground")]
        [SerializeField, Tooltip("Off: the speed comes from the navigation agent. On: the walk and run cycles play at the pace the character really moves (also for direct steps and turning), so the feet do not slide.")]
        private bool matchStrideToMovement;
        [SerializeField, Min(0.1f), Tooltip("Ground speed the walk clip covers at normal playback, in m/s.")] private float walkGroundSpeed = 0.8f;
        [SerializeField, Min(0.1f), Tooltip("Ground speed the run clip covers at normal playback, in m/s.")] private float runGroundSpeed = 1.6f;
        [SerializeField, Min(0.1f), Tooltip("From this ground speed on, the run clip is used.")] private float runFrom = 1.3f;

        private Vector3 lastPosition;
        private float lastYaw, measuredSpeed;
        private bool measuring;

        private void Update()
        {
            if (animator == null) return;
            if (matchStrideToMovement) { MatchStride(); return; }
            if (navigation == null) return;
            animator.SetFloat(SpeedHash, navigation.CurrentSpeed, speedDamping, Time.deltaTime);
        }

        private void MatchStride()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 position = transform.position;
            float yaw = transform.eulerAngles.y;
            if (!measuring) { lastPosition = position; lastYaw = yaw; measuring = true; }
            Vector3 moved = position - lastPosition; moved.y = 0f;
            float turned = Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw)) / dt;
            lastPosition = position; lastYaw = yaw;
            if (moved.magnitude / dt > 12f) measuredSpeed = 0f; // a jump to a new place is not a walk
            else
            {
                // turning on the spot steps the feet round instead of skating
                float wanted = moved.magnitude / dt + Mathf.Min(turned * 0.004f, 1f);
                measuredSpeed = Mathf.Lerp(measuredSpeed, wanted, 1f - Mathf.Exp(-14f * Time.deltaTime));
            }

            // idle -> run as one smooth blend (the walking clip is kept for the leg raise): slow movement is a slow, softer run
            float blend = 3.8f * Mathf.Clamp01(measuredSpeed / 0.9f);   // moving at all means the run legs, never a half-faded idle (that slides)
            if (measuredSpeed < 0.12f) blend = 0f;
            float rate = measuredSpeed < 0.12f ? 1f : Mathf.Clamp(measuredSpeed / Mathf.Max(0.1f, runGroundSpeed), 0.7f, 1.6f);
            animator.SetFloat(SpeedHash, blend, speedDamping, Time.deltaTime);
            animator.speed = Mathf.Lerp(animator.speed, rate, 1f - Mathf.Exp(-12f * Time.deltaTime));
        }

        /// <summary>Plays a one-shot action animation (None does nothing).</summary>
        public void Play(PlayerActionAnimation animation)
        {
            if (animator == null) return;
            switch (animation)
            {
                case PlayerActionAnimation.Pickup: animator.SetTrigger(PickupHash); break;
                case PlayerActionAnimation.Victory: animator.SetTrigger(VictoryHash); break;
                case PlayerActionAnimation.Wave: animator.SetTrigger(WaveHash); break;
                case PlayerActionAnimation.AxeChop: if (axeSwing != null) axeSwing.Begin(); break;
            }
        }

        /// <summary>Clears pending triggers and stops procedural poses (used when an action is cancelled).</summary>
        public void ResetTriggers()
        {
            if (animator == null) return;
            animator.ResetTrigger(PickupHash);
            animator.ResetTrigger(VictoryHash);
            animator.ResetTrigger(WaveHash);
            if (axeSwing != null) axeSwing.Stop();
        }
    }
}
