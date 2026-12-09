using UnityEngine;

namespace Snan.Water
{
    /// <summary>
    /// Copies <see cref="WaterZone"/> flow, wave, and tint parameters into a <see cref="Renderer"/>'s
    /// <see cref="MaterialPropertyBlock"/> for <c>Snan/Water</c>.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class WaterSurfaceBinder : MonoBehaviour
    {
        private static readonly int FlowDirId = Shader.PropertyToID("_FlowDir");
        private static readonly int ShallowColorId = Shader.PropertyToID("_ShallowColor");
        private static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");
        private static readonly int UndersideColorId = Shader.PropertyToID("_UndersideColor");
        private static readonly int WaveAmpId = Shader.PropertyToID("_WaveAmp");
        private static readonly int WaveFreqId = Shader.PropertyToID("_WaveFreq");

        [SerializeField] private WaterZone waterZone;
        [SerializeField] private Renderer targetRenderer;

        private MaterialPropertyBlock _mpb;

        private void Awake()
        {
            ApplyToMaterialBlock();
        }

        private void OnEnable()
        {
            ApplyToMaterialBlock();
        }

        /// <summary>
        /// Assigns references from editor setup scripts.
        /// </summary>
        public void Configure(WaterZone zone, Renderer rend = null)
        {
            waterZone = zone;
            targetRenderer = rend != null ? rend : GetComponent<Renderer>();
            ApplyToMaterialBlock();
        }

        /// <summary>
        /// Pushes current <see cref="WaterZone"/> values to the renderer's <see cref="MaterialPropertyBlock"/>.
        /// </summary>
        public void ApplyToMaterialBlock()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<Renderer>();
            }

            if (targetRenderer == null || waterZone == null)
            {
                return;
            }

            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            targetRenderer.GetPropertyBlock(_mpb);
            Vector2 flow = waterZone.GetFlow(transform.position);
            _mpb.SetVector(FlowDirId, new Vector4(flow.x, flow.y, 0f, 0f));
            _mpb.SetColor(ShallowColorId, waterZone.ShallowColor);
            _mpb.SetColor(DeepColorId, waterZone.DeepColor);
            _mpb.SetColor(UndersideColorId, waterZone.UndersideColor);
            _mpb.SetFloat(WaveAmpId, waterZone.WaveAmplitude);
            _mpb.SetFloat(WaveFreqId, waterZone.WaveFrequency);
            targetRenderer.SetPropertyBlock(_mpb);
        }

        private void OnDrawGizmos()
        {
            MeshFilter mf = GetComponent<MeshFilter>();
            Vector3 size = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.size : new Vector3(10f, 0.05f, 10f);
            Gizmos.color = new Color(0.25f, 0.82f, 0.90f, 0.5f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(size.x, 0.05f, size.z));
        }

        private void OnValidate()
        {
            Renderer rend = GetComponent<Renderer>();
            if (rend != null && rend.sharedMaterial == null)
            {
                Debug.LogWarning("[SnanWater] WaterSurface '" + name + "' is missing a water Material.", this);
            }

            int waterLayer = LayerMask.NameToLayer("Water");
            if (waterLayer >= 0 && gameObject.layer != waterLayer)
            {
                Debug.LogWarning("[SnanWater] WaterSurface '" + name + "' should be on the 'Water' layer.", this);
            }
        }
    }
}
