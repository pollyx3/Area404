using System.Collections;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// The cafeteria's lunch break: the guards sit at the tables eating (they still look around). At the
    /// alien's first cat trick (a swat, pounce or hop) they jump up, a moment later, and start patrolling.
    /// </summary>
    public class LunchBreak : MonoBehaviour
    {
        [Tooltip("The guards sitting at lunch (each one has Seated At Start and its stand spot).")]
        [SerializeField] Guard[] guards = new Guard[0];
        [Tooltip("How long they stare before they get up (gives the alien time to land).")]
        [SerializeField, Min(0f)] float startledSeconds = 1.2f;
        [SerializeField] string message = "MRRRAOW?! The guards jump up from their lunch and start patrolling!";

        /// <summary>True once the cat made a mess and the break is over.</summary>
        public bool IsOver { get; private set; }

        void OnEnable() => CatPower.Mischief += OnMischief;
        void OnDisable() => CatPower.Mischief -= OnMischief;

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
    }
}
