using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace Gafa.CozyDualColor.Editor
{
    internal static class FlatKitBridge
    {
        const string Root="Assets/Characters_角色/Robot_机器人/BellyRobot/FlatKit/Shaders/StylizedSurface/";
        const string Target=Root+"LibraryUrp/Lighting_DR.hlsl";
        const string Before="e40d74b8d9ddf1db950cffdb2250fd35b568f16f1e51098700fede1c986404e5",After="4c6847de00961a3c10bf04288c355f3c66e9940f3801c425e27e6d2d7a3cab1c";
        const string Backup="CozyDual_Backups/FlatKit_V10/Lighting_DR.hlsl.original";
        static string Read(string path)=>File.ReadAllText(path).Replace("\r\n","\n");
        static string Hash(string text)
        {
            using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","").ToLowerInvariant();
        }
        static string Patch(string text)
        {
            text=text.Replace("    StylizeLight(mainLight);","#if defined(GAFA_COZY_DUAL_V7) && defined(FLATKIT_LIGHT_PASS_DR_INCLUDED) && defined(SHADER_STAGE_FRAGMENT)\n    Light czOriginal10 = mainLight;\n    bool czSync10 = _GafaCzDuoV2.w > 0.5;\n    #if defined(_LIGHT_LAYERS) && VERSION_GREATER_EQUAL(12, 0)\n    czSync10 = czSync10 && IsMatchingLightLayer(mainLight.layerMask, meshRenderingLayers);\n    #endif\n#endif\n    StylizeLight(mainLight);\n#if defined(GAFA_COZY_DUAL_V7) && defined(FLATKIT_LIGHT_PASS_DR_INCLUDED) && defined(SHADER_STAGE_FRAGMENT)\n    if (czSync10) mainLight = czOriginal10;\n#endif");
            text=text.Replace("    BRDFData brdfData;","#if defined(GAFA_COZY_DUAL_V7) && defined(FLATKIT_LIGHT_PASS_DR_INCLUDED) && defined(SHADER_STAGE_FRAGMENT)\n    if (czSync10)\n    {\n        inputData.bakedGI = CzShade7(inputData.bakedGI,mainLight,dot(inputData.normalWS,mainLight.direction));\n        mainLight.color = CzDuoDirect(mainLight.color);\n    }\n#endif\n    BRDFData brdfData;");
            text=text.Replace("    color += LightingPhysicallyBased_DSTRM(mainLight, inputData);","#if defined(GAFA_COZY_DUAL_V7) && defined(FLATKIT_LIGHT_PASS_DR_INCLUDED) && defined(SHADER_STAGE_FRAGMENT)\n    {\n        if (czSync10)\n        {\n            color += CzGlow5(inputData.positionWS,inputData.normalWS,mainLight);\n            // Apply URP visibility once, bypassing only the main-light custom shadow multiplier.\n            mainLight.distanceAttenuation *= mainLight.shadowAttenuation;\n            mainLight.shadowAttenuation = 1.0;\n        }\n        color += LightingPhysicallyBased_DSTRM(mainLight, inputData);\n    }\n#else\n    color += LightingPhysicallyBased_DSTRM(mainLight, inputData);\n#endif");
            return text;
        }
        internal static bool CanRestore=>File.Exists(Backup);
        internal static void Run(bool restore)
        {
                if(!File.Exists(Target))throw new IOException("找不到 "+Target);
                string text=Read(Target);
                string state=Hash(text);
                if(state==(restore?Before:After))
                {

                    return;
                }
                if(state!=(restore?After:Before))throw new IOException("源文件有其他修改，已停止以保护现有内容。");
                byte[] previous=File.ReadAllBytes(Target);
                byte[] next;
                if(restore)
                {
                    if(!File.Exists(Backup)||Hash(Read(Backup))!=Before)throw new IOException("缺少匹配的原始备份。");
                    next=File.ReadAllBytes(Backup);
                }
                else
                {
                    if(!Read("Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl").Contains("#define GAFA_COZY_DUAL_V7 1"))
                        throw new IOException("请先安装 COZY 受光与阴影适配。");
                    if(!Read(Root+"StylizedSurface.shader").Contains("LibraryUrp/LitForwardPass_DR.hlsl") ||
                        !Read(Root+"LibraryUrp/LitForwardPass_DR.hlsl").Contains("#define FLATKIT_LIGHT_PASS_DR_INCLUDED"))
                        throw new IOException("FlatKit 前向渲染文件不匹配。");
                    string result=Patch(text);
                    if(Hash(result)!=After)throw new IOException("补丁校验失败。");
                    Directory.CreateDirectory(Path.GetDirectoryName(Backup));
                    if(!File.Exists(Backup))File.WriteAllBytes(Backup,previous);
                    if(Hash(Read(Backup))!=Before)throw new IOException("原始备份校验失败。");
                    next=Encoding.UTF8.GetBytes(result);
                }
                try
                {
                    File.WriteAllBytes(Target,next);
                    if(Hash(Read(Target))!=(restore?Before:After))throw new IOException("写入校验失败。");
                    Import();
                    Shader shader=AssetDatabase.LoadAssetAtPath<Shader>(Root+"StylizedSurface.shader");
                    if(!restore && (!shader || ShaderUtil.ShaderHasError(shader)))
                        throw new IOException("检测到 FlatKit 着色器错误，已退回安装前版本。");
                }
                catch
                {
                    File.WriteAllBytes(Target,previous);
                    Import();
                    throw;
                }
        }
        static void Import()
        {
            AssetDatabase.ImportAsset(Target,ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(Root+"StylizedSurface.shader",ImportAssetOptions.ForceUpdate);
            SceneView.RepaintAll();
        }
    }
}
