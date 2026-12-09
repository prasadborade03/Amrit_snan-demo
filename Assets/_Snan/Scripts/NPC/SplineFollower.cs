using System;
using Snan.Core;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace Snan.NPC
{
    /// <summary>
    /// Traversal mode for <see cref="SplineFollower"/> along a <see cref="SplineContainer"/>.
    /// </summary>
    public enum SplineLoopMode
    {
        /// <summary>Wraps continuously from end back to start.</summary>
        Loop = 0,
        /// <summary>Reverses direction smoothly at both ends of the spline.</summary>
        PingPong = 1,
        /// <summary>Traverses once from initial offset to the end and stops.</summary>
        Once = 2
    }

    /// <summary>
    /// Moves a Transform along a <see cref="SplineContainer"/> with configurable speed, loop mode,
    /// easing, normalized start offset, and tangent rotation alignment with zero heap allocations in <c>Update</c>.
    /// </summary>
    public sealed class SplineFollower : MonoBehaviour
    {
        [Header("Spline & Motion")]
        [SerializeField] private SplineContainer splineContainer;
        [SerializeField, Min(0)] private int splineIndex;
        [SerializeField, Min(0f)] private float speed = 1.2f;
        [SerializeField] private SplineLoopMode loopMode = SplineLoopMode.Loop;
        [SerializeField] private bool easeInOut;
        [SerializeField] private AnimationCurve easingCurve;
        [SerializeField] private bool alignRotation = true;
        [SerializeField] private bool keepUpright = true;
        [SerializeField, Range(0f, 1f)] private float initialOffset01;
        [SerializeField] private bool playOnStart = true;
        [SerializeField] private bool manualUpdate;

        private float _normalizedProgress;
        private int _direction = 1;
        private float _cachedLength = -1f;
        private bool _isPlaying;
        private bool _hasCompleted;
        private bool _isPaused;
        private bool _initialized;

        /// <summary>Raised when <see cref="SplineLoopMode.Once"/> reaches the end of the spline.</summary>
        public event Action Completed;

        /// <summary>Gets or sets the target <see cref="SplineContainer"/>.</summary>
        public SplineContainer Container
        {
            get => splineContainer;
            set
            {
                splineContainer = value;
                _cachedLength = -1f;
            }
        }

        /// <summary>Gets or sets traversal speed in meters per second.</summary>
        public float Speed
        {
            get => speed;
            set => speed = Mathf.Max(0f, value);
        }

        /// <summary>Gets or sets the spline loop mode.</summary>
        public SplineLoopMode LoopMode
        {
            get => loopMode;
            set => loopMode = value;
        }

        /// <summary>Gets or sets whether smooth ease-in-out is applied to normalized progress.</summary>
        public bool EaseInOut
        {
            get => easeInOut;
            set => easeInOut = value;
        }

        /// <summary>Gets or sets an optional custom easing curve evaluated over [0, 1].</summary>
        public AnimationCurve EasingCurve
        {
            get => easingCurve;
            set => easingCurve = value;
        }

        /// <summary>Gets or sets whether forward rotation aligns to the spline tangent.</summary>
        public bool AlignRotation
        {
            get => alignRotation;
            set => alignRotation = value;
        }

        /// <summary>Gets or sets whether aligned rotation stays upright around world Y.</summary>
        public bool KeepUpright
        {
            get => keepUpright;
            set => keepUpright = value;
        }

        /// <summary>Gets or sets the initial normalized progress offset in [0, 1].</summary>
        public float InitialOffset01
        {
            get => initialOffset01;
            set
            {
                initialOffset01 = Mathf.Clamp01(value);
                if (!_isPlaying && !_hasCompleted)
                {
                    _normalizedProgress = initialOffset01;
                }
            }
        }

        /// <summary>Gets or sets whether an external director steps this follower instead of <c>Update</c>.</summary>
        public bool ManualUpdate
        {
            get => manualUpdate;
            set => manualUpdate = value;
        }

        /// <summary>Gets the current linear normalized progress along the spline in [0, 1].</summary>
        public float NormalizedProgress => _normalizedProgress;

        /// <summary>Gets the eased normalized progress currently evaluated on the spline in [0, 1].</summary>
        public float EvaluatedProgress => EvaluateEasing(_normalizedProgress);

        /// <summary>Gets the current traversal direction (+1 forward, -1 reverse during PingPong).</summary>
        public int Direction => _direction;

        /// <summary>Gets whether the follower is actively advancing.</summary>
        public bool IsPlaying => _isPlaying;

        /// <summary>Gets whether the follower is currently moving along a valid spline.</summary>
        public bool IsMoving => _isPlaying && !_isPaused && speed > 0f && HasValidSpline();

        /// <summary>Gets whether a <see cref="SplineLoopMode.Once"/> traversal has completed.</summary>
        public bool HasCompleted => _hasCompleted;

        /// <summary>Gets the cached world-space length of the active spline in meters.</summary>
        public float SplineLength => EnsureCachedLength();

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            _isPaused = Services.TryGet(out ExperienceStateMachine sm) && sm.IsPaused;
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
        }

        private void Start()
        {
            EnsureInitialized();
            if (!manualUpdate && playOnStart && !_hasCompleted && HasValidSpline())
            {
                _isPlaying = true;
                ApplyPose();
            }
        }

        private void Update()
        {
            if (manualUpdate)
            {
                return;
            }

            Step(Time.deltaTime);
        }

        /// <summary>
        /// Programmatically configures all follower parameters and resets progress to <paramref name="offset01"/>.
        /// </summary>
        public void Configure(
            SplineContainer container,
            float moveSpeed = 1.2f,
            SplineLoopMode mode = SplineLoopMode.Loop,
            float offset01 = 0f,
            bool align = true,
            bool ease = false,
            bool autoPlay = true,
            bool upright = true,
            int targetSplineIndex = 0,
            bool manualStepOnly = false)
        {
            splineContainer = container;
            splineIndex = Mathf.Max(0, targetSplineIndex);
            speed = Mathf.Max(0f, moveSpeed);
            loopMode = mode;
            initialOffset01 = Mathf.Clamp01(offset01);
            alignRotation = align;
            easeInOut = ease;
            playOnStart = autoPlay;
            keepUpright = upright;
            manualUpdate = manualStepOnly;

            _cachedLength = -1f;
            _initialized = true;
            ResetProgress(initialOffset01);
            _isPlaying = autoPlay && HasValidSpline();
        }

        /// <summary>
        /// Resets traversal progress to <paramref name="offset01"/> (or <see cref="InitialOffset01"/> if negative)
        /// and immediately updates the Transform pose.
        /// </summary>
        public void ResetProgress(float offset01 = -1f)
        {
            _normalizedProgress = offset01 >= 0f ? Mathf.Clamp01(offset01) : Mathf.Clamp01(initialOffset01);
            _direction = 1;
            _hasCompleted = false;
            RefreshSplineLength();
            ApplyPose();
        }

        /// <summary>
        /// Starts or resumes spline traversal.
        /// </summary>
        public void Play()
        {
            EnsureInitialized();
            if (!HasValidSpline())
            {
                _isPlaying = false;
                return;
            }

            if (_hasCompleted && loopMode == SplineLoopMode.Once)
            {
                ResetProgress(initialOffset01);
            }

            _isPlaying = true;
            ApplyPose();
        }

        /// <summary>
        /// Pauses or stops spline traversal without resetting progress.
        /// </summary>
        public void Stop()
        {
            _isPlaying = false;
        }

        /// <summary>
        /// Sets the external pause state (e.g., when an <see cref="AmbientBather"/> pauses to pray or dip).
        /// </summary>
        public void SetPaused(bool paused)
        {
            _isPaused = paused;
        }

        /// <summary>
        /// Recomputes and caches the world-space spline length.
        /// </summary>
        public void RefreshSplineLength()
        {
            if (HasValidSpline())
            {
                _cachedLength = Mathf.Max(0.001f, splineContainer.CalculateLength(splineIndex));
            }
            else
            {
                _cachedLength = -1f;
            }
        }

        /// <summary>
        /// Advances spline traversal by <paramref name="deltaTime"/> seconds (zero heap allocations).
        /// </summary>
        public void Step(float deltaTime)
        {
            if (!_isPlaying || _isPaused || deltaTime <= 0f || !HasValidSpline())
            {
                return;
            }

            float length = EnsureCachedLength();
            if (length <= 0.0001f || speed <= 0f)
            {
                return;
            }

            float deltaProgress = (speed * deltaTime) / length;

            switch (loopMode)
            {
                case SplineLoopMode.Loop:
                    _normalizedProgress = Mathf.Repeat(_normalizedProgress + deltaProgress, 1f);
                    ApplyPose();
                    break;

                case SplineLoopMode.PingPong:
                    _normalizedProgress += _direction * deltaProgress;
                    for (int bounce = 0; bounce < 4; bounce++)
                    {
                        if (_normalizedProgress > 1f)
                        {
                            _normalizedProgress = 2f - _normalizedProgress;
                            _direction = -1;
                        }
                        else if (_normalizedProgress < 0f)
                        {
                            _normalizedProgress = -_normalizedProgress;
                            _direction = 1;
                        }
                        else
                        {
                            break;
                        }
                    }

                    _normalizedProgress = Mathf.Clamp01(_normalizedProgress);
                    ApplyPose();
                    break;

                case SplineLoopMode.Once:
                    _normalizedProgress += deltaProgress;
                    if (_normalizedProgress >= 1f)
                    {
                        _normalizedProgress = 1f;
                        _isPlaying = false;
                        _hasCompleted = true;
                        ApplyPose();
                        Completed?.Invoke();
                    }
                    else
                    {
                        ApplyPose();
                    }
                    break;
            }
        }

        /// <summary>
        /// Samples the spline at the current eased progress and updates position and optional rotation.
        /// </summary>
        public void ApplyPose()
        {
            if (!HasValidSpline())
            {
                return;
            }

            float t = EvaluateEasing(_normalizedProgress);
            if (!splineContainer.Evaluate(splineIndex, t, out float3 pos, out float3 tangent, out float3 up))
            {
                return;
            }

            transform.position = new Vector3(pos.x, pos.y, pos.z);

            if (alignRotation)
            {
                Vector3 fwd = new Vector3(tangent.x, tangent.y, tangent.z);
                if (fwd.sqrMagnitude <= 0.00001f)
                {
                    // Fallback finite-difference tangent for linear / zero-tangent knots at t=0 or t=1
                    float tA = Mathf.Clamp01(t - 0.01f);
                    float tB = Mathf.Clamp01(t + 0.01f);
                    if (tB > tA)
                    {
                        float3 pA = splineContainer.EvaluatePosition(splineIndex, tA);
                        float3 pB = splineContainer.EvaluatePosition(splineIndex, tB);
                        float3 diff = pB - pA;
                        fwd = new Vector3(diff.x, diff.y, diff.z);
                    }
                }

                if (loopMode == SplineLoopMode.PingPong && _direction < 0)
                {
                    fwd = -fwd;
                }

                if (keepUpright)
                {
                    fwd.y = 0f;
                }

                if (fwd.sqrMagnitude > 0.00001f)
                {
                    Vector3 upVec = keepUpright ? Vector3.up : new Vector3(up.x, up.y, up.z);
                    if (upVec.sqrMagnitude < 0.00001f)
                    {
                        upVec = Vector3.up;
                    }

                    transform.rotation = Quaternion.LookRotation(fwd.normalized, upVec.normalized);
                }
            }
        }

        private float EvaluateEasing(float linearT)
        {
            float clamped = Mathf.Clamp01(linearT);
            if (easingCurve != null && easingCurve.length >= 2)
            {
                return Mathf.Clamp01(easingCurve.Evaluate(clamped));
            }

            if (easeInOut)
            {
                return clamped * clamped * (3f - 2f * clamped);
            }

            return clamped;
        }

        private float EnsureCachedLength()
        {
            if (_cachedLength <= 0f)
            {
                RefreshSplineLength();
            }

            return _cachedLength;
        }

        private bool HasValidSpline()
        {
            return splineContainer != null &&
                   splineContainer.Splines != null &&
                   splineIndex >= 0 &&
                   splineIndex < splineContainer.Splines.Count &&
                   splineContainer.Splines[splineIndex] != null &&
                   splineContainer.Splines[splineIndex].Count >= 2;
        }

        private void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _normalizedProgress = Mathf.Clamp01(initialOffset01);
            _direction = 1;
            _hasCompleted = false;
            RefreshSplineLength();
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            _isPaused = evt.Paused;
        }
    }
}
