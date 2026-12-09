using UnityEngine;

namespace Snan.Interaction
{
    /// <summary>
    /// Stateful hold-to-confirm progress tracker with zero runtime heap allocations.
    /// </summary>
    public sealed class HoldToConfirm
    {
        private IInteractable _activeTarget;
        private float _elapsed;
        private bool _awaitingRelease;

        /// <summary>Gets whether a hold interaction is currently progressing.</summary>
        public bool IsHolding { get; private set; }

        /// <summary>Gets the normalized progress in [0, 1].</summary>
        public float Progress { get; private set; }

        /// <summary>
        /// Advances hold tracking for the current frame.
        /// </summary>
        /// <param name="target">Focused interactable target.</param>
        /// <param name="canInteract"><c>true</c> if target currently allows interaction.</param>
        /// <param name="pressed"><c>true</c> if interact was pressed this frame.</param>
        /// <param name="held"><c>true</c> while interact is held.</param>
        /// <param name="released"><c>true</c> if interact was released this frame.</param>
        /// <param name="deltaTime">Frame delta time.</param>
        /// <returns><c>true</c> on the exact frame the interaction completes.</returns>
        public bool Step(
            IInteractable target,
            bool canInteract,
            bool pressed,
            bool held,
            bool released,
            float deltaTime)
        {
            if (!ReferenceEquals(_activeTarget, target))
            {
                _activeTarget = target;
                _elapsed = 0f;
                _awaitingRelease = false;
                IsHolding = false;
                Progress = 0f;
            }

            if (released || !held)
            {
                _awaitingRelease = false;
            }

            if (target == null || !canInteract)
            {
                _elapsed = 0f;
                IsHolding = false;
                Progress = 0f;
                return false;
            }

            if (target.HoldSeconds <= 0.001f)
            {
                _elapsed = 0f;
                IsHolding = false;
                Progress = 0f;
                return pressed;
            }

            if (_awaitingRelease)
            {
                IsHolding = false;
                Progress = 0f;
                return false;
            }

            if (held)
            {
                _elapsed += Mathf.Max(0f, deltaTime);
                float normalized = Mathf.Clamp01(_elapsed / target.HoldSeconds);
                IsHolding = true;
                Progress = normalized;

                if (_elapsed >= target.HoldSeconds)
                {
                    _elapsed = 0f;
                    _awaitingRelease = true;
                    IsHolding = false;
                    Progress = 0f;
                    return true;
                }

                return false;
            }

            _elapsed = 0f;
            IsHolding = false;
            Progress = 0f;
            return false;
        }

        /// <summary>
        /// Clears active hold progress immediately.
        /// </summary>
        public void Reset()
        {
            _activeTarget = null;
            _elapsed = 0f;
            _awaitingRelease = false;
            IsHolding = false;
            Progress = 0f;
        }
    }
}
