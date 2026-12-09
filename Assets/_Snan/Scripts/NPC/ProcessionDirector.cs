using System;
using System.Collections.Generic;
using Snan.Core;
using UnityEngine;
using UnityEngine.Splines;

namespace Snan.NPC
{
    /// <summary>
    /// Directs the ceremonial Akhara Peshwai procession along a <see cref="SplineContainer"/>:
    /// pools and spaces <c>N</c> procession group members, plays an optional procession audio loop,
    /// triggers the conch cue + haptic pulse + <see cref="ProcessionConchTriggered"/> upon completion,
    /// and returns all members cleanly to the pool with zero heap allocations in <c>Update</c>.
    /// </summary>
    public sealed class ProcessionDirector : MonoBehaviour
    {
        private struct PooledMember
        {
            public GameObject Root;
            public SplineFollower Follower;
            public bool IsActive;
        }

        [Header("Spline & Procession Members")]
        [SerializeField] private SplineContainer processionPath;
        [SerializeField] private GameObject[] groupPrefabs = Array.Empty<GameObject>();
        [SerializeField, Min(1)] private int memberCount = 3;
        [SerializeField, Min(0.25f)] private float memberSpacingMeters = 3.5f;
        [SerializeField, Min(0.1f)] private float speed = 1.4f;
        [SerializeField] private bool autoStart = true;
        [SerializeField] private bool poolMembersOnComplete = true;

        [Header("Audio & Conch Cue")]
        [SerializeField] private AudioSource processionAudioSource;
        [SerializeField] private AudioClip processionLoopClip;
        [SerializeField] private AudioClip conchClip;
        [SerializeField] private string conchCueId = "conch";

        private readonly List<PooledMember> _pool = new List<PooledMember>(8);
        private bool _isRunning;
        private bool _hasCompleted;
        private bool _isPaused;
        private bool _poolInitialized;
        private int _activeMemberCount;

        /// <summary>Raised when the procession finishes and the conch signals public bathing opened.</summary>
        public event Action ConchTriggered;

        /// <summary>Gets whether the procession is currently marching.</summary>
        public bool IsRunning => _isRunning;

        /// <summary>Gets whether the procession has finished and triggered the conch cue.</summary>
        public bool HasCompleted => _hasCompleted;

        /// <summary>Gets the number of currently active procession group members on the spline.</summary>
        public int ActiveMemberCount => _activeMemberCount;

        /// <summary>Gets the total pooled member count.</summary>
        public int PoolSize => _pool.Count;

        /// <summary>Gets the configured target member count.</summary>
        public int MemberCount => memberCount;

        /// <summary>Gets the configured member spacing in meters.</summary>
        public float MemberSpacingMeters => memberSpacingMeters;

        /// <summary>Gets the configured march speed in meters per second.</summary>
        public float Speed => speed;

        private void Awake()
        {
            ResolveMissingReferences();
            EnsurePool();
        }

        private void OnEnable()
        {
            _isPaused = Services.TryGet(out ExperienceStateMachine sm) && sm.IsPaused;
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
            StopProcessionAudio();
        }

        private void Start()
        {
            if (autoStart && !_isRunning && !_hasCompleted && HasValidSpline())
            {
                StartProcession();
            }
        }

        private void Update()
        {
            Step(Time.deltaTime);
        }

        /// <summary>
        /// Programmatically configures procession path, group prefabs, spacing, speed, and audio clips.
        /// </summary>
        public void Configure(
            SplineContainer path,
            GameObject[] prefabs,
            int count = 3,
            float spacingMeters = 3.5f,
            float marchSpeed = 1.4f,
            AudioSource audioSource = null,
            AudioClip loopClip = null,
            AudioClip conchFallbackClip = null,
            bool startAutomatically = true,
            bool poolOnComplete = true)
        {
            processionPath = path;
            groupPrefabs = prefabs ?? Array.Empty<GameObject>();
            memberCount = Mathf.Max(1, count);
            memberSpacingMeters = Mathf.Max(0.25f, spacingMeters);
            speed = Mathf.Max(0.1f, marchSpeed);
            if (audioSource != null) processionAudioSource = audioSource;
            if (loopClip != null) processionLoopClip = loopClip;
            if (conchFallbackClip != null) conchClip = conchFallbackClip;
            autoStart = startAutomatically;
            poolMembersOnComplete = poolOnComplete;

            ClearPool();
            if (Application.isPlaying)
            {
                EnsurePool();
            }
        }

        /// <summary>
        /// Activates pooled procession members along <see cref="processionPath"/> with configured spacing and begins marching.
        /// </summary>
        public void StartProcession()
        {
            ResolveMissingReferences();
            if (!HasValidSpline())
            {
                return;
            }

            EnsurePool();

            float splineLength = Mathf.Max(0.1f, processionPath.CalculateLength());
            int count = Mathf.Min(memberCount, _pool.Count);
            float spacing01 = count > 1
                ? Mathf.Min(memberSpacingMeters / splineLength, 0.75f / (count - 1))
                : 0f;

            _activeMemberCount = 0;
            _hasCompleted = false;
            _isRunning = true;

            for (int i = 0; i < _pool.Count; i++)
            {
                PooledMember entry = _pool[i];
                if (entry.Root == null || entry.Follower == null)
                {
                    continue;
                }

                if (i < count)
                {
                    // Lead group (i = 0) starts ahead; tail group (i = count - 1) starts at t = 0.
                    float offset01 = (count - 1 - i) * spacing01;
                    entry.Root.SetActive(true);
                    entry.Follower.Configure(
                        processionPath,
                        speed,
                        SplineLoopMode.Once,
                        offset01,
                        align: true,
                        ease: false,
                        autoPlay: true,
                        manualStepOnly: true);
                    entry.IsActive = true;
                    _activeMemberCount++;
                }
                else
                {
                    entry.Follower.Stop();
                    entry.Root.SetActive(false);
                    entry.IsActive = false;
                }

                _pool[i] = entry;
            }

            StartProcessionAudio();
        }

        /// <summary>
        /// Stops the procession immediately and returns all members to the pool without triggering the conch.
        /// </summary>
        public void StopProcession()
        {
            _isRunning = false;
            StopProcessionAudio();
            ReturnAllMembersToPool();
        }

        /// <summary>
        /// Immediately completes the active procession, pools members, and triggers the conch cue.
        /// </summary>
        public void CompleteProcessionImmediate()
        {
            if (_hasCompleted)
            {
                return;
            }

            FinishProcession();
        }

        /// <summary>
        /// Advances all active procession members by <paramref name="deltaTime"/> seconds (zero heap allocations).
        /// </summary>
        public void Step(float deltaTime)
        {
            if (!_isRunning || _isPaused || deltaTime <= 0f || !HasValidSpline())
            {
                return;
            }

            int remaining = 0;
            for (int i = 0; i < _pool.Count; i++)
            {
                PooledMember entry = _pool[i];
                if (!entry.IsActive || entry.Root == null || entry.Follower == null)
                {
                    continue;
                }

                entry.Follower.Step(deltaTime);
                if (entry.Follower.HasCompleted)
                {
                    entry.IsActive = false;
                    if (poolMembersOnComplete)
                    {
                        entry.Root.SetActive(false);
                    }

                    _pool[i] = entry;
                }
                else
                {
                    remaining++;
                }
            }

            _activeMemberCount = remaining;
            if (remaining == 0)
            {
                FinishProcession();
            }
        }

        /// <summary>
        /// Returns the active pooled member Transform at <paramref name="index"/>, or <c>null</c> if inactive/out of range.
        /// </summary>
        public Transform GetMemberTransform(int index)
        {
            if (index < 0 || index >= _pool.Count)
            {
                return null;
            }

            return _pool[index].Root != null ? _pool[index].Root.transform : null;
        }

        private void FinishProcession()
        {
            _isRunning = false;
            _hasCompleted = true;
            _activeMemberCount = 0;

            StopProcessionAudio();
            if (poolMembersOnComplete)
            {
                ReturnAllMembersToPool();
            }

            Vector3 cuePos = HasValidSpline()
                ? (Vector3)processionPath.EvaluatePosition(1f)
                : transform.position;

            TriggerConchCue(cuePos);
        }

        private void TriggerConchCue(Vector3 cuePos)
        {
            if (Services.TryGet(out IAudioService audio))
            {
                if (!string.IsNullOrEmpty(conchCueId))
                {
                    audio.PlayOneShot(conchCueId, cuePos);
                }
                else if (conchClip != null)
                {
                    audio.PlaySfx(conchClip, cuePos, 0.85f);
                }
            }
            else if (processionAudioSource != null && conchClip != null)
            {
                processionAudioSource.PlayOneShot(conchClip);
            }

            if (Services.TryGet(out IHapticsService haptics))
            {
                haptics.PlayPreset(HapticPreset.Conch);
            }

            EventBus.Publish(new ProcessionConchTriggered(cuePos));
            ConchTriggered?.Invoke();
        }

        private void EnsurePool()
        {
            if (_poolInitialized && _pool.Count >= memberCount)
            {
                return;
            }

            _poolInitialized = true;
            int targetCount = Mathf.Max(1, memberCount);
            for (int i = _pool.Count; i < targetCount; i++)
            {
                GameObject instance = CreatePooledMemberInstance(i);
                instance.SetActive(false);

                SplineFollower follower = instance.GetComponent<SplineFollower>();
                if (follower == null)
                {
                    follower = instance.AddComponent<SplineFollower>();
                }

                follower.Configure(processionPath, speed, SplineLoopMode.Once, 0f, align: true, ease: false, autoPlay: false, manualStepOnly: true);
                _pool.Add(new PooledMember
                {
                    Root = instance,
                    Follower = follower,
                    IsActive = false
                });
            }
        }

        private GameObject CreatePooledMemberInstance(int index)
        {
            GameObject prefab = ResolvePrefabForIndex(index);
            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, transform);
                go.name = prefab.name + "_" + index;
            }
            else
            {
                go = CreateFallbackMember(index);
            }

            return go;
        }

        private GameObject ResolvePrefabForIndex(int index)
        {
            if (groupPrefabs == null || groupPrefabs.Length == 0)
            {
                return null;
            }

            for (int offset = 0; offset < groupPrefabs.Length; offset++)
            {
                GameObject candidate = groupPrefabs[(index + offset) % groupPrefabs.Length];
                if (candidate != null)
                {
                    return candidate;
                }
            }

            return null;
        }

        private GameObject CreateFallbackMember(int index)
        {
            GameObject root = new GameObject("ProcessionGroupFallback_" + index);
            root.transform.SetParent(transform, false);
            int npcLayer = LayerMask.NameToLayer("NPC");
            if (npcLayer >= 0)
            {
                root.layer = npcLayer;
            }

            for (int m = 0; m < 2; m++)
            {
                GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                cap.name = "Member_" + m;
                cap.transform.SetParent(root.transform, false);
                cap.transform.localPosition = new Vector3((m == 0 ? -0.35f : 0.35f), 0.9f, 0f);
                cap.transform.localScale = new Vector3(0.45f, 0.9f, 0.45f);
                Collider col = cap.GetComponent<Collider>();
                if (col != null)
                {
                    DestroyImmediate(col);
                }
            }

            return root;
        }

        private void ReturnAllMembersToPool()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                PooledMember entry = _pool[i];
                entry.IsActive = false;
                if (entry.Follower != null)
                {
                    entry.Follower.Stop();
                }

                if (entry.Root != null)
                {
                    entry.Root.SetActive(false);
                }

                _pool[i] = entry;
            }

            _activeMemberCount = 0;
        }

        private void ClearPool()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                if (_pool[i].Root != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(_pool[i].Root);
                    }
                    else
                    {
                        DestroyImmediate(_pool[i].Root);
                    }
                }
            }

            _pool.Clear();
            _poolInitialized = false;
            _activeMemberCount = 0;
        }

        private void StartProcessionAudio()
        {
            if (processionAudioSource == null)
            {
                return;
            }

            if (processionLoopClip != null)
            {
                processionAudioSource.clip = processionLoopClip;
            }

            if (processionAudioSource.clip == null)
            {
                return;
            }

            processionAudioSource.loop = true;
            processionAudioSource.playOnAwake = false;
            processionAudioSource.Play();
            if (_isPaused)
            {
                processionAudioSource.Pause();
            }
        }

        private void StopProcessionAudio()
        {
            if (processionAudioSource != null && processionAudioSource.isPlaying)
            {
                processionAudioSource.Stop();
            }
        }

        private void ResolveMissingReferences()
        {
            if (processionPath == null)
            {
                processionPath = GetComponent<SplineContainer>();
            }

            ProcessionPathMarker marker = GetComponent<ProcessionPathMarker>();
            if (marker != null)
            {
                if ((groupPrefabs == null || groupPrefabs.Length == 0) && marker.GroupPrefabs.Length > 0)
                {
                    groupPrefabs = marker.GroupPrefabs;
                }

                if (speed <= 0.1f && marker.Speed > 0.1f)
                {
                    speed = marker.Speed;
                }
            }

            if (processionAudioSource == null)
            {
                processionAudioSource = GetComponent<AudioSource>();
            }
        }

        private bool HasValidSpline()
        {
            return processionPath != null &&
                   processionPath.Splines != null &&
                   processionPath.Splines.Count > 0 &&
                   processionPath[0] != null &&
                   processionPath[0].Count >= 2;
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            _isPaused = evt.Paused;
            if (processionAudioSource != null && processionAudioSource.clip != null)
            {
                if (_isPaused && processionAudioSource.isPlaying)
                {
                    processionAudioSource.Pause();
                }
                else if (!_isPaused && _isRunning && !processionAudioSource.isPlaying)
                {
                    processionAudioSource.UnPause();
                }
            }
        }
    }
}
