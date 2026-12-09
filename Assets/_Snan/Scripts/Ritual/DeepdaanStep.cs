using System;
using Snan.Core;
using Snan.Interaction;
using Snan.Water;
using UnityEngine;

namespace Snan.Ritual
{
    /// <summary>
    /// Handles <c>Step_09_deepdaan</c>: upon player interaction at <c>RitualAnchor_Deepdaan</c>
    /// (or direct invocation), spawns/activates a pooled <see cref="FloatingOffering"/> diya at the water edge,
    /// launches it onto the <see cref="WaterZone"/> surface, triggers <see cref="SplashType.Small"/> +
    /// gentle haptic + SFX, and signals completion.
    /// </summary>
    public sealed class DeepdaanStep : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RitualAnchor deepdaanAnchor;
        [SerializeField] private FloatingOfferingPool offeringPool;
        [SerializeField] private FloatingOffering offeringPrefab;
        [SerializeField] private WaterZone waterZone;
        [SerializeField] private Transform diyaLaunchPoint;

        [Header("Feedback")]
        [SerializeField] private string launchSfxCueId = "splash_small";
        [SerializeField] private HapticPreset launchHaptic = HapticPreset.SurfaceBreak;

        private bool _isActiveStep;

        /// <summary>Gets or sets whether Deepdaan is currently the active ritual step.</summary>
        public bool IsActiveStep
        {
            get => _isActiveStep;
            set => _isActiveStep = value;
        }

        /// <summary>Gets the wired <see cref="RitualAnchor"/>.</summary>
        public RitualAnchor Anchor => deepdaanAnchor;

        /// <summary>Gets the most recently launched <see cref="FloatingOffering"/>.</summary>
        public FloatingOffering LastSpawnedOffering { get; private set; }

        /// <summary>Raised when a floating diya offering is launched onto the river.</summary>
        public event Action<FloatingOffering> OfferingReleased;

        /// <summary>Raised when the Deepdaan offering completes.</summary>
        public event Action Completed;

        private void Awake()
        {
            if (deepdaanAnchor == null)
            {
                deepdaanAnchor = GetComponent<RitualAnchor>();
            }
        }

        private void OnEnable()
        {
            if (deepdaanAnchor != null)
            {
                deepdaanAnchor.Interacted -= OnAnchorInteracted;
                deepdaanAnchor.Interacted += OnAnchorInteracted;
            }
        }

        private void OnDisable()
        {
            if (deepdaanAnchor != null)
            {
                deepdaanAnchor.Interacted -= OnAnchorInteracted;
            }
        }

        /// <summary>
        /// Programmatically wires anchor, pool, prefab, water zone, and optional launch transform.
        /// </summary>
        public void Configure(
            RitualAnchor anchor,
            FloatingOfferingPool pool = null,
            FloatingOffering prefab = null,
            WaterZone zone = null,
            Transform launchPoint = null)
        {
            if (deepdaanAnchor != null)
            {
                deepdaanAnchor.Interacted -= OnAnchorInteracted;
            }

            deepdaanAnchor = anchor;
            if (pool != null) offeringPool = pool;
            if (prefab != null) offeringPrefab = prefab;
            if (zone != null) waterZone = zone;
            if (launchPoint != null) diyaLaunchPoint = launchPoint;

            if (isActiveAndEnabled && deepdaanAnchor != null)
            {
                deepdaanAnchor.Interacted -= OnAnchorInteracted;
                deepdaanAnchor.Interacted += OnAnchorInteracted;
            }
        }

        /// <summary>
        /// Spawns/launches a floating diya onto the water surface, plays splash/SFX/haptics,
        /// and optionally advances <see cref="IRitualDirector"/> if currently on <c>deepdaan</c>.
        /// </summary>
        public FloatingOffering ReleaseDiya(bool advanceDirectorIfActive = true)
        {
            Vector3 launchPos = ResolveLaunchPosition(out WaterZone resolvedZone);
            FloatingOffering offering = SpawnOrCreateOffering(launchPos, resolvedZone);
            LastSpawnedOffering = offering;

            SplashVFX.Instance?.Play(SplashType.Small, launchPos);

            if (Services.TryGet(out IAudioService audio) && !string.IsNullOrEmpty(launchSfxCueId))
            {
                audio.PlayOneShot(launchSfxCueId, launchPos);
            }

            if (Services.TryGet(out IHapticsService haptics))
            {
                haptics.PlayPreset(launchHaptic);
            }

            OfferingReleased?.Invoke(offering);
            Completed?.Invoke();

            if (advanceDirectorIfActive &&
                Services.TryGet(out IRitualDirector director) &&
                director.IsRunning &&
                string.Equals(director.CurrentStepId, "deepdaan", StringComparison.OrdinalIgnoreCase))
            {
                director.SkipCurrentStep();
            }

            return offering;
        }

        private void OnAnchorInteracted(RitualAnchor anchor)
        {
            // RitualDirector listens to RitualAnchor.Interacted directly to advance the step,
            // so pass advanceDirectorIfActive = false to avoid skipping two steps.
            ReleaseDiya(advanceDirectorIfActive: false);
        }

        private FloatingOffering SpawnOrCreateOffering(Vector3 launchPos, WaterZone resolvedZone)
        {
            FloatingOfferingPool pool = offeringPool != null ? offeringPool : FloatingOfferingPool.Instance;
            if (pool != null)
            {
                if (pool.OfferingPrefab == null && offeringPrefab != null)
                {
                    pool.Configure(offeringPrefab);
                }

                FloatingOffering pooled = pool.Spawn(launchPos, resolvedZone);
                if (pooled != null)
                {
                    return pooled;
                }
            }

            if (offeringPrefab != null)
            {
                FloatingOffering instance = Instantiate(offeringPrefab);
                instance.Launch(launchPos, resolvedZone);
                return instance;
            }

            GameObject fallbackGo = new GameObject("FloatingDiya_Fallback");
            FloatingOffering fallback = fallbackGo.AddComponent<FloatingOffering>();
            fallback.Launch(launchPos, resolvedZone);
            return fallback;
        }

        private Vector3 ResolveLaunchPosition(out WaterZone resolvedZone)
        {
            Vector3 candidate = diyaLaunchPoint != null
                ? diyaLaunchPoint.position
                : (deepdaanAnchor != null ? deepdaanAnchor.transform.position : transform.position);

            resolvedZone = waterZone;
            if (resolvedZone == null)
            {
                if (!WaterZone.TryFindColumnAt(candidate, out resolvedZone) && WaterZone.Zones.Count > 0)
                {
                    for (int i = 0; i < WaterZone.Zones.Count; i++)
                    {
                        WaterZone z = WaterZone.Zones[i];
                        if (z != null && z.isActiveAndEnabled)
                        {
                            resolvedZone = z;
                            break;
                        }
                    }
                }
            }

            if (resolvedZone != null)
            {
                if (!resolvedZone.ContainsXZ(candidate))
                {
                    BoxCollider box = resolvedZone.GetComponent<BoxCollider>();
                    if (box != null)
                    {
                        Vector3 local = resolvedZone.transform.InverseTransformPoint(candidate) - box.center;
                        Vector3 half = box.size * 0.5f;
                        float marginX = Mathf.Min(0.35f, half.x * 0.5f);
                        float marginZ = Mathf.Min(0.35f, half.z * 0.5f);
                        local.x = Mathf.Clamp(local.x, -half.x + marginX, half.x - marginX);
                        local.z = Mathf.Clamp(local.z, -half.z + marginZ, half.z - marginZ);
                        candidate = resolvedZone.transform.TransformPoint(local + box.center);
                    }
                }

                candidate.y = resolvedZone.GetHeight(candidate);
            }

            return candidate;
        }
    }
}
