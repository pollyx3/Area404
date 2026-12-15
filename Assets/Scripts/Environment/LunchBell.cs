using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace Area404
{
    /// <summary>
    /// The cafeteria's lunch bell. Something falling onto it (the ladle the cat swats off the rail) rings it,
    /// and every guard in the room comes to stand in the lunch line: each walks to one of the line's spots,
    /// faces the counter and waits there (hungry), then goes back to its post. When the line breaks up the
    /// ladle is hung back on the rail, so the bell can be rung again.
    /// </summary>
    public class LunchBell : MonoBehaviour
    {
        [Tooltip("Where the guards stand in line (one guard per spot). They face the way each spot's Z axis points.")]
        [SerializeField] Transform[] lineSpots;
        [Tooltip("How long the guards wait in line after they get there.")]
        [SerializeField, Min(1f)] float waitSeconds = 12f;
        [Tooltip("What rings the bell when it falls into the trigger (the ladle). Empty = anything with a rigidbody.")]
        [SerializeField] Swattable striker;
        [Tooltip("The bell's body: it swings when rung.")]
        [SerializeField] Transform swinging;
        public UnityEvent onRung = new UnityEvent();

        public bool IsRinging { get; private set; }
        public int TimesRung { get; private set; }
        public IReadOnlyList<Transform> LineSpots => lineSpots;

        readonly List<Guard> called = new List<Guard>();

        void OnTriggerEnter(Collider other)
        {
            if (other.attachedRigidbody == null || other.attachedRigidbody.isKinematic) return;
            if (striker != null && other.GetComponentInParent<Swattable>() != striker) return;
            Ring();
        }

        /// <summary>DING DING: lunch time. Every guard goes to a spot in the line.</summary>
        public void Ring()
        {
            if (IsRinging) return;
            IsRinging = true;
            TimesRung++;
            Debug.Log("[Area404] The lunch bell rings: the guards line up for lunch");
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast("DING DING! Lunch time! The guards line up for lunch.");
            if (swinging != null) StartCoroutine(Swing());

            var guards = FindObjectsByType<Guard>(FindObjectsSortMode.None).Where(g => g.isActiveAndEnabled).ToList();
            var spots = lineSpots.Where(s => s != null).ToList();
            called.Clear();
            // Fill the spots one by one with the nearest guard still free.
            foreach (var spot in spots)
            {
                if (guards.Count == 0) break;
                var g = guards.OrderBy(x => (x.transform.position - spot.position).sqrMagnitude).First();
                guards.Remove(g);
                g.Summon(spot.position, spot.eulerAngles.y, waitSeconds);
                called.Add(g);
            }
            onRung.Invoke();
            StartCoroutine(WaitForLineToBreakUp());
        }

        IEnumerator WaitForLineToBreakUp()
        {
            yield return new WaitForSeconds(0.5f);
            // Until every called guard is done waiting (or knocked out).
            while (called.Any(g => g != null && g.enabled && g.IsSummoned)) yield return null;
            yield return new WaitForSeconds(1f);
            if (striker != null) striker.PutBack();
            IsRinging = false;
            Debug.Log("[Area404] The lunch line broke up; the ladle is back on the rail");
        }

        IEnumerator Swing()
        {
            Quaternion rest = swinging.localRotation;
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                float a = Mathf.Sin(t * 22f) * 25f * (1f - t / 1.6f);
                swinging.localRotation = rest * Quaternion.Euler(a, 0f, 0f);
                yield return null;
            }
            swinging.localRotation = rest;
        }
    }
}
