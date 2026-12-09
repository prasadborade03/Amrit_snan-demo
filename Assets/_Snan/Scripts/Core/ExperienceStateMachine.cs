using System.Collections.Generic;

namespace Snan.Core
{
    /// <summary>
    /// Optional state handler registered with <see cref="ExperienceStateMachine"/> for lifecycle hooks.
    /// </summary>
    public interface IExperienceState
    {
        /// <summary>State value handled by this implementation.</summary>
        ExperienceState State { get; }

        /// <summary>Invoked when entering the state.</summary>
        void OnEnter();

        /// <summary>Invoked when exiting the state.</summary>
        void OnExit();
    }

    /// <summary>
    /// Controls top-level application flow across <see cref="ExperienceState"/> values and the pause overlay flag.
    /// </summary>
    public sealed class ExperienceStateMachine
    {
        private readonly Dictionary<ExperienceState, IExperienceState> _states = new Dictionary<ExperienceState, IExperienceState>(12);
        private bool _hasEnteredInitial;

        /// <summary>
        /// Gets the active experience state.
        /// </summary>
        public ExperienceState Current { get; private set; } = ExperienceState.Boot;

        /// <summary>
        /// Gets whether the pause overlay is currently active.
        /// </summary>
        public bool IsPaused { get; private set; }

        /// <summary>
        /// Registers an <see cref="IExperienceState"/> handler for its associated <see cref="ExperienceState"/>.
        /// </summary>
        /// <param name="handler">State handler instance.</param>
        public void RegisterState(IExperienceState handler)
        {
            if (handler != null)
            {
                _states[handler.State] = handler;
            }
        }

        /// <summary>
        /// Transitions from <see cref="Current"/> to <paramref name="nextState"/>, invoking exit/enter hooks
        /// and publishing <see cref="ExperienceStateChanged"/>.
        /// </summary>
        /// <param name="nextState">Target state.</param>
        public void GoTo(ExperienceState nextState)
        {
            if (_hasEnteredInitial && Current == nextState)
            {
                return;
            }

            if (_hasEnteredInitial && _states.TryGetValue(Current, out IExperienceState previousHandler))
            {
                previousHandler.OnExit();
            }

            Current = nextState;
            _hasEnteredInitial = true;

            if (_states.TryGetValue(Current, out IExperienceState nextHandler))
            {
                nextHandler.OnEnter();
            }

            EventBus.Publish(new ExperienceStateChanged(Current));
        }

        /// <summary>
        /// Activates the pause overlay flag if not already paused and publishes <see cref="PauseChanged"/>.
        /// </summary>
        public void Pause()
        {
            if (IsPaused)
            {
                return;
            }

            IsPaused = true;
            EventBus.Publish(new PauseChanged(true));
        }

        /// <summary>
        /// Deactivates the pause overlay flag if currently paused and publishes <see cref="PauseChanged"/>.
        /// </summary>
        public void Resume()
        {
            if (!IsPaused)
            {
                return;
            }

            IsPaused = false;
            EventBus.Publish(new PauseChanged(false));
        }

        /// <summary>
        /// Sets the pause overlay flag explicitly.
        /// </summary>
        /// <param name="paused"><c>true</c> to pause; <c>false</c> to resume.</param>
        public void SetPaused(bool paused)
        {
            if (paused)
            {
                Pause();
            }
            else
            {
                Resume();
            }
        }
    }
}
