using System.Collections.Generic;
using UnityEngine;

namespace Snan.Water
{
    /// <summary>
    /// Zero-allocation object pool of 24 animated water ripple quads (<c>Snan/Ripple</c>).
    /// </summary>
    public sealed class RipplePool : MonoBehaviour
    {
        private const int DefaultPoolSize = 24;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private struct RippleInstance
        {
            public Transform Transform;
            public MeshRenderer Renderer;
            public bool Active;
            public float Elapsed;
            public float Duration;
            public float StartScale;
            public float EndScale;
        }

        [SerializeField] private Material rippleMaterial;
        [SerializeField] private Color rippleTint = new Color(0.95f, 0.98f, 1.0f, 0.72f);
        [SerializeField] private int poolSize = DefaultPoolSize;

        private RippleInstance[] _pool;
        private int _cursor;
        private Mesh _quadMesh;
        private MaterialPropertyBlock _mpb;

        /// <summary>Active scene instance of <see cref="RipplePool"/>.</summary>
        public static RipplePool Instance { get; private set; }

        /// <summary>Gets the count of currently active ripple quads.</summary>
        public int ActiveCount
        {
            get
            {
                if (_pool == null) return 0;
                int count = 0;
                for (int i = 0; i < _pool.Length; i++)
                {
                    if (_pool[i].Active) count++;
                }
                return count;
            }
        }

        private void Awake()
        {
            Instance = this;
            InitializePool();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Assigns the ripple material programmatically.
        /// </summary>
        public void Configure(Material mat)
        {
            rippleMaterial = mat;
            if (_pool != null && mat != null)
            {
                for (int i = 0; i < _pool.Length; i++)
                {
                    if (_pool[i].Renderer != null)
                    {
                        _pool[i].Renderer.sharedMaterial = mat;
                    }
                }
            }
        }

        /// <summary>
        /// Spawns a pooled water ripple quad at <paramref name="worldPos"/> expanding to <paramref name="size"/> meters.
        /// </summary>
        /// <param name="worldPos">World position on the water surface.</param>
        /// <param name="size">Target maximum diameter in meters.</param>
        /// <param name="duration">Fade/expansion duration in seconds.</param>
        public void Spawn(Vector3 worldPos, float size = 0.85f, float duration = 1.15f)
        {
            if (_pool == null || _pool.Length == 0)
            {
                InitializePool();
            }

            int idx = AcquireSlot();
            ref RippleInstance inst = ref _pool[idx];
            inst.Active = true;
            inst.Elapsed = 0f;
            inst.Duration = Mathf.Max(0.15f, duration);
            inst.StartScale = Mathf.Max(0.1f, size * 0.18f);
            inst.EndScale = Mathf.Max(inst.StartScale + 0.1f, size);

            inst.Transform.position = worldPos + new Vector3(0f, 0.015f, 0f);
            inst.Transform.localScale = new Vector3(inst.StartScale, inst.StartScale, 1f);
            inst.Renderer.enabled = true;
            ApplyColor(inst.Renderer, rippleTint);
        }

        private void Update()
        {
            if (_pool == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].Active)
                {
                    continue;
                }

                ref RippleInstance inst = ref _pool[i];
                inst.Elapsed += dt;
                float t = Mathf.Clamp01(inst.Elapsed / inst.Duration);
                if (t >= 1f)
                {
                    inst.Active = false;
                    inst.Renderer.enabled = false;
                    continue;
                }

                float easeOut = 1f - (1f - t) * (1f - t);
                float scale = Mathf.Lerp(inst.StartScale, inst.EndScale, easeOut);
                inst.Transform.localScale = new Vector3(scale, scale, 1f);

                Color c = rippleTint;
                c.a = rippleTint.a * (1f - t) * (1f - t);
                ApplyColor(inst.Renderer, c);
            }
        }

        private int AcquireSlot()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                int idx = (_cursor + i) % _pool.Length;
                if (!_pool[idx].Active)
                {
                    _cursor = (idx + 1) % _pool.Length;
                    return idx;
                }
            }

            int fallback = _cursor;
            _cursor = (_cursor + 1) % _pool.Length;
            return fallback;
        }

        private void ApplyColor(MeshRenderer rend, Color c)
        {
            _mpb.SetColor(ColorId, c);
            rend.SetPropertyBlock(_mpb);
        }

        private void InitializePool()
        {
            if (_pool != null)
            {
                return;
            }

            _mpb = new MaterialPropertyBlock();
            _quadMesh = CreateUnitQuadMesh();
            int count = Mathf.Clamp(poolSize, 8, 64);
            _pool = new RippleInstance[count];

            Material mat = rippleMaterial;
            if (mat == null)
            {
                Shader s = Shader.Find("Snan/Ripple") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (s != null)
                {
                    mat = new Material(s);
                }
            }

            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("Ripple_" + i);
                go.transform.SetParent(transform, false);
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                MeshFilter mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _quadMesh;

                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.enabled = false;

                _pool[i] = new RippleInstance
                {
                    Transform = go.transform,
                    Renderer = mr,
                    Active = false
                };
            }
        }

        private static Mesh CreateUnitQuadMesh()
        {
            Mesh mesh = new Mesh { name = "SnanRippleQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
