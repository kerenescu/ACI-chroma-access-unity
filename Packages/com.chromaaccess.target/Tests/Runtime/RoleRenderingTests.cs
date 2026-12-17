using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChromaAccess.Targets.Tests
{
    public sealed class RoleRenderingTests
    {
        private readonly List<Object> cleanup = new();

        [UnityTest]
        public IEnumerator TargetsShareSurfaceTintAndAddOnlyTheSymbolInConditionD()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            Assert.That(shader, Is.Not.Null);
            var sourceMaterial = Track(new Material(shader));
            const string colorProperty = ChromaRoleDefinition.DefaultSurfaceColorProperty;
            sourceMaterial.SetColor(colorProperty, Color.gray);
            Texture2D texture = Track(new Texture2D(4, 4));
            Sprite glyph = Track(Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), Vector2.one * 0.5f));
            ChromaRoleDefinition role = Track(ScriptableObject.CreateInstance<ChromaRoleDefinition>());
            SetField(role, "roleId", "rendering_test");
            SetField(role, "symbol", new SymbolChannelConfig
            {
                mode = ChannelMode.PlayerEditable,
                defaultSprite = glyph,
                placementMode = SymbolPlacementMode.SurfaceAligned,
                scale = 1f
            });

            var controllerObject = Track(new GameObject("Role Test Controller"));
            var controller = controllerObject.AddComponent<ChromaStyleController>();
            var first = CreateTarget("First Target", role, controller, sourceMaterial);
            var second = CreateTarget("Second Target", role, controller, sourceMaterial);
            Assert.That(first.surface.sharedMaterial, Is.SameAs(sourceMaterial));
            Assert.That(first.marker.enabled, Is.False);

            var profile = new ChromaProfileData();
            var color = new OklchColor(0.65f, 0.17f, 35f);
            profile.SetOverride(new ChromaRoleOverride
            {
                roleId = role.RoleId,
                hasSurfaceColor = true,
                surfaceColor = color
            });
            controller.SetProfile(profile, true, false);
            yield return null;

            Material tinted = first.surface.sharedMaterial;
            Color expected = color.ToColor();
            Color actual = tinted.GetColor(colorProperty);
            Assert.That(tinted, Is.Not.SameAs(sourceMaterial));
            Assert.That(second.surface.sharedMaterial, Is.SameAs(tinted));
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(0.001f));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(0.001f));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(0.001f));
            Assert.That(sourceMaterial.GetColor(colorProperty), Is.EqualTo(Color.gray));
            Assert.That(first.marker.enabled, Is.False);
            Assert.That(second.marker.enabled, Is.False);

            controller.SetProfile(profile, true, true);
            Assert.That(first.marker.enabled, Is.True);
            Assert.That(first.marker.sprite, Is.SameAs(glyph));
            Assert.That(second.marker.enabled, Is.True);
            Assert.That(first.surface.sharedMaterial, Is.SameAs(tinted));
            Assert.That(second.surface.sharedMaterial, Is.SameAs(tinted));

            first.target.gameObject.SetActive(false);
            Assert.That(first.surface.sharedMaterial, Is.SameAs(sourceMaterial));
            Assert.That(first.marker.enabled, Is.False);
            Assert.That(second.surface.sharedMaterial, Is.SameAs(tinted));

            controller.SetProfile(null, false, false);
            Assert.That(second.surface.sharedMaterial, Is.SameAs(sourceMaterial));
            Assert.That(second.marker.enabled, Is.False);
        }

        [UnityTearDown]
        public IEnumerator RemoveTestObjects()
        {
            for (int i = cleanup.Count - 1; i >= 0; i--)
            {
                if (cleanup[i])
                    Object.Destroy(cleanup[i]);
            }

            cleanup.Clear();
            yield return null;
        }

        private (ChromaAccessTarget target, MeshRenderer surface, SpriteRenderer marker) CreateTarget(
            string name, ChromaRoleDefinition role, ChromaStyleController controller, Material baseMaterial)
        {
            GameObject targetObject = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            targetObject.name = name;
            targetObject.SetActive(false);
            var surface = targetObject.GetComponent<MeshRenderer>();
            surface.sharedMaterial = baseMaterial;

            var anchor = new GameObject("Symbol Anchor");
            anchor.transform.SetParent(targetObject.transform, false);
            var markerObject = new GameObject("Marker");
            markerObject.transform.SetParent(anchor.transform, false);
            var marker = markerObject.AddComponent<SpriteRenderer>();

            var target = targetObject.AddComponent<ChromaAccessTarget>();
            SetField(target, "role", role);
            SetField(target, "styleController", controller);
            SetField(target, "sourceRenderer", surface);
            SetField(target, "surfaceRenderers", new Renderer[] { surface });
            SetField(target, "symbolAnchor", anchor.transform);
            SetField(target, "symbolRenderer", marker);
            targetObject.SetActive(true);
            return (target, surface, marker);
        }

        private T Track<T>(T value) where T : Object
        {
            cleanup.Add(value);
            return value;
        }

        private static void SetField(object instance, string name, object value)
        {
            FieldInfo field = instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"The serialized field '{name}' is missing.");
            field.SetValue(instance, value);
        }
    }
}
