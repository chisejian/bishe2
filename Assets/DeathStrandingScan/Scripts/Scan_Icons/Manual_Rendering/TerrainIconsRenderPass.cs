using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace GameDevBuddies
{
    public class TerrainIconsRenderPass : ScriptableRenderPass
    {
        private class RenderPassData
        {
            public string PassName;
            public RenderTexture OutputColorTexture;
            public RenderTexture OutputDepthTexture;
            public RTHandle OutputColorRTHandle;
            public RTHandle OutputDepthRTHandle;
            public bool ShouldClearOutputTexture;

            public LayerMask SupportedLayersMask;
            public List<ShaderTagId> SupportedShaderTagIds;
            public FilteringSettings FilteringSettings;

            public Material OverrideMaterial;
            public int OverrideMaterialPassIndex;
        }

        private class UnsafePassData
        {
            public RendererListHandle RendererList;
            public RTHandle ColorTarget;
            public RTHandle DepthTarget;
            public bool ShouldClear;
        }

        // Share RTHandles per RenderTexture across multiple TerrainIconsRendererFeature instances.
        private static readonly Dictionary<RenderTexture, RTHandle> s_SharedHandles = new Dictionary<RenderTexture, RTHandle>();

        private readonly string _cameraTagId = string.Empty;
        private readonly List<RenderPassData> _renderPassesData = new List<RenderPassData>();

        public TerrainIconsRenderPass(string cameraTagId, List<TerrainIconsRenderPassSettings> renderPassesSettings)
        {
            _cameraTagId = cameraTagId;

            if (renderPassesSettings == null)
            {
                return;
            }

            foreach (TerrainIconsRenderPassSettings renderPassSettings in renderPassesSettings)
            {
                if (renderPassSettings == null || renderPassSettings.OutputColorTexture == null)
                {
                    continue;
                }

                RTHandle outputColorRTHandle = GetOrCreateSharedRTHandle(renderPassSettings.OutputColorTexture);
                RTHandle outputDepthRTHandle = GetOrCreateSharedRTHandle(renderPassSettings.OutputDepthTexture);

                List<ShaderTagId> supportedShaderTagIds = new List<ShaderTagId>();
                if (renderPassSettings.SupportedShaderPassNames != null)
                {
                    foreach (string supportedShaderPassName in renderPassSettings.SupportedShaderPassNames)
                    {
                        if (!string.IsNullOrEmpty(supportedShaderPassName))
                        {
                            supportedShaderTagIds.Add(new ShaderTagId(supportedShaderPassName));
                        }
                    }
                }

                FilteringSettings filteringSettings = new FilteringSettings(RenderQueueRange.all, renderPassSettings.SupportedLayersMask);

                RenderPassData renderPassData = new RenderPassData
                {
                    PassName = string.IsNullOrEmpty(renderPassSettings.ProfilingPassName) ? "Terrain Icons Pass" : renderPassSettings.ProfilingPassName,
                    OutputColorTexture = renderPassSettings.OutputColorTexture,
                    OutputDepthTexture = renderPassSettings.OutputDepthTexture,
                    OutputColorRTHandle = outputColorRTHandle,
                    OutputDepthRTHandle = outputDepthRTHandle,
                    ShouldClearOutputTexture = renderPassSettings.ShouldClearOutputTexture,
                    SupportedLayersMask = renderPassSettings.SupportedLayersMask,
                    SupportedShaderTagIds = supportedShaderTagIds,
                    FilteringSettings = filteringSettings,
                    OverrideMaterial = renderPassSettings.OverrideMaterial,
                    OverrideMaterialPassIndex = renderPassSettings.OverrideMaterialPassIndex
                };

                _renderPassesData.Add(renderPassData);
            }
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            if (cameraData.camera == null || !cameraData.camera.CompareTag(_cameraTagId))
            {
                return;
            }

            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();

            foreach (RenderPassData renderPassData in _renderPassesData)
            {
                if (renderPassData.OutputColorTexture == null ||
                    renderPassData.SupportedShaderTagIds == null ||
                    renderPassData.SupportedShaderTagIds.Count == 0)
                {
                    continue;
                }

                if (renderPassData.OutputColorRTHandle == null || renderPassData.OutputColorRTHandle.rt == null)
                {
                    renderPassData.OutputColorRTHandle = GetOrCreateSharedRTHandle(renderPassData.OutputColorTexture);
                }

                if (renderPassData.OutputDepthTexture != null &&
                    (renderPassData.OutputDepthRTHandle == null || renderPassData.OutputDepthRTHandle.rt == null))
                {
                    renderPassData.OutputDepthRTHandle = GetOrCreateSharedRTHandle(renderPassData.OutputDepthTexture);
                }

                using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<UnsafePassData>(renderPassData.PassName, out UnsafePassData passData))
                {
                    DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(
                        renderPassData.SupportedShaderTagIds,
                        renderingData,
                        cameraData,
                        lightData,
                        SortingCriteria.CommonOpaque);

                    if (renderPassData.OverrideMaterial != null)
                    {
                        drawingSettings.overrideMaterial = renderPassData.OverrideMaterial;
                        drawingSettings.overrideMaterialPassIndex = renderPassData.OverrideMaterialPassIndex;
                    }

                    RendererListParams rendererListParams = new RendererListParams(
                        renderingData.cullResults,
                        drawingSettings,
                        renderPassData.FilteringSettings);

                    passData.RendererList = renderGraph.CreateRendererList(rendererListParams);
                    passData.ColorTarget = renderPassData.OutputColorRTHandle;
                    passData.DepthTarget = renderPassData.OutputDepthRTHandle;
                    passData.ShouldClear = renderPassData.ShouldClearOutputTexture;

                    builder.UseRendererList(passData.RendererList);
                    builder.AllowPassCulling(false);

                    builder.SetRenderFunc((UnsafePassData data, UnsafeGraphContext ctx) =>
                    {
                        CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(ctx.cmd);
                        bool hasDepth = data.DepthTarget != null && data.DepthTarget.rt != null;
                        if (hasDepth)
                        {
                            CoreUtils.SetRenderTarget(cmd, data.ColorTarget, data.DepthTarget);
                        }
                        else
                        {
                            CoreUtils.SetRenderTarget(cmd, data.ColorTarget);
                        }

                        if (data.ShouldClear)
                        {
                            cmd.ClearRenderTarget(hasDepth, true, Color.clear);
                        }

                        cmd.DrawRendererList(data.RendererList);
                    });
                }
            }
        }

        private static RTHandle GetOrCreateSharedRTHandle(RenderTexture renderTexture)
        {
            if (renderTexture == null)
            {
                return null;
            }

            if (s_SharedHandles.TryGetValue(renderTexture, out RTHandle existingHandle) && existingHandle != null && existingHandle.rt != null)
            {
                return existingHandle;
            }

            if (!renderTexture.IsCreated())
            {
                renderTexture.Create();
            }

            RTHandle outputRTHandle = RTHandles.Alloc(renderTexture);
            s_SharedHandles[renderTexture] = outputRTHandle;
            return outputRTHandle;
        }

        public void Dispose()
        {
            _renderPassesData.Clear();
        }
    }
}
