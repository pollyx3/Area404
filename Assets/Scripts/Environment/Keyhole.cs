using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Area404
{
    /// <summary>
    /// A colored keyhole that opens a door. Swallow the guard carrying the matching
    /// <see cref="GuardKey"/>, stand next to the keyhole and press F.
    /// </summary>
    public class Keyhole : MonoBehaviour
    {
        static readonly List<Keyhole> all = new List<Keyhole>();
        public static IReadOnlyList<Keyhole> All => all;

        [SerializeField] Door door;
        [Tooltip("Must match the GuardKey's Key Name, e.g. \"blue\".")]
        [SerializeField] string keyName = "blue";
        [SerializeField] Color color = new Color(0.2f, 0.45f, 1f);
        [Tooltip("Optional: the keyhole plate, colored with Color so the player knows which key it takes.")]
        [SerializeField] Renderer keyholeVisual;
        [Tooltip("How close (meters, along the floor) the player must stand to use it.")]
        [SerializeField, Min(0.5f)] float useRange = 2.2f;

        InputAction useAction;

        public Door Door => door;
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

        void Start()
        {
            if (keyholeVisual == null) return;
            var block = new MaterialPropertyBlock();
            keyholeVisual.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            keyholeVisual.SetPropertyBlock(block);
        }

        void Update()
        {
            if (Time.timeScale == 0f || !useAction.WasPressedThisFrame()) return;
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player != null && InRange(player.transform.position)) TryUse(player.GetComponent<Swallower>());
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
                if (hud != null) hud.Toast(key == null
                    ? $"Locked. Swallow the guard with the {keyName} key"
                    : $"The {key.KeyName} key doesn't fit. This lock takes the {keyName} key");
                return false;
            }
            if (door != null) door.Open();
            if (hud != null) hud.Toast("Door unlocked!");
            Debug.Log($"[Area404] {name} opened with the {keyName} key");
            return true;
        }

        /// <summary>What the HUD shows while the player stands next to this keyhole.</summary>
        public string Prompt(Swallower swallower)
        {
            if (IsOpen) return null;
            return Fits(KeyIn(swallower)) ? "F  Unlock door" : $"Door: needs the {keyName} key";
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
