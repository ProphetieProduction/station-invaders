Shader "Meridian/Salt bridge"
{
    Properties { _Age("Age",Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent-19" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Age;
            struct Input
            {
                float4 p:POSITION;
                float2 uv:TEXCOORD0;
                float4 note:TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 p:SV_POSITION;
                float2 uv:TEXCOORD0;
                half3 light:TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Output vert(Input v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float dt=_Age-v.note.x;
                float t=dt/v.note.y;
                float repeatTime=(dt-.57)/v.note.y;
                float gain=v.note.w*(exp2(-2*t*t)+(1-v.note.z)*exp2(-2*repeatTime*repeatTime));
                // Collapse spent quads before rasterization.
                o.p=gain<.004 ? float4(0,0,0,1) : TransformObjectToHClip(v.p.xyz);
                o.uv=v.uv*2-1;
                o.light=lerp(half3(1.7,.47,.048),half3(.042,.87,1.65),v.note.z)*gain;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half r=saturate(1-length(i.uv));
                return half4(i.light*r*r*r,0);
            }
            ENDHLSL
        }
    }
}
