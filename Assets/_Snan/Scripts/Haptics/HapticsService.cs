using Snan.Core;
using UnityEngine;
using UnityEngine.InputSystem;
#if SNAN_XR && !UNITY_WEBGL
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
#endif

namespace Snan.Haptics
{
    /// <summary>
    /// Platform-safe haptics service routing impulses to XR controllers (XRI 3.x <see cref="HapticImpulsePlayer"/>)
    /// and dual-motor rumble to <see cref="Gamepad.current"/>, scaled by <see cref="ISettingsService.HapticsIntensity"/>.
    /// Safe no-op when unsupported (e.g., WebGL keyboard/mouse). Zero Update allocations.
    /// </summary>
    [DefaultExecutionOrder(-340)]
    public sealed class HapticsService : MonoBehaviour, IHapticsService, IBootstrapModule
    {
        [Header("XR Controllers (Optional / Phase 9)")]
#if SNAN_XR && !UNITY_WEBGL
        [SerializeField] private HapticImpulsePlayer leftController;
        [SerializeField] private HapticImpulsePlayer rightController;
#endif
        [SerializeField] private float continuousThrottleSeconds = 0.05f;

        private bool _initialized;
        private float _rumbleRemaining;
        private float _lastLeftContinuousTime = float.NegativeInfinity;
        private float _lastRightContinuousTime = float.NegativeInfinity;

        /// <inheritdoc />
        public int InitOrder => 28;

        /// <summary>Gets the most recently triggered preset (useful for verification probes and tests).</summary>
        public HapticPreset? LastPreset { get; private set; }

        /// <summary>Gets the most recent scaled impulse amplitude.</summary>
        public float LastScaledAmplitude { get; private set; }

        private void Awake()
        {
            if (GameBootstrap.Instance != null && !ReferenceEquals(GameBootstrap.Instance.gameObject, gameObject) &&
                Services.TryGet(out IHapticsService existing) && !ReferenceEquals(existing, this))
            {
                return;
            }

            Initialize();
        }

        private void OnDisable()
        {
            StopGamepadRumble();
        }

        private void OnDestroy()
        {
            StopGamepadRumble();
            if (Services.TryGet(out IHapticsService registered) && ReferenceEquals(registered, this))
            {
                Services.Unregister<IHapticsService>();
            }
        }

        /// <inheritdoc />
        public void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            Services.Register<IHapticsService>(this);
        }

#if SNAN_XR && !UNITY_WEBGL
        /// <summary>
        /// Assigns XR <see cref="HapticImpulsePlayer"/> references (used by Phase 9 <c>XRRigController</c>).
        /// </summary>
        /// <param name="left">Left controller haptic player.</param>
        /// <param name="right">Right controller haptic player.</param>
        public void SetControllers(HapticImpulsePlayer left, HapticImpulsePlayer right)
        {
            leftController = left;
            rightController = right;
        }
#endif

        private void Update()
        {
            if (_rumbleRemaining > 0f)
            {
                _rumbleRemaining -= Time.unscaledDeltaTime;
                if (_rumbleRemaining <= 0f)
                {
                    _rumbleRemaining = 0f;
                    StopGamepadRumble();
                }
            }
        }

        /// <inheritdoc />
        public void SendImpulse(bool leftHand, bool rightHand, float amplitude, float duration)
        {
            float scaled = ScaleBySettings(amplitude);
            LastScaledAmplitude = scaled;
            if (scaled <= 0.001f || duration <= 0f)
            {
                return;
            }

#if SNAN_XR && !UNITY_WEBGL
            if (leftHand && leftController != null && leftController.isActiveAndEnabled)
            {
                leftController.SendHapticImpulse(scaled, duration);
            }

            if (rightHand && rightController != null && rightController.isActiveAndEnabled)
            {
                rightController.SendHapticImpulse(scaled, duration);
            }
#else
            _ = leftHand;
            _ = rightHand;
#endif
        }

        /// <inheritdoc />
        public void SendGamepadRumble(float lowFrequency, float highFrequency, float duration)
        {
            if (!IsGamepadRumbleAllowed())
            {
                return;
            }

            float intensity = GetIntensity();
            float low = Mathf.Clamp01(lowFrequency) * intensity;
            float high = Mathf.Clamp01(highFrequency) * intensity;
            LastScaledAmplitude = Mathf.Max(low, high);

            if (LastScaledAmplitude <= 0.001f || duration <= 0f)
            {
                return;
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                pad.SetMotorSpeeds(low, high);
                _rumbleRemaining = duration;
            }
        }

        /// <inheritdoc />
        public void Impulse(HandSide hand, float amplitude, float duration)
        {
            bool left = hand == HandSide.Left || hand == HandSide.Both;
            bool right = hand == HandSide.Right || hand == HandSide.Both;
            SendImpulse(left, right, amplitude, duration);
        }

        /// <inheritdoc />
        public void Continuous(HandSide hand, float amplitude)
        {
            float clamped = Mathf.Clamp(amplitude, 0f, 0.35f);
            if (clamped <= 0.001f)
            {
                return;
            }

            float now = Time.unscaledTime;
            float duration = continuousThrottleSeconds * 1.1f;

            if (hand == HandSide.Left || hand == HandSide.Both)
            {
                if (now - _lastLeftContinuousTime >= continuousThrottleSeconds)
                {
                    _lastLeftContinuousTime = now;
                    Impulse(HandSide.Left, clamped, duration);
                }
            }

            if (hand == HandSide.Right || hand == HandSide.Both)
            {
                if (now - _lastRightContinuousTime >= continuousThrottleSeconds)
                {
                    _lastRightContinuousTime = now;
                    Impulse(HandSide.Right, clamped, duration);
                }
            }
        }

        /// <inheritdoc />
        public void PlayPreset(HapticPreset preset)
        {
            LastPreset = preset;

            switch (preset)
            {
                case HapticPreset.SurfaceBreak:
                    Impulse(HandSide.Both, 0.6f, 0.08f);
                    SendGamepadRumble(0.15f, 0.45f, 0.08f);
                    break;

                case HapticPreset.Wade:
                    Impulse(HandSide.Both, 0.18f, 0.05f);
                    SendGamepadRumble(0.22f, 0.08f, 0.06f);
                    break;

                case HapticPreset.DipEnter:
                    Impulse(HandSide.Both, 0.8f, 0.15f);
                    SendGamepadRumble(0.8f, 0.45f, 0.16f);
                    break;

                case HapticPreset.DipExit:
                    Impulse(HandSide.Both, 0.5f, 0.10f);
                    SendGamepadRumble(0.45f, 0.35f, 0.11f);
                    break;

                case HapticPreset.Conch:
                    Impulse(HandSide.Both, 0.35f, 0.8f);
                    SendGamepadRumble(0.25f, 0.15f, 0.6f);
                    break;
            }
        }

        private float GetIntensity()
        {
            return Services.TryGet(out ISettingsService settings)
                ? Mathf.Clamp01(settings.HapticsIntensity)
                : 0.7f;
        }

        private float ScaleBySettings(float amplitude)
        {
            return Mathf.Clamp01(amplitude) * GetIntensity();
        }

        private static bool IsGamepadRumbleAllowed()
        {
            return !Services.TryGet(out ISettingsService settings) || settings.GamepadRumble;
        }

        private static void StopGamepadRumble()
        {
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                pad.SetMotorSpeeds(0f, 0f);
            }
        }
    }
}
