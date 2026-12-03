using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Side bend: two reps peering into the cab from each side, then two at the front, lifting the
    /// bonnet and checking the engine until it smokes. Afterwards the phone comes out: no signal.
    /// </summary>
    public sealed class VehicleCheckAction : StoryAction
    {
        [Header("Stations")]
        [SerializeField] private Transform leftSpot;
        [SerializeField] private Transform rightSpot;
        [SerializeField] private Transform frontSpot;
        [SerializeField] private Transform leftWindow;
        [SerializeField] private Transform rightWindow;
        [SerializeField] private Transform engine;

        [Header("Bonnet")]
        [SerializeField] private Transform hoodHinge;
        [SerializeField, Tooltip("Front edge of the bonnet, a child of the hinge.")] private Transform hoodEdge;
        [SerializeField] private float hoodAngle = 55f;
        [SerializeField] private GameObject smoke;

        [Header("Phone")]
        [SerializeField] private Transform phone;
        [SerializeField] private GameObject searchingScreen;
        [SerializeField] private GameObject noSignalScreen;
        [SerializeField, Tooltip("What the character notices afterwards: the old forest trail.")]
        private Transform trailPoint;

        [Header("Packed bag (carried here from the picnic)")]
        [SerializeField] private Transform bag;
        [SerializeField, Tooltip("Spot on the ground beside the vehicle where the bag is set down.")] private Transform bagDown;
        [SerializeField, Tooltip("Picks the bag up again and puts it on at the end.")] private ShoulderBagAction shoulder;

        protected override IEnumerable<Transform> Props()
        {
            yield return hoodHinge; yield return smoke.transform; yield return phone;
            yield return searchingScreen.transform; yield return noSignalScreen.transform;
            yield return bag;
            if (bag.childCount > 0) yield return bag.GetChild(0);
        }

        public override IEnumerator Prepare(StoryStage stage, int rep, int reps)
        {
            int station = Station(rep, reps);
            if (rep == 0 || station != Station(rep - 1, reps))
            {
                stage.Overlay.SetPrompt(rep == 0 ? "Walking to the vehicle..." : "Moving round the vehicle...");
                var spot = station == 0 ? leftSpot : station == 1 ? rightSpot : frontSpot;
                yield return stage.WalkTo(spot);
                // the navigation mesh stops short of the paintwork; take the last step to within reach
                yield return stage.StepTo(spot.position, spot.position + spot.forward);
                if (rep == 0 && bag.gameObject.activeInHierarchy) yield return SetBagDown(stage);   // (the bag is already on his back)
            }
            stage.View.LookAt(Target(station).position);
        }

        public override IEnumerator Rep(StoryStage stage, int rep, int reps, float seconds)
        {
            int station = Station(rep, reps);
            bool secondAtStation = rep > 0 && Station(rep - 1, reps) == station;
            float side = rep % 2 == 0 ? -1f : 1f; // lean left, then right
            Side hand = side < 0f ? Side.Left : Side.Right;
            Vector3 target = Target(station).position;
            Quaternion closed = hoodHinge.localRotation;
            bool liftsHood = station == 2 && !secondAtStation;
            stage.Clip(liftsHood ? "Act_OpenLid" : station == 2 ? "Act_ReachFront" : "Act_Inspect", seconds * (liftsHood ? 1.5f : 1.2f));

            yield return Over(seconds * (liftsHood ? 1.5f : 1.2f), t =>
            {
                float w = Phase(t, 0f, 0.4f) - Phase(t, 0.68f, 1f);
                stage.View.LeanSide = side * 0.34f * w;
                stage.View.Roll = side * 17f * w;
                stage.View.Crouch = 0.1f * w;
                Vector3 right = stage.Character.right;
                stage.View.LookAt(target + right * (side * 0.2f * w));

                if (liftsHood)
                {
                    // both hands take the front edge and push it up
                    hoodHinge.localRotation = closed * Quaternion.Euler(-hoodAngle * Phase(t, 0.28f, 0.78f), 0f, 0f);
                    if (t < 0.7f)
                    {
                        stage.Limbs.Reach(Side.Left, hoodEdge.position - right * 0.3f);
                        stage.Limbs.Reach(Side.Right, hoodEdge.position + right * 0.3f);
                    }
                    else { stage.Limbs.Rest(Side.Left); stage.Limbs.Rest(Side.Right); }
                }
                else if (station == 2)
                {
                    // reach in and try a part; it starts to smoke
                    if (t > 0.1f && t < 0.75f) stage.Limbs.Reach(hand, target + right * (Mathf.Sin(t * 40f) * 0.03f));
                    else stage.Limbs.Rest(hand);
                    if (t > 0.55f) smoke.SetActive(true);
                }
                else
                {
                    // a hand braced on the window sill while peering in
                    if (t > 0.1f && t < 0.75f) stage.Limbs.Reach(hand, target + right * (side * 0.34f) + Vector3.down * 0.22f);
                    else stage.Limbs.Rest(hand);
                }
            });
        }

        public override IEnumerator End(StoryStage stage)
        {
            smoke.SetActive(true);
            stage.Overlay.SetPrompt("The engine will not start. Try the phone...");
            Vector3 eye = stage.Character.position + Vector3.up * stage.View.EyeHeight;
            Vector3 level = eye + stage.Character.forward * 2f + Vector3.down * 0.5f;
            stage.View.LookAt(level);
            yield return new WaitForSeconds(0.8f);

            Transform camera = stage.View.transform;
            phone.SetParent(camera, false);
            phone.gameObject.SetActive(true);
            searchingScreen.SetActive(true);
            noSignalScreen.SetActive(false);

            Vector3 pocket = new Vector3(0.3f, -0.65f, 0.3f), read = new Vector3(0.05f, -0.07f, 0.34f), raised = new Vector3(0.09f, 0.03f, 0.42f);
            stage.Clip("Act_PhoneCheck", 2.4f);
            yield return Over(0.8f, t => HoldPhone(stage, Vector3.Lerp(pocket, read, Phase(t, 0f, 1f))));
            // seen from the isometric camera the screen pops up over the game instead
            if (stage.Limbs.BodyMode) stage.Overlay.ShowPhone(StoryOverlay.PhoneState.Searching);
            yield return Over(1.4f, t => HoldPhone(stage, read));

            // hold it up high, hunting for a signal
            stage.Overlay.SetPrompt("Searching for a signal...");
            stage.Clip("Act_PhoneSearch", 2f);
            yield return Over(2f, t =>
            {
                float up = Phase(t, 0f, 0.4f) - Phase(t, 0.75f, 1f);
                float sweep = Mathf.Sin(t * Mathf.PI * 2f) * 0.9f * up;
                stage.View.LookAt(level + Vector3.up * (2.3f * up) + stage.Character.right * sweep);
                HoldPhone(stage, Vector3.Lerp(read, raised, up));
            });

            searchingScreen.SetActive(false);
            noSignalScreen.SetActive(true);
            stage.Overlay.SetPrompt("No signal.");
            if (stage.Limbs.BodyMode) stage.Overlay.ShowPhone(StoryOverlay.PhoneState.NoSignal);
            stage.Clip("Act_PhoneCheck", 3.7f);
            yield return Over(3f, t => HoldPhone(stage, read));
            yield return Over(0.7f, t => HoldPhone(stage, Vector3.Lerp(read, pocket, Phase(t, 0f, 1f))));
            stage.Overlay.ShowPhone(StoryOverlay.PhoneState.Hidden);
            phone.gameObject.SetActive(false);
            stage.Limbs.Rest(Side.Right);

            stage.Overlay.SetPrompt("An old trail leads into the forest...");
            stage.View.LookAt(trailPoint.position);
            yield return new WaitForSeconds(2f);

            stage.Overlay.SetPrompt("Time to go.");
            if (shoulder != null) yield return shoulder.Begin(stage);   // only does anything when the bag was not packed onto his back yet
        }

        // crouches and puts the carried bag on the ground so both hands are free for the vehicle
        private IEnumerator SetBagDown(StoryStage stage)
        {
            stage.Overlay.SetPrompt("Setting the bag down...");
            var item = new StoryItem(bag);
            float half = Mathf.Min(item.Size.x, item.Size.z) * 0.4f;
            Vector3 from = item.Centre, to = bagDown.position + Vector3.up * (item.Size.y * 0.5f);
            yield return Over(1.2f, t =>
            {
                float s = Phase(t, 0.1f, 1f);
                stage.View.LookAt(Vector3.Lerp(from, to, s));
                stage.View.Crouch = 0.5f * Mathf.Sin(s * Mathf.PI);
                stage.Limbs.Carry(item, stage.Limbs.ToView(Vector3.Lerp(from, to, s)), half, true);
            });
            stage.Limbs.StopCarrying();
            stage.Limbs.Rest(Side.Left);
            stage.View.ClearMotion();
        }

        private void HoldPhone(StoryStage stage, Vector3 viewPoint)
        {
            phone.localPosition = viewPoint;
            phone.localRotation = Quaternion.LookRotation(viewPoint.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, 4f);
            stage.Limbs.Reach(Side.Right, stage.Limbs.FromView(viewPoint + new Vector3(0.075f, -0.17f, 0.05f)));
        }

        // the first third of the reps on the left, the next third on the right, the rest at the front
        private static int Station(int rep, int reps) => Mathf.Min(2, rep * 3 / reps);

        private Transform Target(int station) => station == 0 ? leftWindow : station == 1 ? rightWindow : engine;
    }
}
