Shader "EnvArt/StillWater"
{
    // Calm water for round things: ponds (Mode 0) and puddles (Mode 1). Works on flat primitive cylinders (local radius 0.5).
    // The outline is cut with noise so it is never a perfect circle, the shore is banded and foamy (pond) or a dark wet rim (puddle),
    // and puddles get animated raindrop ripples plus a soft sky sheen.
    Properties
    {
        _ShallowColor("Shallow colour", Color) = (0.50, 0.88, 0.84, 1)
        _DeepColor("Deep colour", Color) = (0.14, 0.52, 0.74, 1)
        _FoamColor("Foam / rim colour", Color) = (0.95, 1.0, 1.0, 1)
        _SkyColor("Sky sheen colour", Color) = (0.85, 0.80, 0.78, 1)
        _EdgeNoise("Outline irregularity", Range(0, 0.6)) = 0.18
        _ShoreWidth("Shore width (0-1 of radius)", Range(0.05, 0.8)) = 0.30
        _RippleSpeed("Ripple speed", Float) = 0.5
        [Enum(Pond,0,Puddle,1)] _Mode("Mode", Float) = 0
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

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float4 _SkyColor;
                float _EdgeNoise;
                float _ShoreWidth;
                float _RippleSpeed;
                float _Mode;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 posOS : TEXCOORD2; float3 objPos : TEXCOORD3; };

            float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float2 Hash22(float2 p) { return float2(Hash21(p), Hash21(p + 17.7)); }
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
                o.objPos = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                float2 seed = i.objPos.xz * 0.37;                       // every pond / puddle gets its own outline
                float r = length(i.posOS.xz) * 2.0;                      // 0 centre .. 1 rim of the primitive
                float ang = atan2(i.posOS.z, i.posOS.x);
                float wob = VNoise(float2(ang * 1.7 + seed.x, seed.y * 3.1)) * 0.6 + VNoise(float2(ang * 4.3 + seed.y, seed.x * 2.3 + 5.0)) * 0.4;
                float edge = 1.0 - _EdgeNoise * wob * (_Mode > 0.5 ? 1.9 : 1.0);
                float inside = edge - r;                                 // > 0 inside the irregular outline
                clip(inside);

                float shore = saturate(inside / max(_ShoreWidth, 0.01)); // 0 at the shore .. 1 deep
                half3 col;
                half smooth = 0.9;
                float t = _Time.y * _RippleSpeed;

                if (_Mode < 0.5)
                {
                    // ---- pond: banded depth, slow wind lines, scalloped shore foam ----
                    col = lerp(_ShallowColor.rgb, _DeepColor.rgb, smoothstep(0.15, 0.85, shore));
                    float n1 = VNoise(p.xz * 0.55 + float2(t * 0.15, t * 0.05)), n2 = VNoise(p.xz * 1.3 + float2(-t * 0.1, t * 0.2) + 9.1);
                    half lines = (1.0 - smoothstep(0.0, 0.022, abs(n1 - 0.52))) + (1.0 - smoothstep(0.0, 0.018, abs(n2 - 0.55))) * 0.7;
                    col = lerp(col, _FoamColor.rgb * 0.92, saturate(lines) * 0.6);
                    // soft concentric ripple that slowly spreads from the middle
                    float ring = abs(frac(r * 3.0 - t * 0.35) - 0.5);
                    col += smoothstep(0.42, 0.5, ring) * 0.05 * shore;
                    float fw = 0.07 + 0.07 * VNoise(p.xz * 1.9 + t * 0.2);
                    half foam = 1.0 - smoothstep(fw, fw + 0.025, inside);
                    col = lerp(col, _FoamColor.rgb, foam);
                    smooth = 0.5;
                }
                else
                {
                    // ---- puddle: dark wet rim, sky sheen, raindrop rings ----
                    half3 water = lerp(_ShallowColor.rgb * 0.55, _DeepColor.rgb * 0.8, smoothstep(0.0, 0.9, shore));
                    float sheen = smoothstep(0.45, 0.85, VNoise(p.xz * 0.7 + float2(t * 0.05, 0))) * 0.55;
                    water = lerp(water, _SkyColor.rgb, sheen * shore);
                    float2 uv = p.xz * 1.1; float2 cell = floor(uv); float2 f = frac(uv) - 0.5; float h = Hash21(cell);
                    float2 off = (Hash22(cell) - 0.5) * 0.5; float d = length(f - off); float ph = frac(t * 1.1 + h);
                    float ringLine = smoothstep(0.045, 0.0, abs(d - ph * 0.45)) * (1.0 - ph);
                    water += ringLine * 0.5 * shore;
                    half rim = 1.0 - smoothstep(0.0, 0.16, inside);
                    col = lerp(water, water * 0.45 + _ShallowColor.rgb * 0.12, rim);
                    smooth = 0.95;
                }

                float3 n = normalize(i.normalWS);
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
                s.albedo = col * (_Mode < 0.5 ? 0.15 : 0.40); s.metallic = 0; s.specular = half3(0,0,0); s.smoothness = smooth;
                s.occlusion = 1; s.emission = col * (_Mode < 0.5 ? 0.50 : 0.20); s.alpha = 1; s.normalTS = half3(0,0,1);
                return UniversalFragmentPBR(inputData, s);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
