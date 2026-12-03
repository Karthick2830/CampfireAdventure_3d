using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Closing frame, first person: the rusty key goes into the lock, the lid is lifted and the character takes out
    /// and reads the note inside.
    /// </summary>
    public sealed class OpenBoxAction : StoryAction
    {
        [SerializeField] private Transform standSpot;
        [SerializeField] private Transform key;
        [SerializeField, Tooltip("The keyhole on the front of the box.")] private Transform lockPoint;
        [SerializeField] private Transform lid;
        [SerializeField, Tooltip("Back edge of the lid; its green axis points up and its red axis runs along the edge.")] private Transform hinge;
        [SerializeField, Tooltip("Front edge of the lid, a child of the hinge.")] private Transform lidEdge;
        [SerializeField, Tooltip("The rolled scroll lying in the box; it unrolls into the note.")] private Transform scroll;
        [SerializeField, Tooltip("The unrolled note with its writing.")] private Transform note;
        [SerializeField, Tooltip("Where the note lies inside the box.")] private Transform noteSpot;
        [SerializeField] private float openAngle = 70f;
        [SerializeField] private float readSeconds = 3.2f;

        private Vector3 lidPosition;
        private Quaternion lidRotation;

        protected override IEnumerable<Transform> Props() => new[] { key, lid, note, scroll };

        public override IEnumerator Begin(StoryStage stage)
        {
            lidPosition = lid.position; lidRotation = lid.rotation;
            yield return stage.WalkTo(standSpot);
            yield return stage.StepTo(standSpot.position, lockPoint.position);
            stage.View.LookAt(lockPoint.position);
            yield return new WaitForSeconds(0.3f);

            // the key from the pocket to the lock
            var keyItem = new StoryItem(key);
            key.gameObject.SetActive(true);
            Vector3 pocket = new Vector3(0.32f, -0.66f, 0.28f);
            Vector3 toLock = lockPoint.position - stage.Character.position; toLock.y = 0f; toLock.Normalize();
            stage.Overlay.SetPrompt("The key fits the lock.");
            stage.Clip("Act_ReachFront", 1.3f);
            yield return Over(1.3f, t =>
            {
                Vector3 point = Vector3.Lerp(stage.Limbs.FromView(pocket), lockPoint.position - toLock * 0.1f, Phase(t, 0f, 0.8f));
                PlaceKey(keyItem, point, toLock, 0f);
                stage.Limbs.Reach(Side.Right, point + Vector3.down * 0.04f);
                stage.View.LookAt(lockPoint.position);
            });
            // push it in, turn it
            yield return Over(0.9f, t =>
            {
                Vector3 point = Vector3.Lerp(lockPoint.position - toLock * 0.1f, lockPoint.position - toLock * 0.03f, Phase(t, 0f, 0.4f));
                PlaceKey(keyItem, point, toLock, 90f * Phase(t, 0.45f, 1f));
                stage.Limbs.Reach(Side.Right, point + Vector3.down * 0.04f);
                stage.View.Roll = 2f * Mathf.Sin(t * Mathf.PI);
            });
            yield return new WaitForSeconds(0.3f);
            stage.Limbs.Rest(Side.Right);
            key.gameObject.SetActive(false);

            // both hands lift the lid
            stage.Overlay.SetPrompt("The lock clicks. Lift the lid.");
            Vector3 right = stage.Character.right;
            stage.Clip("Act_OpenLid", 1.8f);
            yield return Over(1.8f, t =>
            {
                float angle = openAngle * Phase(t, 0.15f, 0.9f);
                Vector3 edgeNow = SetLid(angle);
                stage.View.LookAt(Vector3.Lerp(lockPoint.position, edgeNow, Phase(t, 0f, 0.8f)));
                stage.View.Lift = 0.04f * Phase(t, 0.2f, 0.6f);
                if (t < 0.92f)
                {
                    stage.Limbs.Reach(Side.Left, edgeNow - right * 0.35f + Vector3.down * 0.03f);
                    stage.Limbs.Reach(Side.Right, edgeNow + right * 0.35f + Vector3.down * 0.03f);
                }
                else { stage.Limbs.Rest(Side.Left); stage.Limbs.Rest(Side.Right); }
            });
            stage.View.Lift = 0f;

            // the scroll inside, taken in the right hand and brought up to read
            var scrollItem = new StoryItem(scroll);
            Vector3 scrollAt = scrollItem.Centre;
            stage.View.LookAt(scrollAt);
            yield return new WaitForSeconds(0.7f);
            stage.Overlay.SetPrompt("There is a rolled note inside.");
            yield return Over(1f, t =>
            {
                Vector3 hand = Vector3.Lerp(scrollAt, scrollAt + Vector3.up * 0.06f, Phase(t, 0f, 0.5f));
                stage.Limbs.Reach(Side.Right, hand);
                stage.View.LookAt(hand);
                stage.View.Crouch = 0.1f * Phase(t, 0f, 0.5f);
            });

            Vector3 start = stage.Limbs.ToView(scrollAt), read = new Vector3(0f, 0.0f, 0.36f);
            void HoldScroll(Vector3 point)
            {
                scrollItem.MoveTo(stage.Limbs.FromView(point), stage.View.transform.rotation * Quaternion.LookRotation(point.normalized, Vector3.up) * Quaternion.Euler(0f, 90f, 0f));
                stage.Limbs.Reach(Side.Right, stage.Limbs.FromView(point + new Vector3(0.03f, -0.06f, 0f)));
                stage.Limbs.Reach(Side.Left, stage.Limbs.FromView(point + new Vector3(-0.16f, -0.08f, 0f)));
            }
            stage.Clip("Act_CarryUp", 1.4f);
            yield return Over(1f, t =>
            {
                float s = Phase(t, 0f, 1f);
                HoldScroll(Vector3.Lerp(start, new Vector3(0.05f, -0.08f, 0.38f), s));
                stage.View.Crouch = 0.1f * (1f - s);
                stage.View.LookAhead();
            });
            yield return Over(0.4f, t => HoldScroll(new Vector3(0.05f, -0.08f, 0.38f)));

            // it unrolls into the note
            scroll.gameObject.SetActive(false);
            note.SetParent(stage.View.transform, false);
            note.gameObject.SetActive(true);
            HoldNote(stage, read, 1f);
            stage.Overlay.SetPrompt("\"Follow the wooden bridge.\"");
            yield return Over(readSeconds, t => HoldNote(stage, read, 1f));

            yield return Over(0.7f, t =>
            {
                HoldNote(stage, Vector3.Lerp(read, new Vector3(0.3f, -0.66f, 0.28f), Phase(t, 0f, 1f)), 1f);
                stage.View.LookAhead();
            });
            note.gameObject.SetActive(false);
            stage.Limbs.Rest(Side.Left); stage.Limbs.Rest(Side.Right);
            yield return new WaitForSeconds(0.3f);
        }

        // turns the lid about its back edge; returns where its front edge is now
        private Vector3 SetLid(float angle)
        {
            Quaternion turn = Quaternion.AngleAxis(angle, hinge.right);
            lid.position = hinge.position + turn * (lidPosition - hinge.position);
            lid.rotation = turn * lidRotation;
            return hinge.position + turn * (lidEdge.position - hinge.position);
        }

        private static void PlaceKey(StoryItem item, Vector3 point, Vector3 into, float roll)
        {
            item.Transform.position += point - item.Centre;
            item.Transform.rotation = Quaternion.LookRotation(into, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
        }

        // the paper's writing faces local -z, towards the eyes
        private void HoldNote(StoryStage stage, Vector3 viewPoint, float blend)
        {
            note.localPosition = viewPoint;
            note.localRotation = Quaternion.LookRotation(viewPoint.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, 3f);
            stage.Limbs.Reach(Side.Left, stage.Limbs.FromView(viewPoint + new Vector3(-0.13f, -0.15f, 0.02f)));
            stage.Limbs.Reach(Side.Right, stage.Limbs.FromView(viewPoint + new Vector3(0.13f, -0.15f, 0.02f)));
        }
    }
}
