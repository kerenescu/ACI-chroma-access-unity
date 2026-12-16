using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChromaAccess.Targets
{
    public enum TargetCategory
    {
        Health = 0,
        Shield = 1,
        Hazard = 2,
        Objective = 3,
        Ally = 4,
        Enemy = 5
    }

    [Serializable]
    public struct TargetStyle : IEquatable<TargetStyle>
    {
        public const float MinimumIntensity = 0.1f;
        public const float MinimumWidth = 0.003f;
        public const float MaximumWidth = 0.10f;

        [SerializeField] private bool enabled;
        [SerializeField] private Color color;
        [SerializeField] private float intensity;
        [SerializeField] private float width;

        public bool Enabled => enabled;
        public Color Color => color;
        public float Intensity => intensity;
        public float Width => width;

        public TargetStyle(bool enabled, Color color, float intensity, float width)
        {
            this.enabled = enabled;
            this.color = new Color(Unit(color.r), Unit(color.g), Unit(color.b));
            this.intensity = Mathf.Clamp(float.IsFinite(intensity) ? intensity : 1f, MinimumIntensity, 1f);
            this.width = Mathf.Clamp(float.IsFinite(width) ? width : 0.025f, MinimumWidth, MaximumWidth);
        }

        public bool Equals(TargetStyle other) => enabled == other.enabled && color.Equals(other.color)
            && intensity.Equals(other.intensity) && width.Equals(other.width);

        public override bool Equals(object obj) => obj is TargetStyle other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(enabled, color, intensity, width);

        private static float Unit(float value) => float.IsFinite(value) ? Mathf.Clamp01(value) : 1f;
    }

    public static class TargetStyles
    {
        private const string PreferencePrefix = "com.chromaaccess.target.v1.";
        private static readonly Dictionary<TargetCategory, TargetStyle> Styles = new();

        public static event Action<TargetCategory, TargetStyle> Changed;

        public static TargetStyle Get(TargetCategory category)
        {
            if (Styles.TryGetValue(category, out TargetStyle style))
                return style;

            style = Defaults(category);
            string json = PlayerPrefs.GetString(Key(category));
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    TargetStyle stored = JsonUtility.FromJson<TargetStyle>(json);
                    if (stored.Width > 0f)
                        style = new TargetStyle(stored.Enabled, stored.Color, stored.Intensity, stored.Width);
                }
                catch (ArgumentException)
                {
                    // A malformed preference falls back to the category default.
                }
            }

            Styles.Add(category, style);
            return style;
        }

        public static void Set(TargetCategory category, TargetStyle style)
        {
            style = new TargetStyle(style.Enabled, style.Color, style.Intensity, style.Width);
            if (Get(category).Equals(style))
                return;

            Styles[category] = style;
            PlayerPrefs.SetString(Key(category), JsonUtility.ToJson(style));
            Changed?.Invoke(category, style);
        }

        public static void Reset(TargetCategory category) => Set(category, Defaults(category));

        public static void Save() => PlayerPrefs.Save();

        private static string Key(TargetCategory category) => PreferencePrefix + (int)category;

        private static TargetStyle Defaults(TargetCategory category)
        {
            Color color = category switch
            {
                TargetCategory.Health => new Color32(139, 247, 113, 255),
                TargetCategory.Shield => new Color32(104, 221, 255, 255),
                TargetCategory.Hazard => new Color32(255, 181, 79, 255),
                TargetCategory.Objective => new Color32(255, 235, 134, 255),
                TargetCategory.Ally => new Color32(169, 202, 255, 255),
                TargetCategory.Enemy => new Color32(255, 120, 157, 255),
                _ => Color.white
            };
            return new TargetStyle(false, color, 1f, 0.025f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Styles.Clear();
            Changed = null;
        }
    }
}
