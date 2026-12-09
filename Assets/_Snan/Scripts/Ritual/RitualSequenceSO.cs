using System;
using UnityEngine;

namespace Snan.Ritual
{
    /// <summary>
    /// Ordered sequence of <see cref="RitualStepSO"/> assets defining the full Amrit Snan ritual flow.
    /// </summary>
    [CreateAssetMenu(menuName = "Snan/Ritual/Ritual Sequence", fileName = "RitualSequence")]
    public sealed class RitualSequenceSO : ScriptableObject
    {
        [SerializeField] private RitualStepSO[] steps = Array.Empty<RitualStepSO>();

        [Header("Closing Feedback")]
        [SerializeField] private string closingCueId = "temple_bell";
        [SerializeField] private string closingSubtitleKey = "vo.dips_complete";
        [SerializeField] private AudioClip closingChantClip;

        /// <summary>Ordered steps in this ritual sequence.</summary>
        public RitualStepSO[] Steps => steps ?? Array.Empty<RitualStepSO>();

        /// <summary>Total number of steps in this sequence.</summary>
        public int Count => steps != null ? steps.Length : 0;

        /// <summary>SFX cue played upon finishing the sacred dips.</summary>
        public string ClosingCueId => closingCueId;

        /// <summary>Subtitle key displayed when dips complete.</summary>
        public string ClosingSubtitleKey => closingSubtitleKey;

        /// <summary>Optional closing chant audio clip played upon finishing the dips.</summary>
        public AudioClip ClosingChantClip => closingChantClip;

        /// <summary>
        /// Safely retrieves the step at <paramref name="index"/>, or <c>null</c> if out of range.
        /// </summary>
        public RitualStepSO GetStep(int index)
        {
            if (steps == null || index < 0 || index >= steps.Length)
            {
                return null;
            }

            return steps[index];
        }

        /// <summary>
        /// Finds the zero-based index of the step matching <paramref name="stepId"/>, or <c>-1</c> if absent.
        /// </summary>
        public int IndexOf(string stepId)
        {
            if (steps == null || string.IsNullOrEmpty(stepId))
            {
                return -1;
            }

            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i] != null && string.Equals(steps[i].Id, stepId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Assigns sequence steps and closing metadata from editor setup tools or tests.
        /// </summary>
        public void Configure(
            RitualStepSO[] orderedSteps,
            string dipCompleteCueId = "temple_bell",
            string dipCompleteSubtitleKey = "vo.dips_complete",
            AudioClip dipCompleteClip = null)
        {
            steps = orderedSteps ?? Array.Empty<RitualStepSO>();
            closingCueId = dipCompleteCueId;
            closingSubtitleKey = dipCompleteSubtitleKey;
            closingChantClip = dipCompleteClip;
        }
    }
}
