using UnityEngine;

namespace Area404
{
    /// <summary>
    /// A soft dark disc on the ground straight under the player, so it is
    /// always clear where the alien will land, even from the angled camera.
    /// </summary>
    public class BlobShadow : MonoBehaviour
    {
        [SerializeField] Transform shadow;
        [SerializeField] LayerMask groundMask = 1 << 6;
        [SerializeField, Min(0.1f)] float maxDistance = 20f;
        [SerializeField, Min(0.1f)] float baseSize = 0.9f;
        [Tooltip("At this height above the ground the shadow reaches its smallest size.")]
        [SerializeField, Min(0.1f)] float fadeHeight = 5f;
        [SerializeField, Range(0f, 1f)] float minScale = 0.45f;

        void LateUpdate()
        {
            if (shadow == null) return;
            Vector3 origin = transform.position + Vector3.up * 0.1f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, maxDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                shadow.gameObject.SetActive(true);
                shadow.position = hit.point + hit.normal * 0.02f;
                shadow.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
                float t = Mathf.Clamp01(hit.distance / fadeHeight);
                float s = baseSize * Mathf.Lerp(1f, minScale, t);
                shadow.localScale = new Vector3(s, 1f, s);
            }
            else
            {
                shadow.gameObject.SetActive(false);
            }
        }
    }
}
