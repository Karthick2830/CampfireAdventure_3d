using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Top-left panel of the story: a view selector (isometric, first person, third person), the keys
    /// the story uses, and sliders so the team lead can place each camera and save the result.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StoryCameraMenu : MonoBehaviour
    {
        [SerializeField] private StoryStage stage;

        private const string ZoomKey = "Story.Cam.Zoom", DistanceKey = "Story.Cam.Distance", HeightKey = "Story.Cam.Height",
            ShoulderKey = "Story.Cam.Shoulder", EyeKey = "Story.Cam.Eye";

        private bool tuning;
        private float zoom0, distance0, height0, shoulder0, eye0; // as set in the scene

        private void Start()
        {
            if (stage == null) { enabled = false; return; }
            zoom0 = stage.ActionZoom; distance0 = stage.Third.Distance; height0 = stage.Third.Height; shoulder0 = stage.Third.Shoulder; eye0 = stage.View.EyeHeight;
            if (PlayerPrefs.HasKey(ZoomKey)) Apply(PlayerPrefs.GetFloat(ZoomKey), PlayerPrefs.GetFloat(DistanceKey), PlayerPrefs.GetFloat(HeightKey), PlayerPrefs.GetFloat(ShoulderKey), PlayerPrefs.GetFloat(EyeKey));
        }

        private void Apply(float zoom, float distance, float height, float shoulder, float eye)
        {
            stage.ActionZoom = zoom; stage.Third.Distance = distance; stage.Third.Height = height; stage.Third.Shoulder = shoulder; stage.View.EyeHeight = eye;
        }

        private void OnGUI()
        {
            float s = Screen.height / 900f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            var label = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            label.normal.textColor = new Color(1f, 0.82f, 0.45f);
            var button = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold };

            var box = new Rect(14f, 14f, 392f, tuning ? 424f : 188f);
            GUI.color = new Color(0f, 0f, 0f, 0.55f); GUI.DrawTexture(box, Texture2D.whiteTexture); GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(box.x + 10f, box.y + 8f, box.width - 20f, box.height - 12f));

            GUILayout.Label("CAMERA   (F6 changes it)", label);
            GUILayout.BeginHorizontal();
            Choice("Isometric", StoryCameraMode.Isometric, button);
            Choice("First person", StoryCameraMode.FirstPerson, button);
            Choice("Third person", StoryCameraMode.ThirdPerson, button);
            GUILayout.EndHorizontal();

            var small = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
            small.normal.textColor = new Color(0.95f, 0.93f, 0.88f);
            GUILayout.Space(4f);
            GUILayout.Label("<b>SPACE</b>  do the movement (one rep)\n<b>F5</b>  play this day again\n<b>ENTER</b>  next day, once a day is finished", small);

            if (GUILayout.Button(tuning ? "Hide camera placement" : "Place the cameras...", button)) { tuning = !tuning; GUI.FocusControl(null); }
            if (tuning) Tuning(small, button);
            GUILayout.EndArea();
        }

        private void Choice(string text, StoryCameraMode value, GUIStyle button)
        {
            bool on = stage.Mode == value;
            var style = new GUIStyle(button);
            if (on)
            {
                style.normal.textColor = style.hover.textColor = style.active.textColor = new Color(1f, 0.82f, 0.3f);
                GUI.backgroundColor = new Color(0.45f, 0.32f, 0.08f);
                text = "> " + text;
            }
            if (GUILayout.Button(text, style, GUILayout.Height(30f)) && !on) { stage.SetMode(value); GUI.FocusControl(null); }
            GUI.backgroundColor = Color.white;
        }

        private void Tuning(GUIStyle small, GUIStyle button)
        {
            GUILayout.Space(4f);
            float zoom = Slider("Isometric zoom", stage.ActionZoom, 2f, 9f, small);
            bool flip = GUILayout.Button("Isometric: look from the other side", button);
            float distance = Slider("Third person: distance", stage.Third.Distance, 1.5f, 7f, small);
            float height = Slider("Third person: height", stage.Third.Height, 0.6f, 4f, small);
            float shoulder = Slider("Third person: to the right", stage.Third.Shoulder, -1f, 1f, small);
            float eye = Slider("First person: eye height", stage.View.EyeHeight, 0.9f, 1.6f, small);
            Apply(zoom, distance, height, shoulder, eye);
            if (flip) { stage.FlipIsometricSide(); GUI.FocusControl(null); }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save", button)) Save();
            if (GUILayout.Button("Back to scene values", button)) { Apply(zoom0, distance0, height0, shoulder0, eye0); ClearSaved(); }
            if (GUILayout.Button("Write to log", button))
                Debug.Log($"[Story] Camera placement: isometric zoom {stage.ActionZoom:F2}, third person distance {stage.Third.Distance:F2} height {stage.Third.Height:F2} right {stage.Third.Shoulder:F2}, first person eye height {stage.View.EyeHeight:F2}");
            GUILayout.EndHorizontal();
        }

        private static float Slider(string text, float value, float min, float max, GUIStyle style)
        {
            GUILayout.Label(text + ":  " + value.ToString("F2"), style);
            return GUILayout.HorizontalSlider(value, min, max);
        }

        private void Save()
        {
            PlayerPrefs.SetFloat(ZoomKey, stage.ActionZoom); PlayerPrefs.SetFloat(DistanceKey, stage.Third.Distance); PlayerPrefs.SetFloat(HeightKey, stage.Third.Height);
            PlayerPrefs.SetFloat(ShoulderKey, stage.Third.Shoulder); PlayerPrefs.SetFloat(EyeKey, stage.View.EyeHeight);
            PlayerPrefs.Save();
        }

        private static void ClearSaved()
        {
            foreach (var key in new[] { ZoomKey, DistanceKey, HeightKey, ShoulderKey, EyeKey }) PlayerPrefs.DeleteKey(key);
        }
    }
}
