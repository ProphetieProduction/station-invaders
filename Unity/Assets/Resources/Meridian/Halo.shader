Shader "Meridian/Pollen" {
Properties { _Tint("Tint",Color)=(1,.52,.1,1) }
SubShader {
 Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
 Pass{ Blend One One ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
            #pragma multi_compile_instancing
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _Tint;
 struct attrs { float4 p:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct vout { UNITY_VERTEX_OUTPUT_STEREO float4 clip:SV_POSITION;float2 uv:TEXCOORD0;};
 vout vert(attrs incoming) {
                vout o;
                UNITY_SETUP_INSTANCE_ID(incoming);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 p=incoming.p; float2 uv=incoming.uv;
                o.clip=TransformObjectToHClip(p.xyz);o.uv=uv;return o;}
 half4 frag(vout i):SV_Target{
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

 float d=length((i.uv-.5)*2);
 return _Tint*pow(saturate(1-d),3);
 }
 ENDHLSL }
}
}
