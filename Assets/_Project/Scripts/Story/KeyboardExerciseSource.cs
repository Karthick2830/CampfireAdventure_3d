using System;
using CampfireAdventure.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CampfireAdventure.Story
{
    /// <summary>Keyboard stand-in for exercise detection: Space = one rep, F5 = replay the day, Enter = next day (F6, in StoryStage, switches to first person for debugging).</summary>
    [DisallowMultipleComponent]
    public sealed class KeyboardExerciseSource : MonoBehaviour, IExerciseInputSource, ISessionInputSource, IStoryNavigationSource
    {
        public event Action RepDetected;
        public event Action RestartRequested;
        public event Action NextDayRequested;

        public string RepHint => "Press SPACE for each rep";

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.spaceKey.wasPressedThisFrame) RepDetected?.Invoke();
            if (keyboard.f5Key.wasPressedThisFrame) RestartRequested?.Invoke();
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) NextDayRequested?.Invoke();
        }
    }
}
