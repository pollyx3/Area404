using UnityEngine;
using UnityEngine.UI;

namespace Area404
{
    /// <summary>A text that names keys (the controls line): shows the player's keys (Settings on the title screen).</summary>
    [RequireComponent(typeof(Text))]
    public class ControlsLabel : MonoBehaviour
    {
        Text label;
        string original;

        void Awake()
        {
            label = GetComponent<Text>();
            original = label.text;
        }

        void OnEnable() { ControlScheme.Changed += Refresh; Refresh(); }
        void OnDisable() => ControlScheme.Changed -= Refresh;

        void Refresh() { if (label != null) label.text = ControlScheme.Apply(original); }
    }
}
