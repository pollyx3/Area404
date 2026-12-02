using UnityEngine;
using UnityEngine.Events;

namespace Area404
{
    /// <summary>
    /// The experiment tank the alien starts in. Put on the tank's base (the floor inside it).
    /// Landing on the base in heavy gravity cracks the glass; enough heavy landings shatter it.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class GlassTank : MonoBehaviour, ILandingReceiver
    {
        [Tooltip("Glass walls and lid that shatter.")]
        [SerializeField] Renderer[] glass = new Renderer[0];
        [SerializeField, Range(1, 5)] int hitsToBreak = 2;
        [SerializeField, Min(0f)] float minLandingSpeed = 2f;
        [SerializeField] Color crackedColor = new Color(0.85f, 0.95f, 1f, 0.55f);
        [SerializeField, Min(0.1f)] float shardLifetime = 3f;
        public UnityEvent onCracked = new UnityEvent();
        public UnityEvent onBroken = new UnityEvent();

        int hits;
        MaterialPropertyBlock block;

        public int Hits => hits;
        public bool IsBroken { get; private set; }

        public void OnPlayerLanded(PlayerController player, float landingSpeed)
        {
            if (IsBroken || player.Meter == null) return;
            if (player.Meter.State != GravityState.Heavy || landingSpeed < minLandingSpeed) return;
            hits++;
            if (hits >= hitsToBreak) Break(player);
            else Crack();
        }

        void Crack()
        {
            block ??= new MaterialPropertyBlock();
            foreach (var r in glass)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", crackedColor);
                r.SetPropertyBlock(block);
            }
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast("The glass cracked! Once more...");
            onCracked.Invoke();
        }

        public void Break(PlayerController player = null)
        {
            if (IsBroken) return;
            IsBroken = true;
            foreach (var r in glass)
            {
                if (r == null) continue;
                SpawnShards(r, player);
                r.gameObject.SetActive(false);
            }
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast("You broke out of the tank!");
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
