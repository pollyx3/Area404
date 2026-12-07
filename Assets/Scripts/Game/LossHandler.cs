using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Area404
{
    /// <summary>
    /// Every way of losing goes through here (caught by a guard, burned...):
    /// freeze, show a message, reset the meter and return to the checkpoint.
    /// The real catch cutscene comes in stage 7.
    /// </summary>
    public class LossHandler : MonoBehaviour
    {
        public static LossHandler Instance { get; private set; }

        [SerializeField] GravityMeter meter;
        [SerializeField] GameManager gameManager;
        [SerializeField] Text message;
        [SerializeField, Min(0f)] float freezeSeconds = 1.5f;

        public bool IsRunning { get; private set; }
        public string LastTitle { get; private set; }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start() { if (message != null) message.gameObject.SetActive(false); }

        public void Lose(string title, string subtitle)
        {
            if (IsRunning) return;
            StartCoroutine(LossSequence(title, subtitle));
        }

        IEnumerator LossSequence(string title, string subtitle)
        {
            IsRunning = true;
            LastTitle = title;
            if (message != null)
            {
                message.text = $"{title}\n<size=40>{subtitle}</size>";
                message.gameObject.SetActive(true);
            }
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(freezeSeconds);
            Time.timeScale = 1f;
            meter.ResetToNormal();
            // Back to normal size at once (no slow deflate inside the checkpoint room, e.g. the glass tank).
            var balloon = meter != null ? meter.GetComponent<BalloonSize>() : null;
            if (balloon != null) balloon.SnapToTarget();
            // The checkpoint room reloads with its originals, so whatever was swallowed is gone.
            var swallower = meter != null ? meter.GetComponent<Swallower>() : null;
            if (swallower != null) swallower.ClearBelly();
            if (gameManager != null) gameManager.ReturnToCheckpoint();
            if (message != null) message.gameObject.SetActive(false);
            // Stay "running" until the checkpoint room has loaded, so no guard re-catches during the swap.
            yield return null;
            yield return null;
            IsRunning = false;
        }
    }
}
