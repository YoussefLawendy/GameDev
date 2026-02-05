Shader "Custom/ObraDinnSurface_URP"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        
        [Header(Dithering Mode)]
        [KeywordEnum(Auto, Bayer, BlueNoise, Diffusion, ForceWhite, ForceBlack)] _DitherMode ("Dither Mode", Float) = 0
        
        [Header(Obra Dinn Auto Detection)]
        [Toggle] _IsCharacter ("Is Character/Face (use Diffusion)", Float) = 0
        [Toggle] _IsDust ("Is Dust/Particle (invert in post)", Float) = 0
        _FloorThreshold ("Floor Detection Threshold", Range(0, 1)) = 0.7
        _WallThreshold ("Wall Detection Threshold", Range(0, 1)) = 0.3
        
        [Header(Sectioning Hash Override)]
        [Toggle] _UseManualHash ("Use Manual Sectioning Color", Float) = 0
        _SectionColor ("Manual Section Color (for edge detection)", Color) = (0.5, 0.5, 0.5, 1)
        
        [Header(Textures)]
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0
    }
    
    SubShader
    {
        Tags 
        { 
            "RenderType" = "Opaque" 
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog
            
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 vertexColor : COLOR;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 3);
                float4 fogFactorAndVertexLight : TEXCOORD4;
                float4 shadowCoord : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half4 _SectionColor;
                half _Glossiness;
                half _Metallic;
                float _DitherMode;
                float _IsCharacter;
                float _IsDust;
                float _UseManualHash;
                float _FloorThreshold;
                float _WallThreshold;
            CBUFFER_END

            // =============================================================
            // OBRA DINN SINGLE-PASS ENCODING (based on Lucas Pope's devlog)
            // =============================================================
            // The single scene pass packs 48 bits of data into 32 bits:
            //
            // RGB Channels (24 bits):
            //   R = Sectioning hash lower 8 bits (for edge detection)
            //   G = Sectioning hash upper 8 bits OR adjustment value
            //   B = Lighting/Texture luminance (8 bits is enough for 1-bit output)
            //
            // Alpha Channel (8 bits) - encodes surface type/pass:
            //   0.0-0.1  = Standard surface with Blue Noise dithering
            //   0.1-0.2  = Character/Face with Diffusion dithering  
            //   0.2-0.4  = Object with Bayer/Ordered dithering
            //   0.4-0.6  = Force Black (markup)
            //   0.6-0.8  = Force White (markup)
            //   0.8-0.95 = Dust particles (invert in dark areas)
            //   0.95-1.0 = Skybox (use Queue=Background)
            // =============================================================
            
            // Generate a pseudo-random hash from object position for sectioning
            // This helps create unique edge boundaries per object
            float2 GenerateSectioningHash(float3 worldPos, float4 vertexColor)
            {
                // Use object's world position to generate a hash
                // Similar to Lucas Pope's tool-generated random hash
                float3 objPos = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                
                // Simple hash function based on object position
                float hash1 = frac(sin(dot(objPos.xy, float2(12.9898, 78.233))) * 43758.5453);
                float hash2 = frac(sin(dot(objPos.yz, float2(45.5432, 23.123))) * 28461.2356);
                
                // Combine with vertex color if available (for manually painted sections)
                float2 sectionHash = float2(hash1, hash2);
                
                // If vertex has meaningful color data, blend it in
                // This allows artists to manually adjust sectioning
                if (vertexColor.r > 0.01 || vertexColor.g > 0.01)
                {
                    sectionHash = lerp(sectionHash, vertexColor.rg, 0.5);
                }
                
                return sectionHash;
            }
            
            // Encode the surface type into alpha channel
            // Alpha must be non-zero (Lucas Pope's fix for Unity surface shaders)
            float GetSurfaceTypeAlpha(float3 normalWS, float ditherMode, float isCharacter, float isDust)
            {
                // Dust particles get special treatment (inverted in dark areas)
                if (isDust > 0.5)
                {
                    return 0.85; // Dust marker
                }
                
                // Manual override modes
                if (ditherMode > 3.5) // ForceWhite (5) or ForceBlack (4)
                {
                    return ditherMode > 4.5 ? 0.70 : 0.50;
                }
                
                // Specific dither pattern override
                if (ditherMode > 0.5 && ditherMode < 3.5)
                {
                    // 1 = Bayer, 2 = BlueNoise, 3 = Diffusion
                    if (ditherMode < 1.5) return 0.30; // Bayer
                    if (ditherMode < 2.5) return 0.05; // Blue Noise
                    return 0.15; // Diffusion
                }
                
                // =========================================
                // AUTO-DETECTION based on surface normals
                // =========================================
                
                // Check if marked as character/face
                if (isCharacter > 0.5)
                {
                    return 0.15; // Diffusion for characters - better for organic forms
                }
                
                // Auto-detect based on normal direction
                float3 worldNormal = normalize(normalWS);
                float upDot = abs(worldNormal.y);
                
                // Floors and ceilings (normal pointing up or down)
                // Use Blue Noise - good for large flat surfaces
                if (upDot > _FloorThreshold)
                {
                    return 0.05; // Blue Noise
                }
                
                // Walls (normal pointing sideways)
                // Use Blue Noise - consistent with architectural surfaces
                if (upDot < _WallThreshold)
                {
                    return 0.05; // Blue Noise
                }
                
                // Angled/curved surfaces - use Bayer for structured look
                return 0.30;
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.vertexColor = input.color;

                // Fog and vertex lighting
                half fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
                half3 vertexLight = VertexLighting(vertexInput.positionWS, normalInput.normalWS);
                output.fogFactorAndVertexLight = half4(fogFactor, vertexLight);

                // Shadow coordinates
                output.shadowCoord = GetShadowCoord(vertexInput);

                // Lightmap or SH
                OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, output.lightmapUV);
                OUTPUT_SH(output.normalWS.xyz, output.vertexSH);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                // Sample albedo texture
                half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _Color;

                // Setup surface data for PBR lighting
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalize(input.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = input.shadowCoord;
                inputData.fogCoord = input.fogFactorAndVertexLight.x;
                inputData.vertexLighting = input.fogFactorAndVertexLight.yzw;
                inputData.bakedGI = SAMPLE_GI(input.lightmapUV, input.vertexSH, inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo.rgb;
                surfaceData.metallic = _Metallic;
                surfaceData.smoothness = _Glossiness;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.occlusion = 1.0;
                surfaceData.alpha = 1.0;

                // Calculate lighting using Unity's PBR pipeline
                half4 color = UniversalFragmentPBR(inputData, surfaceData);

                // ==============================================
                // OBRA DINN SINGLE-PASS OUTPUT ENCODING
                // Pack sectioning + lighting into 32 bits
                // ==============================================
                
                // Generate sectioning hash for edge detection
                float2 sectionHash;
                if (_UseManualHash > 0.5)
                {
                    // Use manually specified section color
                    sectionHash = _SectionColor.rg;
                }
                else
                {
                    // Auto-generate hash based on object + vertex color
                    sectionHash = GenerateSectioningHash(input.positionWS, input.vertexColor);
                }
                
                // Calculate luminance for dithering
                // 8 bits is enough since final output is 1-bit
                float luminance = dot(color.rgb, half3(0.299, 0.587, 0.114));
                
                // Adjust luminance based on surface type for better legibility
                // (Lucas Pope's gradient ramp adjustment)
                float surfaceAlpha = GetSurfaceTypeAlpha(inputData.normalWS, _DitherMode, _IsCharacter, _IsDust);
                
                // Apply subtle texture influence to luminance
                float texLum = dot(albedo.rgb, half3(0.299, 0.587, 0.114));
                luminance = lerp(luminance, luminance * texLum * 2.0, 0.2);
                luminance = saturate(luminance);
                
                // Pack into RGBA:
                // R = Sectioning hash (lower bits) - for edge detection
                // G = Sectioning hash (upper bits) + manual adjustment
                // B = Lighting luminance - for dithered surface
                // A = Surface type encoding - determines dither pattern
                half4 obraColor;
                obraColor.r = sectionHash.x;
                obraColor.g = sectionHash.y;
                obraColor.b = luminance;
                obraColor.a = surfaceAlpha;
                
                // Alpha must be non-zero (Lucas Pope's fix)
                obraColor.a = max(obraColor.a, 0.01);

                return obraColor;
            }
            ENDHLSL
        }

        // Shadow caster pass
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float3 _LightDirection;

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));

                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                return 0;
            }
            ENDHLSL
        }

        // Depth pass
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 position : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.position.xyz);
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_TARGET
            {
                return 0;
            }
            ENDHLSL
        }
    }
    
    FallBack "Universal Render Pipeline/Lit"
}
