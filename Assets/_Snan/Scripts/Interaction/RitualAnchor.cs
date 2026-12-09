using System;
using System.Collections.Generic;
using Snan.Core;
using UnityEngine;
using UnityEngine.Events;

namespace Snan.Interaction
{
    /// <summary>
    /// Facing check mode for <see cref="RitualAnchor"/>.
    /// </summary>
    public enum AnchorFacingMode
    {
        /// <summary>No facing constraint.</summary>
        None = 0,
        /// <summary>Actor forward must align with the anchor's forward direction (e.g., facing East for Surya Arghya).</summary>
        MatchAnchorForward = 1,
        /// <summary>Actor forward must face toward the anchor position.</summary>
        FaceTowardAnchor = 2
    }

    /// <summary>
    /// Spatial marker and interactable trigger volume for ritual steps and sandbox testing.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RitualAnchor : MonoBehaviour, IInteractable
    {
        private static readonly List<RitualAnchor> InsideAnchors = new List<RitualAnchor>(8);

        [Header("Identity & Prompt")]
        [SerializeField] private string anchorId = "sandbox_anchor";
        [SerializeField] private string promptKey = "prompt.hold";
        [SerializeField] private float holdSeconds = 1.5f;

        [Header("Spatial Rules")]
        [SerializeField] private float triggerRadius = 1.8f;
        [SerializeField] private bool requirePlayerInside = false;
        [SerializeField] private AnchorFacingMode facingMode = AnchorFacingMode.None;
        [SerializeField] private float facingToleranceDegrees = 35.0f;
        [SerializeField] private bool interactionEnabled = true;

        [Header("Events")]
        [SerializeField] private UnityEvent onEnter = new UnityEvent();
        [SerializeField] private UnityEvent onExit = new UnityEvent();
        [SerializeField] private UnityEvent onInteracted = new UnityEvent();

        /// <summary>
        /// Zero-allocation read-only list of anchors the player is currently standing inside.
        /// </summary>
        public static IReadOnlyList<RitualAnchor> ActiveInsideAnchors => InsideAnchors;

        /// <summary>Gets the anchor identifier (e.g., <c>pranam</c>, <c>sankalp</c>, <c>arghya</c>).</summary>
        public string AnchorId => anchorId;

        /// <inheritdoc />
        public string PromptKey => promptKey;

        /// <inheritdoc />
        public float HoldSeconds => holdSeconds;

        /// <summary><c>true</c> while the player collider is inside this anchor's trigger volume.</summary>
        public bool IsPlayerInside { get; private set; }

        /// <summary>Gets or sets whether this anchor currently accepts interaction.</summary>
        public bool InteractionEnabled
        {
            get => interactionEnabled;
            set => interactionEnabled = value;
        }

        /// <summary>Gets the UnityEvent invoked when the player enters this anchor.</summary>
        public UnityEvent OnEnter => onEnter ?? (onEnter = new UnityEvent());

        /// <summary>Gets the UnityEvent invoked when the player exits this anchor.</summary>
        public UnityEvent OnExit => onExit ?? (onExit = new UnityEvent());

        /// <summary>Gets the UnityEvent invoked when the anchor is interacted with.</summary>
        public UnityEvent OnInteracted => onInteracted ?? (onInteracted = new UnityEvent());

        /// <summary>C# event raised when the player enters this anchor.</summary>
        public event Action<RitualAnchor> Entered;

        /// <summary>C# event raised when the player exits this anchor.</summary>
        public event Action<RitualAnchor> Exited;

        /// <summary>C# event raised when the anchor is successfully interacted with.</summary>
        public event Action<RitualAnchor> Interacted;

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
                if (col is SphereCollider sphere && triggerRadius > 0f)
                {
                    sphere.radius = triggerRadius;
                }
            }
        }

        private void OnDisable()
        {
            if (IsPlayerInside)
            {
                IsPlayerInside = false;
                InsideAnchors.Remove(this);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsPlayerCollider(other) || IsPlayerInside)
            {
                return;
            }

            IsPlayerInside = true;
            if (!InsideAnchors.Contains(this))
            {
                InsideAnchors.Add(this);
            }

            onEnter?.Invoke();
            Entered?.Invoke(this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsPlayerCollider(other) || !IsPlayerInside)
            {
                return;
            }

            IsPlayerInside = false;
            InsideAnchors.Remove(this);
            onExit?.Invoke();
            Exited?.Invoke(this);
        }

        /// <inheritdoc />
        public bool CanInteract(GameObject actor)
        {
            if (!interactionEnabled || !isActiveAndEnabled)
            {
                return false;
            }

            if (requirePlayerInside && !IsPlayerInside)
            {
                return false;
            }

            if (facingMode != AnchorFacingMode.None)
            {
                Transform facingTransform = Services.TryGet(out IRigSwitcherService rig) && rig.ActiveHeadTransform != null
                    ? rig.ActiveHeadTransform
                    : (actor != null ? actor.transform : null);

                if (facingTransform != null)
                {
                    Vector3 actorForward = facingTransform.forward;
                    actorForward.y = 0f;
                    if (actorForward.sqrMagnitude > 0.0001f)
                    {
                        actorForward.Normalize();
                        Vector3 targetDir;
                        if (facingMode == AnchorFacingMode.MatchAnchorForward)
                        {
                            targetDir = transform.forward;
                        }
                        else
                        {
                            targetDir = transform.position - facingTransform.position;
                        }

                        targetDir.y = 0f;
                        if (targetDir.sqrMagnitude > 0.0001f)
                        {
                            targetDir.Normalize();
                            float angle = Vector3.Angle(actorForward, targetDir);
                            if (angle > facingToleranceDegrees)
                            {
                                return false;
                            }
                        }
                    }
                }
            }

            return true;
        }

        /// <inheritdoc />
        public void Interact(GameObject actor)
        {
            if (!CanInteract(actor))
            {
                return;
            }

            onInteracted?.Invoke();
            Interacted?.Invoke(this);
        }

        /// <summary>
        /// Configures core anchor fields programmatically (e.g., from scene setup scripts).
        /// </summary>
        /// <param name="id">Anchor identifier.</param>
        /// <param name="key">Localization prompt key.</param>
        /// <param name="holdSec">Hold duration in seconds (0 for tap).</param>
        /// <param name="radius">Trigger sphere radius.</param>
        /// <param name="mustBeInside">Require player inside volume to interact.</param>
        /// <param name="facing">Facing validation mode.</param>
        /// <param name="toleranceDeg">Facing tolerance angle in degrees.</param>
        public void Configure(
            string id,
            string key,
            float holdSec,
            float radius,
            bool mustBeInside,
            AnchorFacingMode facing = AnchorFacingMode.None,
            float toleranceDeg = 35.0f)
        {
            anchorId = id;
            promptKey = key;
            holdSeconds = holdSec;
            triggerRadius = radius;
            requirePlayerInside = mustBeInside;
            facingMode = facing;
            facingToleranceDegrees = toleranceDeg;

            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
                if (col is SphereCollider sphere && triggerRadius > 0f)
                {
                    sphere.radius = triggerRadius;
                }
            }
        }

        private static bool IsPlayerCollider(Collider other)
        {
            if (other == null)
            {
                return false;
            }

            if (other.CompareTag("Player"))
            {
                return true;
            }

            Transform root = other.transform.root;
            return root != null && root.CompareTag("Player");
        }

        private void OnDrawGizmos()
        {
            Color wireColor = GetGizmoColorForAnchor(anchorId);
            Gizmos.color = wireColor;

            Collider col = GetComponent<Collider>();
            if (col is BoxCollider box)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawWireCube(box.center, box.size);
                Gizmos.matrix = Matrix4x4.identity;
            }
            else
            {
                float r = col is SphereCollider sc ? sc.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z) : Mathf.Max(0.3f, triggerRadius);
                Vector3 center = col is SphereCollider sc2 ? transform.TransformPoint(sc2.center) : transform.position;
                Gizmos.DrawWireSphere(center, r);
            }

            if (facingMode == AnchorFacingMode.MatchAnchorForward)
            {
                Vector3 origin = transform.position + Vector3.up * 0.25f;
                Vector3 fwd = transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.001f)
                {
                    fwd.Normalize();
                    Gizmos.color = new Color(1f, 0.85f, 0.35f, 0.95f);
                    Gizmos.DrawLine(origin, origin + fwd * 2.2f);
                    Vector3 left = Quaternion.Euler(0f, -facingToleranceDegrees, 0f) * fwd;
                    Vector3 right = Quaternion.Euler(0f, facingToleranceDegrees, 0f) * fwd;
                    Gizmos.DrawLine(origin, origin + left * 1.8f);
                    Gizmos.DrawLine(origin, origin + right * 1.8f);
                }
            }
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(anchorId))
            {
                Debug.LogWarning("[SnanInteraction] RitualAnchor on '" + name + "' has an empty anchorId.", this);
            }

            Collider col = GetComponent<Collider>();
            if (col == null)
            {
                Debug.LogWarning("[SnanInteraction] RitualAnchor on '" + name + "' requires a trigger Collider.", this);
            }
            else if (!col.isTrigger)
            {
                Debug.LogWarning("[SnanInteraction] RitualAnchor Collider on '" + name + "' should have IsTrigger enabled.", this);
            }

            int interactableLayer = LayerMask.NameToLayer("Interactable");
            if (interactableLayer >= 0 && gameObject.layer != interactableLayer)
            {
                Debug.LogWarning("[SnanInteraction] RitualAnchor '" + name + "' should be on the 'Interactable' layer.", this);
            }
        }

        private static Color GetGizmoColorForAnchor(string id)
        {
            if (string.Equals(id, "arghya", StringComparison.OrdinalIgnoreCase)) return new Color(0.93f, 0.77f, 0.55f, 0.9f);
            if (string.Equals(id, "deepdaan", StringComparison.OrdinalIgnoreCase)) return new Color(0.91f, 0.47f, 0.53f, 0.9f);
            if (string.Equals(id, "dip", StringComparison.OrdinalIgnoreCase)) return new Color(0.25f, 0.78f, 0.85f, 0.9f);
            if (string.Equals(id, "enter", StringComparison.OrdinalIgnoreCase)) return new Color(0.35f, 0.85f, 0.65f, 0.9f);
            return new Color(0.75f, 0.35f, 0.85f, 0.9f);
        }
    }
}
