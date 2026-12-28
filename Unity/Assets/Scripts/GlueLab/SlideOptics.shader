Shader "StationInvaders/SlideOptics"
{
    Properties { _Project ("Optical enlargement", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Project;
            CBUFFER_END
            struct Vertex
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Output Vert(Vertex v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(v.position.xyz);
                o.position=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n=normalize(i.normal);
                float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                float rim=pow(1-saturate(dot(n,v)),2.5);
                float3 r=reflect(-v,n);
                if (_Project > .5)
                {
                    float lines=.5+.5*cos(i.world.y*38-_Time.y*3);
                    return half4(half3(.08,.86,1)*(.69+rim+.28*lines), .4+.31*rim+.18*lines);
                }
                float stripe=1-smoothstep(.008,.12,abs(r.x+.69));
                return half4(.54+stripe,.89+stripe,1,.055+.58*rim+.17*stripe);
            }
            ENDHLSL
        }
    }
}
