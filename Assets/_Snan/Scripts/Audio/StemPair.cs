using UnityEngine;
using UnityEngine.Audio;

namespace Snan.Audio
{
    /// <summary>
    /// Synchronized pair of dry and pre-muffled <see cref="AudioSource"/> stems for WebGL-safe underwater crossfading.
    /// </summary>
    public sealed class StemPair : MonoBehaviour
    {
        [SerializeField] private AudioSource drySource;
        [SerializeField] private AudioSource muffledSource;
        [SerializeField, Range(0f, 1f)] private float baseVolume = 0.7f;
        [SerializeField] private bool playOnStart = true;

        private float _muffledBlend;
        private float _zoneWeight = 1f;

        /// <summary>Gets the current dry audio weight in [0, 1].</summary>
        public float DryWeight => _zoneWeight * (1f - _muffledBlend);

        /// <summary>Gets the current muffled audio weight in [0, 1].</summary>
        public float MuffledWeight => _zoneWeight * _muffledBlend;

        /// <summary>Gets the current raw muffled blend in [0, 1].</summary>
        public float MuffledBlend => _muffledBlend;

        private void Start()
        {
            ApplyVolumes();
            if (playOnStart)
            {
                PlaySynced();
            }
        }

        /// <summary>
        /// Assigns dry and muffled audio sources, clips, and optional mixer group from setup scripts.
        /// </summary>
        public void Configure(
            AudioSource dry,
            AudioSource muffled,
            AudioClip dryClip,
            AudioClip muffledClip,
            AudioMixerGroup group,
            float volume = 0.7f,
            float spatialBlend = 0.6f)
        {
            drySource = dry;
            muffledSource = muffled;
            baseVolume = Mathf.Clamp01(volume);

            SetupSource(drySource, dryClip, group, spatialBlend);
            SetupSource(muffledSource, muffledClip, group, spatialBlend);
            ApplyVolumes();
        }

        /// <summary>
        /// Starts both dry and muffled stems locked to the same DSP start time.
        /// </summary>
        public void PlaySynced()
        {
            double startTime = AudioSettings.dspTime + 0.04;
            if (drySource != null && drySource.clip != null && !drySource.isPlaying)
            {
                drySource.PlayScheduled(startTime);
            }

            if (muffledSource != null && muffledSource.clip != null && !muffledSource.isPlaying)
            {
                muffledSource.PlayScheduled(startTime);
            }
        }

        /// <summary>
        /// Stops both stems.
        /// </summary>
        public void Stop()
        {
            if (drySource != null) drySource.Stop();
            if (muffledSource != null) muffledSource.Stop();
        }

        /// <summary>
        /// Sets the underwater crossfade blend (<c>0</c> = full dry, <c>1</c> = full muffled).
        /// </summary>
        /// <param name="muffledBlend">Crossfade blend in [0, 1].</param>
        public void SetBlend(float muffledBlend)
        {
            _muffledBlend = Mathf.Clamp01(muffledBlend);
            ApplyVolumes();
        }

        /// <summary>
        /// Sets the spatial zone attenuation weight in [0, 1].
        /// </summary>
        /// <param name="zoneWeight">Zone distance weight in [0, 1].</param>
        public void SetZoneWeight(float zoneWeight)
        {
            _zoneWeight = Mathf.Clamp01(zoneWeight);
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            float dryVol = baseVolume * _zoneWeight * (1f - _muffledBlend);
            float muffledVol = baseVolume * _zoneWeight * _muffledBlend;

            if (drySource != null)
            {
                drySource.volume = dryVol;
            }

            if (muffledSource != null)
            {
                muffledSource.volume = muffledVol;
            }
        }

        private static void SetupSource(AudioSource src, AudioClip clip, AudioMixerGroup group, float spatialBlend)
        {
            if (src == null)
            {
                return;
            }

            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = spatialBlend;
            src.outputAudioMixerGroup = group;
        }
    }
}
