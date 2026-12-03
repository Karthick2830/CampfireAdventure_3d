using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Plays the authored movement clips (Animations/Story) on the character's Animator: one clip stretched to the
    /// time the story gives it, then back to walking/standing. The clips are real humanoid animation, so they can be
    /// opened and changed in the Animation window.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StoryClipPlayer : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField, Tooltip("Cross-fade time in and out of a movement.")] private float blend = 0.2f;

        private static readonly int ClipSpeed = Animator.StringToHash("ClipSpeed");
        [SerializeField, Tooltip("Forward travel (metres) of the walking clip over its time: the leg raise moves the character by exactly this much.")]
        private AnimationCurve travelCurve = AnimationCurve.Constant(0f, 1f, 0f);
        private bool travelling;
        private float travelStart, travelRate, travelBegan, travelLast;
        private string current;
        private float endTime;
        private bool holdAtEnd, frozen;

        // feet stay where they are while a movement is played or the character stands still: no sliding
        private bool pinned;
        private Vector3 pinLeft, pinRight;
        private float pinWeight, stillFor;
        private static readonly int SpeedParam = Animator.StringToHash("Speed");

        public Animator Animator => animator != null ? animator : (animator = GetComponentInChildren<Animator>());
        public bool IsPlaying => current != null && !frozen && Time.time < endTime;

        /// <summary>True when the controller has a state called <paramref name="clip"/>.</summary>
        public bool Has(string clip) => Animator != null && Animator.runtimeAnimatorController != null && Animator.HasState(0, Animator.StringToHash(clip));

        /// <summary>Plays the clip so that one whole run of it takes <paramref name="seconds"/>. Returns false when the clip is missing.</summary>
        public bool Play(string clip, float seconds)
        {
            if (!Has(clip)) return false;
            RebaseTravel();
            float length = 1f;
            foreach (var c in Animator.runtimeAnimatorController.animationClips) if (c.name == clip) { length = c.length; break; }
            seconds = Mathf.Max(0.2f, seconds);
            // a long clip (a texting loop, say) plays at its own speed; short ones are stretched to the time given
            if (length > 3f) { Animator.SetFloat(ClipSpeed, 1f); seconds = Mathf.Min(seconds, length); }
            else Animator.SetFloat(ClipSpeed, length / seconds);
            frozen = false; holdAtEnd = false;
            if (clip == "Ex_JumpingJacks" || clip == "Act_Cheer") pinned = false; else PinFeet();   // a jump must leave the ground
            Animator.CrossFadeInFixedTime(clip, blend, 0, 0f);
            current = clip;
            endTime = Time.time + seconds;
            return true;
        }

        /// <summary>
        /// Plays a long clip at its own speed from <paramref name="startAt"/> seconds into it, for <paramref name="seconds"/>
        /// (used to take a single step of the walk: the left foot lifts at 0.35 s, the right one at 1.7 s; even reps start with the right).
        /// </summary>
        public bool PlayFrom(string clip, float startAt, float seconds)
        {
            if (!Has(clip)) return false;
            Animator.SetFloat(ClipSpeed, 1f);
            Animator.CrossFadeInFixedTime(clip, blend, 0, startAt);
            current = clip;
            endTime = Time.time + Mathf.Max(0.2f, seconds);
            return true;
        }

        /// <summary>Plays the part of a long clip from <paramref name="startAt"/> for <paramref name="length"/> clip-seconds, sped up or slowed to take <paramref name="seconds"/>.</summary>
        public bool PlaySegment(string clip, float startAt, float length, float seconds, bool travel = false, bool hold = false)
        {
            if (!Has(clip)) return false;
            RebaseTravel();
            travelling = travel;   // the clip itself carries the character forward (the leg raise)
            travelStart = startAt; travelRate = length / seconds; travelBegan = Time.time; travelLast = travelCurve.Evaluate(startAt);
            seconds = Mathf.Max(0.2f, seconds);
            Animator.SetFloat(ClipSpeed, length / seconds);
            bool continuing = frozen && current == clip;
            frozen = false; holdAtEnd = hold;
            if (travel) pinned = false; else PinFeet();
            Animator.CrossFadeInFixedTime(clip, continuing ? 0.05f : blend, 0, startAt);
            current = clip;
            endTime = Time.time + seconds;
            return true;
        }

        /// <summary>Goes back to the walking / standing blend.</summary>
        /// <summary>Stops carrying the character with the clip's own forward travel.</summary>
        private void RebaseTravel() { travelling = false; }

        /// <summary>Goes back to walking/standing; <paramref name="quick"/> makes the blend short (when a walk starts right away).</summary>
        public void Stop(bool quick = false)
        {
            if (current == null) return;
            current = null; frozen = false; holdAtEnd = false;
            RebaseTravel();
            if (Animator != null && Animator.HasState(0, Animator.StringToHash("Locomotion")))
                { Animator.SetFloat(ClipSpeed, 1f); Animator.CrossFadeInFixedTime("Locomotion", quick ? 0.1f : blend * 1.75f, 0, 0f); }   // a longer, softer blend when coming to rest
        }

        public AnimationCurve TravelCurve { get => travelCurve; set => travelCurve = value; }

        private void Update()
        {
            if (travelling && Animator != null)
            {
                float now = travelCurve.Evaluate(travelStart + (Time.time - travelBegan) * travelRate);
                var body = Animator.transform;
                Vector3 step = body.forward * (now - travelLast);
                travelLast = now;
                var mover = body.parent != null ? body.parent : body;
                var agent = mover.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(step); else mover.position += step;
            }
            if (current != null && !frozen && Time.time >= endTime)
            {
                if (holdAtEnd) { frozen = true; Animator.SetFloat(ClipSpeed, 0f); travelling = false; }   // stays in the pose until the next movement
                else Stop();
            }
            UpdatePin();
            KeepAboveGround();
        }
    
        private void PinFeet()
        {
            var a = Animator; if (a == null || !a.isHuman) return;
            pinLeft = a.GetBoneTransform(HumanBodyBones.LeftFoot).position;
            pinRight = a.GetBoneTransform(HumanBodyBones.RightFoot).position;
            pinned = true; pinWeight = 0f; stillFor = 0f;
        }

        private void UpdatePin()
        {
            var a = Animator; if (a == null || !a.isHuman || a.runtimeAnimatorController == null) return;
            bool playing = current != null && !travelling;
            if (!playing && !frozen)
            {
                // standing still: lock the feet once the walk has settled; moving again frees them
                float speed = a.GetFloat(SpeedParam);
                if (speed < 0.05f) { stillFor += Time.deltaTime; if (!pinned && stillFor > 0.35f) PinFeet(); }
                else { stillFor = 0f; pinned = false; }
            }
            if (travelling) pinned = false;
            pinWeight = Mathf.MoveTowards(pinWeight, pinned ? 1f : 0f, Time.deltaTime / 0.18f);
        }

        private void OnAnimatorIK(int layer)
        {
            if (!pinned && pinWeight <= 0f) return;
            var a = Animator; if (a == null) return;
            a.SetIKPositionWeight(AvatarIKGoal.LeftFoot, pinWeight); a.SetIKPositionWeight(AvatarIKGoal.RightFoot, pinWeight);
            a.SetIKPosition(AvatarIKGoal.LeftFoot, pinLeft); a.SetIKPosition(AvatarIKGoal.RightFoot, pinRight);
        }

        private float lift;

        // the walking clip dips the body a little: keep the feet on top of the ground while it carries the character
        private void KeepAboveGround()
        {
            var a = Animator; if (a == null || !a.isHuman) return;
            var body = a.transform; if (body.parent == null) return;
            float want = 0f;
            if (travelling || frozen)
            {
                float low = Mathf.Min(Mathf.Min(a.GetBoneTransform(HumanBodyBones.LeftToes).position.y, a.GetBoneTransform(HumanBodyBones.RightToes).position.y),
                                      Mathf.Min(a.GetBoneTransform(HumanBodyBones.LeftFoot).position.y - 0.07f, a.GetBoneTransform(HumanBodyBones.RightFoot).position.y - 0.07f));
                want = Mathf.Clamp(body.parent.position.y - (low - lift), 0f, 0.25f);
            }
            float next = Mathf.MoveTowards(lift, want, Time.deltaTime * 0.6f);
            if (!Mathf.Approximately(next, lift)) { var p = body.localPosition; p.y += next - lift; body.localPosition = p; lift = next; }
        }
}
}
