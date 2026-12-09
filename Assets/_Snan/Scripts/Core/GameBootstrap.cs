using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Snan.Core
{
    /// <summary>
    /// Persistent <c>DontDestroyOnLoad</c> application root that initializes services,
    /// drives <see cref="ExperienceStateMachine"/>, logs state transitions, and transitions out of <c>00_Boot</c>.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const string LogPrefix = "[SnanBoot] ";

        [SerializeField] private string experienceSceneName = "01_Experience";
        [SerializeField] private string fallbackSandboxSceneName = "99_Sandbox_Test";
        [SerializeField] private bool logStateTransitions = true;
        [SerializeField] private bool autoTransitionInEditor;

        private ExperienceStateMachine _stateMachine;
        private readonly List<IBootstrapModule> _modules = new List<IBootstrapModule>(8);
        private bool _initialized;

        /// <summary>
        /// Active singleton instance of <see cref="GameBootstrap"/>.
        /// </summary>
        public static GameBootstrap Instance { get; private set; }

        /// <summary>
        /// Gets the core experience state machine.
        /// </summary>
        public ExperienceStateMachine StateMachine => _stateMachine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeIfNeeded();
        }

        private void Start()
        {
            if (autoTransitionInEditor && Application.isEditor)
            {
                BeginFromUserGesture();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                EventBus.Unsubscribe<ExperienceStateChanged>(OnExperienceStateChanged);
                EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
                Instance = null;
            }
        }

        /// <summary>
        /// Runs deterministic service and module initialization once.
        /// </summary>
        public void InitializeIfNeeded()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _stateMachine = new ExperienceStateMachine();
            Services.Register(_stateMachine);

            EventBus.Subscribe<ExperienceStateChanged>(OnExperienceStateChanged);
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);

            CollectAndInitializeModules();

            if (Services.TryGet(out ISettingsService settings))
            {
                settings.Apply("all");
                if (Services.TryGet(out ILocalizationService localization))
                {
                    localization.SetLanguage(settings.Language);
                }
            }

            _stateMachine.GoTo(ExperienceState.Boot);
        }

        /// <summary>
        /// Called from the <c>00_Boot</c> "Click to Begin" user gesture button (required for WebGL audio/pointer lock).
        /// Transitions to <c>01_Experience</c> if present in Build Settings, or gracefully falls back/logs when not yet built.
        /// </summary>
        public void BeginFromUserGesture()
        {
            InitializeIfNeeded();
            _stateMachine.Resume();

            if (Services.TryGet(out IAudioService audio))
            {
                audio.PlayUiClick();
            }

            if (CanLoadScene(experienceSceneName))
            {
                _stateMachine.GoTo(ExperienceState.LanguageSelect);
                SceneManager.LoadScene(experienceSceneName);
                return;
            }

            if (CanLoadScene(fallbackSandboxSceneName) &&
                !string.Equals(SceneManager.GetActiveScene().name, fallbackSandboxSceneName, StringComparison.Ordinal))
            {
                Debug.Log(LogPrefix + "'" + experienceSceneName + "' is not built yet; loading '" + fallbackSandboxSceneName + "' instead.");
                _stateMachine.GoTo(ExperienceState.FreeRoam);
                SceneManager.LoadScene(fallbackSandboxSceneName);
                return;
            }

            Debug.Log(LogPrefix + "User gesture received. '" + experienceSceneName + "' is not in Build Settings yet; staying in current scene and advancing state to MainMenu.");
            _stateMachine.GoTo(ExperienceState.MainMenu);
        }

        /// <summary>
        /// Attempts to load a target scene safely if it exists in Unity Build Settings.
        /// </summary>
        /// <param name="sceneName">Target scene name or path.</param>
        /// <returns><c>true</c> if load was started; otherwise <c>false</c>.</returns>
        public bool TryLoadScene(string sceneName)
        {
            if (!CanLoadScene(sceneName))
            {
                Debug.LogWarning(LogPrefix + "Cannot load scene '" + sceneName + "' because it is not added to Build Settings.");
                return false;
            }

            SceneManager.LoadScene(sceneName);
            return true;
        }

        private void CollectAndInitializeModules()
        {
            _modules.Clear();
            GetComponentsInChildren(true, _modules);
            _modules.Sort((a, b) => a.InitOrder.CompareTo(b.InitOrder));

            for (int i = 0; i < _modules.Count; i++)
            {
                try
                {
                    _modules[i].Initialize();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        private static bool CanLoadScene(string sceneName)
        {
            return !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
        }

        private void OnExperienceStateChanged(ExperienceStateChanged evt)
        {
            if (logStateTransitions)
            {
                Debug.Log(LogPrefix + "State -> " + evt.State);
            }

            SyncGameplayInputForCurrentState();
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            if (logStateTransitions)
            {
                Debug.Log(LogPrefix + "Paused -> " + evt.Paused);
            }

            SyncGameplayInputForCurrentState();

            if (evt.Paused && Services.TryGet(out IInputRouter input))
            {
                input.SetCursorLockRequested(false);
            }
        }

        private void SyncGameplayInputForCurrentState()
        {
            if (_stateMachine == null || !Services.TryGet(out IInputRouter input))
            {
                return;
            }

            bool gameplayActive = !_stateMachine.IsPaused && IsGameplayState(_stateMachine.Current);
            input.SetGameplayInputEnabled(gameplayActive);
        }

        private static bool IsGameplayState(ExperienceState state)
        {
            return state == ExperienceState.Intro ||
                   state == ExperienceState.FreeRoam ||
                   state == ExperienceState.Ritual;
        }
    }
}
