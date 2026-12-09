using UnityEngine;

namespace Snan.Atmosphere
{
    /// <summary>
    /// Time-of-day Brahma Muhurat dawn lighting, ambient, fog, skybox, and water tint gradients/curves.
    /// </summary>
    [CreateAssetMenu(menuName = "Snan/Atmosphere/Atmosphere Profile", fileName = "AtmosphereProfile")]
    public sealed class AtmosphereProfile : ScriptableObject
    {
        [Header("Sun & Ambient")]
        public Gradient sunColor = new Gradient();
        public AnimationCurve sunIntensity = AnimationCurve.Linear(0f, 0.25f, 1f, 1.35f);
        public Gradient ambientColor = new Gradient();

        [Header("Fog")]
        public Gradient fogColor = new Gradient();
        public AnimationCurve fogDensity = AnimationCurve.Linear(0f, 0.018f, 1f, 0.005f);

        [Header("Skybox & Water")]
        public AnimationCurve skyboxExposure = AnimationCurve.Linear(0f, 0.45f, 1f, 1.15f);
        public Gradient waterTint = new Gradient();

        private void Reset()
        {
            ApplyDefaultDawnDefaults();
        }

        /// <summary>
        /// Populates default pre-dawn indigo -> rose sunrise -> warm golden morning gradients and curves.
        /// </summary>
        public void ApplyDefaultDawnDefaults()
        {
            sunColor = new Gradient();
            sunColor.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.45f, 0.32f, 0.62f), 0.0f),
                    new GradientColorKey(new Color(0.91f, 0.47f, 0.53f), 0.45f),
                    new GradientColorKey(new Color(0.96f, 0.80f, 0.56f), 0.80f),
                    new GradientColorKey(new Color(1.00f, 0.94f, 0.84f), 1.0f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

            sunIntensity = new AnimationCurve(
                new Keyframe(0.0f, 0.28f),
                new Keyframe(0.45f, 0.65f),
                new Keyframe(0.85f, 1.15f),
                new Keyframe(1.0f, 1.35f));

            ambientColor = new Gradient();
            ambientColor.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.17f, 0.08f, 0.28f), 0.0f),
                    new GradientColorKey(new Color(0.44f, 0.24f, 0.42f), 0.45f),
                    new GradientColorKey(new Color(0.66f, 0.56f, 0.48f), 1.0f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

            fogColor = new Gradient();
            fogColor.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.17f, 0.06f, 0.29f), 0.0f),
                    new GradientColorKey(new Color(0.55f, 0.34f, 0.46f), 0.48f),
                    new GradientColorKey(new Color(0.88f, 0.78f, 0.68f), 1.0f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

            fogDensity = new AnimationCurve(
                new Keyframe(0.0f, 0.016f),
                new Keyframe(0.5f, 0.011f),
                new Keyframe(1.0f, 0.005f));

            skyboxExposure = new AnimationCurve(
                new Keyframe(0.0f, 0.45f),
                new Keyframe(0.5f, 0.80f),
                new Keyframe(1.0f, 1.15f));

            waterTint = new Gradient();
            waterTint.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.75f, 0.78f, 0.90f), 0.0f),
                    new GradientColorKey(new Color(0.98f, 0.86f, 0.88f), 0.50f),
                    new GradientColorKey(Color.white, 1.0f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        }
    }
}
