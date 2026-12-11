using System;
using System.Collections.Generic;
using Snan.Core;
using Snan.Interaction;
using Snan.Localization;
using Snan.Water;
using UnityEngine;

namespace Snan.Ritual
{
    /// <summary>
    /// Orchestrates the 10-step Amrit Snan <see cref="RitualSequenceSO"/> from arrival to outro,
    /// coordinating anchors, <see cref="DipCounter"/>, <see cref="MantraPlayer"/>, <see cref="ArghyaStep"/>,
    /// audio/subtitles, atmosphere progression, skip/restart, and transition to <c>OutroScreen</c>.
    /// </summary>
    public sealed class RitualDirector : MonoBehaviour, IRitualDirector
    {
        [Header("Sequence & Dependencies")]
        [SerializeField] private RitualSequenceSO sequence;
        [SerializeField] private MantraPlayer mantraPlayer;
        [SerializeField] private ArghyaStep arghyaStep;
        [SerializeField] private DeepdaanStep deepdaanStep;
        [SerializeField] private bool autoStartOnGameplayEnter = true;
        [SerializeField] private bool waitForGameplayMenu;
        [SerializeField] private bool openEndedDips;

        private readonly Dictionary<string, RitualAnchor> _anchorsById = new Dictionary<string, RitualAnchor>(12, StringComparer.OrdinalIgnoreCase);
        private DipCounter _dipCounter;
        private int _currentIndex = -1;
        private float _stepElapsed;
        private bool _isRunning;
        private bool _isCompleted;
        private bool _hasCompletedOnce;
        private bool _isPaused;
        private bool _wasInWaterAtExitStart;
        private bool _isRegistered;
        private Transform _cachedPlayer;

        /// <inheritdoc />
        public bool IsRunning => _isRunning;

        /// <inheritdoc />
        public bool IsCompleted => _isCompleted;

        /// <inheritdoc />
        public int CurrentStepIndex => _currentIndex;

        /// <inheritdoc />
        public string CurrentStepId => CurrentStep != null ? CurrentStep.Id : string.Empty;

        /// <summary>Gets the active <see cref="RitualStepSO"/>, or <c>null</c>.</summary>
        public RitualStepSO CurrentStep => sequence != null ? sequence.GetStep(_currentIndex) : null;

        /// <summary>Gets the authoritative <see cref="DipCounter"/> instance.</summary>
        public DipCounter DipCounter => _dipCounter;

        /// <summary>Gets the assigned <see cref="RitualSequenceSO"/>.</summary>
        public RitualSequenceSO Sequence => sequence;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_dipCounter == null)
            {
                _dipCounter = new DipCounter(ResolveRequiredDips());
            }

            if (!_isRegistered)
            {
                Services.Register<IRitualDirector>(this);
                Services.Register<IDipCounter>(_dipCounter);
                _isRegistered = true;
            }

            if (mantraPlayer == null)
            {
                mantraPlayer = FindAnyObjectByType<MantraPlayer>();
            }

            if (arghyaStep == null)
            {
                arghyaStep = FindAnyObjectByType<ArghyaStep>();
            }

            if (deepdaanStep == null)
            {
                deepdaanStep = FindAnyObjectByType<DeepdaanStep>();
            }

            CacheSceneAnchors();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SubmergedChanged>(OnSubmergedChanged);
            EventBus.Subscribe<ExperienceStateChanged>(OnExperienceStateChanged);
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
            EventBus.Subscribe<DipCompleted>(OnDipCompleted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SubmergedChanged>(OnSubmergedChanged);
            EventBus.Unsubscribe<ExperienceStateChanged>(OnExperienceStateChanged);
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
            EventBus.Unsubscribe<DipCompleted>(OnDipCompleted);
            UnhookAnchors();
        }

        private void OnDestroy()
        {
            if (_isRegistered)
            {
                if (Services.TryGet(out IRitualDirector rd) && ReferenceEquals(rd, this))
                {
                    Services.Unregister<IRitualDirector>();
                }

                if (Services.TryGet(out IDipCounter dc) && ReferenceEquals(dc, _dipCounter))
                {
                    Services.Unregister<IDipCounter>();
                }
            }
        }

        private void Start()
        {
            if (!autoStartOnGameplayEnter)
            {
                return;
            }

            if (Services.TryGet(out ExperienceStateMachine sm))
            {
                if (IsGameplayState(sm.Current) && !(waitForGameplayMenu && sm.Current == ExperienceState.Boot))
                {
                    StartRitual();
                }
            }
            else
            {
                StartRitual();
            }
        }

        /// <summary>
        /// Assigns sequence and helper references from editor setup tools or tests.
        /// </summary>
        public void Configure(
            RitualSequenceSO ritualSequence,
            MantraPlayer mantra = null,
            ArghyaStep arghya = null,
            bool autoStart = true,
            DeepdaanStep deepdaan = null)
        {
            sequence = ritualSequence;
            if (mantra != null) mantraPlayer = mantra;
            if (arghya != null) arghyaStep = arghya;
            if (deepdaan != null) deepdaanStep = deepdaan;
            autoStartOnGameplayEnter = autoStart;
        }

        /// <inheritdoc />
        public void StartRitual()
        {
            if (sequence == null || sequence.Count == 0)
            {
                return;
            }

            EnsureInitialized();
            HookAnchors();

            mantraPlayer?.CancelMantraStep();
            if (arghyaStep != null)
            {
                arghyaStep.IsActiveStep = false;
            }

            if (deepdaanStep != null)
            {
                deepdaanStep.IsActiveStep = false;
            }

            if (_hasCompletedOnce)
            {
                PlayerSpawnPoint spawn = FindAnyObjectByType<PlayerSpawnPoint>();
                spawn?.TeleportPlayerToSpawn();
            }

            if (Services.TryGet(out IAtmosphereService atmo))
            {
                atmo.SetProgress(0f);
            }

            _isCompleted = false;
            _isRunning = true;
            _dipCounter.Reset(ResolveRequiredDips());
            _dipCounter.IsActive = false;

            if (Services.TryGet(out ExperienceStateMachine sm) &&
                (sm.Current == ExperienceState.FreeRoam || sm.Current == ExperienceState.Intro || sm.Current == ExperienceState.Boot))
            {
                sm.GoTo(ExperienceState.Ritual);
            }

            EventBus.Publish(new RitualStarted(_dipCounter.Required));
            EnterStep(0);
        }

        /// <inheritdoc />
        public void RestartRitual()
        {
            mantraPlayer?.CancelMantraStep();
            mantraPlayer?.StopMantraMusic();
            if (arghyaStep != null)
            {
                arghyaStep.IsActiveStep = false;
            }

            if (deepdaanStep != null)
            {
                deepdaanStep.IsActiveStep = false;
            }

            if (Services.TryGet(out IAtmosphereService atmo))
            {
                atmo.SetProgress(0f);
            }

            StartRitual();
        }

        /// <inheritdoc />
        public void SkipCurrentStep()
        {
            if (openEndedDips || !_isRunning || CurrentStep == null)
            {
                return;
            }

            if (CurrentStep.Completion == RitualCompletionType.MantraFinished && mantraPlayer != null && mantraPlayer.IsStepActive)
            {
                mantraPlayer.SkipActiveMantraStep();
                return;
            }

            AdvanceToNextStep();
        }

        /// <summary>
        /// Advances directly to a named step (useful for testing/debugging).
        /// </summary>
        public bool JumpToStep(string stepId)
        {
            if (sequence == null)
            {
                return false;
            }

            int idx = sequence.IndexOf(stepId);
            if (idx < 0)
            {
                return false;
            }

            _isRunning = true;
            _isCompleted = false;
            CacheSceneAnchors();
            HookAnchors();
            EnterStep(idx);
            return true;
        }

        private void Update()
        {
            if (openEndedDips || !_isRunning || _isPaused || CurrentStep == null)
            {
                return;
            }

            if (Services.TryGet(out IInputRouter input) && input.SkipPressed)
            {
                SkipCurrentStep();
                return;
            }

            _stepElapsed += Time.deltaTime;
            RitualStepSO step = CurrentStep;

            switch (step.Completion)
            {
                case RitualCompletionType.Timer:
                {
                    if (_stepElapsed >= Mathf.Max(0.2f, step.Duration))
                    {
                        AdvanceToNextStep();
                    }
                    else if (string.Equals(step.Id, "arrival", StringComparison.OrdinalIgnoreCase) &&
                             _anchorsById.TryGetValue("pranam", out RitualAnchor pranam) &&
                             pranam.IsPlayerInside)
                    {
                        AdvanceToNextStep();
                    }

                    break;
                }

                case RitualCompletionType.EnterWater:
                {
                    if (IsPlayerInWater())
                    {
                        AdvanceToNextStep();
                    }
                    else if (_anchorsById.TryGetValue("enter", out RitualAnchor enterAnchor) && enterAnchor.IsPlayerInside)
                    {
                        AdvanceToNextStep();
                    }

                    break;
                }

                case RitualCompletionType.Anchor:
                {
                    if (step.Optional && step.Duration > 0f && _stepElapsed >= step.Duration)
                    {
                        AdvanceToNextStep();
                    }

                    break;
                }

                case RitualCompletionType.HoldAnchor:
                {
                    // Allow sprinkle step to also work via pressing/holding E anywhere inside WaterZone
                    if (string.Equals(step.Id, "sprinkle", StringComparison.OrdinalIgnoreCase) &&
                        IsPlayerInWater() &&
                        input != null &&
                        input.InteractHeldTime >= Mathf.Max(0.4f, step.HoldSeconds))
                    {
                        PlaySprinkleFeedback();
                        AdvanceToNextStep();
                    }

                    break;
                }

                case RitualCompletionType.ExitWater:
                {
                    bool inWaterNow = IsPlayerInWater();
                    if (_wasInWaterAtExitStart && !inWaterNow && _stepElapsed >= 0.8f)
                    {
                        AdvanceToNextStep();
                    }
                    else if (!inWaterNow && _stepElapsed >= Mathf.Max(2.5f, step.Duration))
                    {
                        AdvanceToNextStep();
                    }

                    break;
                }
            }
        }

        private void EnterStep(int index)
        {
            if (sequence == null || index < 0 || index >= sequence.Count)
            {
                CompleteRitual();
                return;
            }

            _currentIndex = index;
            _stepElapsed = 0f;
            RitualStepSO step = sequence.GetStep(index);
            if (step == null)
            {
                AdvanceToNextStep();
                return;
            }

            if (arghyaStep != null)
            {
                arghyaStep.IsActiveStep = string.Equals(step.Id, "arghya", StringComparison.OrdinalIgnoreCase);
            }

            if (deepdaanStep != null)
            {
                deepdaanStep.IsActiveStep = string.Equals(step.Id, "deepdaan", StringComparison.OrdinalIgnoreCase);
            }

            if (step.Completion == RitualCompletionType.DipCount)
            {
                _dipCounter.Reset(ResolveRequiredDips());
                _dipCounter.IsActive = true;
            }
            else
            {
                _dipCounter.IsActive = false;
            }

            if (step.Completion == RitualCompletionType.ExitWater)
            {
                _wasInWaterAtExitStart = IsPlayerInWater();
            }

            UpdateAnchorActivationForStep(step);

            if (Services.TryGet(out IAtmosphereService atmo))
            {
                atmo.PlayTo(step.DawnTarget, step.DawnTransitionSeconds);
            }

            if (!string.IsNullOrEmpty(step.AutoPlayChimeCue) && Services.TryGet(out IAudioService audioForChime))
            {
                Vector3 pos = ResolvePlayerPosition();
                audioForChime.PlayOneShot(step.AutoPlayChimeCue, pos);
            }

            if (step.Completion == RitualCompletionType.MantraFinished)
            {
                if (mantraPlayer != null)
                {
                    mantraPlayer.BeginMantraStep(step, OnMantraFinishedCallback);
                }
            }
            else if (Services.TryGet(out IAudioService audio))
            {
                LanguageId lang = Services.TryGet(out ILocalizationService l10n) ? l10n.Current : LanguageId.English;
                AudioClip voClip = step.ResolveVoiceClip(lang);
                audio.PlayVoice(step.SubtitleKey, voClip);
            }

            EventBus.Publish(new RitualStepChanged(step.Id, _currentIndex));
        }

        private void OnMantraFinishedCallback()
        {
            if (_isRunning && CurrentStep != null && CurrentStep.Completion == RitualCompletionType.MantraFinished)
            {
                AdvanceToNextStep();
            }
        }

        private void AdvanceToNextStep()
        {
            if (!_isRunning)
            {
                return;
            }

            int next = _currentIndex + 1;
            if (sequence == null || next >= sequence.Count)
            {
                CompleteRitual();
            }
            else
            {
                EnterStep(next);
            }
        }

        private void CompleteRitual()
        {
            if (_isCompleted)
            {
                return;
            }

            _isRunning = false;
            _isCompleted = true;
            _hasCompletedOnce = true;
            _dipCounter.IsActive = false;
            if (arghyaStep != null)
            {
                arghyaStep.IsActiveStep = false;
            }

            if (deepdaanStep != null)
            {
                deepdaanStep.IsActiveStep = false;
            }

            SetAllAnchorsEnabled(false);

            int completedDips = _dipCounter != null && _dipCounter.Count > 0
                ? _dipCounter.Count
                : ResolveRequiredDips();

            if (Services.TryGet(out IUIService ui))
            {
                ui.ShowOutro(completedDips);
            }
            else if (Services.TryGet(out ExperienceStateMachine sm))
            {
                sm.GoTo(ExperienceState.Outro);
            }
        }

        private void OnSubmergedChanged(SubmergedChanged evt)
        {
            _dipCounter?.HandleSubmergedChanged(evt.IsSubmerged);
        }

        private void OnDipCompleted(DipCompleted evt)
        {
            if (openEndedDips || !_isRunning || CurrentStep == null || CurrentStep.Completion != RitualCompletionType.DipCount)
            {
                return;
            }

            if (evt.Count >= evt.Required)
            {
                if (sequence != null && Services.TryGet(out IAudioService audio))
                {
                    if (!string.IsNullOrEmpty(sequence.ClosingCueId))
                    {
                        audio.PlayOneShot(sequence.ClosingCueId, ResolvePlayerPosition());
                    }

                    audio.PlayVoice(sequence.ClosingSubtitleKey, sequence.ClosingChantClip);
                }

                AdvanceToNextStep();
            }
        }

        private void OnExperienceStateChanged(ExperienceStateChanged evt)
        {
            if (evt.State == ExperienceState.FreeRoam && autoStartOnGameplayEnter && !_isRunning && !_isCompleted)
            {
                StartRitual();
            }
            else if (evt.State == ExperienceState.DipCountPicker || evt.State == ExperienceState.MainMenu)
            {
                _isRunning = false;
                _isCompleted = false;
                mantraPlayer?.CancelMantraStep();
                if (arghyaStep != null) arghyaStep.IsActiveStep = false;
                if (deepdaanStep != null) deepdaanStep.IsActiveStep = false;
            }
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            _isPaused = evt.Paused;
        }

        private void OnAnchorInteracted(RitualAnchor anchor)
        {
            if (!_isRunning || CurrentStep == null || anchor == null)
            {
                return;
            }

            if (!string.Equals(CurrentStep.AnchorId, anchor.AnchorId, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (string.Equals(CurrentStep.Id, "sprinkle", StringComparison.OrdinalIgnoreCase))
            {
                PlaySprinkleFeedback();
            }
            else if (string.Equals(CurrentStep.Id, "pranam", StringComparison.OrdinalIgnoreCase))
            {
                if (Services.TryGet(out IAudioService audio))
                {
                    audio.PlayOneShot("temple_bell", anchor.transform.position);
                }
            }

            AdvanceToNextStep();
        }

        private void PlaySprinkleFeedback()
        {
            Vector3 headPos = ResolvePlayerPosition() + Vector3.up * 1.55f;
            SplashVFX.Instance?.Play(SplashType.DropletsHead, headPos);
            if (Services.TryGet(out IAudioService audio))
            {
                audio.PlayOneShot("splash_small", headPos);
            }

            if (Services.TryGet(out IHapticsService haptics))
            {
                haptics.PlayPreset(HapticPreset.SurfaceBreak);
            }
        }

        private void CacheSceneAnchors()
        {
            _anchorsById.Clear();
            RitualAnchor[] anchors = FindObjectsByType<RitualAnchor>(FindObjectsInactive.Include);
            for (int i = 0; i < anchors.Length; i++)
            {
                RitualAnchor a = anchors[i];
                if (a != null && !string.IsNullOrEmpty(a.AnchorId) && !_anchorsById.ContainsKey(a.AnchorId))
                {
                    _anchorsById[a.AnchorId] = a;
                }
            }
        }

        private void HookAnchors()
        {
            UnhookAnchors();
            foreach (KeyValuePair<string, RitualAnchor> pair in _anchorsById)
            {
                if (pair.Value != null)
                {
                    pair.Value.Interacted += OnAnchorInteracted;
                }
            }
        }

        private void UnhookAnchors()
        {
            foreach (KeyValuePair<string, RitualAnchor> pair in _anchorsById)
            {
                if (pair.Value != null)
                {
                    pair.Value.Interacted -= OnAnchorInteracted;
                }
            }
        }

        private void UpdateAnchorActivationForStep(RitualStepSO step)
        {
            foreach (KeyValuePair<string, RitualAnchor> pair in _anchorsById)
            {
                RitualAnchor anchor = pair.Value;
                if (anchor == null) continue;

                bool matches = !string.IsNullOrEmpty(step.AnchorId) &&
                               string.Equals(pair.Key, step.AnchorId, StringComparison.OrdinalIgnoreCase);

                if (step.Completion == RitualCompletionType.Anchor || step.Completion == RitualCompletionType.HoldAnchor)
                {
                    anchor.InteractionEnabled = matches;
                    if (matches && string.Equals(step.Id, "sprinkle", StringComparison.OrdinalIgnoreCase))
                    {
                        anchor.Configure(
                            anchor.AnchorId,
                            "prompt.touch_water",
                            step.HoldSeconds > 0f ? step.HoldSeconds : 1.5f,
                            2.4f,
                            mustBeInside: false);
                    }
                }
                else
                {
                    anchor.InteractionEnabled = false;
                }
            }
        }

        private void SetAllAnchorsEnabled(bool enabledState)
        {
            foreach (KeyValuePair<string, RitualAnchor> pair in _anchorsById)
            {
                if (pair.Value != null)
                {
                    pair.Value.InteractionEnabled = enabledState;
                }
            }
        }

        private bool IsPlayerInWater()
        {
            Vector3 pos = ResolvePlayerPosition();
            if (WaterZone.TryFindColumnAt(pos, out WaterZone zone))
            {
                float surfaceY = zone.GetHeight(pos);
                return (surfaceY - pos.y) >= 0.04f;
            }

            return false;
        }

        private Vector3 ResolvePlayerPosition()
        {
            if (_cachedPlayer == null || !_cachedPlayer.gameObject.activeInHierarchy)
            {
                _cachedPlayer = null;
                GameObject playerGo = GameObject.FindGameObjectWithTag("Player");
                if (playerGo != null && playerGo.activeInHierarchy)
                {
                    _cachedPlayer = playerGo.transform;
                }
            }

            return _cachedPlayer != null ? _cachedPlayer.position : transform.position;
        }

        private static int ResolveRequiredDips()
        {
            if (Services.TryGet(out ISettingsService settings))
            {
                return DipCounter.NormalizeDipCount(settings.DefaultDipCount);
            }

            return 3;
        }

        private static bool IsGameplayState(ExperienceState state)
        {
            return state == ExperienceState.Boot ||
                   state == ExperienceState.FreeRoam ||
                   state == ExperienceState.Ritual;
        }
    }
}
