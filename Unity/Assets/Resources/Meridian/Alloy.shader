Shader "Meridian/Flight paint" {
Properties { _Grip("Tread laminate",2D)="white"{} }
SubShader {
Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile_local _ MERIDIAN_WALKWAY
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct inputData {float4 pos:POSITION; float3 normal:NORMAL; half4 pigment:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
 #if defined(MERIDIAN_WALKWAY)
 TEXTURE2D(_Grip); SAMPLER(sampler_Grip);
 #endif
 struct outputData {float4 clip:SV_POSITION; half3 tint:TEXCOORD0;
 #if defined(MERIDIAN_WALKWAY)
 float3 plate:TEXCOORD1;
 #endif
 UNITY_VERTEX_OUTPUT_STEREO };
 outputData vert(inputData v) {
    UNITY_SETUP_INSTANCE_ID(v);
    outputData o;
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 p=TransformObjectToWorld(v.pos.xyz);
    o.clip=TransformWorldToHClip(p);
    half3 n=TransformObjectToWorldNormal(v.normal);
    Light sun=GetMainLight();
    half ambient=.3+.19*n.y;
    half shine=saturate(dot(n,sun.direction));
    half rim=1-abs(dot(n,GetWorldSpaceNormalizeViewDir(p)));
    half3 light=ambient*half3(.84,1,1.23)+sun.color*(.14+.68*shine);
    half exposure=saturate(sun.color.r+.19);
    o.tint=v.pigment.rgb*(light*exposure+v.pigment.a*3.7)+.092*rim*rim*exposure;
    #if defined(MERIDIAN_WALKWAY)
    // The centre of each pressure plate sits under printed, emissive bollards.
    // Keep those and the vertical metal unchanged.
    o.plate=float3(p.xz/11.52+float2(.183,.472),step(.997,n.y)*(1-step(.001,v.pigment.a)));
    #endif
    return o;
 }
 half4 frag(outputData i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    #if defined(MERIDIAN_WALKWAY)
    half3 tread=SAMPLE_TEXTURE2D(_Grip,sampler_Grip,i.plate.xy).rgb;
    half3 glaze=half3(.044,.079,.092)+tread*half3(1.75,1.87,1.94);
    i.tint*=lerp(half3(1,1,1),glaze,i.plate.z);
    #endif
    return half4(i.tint,1);
 }
 ENDHLSL
}
}
}
