// Obra Dinn Dust/Particle Shader for URP
// Uses Queue = Transparent as described in Lucas Pope's devlog
// This ensures dust particles render after everything else
// Dust is inverted in dark areas for visibility
Shader "Custom/ObraDinnDust_URP"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Particle Texture", 2D) = "white" {}
        
        [Header(Dust Settings)]
        _Intensity ("Dust Intensity", Range(0, 2)) = 1.0
        _FadeDistance ("Fade Distance", Float) = 50.0
        
        [Header(Dithering)]
        [KeywordEnum(BlueNoise, Bayer, Diffusion)] _DustDither ("Dither Pattern", Float) = 0
    }
    
    SubShader
    {
        // Queue = Transparent ensures dust renders last
        // This is crucial for proper compositing and inversion in dark areas
        Tags 
        { 
            "RenderType" = "Transparent" 
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }
        
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        
        Pass
        {
            Name "ObraDinnDust"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _DUSTDITHER_BLUENOISE _DUSTDITHER_BAYER _DUSTDITHER_DIFFUSION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float3 positionWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float _Intensity;
                float _FadeDistance;
                float _DustDither;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                
                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;
                
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                
                // Sample particle texture
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 color = texColor * _Color * input.color;
                
                // Distance fade
                float dist = length(_WorldSpaceCameraPos - input.positionWS);
                float fade = saturate(1.0 - dist / _FadeDistance);
                color.a *= fade;
                
                // Apply intensity
                float luminance = dot(color.rgb, half3(0.299, 0.587, 0.114)) * _Intensity;
                luminance = saturate(luminance);
                
                // ==============================================
                // OBRA DINN DUST OUTPUT ENCODING
                // ==============================================
                // R, G = Generate unique sectioning hash for this particle
                // B = Luminance
                // A = 0.85 marks this as DUST for post-processing
                //     Post-processor will invert dust in dark areas
                
                // Generate pseudo-random hash for this particle
                float2 hash;
                float3 objPos = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                hash.x = frac(sin(dot(objPos.xy + input.uv, float2(12.9898, 78.233))) * 43758.5453);
                hash.y = frac(sin(dot(objPos.yz + input.uv, float2(45.5432, 23.123))) * 28461.2356);
                
                half4 output;
                output.r = hash.x;
                output.g = hash.y;
                output.b = luminance;
                output.a = color.a > 0.1 ? 0.85 : 0.0; // Dust marker, or transparent
                
                return output;
            }
            ENDHLSL
        }
    }
}
