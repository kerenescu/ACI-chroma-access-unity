using System.Collections.Generic;
using UnityEngine;

namespace ChromaAccess.Targets
{
    internal static class OutlineMaterials
    {
        private static readonly int ColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int WidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly Dictionary<TargetCategory, (Material material, TargetStyle style)> Materials = new();
        private static Material template;
        private static bool missingResource;

        public static Material For(TargetCategory category, TargetStyle style)
        {
            if (Materials.TryGetValue(category, out var entry) && entry.material)
            {
                if (entry.style.Equals(style))
                    return entry.material;
            }
            else
            {
                if (missingResource)
                    return null;

                if (!template)
                    template = Resources.Load<Material>("ChromaAccessTarget/Outline");
                if (!template)
                {
                    missingResource = true;
                    Debug.LogError("ChromaAccess Target could not load its outline material.");
                    return null;
                }

                entry.material = new Material(template)
                {
                    name = $"ChromaAccess Outline ({category})",
                    hideFlags = HideFlags.HideAndDontSave
                };
            }

            Color linear = style.Color.linear * style.Intensity;
            Color tint = linear.gamma;
            tint.a = 1f;
            entry.material.SetColor(ColorId, tint);
            entry.material.SetFloat(WidthId, style.Width);
            Materials[category] = (entry.material, style);
            return entry.material;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            foreach (var entry in Materials.Values)
            {
                if (entry.material)
                    Object.Destroy(entry.material);
            }

            Materials.Clear();
            template = null;
            missingResource = false;
        }
    }
}
