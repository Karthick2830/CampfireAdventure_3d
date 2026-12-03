using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>What is remembered about one finished day.</summary>
    [Serializable]
    public sealed class DayRecord
    {
        public int day;
        public int timesCompleted;
        public int lastReps;
        public int lastExerciseSeconds;
        public int lastTotalSeconds;
        public int bestTotalSeconds;
        public string lastCompletedUtc = "";
    }

    [Serializable]
    public sealed class JourneyData
    {
        public int version = 1;
        public List<DayRecord> days = new List<DayRecord>();
    }

    /// <summary>
    /// Progress through the 20-day journey, kept in a small JSON file so it survives closing the game.
    /// Plain C#: the runner owns one and calls <see cref="Complete"/> when a day is finished.
    /// A damaged file is set aside (".bad") and the journey starts fresh instead of breaking the game.
    /// </summary>
    public sealed class JourneyProgress
    {
        public const int TotalDays = 20;

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "journey_progress.json");

        private readonly string path;
        private JourneyData data = new JourneyData();

        public string FilePath => path;
        public bool LastSaveFailed { get; private set; }
        public int CompletedCount { get { int n = 0; foreach (var d in data.days) if (d.timesCompleted > 0) n++; return n; } }

        public JourneyProgress(string filePath = null) => path = string.IsNullOrEmpty(filePath) ? DefaultPath : filePath;

        /// <summary>Reads the file if there is one. Returns true when saved progress was found.</summary>
        public bool Load()
        {
            data = new JourneyData();
            if (!File.Exists(path)) return false;
            try
            {
                var loaded = JsonUtility.FromJson<JourneyData>(File.ReadAllText(path));
                if (loaded == null || loaded.days == null) throw new InvalidDataException("empty progress file");
                loaded.days.RemoveAll(d => d == null || d.day < 1 || d.day > TotalDays);
                data = loaded;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Journey progress could not be read (" + e.Message + "); starting fresh. The old file was kept as .bad");
                try { File.Copy(path, path + ".bad", true); } catch { /* nothing more to do */ }
                data = new JourneyData();
                return false;
            }
        }

        /// <summary>Writes the file (to a temporary file first, so a crash cannot leave half a save).</summary>
        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                LastSaveFailed = false;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Journey progress could not be saved: " + e.Message);
                LastSaveFailed = true;
            }
            return !LastSaveFailed;
        }

        public DayRecord Get(int day) => data.days.Find(d => d.day == day);

        public bool IsCompleted(int day) { var record = Get(day); return record != null && record.timesCompleted > 0; }

        /// <summary>The first day not finished yet (the last day once everything is done).</summary>
        public int NextDay
        {
            get
            {
                for (int day = 1; day <= TotalDays; day++) if (!IsCompleted(day)) return day;
                return TotalDays;
            }
        }

        /// <summary>Records a finished day and saves. Replaying a day adds to its count and keeps the best time.</summary>
        public DayRecord Complete(int day, int reps, float exerciseSeconds, float totalSeconds)
        {
            day = Mathf.Clamp(day, 1, TotalDays);
            var record = Get(day);
            if (record == null) { record = new DayRecord { day = day }; data.days.Add(record); data.days.Sort((a, b) => a.day.CompareTo(b.day)); }
            record.timesCompleted++;
            record.lastReps = reps;
            record.lastExerciseSeconds = Mathf.RoundToInt(exerciseSeconds);
            record.lastTotalSeconds = Mathf.RoundToInt(totalSeconds);
            record.bestTotalSeconds = record.bestTotalSeconds <= 0 ? record.lastTotalSeconds : Mathf.Min(record.bestTotalSeconds, record.lastTotalSeconds);
            record.lastCompletedUtc = DateTime.UtcNow.ToString("o");
            Save();
            return record;
        }

        /// <summary>Forgets everything and deletes the file.</summary>
        public void Reset()
        {
            data = new JourneyData();
            try { if (File.Exists(path)) File.Delete(path); } catch { /* ignore */ }
        }
    }
}
