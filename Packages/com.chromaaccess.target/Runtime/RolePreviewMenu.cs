using UnityEngine;

namespace ChromaAccess.Targets
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ChromaStyleController))]
    public sealed class RolePreviewMenu : MonoBehaviour
    {
        private static readonly string[] Conditions =
        {
            "A  Original",
            "B  Reference preset",
            "C  Personalized",
            "D  Personalized + symbol"
        };

        [SerializeField] private ChromaRoleDefinition[] roles;
        [SerializeField] private Transform movingTarget;

        private ChromaStyleController controller;
        private ChromaProfileData playerProfile;
        private readonly ChromaProfileData referenceProfile = new();
        private readonly ChromaProfileData previewProfile = new();
        private string[] roleNames;
        private Vector3 origin;
        private int condition;
        private int roleIndex;
        private bool unsaved;
        private bool saved;
        private GUIStyle choiceStyle;
        private Texture2D activeBackground;

        private void Start()
        {
            controller = GetComponent<ChromaStyleController>();
            playerProfile = ChromaStyleController.LoadPlayerProfile() ?? new ChromaProfileData();
            if (movingTarget)
                origin = movingTarget.localPosition;

            int count = roles?.Length ?? 0;
            roleNames = new string[count];
            for (int i = 0; i < count; i++)
            {
                ChromaRoleDefinition role = roles[i];
                roleNames[i] = role ? role.DisplayName : "Unassigned role";
                if (role)
                    UpdatePreviewOverride(role);
            }
            ApplyCondition();
        }

        private void Update()
        {
            if (movingTarget)
                movingTarget.localPosition = origin + Vector3.right * (0.50f * Mathf.Sin(Time.time * 2f));
        }

        private void OnGUI()
        {
            if (controller == null || roleNames.Length == 0 || Screen.width < 160)
                return;

            float width = Mathf.Min(460f, Screen.width - 24f);
            float height = condition >= 2 ? 244f : 111f;
            GUILayout.BeginArea(new Rect(12f, 12f, width, height), GUI.skin.box);
            GUILayout.Label("ChromaAccess Stage 4 Role Preview");
            EnsureChoiceStyle();
            int selectedCondition = GUILayout.SelectionGrid(condition, Conditions, 2, choiceStyle);
            if (selectedCondition != condition)
            {
                condition = selectedCondition;
                ApplyCondition();
            }
            if (condition >= 2)
            {
                roleIndex = GUILayout.SelectionGrid(roleIndex, roleNames, 2, choiceStyle);
                ChromaRoleDefinition role = roles[roleIndex];
                if (role)
                    DrawRoleSettings(role);
            }
            else
            {
                GUILayout.Label(condition == 0
                    ? "Selected: A Original surface colors"
                    : "Selected: B Reference colors defined by each role");
            }

            GUILayout.EndArea();
        }

        private void DrawRoleSettings(ChromaRoleDefinition role)
        {
            playerProfile.TryGetOverride(role.RoleId, out ChromaRoleOverride entry);
            GUILayout.Label($"Surface color (OKLCH) : {role.DisplayName}");
            OklchColor color = entry.hasSurfaceColor ? entry.surfaceColor : role.SurfaceColor.defaultColor;
            var updated = new OklchColor(
                Slider("Lightness", color.l, 1f),
                Slider("Chroma", color.c, 0.4f),
                Slider("Hue", color.h, 360f));

            if (color.l != updated.l || color.c != updated.c || color.h != updated.h)
                SetRoleColor(role, updated, true);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset role color") && entry.hasSurfaceColor)
                SetRoleColor(role, role.SurfaceColor.defaultColor, false);
            if (GUILayout.Button(saved ? "Profile saved" : "Save profile"))
                SaveChanges();
            GUILayout.EndHorizontal();
        }

        private void SetRoleColor(ChromaRoleDefinition role, OklchColor color, bool hasOverride)
        {
            playerProfile.TryGetOverride(role.RoleId, out ChromaRoleOverride entry);
            entry.roleId = role.RoleId;
            entry.hasSurfaceColor = hasOverride;
            entry.surfaceColor = color;
            playerProfile.SetOverride(entry);
            UpdatePreviewOverride(role);
            ApplyCondition();
            unsaved = true;
            saved = false;
        }

        private void EnsureChoiceStyle()
        {
            if (choiceStyle != null)
                return;

            activeBackground = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "Stage 4 selected button",
                hideFlags = HideFlags.HideAndDontSave
            };
            activeBackground.SetPixel(0, 0, new Color32(0, 114, 178, 255));
            activeBackground.Apply(false, true);
            choiceStyle = new GUIStyle(GUI.skin.button);
            foreach (var state in new[] { choiceStyle.onNormal, choiceStyle.onHover, choiceStyle.onActive, choiceStyle.onFocused })
            {
                state.background = activeBackground;
#if UNITY_EDITOR
                state.scaledBackgrounds = System.Array.Empty<Texture2D>();
#endif
                state.textColor = Color.white;
            }
        }

        private static float Slider(string label, float value, float maximum)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(75));
            float result = GUILayout.HorizontalSlider(value, 0f, maximum);
            GUILayout.Label(result.ToString("0.00"), GUILayout.Width(45));
            GUILayout.EndHorizontal();
            return result;
        }

        private void UpdatePreviewOverride(ChromaRoleDefinition role)
        {
            playerProfile.TryGetOverride(role.RoleId, out ChromaRoleOverride entry);
            entry.roleId = role.RoleId;
            // The preview conditions control the symbol independently of saved preferences.
            entry.hasSymbol = true;
            entry.symbolEnabled = true;
            previewProfile.SetOverride(entry);
        }

        private void ApplyCondition()
        {
            ChromaProfileData profile = condition == 1 ? referenceProfile : previewProfile;
            controller.SetProfile(profile, condition != 0, condition == 3);
        }

        private void OnDisable() => SaveChanges();

        private void OnDestroy()
        {
            if (activeBackground)
                Destroy(activeBackground);
        }

        private void SaveChanges()
        {
            if (!unsaved)
                return;

            ChromaStyleController.SavePlayerProfile(playerProfile);
            unsaved = false;
            saved = true;
        }
    }
}
