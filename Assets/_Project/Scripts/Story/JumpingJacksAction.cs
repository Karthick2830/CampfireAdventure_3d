using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>Jumping jacks facing the trail lantern: the view hops and both arms swing up overhead.</summary>
    public sealed class JumpingJacksAction : StoryAction
    {
        [SerializeField] private Transform standSpot;
        [SerializeField] private Transform lantern;
        [SerializeField] private float hop = 0.2f;
        [Header("Optional: a lantern carried on the pack is hung first")]
        [SerializeField] private Transform carriedLantern;
        [SerializeField, Tooltip("Where its middle hangs on the post.")] private Transform hangPoint;
        [SerializeField, Tooltip("Where to stand to hang it.")] private Transform hangStand;

        protected override IEnumerable<Transform> Props() { if (carriedLantern != null) yield return carriedLantern; }

        public override IEnumerator Begin(StoryStage stage)
        {
            yield return stage.WalkTo(standSpot);
            Vector3 toward = lantern.position - stage.Character.position;
            toward.y = 0f;
            yield return stage.StepTo(stage.Character.position, stage.Character.position + toward);
            stage.View.LookAt(lantern.position);
            if (carriedLantern != null) yield return Hang(stage);
        }

        // unclip the lantern, hold it up, hang it on the post, step back
        private IEnumerator Hang(StoryStage stage)
        {
            var item = new StoryItem(carriedLantern);
            carriedLantern.gameObject.SetActive(true);
            Vector3 pocket = new Vector3(0.4f, -0.7f, 0.1f), read = new Vector3(0.1f, -0.1f, 0.42f);
            stage.Overlay.SetPrompt("Take the old lantern off your pack.");
            carriedLantern.rotation = Quaternion.identity;
            yield return Over(0.9f, t =>
            {
                Vector3 point = Vector3.Lerp(stage.Limbs.FromView(pocket), stage.Limbs.FromView(read), Phase(t, 0f, 1f));
                carriedLantern.position += point - item.Centre;
                stage.Limbs.Reach(Side.Right, point + Vector3.up * (item.Size.y * 0.5f));
                stage.View.LookAhead();
            });
            yield return new WaitForSeconds(0.5f);

            stage.Overlay.SetPrompt("Hang it on the post.");
            Vector3 near = hangStand != null ? hangStand.position : stage.Character.position;
            yield return stage.StepTo(near, hangPoint.position, 1.4f);
            Vector3 from = item.Centre, to = hangPoint.position, hook = to;
            if (stage.Limbs.BodyMode) to.y = Mathf.Min(to.y, stage.Character.position.y + 1.3f);   // as high as the real arms reach
            bool small = false;                           // no hop and no stretching: the lantern is hung where the arms reach
            Vector3 ground = stage.Character.position;
            stage.Clip("Act_HangLantern", 1.1f);
            yield return Over(1.1f, t =>
            {
                Vector3 point = Vector3.Lerp(from, to, Phase(t, 0f, 1f));
                if (small) stage.Character.position = ground + Vector3.up * (0.6f * Phase(t, 0.25f, 1f));
                carriedLantern.position += point - item.Centre;
                stage.Limbs.Reach(Side.Right, point + Vector3.up * (item.Size.y * 0.5f));
                stage.View.LookAt(point);
            });
            stage.Limbs.Rest(Side.Right);
            if (to != hook) { Vector3 at = carriedLantern.position; yield return Over(0.35f, t => carriedLantern.position = at + (hook - to) * Phase(t, 0f, 1f)); }   // it settles on the hook
            if (small)
            {
                yield return Over(0.4f, t => stage.Character.position = ground + Vector3.up * (0.6f * (1f - Phase(t, 0f, 1f))));
                stage.Character.position = ground;
            }
            else yield return new WaitForSeconds(0.4f);
            Vector3 back = standSpot.position;
            yield return stage.StepTo(back, lantern.position, 1.4f);
            stage.View.LookAt(lantern.position);
        }

        public override IEnumerator Prepare(StoryStage stage, int rep, int reps)
        {
            stage.View.LookAt(lantern.position);
            yield break;
        }

        public override IEnumerator Rep(StoryStage stage, int rep, int reps, float seconds)
        {
            if (stage.Limbs.BodyMode)
            {
                // Brady's own jumping-jack animation (one jack per rep) does all of it: arms, legs and the jump
                yield return Over(seconds, t => stage.View.LookAt(lantern.position));
                yield break;
            }
            yield return Over(seconds, t =>
            {
                stage.View.Lift = hop * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)); // jump apart, jump together
                float up = Phase(t, 0.02f, 0.45f) - Phase(t, 0.55f, 0.98f);
                for (int i = 0; i < 2; i++)
                {
                    float x = i == 0 ? -1f : 1f;
                    // the hands travel in a wide arc from the hips to above the head
                    var low = new Vector3(0.46f * x, -0.5f, 0.32f);
                    var high = new Vector3(0.2f * x, 0.26f, 0.5f);
                    var point = Vector3.Lerp(low, high, up) + Vector3.right * (0.24f * x * Mathf.Sin(up * Mathf.PI));
                    if (t < 0.96f) stage.Limbs.Reach((Side)i, stage.Limbs.FromView(point));
                    else stage.Limbs.Rest((Side)i);
                }
            });
        }
    }
}
