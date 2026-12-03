using UnityEngine;
using UnityEngine.Events;

namespace Area404
{
    /// <summary>
    /// A metal lock that melts under fire. Progress is kept between bursts, so it can be
    /// melted a little at a time. When fully melted it opens its door.
    /// </summary>
    public class MeltableLock : MonoBehaviour, IHeatable
    {
        [Tooltip("Seconds of fire needed in total.")]
        [SerializeField, Min(0.1f)] float heatNeeded = 12f;
        [SerializeField] Door door;
        [SerializeField] Renderer lockRenderer;
        [SerializeField] Color coldColor = new Color(0.55f, 0.58f, 0.62f);
        [SerializeField] Color hotColor = new Color(1f, 0.45f, 0.1f);
        public UnityEvent onMelted = new UnityEvent();

        static readonly System.Collections.Generic.List<MeltableLock> all = new System.Collections.Generic.List<MeltableLock>();
        public static System.Collections.Generic.IReadOnlyList<MeltableLock> All => all;

        float heat;
        Vector3 startScale;
        MaterialPropertyBlock block;

        void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        void OnDisable() => all.Remove(this);

        public float Progress => Mathf.Clamp01(heat / heatNeeded);
        public float HeatNeeded => heatNeeded;
        public bool IsMelted { get; private set; }

        void Awake()
        {
            startScale = transform.localScale;
            block = new MaterialPropertyBlock();
            Paint(coldColor);
        }

        public void AddHeat(float seconds)
        {
            if (IsMelted || seconds <= 0f) return;
            heat += seconds;
            float p = Progress;
            Paint(Color.Lerp(coldColor, hotColor, Mathf.Sqrt(p)));
            transform.localScale = new Vector3(startScale.x, startScale.y * Mathf.Lerp(1f, 0.4f, p), startScale.z);
            if (p >= 1f) Melt();
        }

        void Melt()
        {
            IsMelted = true;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (lockRenderer != null) lockRenderer.enabled = false;
            if (door != null) door.Open();
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast("The lock melted! The door is open.");
            onMelted.Invoke();
        }

        void Paint(Color c)
        {
            if (lockRenderer == null) return;
            lockRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            lockRenderer.SetPropertyBlock(block);
        }
    }
}
