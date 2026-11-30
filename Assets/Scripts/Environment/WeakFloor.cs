using UnityEngine;
using UnityEngine.Events;

namespace Area404
{
    /// <summary>Breaks only when the player LANDS on it in heavy gravity. Walking on it is safe.</summary>
    [RequireComponent(typeof(Collider))]
    public class WeakFloor : MonoBehaviour, ILandingReceiver
    {
        [Tooltip("Minimum fall speed on landing (ignores tiny steps).")]
        [SerializeField, Min(0f)] float minLandingSpeed = 2f;
        [SerializeField, Range(1, 4)] int debrisPerSide = 3;
        [SerializeField, Min(0.1f)] float debrisLifetime = 2.5f;
        public UnityEvent onBroken = new UnityEvent();

        public bool IsBroken { get; private set; }

        public void OnPlayerLanded(PlayerController player, float landingSpeed)
        {
            if (IsBroken || player.Meter == null) return;
            if (player.Meter.State != GravityState.Heavy || landingSpeed < minLandingSpeed) return;
            Break(player);
        }

        public void Break(PlayerController player = null)
        {
            if (IsBroken) return;
            IsBroken = true;
            var col = GetComponent<Collider>();
            var rend = GetComponent<Renderer>();
            col.enabled = false;
            SpawnDebris(rend, player);
            if (rend != null) rend.enabled = false;
            onBroken.Invoke();
        }

        void SpawnDebris(Renderer rend, PlayerController player)
        {
            if (rend == null) return;
            Bounds b = rend.bounds;
            Vector3 piece = new Vector3(b.size.x / debrisPerSide, b.size.y, b.size.z / debrisPerSide) * 0.9f;
            for (int x = 0; x < debrisPerSide; x++)
            for (int z = 0; z < debrisPerSide; z++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Debris";
                go.layer = 2; // Ignore Raycast: never counts as ground
                go.transform.position = new Vector3(
                    b.min.x + (x + 0.5f) * b.size.x / debrisPerSide, b.center.y,
                    b.min.z + (z + 0.5f) * b.size.z / debrisPerSide);
                go.transform.localScale = piece;
                go.GetComponent<Renderer>().sharedMaterial = rend.sharedMaterial;
                var dc = go.GetComponent<Collider>();
                if (player != null) Physics.IgnoreCollision(dc, player.Collider);
                var rb = go.AddComponent<Rigidbody>();
                rb.AddTorque(Random.insideUnitSphere * 3f, ForceMode.VelocityChange);
                Destroy(go, debrisLifetime);
            }
        }
    }
}
