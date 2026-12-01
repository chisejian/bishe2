#if UNITY_EDITOR
using UnityEngine;

namespace Gaia
{
    internal class NoiseBlitShaderGenerator : NoiseShaderGenerator<NoiseBlitShaderGenerator>
    {
        private static ShaderGeneratorDescriptor m_desc = new ShaderGeneratorDescriptor()
        {
            name = "NoiseBlit",
            shaderCategory = "Hidden/Gaia/TerrainTools/Noise/NoiseBlit",
            outputDir = "Assets/ThirdParty_第三方资源/Functional_功能插件/ProceduralWorlds_程序世界/Gaia/Shaders/Unity/Terrain Tools/Generated/",
            templatePath = "Assets/ThirdParty_第三方资源/Functional_功能插件/ProceduralWorlds_程序世界/Gaia/Shaders/Unity/Terrain Tools/NoiseLib/Templates/Blit.noisehlsltemplate"
        };

        public override ShaderGeneratorDescriptor GetDescription() => m_desc;
    }
}
#endif