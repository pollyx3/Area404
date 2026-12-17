using UnityEngine;

namespace Area404
{
    /// <summary>
    /// For the dark panels that fill a doorway when a room is played on its own (there is nothing behind it then).
    /// In the facility the next room or corridor is really there, so the panel is hidden.
    /// </summary>
    public class HiddenInFacility : MonoBehaviour
    {
        // Awake, not Start: the room after the current one is loaded frozen, and Start waits until it wakes.
        void Awake()
        {
            if (!FacilityDirector.Enabled) return;
            var map = FacilityMap.Load();
            if (map == null || map.IndexOf(gameObject.scene.name) < 0) return;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        }
    }
}
