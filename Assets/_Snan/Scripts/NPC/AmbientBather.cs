using System;
using Snan.Core;
using UnityEngine;

namespace Snan.NPC
{
    /// <summary>
    /// Finite-state machine states for <see cref="AmbientBather"/>.
    /// </summary>
    public enum BatherState
    {
        /// <summary>Standing or walking gently before prayer.</summary>
        Idle = 0,
        /// <summary>Bowing / praying respectfully toward the sacred river.</summary>
        Pray = 1,
        /// <summary>Performing a gentle sacred dip motion.</summary>
        Dip = 2
    }

    /// <summary>
    /// Ambient pilgrim bather driving an <c>Idle -&gt; Pray -&gt; Dip -&gt; Idle</c> finite-state machine
    /// with optional <see cref="Animator"/> parameters (<c>Speed</c>, <c>IsPraying</c>, <c>IsDipping</c>),
    /// procedural capsule transform fallback when no <see cref="Animator"/> controller is assigned,
    /// and optional waiting for <see cref="ProcessionConchTriggered"/> before bathing.
    /// Zero heap allocations in <c>Update</c>.
    /// </summary>
    public sealed class AmbientBather : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsPrayingHash = Animator.StringToHash("IsPraying");
        private static readonly int IsDippingHash = Animator.StringToHash("IsDipping");

        [Header("Optional Components")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private SplineFollower splineFollower;

        [Header("FSM Durations (Seconds)")]
        [SerializeField, Min(0.1f)] private float idleDuration = 3.0f;
        [SerializeField, Min(0.1f)] private float prayDuration = 2.5f;
        [SerializeField, Min(0.1f)] private float dipDuration = 2.0f;
        [SerializeField] private BatherState initialState = BatherState.Idle;
        [SerializeField] private bool pauseSplineWhilePrayingOrDipping = true;

        [Header("Procession Conch Gate")]
        [SerializeField] private bool waitForProcessionConch;

        [Header("Procedural Capsule Fallback")]
        [SerializeField] private float idleBobAmplitude = 0.015f;
        [SerializeField] private float idleBobFrequency = 1.6f;
        [SerializeField] private float prayBowDegrees = 16f;
        [SerializeField] private float dipSinkDepth = 0.42f;

        private BatherState _state;
        private float _stateElapsed;
        private float _totalElapsed;
        private bool _publicBathingOpened;
        private bool _isPaused;
        private bool _initialized;

        private bool _hasSpeedParam;
        private bool _hasIsPrayingParam;
        private bool _hasIsDippingParam;
        private RuntimeAnimatorController _probedController;

        private bool _basePoseCaptured;
        private Vector3 _baseLocalPosition;
        private Quaternion _baseLocalRotation = Quaternion.identity;
        private float _currentBowWeight;

        /// <summary>Raised whenever <see cref="CurrentState"/> transitions.</summary>
        public event Action<BatherState> StateChanged;

        /// <summary>Gets the active FSM state.</summary>
        public BatherState CurrentState => _state;

        /// <summary>Gets elapsed time in the current FSM state in seconds.</summary>
        public float StateElapsed => _stateElapsed;

        /// <summary>Gets or sets whether this bather waits for the procession conch before dipping.</summary>
        public bool WaitForProcessionConch
        {
            get => waitForProcessionConch;
            set => waitForProcessionConch = value;
        }

        /// <summary>Gets whether public bathing has been signaled via the procession conch.</summary>
        public bool IsPublicBathingOpened => _publicBathingOpened;

        /// <summary>Gets the configured duration for <see cref="BatherState.Idle"/>.</summary>
        public float IdleDuration => idleDuration;

        /// <summary>Gets the configured duration for <see cref="BatherState.Pray"/>.</summary>
        public float PrayDuration => prayDuration;

        /// <summary>Gets the configured duration for <see cref="BatherState.Dip"/>.</summary>
        public float DipDuration => dipDuration;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            _isPaused = Services.TryGet(out ExperienceStateMachine sm) && sm.IsPaused;
            EnsureInitialized();
            EventBus.Subscribe<ProcessionConchTriggered>(OnProcessionConchTriggered);
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ProcessionConchTriggered>(OnProcessionConchTriggered);
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
        }

        private void Update()
        {
            Step(Time.deltaTime);
        }

        /// <summary>
        /// Programmatically configures FSM durations, conch gating, and optional visual/animator hooks.
        /// </summary>
        public void Configure(
            float idleSec = 3.0f,
            float praySec = 2.5f,
            float dipSec = 2.0f,
            bool waitForConch = false,
            Animator anim = null,
            Transform visual = null,
            SplineFollower follower = null,
            BatherState startState = BatherState.Idle,
            bool pauseSplineOnRitual = true)
        {
            idleDuration = Mathf.Max(0.1f, idleSec);
            prayDuration = Mathf.Max(0.1f, praySec);
            dipDuration = Mathf.Max(0.1f, dipSec);
            waitForProcessionConch = waitForConch;
            animator = anim != null ? anim : animator;
            visualRoot = visual != null ? visual : visualRoot;
            splineFollower = follower != null ? follower : splineFollower;
            initialState = startState;
            pauseSplineWhilePrayingOrDipping = pauseSplineOnRitual;

            _initialized = false;
            EnsureInitialized();
        }

        /// <summary>
        /// Signals that the Peshwai procession conch has sounded and public bathing is open.
        /// </summary>
        public void NotifyProcessionConch()
        {
            if (_publicBathingOpened)
            {
                return;
            }

            _publicBathingOpened = true;
            if (waitForProcessionConch && _state == BatherState.Idle && _stateElapsed >= idleDuration)
            {
                EnterState(BatherState.Pray);
            }
        }

        /// <summary>
        /// Immediately forces the FSM into <paramref name="nextState"/> (primarily for deterministic tests).
        /// </summary>
        public void SetState(BatherState nextState)
        {
            EnsureInitialized();
            EnterState(nextState);
        }

        /// <summary>
        /// Advances the bather state machine and animation/procedural fallback by <paramref name="deltaTime"/> seconds
        /// (zero heap allocations).
        /// </summary>
        public void Step(float deltaTime)
        {
            EnsureInitialized();
            if (_isPaused || deltaTime < 0f)
            {
                return;
            }

            _totalElapsed += deltaTime;
            _stateElapsed += deltaTime;

            switch (_state)
            {
                case BatherState.Idle:
                    if (_stateElapsed >= idleDuration)
                    {
                        if (!waitForProcessionConch || _publicBathingOpened)
                        {
                            EnterState(BatherState.Pray);
                        }
                    }
                    break;

                case BatherState.Pray:
                    if (_stateElapsed >= prayDuration)
                    {
                        if (!waitForProcessionConch || _publicBathingOpened)
                        {
                            EnterState(BatherState.Dip);
                        }
                        else
                        {
                            EnterState(BatherState.Idle);
                        }
                    }
                    break;

                case BatherState.Dip:
                    if (_stateElapsed >= dipDuration)
                    {
                        EnterState(BatherState.Idle);
                    }
                    break;
            }

            UpdateVisualAndAnimator(deltaTime);
        }

        private void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (splineFollower == null)
            {
                splineFollower = GetComponent<SplineFollower>();
            }

            if (visualRoot == null)
            {
                Transform childVisual = transform.Find("Visual");
                visualRoot = childVisual != null ? childVisual : null;
            }

            Transform animTarget = ResolveProceduralTarget();
            if (animTarget != null)
            {
                if (!_basePoseCaptured)
                {
                    _baseLocalPosition = animTarget.localPosition;
                    _baseLocalRotation = animTarget.localRotation;
                    _basePoseCaptured = true;
                }
                else if (visualRoot != null || splineFollower == null || !splineFollower.IsPlaying)
                {
                    animTarget.localPosition = _baseLocalPosition;
                    animTarget.localRotation = _baseLocalRotation;
                }
            }

            _probedController = null;
            RefreshAnimatorParameters();
            _state = initialState;
            _stateElapsed = 0f;
            _currentBowWeight = 0f;
            SyncSplinePauseState();
            UpdateVisualAndAnimator(0f);
        }

        private void EnterState(BatherState next)
        {
            if (_state == next && _stateElapsed == 0f)
            {
                return;
            }

            _state = next;
            _stateElapsed = 0f;
            SyncSplinePauseState();
            StateChanged?.Invoke(_state);
        }

        private void SyncSplinePauseState()
        {
            if (splineFollower != null && pauseSplineWhilePrayingOrDipping)
            {
                splineFollower.SetPaused(_state != BatherState.Idle);
            }
        }

        private void UpdateVisualAndAnimator(float deltaTime)
        {
            bool hasActiveController = animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null;
            if (hasActiveController)
            {
                if (!ReferenceEquals(_probedController, animator.runtimeAnimatorController))
                {
                    RefreshAnimatorParameters();
                }

                float speedVal = (splineFollower != null && splineFollower.IsMoving && _state == BatherState.Idle)
                    ? splineFollower.Speed
                    : 0f;

                if (_hasSpeedParam) animator.SetFloat(SpeedHash, speedVal);
                if (_hasIsPrayingParam) animator.SetBool(IsPrayingHash, _state == BatherState.Pray);
                if (_hasIsDippingParam) animator.SetBool(IsDippingHash, _state == BatherState.Dip);
                return;
            }

            Transform target = ResolveProceduralTarget();
            if (target == null)
            {
                return;
            }

            // If no dedicated visualRoot child exists and a SplineFollower owns the root transform, avoid fighting world pose.
            if (visualRoot == null && splineFollower != null && splineFollower.IsPlaying)
            {
                return;
            }

            float targetBow = _state == BatherState.Pray ? 1f : 0f;
            float blendStep = deltaTime > 0f ? Mathf.Min(1f, deltaTime * 6f) : 1f;
            _currentBowWeight = Mathf.Lerp(_currentBowWeight, targetBow, blendStep);

            float yOffset = 0f;
            if (_state == BatherState.Dip)
            {
                float norm = dipDuration > 0.001f ? Mathf.Clamp01(_stateElapsed / dipDuration) : 0f;
                yOffset = -Mathf.Sin(norm * Mathf.PI) * dipSinkDepth;
            }
            else
            {
                yOffset = Mathf.Sin(_totalElapsed * idleBobFrequency) * idleBobAmplitude;
            }

            target.localPosition = new Vector3(_baseLocalPosition.x, _baseLocalPosition.y + yOffset, _baseLocalPosition.z);
            target.localRotation = _baseLocalRotation * Quaternion.Euler(prayBowDegrees * _currentBowWeight, 0f, 0f);
        }

        private Transform ResolveProceduralTarget()
        {
            return visualRoot != null ? visualRoot : transform;
        }

        private void RefreshAnimatorParameters()
        {
            _hasSpeedParam = false;
            _hasIsPrayingParam = false;
            _hasIsDippingParam = false;

            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            {
                _probedController = null;
                return;
            }

            _probedController = animator.runtimeAnimatorController;
            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                int hash = parameters[i].nameHash;
                if (hash == SpeedHash) _hasSpeedParam = true;
                else if (hash == IsPrayingHash) _hasIsPrayingParam = true;
                else if (hash == IsDippingHash) _hasIsDippingParam = true;
            }
        }

        private void OnProcessionConchTriggered(ProcessionConchTriggered evt)
        {
            NotifyProcessionConch();
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            _isPaused = evt.Paused;
        }
    }
}
