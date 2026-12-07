using UnityEngine;
using UnityEngine.Events;

namespace Area404
{
    /// <summary>
    /// The experiment tank the alien starts in. Put on the tank's base (the floor inside it).
    /// Grow big (Up arrow) inside it: when the alien almost fills the tank the glass cracks,
    /// and when it fills the tank (head against the lid) the glass shatters. That is loud:
    /// patrolling guards come to look, and a guard who sees the shattered tank raises the alert.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class GlassTank : MonoBehaviour
    {
        [Tooltip("Glass walls and lid that shatter.")]
        [SerializeField] Renderer[] glass = new Renderer[0];
        [Tooltip("The glass starts cracking when the alien's head is this close to the lid.")]
        [SerializeField, Min(0f)] float crackMargin = 0.25f;
        [SerializeField] Color crackedColor = new Color(0.85f, 0.95f, 1f, 0.55f);
        [SerializeField, Min(0.1f)] float shardLifetime = 3f;
        public UnityEvent onCracked = new UnityEvent();
        public UnityEvent onBroken = new UnityEvent();

        MaterialPropertyBlock block;
        Bounds inside;
        float lidBottom = float.PositiveInfinity;

        public bool IsCracked { get; private set; }
        public bool IsBroken { get; private set; }
        /// <summary>How high the alien's head must reach to shatter the glass (the underside of the lid).</summary>
        public float LidBottom => lidBottom;

        void Awake()
        {
            bool first = true;
            foreach (var r in glass)
            {
                if (r == null) continue;
                if (first) { inside = r.bounds; first = false; } else inside.Encapsulate(r.bounds);
                lidBottom = float.IsPositiveInfinity(lidBottom) ? r.bounds.min.y : Mathf.Max(lidBottom, r.bounds.min.y);
            }
            // A guard who sees the shattered tank knows something is wrong.
            Evidence.Attach(gameObject, "the shattered glass tank", () => IsBroken, Vector3.up * 0.6f);
        }

        void Update()
        {
            if (IsBroken) return;
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            // Only growing counts, not jumping: measure while the alien stands on the tank floor.
            if (player == null || !player.IsGrounded) return;
            Vector3 p = player.transform.position;
            if (p.x < inside.min.x || p.x > inside.max.x || p.z < inside.min.z || p.z > inside.max.z) return;
            var balloon = player.GetComponent<BalloonSize>();
            if (balloon == null) return;

            // Height of the alien at its current size (without the bounce), standing on the tank floor.
            Bounds col = player.Collider.bounds;
            float head = col.min.y + col.size.y * balloon.Size;
            if (head >= lidBottom - 0.02f) Break(player);
            else if (!IsCracked && head >= lidBottom - crackMargin) Crack();
        }

        void Crack()
        {
            IsCracked = true;
            block ??= new MaterialPropertyBlock();
            foreach (var r in glass)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", crackedColor);
                r.SetPropertyBlock(block);
            }
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast("The glass is cracking! Grow a bit more...");
            onCracked.Invoke();
        }

        /// <summary>Shatter the tank. <paramref name="silent"/> skips the noise (tests that only need the tank gone).</summary>
        public void Break(PlayerController player = null, bool silent = false)
        {
            if (IsBroken) return;
            IsBroken = true;
            foreach (var r in glass)
            {
                if (r == null) continue;
                SpawnShards(r, player);
                r.gameObject.SetActive(false);
            }
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast("You burst out of the tank!");
            if (!silent) Noise.Make(transform.position, "glass tank shattered");
            onBroken.Invoke();
        }

        void SpawnShards(Renderer panel, PlayerController player)
        {
            Bounds b = panel.bounds;
            for (int i = 0; i < 5; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Shard";
                go.layer = 2; // Ignore Raycast: never ground
                go.transform.position = new Vector3(
                    Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y), Random.Range(b.min.z, b.max.z));
                go.transform.localScale = new Vector3(Random.Range(0.1f, 0.3f), Random.Range(0.1f, 0.35f), 0.04f);
                go.transform.rotation = Random.rotation;
                go.GetComponent<Renderer>().sharedMaterial = panel.sharedMaterial;
                if (player != null) Physics.IgnoreCollision(go.GetComponent<Collider>(), player.Collider);
                var rb = go.AddComponent<Rigidbody>();
                rb.AddForce((go.transform.position - b.center).normalized * 2f + Vector3.up, ForceMode.VelocityChange);
                Destroy(go, shardLifetime);
            }
        }
    }
}
