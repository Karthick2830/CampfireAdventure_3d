using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Eye-level camera for the story moments. Follows the character's position, looks where the
    /// action tells it to, and adds the body movement of each exercise (crouch, lean, hop).
    /// </summary>
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    public sealed class FirstPersonRig : MonoBehaviour
    {
        [SerializeField, Tooltip("Character whose position and facing the camera follows.")]
        private Transform body;

        [SerializeField, Min(0.5f)] private float eyeHeight = 1.4f;
        [SerializeField, Tooltip("Resting downward look while walking, in degrees.")] private float walkPitch = 12f;
        [SerializeField, Min(1f)] private float turnSharpness = 6f;
        [SerializeField, Min(0f), Tooltip("Height of the walking head bob.")] private float bobHeight = 0.025f;

        private Vector3? lookPoint;
        private Quaternion aim;
        private Vector3 lastBodyPosition;
        private float stride, bobWeight;

        /// <summary>Metres the eyes drop (squat).</summary>
        public float Crouch { get; set; }
        /// <summary>Metres the head moves to the character's right (side bend).</summary>
        public float LeanSide { get; set; }
        /// <summary>Head tilt in degrees, positive toward the character's right.</summary>
        public float Roll { get; set; }
        /// <summary>Metres the eyes rise (hop).</summary>
        public float Lift { get; set; }

        public float EyeHeight { get => eyeHeight; set => eyeHeight = Mathf.Clamp(value, 0.8f, 2f); }

        public void LookAt(Vector3 point) => lookPoint = point;

        public void LookAhead() => lookPoint = null;

        public void ClearMotion() => Crouch = LeanSide = Roll = Lift = 0f;

        /// <summary>Jumps straight to the current pose, without easing.</summary>
        public void Snap()
        {
            lastBodyPosition = body.position;
            stride = bobWeight = 0f;
            transform.position = EyePosition(0f);
            aim = Aim(transform.position);
            transform.rotation = aim;
        }

        private void OnEnable()
        {
            if (body != null) Snap();
        }

        private void LateUpdate()
        {
            Vector3 moved = body.position - lastBodyPosition;
            lastBodyPosition = body.position;
            moved.y = 0f;
            float speed = Time.deltaTime > 0f ? moved.magnitude / Time.deltaTime : 0f;
            bobWeight = Mathf.MoveTowards(bobWeight, Mathf.Clamp01(speed / 2f), 4f * Time.deltaTime);
            stride += moved.magnitude * 4.2f;

            transform.position = EyePosition(Mathf.Abs(Mathf.Sin(stride)) * bobHeight * bobWeight);
            aim = Quaternion.Slerp(aim, Aim(transform.position), 1f - Mathf.Exp(-turnSharpness * Time.deltaTime));
            transform.rotation = aim * Quaternion.Euler(0f, 0f, -Roll);
        }

        private Vector3 EyePosition(float bob) =>
            body.position + Vector3.up * (eyeHeight - Crouch + Lift + bob) + body.right * LeanSide;

        private Quaternion Aim(Vector3 eye)
        {
            if (lookPoint.HasValue)
            {
                Vector3 direction = lookPoint.Value - eye;
                if (direction.sqrMagnitude > 0.01f)
                {
                    float flat = new Vector2(direction.x, direction.z).magnitude;
                    float pitch = Mathf.Clamp(Mathf.Atan2(-direction.y, flat) * Mathf.Rad2Deg, -55f, 70f);
                    float yaw = flat > 0.05f ? Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg : body.eulerAngles.y;
                    return Quaternion.Euler(pitch, yaw, 0f);
                }
            }
            return Quaternion.Euler(walkPitch, body.eulerAngles.y, 0f);
        }
    }
}
