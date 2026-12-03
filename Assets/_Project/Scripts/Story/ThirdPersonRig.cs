using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Over-the-shoulder camera behind the story character. It turns after the character smoothly and
    /// moves closer when a tree or wall would be in the way.
    /// </summary>
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class ThirdPersonRig : MonoBehaviour
    {
        [SerializeField, Tooltip("Character the camera follows.")] private Transform body;
        [SerializeField, Min(1f), Tooltip("Metres behind the character.")] private float distance = 3.6f;
        [SerializeField, Min(0.3f), Tooltip("Metres above the ground.")] private float height = 2.6f;
        [SerializeField, Tooltip("Metres to the right of the character (negative: left).")] private float shoulder = 0.2f;
        [SerializeField, Tooltip("Height of the point the camera looks at.")] private float lookHeight = 0.8f;
        [SerializeField, Min(0.5f)] private float turnSharpness = 2.5f;
        [SerializeField, Range(30f, 90f)] private float fieldOfView = 55f;

        private Camera cam;
        private float yaw, orbit, orbitNow;

        /// <summary>Degrees the camera swings round the character (to see an exercise from the side); eases in and out.</summary>
        public float Orbit { get => orbit; set => orbit = value; }

        public float Distance { get => distance; set => distance = Mathf.Clamp(value, 1f, 8f); }
        public float Height { get => height; set => height = Mathf.Clamp(value, 0.4f, 5f); }
        public float Shoulder { get => shoulder; set => shoulder = Mathf.Clamp(value, -1.5f, 1.5f); }

        private void Awake() => cam = GetComponent<Camera>();

        private void OnEnable()
        {
            if (cam == null) cam = GetComponent<Camera>();
            cam.fieldOfView = fieldOfView;
            if (body != null) Snap();
        }

        /// <summary>Jumps straight behind the character.</summary>
        public void Snap()
        {
            yaw = body.eulerAngles.y;
            orbitNow = orbit;
            Place();
        }

        private void LateUpdate()
        {
            yaw = Mathf.LerpAngle(yaw, body.eulerAngles.y, 1f - Mathf.Exp(-turnSharpness * Time.deltaTime));
            orbitNow = Mathf.Lerp(orbitNow, orbit, 1f - Mathf.Exp(-2.5f * Time.deltaTime));
            Place();
        }

        private void Place()
        {
            var turn = Quaternion.Euler(0f, yaw + orbitNow, 0f);
            Vector3 focus = body.position + Vector3.up * lookHeight;
            Vector3 wanted = body.position + Vector3.up * height - turn * Vector3.forward * distance + turn * Vector3.right * shoulder;

            // keep trees, walls and props out of the way
            Vector3 toCamera = wanted - focus;
            float length = toCamera.magnitude;
            if (length > 0.01f && Physics.SphereCast(focus, 0.25f, toCamera / length, out var hit, length, ~0, QueryTriggerInteraction.Ignore))
                wanted = focus + toCamera / length * Mathf.Max(0.7f, hit.distance);

            transform.position = wanted;
            transform.rotation = Quaternion.LookRotation(focus + turn * Vector3.right * (shoulder * 0.5f) - wanted);
        }
    }
}
