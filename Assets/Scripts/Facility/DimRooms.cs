using System.Collections.Generic;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Makes everything under this object look dimly lit (the facility's other rooms, which the player never enters),
    /// so the eye stays on the room being played. One sun lights the whole facility, so instead of a light this
    /// darkens the colors of the walls, floors, props and guards in here. The materials themselves aren't changed.
    /// Shows in the Scene view too.
    /// </summary>
    [ExecuteAlways]
    public class DimRooms : MonoBehaviour
    {
        [Tooltip("How bright these rooms look: 1 = as bright as the playable rooms, 0 = black.")]
        [SerializeField, Range(0f, 1f)] float brightness = 0.4f;

        static readonly int[] colors =
        {
            Shader.PropertyToID("_BaseColor"), Shader.PropertyToID("_EmissionColor"),
            Shader.PropertyToID("_SpecColor"), Shader.PropertyToID("_RimColor"),
        };
        static readonly List<Material> materials = new List<Material>();

        public float Brightness => brightness;

        void OnEnable() => Apply(brightness);
        void OnDisable() => Apply(1f);
        void OnValidate() { if (isActiveAndEnabled) Apply(brightness); }

        void Apply(float amount)
        {
            var block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                r.GetSharedMaterials(materials);
                for (int i = 0; i < materials.Count; i++)
                {
                    var m = materials[i];
                    if (m == null) continue;
                    if (amount >= 1f) { r.SetPropertyBlock(null, i); continue; }
                    block.Clear();
                    foreach (int id in colors)
                    {
                        if (!m.HasColor(id)) continue;
                        Color c = m.GetColor(id);
                        block.SetColor(id, new Color(c.r * amount, c.g * amount, c.b * amount, c.a));
                    }
                    r.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
