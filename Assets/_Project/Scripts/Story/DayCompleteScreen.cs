using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// "Day complete" screen: what was done, how far along the 20 days are, whether progress was saved
    /// and what to press next. Built in code on its own overlay canvas.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DayCompleteScreen : MonoBehaviour
    {
        private static readonly Color Panel = new Color(0.08f, 0.06f, 0.04f, 0.95f);
        private static readonly Color Amber = new Color(1f, 0.78f, 0.32f);
        private static readonly Color Green = new Color(0.5f, 0.85f, 0.38f);
        private static readonly Color Red = new Color(1f, 0.4f, 0.32f);
        private static readonly Color Muted = new Color(0.8f, 0.75f, 0.68f);

        private GameObject root;
        private TextMeshProUGUI title, subtitle, reps, exerciseTime, totalTime, journey, saved, unlock, notice, keys;
        private readonly Image[] pips = new Image[JourneyProgress.TotalDays];

        public bool Visible => root != null && root.activeSelf;
        public string Notice => notice != null ? notice.text : "";

        private void Awake() => Build();

        public void Show(int day, string dayTitle, int totalReps, float exerciseSeconds, float totalSeconds, JourneyProgress progress, bool saveFailed, bool nextDayPlayable)
        {
            if (root == null) Build();
            title.text = "DAY " + day + " COMPLETE";
            subtitle.text = dayTitle;
            reps.text = totalReps.ToString();
            exerciseTime.text = Clock(exerciseSeconds);
            totalTime.text = Clock(totalSeconds);

            int done = progress.CompletedCount;
            journey.text = done + " of " + JourneyProgress.TotalDays + " days complete";
            for (int i = 0; i < pips.Length; i++)
                pips[i].color = progress.IsCompleted(i + 1) ? Green : (i + 1 == day ? Amber : new Color(1f, 1f, 1f, 0.16f));

            saved.text = saveFailed ? "Progress could not be saved" : "Progress saved";
            saved.color = saveFailed ? Red : Green;

            int next = Mathf.Min(day + 1, JourneyProgress.TotalDays);
            bool last = day >= JourneyProgress.TotalDays;
            unlock.text = last ? "The journey home is complete!" : "Day " + next + " unlocked";
            notice.text = "";
            keys.text = last ? "F5   play this day again" : (nextDayPlayable ? "ENTER   next day        F5   play this day again" : "F5   play this day again");
            root.SetActive(true);
        }

        public void SetNotice(string text) { if (notice != null) notice.text = text ?? ""; }

        public void Hide() { if (root != null) root.SetActive(false); }

        private static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        private void Build()
        {
            root = new GameObject("DayCompleteScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;

            var card = ExerciseHud.Rect("Card", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 640f));
            card.gameObject.AddComponent<Image>().color = Panel;
            ExerciseHud.Rect("Accent", card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 10f)).gameObject.AddComponent<Image>().color = Amber;

            title = ExerciseHud.Text("Title", card, 72, FontStyles.Bold, Amber, new Vector2(0f, -44f), new Vector2(820f, 100f));
            subtitle = ExerciseHud.Text("Subtitle", card, 34, FontStyles.Normal, new Color(0.96f, 0.93f, 0.86f), new Vector2(0f, -140f), new Vector2(820f, 50f));

            // three numbers
            reps = Stat(card, "REPS", -280f); exerciseTime = Stat(card, "EXERCISE TIME", 0f); totalTime = Stat(card, "DAY TIME", 280f);

            journey = ExerciseHud.Text("Journey", card, 30, FontStyles.Bold, Color.white, new Vector2(0f, -352f), new Vector2(820f, 44f));
            var row = ExerciseHud.Rect("Pips", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -408f), new Vector2(800f, 22f));
            for (int i = 0; i < pips.Length; i++)
            {
                var pip = ExerciseHud.Rect("Day_" + (i + 1), row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * 40f, 0f), new Vector2(32f, 18f));
                pips[i] = pip.gameObject.AddComponent<Image>();
            }

            saved = ExerciseHud.Text("Saved", card, 30, FontStyles.Bold, Green, new Vector2(0f, -462f), new Vector2(820f, 44f));
            unlock = ExerciseHud.Text("Unlock", card, 36, FontStyles.Bold, Amber, new Vector2(0f, -508f), new Vector2(820f, 50f));
            notice = ExerciseHud.Text("Notice", card, 26, FontStyles.Italic, Muted, new Vector2(0f, -556f), new Vector2(820f, 36f));
            keys = ExerciseHud.Text("Keys", card, 28, FontStyles.Bold, Muted, new Vector2(0f, -596f), new Vector2(860f, 36f));
            root.SetActive(false);
        }

        // a big number with a small label under it, centred at x
        private static TextMeshProUGUI Stat(Transform card, string label, float x)
        {
            var value = ExerciseHud.Text("Value_" + label, card, 78, FontStyles.Bold, Color.white, new Vector2(x, -196f), new Vector2(270f, 96f));
            ExerciseHud.Text("Label_" + label, card, 22, FontStyles.Normal, Muted, new Vector2(x, -292f), new Vector2(270f, 30f)).text = label;
            return value;
        }
    }
}
