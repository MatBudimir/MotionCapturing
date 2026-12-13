Shader "Universal Render Pipeline/World Triplanar Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _WorldTexScale("World Texture Scale", Float) = 1
        _TriplanarSharpness("Triplanar Blend Sharpness", Range(1,16)) = 4

        _Metallic("Metallic", Range(0,1)) = 0
        _MetallicGlossMap("Metallic (R) Smoothness (A)", 2D) = "white" {}
        _Smoothness("Smoothness", Range(0,1)) = 0.5

        [Normal] _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Strength", Range(0,2)) = 1

        _OcclusionMap("Occlusion", 2D) = "white" {}
        _OcclusionStrength("Occlusion Strength", Range(0,1)) = 1

        [HDR] _EmissionColor("Emission Color", Color) = (0,0,0,1)
        _EmissionMap("Emission", 2D) = "white" {}

        [Toggle(_ALPHATEST_ON)] _AlphaClip("Alpha Clipping", Float) = 0
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
        _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"

            TEXTURE2D(_BaseMap);          SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_BumpMap);          SAMPLER(sampler_BumpMap);
            TEXTURE2D(_OcclusionMap);     SAMPLER(sampler_OcclusionMap);
            TEXTURE2D(_EmissionMap);      SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _WorldTexScale;
                float _TriplanarSharpness;
                float _Metallic;
                float _Smoothness;
                float _BumpScale;
                float _OcclusionStrength;
                float4 _EmissionColor;
                float _Cutoff;
                float _AlphaClip;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float4 shadowCoord : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(input.normalOS);

                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = NormalizeNormalPerVertex(nrm.normalWS);
                output.shadowCoord = GetShadowCoord(pos);
                output.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return output;
            }

            float3 TriplanarWeights(float3 normalWS)
            {
                float3 weights = pow(abs(normalWS), _TriplanarSharpness);
                return weights / max(weights.x + weights.y + weights.z, 1e-5);
            }

            float2 ApplyST(float2 uv, float4 st)
            {
                return uv * st.xy + st.zw;
            }

            half4 SampleTriBase(float3 p, float3 w)
            {
                float2 uvX = ApplyST(p.zy * _WorldTexScale, _BaseMap_ST);
                float2 uvY = ApplyST(p.xz * _WorldTexScale, _BaseMap_ST);
                float2 uvZ = ApplyST(p.xy * _WorldTexScale, _BaseMap_ST);

                half4 x = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvX);
                half4 y = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvY);
                half4 z = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvZ);
                return x * w.x + y * w.y + z * w.z;
            }

            half4 SampleTriMetallic(float3 p, float3 w)
            {
                float2 uvX = p.zy * _WorldTexScale;
                float2 uvY = p.xz * _WorldTexScale;
                float2 uvZ = p.xy * _WorldTexScale;

                half4 x = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uvX);
                half4 y = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uvY);
                half4 z = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uvZ);
                return x * w.x + y * w.y + z * w.z;
            }

            half SampleTriOcclusion(float3 p, float3 w)
            {
                float2 uvX = p.zy * _WorldTexScale;
                float2 uvY = p.xz * _WorldTexScale;
                float2 uvZ = p.xy * _WorldTexScale;

                half x = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, uvX).g;
                half y = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, uvY).g;
                half z = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, uvZ).g;
                return x * w.x + y * w.y + z * w.z;
            }

            half3 SampleTriEmission(float3 p, float3 w)
            {
                float2 uvX = p.zy * _WorldTexScale;
                float2 uvY = p.xz * _WorldTexScale;
                float2 uvZ = p.xy * _WorldTexScale;

                half3 x = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uvX).rgb;
                half3 y = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uvY).rgb;
                half3 z = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uvZ).rgb;
                return x * w.x + y * w.y + z * w.z;
            }

            half3 UnpackTriNormal(float3 p, float3 geometricNormal, float3 w)
            {
                float2 uvX = p.zy * _WorldTexScale;
                float2 uvY = p.xz * _WorldTexScale;
                float2 uvZ = p.xy * _WorldTexScale;

                half3 nx = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvX), _BumpScale);
                half3 ny = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvY), _BumpScale);
                half3 nz = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvZ), _BumpScale);

                // Convert each projection's tangent-space normal into world space.
                float sx = (geometricNormal.x < 0) ? -1.0 : 1.0;
                float sy = (geometricNormal.y < 0) ? -1.0 : 1.0;
                float sz = (geometricNormal.z < 0) ? -1.0 : 1.0;

                half3 worldX = half3(nx.z * sx, nx.y, nx.x * sx);
                half3 worldY = half3(ny.x, ny.z * sy, ny.y * sy);
                half3 worldZ = half3(nz.x * sz, nz.y, nz.z * sz);

                return NormalizeNormalPerPixel(
                    worldX * w.x + worldY * w.y + worldZ * w.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 geomNormal = NormalizeNormalPerPixel(input.normalWS);
                float3 weights = TriplanarWeights(geomNormal);
                float3 worldPos = input.positionWS;

                half4 baseSample = SampleTriBase(worldPos, weights) * _BaseColor;

                #if defined(_ALPHATEST_ON)
                    clip(baseSample.a - _Cutoff);
                #endif

                half4 metallicSample = SampleTriMetallic(worldPos, weights);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = baseSample.rgb;
                surfaceData.metallic = saturate(_Metallic * metallicSample.r);
                surfaceData.specular = half3(0.2, 0.2, 0.2);
                surfaceData.smoothness = saturate(_Smoothness * metallicSample.a);
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.emission = SampleTriEmission(worldPos, weights) * _EmissionColor.rgb;
                surfaceData.occlusion = lerp(1.0h, SampleTriOcclusion(worldPos, weights), _OcclusionStrength);
                surfaceData.alpha = baseSample.a;
                surfaceData.clearCoatMask = 0;
                surfaceData.clearCoatSmoothness = 0;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = UnpackTriNormal(worldPos, geomNormal, weights);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = input.shadowCoord;
                inputData.fogCoord = input.fogFactor;
                inputData.vertexLighting = half3(0, 0, 0);
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }

        // Reuse URP's built-in auxiliary passes where possible.
        // These passes provide depth and shadow rendering; alpha clipping in those
        // stock passes uses mesh UVs, so keep _AlphaClip disabled if using triplanar
        // alpha cutouts.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
