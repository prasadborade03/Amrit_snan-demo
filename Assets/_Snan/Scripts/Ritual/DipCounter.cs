using System;
using Snan.Core;
using UnityEngine;

namespace Snan.Ritual
{
    /// <summary>
    /// Time source abstraction enabling deterministic EditMode unit testing of <see cref="DipCounter"/>.
    /// </summary>
    public interface ITimeProvider
    {
        /// <summary>Current monotonic time in seconds.</summary>
        float CurrentTime { get; }
    }

    /// <summary>
    /// Pure C# sacred dip counter enforcing Master Doc §5.2 rules:
    /// camera submerged &gt;= 0.6 s followed by re-emergence = 1 dip, with a 1.5 s re-trigger cooldown.
    /// Compatible with both flat-screen <c>DipSequence</c> and VR 6DoF physical head-lowering (no button press required).
    /// </summary>
    public sealed class DipCounter : IDipCounter
    {
        /// <summary>Minimum continuous submersion duration in seconds required for a valid dip.</summary>
        public const float MinSubmergedSeconds = 0.6f;

        /// <summary>Minimum cooldown in seconds after completing a dip before the next dip can register.</summary>
        public const float RetriggerCooldownSeconds = 1.5f;

        private readonly Func<float> _timeGetter;
        private bool _isSubmerged;
        private bool _submersionStartedValid;
        private float _submergeStartTime;
        private float _lastCompletedDipTime = float.NegativeInfinity;
        private bool _isActive = true;

        /// <summary>Completed valid dips so far.</summary>
        public int Count { get; private set; }

        /// <summary>Target number of dips (3, 5, or 7).</summary>
        public int Required { get; private set; }

        /// <summary><c>true</c> when <see cref="Count"/> &gt;= <see cref="Required"/>.</summary>
        public bool IsCompleted => Count >= Required;

        /// <summary>Gets or sets whether dip counting is currently enabled.</summary>
        public bool IsActive
        {
            get => _isActive;
            set
            {
                _isActive = value;
                if (!value)
                {
                    _submersionStartedValid = false;
                }
            }
        }

        /// <summary>C# event raised locally whenever a valid dip completes.</summary>
        public event Action<int, int> DipCounted;

        /// <summary>
        /// Initializes a <see cref="DipCounter"/> using Unity <see cref="Time.time"/> by default.
        /// </summary>
        public DipCounter(int requiredDips = 3)
            : this(() => Time.time, requiredDips)
        {
        }

        /// <summary>
        /// Initializes a <see cref="DipCounter"/> with an <see cref="ITimeProvider"/>.
        /// </summary>
        public DipCounter(ITimeProvider timeProvider, int requiredDips = 3)
            : this(timeProvider != null ? (Func<float>)(() => timeProvider.CurrentTime) : (() => Time.time), requiredDips)
        {
        }

        /// <summary>
        /// Initializes a <see cref="DipCounter"/> with an injectable <see cref="Func{Float}"/> time getter.
        /// </summary>
        public DipCounter(Func<float> timeGetter, int requiredDips = 3)
        {
            _timeGetter = timeGetter ?? (() => Time.time);
            Required = NormalizeDipCount(requiredDips);
        }

        /// <summary>
        /// Resets dip count and updates the required dip target.
        /// </summary>
        public void Reset(int requiredDips)
        {
            Count = 0;
            Required = NormalizeDipCount(requiredDips);
            _isSubmerged = false;
            _submersionStartedValid = false;
            _submergeStartTime = 0f;
            _lastCompletedDipTime = float.NegativeInfinity;
        }

        /// <summary>
        /// Processes a <see cref="SubmergedChanged"/> transition.
        /// </summary>
        public void HandleSubmergedChanged(bool isSubmerged)
        {
            float now = _timeGetter();
            if (isSubmerged)
            {
                _isSubmerged = true;
                if (_isActive && (now - _lastCompletedDipTime) >= RetriggerCooldownSeconds)
                {
                    _submergeStartTime = now;
                    _submersionStartedValid = true;
                }
                else
                {
                    _submersionStartedValid = false;
                }
            }
            else
            {
                bool wasSubmerged = _isSubmerged;
                _isSubmerged = false;

                if (wasSubmerged && _isActive && _submersionStartedValid)
                {
                    float submergedDuration = now - _submergeStartTime;
                    if (submergedDuration >= MinSubmergedSeconds)
                    {
                        Count++;
                        _lastCompletedDipTime = now;
                        _submersionStartedValid = false;

                        RefreshRequiredFromSettingsIfAvailable();
                        DipCounted?.Invoke(Count, Required);
                        EventBus.Publish(new DipCompleted(Count, Required));
                        return;
                    }
                }

                _submersionStartedValid = false;
            }
        }

        /// <summary>
        /// Refreshes <see cref="Required"/> from <see cref="ISettingsService"/> if registered.
        /// </summary>
        public void RefreshRequiredFromSettingsIfAvailable()
        {
            if (Services.TryGet(out ISettingsService settings))
            {
                Required = NormalizeDipCount(settings.DefaultDipCount);
            }
        }

        /// <summary>
        /// Clamps/normalizes dip targets to valid odd counts (3, 5, or 7).
        /// </summary>
        public static int NormalizeDipCount(int count)
        {
            if (count == 3 || count == 5 || count == 7)
            {
                return count;
            }

            return 3;
        }
    }
}
