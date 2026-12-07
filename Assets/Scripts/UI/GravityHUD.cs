using UnityEngine;
using UnityEngine.UI;

namespace Area404
{
    /// <summary>Shows the size meter value and the current state (small / normal / big). No danger at 100%.</summary>
    public class GravityHUD : MonoBehaviour
    {
        [SerializeField] GravityMeter meter;
        [SerializeField] Slider slider;
        [SerializeField] Image fill;
        [SerializeField] Text label;

        [Header("Colors")]
        [SerializeField] Color lightColor = new Color(0.35f, 0.75f, 1f);
        [SerializeField] Color normalColor = new Color(0.9f, 0.9f, 0.9f);
        [SerializeField] Color heavyColor = new Color(1f, 0.55f, 0.15f);

        void OnEnable()
        {
            if (meter == null) return;
            meter.onValueChanged.AddListener(Refresh);
            Refresh(meter.Value);
        }

        void OnDisable() { if (meter != null) meter.onValueChanged.RemoveListener(Refresh); }

        void Refresh(float value)
        {
            if (slider != null)
            {
                slider.minValue = 0f;
                slider.maxValue = GravityMeter.MaxValue;
                slider.SetValueWithoutNotify(value);
            }
            GravityState state = meter.State;
            if (fill != null)
                fill.color = state == GravityState.Light ? lightColor : state == GravityState.Heavy ? heavyColor : normalColor;
            if (label != null)
                label.text = $"Size {value:0}%  -  {(state == GravityState.Light ? "Small (light)" : state == GravityState.Heavy ? "Big (heavy)" : "Normal")}";
        }
    }
}
