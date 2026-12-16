using System;
using UnityEngine;

namespace ChromaAccess.Targets
{
    [AddComponentMenu("ChromaAccess/ChromaAccess Settings Menu")]
    [DisallowMultipleComponent]
    public sealed class ChromaAccessSettingsMenu : MonoBehaviour
    {
        private static readonly string[] CategoryNames = Enum.GetNames(typeof(TargetCategory));
        private static readonly TargetCategory[] Categories = (TargetCategory[])Enum.GetValues(typeof(TargetCategory));

        private bool open;
        private bool edited;
        private int categoryIndex;
        private Vector2 scroll;

        private void OnGUI()
        {
            if (!open)
            {
                if (GUI.Button(new Rect(12f, 12f, 136f, 30f), "ChromaAccess"))
                    open = true;
                return;
            }

            float width = Mathf.Min(365f, Screen.width - 24f);
            float height = Mathf.Min(310f, Screen.height - 24f);
            if (width <= 0f || height <= 0f)
                return;

            GUILayout.BeginArea(new Rect(12f, 12f, width, height), GUI.skin.box);
            GUILayout.Label("ChromaAccess", GUI.skin.label);
            scroll = GUILayout.BeginScrollView(scroll);
            categoryIndex = GUILayout.SelectionGrid(categoryIndex, CategoryNames, 3);
            DrawStyle(Categories[categoryIndex]);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawStyle(TargetCategory category)
        {
            TargetStyle style = TargetStyles.Get(category);
            bool visible = GUILayout.Toggle(style.Enabled, "Show outline");
            Color tint = new Color(
                Slider("Red", style.Color.r, 0f, 1f, style.Color.r.ToString("0.00")),
                Slider("Green", style.Color.g, 0f, 1f, style.Color.g.ToString("0.00")),
                Slider("Blue", style.Color.b, 0f, 1f, style.Color.b.ToString("0.00")));
            float intensity = Slider("Intensity", style.Intensity, TargetStyle.MinimumIntensity, 1f, style.Intensity.ToString("0.00"));
            float width = Slider("Thickness", style.Width, TargetStyle.MinimumWidth, TargetStyle.MaximumWidth, $"{style.Width:0.000} m");

            var change = new TargetStyle(visible, tint, intensity, width);
            if (!style.Equals(change))
            {
                TargetStyles.Set(category, change);
                edited = true;
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset category"))
            {
                TargetStyles.Reset(category);
                edited = true;
            }

            if (GUILayout.Button("Close"))
            {
                open = false;
                SaveChanges();
            }
            GUILayout.EndHorizontal();
        }

        private static float Slider(string label, float value, float min, float max, string displayed)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(75));
            float result = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.Label(displayed, GUILayout.Width(65));
            GUILayout.EndHorizontal();
            return result;
        }

        private void OnDisable() => SaveChanges();

        private void SaveChanges()
        {
            if (!edited)
                return;

            TargetStyles.Save();
            edited = false;
        }
    }
}
