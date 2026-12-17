using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Placed in each room scene: the fixed camera pose for this room
    /// and the room center the camera drifts around.
    /// </summary>
    public class RoomCameraAnchor : MonoBehaviour, IRoomShiftable
    {
        [SerializeField] Vector3 roomCenter;
        public Vector3 RoomCenter => roomCenter;

        public void OnRoomShifted(Vector3 delta) => roomCenter += delta;

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position, Vector3.one * 0.5f);
            Gizmos.DrawLine(transform.position, roomCenter);
        }
    }
}
