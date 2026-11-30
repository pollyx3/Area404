using UnityEngine;

namespace Area404
{
    /// <summary>Where the player appears when entering a room. Position = player center.</summary>
    public class SpawnPoint : MonoBehaviour
    {
        public const string DefaultId = "default";

        [SerializeField] string id = DefaultId;
        public string Id => id;

        /// <summary>Finds the spawn with this id in the loaded room, or the room's default spawn.</summary>
        public static SpawnPoint Find(string wantedId)
        {
            var all = FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None);
            SpawnPoint byDefault = null, any = null;
            foreach (var s in all)
            {
                if (!string.IsNullOrEmpty(wantedId) && s.id == wantedId) return s;
                if (s.id == DefaultId && byDefault == null) byDefault = s;
                if (any == null) any = s;
            }
            return byDefault != null ? byDefault : any;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 0.4f);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * 0.8f);
        }
    }
}
