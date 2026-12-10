using UnityEngine;

namespace Area404
{
    /// <summary>
    /// A colored cartridge (Room_04). Swallow it (it sits on a shelf: jump and press E), carry it to the
    /// <see cref="CartridgeSlot"/> and press F there: it opens the door of the same color.
    /// Put on a swallowable object (Swallowable, kind Object).
    /// </summary>
    [RequireComponent(typeof(Swallowable))]
    public class Cartridge : MonoBehaviour
    {
        [Tooltip("The color's name, shown in messages (\"the red cartridge\").")]
        [SerializeField] string colorName = "red";
        [SerializeField] Color color = new Color(0.95f, 0.2f, 0.2f);
        [Tooltip("The door this cartridge opens.")]
        [SerializeField] Door door;

        public string ColorName => colorName;
        public Color Color => color;
        public Door Door => door;
        public Swallowable Swallowable => GetComponent<Swallowable>();

        void Start()
        {
            var block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", color);
                r.SetPropertyBlock(block);
            }
        }
    }
}
