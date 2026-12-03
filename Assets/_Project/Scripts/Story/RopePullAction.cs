using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Arm raise: both hands take hold of an old rope hanging from a tree and haul it down, a little each rep,
    /// as it comes loose from the tangle in the branch. The last rep frees it and the thing tied to its end
    /// (the old lantern) is in the hand, then clipped to the pack.
    /// </summary>
    public sealed class RopePullAction : StoryAction
    {
        [SerializeField] private Transform standSpot;
        [SerializeField] private Transform rope;
        [SerializeField, Tooltip("What is tied to the lower end of the rope.")] private Transform prize;
        [SerializeField, Tooltip("Twigs and leaves the rope is caught in; they fall away on the last rep.")] private Transform tangle;
        [SerializeField, Tooltip("A coil of rope that lies at the character's feet once the rope is freed (starts switched off).")] private Transform droppedCoil;
        [SerializeField] private float dropPerRep = 0.08f;
        [SerializeField] private string foundText = "An old lantern was tied to the rope.";
        [SerializeField] private string storedText = "You clip it to your pack.";

        private Vector3 top, bottom0;
        private StoryItem prizeItem;

        protected override IEnumerable<Transform> Props() => new[] { rope, prize, tangle, droppedCoil };

        public override IEnumerator Begin(StoryStage stage)
        {
            Vector3 a = rope.position + rope.up * rope.localScale.y, b = rope.position - rope.up * rope.localScale.y;
            top = a.y > b.y ? a : b; bottom0 = a.y > b.y ? b : a;
            prizeItem = new StoryItem(prize);
            yield return stage.WalkTo(standSpot);
            if (stage.Limbs.BodyMode)
            {
                // the character is small: the rope end comes down to where its hands can take hold, and it steps in close
                bottom0.y = Mathf.Min(bottom0.y, stage.Character.position.y + 1.25f);
                SetRope(top, bottom0);
                Follow(bottom0);
                Vector3 flat = stage.Character.position - new Vector3(top.x, stage.Character.position.y, top.z);
                flat.y = 0f;
                Vector3 close = new Vector3(top.x, stage.Character.position.y, top.z) + flat.normalized * 0.4f;
                yield return stage.StepTo(close, new Vector3(top.x, close.y, top.z), 1.2f);
            }
            stage.View.LookAt(bottom0 + Vector3.up * 0.5f);
        }

        public override IEnumerator Prepare(StoryStage stage, int rep, int reps)
        {
            stage.View.LookAt(Bottom(rep) + Vector3.up * 0.5f);
            yield break;
        }

        public override IEnumerator Rep(StoryStage stage, int rep, int reps, float seconds)
        {
            bool last = rep == reps - 1;
            Vector3 from = Bottom(rep), to = Bottom(rep + 1);
            stage.Clip("Act_RopePull", seconds * (last ? 1.6f : 1f));
            Vector3 right = stage.Character.right;

            yield return Over(seconds * (last ? 1.6f : 1f), t =>
            {
                float pull = Phase(t, 0.3f, last ? 0.5f : 0.62f);
                Vector3 bottom = Vector3.Lerp(from, to, pull);
                SetRope(top, bottom);
                Follow(bottom);
                stage.View.LookAt(bottom + Vector3.up * 0.5f);
                stage.View.Crouch = 0.1f * (Phase(t, 0.3f, 0.6f) - Phase(t, 0.7f, 1f));

                if (!last)
                {
                    if (t < 0.78f) Grab(stage, bottom, right);
                    else Release(stage);
                    return;
                }
                // the last pull: the tangle gives way and the rope falls, the lantern into the right hand
                if (t < 0.5f) { Grab(stage, bottom, right); return; }
                float fall = Phase(t, 0.5f, 1f);
                tangle.gameObject.SetActive(false);
                Vector3 hand = stage.Limbs.FromView(new Vector3(0.12f, -0.14f, 0.42f));
                Vector3 at = Vector3.Lerp(bottom, hand, fall);
                Follow(at);
                Vector3 ground = stage.Character.position + stage.Character.forward * 0.55f + right * -0.25f + Vector3.up * 0.04f;
                SetRope(Vector3.Lerp(top, ground, fall), at + Vector3.up * 0.05f);
                stage.Limbs.Reach(Side.Right, at + Vector3.up * 0.04f);
                stage.Limbs.Rest(Side.Left);
                stage.View.LookAt(Vector3.Lerp(bottom + Vector3.up * 0.5f, stage.Character.position + stage.Character.forward * 2f + Vector3.up * 1.1f, fall));
            });
        }

        public override IEnumerator End(StoryStage stage)
        {
            // look at it, untie it, clip it to the pack
            Vector3 read = new Vector3(0.1f, -0.1f, 0.42f), pocket = new Vector3(0.4f, -0.7f, 0.1f);
            stage.Overlay.SetPrompt(foundText);
            yield return Over(1f, t =>
            {
                Vector3 point = stage.Limbs.FromView(read);
                prize.position += point - prizeItem.Centre;
                stage.Limbs.Reach(Side.Right, point + Vector3.up * (prizeItem.Size.y * 0.5f));
                stage.View.LookAhead();
            });
            yield return new WaitForSeconds(0.9f);
            rope.gameObject.SetActive(false); // untied and dropped: it lies in a coil at the feet
            StoryItem coil = null;
            if (droppedCoil != null)
            {
                coil = new StoryItem(droppedCoil);
                droppedCoil.gameObject.SetActive(true);
                Vector3 at = stage.Character.position + stage.Character.forward * 0.65f - stage.Character.right * 0.3f;
                coil.MoveTo(new Vector3(at.x, stage.Character.position.y - 0.08f + coil.Size.y * 0.5f, at.z), Quaternion.Euler(0f, stage.Character.eulerAngles.y + 40f, 0f));
            }
            stage.Overlay.SetPrompt(storedText);
            yield return Over(0.8f, t =>
            {
                Vector3 point = Vector3.Lerp(stage.Limbs.FromView(read), stage.Limbs.FromView(pocket), Phase(t, 0f, 1f));
                prize.position += point - prizeItem.Centre;
                stage.Limbs.Reach(Side.Right, point + Vector3.up * (prizeItem.Size.y * 0.5f));
                stage.View.LookAhead();
            });
            prize.gameObject.SetActive(false);
            stage.Limbs.Rest(Side.Right);
            if (coil != null)
            {
                stage.View.LookAt(coil.Centre); // a glance down at the rope lying at the feet
                yield return new WaitForSeconds(1f);
                stage.View.LookAhead();
            }
            yield return new WaitForSeconds(0.3f);
        }

        private Vector3 Bottom(int rep) => bottom0 + Vector3.down * (dropPerRep * rep);

        // the thing hangs just below the end of the rope
        private void Follow(Vector3 bottom) => prize.position += bottom + Vector3.down * (prizeItem.Size.y * 0.5f + 0.02f) - prizeItem.Centre;

        private void SetRope(Vector3 a, Vector3 b)
        {
            Vector3 span = a - b;
            rope.position = (a + b) * 0.5f;
            rope.rotation = Quaternion.FromToRotation(Vector3.up, span.normalized);
            var scale = rope.localScale; scale.y = span.magnitude * 0.5f; rope.localScale = scale;
        }

        private static void Grab(StoryStage stage, Vector3 bottom, Vector3 right)
        {
            stage.Limbs.Reach(Side.Left, bottom + Vector3.up * 0.14f - right * 0.06f);
            stage.Limbs.Reach(Side.Right, bottom + Vector3.up * 0.3f + right * 0.06f);
        }

        private static void Release(StoryStage stage)
        {
            stage.Limbs.Rest(Side.Left);
            stage.Limbs.Rest(Side.Right);
        }
    }
}
