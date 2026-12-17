using UnityEngine;

namespace Area404
{
    /// <summary>
    /// The doorway the player comes in by, with a shutter (a <see cref="Door"/>) in it. Shut when the room is
    /// played on its own. In the facility it is open while the player is on the way here from the room before,
    /// and it shuts behind the player once inside: there is no going back.
    /// </summary>
    public class RoomEntrance : MonoBehaviour
    {
        [Tooltip("The shutter that closes the doorway.")]
        [SerializeField] Door shutter;

        public Door Shutter => shutter;
        public bool IsSealed => shutter == null || !shutter.IsOpen;

        /// <summary>Open the way in (the player is coming from the room before).</summary>
        public void OpenForArrival() { if (shutter != null) shutter.Open(); }

        /// <summary>Shut it behind the player.</summary>
        public void Seal() { if (shutter != null) shutter.Close(); }
    }
}
