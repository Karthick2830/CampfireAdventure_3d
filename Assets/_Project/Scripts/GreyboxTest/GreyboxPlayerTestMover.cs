using UnityEngine;
using UnityEngine.InputSystem;

namespace CampfireAdventure.GreyboxTest
{
    /// <summary>
    /// TEMPORARY greybox test mover: WASD / arrows / left stick, Shift to sprint, camera-relative.
    /// [ and ] jump to previous/next day waypoint, Home returns to the Day 1 spawn, T toggles tree canopies.
    /// Not part of the game; delete together with the Greybox test capsule.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class GreyboxPlayerTestMover : MonoBehaviour
    {
        [SerializeField] private float walkSpeed = 6f;
        [SerializeField] private float sprintMultiplier = 2.4f;
        [SerializeField] private float gravity = -25f;
        [SerializeField] private Transform[] dayWaypoints;
        [SerializeField] private Transform spawn;

        /// <summary>Set by automated tests; overrides keyboard input when UseScriptedInput is true.</summary>
        public Vector2 ScriptedInput;
        public bool UseScriptedInput;
        public bool ScriptedSprint;

        private CharacterController cc;
        private float verticalVelocity;
        private int dayIndex;
        private Renderer[] canopies;
        private bool canopiesVisible = true;
        private Camera cam;

        public int NearestDay { get; private set; }

        private void Awake()
        {
            cc = GetComponent<CharacterController>();
            cam = Camera.main;
        }

        private void Start()
        {
            var list = new System.Collections.Generic.List<Renderer>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.name.StartsWith("Canopy")) list.Add(r);
            canopies = list.ToArray();
        }

        private void Update()
        {
            if (cam == null) cam = Camera.main;
            var kb = Keyboard.current;
            Vector2 input = Vector2.zero;
            bool sprint = false;

            if (UseScriptedInput) { input = ScriptedInput; sprint = ScriptedSprint; }
            else
            {
                if (kb != null)
                {
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1;
                    sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                    if (kb.rightBracketKey.wasPressedThisFrame) Teleport(1);
                    if (kb.leftBracketKey.wasPressedThisFrame) Teleport(-1);
                    if (kb.homeKey.wasPressedThisFrame && spawn != null) TeleportTo(spawn.position);
                    if (kb.tKey.wasPressedThisFrame) ToggleCanopies();
                }
                var pad = Gamepad.current;
                if (pad != null) { input += pad.leftStick.ReadValue(); sprint |= pad.leftTrigger.isPressed; }
            }
            input = Vector2.ClampMagnitude(input, 1f);

            // mouse wheel / Q E zoom for the orthographic follow camera
            if (cam != null && cam.orthographic)
            {
                float zoom = 0f;
                if (Mouse.current != null) zoom += Mouse.current.scroll.ReadValue().y * 0.01f;
                if (kb != null) { if (kb.eKey.isPressed) zoom += 0.05f; if (kb.qKey.isPressed) zoom -= 0.05f; }
                if (Mathf.Abs(zoom) > 0.0001f) cam.orthographicSize = Mathf.Clamp(cam.orthographicSize - zoom * 6f, 5f, 26f);
            }

            Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
            fwd.y = 0; fwd = fwd.sqrMagnitude < 0.001f ? Vector3.forward : fwd.normalized;
            Vector3 right = new Vector3(fwd.z, 0, -fwd.x);
            Vector3 move = (fwd * input.y + right * input.x) * walkSpeed * (sprint ? sprintMultiplier : 1f);

            if (cc.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            move.y = verticalVelocity;
            cc.Move(move * Time.deltaTime);

            Vector3 flat = new Vector3(move.x, 0, move.z);
            if (flat.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 12f * Time.deltaTime);

            UpdateNearestDay();
        }

        public void TeleportTo(Vector3 p)
        {
            cc.enabled = false; transform.position = p + Vector3.up * 1.2f; cc.enabled = true; verticalVelocity = 0;
        }

        private void Teleport(int step)
        {
            if (dayWaypoints == null || dayWaypoints.Length == 0) return;
            dayIndex = (NearestDay + step + dayWaypoints.Length) % dayWaypoints.Length;
            TeleportTo(dayWaypoints[dayIndex].position + new Vector3(0, 0, -4f));
        }

        private void ToggleCanopies()
        {
            canopiesVisible = !canopiesVisible;
            foreach (var r in canopies) if (r) r.enabled = canopiesVisible;
        }

        private void UpdateNearestDay()
        {
            if (dayWaypoints == null) return;
            float best = float.MaxValue;
            for (int i = 0; i < dayWaypoints.Length; i++)
            {
                float d = (dayWaypoints[i].position - transform.position).sqrMagnitude;
                if (d < best) { best = d; NearestDay = i; }
            }
        }

        private void OnGUI()
        {
            string name = dayWaypoints != null && dayWaypoints.Length > NearestDay ? dayWaypoints[NearestDay].name.Replace("WP_", "") : "";
            GUI.Label(new Rect(12, 10, 760, 60),
                "GREYBOX TEST  |  Nearest: " + name + "\nWASD move  Shift sprint  [ ] prev/next day  Home = Day 1  T = toggle tree canopies");
        }
    }
}
