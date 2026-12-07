using UnityEngine;
using UnityEngine.Events;

namespace Area404
{
    /// <summary>
    /// A wooden crate you stand on and break by landing on it in heavy gravity, several times.
    /// Put this on the crate root; the solid crate body (renderer + collider) is a child.
    /// What's inside (e.g. the hammer) appears when it breaks.
    /// </summary>
    public class BreakableCrate : MonoBehaviour, ILandingReceiver
    {
        [SerializeField, Range(1, 6)] int hitsToBreak = 3;
        [SerializeField, Min(0f)] float minLandingSpeed = 2f;
        [Tooltip("The solid crate (renderer + collider), hidden when it breaks.")]
        [SerializeField] Renderer crateBody;
        [Tooltip("Hidden inside the crate; shown when it breaks.")]
        [SerializeField] GameObject[] contents = new GameObject[0];
        [SerializeField] Color crackedColor = new Color(0.4f, 0.27f, 0.14f);
        [SerializeField, Min(0.1f)] float plankLifetime = 3f;
        public UnityEvent onBroken = new UnityEvent();

        int hits;
        Color startColor;
        MaterialPropertyBlock block;

        public int Hits => hits;
        public int HitsToBreak => hitsToBreak;
        public bool IsBroken { get; private set; }
        public GameObject[] Contents => contents;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            if (crateBody != null) startColor = crateBody.sharedMaterial.GetColor("_BaseColor");
            foreach (var c in contents) if (c != null) c.SetActive(false);
            // A guard who sees the smashed crate with its hammer gone knows something is wrong.
            Evidence.Attach(gameObject, "the smashed crate with its hammer gone", () => IsBroken && ContentsGone(), Vector3.up * 0.5f);
        }

        /// <summary>Everything that was inside has been taken (swallowed, or carried away).</summary>
        public bool ContentsGone()
        {
            foreach (var c in contents)
            {
                if (c == null || !c.activeInHierarchy) continue;
                Vector3 d = c.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < 2.5f) return false; // still lying here
            }
            return true;
        }

        public void OnPlayerLanded(PlayerController player, float landingSpeed)
        {
            if (IsBroken || player.Meter == null) return;
            if (player.Meter.State != GravityState.Heavy || landingSpeed < minLandingSpeed) return;
            hits++;
            if (hits >= hitsToBreak) { Break(player); return; }
            if (crateBody != null)
            {
                crateBody.GetPropertyBlock(block);
                block.SetColor("_BaseColor", Color.Lerp(startColor, crackedColor, hits / (float)hitsToBreak));
                crateBody.SetPropertyBlock(block);
            }
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast($"The crate cracks! ({hits}/{hitsToBreak})");
        }

        /// <summary>Smash the crate (loud: patrolling guards come to look). <paramref name="silent"/> skips the noise.</summary>
        public void Break(PlayerController player = null, bool silent = false)
        {
            if (IsBroken) return;
            IsBroken = true;
            if (!silent) Noise.Make(transform.position, "wooden crate smashed");
            if (crateBody != null)
            {
                SpawnPlanks(crateBody.bounds, crateBody.sharedMaterial, player);
                crateBody.gameObject.SetActive(false);
            }
            foreach (var c in contents)
            {
                if (c == null) continue;
                c.SetActive(true);
                var rb = c.GetComponent<Rigidbody>();
                if (rb != null) rb.linearVelocity = Vector3.up * 2f;
            }
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast("The crate broke open - there's a hammer inside!");
            onBroken.Invoke();
        }

        void SpawnPlanks(Bounds b, Material mat, PlayerController player)
        {
            for (int i = 0; i < 6; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Plank";
                go.layer = 2; // Ignore Raycast: never ground
                go.transform.position = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y), Random.Range(b.min.z, b.max.z));
                go.transform.localScale = new Vector3(Random.Range(0.6f, 1.1f), 0.08f, 0.18f);
                go.transform.rotation = Random.rotation;
                go.GetComponent<Renderer>().sharedMaterial = mat;
                if (player != null) Physics.IgnoreCollision(go.GetComponent<Collider>(), player.Collider);
                var rb = go.AddComponent<Rigidbody>();
                rb.AddForce((go.transform.position - b.center).normalized * 2.5f + Vector3.up * 1.5f, ForceMode.VelocityChange);
                Destroy(go, plankLifetime);
            }
        }
    }
}
