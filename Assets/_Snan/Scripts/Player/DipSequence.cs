using Snan.Core;
using Snan.Water;
using UnityEngine;

namespace Snan.Player
{
    /// <summary>
    /// Flat-screen sacred dip sequence (Master Doc §5.3): lower (0.5 s) -> hold (1.0-1.4 s) -> rise (0.8 s),
    /// shortened when <c>ReduceMotion</c> is enabled, while preserving the >= 0.6 s submersion rule.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class DipSequence : MonoBehaviour
    {
        private enum DipPhase
        {
            Idle = 0,
            Lowering = 1,
            Holding = 2,
            Rising = 3
        }

        private const float DipSubmergeOffset = 0.25f;
        private const float DipFovDelta = -3.0f;
        private const float MinValidSubmergeSeconds = 0.6f;

        [SerializeField] private FlatPlayerController playerController;
        [SerializeField] private WadingController wadingController;
        [SerializeField] private SubmersionDetector submersionDetector;
        [SerializeField] private SplashVFX splashVfx;
        [SerializeField] private LensDroplets lensDroplets;

        private DipPhase _phase = DipPhase.Idle;
        private float _phaseElapsed;
        private float _lowerDuration = 0.5f;
        private float _holdDuration = 1.2f;
        private float _riseDuration = 0.8f;

        private float _startLocalEyeY;
        private float _targetLocalEyeY;
        private float _submergedTimeAccum;
        private int _completedDips;
        private bool _isPaused;
        private float _targetWaterY;

        /// <summary><c>true</c> while a dip sequence is actively executing.</summary>
        public bool IsDipping => _phase != DipPhase.Idle;

        /// <summary>Total number of valid dips completed in this session.</summary>
        public int CompletedDips => _completedDips;

        /// <summary>
        /// Computes dip phase durations for normal vs <c>ReduceMotion</c> mode.
        /// </summary>
        /// <param name="reduceMotion">Whether accessibility ReduceMotion is enabled.</param>
        /// <param name="lowerDuration">Lowering phase duration in seconds.</param>
        /// <param name="holdDuration">Submerged hold duration in seconds (always >= 0.65 s).</param>
        /// <param name="riseDuration">Rising phase duration in seconds.</param>
        public static void GetPhaseDurations(bool reduceMotion, out float lowerDuration, out float holdDuration, out float riseDuration)
        {
            if (reduceMotion)
            {
                lowerDuration = 0.15f;
                holdDuration = 0.65f;
                riseDuration = 0.20f;
            }
            else
            {
                lowerDuration = 0.50f;
                holdDuration = Random.Range(1.0f, 1.4f);
                riseDuration = 0.80f;
            }
        }

        private void Awake()
        {
            if (playerController == null) playerController = GetComponent<FlatPlayerController>();
            if (wadingController == null) wadingController = GetComponent<WadingController>();
            if (submersionDetector == null) submersionDetector = GetComponentInChildren<SubmersionDetector>(true);
            if (lensDroplets == null) lensDroplets = GetComponentInChildren<LensDroplets>(true);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
            EventBus.Subscribe<RitualStarted>(OnRitualStarted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
            EventBus.Unsubscribe<RitualStarted>(OnRitualStarted);
            if (_phase != DipPhase.Idle)
            {
                CancelDip();
            }
        }

        private void Update()
        {
            if (_isPaused)
            {
                return;
            }

            if (_phase == DipPhase.Idle)
            {
                if (Services.TryGet(out IInputRouter input) && input.DipPressed)
                {
                    TryStartDip();
                }

                return;
            }

            UpdateActiveDip(Time.deltaTime);
        }

        /// <summary>
        /// Attempts to start a sacred dip if standing in a <see cref="WaterZone"/> meeting <c>minDipDepth</c>.
        /// </summary>
        /// <returns><c>true</c> if the dip sequence started; otherwise <c>false</c>.</returns>
        public bool TryStartDip()
        {
            if (_phase != DipPhase.Idle || _isPaused)
            {
                return false;
            }

            if (wadingController != null && wadingController.CurrentWaterZone == null)
            {
                wadingController.EvaluateAtPosition(transform.position);
            }

            WaterZone zone = wadingController != null ? wadingController.CurrentWaterZone : null;
            if (zone == null)
            {
                WaterZone.TryFindColumnAt(transform.position, out zone);
            }

            if (zone == null)
            {
                return false;
            }

            float depth = wadingController != null ? wadingController.CurrentDepth : (zone.GetHeight(transform.position) - transform.position.y);
            if (depth < zone.MinDipDepth)
            {
                if (Services.TryGet(out IUIService ui))
                {
                    ui.ShowNotice("prompt.dip_too_shallow");
                }

                return false;
            }

            bool reduceMotion = Services.TryGet(out ISettingsService settings) && settings.ReduceMotion;
            GetPhaseDurations(reduceMotion, out _lowerDuration, out _holdDuration, out _riseDuration);

            _targetWaterY = zone.GetHeight(transform.position);
            _startLocalEyeY = playerController != null ? playerController.CurrentEyeHeight : 1.65f;
            float desiredWorldY = _targetWaterY - DipSubmergeOffset;
            _targetLocalEyeY = Mathf.Clamp(desiredWorldY - transform.position.y, 0.12f, _startLocalEyeY - 0.1f);

            _phase = DipPhase.Lowering;
            _phaseElapsed = 0f;
            _submergedTimeAccum = 0f;

            if (playerController != null)
            {
                playerController.ExternalLocomotionLocked = true;
                playerController.SetCameraHeightOverride(true, _startLocalEyeY, 0f);
            }

            Vector3 surfacePos = new Vector3(transform.position.x, _targetWaterY, transform.position.z);
            SplashVFX splash = splashVfx != null ? splashVfx : SplashVFX.Instance;
            splash?.Play(SplashType.Large, surfacePos);
            RipplePool.Instance?.Spawn(surfacePos, 1.35f, 1.3f);

            if (Services.TryGet(out IAudioService audio))
            {
                audio.PlayOneShot("splash_large", surfacePos);
            }

            if (Services.TryGet(out IHapticsService haptics))
            {
                haptics.PlayPreset(HapticPreset.DipEnter);
            }

            return true;
        }

        /// <summary>
        /// Resets the session completed dip counter (e.g. when starting a new ritual).
        /// </summary>
        public void ResetDipCount()
        {
            _completedDips = 0;
        }

        private void UpdateActiveDip(float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            _phaseElapsed += dt;

            switch (_phase)
            {
                case DipPhase.Lowering:
                {
                    float t = Mathf.Clamp01(_phaseElapsed / Mathf.Max(0.01f, _lowerDuration));
                    float smooth = t * t * (3f - 2f * t);
                    float y = Mathf.Lerp(_startLocalEyeY, _targetLocalEyeY, smooth);
                    float fovDelta = Mathf.Lerp(0f, DipFovDelta, smooth);
                    playerController?.SetCameraHeightOverride(true, y, fovDelta);

                    if (t >= 1f)
                    {
                        _phase = DipPhase.Holding;
                        _phaseElapsed = 0f;
                    }

                    break;
                }

                case DipPhase.Holding:
                {
                    playerController?.SetCameraHeightOverride(true, _targetLocalEyeY, DipFovDelta);
                    if (_phaseElapsed >= _holdDuration)
                    {
                        _phase = DipPhase.Rising;
                        _phaseElapsed = 0f;
                    }

                    break;
                }

                case DipPhase.Rising:
                {
                    float t = Mathf.Clamp01(_phaseElapsed / Mathf.Max(0.01f, _riseDuration));
                    float easeOut = 1f - (1f - t) * (1f - t);
                    float y = Mathf.Lerp(_targetLocalEyeY, _startLocalEyeY, easeOut);
                    float fovDelta = Mathf.Lerp(DipFovDelta, 0f, easeOut);
                    playerController?.SetCameraHeightOverride(true, y, fovDelta);

                    if (t >= 1f)
                    {
                        SyncSubmersionAndAccumulate(dt);
                        CompleteDip();
                        return;
                    }

                    break;
                }
            }

            SyncSubmersionAndAccumulate(dt);
        }

        private void SyncSubmersionAndAccumulate(float dt)
        {
            if (submersionDetector != null && playerController != null && playerController.CameraRoot != null)
            {
                submersionDetector.EvaluateAtPosition(playerController.CameraRoot.position);
            }

            bool isSubmergedNow = submersionDetector != null
                ? submersionDetector.IsSubmerged
                : (playerController != null && playerController.CameraRoot != null && playerController.CameraRoot.position.y < _targetWaterY - 0.02f);

            if (isSubmergedNow)
            {
                _submergedTimeAccum += dt;
            }
        }

        private void CompleteDip()
        {
            _phase = DipPhase.Idle;
            _phaseElapsed = 0f;

            if (playerController != null)
            {
                playerController.ExternalLocomotionLocked = false;
                playerController.SetCameraHeightOverride(false, _startLocalEyeY, 0f);
            }

            Vector3 surfacePos = new Vector3(transform.position.x, _targetWaterY, transform.position.z);
            SplashVFX splash = splashVfx != null ? splashVfx : SplashVFX.Instance;
            splash?.Play(SplashType.Large, surfacePos);
            RipplePool.Instance?.Spawn(surfacePos, 1.45f, 1.35f);

            if (lensDroplets != null)
            {
                lensDroplets.TriggerDroplets(4.0f);
            }

            if (Services.TryGet(out IAudioService audio))
            {
                audio.PlayOneShot("splash_large", surfacePos);
            }

            if (Services.TryGet(out IHapticsService haptics))
            {
                haptics.PlayPreset(HapticPreset.DipExit);
            }

            if (_submergedTimeAccum >= MinValidSubmergeSeconds)
            {
                _completedDips++;
                if (!Services.TryGet(out IDipCounter _))
                {
                    int required = Services.TryGet(out ISettingsService settings) ? settings.DefaultDipCount : 3;
                    EventBus.Publish(new DipCompleted(_completedDips, required));
                }
            }
        }

        private void CancelDip()
        {
            _phase = DipPhase.Idle;
            _phaseElapsed = 0f;
            if (playerController != null)
            {
                playerController.ExternalLocomotionLocked = false;
                playerController.SetCameraHeightOverride(false, _startLocalEyeY, 0f);
            }
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            _isPaused = evt.Paused;
        }

        private void OnRitualStarted(RitualStarted evt)
        {
            ResetDipCount();
        }
    }
}
