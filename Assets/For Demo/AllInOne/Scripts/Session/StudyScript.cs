using System;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    public enum AdvanceRule { Time, AllDone, TimeOrAllDone }

    public enum DoneAction { ReadyButton, SurveySubmitted, HandRaised }

    [Flags]
    public enum BoardId { None = 0, Task1 = 1, Task2 = 2, Task3 = 4, SurveySelf = 8, SurveyLeft = 16, SurveyRight = 32, SurveyPart3 = 64 }

    [Serializable]
    public sealed class StudyCaption
    {
        public float start;
        public string text;
    }

    /// <summary>One step: a narration clip, the response window after it, and what is shown.</summary>
    [Serializable]
    public sealed class StudyStep
    {
        public string id;
        public string title;
        public AudioClip clip;
        public StudyCaption[] captions;
        [Tooltip("One line on the session bar.")]
        public string userHint;
        [Tooltip("The same line when the step has a Ready button, or empty.")]
        public string readyHint;
        public BoardId boards;
        [Tooltip("Seconds after the narration.")]
        public float window;
        [Tooltip("The window starts with the narration instead of after it.")]
        public bool windowIncludesClip;
        public AdvanceRule rule;
        [Tooltip("Shortest time after the narration before everybody can finish early.")]
        public float minHold;
        public DoneAction done;
        [Tooltip("Step after an early finish. 0 = the next one.")]
        public int earlyFinishTarget;
        [Tooltip("Label of the countdown. Empty = no countdown.")]
        public string countdownLabel;
        [Tooltip("Steps with the same group (not 0) share one countdown.")]
        public int countdownGroup;
        [Tooltip("Seconds into the window after which a simulated partner is done. Below 0 = at once.")]
        public float partnerDoneDelay;
        [Tooltip("Shows at least the mirror in front of the user.")]
        public bool mirrorsForced;

        public float ClipLength => clip != null ? clip.length : 0f;

        public bool CanFinishEarly => rule != AdvanceRule.Time;
    }

    /// <summary>The steps of the full session in order, with the timing rules.</summary>
    public sealed class StudyScript : ScriptableObject
    {
        public StudyStep[] steps = Array.Empty<StudyStep>();

        [Header("Quick preview (response windows only)")]
        public float quickScale = 0.1f;
        public float quickMin = 4f;
        public float quickCap = 12f;

        public int Count => steps.Length;

        /// <summary>The step with this number, counted from 1.</summary>
        public StudyStep Get(int number) => steps[Mathf.Clamp(number, 1, steps.Length) - 1];

        /// <summary>Response time after the narration.</summary>
        public float Window(int number, Pace pace)
        {
            StudyStep step = Get(number);
            float window = step.windowIncludesClip ? Mathf.Max(0f, step.window - step.ClipLength) : step.window;
            if (pace == Pace.StudyTiming) return window;
            return Mathf.Min(quickCap, Mathf.Max(Mathf.Min(window, quickMin), quickScale * window));
        }

        public float MinHold(int number, Pace pace)
        {
            float hold = Get(number).minHold;
            return pace == Pace.StudyTiming ? hold : Mathf.Min(hold, 0.5f * Window(number, pace));
        }

        public float Duration(int number, Pace pace) => Get(number).ClipLength + Window(number, pace);

        /// <summary>Length of the whole session when no step finishes early.</summary>
        public float TotalDuration(Pace pace)
        {
            float total = 0f;
            for (int i = 1; i <= Count; i++) total += Duration(i, pace);
            return total;
        }

        /// <summary>Seconds left on the countdown of a step, over all steps of its group. Negative = not started.</summary>
        public float Remaining(int number, float elapsed, Pace pace)
        {
            StudyStep step = Get(number);
            float left = Duration(number, pace) - elapsed;
            for (int i = number + 1; step.countdownGroup != 0 && i <= Count && Get(i).countdownGroup == step.countdownGroup; i++)
                left += Duration(i, pace);
            return left;
        }

        /// <summary>The caption that is spoken at this time, or an empty string.</summary>
        public string CaptionAt(int number, float elapsed)
        {
            StudyStep step = Get(number);
            if (elapsed > step.ClipLength + 1.2f) return string.Empty;
            string text = string.Empty;
            foreach (StudyCaption caption in step.captions)
                if (elapsed >= caption.start) text = caption.text;
            return text;
        }
    }
}
