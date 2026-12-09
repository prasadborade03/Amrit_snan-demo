using Snan.Audio;
using Snan.Core;
using Snan.Water;
using UnityEngine;

namespace Snan.Player
{
    /// <summary>
    /// Samples ground elevation beneath the player, computes water wading depth against <see cref="WaterZone"/>,
    /// applies speed slowdown (1.0 -> 0.55 over 0..1 m) to <see cref="FlatPlayerController"/>,
    /// spawns foot ripples every 0.4 m via <see cref="RipplePool"/>, and updates <see cref="FootstepSurfaces"/>.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class WadingController : MonoBehaviour
    {
        private const float RippleStrideMeters = 0.4f;
        private const float EnterWadeDepth = 0.05f;
        private const float ExitWadeDepth = 0.03f;
        private const float ShorelineWetMargin = 0.15f;

        [SerializeField] private FlatPlayerController playerController;
#if SNAN_XR && !UNITY_WEBGL
        [SerializeField] private XRRigController xrRigController;
#endif
        [SerializeField] private Transform horizontalSampleTransform;
        [SerializeField] private FootstepSurfaces footstepSurfaces;
        [SerializeField] private RipplePool ripplePool;
        [SerializeField] private SplashVFX splashVfx;
        [SerializeField] private float groundRayStartOffset = 0.6f;
        [SerializeField] private float groundRayMaxDistance = 2.5f;

        private int _groundLayerMask;
        private Vector3 _lastRipplePos;
        private float _distanceSinceRipple;
        private bool _hasLastPos;

        /// <summary>Current water depth above ground beneath the player in meters.</summary>
        public float CurrentDepth { get; private set; }

        /// <summary><c>true</c> when wading in water deeper than the enter hysteresis margin.</summary>
        public bool IsWading { get; private set; }

        /// <summary>Most recently sampled ground Y elevation.</summary>
        public float GroundY { get; private set; }

        /// <summary>Active <see cref="WaterZone"/> beneath the player, if any.</summary>
        public WaterZone CurrentWaterZone { get; private set; }

        /// <summary><c>true</c> when inside a <see cref="WaterZone"/> deep enough to initiate a dip.</summary>
        public bool CanDip => CurrentWaterZone != null && CurrentDepth >= CurrentWaterZone.MinDipDepth;

        private void Awake()
        {
            if (playerController == null) playerController = GetComponent<FlatPlayerController>();
#if SNAN_XR && !UNITY_WEBGL
            if (xrRigController == null) xrRigController = GetComponent<XRRigController>();
#endif
            if (footstepSurfaces == null) footstepSurfaces = GetComponent<FootstepSurfaces>();

            int groundIdx = LayerMask.NameToLayer("Ground");
            _groundLayerMask = groundIdx >= 0 ? (1 << groundIdx) : ~0;
        }

        /// <summary>
        /// Assigns an optional horizontal sample transform (e.g. XR head camera in roomscale VR).
        /// </summary>
        public void SetHorizontalSampleTransform(Transform sampleTransform)
        {
            horizontalSampleTransform = sampleTransform;
        }

        private void Update()
        {
            Vector3 samplePos = transform.position;
            if (horizontalSampleTransform != null)
            {
                Vector3 hPos = horizontalSampleTransform.position;
                samplePos = new Vector3(hPos.x, samplePos.y, hPos.z);
            }

            EvaluateAtPosition(samplePos);
        }

        /// <summary>
        /// Evaluates wading depth, speed multiplier, ripples, and surface audio at <paramref name="worldPos"/>.
        /// Exposed publicly for deterministic PlayMode/EditMode probes.
        /// </summary>
        /// <param name="worldPos">Player root world position.</param>
        public void EvaluateAtPosition(Vector3 worldPos)
        {
            float groundY = SampleGroundY(worldPos);
            GroundY = groundY;

            if (!WaterZone.TryFindColumnAt(worldPos, out WaterZone zone))
            {
                CurrentWaterZone = null;
                CurrentDepth = 0f;
                SetWadingState(false, worldPos, groundY);
                ApplySpeedMultiplier(0f);
                footstepSurfaces?.SetSurfaceState(0f, nearWater: false);
                return;
            }

            CurrentWaterZone = zone;
            float waterY = zone.GetHeight(worldPos);
            float rawDepth = waterY - groundY;
            float depth = rawDepth > 0f ? rawDepth : 0f;
            CurrentDepth = depth;

            bool nearWater = rawDepth >= -ShorelineWetMargin;
            if (!IsWading && depth >= EnterWadeDepth)
            {
                SetWadingState(true, worldPos, waterY);
            }
            else if (IsWading && depth <= ExitWadeDepth)
            {
                SetWadingState(false, worldPos, waterY);
            }

            ApplySpeedMultiplier(depth);
            footstepSurfaces?.SetSurfaceState(depth, nearWater);

            UpdateFootRipples(worldPos, waterY);
        }

        /// <summary>
        /// Computes the speed multiplier for a given depth in meters (1.0 at 0 m down to 0.55 at 1.0+ m).
        /// </summary>
        /// <param name="depthMeters">Water depth in meters.</param>
        /// <returns>Speed multiplier in [0.55, 1.0].</returns>
        public static float ComputeSpeedMultiplier(float depthMeters)
        {
            return Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(depthMeters / 1.0f));
        }

        private void ApplySpeedMultiplier(float depth)
        {
            float mult = ComputeSpeedMultiplier(depth);
            if (playerController != null)
            {
                playerController.ExternalSpeedMultiplier = mult;
            }
#if SNAN_XR && !UNITY_WEBGL
            if (xrRigController != null)
            {
                xrRigController.ExternalSpeedMultiplier = mult;
            }
#endif
        }

        private void SetWadingState(bool wading, Vector3 worldPos, float waterY)
        {
            if (IsWading == wading)
            {
                return;
            }

            IsWading = wading;
            _lastRipplePos = worldPos;
            _distanceSinceRipple = 0f;
            _hasLastPos = true;

            if (wading)
            {
                Vector3 surfacePos = new Vector3(worldPos.x, waterY, worldPos.z);
                RipplePool pool = ripplePool != null ? ripplePool : RipplePool.Instance;
                pool?.Spawn(surfacePos, 0.9f, 1.1f);
                SplashVFX splash = splashVfx != null ? splashVfx : SplashVFX.Instance;
                splash?.Play(SplashType.Small, surfacePos);
            }
        }

        private void UpdateFootRipples(Vector3 worldPos, float waterY)
        {
            if (!IsWading)
            {
                _lastRipplePos = worldPos;
                _hasLastPos = true;
                return;
            }

            if (!_hasLastPos)
            {
                _lastRipplePos = worldPos;
                _hasLastPos = true;
                return;
            }

            float dx = worldPos.x - _lastRipplePos.x;
            float dz = worldPos.z - _lastRipplePos.z;
            float step = Mathf.Sqrt(dx * dx + dz * dz);
            _lastRipplePos = worldPos;

            if (step < 0.0005f || step > 3.0f)
            {
                return;
            }

            _distanceSinceRipple += step;
            if (_distanceSinceRipple >= RippleStrideMeters)
            {
                _distanceSinceRipple -= RippleStrideMeters;
                RipplePool pool = ripplePool != null ? ripplePool : RipplePool.Instance;
                pool?.Spawn(new Vector3(worldPos.x, waterY, worldPos.z), 0.75f, 1.05f);
            }
        }

        private float SampleGroundY(Vector3 worldPos)
        {
            Vector3 origin = new Vector3(worldPos.x, worldPos.y + groundRayStartOffset, worldPos.z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundRayMaxDistance, _groundLayerMask, QueryTriggerInteraction.Ignore))
            {
                return hit.point.y;
            }

            return worldPos.y;
        }
    }
}
