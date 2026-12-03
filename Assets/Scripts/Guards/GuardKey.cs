using UnityEngine;

namespace Area404
{
    /// <summary>
    /// A key carried by a guard. Swallow the guard and its key comes along:
    /// stand next to a <see cref="Keyhole"/> of the same color and press F.
    /// </summary>
    public class GuardKey : MonoBehaviour
    {
        [Tooltip("Must match the keyhole's Key Name exactly, e.g. \"blue\".")]
        [SerializeField] string keyName = "blue";
        [SerializeField] Color color = new Color(0.2f, 0.45f, 1f);
        [Tooltip("Optional: the key model hanging on the guard, colored with Color.")]
        [SerializeField] Renderer keyVisual;

        public string KeyName => keyName;
        public Color Color => color;

        void Start()
        {
            if (keyVisual == null) return;
            var block = new MaterialPropertyBlock();
            keyVisual.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            keyVisual.SetPropertyBlock(block);
        }
    }
}
