using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace GameDevBuddies
{
    /// <summary>
    /// Render pass that first renders normals & depth of special objects into a transient RenderGraph texture,
    /// then applies an outline overlay over the camera color texture for these special objects.
    /// </summary>
    public class SpecialObjectsOutlineRenderPass : ScriptableRenderPass
    {
        private static readonly int s_BlitTextureId = Shader.PropertyToID("_BlitTexture");
        private static readonly int s_BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
        private static readonly int s_SpecialObjectsNormalsId = Shader.PropertyToID("_SpecialObjectsNormals");
        private static readonly int s_OutlineVisibilityId = Shader.PropertyToID("_OutlineVisibility");

        private readonly List<ShaderTagId> _supportedShaderTagIds = new List<ShaderTagId>();
        private readonly FilteringSettings _filteringSettings;
        private readonly Material _normalsRenderMaterial;
        private readonly int _normalsRenderMaterialPassIndex;
        private readonly Material _outlineRenderMaterial;
        private readonly int _outlineRenderMaterialPassIndex;
        private readonly string _cameraTagId = string.Empty;

        private class NormalsPassData
        {
            public RendererListHandle RendererList;
        }

        private class OutlinePassData
        {
            public Material OutlineMaterial;
            public int PassIndex;
            public TextureHandle SourceColor;
            public TextureHandle NormalsTexture;
            public readonly MaterialPropertyBlock PropertyBlock = new MaterialPropertyBlock();
        }

        public SpecialObjectsOutlineRenderPass(string cameraTagId, SpecialObjectsOutlineNormalsPassSettings renderPassSettings)
        {
            _cameraTagId = cameraTagId;

            if (renderPassSettings == null)
            {
                _filteringSettings = new FilteringSettings(RenderQueueRange.all, 0);
                return;
            }

            if (renderPassSettings.SupportedShaderPassNames != null)
            {
                foreach (string supportedShaderPassName in renderPassSettings.SupportedShaderPassNames)
                {
                    if (!string.IsNullOrEmpty(supportedShaderPassName))
                    {
                        _supportedShaderTagIds.Add(new ShaderTagId(supportedShaderPassName));
                    }
                }
            }

            _filteringSettings = new FilteringSettings(RenderQueueRange.all, renderPassSettings.SupportedLayersMask);
            _normalsRenderMaterial = renderPassSettings.NormalsRenderMaterial;
            _normalsRenderMaterialPassIndex = renderPassSettings.NormalsRenderMaterialPassIndex;
            _outlineRenderMaterial = renderPassSettings.OutlineRenderMaterial;
            _outlineRenderMaterialPassIndex = renderPassSettings.OutlineRenderMaterialPassIndex;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (_normalsRenderMaterial == null || _outlineRenderMaterial == null || _supportedShaderTagIds.Count == 0)
            {
                return;
            }

            // Skip work entirely when outline visibility is 0 (scan inactive).
            if (_outlineRenderMaterial.HasProperty(s_OutlineVisibilityId) &&
                _outlineRenderMaterial.GetFloat(s_OutlineVisibilityId) <= 0.0001f)
            {
                return;
            }

            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            if (cameraData.camera == null || !cameraData.camera.CompareTag(_cameraTagId))
            {
                return;
            }

            UniversalResourceData resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer)
            {
                return;
            }

            TextureHandle colorTarget = resources.activeColorTexture;
            TextureHandle depthAttachment = resources.activeDepthTexture;
            if (!colorTarget.IsValid() || !depthAttachment.IsValid())
            {
                return;
            }

            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();

            RenderTextureDescriptor camDesc = cameraData.cameraTargetDescriptor;
            TextureDesc normalsDesc = new TextureDesc(camDesc.width, camDesc.height)
            {
                name = "_SpecialObjectsNormals",
                colorFormat = GraphicsFormat.R16G16B16A16_SFloat,
                msaaSamples = (MSAASamples)Mathf.Max(1, camDesc.msaaSamples),
                filterMode = FilterMode.Bilinear,
                clearBuffer = true,
                clearColor = Color.clear
            };
            TextureHandle normalsTex = renderGraph.CreateTexture(normalsDesc);

            // Pass 1: Render normals + eye depth of special objects into transient texture.
            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass<NormalsPassData>("Special Objects Outline Normals", out NormalsPassData passData))
            {
                DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(
                    _supportedShaderTagIds,
                    renderingData,
                    cameraData,
                    lightData,
                    SortingCriteria.CommonOpaque);

                drawingSettings.overrideMaterial = _normalsRenderMaterial;
                drawingSettings.overrideMaterialPassIndex = _normalsRenderMaterialPassIndex;

                RendererListParams listParams = new RendererListParams(renderingData.cullResults, drawingSettings, _filteringSettings);
                passData.RendererList = renderGraph.CreateRendererList(listParams);

                builder.UseRendererList(passData.RendererList);
                builder.SetRenderAttachment(normalsTex, 0, AccessFlags.Write);
                builder.SetRenderAttachmentDepth(depthAttachment, AccessFlags.Read);
                builder.SetRenderFunc((NormalsPassData d, RasterGraphContext ctx) =>
                {
                    ctx.cmd.DrawRendererList(d.RendererList);
                });
            }

            // Pass 2: Composite outline over camera color and swap active cameraColor.
            TextureDesc outDesc = renderGraph.GetTextureDesc(colorTarget);
            outDesc.name = "_SpecialObjectsOutlineColor";
            outDesc.clearBuffer = false;
            outDesc.msaaSamples = MSAASamples.None;
            TextureHandle outputColor = renderGraph.CreateTexture(outDesc);

            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass<OutlinePassData>("Special Object Outlines", out OutlinePassData passData))
            {
                passData.OutlineMaterial = _outlineRenderMaterial;
                passData.PassIndex = _outlineRenderMaterialPassIndex;
                passData.SourceColor = colorTarget;
                passData.NormalsTexture = normalsTex;

                builder.UseTexture(colorTarget, AccessFlags.Read);
                builder.UseTexture(normalsTex, AccessFlags.Read);
                builder.SetRenderAttachment(outputColor, 0, AccessFlags.Write);

                builder.SetRenderFunc((OutlinePassData d, RasterGraphContext ctx) =>
                {
                    MaterialPropertyBlock mpb = d.PropertyBlock;
                    mpb.Clear();
                    mpb.SetTexture(s_BlitTextureId, (RTHandle)d.SourceColor);
                    mpb.SetVector(s_BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
                    mpb.SetTexture(s_SpecialObjectsNormalsId, (RTHandle)d.NormalsTexture);
                    ctx.cmd.DrawProcedural(Matrix4x4.identity, d.OutlineMaterial, d.PassIndex, MeshTopology.Triangles, 3, 1, mpb);
                });
            }

            resources.cameraColor = outputColor;
        }

        public void Dispose()
        {
        }
    }
}
