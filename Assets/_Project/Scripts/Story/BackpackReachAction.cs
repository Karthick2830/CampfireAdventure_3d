using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Arm raise: both hands reach up to the hanging backpack and tug it lower each rep. The last rep
    /// lifts it off the strap, then it is carried to the blanket and set down.
    /// </summary>
    public sealed class BackpackReachAction : StoryAction
    {
        [SerializeField] private Transform standSpot;
        [SerializeField] private Transform hangingGroup;
        [SerializeField] private Transform bag;
        [SerializeField] private Transform strap;
        [SerializeField, Tooltip("The backpack that stays on the blanket afterwards (starts switched off).")]
        private Transform bagOnBlanket;
        [SerializeField] private float slidePerRep = 0.05f;
        [SerializeField] private Vector3 holdPoint = new Vector3(0f, -0.34f, 0.62f);

        private StoryItem item;
        private Vector3 hook;
        private float halfWidth;

        protected override IEnumerable<Transform> Props() => new[] { hangingGroup, bag, strap, bagOnBlanket };

        public override IEnumerator Begin(StoryStage stage)
        {
            item = new StoryItem(bag);
            halfWidth = Mathf.Min(item.Size.x, item.Size.z) * 0.45f;
            Vector3 a = strap.position + strap.up * strap.localScale.y, b = strap.position - strap.up * strap.localScale.y;
            hook = a.y > b.y ? a : b;
            yield return stage.WalkTo(standSpot);
            stage.View.LookAt(item.Centre);
        }

        public override IEnumerator Prepare(StoryStage stage, int rep, int reps)
        {
            stage.View.LookAt(item.Centre + Vector3.up * 0.05f);
            yield break;
        }

        public override IEnumerator Rep(StoryStage stage, int rep, int reps, float seconds)
        {
            Vector3 start = item.Centre;
            stage.Clip("Act_ReachBoth", seconds);
            if (rep < reps - 1)
            {
                yield return Over(seconds, t =>
                {
                    Vector3 centre = start + Vector3.down * (slidePerRep * Phase(t, 0.4f, 0.65f));
                    item.MoveTo(centre);
                    StretchStrap();
                    stage.View.LookAt(centre + Vector3.up * 0.05f);
                    stage.View.Crouch = 0.07f * (Phase(t, 0.4f, 0.65f) - Phase(t, 0.75f, 1f));
                    if (t < 0.75f) Grab(stage, centre);
                    else Release(stage);
                });
                yield break;
            }

            // the last rep: lift it off the strap, bring it down into both hands, then swing it onto the back
            Vector3? from = null;
            Vector3 look = start;
            yield return Over(seconds * 1.4f, t =>
            {
                if (t < 0.5f)
                {
                    Vector3 centre = start + Vector3.up * (0.1f * Phase(t, 0.3f, 0.5f));
                    item.MoveTo(centre);
                    StretchStrap();
                    Grab(stage, centre);
                    stage.View.LookAt(centre);
                    return;
                }
                if (!from.HasValue) { from = stage.Limbs.ToView(item.Centre); strap.gameObject.SetActive(false); }
                float s = Phase(t, 0.5f, 1f);
                stage.Limbs.Carry(item, Vector3.Lerp(from.Value, holdPoint, s), halfWidth);
                stage.View.LookAt(Vector3.Lerp(look, stage.Character.position + stage.Character.forward * 1.2f + Vector3.up * 0.75f, s));
            });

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
            hangingGroup.gameObject.SetActive(false);
            stage.WearBackpack(true);
            stage.View.ClearMotion();
        }

        public override IEnumerator End(StoryStage stage)
        {
            // the bag is already on his back: only the inventory appears
            Release(stage);
            var inventory = stage.GetComponent<StoryInventory>();
            if (inventory != null) inventory.Show();
            yield return new WaitForSeconds(0.4f);
        }

        private void Grab(StoryStage stage, Vector3 centre)
        {
            Vector3 right = stage.Character.right, back = -stage.Character.forward * 0.04f;
            stage.Limbs.Reach(Side.Left, centre - right * halfWidth + back);
            stage.Limbs.Reach(Side.Right, centre + right * halfWidth + back);
        }

        private static void Release(StoryStage stage)
        {
            stage.Limbs.Rest(Side.Left);
            stage.Limbs.Rest(Side.Right);
        }

        private void StretchStrap()
        {
            Vector3 bottom = item.Centre + Vector3.up * (item.Size.y * 0.38f);
            Vector3 span = hook - bottom;
            strap.position = (hook + bottom) * 0.5f;
            strap.rotation = Quaternion.FromToRotation(Vector3.up, span.normalized);
            var scale = strap.localScale;
            scale.y = span.magnitude * 0.5f;
            strap.localScale = scale;
        }
    }
}
