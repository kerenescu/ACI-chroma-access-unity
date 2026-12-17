using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ChromaAccess.Targets.Editor
{
    public static class RolePreviewScene
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/ChromaAccessStage4Preview.unity";
        private const string AssetFolder = "Assets/ChromaAccessStage4";
        private const string SymbolPath = AssetFolder + "/Stage4Symbol.png";

        [MenuItem("Tools/ChromaAccess/Create Stage 4 Role Preview")]
        public static void Create()
        {
            if (SceneManager.GetActiveScene().path == ScenePath)
                return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            // Opening a new scene can unload assets held only by local references.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureFolder(SceneFolder);
            EnsureFolder(AssetFolder);
            Sprite symbol = LoadOrCreateSymbol();
            Material symbolMaterial = LoadOrCreateMaterial("Symbol", "Universal Render Pipeline/2D/Sprite-Unlit-Default", Color.white);
            Material movingMaterial = LoadOrCreateMaterial("Moving Target", "Universal Render Pipeline/Unlit", new Color(.57f, .43f, .41f));
            Material puzzleMaterial = LoadOrCreateMaterial("Puzzle Clue", "Universal Render Pipeline/Unlit", new Color(.43f, .54f, .44f));
            Material boardMaterial = LoadOrCreateMaterial("Puzzle Board", "Universal Render Pipeline/Unlit", new Color(.24f, .29f, .35f));
            ChromaRoleDefinition movingRole = LoadOrCreateRole("MovingTarget", "moving_target", "Moving target", symbol,
                new OklchColor(.76f, .15f, 86f), ChannelMode.Fixed, SymbolPlacementMode.BillboardToCamera);
            ChromaRoleDefinition puzzleRole = LoadOrCreateRole("PuzzleClue", "puzzle_clue", "Puzzle clue", symbol,
                new OklchColor(.68f, .15f, 252f), ChannelMode.Disabled, SymbolPlacementMode.SurfaceAligned);

            CreateCamera();
            var previewObject = new GameObject("ChromaAccess Stage 4", typeof(ChromaStyleController), typeof(RolePreviewMenu));
            ChromaStyleController controller = previewObject.GetComponent<ChromaStyleController>();

            GameObject moving = new("Moving Target");
            moving.transform.position = new Vector3(-1.65f, .78f, 0f);
            MeshRenderer targetBody = CreateMesh(moving.transform, "Target mesh", PrimitiveType.Sphere, Vector3.zero,
                Vector3.one * 1.36f, movingMaterial);
            AddRoleTarget(moving, targetBody, movingRole, controller, symbolMaterial, new Vector3(0f, .96f, 0f));

            GameObject puzzle = new("Puzzle Clue");
            puzzle.transform.position = new Vector3(1.47f, .78f, 0f);
            CreateMesh(puzzle.transform, "Board", PrimitiveType.Cube, Vector3.zero, new Vector3(1.62f, 1.5f, .26f), boardMaterial);
            MeshRenderer clueFace = CreateMesh(puzzle.transform, "Clue face", PrimitiveType.Cube, new Vector3(0f, 0f, -.15f),
                new Vector3(1.25f, 1.13f, .10f), puzzleMaterial);
            AddRoleTarget(puzzle, clueFace, puzzleRole, controller, symbolMaterial, new Vector3(0f, 0f, -.225f));

            CreateLabel("Moving target", new Vector3(-1.65f, -.30f, 0f));
            CreateLabel("Puzzle clue", new Vector3(1.47f, -.30f, 0f));

            var preview = new SerializedObject(previewObject.GetComponent<RolePreviewMenu>());
            SetObjectArray(preview.FindProperty("roles"), movingRole, puzzleRole);
            preview.FindProperty("movingTarget").objectReferenceValue = moving.transform;
            preview.ApplyModifiedPropertiesWithoutUndo();

            if (!movingRole || !puzzleRole)
                throw new InvalidOperationException("The Stage 4 preview roles could not be loaded.");

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"Unable to save the Stage 4 preview at {ScenePath}.");
            Debug.Log($"Created {ScenePath}.");
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder("Assets", Path.GetFileName(path));
        }

        private static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, .95f, -9f);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 2.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.11f, .14f, .20f);
        }

        private static void CreateLabel(string label, Vector3 position)
        {
            var labelObject = new GameObject($"{label} Label", typeof(TextMesh));
            labelObject.transform.position = position;
            TextMesh text = labelObject.GetComponent<TextMesh>();
            text.text = label;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = Color.white;
            text.fontSize = 42;
            text.characterSize = .06f;
        }

        private static MeshRenderer CreateMesh(Transform parent, string name, PrimitiveType mesh, Vector3 position,
            Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(mesh);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
            MeshRenderer renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private static void AddRoleTarget(GameObject root, MeshRenderer source, ChromaRoleDefinition role,
            ChromaStyleController controller, Material symbolMaterial, Vector3 anchorPosition)
        {
            var anchor = new GameObject("Symbol Anchor");
            anchor.transform.SetParent(root.transform, false);
            anchor.transform.localPosition = anchorPosition;

            var marker = new GameObject("Symbol", typeof(SpriteRenderer));
            marker.transform.SetParent(anchor.transform, false);
            SpriteRenderer sprite = marker.GetComponent<SpriteRenderer>();
            sprite.sharedMaterial = symbolMaterial;
            sprite.shadowCastingMode = ShadowCastingMode.Off;
            sprite.enabled = false;

            var target = new SerializedObject(root.AddComponent<ChromaAccessTarget>());
            target.FindProperty("role").objectReferenceValue = role;
            target.FindProperty("sourceRenderer").objectReferenceValue = source;
            SetObjectArray(target.FindProperty("surfaceRenderers"), source);
            target.FindProperty("symbolAnchor").objectReferenceValue = anchor.transform;
            target.FindProperty("symbolRenderer").objectReferenceValue = sprite;
            target.FindProperty("styleController").objectReferenceValue = controller;
            target.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material LoadOrCreateMaterial(string name, string shaderName, Color color)
        {
            string path = $"{AssetFolder}/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
                return existing;

            Shader shader = Shader.Find(shaderName);
            if (!shader)
                throw new InvalidOperationException($"Required shader '{shaderName}' was not found.");
            var material = new Material(shader);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Sprite LoadOrCreateSymbol()
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(SymbolPath);
            if (existing)
                return existing;

            const int size = 32;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Mathf.Abs(x - 15.5f) + Mathf.Abs(y - 15.5f);
                if (distance <= 15f)
                    pixels[y * size + x] = distance <= 11f ? new Color32(255, 255, 255, 255) : new Color32(14, 18, 30, 255);
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(Application.dataPath, "ChromaAccessStage4", "Stage4Symbol.png"),
                    texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }

            AssetDatabase.ImportAsset(SymbolPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SymbolPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = size;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(SymbolPath);
        }

        private static ChromaRoleDefinition LoadOrCreateRole(string assetName, string id, string display, Sprite sprite,
            OklchColor color, ChannelMode outlineMode, SymbolPlacementMode placement)
        {
            string path = $"{AssetFolder}/Role_{assetName}.asset";
            ChromaRoleDefinition definition = AssetDatabase.LoadAssetAtPath<ChromaRoleDefinition>(path);
            if (definition)
                return definition;

            definition = ScriptableObject.CreateInstance<ChromaRoleDefinition>();
            var asset = new SerializedObject(definition);
            asset.FindProperty("roleId").stringValue = id;
            asset.FindProperty("displayName").stringValue = display;

            SerializedProperty surface = asset.FindProperty("surfaceColor");
            surface.FindPropertyRelative("mode").intValue = (int)ChannelMode.PlayerEditable;
            surface.FindPropertyRelative("colorProperty").stringValue = "_BaseColor";
            SetColor(surface.FindPropertyRelative("defaultColor"), color);

            SerializedProperty outline = asset.FindProperty("outline");
            outline.FindPropertyRelative("mode").intValue = (int)outlineMode;
            SetColor(outline.FindPropertyRelative("defaultColor"), new OklchColor(.90f, .015f, 95f));
            outline.FindPropertyRelative("defaultThickness").floatValue = .032f;
            outline.FindPropertyRelative("defaultIntensity").floatValue = .90f;

            SerializedProperty symbol = asset.FindProperty("symbol");
            symbol.FindPropertyRelative("mode").intValue = (int)ChannelMode.PlayerEditable;
            symbol.FindPropertyRelative("placementMode").intValue = (int)placement;
            symbol.FindPropertyRelative("defaultSprite").objectReferenceValue = sprite;
            symbol.FindPropertyRelative("localOffset").vector3Value = Vector3.zero;
            symbol.FindPropertyRelative("scale").floatValue = .42f;

            asset.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(definition, path);
            return definition;
        }

        private static void SetColor(SerializedProperty property, OklchColor color)
        {
            property.FindPropertyRelative("l").floatValue = color.l;
            property.FindPropertyRelative("c").floatValue = color.c;
            property.FindPropertyRelative("h").floatValue = color.h;
        }

        private static void SetObjectArray(SerializedProperty property, params UnityEngine.Object[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
