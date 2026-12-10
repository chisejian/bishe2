namespace Sergio.Rendering
{
    using UnityEngine;

    public enum AmbientModeOption
    {
        ProceduralSkybox,
        GradientColor
    }

    [System.Serializable]
    public class TimeOfDaySettings
    {
        [Header("Sun Light")]
        public Gradient sunColorGradient = new Gradient();
        public AnimationCurve sunIntensityCurve = AnimationCurve.EaseInOut(0f, 0.0f, 1f, 3.0f);

        [Header("Fog")]
        public Gradient fogColorGradient = new Gradient();
        public AnimationCurve fogDensityCurve = AnimationCurve.Linear(0f, 0.005f, 1f, 0.005f);

        [Header("Environment")]
        public AnimationCurve environmentIndirectIntensityCurve = AnimationCurve.Linear(0f, 1f, 1f, 1f);
        public AnimationCurve environmentReflectionIntensityCurve = AnimationCurve.Linear(0f, 1f, 1f, 1f);

        public Gradient ambientColorGradient = new Gradient();

        [Header("Skybox Colors")]
        public Gradient skyTopColorGradient = new Gradient();
        public Gradient skyHorizonColorGradient = new Gradient();
        public Gradient skyBottomColorGradient = new Gradient();

        [Header("Skybox Horizon Blend")]
        [Range(-1f, 1f)] public float horizonOffset = 0f;
        [Range(0.1f, 8f)] public float skyPower = 2.5f;
        [Range(0.1f, 8f)] public float groundPower = 1.5f;
        public bool useHorizonPowerCurve = false;
        public AnimationCurve skyPowerCurve = AnimationCurve.Linear(0f, 2.5f, 1f, 2.5f);
        public AnimationCurve groundPowerCurve = AnimationCurve.Linear(0f, 1.5f, 1f, 1.5f);

        [Header("Skybox Exposure")]
        [Range(-4f, 4f)] public float exposure = 0f;

        [Header("Skybox Rayleigh Scattering")]
        public Gradient rayleighColorGradient = new Gradient();
        [Range(0f, 4f)] public float rayleighStrength = 1.0f;

        [Header("Skybox Mie Scattering")]
        public Gradient mieColorGradient = new Gradient();
        [Range(0f, 8f)] public float mieStrength = 1.5f;
        [Range(0f, 0.9999f)] public float mieG = 0.76f;
        [Range(0.1f, 8f)] public float mieHorizonFalloff = 2.0f;

        [Header("Skybox Atmosphere Haze")]
        public Gradient atmoColorGradient = new Gradient();
        [Range(0f, 1f)] public float atmoHeight = 0.12f;
        [Range(0.5f, 16f)] public float atmoPower = 4.0f;
        public AnimationCurve atmoIntensityCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1.0f);

        [Header("Skybox Sun")]
        public Gradient sunDiscColorGradient = new Gradient();
        [Range(0f, 64f)] public float sunIntensity = 16.0f;
        [Range(0.0001f, 0.08f)] public float sunSize = 0.004f;
        [Range(0.0001f, 0.02f)] public float sunEdgeSoftness = 0.0015f;
        [Range(0f, 4f)] public float sunLimbDarkening = 0.6f;

        [Header("Skybox Sun Glow")]
        public Gradient sunGlowColorGradient = new Gradient();
        [Range(0f, 1f)] public float sunGlowSize = 0.25f;
        public AnimationCurve sunGlowIntensityCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0.6f);

        [Header("Skybox Night Transition")]
        [Range(0f, 20f)] public float twilightDepth = 8f;

        [Header("Skybox Star Sky HDRI")]
        [Range(-4f, 4f)] public float starExposure = 0f;
        [Range(0f, 4f)] public float starBrightness = 1.0f;
        [Range(0.1f, 8f)] public float starHorizonFade = 3.0f;

        [Header("Skybox Moon")]
        public Gradient moonColorGradient = new Gradient();
        [Range(0f, 8f)] public float moonIntensity = 1.5f;
        [Range(0.001f, 0.15f)] public float moonSize = 0.018f;

        [Header("Skybox Moon Corona")]
        public Gradient moonCoronaColorGradient = new Gradient();
        [Range(0f, 0.5f)] public float moonCoronaSize = 0.08f;
        [Range(0f, 4f)] public float moonCoronaIntensity = 0.4f;

        [Header("Skybox Fog")]
        [Range(0f, 1f)] public float fogStrength = 1.0f;
        [Range(0.001f, 30f)] public float fogScaleHeight = 0.08f;
    }

    [ExecuteAlways]
    public class URPWorldLightingController : MonoBehaviour
    {
        [SerializeField] private Light sunLight;
        [SerializeField] private Transform moonPivot;
        [SerializeField] private TimeOfDaySettings timeSettings = new TimeOfDaySettings();
        [SerializeField] private AmbientModeOption ambientLightingMode = AmbientModeOption.ProceduralSkybox;
        [SerializeField] private Material skyboxMaterial;
        [SerializeField] private bool showDebugGUI = false;

        private static readonly int ID_Exposure = Shader.PropertyToID("_Exposure");
        private static readonly int ID_TopColor = Shader.PropertyToID("_TopColor");
        private static readonly int ID_HorizonColor = Shader.PropertyToID("_HorizonColor");
        private static readonly int ID_BottomColor = Shader.PropertyToID("_BottomColor");
        private static readonly int ID_HorizonOffset = Shader.PropertyToID("_HorizonOffset");
        private static readonly int ID_SkyPower = Shader.PropertyToID("_SkyPower");
        private static readonly int ID_GroundPower = Shader.PropertyToID("_GroundPower");
        private static readonly int ID_RayleighColor = Shader.PropertyToID("_RayleighColor");
        private static readonly int ID_RayleighStrength = Shader.PropertyToID("_RayleighStrength");
        private static readonly int ID_MieColor = Shader.PropertyToID("_MieColor");
        private static readonly int ID_MieStrength = Shader.PropertyToID("_MieStrength");
        private static readonly int ID_MieG = Shader.PropertyToID("_MieG");
        private static readonly int ID_MieHorizonFalloff = Shader.PropertyToID("_MieHorizonFalloff");
        private static readonly int ID_AtmoColor = Shader.PropertyToID("_AtmoColor");
        private static readonly int ID_AtmoHeight = Shader.PropertyToID("_AtmoHeight");
        private static readonly int ID_AtmoPower = Shader.PropertyToID("_AtmoPower");
        private static readonly int ID_AtmoIntensity = Shader.PropertyToID("_AtmoIntensity");
        private static readonly int ID_SunColor = Shader.PropertyToID("_SunColor");
        private static readonly int ID_SunIntensity = Shader.PropertyToID("_SunIntensity");
        private static readonly int ID_SunSize = Shader.PropertyToID("_SunSize");
        private static readonly int ID_SunEdgeSoftness = Shader.PropertyToID("_SunEdgeSoftness");
        private static readonly int ID_SunLimbDarkening = Shader.PropertyToID("_SunLimbDarkening");
        private static readonly int ID_SunGlowColor = Shader.PropertyToID("_SunGlowColor");
        private static readonly int ID_SunGlowSize = Shader.PropertyToID("_SunGlowSize");
        private static readonly int ID_SunGlowIntensity = Shader.PropertyToID("_SunGlowIntensity");
        private static readonly int ID_NightAmount = Shader.PropertyToID("_NightAmount");
        private static readonly int ID_StarExposure = Shader.PropertyToID("_StarExposure");
        private static readonly int ID_StarBrightness = Shader.PropertyToID("_StarBrightness");
        private static readonly int ID_StarHorizonFade = Shader.PropertyToID("_StarHorizonFade");
        private static readonly int ID_MoonColor = Shader.PropertyToID("_MoonColor");
        private static readonly int ID_MoonIntensity = Shader.PropertyToID("_MoonIntensity");
        private static readonly int ID_MoonSize = Shader.PropertyToID("_MoonSize");
        private static readonly int ID_MoonCoronaColor = Shader.PropertyToID("_MoonCoronaColor");
        private static readonly int ID_MoonCoronaSize = Shader.PropertyToID("_MoonCoronaSize");
        private static readonly int ID_MoonCoronaIntensity = Shader.PropertyToID("_MoonCoronaIntensity");
        private static readonly int ID_MoonDirection = Shader.PropertyToID("_MoonDirection");
        private static readonly int ID_MoonRight = Shader.PropertyToID("_MoonRight");
        private static readonly int ID_MoonUp = Shader.PropertyToID("_MoonUp");
        private static readonly int ID_FogStrength = Shader.PropertyToID("_FogStrength");
        private static readonly int ID_FogHeightFalloff = Shader.PropertyToID("_FogHeightFalloff");
        private static readonly int ID_SunDirection = Shader.PropertyToID("_SunDirection");

        private Vector3 lastSunForward;
        private Vector3 lastMoonForward;

        private void OnEnable()
        {
            if (!sunLight) sunLight = FindDirectionalLight();
            SetupDefaultGradients();
            UpdateLighting();
            lastSunForward = sunLight ? sunLight.transform.forward : Vector3.zero;
            lastMoonForward = moonPivot ? moonPivot.forward : Vector3.down;
        }

        private void Update()
        {
            if (!sunLight) return;
            Vector3 sunFwd = sunLight.transform.forward;
            Vector3 moonFwd = moonPivot ? moonPivot.forward : Vector3.down;
            if (sunFwd != lastSunForward || moonFwd != lastMoonForward)
            {
                UpdateLighting();
                lastSunForward = sunFwd;
                lastMoonForward = moonFwd;
            }
        }

        private void OnValidate()
        {
            if (!sunLight) sunLight = FindDirectionalLight();
            if (sunLight) UpdateLighting();
        }

        private Light FindDirectionalLight()
        {
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) return l;
            return null;
        }

        private float SunT() =>
            Mathf.Clamp01(-sunLight.transform.forward.y * 0.5f + 0.5f);

        private float ComputeNightAmount()
        {
            float degBelow = Mathf.Asin(Mathf.Clamp01(sunLight.transform.forward.y))
                             * Mathf.Rad2Deg;
            return Mathf.Clamp01(degBelow / Mathf.Max(timeSettings.twilightDepth, 0.1f));
        }

        private void SetupDefaultGradients()
        {
            void Set(Gradient g, Color[] cols)
            {
                if (g.colorKeys.Length > 2) return;
                var ck = new GradientColorKey[cols.Length];
                var ak = new GradientAlphaKey[cols.Length];
                for (int i = 0; i < cols.Length; i++)
                {
                    float t = i / (float)(cols.Length - 1);
                    ck[i] = new GradientColorKey(cols[i], t);
                    ak[i] = new GradientAlphaKey(1f, t);
                }
                g.SetKeys(ck, ak);
            }

            Set(timeSettings.sunColorGradient, new[] {
                new Color(1.0f, 0.25f, 0.05f), new Color(1.0f, 0.65f, 0.25f),
                new Color(1.0f, 0.95f, 0.82f), new Color(1.0f, 0.65f, 0.25f),
                new Color(1.0f, 0.25f, 0.05f),
            });
            Set(timeSettings.fogColorGradient, new[] {
                new Color(0.08f, 0.06f, 0.10f), new Color(0.75f, 0.42f, 0.22f),
                new Color(0.62f, 0.76f, 0.88f), new Color(0.75f, 0.42f, 0.22f),
                new Color(0.08f, 0.06f, 0.10f),
            });
            Set(timeSettings.ambientColorGradient, new[] {
                new Color(0.04f, 0.04f, 0.08f), new Color(0.28f, 0.28f, 0.45f),
                new Color(0.78f, 0.80f, 0.90f), new Color(0.45f, 0.38f, 0.28f),
                new Color(0.04f, 0.04f, 0.08f),
            });
            Set(timeSettings.skyTopColorGradient, new[] {
                new Color(0.01f, 0.01f, 0.06f), new Color(0.04f, 0.06f, 0.18f),
                new Color(0.08f, 0.22f, 0.60f), new Color(0.04f, 0.06f, 0.18f),
                new Color(0.01f, 0.01f, 0.06f),
            });
            Set(timeSettings.skyHorizonColorGradient, new[] {
                new Color(0.06f, 0.05f, 0.10f), new Color(0.95f, 0.45f, 0.12f),
                new Color(0.60f, 0.78f, 1.00f), new Color(0.90f, 0.38f, 0.10f),
                new Color(0.06f, 0.05f, 0.10f),
            });
            Set(timeSettings.skyBottomColorGradient, new[] {
                new Color(0.02f, 0.02f, 0.04f), new Color(0.18f, 0.10f, 0.06f),
                new Color(0.22f, 0.18f, 0.14f), new Color(0.16f, 0.09f, 0.05f),
                new Color(0.02f, 0.02f, 0.04f),
            });
            Set(timeSettings.rayleighColorGradient, new[] {
                new Color(0.0f,  0.0f,  0.0f),  new Color(0.88f, 0.42f, 0.08f),
                new Color(0.32f, 0.52f, 1.00f), new Color(0.88f, 0.38f, 0.08f),
                new Color(0.0f,  0.0f,  0.0f),
            });
            Set(timeSettings.mieColorGradient, new[] {
                new Color(0.0f,  0.0f,  0.0f),  new Color(1.00f, 0.48f, 0.08f),
                new Color(1.00f, 0.94f, 0.82f), new Color(1.00f, 0.42f, 0.08f),
                new Color(0.0f,  0.0f,  0.0f),
            });
            Set(timeSettings.atmoColorGradient, new[] {
                new Color(0.0f,  0.0f,  0.0f),  new Color(1.00f, 0.32f, 0.04f),
                new Color(0.45f, 0.62f, 0.90f), new Color(0.92f, 0.28f, 0.04f),
                new Color(0.0f,  0.0f,  0.0f),
            });
            Set(timeSettings.sunDiscColorGradient, new[] {
                new Color(0.0f,  0.0f,  0.0f),  new Color(1.00f, 0.52f, 0.10f),
                new Color(1.00f, 0.96f, 0.82f), new Color(1.00f, 0.48f, 0.10f),
                new Color(0.0f,  0.0f,  0.0f),
            });
            Set(timeSettings.sunGlowColorGradient, new[] {
                new Color(0.0f,  0.0f,  0.0f),  new Color(1.00f, 0.42f, 0.08f),
                new Color(1.00f, 0.88f, 0.62f), new Color(1.00f, 0.38f, 0.08f),
                new Color(0.0f,  0.0f,  0.0f),
            });
            Set(timeSettings.moonColorGradient, new[] {
                new Color(0.82f, 0.88f, 1.00f), new Color(0.90f, 0.94f, 1.00f),
            });
            Set(timeSettings.moonCoronaColorGradient, new[] {
                new Color(0.50f, 0.62f, 0.88f), new Color(0.62f, 0.72f, 1.00f),
            });
        }

        private void UpdateLighting()
        {
            if (!sunLight) return;

            float t = SunT();
            float nightAmount = ComputeNightAmount();

            sunLight.color = timeSettings.sunColorGradient.Evaluate(t);
            sunLight.intensity = timeSettings.sunIntensityCurve.Evaluate(t);

            RenderSettings.fogColor = timeSettings.fogColorGradient.Evaluate(t) * 1.3f;
            RenderSettings.fogDensity = Mathf.Max(0f, timeSettings.fogDensityCurve.Evaluate(t));

            RenderSettings.ambientIntensity = Mathf.Clamp01(timeSettings.environmentIndirectIntensityCurve.Evaluate(t));
            RenderSettings.reflectionIntensity = Mathf.Clamp01(timeSettings.environmentReflectionIntensityCurve.Evaluate(t));

            if (ambientLightingMode == AmbientModeOption.ProceduralSkybox)
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            else
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = timeSettings.ambientColorGradient.Evaluate(t);
            }

            UpdateSkyboxMaterial(t, nightAmount);
        }

        private void UpdateSkyboxMaterial(float t, float nightAmount)
        {
            if (!skyboxMaterial) return;
            var s = timeSettings;

            skyboxMaterial.SetFloat(ID_Exposure, s.exposure);
            skyboxMaterial.SetFloat(ID_NightAmount, nightAmount);

            skyboxMaterial.SetColor(ID_TopColor, s.skyTopColorGradient.Evaluate(t));
            skyboxMaterial.SetColor(ID_HorizonColor, s.skyHorizonColorGradient.Evaluate(t));
            skyboxMaterial.SetColor(ID_BottomColor, s.skyBottomColorGradient.Evaluate(t));

            skyboxMaterial.SetFloat(ID_HorizonOffset, s.horizonOffset);
            if (s.useHorizonPowerCurve)
            {
                skyboxMaterial.SetFloat(ID_SkyPower, Mathf.Max(0.1f, s.skyPowerCurve.Evaluate(t)));
                skyboxMaterial.SetFloat(ID_GroundPower, Mathf.Max(0.1f, s.groundPowerCurve.Evaluate(t)));
            }
            else
            {
                skyboxMaterial.SetFloat(ID_SkyPower, s.skyPower);
                skyboxMaterial.SetFloat(ID_GroundPower, s.groundPower);
            }

            skyboxMaterial.SetColor(ID_RayleighColor, s.rayleighColorGradient.Evaluate(t));
            skyboxMaterial.SetFloat(ID_RayleighStrength, s.rayleighStrength);

            skyboxMaterial.SetColor(ID_MieColor, s.mieColorGradient.Evaluate(t));
            skyboxMaterial.SetFloat(ID_MieStrength, s.mieStrength);
            skyboxMaterial.SetFloat(ID_MieG, s.mieG);
            skyboxMaterial.SetFloat(ID_MieHorizonFalloff, s.mieHorizonFalloff);

            skyboxMaterial.SetColor(ID_AtmoColor, s.atmoColorGradient.Evaluate(t));
            skyboxMaterial.SetFloat(ID_AtmoHeight, s.atmoHeight);
            skyboxMaterial.SetFloat(ID_AtmoPower, s.atmoPower);
            skyboxMaterial.SetFloat(ID_AtmoIntensity, Mathf.Max(0f, s.atmoIntensityCurve.Evaluate(t)));

            skyboxMaterial.SetColor(ID_SunColor, s.sunDiscColorGradient.Evaluate(t));
            skyboxMaterial.SetFloat(ID_SunIntensity, s.sunIntensity);
            skyboxMaterial.SetFloat(ID_SunSize, s.sunSize);
            skyboxMaterial.SetFloat(ID_SunEdgeSoftness, s.sunEdgeSoftness);
            skyboxMaterial.SetFloat(ID_SunLimbDarkening, s.sunLimbDarkening);
            skyboxMaterial.SetColor(ID_SunGlowColor, s.sunGlowColorGradient.Evaluate(t));
            skyboxMaterial.SetFloat(ID_SunGlowSize, s.sunGlowSize);
            skyboxMaterial.SetFloat(ID_SunGlowIntensity, Mathf.Max(0f, s.sunGlowIntensityCurve.Evaluate(t)));
            skyboxMaterial.SetVector(ID_SunDirection, -sunLight.transform.forward);

            skyboxMaterial.SetFloat(ID_StarExposure, s.starExposure);
            skyboxMaterial.SetFloat(ID_StarBrightness, s.starBrightness);
            skyboxMaterial.SetFloat(ID_StarHorizonFade, s.starHorizonFade);

            skyboxMaterial.SetColor(ID_MoonColor, s.moonColorGradient.Evaluate(nightAmount));
            skyboxMaterial.SetFloat(ID_MoonIntensity, s.moonIntensity);
            skyboxMaterial.SetFloat(ID_MoonSize, s.moonSize);
            skyboxMaterial.SetColor(ID_MoonCoronaColor, s.moonCoronaColorGradient.Evaluate(nightAmount));
            skyboxMaterial.SetFloat(ID_MoonCoronaSize, s.moonCoronaSize);
            skyboxMaterial.SetFloat(ID_MoonCoronaIntensity, s.moonCoronaIntensity);

            // Send moon direction plus its own stable pivot axes —
            // the shader uses these directly, never derives them from the direction.
            Vector3 moonDir, moonRight, moonUp;
            if (moonPivot != null)
            {
                moonDir = moonPivot.forward;
                moonRight = moonPivot.right;
                moonUp = moonPivot.up;
            }
            else
            {
                moonDir = new Vector3(0.4f, 0.7f, 0.3f).normalized;
                moonRight = Vector3.right;
                moonUp = Vector3.up;
            }

            skyboxMaterial.SetVector(ID_MoonDirection, moonDir);
            skyboxMaterial.SetVector(ID_MoonRight, moonRight);
            skyboxMaterial.SetVector(ID_MoonUp, moonUp);

            skyboxMaterial.SetFloat(ID_FogStrength, s.fogStrength);
            skyboxMaterial.SetFloat(ID_FogHeightFalloff, s.fogScaleHeight);
        }

        private void OnGUI()
        {
            if (!showDebugGUI || !sunLight) return;
            float t = SunT();
            float nightAmount = ComputeNightAmount();

            GUILayout.BeginArea(new Rect(10, 10, 380, 220));
            GUILayout.BeginVertical("box");
            GUILayout.Label($"Sun t: {t:F2}   SunY: {sunLight.transform.forward.y:F2}   Night: {nightAmount:F2}");
            GUILayout.Label($"Fog Density: {RenderSettings.fogDensity:F5}");
            GUILayout.Label($"Ambient / Reflection: {RenderSettings.ambientIntensity:F2} / {RenderSettings.reflectionIntensity:F2}");
            GUILayout.Label($"Ambient Mode: {ambientLightingMode}");
            GUILayout.Label($"Exposure EV: {timeSettings.exposure:F2}");
            GUILayout.Label($"Rayleigh: {timeSettings.rayleighStrength:F2}   Mie: {timeSettings.mieStrength:F2} G:{timeSettings.mieG:F2}");
            GUILayout.Label($"Sun Size: {timeSettings.sunSize:F4}   Intensity: {timeSettings.sunIntensity:F1}");
            GUILayout.Label($"Star EV: {timeSettings.starExposure:F2}   Brightness: {timeSettings.starBrightness:F2}   HorizonFade: {timeSettings.starHorizonFade:F2}");
            GUILayout.Label($"Moon Size: {timeSettings.moonSize:F4}   MoonPivot: {(moonPivot ? moonPivot.name : "default")}");
            GUILayout.Label($"Moon Dir: {(moonPivot ? moonPivot.forward.ToString("F2") : "default")}");
            GUILayout.Label($"Fog: {timeSettings.fogStrength:F2}   ScaleH: {timeSettings.fogScaleHeight:F3}");
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}