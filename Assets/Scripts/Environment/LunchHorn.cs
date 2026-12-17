using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace Area404
{
    /// <summary>
    /// The cafeteria's lunch horn, up on the ceiling rail. The cat squeezes it (F next to it: "Honk") and every
    /// guard in the room comes to stand in the lunch line: each walks to one of the line's spots, faces the
    /// counter and waits there (hungry), then goes back to its post. It can be honked again once the line
    /// has broken up.
    /// </summary>
    public class LunchHorn : MonoBehaviour
    {
        static readonly List<LunchHorn> all = new List<LunchHorn>();
        public static IReadOnlyList<LunchHorn> All => all;

        [Tooltip("Where the guards stand in line (one guard per spot). They face the way each spot's Z axis points.")]
        [SerializeField] Transform[] lineSpots;
        [Tooltip("How long the guards wait in line after they get there.")]
        [SerializeField, Min(1f)] float waitSeconds = 12f;
        [Tooltip("While they wait, each one mills around its spot (a few steps, a look around) this far, across (x) and front to back (z). Zero: they stand still.")]
        [SerializeField] Vector2 millAround = new Vector2(0.35f, 0.6f);
        [Tooltip("The horn's model: it squashes and stretches when honked.")]
        [SerializeField] Transform squash;
        public UnityEvent onHonked = new UnityEvent();

        /// <summary>True from the honk until the line has broken up (it can't be honked meanwhile).</summary>
        public bool IsHonking { get; private set; }
        public int TimesHonked { get; private set; }
        public bool CanHonk => !IsHonking;
        public IReadOnlyList<Transform> LineSpots => lineSpots;

        readonly List<Guard> called = new List<Guard>();

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>HONK HONK: lunch time. Every guard goes to a spot in the line.</summary>
        public void Honk()
        {
            if (IsHonking) return;
            IsHonking = true;
            TimesHonked++;
            Debug.Log("[Area404] The lunch horn honks: the guards line up for lunch");
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast("HONK HONK! Lunch time! The guards crowd around the lunch line.");
            if (squash != null) StartCoroutine(Squash());

            var guards = FindObjectsByType<Guard>(FindObjectsSortMode.None)
                .Where(g => g.isActiveAndEnabled && g.gameObject.scene == gameObject.scene).ToList();
            var spots = lineSpots.Where(s => s != null).ToList();
            called.Clear();
            // Fill the spots one by one with the nearest guard still free.
            foreach (var spot in spots)
            {
                if (guards.Count == 0) break;
                var g = guards.OrderBy(x => (x.transform.position - spot.position).sqrMagnitude).First();
                guards.Remove(g);
                g.Summon(spot.position, spot.eulerAngles.y, waitSeconds, millAround);
                called.Add(g);
            }
            onHonked.Invoke();
            StartCoroutine(WaitForLineToBreakUp());
        }

        IEnumerator WaitForLineToBreakUp()
        {
            yield return new WaitForSeconds(0.5f);
            // Until every called guard is done waiting (or knocked out).
            while (called.Any(g => g != null && g.enabled && g.IsSummoned)) yield return null;
            yield return new WaitForSeconds(1f);
            IsHonking = false;
            Debug.Log("[Area404] The lunch line broke up; the horn can honk again");
        }

        IEnumerator Squash()
        {
            Vector3 rest = squash.localScale;
            for (int honk = 0; honk < 2; honk++)
            {
                for (float t = 0f; t < 0.35f; t += Time.deltaTime)
                {
                    float k = Mathf.Sin(t / 0.35f * Mathf.PI);
                    squash.localScale = Vector3.Scale(rest, new Vector3(1f + 0.25f * k, 1f - 0.2f * k, 1f + 0.25f * k));
                    yield return null;
                }
                squash.localScale = rest;
                yield return new WaitForSeconds(0.08f);
            }
        }
    }
}
