using System.IO;
using Snan.Atmosphere;
using Snan.Ritual;
using UnityEditor;
using UnityEngine;

namespace Snan.Editor
{
    /// <summary>
    /// Creates and wires all 10 <see cref="RitualStepSO"/> assets, <c>RitualSequence.asset</c>,
    /// and <c>AtmosphereProfile.asset</c> under <c>Assets/_Snan/Data/</c>.
    /// </summary>
    public static class SnanRitualDataCreator
    {
        private const string LogPrefix = "[SnanRitualData] ";
        public const string RitualDataDir = "Assets/_Snan/Data/Ritual";
        public const string AtmosphereDataDir = "Assets/_Snan/Data/Atmosphere";
        public const string SequenceAssetPath = RitualDataDir + "/RitualSequence.asset";
        public const string AtmosphereProfilePath = AtmosphereDataDir + "/AtmosphereProfile.asset";
        public const string MantraWavPath = "Assets/_Snan/Audio/Mantras/SNAAN_MANTRA_-_Gange_Cha_Yamune_Chaiva_-_Mantra_to_Chant_Before_Bathing_for_Good_Health_and_Purity.wav";

        /// <summary>
        /// Creates or updates all 10 <see cref="RitualStepSO"/> assets, <c>RitualSequence.asset</c>,
        /// and <c>AtmosphereProfile.asset</c>.
        /// </summary>
        [MenuItem("Snan/Setup/Create Ritual Data", priority = 136)]
        public static RitualSequenceSO CreateAllRitualData()
        {
            Directory.CreateDirectory(RitualDataDir);
            Directory.CreateDirectory(AtmosphereDataDir);

            AudioClip mantraClip = AssetDatabase.LoadAssetAtPath<AudioClip>(MantraWavPath);
            if (mantraClip == null)
            {
                Debug.LogWarning(LogPrefix + "Mantra audio clip not found at: " + MantraWavPath);
            }

            RitualStepSO s1 = CreateOrUpdateStep("Step_01_arrival", "arrival", "step.arrival.title", "step.arrival.instr",
                "", RitualCompletionType.Timer, holdSec: 0f, duration: 4.0f, dawnTarget: 0.08f, optional: true,
                xrGesture: "Walk to ghat steps", chimeCue: "conch", voKey: "vo.arrival");

            RitualStepSO s2 = CreateOrUpdateStep("Step_02_pranam", "pranam", "step.pranam.title", "step.pranam.instr",
                "pranam", RitualCompletionType.Anchor, holdSec: 0f, duration: 0f, dawnTarget: 0.16f, optional: false,
                xrGesture: "Press trigger or bow at marker", chimeCue: "", voKey: "vo.pranam");

            RitualStepSO s3 = CreateOrUpdateStep("Step_03_sankalp", "sankalp", "step.sankalp.title", "step.sankalp.instr",
                "sankalp", RitualCompletionType.HoldAnchor, holdSec: 2.0f, duration: 0f, dawnTarget: 0.25f, optional: false,
                xrGesture: "Hold trigger 2s", chimeCue: "temple_bell", voKey: "vo.sankalp");

            RitualStepSO s4 = CreateOrUpdateStep("Step_04_enter", "enter", "step.enter.title", "step.enter.instr",
                "enter", RitualCompletionType.EnterWater, holdSec: 0f, duration: 0f, dawnTarget: 0.36f, optional: false,
                xrGesture: "Walk down steps into river", chimeCue: "", voKey: "vo.enter");

            RitualStepSO s5 = CreateOrUpdateStep("Step_05_sprinkle", "sprinkle", "step.sprinkle.title", "step.sprinkle.instr",
                "dip", RitualCompletionType.HoldAnchor, holdSec: 1.5f, duration: 0f, dawnTarget: 0.48f, optional: false,
                xrGesture: "Dip hand and raise above head", chimeCue: "", voKey: "vo.sprinkle");

            RitualStepSO s6 = CreateOrUpdateStep("Step_06_mantra", "mantra", "step.mantra.title", "step.mantra.instr",
                "", RitualCompletionType.MantraFinished, holdSec: 0f, duration: 8.0f, dawnTarget: 0.58f, optional: false,
                xrGesture: "Listen / Skip with Trigger", chimeCue: "", voKey: "vo.mantra",
                mantraId: "snan", mantraClip: mantraClip,
                devanagari: MantraPlayer.DefaultSnanDevanagari,
                transliteration: MantraPlayer.DefaultSnanTransliteration,
                meaningKey: "mantra.snan.meaning");

            RitualStepSO s7 = CreateOrUpdateStep("Step_07_dips", "dips", "step.dips.title", "step.dips.instr",
                "dip", RitualCompletionType.DipCount, holdSec: 0f, duration: 0f, dawnTarget: 0.72f, optional: false,
                xrGesture: "6DoF physical head-lowering below surface or A", chimeCue: "", voKey: "vo.dips");

            RitualStepSO s8 = CreateOrUpdateStep("Step_08_arghya", "arghya", "step.arghya.title", "step.arghya.instr",
                "arghya", RitualCompletionType.HoldAnchor, holdSec: 2.0f, duration: 0f, dawnTarget: 0.85f, optional: false,
                xrGesture: "Face East and raise both palms", chimeCue: "", voKey: "vo.arghya",
                mantraId: "arghya",
                devanagari: "ॐ सूर्याय नमः",
                transliteration: "Om Suryaya Namah");

            RitualStepSO s9 = CreateOrUpdateStep("Step_09_deepdaan", "deepdaan", "step.deepdaan.title", "step.deepdaan.instr",
                "deepdaan", RitualCompletionType.Anchor, holdSec: 0f, duration: 0f, dawnTarget: 0.94f, optional: true,
                xrGesture: "Grab diya and release on water", chimeCue: "", voKey: "vo.deepdaan");

            RitualStepSO s10 = CreateOrUpdateStep("Step_10_exit", "exit", "step.exit.title", "step.exit.instr",
                "", RitualCompletionType.ExitWater, holdSec: 0f, duration: 3.0f, dawnTarget: 1.0f, optional: false,
                xrGesture: "Walk calmly back up ghat steps", chimeCue: "temple_bell", voKey: "vo.exit");

            RitualSequenceSO seq = AssetDatabase.LoadAssetAtPath<RitualSequenceSO>(SequenceAssetPath);
            if (seq == null)
            {
                seq = ScriptableObject.CreateInstance<RitualSequenceSO>();
                AssetDatabase.CreateAsset(seq, SequenceAssetPath);
            }

            seq.Configure(
                new[] { s1, s2, s3, s4, s5, s6, s7, s8, s9, s10 },
                dipCompleteCueId: "temple_bell",
                dipCompleteSubtitleKey: "vo.dips_complete",
                dipCompleteClip: null);
            EditorUtility.SetDirty(seq);

            EnsureAtmosphereProfile();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "[PASS] Created 10 RitualStepSO assets, RitualSequence.asset (mantra wired=" + (mantraClip != null) + "), and AtmosphereProfile.asset.");
            return seq;
        }

        /// <summary>
        /// Loads or creates <c>Assets/_Snan/Data/Atmosphere/AtmosphereProfile.asset</c>.
        /// </summary>
        public static AtmosphereProfile EnsureAtmosphereProfile()
        {
            Directory.CreateDirectory(AtmosphereDataDir);
            AtmosphereProfile profile = AssetDatabase.LoadAssetAtPath<AtmosphereProfile>(AtmosphereProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<AtmosphereProfile>();
                profile.ApplyDefaultDawnDefaults();
                AssetDatabase.CreateAsset(profile, AtmosphereProfilePath);
            }
            else if (profile.sunColor == null || profile.sunColor.colorKeys.Length < 2)
            {
                profile.ApplyDefaultDawnDefaults();
                EditorUtility.SetDirty(profile);
            }

            return profile;
        }

        private static RitualStepSO CreateOrUpdateStep(
            string assetFileName,
            string id,
            string titleKey,
            string instrKey,
            string anchorId,
            RitualCompletionType completion,
            float holdSec,
            float duration,
            float dawnTarget,
            bool optional,
            string xrGesture,
            string chimeCue,
            string voKey,
            string mantraId = "",
            AudioClip mantraClip = null,
            string devanagari = "",
            string transliteration = "",
            string meaningKey = "mantra.snan.meaning")
        {
            string path = RitualDataDir + "/" + assetFileName + ".asset";
            RitualStepSO step = AssetDatabase.LoadAssetAtPath<RitualStepSO>(path);
            if (step == null)
            {
                step = ScriptableObject.CreateInstance<RitualStepSO>();
                AssetDatabase.CreateAsset(step, path);
            }

            step.Configure(
                stepId: id,
                title: titleKey,
                instruction: instrKey,
                targetAnchorId: anchorId,
                completionType: completion,
                holdSec: holdSec,
                stepDuration: duration,
                targetDawn: dawnTarget,
                isOptional: optional,
                gesture: xrGesture,
                chimeCue: chimeCue,
                voSubtitleKey: voKey,
                mantraIdentifier: mantraId,
                mantraAudio: mantraClip,
                devanagari: devanagari,
                transliteration: transliteration,
                meaningKey: meaningKey);

            EditorUtility.SetDirty(step);
            return step;
        }
    }
}
