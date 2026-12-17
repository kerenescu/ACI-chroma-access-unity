using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChromaAccess.Targets.Tests
{
    public sealed class SemanticStyleTests
    {
        private static readonly OklchColor SurfaceDefault = new(0.65f, 0.1f, 240f);
        private static readonly OklchColor OutlineDefault = new(0.85f, 0.05f, 90f);

        [Test]
        public void OklchConvertsNeutralAndRedToExpectedSrgb()
        {
            Color neutral = new OklchColor(0.5f, 0f, 0f).ToColor();
            Assert.That(neutral.r, Is.EqualTo(0.3886f).Within(0.001f));
            Assert.That(neutral.g, Is.EqualTo(neutral.r).Within(0.0001f));
            Assert.That(neutral.b, Is.EqualTo(neutral.r).Within(0.0001f));

            var red = new OklchColor(0.627955f, 0.257683f, 29.234f);
            AssertColor(red.ToColor(), Color.red, 0.002f);
            AssertColor(new OklchColor(red.l, 0.4f, red.h).ToColor(), Color.red, 0.002f);
            AssertColor(new OklchColor(red.l, red.c, red.h - 360f).ToColor(), red.ToColor());

            var invalid = new OklchColor { l = float.NaN, c = float.PositiveInfinity, h = float.NaN };
            AssertColor(invalid.ToColor(), Color.black);
        }

        [Test]
        public void FixedChannelsUseRoleValuesAndDisabledChannelsIgnoreProfile()
        {
            ChromaRoleDefinition role = MakeRole(ChannelMode.Fixed, ChannelMode.Fixed);
            ChromaRoleDefinition disabled = MakeRole(ChannelMode.Disabled, ChannelMode.Disabled);
            try
            {
                var profile = new ChromaProfileData();
                profile.SetOverride(new ChromaRoleOverride
                {
                    roleId = "test_role",
                    hasSurfaceColor = true,
                    surfaceColor = new OklchColor(1f, 0f, 0f),
                    hasOutline = true,
                    outlineColor = new OklchColor(0f, 0f, 0f),
                    outlineThickness = 0.08f,
                    outlineIntensity = 0.5f
                });

                ChromaResolvedStyle baseline = ChromaStyleResolver.Resolve(role, profile, false, false);
                ChromaResolvedStyle customized = ChromaStyleResolver.Resolve(role, profile, true, true);
                Assert.That(baseline.applySurfaceColor && baseline.applyOutline, Is.True);
                Assert.That(customized.applySurfaceColor && customized.applyOutline, Is.True);
                AssertColor(customized.surfaceColor, SurfaceDefault.ToColor());
                AssertColor(customized.outlineColor, OutlineDefault.ToColor());
                AssertColor(customized.surfaceColor, baseline.surfaceColor);
                AssertColor(customized.outlineColor, baseline.outlineColor);
                Assert.That(customized.outlineThickness, Is.EqualTo(0.03f));
                Assert.That(customized.outlineIntensity, Is.EqualTo(0.9f));

                ChromaResolvedStyle inactive = ChromaStyleResolver.Resolve(disabled, profile, true, true);
                Assert.That(inactive.applySurfaceColor || inactive.applyOutline || inactive.showSymbol, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(role);
                Object.DestroyImmediate(disabled);
            }
        }

        [Test]
        public void PilotSymbolAddsOnlySymbolAndUsesPerChannelOverrides()
        {
            ChromaRoleDefinition role = MakeRole(ChannelMode.PlayerEditable, ChannelMode.Fixed);
            var texture = new Texture2D(4, 4);
            Sprite marker = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), Vector2.one * 0.5f);
            try
            {
                SetField(role, "symbol", new SymbolChannelConfig
                {
                    mode = ChannelMode.PlayerEditable,
                    defaultSprite = marker,
                    placementMode = SymbolPlacementMode.BillboardToCamera,
                    localOffset = Vector3.up,
                    scale = 0.5f
                });

                var profile = new ChromaProfileData();
                profile.SetOverride(new ChromaRoleOverride
                {
                    roleId = role.RoleId,
                    hasSurfaceColor = true,
                    surfaceColor = new OklchColor(0.55f, 0.11f, 40f)
                });
                ChromaResolvedStyle original = ChromaStyleResolver.Resolve(role, profile, false, false);
                ChromaResolvedStyle personalized = ChromaStyleResolver.Resolve(role, profile, true, false);
                ChromaResolvedStyle withSymbol = ChromaStyleResolver.Resolve(role, profile, true, true);
                Assert.That(original.applySurfaceColor, Is.False);
                Assert.That(original.applyOutline, Is.True);
                Assert.That(personalized.applySurfaceColor, Is.True);
                Assert.That(personalized.showSymbol, Is.False);
                Assert.That(withSymbol.showSymbol, Is.True);
                Assert.That(withSymbol.symbolSprite, Is.SameAs(marker));
                Assert.That(withSymbol.symbolPlacement, Is.EqualTo(SymbolPlacementMode.BillboardToCamera));
                Assert.That(withSymbol.symbolOffset, Is.EqualTo(Vector3.up));
                Assert.That(withSymbol.symbolScale, Is.EqualTo(0.5f));
                AssertColor(withSymbol.surfaceColor, personalized.surfaceColor);
                AssertColor(withSymbol.outlineColor, personalized.outlineColor);
                Assert.That(withSymbol.outlineThickness, Is.EqualTo(personalized.outlineThickness));
                Assert.That(withSymbol.outlineIntensity, Is.EqualTo(personalized.outlineIntensity));

                profile.SetOverride(new ChromaRoleOverride { roleId = role.RoleId, hasSymbol = true });
                ChromaResolvedStyle symbolOverride = ChromaStyleResolver.Resolve(role, profile, true, true);
                Assert.That(symbolOverride.showSymbol, Is.False);
                AssertColor(symbolOverride.surfaceColor, SurfaceDefault.ToColor());
            }
            finally
            {
                Object.DestroyImmediate(role);
                Object.DestroyImmediate(marker);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void JsonClonePreservesProfileVersionAndKeepsOverridesIndependent()
        {
            var profile = new ChromaProfileData();
            profile.SetOverride(new ChromaRoleOverride
            {
                roleId = "moving_target",
                hasSurfaceColor = true,
                surfaceColor = new OklchColor(0.6f, 0.03f, 20f)
            });
            profile.SetOverride(new ChromaRoleOverride { roleId = "puzzle_clue", hasSymbol = true, symbolEnabled = true });
            ChromaProfileData clone = profile.Clone();
            Assert.That(clone.schemaVersion, Is.EqualTo(ChromaProfileData.CurrentSchemaVersion));
            Assert.That(clone.TryGetOverride("moving_target", out ChromaRoleOverride target), Is.True);
            Assert.That(target.hasSurfaceColor, Is.True);
            Assert.That(target.surfaceColor.h, Is.EqualTo(20f));
            Assert.That(target.hasSymbol, Is.False);
            clone.SetOverride(new ChromaRoleOverride { roleId = "puzzle_clue", hasSymbol = true, symbolEnabled = false });

            Assert.That(profile.TryGetOverride("puzzle_clue", out ChromaRoleOverride original), Is.True);
            Assert.That(original.symbolEnabled, Is.True);
            Assert.That(clone.overrides.Count, Is.EqualTo(2));
            Assert.That(clone.TryGetOverride("missing", out _), Is.False);
        }

        private static ChromaRoleDefinition MakeRole(ChannelMode surfaceMode, ChannelMode outlineMode)
        {
            var role = ScriptableObject.CreateInstance<ChromaRoleDefinition>();
            SetField(role, "roleId", "test_role");
            SetField(role, "surfaceColor", new SurfaceColorChannelConfig
            {
                mode = surfaceMode,
                defaultColor = SurfaceDefault,
                colorProperty = ChromaRoleDefinition.DefaultSurfaceColorProperty
            });
            SetField(role, "outline", new OutlineChannelConfig
            {
                mode = outlineMode,
                defaultColor = OutlineDefault,
                defaultThickness = 0.03f,
                defaultIntensity = 0.9f
            });
            SetField(role, "symbol", new SymbolChannelConfig { mode = ChannelMode.Disabled });
            return role;
        }

        private static void SetField<T>(ChromaRoleDefinition role, string field, T value) =>
            typeof(ChromaRoleDefinition).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(role, value);

        private static void AssertColor(Color actual, Color expected, float tolerance = 0.0001f)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(tolerance));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(tolerance));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(tolerance));
            Assert.That(actual.a, Is.EqualTo(expected.a).Within(tolerance));
        }
    }
}
