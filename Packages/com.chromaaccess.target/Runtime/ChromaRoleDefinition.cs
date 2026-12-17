using System;
using UnityEngine;

namespace ChromaAccess.Targets
{
    [Serializable]
    public struct SurfaceColorChannelConfig
    {
        public ChannelMode mode;
        public OklchColor defaultColor;
        [Tooltip("Color property on the surface material that receives the resolved color.")]
        public string colorProperty;
    }

    [Serializable]
    public struct OutlineChannelConfig
    {
        public ChannelMode mode;
        public OklchColor defaultColor;
        [Range(TargetStyle.MinimumWidth, TargetStyle.MaximumWidth)]
        public float defaultThickness;
        [Range(TargetStyle.MinimumIntensity, 1f)]
        public float defaultIntensity;
    }

    [Serializable]
    public struct SymbolChannelConfig
    {
        public ChannelMode mode;
        public SymbolPlacementMode placementMode;
        public Sprite defaultSprite;
        public Vector3 localOffset;
        [Min(0.01f)] public float scale;
    }

    [CreateAssetMenu(fileName = "ChromaRole", menuName = "ChromaAccess/Role Definition")]
    public sealed class ChromaRoleDefinition : ScriptableObject
    {
        public const string DefaultSurfaceColorProperty = "_BaseColor";

        [Tooltip("Persistent profile key. Keep it stable after releasing the role, including when renaming the asset.")]
        [SerializeField] private string roleId;
        [SerializeField] private string displayName = "New Role";
        [SerializeField] private SurfaceColorChannelConfig surfaceColor = new()
        {
            mode = ChannelMode.PlayerEditable,
            defaultColor = new OklchColor(0.75f, 0.16f, 90f),
            colorProperty = DefaultSurfaceColorProperty
        };
        [SerializeField] private OutlineChannelConfig outline = new()
        {
            mode = ChannelMode.Disabled,
            defaultColor = new OklchColor(0.95f, 0.02f, 0f),
            defaultThickness = 0.025f,
            defaultIntensity = 1f
        };
        [SerializeField] private SymbolChannelConfig symbol = new()
        {
            mode = ChannelMode.PlayerEditable,
            placementMode = SymbolPlacementMode.SurfaceAligned,
            scale = 1f
        };

        public string RoleId => roleId;
        public string DisplayName => displayName;
        public SurfaceColorChannelConfig SurfaceColor => surfaceColor;
        public OutlineChannelConfig Outline => outline;
        public SymbolChannelConfig Symbol => symbol;

        private void OnValidate()
        {
            roleId = string.IsNullOrWhiteSpace(roleId) ? Guid.NewGuid().ToString("N") : roleId.Trim();
            if (string.IsNullOrWhiteSpace(surfaceColor.colorProperty))
                surfaceColor.colorProperty = DefaultSurfaceColorProperty;
        }
    }
}
