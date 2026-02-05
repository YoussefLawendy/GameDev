Shader "Hidden/Edge Detection"
{
    Properties
    {
        _OutlineThickness ("Outline Thickness", Float) = 1
        _OutlineColor ("Outline Color", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType"="Opaque"
        }

        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass 
        {
            Name "EDGE DETECTION OUTLINE"
            
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            float _OutlineThickness;
            float4 _OutlineDarkColor;   // Used on light areas
            float4 _OutlineLightColor;  // Used on dark areas
            float _LuminanceThreshold;  // Threshold for dark/light switch
            
            // Obra Dinn-style threshold parameters
            float _DepthThreshold;
            float _NormalThreshold;
            float _DepthNormalThreshold;
            float _DepthNormalThresholdScale;
            
            // Clip to view matrix for view direction calculation
            float4x4 _ClipToView;

            #pragma vertex Vert
            #pragma fragment frag

            // Helper function to sample scene luminance
            float SampleSceneLuminance(float2 uv)
            {
                float3 color = SampleSceneColor(uv);
                return dot(color, float3(0.299, 0.587, 0.114));
            }

            // Edge detection kernel using Roberts Cross algorithm
            float RobertsCross(float3 samples[4])
            {
                const float3 difference_1 = samples[1] - samples[2];
                const float3 difference_2 = samples[0] - samples[3];
                return sqrt(dot(difference_1, difference_1) + dot(difference_2, difference_2));
            }

            float RobertsCross(float samples[4])
            {
                const float difference_1 = samples[1] - samples[2];
                const float difference_2 = samples[0] - samples[3];
                return sqrt(difference_1 * difference_1 + difference_2 * difference_2);
            }

            half4 frag(Varyings IN) : SV_TARGET
            {
                float2 uv = IN.texcoord;
                float2 texel_size = float2(1.0 / _ScreenParams.x, 1.0 / _ScreenParams.y);
                
                // Calculate view direction in view space for threshold modulation
                // This helps eliminate artifacts on angled surfaces (Obra Dinn technique)
                float4 clipPos = float4(uv * 2.0 - 1.0, 0.0, 1.0);
                float3 viewSpaceDir = normalize(mul(_ClipToView, clipPos).xyz);
                
                // Generate 4 diagonally placed samples with proper pixel-perfect scaling
                const float halfScaleFloor = floor(_OutlineThickness * 0.5);
                const float halfScaleCeil = ceil(_OutlineThickness * 0.5);

                float2 uvs[4];
                uvs[0] = uv + texel_size * float2(-halfScaleFloor, halfScaleCeil);   // top left
                uvs[1] = uv + texel_size * float2(halfScaleCeil, halfScaleCeil);     // top right
                uvs[2] = uv + texel_size * float2(-halfScaleFloor, -halfScaleFloor); // bottom left
                uvs[3] = uv + texel_size * float2(halfScaleCeil, -halfScaleFloor);   // bottom right
                
                float depth_samples[4];
                float3 normal_samples[4];
                
                for (int i = 0; i < 4; i++) 
                {
                    depth_samples[i] = SampleSceneDepth(uvs[i]);
                    // Sample normals in 0-1 range for Roberts Cross
                    normal_samples[i] = SampleSceneNormals(uvs[i]) * 0.5 + 0.5;
                }
                
                // ----- DEPTH EDGE DETECTION (with view-direction threshold modulation) -----
                float edge_depth = RobertsCross(depth_samples);
                
                // Get the view-space normal for threshold modulation
                // Transform from 0-1 range back to -1 to 1 range
                float3 viewNormal = normal_samples[0] * 2.0 - 1.0;
                
                // Calculate N dot V - as angle increases, we need larger threshold
                // to avoid false edges on steep surfaces
                float NdotV = 1.0 - dot(viewNormal, -viewSpaceDir);
                
                // Rescale NdotV based on cutoff threshold
                // Surfaces mostly facing camera won't have threshold modified
                float normalThreshold01 = saturate((NdotV - _DepthNormalThreshold) / (1.0 - _DepthNormalThreshold));
                
                // Scale threshold from 1 to _DepthNormalThresholdScale based on surface angle
                float normalThresholdModifier = normalThreshold01 * _DepthNormalThresholdScale + 1.0;
                
                // Modulate depth threshold by surface depth (non-linear depth compensation)
                // and by surface angle (eliminates artifacts on steep surfaces)
                float depthThreshold = _DepthThreshold * depth_samples[0] * normalThresholdModifier;
                edge_depth = edge_depth > depthThreshold ? 1.0 : 0.0;
                
                // ----- NORMAL EDGE DETECTION -----
                float edge_normal = RobertsCross(normal_samples);
                edge_normal = edge_normal > _NormalThreshold ? 1.0 : 0.0;
                
                // Combine edges using max for maximum edge coverage
                float edge = max(edge_depth, edge_normal);
                
                // Sample scene luminance to determine outline color
                // Dark areas get light outlines, light areas get dark outlines (Obra Dinn style)
                float luminance = SampleSceneLuminance(uv);
                
                // Choose outline color based on luminance
                // If luminance > threshold, use dark outline; otherwise use light outline
                float4 outlineColor = lerp(_OutlineLightColor, _OutlineDarkColor, step(_LuminanceThreshold, luminance));
                
                // Apply outline color with edge as alpha for blending
                return float4(outlineColor.rgb, outlineColor.a * edge);
            }
            ENDHLSL
        }
    }
}