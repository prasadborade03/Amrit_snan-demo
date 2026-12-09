using System;

namespace Snan.Core
{
    /// <summary>
    /// Supported UI and narration languages for Amrit Snan.
    /// </summary>
    public enum LanguageId
    {
        /// <summary>English (code <c>en</c>).</summary>
        English = 0,
        /// <summary>Hindi (code <c>hi</c>).</summary>
        Hindi = 1,
        /// <summary>Marathi (code <c>mr</c>).</summary>
        Marathi = 2
    }

    /// <summary>
    /// High-level experience flow states managed by <see cref="ExperienceStateMachine"/>.
    /// Pause is handled as an overlay flag rather than an experience state.
    /// </summary>
    public enum ExperienceState
    {
        /// <summary>Initial boot and service initialization.</summary>
        Boot = 0,
        /// <summary>First-launch or manual language selection screen.</summary>
        LanguageSelect = 1,
        /// <summary>Main title menu.</summary>
        MainMenu = 2,
        /// <summary>Selector for odd dip count (3, 5, or 7).</summary>
        DipCountPicker = 3,
        /// <summary>Dawn arrival / introductory narration sequence.</summary>
        Intro = 4,
        /// <summary>Unscripted exploration along the ghat.</summary>
        FreeRoam = 5,
        /// <summary>Guided Amrit Snan ritual steps.</summary>
        Ritual = 6,
        /// <summary>Post-ritual reflection and cultural cards.</summary>
        Outro = 7,
        /// <summary>Credits and disclaimer screen.</summary>
        Credits = 8
    }

    /// <summary>
    /// Active physical input scheme detected by the input router.
    /// </summary>
    public enum InputScheme
    {
        /// <summary>Keyboard and mouse (flat-screen default).</summary>
        KeyboardMouse = 0,
        /// <summary>Standard dual-stick gamepad.</summary>
        Gamepad = 1,
        /// <summary>XR tracked controllers.</summary>
        XR = 2
    }

    /// <summary>
    /// Graphics quality tiers.
    /// </summary>
    public enum QualityPreset
    {
        /// <summary>Lowest graphics tier for constrained devices.</summary>
        Low = 0,
        /// <summary>Balanced default graphics tier.</summary>
        Medium = 1,
        /// <summary>Highest graphics tier.</summary>
        High = 2
    }

    /// <summary>
    /// Subtitle font size presets.
    /// </summary>
    public enum SubtitleSize
    {
        /// <summary>Small subtitles.</summary>
        Small = 0,
        /// <summary>Medium subtitles (default).</summary>
        Medium = 1,
        /// <summary>Large subtitles.</summary>
        Large = 2
    }

    /// <summary>
    /// Rendering backend used by localized text components.
    /// </summary>
    public enum TextBackend
    {
        /// <summary>TextMeshPro SDF text rendering.</summary>
        Tmp = 0,
        /// <summary>Pre-rendered PNG sprite text rendering (Gate-0 Devanagari fallback).</summary>
        Prebaked = 1
    }

    /// <summary>
    /// XR turning mode.
    /// </summary>
    public enum TurnStyle
    {
        /// <summary>Snap turning (30 degrees).</summary>
        Snap = 0,
        /// <summary>Continuous smooth turning.</summary>
        Smooth = 1
    }

    /// <summary>
    /// XR locomotion mode.
    /// </summary>
    public enum LocomotionMode
    {
        /// <summary>Continuous smooth locomotion.</summary>
        Smooth = 0,
        /// <summary>Point-and-teleport locomotion.</summary>
        Teleport = 1
    }

    /// <summary>
    /// Dominant XR controller hand.
    /// </summary>
    public enum DominantHand
    {
        /// <summary>Right-hand dominant (default).</summary>
        Right = 0,
        /// <summary>Left-hand dominant.</summary>
        Left = 1
    }

    /// <summary>
    /// Target controller hand(s) for haptic feedback.
    /// </summary>
    public enum HandSide
    {
        /// <summary>Left controller.</summary>
        Left = 0,
        /// <summary>Right controller.</summary>
        Right = 1,
        /// <summary>Both left and right controllers.</summary>
        Both = 2
    }

    /// <summary>
    /// Named sensory haptic feedback presets (Master Doc §9.3).
    /// </summary>
    public enum HapticPreset
    {
        /// <summary>Hand breaks the water surface (0.6 amp, 0.08 s).</summary>
        SurfaceBreak = 0,
        /// <summary>Periodic gentle wading footstep pulse.</summary>
        Wade = 1,
        /// <summary>Dip entry into the river (0.8 amp, 0.15 s both hands).</summary>
        DipEnter = 2,
        /// <summary>Dip emergence from the river (0.5 amp, 0.10 s).</summary>
        DipExit = 3,
        /// <summary>Ceremonial conch swell moment.</summary>
        Conch = 4
    }

    /// <summary>
    /// Pooled splash particle effect types.
    /// </summary>
    public enum SplashType
    {
        /// <summary>Small splash for feet or hands.</summary>
        Small = 0,
        /// <summary>Large splash for dip entry and emergence.</summary>
        Large = 1,
        /// <summary>Head water droplets for touch-water-to-head.</summary>
        DropletsHead = 2
    }

    /// <summary>
    /// User-selected play mode preference on the Main Menu.
    /// </summary>
    public enum PlayModePreference
    {
        /// <summary>Flat-screen WASD + mouse / gamepad mode.</summary>
        Flat = 0,
        /// <summary>6DoF XR headset mode.</summary>
        VR = 1
    }

    /// <summary>
    /// Conversion helpers for <see cref="LanguageId"/> ISO language codes.
    /// </summary>
    public static class LanguageIdExtensions
    {
        /// <summary>
        /// Converts a <see cref="LanguageId"/> value to its lowercase ISO 639-1 code (<c>en</c>, <c>hi</c>, or <c>mr</c>).
        /// </summary>
        /// <param name="language">The language identifier.</param>
        /// <returns>The two-letter language code.</returns>
        public static string ToCode(this LanguageId language)
        {
            switch (language)
            {
                case LanguageId.Hindi:
                    return "hi";
                case LanguageId.Marathi:
                    return "mr";
                default:
                    return "en";
            }
        }

        /// <summary>
        /// Parses a language or locale string (e.g., <c>hi</c>, <c>hi-IN</c>, <c>mr</c>, <c>en-US</c>) into a <see cref="LanguageId"/>.
        /// </summary>
        /// <param name="code">The locale or two-letter code string.</param>
        /// <param name="language">The resolved language, or <see cref="LanguageId.English"/> when unrecognized.</param>
        /// <returns><c>true</c> if the code matched a supported language; otherwise <c>false</c>.</returns>
        public static bool TryParseCode(string code, out LanguageId language)
        {
            if (!string.IsNullOrEmpty(code))
            {
                if (code.StartsWith("hi", StringComparison.OrdinalIgnoreCase))
                {
                    language = LanguageId.Hindi;
                    return true;
                }

                if (code.StartsWith("mr", StringComparison.OrdinalIgnoreCase))
                {
                    language = LanguageId.Marathi;
                    return true;
                }

                if (code.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                {
                    language = LanguageId.English;
                    return true;
                }
            }

            language = LanguageId.English;
            return false;
        }
    }
}
