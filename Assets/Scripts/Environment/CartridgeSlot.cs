using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Area404
{
    /// <summary>
    /// The cartridge slot (Room_04). It holds one <see cref="Cartridge"/> at a time and keeps that
    /// cartridge's door open. With a cartridge in the belly, stand next to it and press F: the cartridge
    /// goes in and its door opens. The cartridge that was in it pops out onto the floor and its door
    /// closes (unless something is in the way: see <see cref="Door"/>).
    /// F anywhere else with a cartridge in the belly shows a reminder.
    /// </summary>
    public class CartridgeSlot : MonoBehaviour
    {
        static readonly List<CartridgeSlot> all = new List<CartridgeSlot>();
        public static IReadOnlyList<CartridgeSlot> All => all;

        [Tooltip("Where an inserted cartridge sits (sticking out of the slot).")]
        [SerializeField] Transform holder;
        [Tooltip("The floor point in front of the slot where the old cartridge lands when it pops out.")]
        [SerializeField] Transform ejectPoint;
        [Tooltip("How close (meters, along the floor) the player must stand to use it.")]
        [SerializeField, Min(0.5f)] float useRange = 2.2f;
        [SerializeField] string farAwayMessage = "Please insert the cartridge into the slot";
        [SerializeField] string noCartridgeMessage = "The slot takes a cartridge. They're up on the shelves: jump and press E";

        InputAction useAction;

        /// <summary>The cartridge in the slot, or null.</summary>
        public Cartridge Inserted { get; private set; }

        void Awake()
        {
            useAction = new InputAction("UseSlot", InputActionType.Button);
            useAction.AddBinding("<Keyboard>/f");
            useAction.AddBinding("<Gamepad>/rightTrigger");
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

        public static CartridgeSlot NearestInRange(Vector3 playerPosition)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i].InRange(playerPosition)) return all[i];
            return null;
        }

        /// <summary>The cartridge in the belly, or null.</summary>
        public static Cartridge CartridgeIn(Swallower swallower)
        {
            var held = swallower != null ? swallower.Held : null;
            return held != null ? held.GetComponent<Cartridge>() : null;
        }

        /// <summary>Same as pressing F. Returns true if a cartridge went in.</summary>
        public bool Use(Swallower swallower)
        {
            if (swallower == null) return false;
            var hud = SwallowHUD.Instance;
            var cartridge = CartridgeIn(swallower);
            if (!InRange(swallower.transform.position))
            {
                if (cartridge != null && hud != null) hud.Toast(farAwayMessage);
                return false;
            }
            if (cartridge == null)
            {
                if (hud != null) hud.Toast(noCartridgeMessage);
                return false;
            }
            return Insert(swallower);
        }

        /// <summary>Put the cartridge from the belly into the slot (the player must be in range).</summary>
        public bool Insert(Swallower swallower)
        {
            if (CartridgeIn(swallower) == null) return false;
            var cartridge = swallower.Release().GetComponent<Cartridge>();

            var old = Inserted;
            if (old != null) Eject(old);

            Inserted = cartridge;
            var t = cartridge.transform;
            t.SetParent(holder != null ? holder : transform, false);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            cartridge.gameObject.SetActive(true); // shown in the slot; its colliders stay off, so it can't be swallowed there
            if (cartridge.Door != null) cartridge.Door.Open();

            string msg = $"The {cartridge.ColorName} door opens!";
            if (old != null) msg = $"The {old.ColorName} cartridge pops out and its door closes. " + msg;
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast(msg);
            Debug.Log($"[Area404] {cartridge.ColorName} cartridge in the slot" + (old != null ? $", {old.ColorName} out" : ""));
            return true;
        }

        void Eject(Cartridge c)
        {
            Inserted = null;
            if (c.Door != null) c.Door.Close();
            var t = c.transform;
            t.SetParent(null, true);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(c.gameObject, gameObject.scene);
            Vector3 drop = ejectPoint != null ? ejectPoint.position : transform.position + transform.forward;
            Vector3 forward = ejectPoint != null ? ejectPoint.forward : transform.forward;
            c.Swallowable.OnSpat(drop, forward);
        }

        /// <summary>What the HUD shows while the player stands next to the slot.</summary>
        public string Prompt(Swallower swallower)
        {
            var c = CartridgeIn(swallower);
            if (c != null) return $"F  Insert the {c.ColorName} cartridge";
            return Inserted != null ? $"Slot: {Inserted.ColorName} cartridge" : "Slot: empty. Bring a cartridge";
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, useRange);
        }
    }
}
