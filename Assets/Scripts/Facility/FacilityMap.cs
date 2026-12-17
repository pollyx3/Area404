using System;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Where every playable room sits in the facility, in the order the player goes through them, plus the
    /// facility shell scene (corridors and the rooms the player never enters). Positions are the middle of
    /// each room scene's origin on one shared map, with Room 1 at the origin.
    /// Lives in Resources/FacilityMap. Edit it to move rooms; the corridors in the shell scene must follow.
    /// </summary>
    [CreateAssetMenu(menuName = "Area404/Facility Map", fileName = "FacilityMap")]
    public class FacilityMap : ScriptableObject
    {
        [Serializable]
        public struct Room
        {
            public string scene;
            [Tooltip("Where this room scene's origin goes on the map.")]
            public Vector3 position;
        }

        [Tooltip("The playable rooms, first to last.")]
        [SerializeField] Room[] rooms = new Room[0];
        [Tooltip("The scene with the corridors, the other rooms and their guards. Built with Room 1 at the origin.")]
        [SerializeField] string shellScene = "Facility";

        public int Count => rooms.Length;
        public string ShellScene => shellScene;
        public Room this[int i] => rooms[i];

        public int IndexOf(string scene)
        {
            for (int i = 0; i < rooms.Length; i++) if (rooms[i].scene == scene) return i;
            return -1;
        }

        public static FacilityMap Load() => Resources.Load<FacilityMap>("FacilityMap");
    }
}
