Shader "GameDevBuddies/Special_Objects_Outline_Shader"
{
    Properties
    {
        [HDR] _OutlineColor ("Outline Color", Color) = (0,0,0,0)
        _OutlineThickness ("Outline Thickness", Range(0.0, 20.0)) = 2.0
        _OutlineVisibility ("Outline Visibility", Range(0.0, 1.0)) = 1.0
        _SobelEffectMultiplier ("Sobel Multiplier", Range(1.0, 10.0)) = 2.0
        _SobelEffectBias ("Sobel Bias", Range(1.0, 10.0)) = 4.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }

        Pass
        {
            Name "Special_Objects_Outline"

            Cull Off
            ZTest Always
            ZWrite Off

            HLSLPROGRAM

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            #pragma vertex Vert
            #pragma fragment OutlineFragmentFunction

            TEXTURE2D_X_FLOAT(_SpecialObjectsNormals);
            SAMPLER(sampler_SpecialObjectsNormals);

            float4 _OutlineColor;
            float _OutlineThickness;
            float _OutlineVisibility;
            float _SobelEffectMultiplier;
            float _SobelEffectBias;

            float4 SampleNormalsTexture(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_SpecialObjectsNormals, sampler_SpecialObjectsNormals, UnityStereoTransformScreenSpaceTex(uv));
            }

            float4 SobelSampleNormalsAndDepth(float2 uv, float2 pixelOffset)
            {
                float2 horizontalOffset = float2(pixelOffset.x, 0);
                float2 verticalOffset = float2(0, pixelOffset.y);

                float4 center = SampleNormalsTexture(uv);
                float4 left   = SampleNormalsTexture(uv - horizontalOffset);
                float4 right  = SampleNormalsTexture(uv + horizontalOffset);
                float4 up     = SampleNormalsTexture(uv + verticalOffset);
                float4 down   = SampleNormalsTexture(uv - verticalOffset);

                return (center - left) + (center - right) + (center - up) + (center - down);
            }

            float4 OutlineFragmentFunction(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = UnityStereoTransformScreenSpaceTex(input.texcoord);
                float3 cameraColor = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).xyz;

                float2 pixelOffset = float2(1.0 / _ScreenParams.x, 1.0 / _ScreenParams.y) * _OutlineThickness;
                float4 sobelDepthAndNormals = SobelSampleNormalsAndDepth(input.texcoord, pixelOffset);
                float sobelEffect = sobelDepthAndNormals.x + sobelDepthAndNormals.y + sobelDepthAndNormals.z + sobelDepthAndNormals.w;
                sobelEffect = pow(saturate(sobelEffect) * _SobelEffectMultiplier, _SobelEffectBias);

                float3 outlineColor = lerp(cameraColor, _OutlineColor.xyz, saturate(sobelEffect) * _OutlineVisibility);
                return float4(outlineColor, 1.0);
            }

            ENDHLSL
        }
    }
}
