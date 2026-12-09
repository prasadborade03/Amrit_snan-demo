using System;
using UnityEngine;
using UnityEngine.Splines;

namespace Snan.NPC
{
    /// <summary>
    /// Phase 8 Environment Integration marker stub on <c>ProcessionPath.prefab</c> ready for Phase 10 <c>ProcessionDirector</c>.
    /// </summary>
    [RequireComponent(typeof(SplineContainer))]
    public sealed class ProcessionPathMarker : MonoBehaviour
    {
        [SerializeField] private float speed = 1.1f;
        [SerializeField] private GameObject[] groupPrefabs = Array.Empty<GameObject>();

        /// <summary>Procession march speed in meters per second.</summary>
        public float Speed => speed;

        /// <summary>Optional akhara procession group prefabs assigned in Phase 10.</summary>
        public GameObject[] GroupPrefabs => groupPrefabs ?? Array.Empty<GameObject>();

        /// <summary>Gets the attached <see cref="SplineContainer"/>.</summary>
        public SplineContainer SplineContainer => GetComponent<SplineContainer>();

        /// <summary>
        /// Programmatically configures procession speed and group prefabs.
        /// </summary>
        public void Configure(float marchSpeed, GameObject[] prefabs)
        {
            speed = Mathf.Max(0.1f, marchSpeed);
            groupPrefabs = prefabs ?? Array.Empty<GameObject>();
        }

        private void OnDrawGizmos()
        {
            SplineContainer container = GetComponent<SplineContainer>();
            if (container == null || container.Spline == null || container.Spline.Count < 2)
            {
                Gizmos.color = new Color(0.91f, 0.47f, 0.53f, 0.9f);
                Gizmos.DrawWireSphere(transform.position, 0.5f);
                return;
            }

            Gizmos.color = new Color(0.91f, 0.47f, 0.53f, 0.9f);
            const int samples = 20;
            Vector3 prev = container.EvaluatePosition(0f);
            for (int i = 1; i <= samples; i++)
            {
                float t = (float)i / samples;
                Vector3 cur = container.EvaluatePosition(t);
                Gizmos.DrawLine(prev, cur);
                prev = cur;
            }
        }

        private void OnValidate()
        {
            speed = Mathf.Max(0.1f, speed);
            SplineContainer container = GetComponent<SplineContainer>();
            if (container != null && (container.Spline == null || container.Spline.Count < 2))
            {
                Debug.LogWarning("[SnanMarker] ProcessionPath '" + name + "' spline should have at least 2 knots.", this);
            }
        }
    }
}
