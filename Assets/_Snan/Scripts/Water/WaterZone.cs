using System.Collections.Generic;
using UnityEngine;

namespace Snan.Water
{
    /// <summary>
    /// Trigger-bounded water volume implementing <see cref="IWaterSurface"/> with a zero-allocation static registry.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class WaterZone : MonoBehaviour, IWaterSurface
    {
        private static readonly List<WaterZone> ActiveZones = new List<WaterZone>(8);

        [Header("Surface")]
        [SerializeField] private bool useTransformYAsSurface = true;
        [SerializeField] private float surfaceY;
        [SerializeField] private float waveAmplitude = 0.01f;
        [SerializeField] private float waveFrequency = 1.6f;
        [Tooltip("Optional surface triangles in zone-local coordinates for irregular shorelines.")]
        [SerializeField, HideInInspector] private Vector3[] surfaceTriangles;

        [Header("Flow & Dip Rules")]
        [SerializeField] private Vector2 flowDir = new Vector2(1f, 0f);
        [SerializeField] private float flowSpeed = 0.25f;
        [SerializeField] private float minDipDepth = 0.5f;

        [Header("Palette")]
        [SerializeField] private Color shallowColor = new Color(0.184f, 0.435f, 0.451f, 0.72f);
        [SerializeField] private Color deepColor = new Color(0.067f, 0.235f, 0.278f, 0.90f);
        [SerializeField] private Color undersideColor = new Color(0.10f, 0.34f, 0.38f, 0.65f);

        private BoxCollider _boxCollider;

        /// <summary>Read-only list of currently active <see cref="WaterZone"/> instances.</summary>
        public static IReadOnlyList<WaterZone> Zones => ActiveZones;

        /// <summary>Gets the base surface Y elevation in world space.</summary>
        public float BaseSurfaceY => useTransformYAsSurface ? transform.position.y : surfaceY;

        /// <summary>Gets the minimum ground-to-surface depth required to trigger a dip.</summary>
        public float MinDipDepth => minDipDepth;

        /// <summary>Gets the configured wave amplitude in meters.</summary>
        public float WaveAmplitude => waveAmplitude;

        /// <summary>Gets the configured wave frequency in rad/s.</summary>
        public float WaveFrequency => waveFrequency;

        /// <summary>Gets the shallow water tint color.</summary>
        public Color ShallowColor => shallowColor;

        /// <summary>Gets the deep water tint color.</summary>
        public Color DeepColor => deepColor;

        /// <summary>Gets the underside tint color when viewed from submerged camera.</summary>
        public Color UndersideColor => undersideColor;

        private void Awake()
        {
            EnsureBoxCollider();
        }

        private void OnEnable()
        {
            EnsureBoxCollider();
            if (!ActiveZones.Contains(this))
            {
                ActiveZones.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveZones.Remove(this);
        }

        /// <summary>
        /// Zero-allocation lookup for the first active <see cref="WaterZone"/> containing <paramref name="worldPos"/>.
        /// </summary>
        /// <param name="worldPos">World position to query.</param>
        /// <param name="zone">Resolved zone, or <c>null</c>.</param>
        /// <returns><c>true</c> if a zone contains <paramref name="worldPos"/>.</returns>
        public static bool TryFindAt(Vector3 worldPos, out WaterZone zone)
        {
            for (int i = 0; i < ActiveZones.Count; i++)
            {
                WaterZone candidate = ActiveZones[i];
                if (candidate != null && candidate.isActiveAndEnabled && candidate.Contains(worldPos))
                {
                    zone = candidate;
                    return true;
                }
            }

            zone = null;
            return false;
        }

        /// <summary>
        /// Zero-allocation lookup by horizontal XZ position (ignoring vertical offset), useful for ground-to-surface depth checks.
        /// </summary>
        /// <param name="worldPos">World position whose XZ is checked against zone bounds.</param>
        /// <param name="zone">Resolved zone, or <c>null</c>.</param>
        /// <returns><c>true</c> if a zone covers the XZ column.</returns>
        public static bool TryFindColumnAt(Vector3 worldPos, out WaterZone zone)
        {
            for (int i = 0; i < ActiveZones.Count; i++)
            {
                WaterZone candidate = ActiveZones[i];
                if (candidate != null && candidate.isActiveAndEnabled && candidate.ContainsXZ(worldPos))
                {
                    zone = candidate;
                    return true;
                }
            }

            zone = null;
            return false;
        }

        /// <summary>
        /// Configures zone parameters programmatically (used by setup scripts and tests).
        /// </summary>
        public void Configure(
            Vector3 boxCenter,
            Vector3 boxSize,
            bool useTransformY,
            float explicitSurfaceY,
            Vector2 direction,
            float speed,
            float requiredDipDepth = 0.5f,
            float amplitude = 0.01f,
            float frequency = 1.6f)
        {
            EnsureBoxCollider();
            _boxCollider.center = boxCenter;
            _boxCollider.size = boxSize;
            _boxCollider.isTrigger = true;
            useTransformYAsSurface = useTransformY;
            surfaceY = explicitSurfaceY;
            flowDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            flowSpeed = Mathf.Max(0f, speed);
            minDipDepth = Mathf.Max(0.1f, requiredDipDepth);
            waveAmplitude = Mathf.Max(0f, amplitude);
            waveFrequency = Mathf.Max(0f, frequency);
        }

        /// <inheritdoc />
        public float GetHeight(Vector3 worldPos)
        {
            float baseY = BaseSurfaceY;
            if (surfaceTriangles != null && surfaceTriangles.Length > 0)
            {
                Vector3 local = transform.InverseTransformPoint(worldPos);
                if (TrySampleSurface(local, out float height))
                    baseY = transform.TransformPoint(new Vector3(local.x, height, local.z)).y;
            }
            if (waveAmplitude <= 0.00001f)
            {
                return baseY;
            }

            float wave = Mathf.Sin(worldPos.x * 1.1f + worldPos.z * 0.8f + Time.time * waveFrequency) * waveAmplitude;
            return baseY + wave;
        }

        /// <inheritdoc />
        public bool Contains(Vector3 worldPos)
        {
            if (_boxCollider == null)
            {
                EnsureBoxCollider();
            }

            Vector3 local = transform.InverseTransformPoint(worldPos) - _boxCollider.center;
            Vector3 half = _boxCollider.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x &&
                   Mathf.Abs(local.y) <= half.y &&
                   Mathf.Abs(local.z) <= half.z && MatchesFootprint(local + _boxCollider.center);
        }

        /// <summary>
        /// Checks whether <paramref name="worldPos"/> lies inside the zone's horizontal XZ footprint.
        /// </summary>
        public bool ContainsXZ(Vector3 worldPos)
        {
            if (_boxCollider == null)
            {
                EnsureBoxCollider();
            }

            Vector3 local = transform.InverseTransformPoint(worldPos) - _boxCollider.center;
            Vector3 half = _boxCollider.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z &&
                   MatchesFootprint(local + _boxCollider.center);
        }

        private bool MatchesFootprint(Vector3 local)
        {
            return surfaceTriangles == null || surfaceTriangles.Length == 0 || TrySampleSurface(local, out _);
        }

        private bool TrySampleSurface(Vector3 point, out float height)
        {
            for (int i = 0; i + 2 < surfaceTriangles.Length; i += 3)
            {
                Vector3 a = surfaceTriangles[i];
                Vector3 ab = surfaceTriangles[i + 1] - a;
                Vector3 ac = surfaceTriangles[i + 2] - a;
                Vector3 ap = point - a;
                float determinant = ab.x * ac.z - ac.x * ab.z;
                if (Mathf.Abs(determinant) < 0.000001f) continue;
                float u = (ap.x * ac.z - ac.x * ap.z) / determinant;
                float v = (ab.x * ap.z - ap.x * ab.z) / determinant;
                if (u < -0.00001f || v < -0.00001f || u + v > 1.00001f) continue;
                height = a.y + u * ab.y + v * ac.y;
                return true;
            }
            height = 0f;
            return false;
        }

        /// <inheritdoc />
        public Vector2 GetFlow(Vector3 worldPos)
        {
            Vector2 norm = flowDir.sqrMagnitude > 0.0001f ? flowDir.normalized : Vector2.right;
            return norm * flowSpeed;
        }

        private void EnsureBoxCollider()
        {
            if (_boxCollider == null)
            {
                _boxCollider = GetComponent<BoxCollider>();
            }

            if (_boxCollider != null && !_boxCollider.isTrigger)
            {
                _boxCollider.isTrigger = true;
            }
        }

        private void OnDrawGizmos()
        {
            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null)
            {
                return;
            }

            Gizmos.color = new Color(0.18f, 0.75f, 0.82f, 0.55f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(col.center, col.size);
        }

        private void OnDrawGizmosSelected()
        {
            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null)
            {
                return;
            }

            Gizmos.color = new Color(0.18f, 0.44f, 0.45f, 0.35f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(col.center, col.size);
            Gizmos.color = new Color(0.18f, 0.8f, 0.85f, 0.9f);
            Gizmos.DrawWireCube(col.center, col.size);
        }

        private void OnValidate()
        {
            BoxCollider col = GetComponent<BoxCollider>();
            if (col != null && !col.isTrigger)
            {
                Debug.LogWarning("[SnanWater] WaterZone BoxCollider on '" + name + "' must have IsTrigger enabled.", this);
            }

            int waterLayer = LayerMask.NameToLayer("Water");
            if (waterLayer >= 0 && gameObject.layer != waterLayer)
            {
                Debug.LogWarning("[SnanWater] WaterZone '" + name + "' should be on the 'Water' layer.", this);
            }
        }
    }
}
