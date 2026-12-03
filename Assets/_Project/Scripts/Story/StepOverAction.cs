using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Leg raise: two reps per obstacle. The first lifts the right leg over it, the second brings the
    /// left leg after, so each lift clears the thing that is actually in the way.
    /// </summary>
    public sealed class StepOverAction : StoryAction
    {
        [Serializable]
        public struct Obstacle
        {
            [Tooltip("Middle of the obstacle, on the walking line.")] public Transform middle;
            [Tooltip("Half its size along the walking direction.")] public float halfDepth;
            public float height;
            [Tooltip("Optional: whole boards over this spot; they crack and fall away as the step is taken.")] public Transform boards;
            [Tooltip("Optional: broken pieces and splinters that appear when they have fallen.")] public GameObject debris;
        }

        [SerializeField] private Transform startSpot;
        [SerializeField] private Transform endSpot;
        [SerializeField] private Obstacle[] obstacles = new Obstacle[0];
        [SerializeField, Tooltip("Distance kept from an obstacle before and after stepping over it.")]
        private float clearance = 0.36f;
        [SerializeField, Tooltip("Optional: something hanging near the far end that is taken once across.")] private Transform prize;
        [SerializeField] private string prizeText = "Something hangs on the post.";

        private Vector3 origin, forward;

        private readonly Dictionary<Transform, (Vector3 position, Quaternion rotation)> boardPose = new Dictionary<Transform, (Vector3, Quaternion)>();

        protected override IEnumerable<Transform> Props()
        {
            if (prize != null) yield return prize;
            foreach (var o in obstacles)
            {
                if (o.debris != null) yield return o.debris.transform;
                if (o.boards == null) continue;
                yield return o.boards;
                foreach (Transform board in o.boards) yield return board;
            }
        }

        // the boards tilt and drop away one after another, then are gone
        private void BreakBoards(Obstacle obstacle, float fall)
        {
            if (obstacle.boards == null) return;
            int i = 0;
            foreach (Transform board in obstacle.boards)
            {
                if (!boardPose.TryGetValue(board, out var pose)) { pose = (board.position, board.rotation); boardPose[board] = pose; }
                float delay = i * 0.12f, f = Mathf.Clamp01((fall - delay) / (1f - delay));
                float tilt = ((i * 37) % 50 - 25f) + (i % 2 == 0 ? 12f : -12f);
                board.position = pose.position + Vector3.down * (0.4f * f * f) + Vector3.right * (0.03f * f * (i % 3 - 1));
                board.rotation = Quaternion.AngleAxis(tilt * f, Vector3.right) * pose.rotation;
                i++;
            }
            if (fall >= 1f)
            {
                obstacle.boards.gameObject.SetActive(false);
                if (obstacle.debris != null) obstacle.debris.SetActive(true);
            }
        }

        public override IEnumerator Begin(StoryStage stage)
        {
            yield return stage.WalkTo(startSpot);
            origin = stage.Character.position;
            forward = endSpot.position - origin;
            forward.y = 0f;
            forward.Normalize();
            yield return stage.StepTo(origin, origin + forward);
            stage.Limbs.ShowLegs(true);
        }

        public override IEnumerator Prepare(StoryStage stage, int rep, int reps)
        {
            var obstacle = obstacles[Mathf.Min(rep / 2, obstacles.Length - 1)];
            float along = Along(obstacle.middle.position);
            if (rep % 2 == 0)
            {
                stage.ClipOff(true);   // let go of the held step pose before walking on
                yield return new WaitForSeconds(0.14f);
                stage.Overlay.SetPrompt("Walking up to the next obstacle...");
                yield return Walk(stage, along - obstacle.halfDepth - clearance);
                if (obstacle.boards != null)
                {
                    // the floor gives way under the weight, before the leg goes up
                    stage.Overlay.SetPrompt("The old boards give way!");
                    yield return Over(1.1f, t =>
                    {
                        BreakBoards(obstacle, Phase(t, 0.1f, 0.9f));
                        stage.View.Lift = 0.035f * Mathf.Sin(t * 34f) * (1f - t);
                        LookDownTheTrail(stage);
                    });
                    stage.View.Lift = 0f;
                }
            }
            LookDownTheTrail(stage);
        }

        public override IEnumerator Rep(StoryStage stage, int rep, int reps, float seconds)
        {
            var obstacle = obstacles[Mathf.Min(rep / 2, obstacles.Length - 1)];
            float along = Along(obstacle.middle.position), beyond = along + obstacle.halfDepth + clearance;
            bool leading = rep % 2 == 0;
            Side side = leading ? Side.Right : Side.Left;

            if (stage.Limbs.BodyMode)
            {
                // the walking animation does the whole step: its own forward travel carries the character over the obstacle
                stage.Limbs.Rest(Side.Left); stage.Limbs.Rest(Side.Right);
                yield return Over(Mathf.Max(ExercisePoseAnimator.LegLength(rep), seconds), t => LookDownTheTrail(stage));
                yield break;
            }

            Vector3 footFrom = stage.Limbs.Foot(side);
            Vector3 footTo = stage.Limbs.StandingFoot(side, Point(beyond), forward);
            Vector3 bodyFrom = stage.Character.position;
            Vector3 bodyTo = leading ? Point(along - obstacle.halfDepth * 0.4f) : Point(beyond);

            yield return Over(seconds * 1.2f, t =>
            {
                float swing = Phase(t, 0.05f, 0.82f);
                float arc = Mathf.Sin(swing * Mathf.PI);
                stage.Limbs.SetFoot(side, Vector3.Lerp(footFrom, footTo, swing) + Vector3.up * (arc * (obstacle.height + 0.24f)));
                stage.Character.position = Vector3.Lerp(bodyFrom, bodyTo, Phase(t, leading ? 0.35f : 0.15f, 1f));
                stage.View.Lift = 0.05f * arc;
                stage.View.Roll = (leading ? -3f : 3f) * arc;
                LookDownTheTrail(stage);
                // arms out for balance
                if (t < 0.7f)
                {
                    stage.Limbs.Reach(Side.Left, stage.Limbs.FromView(new Vector3(-0.5f, -0.2f, 0.5f)));
                    stage.Limbs.Reach(Side.Right, stage.Limbs.FromView(new Vector3(0.5f, -0.2f, 0.5f)));
                }
                else { stage.Limbs.Rest(Side.Left); stage.Limbs.Rest(Side.Right); }
            });
        }

        public override IEnumerator End(StoryStage stage)
        {
            stage.View.LookAhead();
            stage.ClipOff(true);
            yield return new WaitForSeconds(0.14f);
            yield return Walk(stage, Along(endSpot.position));
            stage.Limbs.ShowLegs(false);
            if (prize != null) yield return TakePrize(stage);
        }

        // step up to it, take it down, look at it and put it in the pocket
        private IEnumerator TakePrize(StoryStage stage)
        {
            var item = new StoryItem(prize);
            Vector3 hang = item.Centre;
            stage.View.LookAt(hang);
            yield return stage.StepTo(StandBefore(stage.Character.position, hang, 0.6f), hang, 1.4f);
            stage.Overlay.SetPrompt(prizeText);
            Vector3 read = new Vector3(0.1f, -0.08f, 0.4f), pocket = new Vector3(0.32f, -0.66f, 0.28f);
            yield return Over(1f, t =>
            {
                stage.Limbs.Reach(Side.Right, hang);
                stage.View.LookAt(hang);
            });
            yield return Over(0.9f, t =>
            {
                Vector3 point = Vector3.Lerp(hang, stage.Limbs.FromView(read), Phase(t, 0f, 1f));
                prize.position += point - item.Centre;
                stage.Limbs.Reach(Side.Right, point + Vector3.down * 0.04f);
                stage.View.LookAhead();
            });
            yield return new WaitForSeconds(0.9f);
            yield return Over(0.7f, t =>
            {
                Vector3 point = Vector3.Lerp(stage.Limbs.FromView(read), stage.Limbs.FromView(pocket), Phase(t, 0f, 1f));
                prize.position += point - item.Centre;
                stage.Limbs.Reach(Side.Right, point + Vector3.down * 0.04f);
                stage.View.LookAhead();
            });
            prize.gameObject.SetActive(false);
            stage.Limbs.Rest(Side.Right);
            yield return new WaitForSeconds(0.3f);
        }

        // down enough to see the feet and what they are stepping over
        private void LookDownTheTrail(StoryStage stage) => stage.View.LookAt(Point(Along(stage.Character.position) + 1.1f));

        private float Along(Vector3 point) => Vector3.Dot(point - origin, forward);

        private Vector3 Point(float along) => origin + forward * along;

        // walks along the line with a simple step cycle for the legs
        private IEnumerator Walk(StoryStage stage, float toAlong)
        {
            Vector3 from = stage.Character.position, to = Point(toAlong);
            float distance = Vector3.Distance(from, to);
            if (distance < 0.05f) yield break;
            Vector3 leftFrom = stage.Limbs.Foot(Side.Left), rightFrom = stage.Limbs.Foot(Side.Right);
            const float stride = 0.5f;

            yield return Over(Mathf.Max(0.5f, distance / 2.4f), t =>
            {
                Vector3 body = Vector3.Lerp(from, to, t);
                stage.Character.position = body;
                stage.Gait(t < 1f ? 1.2f : 0f);
                LookDownTheTrail(stage);
                float blend = Mathf.Clamp01(Mathf.Min(t, 1f - t) * 5f); // settle into and out of the stride
                float start = Mathf.Clamp01(t * 4f);
                for (int i = 0; i < 2; i++)
                {
                    var side = (Side)i;
                    float phase = t * distance / stride * Mathf.PI + i * Mathf.PI;
                    Vector3 foot = stage.Limbs.StandingFoot(side, body, forward)
                        + forward * (Mathf.Sin(phase) * 0.18f * blend)
                        + Vector3.up * (Mathf.Max(0f, Mathf.Cos(phase)) * 0.1f * blend);
                    stage.Limbs.SetFoot(side, Vector3.Lerp(i == 0 ? leftFrom : rightFrom, foot, start));
                }
            });
        }
    }
}
