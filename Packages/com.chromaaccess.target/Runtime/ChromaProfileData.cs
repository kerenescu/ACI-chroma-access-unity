using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChromaAccess.Targets
{
    [Serializable]
    public struct ChromaRoleOverride
    {
        public string roleId;
        public bool hasSurfaceColor;
        public OklchColor surfaceColor;
        public bool hasOutline;
        public OklchColor outlineColor;
        public float outlineThickness;
        public float outlineIntensity;
        public bool hasSymbol;
        public bool symbolEnabled;
    }

    [Serializable]
    public sealed class ChromaProfileData
    {
        public const int CurrentSchemaVersion = 1;

        public int schemaVersion = CurrentSchemaVersion;
        public string profileId = "custom";
        public string profileName = "Custom Profile";
        public List<ChromaRoleOverride> overrides = new();

        public ChromaProfileData Clone() => new()
        {
            schemaVersion = schemaVersion,
            profileId = profileId,
            profileName = profileName,
            overrides = overrides == null ? new List<ChromaRoleOverride>() : new List<ChromaRoleOverride>(overrides)
        };

        public bool TryGetOverride(string roleId, out ChromaRoleOverride result)
        {
            int index = FindOverrideIndex(roleId);
            result = index < 0 ? default : overrides[index];
            return index >= 0;
        }

        public void SetOverride(ChromaRoleOverride entry)
        {
            if (string.IsNullOrWhiteSpace(entry.roleId))
                throw new ArgumentException("A role override needs a stable role ID.", nameof(entry));

            overrides ??= new List<ChromaRoleOverride>();
            int index = FindOverrideIndex(entry.roleId);
            if (index < 0)
                overrides.Add(entry);
            else
                overrides[index] = entry;
        }

        private int FindOverrideIndex(string roleId)
        {
            if (overrides == null || string.IsNullOrWhiteSpace(roleId))
                return -1;

            for (int index = 0; index < overrides.Count; index++)
            {
                if (string.Equals(overrides[index].roleId, roleId, StringComparison.Ordinal))
                    return index;
            }

            return -1;
        }
    }

    public struct ChromaResolvedStyle
    {
        public bool applySurfaceColor;
        public Color surfaceColor;
        public bool applyOutline;
        public Color outlineColor;
        public float outlineThickness;
        public float outlineIntensity;
        public bool showSymbol;
        public Sprite symbolSprite;
        public SymbolPlacementMode symbolPlacement;
        public Vector3 symbolOffset;
        public float symbolScale;
    }

    public static class ChromaStyleResolver
    {
        public static ChromaResolvedStyle Resolve(
            ChromaRoleDefinition role, ChromaProfileData profile, bool applyPlayerProfile, bool allowSymbols)
        {
            if (!role)
                throw new ArgumentNullException(nameof(role));

            ChromaRoleOverride settings = default;
            if (applyPlayerProfile && profile != null)
                profile.TryGetOverride(role.RoleId, out settings);

            SurfaceColorChannelConfig surface = role.SurfaceColor;
            OutlineChannelConfig outline = role.Outline;
            SymbolChannelConfig symbol = role.Symbol;
            var result = new ChromaResolvedStyle
            {
                applySurfaceColor = IsActive(surface.mode, applyPlayerProfile),
                applyOutline = IsActive(outline.mode, applyPlayerProfile),
                showSymbol = allowSymbols && symbol.mode != ChannelMode.Disabled && symbol.defaultSprite &&
                             (symbol.mode == ChannelMode.Fixed || !settings.hasSymbol || settings.symbolEnabled)
            };

            if (result.applySurfaceColor)
            {
                bool useOverride = surface.mode == ChannelMode.PlayerEditable && settings.hasSurfaceColor;
                result.surfaceColor = (useOverride ? settings.surfaceColor : surface.defaultColor).ToColor();
            }

            if (result.applyOutline)
            {
                bool useOverride = outline.mode == ChannelMode.PlayerEditable && settings.hasOutline;
                float thickness = useOverride ? settings.outlineThickness : outline.defaultThickness;
                float intensity = useOverride ? settings.outlineIntensity : outline.defaultIntensity;
                result.outlineColor = (useOverride ? settings.outlineColor : outline.defaultColor).ToColor();
                result.outlineThickness = Mathf.Clamp(float.IsFinite(thickness) ? thickness : 0.025f,
                    TargetStyle.MinimumWidth, TargetStyle.MaximumWidth);
                result.outlineIntensity = Mathf.Clamp(float.IsFinite(intensity) ? intensity : 1f,
                    TargetStyle.MinimumIntensity, 1f);
            }

            if (result.showSymbol)
            {
                result.symbolSprite = symbol.defaultSprite;
                result.symbolPlacement = symbol.placementMode;
                result.symbolOffset = symbol.localOffset;
                result.symbolScale = float.IsFinite(symbol.scale) ? Mathf.Max(0.01f, symbol.scale) : 1f;
            }

            return result;
        }

        private static bool IsActive(ChannelMode mode, bool applyPlayerProfile) =>
            mode == ChannelMode.Fixed || (mode == ChannelMode.PlayerEditable && applyPlayerProfile);
    }
}
