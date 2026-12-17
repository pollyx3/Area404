using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Draws the guard's vision as a flat fan on the floor, cut short where something
    /// blocks it — built from the exact same rays the guard uses to see.
    /// Put on a child of the guard at floor level with identity rotation.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class VisionCone : MonoBehaviour
    {
        [SerializeField] Guard guard;
        [SerializeField, Range(4, 64)] int segments = 28;

        Mesh mesh;
        Vector3[] vertices;
        int[] triangles;

        void Awake() => Init();

        void Init()
        {
            if (mesh != null) return;
            mesh = new Mesh { name = "VisionCone" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            vertices = new Vector3[segments + 2];
            triangles = new int[segments * 3];
            for (int i = 0; i < segments; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
        }

        void Start() => ApplyColor(false);

        bool showingAlert;

        /// <summary>The color the cone is drawn in right now (yellow normally, red while the room's alarm is on).</summary>
        public Color CurrentColor { get; private set; }

        void ApplyColor(bool alert)
        {
            if (guard == null || guard.Type == null) return;
            showingAlert = alert;
            var a = guard.Alert;
            CurrentColor = alert && a != null ? a.AlertConeColor : guard.Type.coneColor;
            var r = GetComponent<MeshRenderer>();
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", CurrentColor);
            r.SetPropertyBlock(block);
        }

        void LateUpdate()
        {
            var a = guard != null ? guard.Alert : null;
            bool alert = a != null && a.IsActive;
            if (alert != showingAlert) ApplyColor(alert);
            Rebuild();
        }

        public void Rebuild()
        {
            if (guard == null || guard.Type == null) return;
            Init();
            float half = guard.HalfAngle;
            vertices[0] = Vector3.zero;
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(-half, half, i / (float)segments);
                Vector3 localDir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Vector3 worldDir = transform.TransformDirection(localDir);
                worldDir.y = 0f;
                worldDir.Normalize();
                vertices[i + 1] = localDir * guard.ViewDistance(worldDir);
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }
    }
}
