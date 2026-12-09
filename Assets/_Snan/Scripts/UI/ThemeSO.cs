using TMPro;
using UnityEngine;

namespace Snan.UI
{
    /// <summary>
    /// Visual design-system theme holding Master Doc §10.3 colors, procedural/SVG sprites, fonts, spacing, and animation timings.
    /// </summary>
    [CreateAssetMenu(menuName = "Snan/UI/Theme", fileName = "SnanDefaultTheme")]
    public sealed class ThemeSO : ScriptableObject
    {
        [Header("Amrit Snan Palette")]
        /// <summary>Primary buttons and accent (#7B297D).</summary>
        public Color saffron = new Color(0.482f, 0.161f, 0.490f, 1f);
        /// <summary>Hover, rose accent, and glow highlight (#E87888).</summary>
        public Color saffronLight = new Color(0.910f, 0.471f, 0.533f, 1f);
        /// <summary>Secondary wine-rose accent for alerts and contrast labels (#8E244D).</summary>
        public Color kumkum = new Color(0.557f, 0.141f, 0.302f, 1f);
        /// <summary>Warm gold/cream accents &amp; borders (#EEC48B).</summary>
        public Color sandalwood = new Color(0.933f, 0.769f, 0.545f, 1f);
        /// <summary>Borders, ornaments, and brass highlight (#EEC48B).</summary>
        public Color brass = new Color(0.933f, 0.769f, 0.545f, 1f);
        /// <summary>Dark panel / overlay background (#2B0549).</summary>
        public Color indigoDawn = new Color(0.169f, 0.020f, 0.286f, 1f);
        /// <summary>Water-related accents (#2F6F73).</summary>
        public Color riverTeal = new Color(0.184f, 0.435f, 0.451f, 1f);
        /// <summary>Dark readable ink on light surfaces (#2B0549).</summary>
        public Color ink = new Color(0.169f, 0.020f, 0.286f, 1f);
        /// <summary>Light readable text &amp; parchment-light surface (#EAE8E5).</summary>
        public Color creamText = new Color(0.918f, 0.910f, 0.898f, 1f);

        [Header("Sprites")]
        /// <summary>Rounded 9-slice parchment panel sprite.</summary>
        public Sprite parchmentPanel;
        /// <summary>9-slice brass border / corner bracket frame sprite.</summary>
        public Sprite brassFrame;
        /// <summary>Torana temple-arch header motif sprite.</summary>
        public Sprite toranaArch;
        /// <summary>Lotus rosette selection highlight / loader sprite.</summary>
        public Sprite lotusRosette;
        /// <summary>Lit diya icon sprite.</summary>
        public Sprite diyaLit;
        /// <summary>Unlit diya icon sprite.</summary>
        public Sprite diyaUnlit;
        /// <summary>Radial hold ring sprite.</summary>
        public Sprite holdRing;

        [Header("Fonts (Optional until imported)")]
        /// <summary>Display / title font asset.</summary>
        public TMP_FontAsset displayFont;
        /// <summary>UI body font asset.</summary>
        public TMP_FontAsset bodyFont;
        /// <summary>Mantra Devanagari font asset.</summary>
        public TMP_FontAsset mantraFont;

        [Header("Layout & Timing")]
        /// <summary>Minimum touch/click target height in reference pixels.</summary>
        public float minTargetSize = 48f;
        /// <summary>Standard panel padding in reference pixels.</summary>
        public float panelPadding = 24f;
        /// <summary>Standard element spacing in reference pixels.</summary>
        public float itemSpacing = 12f;
        /// <summary>Calm UI transition duration in seconds (150-250 ms).</summary>
        [Range(0.15f, 0.25f)] public float transitionDuration = 0.20f;

        /// <summary>
        /// Returns the transition duration in seconds, collapsing to 0 when <paramref name="reduceMotion"/> is enabled.
        /// </summary>
        /// <param name="reduceMotion">Accessibility ReduceMotion toggle state.</param>
        /// <returns>Duration in seconds.</returns>
        public float GetFadeDuration(bool reduceMotion)
        {
            return reduceMotion ? 0f : Mathf.Clamp(transitionDuration, 0.15f, 0.25f);
        }
    }
}
