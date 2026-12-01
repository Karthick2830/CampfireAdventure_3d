Shader "EnvArt/PathEdge"
{
    // Dirt path with a ragged, noise-cut edge and a dirt -> grass colour blend, so the trail melts into the ground
    // instead of ending in a straight cube edge. Mode 0 = cube segments (edge on local X), 1 = round joints (radial), 2 = no edge.
    Properties
    {
        _BaseMap("Path texture", 2D) = "white" {}
        _GrassMap("Grass texture (edge blend)", 2D) = "white" {}
        _BaseColor("Path tint", Color) = (1,1,1,1)
        _GrassTint("Grass tint", Color) = (1,1,1,1)
        _Tiling("Path tiling (1/m)", Float) = 0.35
        _GrassTiling("Grass tiling (1/m)", Float) = 0.18
        _EdgeWidth("Blend width (m)", Range(0.05, 2)) = 0.8
        _EdgeNoise("Ragged edge amount (m)", Range(0, 2)) = 0.9
        [Enum(Segment,0,Joint,1,None,2)] _EdgeMode("Edge mode", Float) = 0
        _RutAmount("Wheel ruts", Range(0,1)) = 0.5
        _WornAmount("Worn centre", Range(0,1)) = 0.6
        _RimWet("Dark wet rim", Range(0,1)) = 0.7
        _Smoothness("Smoothness", Range(0,1)) = 0.03
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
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
            TEXTURE2D(_GrassMap); SAMPLER(sampler_GrassMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _GrassTint;
                float _Tiling;
                float _GrassTiling;
                float _EdgeWidth;
                float _EdgeNoise;
                float _EdgeMode;
                float _RutAmount;
                float _WornAmount;
                float _RimWet;
                float _Smoothness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 posOS : TEXCOORD2; float3 scale : TEXCOORD3; };

            float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float VNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i), b = Hash21(i + float2(1,0)), c = Hash21(i + float2(0,1)), d = Hash21(i + float2(1,1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.posOS = v.positionOS.xyz;
                o.scale = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 p = i.positionWS;

                // distance to the edge in metres
                float edgeDist = 100.0;
                if (_EdgeMode < 0.5)      edgeDist = (0.5 - abs(i.posOS.x)) * i.scale.x;
                else if (_EdgeMode < 1.5) edgeDist = (0.5 - length(i.posOS.xz)) * i.scale.x;

                float nz = VNoise(p.xz * 1.7) * 0.6 + VNoise(p.xz * 5.1 + 7.3) * 0.4;      // 0..1
                float cut = nz * _EdgeNoise;                                                  // ragged cut-off distance
                clip(edgeDist - cut * 0.55 - 0.02);

                half3 dirt  = SAMPLE_TEXTURE2D(_BaseMap,  sampler_BaseMap,  p.xz * _Tiling).rgb * _BaseColor.rgb;
                half3 grass = SAMPLE_TEXTURE2D(_GrassMap, sampler_GrassMap, p.xz * _GrassTiling).rgb * _GrassTint.rgb;
                float e = edgeDist - cut * 0.55;                       // metres inside the ragged outline
                float t = smoothstep(0.0, 1.0, saturate(e / max(_EdgeWidth, 0.01)));

                float rimMask = 1.0 - smoothstep(0.0, 0.55, e);           // darker, damp rim just inside the edge
                half rutM = 0.0, wornM = 0.0;
                if (_EdgeMode < 0.5)
                {
                    float u = (i.posOS.x * i.scale.x) / max(i.scale.x * 0.5, 0.01);     // -1..1 across the trail
                    wornM = (1.0 - smoothstep(0.0, 0.55, abs(u))) * _WornAmount;          // compact, lighter walked centre
                    float rutD = abs(abs(u) - 0.46);
                    half rutBreak = 0.55 + 0.45 * VNoise(p.xz * 2.4 + 3.1);
                    rutM = (1.0 - smoothstep(0.03, 0.15, rutD)) * rutBreak * _RutAmount; // two wheel tracks
                }
                dirt *= 1.0 + 0.12 * wornM;
                dirt *= 1.0 - 0.30 * rutM;
                dirt *= lerp(1.0, 0.70, rimMask * _RimWet);
                half3 col = lerp(grass * 0.88, dirt, t);
                col *= lerp(0.88, 1.0, saturate(t * 1.5));
                half wet = saturate(rimMask * _RimWet + rutM * 0.5);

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
                s.albedo = col; s.metallic = 0; s.specular = half3(0,0,0); s.smoothness = _Smoothness + wet * 0.30;
                s.occlusion = 1; s.emission = 0; s.alpha = 1; s.normalTS = half3(0,0,1);
                return UniversalFragmentPBR(inputData, s);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
