using UnityEngine;

namespace Area404
{
    /// <summary>Settings shared by every guard of one type (fast/short sight, slow/long sight, robot later).</summary>
    [CreateAssetMenu(menuName = "Area404/Guard Type", fileName = "GuardType")]
    public class GuardType : ScriptableObject
    {
        public string displayName = "Guard";

        [Header("Movement")]
        [Min(0f)] public float moveSpeed = 2f;
        [Tooltip("Degrees per second when turning toward the next patrol point.")]
        [Min(1f)] public float turnSpeed = 180f;
        [Tooltip("Seconds the guard waits at each patrol point.")]
        [Min(0f)] public float waitAtPoint = 1f;

        [Header("Vision")]
        [Min(0.5f)] public float viewRange = 6f;
        [Tooltip("Full width of the vision cone in degrees.")]
        [Range(10f, 180f)] public float viewAngle = 60f;
        [Tooltip("How far above eye level the guard can see, in degrees (like a human eye, not straight up).")]
        [Range(0f, 90f)] public float lookUpAngle = 25f;
        [Tooltip("How far below eye level the guard can see, in degrees.")]
        [Range(0f, 90f)] public float lookDownAngle = 60f;

        [Header("Look")]
        public Color bodyColor = new Color(0.3f, 0.35f, 0.6f);
        public Color coneColor = new Color(1f, 0.85f, 0.2f, 0.28f);
    }
}
