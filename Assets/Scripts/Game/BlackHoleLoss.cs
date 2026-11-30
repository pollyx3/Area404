using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Area404
{
    /// <summary>
    /// Temporary loss at 100% gravity: freeze, show a message, then respawn.
    /// The real black-hole effect comes in stage 7; checkpoints in stage 2.
    /// </summary>
    public class BlackHoleLoss : MonoBehaviour
    {
        [SerializeField] GravityMeter meter;
        [SerializeField] PlayerController player;
        [SerializeField] Text message;
        [SerializeField, Min(0f)] float freezeSeconds = 1.5f;

        bool running;

        void OnEnable() { if (meter != null) meter.onBlackHole.AddListener(OnBlackHole); }
        void OnDisable() { if (meter != null) meter.onBlackHole.RemoveListener(OnBlackHole); }

        void Start() { if (message != null) message.gameObject.SetActive(false); }

        void OnBlackHole()
        {
            if (!running) StartCoroutine(LossSequence());
        }

        IEnumerator LossSequence()
        {
            running = true;
            if (message != null) message.gameObject.SetActive(true);
            float previousScale = Time.timeScale;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(freezeSeconds);
            Time.timeScale = previousScale;
            if (player != null) player.Respawn();
            meter.ResetToNormal();
            if (message != null) message.gameObject.SetActive(false);
            running = false;
        }
    }
}
