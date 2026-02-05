// Obra Dinn Skybox Shader for URP
// Uses Queue = Background as described in Lucas Pope's devlog
// This ensures the skybox is rendered first and uses alpha = 1.0 for detection
Shader "Custom/ObraDinnSkybox_URP"
{
    Properties
    {
        [Header(Skybox Settings)]
        _SkyColor ("Sky Color", Color) = (0.5, 0.6, 0.7, 1)
        _HorizonColor ("Horizon Color", Color) = (0.8, 0.8, 0.8, 1)
        _GroundColor ("Ground Color", Color) = (0.3, 0.3, 0.3, 1)
        
        [Header(Gradient)]
        _SkyExponent ("Sky Exponent", Range(0.1, 10)) = 2.0
        _GroundExponent ("Ground Exponent", Range(0.1, 10)) = 2.0
        
        [Header(Sun)]
        [Toggle] _EnableSun ("Enable Sun", Float) = 0
        _SunColor ("Sun Color", Color) = (1, 1, 0.9, 1)
        _SunSize ("Sun Size", Range(0.001, 0.2)) = 0.05
        _SunDirection ("Sun Direction", Vector) = (0.5, 0.5, 0.5, 0)
    }
    
    SubShader
    {
        // Queue = Background ensures this renders first
        // This is crucial for the single-pass technique
        Tags 
        { 
            "RenderType" = "Background" 
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background"
            "PreviewType" = "Skybox"
        }
        
        Cull Off
        ZWrite Off
        
        Pass
        {
            Name "ObraDinnSkybox"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDir : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _SunColor;
                float _SkyExponent;
                float _GroundExponent;
                float _EnableSun;
                float _SunSize;
                float4 _SunDirection;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.viewDir = input.positionOS.xyz;
                
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                
                float3 dir = normalize(input.viewDir);
                float y = dir.y;
                
                // Calculate gradient
                half3 color;
                if (y > 0)
                {
                    // Sky gradient
                    float t = pow(y, _SkyExponent);
                    color = lerp(_HorizonColor.rgb, _SkyColor.rgb, t);
                }
                else
                {
                    // Ground gradient
                    float t = pow(-y, _GroundExponent);
                    color = lerp(_HorizonColor.rgb, _GroundColor.rgb, t);
                }
                
                // Optional sun
                if (_EnableSun > 0.5)
                {
                    float3 sunDir = normalize(_SunDirection.xyz);
                    float sunDot = dot(dir, sunDir);
                    float sunMask = smoothstep(1.0 - _SunSize, 1.0, sunDot);
                    color = lerp(color, _SunColor.rgb, sunMask);
                }
                
                // ==============================================
                // OBRA DINN SKYBOX OUTPUT ENCODING
                // ==============================================
                // For skybox, we output actual RGB colors
                // Alpha = 1.0 marks this as skybox for post-processing
                // The post-processor will detect alpha > 0.95 and handle
                // the dithering differently (using RGB luminance directly)
                
                half4 output;
                output.rgb = color;
                output.a = 1.0; // Skybox marker
                
                return output;
            }
            ENDHLSL
        }
    }
}
