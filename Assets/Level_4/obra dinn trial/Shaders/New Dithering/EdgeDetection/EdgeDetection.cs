using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public class EdgeDetection : ScriptableRendererFeature
{
    private class EdgeDetectionPass : ScriptableRenderPass
    {
        private Material material;
        private EdgeDetectionSettings currentSettings;

        private static readonly int OutlineThicknessProperty = Shader.PropertyToID("_OutlineThickness");
        private static readonly int OutlineDarkColorProperty = Shader.PropertyToID("_OutlineDarkColor");
        private static readonly int OutlineLightColorProperty = Shader.PropertyToID("_OutlineLightColor");
        private static readonly int LuminanceThresholdProperty = Shader.PropertyToID("_LuminanceThreshold");
        private static readonly int DepthThresholdProperty = Shader.PropertyToID("_DepthThreshold");
        private static readonly int NormalThresholdProperty = Shader.PropertyToID("_NormalThreshold");
        private static readonly int DepthNormalThresholdProperty = Shader.PropertyToID("_DepthNormalThreshold");
        private static readonly int DepthNormalThresholdScaleProperty = Shader.PropertyToID("_DepthNormalThresholdScale");
        private static readonly int ClipToViewProperty = Shader.PropertyToID("_ClipToView");

        public EdgeDetectionPass()
        {
            profilingSampler = new ProfilingSampler(nameof(EdgeDetectionPass));
        }

        public void Setup(ref EdgeDetectionSettings settings, ref Material edgeDetectionMaterial)
        {
            material = edgeDetectionMaterial;
            currentSettings = settings;
            renderPassEvent = settings.renderPassEvent;

            material.SetFloat(OutlineThicknessProperty, settings.outlineThickness);
            material.SetColor(OutlineDarkColorProperty, settings.outlineDarkColor);
            material.SetColor(OutlineLightColorProperty, settings.outlineLightColor);
            material.SetFloat(LuminanceThresholdProperty, settings.luminanceThreshold);
            material.SetFloat(DepthThresholdProperty, settings.depthThreshold);
            material.SetFloat(NormalThresholdProperty, settings.normalThreshold);
            material.SetFloat(DepthNormalThresholdProperty, settings.depthNormalThreshold);
            material.SetFloat(DepthNormalThresholdScaleProperty, settings.depthNormalThresholdScale);
        }

        private class PassData
        {
            public Material material;
            public Matrix4x4 clipToView;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resourceData = frameData.Get<UniversalResourceData>();
            var cameraData = frameData.Get<UniversalCameraData>();

            using var builder = renderGraph.AddRasterRenderPass<PassData>("Edge Detection", out var passData);

            // Calculate clip to view matrix for view direction (Obra Dinn technique)
            // This is used to modulate depth threshold based on surface angle
            Matrix4x4 projMatrix = GL.GetGPUProjectionMatrix(cameraData.camera.projectionMatrix, true);
            passData.clipToView = projMatrix.inverse;
            passData.material = material;

            builder.SetRenderAttachment(resourceData.activeColorTexture, 0);
            builder.UseAllGlobalTextures(true);
            builder.AllowPassCulling(false);
            builder.SetRenderFunc((PassData data, RasterGraphContext context) => 
            { 
                data.material.SetMatrix(ClipToViewProperty, data.clipToView);
                Blitter.BlitTexture(context.cmd, Vector2.one, data.material, 0); 
            });
        }
    }

    [Serializable]
    public class EdgeDetectionSettings
    {
        [Header("Render Settings")]
        public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
        
        [Header("Outline Appearance")]
        [Range(1, 15)] public int outlineThickness = 1;
        
        [Tooltip("Outline color used on light/bright areas of the scene.")]
        public Color outlineDarkColor = Color.black;
        
        [Tooltip("Outline color used on dark areas of the scene.")]
        public Color outlineLightColor = Color.white;
        
        [Tooltip("Luminance threshold for switching between dark and light outline colors.")]
        [Range(0.0f, 1.0f)] public float luminanceThreshold = 0.5f;
        
        [Header("Depth Edge Detection")]
        [Tooltip("Base threshold for depth discontinuity detection. Higher values = fewer depth edges.")]
        [Range(0.0f, 10.0f)] public float depthThreshold = 1.5f;
        
        [Header("Normal Edge Detection")]
        [Tooltip("Threshold for normal discontinuity detection. Higher values = fewer normal edges.")]
        [Range(0.0f, 1.0f)] public float normalThreshold = 0.4f;
        
        [Header("Surface Angle Compensation (Obra Dinn Style)")]
        [Tooltip("Angle threshold below which depth threshold is not modified. Prevents artifacts on flat surfaces.")]
        [Range(0.0f, 1.0f)] public float depthNormalThreshold = 0.5f;
        
        [Tooltip("Scale factor for depth threshold on angled surfaces. Higher = more forgiving on steep angles.")]
        [Range(0.0f, 10.0f)] public float depthNormalThresholdScale = 7.0f;
    }

    [SerializeField] private EdgeDetectionSettings settings;
    public EdgeDetectionSettings Settings => settings;
    
    private Material edgeDetectionMaterial;
    private EdgeDetectionPass edgeDetectionPass;

    /// <summary>
    /// Called
    /// - When the Scriptable Renderer Feature loads the first time.
    /// - When you enable or disable the Scriptable Renderer Feature.
    /// - When you change a property in the Inspector window of the Renderer Feature.
    /// </summary>
    public override void Create()
    {
        edgeDetectionPass ??= new EdgeDetectionPass();
    }

    /// <summary>
    /// Called
    /// - Every frame, once for each camera.
    /// </summary>
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        // Don't render for some views.
        if (renderingData.cameraData.cameraType == CameraType.Preview
            || renderingData.cameraData.cameraType == CameraType.Reflection
            || UniversalRenderer.IsOffscreenDepthTexture(ref renderingData.cameraData))
            return;
        
        if (edgeDetectionMaterial == null)
        {
            edgeDetectionMaterial = CoreUtils.CreateEngineMaterial(Shader.Find("Hidden/Edge Detection"));
            if (edgeDetectionMaterial == null)
            {
                Debug.LogWarning("Not all required materials could be created. Edge Detection will not render.");
                return;
            }
        }

        edgeDetectionPass.ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal | ScriptableRenderPassInput.Color);
        edgeDetectionPass.requiresIntermediateTexture = true;
        edgeDetectionPass.Setup(ref settings, ref edgeDetectionMaterial);

        renderer.EnqueuePass(edgeDetectionPass);
    }

    /// <summary>
    /// Clean up resources allocated to the Scriptable Renderer Feature such as materials.
    /// </summary>
    override protected void Dispose(bool disposing)
    {
        edgeDetectionPass = null;
        CoreUtils.Destroy(edgeDetectionMaterial);
    }
}