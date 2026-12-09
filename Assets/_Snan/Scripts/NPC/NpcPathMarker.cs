using UnityEngine;
using UnityEngine.Splines;

namespace Snan.NPC
{
    /// <summary>
    /// Phase 8 Environment Integration marker stub on <c>NPCPath.prefab</c> ready for Phase 10 <c>SplineFollower</c>.
    /// </summary>
    [RequireComponent(typeof(SplineContainer))]
    public sealed class NpcPathMarker : MonoBehaviour
    {
        [SerializeField] private float speed = 1.2f;
        [SerializeField] private bool loop = true;

        /// <summary>Target walking speed in meters per second.</summary>
        public float Speed => speed;

        /// <summary>Whether pilgrims loop along this spline.</summary>
        public bool Loop => loop;

        /// <summary>Gets the attached <see cref="SplineContainer"/>.</summary>
        public SplineContainer SplineContainer => GetComponent<SplineContainer>();

        /// <summary>
        /// Programmatically configures speed and loop flag on the marker.
        /// </summary>
        public void Configure(float walkSpeed, bool shouldLoop)
        {
            speed = Mathf.Max(0.1f, walkSpeed);
            loop = shouldLoop;
        }

        private void OnDrawGizmos()
        {
            SplineContainer container = GetComponent<SplineContainer>();
            if (container == null || container.Spline == null || container.Spline.Count < 2)
            {
                Gizmos.color = new Color(0.95f, 0.55f, 0.25f, 0.9f);
                Gizmos.DrawWireSphere(transform.position, 0.4f);
                return;
            }

            Gizmos.color = new Color(0.95f, 0.68f, 0.30f, 0.85f);
            const int samples = 16;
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
                Debug.LogWarning("[SnanMarker] NPCPath '" + name + "' spline should have at least 2 knots.", this);
            }
        }
    }
}
