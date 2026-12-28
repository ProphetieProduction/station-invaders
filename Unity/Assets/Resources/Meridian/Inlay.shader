Shader "Meridian/Enamel lettering" {
Properties { [PerRendererData] _GlyphInk("Plaque",Color)=(1,1,1,1)  _Card("Contrast panel",Float)=0  _ZTest("Depth",Float)=4  _MainTex("Font",2D)="white"{} }
SubShader {
Tags{"Queue"="Transparent-30" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
Pass {
 Cull Off ZWrite Off ZTest [_ZTest] Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
            #pragma multi_compile_instancing
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float _Card;
 half4 _GlyphInk;
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct attrs { float4 p:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct data { UNITY_VERTEX_OUTPUT_STEREO float4 clip:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
 data vert(attrs incoming) {
                data o;
                UNITY_SETUP_INSTANCE_ID(incoming);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 p=incoming.p; float2 uv=incoming.uv; half4 color=incoming.color;
                o.clip=TransformObjectToHClip(p.xyz);o.uv=uv;o.color=color;return o;
 }
 half4 frag(data i):SV_Target{
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

    if(_Card>1.5) return _GlyphInk;
    if(_Card>.5) {
        half2 uv=i.uv;
        half2 a=abs(uv-.5);
        clip(.979-a.x-a.y);
        half trim=smoothstep(.487,.495,uv.y-.5);
        half3 paint=lerp(half3(.002,.012,.027),half3(.008,.042,.064),uv.x*.6+uv.y*.4);
        return half4(lerp(paint,half3(.27,.98,.68),trim),.92);
    }
    return half4(i.color.rgb,i.color.a*SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a);
 }
 ENDHLSL
}
}
}
