using System.Collections;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Opening shot of the game (put in Room_01). The camera starts zoomed in on the glass tank so
    /// it fills the screen, the alien lies on its back, gets up and looks around, then the camera
    /// pulls back to the normal room view. Only then does the game start (controls and guards on).
    /// Plays once per game session: dying and returning to the tank does not replay it.
    /// </summary>
    public class IntroCutscene : MonoBehaviour
    {
        [Header("Close-up")]
        [Tooltip("What the camera zooms in on (the tank). Defaults to the player.")]
        [SerializeField] Transform focus;
        [Tooltip("Camera distance from the focus at the start. Smaller = the tank fills more of the screen.")]
        [SerializeField, Min(0.5f)] float closeUpDistance = 6f;

        [Header("Timing (seconds)")]
        [Tooltip("Lying still before getting up.")]
        [SerializeField, Min(0f)] float lieDuration = 1.5f;
        [Tooltip("Sitting / standing up.")]
        [SerializeField, Min(0.05f)] float getUpDuration = 0.9f;
        [Tooltip("Looking left and right after standing up.")]
        [SerializeField, Min(0f)] float lookAroundDuration = 1.2f;
        [Tooltip("How far it turns when looking around (degrees).")]
        [SerializeField, Range(0f, 90f)] float lookAroundAngle = 35f;
        [Tooltip("Camera pulling back to the normal view.")]
        [SerializeField, Min(0.05f)] float zoomOutDuration = 2f;

        static bool hasPlayed;
        /// <summary>Tests set this so loading Room_01 goes straight to gameplay.</summary>
        public static bool Skip { get; set; }
        public static bool IsPlaying { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { hasPlayed = false; Skip = false; IsPlaying = false; }

        /// <summary>Lets the intro play again on the next load of its room (used by tests).</summary>
        public static void ResetPlayed() => hasPlayed = false;

        PlayerController player;
        RoomCamera cam;
        Rigidbody body;
        bool wasKinematic;

        /// <summary>Called by GameManager when the room is entered, after the player and camera are placed.</summary>
        public void TryPlay()
        {
            if (IsPlaying || hasPlayed || Skip) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;
            player = gm.Player;
            cam = Camera.main != null ? Camera.main.GetComponent<RoomCamera>() : null;
            if (cam == null) return;
            hasPlayed = true;
            StartCoroutine(Play());
        }

        IEnumerator Play()
        {
            IsPlaying = true;
            GameplayLock.Locked = true;
            body = player.GetComponent<Rigidbody>();
            wasKinematic = body.isKinematic;
            body.isKinematic = true;

            // Standing pose: where the spawn put the player, feet on the floor below.
            Transform pt = player.transform;
            Quaternion standRot = Quaternion.Euler(0f, pt.eulerAngles.y, 0f);
            float halfHeight, radius;
            PlayerExtents(out halfHeight, out radius);
            float floorY = pt.position.y - halfHeight;
            if (Physics.Raycast(pt.position, Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore))
                floorY = hit.point.y;
            Vector3 standPos = new Vector3(pt.position.x, floorY + halfHeight, pt.position.z);
            // Lying on its back, face up.
            Quaternion lieRot = standRot * Quaternion.Euler(-90f, 0f, 0f);
            Vector3 liePos = new Vector3(standPos.x, floorY + radius, standPos.z);

            // Camera: same angle as the room view, pushed in close on the tank.
            cam.Overridden = true;
            Transform ct = cam.transform;
            Vector3 roomPos = cam.RestingPosition;
            Vector3 lookAt = focus != null ? focus.position : standPos;
            Vector3 closePos = lookAt - ct.forward * closeUpDistance;
            ct.position = closePos;
            SetPose(liePos, lieRot);

            yield return Wait(lieDuration);

            // Get up: rotate up from the back with a little overshoot, rising to standing height.
            for (float t = 0f; t < getUpDuration; t += Time.deltaTime)
            {
                float k = EaseOutBack(Mathf.Clamp01(t / getUpDuration));
                SetPose(Vector3.LerpUnclamped(liePos, standPos, k), Quaternion.SlerpUnclamped(lieRot, standRot, k));
                yield return null;
            }
            SetPose(standPos, standRot);

            // Look around: left, right, back to front.
            for (float t = 0f; t < lookAroundDuration; t += Time.deltaTime)
            {
                float yaw = Mathf.Sin(Mathf.Clamp01(t / lookAroundDuration) * Mathf.PI * 2f) * lookAroundAngle;
                SetPose(standPos, standRot * Quaternion.Euler(0f, -yaw, 0f));
                yield return null;
            }
            SetPose(standPos, standRot);

            // Zoom out to the normal room view.
            for (float t = 0f; t < zoomOutDuration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / zoomOutDuration));
                ct.position = Vector3.Lerp(closePos, roomPos, k);
                yield return null;
            }
            Finish(standPos, standRot);
        }

        void Finish(Vector3 standPos, Quaternion standRot)
        {
            body.isKinematic = wasKinematic;
            player.Teleport(standPos, standRot);
            cam.Overridden = false;
            cam.SnapToRest();
            GameplayLock.Locked = false;
            IsPlaying = false;
        }

        void OnDestroy()
        {
            // Room unloaded mid-intro: never leave the game locked.
            if (!IsPlaying) return;
            if (body != null) body.isKinematic = wasKinematic;
            if (cam != null) cam.Overridden = false;
            GameplayLock.Locked = false;
            IsPlaying = false;
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        void SetPose(Vector3 pos, Quaternion rot)
        {
            body.position = pos;
            body.rotation = rot;
            player.transform.SetPositionAndRotation(pos, rot);
        }

        void PlayerExtents(out float halfHeight, out float radius)
        {
            var capsule = player.Collider as CapsuleCollider;
            Vector3 s = player.transform.lossyScale;
            radius = capsule != null ? capsule.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z)) : 0.5f;
            halfHeight = capsule != null ? Mathf.Max(capsule.height * 0.5f * Mathf.Abs(s.y), radius) : 1f;
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.4f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
