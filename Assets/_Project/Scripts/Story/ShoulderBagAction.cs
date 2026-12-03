using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>Closing frame: both hands pick up the packed bag and swing it over the shoulder.</summary>
    public sealed class ShoulderBagAction : StoryAction
    {
        [SerializeField] private Transform standSpot;
        [SerializeField] private Transform bag;
        [SerializeField] private Vector3 holdPoint = new Vector3(0f, -0.32f, 0.62f);

        protected override IEnumerable<Transform> Props()
        {
            yield return bag;
            if (bag.childCount > 0) yield return bag.GetChild(0);
        }

        public override IEnumerator Begin(StoryStage stage)
        {
            if (!bag.gameObject.activeInHierarchy) { stage.WearBackpack(true); yield break; }   // already packed onto his back
            var item = new StoryItem(bag);
            Vector3 home = item.Centre;
            float halfWidth = Mathf.Min(item.Size.x, item.Size.z) * 0.45f;
            yield return stage.WalkTo(standSpot);
            stage.View.LookAt(home);
            yield return stage.StepTo(StandBefore(stage.Character.position, home, 0.55f), home);

            Vector3 right = stage.Character.right;
            yield return Over(0.9f, t =>
            {
                stage.View.Crouch = 0.55f * Phase(t, 0f, 0.8f);
                stage.Limbs.Reach(Side.Left, home - right * halfWidth);
                stage.Limbs.Reach(Side.Right, home + right * halfWidth);
            });

            Vector3 from = stage.Limbs.ToView(home);
            stage.Clip("Act_ReachBoth", 1.1f);
            yield return Over(1.1f, t =>
            {
                float s = Phase(t, 0f, 1f);
                stage.View.Crouch = 0.55f * (1f - s);
                stage.View.LookAt(Vector3.Lerp(home, stage.Character.position + stage.Character.forward * 2f + Vector3.up * 0.9f, s));
                stage.Limbs.Carry(item, Vector3.Lerp(from, holdPoint, s), halfWidth);
            });
            yield return new WaitForSeconds(0.4f);

            // up past the right shoulder and out of sight, onto the back
            stage.Clip("Act_ShoulderBag", 1f);
            Vector3 over = new Vector3(0.5f, 0.02f, 0.4f), behind = new Vector3(0.75f, -0.05f, -0.25f);
            yield return Over(1f, t =>
            {
                float s = Phase(t, 0f, 1f);
                Vector3 point = Vector3.Lerp(Vector3.Lerp(holdPoint, over, s), Vector3.Lerp(over, behind, s), s);
                stage.Limbs.Carry(item, point, halfWidth);
                stage.View.Roll = 6f * Mathf.Sin(s * Mathf.PI);
            });

            stage.Limbs.StopCarrying();
            bag.gameObject.SetActive(false);
            stage.WearBackpack(true);
            yield return new WaitForSeconds(0.6f);
        }
    }
}
