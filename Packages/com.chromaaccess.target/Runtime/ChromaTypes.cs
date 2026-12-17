using System;
using UnityEngine;

namespace ChromaAccess.Targets
{
    public enum ChannelMode
    {
        Disabled = 0,
        Fixed = 1,
        PlayerEditable = 2
    }

    public enum SymbolPlacementMode
    {
        SurfaceAligned = 0,
        BillboardToCamera = 1
    }

    [Serializable]
    public struct OklchColor
    {
        private const float MaximumChroma = 0.4f;
        private const float GamutTolerance = 0.000002f;

        [Range(0f, 1f)] public float l;
        [Range(0f, MaximumChroma)] public float c;
        [Range(0f, 360f)] public float h;

        public OklchColor(float lightness, float chroma, float hue)
        {
            l = Mathf.Clamp01(FiniteOrZero(lightness));
            c = Mathf.Clamp(FiniteOrZero(chroma), 0f, MaximumChroma);
            float wrappedHue = FiniteOrZero(hue) % 360f;
            h = wrappedHue < 0f ? wrappedHue + 360f : wrappedHue;
        }

        /// <summary>Returns an sRGB color, reducing chroma when necessary to stay within gamut.</summary>
        public Color ToColor(float alpha = 1f)
        {
            // Inspector and JSON data can bypass the constructor.
            var value = new OklchColor(l, c, h);
            float radians = value.h * Mathf.Deg2Rad;
            float hueA = Mathf.Cos(radians);
            float hueB = Mathf.Sin(radians);
            Vector3 linear = ToLinearRgb(value.l, value.c, hueA, hueB);
            if (!IsInGamut(linear))
            {
                float lower = 0f;
                float upper = value.c;
                for (int step = 0; step < 16; step++)
                {
                    float candidate = (lower + upper) * 0.5f;
                    if (IsInGamut(ToLinearRgb(value.l, candidate, hueA, hueB)))
                        lower = candidate;
                    else
                        upper = candidate;
                }

                linear = ToLinearRgb(value.l, lower, hueA, hueB);
            }

            return new Color(
                Mathf.LinearToGammaSpace(Mathf.Clamp01(linear.x)),
                Mathf.LinearToGammaSpace(Mathf.Clamp01(linear.y)),
                Mathf.LinearToGammaSpace(Mathf.Clamp01(linear.z)),
                Mathf.Clamp01(FiniteOrZero(alpha)));
        }

        private static Vector3 ToLinearRgb(float lightness, float chroma, float hueA, float hueB)
        {
            float a = chroma * hueA;
            float b = chroma * hueB;
            float lPrime = lightness + 0.3963377774f * a + 0.2158037573f * b;
            float mPrime = lightness - 0.1055613458f * a - 0.0638541728f * b;
            float sPrime = lightness - 0.0894841775f * a - 1.2914855480f * b;
            float l = lPrime * lPrime * lPrime;
            float m = mPrime * mPrime * mPrime;
            float s = sPrime * sPrime * sPrime;

            return new Vector3(
                4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s,
                -1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s,
                -0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s);
        }

        private static bool IsInGamut(Vector3 color) =>
            IsUnit(color.x) && IsUnit(color.y) && IsUnit(color.z);

        private static bool IsUnit(float value) =>
            value >= -GamutTolerance && value <= 1f + GamutTolerance;

        private static float FiniteOrZero(float value) => float.IsFinite(value) ? value : 0f;
    }
}
