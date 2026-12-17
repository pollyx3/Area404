using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Area404
{
    /// <summary>
    /// A title-screen button that comes alive: pointed at (mouse) or selected (keys / gamepad) it grows a little,
    /// turns alien green and sways; pressed it squashes. Works with any Selectable (a Button, an option card).
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class MenuButton : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] Graphic tint;
        [SerializeField] Color normalColor = new Color(0.91f, 0.99f, 0.98f);
        [SerializeField] Color highlightColor = new Color(0.62f, 0.9f, 0.66f);
        [SerializeField, Min(1f)] float hoverScale = 1.12f;
        [Tooltip("How far it sways (degrees) while highlighted.")]
        [SerializeField, Min(0f)] float sway = 2f;

        Selectable selectable;
        float pressT = 1f;
        float hover;
        float swayPhase;

        public bool IsHighlighted { get; private set; }
        public Graphic Tint => tint;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            swayPhase = Random.value * 10f;
        }

        void OnDisable()
        {
            IsHighlighted = false;
            hover = 0f;
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (selectable.interactable && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData e) => IsHighlighted = true;
        public void OnDeselect(BaseEventData e) => IsHighlighted = false;

        /// <summary>The squash when it's pressed.</summary>
        public void Squash() => pressT = 0f;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            hover = Mathf.MoveTowards(hover, IsHighlighted ? 1f : 0f, dt * 6f);
            float h = Mathf.SmoothStep(0f, 1f, hover);
            pressT = Mathf.Min(1f, pressT + dt * 4f);
            // A quick squash (wider, flatter) that springs back.
            float squash = Mathf.Sin(pressT * Mathf.PI) * (1f - pressT) * 0.5f;
            float s = Mathf.Lerp(1f, hoverScale, h);
            transform.localScale = new Vector3(s * (1f + squash), s * (1f - squash), 1f);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 3.2f + swayPhase) * sway * h);
            if (tint != null) tint.color = Color.Lerp(normalColor, highlightColor, h);
        }
    }
}
