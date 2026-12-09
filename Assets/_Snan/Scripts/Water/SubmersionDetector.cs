using Snan.Core;
using UnityEngine;

namespace Snan.Water
{
    /// <summary>
    /// Attached to the active camera (or eye transform) to detect water surface crossing with hysteresis
    /// and publish <see cref="SubmergedChanged"/> without Update allocations.
    /// </summary>
    public sealed class SubmersionDetector : MonoBehaviour
    {
        private const float HysteresisMargin = 0.02f;

        [SerializeField] private Transform cameraTransform;

        /// <summary><c>true</c> while the camera is submerged below the water surface.</summary>
        public bool IsSubmerged { get; private set; }

        /// <summary>Depth of the camera below the current water surface in meters (0 when above).</summary>
        public float DepthBelowSurface { get; private set; }

        /// <summary>The <see cref="WaterZone"/> currently containing the camera horizontally, if any.</summary>
        public WaterZone CurrentWaterZone { get; private set; }

        private void Awake()
        {
            if (cameraTransform == null)
            {
                cameraTransform = transform;
            }
        }

        private void OnDisable()
        {
            if (IsSubmerged)
            {
                IsSubmerged = false;
                DepthBelowSurface = 0f;
                EventBus.Publish(new SubmergedChanged(false));
            }
        }

        /// <summary>
        /// Assigns the tracked camera transform programmatically.
        /// </summary>
        public void SetCameraTransform(Transform cam)
        {
            cameraTransform = cam;
        }

        private void Update()
        {
            Transform target = cameraTransform != null ? cameraTransform : transform;
            EvaluateAtPosition(target.position);
        }

        /// <summary>
        /// Evaluates submersion at an arbitrary world position (also callable directly by EditMode tests).
        /// </summary>
        /// <param name="worldPos">Camera world position.</param>
        public void EvaluateAtPosition(Vector3 worldPos)
        {
            if (!WaterZone.TryFindColumnAt(worldPos, out WaterZone zone))
            {
                CurrentWaterZone = null;
                DepthBelowSurface = 0f;
                SetSubmerged(false);
                return;
            }

            CurrentWaterZone = zone;
            float surfaceY = zone.GetHeight(worldPos);
            float diff = surfaceY - worldPos.y;
            DepthBelowSurface = diff > 0f ? diff : 0f;

            if (!IsSubmerged)
            {
                if (worldPos.y < surfaceY - HysteresisMargin && zone.Contains(worldPos))
                {
                    SetSubmerged(true);
                }
            }
            else
            {
                if (worldPos.y > surfaceY + HysteresisMargin)
                {
                    SetSubmerged(false);
                }
            }
        }

        private void SetSubmerged(bool next)
        {
            if (IsSubmerged == next)
            {
                return;
            }

            IsSubmerged = next;
            EventBus.Publish(new SubmergedChanged(IsSubmerged));
        }
    }
}
