Shader "EnvArt/StylizedRiver"
{
    // Stylised (toon) flowing river: banded depth colours, drifting white wave lines, scalloped bank foam, small sparkles.
    // Flow runs along the object's local +Z. Mode 0 = river segment, 2 = bend piece (no bank foam).
    Properties
    {
        _FoamMap("Noise (R ridged, G fbm, B detail)", 2D) = "white" {}
        _ShallowColor("Shallow colour", Color) = (0.50, 0.88, 0.84, 1)
        _MidColor("Mid colour", Color) = (0.26, 0.70, 0.80, 1)
        _DeepColor("Deep colour", Color) = (0.14, 0.52, 0.74, 1)
        _LineColor("Wave line colour", Color) = (0.82, 0.97, 0.98, 1)
        _FoamColor("Foam colour", Color) = (0.96, 1.0, 1.0, 1)
        _Speed("Flow speed", Float) = 0.9
        _LineThreshold("Wave line thickness", Range(0.005, 0.12)) = 0.022
        _LineAmount("Wave line strength", Range(0,1)) = 0.8
        _BankFoamWidth("Bank foam width (m)", Range(0.1, 2)) = 0.7
        _Sparkle("Sparkles", Range(0,1)) = 0.6
        [Enum(River,0,Bend,2)] _Mode("Mode", Float) = 0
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

            TEXTURE2D(_FoamMap); SAMPLER(sampler_FoamMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _FoamMap_ST;
                float4 _ShallowColor;
                float4 _MidColor;
                float4 _DeepColor;
                float4 _LineColor;
                float4 _FoamColor;
                float _Speed;
                float _LineThreshold;
                float _LineAmount;
                float _BankFoamWidth;
                float _Sparkle;
                float _Mode;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 posOS : TEXCOORD2; float3 scale : TEXCOORD3; float3 flow : TEXCOORD4; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.posOS = v.positionOS.xyz;
                o.scale = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22));
                o.flow = float3(unity_ObjectToWorld._m02, unity_ObjectToWorld._m12, unity_ObjectToWorld._m22);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                float2 dir = normalize(i.flow.xz + float2(1e-4, 1e-4));
                float2 perp = float2(-dir.y, dir.x);
                float along = dot(p.xz, dir), across = dot(p.xz, perp);

                float edgeDist = (_Mode < 1.5) ? (0.5 - abs(i.posOS.x)) * i.scale.x : 100.0;
                float depthT = saturate(edgeDist / 3.2);
                float t = _Time.y * _Speed * (0.65 + 0.55 * depthT);

                // toon depth bands with soft steps
                half3 col = lerp(_ShallowColor.rgb, _MidColor.rgb, smoothstep(0.12, 0.30, depthT));
                col = lerp(col, _DeepColor.rgb, smoothstep(0.50, 0.75, depthT));

                // drifting wave lines: thin iso-contours of smooth noise = clean cartoon streaks that slide downstream
                half g1 = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, float2(across * 0.11, along * 0.055 - t * 0.12)).g;
                half g2 = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, float2(across * 0.17 + 0.31, along * 0.085 - t * 0.20)).b;
                half l1 = 1.0 - smoothstep(0.0, _LineThreshold, abs(g1 - 0.50));
                half l2 = 1.0 - smoothstep(0.0, _LineThreshold, abs(g2 - 0.47));
                half lines = saturate(l1 + l2 * 0.7) * _LineAmount;
                col = lerp(col, _LineColor.rgb, lines);

                // scalloped bank foam (hard toon edge that wobbles downstream)
                half fn = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, float2(across * 0.55, along * 0.28 - t * 0.45)).g;
                float fw = _BankFoamWidth * (0.55 + 0.9 * fn);
                half foam = (_Mode < 1.5) ? (1.0 - smoothstep(fw, fw + 0.07, edgeDist)) : 0.0;
                half foam2 = (_Mode < 1.5) ? (1.0 - smoothstep(0.0, 0.06, abs(edgeDist - (fw + 0.28)))) * smoothstep(0.35, 0.7, fn) : 0.0;
                col = lerp(col, _FoamColor.rgb, saturate(foam + foam2 * 0.8));

                // small sparkles
                half sp = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, p.xz * 0.85 + float2(t * 0.05, 0)).b;
                half tw = 0.5 + 0.5 * sin(_Time.y * 4.0 + sp * 40.0);
                col += step(0.955, sp) * tw * _Sparkle * 0.7;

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
                s.albedo = col * 0.15; s.metallic = 0; s.specular = half3(0,0,0); s.smoothness = 0.35;
                s.occlusion = 1; s.emission = col * 0.50; s.alpha = 1; s.normalTS = half3(0,0,1);
                return UniversalFragmentPBR(inputData, s);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
    FallBack "Universal Render Pipeline/Lit"
}
