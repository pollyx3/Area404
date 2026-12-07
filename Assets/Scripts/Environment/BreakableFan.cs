using UnityEngine;
using UnityEngine.Events;

namespace Area404
{
    /// <summary>A spinning fan blocking a vent. One hammer blow smashes it and opens the way.</summary>
    public class BreakableFan : MonoBehaviour, IHammerable
    {
        [SerializeField] Transform blades;
        [Tooltip("The solid part that blocks the vent until the fan is broken.")]
        [SerializeField] Collider blocker;
        [SerializeField] float spinDegreesPerSecond = 540f;
        [SerializeField, Min(0.1f)] float pieceLifetime = 3f;
        public UnityEvent onBroken = new UnityEvent();

        public bool IsBroken { get; private set; }
        public float BrokenAt { get; private set; } = float.MaxValue;

        void Update()
        {
            if (!IsBroken && blades != null) blades.Rotate(0f, 0f, spinDegreesPerSecond * Time.deltaTime, Space.Self);
        }

        public void OnHammerHit(PlayerController by) => Break(by);

        /// <summary>Smash the fan (loud: patrolling guards come to look). <paramref name="silent"/> skips the noise.</summary>
        public void Break(PlayerController by = null, bool silent = false)
        {
            if (IsBroken) return;
            IsBroken = true;
            BrokenAt = Time.time;
            if (!silent) Noise.Make(transform.position, "vent fan smashed");
            if (blocker != null) blocker.enabled = false;
            if (blades != null)
            {
                foreach (var r in blades.GetComponentsInChildren<Renderer>())
                {
                    var go = Instantiate(r.gameObject, r.transform.position, r.transform.rotation);
                    go.name = "FanPiece";
                    go.layer = 2;
                    go.transform.localScale = r.transform.lossyScale;
                    foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
                    var box = go.AddComponent<BoxCollider>();
                    if (by != null) Physics.IgnoreCollision(box, by.Collider);
                    var rb = go.AddComponent<Rigidbody>();
                    rb.AddForce(-transform.forward * 3f + Random.insideUnitSphere * 2f, ForceMode.VelocityChange);
                    rb.AddTorque(Random.insideUnitSphere * 10f, ForceMode.VelocityChange);
                    Destroy(go, pieceLifetime);
                }
                blades.gameObject.SetActive(false);
            }
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast("You smashed the fan! Jump into the vent.");
            onBroken.Invoke();
        }
    }
}
