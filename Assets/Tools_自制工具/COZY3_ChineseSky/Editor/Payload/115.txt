using System;
using DistantLands.Cozy.Data;
using UnityEngine;

namespace DistantLands.Cozy
{
    // Only the sky background uses this ramp; COZY retains its weather, clouds and lighting.
    public sealed class CozySkyGradientRuntime : IDisposable
    {
        const int Width = 256;
        static readonly int EnabledId = Shader.PropertyToID("CZY_SkyRampEnabled");
        static readonly int TextureId = Shader.PropertyToID("CZY_SkyRampTexture");
        static readonly int RowsId = Shader.PropertyToID("CZY_SkyRampRows");
        Texture2D texture;
        AtmosphereProfile cachedProfile;
        int cachedRevision = int.MinValue;
        readonly Color[] pixels = new Color[Width * 4];

        public void Apply(CozyWeather sphere)
        {
            CozyAtmosphereModule module = sphere.atmosphereModule;
            if (!module) module = sphere.GetModule<CozyAtmosphereModule>();
            AtmosphereProfile profile = module && module.isActiveAndEnabled ? module.atmosphereProfile : null;
            if (!profile || !profile.useSkyColorRamp)
            {
                Shader.SetGlobalFloat(EnabledId, 0);
                return;
            }

            if (!texture)
            {
                texture = new Texture2D(Width, 4, TextureFormat.RGBAHalf, false, true);
                texture.name = "COZY Sky Color Ramp";
                texture.hideFlags = HideFlags.HideAndDontSave;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                cachedRevision = int.MinValue;
            }
            if (cachedProfile != profile || cachedRevision != profile.SkyRampRevision)
            {
                for (int row = 0; row < 4; row++)
                {
                    Gradient ramp = profile.GetSkyColorRamp(row);
                    for (int x = 0; x < Width; x++)
                        pixels[row * Width + x] = ramp.Evaluate(x / (float)(Width - 1));
                }
                texture.SetPixels(pixels);
                texture.Apply(false, false);
                cachedProfile = profile;
                cachedRevision = profile.SkyRampRevision;
            }

            float time = sphere.usePhysicalSunHeight ? sphere.modifiedDayPercentage : sphere.dayPercentage;
            float phase = Mathf.Repeat(time, 1f) * 4f;
            int first = Mathf.FloorToInt(phase) % 4;
            int second = (first + 1) % 4;
            float blend = Mathf.SmoothStep(0, 1, phase - Mathf.Floor(phase));
            Shader.SetGlobalTexture(TextureId, texture);
            Shader.SetGlobalVector(RowsId, new Vector4((first + 0.5f) / 4f, (second + 0.5f) / 4f, blend, 0));
            Shader.SetGlobalFloat(EnabledId, 1);
        }

        public void Dispose()
        {
            Shader.SetGlobalFloat(EnabledId, 0);
            if (texture)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(texture);
                else UnityEngine.Object.DestroyImmediate(texture);
                texture = null;
            }
            cachedProfile = null;
        }
    }

    public static class CozySkyGradientPresets
    {
        public static Gradient Ramp(params string[] colors)
        {
            Gradient result = new Gradient();
            GradientColorKey[] keys = new GradientColorKey[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                Color color;
                if (!ColorUtility.TryParseHtmlString(colors[i], out color)) color = Color.white;
                keys[i] = new GradientColorKey(color, i / (float)(colors.Length - 1));
            }
            result.SetKeys(keys, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            return result;
        }

        // Rows follow the existing COZY solar cycle: midnight, sunrise, noon, sunset.
        public static Gradient[] Create(int preset)
        {
            Gradient night = Ramp("#1B294A", "#101C39", "#060D24");
            switch (preset)
            {
                case 1: // The supplied sunset reference.
                    return new[] {
                        night,
                        Ramp("#FFE1AF", "#EDABC7", "#8EACCE"),
                        Ramp("#D5E9F0", "#88BBD5", "#4183B8"),
                        Ramp("#FFD783", "#F79B8F", "#D26097", "#885984", "#3E5681")
                    };
                case 2:
                    return new[] {
                        Ramp("#323A65", "#252F55", "#111B3A"),
                        Ramp("#FBE6F0", "#D7C9ED", "#90C6ED"),
                        Ramp("#F4E7F1", "#D1D7EE", "#8CC9EA"),
                        Ramp("#F6C9DD", "#CBBDE8", "#91B5DF")
                    };
                case 3:
                    return new[] {
                        Ramp("#352D54", "#242746", "#10182F"),
                        Ramp("#EFC0D4", "#BAA3D6", "#8DAED9"),
                        Ramp("#DADDEF", "#B3BFE0", "#7BA1D0"),
                        Ramp("#EFB4CE", "#A78AC4", "#455D91")
                    };
                default:
                    return new[] {
                        night,
                        Ramp("#F4D6BA", "#D1D6E9", "#83B8DB"),
                        Ramp("#D9ECF4", "#8FC9E9", "#3F8EC8"),
                        Ramp("#F9C691", "#D6A4BF", "#607DAA")
                    };
            }
        }
    }
}
