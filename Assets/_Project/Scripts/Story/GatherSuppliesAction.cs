using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Squat: each rep walks up to one picnic thing, crouches and takes it in the right hand. Once it is in the hand it
    /// disappears into the backpack worn on the back, and its slot lights up in the inventory.
    /// </summary>
    public sealed class GatherSuppliesAction : StoryAction
    {
        [SerializeField, Tooltip("Not used any more: the pack is already on the back. Kept so old scenes still load.")] private Transform bag;
        [SerializeField, Tooltip("Water, food, compass, bottle and rope. The last part of the name (Pickup_Supply_5_Water) is the inventory slot.")]
        private Transform[] supplies = new Transform[0];
        [SerializeField] private float standOff = 0.55f;
        [SerializeField] private float squatDepth = 0.6f;

        protected override IEnumerable<Transform> Props()
        {
            foreach (var supply in supplies) yield return supply;
        }

        public override IEnumerator Begin(StoryStage stage)
        {
            stage.View.ClearMotion();
            yield break;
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
            if (start.y - stage.Character.position.y < 0.4f) stage.ClipPickup(seconds * 1.25f); else stage.Clip("Act_ReachLow", seconds);
            Vector3 scale = supply.localScale;
            bool holding = false, gone = false;

            yield return Over(seconds * 1.25f, t =>
            {
                stage.View.Crouch = squatDepth * (Phase(t, 0f, 0.38f) - Phase(t, 0.52f, 0.8f));
                stage.View.LookAt(Vector3.Lerp(start, start + Vector3.up * 0.45f, Phase(t, 0.52f, 0.8f)));
                Vector3 chest = stage.Character.position + Vector3.up * 1.1f + stage.Character.forward * 0.35f;

                if (t < 0.45f) stage.Limbs.Reach(Side.Right, start + Vector3.up * (item.Size.y * 0.2f));
                else if (t < 0.82f)
                {
                    if (!holding) { holding = true; stage.Limbs.Hold(Side.Right, item); }
                    stage.Limbs.Reach(Side.Right, Vector3.Lerp(start, chest, Phase(t, 0.52f, 0.82f)));
                }
                else
                {
                    // taken: it shrinks away in the hand and is in the backpack
                    if (!gone) { gone = true; stage.Limbs.Drop(Side.Right); }
                    stage.Limbs.Rest(Side.Right);
                    supply.localScale = scale * Mathf.Lerp(1f, 0f, Phase(t, 0.82f, 0.95f));
                }
            });
            supply.gameObject.SetActive(false);
            supply.localScale = scale;

            string slot = supply.name.Substring(supply.name.LastIndexOf('_') + 1);
            var inventory = stage.GetComponent<StoryInventory>();
            if (inventory != null) inventory.Add(slot);
            if (StoryFx.Instance != null) StoryFx.Instance.Stowed(stage.Character.position + Vector3.up);
        }

        public override IEnumerator End(StoryStage stage)
        {
            stage.View.ClearMotion();
            yield return new WaitForSeconds(0.3f);
        }
    }
}
