Shader "Effects/Dither_URP"
{
    Properties
    {
        [HideInInspector] _BlitTexture("Texture", 2D) = "white" {}
        
        [Header(Dither Patterns)]
        _Dither("Bayer Matrix", 2D) = "white" {}
        _Noise("Blue Noise", 2D) = "white" {}
        _Diffusion("Diffusion Pattern", 2D) = "gray" {}
        
        [Header(Settings)]
        _Tiling("Tiling", Float) = 192.0
        _Threshold("Edge Threshold", Float) = 0.1
        
        [Header(Skybox)]
        [KeywordEnum(Bayer, BlueNoise, Diffusion)] _SkyboxDither("Skybox Dither", Float) = 0
        
        [Header(Direction Vectors Set by Script)]
        _TL("Direction TL", Vector) = (0.0, 0.0, 0.0, 0.0)
        _BL("Direction BL", Vector) = (0.0, 0.0, 0.0, 0.0)
        _TR("Direction TR", Vector) = (0.0, 0.0, 0.0, 0.0)
        _BR("Direction BR", Vector) = (0.0, 0.0, 0.0, 0.0)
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
            Name "ObraDinnDither"
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature _SKYBOXDITHER_BAYER _SKYBOXDITHER_BLUENOISE _SKYBOXDITHER_DIFFUSION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Declare BlitTexture and sampler
            TEXTURE2D(_BlitTexture);
            SAMPLER(sampler_BlitTexture);
            float4 _BlitTexture_TexelSize;

            TEXTURE2D(_Dither);
            SAMPLER(sampler_Dither);
            float4 _Dither_TexelSize;

            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);
            float4 _Noise_TexelSize;

            TEXTURE2D(_Diffusion);
            SAMPLER(sampler_Diffusion);
            float4 _Diffusion_TexelSize;

            float4 _BL;
            float4 _TL;
            float4 _TR;
            float4 _BR;

            float _Tiling;
            float _Threshold;
            float _UseDiffusionTexture;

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

            // Cube projection for stable dithering in world space
            float cubeProject(TEXTURE2D_PARAM(tex, samp), float2 texel, float3 dir) 
            {
                float3x3 rotDirMatrix = {
                    0.9473740, -0.1985178,  0.2511438,
                    0.2511438,  0.9473740, -0.1985178,
                    -0.1985178,  0.2511438,  0.9473740
                };

                dir = mul(rotDirMatrix, dir);
                float2 uvCoords;
                
                if ((abs(dir.x) > abs(dir.y)) && (abs(dir.x) > abs(dir.z))) 
                {
                    uvCoords = dir.yz; // X axis
                }
                else if ((abs(dir.z) > abs(dir.x)) && (abs(dir.z) > abs(dir.y))) 
                {
                    uvCoords = dir.xy; // Z axis
                }
                else 
                {
                    uvCoords = dir.xz; // Y axis
                }

                return SAMPLE_TEXTURE2D(tex, samp, texel * _Tiling * uvCoords).r;
            }

            // =============================================================
            // OBRA DINN SINGLE-PASS DECODING (based on Lucas Pope's devlog)
            // =============================================================
            // Input from ObraDinnSurface_URP shader:
            //   R = Sectioning hash (lower bits) - for edge detection
            //   G = Sectioning hash (upper bits) - for edge detection
            //   B = Lighting luminance (8-bit)
            //   A = Surface type encoding
            //
            // Alpha encoding:
            //   0.0-0.1  = Blue Noise dithering (walls/floors)
            //   0.1-0.2  = Diffusion dithering (characters/faces)
            //   0.2-0.4  = Bayer/Ordered dithering (objects)
            //   0.4-0.6  = Force Black (markup)
            //   0.6-0.8  = Force White (markup)
            //   0.8-0.95 = Dust (invert in dark areas)
            //   0.95-1.0 = Skybox
            // =============================================================
            
            // Decode surface type from alpha
            // Returns: 0=BlueNoise, 1=Diffusion, 2=Bayer, 3=ForceBlack, 4=ForceWhite, 5=Dust, 6=Skybox
            int DecodeSurfaceType(float alpha)
            {
                if (alpha > 0.95) return 6;      // Skybox
                if (alpha > 0.80) return 5;      // Dust
                if (alpha > 0.60) return 4;      // Force White
                if (alpha > 0.40) return 3;      // Force Black
                if (alpha > 0.20) return 2;      // Bayer
                if (alpha > 0.10) return 1;      // Diffusion
                return 0;                         // Blue Noise
            }

            float GetDitherValue(int surfaceType, float3 dir, float2 screenUV)
            {
                // Force modes return values that produce solid output
                if (surfaceType == 3) return 1.0; // Force Black - dither always wins
                if (surfaceType == 4) return 0.0; // Force White - luminance always wins
                
                if (surfaceType == 0) // Blue Noise (walls/floors)
                {
                    return cubeProject(TEXTURE2D_ARGS(_Noise, sampler_Noise), _Noise_TexelSize.xy, dir);
                }
                else if (surfaceType == 1) // Diffusion (characters/faces)
                {
                    return cubeProject(TEXTURE2D_ARGS(_Diffusion, sampler_Diffusion), _Diffusion_TexelSize.xy, dir);
                }
                else if (surfaceType == 5) // Dust - use blue noise
                {
                    return cubeProject(TEXTURE2D_ARGS(_Noise, sampler_Noise), _Noise_TexelSize.xy, dir);
                }
                else // Bayer (surfaceType == 2) or Skybox (surfaceType == 6)
                {
                    return cubeProject(TEXTURE2D_ARGS(_Dither, sampler_Dither), _Dither_TexelSize.xy, dir);
                }
            }
            
            float GetSkyboxDitherValue(float3 dir)
            {
                #ifdef _SKYBOXDITHER_BAYER
                    return cubeProject(TEXTURE2D_ARGS(_Dither, sampler_Dither), _Dither_TexelSize.xy, dir);
                #elif _SKYBOXDITHER_BLUENOISE
                    return cubeProject(TEXTURE2D_ARGS(_Noise, sampler_Noise), _Noise_TexelSize.xy, dir);
                #else
                    return cubeProject(TEXTURE2D_ARGS(_Diffusion, sampler_Diffusion), _Diffusion_TexelSize.xy, dir);
                #endif
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float4 col = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv);

                float3 dir = normalize(lerp(
                    lerp(_BL.xyz, _TL.xyz, uv.y), 
                    lerp(_BR.xyz, _TR.xyz, uv.y), 
                    uv.x
                ));

                // Decode surface type from alpha
                int surfaceType = DecodeSurfaceType(col.a);
                
                // Sample neighbors for edge detection
                float2 delta = _BlitTexture_TexelSize.xy * 2.0;
                float4 up = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(0.0, 1.0) * delta);
                float4 down = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(0.0, -1.0) * delta);
                float4 left = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(1.0, 0.0) * delta);
                float4 right = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv + float2(-1.0, 0.0) * delta);
                
                float lum;
                float ditherLum;
                float output;
                
                // Handle force modes early
                if (surfaceType == 3) // Force Black
                {
                    return half4(0.1, 0.1, 0.1, 1.0);
                }
                if (surfaceType == 4) // Force White
                {
                    return half4(0.9, 0.9, 0.9, 1.0);
                }
                
                if (surfaceType == 6) // Skybox
                {
                    // Skybox: calculate luminance from actual RGB
                    lum = dot(col.rgb, float3(0.299, 0.587, 0.114));
                    ditherLum = GetSkyboxDitherValue(dir);
                    
                    // Edge detection using luminance differences for skybox
                    float lumUp = dot(up.rgb, float3(0.299, 0.587, 0.114));
                    float lumDown = dot(down.rgb, float3(0.299, 0.587, 0.114));
                    float lumLeft = dot(left.rgb, float3(0.299, 0.587, 0.114));
                    float lumRight = dot(right.rgb, float3(0.299, 0.587, 0.114));
                    
                    float edgeDiff = max(
                        max(abs(lum - lumUp), abs(lum - lumDown)),
                        max(abs(lum - lumLeft), abs(lum - lumRight))
                    );
                    
                    // Check for edges between skybox and surfaces (alpha discontinuity)
                    float alphaDiff = max(
                        max(abs(col.a - up.a), abs(col.a - down.a)),
                        max(abs(col.a - left.a), abs(col.a - right.a))
                    );
                    
                    // Apply edge detection
                    if (edgeDiff > _Threshold * 2.0 || alphaDiff > 0.5)
                    {
                        lum = (lum < 0.5) ? 0.0 : 1.0;
                    }
                    
                    output = (lum <= clamp(ditherLum, 0.1, 0.9)) ? 0.1 : 0.9;
                }
                else if (surfaceType == 5) // Dust particles
                {
                    // Dust: Use luminance from blue channel
                    lum = col.b;
                    ditherLum = GetDitherValue(surfaceType, dir, uv);
                    
                    // Calculate average surrounding luminance for darkness check
                    float avgLum = (up.b + down.b + left.b + right.b) * 0.25;
                    
                    // Dither the dust
                    output = (lum <= clamp(ditherLum, 0.1, 0.9)) ? 0.1 : 0.9;
                    
                    // DUST INVERSION: Invert dust in dark areas (Lucas Pope's technique)
                    // This makes dust visible against both light and dark backgrounds
                    if (avgLum < 0.3)
                    {
                        output = 1.0 - output;
                    }
                }
                else // Standard ObraDinn surfaces (BlueNoise, Diffusion, or Bayer)
                {
                    // Use encoded luminance from blue channel
                    lum = col.b;
                    ditherLum = GetDitherValue(surfaceType, dir, uv);
                    
                    // ==============================================
                    // EDGE DETECTION using sectioning hash (RG channels)
                    // Based on Lucas Pope's technique
                    // ==============================================
                    
                    // Find minimum luminance in neighborhood (for darkness check)
                    float minLum = min(col.b, min(min(up.b, down.b), min(left.b, right.b)));
                    
                    // Calculate edge strength using sectioning hash difference
                    // The RG channels contain the sectioning hash that defines object boundaries
                    float edgeStrength = max(
                        max(distance(col.rg, up.rg), distance(col.rg, down.rg)),
                        max(distance(col.rg, left.rg), distance(col.rg, right.rg))
                    );
                    
                    // Also detect alpha discontinuities (surface type boundaries)
                    float alphaDiff = max(
                        max(abs(col.a - up.a), abs(col.a - down.a)),
                        max(abs(col.a - left.a), abs(col.a - right.a))
                    );
                    
                    // Combine edge detection
                    bool isEdge = (edgeStrength > _Threshold) || (alphaDiff > 0.3);
                    
                    if (isEdge)
                    {
                        // DARKNESS CHECK: Invert wireframe lines in darkness
                        // (Lucas Pope's technique for legibility)
                        if (minLum < 0.15)
                        {
                            // Dark area: white lines
                            lum = 1.0;
                        }
                        else
                        {
                            // Light area: black lines
                            lum = 0.0;
                        }
                    }
                    
                    output = (lum <= clamp(ditherLum, 0.1, 0.9)) ? 0.1 : 0.9;
                }

                return half4(output, output, output, 1.0);
            }
            ENDHLSL
        }
    }
}