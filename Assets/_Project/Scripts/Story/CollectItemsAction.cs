using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Squat: things left scattered around the old tent. Each rep the character steps up to one, crouches,
    /// picks it up and puts it in the crate.
    /// </summary>
    public sealed class CollectItemsAction : StoryAction
    {
        [SerializeField, Tooltip("First place to walk to (near the crate).")] private Transform startSpot;
        [SerializeField] private Transform[] items = new Transform[0];
        [SerializeField, Tooltip("Just above the open crate.")] private Transform dropPoint;
        [SerializeField] private float standOff = 0.55f;
        [SerializeField] private float squatDepth = 0.6f;

        protected override IEnumerable<Transform> Props()
        {
            foreach (var item in items) yield return item;
        }

        public override IEnumerator Begin(StoryStage stage)
        {
            yield return stage.WalkTo(startSpot);
        }

        public override IEnumerator Prepare(StoryStage stage, int rep, int reps)
        {
            var item = new StoryItem(items[rep % items.Length]);
            stage.View.LookAt(item.Centre);
            yield return stage.StepTo(StandBefore(stage.Character.position, item.Centre, standOff), item.Centre, 2.2f);
        }

        public override IEnumerator Rep(StoryStage stage, int rep, int reps, float seconds)
        {
            var thing = items[rep % items.Length];
            var item = new StoryItem(thing);
            Vector3 start = item.Centre;
            if (start.y - stage.Character.position.y < 0.4f) stage.ClipPickup(seconds * 1.25f); else stage.Clip("Act_ReachLow", seconds);
            Vector3 scale = thing.localScale;
            bool holding = false;

            // down to it and back up with it in the right hand
            yield return Over(seconds * 1.1f, t =>
            {
                stage.View.Crouch = squatDepth * (Phase(t, 0f, 0.4f) - Phase(t, 0.55f, 0.9f));
                stage.View.LookAt(Vector3.Lerp(start, start + Vector3.up * 0.5f, Phase(t, 0.55f, 0.9f)));
                if (t < 0.45f) { stage.Limbs.Reach(Side.Right, start + Vector3.up * (item.Size.y * 0.2f)); return; }
                if (!holding) { holding = true; stage.Limbs.Hold(Side.Right, item); }
                stage.Limbs.Reach(Side.Right, Vector3.Lerp(start, stage.Limbs.FromView(new Vector3(0.14f, -0.28f, 0.42f)), Phase(t, 0.5f, 0.9f)));
            });

            // over to the crate and in
            Vector3 drop = dropPoint.position;
            stage.View.LookAt(drop);
            yield return stage.StepTo(StandBefore(stage.Character.position, drop, 0.75f), drop, 2.2f);
            Vector3 from = item.Centre;
            yield return Over(0.8f, t =>
            {
                float s = Phase(t, 0f, 1f);
                stage.Limbs.Reach(Side.Right, Vector3.Lerp(from, drop + Vector3.up * 0.1f, Phase(t, 0f, 0.7f)));
                stage.View.LookAt(drop);
                if (t > 0.7f)
                {
                    stage.Limbs.Drop(Side.Right);
                    thing.localScale = scale * Mathf.Lerp(1f, 0.2f, Phase(t, 0.7f, 1f));
                    item.MoveTo(Vector3.Lerp(drop + Vector3.up * 0.1f, drop + Vector3.down * 0.25f, Phase(t, 0.7f, 1f)));
                }
            });
            thing.gameObject.SetActive(false);
            stage.Limbs.Rest(Side.Right);
        }

        public override IEnumerator End(StoryStage stage)
        {
            stage.View.LookAt(dropPoint.position + Vector3.down * 0.2f);
            yield return new WaitForSeconds(0.6f);
        }
    }
}
