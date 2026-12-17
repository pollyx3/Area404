using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Area404
{
    /// <summary>
    /// Helpers for room scenes loaded next to the current room: move a whole scene to its place on the map,
    /// freeze it (everything stands still until the player walks in) and wake it again.
    /// </summary>
    public static class RoomScenes
    {
        /// <summary>
        /// Moves every root object of the scene by `delta` and tells each <see cref="IRoomShiftable"/> in it.
        /// Call right after the scene loads (Awake has run, Start hasn't).
        /// </summary>
        public static void Shift(Scene scene, Vector3 delta)
        {
            if (delta == Vector3.zero) return;
            var roots = scene.GetRootGameObjects();
            foreach (var root in roots) root.transform.position += delta;
            foreach (var root in roots)
                foreach (var s in root.GetComponentsInChildren<IRoomShiftable>(true))
                    s.OnRoomShifted(delta);
            Physics.SyncTransforms();
        }

        /// <summary>
        /// Switches off the game's own scripts in the scene (guards, the cat, timers...). The room still shows
        /// (renderers, lights, UI text and vision cones stay on). Returns what was switched off, for <see cref="Wake"/>.
        /// </summary>
        public static List<Behaviour> Freeze(Scene scene)
        {
            var frozen = new List<Behaviour>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var b in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (b == null || !b.enabled || !Freezes(b)) continue;
                    b.enabled = false;
                    frozen.Add(b);
                }
            return frozen;
        }

        public static void Wake(List<Behaviour> frozen)
        {
            if (frozen == null) return;
            foreach (var b in frozen) if (b != null) b.enabled = true;
            frozen.Clear();
        }

        /// <summary>Only the game's own scripts freeze; vision cones and doors keep drawing and working.</summary>
        static bool Freezes(MonoBehaviour b)
        {
            var t = b.GetType();
            if (t.Namespace != "Area404") return false;
            return !(b is VisionCone) && !(b is Door) && !(b is RoomEntrance);
        }

        /// <summary>
        /// Every room scene has its own sun (directional light). With several rooms loaded only the current
        /// room's shines, or everything would be lit two or three times over.
        /// </summary>
        public static void SetSun(Scene scene, bool on)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var l in root.GetComponentsInChildren<Light>(true))
                    if (l.type == LightType.Directional) l.enabled = on;
        }

        /// <summary>The scene's room outline (its <see cref="RoomBounds"/>), or null.</summary>
        public static RoomBounds BoundsOf(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var b = root.GetComponentInChildren<RoomBounds>(true);
                if (b != null) return b;
            }
            return null;
        }

        public static T Find<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var c = root.GetComponentInChildren<T>(true);
                if (c != null) return c;
            }
            return null;
        }
    }
}
