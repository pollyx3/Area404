using System;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Invisible, very tall walls around the room's floor area so the player can never
    /// jump out (over the low front wall, or over any wall with a light-gravity jump).
    /// Built at runtime from the room's inner rectangle; nothing is rendered.
    /// Doorways to the next or previous room are left open as <see cref="openings"/>: a gap from the floor
    /// up to the opening's height, closed above it. What closes a doorway is its door or shutter.
    /// </summary>
    public class RoomBounds : MonoBehaviour
    {
        public enum Side { Back, Front, Left, Right }

        [Serializable]
        public struct Opening
        {
            [Tooltip("Which wall: Back = far from the camera, Front = near it, Left/Right as the camera sees them.")]
            public Side side;
            [Tooltip("Middle of the gap along that wall (x for Back/Front, z for Left/Right), in the room's space.")]
            public float along;
            [Min(0.1f)] public float width;
            [Tooltip("Height of the gap above the floor (closed above it).")]
            [Min(0.1f)] public float height;
        }

        [Tooltip("Center of the room's inner floor area (local space).")]
        [SerializeField] Vector3 center;
        [Tooltip("Inner width (x) and depth (z) of the room.")]
        [SerializeField] Vector2 innerSize = new Vector2(16f, 10f);
        [SerializeField] float bottom = -3f;
        [SerializeField] float top = 15f;
        [SerializeField, Min(0.1f)] float thickness = 1f;
        [Tooltip("Doorways to neighbouring rooms and corridors: gaps in these invisible walls.")]
        [SerializeField] Opening[] openings = new Opening[0];

        public Vector2 InnerSize => innerSize;
        public Opening[] Openings => openings;

        void Awake() => Build();

        /// <summary>
        /// True if the world point is inside the room's floor rectangle, at least `margin` in from its walls
        /// (a negative margin reaches that far outside).
        /// </summary>
        public bool Contains(Vector3 worldPoint, float margin = 0f)
        {
            Vector3 p = transform.InverseTransformPoint(worldPoint) - center;
            return Mathf.Abs(p.x) <= innerSize.x * 0.5f - margin && Mathf.Abs(p.z) <= innerSize.y * 0.5f - margin;
        }

        /// <summary>The middle of the floor area, in world space.</summary>
        public Vector3 WorldCenter => transform.TransformPoint(center);

        void Build()
        {
            float hw = innerSize.x * 0.5f, hd = innerSize.y * 0.5f, t = thickness;
            // Back and front run the full width plus the corners; left and right fit between them.
            MakeSide(Side.Back, "Bound_Back", hd + t * 0.5f, -hw - t, hw + t);
            MakeSide(Side.Front, "Bound_Front", -hd - t * 0.5f, -hw - t, hw + t);
            MakeSide(Side.Left, "Bound_Left", -hw - t * 0.5f, -hd, hd);
            MakeSide(Side.Right, "Bound_Right", hw + t * 0.5f, -hd, hd);
        }

        /// <summary>One wall from `from` to `to` along it, split around its openings.</summary>
        void MakeSide(Side side, string name, float across, float from, float to)
        {
            float pos = from;
            int part = 0;
            foreach (var o in Sorted(side))
            {
                float a = Mathf.Max(from, o.along - o.width * 0.5f), b = Mathf.Min(to, o.along + o.width * 0.5f);
                if (b <= a) continue;
                if (a > pos) MakeWall(side, $"{name}_{part++}", across, pos, a, bottom, top);
                MakeWall(side, $"{name}_AboveOpening_{part++}", across, a, b, o.height, top);
                pos = b;
            }
            if (to > pos) MakeWall(side, part == 0 ? name : $"{name}_{part}", across, pos, to, bottom, top);
        }

        System.Collections.Generic.List<Opening> Sorted(Side side)
        {
            var list = new System.Collections.Generic.List<Opening>();
            if (openings != null) foreach (var o in openings) if (o.side == side) list.Add(o);
            list.Sort((x, y) => x.along.CompareTo(y.along));
            return list;
        }

        void MakeWall(Side side, string name, float across, float from, float to, float y0, float y1)
        {
            bool alongX = side == Side.Back || side == Side.Front;
            float mid = (from + to) * 0.5f, len = to - from, h = y1 - y0, y = (y0 + y1) * 0.5f;
            var go = new GameObject(name);
            go.layer = 2; // Ignore Raycast: blocks movement, never counts as ground or casts shadows
            go.transform.SetParent(transform, false);
            go.transform.localPosition = center + (alongX ? new Vector3(mid, y, across) : new Vector3(across, y, mid));
            go.AddComponent<BoxCollider>().size = alongX ? new Vector3(len, h, thickness) : new Vector3(thickness, h, len);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(center + Vector3.up * (top + bottom) * 0.5f,
                new Vector3(innerSize.x, top - bottom, innerSize.y));
            if (openings == null) return;
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.8f);
            float hw = innerSize.x * 0.5f, hd = innerSize.y * 0.5f;
            foreach (var o in openings)
            {
                bool alongX = o.side == Side.Back || o.side == Side.Front;
                float across = o.side == Side.Back ? hd : o.side == Side.Front ? -hd : o.side == Side.Left ? -hw : hw;
                Vector3 c = center + (alongX ? new Vector3(o.along, o.height * 0.5f, across) : new Vector3(across, o.height * 0.5f, o.along));
                Gizmos.DrawWireCube(c, alongX ? new Vector3(o.width, o.height, 0.2f) : new Vector3(0.2f, o.height, o.width));
            }
        }
    }
}
