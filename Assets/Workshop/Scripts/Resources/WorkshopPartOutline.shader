Shader "Workshop/PartOutline"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, .72, .25, 1)
        _Pixels ("Width", Float) = 2
        [HideInInspector] _Cull ("Cull", Float) = 1
        [HideInInspector] _ColorMask ("ColorMask", Float) = 15
        [HideInInspector] _Compare ("Compare", Float) = 6
        [HideInInspector] _Pass ("Pass", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-30" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull [_Cull]
            ZWrite Off
            ZTest LEqual
            ColorMask [_ColorMask]
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil
            {
                Ref 8
                ReadMask 8
                WriteMask 8
                Comp [_Compare]
                Pass [_Pass]
            }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Pixels;
            CBUFFER_END

            struct Input
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Output Vert(Input v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 pos = TransformObjectToHClip(v.positionOS);
                float3 normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(v.normalOS));
                // Perspective-correct normal direction for each eye, with a
                // screen-space width independent of the model's working scale.
                float2 n = mul((float2x2)UNITY_MATRIX_P, normalVS.xy) * pos.w + pos.xy * normalVS.z;
                float2 pixels = max(_ScaledScreenParams.xy, float2(1, 1));
                n *= pixels;
                float2 direction = n * rsqrt(max(dot(n, n), 1e-6));
                pos.xy += direction * (2.0 * _Pixels * pos.w / pixels);
                o.positionCS = pos;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return _Tint;
            }
            ENDHLSL
        }
    }
}
