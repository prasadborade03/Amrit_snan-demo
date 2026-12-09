using Snan.Core;
using UnityEngine;

namespace Snan.Water
{
    /// <summary>
    /// Pooled particle splash spawner for small contact splashes, large dip splashes, and head droplets.
    /// Zero runtime allocations during <see cref="Play"/>.
    /// </summary>
    public sealed class SplashVFX : MonoBehaviour
    {
        [SerializeField] private ParticleSystem smallSplashPrefab;
        [SerializeField] private ParticleSystem largeSplashPrefab;
        [SerializeField] private ParticleSystem dropletsHeadPrefab;
        [SerializeField] private int instancesPerType = 4;

        private ParticleSystem[] _smallPool;
        private ParticleSystem[] _largePool;
        private ParticleSystem[] _headPool;
        private int _smallCursor;
        private int _largeCursor;
        private int _headCursor;

        /// <summary>Active scene instance of <see cref="SplashVFX"/>.</summary>
        public static SplashVFX Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            PrewarmPools();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Assigns splash particle prefabs programmatically from setup tools.
        /// </summary>
        public void Configure(ParticleSystem small, ParticleSystem large, ParticleSystem headDroplets)
        {
            smallSplashPrefab = small;
            largeSplashPrefab = large;
            dropletsHeadPrefab = headDroplets;
        }

        /// <summary>
        /// Plays a pooled particle splash of <paramref name="type"/> at <paramref name="position"/>.
        /// </summary>
        /// <param name="type">Splash preset type.</param>
        /// <param name="position">World-space emission position.</param>
        public void Play(SplashType type, Vector3 position)
        {
            ParticleSystem ps = null;
            switch (type)
            {
                case SplashType.Small:
                    ps = NextFromPool(_smallPool, ref _smallCursor);
                    break;
                case SplashType.Large:
                    ps = NextFromPool(_largePool, ref _largeCursor);
                    break;
                case SplashType.DropletsHead:
                    ps = NextFromPool(_headPool, ref _headCursor);
                    break;
            }

            if (ps == null)
            {
                return;
            }

            ps.transform.position = position;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play(true);
        }

        private void PrewarmPools()
        {
            int count = Mathf.Clamp(instancesPerType, 1, 12);
            _smallPool = CreatePool(smallSplashPrefab, "SplashSmall", count, 18, 1.4f, 0.04f);
            _largePool = CreatePool(largeSplashPrefab, "SplashLarge", count, 36, 2.5f, 0.07f);
            _headPool = CreatePool(dropletsHeadPrefab, "DropletsHead", count, 14, 0.8f, 0.025f);
        }

        private ParticleSystem[] CreatePool(ParticleSystem prefab, string label, int count, int burstCount, float speed, float size)
        {
            ParticleSystem[] pool = new ParticleSystem[count];
            for (int i = 0; i < count; i++)
            {
                ParticleSystem ps;
                if (prefab != null)
                {
                    ps = Instantiate(prefab, transform);
                    ps.name = label + "_" + i;
                }
                else
                {
                    ps = CreateFallbackParticleSystem(label + "_" + i, burstCount, speed, size);
                }

                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                pool[i] = ps;
            }

            return pool;
        }

        private ParticleSystem CreateFallbackParticleSystem(string goName, int burstCount, float speed, float size)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = size;
            main.gravityModifier = 0.85f;
            main.startColor = new Color(0.88f, 0.96f, 1.0f, 0.78f);
            main.maxParticles = burstCount + 8;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.18f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystemRenderer rend = go.GetComponent<ParticleSystemRenderer>();
            Shader urpParticles = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (urpParticles != null)
            {
                Material m = new Material(urpParticles);
                m.color = new Color(0.9f, 0.97f, 1f, 0.75f);
                rend.sharedMaterial = m;
            }

            return ps;
        }

        private static ParticleSystem NextFromPool(ParticleSystem[] pool, ref int cursor)
        {
            if (pool == null || pool.Length == 0)
            {
                return null;
            }

            ParticleSystem ps = pool[cursor];
            cursor = (cursor + 1) % pool.Length;
            return ps;
        }
    }
}
