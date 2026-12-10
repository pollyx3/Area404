using UnityEngine;

namespace Area404
{
    /// <summary>
    /// The look of a door that slides sideways into a wall (<see cref="Door"/> with Into Wall), as a mobile
    /// archive shelf: the shelf model keeps its full size and rolls all the way into the wall, and the part
    /// that has gone into the wall is cut away (Toon shader clip plane). The door's own collider and timing
    /// are unchanged: this only moves the model.
    /// </summary>
    [RequireComponent(typeof(Door))]
    [DefaultExecutionOrder(200)]
    public class SlidingShelfLook : MonoBehaviour
    {
        [Tooltip("The shelf model (a child of the door).")]
        [SerializeField] Transform look;

        static readonly int ClipPlaneId = Shader.PropertyToID("_ClipPlane");

        Door door;
        Vector3 closedLookPos, worldScale, axis, wallEdge;
        Quaternion lookRot;
        float width;
        Renderer[] renderers;
        MaterialPropertyBlock block;
        bool ready;

        void Start()
        {
            door = GetComponent<Door>();
            if (look == null || !door.IntoWall) { enabled = false; return; }
            // Measured with the door shut (rooms start with these doors shut).
            closedLookPos = look.position;
            lookRot = look.rotation;
            worldScale = look.lossyScale;
            var parent = transform.parent;
            Vector3 offset = parent != null ? parent.TransformVector(door.OpenOffset) : door.OpenOffset;
            width = offset.magnitude;
            axis = offset / Mathf.Max(width, 1e-4f);
            // The edge at the wall stays put while the door opens: half a width from the door's middle.
            var box = GetComponent<BoxCollider>();
            Vector3 center = box != null ? box.bounds.center : transform.position;
            wallEdge = center + axis * width * 0.5f;
            renderers = look.GetComponentsInChildren<Renderer>(true);
            block = new MaterialPropertyBlock();
            ready = true;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (!ready) return;
            float t = door.Openness;
            look.SetPositionAndRotation(closedLookPos + axis * width * t, lookRot);
            // Undo the door's squash (it gets narrower as it goes into the wall): the shelf keeps its size.
            Vector3 p = transform.lossyScale;
            look.localScale = new Vector3(worldScale.x / Safe(p.x), worldScale.y / Safe(p.y), worldScale.z / Safe(p.z));
            Vector4 plane = t > 0.0001f ? new Vector4(axis.x, axis.y, axis.z, -Vector3.Dot(axis, wallEdge)) : Vector4.zero;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetVector(ClipPlaneId, plane);
                r.SetPropertyBlock(block);
            }
        }

        static float Safe(float v) => Mathf.Abs(v) < 1e-4f ? Mathf.Sign(v == 0f ? 1f : v) * 1e-4f : v;
    }
}
