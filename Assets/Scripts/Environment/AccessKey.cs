using UnityEngine;

namespace Area404
{
    /// <summary>
    /// The access key (Room_05). Swallow it (it hangs on the wall under a security camera), carry it to the
    /// <see cref="AccessKeyReader"/> and press F there: every camera shuts down.
    /// Put on a swallowable object (Swallowable, kind Object).
    /// </summary>
    [RequireComponent(typeof(Swallowable))]
    public class AccessKey : MonoBehaviour
    {
        public Swallowable Swallowable => GetComponent<Swallowable>();

        /// <summary>The access key in the belly, or null.</summary>
        public static AccessKey In(Swallower swallower)
        {
            var held = swallower != null ? swallower.Held : null;
            return held != null ? held.GetComponent<AccessKey>() : null;
        }
    }
}
