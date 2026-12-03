using System;

namespace CampfireAdventure.Story
{
    /// <summary>The five exercise moments of every storyboard day.</summary>
    public enum ExerciseType
    {
        ArmRaise,
        Squat,
        SideBend,
        LegRaise,
        JumpingJacks,
    }

    /// <summary>
    /// Anything that can report "one repetition was done": the keyboard stand-in today, a motion
    /// detector later. Sources only raise the event; the episode decides what a rep does.
    /// </summary>
    public interface IExerciseInputSource
    {
        event Action RepDetected;

        /// <summary>Short instruction shown on screen, e.g. "Press SPACE for each rep".</summary>
        string RepHint { get; }
    }

    /// <summary>Asks to go on to the next day from the day-complete screen.</summary>
    public interface IStoryNavigationSource
    {
        event Action NextDayRequested;
    }
}
