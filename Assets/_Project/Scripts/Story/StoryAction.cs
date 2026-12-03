using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// The hands-on part of one storyboard moment: where to stand, what the hands and feet do on each
    /// rep and what happens to the props. The runner handles the prompts and counts the reps.
    /// </summary>
    public abstract class StoryAction : MonoBehaviour
    {
        private struct Saved
        {
            public Transform transform, parent;
            public Vector3 position, scale;
            public Quaternion rotation;
            public bool active;
        }

        private readonly List<Saved> saved = new List<Saved>();

        /// <summary>Props this action moves, scales or switches; they are put back on replay.</summary>
        protected abstract IEnumerable<Transform> Props();

        public void Remember()
        {
            saved.Clear();
            foreach (var t in Props())
                if (t != null)
                    saved.Add(new Saved { transform = t, parent = t.parent, position = t.localPosition, rotation = t.localRotation, scale = t.localScale, active = t.gameObject.activeSelf });
        }

        public virtual void ResetState()
        {
            foreach (var s in saved)
            {
                if (s.transform.parent != s.parent) s.transform.SetParent(s.parent, false);
                s.transform.localPosition = s.position;
                s.transform.localRotation = s.rotation;
                s.transform.localScale = s.scale;
                s.transform.gameObject.SetActive(s.active);
            }
        }

        /// <summary>Gets into place before the first rep.</summary>
        public virtual IEnumerator Begin(StoryStage stage) { yield break; }

        /// <summary>Moves or looks where the next rep needs, before waiting for it.</summary>
        public virtual IEnumerator Prepare(StoryStage stage, int rep, int reps) { yield break; }

        /// <summary>Acts out one rep.</summary>
        public virtual IEnumerator Rep(StoryStage stage, int rep, int reps, float seconds) { yield break; }

        /// <summary>Finishes the moment after the last rep.</summary>
        public virtual IEnumerator End(StoryStage stage) { yield break; }

        // ---------- timing helpers ----------

        /// <summary>Calls <paramref name="step"/> with 0..1 every frame for the given time.</summary>
        protected static IEnumerator Over(float seconds, Action<float> step)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                step(t / seconds);
                yield return null;
            }
            step(1f);
        }

        /// <summary>0 before <paramref name="from"/>, 1 after <paramref name="to"/>, eased in between.</summary>
        protected static float Phase(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        /// <summary>Where to stand, at the given distance, to handle something at <paramref name="target"/>.</summary>
        protected static Vector3 StandBefore(Vector3 from, Vector3 target, float distance)
        {
            Vector3 toward = target - from;
            toward.y = 0f;
            toward = toward.sqrMagnitude > 0.001f ? toward.normalized : Vector3.forward;
            var stand = target - toward * distance;
            stand.y = from.y;
            return stand;
        }
    }
}
