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

            // the last rep: lift it off the strap and bring it down into both hands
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
        }

        public override IEnumerator End(StoryStage stage)
        {
            var target = new StoryItem(bagOnBlanket);
            Vector3 down = target.Centre;
            Quaternion rotation = bagOnBlanket.childCount > 0 ? bagOnBlanket.GetChild(0).rotation : bag.rotation;

            stage.View.LookAt(down + Vector3.up * 0.5f);
            yield return stage.StepTo(StandBefore(stage.Character.position, down, 0.6f), down, 1.8f);

            Vector3 from = item.Centre;
            Quaternion fromRotation = bag.rotation;
            stage.Limbs.StopCarrying();
            yield return Over(1.1f, t =>
            {
                float s = Phase(t, 0f, 0.85f);
                Vector3 centre = Vector3.Lerp(from, down, s);
                item.MoveTo(centre, Quaternion.Slerp(fromRotation, rotation, s));
                Grab(stage, centre);
                stage.View.LookAt(centre);
                stage.View.Crouch = 0.55f * s;
            });

            bagOnBlanket.gameObject.SetActive(true);
            hangingGroup.gameObject.SetActive(false);
            Release(stage);
            yield return Over(0.7f, t => stage.View.Crouch = 0.55f * (1f - Phase(t, 0f, 1f)));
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
