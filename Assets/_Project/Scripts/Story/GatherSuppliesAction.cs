using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Squat: the left hand holds the bag; each rep crouches to one picnic thing, picks it up with the
    /// right hand and puts it in the bag. The packed bag goes back on the blanket.
    /// </summary>
    public sealed class GatherSuppliesAction : StoryAction
    {
        [SerializeField] private Transform bag;
        [SerializeField] private Transform[] supplies = new Transform[0];
        [SerializeField, Tooltip("Where the bag is held, relative to the camera.")]
        private Vector3 holdPoint = new Vector3(-0.36f, -0.46f, 0.66f);
        [SerializeField] private float standOff = 0.55f;
        [SerializeField] private float squatDepth = 0.6f;

        private StoryItem bagItem;
        private Vector3 home;
        private Quaternion homeRotation;

        protected override IEnumerable<Transform> Props()
        {
            yield return bag;
            if (bag.childCount > 0) yield return bag.GetChild(0);
            foreach (var supply in supplies) yield return supply;
        }

        public override IEnumerator Begin(StoryStage stage)
        {
            bagItem = new StoryItem(bag);
            home = bagItem.Centre;
            homeRotation = bag.rotation;
            stage.View.LookAt(home);
            yield return stage.StepTo(StandBefore(stage.Character.position, home, standOff), home);

            Vector3 top = home + Vector3.up * (bagItem.Size.y * 0.35f);
            yield return Over(1.3f, t =>
            {
                stage.View.Crouch = squatDepth * (Phase(t, 0f, 0.4f) - Phase(t, 0.55f, 1f));
                if (t < 0.45f)
                {
                    stage.Limbs.Reach(Side.Left, top);
                    return;
                }
                float s = Phase(t, 0.45f, 1f);
                Vector3 from = stage.Limbs.ToView(home);
                stage.Limbs.Carry(bagItem, Vector3.Lerp(from, holdPoint, s), bagItem.Size.x * 0.4f, true);
            });
        }

        public override IEnumerator Prepare(StoryStage stage, int rep, int reps)
        {
            var supply = supplies[rep % supplies.Length];
            Vector3 centre = new StoryItem(supply).Centre;
            stage.View.LookAt(centre);
            yield return stage.StepTo(StandBefore(stage.Character.position, centre, standOff), centre);
        }

        public override IEnumerator Rep(StoryStage stage, int rep, int reps, float seconds)
        {
            var supply = supplies[rep % supplies.Length];
            var item = new StoryItem(supply);
            Vector3 start = item.Centre;
            Vector3 scale = supply.localScale;
            bool holding = false, released = false;
            Vector3 releasedAt = start;

            yield return Over(seconds * 1.25f, t =>
            {
                stage.View.Crouch = squatDepth * (Phase(t, 0f, 0.38f) - Phase(t, 0.52f, 0.8f));
                stage.View.LookAt(Vector3.Lerp(start, start + Vector3.up * 0.45f, Phase(t, 0.52f, 0.8f)));
                Vector3 mouth = stage.Limbs.FromView(holdPoint + new Vector3(0.08f, 0.24f, -0.02f));

                if (t < 0.45f) stage.Limbs.Reach(Side.Right, start + Vector3.up * (item.Size.y * 0.2f));
                else if (t < 0.82f)
                {
                    if (!holding) { holding = true; stage.Limbs.Hold(Side.Right, item); }
                    stage.Limbs.Reach(Side.Right, Vector3.Lerp(start, mouth, Phase(t, 0.52f, 0.82f)));
                }
                else
                {
                    if (!released) { released = true; stage.Limbs.Drop(Side.Right); releasedAt = item.Centre; }
                    stage.Limbs.Rest(Side.Right);
                    // it sinks into the open bag
                    float s = Phase(t, 0.82f, 1f);
                    supply.localScale = scale * Mathf.Lerp(1f, 0.15f, s);
                    item.MoveTo(Vector3.Lerp(releasedAt, stage.Limbs.FromView(holdPoint), s));
                }
            });
            supply.gameObject.SetActive(false);
        }

        public override IEnumerator End(StoryStage stage)
        {
            // the bag stays in the left hand: it is carried to the vehicle next
            stage.View.ClearMotion();
            yield return Over(0.8f, t => stage.View.Crouch = squatDepth * (1f - Phase(t, 0f, 1f)));
        }
    }
}
