Shader "StationInvaders/Optical film" {
Properties { _MainTex("Particulate",2D)="white"{} }
SubShader {
 Tags { "Queue"="Transparent-15" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct A { float4 p:POSITION; float2 uv:TEXCOORD0; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct V { UNITY_VERTEX_OUTPUT_STEREO float4 p:SV_POSITION; float2 uv:TEXCOORD0; float3 n:TEXCOORD1; float3 ws:TEXCOORD2; };
 V vert(A i) {
    V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.ws=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.ws);
    o.uv=i.uv;o.n=TransformObjectToWorldNormal(i.n);return o;
 }
 half4 frag(V i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half dust=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+float2(_Time.y*.012,0)).a;
    half rim=1-abs(dot(normalize(i.n),normalize(_WorldSpaceCameraPos-i.ws)));
    half band=abs(i.uv.y-.5)*2;
    return half4(.48h+dust,.66h+dust,.77h, .045h+.22h*rim*rim+.23h*dust+.085h*band*band);
 }
 ENDHLSL
 }
}
}
