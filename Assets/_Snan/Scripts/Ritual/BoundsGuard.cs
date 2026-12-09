using System;
using Snan.Core;
using UnityEngine;

namespace Snan.Ritual
{
    /// <summary>
    /// Enforces playable area boundaries using one or more trigger <see cref="BoxCollider"/>s on this GameObject.
    /// If the player steps outside the union of allowed boxes, <see cref="BoundsGuard"/> gently clamps/pushes
    /// the player back inside with zero Update heap allocations.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class BoundsGuard : MonoBehaviour
    {
        [SerializeField] private BoxCollider[] allowedBoxes = Array.Empty<BoxCollider>();
        [SerializeField] private float inwardMargin = 0.2f;
        [SerializeField] private float pushBackSpeed = 12f;

        private Transform _cachedPlayer;
        private CharacterController _cachedCc;

        /// <summary>Gets the configured allowed boundary boxes.</summary>
        public BoxCollider[] AllowedBoxes => allowedBoxes;

        private void Reset()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box != null)
            {
                box.isTrigger = true;
            }
        }

        private void Awake()
        {
            RefreshBoxes();
        }

        private void LateUpdate()
        {
            if (allowedBoxes == null || allowedBoxes.Length == 0)
            {
                return;
            }

            Transform player = ResolvePlayer();
            if (player == null)
            {
                return;
            }

            Vector3 current = player.position;
            if (IsInsideAnyBox(current, allowedBoxes))
            {
                return;
            }

            Vector3 clamped = ClampToNearestBox(current, allowedBoxes, inwardMargin);
            Vector3 next = Vector3.MoveTowards(current, new Vector3(clamped.x, current.y, clamped.z), pushBackSpeed * Time.deltaTime);

            if (_cachedCc != null)
            {
                bool wasEnabled = _cachedCc.enabled;
                _cachedCc.enabled = false;
                player.position = next;
                _cachedCc.enabled = wasEnabled;
            }
            else
            {
                player.position = next;
            }
        }

        /// <summary>
        /// Refreshes the cached array of <see cref="BoxCollider"/> triggers on this GameObject and children.
        /// </summary>
        public void RefreshBoxes()
        {
            allowedBoxes = GetComponentsInChildren<BoxCollider>(true);
            for (int i = 0; i < allowedBoxes.Length; i++)
            {
                if (allowedBoxes[i] != null && !allowedBoxes[i].isTrigger)
                {
                    allowedBoxes[i].isTrigger = true;
                }
            }
        }

        /// <summary>
        /// Configures a single trigger box size and center (used by setup scripts and tests).
        /// </summary>
        public void Configure(Vector3 center, Vector3 size, float margin = 0.2f)
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null)
            {
                box = gameObject.AddComponent<BoxCollider>();
            }

            box.isTrigger = true;
            box.center = center;
            box.size = size;
            inwardMargin = Mathf.Max(0f, margin);
            RefreshBoxes();
        }

        /// <summary>
        /// Checks whether <paramref name="worldPos"/> lies within at least one box in <paramref name="boxes"/>.
        /// </summary>
        public static bool IsInsideAnyBox(Vector3 worldPos, BoxCollider[] boxes)
        {
            if (boxes == null || boxes.Length == 0)
            {
                return true;
            }

            for (int i = 0; i < boxes.Length; i++)
            {
                BoxCollider box = boxes[i];
                if (box == null || !box.enabled)
                {
                    continue;
                }

                Vector3 local = box.transform.InverseTransformPoint(worldPos) - box.center;
                Vector3 half = box.size * 0.5f;
                if (Mathf.Abs(local.x) <= half.x &&
                    Mathf.Abs(local.y) <= half.y &&
                    Mathf.Abs(local.z) <= half.z)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Clamps <paramref name="worldPos"/> onto the closest point inside <paramref name="boxes"/> with <paramref name="margin"/>.
        /// </summary>
        public static Vector3 ClampToNearestBox(Vector3 worldPos, BoxCollider[] boxes, float margin = 0.2f)
        {
            if (boxes == null || boxes.Length == 0)
            {
                return worldPos;
            }

            float bestDistSq = float.MaxValue;
            Vector3 bestWorld = worldPos;

            for (int i = 0; i < boxes.Length; i++)
            {
                BoxCollider box = boxes[i];
                if (box == null || !box.enabled)
                {
                    continue;
                }

                Transform tf = box.transform;
                Vector3 local = tf.InverseTransformPoint(worldPos) - box.center;
                Vector3 half = box.size * 0.5f;

                float mx = Mathf.Min(margin, Mathf.Max(0f, half.x - 0.05f));
                float mz = Mathf.Min(margin, Mathf.Max(0f, half.z - 0.05f));

                Vector3 clampedLocal = new Vector3(
                    Mathf.Clamp(local.x, -half.x + mx, half.x - mx),
                    Mathf.Clamp(local.y, -half.y, half.y),
                    Mathf.Clamp(local.z, -half.z + mz, half.z - mz));

                Vector3 candidateWorld = tf.TransformPoint(clampedLocal + box.center);
                float dSq = (candidateWorld - worldPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestWorld = candidateWorld;
                }
            }

            return bestWorld;
        }

        private Transform ResolvePlayer()
        {
            if (Services.TryGet(out IRigSwitcherService rig) && rig.ActiveRig != null && rig.ActiveRig.activeInHierarchy)
            {
                if (_cachedPlayer != rig.ActiveRig.transform)
                {
                    _cachedPlayer = rig.ActiveRig.transform;
                    _cachedCc = rig.ActiveRig.GetComponent<CharacterController>();
                }

                return _cachedPlayer;
            }

            if (_cachedPlayer == null || !_cachedPlayer.gameObject.activeInHierarchy)
            {
                _cachedPlayer = null;
                _cachedCc = null;
                GameObject go = GameObject.FindGameObjectWithTag("Player");
                if (go != null && go.activeInHierarchy)
                {
                    _cachedPlayer = go.transform;
                    _cachedCc = go.GetComponent<CharacterController>();
                }
            }

            return _cachedPlayer;
        }

        private void OnDrawGizmos()
        {
            BoxCollider[] boxes = GetComponentsInChildren<BoxCollider>(true);
            Gizmos.color = new Color(0.35f, 0.90f, 0.50f, 0.85f);
            for (int i = 0; i < boxes.Length; i++)
            {
                BoxCollider b = boxes[i];
                if (b == null) continue;
                Gizmos.matrix = b.transform.localToWorldMatrix;
                Gizmos.DrawWireCube(b.center, b.size);
            }

            Gizmos.matrix = Matrix4x4.identity;
        }

        private void OnValidate()
        {
            BoxCollider[] boxes = GetComponentsInChildren<BoxCollider>(true);
            if (boxes == null || boxes.Length == 0)
            {
                Debug.LogWarning("[SnanMarker] PlayableBounds '" + name + "' requires at least one BoxCollider.", this);
                return;
            }

            for (int i = 0; i < boxes.Length; i++)
            {
                if (boxes[i] != null && !boxes[i].isTrigger)
                {
                    Debug.LogWarning("[SnanMarker] PlayableBounds BoxCollider on '" + boxes[i].name + "' should have IsTrigger enabled.", boxes[i]);
                }
            }
        }
    }
}
