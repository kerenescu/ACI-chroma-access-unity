using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ChromaAccess.Targets.Editor
{
    public static class PrototypeScene
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string SceneFileName = "ChromaAccessTargetPrototype.unity";
        private const string ScenePath = ScenesFolder + "/" + SceneFileName;

        [MenuItem("Tools/ChromaAccess/Create Prototype Scene")]
        public static void Create()
        {
            if (SceneManager.GetActiveScene().path == ScenePath)
                return;

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (File.Exists(Path.Combine(Application.dataPath, "Scenes", SceneFileName)))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            if (!AssetDatabase.IsValidFolder(ScenesFolder))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = CreateCamera();
            CreateLighting();
            CreateTarget(TargetCategory.Health, -2.35f, camera.transform.rotation);
            CreateTarget(TargetCategory.Shield, 0f, camera.transform.rotation);
            CreateTarget(TargetCategory.Hazard, 2.35f, camera.transform.rotation);

            var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.name = "Obstacle (partially covers Hazard)";
            obstacle.transform.position = new Vector3(2.61f, 0.53f, -1.35f);
            obstacle.transform.localScale = new Vector3(0.58f, 1.13f, 0.34f);

            new GameObject("ChromaAccess Settings", typeof(ChromaAccessSettingsMenu));

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Unable to save the ChromaAccess prototype scene at {ScenePath}.");

            Debug.Log($"Created {ScenePath}.");
        }

        private static Camera CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = cameraObject.GetComponent<Camera>();
            camera.transform.position = new Vector3(0f, 2.05f, -9f);
            camera.transform.LookAt(new Vector3(0f, 1.05f, 0f));
            camera.orthographic = true;
            camera.orthographicSize = 2.75f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.10f, 0.14f, 0.20f);
            return camera;
        }

        private static void CreateLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.47f, 0.50f, 0.55f);

            var lightObject = new GameObject("Directional Light", typeof(Light));
            lightObject.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
        }

        private static void CreateTarget(TargetCategory category, float horizontalPosition, Quaternion textRotation)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = category.ToString();
            sphere.transform.position = new Vector3(horizontalPosition, 1.45f, 0f);
            sphere.transform.localScale = Vector3.one * 1.62f;
            sphere.AddComponent<ChromaAccessTarget>().Category = category;

            var label = new GameObject($"{category} Label", typeof(TextMesh));
            label.transform.SetPositionAndRotation(new Vector3(horizontalPosition, -0.17f, -0.55f), textRotation);
            var text = label.GetComponent<TextMesh>();
            text.text = category.ToString();
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = Color.white;
            text.fontSize = 48;
            text.characterSize = 0.10f;
        }
    }
}
