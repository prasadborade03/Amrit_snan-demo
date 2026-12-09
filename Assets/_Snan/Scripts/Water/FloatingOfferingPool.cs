using System.Collections.Generic;
using UnityEngine;

namespace Snan.Water
{
    /// <summary>
    /// Lightweight object pool for <see cref="FloatingOffering"/> instances (diyas / flowers)
    /// preventing runtime allocations during repeated Deepdaan replays.
    /// </summary>
    public sealed class FloatingOfferingPool : MonoBehaviour
    {
        [SerializeField] private FloatingOffering offeringPrefab;
        [SerializeField, Range(1, 32)] private int prewarmCount = 8;
        [SerializeField, Min(1)] private int maxPoolSize = 16;

        private readonly Stack<FloatingOffering> _available = new Stack<FloatingOffering>(16);
        private readonly List<FloatingOffering> _active = new List<FloatingOffering>(16);
        private bool _prewarmed;

        /// <summary>Gets the active scene instance of <see cref="FloatingOfferingPool"/>.</summary>
        public static FloatingOfferingPool Instance { get; private set; }

        /// <summary>Gets the number of offerings currently floating in the water.</summary>
        public int ActiveCount => _active.Count;

        /// <summary>Gets the number of inactive offerings currently ready in the pool.</summary>
        public int PooledCount => _available.Count;

        /// <summary>Gets the assigned offering prefab.</summary>
        public FloatingOffering OfferingPrefab => offeringPrefab;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            Prewarm();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Programmatically assigns the offering prefab and pool sizing.
        /// </summary>
        public void Configure(FloatingOffering prefab, int prewarm = 8, int maxSize = 16)
        {
            offeringPrefab = prefab;
            prewarmCount = Mathf.Clamp(prewarm, 1, 32);
            maxPoolSize = Mathf.Max(prewarmCount, maxSize);
            if (_prewarmed && _available.Count == 0 && _active.Count == 0)
            {
                _prewarmed = false;
            }
        }

        /// <summary>
        /// Pre-instantiates <see cref="prewarmCount"/> inactive offerings into the pool.
        /// </summary>
        public void Prewarm()
        {
            if (_prewarmed)
            {
                return;
            }

            _prewarmed = true;
            int target = Mathf.Clamp(prewarmCount, 1, maxPoolSize);
            for (int i = 0; i < target; i++)
            {
                FloatingOffering instance = CreateInstance(i);
                instance.gameObject.SetActive(false);
                _available.Push(instance);
            }
        }

        /// <summary>
        /// Spawns or recycles a pooled <see cref="FloatingOffering"/> and launches it at <paramref name="worldPos"/>.
        /// </summary>
        public FloatingOffering Spawn(Vector3 worldPos, IWaterSurface surface = null)
        {
            Prewarm();

            FloatingOffering offering = null;
            while (_available.Count > 0 && offering == null)
            {
                offering = _available.Pop();
            }

            if (offering == null)
            {
                int total = _active.Count + _available.Count;
                if (total < maxPoolSize)
                {
                    offering = CreateInstance(total);
                }
                else if (_active.Count > 0)
                {
                    // Recycle oldest active offering so maxPoolSize is never exceeded.
                    offering = _active[0];
                    _active.RemoveAt(0);
                }
            }

            if (offering == null)
            {
                return null;
            }

            if (!_active.Contains(offering))
            {
                _active.Add(offering);
            }

            offering.SetPool(this);
            offering.Launch(worldPos, surface);
            return offering;
        }

        /// <summary>
        /// Returns <paramref name="offering"/> to the pool and deactivates it cleanly.
        /// </summary>
        public void Release(FloatingOffering offering)
        {
            if (offering == null)
            {
                return;
            }

            _active.Remove(offering);
            offering.ResetStateForPool();
            if (!_available.Contains(offering))
            {
                _available.Push(offering);
            }
        }

        /// <summary>
        /// Returns all currently active offerings to the pool.
        /// </summary>
        public void ReleaseAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                FloatingOffering item = _active[i];
                if (item != null)
                {
                    item.ResetStateForPool();
                    if (!_available.Contains(item))
                    {
                        _available.Push(item);
                    }
                }
            }

            _active.Clear();
        }

        private FloatingOffering CreateInstance(int index)
        {
            FloatingOffering instance;
            if (offeringPrefab != null)
            {
                instance = Instantiate(offeringPrefab, transform);
                instance.name = offeringPrefab.name + "_" + index;
            }
            else
            {
                instance = CreateFallbackOffering(index);
            }

            instance.SetPool(this);
            return instance;
        }

        private FloatingOffering CreateFallbackOffering(int index)
        {
            GameObject go = new GameObject("FloatingDiyaFallback_" + index);
            go.transform.SetParent(transform, false);

            GameObject bowl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bowl.name = "Bowl";
            bowl.transform.SetParent(go.transform, false);
            bowl.transform.localScale = new Vector3(0.22f, 0.03f, 0.22f);
            Collider col = bowl.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);

            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Flame";
            flame.transform.SetParent(go.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            flame.transform.localScale = new Vector3(0.045f, 0.075f, 0.045f);
            Collider flameCol = flame.GetComponent<Collider>();
            if (flameCol != null) DestroyImmediate(flameCol);

            GameObject lightGo = new GameObject("FlameLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            Light lightComp = lightGo.AddComponent<Light>();
            lightComp.type = LightType.Point;
            lightComp.range = 2.4f;
            lightComp.intensity = 1.4f;
            lightComp.color = new Color(1.0f, 0.68f, 0.25f, 1f);
            lightComp.shadows = LightShadows.None;

            FloatingOffering offering = go.AddComponent<FloatingOffering>();
            offering.Configure(lightComp);
            return offering;
        }
    }
}
