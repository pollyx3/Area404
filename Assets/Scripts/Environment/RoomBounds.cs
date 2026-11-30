using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Invisible, very tall walls around the room's floor area so the player can never
    /// jump out (over the low front wall, or over any wall with a light-gravity jump).
    /// Built at runtime from the room's inner rectangle; nothing is rendered.
    /// </summary>
    public class RoomBounds : MonoBehaviour
    {
        [Tooltip("Center of the room's inner floor area (local space).")]
        [SerializeField] Vector3 center;
        [Tooltip("Inner width (x) and depth (z) of the room.")]
        [SerializeField] Vector2 innerSize = new Vector2(16f, 10f);
        [SerializeField] float bottom = -3f;
        [SerializeField] float top = 15f;
        [SerializeField, Min(0.1f)] float thickness = 1f;

        void Awake() => Build();

        void Build()
        {
            float h = top - bottom;
            float y = (top + bottom) * 0.5f;
            float hw = innerSize.x * 0.5f, hd = innerSize.y * 0.5f, t = thickness;
            MakeWall("Bound_Back", new Vector3(0f, y, hd + t * 0.5f), new Vector3(innerSize.x + 2f * t, h, t));
            MakeWall("Bound_Front", new Vector3(0f, y, -hd - t * 0.5f), new Vector3(innerSize.x + 2f * t, h, t));
            MakeWall("Bound_Left", new Vector3(-hw - t * 0.5f, y, 0f), new Vector3(t, h, innerSize.y));
            MakeWall("Bound_Right", new Vector3(hw + t * 0.5f, y, 0f), new Vector3(t, h, innerSize.y));
        }

        void MakeWall(string name, Vector3 localPos, Vector3 size)
        {
            var go = new GameObject(name);
            go.layer = 2; // Ignore Raycast: blocks movement, never counts as ground or casts shadows
            go.transform.SetParent(transform, false);
            go.transform.localPosition = center + localPos;
            go.AddComponent<BoxCollider>().size = size;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(center + Vector3.up * (top + bottom) * 0.5f,
                new Vector3(innerSize.x, top - bottom, innerSize.y));
        }
    }
}
