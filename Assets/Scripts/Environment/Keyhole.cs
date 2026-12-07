using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Area404
{
    /// <summary>
    /// A keyhole that opens a door. Swallow the guard carrying the matching <see cref="GuardKey"/>,
    /// stand next to the keyhole and press F. The lock is plain gray, so the player has to find out
    /// which key it takes: trying a wrong key flashes the lock in its key's color for a moment.
    /// </summary>
    public class Keyhole : MonoBehaviour
    {
        static readonly List<Keyhole> all = new List<Keyhole>();
        public static IReadOnlyList<Keyhole> All => all;

        [SerializeField] Door door;
        [Tooltip("Must match the GuardKey's Key Name, e.g. \"blue\".")]
        [SerializeField] string keyName = "blue";
        [Tooltip("The color of the key it takes. Shown only for a moment after a wrong key, and once it is open.")]
        [SerializeField] Color color = new Color(0.2f, 0.45f, 1f);
        [Tooltip("The lock's normal color, which doesn't give away the key.")]
        [SerializeField] Color lockedColor = new Color(0.5f, 0.5f, 0.52f);
        [Tooltip("How long the lock shows its key's color after a wrong key.")]
        [SerializeField, Min(0.1f)] float revealSeconds = 1f;
        [Tooltip("Optional: the keyhole plate that changes color.")]
        [SerializeField] Renderer keyholeVisual;
        [Tooltip("How close (meters, along the floor) the player must stand to use it.")]
        [SerializeField, Min(0.5f)] float useRange = 2.2f;

        InputAction useAction;
        float revealUntil = -1f;

        public Door Door => door;
        /// <summary>True while the lock shows the color of the key it takes.</summary>
        public bool ShowsKeyColor { get; private set; }
        public string KeyName => keyName;
        public bool IsOpen => door != null && door.IsOpen;

        void Awake()
        {
            useAction = new InputAction("UseKeyhole", InputActionType.Button);
            useAction.AddBinding("<Keyboard>/f");
            useAction.AddBinding("<Gamepad>/rightTrigger");
        }

        void OnEnable() { all.Add(this); useAction.Enable(); }
        void OnDisable() { all.Remove(this); useAction.Disable(); }
        void OnDestroy() => useAction.Dispose();

        void Start() => ShowKeyColor(false);

        void ShowKeyColor(bool show)
        {
            ShowsKeyColor = show;
            if (keyholeVisual == null) return;
            var block = new MaterialPropertyBlock();
            keyholeVisual.GetPropertyBlock(block);
            block.SetColor("_BaseColor", show ? color : lockedColor);
            keyholeVisual.SetPropertyBlock(block);
        }

        void Update()
        {
            if (revealUntil >= 0f && Time.time >= revealUntil)
            {
                revealUntil = -1f;
                if (!IsOpen) ShowKeyColor(false);
            }
            if (Time.timeScale == 0f || GameplayLock.Locked || !useAction.WasPressedThisFrame()) return;
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player != null && !player.IsLocked && InRange(player.transform.position)) TryUse(player.GetComponent<Swallower>());
        }

        public bool InRange(Vector3 playerPosition)
        {
            Vector3 d = playerPosition - transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= useRange * useRange;
        }

        /// <summary>The key in the belly (on a swallowed guard), or null.</summary>
        public static GuardKey KeyIn(Swallower swallower)
        {
            var held = swallower != null ? swallower.Held : null;
            return held != null ? held.GetComponentInChildren<GuardKey>(true) : null;
        }

        public bool Fits(GuardKey key) => key != null && key.KeyName == keyName;

        /// <summary>Same as pressing F next to the keyhole. Returns true if the door opened.</summary>
        public bool TryUse(Swallower swallower)
        {
            if (IsOpen) return false;
            var key = KeyIn(swallower);
            var hud = SwallowHUD.Instance;
            if (!Fits(key))
            {
                if (key == null)
                {
                    if (hud != null) hud.Toast("Locked. You need a guard's key");
                    return false;
                }
                // The wrong key: the lock flashes the color of the key it takes.
                if (hud != null) hud.Toast($"The {key.KeyName} key doesn't fit. Look at the lock!");
                ShowKeyColor(true);
                revealUntil = Time.time + revealSeconds;
                return false;
            }
            revealUntil = -1f;
            ShowKeyColor(true);
            if (door != null) door.Open();
            if (hud != null) hud.Toast("Door unlocked!");
            Debug.Log($"[Area404] {name} opened with the {keyName} key");
            return true;
        }

        /// <summary>What the HUD shows while the player stands next to this keyhole.</summary>
        public string Prompt(Swallower swallower)
        {
            if (IsOpen) return null;
            var key = KeyIn(swallower);
            return key != null ? $"F  Try the {key.KeyName} key" : "Door: locked. You need a guard's key";
        }

        public static Keyhole NearestInRange(Vector3 playerPosition)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i].InRange(playerPosition)) return all[i];
            return null;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = color;
            Gizmos.DrawWireSphere(transform.position, useRange);
        }
    }
}
