using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// The exercise screen: exercise name, rep count, progress bar and a countdown timer.
    /// Built in code on its own overlay canvas, so it needs no scene setup beyond this component.
    /// The timer is a guide, not a fail: when it reaches zero it turns red and the moment carries on until the reps are done.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ExerciseHud : MonoBehaviour
    {
        private static readonly Color Panel = new Color(0.08f, 0.06f, 0.04f, 0.82f);
        private static readonly Color Amber = new Color(1f, 0.78f, 0.32f);
        private static readonly Color Green = new Color(0.5f, 0.85f, 0.38f);
        private static readonly Color Red = new Color(1f, 0.4f, 0.32f);
        private static readonly Color Track = new Color(1f, 1f, 1f, 0.16f);

        private GameObject root;
        private RectTransform countRect;
        private TextMeshProUGUI nameText, countText, timerText, hintText;
        private Image bar, timerBar;
        private int reps, done;
        private float limit, remaining, shownFill, punch;
        private bool running, finished;

        public bool Visible => root != null && root.activeSelf;
        public int Reps => reps;
        public int RepsDone => done;
        public float SecondsLeft => remaining;
        public float SecondsUsed => Mathf.Max(0f, limit - remaining);
        public bool TimeIsUp => Visible && remaining <= 0f;
        public float Fill => shownFill;

        private void Awake() => Build();

        /// <summary>Shows the screen for one exercise; the timer waits until <see cref="SetTimerRunning"/>.</summary>
        public void Begin(string exerciseName, int totalReps, float seconds)
        {
            if (root == null) Build();
            reps = Mathf.Max(1, totalReps); done = 0; limit = Mathf.Max(1f, seconds); remaining = limit;
            running = false; finished = false; shownFill = 0f; punch = 0f;
            nameText.text = exerciseName.ToUpperInvariant();
            hintText.text = "";
            root.SetActive(true);
            Refresh();
        }

        public void SetReps(int repsDone)
        {
            if (!Visible) return;
            if (repsDone > done) punch = 1f;
            done = Mathf.Clamp(repsDone, 0, reps);
            Refresh();
        }

        public void SetHint(string text) { if (hintText != null) hintText.text = text ?? ""; }

        public void SetTimerRunning(bool value) => running = value && !finished;

        /// <summary>All reps done: the timer stops and the screen turns green.</summary>
        public void Complete()
        {
            finished = true; running = false;
            done = reps; hintText.text = "Well done!";
            Refresh();
        }

        public void Hide()
        {
            running = false; finished = false;
            if (root != null) root.SetActive(false);
        }

        private void Update()
        {
            if (!Visible) return;
            if (running) remaining = Mathf.Max(0f, remaining - Time.deltaTime);
            shownFill = Mathf.MoveTowards(shownFill, (float)done / reps, Time.deltaTime * 1.4f);
            bar.fillAmount = shownFill;
            bar.color = finished ? Green : Amber;
            timerBar.fillAmount = remaining / limit;
            timerBar.color = finished ? Green : remaining <= 0f ? Red : Amber;

            int whole = Mathf.CeilToInt(remaining);
            timerText.text = Format(whole);
            timerText.color = finished ? Green : remaining <= 0f ? Red : Color.white;

            punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 3f);
            countRect.localScale = Vector3.one * (1f + 0.22f * Mathf.Sin(punch * Mathf.PI));
        }

        private void Refresh()
        {
            countText.text = done + "<size=55%><color=#C8BBA8> / " + reps + "</color></size>";
            countText.color = finished ? Green : Color.white;
        }

        private static string Format(int seconds) => (seconds / 60) + ":" + (seconds % 60).ToString("00");

        // ---------- layout (1920 x 1080 reference, card on the right edge) ----------

        private void Build()
        {
            root = new GameObject("ExerciseScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 20;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;

            var card = Rect("Card", root.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-48f, 40f), new Vector2(430f, 470f));
            card.gameObject.AddComponent<Image>().color = Panel;
            var edge = Rect("Accent", card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 8f));
            edge.gameObject.AddComponent<Image>().color = Amber;

            nameText = Text("Name", card, 42, FontStyles.Bold, Amber, new Vector2(0f, -34f), new Vector2(390f, 64f));
            countRect = Rect("Count", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(390f, 130f));
            countText = countRect.gameObject.AddComponent<TextMeshProUGUI>(); Style(countText, 112, FontStyles.Bold, Color.white);
            var reps = Text("RepsLabel", card, 24, FontStyles.Normal, new Color(0.8f, 0.75f, 0.68f), new Vector2(0f, -232f), new Vector2(390f, 30f)); reps.text = "REPS";
            bar = Bar("RepBar", card, new Vector2(0f, -276f), 22f);

            timerText = Text("Timer", card, 64, FontStyles.Bold, Color.white, new Vector2(0f, -322f), new Vector2(390f, 80f));
            timerBar = Bar("TimeBar", card, new Vector2(0f, -408f), 10f);
            hintText = Text("Hint", card, 24, FontStyles.Normal, new Color(0.9f, 0.86f, 0.78f), new Vector2(0f, -430f), new Vector2(390f, 32f));
            root.SetActive(false);
        }

        internal static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = min; r.anchorMax = max; r.pivot = pivot; r.anchoredPosition = position; r.sizeDelta = size;
            return r;
        }

        internal static TextMeshProUGUI Text(string name, Transform parent, float size, FontStyles style, Color color, Vector2 position, Vector2 box)
        {
            var r = Rect(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, box);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>(); Style(t, size, style, color);
            return t;
        }

        internal static void Style(TextMeshProUGUI t, float size, FontStyles style, Color color)
        {
            t.fontSize = size; t.fontStyle = style; t.color = color; t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap; t.raycastTarget = false; t.richText = true;
        }

        // a rounded-less bar: dark track with a left-to-right fill
        private static Image Bar(string name, Transform parent, Vector2 position, float height)
        {
            var track = Rect(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, new Vector2(370f, height));
            track.gameObject.AddComponent<Image>().color = Track;
            var fill = Rect("Fill", track, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            var image = fill.gameObject.AddComponent<Image>();
            var tex = Texture2D.whiteTexture;
            image.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal; image.fillOrigin = 0; image.fillAmount = 0f;
            return image;
        }
    }
}
