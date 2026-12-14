//  Distant Lands 2025
//  COZY: Stylized Weather 3
//  All code included in this file is protected under the Unity Asset Store Eula

using UnityEngine;
using UnityEngine.Rendering;



namespace DistantLands.Cozy.Data
{

    [System.Serializable]
    [CreateAssetMenu(menuName = "Distant Lands/Cozy/Atmosphere Profile", order = 361)]
    public class AtmosphereProfile : CozyProfile
    {
        // Optional spatial sky ramps; old profiles keep the original two-color sky.
        public bool useSkyColorRamp = false;
        [GradientUsage(true)] public Gradient skyRampNight = CozySkyGradientPresets.Create(0)[0];
        [GradientUsage(true)] public Gradient skyRampDawn = CozySkyGradientPresets.Create(0)[1];
        [GradientUsage(true)] public Gradient skyRampDay = CozySkyGradientPresets.Create(0)[2];
        [GradientUsage(true)] public Gradient skyRampDusk = CozySkyGradientPresets.Create(0)[3];
        [System.NonSerialized] int skyRampRevision;
        public int SkyRampRevision => skyRampRevision;
        public void MarkSkyRampDirty() { unchecked { skyRampRevision++; } }
        void OnValidate() { MarkSkyRampDirty(); }
        public Gradient GetSkyColorRamp(int row)
        {
            Gradient value = row == 0 ? skyRampNight : row == 1 ? skyRampDawn : row == 2 ? skyRampDay : skyRampDusk;
            return value ?? CozySkyGradientPresets.Create(0)[Mathf.Clamp(row, 0, 3)];
        }



        [Tooltip("设置天顶色（Zenith）在一天中的变化，渐变条两端对应午夜。")]
        [CozyPropertyType(true)]
        [CozySearchable]
        public VariableProperty skyZenithColor;
        [Tooltip("设置地平线色（Horizon）在一天中的变化，渐变条两端对应午夜。")]
        [CozyPropertyType(true)]
        [CozySearchable]
        public VariableProperty skyHorizonColor;

        [Tooltip("设置云主体色在一天中的变化，渐变条两端对应午夜。")]
        [CozyPropertyType(true)]
        [CozySearchable]
        public VariableProperty cloudColor;
        [Tooltip("设置云高光色在一天中的变化，渐变条两端对应午夜。")]
        [CozyPropertyType(true)]
        [CozySearchable]
        public VariableProperty cloudHighlightColor;
        [Tooltip("设置高空云颜色在一天中的变化，渐变条两端对应午夜。")]
        [CozyPropertyType(true)]
        [CozySearchable]
        public VariableProperty highAltitudeCloudColor;
        [Tooltip("设置阳光色（Sunlight）在一天中的变化，渐变条两端对应午夜。")]
        [CozyPropertyType(true)]
        [CozySearchable]
        public VariableProperty sunlightColor;
        public LightShadows sunlightShadows = LightShadows.Soft;
        public LightShadows moonlightShadows = LightShadows.Soft;
        [Tooltip("设置月光色（Moonlight）在一天中的变化，渐变条两端对应午夜。")]
        [CozyPropertyType(true)]
        [CozySearchable]
        public VariableProperty moonlightColor;
        [Tooltip("设置星星颜色在一天中的变化，渐变条两端对应午夜。")]
        [CozyPropertyType(true)]
        [CozySearchable]        
        public VariableProperty starColor;
        [Tooltip("设置环境光的地平线颜色，会影响模型侧面的环境照明。")]
        [CozyPropertyType(true)]
        [CozySearchable]
        public VariableProperty ambientLightHorizonColor;
        [Tooltip("设置环境光的天顶颜色，会影响模型上方接受的环境照明。")]
        [CozyPropertyType(true)]
        [CozySearchable]
        public VariableProperty ambientLightZenithColor;
        [Tooltip("整体调整环境光亮度，会影响使用环境光照明的模型。")]
        [CozyPropertyType(false, 0, 4)]
        [CozySearchable]
        public VariableProperty ambientLightMultiplier;
        [Tooltip("设置银河强度在一天中的变化，渐变条两端对应午夜。")]
        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        public VariableProperty galaxyIntensity;


        [CozyPropertyType(true)]
        [CozySearchable]
        [Tooltip("设置对应距离区间内的雾色。近处到远处按雾色 1～5 依次过渡。")]
        public VariableProperty fogColor1;
        [CozySearchable]
        [CozyPropertyType(true)]
        [Tooltip("设置对应距离区间内的雾色。近处到远处按雾色 1～5 依次过渡。")]
        public VariableProperty fogColor2;
        [CozySearchable]
        [Tooltip("设置对应距离区间内的雾色。近处到远处按雾色 1～5 依次过渡。")]
        [CozyPropertyType(true)]
        public VariableProperty fogColor3;
        [CozySearchable]
        [Tooltip("设置对应距离区间内的雾色。近处到远处按雾色 1～5 依次过渡。")]
        [CozyPropertyType(true)]
        public VariableProperty fogColor4;
        [CozySearchable]
        [Tooltip("设置对应距离区间内的雾色。近处到远处按雾色 1～5 依次过渡。")]
        [CozyPropertyType(true)]
        public VariableProperty fogColor5;
        [CozySearchable]
        [CozyPropertyType(true)]
        [Tooltip("设置雾中阳光色。")]
        public VariableProperty fogFlareColor;
        [CozySearchable]
        [CozyPropertyType(true)]
        [Tooltip("设置雾中月光色。")]
        public VariableProperty fogMoonFlareColor;
        [CozySearchable]
        [CozyPropertyType(false, 0, 1)]
        [Tooltip("设置雾的柔和度。")]
        public VariableProperty fogSmoothness;

        [CozySearchable]
        public Vector3 fogVariationDirection;
        [CozyPropertyType(false, 0, 30)]
        [Tooltip("设置雾的变化尺度。")]
        [CozySearchable]
        public VariableProperty fogVariationScale;
        [CozySearchable]
        [CozyPropertyType(false, 0, 1)]
        [Tooltip("设置雾的变化强度。")]
        public VariableProperty fogVariationAmount;
        [CozySearchable]
        [Tooltip("设置雾的变化距离。")]
        [CozyPropertyType(false, 0, 200)]
        public VariableProperty fogVariationDistance;


        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        public VariableProperty heightFogIntensity;

        [CozyPropertyType(false, 100, 1000)]
        [CozySearchable]
        public VariableProperty heightFogVariationScale;

        [CozyPropertyType(false, 0, 50)]
        [CozySearchable]
        public VariableProperty heightFogVariationAmount;

        [CozyPropertyType(false)]
        [CozySearchable]
        public VariableProperty fogBase;

        [CozyPropertyType(false, 0, 500)]
        [CozySearchable]
        public VariableProperty heightFogTransition;

        [CozyPropertyType(false, 0, 5000)]
        [CozySearchable]
        public VariableProperty heightFogDistance;

        [CozyPropertyType(true)]
        [CozySearchable]
        public VariableProperty heightFogColor;




        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        [Tooltip("调整天空颜色沿高度的分布。数值改变会让某些颜色占据更大的天空范围。")]
        public VariableProperty gradientExponent;
        [CozyPropertyType(false, 0, 5)]
        [CozySearchable]
        [Tooltip("调整天空中太阳圆盘的大小，不改变场景照明强度。")]
        public VariableProperty sunSize;
        [Tooltip("调整太阳轨迹的水平朝向，单位为角度。")]
        [CozyPropertyType(false, 0, 360)]
        [CozySearchable]
        public VariableProperty sunDirection;
        [Tooltip("调整太阳轨迹倾角，可让正午太阳偏离头顶。")]
        [CozyPropertyType(false, -90, 90)]
        [CozySearchable]
        public VariableProperty sunPitch;
        [CozySearchable]
        [Tooltip("调整太阳圆盘的颜色。照在模型上的阳光颜色由“阳光色”控制。")]
        [CozyPropertyType(true)]
        public VariableProperty sunColor;
        [CozySearchable]
        [Tooltip("调整使用 COZY 风格化月亮材质的月亮外观颜色。")]
        [CozyPropertyType(true)]
        public VariableProperty moonColor;


        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        [Tooltip("设置太阳光晕衰减。")]
        public VariableProperty sunFalloff;
        [CozyPropertyType(true)]
        [CozySearchable]
        [Tooltip("设置太阳光晕色。")]
        public VariableProperty sunFlareColor;
        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        [Tooltip("设置月亮光晕衰减。")]
        public VariableProperty moonFalloff;
        [CozyPropertyType(true)]
        [CozySearchable]
        [Tooltip("设置月亮光晕色。")]
        public VariableProperty moonFlareColor;
        [CozyPropertyType(true)]
        [CozySearchable]
        [Tooltip("设置银河颜色 1。")]
        public VariableProperty galaxy1Color;
        [CozyPropertyType(true)]
        [CozySearchable]
        [Tooltip("设置银河颜色 2。")]
        public VariableProperty galaxy2Color;
        [CozyPropertyType(true)]
        [CozySearchable]
        [Tooltip("设置银河颜色 3。")]
        public VariableProperty galaxy3Color;
        [CozyPropertyType(true)]
        [CozySearchable]
        [Tooltip("设置地平线光柱颜色。")]
        public VariableProperty lightScatteringColor;
        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        [Tooltip("调整地平线光柱的位置或高度。")]
        public VariableProperty lightScatteringPosition;
        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        [Tooltip("调整地平线光柱的位置或高度。")]
        public VariableProperty lightScatteringHeight;
        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        [Tooltip("设置星座连线强度。")]
        public VariableProperty constellationIntensity;
        [Tooltip("启用 COZY 的彩虹显示。")]
        [CozySearchable]
        public bool useRainbow = true;
        public Texture rainbowTexture;
        [Tooltip("设置彩虹位置。")]
        [CozyPropertyType(false, 0, 100)]
        [CozySearchable]
        public VariableProperty rainbowPosition;
        [Tooltip("设置彩虹宽度。")]
        [CozySearchable]
        [CozyPropertyType(false, 0, 50)]
        public VariableProperty rainbowWidth;


        [CozyPropertyType(false, 0, 5)]
        [CozySearchable]
        [Tooltip("调整雾的整体浓度，增大后远景更快被雾覆盖。")]
        public VariableProperty fogDensityMultiplier;

        [Tooltip("设置雾色分界距离 1。")]
        [CozySearchable]
        public VariableProperty fogStart1 = new VariableProperty() { floatVal = 5};
        [Tooltip("设置雾色分界距离 2。")]
        [CozySearchable]
        public VariableProperty fogStart2  = new VariableProperty() { floatVal = 12};
        [Tooltip("设置雾色分界距离 3。")]
        [CozySearchable]
        public VariableProperty fogStart3 = new VariableProperty() { floatVal = 20};
        [Tooltip("设置雾色分界距离 4。")]
        [CozySearchable]
        public VariableProperty fogStart4 = new VariableProperty() { floatVal = 35};
        [CozyPropertyType(false, 0, 2)]
        [CozySearchable]
        public VariableProperty fogHeight;
        [CozyPropertyType(false, 0, 2)]
        [CozySearchable]
        public VariableProperty fogLightFlareIntensity;
        [CozyPropertyType(false, 0, 40)]
        [CozySearchable]
        public VariableProperty fogLightFlareFalloff;
        [CozyPropertyType(false, 0, 10)]
        [CozySearchable]
        [Tooltip("调整雾中光晕的高度。数值大时贴近地平线，小时向天空延伸。")]
        public VariableProperty fogLightFlareSquish;

        [CozyPropertyType(true)]
        [CozySearchable]
        public VariableProperty cloudMoonColor;
        [CozyPropertyType(false, 0, 50)]
        [CozySearchable]
        public VariableProperty cloudSunHighlightFalloff;
        [CozyPropertyType(false, 0, 50)]
        [CozySearchable]
        public VariableProperty cloudMoonHighlightFalloff;
        [CozyPropertyType(false, 0, 10)]
        [CozySearchable]
        public VariableProperty cloudWindSpeed;
        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        public VariableProperty clippingThreshold;
        [CozyPropertyType(false, 2, 60)]
        [CozySearchable]
        public VariableProperty cloudMainScale;
        [CozyPropertyType(false, 0.2f, 10)]
        [CozySearchable]
        public VariableProperty cloudDetailScale;
        [CozyPropertyType(false, 0, 30)]
        [CozySearchable]
        public VariableProperty cloudDetailAmount;
        [CozyPropertyType(false, 0.1f, 3)]
        [CozySearchable]
        public VariableProperty acScale;
        [CozyPropertyType(false, 0, 3)]
        [CozySearchable]
        public VariableProperty cirroMoveSpeed;
        [CozyPropertyType(false, 0, 3)]
        [CozySearchable]
        public VariableProperty cirrusMoveSpeed;
        [CozyPropertyType(false, 0, 3)]
        [CozySearchable]
        public VariableProperty chemtrailsMoveSpeed;

//TEXTURES

        [CozySearchable]
        public Texture cloudTexture;
        [CozySearchable]
        public Texture chemtrailsTexture;
        [CozySearchable]
        public Texture cirrusCloudTexture;
        [CozySearchable]
        public Texture cirrostratusCloudTexture;
        [CozySearchable]
        public Texture altocumulusCloudTexture;
        [CozySearchable]
        public Texture starMap;
        [CozySearchable]
        public Texture starDomeTexture;
        [CozySearchable]
        public Texture galaxyMap;
        [CozySearchable]
        public Texture galaxyDomeTexture;
        [CozySearchable]
        public Texture constellationDomeTexture;
        [CozySearchable]
        public Texture galaxyStarMap;
        [CozySearchable]
        public Texture galaxyVariationMap;
        [CozySearchable]
        public Texture lightScatteringMap;

//LUXURY CLOUDS

        [CozySearchable]
        public Texture partlyCloudyLuxuryClouds;
        [CozySearchable]
        public Texture mostlyCloudyLuxuryClouds;
        [CozySearchable]
        public Texture overcastLuxuryClouds;
        [CozySearchable]
        public Texture lowBorderLuxuryClouds;
        [CozySearchable]
        public Texture highBorderLuxuryClouds;
        [CozySearchable]
        public Texture lowNimbusLuxuryClouds;
        [CozySearchable]
        public Texture midNimbusLuxuryClouds;
        [CozySearchable]
        public Texture highNimbusLuxuryClouds;
        [CozySearchable]
        public Texture luxuryVariation;

//ADDITIONAL CLOUD PROPERTIES

        [CozyPropertyType(true)]
        [CozySearchable]
        public VariableProperty cloudTextureColor;
        [CozyPropertyType(false, 0, 10)]
        [CozySearchable]
        public VariableProperty cloudCohesion;
        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        public VariableProperty spherize;
        [CozyPropertyType(false, 0, 10)]
        [CozySearchable]
        public VariableProperty shadowDistance;
        [CozyPropertyType(false, 0, 4)]
        [CozySearchable]
        public VariableProperty cloudThickness;
        [CozyPropertyType(false, 0, 3)]
        [CozySearchable]
        public VariableProperty textureAmount;
        [CozySearchable]
        public Vector3 texturePanDirection;

//FLARES

#if COZY_URP || COZY_HDRP
        [System.Serializable]
        public class SRPFlare
        {
            public LensFlareDataSRP flare;
            public float intensity = 1;
            public float scale = 1;
            public AnimationCurve screenAttenuation;
            public bool useOcclusion = true;
            public float occlusionRadius = 0.5f;
            public bool allowOffscreen = true;
        }
        public SRPFlare sunFlare;
        public SRPFlare moonFlare;
#endif

//LAYERS

        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        public VariableProperty skyFogAmount;
        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        public VariableProperty cloudsFogAmount;
        [CozyPropertyType(false, 0, 1)]
        [CozySearchable]
        public VariableProperty cloudsFogLightAmount;

    }


}