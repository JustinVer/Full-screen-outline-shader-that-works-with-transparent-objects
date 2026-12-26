using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The render feature for outlining objects. Requires materials for the different render layers as well as a OutlineIDManager for managing the outline color lookup texture.
/// </summary>
public class FullscreenOutlineURPRenderFeature : ScriptableRendererFeature
{
    [SerializeField] FullscreenOutlineURPRenderFeatureSettings settings;
    FullscreenOutlineURPRenderFeaturePass m_scriptablePass;

    public override void Create()
    {
        m_scriptablePass = new FullscreenOutlineURPRenderFeaturePass(settings);

        //Run before post processing
        m_scriptablePass.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;

        //Request the camera depth texture
        m_scriptablePass.ConfigureInput(ScriptableRenderPassInput.Depth);

        //Ensure an intermediate texture is available for the composite pass
        m_scriptablePass.requiresIntermediateTexture = true;
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if(renderingData.cameraData.cameraType != UnityEngine.CameraType.Game || renderingData.cameraData.renderType != CameraRenderType.Base)
        {
            return;
        }

        renderer.EnqueuePass(m_scriptablePass);
    }

    [Serializable]
    public class FullscreenOutlineURPRenderFeatureSettings
    {
        [Tooltip("The layers that outlined objects can be on")] public LayerMask outlinedLayers;
        [Tooltip("The full screen material for actually drawing the outlines")] public Material outlineMaterial;

        [Header("The materials for each render mask")]
        public Material maskMaterialTransparent;
        public Material maskMaterialTransparentPeel;
        public Material maskMaterialTransparentPeel2;
        public Material maskMaterialOpaque;
    }

    class FullscreenOutlineURPRenderFeaturePass : ScriptableRenderPass
    {
        readonly FullscreenOutlineURPRenderFeatureSettings settings;

        static readonly List<ShaderTagId> shaderTags = new List<ShaderTagId>()
        {
            new ShaderTagId("UniversalForward"),
            new ShaderTagId("UniversalForwardOnly"),
            new ShaderTagId("SRPDefaultUnlit"),
            new ShaderTagId("UniversalGBuffer"),
            new ShaderTagId("Universal"),
            new ShaderTagId("Universal2D"),
            new ShaderTagId("DepthOnly")
        };

        //Material property IDs, they must match the properties in your shaders.
        static readonly int PreviousPeelMask0ID = Shader.PropertyToID("_PreviousPeelMask0");
        static readonly int PreviousPeelMask1ID = Shader.PropertyToID("_PreviousPeelMask1");
        static readonly int OpaquePeelID = Shader.PropertyToID("_OpaquePeel");
        static readonly int TransparentPeel0ID = Shader.PropertyToID("_TransparentPeel0");
        static readonly int TransparentPeel1ID = Shader.PropertyToID("_TransparentPeel1");
        static readonly int TransparentPeel2ID = Shader.PropertyToID("_TransparentPeel2");
        static readonly int OutlineTexelSizeID = Shader.PropertyToID("_OutlineTexelSize");
        static readonly int OutlineColorLUTID = Shader.PropertyToID("_OutlineColorLUT");
        static readonly int OutlineColorLUTSizeID = Shader.PropertyToID("_OutlineColorLUTSize");

        public FullscreenOutlineURPRenderFeaturePass(FullscreenOutlineURPRenderFeatureSettings settings)
        {
            this.settings = settings;
        }

        private class DrawPassData
        {
            public RendererListHandle rendererList;
        }

        private class CompositePassData
        {
            public TextureHandle sourceColor;
            public TextureHandle source;
            public Material material;
        }

        //Draw the original camera colour, then apply the outline material
        static void ExecuteCompositePass(CompositePassData data, RasterGraphContext context)
        {
            Blitter.BlitTexture(context.cmd, data.sourceColor, new Vector4(1, 1, 0, 0), 0, false);
            Blitter.BlitTexture(context.cmd, data.source, new Vector4(1, 1, 0, 0), data.material, 0);
        }

        static void ExecuteDrawPass(DrawPassData data, RasterGraphContext context)
        {
            context.cmd.DrawRendererList(data.rendererList);
        }

        //Creates an RG32 maskTexture, r is used for the objects ID for lookup in the ColorLUT and g is used for the depth of the object
        private TextureHandle CreateMaskTexture(RenderGraph renderGraph, TextureHandle reference, string name)
        {
            TextureDesc desc = renderGraph.GetTextureDesc(reference);

            desc.name = name;
            desc.format = UnityEngine.Experimental.Rendering.GraphicsFormat.R32G32_SFloat;
            desc.depthBufferBits = DepthBits.None;
            desc.msaaSamples = MSAASamples.None;
            desc.clearBuffer = true;
            desc.clearColor = Color.clear;

            return renderGraph.CreateTexture(desc);
        }

        //Create a depth buffer, used so each transparent peel can have its own depth buffer.
        private TextureHandle CreatePeelDepthTexture(RenderGraph renderGraph, TextureHandle reference, string name)
        {
            TextureDesc desc = renderGraph.GetTextureDesc(reference);

            desc.name=name;
            desc.depthBufferBits = DepthBits.Depth32;
            desc.msaaSamples = MSAASamples.None;
            desc.clearBuffer = true;
            desc.clearColor = Color.black;

            return renderGraph.CreateTexture(desc);
        }

        //Creates a renderer list using the supplied override material
        RendererListHandle CreateRendererList(RenderGraph renderGraph, UniversalRenderingData renderingData, UniversalCameraData cameraData, 
            UniversalLightData lightData, Material overrideMaterial, RenderQueueRange queueRange, SortingCriteria sortingCriteria)
        {
            DrawingSettings drawSettings = RenderingUtils.CreateDrawingSettings(shaderTags, renderingData, cameraData, lightData, sortingCriteria);
            drawSettings.overrideMaterial = overrideMaterial;
            drawSettings.overrideMaterialPassIndex = 0;

            FilteringSettings filteringSettings = new FilteringSettings(queueRange, settings.outlinedLayers);

            RendererListParams parameters = new RendererListParams(renderingData.cullResults, drawSettings, filteringSettings);

            return renderGraph.CreateRendererList(parameters);
        }

        //Adds a renderer list draw pass to RenderGraph
        private void AddDrawPass(RenderGraph renderGraph, string name, RendererListHandle rendererList, TextureHandle colorTexture, TextureHandle depthTexture, 
            bool readOnlyDepth, TextureHandle cameraDepthTexture, int globalTextureID = -1, bool readPreviousPeel0 = false, bool readPreviousPeel1 = false)
        {
            using(var builder = renderGraph.AddRasterRenderPass<DrawPassData>(name, out var passData))
            {
                passData.rendererList = rendererList;
                builder.UseRendererList(rendererList);

                //The override shaders may sample the camera depth texture
                if (cameraDepthTexture.IsValid())
                {
                    builder.UseTexture(cameraDepthTexture, AccessFlags.Read);
                }

                //The second transparent peel samples the first peel
                if (readPreviousPeel0)
                {
                    builder.UseGlobalTexture(PreviousPeelMask0ID, AccessFlags.Read);
                }
                if (readPreviousPeel1)
                {
                    builder.UseGlobalTexture(PreviousPeelMask1ID, AccessFlags.Read);
                }

                builder.SetRenderAttachment(colorTexture, 0, AccessFlags.Write);
                builder.SetRenderAttachmentDepth(depthTexture, readOnlyDepth ? AccessFlags.Read : AccessFlags.Write);

                //Expose this pass's output as a global texture
                if(globalTextureID >= 0)
                {
                    builder.SetGlobalTextureAfterPass(colorTexture, globalTextureID);

                    //The first transparent peel is also used by peel 2
                    if(globalTextureID == TransparentPeel0ID)
                    {
                        builder.SetGlobalTextureAfterPass(colorTexture, PreviousPeelMask0ID);
                    }
                    if (globalTextureID == TransparentPeel1ID)
                    {
                        builder.SetGlobalTextureAfterPass(colorTexture, PreviousPeelMask1ID);
                    }
                }

                builder.SetRenderFunc<DrawPassData>(ExecuteDrawPass);
            }
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();

            //Opaque mask render
            TextureHandle opaqueMask = CreateMaskTexture(renderGraph, resourceData.activeDepthTexture, "Opaque Outline Mask");
            RendererListHandle opaqueList = CreateRendererList(renderGraph, renderingData, cameraData, lightData, settings.maskMaterialOpaque, RenderQueueRange.opaque, cameraData.defaultOpaqueSortFlags);
            AddDrawPass(renderGraph, "Draw Opaque Outline Mask", opaqueList, opaqueMask, resourceData.activeDepthTexture, true, resourceData.cameraDepthTexture, OpaquePeelID);

            //First transparent layer
            TextureHandle transparentMask0 = CreateMaskTexture(renderGraph, resourceData.activeDepthTexture, "Transparent Outline Layer 0");
            TextureHandle transparentDepth0 = CreatePeelDepthTexture(renderGraph, resourceData.activeDepthTexture, "Transparent Peel Depth 0");
            RendererListHandle transparentList0 = CreateRendererList(renderGraph, renderingData, cameraData, lightData, settings.maskMaterialTransparent, RenderQueueRange.transparent, SortingCriteria.CommonOpaque);
            AddDrawPass(renderGraph, "Draw Transparent Layer 0", transparentList0, transparentMask0, transparentDepth0, false, resourceData.cameraDepthTexture, TransparentPeel0ID);

            //Second transparentLayer
            TextureHandle transparentMask1 = CreateMaskTexture(renderGraph, resourceData.activeDepthTexture, "Transparent Outline Layer 1");
            TextureHandle transparentDepth1 = CreatePeelDepthTexture(renderGraph, resourceData.activeDepthTexture, "Transparent Peel Depth 1");
            RendererListHandle transparentList1 = CreateRendererList(renderGraph, renderingData, cameraData, lightData, settings.maskMaterialTransparentPeel, RenderQueueRange.transparent, SortingCriteria.CommonOpaque);
            AddDrawPass(renderGraph, "Draw Transparent Layer 1", transparentList1, transparentMask1, transparentDepth1, false, resourceData.cameraDepthTexture, TransparentPeel1ID, true);

            //Third transparentLayer
            TextureHandle transparentMask2 = CreateMaskTexture(renderGraph, resourceData.activeDepthTexture, "Transparent Outline Layer 2");
            TextureHandle transparentDepth2 = CreatePeelDepthTexture(renderGraph, resourceData.activeDepthTexture, "Transparent Peel Depth 2");
            RendererListHandle transparentList2 = CreateRendererList(renderGraph, renderingData, cameraData, lightData, settings.maskMaterialTransparentPeel2, RenderQueueRange.transparent, SortingCriteria.CommonOpaque);
            AddDrawPass(renderGraph, "Draw Transparent Layer 2", transparentList2, transparentMask2, transparentDepth2, false, resourceData.cameraDepthTexture, TransparentPeel2ID, true, true);


            //Do the full screen outline pass
            TextureDesc cameraDesc = renderGraph.GetTextureDesc(resourceData.activeDepthTexture);

            //Assign all required parameters of the outline material
            settings.outlineMaterial.SetVector(OutlineTexelSizeID, new Vector4(1f/cameraDesc.width, 1f/cameraDesc.height, 0f, 0f));
            settings.outlineMaterial.SetTexture(OutlineColorLUTID, OutlineIDManager.Instance.ColorLookup);
            settings.outlineMaterial.SetFloat(OutlineColorLUTSizeID, OutlineIDManager.Instance.LUTSize);

            TextureDesc outputDesc = renderGraph.GetTextureDesc(resourceData.activeColorTexture);
            outputDesc.name = "Outline composite";
            outputDesc.clearBuffer = false;

            TextureHandle outputTexture = renderGraph.CreateTexture(outputDesc);

            using(var builder = renderGraph.AddRasterRenderPass<CompositePassData>("Outline Composite", out var passData))
            {
                passData.sourceColor = resourceData.activeColorTexture;
                passData.material = settings.outlineMaterial;
                passData.source = opaqueMask;

                builder.UseTexture(opaqueMask, AccessFlags.Read);
                builder.UseTexture(resourceData.activeColorTexture, AccessFlags.Read);
                builder.UseGlobalTexture(OpaquePeelID, AccessFlags.Read);
                builder.UseGlobalTexture(TransparentPeel0ID, AccessFlags.Read);
                builder.UseGlobalTexture(TransparentPeel1ID, AccessFlags.Read);
                builder.UseGlobalTexture(TransparentPeel2ID, AccessFlags.Read);
                builder.SetRenderAttachment(outputTexture, 0, AccessFlags.Write);
                builder.SetRenderFunc<CompositePassData>(ExecuteCompositePass);
            }

            resourceData.cameraColor = outputTexture;
        }
    }
}