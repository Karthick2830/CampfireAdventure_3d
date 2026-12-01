Shader "EnvArt/Water"
{
    // Stylised-realistic water: two scrolling normal layers (world space), fresnel colour shift, high smoothness for sun glints
    // and sky reflection. Opaque, works on the flat water strips/pond cylinders without UVs.
    Properties
    {
        _NormalMap("Ripple normal map", 2D) = "bump" {}
        _ShallowColor("Shallow colour", Color) = (0.20, 0.52, 0.55, 1)
        _DeepColor("Deep colour", Color) = (0.05, 0.22, 0.30, 1)
        _Tiling("Ripple tiling (1/m)", Float) = 0.22
        _Speed("Flow speed", Float) = 0.06
        _FlowDir("Flow direction (x,z)", Vector) = (0.8, 0.6, 0, 0)
        _NormalStrength("Ripple strength", Range(0,2)) = 0.9
        _Smoothness("Smoothness", Range(0,1)) = 0.93
        _Sparkle("Sparkle boost", Range(0,3)) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _NormalMap_ST;
                float4 _ShallowColor;
                float4 _DeepColor;
                float _Tiling;
                float _Speed;
                float4 _FlowDir;
                float _NormalStrength;
                float _Smoothness;
                float _Sparkle;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                float2 dir = normalize(_FlowDir.xy + 1e-4);
                float t = _Time.y * _Speed;
                float2 uv1 = p.xz * _Tiling + dir * t;
                float2 uv2 = p.xz * _Tiling * 1.9 + float2(-dir.y, dir.x) * t * 0.7 + 0.5;
                half3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv1));
                half3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv2));
                half3 nt = normalize(half3((n1.xy + n2.xy) * _NormalStrength, 1.0));
                // flat water: tangent space maps straight onto world axes
                float3 geoN = normalize(i.normalWS);
                float3 nWS = normalize(lerp(geoN, float3(nt.x, nt.z, nt.y), saturate(geoN.y)));

                float3 viewDir = GetWorldSpaceNormalizeViewDir(p);
                half fres = pow(1.0 - saturate(dot(nWS, viewDir)), 3.0);
                half ripple = saturate(0.5 + (n1.x + n2.y) * 0.8);
                half3 albedo = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(ripple * 0.55 + fres * 0.6));

                InputData inputData = (InputData)0;
                inputData.positionWS = p;
                inputData.normalWS = nWS;
                inputData.viewDirectionWS = viewDir;
                inputData.shadowCoord = TransformWorldToShadowCoord(p);
                inputData.fogCoord = 0;
                inputData.vertexLighting = half3(0,0,0);
                inputData.bakedGI = SampleSH(nWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.shadowMask = half4(1,1,1,1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.metallic = 0;
                s.specular = half3(0.0, 0.0, 0.0);
                s.smoothness = _Smoothness;
                s.occlusion = 1;
                s.emission = albedo * 0.05 * _Sparkle;
                s.alpha = 1;
                s.normalTS = half3(0,0,1);
                return UniversalFragmentPBR(inputData, s);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
    FallBack "Universal Render Pipeline/Lit"
}
