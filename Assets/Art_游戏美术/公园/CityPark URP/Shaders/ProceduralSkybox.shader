Shader "ALPE/ProceduralSkyboxPBR"
{
    Properties
    {
        [Header(Exposure)]
        _Exposure               ("Exposure EV",                     Range(-4, 4))        =  0.0

        [Header(Sky Colors driven by controller gradients)]
        _TopColor               ("Top Color",                       Color)               = (0.04, 0.12, 0.40, 1)
        _HorizonColor           ("Horizon Color",                   Color)               = (0.52, 0.72, 1.00, 1)
        _BottomColor            ("Bottom Color",                    Color)               = (0.08, 0.06, 0.05, 1)

        [Header(Horizon Blend Shape)]
        _HorizonOffset          ("Horizon Offset",                  Range(-1, 1))        =  0.0
        _SkyPower               ("Sky Blend Power",                 Range(0.1, 8))       =  2.5
        _GroundPower            ("Ground Blend Power",              Range(0.1, 8))       =  1.5

        [Header(Rayleigh Scattering blue sky)]
        _RayleighColor          ("Rayleigh Color",                  Color)               = (0.30, 0.55, 1.00, 1)
        _RayleighStrength       ("Rayleigh Strength",               Range(0, 4))         =  1.0

        [Header(Mie Scattering sun haze)]
        _MieColor               ("Mie Haze Color",                  Color)               = (1.00, 0.78, 0.50, 1)
        _MieStrength            ("Mie Strength",                    Range(0, 8))         =  1.5
        _MieG                   ("Mie Anisotropy g 0wide 1tight",   Range(0, 0.9999))    =  0.76
        _MieHorizonFalloff      ("Mie Horizon Falloff",             Range(0.1, 8))       =  2.0

        [Header(Atmosphere Haze Band)]
        _AtmoColor              ("Atmosphere Color",                Color)               = (1.0, 0.30, 0.04, 1)
        _AtmoHeight             ("Atmosphere Height",               Range(0, 1))         =  0.12
        _AtmoPower              ("Atmosphere Falloff Power",        Range(0.5, 16))      =  4.0
        _AtmoIntensity          ("Atmosphere Intensity",            Range(0, 8))         =  1.0

        [Header(Sun Disc)]
        _SunColor               ("Sun Color",                       Color)               = (1, 0.97, 0.85, 1)
        _SunIntensity           ("Sun Intensity",                   Range(0, 64))        =  16.0
        _SunSize                ("Sun Disc Size",                   Range(0.0001, 0.08)) =  0.004
        _SunEdgeSoftness        ("Sun Edge Softness",               Range(0.0001, 0.02)) =  0.0015
        _SunLimbDarkening       ("Sun Limb Darkening",              Range(0, 4))         =  0.6

        [Header(Sun Glow Halo)]
        _SunGlowColor           ("Sun Glow Color",                  Color)               = (1, 0.55, 0.12, 1)
        _SunGlowSize            ("Sun Glow Size",                   Range(0, 1))         =  0.25
        _SunGlowIntensity       ("Sun Glow Intensity",              Range(0, 8))         =  0.6

        [Header(Night Blend set by controller)]
        _NightAmount            ("Night Amount",                    Range(0, 1))         =  0.0

        [Header(Star Sky HDRI)]
        _StarCubemap            ("Star Sky Cubemap",                Cube)                = "" {}
        _StarExposure           ("Star Exposure EV",                Range(-4, 4))        =  0.0
        _StarBrightness         ("Star Brightness",                 Range(0, 4))         =  1.0
        _StarHorizonFade        ("Star Horizon Fade",               Range(0.1, 8))       =  3.0

        [Header(Moon Disc set by controller)]
        _MoonTexture            ("Moon Texture",                    2D)                  = "white" {}
        _MoonColor              ("Moon Tint",                       Color)               = (0.85, 0.90, 1.00, 1)
        _MoonIntensity          ("Moon Intensity",                  Range(0, 8))         =  1.5
        _MoonSize               ("Moon Disc Size",                  Range(0.001, 0.15))  =  0.018

        [Header(Moon Corona Glow)]
        _MoonCoronaColor        ("Moon Corona Color",               Color)               = (0.55, 0.65, 0.90, 1)
        _MoonCoronaSize         ("Moon Corona Size",                Range(0, 0.5))       =  0.08
        _MoonCoronaIntensity    ("Moon Corona Intensity",           Range(0, 4))         =  0.4

        [Header(Moon Direction and Axes set by controller)]
        _MoonDirection          ("Moon Direction world",            Vector)              = (0.4, 0.7, 0.3, 0)
        _MoonRight              ("Moon Right world",                Vector)              = (1, 0, 0, 0)
        _MoonUp                 ("Moon Up world",                   Vector)              = (0, 1, 0, 0)

        [Header(Fog Integration)]
        _FogStrength            ("Fog Strength",                    Range(0, 1))         =  1.0
        _FogHeightFalloff       ("Fog Scale Height",                Range(0.001, 30))    =  0.08

        [Header(Sun Direction set by controller)]
        _SunDirection           ("Sun Direction world",             Vector)              = (0, 1, 0, 0)
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex   Vert
            #pragma fragment Frag
            #pragma target   3.5
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half   _Exposure;
                half4  _TopColor;
                half4  _HorizonColor;
                half4  _BottomColor;
                half   _HorizonOffset;
                half   _SkyPower;
                half   _GroundPower;
                half4  _RayleighColor;
                half   _RayleighStrength;
                half4  _MieColor;
                half   _MieStrength;
                half   _MieG;
                half   _MieHorizonFalloff;
                half4  _AtmoColor;
                half   _AtmoHeight;
                half   _AtmoPower;
                half   _AtmoIntensity;
                half4  _SunColor;
                half   _SunIntensity;
                half   _SunSize;
                half   _SunEdgeSoftness;
                half   _SunLimbDarkening;
                half4  _SunGlowColor;
                half   _SunGlowSize;
                half   _SunGlowIntensity;
                half   _NightAmount;
                half   _StarExposure;
                half   _StarBrightness;
                half   _StarHorizonFade;
                half4  _MoonColor;
                half   _MoonIntensity;
                half   _MoonSize;
                half4  _MoonCoronaColor;
                half   _MoonCoronaSize;
                half   _MoonCoronaIntensity;
                float4 _MoonDirection;
                float4 _MoonRight;
                float4 _MoonUp;
                half   _FogStrength;
                half   _FogHeightFalloff;
                float4 _SunDirection;
            CBUFFER_END

            TEXTURECUBE(_StarCubemap);
            SAMPLER(sampler_StarCubemap);
            TEXTURE2D(_MoonTexture);
            SAMPLER(sampler_MoonTexture);

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDir    : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.viewDir    = normalize(IN.positionOS.xyz);
                return OUT;
            }

            half MiePhase(half cosTheta, half g)
            {
                half g2    = g * g;
                half denom = max(1.0 + g2 - 2.0 * g * cosTheta, 0.0001);
                half phase = (3.0 * (1.0 - g2)) / (2.0 * (2.0 + g2));
                return max(phase * (1.0 + cosTheta * cosTheta) / pow(denom, 1.5), 0.0);
            }

            half RayleighPhase(half cosTheta)
            {
                return 0.75 * (1.0 + cosTheta * cosTheta);
            }

            half3 StarSky(float3 dir, half nightAmt)
            {
                half3 stars      = SAMPLE_TEXTURECUBE_LOD(_StarCubemap, sampler_StarCubemap, dir, 0).rgb;
                stars           *= pow(2.0, _StarExposure);
                half horizonFade = pow(saturate(dir.y + 0.05), _StarHorizonFade);
                return stars * (horizonFade * _StarBrightness * nightAmt);
            }

            // ------------------------------------------------------------------
            // Moon disc — axes supplied by C# controller from pivot transform.
            // No cross products or singularities in the shader at all.
            // ------------------------------------------------------------------
            half3 MoonDisc(float3 dir, float3 moonDir, out half moonMask)
            {
                float cosMoon  = dot(dir, moonDir);
                float moonEdge = 1.0 - _MoonSize;

                moonMask = cosMoon >= moonEdge ? 1.0 : 0.0;

                if (cosMoon < moonEdge)
                    return 0;

                float3 right  = normalize(_MoonRight.xyz);
                float3 moonUp = normalize(_MoonUp.xyz);

                float3 dirPerp    = dir - moonDir * cosMoon;
                float  discRadius = sqrt(max(1.0 - moonEdge * moonEdge, 0.0001));

                float2 moonUV = float2(dot(dirPerp, right), dot(dirPerp, moonUp)) / discRadius;
                float2 texUV  = moonUV * 0.5 + 0.5;

                half4 moonTex = SAMPLE_TEXTURE2D(_MoonTexture, sampler_MoonTexture, texUV);
                return moonTex.rgb * _MoonColor.rgb * _MoonIntensity * moonTex.a;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                float3 dir     = normalize(IN.viewDir);
                float3 sunDir  = normalize(_SunDirection.xyz);
                float3 moonDir = normalize(_MoonDirection.xyz);

                float cosTheta = dot(dir, sunDir);
                float y        = dir.y - _HorizonOffset;

                // ---- Base sky gradient ----
                half3 skyColor;
                if (y >= 0.0)
                {
                    half blend = pow(saturate(y), _SkyPower);
                    skyColor   = lerp(_HorizonColor.rgb, _TopColor.rgb, blend);
                }
                else
                {
                    half blend = pow(saturate(-y), _GroundPower);
                    skyColor   = lerp(_HorizonColor.rgb, _BottomColor.rgb, blend);
                }

                half dayAmount = 1.0 - _NightAmount;

                // ---- Rayleigh ----
                half horizonFactor = saturate(1.0 - abs(dir.y));
                half rayleighAmt   = RayleighPhase((half)cosTheta)
                                     * pow(horizonFactor, 1.5)
                                     * _RayleighStrength * dayAmount;
                skyColor += _RayleighColor.rgb * rayleighAmt;

                // ---- Mie ----
                half miePhase   = MiePhase((half)cosTheta, _MieG);
                half mieHorizon = pow(saturate(1.0 - abs(y) / max(_AtmoHeight * 4.0, 0.001)),
                                      _MieHorizonFalloff);
                skyColor += _MieColor.rgb * (miePhase * mieHorizon * _MieStrength * dayAmount);

                // ---- Atmosphere haze ----
                half atmoT    = saturate(1.0 - abs(y) / max(_AtmoHeight, 0.0001));
                half atmoMask = pow(atmoT, _AtmoPower);
                skyColor     += _AtmoColor.rgb * (atmoMask * _AtmoIntensity * dayAmount);

                // ---- Sun glow ----
                half glowT = saturate((cosTheta - (1.0 - _SunGlowSize)) / max(_SunGlowSize, 0.0001));
                skyColor  += _SunGlowColor.rgb * (pow(glowT, 2.0) * _SunGlowIntensity * dayAmount);

                // ---- Sun disc ----
                half sunEdge  = 1.0 - _SunSize;
                half sunBlend = smoothstep(sunEdge - _SunEdgeSoftness, sunEdge, (half)cosTheta);
                half mu       = saturate(((half)cosTheta - sunEdge) / max(_SunSize, 0.0001));
                half limb     = 1.0 - _SunLimbDarkening * (1.0 - sqrt(mu));
                skyColor     += _SunColor.rgb * (_SunIntensity * sunBlend * limb * dayAmount);

                // ---- Night ----
                half  moonMask;
                half3 moonColor = MoonDisc(dir, moonDir, moonMask);

                skyColor += StarSky(dir, _NightAmount) * (1.0 - moonMask);

                float cosMoon = dot(dir, moonDir);
                half  coronaT = saturate((cosMoon - (1.0 - _MoonCoronaSize)) / max(_MoonCoronaSize, 0.0001));
                skyColor     += _MoonCoronaColor.rgb * (pow(coronaT, 2.0) * _MoonCoronaIntensity * _NightAmount);
                skyColor     += moonColor * _NightAmount;

                skyColor *= pow(2.0, _Exposure);

                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                {
                    float sinElev      = max(dir.y - _HorizonOffset, 0.0001);
                    float opticalDepth = (unity_FogParams.y * _FogHeightFalloff) / sinElev;
                    half  transmit     = exp(-opticalDepth);
                    half  fogBlend     = (1.0 - transmit) * _FogStrength;
                    if (dir.y - _HorizonOffset < 0.0) fogBlend = _FogStrength;
                    skyColor = lerp(skyColor, unity_FogColor.rgb, saturate(fogBlend));
                }
                #endif

                return half4(skyColor, 1.0);
            }
            ENDHLSL
        }
    }
}