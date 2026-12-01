Shader "EnvArt/PathToon"
{
    // The Gameplay.unity trail look in one shader: tan base, round light/dark dirt patches, two wheel ruts, footprints and a
    // scalloped row of round grass tufts creeping over both edges. Colours default to that scene's M_Env_* materials.
    // Mode 0 = cube trail segments (edge on local X), 1 = round joints (radial).
    Properties
    {
        _BaseColor("Trail base", Color) = (0.620, 0.502, 0.341, 1)
        _LightColor("Light patch", Color) = (0.690, 0.561, 0.388, 1)
        _DarkColor("Dark patch", Color) = (0.502, 0.380, 0.251, 1)
        _RutColor("Wheel rut", Color) = (0.459, 0.349, 0.231, 1)
        _FootColor("Footprint", Color) = (0.522, 0.400, 0.271, 1)
        _BlobA("Edge grass A", Color) = (0.329, 0.478, 0.271, 1)
        _BlobB("Edge grass B", Color) = (0.271, 0.420, 0.231, 1)
        _RutAmount("Ruts", Range(0,1)) = 1
        _FootAmount("Footprints", Range(0,1)) = 1
        _EdgeSize("Edge tuft size", Range(0.2, 2)) = 1
        [Enum(Segment,0,Joint,1)] _EdgeMode("Edge mode", Float) = 0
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
                float4 _BaseColor;
                float4 _LightColor;
                float4 _DarkColor;
                float4 _RutColor;
                float4 _FootColor;
                float4 _BlobA;
                float4 _BlobB;
                float _RutAmount;
                float _FootAmount;
                float _EdgeSize;
                float _EdgeMode;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 posOS : TEXCOORD2; float3 scale : TEXCOORD3; float3 fwd : TEXCOORD4; };

            float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float VNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i), b = Hash21(i + float2(1,0)), c = Hash21(i + float2(0,1)), d = Hash21(i + float2(1,1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }
            float Disc(float d, float r) { return 1.0 - smoothstep(r - 0.02, r + 0.02, d); }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.posOS = v.positionOS.xyz;
                o.scale = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22));
                o.fwd = float3(unity_ObjectToWorld._m02, unity_ObjectToWorld._m12, unity_ObjectToWorld._m22);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                float3 n = normalize(i.normalWS);
                bool seg = _EdgeMode < 0.5;
                float2 dir = normalize(i.fwd.xz + float2(1e-4, 1e-4));
                float across = i.posOS.x * i.scale.x;
                float radius = 0.5 * i.scale.x;
                float edgeDist = seg ? radius - abs(across) : (0.5 - length(i.posOS.xz)) * i.scale.x;
                float along = seg ? dot(p.xz, dir) : atan2(i.posOS.z, i.posOS.x) * radius;

                // base with round dirt patches
                half3 col = _BaseColor.rgb;
                float2 q = p.xz * 0.75; float2 cell = floor(q);
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 c = cell + float2(x, y); float h = Hash21(c);
                    if (h > 0.55) continue;
                    float2 centre = c + float2(Hash21(c + 3.1), Hash21(c + 7.7));
                    float r = 0.16 + 0.36 * Hash21(c + 11.3);
                    col = lerp(col, Hash21(c + 5.9) > 0.5 ? _LightColor.rgb : _DarkColor.rgb, Disc(length(q - centre), r));
                }

                if (seg)
                {
                    // two wheel ruts
                    float rutPos = radius * 0.46;
                    float rut = 1.0 - smoothstep(0.07, 0.10, abs(abs(across) - rutPos));
                    col = lerp(col, _RutColor.rgb, rut * _RutAmount * step(1.2, radius));
                    // alternating footprints along the middle
                    float f = along / 0.85; float idx = floor(f); float side = frac(idx * 0.5) > 0.25 ? 1.0 : -1.0;
                    float2 d = float2((across - side * 0.22) / 0.13, (frac(f) - 0.5) * 0.85 / 0.22);
                    float foot = (1.0 - smoothstep(0.85, 1.05, length(d))) * step(0.35, Hash21(float2(idx, 4.2)));
                    col = lerp(col, _FootColor.rgb * 0.92, foot * _FootAmount);
                }

                // round grass tufts creeping over the edges (scalloped outline)
                float sideSeed = seg ? (across > 0 ? 13.0 : 57.0) : 91.0;
                float spacing = 0.75 * _EdgeSize;
                float blob = 0.0; half3 blobCol = _BlobA.rgb;
                float k0 = floor(along / spacing);
                for (int k = -1; k <= 1; k++)
                {
                    float id = k0 + k;
                    float h1 = Hash21(float2(id, sideSeed)), h2 = Hash21(float2(id, sideSeed + 2.0)), h3 = Hash21(float2(id, sideSeed + 4.0));
                    float centreS = (id + 0.25 + 0.5 * h1) * spacing;
                    float centreE = (0.0 + 0.30 * h2) * _EdgeSize;
                    float r = (0.28 + 0.38 * h3) * _EdgeSize;
                    float m = Disc(length(float2(along - centreS, edgeDist - centreE)), r);
                    if (m > blob) { blob = m; blobCol = h1 > 0.5 ? _BlobA.rgb : _BlobB.rgb; }
                }
                // outline: gaps between tufts are cut away slightly so the ground shows through
                float ragged = 0.22 * VNoise(p.xz * 2.2);
                clip(max(blob - 0.5, edgeDist - ragged));
                col = lerp(col, blobCol, blob);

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
    }
    FallBack "Universal Render Pipeline/Lit"
}
