Shader "EnvArt/GroundTriplanar"
{
    // World-space (triplanar) ground: grass/dirt on flat parts, rock on steep slopes, plus large-scale tint variation.
    // Works on cubes, spheres and path meshes without UVs. Receives main-light shadows and ambient like URP/Lit.
    Properties
    {
        _BaseMap("Top texture (grass / dirt)", 2D) = "white" {}
        _SlopeMap("Slope texture (rock)", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1,1,1,1)
        _SlopeTint("Slope tint", Color) = (1,1,1,1)
        _Tiling("Top tiling (1/m)", Float) = 0.18
        _SlopeTiling("Slope tiling (1/m)", Float) = 0.16
        _SlopeStart("Slope start (normal.y below)", Range(0,2)) = 0.80
        _SlopeSoft("Slope softness", Range(0.01,0.5)) = 0.12
        _MacroTiling("Macro variation tiling (1/m)", Float) = 0.015
        _MacroStrength("Macro variation strength", Range(0,1)) = 0.45
        _Smoothness("Smoothness", Range(0,1)) = 0.04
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

            TEXTURE2D(_BaseMap);  SAMPLER(sampler_BaseMap);
            TEXTURE2D(_SlopeMap); SAMPLER(sampler_SlopeMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _SlopeTint;
                float _Tiling;
                float _SlopeTiling;
                float _SlopeStart;
                float _SlopeSoft;
                float _MacroTiling;
                float _MacroStrength;
                float _Smoothness;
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
                float3 n = normalize(i.normalWS);
                float3 p = i.positionWS;

                half3 top = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p.xz * _Tiling).rgb;
                // second, much larger sample breaks up visible tiling
                half3 macro = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p.xz * _MacroTiling + 0.37).rgb;
                half macroL = dot(macro, half3(0.3, 0.5, 0.2));
                top *= lerp(1.0, saturate(macroL * 2.2), _MacroStrength);

                // rock on steep faces (triplanar from the sides)
                float3 w = pow(abs(n), 4); w /= (w.x + w.y + w.z + 1e-5);
                half3 rx = SAMPLE_TEXTURE2D(_SlopeMap, sampler_SlopeMap, p.zy * _SlopeTiling).rgb;
                half3 rz = SAMPLE_TEXTURE2D(_SlopeMap, sampler_SlopeMap, p.xy * _SlopeTiling).rgb;
                half3 ry = SAMPLE_TEXTURE2D(_SlopeMap, sampler_SlopeMap, p.xz * _SlopeTiling).rgb;
                half3 rock = (rx * w.x + ry * w.y + rz * w.z) * _SlopeTint.rgb;

                half slope = smoothstep(_SlopeStart - _SlopeSoft, _SlopeStart + _SlopeSoft, n.y);   // 1 = flat
                half3 albedo = lerp(rock, top * _BaseColor.rgb, slope);

                InputData inputData = (InputData)0;
                inputData.positionWS = p;
                inputData.normalWS = n;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(p);
                inputData.shadowCoord = TransformWorldToShadowCoord(p);
                inputData.fogCoord = 0;
                inputData.vertexLighting = half3(0,0,0);
                inputData.bakedGI = SampleSH(n);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.shadowMask = half4(1,1,1,1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.metallic = 0;
                s.specular = half3(0,0,0);
                s.smoothness = _Smoothness;
                s.occlusion = 1;
                s.emission = 0;
                s.alpha = 1;
                s.normalTS = half3(0,0,1);
                return UniversalFragmentPBR(inputData, s);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
    FallBack "Universal Render Pipeline/Lit"
}
