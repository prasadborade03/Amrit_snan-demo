using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Snan.Editor
{
    /// <summary>
    /// Procedurally synthesizes placeholder mono PCM-16 WAV clips into <c>Assets/_Snan/Audio/</c>
    /// so river stem-pairs, underwater rumble, bells, conch, footsteps, splashes, and UI clicks can be tested immediately.
    /// All generated files are marked in <c>docs/CREDITS.md</c> as DO NOT SHIP placeholders.
    /// </summary>
    public static class SnanAudioPlaceholderGenerator
    {
        private const string LogPrefix = "[SnanAudioGen] ";
        private const int SampleRate = 22050;

        /// <summary>
        /// Generates all placeholder WAV clips under <c>Assets/_Snan/Audio/</c>.
        /// </summary>
        [MenuItem("Snan/Audio/Generate Placeholders", priority = 220)]
        public static void GenerateAllPlaceholders()
        {
            GenerateLoopingNoise("Assets/_Snan/Audio/Ambience/River_Dry.wav", 4.0f, lowpassCutoffRatio: 0.35f, amplitude: 0.28f, seed: 101);
            GenerateLoopingNoise("Assets/_Snan/Audio/Ambience/River_Muffled.wav", 4.0f, lowpassCutoffRatio: 0.045f, amplitude: 0.32f, seed: 101);
            GenerateUnderwaterRumble("Assets/_Snan/Audio/Ambience/Underwater_Rumble.wav", 3.0f);

            GenerateTanpuraDrone("Assets/_Snan/Audio/Music/Tanpura_Drone.wav", 4.0f);

            GenerateTempleBell("Assets/_Snan/Audio/SFX/Temple_Bell.wav", 2.0f);
            GenerateConch("Assets/_Snan/Audio/SFX/Conch_Placeholder.wav", 2.5f);
            GenerateFootstep("Assets/_Snan/Audio/SFX/Footstep_DryStone.wav", 0.16f, isWet: false, isWade: false, seed: 201);
            GenerateFootstep("Assets/_Snan/Audio/SFX/Footstep_WetStone.wav", 0.22f, isWet: true, isWade: false, seed: 202);
            GenerateFootstep("Assets/_Snan/Audio/SFX/Footstep_Wade.wav", 0.34f, isWet: true, isWade: true, seed: 203);
            GenerateSplash("Assets/_Snan/Audio/SFX/Splash_Small.wav", 0.45f, heavy: false, seed: 301);
            GenerateSplash("Assets/_Snan/Audio/SFX/Splash_Large.wav", 0.85f, heavy: true, seed: 302);
            GenerateUiClick("Assets/_Snan/Audio/SFX/UI_Click.wav", 0.08f);

            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "[PASS] Generated 12 procedural placeholder WAV clips in Assets/_Snan/Audio/.");
        }

        private static void GenerateLoopingNoise(string path, float seconds, float lowpassCutoffRatio, float amplitude, int seed)
        {
            int count = Mathf.RoundToInt(seconds * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(seed);

            float lp = 0f;
            float lp2 = 0f;
            float alpha = Mathf.Clamp(lowpassCutoffRatio, 0.01f, 0.95f);

            for (int i = 0; i < count; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += alpha * (white - lp);
                lp2 += alpha * (lp - lp2);
                float t = (float)i / count;
                float mod = 0.82f + 0.18f * Mathf.Sin(t * Mathf.PI * 4f);
                samples[i] = lp2 * amplitude * mod;
            }

            CrossfadeLoopEdges(samples, Mathf.Min(SampleRate / 4, count / 8));
            WriteWav(path, samples);
        }

        private static void GenerateUnderwaterRumble(string path, float seconds)
        {
            int count = Mathf.RoundToInt(seconds * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(404);
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.02f * (white - lp);
                float sub = Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.12f + Mathf.Sin(2f * Mathf.PI * 78f * t) * 0.08f;
                samples[i] = (lp * 0.35f + sub) * 0.7f;
            }

            CrossfadeLoopEdges(samples, SampleRate / 5);
            WriteWav(path, samples);
        }

        private static void GenerateTanpuraDrone(string path, float seconds)
        {
            int count = Mathf.RoundToInt(seconds * SampleRate);
            float[] samples = new float[count];
            // Integer cycles per duration for seamless loop
            float baseFreq = 138.0f; // ~C#3
            float fifthFreq = 207.0f;
            float octFreq = 276.0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float s = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.35f
                        + Mathf.Sin(2f * Mathf.PI * fifthFreq * t) * 0.22f
                        + Mathf.Sin(2f * Mathf.PI * octFreq * t) * 0.14f
                        + Mathf.Sin(2f * Mathf.PI * (baseFreq * 3f) * t) * 0.05f;
                samples[i] = s * 0.35f;
            }

            CrossfadeLoopEdges(samples, SampleRate / 5);
            WriteWav(path, samples);
        }

        private static void GenerateTempleBell(string path, float seconds)
        {
            int count = Mathf.RoundToInt(seconds * SampleRate);
            float[] samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-2.4f * t) * Mathf.Min(1f, t / 0.008f);
                float s = Mathf.Sin(2f * Mathf.PI * 528f * t) * 0.50f
                        + Mathf.Sin(2f * Mathf.PI * 1056f * t) * 0.28f * Mathf.Exp(-1.2f * t)
                        + Mathf.Sin(2f * Mathf.PI * 1588f * t) * 0.14f * Mathf.Exp(-2.5f * t);
                samples[i] = s * env * 0.55f;
            }

            WriteWav(path, samples);
        }

        private static void GenerateConch(string path, float seconds)
        {
            int count = Mathf.RoundToInt(seconds * SampleRate);
            float[] samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float attack = Mathf.Clamp01(t / 0.35f);
                float release = Mathf.Clamp01((seconds - t) / 0.45f);
                float env = attack * release;
                float vibrato = 1f + 0.008f * Mathf.Sin(2f * Mathf.PI * 4.5f * t);
                float f = 220f * vibrato;
                float s = Mathf.Sin(2f * Mathf.PI * f * t) * 0.55f
                        + Mathf.Sin(2f * Mathf.PI * (f * 2f) * t) * 0.22f
                        + Mathf.Sin(2f * Mathf.PI * (f * 3f) * t) * 0.10f;
                samples[i] = s * env * 0.48f;
            }

            WriteWav(path, samples);
        }

        private static void GenerateFootstep(string path, float seconds, bool isWet, bool isWade, int seed)
        {
            int count = Mathf.RoundToInt(seconds * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(seed);
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / count;
                float env = Mathf.Sin(Mathf.Min(1f, norm * 4f) * Mathf.PI * 0.5f) * Mathf.Exp(-(isWade ? 6f : 18f) * t);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutoff = isWade ? 0.12f : (isWet ? 0.25f : 0.45f);
                lp += cutoff * (white - lp);
                float thud = Mathf.Sin(2f * Mathf.PI * (isWade ? 95f : 140f) * t) * Mathf.Exp(-24f * t) * 0.45f;
                samples[i] = (lp * 0.65f + thud) * env * 0.7f;
            }

            WriteWav(path, samples);
        }

        private static void GenerateSplash(string path, float seconds, bool heavy, int seed)
        {
            int count = Mathf.RoundToInt(seconds * SampleRate);
            float[] samples = new float[count];
            System.Random rng = new System.Random(seed);
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float attack = Mathf.Clamp01(t / 0.025f);
                float decay = Mathf.Exp(-(heavy ? 4.2f : 7.5f) * t);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutoff = heavy ? 0.18f : 0.35f;
                lp += cutoff * (white - lp);
                float body = Mathf.Sin(2f * Mathf.PI * (heavy ? 110f : 180f) * t) * Mathf.Exp(-10f * t) * 0.3f;
                samples[i] = (lp * 0.8f + body) * attack * decay * 0.75f;
            }

            WriteWav(path, samples);
        }

        private static void GenerateUiClick(string path, float seconds)
        {
            int count = Mathf.RoundToInt(seconds * SampleRate);
            float[] samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-42f * t);
                float s = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.25f;
                samples[i] = s * env * 0.45f;
            }

            WriteWav(path, samples);
        }

        private static void CrossfadeLoopEdges(float[] samples, int fadeSamples)
        {
            if (fadeSamples <= 1 || fadeSamples * 2 >= samples.Length)
            {
                return;
            }

            int n = samples.Length;
            for (int i = 0; i < fadeSamples; i++)
            {
                float w = (float)i / fadeSamples;
                float startVal = samples[i];
                float endVal = samples[n - fadeSamples + i];
                samples[i] = Mathf.Lerp(endVal, startVal, w);
            }
        }

        private static void WriteWav(string assetPath, float[] samples)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            using (FileStream fs = new FileStream(assetPath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                int byteCount = samples.Length * 2;
                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + byteCount);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });
                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);               // PCM chunk size
                bw.Write((short)1);         // PCM format
                bw.Write((short)1);         // Mono
                bw.Write(SampleRate);
                bw.Write(SampleRate * 2);
                bw.Write((short)2);         // Block align
                bw.Write((short)16);        // Bits per sample
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(byteCount);

                for (int i = 0; i < samples.Length; i++)
                {
                    short pcm = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
                    bw.Write(pcm);
                }
            }
        }
    }
}
