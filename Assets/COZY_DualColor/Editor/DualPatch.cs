using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;

namespace Gafa.CozyDualColor.Editor
{
    // Pure source transforms. Regenerate against the project's own matched URP source.
    internal static class DualPatch
    {
        internal const string Package = "com.unity.render-pipelines.universal";
        internal const string GrassId = "bce3e723df534916bb49a52717a4cabe";
        internal const string GrassShader = "Shaders/GafaCzDuoGrass.shader";
        internal const string Marker = "GAFA_COZY_DUAL_V2";
        internal const string CurrentMarker = "GAFA_COZY_DUAL_V6";
        internal sealed class Target
        {
            internal readonly string role, name, id, sha;
            internal Target(string role, string name, string id, string sha)
            { this.role = role; this.name = name; this.id = id; this.sha = sha; }
        }
        internal static readonly Target[] Targets = {
            new Target("lighting", "ShaderLibrary/Lighting.hlsl", "762f0a4829f44584ba01e2f0661150d9", "1132ec024298a9e3ebf527f9e48dcb2ee037be250acb89b881b8ec00320896b7"),
            new Target("gi", "ShaderLibrary/GlobalIllumination.hlsl", "1be91b057dbe43239a838d9e45a42a32", "1f920be6e525dbb41cdbb588aaaee258aecb30660c71bec3458e0abccbb57092"),
            new Target("unlit", "Shaders/Unlit.shader", "650dd9526735d5b46b79224bc6e94025", "312b79fa9d471ac4440ff0b13ab66e7a32a24072276c9125cc0b6dd39cdd5cf6"),
            new Target("forward", "Shaders/UnlitForwardPass.hlsl", "574332cc54d34b3b96cd214f5febe833", "7878748a3648d19f0e615ae57f2fda5900c58631d99eeaef715028d08078d905"),
            new Target("grass", "Grass01.mat", "aefa95861160afc4f880c75a933f79d0", "2282bb522cb78b36761d037ef9e3ef6af4362b72db44640081c1e1f60d8ed985"),
            new Target("gafa", "GafaIllustratedToon.hlsl", "d250858bba9339944a5770dc5f90670a", "77c33666d80a93016cd8260861e7f6cbbd817c0cbff536c74f5033ee2c761929"),
            new Target("card", "STSCardFoliage.shader", "0a63b1e01ae96104081c2642f627c5fa", "1b495ffb86d344912b436e92c87d3e7df787db2f175486c76dac4c7aac7124ee"),
            new Target("bgs", "BGSCommon.hlsl", "cfb9b2e5603c549fb4753d2c2beedf58", "88ff8e6dec91ce45cfa13659ffcc143fba4e4d6e567e95792f816fbcac4f3b62"),
            new Target("cluster", "STSClusterLeaves.shader", "be9dbd286be2dbf42a7960db81e6ba22", "704b053cc4d71f379cf2442d26bfe6010ad3175cda037b41a2ffa29195f3b5e4"),
            new Target("leaf", "BK_VegetationLeaves.shader", "43c46d1c169b528ea042d3365a541564", "819fa84545e4173d7e0e96bb7ce47820e97e5b1d1dd3baacba9833e4ac5a868b"),
            new Target("imp", "BK_Impostor.shader", "036403ed07a8e3f46a1d1815461e168d", "f49339beb1768f2ff9834b2d163a82ab445e75b4130a59a3a6687e24748fc485"),
            new Target("poly", "PT_Vegetation_Foliage_Shader.shader", "77e1a76a38ecd5a46a270afb12894dd5", "ff0a967615a672251877a73d46829ae48a307d998e090df3b661e2b217ddf8f9"),
            new Target("pw", "PW_URP_MainLight.hlsl", "8c6243362739943db8d779be461f858a", "446953f52a7df137b92341d5f67ada6607984ef79bfae67b50888bea50084a83"),
        };
        internal static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        internal static string Digest(byte[] data)
        {
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        static bool Bom(byte[] b) => b.Length >= 3 && b[0] == 239 && b[1] == 187 && b[2] == 191;
        internal static string Decode(byte[] b)
        {
            int start = Bom(b) ? 3 : 0;
            return Utf8.GetString(b, start, b.Length-start).Replace("\r\n", "\n");
        }
        internal static byte[] EncodeLike(byte[] original, string text)
        {
            if (Utf8.GetString(original).Contains("\r\n"))
                text = text.Replace("\n", "\r\n");
            return Utf8.GetBytes((Bom(original) ? "\uFEFF" : "") + text);
        }
        internal static bool Matches(byte[] source, Target spec)
            => Digest(Utf8.GetBytes(Decode(source))) == spec.sha;

        static string Sub(string text, string anchor, string replacement, int expected = 1)
        {
            int hits = 0;
            for (int i = 0; (i = text.IndexOf(anchor, i, StringComparison.Ordinal)) >= 0; i += anchor.Length)
                hits++;
            if (hits != expected) throw new InvalidDataException("源码结构与检查包不同，已中止。定位内容为 " + anchor);
            return text.Replace(anchor, replacement);
        }
        const string GrassOriginal = "  m_Shader: {fileID: 4800000, guid: 650dd9526735d5b46b79224bc6e94025, type: 3}";
        const string GrassAdapted = "  m_Shader: {fileID: 4800000, guid: " + GrassId + ", type: 3}";

        // Grass01 is a serialized material asset; editing its color/map values must
        // never prevent a reversible shader-reference change. Validate its format
        // and exact shader reference, and keep every other byte intact.
        internal static byte[] SwapGrass(byte[] data, bool install, bool allowAlreadyRestored = false)
        {
            string raw = Utf8.GetString(data);
            string normalized = Decode(data);
            if (!normalized.StartsWith("%YAML ", StringComparison.Ordinal) ||
                System.Text.RegularExpressions.Regex.Matches(normalized, @"(?m)^--- !u!21 &").Count != 1 ||
                System.Text.RegularExpressions.Regex.Matches(normalized, @"(?m)^  m_Shader:").Count != 1)
                throw new InvalidDataException("Grass01 材质不是受支持的文本材质，未改动。");
            string from = install ? GrassOriginal : GrassAdapted;
            string to = install ? GrassAdapted : GrassOriginal;
            if (allowAlreadyRestored && !install && normalized.Contains("\n"+to+"\n"))
                return data;
            if (!normalized.Contains("\n"+from+"\n"))
                throw new InvalidDataException("Grass01 使用了其他 Shader 或引用格式不同，未改动。");
            // Use the raw decoded text (not normalized line endings) for writing.
            // Original BOM and all non-shader material properties stay byte-exact.
            string result = System.Text.RegularExpressions.Regex.Replace(raw,
                "(?m)^"+System.Text.RegularExpressions.Regex.Escape(from)+"(?=\\r?$)", to);
            if (result == raw) throw new InvalidDataException("Grass01 Shader 引用不匹配，未改动。");
            return Utf8.GetBytes(result);
        }

        static string Guard(string code) => "\n#if defined(" + CurrentMarker + ")\n" + code + "\n#endif\n";

        // Keep Unity's overloads untouched. Only the Forward PBR call receives the local variant.
        static string LocalGI(string gi)
        {
            int first = gi.IndexOf("half3 GlobalIllumination(BRDFData brdfData, BRDFData brdfDataClearCoat", StringComparison.Ordinal);
            if (first < 0) throw new InvalidDataException("找不到 URP 的全局光照函数。");
            int end = gi.IndexOf("\n}", first, StringComparison.Ordinal);
            if (end < 0) throw new InvalidDataException("全局光照函数不完整。");
            string fn = gi.Substring(first, end + 2 - first);
            fn = Sub(fn, "half3 GlobalIllumination(", "half3 CzDuoGI(");
            fn = Sub(fn, "half3 indirectDiffuse = bakedGI;",
                         "half3 indirectDiffuse = bakedGI;");
            fn = Sub(fn, "half3 color = EnvironmentBRDF(",
                         "indirectSpecular = CzDuoReflect(indirectSpecular);\n    half3 color = EnvironmentBRDF(");
            return Sub(fn, "half3 coatColor = EnvironmentBRDFClearCoat(",
                         "coatIndirectSpecular = CzDuoReflect(coatIndirectSpecular);\n    half3 coatColor = EnvironmentBRDFClearCoat(");
        }
        internal static string Lighting(string src, string gi, string header)
        {
            if (Digest(Utf8.GetBytes(header)) != "7b660ea7b835b0c3abbe5cb16011b03f9ed02ad2a7914a912350138dd6ef47d3")
                throw new InvalidDataException("配套光照代码与此版本不符，请重新解压完整工具。");
            const string start = "half4 UniversalFragmentPBR(InputData inputData, SurfaceData surfaceData)";
            src = Sub(src, start, header + "\n" + LocalGI(gi) + "\n\n" + start);
            // Run the original mixed-light subtraction first. Never modify additional lights.
            const string pbr = "MixRealtimeAndBakedGI(mainLight, inputData.normalWS, inputData.bakedGI);";
            const string simple = "MixRealtimeAndBakedGI(mainLight, inputData.normalWS, inputData.bakedGI, aoFactor);";
            foreach(var hook in new[]{"lightingData.mainLightColor = LightingPhysicallyBased(", "lightingData.mainLightColor += CalculateBlinnPhong("})
                src=Sub(src,hook,"lightingData.giColor += CzGlow5(inputData.positionWS,inputData.normalWS,mainLight);\n        "+hook);
            const string adjust = "\n    inputData.bakedGI = CzShade6(inputData.bakedGI,mainLight,dot(inputData.normalWS,mainLight.direction));\n    mainLight.color = CzDuoDirect(mainLight.color);";
            src = Sub(src, pbr, pbr + adjust);
            src = Sub(src, "lightingData.giColor = GlobalIllumination(", "lightingData.giColor = CzDuoGI(");
            return Sub(src, simple, simple + adjust);
        }
        internal static string Asset(string role, string src)
        {
            const string foliage = "    ambient = CzShade6(ambient,light,dot(n,light.direction))+CzGlow5(i.world,n,light);\n    light.color = CzDuoDirect(light.color);";
            switch (role)
            {
                case "gafa":
                    const string fres = "float fres = pow(";
                    return Sub(src, fres, Guard(
                        "    Lc = CzDuoDirect(Lc);\n" +
                        "    amb = CzShade6(amb,light,dot(N,light.direction))+CzGlow5(positionWS,N,light);") + "    " + fres);
                case "card": case "bgs":
                    const string formula = "return half4(MixFog(c.rgb*(ambient+light.color*";
                    return Sub(src, formula, Guard(foliage) + "    " + formula);
                case "cluster":
                    const string emission = "surface.emission=c.rgb*mainLight.color*through";
                    return Sub(src, emission, Guard("    mainLight = CzDuoTransmitted(mainLight, n);") + "    " + emission);
                case "leaf": case "imp": case "poly":
                    const string old = "SUM_LIGHT_TRANSLUCENCY( GetMainLight( inputData.shadowCoord ) );";
                    // Preserve the additional light macros and the original alpha/wind/normal logic.
                    // Main translucency uses two independently colored incident-light terms.
                    return Sub(src, old, "\n#if defined(" + CurrentMarker + ")\n" +
                        @"                    {
                        Light czKey = GetMainLight(inputData.shadowCoord);
                        if (_GafaCzDuoV2.x == 0.0 && _GafaCzDuoV2.y == 0.0)
                        {
                            SUM_LIGHT_TRANSLUCENCY( czKey );
                        }
                        else
                        {
                            float3 czDir = CzDuoDirect(czKey.color);
                            float3 czAmbient = CzDuoAmbient(inputData.bakedGI);
                            float czAtt = czKey.distanceAttenuation * lerp(1.0, czKey.shadowAttenuation, shadow);
                            half3 czLightDir = czKey.direction + inputData.normalWS * normal;
                            half czVDotL = pow(saturate(dot(inputData.viewDirectionWS, -czLightDir)), scattering);
                            half3 czTrans = czAtt * (czDir * (czVDotL * direct) +
                                czKey.color * czAmbient * ambient) * Translucency;
                            color.rgb += BaseColor * czTrans * strength;
                        }
                    }
#else
                    " + old + "\n#endif");
                case "pw":
                    const string get = "Light mainLight = GetMainLight(shadowCoord);";
                    // The optional Gaia subgraph supplies no surface normal, only shadow visibility.
                    return Sub(src, get, get + Guard(
                        "    mainLight.color = CzDuoDirect(mainLight.color);"));
                case "grass":
                    return Utf8.GetString(SwapGrass(Utf8.GetBytes(src),true));
                default: throw new InvalidDataException("未识别的适配项 " + role);
            }
        }
        // Copy only the standard Unlit shader, keeping all properties, fog, clipping and non-forward passes.
        // No edits to the URP Unlit shader, particle shaders or the global Unlit pass.
        internal static string BuildGrass(string shader, string forward)
        {
            shader = Sub(shader, "Shader \"Universal Render Pipeline/Unlit\"", "Shader \"GAFA/COZY/Grass01 Dual Color\"");
            // Use existing vertex/normal fields and initialization for all variants of this copy.
            forward = Sub(forward, "#if defined(DEBUG_DISPLAY)", "#if 1 // Grass01 needs normals and world positions", 4);
            const string fragment = "half4 finalColor = UniversalFragmentUnlit(inputData, color, alpha);";
            forward = Sub(forward, fragment, fragment + @"
#if defined(GAFA_COZY_DUAL_V2) && !defined(DEBUG_DISPLAY)
    if (_GafaCzDuoV2.z > 0.5)
    {
        float3 czN = SafeNormalize(input.normalWS);
        float4 czSc = TransformWorldToShadowCoord(input.positionWS);
        Light czSun = GetMainLight(czSc, input.positionWS, half4(1,1,1,1));
        // The source card uses Cull Off. Keep the two sides of each blade readable.
        float czFacing = abs(dot(czN, czSun.direction));
        float3 czSky = CzShade6(SampleSH(czN),czSun,czFacing)+CzGlow5(input.positionWS,czN,czSun);
        float3 czDir = CzDuoDirect(czSun.color);
        finalColor.rgb *= (czSky + czDir * (czFacing * czSun.distanceAttenuation * czSun.shadowAttenuation));
    }
#endif");
            const string entry = "#pragma vertex UnlitPassVertex\n            #pragma fragment UnlitPassFragment";
            int first = shader.IndexOf(entry, StringComparison.Ordinal);
            if (first < 0) throw new InvalidDataException("找不到标准 Unlit 前向通道。");
            shader = shader.Insert(first + entry.Length, @"
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP");
            return Sub(shader, "#include \"Packages/" + Package + "/Shaders/UnlitForwardPass.hlsl\"", "\n" + forward);
        }
    }
}
