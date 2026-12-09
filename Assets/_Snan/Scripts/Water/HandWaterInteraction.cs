#if SNAN_XR && !UNITY_WEBGL
using Snan.Core;
using UnityEngine;

namespace Snan.Water
{
    /// <summary>
    /// Tracks VR hand/controller transforms crossing <see cref="IWaterSurface.GetHeight"/> from
    /// the <see cref="WaterZone"/> static registry, spawning <see cref="RipplePool"/> ripples and
    /// <see cref="SplashVFX"/> (<see cref="SplashType.Small"/>), playing <see cref="HapticPreset.SurfaceBreak"/>
    /// on surface crossing, and driving speed-proportional <see cref="IHapticsService.Continuous"/> while submerged.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class HandWaterInteraction : MonoBehaviour
    {
        private struct HandState
        {
            public Transform transform;
            public HandSide side;
            public bool hasPrevPos;
            public Vector3 prevPos;
            public bool isSubmerged;
            public float lastSpeed;
            public float rippleCooldown;
        }

        [Header("Hand Transforms")]
        [SerializeField] private Transform leftHandTransform;
        [SerializeField] private Transform rightHandTransform;

        [Header("Water & Haptics Tuning")]
        [SerializeField] private float surfaceHysteresisMeters = 0.015f;
        [SerializeField] private float minMoveSpeedForHaptics = 0.08f;
        [SerializeField] private float maxHandSpeedReference = 2.0f;
        [SerializeField] private float maxContinuousAmplitude = 0.35f;
        [SerializeField] private float minAudioSplashSpeed = 0.20f;
        [SerializeField] private float submergedRippleInterval = 0.28f;

        [Header("Optional Explicit VFX References")]
        [SerializeField] private RipplePool ripplePool;
        [SerializeField] private SplashVFX splashVfx;

        private HandState _leftState;
        private HandState _rightState;

        /// <summary><c>true</c> while the left hand is submerged below a water surface.</summary>
        public bool IsLeftSubmerged => _leftState.isSubmerged;

        /// <summary><c>true</c> while the right hand is submerged below a water surface.</summary>
        public bool IsRightSubmerged => _rightState.isSubmerged;

        /// <summary>Most recently computed left hand speed in m/s.</summary>
        public float LastLeftSpeed => _leftState.lastSpeed;

        /// <summary>Most recently computed right hand speed in m/s.</summary>
        public float LastRightSpeed => _rightState.lastSpeed;

        private void Awake()
        {
            SyncHandSlots();
        }

        private void OnEnable()
        {
            SyncHandSlots();
        }

        private void OnDisable()
        {
            StopHandCleanly(ref _leftState);
            StopHandCleanly(ref _rightState);
        }

        /// <summary>
        /// Assigns left and right hand/controller transforms cleanly from rig setup.
        /// </summary>
        public void SetHands(Transform leftHand, Transform rightHand)
        {
            leftHandTransform = leftHand;
            rightHandTransform = rightHand;
            SyncHandSlots();
        }

        private void Update()
        {
            EvaluateHands(Time.deltaTime);
        }

        /// <summary>
        /// Evaluates both hand transforms for surface crossings and underwater speed haptics.
        /// Exposed publicly for deterministic EditMode/PlayMode tests.
        /// </summary>
        public void EvaluateHands(float dt)
        {
            if (_leftState.transform != leftHandTransform)
            {
                _leftState.transform = leftHandTransform;
                _leftState.side = HandSide.Left;
                _leftState.hasPrevPos = false;
            }

            if (_rightState.transform != rightHandTransform)
            {
                _rightState.transform = rightHandTransform;
                _rightState.side = HandSide.Right;
                _rightState.hasPrevPos = false;
            }

            EvaluateHand(ref _leftState, dt);
            EvaluateHand(ref _rightState, dt);
        }

        /// <summary>
        /// Pure calculation of continuous underwater haptic amplitude from hand speed in m/s.
        /// </summary>
        public static float ComputeContinuousAmplitude(
            float handSpeedMetersPerSec,
            float minSpeed = 0.08f,
            float maxSpeedRef = 2.0f,
            float maxAmp = 0.35f)
        {
            if (handSpeedMetersPerSec < minSpeed)
            {
                return 0f;
            }

            float norm = Mathf.Clamp01(handSpeedMetersPerSec / Mathf.Max(0.1f, maxSpeedRef));
            return norm * Mathf.Clamp(maxAmp, 0f, 0.35f);
        }

        private void SyncHandSlots()
        {
            _leftState.transform = leftHandTransform;
            _leftState.side = HandSide.Left;
            _leftState.hasPrevPos = false;
            _leftState.isSubmerged = false;
            _leftState.lastSpeed = 0f;
            _leftState.rippleCooldown = 0f;

            _rightState.transform = rightHandTransform;
            _rightState.side = HandSide.Right;
            _rightState.hasPrevPos = false;
            _rightState.isSubmerged = false;
            _rightState.lastSpeed = 0f;
            _rightState.rippleCooldown = 0f;
        }

        private void EvaluateHand(ref HandState state, float dt)
        {
            if (state.transform == null || !state.transform.gameObject.activeInHierarchy)
            {
                if (state.isSubmerged)
                {
                    StopHandCleanly(ref state);
                }

                state.hasPrevPos = false;
                state.lastSpeed = 0f;
                return;
            }

            Vector3 pos = state.transform.position;
            float speed = 0f;
            if (state.hasPrevPos && dt > 0.0001f)
            {
                speed = (pos - state.prevPos).magnitude / dt;
            }

            state.prevPos = pos;
            state.hasPrevPos = true;
            state.lastSpeed = speed;

            if (state.rippleCooldown > 0f && dt > 0f)
            {
                state.rippleCooldown -= dt;
            }

            if (!WaterZone.TryFindColumnAt(pos, out WaterZone zone))
            {
                if (state.isSubmerged)
                {
                    StopHandCleanly(ref state);
                }

                return;
            }

            IWaterSurface surface = zone;
            float surfaceY = surface.GetHeight(pos);
            bool nextSubmerged = state.isSubmerged;

            if (!state.isSubmerged)
            {
                if (pos.y < surfaceY - surfaceHysteresisMeters && zone.Contains(pos))
                {
                    nextSubmerged = true;
                }
            }
            else
            {
                if (pos.y > surfaceY + surfaceHysteresisMeters)
                {
                    nextSubmerged = false;
                }
            }

            if (nextSubmerged != state.isSubmerged)
            {
                state.isSubmerged = nextSubmerged;
                Vector3 surfacePos = new Vector3(pos.x, surfaceY, pos.z);
                SpawnCrossingVfx(surfacePos, speed);

                if (Services.TryGet(out IHapticsService haptics))
                {
                    haptics.PlayPreset(HapticPreset.SurfaceBreak);
                }

                if (!nextSubmerged)
                {
                    StopContinuousForHand(state.side);
                    return;
                }
            }

            if (state.isSubmerged)
            {
                float continuousAmp = ComputeContinuousAmplitude(
                    speed,
                    minMoveSpeedForHaptics,
                    maxHandSpeedReference,
                    maxContinuousAmplitude);

                if (continuousAmp > 0f && Services.TryGet(out IHapticsService haptics))
                {
                    haptics.Continuous(state.side, continuousAmp);
                }

                if (speed > 0.35f && (surfaceY - pos.y) <= 0.35f && state.rippleCooldown <= 0f)
                {
                    state.rippleCooldown = submergedRippleInterval;
                    RipplePool pool = ripplePool != null ? ripplePool : RipplePool.Instance;
                    pool?.Spawn(new Vector3(pos.x, surfaceY, pos.z), 0.50f, 0.85f);
                }
            }
        }

        private void SpawnCrossingVfx(Vector3 surfacePos, float speed)
        {
            RipplePool pool = ripplePool != null ? ripplePool : RipplePool.Instance;
            pool?.Spawn(surfacePos, 0.60f, 0.95f);

            SplashVFX splash = splashVfx != null ? splashVfx : SplashVFX.Instance;
            splash?.Play(SplashType.Small, surfacePos);

            if (speed >= minAudioSplashSpeed && Services.TryGet(out IAudioService audio))
            {
                audio.PlayOneShot("splash_small", surfacePos);
            }
        }

        private static void StopHandCleanly(ref HandState state)
        {
            bool wasSubmerged = state.isSubmerged;
            state.isSubmerged = false;
            state.hasPrevPos = false;
            state.lastSpeed = 0f;
            state.rippleCooldown = 0f;

            if (wasSubmerged)
            {
                StopContinuousForHand(state.side);
            }
        }

        private static void StopContinuousForHand(HandSide side)
        {
            if (Services.TryGet(out IHapticsService haptics))
            {
                haptics.Continuous(side, 0f);
            }
        }
    }
}
#endif
