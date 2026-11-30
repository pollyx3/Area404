using UnityEngine;
using UnityEngine.Events;

namespace Area404
{
    /// <summary>
    /// Reacts only to heavy gravity: the player must stand on it while heavy.
    /// Put this on a trigger collider just above the plate.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PressurePlate : MonoBehaviour
    {
        [SerializeField] Door[] doors;
        [Tooltip("Stay pressed (doors stay open) after the player leaves.")]
        [SerializeField] bool latch = true;
        [SerializeField] Transform plateVisual;
        [SerializeField] Renderer plateRenderer;
        [SerializeField] Color idleColor = new Color(0.75f, 0.55f, 0.2f);
        [SerializeField] Color pressedColor = new Color(0.3f, 0.9f, 0.4f);
        [SerializeField, Min(0f)] float pressDepth = 0.06f;
        public UnityEvent onPressed = new UnityEvent();
        public UnityEvent onReleased = new UnityEvent();

        Vector3 visualUp;
        MaterialPropertyBlock block;
        bool heavyOnPlate;

        public bool IsPressed { get; private set; }

        void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (plateVisual != null) visualUp = plateVisual.localPosition;
            block = new MaterialPropertyBlock();
            Paint(idleColor);
        }

        void FixedUpdate()
        {
            // Trigger callbacks run after FixedUpdate; evaluate what the last step saw, then reset.
            if (heavyOnPlate) SetPressed(true);
            else if (!latch) SetPressed(false);
            heavyOnPlate = false;
        }

        void OnTriggerStay(Collider other)
        {
            var player = PlayerController.FromCollider(other);
            if (player == null || player.Meter == null) return;
            if (player.Meter.State == GravityState.Heavy && player.IsGrounded) heavyOnPlate = true;
        }

        void SetPressed(bool pressed)
        {
            if (IsPressed == pressed) return;
            IsPressed = pressed;
            if (doors != null) foreach (var d in doors) if (d != null) d.SetOpen(pressed);
            if (plateVisual != null) plateVisual.localPosition = visualUp + (pressed ? Vector3.down * pressDepth : Vector3.zero);
            Paint(pressed ? pressedColor : idleColor);
            (pressed ? onPressed : onReleased).Invoke();
        }

        void Paint(Color c)
        {
            if (plateRenderer == null) return;
            plateRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            plateRenderer.SetPropertyBlock(block);
        }
    }
}
