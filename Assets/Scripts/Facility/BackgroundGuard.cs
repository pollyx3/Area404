using UnityEngine;

namespace Area404
{
    /// <summary>
    /// A guard in one of the facility's other rooms (the ones the player never enters): it only walks its
    /// round, stopping at each point to look around. It can't see or catch anyone.
    /// Patrol points are in the parent's space, so the guard walks the same round wherever the facility is placed.
    /// </summary>
    public class BackgroundGuard : MonoBehaviour
    {
        [Tooltip("The round, in the parent's space (the room it is in). Walked in order, then back to the first.")]
        [SerializeField] Vector3[] patrol = new Vector3[0];
        [SerializeField, Min(0.1f)] float speed = 1.6f;
        [SerializeField, Min(0f)] float pauseSeconds = 1.2f;
        [SerializeField, Min(1f)] float turnSpeed = 240f;
        [Tooltip("Swing these while walking (the legs), for a bit of life.")]
        [SerializeField] Transform[] legs = new Transform[0];
        [SerializeField, Min(0f)] float legSwing = 25f;

        int index;
        float waitUntil;
        float gait;
        Quaternion[] legRest;

        void Awake()
        {
            legRest = new Quaternion[legs.Length];
            for (int i = 0; i < legs.Length; i++) if (legs[i] != null) legRest[i] = legs[i].localRotation;
        }

        void Update()
        {
            if (patrol == null || patrol.Length == 0) return;
            var parent = transform.parent;
            Vector3 goal = parent != null ? parent.TransformPoint(patrol[index]) : patrol[index];
            goal.y = transform.position.y;
            Vector3 to = goal - transform.position;
            bool walking = false;
            if (Time.time >= waitUntil)
            {
                if (to.magnitude < 0.05f)
                {
                    index = (index + 1) % patrol.Length;
                    waitUntil = Time.time + pauseSeconds;
                }
                else
                {
                    var look = Quaternion.LookRotation(to.normalized, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);
                    if (Quaternion.Angle(transform.rotation, look) < 30f)
                    {
                        transform.position = Vector3.MoveTowards(transform.position, goal, speed * Time.deltaTime);
                        walking = true;
                    }
                }
            }
            gait = walking ? gait + Time.deltaTime * speed * 4f : 0f;
            for (int i = 0; i < legs.Length; i++)
                if (legs[i] != null)
                    legs[i].localRotation = legRest[i] * Quaternion.Euler((i % 2 == 0 ? 1f : -1f) * Mathf.Sin(gait) * legSwing, 0f, 0f);
        }
    }
}
