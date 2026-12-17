using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Area404
{
    /// <summary>
    /// A heavy rack of trays and pots hanging from a hook on the ceiling rail. Standing on the hook's plate
    /// (on the rail) while big and heavy (size meter at least <see cref="heavyValue"/>) bends the hook open:
    /// the rack drops. Every guard under it is knocked out (lies down, wakes up after a while like a spat-out
    /// guard). A few seconds later the kitchen's winch pulls the rack back up onto its hook.
    /// </summary>
    public class TrayRack : MonoBehaviour, IRoomShiftable
    {
        [Tooltip("The part that falls (the rack with its trays). Its starting height is where it hangs.")]
        [SerializeField] Transform rack;
        [Tooltip("The plate on top of the rail, over the hook. Stand on it while heavy.")]
        [SerializeField] Collider hookPlate;
        [Tooltip("Size meter value (%) the alien needs to bend the hook open.")]
        [SerializeField, Range(55f, 100f)] float heavyValue = 80f;
        [Tooltip("Height of the floor the rack lands on.")]
        [SerializeField] float floorY = 0f;
        [Tooltip("How far down the rack's pivot is from its lowest point (the rack lands with its bottom on the floor).")]
        [SerializeField, Min(0f)] float pivotAboveBottom = 0.3f;
        [Tooltip("Guards whose feet are inside the rack's footprint, grown by this much, are knocked out.")]
        [SerializeField, Min(0f)] float hitMargin = 0.5f;
        [Tooltip("The rack's footprint (x, z), centered under its pivot.")]
        [SerializeField] Vector2 footprint = new Vector2(4.4f, 2.0f);
        [Tooltip("How long the knocked-out guards stay down.")]
        [SerializeField, Min(1f)] float knockOutSeconds = 14f;
        [Tooltip("Seconds on the floor before the winch pulls the rack back up.")]
        [SerializeField, Min(1f)] float riseAfterSeconds = 16f;
        public UnityEvent onDropped = new UnityEvent();

        Vector3 hangPos;
        public bool IsDown { get; private set; }
        public bool IsMoving { get; private set; }
        public bool IsHanging => !IsDown && !IsMoving;
        public float HeavyValue => heavyValue;
        public Collider HookPlate => hookPlate;
        /// <summary>The guards knocked out by the last drop.</summary>
        public List<Guard> LastKnockedOut { get; } = new List<Guard>();

        void Awake() { if (rack != null) hangPos = rack.position; }

        public void OnRoomShifted(Vector3 delta) => hangPos += delta;

        void Update()
        {
            if (!IsHanging) return;
            var gm = GameManager.Instance;
            var player = gm != null ? gm.Player : null;
            if (player == null || player.Meter == null) return;
            if (player.Meter.Value + 0.01f >= heavyValue && StandsOnPlate(player)) Drop();
        }

        /// <summary>True if the player stands on the hook plate (grounded, feet over the plate).</summary>
        public bool StandsOnPlate(PlayerController player)
        {
            if (hookPlate == null || !player.IsGrounded) return false;
            Bounds b = hookPlate.bounds;
            Vector3 p = player.transform.position;
            float feet = player.Collider != null ? player.Collider.bounds.min.y : p.y;
            return p.x > b.min.x - 0.2f && p.x < b.max.x + 0.2f && p.z > b.min.z - 0.2f && p.z < b.max.z + 0.2f
                   && Mathf.Abs(feet - b.max.y) < 0.35f;
        }

        /// <summary>The hook gives way: the rack falls.</summary>
        public void Drop()
        {
            if (!IsHanging || rack == null) return;
            StartCoroutine(Fall());
        }

        IEnumerator Fall()
        {
            IsMoving = true;
            Debug.Log("[Area404] The hook bends open: the tray rack falls");
            float landY = floorY + pivotAboveBottom;
            float v = 0f;
            Vector3 p = rack.position;
            while (p.y > landY)
            {
                v += 30f * Time.deltaTime;
                p.y = Mathf.Max(landY, p.y - v * Time.deltaTime);
                rack.position = p;
                yield return null;
            }
            IsMoving = false;
            IsDown = true;
            KnockOutGuardsUnder();
            Noise.Make(rack.position, "tray rack crashed down");
            int n = LastKnockedOut.Count;
            if (SwallowHUD.Instance != null)
                SwallowHUD.Instance.Toast(n > 0 ? $"CRASH! {n} guard{(n == 1 ? "" : "s")} knocked out under the trays!" : "CRASH! Nobody was under it...");
            onDropped.Invoke();
            StartCoroutine(RiseLater());
        }

        void KnockOutGuardsUnder()
        {
            LastKnockedOut.Clear();
            Vector3 c = rack.position;
            foreach (var g in FindObjectsByType<Guard>(FindObjectsSortMode.None))
            {
                if (!g.isActiveAndEnabled || g.gameObject.scene != gameObject.scene) continue;
                Vector3 d = g.transform.position - c;
                Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, rack.eulerAngles.y, 0f)) * d;
                if (Mathf.Abs(local.x) > footprint.x / 2f + hitMargin || Mathf.Abs(local.z) > footprint.y / 2f + hitMargin) continue;
                KnockOut(g, c);
            }
        }

        void KnockOut(Guard g, Vector3 rackCenter)
        {
            // Flat on the floor where it stood, head pointing away from the middle of the rack (a starburst of guards).
            Vector3 feet = g.transform.position;
            Vector3 outward = feet - rackCenter;
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.01f) outward = -g.transform.forward;
            var body = g.GetComponent<UnconsciousBody>();
            if (body == null) body = g.gameObject.AddComponent<UnconsciousBody>();
            g.enabled = false;
            body.LieDown(new Vector3(feet.x, floorY, feet.z) + outward.normalized * 0.9f, outward, knockOutSeconds);
            LastKnockedOut.Add(g);
            Debug.Log($"[Area404] {g.name} was knocked out by the tray rack");
        }

        IEnumerator RiseLater()
        {
            yield return new WaitForSeconds(riseAfterSeconds);
            IsMoving = true;
            Vector3 p = rack.position;
            while (p.y < hangPos.y)
            {
                p.y = Mathf.Min(hangPos.y, p.y + 1.5f * Time.deltaTime);
                rack.position = p;
                yield return null;
            }
            IsMoving = false;
            IsDown = false;
            Debug.Log("[Area404] The winch pulled the tray rack back up onto its hook");
        }
    }
}
