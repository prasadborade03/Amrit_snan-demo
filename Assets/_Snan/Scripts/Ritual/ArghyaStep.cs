using System;
using Snan.Core;
using Snan.Interaction;
using UnityEngine;

namespace Snan.Ritual
{
    /// <summary>
    /// Specialized behaviour for the Surya Arghya ritual step: validates player facing alignment
    /// against <c>RitualAnchor_Arghya</c>'s East-facing forward within ±35° tolerance,
    /// surfaces guidance if misaligned, and invokes completion feedback on hold interaction.
    /// </summary>
    public sealed class ArghyaStep : MonoBehaviour
    {
        [SerializeField] private RitualAnchor arghyaAnchor;
        [SerializeField, Range(5f, 85f)] private float facingToleranceDegrees = 35f;
        [SerializeField] private string chantSubtitleKey = "vo.arghya";
        [SerializeField] private string chimeCueId = "temple_bell";

        private Transform _cachedPlayer;
        private bool _lastInZone;
        private bool _lastAligned;
        private bool _isActiveStep;

        /// <summary>Gets or sets whether Surya Arghya is currently the active ritual step.</summary>
        public bool IsActiveStep
        {
            get => _isActiveStep;
            set
            {
                _isActiveStep = value;
                if (!value)
                {
                    _lastInZone = false;
                    _lastAligned = false;
                }
            }
        }

        /// <summary>Gets whether the player is currently facing within tolerance of the Arghya anchor forward.</summary>
        public bool IsPlayerAligned { get; private set; }

        /// <summary>Gets the wired <see cref="RitualAnchor"/>.</summary>
        public RitualAnchor Anchor => arghyaAnchor;

        /// <summary>Raised when Surya Arghya offering completes.</summary>
        public event Action Completed;

        private void Awake()
        {
            if (arghyaAnchor == null)
            {
                arghyaAnchor = GetComponent<RitualAnchor>();
            }
        }

        private void OnEnable()
        {
            if (arghyaAnchor != null)
            {
                arghyaAnchor.Interacted += OnAnchorInteracted;
            }
        }

        private void OnDisable()
        {
            if (arghyaAnchor != null)
            {
                arghyaAnchor.Interacted -= OnAnchorInteracted;
            }
        }

        /// <summary>
        /// Assigns references programmatically from setup builders.
        /// </summary>
        public void Configure(RitualAnchor anchor, float toleranceDeg = 35f)
        {
            if (arghyaAnchor != null)
            {
                arghyaAnchor.Interacted -= OnAnchorInteracted;
            }

            arghyaAnchor = anchor;
            facingToleranceDegrees = Mathf.Clamp(toleranceDeg, 5f, 85f);

            if (isActiveAndEnabled && arghyaAnchor != null)
            {
                arghyaAnchor.Interacted += OnAnchorInteracted;
            }
        }

        /// <summary>
        /// Evaluates horizontal facing alignment between <paramref name="actorForward"/> and anchor forward.
        /// </summary>
        public static bool EvaluateFacingAligned(Vector3 actorForward, Vector3 anchorForward, float toleranceDegrees)
        {
            actorForward.y = 0f;
            anchorForward.y = 0f;
            if (actorForward.sqrMagnitude < 0.0001f || anchorForward.sqrMagnitude < 0.0001f)
            {
                return true;
            }

            actorForward.Normalize();
            anchorForward.Normalize();
            return Vector3.Angle(actorForward, anchorForward) <= toleranceDegrees;
        }

        private void Update()
        {
            if (!_isActiveStep || arghyaAnchor == null)
            {
                return;
            }

            bool inZone = arghyaAnchor.IsPlayerInside;
            Transform playerTf = ResolvePlayerTransform();
            bool aligned = playerTf == null || EvaluateFacingAligned(playerTf.forward, arghyaAnchor.transform.forward, facingToleranceDegrees);
            IsPlayerAligned = aligned;

            if (inZone != _lastInZone || aligned != _lastAligned)
            {
                _lastInZone = inZone;
                _lastAligned = aligned;
                EventBus.Publish(new ArghyaFacingStatusChanged(inZone, aligned));

                if (inZone && !aligned && Services.TryGet(out IUIService ui))
                {
                    ui.ShowNotice("prompt.arghya_face_east");
                }
            }
        }

        private void OnAnchorInteracted(RitualAnchor anchor)
        {
            if (Services.TryGet(out IAudioService audio))
            {
                audio.PlayOneShot(chimeCueId, transform.position);
                if (!Services.TryGet(out IRitualDirector _))
                {
                    audio.PlayVoice(chantSubtitleKey, null);
                }
            }

            if (Services.TryGet(out IHapticsService haptics))
            {
                haptics.PlayPreset(HapticPreset.SurfaceBreak);
            }

            Completed?.Invoke();
        }

        private Transform ResolvePlayerTransform()
        {
            if (Services.TryGet(out IRigSwitcherService rig) && rig.ActiveHeadTransform != null)
            {
                return rig.ActiveHeadTransform;
            }

            if (_cachedPlayer == null || !_cachedPlayer.gameObject.activeInHierarchy)
            {
                _cachedPlayer = null;
                GameObject playerGo = GameObject.FindGameObjectWithTag("Player");
                if (playerGo != null && playerGo.activeInHierarchy)
                {
                    _cachedPlayer = playerGo.transform;
                }
            }

            return _cachedPlayer;
        }
    }
}
