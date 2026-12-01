Shader "EnvArt/WaterFlow"
{
    // Flowing river water. Flow runs along the object's local +Z (the water segments are built along the river direction).
    // Ripples are stretched and scrolled along the flow, centre is deeper/faster than the banks, foam streaks drift downstream
    // and gather along the banks. Mode 0 = river segment, 1 = round pond (radial bank foam, slow swirl), 2 = bend piece (no bank foam).
    Properties
    {
        _NormalMap("Ripple normal map", 2D) = "bump" {}
        _FoamMap("Foam noise", 2D) = "white" {}
        _ShallowColor("Shallow colour", Color) = (0.30, 0.58, 0.55, 1)
        _DeepColor("Deep colour", Color) = (0.04, 0.20, 0.26, 1)
        _FoamColor("Foam colour", Color) = (0.92, 0.96, 0.97, 1)
        _Tiling("Ripple tiling (1/m)", Float) = 0.30
        _Speed("Flow speed (m/s)", Float) = 0.9
        _NormalStrength("Ripple strength", Range(0,2)) = 1.1
        _Smoothness("Smoothness", Range(0,1)) = 0.92
        _FoamAmount("Foam amount", Range(0,1.5)) = 1.0
        _BankFoamWidth("Bank foam width (m)", Range(0.1,3)) = 1.1
        [Enum(River,0,Pond,1,Bend,2)] _Mode("Mode", Float) = 0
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
            #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_FoamMap);   SAMPLER(sampler_FoamMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _NormalMap_ST;
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float _Tiling;
                float _Speed;
                float _NormalStrength;
                float _Smoothness;
                float _FoamAmount;
                float _BankFoamWidth;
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

                // distance to the bank (m) and depth proxy
                float edgeDist = 100.0;
                if (_Mode < 0.5)      edgeDist = (0.5 - abs(i.posOS.x)) * i.scale.x;
                else if (_Mode < 1.5) edgeDist = (0.5 - length(i.posOS.xz)) * i.scale.x;
                float depthT = saturate(edgeDist / 3.0);
                float speed = _Speed * (_Mode < 1.5 ? (0.55 + 0.7 * depthT) : 0.12);      // faster in the middle, slow in ponds
                float t = _Time.y * speed;

                // two ripple layers, stretched along the flow and moving downstream at different rates
                float2 uvA = float2(across * _Tiling, along * _Tiling * 0.55 - t * _Tiling);
                float2 uvB = float2(across * _Tiling * 1.8 + 0.37, along * _Tiling * 0.95 - t * _Tiling * 1.45);
                half3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvA));
                half3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvB));
                half3 nt = normalize(half3((n1.xy + n2.xy) * _NormalStrength, 1.0));
                // tangent frame: x across the flow, y along the flow
                float3 nWS = normalize(float3(perp.x * nt.x + dir.x * nt.y, nt.z, perp.y * nt.x + dir.y * nt.y));
                nWS = normalize(lerp(normalize(i.normalWS), nWS, saturate(normalize(i.normalWS).y)));

                float3 viewDir = GetWorldSpaceNormalizeViewDir(p);
                half fres = pow(1.0 - saturate(dot(nWS, viewDir)), 3.0);
                half ripple = saturate(0.5 + (n1.y + n2.x) * 0.7);
                half3 albedo = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(depthT * 1.1));
                albedo = lerp(albedo, _ShallowColor.rgb * 1.1, saturate(ripple * 0.22 + fres * 0.35));

                // foam: drifting streaks + a band along the banks that breaks up with noise
                float2 fuv = float2(across * 0.33, along * 0.16 - t * 0.35);
                half foamTex = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, fuv).r;
                half foamTex2 = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, float2(across * 0.9 + 0.5, along * 0.45 - t * 0.7)).g;
                half streak = smoothstep(0.72, 0.96, foamTex) * (0.18 + 0.35 * (1.0 - depthT));
                half bank = (1.0 - smoothstep(0.0, _BankFoamWidth, edgeDist)) * smoothstep(0.45, 0.80, foamTex2 + 0.2) * (_Mode < 1.5 ? 1.0 : 0.0);
                half foam = saturate((streak + bank) * _FoamAmount);
                albedo = lerp(albedo, _FoamColor.rgb, foam);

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
                s.albedo = albedo; s.metallic = 0; s.specular = half3(0,0,0);
                s.smoothness = lerp(_Smoothness, 0.25, foam);
                s.occlusion = 1; s.emission = albedo * 0.04; s.alpha = 1; s.normalTS = half3(0,0,1);
                return UniversalFragmentPBR(inputData, s);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
    FallBack "Universal Render Pipeline/Lit"
}
