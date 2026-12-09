using System.Collections.Generic;
using Snan.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace Snan.Audio
{
    /// <summary>
    /// Subscribes to <see cref="SubmergedChanged"/> and smoothly crossfades registered <see cref="StemPair"/>s
    /// between dry and pre-muffled stems over 0.15 s while fading in the underwater rumble loop.
    /// Uses <see cref="AudioMixerSnapshot"/> transitions outside WebGL as an enhancement.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class UnderwaterAudioBlend : MonoBehaviour
    {
        [SerializeField] private float crossfadeSeconds = 0.15f;
        [SerializeField] private List<StemPair> stemPairs = new List<StemPair>(4);
        [SerializeField] private AudioSource underwaterRumbleSource;
        [SerializeField, Range(0f, 1f)] private float rumbleMaxVolume = 0.65f;
        [SerializeField] private AudioMixerSnapshot normalSnapshot;
        [SerializeField] private AudioMixerSnapshot underwaterSnapshot;

        private float _currentBlend;
        private float _targetBlend;

        /// <summary>Gets the current underwater audio crossfade weight in [0, 1].</summary>
        public float CurrentBlend => _currentBlend;

        private void OnEnable()
        {
            EventBus.Subscribe<SubmergedChanged>(OnSubmergedChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SubmergedChanged>(OnSubmergedChanged);
        }

        private void Update()
        {
            if (Mathf.Approximately(_currentBlend, _targetBlend))
            {
                return;
            }

            float duration = Mathf.Max(0.01f, crossfadeSeconds);
            _currentBlend = Mathf.MoveTowards(_currentBlend, _targetBlend, Time.unscaledDeltaTime / duration);
            ApplyBlend();
        }

        /// <summary>
        /// Registers a <see cref="StemPair"/> dynamically if not already tracked.
        /// </summary>
        /// <param name="pair">Stem pair to control during submersion.</param>
        public void RegisterStemPair(StemPair pair)
        {
            if (pair != null && !stemPairs.Contains(pair))
            {
                stemPairs.Add(pair);
                pair.SetBlend(_currentBlend);
            }
        }

        /// <summary>
        /// Assigns rumble source, stem pairs, and optional snapshots from editor setup tools.
        /// </summary>
        public void Configure(
            AudioSource rumbleSource,
            AudioClip rumbleClip,
            AudioMixerGroup ambienceGroup,
            AudioMixerSnapshot normal,
            AudioMixerSnapshot underwater,
            params StemPair[] pairs)
        {
            underwaterRumbleSource = rumbleSource;
            if (underwaterRumbleSource != null)
            {
                underwaterRumbleSource.clip = rumbleClip;
                underwaterRumbleSource.loop = true;
                underwaterRumbleSource.playOnAwake = false;
                underwaterRumbleSource.spatialBlend = 0f;
                underwaterRumbleSource.volume = 0f;
                underwaterRumbleSource.outputAudioMixerGroup = ambienceGroup;
            }

            normalSnapshot = normal;
            underwaterSnapshot = underwater;

            stemPairs.Clear();
            if (pairs != null)
            {
                for (int i = 0; i < pairs.Length; i++)
                {
                    if (pairs[i] != null)
                    {
                        stemPairs.Add(pairs[i]);
                    }
                }
            }

            ApplyBlend();
        }

        /// <summary>
        /// Applies submersion state immediately (useful for tests or instant resets).
        /// </summary>
        /// <param name="isSubmerged">Target submerged state.</param>
        /// <param name="instant"><c>true</c> to snap immediately without waiting for crossfade.</param>
        public void SetSubmerged(bool isSubmerged, bool instant = false)
        {
            _targetBlend = isSubmerged ? 1f : 0f;

            if (isSubmerged && underwaterRumbleSource != null && underwaterRumbleSource.clip != null && !underwaterRumbleSource.isPlaying)
            {
                underwaterRumbleSource.Play();
            }

            if (instant)
            {
                _currentBlend = _targetBlend;
                ApplyBlend();
            }

#if !UNITY_WEBGL
            if (isSubmerged && underwaterSnapshot != null)
            {
                underwaterSnapshot.TransitionTo(crossfadeSeconds);
            }
            else if (!isSubmerged && normalSnapshot != null)
            {
                normalSnapshot.TransitionTo(crossfadeSeconds);
            }
#endif
        }

        private void OnSubmergedChanged(SubmergedChanged evt)
        {
            SetSubmerged(evt.IsSubmerged, instant: false);
        }

        private void ApplyBlend()
        {
            for (int i = 0; i < stemPairs.Count; i++)
            {
                if (stemPairs[i] != null)
                {
                    stemPairs[i].SetBlend(_currentBlend);
                }
            }

            if (underwaterRumbleSource != null)
            {
                underwaterRumbleSource.volume = _currentBlend * rumbleMaxVolume;
                if (_currentBlend <= 0.001f && _targetBlend <= 0.001f && underwaterRumbleSource.isPlaying)
                {
                    underwaterRumbleSource.Stop();
                }
            }
        }
    }
}
