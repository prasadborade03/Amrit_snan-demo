using Snan.Core;
using UnityEngine;

namespace Snan.Ritual
{
    /// <summary>
    /// Environment integration marker defining the player's spawn position and initial facing direction.
    /// Moves the <c>Player</c>-tagged root on <see cref="Start"/> when <see cref="teleportPlayerOnStart"/> is enabled.
    /// </summary>
    public sealed class PlayerSpawnPoint : MonoBehaviour
    {
        [SerializeField] private bool teleportPlayerOnStart = true;

        private void Start()
        {
            if (!teleportPlayerOnStart)
            {
                return;
            }

            TeleportPlayerToSpawn();
        }

        /// <summary>
        /// Teleports the active <c>Player</c>-tagged object to this spawn point's position and rotation.
        /// </summary>
        public void TeleportPlayerToSpawn()
        {
            GameObject player = Services.TryGet(out IRigSwitcherService rig) && rig.ActiveRig != null
                ? rig.ActiveRig
                : GameObject.FindGameObjectWithTag("Player");
            if (player == null || !player.activeInHierarchy)
            {
                return;
            }

            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.SetPositionAndRotation(transform.position, transform.rotation);
            if (cc != null) cc.enabled = true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.25f, 0.92f, 0.45f, 0.9f);
            Vector3 p = transform.position;
            Gizmos.DrawWireSphere(p + Vector3.up * 0.35f, 0.32f);
            Gizmos.DrawWireSphere(p + Vector3.up * 1.45f, 0.32f);
            Gizmos.DrawLine(p + new Vector3(-0.32f, 0.35f, 0f), p + new Vector3(-0.32f, 1.45f, 0f));
            Gizmos.DrawLine(p + new Vector3(0.32f, 0.35f, 0f), p + new Vector3(0.32f, 1.45f, 0f));

            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f)
            {
                fwd.Normalize();
                Vector3 arrowOrigin = p + Vector3.up * 0.9f;
                Vector3 arrowTip = arrowOrigin + fwd * 1.5f;
                Gizmos.DrawLine(arrowOrigin, arrowTip);
                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                Gizmos.DrawLine(arrowTip, arrowTip - fwd * 0.35f + right * 0.25f);
                Gizmos.DrawLine(arrowTip, arrowTip - fwd * 0.35f - right * 0.25f);
            }
        }

        private void OnValidate()
        {
            if (transform.localScale != Vector3.one)
            {
                Debug.LogWarning("[SnanMarker] PlayerSpawn '" + name + "' should keep scale (1,1,1).", this);
            }
        }
    }
}
