using System.Collections.Generic;
using UnityEngine;

namespace ChromaAccess.Targets
{
    internal static class OutlineMaterials
    {
        private static readonly int ColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int WidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly Dictionary<TargetCategory, (Material material, TargetStyle style)> Materials = new();
        private static readonly Dictionary<TargetStyle, (Material material, int count)> RoleMaterials = new();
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
                entry.material = Create(category.ToString());
                if (!entry.material)
                    return null;
            }

            SetStyle(entry.material, style);
            Materials[category] = (entry.material, style);
            return entry.material;
        }

        public static Material AcquireRoleStyle(TargetStyle style)
        {
            if (RoleMaterials.TryGetValue(style, out var existing))
            {
                RoleMaterials[style] = (existing.material, existing.count + 1);
                return existing.material;
            }

            var material = Create("Configurable Role");
            if (material)
            {
                SetStyle(material, style);
                RoleMaterials.Add(style, (material, 1));
            }
            return material;
        }

        public static void ReleaseRoleStyle(TargetStyle style)
        {
            if (!RoleMaterials.TryGetValue(style, out var existing))
                return;

            if (existing.count > 1)
            {
                RoleMaterials[style] = (existing.material, existing.count - 1);
                return;
            }

            Object.Destroy(existing.material);
            RoleMaterials.Remove(style);
        }

        private static Material Create(string label)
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

            return new Material(template)
            {
                name = $"ChromaAccess Outline ({label})",
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        private static void SetStyle(Material material, TargetStyle style)
        {
            Color linear = style.Color.linear * style.Intensity;
            Color tint = linear.gamma;
            tint.a = 1f;
            material.SetColor(ColorId, tint);
            material.SetFloat(WidthId, style.Width);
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
            foreach (var entry in RoleMaterials.Values)
            {
                if (entry.material)
                    Object.Destroy(entry.material);
            }
            RoleMaterials.Clear();
            template = null;
            missingResource = false;
        }
    }
}
