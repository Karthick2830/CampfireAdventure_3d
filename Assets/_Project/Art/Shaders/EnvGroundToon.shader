Shader "EnvArt/GroundToon"
{
    // Flat light-green ground in the style of Gameplay.unity: a solid base with soft overlapping round grass patches
    // (the look of its GroundDetail discs), done procedurally in world space so it works on slabs and hills.
    Properties
    {
        _BaseColor("Base green", Color) = (0.36, 0.51, 0.28, 1)
        _PatchA("Patch colour (darker)", Color) = (0.33, 0.48, 0.27, 1)
        _PatchB("Patch colour (lighter)", Color) = (0.42, 0.58, 0.31, 1)
        _PatchScale("Patches per metre", Float) = 0.16
        _Grain("Fine grain", Range(0, 0.2)) = 0.045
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

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _PatchA;
                float4 _PatchB;
                float _PatchScale;
                float _Grain;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float VNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i), b = Hash21(i + float2(1,0)), c = Hash21(i + float2(0,1)), d = Hash21(i + float2(1,1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // layer of random round patches; returns new colour
            half3 Patches(float2 q, half3 col, half3 a, half3 b, float seed, float density)
            {
                float2 cell = floor(q);
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 c = cell + float2(x, y);
                    float h = Hash21(c + seed);
                    if (h > density) continue;
                    float2 centre = c + float2(Hash21(c + seed + 3.1), Hash21(c + seed + 7.7));
                    float rad = 0.28 + 0.34 * Hash21(c + seed + 11.3);
                    float d = length(q - centre);
                    float m = 1.0 - smoothstep(rad - 0.015, rad + 0.015, d);
                    col = lerp(col, Hash21(c + seed + 5.9) > 0.5 ? a : b, m);
                }
                return col;
            }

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
                float3 n = normalize(i.normalWS);
                half3 col = _BaseColor.rgb;
                col = Patches(p.xz * _PatchScale, col, _PatchA.rgb, _PatchB.rgb, 0.0, 0.62);
                col = Patches(p.xz * _PatchScale * 3.1 + 17.3, col, lerp(col, _PatchA.rgb, 0.75), lerp(col, _PatchB.rgb, 0.75), 41.0, 0.16);
                col *= 1.0 + (VNoise(p.xz * 6.0) - 0.5) * 2.0 * _Grain;
                col *= lerp(0.86, 1.0, smoothstep(0.45, 0.95, n.y));      // gentle shading on steep hill sides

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
                s.albedo = col; s.metallic = 0; s.specular = half3(0,0,0); s.smoothness = 0.0;
                s.occlusion = 1; s.emission = 0; s.alpha = 1; s.normalTS = half3(0,0,1);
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
