using System;
using System.Collections;
using CampfireAdventure.CameraSystem;
using CampfireAdventure.Player;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace CampfireAdventure.Story
{
    public enum StoryCameraMode
    {
        Isometric = 0,
        FirstPerson = 1,
        ThirdPerson = 2,
    }

    /// <summary>Moves the story character and shows the story in the chosen view: isometric, first person or third person.</summary>
    [DisallowMultipleComponent]
    public sealed class StoryStage : MonoBehaviour
    {
        [Header("Character")]
        [SerializeField] private AutoNavigationController navigation;
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private SkinnedMeshRenderer body;
        [SerializeField, Tooltip("Backpack on the character's back; hidden until the closing beat.")]
        private GameObject carriedBackpack;

        [Header("Isometric view")]
        [SerializeField] private Camera followCamera;
        [SerializeField] private IsometricCameraController follow;

        [Header("Third-person view")]
        [SerializeField] private Camera thirdCamera;
        [SerializeField] private ThirdPersonRig third;

        [Header("First-person view")]
        [SerializeField] private Camera viewCamera;
        [SerializeField] private FirstPersonRig view;
        [SerializeField] private FirstPersonLimbs limbs;

        [Header("Camera choice")]
        [SerializeField, Tooltip("Which view the story is shown in. Players (and the team lead) can change it in the game with F6 or the camera buttons.")]
        private StoryCameraMode mode = StoryCameraMode.Isometric;
        [SerializeField, Min(2f), Tooltip("Isometric camera: orthographic half-height while the character handles things.")]
        private float actionZoom = 3.4f;

        [Header("Walking")]
        [SerializeField, Min(0.5f), Tooltip("Walking pace of the story character (m/s). The walk and run cycles follow it, so the feet do not slide.")]
        private float walkSpeed = 2.3f;
        [SerializeField, Min(30f), Tooltip("Turning speed while walking, degrees per second.")] private float turnSpeed = 300f;
        [SerializeField, Min(0.1f), Tooltip("How far the body keeps from solid things (trees, the car, crates, fences).")] private float bodyRadius = 0.3f;
        [SerializeField, Tooltip("Third person: how far (degrees) the camera swings round to see the exercise from the side.")] private float actionOrbit = 42f;

        [SerializeField] private StoryOverlay overlay;

        public const string ModeKey = "Story.CameraMode";

        private Camera currentShot, lastShot;
        private bool inAction, lastWasAction;
        private float walkingZoom, baseYaw;
        private Action pendingArrived;
        private Action<string> pendingFailed;

        public Transform Character => agent.transform;
        public FirstPersonRig View => view;
        public FirstPersonLimbs Limbs => limbs;
        public StoryOverlay Overlay => overlay;

        private StoryClipPlayer clipPlayer;

        /// <summary>
        /// Plays an authored movement (Animations/Story) on the visible character, stretched to <paramref name="seconds"/>.
        /// Only when the body is on screen (isometric / third person).
        /// </summary>
        public void Clip(string clip, float seconds)
        {
            if (limbs == null || !limbs.BodyMode) return;
            if (clipPlayer == null) clipPlayer = agent.GetComponentInChildren<StoryClipPlayer>();
            if (clipPlayer != null) clipPlayer.Play(clip, seconds);
        }

        /// <summary>Plays part of a long clip at its own speed (one step of the walk, for instance).</summary>
        public void ClipFrom(string clip, float startAt, float seconds)
        {
            if (limbs == null || !limbs.BodyMode) return;
            if (clipPlayer == null) clipPlayer = agent.GetComponentInChildren<StoryClipPlayer>();
            if (clipPlayer != null) clipPlayer.PlayFrom(clip, startAt, seconds);
        }

        /// <summary>Plays a stretch of a long clip squeezed into <paramref name="seconds"/>.</summary>
        public void ClipSegment(string clip, float startAt, float length, float seconds)
        {
            if (limbs == null || !limbs.BodyMode) return;
            if (clipPlayer == null) clipPlayer = agent.GetComponentInChildren<StoryClipPlayer>();
            if (clipPlayer != null) clipPlayer.PlaySegment(clip, startAt, length, seconds);
        }

        /// <summary>Plays the full bend down to the ground and back up (Brady's own pick-up animation): hand reaches the floor.</summary>
        public void ClipPickup(float seconds)
        {
            if (limbs == null || !limbs.BodyMode) return;
            if (clipPlayer == null) clipPlayer = agent.GetComponentInChildren<StoryClipPlayer>();
            if (clipPlayer == null) return;
            if (!clipPlayer.PlaySegment("Pickup", 0.7f, 4.2f, seconds)) clipPlayer.Play("Act_ReachFloor", seconds);
        }

        /// <summary>Goes back to the walking / standing animation.</summary>
        public void ClipOff(bool quick = false)
        {
            if (clipPlayer == null) clipPlayer = agent.GetComponentInChildren<StoryClipPlayer>();
            if (clipPlayer != null) clipPlayer.Stop(quick);
        }
        public ThirdPersonRig Third => third;
        public bool FirstPerson => viewCamera.gameObject.activeSelf;
        public int WalkFailures { get; private set; }

        // ---------- cameras ----------

        public StoryCameraMode Mode => mode;

        public float ActionZoom
        {
            get => actionZoom;
            set { actionZoom = Mathf.Clamp(value, 2f, 12f); if (inAction && mode == StoryCameraMode.Isometric) follow.OrthographicSize = actionZoom; }
        }

        private void Awake()
        {
            walkingZoom = follow != null ? follow.OrthographicSize : 9f;
            baseYaw = follow != null ? follow.Yaw : 45f;
            agent.speed = walkSpeed; agent.angularSpeed = turnSpeed; agent.acceleration = 4.5f;
            if (PlayerPrefs.HasKey(ModeKey)) mode = (StoryCameraMode)Mathf.Clamp(PlayerPrefs.GetInt(ModeKey), 0, 2);
        }

        // the body stays outside solid things: the direct steps of the story do not use the navigation mesh
        private static readonly Collider[] inside = new Collider[16];
        private static readonly Vector3[] Rays = BuildRays();
        private static Vector3[] BuildRays()
        {
            var rays = new Vector3[12];
            for (int i = 0; i < rays.Length; i++) { float a = i * Mathf.PI * 2f / rays.Length; rays[i] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); }
            return rays;
        }

        private void LateUpdate() => KeepOutOfSolids();

        private void KeepOutOfSolids()
        {
            Vector3 position = Character.position;
            Vector3 push = Vector3.zero;
            foreach (float height in new[] { 0.4f, 0.85f })
            {
                Vector3 centre = position + Vector3.up * height;
                foreach (var ray in Rays)
                {
                    if (!Physics.Raycast(centre, ray, out var hit, bodyRadius, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.collider.transform.IsChildOf(Character)) continue;
                    if (Mathf.Abs(hit.normal.y) > 0.75f) continue;                       // ground and gentle slopes
                    if (hit.collider.bounds.max.y - position.y < 0.45f) continue;        // low things are stepped over
                    push -= ray * (bodyRadius - hit.distance);
                }
            }
            // already inside something (a direct step or a new spot put the body in it): walk out of it
            Vector3 middle = position + Vector3.up * 0.6f;
            int count = Physics.OverlapSphereNonAlloc(middle, 0.2f, inside, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var c = inside[i];
                if (c.transform.IsChildOf(Character) || c.bounds.max.y - position.y < 0.45f) continue;
                if (c is MeshCollider m && !m.convex) continue; // closest point is not available on those
                if ((c.ClosestPoint(middle) - middle).sqrMagnitude > 1e-6f) continue;
                Vector3 away = middle - c.bounds.center; away.y = 0f;
                if (away.sqrMagnitude < 1e-4f) away = -Character.forward;
                push += away.normalized * 0.12f;
            }
            if (push.sqrMagnitude < 1e-6f) return;
            push = Vector3.ClampMagnitude(push, 0.15f);
            if (agent.enabled && agent.isOnNavMesh) agent.Move(push); else Character.position += push;
        }

        // F6 changes the view: isometric, first person, third person
        private void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.f6Key.wasPressedThisFrame) SetMode((StoryCameraMode)(((int)mode + 1) % 3));
        }

        /// <summary>Changes the view in the middle of the story; the current moment carries on in the new one.</summary>
        public void SetMode(StoryCameraMode newMode)
        {
            if (newMode == mode) return;
            mode = newMode;
            PlayerPrefs.SetInt(ModeKey, (int)mode);
            bool action = lastWasAction;
            inAction = false;
            if (lastShot != null || action || currentShot != null || followCamera.enabled || FirstPerson || thirdCamera.gameObject.activeSelf)
            {
                if (action) ShowAction(); else ShowShot(lastShot);
            }
        }

        /// <summary>Which side the isometric camera looks from; null puts it back to the usual one.</summary>
        public void SetCameraYaw(float? yaw)
        {
            if (follow != null) follow.Yaw = yaw ?? baseYaw;
        }

        public void FlipIsometricSide() { if (follow != null) follow.Yaw = follow.Yaw + 180f; }

        /// <summary>Walking pose for moves the stage makes itself (the navigation agent animates its own).</summary>
        public void Gait(float speed)
        {
            // the player's animation driver measures how the character really moves, so there is nothing to feed it
        }

        /// <summary>The camera for a hands-on moment, in the chosen view (the isometric one comes in closer).</summary>
        public void ShowAction()
        {
            lastWasAction = true;
            bool entering = !inAction;
            inAction = true;
            switch (mode)
            {
                case StoryCameraMode.FirstPerson: ShowFirstPerson(); break;
                case StoryCameraMode.ThirdPerson: ShowThirdPerson(entering); break;
                default:
                    ShowIsometricBody();
                    follow.OrthographicSize = actionZoom;
                    if (entering) { limbs.ResetLimbs(); follow.SnapToTarget(); }
                    break;
            }
        }

        /// <summary>Everything else (walking, openings, closings): a story shot in the isometric view, or the chosen personal view.</summary>
        public void ShowShot(Camera shot)
        {
            lastShot = shot;
            lastWasAction = false;
            inAction = false;
            if (mode == StoryCameraMode.FirstPerson) { ShowFirstPerson(); limbs.ResetLimbs(); return; }
            if (mode == StoryCameraMode.ThirdPerson) { ShowThirdPerson(true); return; }

            bool wasOther = FirstPerson || thirdCamera.gameObject.activeSelf || !Mathf.Approximately(follow.OrthographicSize, walkingZoom);
            follow.OrthographicSize = walkingZoom;
            limbs.ResetLimbs();
            thirdCamera.gameObject.SetActive(false);
            viewCamera.gameObject.SetActive(false);
            body.shadowCastingMode = ShadowCastingMode.On;
            SetPackShadowsOnly(false);
            overlay.AtTop = false;
            if (currentShot != null && currentShot != shot) currentShot.gameObject.SetActive(false);
            bool changed = currentShot != shot || wasOther;
            currentShot = shot;
            if (shot != null) shot.gameObject.SetActive(true);
            followCamera.enabled = shot == null;
            if (shot == null && changed) follow.SnapToTarget();
        }

        private void ShowIsometricBody()
        {
            if (currentShot != null) currentShot.gameObject.SetActive(false);
            currentShot = null;
            thirdCamera.gameObject.SetActive(false);
            viewCamera.gameObject.SetActive(false);
            body.shadowCastingMode = ShadowCastingMode.On;
            SetPackShadowsOnly(false);
            overlay.AtTop = false;
            limbs.SetBodyMode(true, agent.GetComponentInChildren<Animator>());
            followCamera.enabled = true;
        }

        private void ShowThirdPerson(bool reset)
        {
            if (currentShot != null) currentShot.gameObject.SetActive(false);
            currentShot = null;
            followCamera.enabled = false;
            viewCamera.gameObject.SetActive(false);
            body.shadowCastingMode = ShadowCastingMode.On;
            SetPackShadowsOnly(false);
            overlay.AtTop = false;
            limbs.SetBodyMode(true, agent.GetComponentInChildren<Animator>());
            bool wasOn = thirdCamera.gameObject.activeSelf;
            thirdCamera.gameObject.SetActive(true);
            if (!wasOn) third.Snap();
            third.Orbit = inAction ? actionOrbit : 0f;
            if (reset || !wasOn) limbs.ResetLimbs();
        }

        private void ShowFirstPerson()
        {
            limbs.SetBodyMode(false);
            thirdCamera.gameObject.SetActive(false);
            if (currentShot != null) currentShot.gameObject.SetActive(false);
            currentShot = null;
            followCamera.enabled = false;
            body.shadowCastingMode = ShadowCastingMode.ShadowsOnly; // the body would block the eyes
            SetPackShadowsOnly(true);
            overlay.AtTop = true;
            if (FirstPerson) return;
            viewCamera.gameObject.SetActive(true);
            view.ClearMotion();
            view.LookAhead();
            view.Snap();
            limbs.ResetLimbs();
        }

        public void WearBackpack(bool worn)
        {
            if (carriedBackpack != null) carriedBackpack.SetActive(worn);
            if (worn) SetPackShadowsOnly(FirstPerson);
        }

        // the worn pack would poke into the first-person view, so it only casts its shadow there
        private void SetPackShadowsOnly(bool shadowsOnly)
        {
            if (carriedBackpack == null) return;
            foreach (var r in carriedBackpack.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = shadowsOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        // ---------- movement ----------

        public void Place(Transform spot)
        {
            if (spot == null) return;
            agent.enabled = false;
            var position = spot.position;
            if (NavMesh.SamplePosition(position, out var hit, 2f, NavMesh.AllAreas)) position = hit.position;
            Character.SetPositionAndRotation(position, spot.rotation);
            agent.enabled = true;
        }

        /// <summary>Walks along the navigation mesh to a marker and turns to its facing.</summary>
        public IEnumerator WalkTo(Transform spot)
        {
            if (spot == null) yield break;
            view.LookAhead();
            if (!agent.enabled) agent.enabled = true; // after a direct step the agent resumes from where it stands

            if (navigation.DistanceTo(spot.position) > 0.3f)
            {
                bool done = false;
                string failure = null;
                pendingArrived = () => done = true;
                pendingFailed = reason => { failure = reason; done = true; };
                navigation.Arrived += pendingArrived;
                navigation.Failed += pendingFailed;
                if (!navigation.TryStartNavigation(spot.position, out string startFailure)) { failure = startFailure; done = true; }
                while (!done) yield return null;
                DetachNavigation();

                if (failure != null)
                {
                    // never leave the player stuck mid-story: report it and put the character on the spot
                    WalkFailures++;
                    Debug.LogWarning($"[Story] Could not walk to {spot.name}: {failure}", spot);
                    Place(spot);
                }
            }

            agent.updateRotation = false;
            while (Quaternion.Angle(Character.rotation, spot.rotation) > 1f)
            {
                Character.rotation = Quaternion.RotateTowards(Character.rotation, spot.rotation, 220f * Time.deltaTime);
                yield return null;
            }
            agent.updateRotation = true;
        }

        /// <summary>A short, direct move to stand within arm's reach of something, turning to face it.</summary>
        public IEnumerator StepTo(Vector3 position, Vector3 faceToward, float speed = 1.4f)
        {
            agent.enabled = false;
            Vector3 from = Character.position;
            position.y = from.y;
            Vector3 facing = faceToward - position;
            facing.y = 0f;
            Quaternion fromRotation = Character.rotation;
            Quaternion toRotation = facing.sqrMagnitude > 0.001f ? Quaternion.LookRotation(facing) : fromRotation;
            // steady run speed (the run legs match the ground they cover: no gliding), turning while it goes
            float distance = Vector3.Distance(from, position);
            speed = Mathf.Max(speed, 2.4f);
            float seconds = Mathf.Max(0.3f, distance / speed);

            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                Character.SetPositionAndRotation(Vector3.Lerp(from, position, k), Quaternion.Slerp(fromRotation, toRotation, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.6f))));
                Gait(distance > 0.05f ? speed : 0f);
                yield return null;
            }
            Gait(0f);
            Character.SetPositionAndRotation(position, toRotation);
        }

        public void ResetStage()
        {
            DetachNavigation();
            navigation.Cancel();
            overlay.ShowPhone(StoryOverlay.PhoneState.Hidden);
            WalkFailures = 0;
            view.ClearMotion();
            view.LookAhead();
            limbs.ResetLimbs();
            ShowShot(null);
            WearBackpack(false);
        }

        private void OnDisable() => DetachNavigation();

        private void DetachNavigation()
        {
            if (navigation == null) return;
            if (pendingArrived != null) navigation.Arrived -= pendingArrived;
            if (pendingFailed != null) navigation.Failed -= pendingFailed;
            pendingArrived = null;
            pendingFailed = null;
        }
    }
}
