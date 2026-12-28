Shader "Meridian/Luminous drop" {
Properties { _Dye("Core",Color)=(1,.47,.05,1) }
SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 half4 _Dye;
 struct Input {float4 p:POSITION;float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 clip:SV_POSITION;half3 w:TEXCOORD0;half3 n:TEXCOORD1;half3 v:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(Input i)
 {
    UNITY_SETUP_INSTANCE_ID(i);
    Output o;
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 w=TransformObjectToWorld(i.p.xyz);
    o.clip=TransformWorldToHClip(w);
    o.w=normalize(i.n);
    o.n=TransformObjectToWorldNormal(i.n);
    o.v=GetWorldSpaceNormalizeViewDir(w);
    return o;
 }
 half4 frag(Output i):SV_Target
 {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half3 n=normalize(i.n);
    half3 v=normalize(i.v);
    half3 r=reflect(-v,n);
    half f=saturate(1-dot(n,v));
    half3 fibre=normalize(i.w);
    half ripple=sin(18*fibre.y+4*fibre.z+sin(7*fibre.x+2*fibre.y+_Time.y));
    half shade=saturate(.31+.57*n.y-.2*n.x+.05*ripple);
    half3 hue=_Dye.rgb;
    half3 inner=lerp(hue*hue,hue,.24+.76*shade);
    half3 edge=lerp(hue,half3(1,.94,.67),.63);
    half3 c=inner*(.44+.58*shade)+hue*(.22+.32*saturate(-n.y));
    c=lerp(c,edge,f*(.34+f*f*.66));
    half spec=dot(r,half3(-.456,.621,-.637));
    half window=dot(r,half3(.667,.332,-.666));
    c+=half3(1,.97,.83)*(1.2*smoothstep(.948,.997,spec)+.61*smoothstep(.964,.997,window));
    c+=half3(.49,.72,.87)*smoothstep(.85,1.0,1-abs(.32-r.y))*.27;
    return half4(c,1);
 }
 ENDHLSL
 }
}
}
