using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// A small backpack inventory shown at the top right: the five things of the picnic (water, food, compass, bottle, rope).
    /// A slot lights up when the item is picked up.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StoryInventory : MonoBehaviour
    {
        public static StoryInventory Instance { get; private set; }

        private static readonly string[] Slots = { "Water", "Food", "Compass", "Bottle", "Rope" };
        private static readonly Color[] Tints =
        {
            new Color(0.35f, 0.62f, 0.95f), new Color(0.93f, 0.7f, 0.3f), new Color(0.85f, 0.35f, 0.3f), new Color(0.45f, 0.85f, 0.75f), new Color(0.75f, 0.6f, 0.38f),
        };

        private readonly Dictionary<string, float> taken = new Dictionary<string, float>();
        private bool visible;
        private Texture2D white;

        public bool Has(string item) => taken.ContainsKey(item);

        private void Awake() { Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Shows the (empty) inventory.</summary>
        public void Show() { visible = true; }

        /// <summary>Empties and hides it (a new day or a replay).</summary>
        public void Clear() { taken.Clear(); visible = false; }

        public void Add(string item) { visible = true; taken[item] = Time.unscaledTime; }

        private void OnGUI()
        {
            if (!visible) return;
            if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            float s = Screen.height / 900f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float screenWidth = Screen.width / s;
            const float slot = 74f, gap = 8f, pad = 12f;
            float width = pad * 2f + Slots.Length * slot + (Slots.Length - 1) * gap, height = 28f + slot + pad + 6f;
            var box = new Rect(18f, 222f, width, height);   // under the camera panel, clear of the prompts
            Fill(box, new Color(0.07f, 0.06f, 0.05f, 0.82f));
            Fill(new Rect(box.x, box.y, box.width, 4f), new Color(1f, 0.78f, 0.32f));

            var head = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            head.normal.textColor = new Color(1f, 0.85f, 0.5f);
            GUI.Label(new Rect(box.x + pad, box.y + 6f, 200f, 22f), "BACKPACK", head);
            var count = new GUIStyle(head) { alignment = TextAnchor.MiddleRight };
            count.normal.textColor = new Color(0.85f, 0.8f, 0.72f);
            GUI.Label(new Rect(box.xMax - pad - 80f, box.y + 6f, 80f, 22f), taken.Count + " / " + Slots.Length, count);

            var label = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerCenter };
            for (int i = 0; i < Slots.Length; i++)
            {
                var r = new Rect(box.x + pad + i * (slot + gap), box.y + 30f, slot, slot);
                bool have = taken.TryGetValue(Slots[i], out float at);
                float pop = have ? Mathf.Clamp01((Time.unscaledTime - at) / 0.35f) : 0f;
                Fill(r, have ? new Color(0.2f, 0.17f, 0.12f, 1f) : new Color(1f, 1f, 1f, 0.07f));
                if (have)
                {
                    float size = Mathf.Lerp(slot * 0.9f, slot * 0.42f, Mathf.SmoothStep(0f, 1f, pop));
                    var icon = new Rect(r.center.x - size * 0.5f, r.y + 8f + (slot * 0.42f - size) * 0.5f + (slot * 0.42f) * 0.0f, size, size);
                    Fill(icon, Tints[i]);
                    label.normal.textColor = Color.white;
                }
                else label.normal.textColor = new Color(1f, 1f, 1f, 0.3f);
                GUI.Label(new Rect(r.x, r.y, r.width, r.height - 4f), Slots[i], label);
            }
        }

        private void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = old;
        }
    }
}
