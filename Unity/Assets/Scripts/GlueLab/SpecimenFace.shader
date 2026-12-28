Shader "StationInvaders/SpecimenFace"
{
    Properties { _Lift ("Front clearance", Float) = 0.004 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Lift;
            CBUFFER_END
            struct Vertex
            {
                float4 position : POSITION;
                half4 tint : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 position : SV_POSITION;
                half3 tint : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Output Vert(Vertex v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 eye = TransformWorldToView(TransformObjectToWorld(v.position.xyz));
                // Keep the painted face just outside the swelling surface.
                eye -= normalize(eye)*_Lift;
                o.position = mul(UNITY_MATRIX_P,float4(eye,1));
                o.tint = v.tint.rgb;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return half4(i.tint,1);
            }
            ENDHLSL
        }
    }
}
