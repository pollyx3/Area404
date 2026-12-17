using System.Collections;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// The cafeteria's lunch break: the guards sit at the tables eating (they still look around). Now and then one
    /// of them gets up for a moment (seconds at the counter, a snack, a stretch) and then sits back down. At the
    /// alien's first cat trick (a swat, pounce or hop) they all jump up, a moment later, and start patrolling.
    /// </summary>
    public class LunchBreak : MonoBehaviour, IRoomShiftable
    {
        [Tooltip("The guards sitting at lunch (each one has Seated At Start and its stand spot).")]
        [SerializeField] Guard[] guards = new Guard[0];
        [Tooltip("How long they stare before they get up (gives the alien time to land).")]
        [SerializeField, Min(0f)] float startledSeconds = 1.2f;
        [SerializeField] string message = "MRRRAOW?! The guards jump up from their lunch and start patrolling!";

        [Header("Now and then one gets up for a moment")]
        [Tooltip("Where each guard (same order as Guards) goes when it gets up: x, z on the floor.")]
        [SerializeField] Vector3[] breakSpots = new Vector3[0];
        [Tooltip("Which way each guard faces there (degrees).")]
        [SerializeField] float[] breakYaw = new float[0];
        [Tooltip("How long it stays there before walking back to its seat.")]
        [SerializeField, Min(0f)] float breakSeconds = 3f;
        [Tooltip("When the first guard gets up (after the room starts).")]
        [SerializeField, Min(0f)] float firstBreakAfter = 5f;
        [Tooltip("How long (random, from x to y seconds) until the next one gets up, once the last one sat back down.")]
        [SerializeField] Vector2 breakEvery = new Vector2(5f, 9f);

        /// <summary>True once the cat made a mess and the break is over.</summary>
        public bool IsOver { get; private set; }
        /// <summary>How many times a guard got up for a moment.</summary>
        public int Breaks { get; private set; }
        /// <summary>No more getting up for a moment (tests that need the guards to stay seated).</summary>
        public bool BreaksPaused { get; set; }

        /// <summary>The room was moved to its place in the facility: move the break spots along.</summary>
        public void OnRoomShifted(Vector3 delta)
        {
            if (breakSpots != null) for (int i = 0; i < breakSpots.Length; i++) breakSpots[i] += delta;
        }

        void OnEnable() => CatPower.Mischief += OnMischief;
        void OnDisable() => CatPower.Mischief -= OnMischief;

        void Start() => StartCoroutine(TakeBreaks());

        void OnMischief(Vector3 where)
        {
            if (IsOver) return;
            IsOver = true;
            Debug.Log("[Area404] The cat made a mess: lunch break over");
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast(message);
            StartCoroutine(GetUp());
        }

        IEnumerator GetUp()
        {
            yield return new WaitForSeconds(startledSeconds);
            foreach (var g in guards)
                if (g != null && g.isActiveAndEnabled) g.StandUp();
        }

        /// <summary>One guard at a time, in turn: up for a moment, back down, a pause, the next one.</summary>
        IEnumerator TakeBreaks()
        {
            int n = Mathf.Min(guards.Length, breakSpots.Length);
            if (n == 0) yield break;
            float wait = firstBreakAfter;
            int next = 0;
            while (!IsOver)
            {
                for (float t = 0f; t < wait && !IsOver; t += Time.deltaTime)
                {
                    yield return null;
                    if (GameplayLock.Locked || BreaksPaused) t -= Time.deltaTime; // the intro, or paused: the clock waits
                }
                if (IsOver) yield break;
                Guard g = null;
                for (int k = 0; k < n && g == null; k++)
                {
                    var c = guards[(next + k) % n];
                    if (c != null && c.isActiveAndEnabled && c.IsSeated && !c.IsOnBreak) { g = c; next = (next + k + 1) % n; }
                }
                wait = Random.Range(breakEvery.x, breakEvery.y);
                if (g == null) continue;
                int i = System.Array.IndexOf(guards, g);
                g.TakeABreak(breakSpots[i], i < breakYaw.Length ? breakYaw[i] : 0f, breakSeconds);
                Breaks++;
                while (g != null && g.isActiveAndEnabled && g.IsOnBreak && !IsOver) yield return null;
            }
        }
    }
}
