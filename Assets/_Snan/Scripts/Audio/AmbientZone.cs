using UnityEngine;

namespace Snan.Audio
{
    /// <summary>
    /// Distance-based ambient audio zone driving <see cref="StemPair"/> volume weights smoothly.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class AmbientZone : MonoBehaviour
    {
        [SerializeField] private float innerRadius = 6f;
        [SerializeField] private float outerRadius = 22f;
        [SerializeField] private int priority = 0;
        [SerializeField] private StemPair[] stemPairs = System.Array.Empty<StemPair>();
        [SerializeField] private Transform listenerOverride;

        private Transform _cachedListener;

        /// <summary>Gets the zone priority (higher overrides lower when overlapping).</summary>
        public int Priority => priority;

        /// <summary>Gets the most recently computed zone weight in [0, 1].</summary>
        public float CurrentWeight { get; private set; } = 1f;

        /// <summary>
        /// Assigns zone parameters and controlled <see cref="StemPair"/>s from setup scripts.
        /// </summary>
        public void Configure(float inner, float outer, int zonePriority, params StemPair[] pairs)
        {
            innerRadius = Mathf.Max(0.1f, inner);
            outerRadius = Mathf.Max(innerRadius + 0.5f, outer);
            priority = zonePriority;
            stemPairs = pairs ?? System.Array.Empty<StemPair>();
        }

        private void Update()
        {
            Transform listener = ResolveListener();
            if (listener == null)
            {
                return;
            }

            float dist = Vector3.Distance(transform.position, listener.position);
            float weight;
            if (dist <= innerRadius)
            {
                weight = 1f;
            }
            else if (dist >= outerRadius)
            {
                weight = 0f;
            }
            else
            {
                weight = 1f - Mathf.InverseLerp(innerRadius, outerRadius, dist);
            }

            CurrentWeight = weight;
            for (int i = 0; i < stemPairs.Length; i++)
            {
                if (stemPairs[i] != null)
                {
                    stemPairs[i].SetZoneWeight(weight);
                }
            }
        }

        private Transform ResolveListener()
        {
            if (listenerOverride != null)
            {
                return listenerOverride;
            }

            if (_cachedListener == null)
            {
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    _cachedListener = mainCam.transform;
                }
            }

            return _cachedListener;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.22f, 0.68f, 0.72f, 0.45f);
            Gizmos.DrawWireSphere(transform.position, innerRadius);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.18f, 0.55f, 0.6f, 0.45f);
            Gizmos.DrawWireSphere(transform.position, innerRadius);
            Gizmos.color = new Color(0.18f, 0.55f, 0.6f, 0.2f);
            Gizmos.DrawWireSphere(transform.position, outerRadius);
        }

        private void OnValidate()
        {
            innerRadius = Mathf.Max(0.1f, innerRadius);
            outerRadius = Mathf.Max(innerRadius + 0.5f, outerRadius);
        }
    }
}
