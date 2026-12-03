using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Side bend: strange markings are scratched on two sides of the locked storage box. The character stands in front of
    /// each side and leans left and right to look closely, tracing each mark with a hand.
    /// </summary>
    public sealed class InspectBoxAction : StoryAction
    {
        [SerializeField, Tooltip("Where to stand for each side of the box.")] private Transform[] standSpots = new Transform[0];
        [SerializeField, Tooltip("The markings in the order they are inspected; they are shared out over the stations.")]
        private Transform[] marks = new Transform[0];
        [SerializeField, Tooltip("A point on the box the character faces from each station.")] private Transform[] faceTargets = new Transform[0];

        protected override IEnumerable<Transform> Props() => new Transform[0];

        public override IEnumerator Prepare(StoryStage stage, int rep, int reps)
        {
            int station = Station(rep, reps);
            if (rep == 0 || station != Station(rep - 1, reps))
            {
                stage.Overlay.SetPrompt(rep == 0 ? "Walking up to the storage box..." : "Moving round the box...");
                var spot = standSpots[station];
                yield return stage.WalkTo(spot);
                yield return stage.StepTo(spot.position, faceTargets[station].position);
            }
            stage.View.LookAt(marks[rep % marks.Length].position);
        }

        public override IEnumerator Rep(StoryStage stage, int rep, int reps, float seconds)
        {
            Vector3 mark = marks[rep % marks.Length].position;
            Vector3 right = stage.Character.right;
            float side = Vector3.Dot(mark - stage.Character.position, right) >= 0f ? 1f : -1f; // lean towards the mark
            Vector3 along = marks[rep % marks.Length].right;
            stage.Clip("Act_Inspect", seconds);

            yield return Over(seconds * 1.2f, t =>
            {
                float w = Phase(t, 0f, 0.4f) - Phase(t, 0.7f, 1f);
                stage.View.LeanSide = side * 0.3f * w;
                stage.View.Roll = side * 14f * w;
                stage.View.Crouch = 0.12f * w;
                stage.View.LookAt(mark);
                // one hand traces the scratches
                if (t > 0.15f && t < 0.78f)
                    stage.Limbs.Reach(side > 0f ? Side.Right : Side.Left, mark + along * (Mathf.Sin(t * 22f) * 0.12f) + (stage.Character.position - mark).normalized * 0.04f);
                else stage.Limbs.Rest(side > 0f ? Side.Right : Side.Left);
            });
        }

        // the first half of the reps at the first side, the second half at the next
        private int Station(int rep, int reps) => Mathf.Min(standSpots.Length - 1, rep * standSpots.Length / reps);
    }
}
