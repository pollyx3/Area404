using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Fixed camera per room that drifts slightly toward the player
    /// (like Overcooked) to make the view feel alive.
    /// </summary>
    public class RoomCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [Tooltip("Center of the current room on the floor.")]
        [SerializeField] Vector3 roomCenter;
        [Tooltip("How much of the player's distance from the room center the camera follows.")]
        [SerializeField, Range(0f, 0.5f)] float followAmount = 0.15f;
        [SerializeField, Min(0f)] float maxOffset = 1.5f;
        [SerializeField, Min(0.01f)] float smoothTime = 0.4f;
        [Tooltip("How smoothly the camera glides over to the next room or a corridor (seconds, roughly).")]
        [SerializeField, Min(0.01f)] float glideSmoothTime = 0.7f;

        Vector3 basePosition;
        Vector3 velocity;
        bool gliding;

        void Awake() => basePosition = transform.position;

        /// <summary>Move the camera to a new room's pose (called on every room load).</summary>
        public void SetRoom(Vector3 cameraPosition, Quaternion cameraRotation, Vector3 center, bool snap = true)
        {
            basePosition = cameraPosition;
            transform.rotation = cameraRotation;
            roomCenter = center;
            if (snap) { transform.position = DesiredPosition(); velocity = Vector3.zero; gliding = false; }
            else gliding = true;
        }

        /// <summary>True while gliding over to another room or corridor.</summary>
        public bool IsGliding => gliding;

        /// <summary>While true something else (the intro cutscene) moves the camera.</summary>
        public bool Overridden { get; set; }

        /// <summary>Where the camera settles for the player's current position.</summary>
        public Vector3 RestingPosition => DesiredPosition();

        public void SnapToRest() { transform.position = DesiredPosition(); velocity = Vector3.zero; gliding = false; }

        void LateUpdate()
        {
            if (Overridden) return;
            Vector3 desired = DesiredPosition();
            if (gliding && (transform.position - desired).sqrMagnitude < 0.04f) gliding = false;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, gliding ? glideSmoothTime : smoothTime);
        }

        Vector3 DesiredPosition()
        {
            if (target == null) return basePosition;
            Vector3 offset = target.position - roomCenter;
            offset.y = 0f;
            offset = Vector3.ClampMagnitude(offset * followAmount, maxOffset);
            return basePosition + offset;
        }
    }
}
