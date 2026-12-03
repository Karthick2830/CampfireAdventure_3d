Shader "EnvArt/SwayCutout"
{
    // Alpha-cut ground cover (grass, ferns, flowers, reeds) that sways in a gentle wind. The pivot of the mesh is its base:
    // the higher a vertex is above it, the more it bends, so roots stay put and tips move. Every plant has its own phase
    // (from its world position) so a field ripples instead of nodding all together.
    Properties
    {
        _BaseMap("Texture", 2D) = "white" {}
        _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _Cutoff("Alpha cutoff", Range(0, 1)) = 0.5
        _WindStrength("Wind strength (metres at 1 m height)", Range(0, 0.6)) = 0.14
        _WindSpeed("Wind speed", Range(0, 6)) = 1.6
        _WindScale("Wave size (smaller = longer waves)", Range(0.02, 1)) = 0.18
        _Flutter("Flutter", Range(0, 1)) = 0.35
        [HideInInspector] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Cull Off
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
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _Cutoff;
                float _WindStrength;
                float _WindSpeed;
                float _WindScale;
                float _Flutter;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                float3 root = TransformObjectToWorld(float3(0, 0, 0));
                float height = max(0, world.y - root.y);                 // metres above the plant's base
                float bend = height * height;                              // tips move, the root does not
                float phase = dot(root.xz, float2(1.0, 0.7)) * _WindScale; // each plant a little out of step
                float t = _Time.y * _WindSpeed;
                float gust = sin(t + phase) + 0.5 * sin(t * 2.3 + phase * 1.7 + 1.3);
                float flutter = sin(t * 5.1 + world.x * 3.0 + world.z * 2.0) * _Flutter;
                float2 dir = normalize(float2(1.0, 0.6));
                world.xz += dir * (gust + flutter) * _WindStrength * bend;
                world.y  -= abs(gust) * _WindStrength * bend * 0.15;     // bending pulls the tip down a little
                o.positionWS = world;
                o.positionCS = TransformWorldToHClip(world);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i, bool facing : SV_IsFrontFace) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                clip(tex.a - _Cutoff);
                float3 n = normalize(i.normalWS); if (!facing) n = -n;
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light l = GetMainLight(shadowCoord);
                half ndl = saturate(dot(n, l.direction) * 0.5 + 0.5);   // soft wrap light: leaves are thin
                half3 col = tex.rgb * (l.color * ndl * l.shadowAttenuation + SampleSH(n));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
