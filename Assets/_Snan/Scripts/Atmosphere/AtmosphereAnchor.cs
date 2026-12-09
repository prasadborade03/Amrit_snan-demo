using UnityEngine;

namespace Snan.Atmosphere
{
    /// <summary>
    /// Environment integration marker defining the sun's pre-dawn to sunrise rotation arc over the East edge of Ramkund.
    /// </summary>
    public sealed class AtmosphereAnchor : MonoBehaviour
    {
        [Header("Sun Rotation Arc")]
        [SerializeField] private Light directionalLight;
        [SerializeField] private Vector3 startRotation = new Vector3(4f, 75f, 0f);
        [SerializeField] private Vector3 endRotation = new Vector3(26f, 95f, 0f);

        /// <summary>Gets or sets the linked directional light.</summary>
        public Light DirectionalLight
        {
            get => directionalLight;
            set => directionalLight = value;
        }

        /// <summary>Pre-dawn Euler rotation.</summary>
        public Vector3 StartRotation => startRotation;

        /// <summary>Morning sunrise Euler rotation.</summary>
        public Vector3 EndRotation => endRotation;

        /// <summary>
        /// Assigns sun arc parameters from editor setup scripts.
        /// </summary>
        public void Configure(Light dirLight, Vector3 startEuler, Vector3 endEuler)
        {
            directionalLight = dirLight;
            startRotation = startEuler;
            endRotation = endEuler;
        }

        /// <summary>
        /// Computes the interpolated sun rotation for normalized <paramref name="dawnProgress"/> in [0, 1].
        /// </summary>
        public Quaternion EvaluateSunRotation(float dawnProgress)
        {
            float t = Mathf.Clamp01(dawnProgress);
            return Quaternion.Slerp(Quaternion.Euler(startRotation), Quaternion.Euler(endRotation), t);
        }

        private void OnDrawGizmos()
        {
            Vector3 pos = transform.position;
            Gizmos.color = new Color(0.93f, 0.77f, 0.55f, 0.95f);
            Gizmos.DrawWireSphere(pos, 0.45f);

            Vector3 startDir = Quaternion.Euler(startRotation) * Vector3.forward;
            Vector3 endDir = Quaternion.Euler(endRotation) * Vector3.forward;

            Gizmos.color = new Color(0.48f, 0.16f, 0.49f, 0.9f);
            Gizmos.DrawLine(pos, pos - startDir * 2.5f);

            Gizmos.color = new Color(0.98f, 0.80f, 0.35f, 0.95f);
            Gizmos.DrawLine(pos, pos - endDir * 3.0f);
        }

        private void OnValidate()
        {
            if (directionalLight == null)
            {
                Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Include);
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] != null && lights[i].type == LightType.Directional)
                    {
                        directionalLight = lights[i];
                        break;
                    }
                }
            }
        }
    }
}
