using System.Collections;
using UnityEngine;

namespace Area404
{
    /// <summary>A door that slides by an offset when opened (by default down into the floor).</summary>
    public class Door : MonoBehaviour
    {
        [SerializeField] Vector3 openOffset = new Vector3(0f, -3.05f, 0f);
        [SerializeField, Min(0.01f)] float duration = 0.6f;

        Vector3 closedPosition;
        Coroutine moving;
        bool initialized;

        public bool IsOpen { get; private set; }

        void Awake() => Init();

        void Init()
        {
            if (initialized) return;
            closedPosition = transform.localPosition;
            initialized = true;
        }

        public void Open() => SetOpen(true);
        public void Close() => SetOpen(false);

        public void SetOpen(bool open)
        {
            Init();
            if (IsOpen == open) return;
            IsOpen = open;
            if (moving != null) StopCoroutine(moving);
            moving = StartCoroutine(Slide(open ? closedPosition + openOffset : closedPosition));
        }

        IEnumerator Slide(Vector3 to)
        {
            Vector3 from = transform.localPosition;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                transform.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            transform.localPosition = to;
            moving = null;
        }
    }
}
