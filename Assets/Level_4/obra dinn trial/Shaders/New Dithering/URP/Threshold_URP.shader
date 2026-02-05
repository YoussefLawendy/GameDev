Shader "Effects/Threshold_URP"
{
    Properties
    {
        [HideInInspector] _BlitTexture ("Texture", 2D) = "white" {}
        _BG ("Background", Color) = (0,0,0,1)
        _FG ("Foreground", Color) = (1,1,1,1)
    }
    
    SubShader
    {
        Tags 
        { 
            "RenderType" = "Opaque" 
            "RenderPipeline" = "UniversalPipeline"
        }
        
        LOD 100
        ZWrite Off
        Cull Off
        ZTest Always

        Pass
        {
            Name "ObraDinnThreshold"
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BlitTexture);
            SAMPLER(sampler_BlitTexture);

            float4 _BG;
            float4 _FG;

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 texcoord : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                
                // Full screen triangle
                float2 uv = float2((input.vertexID << 1) & 2, input.vertexID & 2);
                output.positionCS = float4(uv * 2.0 - 1.0, 0.0, 1.0);
                
                // Flip Y for Direct3D
                #if UNITY_UV_STARTS_AT_TOP
                output.texcoord = float2(uv.x, 1.0 - uv.y);
                #else
                output.texcoord = uv;
                #endif
                
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 col = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, input.texcoord);
                
                col.rgb = lerp(_BG.rgb, _FG.rgb, round(col.r));

                return col;
            }
            ENDHLSL
        }
    }
}
