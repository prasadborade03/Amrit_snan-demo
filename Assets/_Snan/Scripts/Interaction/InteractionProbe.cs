using System.Collections.Generic;
using Snan.Core;
using UnityEngine;
#if SNAN_XR && !UNITY_WEBGL
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
#endif

namespace Snan.Interaction
{
    /// <summary>
    /// Detects focusable <see cref="IInteractable"/> targets via center-screen <see cref="Physics.SphereCast"/>
    /// (plus inside-trigger <see cref="RitualAnchor"/> fallback and XR interactor hover/select adapter)
    /// and drives <see cref="HoldToConfirm"/>.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class InteractionProbe : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform probeOrigin;
        [SerializeField] private GameObject actorRoot;
#if SNAN_XR && !UNITY_WEBGL
        [SerializeField] private Transform xrProbeOrigin;
        [SerializeField] private Transform xrSecondaryProbeOrigin;
        [SerializeField] private XRBaseInputInteractor xrDominantInteractor;
        [SerializeField] private XRBaseInputInteractor xrSecondaryInteractor;
#endif

        [Header("Probe Settings")]
        [SerializeField] private float reachDistance = 2.5f;
        [SerializeField] private float sphereCastRadius = 0.15f;
        [SerializeField] private LayerMask interactableMask;

        private readonly HoldToConfirm _holdTracker = new HoldToConfirm();
#if SNAN_XR && !UNITY_WEBGL
        private readonly List<IInteractable> _xrHoveredTargets = new List<IInteractable>(4);
        private bool _xrSubscribed;
        private IInteractable _lastXrSelectedTarget;
        private bool _waitForXrSelectRelease;
#endif

        private IInputRouter _inputRouter;
        private IInteractable _focusedTarget;
        private bool _lastHasTarget;
        private string _lastPromptKey = string.Empty;
        private float _lastHoldSeconds;
        private bool _lastCanInteract;

        private bool _lastIsHolding;
        private float _lastProgress = -1f;
        private bool _isPaused;

        /// <summary>
        /// Gets the currently focused interactable target, if any.
        /// </summary>
        public IInteractable FocusedTarget => _focusedTarget;

        private void Awake()
        {
            if (actorRoot == null)
            {
                actorRoot = gameObject;
            }

            if (probeOrigin == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                probeOrigin = cam != null ? cam.transform : transform;
            }

            if (interactableMask.value == 0)
            {
                int layer = LayerMask.NameToLayer("Interactable");
                interactableMask = layer >= 0 ? (1 << layer) : Physics.DefaultRaycastLayers;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
#if SNAN_XR && !UNITY_WEBGL
            SubscribeXrInteractors();
#endif
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
#if SNAN_XR && !UNITY_WEBGL
            UnsubscribeXrInteractors();
            _xrHoveredTargets.Clear();
            _lastXrSelectedTarget = null;
            _waitForXrSelectRelease = false;
#endif
            ClearFocus();
        }

        private void Update()
        {
            if (_isPaused)
            {
                ClearFocus();
                return;
            }

            if (_inputRouter == null)
            {
                Services.TryGet(out _inputRouter);
            }

            bool pressed = _inputRouter != null && _inputRouter.InteractPressed;
            bool held = _inputRouter != null && _inputRouter.InteractHeld;
            bool released = _inputRouter != null && _inputRouter.InteractReleased;

#if SNAN_XR && !UNITY_WEBGL
            ReadXrSelectInput(ref pressed, ref held, ref released);
#endif

            StepProbe(Time.deltaTime, pressed, held, released);
        }

        /// <summary>
        /// Evaluates focus, hold progress, and interaction completion for a single frame (also callable from tests).
        /// </summary>
        public void StepProbe(float dt, bool interactPressed, bool interactHeld, bool interactReleased)
        {
            IInteractable nextTarget = FindBestInteractable();
            _focusedTarget = nextTarget;

            bool hasTarget = nextTarget != null;
            bool canInteract = hasTarget && nextTarget.CanInteract(actorRoot);
            string promptKey = hasTarget ? (nextTarget.PromptKey ?? string.Empty) : string.Empty;
            float holdSeconds = hasTarget ? nextTarget.HoldSeconds : 0f;

            if (hasTarget != _lastHasTarget ||
                canInteract != _lastCanInteract ||
                !string.Equals(promptKey, _lastPromptKey, System.StringComparison.Ordinal) ||
                !Mathf.Approximately(holdSeconds, _lastHoldSeconds))
            {
                _lastHasTarget = hasTarget;
                _lastCanInteract = canInteract;
                _lastPromptKey = promptKey;
                _lastHoldSeconds = holdSeconds;
                EventBus.Publish(new InteractionFocusChanged(hasTarget, promptKey, holdSeconds, canInteract));
            }

            bool effectivePressed = interactPressed;
            bool effectiveHeld = interactHeld;
#if SNAN_XR && !UNITY_WEBGL
            if (_waitForXrSelectRelease)
            {
                if (interactReleased || (!interactPressed && !interactHeld))
                {
                    _waitForXrSelectRelease = false;
                    _lastXrSelectedTarget = null;
                }
                else if (ReferenceEquals(nextTarget, _lastXrSelectedTarget))
                {
                    effectivePressed = false;
                    effectiveHeld = false;
                }
            }
#endif

            bool completed = _holdTracker.Step(nextTarget, canInteract, effectivePressed, effectiveHeld, interactReleased, dt);

            bool isHolding = _holdTracker.IsHolding;
            float progress = _holdTracker.Progress;
            if (isHolding != _lastIsHolding || Mathf.Abs(progress - _lastProgress) > 0.005f)
            {
                _lastIsHolding = isHolding;
                _lastProgress = progress;
                EventBus.Publish(new HoldProgressChanged(isHolding, progress));
            }

            if (completed && nextTarget != null)
            {
                nextTarget.Interact(actorRoot);
            }
        }

        /// <summary>
        /// Assigns probe origin and actor references cleanly from setup scripts.
        /// </summary>
        /// <param name="origin">Camera or XR ray transform.</param>
        /// <param name="actor">Player root GameObject.</param>
        public void SetReferences(Transform origin, GameObject actor)
        {
            probeOrigin = origin;
            actorRoot = actor;
        }

#if SNAN_XR && !UNITY_WEBGL
        /// <summary>
        /// Assigns XR hand ray origins and XRI 3.x interactors for hover/select integration.
        /// </summary>
        public void SetXrReferences(
            Transform primaryOrigin,
            Transform secondaryOrigin = null,
            XRBaseInputInteractor dominantInteractor = null,
            XRBaseInputInteractor secondaryInteractor = null)
        {
            UnsubscribeXrInteractors();
            _xrHoveredTargets.Clear();

            xrProbeOrigin = primaryOrigin;
            xrSecondaryProbeOrigin = secondaryOrigin;
            xrDominantInteractor = dominantInteractor;
            xrSecondaryInteractor = secondaryInteractor;

            if (isActiveAndEnabled)
            {
                SubscribeXrInteractors();
            }
        }

        /// <summary>
        /// Programmatic XR hover notification (also used by EditMode adapter tests).
        /// </summary>
        public void NotifyXrHover(IInteractable target, bool entered)
        {
            if (target == null)
            {
                return;
            }

            if (entered)
            {
                if (!_xrHoveredTargets.Contains(target))
                {
                    _xrHoveredTargets.Add(target);
                }
            }
            else
            {
                _xrHoveredTargets.Remove(target);
            }
        }
#endif

        private IInteractable FindBestInteractable()
        {
#if SNAN_XR && !UNITY_WEBGL
            if (_xrHoveredTargets.Count > 0)
            {
                IInteractable firstHovered = null;
                for (int i = 0; i < _xrHoveredTargets.Count; i++)
                {
                    IInteractable candidate = _xrHoveredTargets[i];
                    if (candidate == null) continue;
                    if (candidate.CanInteract(actorRoot))
                    {
                        return candidate;
                    }
                    if (firstHovered == null)
                    {
                        firstHovered = candidate;
                    }
                }

                if (firstHovered != null)
                {
                    return firstHovered;
                }
            }

            if (xrProbeOrigin != null && TrySphereCast(xrProbeOrigin, out IInteractable xrHit))
            {
                return xrHit;
            }

            if (xrSecondaryProbeOrigin != null && TrySphereCast(xrSecondaryProbeOrigin, out IInteractable xrSecHit))
            {
                return xrSecHit;
            }
#endif
            if (probeOrigin != null && TrySphereCast(probeOrigin, out IInteractable flatHit))
            {
                return flatHit;
            }

            // Fallback: if player is standing inside a RitualAnchor trigger volume, SphereCast from inside won't hit its own trigger.
            IReadOnlyList<RitualAnchor> inside = RitualAnchor.ActiveInsideAnchors;
            RitualAnchor firstActive = null;
            for (int i = 0; i < inside.Count; i++)
            {
                RitualAnchor anchor = inside[i];
                if (anchor != null && anchor.isActiveAndEnabled)
                {
                    if (anchor.CanInteract(actorRoot))
                    {
                        return anchor;
                    }

                    if (firstActive == null)
                    {
                        firstActive = anchor;
                    }
                }
            }

            return firstActive;
        }

        private bool TrySphereCast(Transform origin, out IInteractable interactable)
        {
            Ray ray = new Ray(origin.position, origin.forward);
            if (Physics.SphereCast(ray, sphereCastRadius, out RaycastHit hit, reachDistance, interactableMask, QueryTriggerInteraction.Collide))
            {
                interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable != null)
                {
                    return true;
                }
            }

            interactable = null;
            return false;
        }

        private void ClearFocus()
        {
            _focusedTarget = null;
            _holdTracker.Reset();

            if (_lastHasTarget)
            {
                _lastHasTarget = false;
                _lastCanInteract = false;
                _lastPromptKey = string.Empty;
                _lastHoldSeconds = 0f;
                EventBus.Publish(new InteractionFocusChanged(false, string.Empty, 0f, false));
            }

            if (_lastIsHolding || _lastProgress > 0f)
            {
                _lastIsHolding = false;
                _lastProgress = 0f;
                EventBus.Publish(new HoldProgressChanged(false, 0f));
            }
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            _isPaused = evt.Paused;
            if (_isPaused)
            {
                ClearFocus();
            }
        }

#if SNAN_XR && !UNITY_WEBGL
        private void SubscribeXrInteractors()
        {
            if (_xrSubscribed)
            {
                return;
            }

            _xrSubscribed = true;
            HookInteractor(xrDominantInteractor, true);
            HookInteractor(xrSecondaryInteractor, true);
        }

        private void UnsubscribeXrInteractors()
        {
            if (!_xrSubscribed)
            {
                return;
            }

            _xrSubscribed = false;
            HookInteractor(xrDominantInteractor, false);
            HookInteractor(xrSecondaryInteractor, false);
        }

        private void HookInteractor(XRBaseInputInteractor interactor, bool subscribe)
        {
            if (interactor == null)
            {
                return;
            }

            if (subscribe)
            {
                interactor.hoverEntered.AddListener(OnXrHoverEntered);
                interactor.hoverExited.AddListener(OnXrHoverExited);
                interactor.selectEntered.AddListener(OnXrSelectEntered);
            }
            else
            {
                interactor.hoverEntered.RemoveListener(OnXrHoverEntered);
                interactor.hoverExited.RemoveListener(OnXrHoverExited);
                interactor.selectEntered.RemoveListener(OnXrSelectEntered);
            }
        }

        private void OnXrHoverEntered(HoverEnterEventArgs args)
        {
            IInteractable target = ResolveInteractable(args.interactableObject);
            if (target != null)
            {
                NotifyXrHover(target, true);
            }
        }

        private void OnXrHoverExited(HoverExitEventArgs args)
        {
            IInteractable target = ResolveInteractable(args.interactableObject);
            if (target != null)
            {
                NotifyXrHover(target, false);
            }
        }

        private void OnXrSelectEntered(SelectEnterEventArgs args)
        {
            IInteractable target = ResolveInteractable(args.interactableObject);
            if (target != null && target.HoldSeconds <= 0.01f && target.CanInteract(actorRoot))
            {
                _lastXrSelectedTarget = target;
                _waitForXrSelectRelease = true;
                _holdTracker.Reset();
                target.Interact(actorRoot);
            }
        }

        private static IInteractable ResolveInteractable(IXRInteractable xrInteractable)
        {
            if (xrInteractable == null || xrInteractable.transform == null)
            {
                return null;
            }

            return xrInteractable.transform.GetComponentInParent<IInteractable>();
        }

        private void ReadXrSelectInput(ref bool pressed, ref bool held, ref bool released)
        {
            ReadSingleInteractorInput(xrDominantInteractor, ref pressed, ref held, ref released);
            ReadSingleInteractorInput(xrSecondaryInteractor, ref pressed, ref held, ref released);
        }

        private static void ReadSingleInteractorInput(XRBaseInputInteractor interactor, ref bool pressed, ref bool held, ref bool released)
        {
            if (interactor == null || !interactor.isActiveAndEnabled)
            {
                return;
            }

            XRInputButtonReader reader = interactor.selectInput;
            if (reader == null)
            {
                return;
            }

            if (reader.ReadWasPerformedThisFrame()) pressed = true;
            if (reader.ReadIsPerformed()) held = true;
            if (reader.ReadWasCompletedThisFrame()) released = true;
        }
#endif
    }
}
