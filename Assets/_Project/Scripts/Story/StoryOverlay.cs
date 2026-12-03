using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// TEMPORARY on-screen text for the episode (title, story line, exercise prompt and rep count).
    /// The designed exercise screen with timer and progress bar replaces this in the next stage.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StoryOverlay : MonoBehaviour
    {
        public string Title { get; private set; } = "";
        public string Body { get; private set; } = "";
        public string Prompt { get; private set; } = "";

        private GUIStyle title, body, prompt;
        private Texture2D panel;

        public void Show(string newTitle, string newBody, string newPrompt = "")
        {
            Title = newTitle ?? "";
            Body = newBody ?? "";
            Prompt = newPrompt ?? "";
        }

        public void SetPrompt(string newPrompt) => Prompt = newPrompt ?? "";

        /// <summary>Puts the panel at the top, leaving the bottom clear for the first-person hands.</summary>
        public bool AtTop { get; set; }

        private void BuildStyles()
        {
            panel = new Texture2D(1, 1);
            panel.SetPixel(0, 0, new Color(0.08f, 0.06f, 0.04f, 0.78f));
            panel.Apply();
            title = Style(30, FontStyle.Bold, new Color(1f, 0.82f, 0.45f));
            body = Style(24, FontStyle.Normal, new Color(0.96f, 0.94f, 0.9f));
            prompt = Style(28, FontStyle.Bold, Color.white);
        }

        private static GUIStyle Style(int size, FontStyle fontStyle, Color color)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = fontStyle, wordWrap = true, alignment = TextAnchor.MiddleCenter };
            s.normal.textColor = color;
            return s;
        }

        public enum PhoneState { Hidden, Searching, NoSignal }

        public PhoneState Phone { get; private set; }

        /// <summary>A phone screen popping up over the game (the isometric view cannot show the screen in the hand).</summary>
        public void ShowPhone(PhoneState state) => Phone = state;

        private void DrawPhone(float scale, float screenWidth)
        {
            float w = 250f, h = 470f;
            var body = new Rect(screenWidth - w - 70f, 150f, w, h);
            var dark = new Color(0.05f, 0.05f, 0.07f, 0.96f);
            Fill(new Rect(body.x - 8f, body.y - 8f, w + 16f, h + 16f), new Color(0.16f, 0.16f, 0.2f, 0.98f)); // casing
            Fill(body, dark);
            var screen = new Rect(body.x + 12f, body.y + 44f, w - 24f, h - 88f);
            bool none = Phone == PhoneState.NoSignal;
            Fill(screen, none ? new Color(0.16f, 0.07f, 0.07f, 1f) : new Color(0.07f, 0.12f, 0.18f, 1f));
            Fill(new Rect(body.center.x - 28f, body.y + 16f, 56f, 8f), new Color(0.2f, 0.2f, 0.24f, 1f)); // speaker

            // signal bars in the corner of the screen
            float pulse = Mathf.Repeat(Time.unscaledTime * 2f, 5f);
            for (int i = 0; i < 4; i++)
            {
                float bh = 10f + i * 8f;
                var colour = none ? new Color(0.35f, 0.2f, 0.2f, 1f) : (pulse > i + 0.5f ? new Color(0.75f, 0.85f, 1f, 1f) : new Color(0.3f, 0.35f, 0.42f, 1f));
                Fill(new Rect(screen.x + 14f + i * 11f, screen.y + 44f - bh, 8f, bh), colour);
            }
            if (none) // a slash over the bars
            {
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(-35f, new Vector2(screen.x + 36f, screen.y + 26f));
                Fill(new Rect(screen.x + 6f, screen.y + 24f, 60f, 4f), new Color(1f, 0.3f, 0.25f, 1f));
                GUI.matrix = matrix;
            }

            var big = new GUIStyle(GUI.skin.label) { fontSize = none ? 40 : 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            big.normal.textColor = none ? new Color(1f, 0.45f, 0.4f) : new Color(0.85f, 0.92f, 1f);
            string dots = new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3);
            GUI.Label(new Rect(screen.x, screen.y + 90f, screen.width, 150f), none ? "No signal" : "Searching" + dots, big);
            var small = new GUIStyle(big) { fontSize = 20, fontStyle = FontStyle.Normal };
            small.normal.textColor = new Color(0.8f, 0.8f, 0.85f);
            GUI.Label(new Rect(screen.x + 8f, screen.y + 250f, screen.width - 16f, 80f), none ? "Cannot make calls here." : "Looking for a network", small);
        }

        private static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        // ---------- "your turn" banner: what to do now, and which key to press ----------

        private bool turn;
        private string turnMove = "", turnHint = "", flashText = "";
        private int turnRep, turnTotal;
        private float flashUntil;

        public void SetTurn(string movement, int rep, int total, string hint)
        {
            turn = true; turnMove = movement ?? ""; turnRep = rep; turnTotal = total; turnHint = hint ?? "";
        }

        public void ClearTurn() { turn = false; flashUntil = 0f; }

        /// <summary>A short green confirmation ("Rep 3 done").</summary>
        public void Flash(string text, float seconds = 1.1f)
        {
            turn = false; flashText = text ?? ""; flashUntil = Time.unscaledTime + seconds;
        }

        private void DrawTurn(float screenWidth)
        {
            bool flashing = !turn && Time.unscaledTime < flashUntil;
            if (!turn && !flashing) return;
            float width = Mathf.Min(820f, screenWidth - 440f), height = turn ? 170f : 70f;
            var box = new Rect(Mathf.Max((screenWidth - width) * 0.5f, 424f), AtTop ? 900f - height - 24f : 24f, width, height);
            var amber = new Color(1f, 0.78f, 0.32f);
            Fill(box, new Color(0.08f, 0.06f, 0.04f, 0.9f));
            Fill(new Rect(box.x, box.y, box.width, 6f), flashing ? new Color(0.5f, 0.85f, 0.38f) : amber);

            var centre = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            if (flashing)
            {
                centre.fontSize = 34; centre.normal.textColor = new Color(0.55f, 0.9f, 0.42f);
                GUI.Label(new Rect(box.x, box.y + 8f, box.width, height - 8f), flashText, centre);
                return;
            }

            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
            var left = new GUIStyle(centre) { fontSize = 26, alignment = TextAnchor.MiddleLeft };
            left.normal.textColor = new Color(amber.r, amber.g, amber.b, pulse);
            GUI.Label(new Rect(box.x + 22f, box.y + 12f, 300f, 36f), "YOUR TURN", left);
            var right = new GUIStyle(left) { alignment = TextAnchor.MiddleRight };
            right.normal.textColor = new Color(0.85f, 0.8f, 0.72f);
            GUI.Label(new Rect(box.xMax - 322f, box.y + 12f, 300f, 36f), "REP " + turnRep + " / " + turnTotal, right);

            centre.fontSize = 28; centre.normal.textColor = Color.white;
            GUI.Label(new Rect(box.x + 20f, box.y + 50f, box.width - 40f, 64f), turnMove, centre);

            // the key to press
            bool space = turnHint.IndexOf("SPACE", System.StringComparison.OrdinalIgnoreCase) >= 0;
            var small = new GUIStyle(centre) { fontSize = 20, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleLeft };
            small.normal.textColor = new Color(0.9f, 0.86f, 0.78f);
            if (space)
            {
                var key = new Rect(box.center.x - 250f, box.y + 120f, 120f, 38f);
                Fill(new Rect(key.x, key.y + 4f, key.width, key.height), new Color(0.35f, 0.3f, 0.25f));
                Fill(key, new Color(0.94f, 0.9f, 0.82f));
                var cap = new GUIStyle(centre) { fontSize = 22 }; cap.normal.textColor = new Color(0.12f, 0.09f, 0.06f);
                GUI.Label(key, "SPACE", cap);
                GUI.Label(new Rect(key.xMax + 14f, key.y, 360f, key.height), "press it as you do the movement", small);
            }
            else
            {
                small.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(box.x, box.y + 118f, box.width, 40f), turnHint, small);
            }
        }

        private void OnGUI()
        {
            if (panel == null) BuildStyles();
            {
                float s = Screen.height / 900f;
                GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
                DrawTurn(Screen.width / s);
            }
            if (Phone != PhoneState.Hidden)
            {
                float s = Screen.height / 900f;
                GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
                DrawPhone(s, Screen.width / s);
            }
            if (Title.Length == 0 && Body.Length == 0) return;

            // laid out on a 900-high virtual screen so it keeps its size at any resolution
            float scale = Screen.height / 900f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float screenWidth = Screen.width / scale;
            float width = Mathf.Min(980f, screenWidth - 40f), inner = width - 48f;

            float titleHeight = title.CalcHeight(new GUIContent(Title), inner);
            float bodyHeight = body.CalcHeight(new GUIContent(Body), inner);
            float promptHeight = Prompt.Length > 0 ? prompt.CalcHeight(new GUIContent(Prompt), inner) + 10f : 0f;
            float height = titleHeight + bodyHeight + promptHeight + 36f;

            var box = new Rect((screenWidth - width) * 0.5f, AtTop ? 18f : 900f - height - 24f, width, height);
            GUI.DrawTexture(box, panel);
            float y = box.y + 14f;
            GUI.Label(new Rect(box.x + 24f, y, inner, titleHeight), Title, title); y += titleHeight + 4f;
            GUI.Label(new Rect(box.x + 24f, y, inner, bodyHeight), Body, body); y += bodyHeight + 10f;
            if (Prompt.Length > 0) GUI.Label(new Rect(box.x + 24f, y, inner, promptHeight - 10f), Prompt, prompt);
        }
    }
}
