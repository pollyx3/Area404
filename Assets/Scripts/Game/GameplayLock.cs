using UnityEngine;

namespace Area404
{
    /// <summary>
    /// While locked (e.g. during the intro cutscene) the game is "not started yet":
    /// player controls do nothing and guards neither move nor look.
    /// </summary>
    public static class GameplayLock
    {
        public static bool Locked { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Locked = false;
    }
}
