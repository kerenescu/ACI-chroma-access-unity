using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace ChromaAccess.Targets.Tests
{
    public sealed class TargetIntegrationTests
    {
        private readonly List<Object> cleanup = new();
        private readonly Dictionary<TargetCategory, (TargetStyle style, string preference)> settings = new();

        [SetUp]
        public void CaptureSettings()
        {
            foreach (TargetCategory category in new[] { TargetCategory.Ally, TargetCategory.Enemy })
            {
                string key = PreferenceKey(category);
                settings.Add(category, (TargetStyles.Get(category), PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null));
                TargetStyles.Reset(category);
            }
        }

        [UnityTearDown]
        public IEnumerator RemoveTestObjects()
        {
            foreach (Object asset in cleanup)
            {
                if (asset)
                    Object.Destroy(asset);
            }
            cleanup.Clear();
            yield return null;

            foreach (var (category, entry) in settings)
            {
                TargetStyles.Set(category, entry.style);
                string key = PreferenceKey(category);
                if (entry.preference == null)
                    PlayerPrefs.DeleteKey(key);
                else
                    PlayerPrefs.SetString(key, entry.preference);
            }
            PlayerPrefs.Save();
            settings.Clear();
        }

        [UnityTest]
        public IEnumerator OnlyTheSelectedCategoryUpdatesAndSharesOneMaterial()
        {
            GameObject ally = MakePrimitive(PrimitiveType.Sphere, Vector3.zero);
            GameObject otherAlly = MakePrimitive(PrimitiveType.Sphere, Vector3.left);
            GameObject enemy = MakePrimitive(PrimitiveType.Sphere, Vector3.right);
            AddTarget(ally, TargetCategory.Ally);
            AddTarget(otherAlly, TargetCategory.Ally);
            AddTarget(enemy, TargetCategory.Enemy);
            MeshRenderer source = ally.GetComponent<MeshRenderer>();
            Material original = source.sharedMaterial;
            Assert.That(ally.transform.childCount, Is.Zero);
            TargetStyles.Set(TargetCategory.Ally, new TargetStyle(true, Color.cyan, 0.6f, 0.05f));

            MeshRenderer outline = ally.transform.GetChild(0).GetComponent<MeshRenderer>();
            Assert.That(outline.enabled, Is.True);
            Assert.That(outline.sharedMaterial, Is.SameAs(otherAlly.transform.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial));
            Assert.That(outline.sharedMaterial.GetFloat("_OutlineWidth"), Is.EqualTo(0.05f).Within(0.0001f));
            Assert.That(enemy.transform.childCount, Is.Zero);
            Assert.That(source.sharedMaterial, Is.SameAs(original));
            TargetStyle saved = JsonUtility.FromJson<TargetStyle>(PlayerPrefs.GetString(PreferenceKey(TargetCategory.Ally)));
            Assert.That(saved, Is.EqualTo(TargetStyles.Get(TargetCategory.Ally)));

            source.enabled = false;
            yield return null;
            yield return null;
            Assert.That(outline.forceRenderingOff, Is.True);

            source.enabled = true;
            TargetStyles.Reset(TargetCategory.Ally);
            Assert.That(outline.enabled, Is.False);
            Assert.That(ally.transform.childCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator OutlineAppearsOnlyWhenEnabledAndRespectsOpaqueDepth()
        {
            const int layer = 30;
            const int size = 160;
            Vector3 center = new(0f, 200f, 0f);
            var cameraObject = new GameObject("ChromaAccess Test Camera");
            cleanup.Add(cameraObject);
            cameraObject.transform.position = center + Vector3.back * 4f;
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 1.25f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.12f, 0.14f);
            camera.cullingMask = 1 << layer;

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Assert.That(unlit, Is.Not.Null);
            var gray = new Material(unlit);
            gray.SetColor("_BaseColor", Color.gray);
            cleanup.Add(gray);
            GameObject sphere = MakePrimitive(PrimitiveType.Sphere, center);
            sphere.layer = layer;
            sphere.GetComponent<MeshRenderer>().sharedMaterial = gray;
            AddTarget(sphere, TargetCategory.Enemy);

            var buffer = new RenderTexture(size, size, 24);
            var capture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            cleanup.Add(buffer);
            cleanup.Add(capture);
            yield return null;

            Assert.That(RenderMagenta(camera, buffer, capture), Is.Zero);
            TargetStyles.Set(TargetCategory.Enemy, new TargetStyle(true, Color.magenta, 1f, 0.09f));
            Assert.That(RenderMagenta(camera, buffer, capture), Is.GreaterThan(30));

            GameObject wall = MakePrimitive(PrimitiveType.Cube, center + Vector3.back);
            wall.layer = layer;
            wall.transform.localScale = new Vector3(2f, 2f, 0.2f);
            wall.GetComponent<MeshRenderer>().sharedMaterial = gray;
            Assert.That(RenderMagenta(camera, buffer, capture), Is.Zero);
        }

        private static int RenderMagenta(Camera camera, RenderTexture buffer, Texture2D capture)
        {
            var request = new RenderPipeline.StandardRequest { destination = buffer };
            Assert.That(RenderPipeline.SupportsRenderRequest(camera, request), Is.True);
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture prior = RenderTexture.active;
            try
            {
                RenderTexture.active = buffer;
                capture.ReadPixels(new Rect(0, 0, buffer.width, buffer.height), 0, 0, false);
            }
            finally
            {
                RenderTexture.active = prior;
            }

            int count = 0;
            foreach (Color32 pixel in capture.GetPixels32())
            {
                if (pixel.r > 180 && pixel.g < 60 && pixel.b > 180)
                    count++;
            }
            return count;
        }

        private GameObject MakePrimitive(PrimitiveType type, Vector3 position)
        {
            GameObject primitive = GameObject.CreatePrimitive(type);
            primitive.transform.position = position;
            cleanup.Add(primitive);
            return primitive;
        }

        private static void AddTarget(GameObject target, TargetCategory category)
        {
            target.SetActive(false);
            target.AddComponent<ChromaAccessTarget>().Category = category;
            target.SetActive(true);
        }

        private static string PreferenceKey(TargetCategory category) => $"com.chromaaccess.target.v1.{(int)category}";
    }
}
