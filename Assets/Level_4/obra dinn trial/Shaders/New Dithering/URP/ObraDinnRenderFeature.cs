using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

/// <summary>
/// URP Render Feature for the Obra Dinn dithering effect.
/// Add this to your URP Renderer Asset.
/// </summary>
public class ObraDinnRenderFeature : ScriptableRendererFeature
{
    [System.Serializable]
    public class ObraDinnSettings
    {
        public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
        
        [Header("Materials")]
        public Material ditherMaterial;
        public Material thresholdMaterial;
        
        [Header("Resolution")]
        [Tooltip("Width of the intermediate render texture")]
        public int intermediateWidth = 1640;
        [Tooltip("Height of the intermediate render texture")]
        public int intermediateHeight = 940;
        [Tooltip("Width of the final output render texture")]
        public int finalWidth = 820;
        [Tooltip("Height of the final output render texture")]
        public int finalHeight = 470;
    }

    public ObraDinnSettings settings = new ObraDinnSettings();
    private ObraDinnRenderPass renderPass;

    public override void Create()
    {
        renderPass = new ObraDinnRenderPass(settings);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (settings.ditherMaterial == null || settings.thresholdMaterial == null)
        {
            Debug.LogWarning("ObraDinn Render Feature: Missing materials. Please assign Dither and Threshold materials.");
            return;
        }

        // Only apply to game cameras
        if (renderingData.cameraData.cameraType == CameraType.Game)
        {
            renderer.EnqueuePass(renderPass);
        }
    }

    protected override void Dispose(bool disposing)
    {
        renderPass?.Dispose();
    }

    class ObraDinnRenderPass : ScriptableRenderPass, IDisposable
    {
        private ObraDinnSettings settings;
        private Material ditherMaterial;
        private Material thresholdMaterial;

        // Property IDs for shader parameters
        private static readonly int BlitTextureTexelSizeId = Shader.PropertyToID("_BlitTexture_TexelSize");
        private static readonly int BLPropertyId = Shader.PropertyToID("_BL");
        private static readonly int TLPropertyId = Shader.PropertyToID("_TL");
        private static readonly int TRPropertyId = Shader.PropertyToID("_TR");
        private static readonly int BRPropertyId = Shader.PropertyToID("_BR");

        public ObraDinnRenderPass(ObraDinnSettings settings)
        {
            this.settings = settings;
            this.ditherMaterial = settings.ditherMaterial;
            this.thresholdMaterial = settings.thresholdMaterial;
            renderPassEvent = settings.renderPassEvent;
        }

        public void Dispose()
        {
            // Cleanup if needed
        }

        // Render Graph path for Unity 6+
        private class PassData
        {
            public TextureHandle sourceTexture;
            public TextureHandle destinationTexture;
            public Material material;
            public Vector4 bl, tl, tr, br;
            public Vector4 texelSize;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();

            // Calculate frustum corners for dither shader
            Camera cam = cameraData.camera;
            Vector3[] corners = new Vector3[4];
            cam.CalculateFrustumCorners(new Rect(0, 0, 1, 1), cam.farClipPlane, Camera.MonoOrStereoscopicEye.Mono, corners);

            for (int i = 0; i < 4; i++)
            {
                corners[i] = cam.transform.TransformVector(corners[i]);
                corners[i].Normalize();
            }

            // Get the camera's color texture descriptor for proper sizing
            RenderTextureDescriptor cameraDesc = cameraData.cameraTargetDescriptor;
            cameraDesc.depthBufferBits = 0;
            cameraDesc.msaaSamples = 1;
            
            // Create intermediate texture descriptor
            RenderTextureDescriptor intermediateDesc = new RenderTextureDescriptor(
                settings.intermediateWidth, 
                settings.intermediateHeight, 
                RenderTextureFormat.ARGB32, 
                0
            );
            intermediateDesc.msaaSamples = 1;

            // Create final texture descriptor
            RenderTextureDescriptor finalDesc = new RenderTextureDescriptor(
                settings.finalWidth, 
                settings.finalHeight, 
                RenderTextureFormat.ARGB32, 
                0
            );
            finalDesc.msaaSamples = 1;

            // Create texture handles
            TextureHandle sourceCopy = UniversalRenderer.CreateRenderGraphTexture(
                renderGraph, cameraDesc, "ObraDinn_SourceCopy", false, FilterMode.Bilinear);
            
            TextureHandle intermediateTexture = UniversalRenderer.CreateRenderGraphTexture(
                renderGraph, intermediateDesc, "ObraDinn_Intermediate", false, FilterMode.Bilinear);
            
            TextureHandle finalTexture = UniversalRenderer.CreateRenderGraphTexture(
                renderGraph, finalDesc, "ObraDinn_Final", false, FilterMode.Bilinear);

            // Pass 0: Copy source to temporary (to avoid read/write conflicts)
            using (var builder = renderGraph.AddRasterRenderPass<PassData>("ObraDinn Copy Source", out var passData))
            {
                passData.sourceTexture = resourceData.activeColorTexture;

                builder.UseTexture(passData.sourceTexture, AccessFlags.Read);
                builder.SetRenderAttachment(sourceCopy, 0, AccessFlags.Write);

                builder.SetRenderFunc((PassData data, RasterGraphContext context) =>
                {
                    Blitter.BlitTexture(context.cmd, data.sourceTexture, new Vector4(1, 1, 0, 0), 0, false);
                });
            }

            // Pass 1: Apply dither effect
            using (var builder = renderGraph.AddRasterRenderPass<PassData>("ObraDinn Dither Pass", out var passData))
            {
                passData.sourceTexture = sourceCopy;
                passData.material = ditherMaterial;
                passData.bl = corners[0];
                passData.tl = corners[1];
                passData.tr = corners[2];
                passData.br = corners[3];
                passData.texelSize = new Vector4(
                    1.0f / cameraDesc.width, 
                    1.0f / cameraDesc.height, 
                    cameraDesc.width, 
                    cameraDesc.height
                );

                builder.UseTexture(sourceCopy, AccessFlags.Read);
                builder.SetRenderAttachment(intermediateTexture, 0, AccessFlags.Write);

                builder.SetRenderFunc((PassData data, RasterGraphContext context) =>
                {
                    data.material.SetVector(BlitTextureTexelSizeId, data.texelSize);
                    data.material.SetVector(BLPropertyId, data.bl);
                    data.material.SetVector(TLPropertyId, data.tl);
                    data.material.SetVector(TRPropertyId, data.tr);
                    data.material.SetVector(BRPropertyId, data.br);
                    
                    Blitter.BlitTexture(context.cmd, data.sourceTexture, new Vector4(1, 1, 0, 0), data.material, 0);
                });
            }

            // Pass 2: Apply threshold effect
            using (var builder = renderGraph.AddRasterRenderPass<PassData>("ObraDinn Threshold Pass", out var passData))
            {
                passData.sourceTexture = intermediateTexture;
                passData.material = thresholdMaterial;

                builder.UseTexture(intermediateTexture, AccessFlags.Read);
                builder.SetRenderAttachment(finalTexture, 0, AccessFlags.Write);

                builder.SetRenderFunc((PassData data, RasterGraphContext context) =>
                {
                    Blitter.BlitTexture(context.cmd, data.sourceTexture, new Vector4(1, 1, 0, 0), data.material, 0);
                });
            }

            // Pass 3: Blit final result to screen
            using (var builder = renderGraph.AddRasterRenderPass<PassData>("ObraDinn Final Blit", out var passData))
            {
                passData.sourceTexture = finalTexture;

                builder.UseTexture(finalTexture, AccessFlags.Read);
                builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);

                builder.SetRenderFunc((PassData data, RasterGraphContext context) =>
                {
                    Blitter.BlitTexture(context.cmd, data.sourceTexture, new Vector4(1, 1, 0, 0), 0, false);
                });
            }
        }
    }
}
