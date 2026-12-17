using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChromaAccess.Targets
{
    internal sealed class SurfaceMaterialBinding
    {
        private sealed class SharedTint
        {
            public readonly (Material source, int property, Color color) Key;
            public readonly Material Material;
            public int References;

            public SharedTint((Material source, int property, Color color) key)
            {
                Key = key;
                Material = new Material(key.source)
                {
                    name = $"{key.source.name} (ChromaAccess Tint)",
                    hideFlags = HideFlags.HideAndDontSave
                };
                Material.SetColor(key.property, key.color);
            }
        }

        private static readonly Dictionary<(Material source, int property, Color color), SharedTint> Tints = new();

        private readonly Renderer renderer;
        private SharedTint[] slots = Array.Empty<SharedTint>();

        public SurfaceMaterialBinding(Renderer renderer)
        {
            this.renderer = renderer;
        }

        public void Apply(string property, Color srgbColor)
        {
            if (!renderer || string.IsNullOrWhiteSpace(property))
            {
                Restore();
                return;
            }

            int propertyId = Shader.PropertyToID(property);
            Material[] materials = renderer.sharedMaterials;
            var next = new SharedTint[materials.Length];
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                SharedTint previous = i < slots.Length ? slots[i] : null;
                Material current = materials[i];
                bool ownsSlot = previous != null && previous.Material && current == previous.Material;
                Material source = ownsSlot ? previous.Key.source : current;
                if (source && source.HasColor(propertyId))
                {
                    Color color = srgbColor;
                    color.a = source.GetColor(propertyId).a;
                    var key = (source, propertyId, color);
                    next[i] = previous != null && previous.Material && previous.Key.Equals(key) ? previous : Acquire(key);
                }

                Material replacement = next[i] != null ? next[i].Material : source;
                if (current != replacement)
                {
                    materials[i] = replacement;
                    changed = true;
                }
            }

            if (changed)
                renderer.sharedMaterials = materials;

            for (int i = 0; i < slots.Length; i++)
            {
                if (i >= next.Length || slots[i] != next[i])
                    Release(slots[i]);
            }

            slots = next;
        }

        public void Restore()
        {
            if (slots.Length == 0)
                return;

            if (renderer)
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < Mathf.Min(materials.Length, slots.Length); i++)
                {
                    SharedTint slot = slots[i];
                    if (slot != null && slot.Material && materials[i] == slot.Material)
                    {
                        materials[i] = slot.Key.source;
                        changed = true;
                    }
                }

                if (changed)
                    renderer.sharedMaterials = materials;
            }

            foreach (SharedTint slot in slots)
                Release(slot);
            slots = Array.Empty<SharedTint>();
        }

        private static SharedTint Acquire((Material source, int property, Color color) key)
        {
            if (!Tints.TryGetValue(key, out SharedTint tint))
            {
                tint = new SharedTint(key);
                Tints.Add(key, tint);
            }

            tint.References++;
            return tint;
        }

        private static void Release(SharedTint tint)
        {
            if (tint == null || --tint.References > 0)
                return;

            if (Tints.TryGetValue(tint.Key, out SharedTint registered) && registered == tint)
                Tints.Remove(tint.Key);

            DestroyTint(tint);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            foreach (SharedTint tint in Tints.Values)
                DestroyTint(tint);
            Tints.Clear();
        }

        private static void DestroyTint(SharedTint tint)
        {
            if (!tint.Material)
                return;

            if (Application.isPlaying)
                Object.Destroy(tint.Material);
            else
                Object.DestroyImmediate(tint.Material);
        }
    }
}
