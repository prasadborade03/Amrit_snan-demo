#if SNAN_XR && !UNITY_WEBGL
using Snan.Core;
using Snan.Water;
using UnityEngine;

namespace Snan.Player
{
    /// <summary>
    /// Optional accessibility/seated VR dip fallback triggered ONLY when the user explicitly presses
    /// the <c>Dip</c> input (<see cref="IInputRouter.DipPressed"/> or <see cref="TryStartAssistedDip"/>).
    /// Physical 6DoF head-lowering below <see cref="WaterZone"/> automatically drives <see cref="SubmersionDetector"/>
    /// and <c>DipCounter</c> with no button press required.
    /// <para>
    /// Comfort rule: NEVER animates vertical camera motion in VR. Uses:
    /// FadeCanvas fade-out -> instant <c>CameraOffset</c> Y-teleport below surface -> hold &gt;= 0.65 s
    /// -> instant <c>CameraOffset</c> Y-restore -> FadeCanvas fade-in.
    /// </para>
    /// </summary>
    public sealed class AssistedDip : MonoBehaviour
    {
        /// <summary>Phases of the comfort blink-dip state machine.</summary>
        public enum Phase
        {
            Idle = 0,
            FadingOut = 1,
            HoldingSubmerged = 2,
            FadingIn = 3
        }

        /// <summary>Minimum hold duration in seconds required to satisfy the &gt;= 0.6 s dip rule.</summary>
        public const float MinimumHoldSeconds = 0.65f;
        private const float DefaultSubmergeOffsetMeters = 0.28f;

        [SerializeField] private XRRigController rigController;
        [SerializeField] private WadingController wadingController;
        [SerializeField] private SubmersionDetector submersionDetector;
        [SerializeField] private LensDroplets lensDroplets;
        [SerializeField] private float fadeOutDuration = 0.16f;
        [SerializeField] private float holdDuration = 0.75f;
        [SerializeField] private float fadeInDuration = 0.22f;
        [SerializeField] private Color fadeTint = new Color(0.03f, 0.10f, 0.13f, 1f);

        private Phase _phase = Phase.Idle;
        private float _phaseElapsed;
        private float _savedCameraOffsetY;
        private float _submergedCameraOffsetY;
        private float _targetWaterY;
        private bool _isPaused;

        /// <summary><c>true</c> while an assisted VR blink-dip is running.</summary>
        public bool IsDipping => _phase != Phase.Idle;

        /// <summary>Current phase of the assisted blink-dip state machine.</summary>
        public Phase CurrentPhase => _phase;

        /// <summary>Configured hold duration in seconds (always clamped &gt;= 0.65 s).</summary>
        public float HoldDurationSeconds => Mathf.Max(MinimumHoldSeconds, holdDuration);

        private void Awake()
        {
            if (rigController == null) rigController = GetComponent<XRRigController>();
            if (wadingController == null) wadingController = GetComponent<WadingController>();
            if (submersionDetector == null) submersionDetector = GetComponentInChildren<SubmersionDetector>(true);
            if (lensDroplets == null) lensDroplets = GetComponentInChildren<LensDroplets>(true);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
            if (_phase != Phase.Idle)
            {
                CancelAssistedDip();
            }
        }

        /// <summary>
        /// Assigns dependencies cleanly from editor setup or tests.
        /// </summary>
        public void Configure(
            XRRigController rig,
            WadingController wading,
            SubmersionDetector submersion,
            LensDroplets droplets = null)
        {
            rigController = rig;
            wadingController = wading;
            submersionDetector = submersion;
            lensDroplets = droplets;
        }

        private void Update()
        {
            if (_isPaused)
            {
                return;
            }

            if (_phase == Phase.Idle)
            {
                if (Services.TryGet(out IInputRouter input) && input.DipPressed)
                {
                    TryStartAssistedDip();
                }

                return;
            }

            Step(Time.unscaledDeltaTime);
        }

        /// <summary>
        /// Attempts to start the optional VR blink-dip if standing inside a <see cref="WaterZone"/> meeting <c>MinDipDepth</c>.
        /// </summary>
        public bool TryStartAssistedDip()
        {
            if (_phase != Phase.Idle || _isPaused)
            {
                return false;
            }

            Vector3 samplePos = ResolveHorizontalSamplePosition();
            if (wadingController != null && wadingController.CurrentWaterZone == null)
            {
                wadingController.EvaluateAtPosition(samplePos);
            }

            WaterZone zone = wadingController != null ? wadingController.CurrentWaterZone : null;
            if (zone == null)
            {
                WaterZone.TryFindColumnAt(samplePos, out zone);
            }

            if (zone == null)
            {
                return false;
            }

            float depth = wadingController != null
                ? wadingController.CurrentDepth
                : (zone.GetHeight(samplePos) - samplePos.y);
            if (depth < zone.MinDipDepth)
            {
                if (Services.TryGet(out IUIService ui))
                {
                    ui.ShowNotice("prompt.dip_too_shallow");
                }

                return false;
            }

            _targetWaterY = zone.GetHeight(samplePos);
            Transform camOffset = rigController != null ? rigController.CameraOffsetTransform : null;
            Camera xrCam = rigController != null ? rigController.XRCamera : null;
            _savedCameraOffsetY = camOffset != null ? camOffset.localPosition.y : 0f;

            float currentHeadWorldY = xrCam != null ? xrCam.transform.position.y : (transform.position.y + 1.55f);
            float desiredHeadWorldY = _targetWaterY - DefaultSubmergeOffsetMeters;
            float deltaY = desiredHeadWorldY - currentHeadWorldY;
            _submergedCameraOffsetY = _savedCameraOffsetY + deltaY;

            _phase = Phase.FadingOut;
            _phaseElapsed = 0f;

            if (rigController != null)
            {
                rigController.ExternalLocomotionLocked = true;
            }

            RequestScreenFade(1f, Mathf.Max(0.01f, fadeOutDuration));

            Vector3 surfacePos = new Vector3(samplePos.x, _targetWaterY, samplePos.z);
            SplashVFX.Instance?.Play(SplashType.Large, surfacePos);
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
        /// Advances the blink-dip state machine by <paramref name="dt"/> seconds (callable from Update or tests).
        /// </summary>
        public void Step(float dt)
        {
            if (_phase == Phase.Idle || _isPaused || dt <= 0f)
            {
                return;
            }

            _phaseElapsed += dt;

            switch (_phase)
            {
                case Phase.FadingOut:
                {
                    if (_phaseElapsed >= Mathf.Max(0.01f, fadeOutDuration))
                    {
                        EnterSubmergedHoldInstant();
                    }

                    break;
                }

                case Phase.HoldingSubmerged:
                {
                    if (_phaseElapsed >= HoldDurationSeconds)
                    {
                        RestoreFromSubmergedInstant();
                    }

                    break;
                }

                case Phase.FadingIn:
                {
                    if (_phaseElapsed >= Mathf.Max(0.01f, fadeInDuration))
                    {
                        FinishAssistedDip();
                    }

                    break;
                }
            }
        }

        private void EnterSubmergedHoldInstant()
        {
            _phase = Phase.HoldingSubmerged;
            _phaseElapsed = 0f;

            // Instant Y-teleport on CameraOffset while screen is faded out (never animate vertical VR camera motion).
            rigController?.SetCameraOffsetYOverride(true, _submergedCameraOffsetY);
            EvaluateSubmersionAtCamera();
        }

        private void RestoreFromSubmergedInstant()
        {
            _phase = Phase.FadingIn;
            _phaseElapsed = 0f;

            // Instant Y-restore before fading back in.
            rigController?.SetCameraOffsetYOverride(false, _savedCameraOffsetY);
            EvaluateSubmersionAtCamera();

            Vector3 samplePos = ResolveHorizontalSamplePosition();
            Vector3 surfacePos = new Vector3(samplePos.x, _targetWaterY, samplePos.z);
            SplashVFX.Instance?.Play(SplashType.Large, surfacePos);
            RipplePool.Instance?.Spawn(surfacePos, 1.45f, 1.35f);
            lensDroplets?.TriggerDroplets(4.0f);

            if (Services.TryGet(out IAudioService audio))
            {
                audio.PlayOneShot("splash_large", surfacePos);
            }

            if (Services.TryGet(out IHapticsService haptics))
            {
                haptics.PlayPreset(HapticPreset.DipExit);
            }

            RequestScreenFade(0f, Mathf.Max(0.01f, fadeInDuration));
        }

        private void FinishAssistedDip()
        {
            _phase = Phase.Idle;
            _phaseElapsed = 0f;
            if (rigController != null)
            {
                rigController.ExternalLocomotionLocked = false;
            }
        }

        private void CancelAssistedDip()
        {
            _phase = Phase.Idle;
            _phaseElapsed = 0f;
            if (rigController != null)
            {
                rigController.SetCameraOffsetYOverride(false, _savedCameraOffsetY);
                rigController.ExternalLocomotionLocked = false;
            }

            EvaluateSubmersionAtCamera();
            RequestScreenFade(0f, 0.05f);
        }

        private void EvaluateSubmersionAtCamera()
        {
            if (submersionDetector == null)
            {
                return;
            }

            Transform camTf = rigController != null && rigController.XRCamera != null
                ? rigController.XRCamera.transform
                : submersionDetector.transform;
            submersionDetector.EvaluateAtPosition(camTf.position);
        }

        private Vector3 ResolveHorizontalSamplePosition()
        {
            if (rigController != null && rigController.XRCamera != null)
            {
                Vector3 camPos = rigController.XRCamera.transform.position;
                return new Vector3(camPos.x, transform.position.y, camPos.z);
            }

            return transform.position;
        }

        private void RequestScreenFade(float targetAlpha, float duration)
        {
            EventBus.Publish(new ScreenFadeRequested(targetAlpha, duration, fadeTint));
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            _isPaused = evt.Paused;
        }
    }
}
#endif
