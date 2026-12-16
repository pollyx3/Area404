using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Area404
{
    /// <summary>
    /// The card reader for the <see cref="AccessKey"/> (Room_05), used like Room_04's cartridge slot: with the
    /// key in the belly, stand next to it and press F. The key goes in for good, the light turns green and the
    /// <see cref="SecurityLockdown"/> starts (cameras off, alarm on, guards come in).
    /// F anywhere else with the key in the belly shows a reminder.
    /// </summary>
    public class AccessKeyReader : MonoBehaviour
    {
        static readonly List<AccessKeyReader> all = new List<AccessKeyReader>();
        public static IReadOnlyList<AccessKeyReader> All => all;

        [Tooltip("Where the inserted key sits (sticking out of the reader).")]
        [SerializeField] Transform holder;
        [Tooltip("What happens when the key goes in.")]
        [SerializeField] SecurityLockdown lockdown;
        [Tooltip("The reader's light: red until the key is in, then green.")]
        [SerializeField] Renderer statusLight;
        [SerializeField] Color waitingColor = new Color(1f, 0.15f, 0.1f);
        [SerializeField] Color acceptedColor = new Color(0.2f, 1f, 0.35f);
        [Tooltip("How close (meters, along the floor) the player must stand to use it.")]
        [SerializeField, Min(0.5f)] float useRange = 2.2f;
        [SerializeField] string farAwayMessage = "Bring the access key to the card reader";
        [SerializeField] string noKeyMessage = "The reader needs the access key. It hangs on the wall under a camera";

        InputAction useAction;

        /// <summary>True once the key is in.</summary>
        public bool Accepted { get; private set; }

        void Awake()
        {
            useAction = new InputAction("UseReader", InputActionType.Button);
            useAction.AddBinding("<Keyboard>/f");
            useAction.AddBinding("<Gamepad>/rightTrigger");
            SetLight(waitingColor);
        }

        void OnEnable() { all.Add(this); useAction.Enable(); }
        void OnDisable() { all.Remove(this); useAction.Disable(); }
        void OnDestroy() => useAction.Dispose();

        void Update()
        {
            if (Time.timeScale == 0f || GameplayLock.Locked || !useAction.WasPressedThisFrame()) return;
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null || player.IsLocked) return;
            Use(player.GetComponent<Swallower>());
        }

        public bool InRange(Vector3 playerPosition)
        {
            Vector3 d = playerPosition - transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= useRange * useRange;
        }

        public static AccessKeyReader NearestInRange(Vector3 playerPosition)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i].InRange(playerPosition)) return all[i];
            return null;
        }

        /// <summary>Same as pressing F. Returns true if the key went in.</summary>
        public bool Use(Swallower swallower)
        {
            if (swallower == null || Accepted) return false;
            var hud = SwallowHUD.Instance;
            var key = AccessKey.In(swallower);
            if (!InRange(swallower.transform.position))
            {
                if (key != null && hud != null) hud.Toast(farAwayMessage);
                return false;
            }
            if (key == null)
            {
                if (hud != null) hud.Toast(noKeyMessage);
                return false;
            }

            var t = swallower.Release().transform;
            t.SetParent(holder != null ? holder : transform, false);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.gameObject.SetActive(true); // shown in the reader; its colliders stay off, so it can't be swallowed there
            Accepted = true;
            SetLight(acceptedColor);
            Debug.Log("[Area404] Access key in the reader");
            if (lockdown != null) lockdown.Begin();
            return true;
        }

        void SetLight(Color c)
        {
            if (statusLight == null) return;
            var block = new MaterialPropertyBlock();
            statusLight.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            statusLight.SetPropertyBlock(block);
        }

        /// <summary>What the HUD shows while the player stands next to the reader.</summary>
        public string Prompt(Swallower swallower)
        {
            if (Accepted) return "Cameras offline";
            return AccessKey.In(swallower) != null ? "F  Insert the access key" : "Card reader: bring the access key";
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, useRange);
        }
    }
}
