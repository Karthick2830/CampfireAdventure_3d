using System.Collections;
using System.Collections.Generic;
using CampfireAdventure.Core;
using UnityEngine;

namespace CampfireAdventure.Story
{
    public enum EpisodePhase
    {
        NotStarted,
        Walking,
        Telling,
        WaitingForRep,
        PerformingRep,
        Complete,
    }

    /// <summary>
    /// Plays a <see cref="DayEpisode"/> from its opening shot to its closing shot. Exercise moments are
    /// acted out in first person by their <see cref="StoryAction"/>; the runner shows the prompts, waits
    /// for reps from the exercise sources and applies the changes to the world.
    /// F5 (from a session input source) puts the day back and starts again.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DayEpisodeRunner : MonoBehaviour
    {
        [Header("Episode")]
        [SerializeField, Tooltip("The day being played.")] private DayEpisode episode;
        [SerializeField, Tooltip("Every playable day; the next day is chosen from here.")] private List<DayEpisode> episodes = new List<DayEpisode>();
        [SerializeField, Tooltip("Components implementing IExerciseInputSource and/or ISessionInputSource.")]
        private List<MonoBehaviour> inputSources = new List<MonoBehaviour>();

        [Header("Staging")]
        [SerializeField] private StoryStage stage;
        [SerializeField] private ExercisePoseAnimator poses;
        [SerializeField] private StoryOverlay overlay;
        [SerializeField, Tooltip("Exercise screen: name, reps, progress bar and timer.")] private ExerciseHud hud;
        [SerializeField, Tooltip("Shown when the day is finished: stats, journey progress and what to press next.")] private DayCompleteScreen completeScreen;

        [Header("Timing (seconds)")]
        [SerializeField, Min(5f), Tooltip("Countdown shown for each exercise. It runs while you are exercising and is a guide: at zero the moment carries on until the reps are done.")]
        private float exerciseSeconds = 30f;
        [SerializeField, Min(0.2f)] private float repSeconds = 1.4f;
        [SerializeField, Min(0f)] private float openingSeconds = 5f;
        [SerializeField, Min(0f)] private float donePause = 2.2f;
        [SerializeField, Min(0f)] private float lookBackSeconds = 4.5f;

        private readonly Dictionary<GameObject, bool> initialActive = new Dictionary<GameObject, bool>();
        private bool repRequested;
        private string repHint = "";
        private DayAtmosphere baseline;
        private JourneyProgress progress;
        private int dayReps;
        private float dayExerciseSeconds, dayStarted;

        /// <summary>Saved progress through the journey (loaded when the scene starts).</summary>
        public JourneyProgress Progress => progress ?? (progress = LoadProgress());

        /// <summary>Raised when the player asks for the next day from the day-complete screen (the day number).</summary>
        public event System.Action<int> NextDayChosen;

        /// <summary>Whether a playable episode exists for the next day. Days 2-20 are added one at a time.</summary>
        public System.Func<int, bool> NextDayAvailable { get; set; }

        private bool HasEpisode(int day) => episodes.Exists(e => e != null && e.dayNumber == day);

        private static JourneyProgress LoadProgress() { var p = new JourneyProgress(); p.Load(); return p; }

        private void ChooseNextDay()
        {
            if (Phase != EpisodePhase.Complete || completeScreen == null || !completeScreen.Visible) return;
            int day = Mathf.Min(episode.dayNumber + 1, JourneyProgress.TotalDays);
            if (episode.dayNumber < JourneyProgress.TotalDays && NextDayAvailable(day)) { NextDayChosen?.Invoke(day); PlayDay(day); }
            else if (episode.dayNumber < JourneyProgress.TotalDays) completeScreen.SetNotice("Day " + day + " is not playable yet - it is coming soon.");
        }

        public EpisodePhase Phase { get; private set; } = EpisodePhase.NotStarted;
        public int BeatIndex { get; private set; } = -1;
        public int RepsDone { get; private set; }
        public int WalkFailures => stage.WalkFailures;
        public DayEpisode Episode => episode;

        /// <summary>Counts one rep. Ignored unless the episode is waiting for one.</summary>
        public void SubmitRep()
        {
            if (Phase == EpisodePhase.WaitingForRep) repRequested = true;
        }

        /// <summary>Puts the world back and plays the given day from its opening.</summary>
        public void PlayDay(int day)
        {
            var next = episodes.Find(e => e != null && e.dayNumber == day);
            if (next == null) return;
            episode = next;
            Restart();
        }

        public void Restart()
        {
            StopAllCoroutines();
            poses.Stop();
            stage.ResetStage();
            RestoreWorld();
            StartCoroutine(Run());
        }

        private void Awake()
        {
            if (!episodes.Contains(episode)) episodes.Insert(0, episode);
            if (NextDayAvailable == null) NextDayAvailable = HasEpisode;
            baseline = CaptureAtmosphere();
            RememberWorld();
        }

        private void OnEnable()
        {
            foreach (var source in inputSources)
            {
                if (source is IExerciseInputSource exercise) { exercise.RepDetected += SubmitRep; repHint = exercise.RepHint; }
                if (source is ISessionInputSource session) session.RestartRequested += Restart;
                if (source is IStoryNavigationSource navigation) navigation.NextDayRequested += ChooseNextDay;
            }
        }

        private void OnDisable()
        {
            foreach (var source in inputSources)
            {
                if (source is IExerciseInputSource exercise) exercise.RepDetected -= SubmitRep;
                if (source is ISessionInputSource session) session.RestartRequested -= Restart;
                if (source is IStoryNavigationSource navigation) navigation.NextDayRequested -= ChooseNextDay;
            }
        }

        private void Start() => StartCoroutine(Run());

        private IEnumerator Run()
        {
            Phase = EpisodePhase.NotStarted;
            BeatIndex = -1; RepsDone = 0; repRequested = false;
            overlay.Show("", "");
            overlay.ClearTurn();
            (GetComponent<StoryInventory>() ?? gameObject.AddComponent<StoryInventory>()).Clear();
            if (hud != null) hud.Hide();
            if (completeScreen != null) completeScreen.Hide();
            dayReps = 0; dayExerciseSeconds = 0f; dayStarted = Time.time;
            ApplyAtmosphere(episode.atmosphere != null && episode.atmosphere.enabled ? episode.atmosphere : baseline);
            stage.SetCameraYaw(episode.overrideCameraYaw ? episode.cameraYaw : (float?)null);
            stage.WearBackpack(episode.dayNumber > 1); // the pack was put on at the end of Day 1
            yield return null; // let the NavMesh and the navigation controller finish starting up

            stage.Place(episode.spawn);

            for (int i = 0; i < episode.beats.Count; i++)
            {
                BeatIndex = i; RepsDone = 0;
                var beat = episode.beats[i];
                switch (beat.kind)
                {
                    case BeatKind.Opening: yield return Opening(beat); break;
                    case BeatKind.Exercise: yield return Exercise(beat); break;
                    case BeatKind.Closing: yield return Closing(beat); break;
                }
            }

            Phase = EpisodePhase.Complete;
            float dayTime = Time.time - dayStarted;
            Progress.Complete(episode.dayNumber, dayReps, dayExerciseSeconds, dayTime);
            if (completeScreen != null)
            {
                overlay.Show("", "");
                bool playable = episode.dayNumber < JourneyProgress.TotalDays && NextDayAvailable(episode.dayNumber + 1);
                completeScreen.Show(episode.dayNumber, episode.dayTitle, dayReps, dayExerciseSeconds, dayTime, Progress, Progress.LastSaveFailed, playable);
            }
            else overlay.Show("Day " + episode.dayNumber + " complete", episode.beats[episode.beats.Count - 1].doneText, "Press F5 to play the day again");
        }

        private IEnumerator Opening(StoryBeat beat)
        {
            stage.ShowShot(beat.shot);
            int finished = Progress.CompletedCount;
            overlay.Show("Day " + episode.dayNumber + "  -  " + episode.dayTitle,
                beat.caption + (finished > 0 ? "\nJourney so far: " + finished + " of " + JourneyProgress.TotalDays + " days complete." : ""));
            float started = Time.time;
            foreach (var spot in beat.spots) yield return Walk(spot);
            Phase = EpisodePhase.Telling;
            while (Time.time - started < openingSeconds) yield return null;
            Apply(beat, 1, 1);
        }

        private IEnumerator Exercise(StoryBeat beat)
        {
            var action = beat.action;
            stage.ShowAction();
            overlay.Show(beat.title, beat.caption);
            Phase = EpisodePhase.Walking;
            if (hud != null) hud.Begin(Label(beat.exercise), beat.reps, exerciseSeconds);
            if (action != null) yield return action.Begin(stage);

            for (int rep = 0; rep < beat.reps; rep++)
            {
                Phase = EpisodePhase.Walking;
                if (hud != null) hud.SetTimerRunning(false); // walking between stations does not use up the time
                if (action != null) yield return action.Prepare(stage, rep, beat.reps);
                stage.View.ClearMotion();

                overlay.SetPrompt("");
                overlay.SetTurn(Movement(beat.exercise), rep + 1, beat.reps, repHint); // what to do now, and which key
                if (hud != null) { hud.SetHint(repHint); hud.SetTimerRunning(true); }
                repRequested = false;
                Phase = EpisodePhase.WaitingForRep;
                while (!repRequested) yield return null;
                repRequested = false;
                Phase = EpisodePhase.PerformingRep;
                overlay.SetPrompt("");
                overlay.Flash("Rep " + (rep + 1) + " of " + beat.reps);
                if (hud != null) hud.SetHint("");

                poses.PlayRep(beat.exercise, repSeconds, rep); // the body casts a matching shadow
                Coroutine acting = action != null ? StartCoroutine(action.Rep(stage, rep, beat.reps, repSeconds)) : null;
                yield return new WaitForSeconds(repSeconds * 0.5f); // the change happens at the top of the movement
                Apply(beat, rep + 1, beat.reps);
                if (StoryFx.Instance != null) StoryFx.Instance.RepDone(stage.Character.position + Vector3.up * 1.2f);
                if (acting != null) yield return acting;
                else yield return new WaitForSeconds(repSeconds * 0.5f);
                stage.View.ClearMotion();
                RepsDone = rep + 1;
                if (hud != null) hud.SetReps(RepsDone);
            }

            Phase = EpisodePhase.Telling;
            overlay.ClearTurn();
            if (hud != null) { dayExerciseSeconds += hud.SecondsUsed; hud.Complete(); }
            dayReps += beat.reps;
            if (action != null) yield return action.End(stage);
            Finish(beat);
            if (StoryFx.Instance != null) StoryFx.Instance.BeatDone(stage.Character.position + Vector3.up * 1.0f);
            overlay.Show(beat.title, beat.doneText);
            yield return new WaitForSeconds(donePause);
            if (hud != null) hud.Hide();
        }

        private IEnumerator Closing(StoryBeat beat)
        {
            if (beat.action != null)
            {
                stage.ShowAction();
                overlay.Show(beat.title, string.IsNullOrEmpty(beat.actionCaption) ? beat.title : beat.actionCaption);
                Phase = EpisodePhase.Walking;
                yield return beat.action.Begin(stage);
            }
            Finish(beat);
            stage.WearBackpack(true);

            stage.ShowShot(null);
            overlay.Show(beat.title, beat.caption);
            yield return Walk(beat.spots[0]);
            stage.ShowShot(beat.shot);
            Phase = EpisodePhase.Telling;
            yield return new WaitForSeconds(lookBackSeconds);
            for (int i = 1; i < beat.spots.Length; i++) yield return Walk(beat.spots[i]);

            // the very last thing of the day (for example the lantern lighting up)
            if (beat.showAtEnd.Length > 0)
            {
                Phase = EpisodePhase.Telling;
                foreach (var o in beat.showAtEnd) if (o != null) o.SetActive(true);
                overlay.Show(beat.title, beat.doneText);
                yield return new WaitForSeconds(3.2f);
            }
        }

        // ---------- light and sky ----------

        private static DayAtmosphere CaptureAtmosphere()
        {
            var sun = RenderSettings.sun;
            var a = new DayAtmosphere
            {
                enabled = true,
                ambientSky = RenderSettings.ambientSkyColor, ambientEquator = RenderSettings.ambientEquatorColor, ambientGround = RenderSettings.ambientGroundColor,
            };
            if (sun != null) { a.sunEuler = sun.transform.eulerAngles; a.sunColor = sun.color; a.sunIntensity = sun.intensity; }
            var cam = Camera.main != null ? Camera.main : (Camera.allCamerasCount > 0 ? Camera.allCameras[0] : null);
            if (cam != null) a.background = cam.backgroundColor;
            return a;
        }

        private static void ApplyAtmosphere(DayAtmosphere a)
        {
            var sun = RenderSettings.sun;
            if (sun != null) { sun.transform.eulerAngles = a.sunEuler; sun.color = a.sunColor; sun.intensity = a.sunIntensity; }
            RenderSettings.ambientSkyColor = a.ambientSky; RenderSettings.ambientEquatorColor = a.ambientEquator; RenderSettings.ambientGroundColor = a.ambientGround;
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (cam.clearFlags == CameraClearFlags.SolidColor) cam.backgroundColor = a.background;
        }

        private IEnumerator Walk(Transform spot)
        {
            Phase = EpisodePhase.Walking;
            return stage.WalkTo(spot);
        }

        // what the player should do, in plain words
        private static string Movement(ExerciseType type)
        {
            switch (type)
            {
                case ExerciseType.ArmRaise: return "Raise both arms straight up above your head";
                case ExerciseType.Squat: return "Bend your knees and squat down, then stand up";
                case ExerciseType.SideBend: return "Lean to one side, reaching your arm over your head";
                case ExerciseType.LegRaise: return "Lift one knee high, as if stepping over something";
                default: return "Jump with arms and legs apart, then together";
            }
        }

        private static string Label(ExerciseType type)
        {
            switch (type)
            {
                case ExerciseType.ArmRaise: return "Arm raise";
                case ExerciseType.Squat: return "Squat";
                case ExerciseType.SideBend: return "Side bend";
                case ExerciseType.LegRaise: return "Leg raise";
                default: return "Jumping jacks";
            }
        }

        // ---------- world changes ----------

        private static void Apply(StoryBeat beat, int done, int total)
        {
            SetShare(beat.hidePerRep, done, total, false);
            SetShare(beat.showPerRep, done, total, true);
        }

        private static void SetShare(GameObject[] objects, int done, int total, bool active)
        {
            int count = Mathf.CeilToInt(objects.Length * (float)done / total);
            for (int i = 0; i < count && i < objects.Length; i++)
                if (objects[i] != null) objects[i].SetActive(active);
        }

        private static void Finish(StoryBeat beat)
        {
            foreach (var o in beat.hideOnDone) if (o != null) o.SetActive(false);
            foreach (var o in beat.showOnDone) if (o != null) o.SetActive(true);
        }

        private void RememberWorld()
        {
            foreach (var beat in AllBeats())
            {
                if (beat.action != null) beat.action.Remember();
                foreach (var list in new[] { beat.hidePerRep, beat.showPerRep, beat.hideOnDone, beat.showOnDone, beat.showAtEnd })
                    foreach (var o in list)
                        if (o != null && !initialActive.ContainsKey(o)) initialActive.Add(o, o.activeSelf);
            }
        }

        private IEnumerable<StoryBeat> AllBeats()
        {
            foreach (var day in episodes)
                if (day != null) foreach (var beat in day.beats) yield return beat;
        }

        private void RestoreWorld()
        {
            foreach (var beat in AllBeats())
                if (beat.action != null) beat.action.ResetState();
            foreach (var pair in initialActive) pair.Key.SetActive(pair.Value);
        }
    }
}
