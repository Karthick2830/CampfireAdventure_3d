using System;
using System.Collections.Generic;
using UnityEngine;

namespace CampfireAdventure.Story
{
    public enum BeatKind
    {
        /// <summary>Establishing shot while the character arrives.</summary>
        Opening,
        /// <summary>One of the five exercise moments.</summary>
        Exercise,
        /// <summary>Its action picks up the bag; spots: [0] look back, [1] walk on.</summary>
        Closing,
    }

    /// <summary>One storyboard frame: where the character goes, which shot frames it and what changes.</summary>
    [Serializable]
    public sealed class StoryBeat
    {
        public string title;
        public BeatKind kind;
        [TextArea] public string caption;
        [TextArea, Tooltip("Shown when the beat is finished.")] public string doneText;
        [TextArea, Tooltip("Closing beats with a first-person action: shown while it plays.")] public string actionCaption;

        [Header("Staging")]
        [Tooltip("Places to walk to (opening and closing). Exercise moments are placed by their action.")]
        public Transform[] spots = new Transform[0];
        [Tooltip("Story camera for this beat; empty = the follow camera.")]
        public Camera shot;

        [Header("Exercise")]
        public ExerciseType exercise;
        [Min(1)] public int reps = 5;
        [Tooltip("Acts the moment out in first person: standing places, hands, feet and props.")]
        public StoryAction action;

        [Header("Changes in the world")]
        [Tooltip("Disappear one share at a time as reps are done.")]
        public GameObject[] hidePerRep = new GameObject[0];
        [Tooltip("Appear one share at a time as reps are done.")]
        public GameObject[] showPerRep = new GameObject[0];
        public GameObject[] hideOnDone = new GameObject[0];
        public GameObject[] showOnDone = new GameObject[0];
        [Tooltip("Closing beats: switched on once the walk is finished, as the very last thing of the day.")]
        public GameObject[] showAtEnd = new GameObject[0];
    }

    /// <summary>The light and sky of a day. When not enabled the day uses the look the scene was saved with.</summary>
    [Serializable]
    public sealed class DayAtmosphere
    {
        public bool enabled;
        public Vector3 sunEuler = new Vector3(31f, 118f, 0f);
        public Color sunColor = new Color(1f, 0.68f, 0.42f);
        public float sunIntensity = 3.1f;
        public Color ambientSky = new Color(0.62f, 0.52f, 0.66f);
        public Color ambientEquator = new Color(0.68f, 0.5f, 0.42f);
        public Color ambientGround = new Color(0.32f, 0.25f, 0.22f);
        [Tooltip("Sky colour behind everything (the cameras clear to it).")]
        public Color background = new Color(0.62f, 0.46f, 0.42f);
    }

    /// <summary>The storyboard of one day, stored on that day's scene object.</summary>
    [DisallowMultipleComponent]
    public sealed class DayEpisode : MonoBehaviour
    {
        [Min(1)] public int dayNumber = 1;
        public string dayTitle;
        [Tooltip("Light and sky for this day; leave disabled to keep the scene's own look.")]
        public DayAtmosphere atmosphere = new DayAtmosphere();
        [Tooltip("Look from another side (compass degrees) when trees or buildings hide the character from the usual one.")]
        public bool overrideCameraYaw;
        public float cameraYaw = 225f;
        [Tooltip("Where the character stands when the day begins.")]
        public Transform spawn;
        public List<StoryBeat> beats = new List<StoryBeat>();
    }
}
