Shader "Meridian/Amber sea"
{
Properties { _MainTex("Cloud banks",2D)="white"{} }
SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct inputData { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct varyings {float4 clip:SV_POSITION; float3 dir:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
 varyings vert(inputData v)
 {
    UNITY_SETUP_INSTANCE_ID(v);
    varyings o;
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.clip=TransformObjectToHClip(v.vertex.xyz);
    o.dir=v.vertex.xyz;
    return o;
 }
 half4 frag(varyings i):SV_Target
 {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 d=normalize(i.dir);
    // Look along the cloud tops. Parallel bands fade into the backlit haze.
    // The two hemispheres meet in the cloud texture, well below its painted limb.
    float h=d.y-.108+d.x*.054;
    float2 uv=float2(.52+.418*d.x,.112+.227*d.z+.52*d.y);
    uv.y=.05+.628*abs(uv.y);
    half3 banks=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
    float2 swirl=float2(.515,.208)+float2(d.x,d.z)*.287+float2(.03,-.09)*d.y;
    half3 overhead=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(swirl.x,.025+abs(swirl.y))).rgb;
    float approach=saturate((h+.90)*1.07);
    float3 sun=normalize(float3(-.59,.228,1));
    float q=max(0,2-2*dot(sun,d));
    float halo=.042/(.045+q);
    half3 mist=lerp(half3(.75,.215,.046),half3(1,.642,.255),saturate(.5+halo-.6*d.x));
    half3 lower=lerp(half3(.025,.011,.045)+banks*half3(.59,.49,.36),banks*half3(1.52,1.22,.91),approach);
    lower=lerp(lower,mist,smoothstep(-.15,.066,h)*.94);
    half3 sky=lerp(half3(.006,.023,.058),mist,exp2(-max(h,0)*6.8));
    sky+=overhead*half3(.84,.48,.21)*(.05+.44*smoothstep(.15,.55,h));
    half3 c=lerp(lower,sky,smoothstep(-.03,.081,h));
    // An extended corona in the sulphur haze remains readable without bloom.
    float disc=1-smoothstep(.00032,.00048,q);
    float shaft=.021/(.023+abs(d.y-sun.y+.054*(d.x-sun.x)));
    c+=half3(1,.74,.37)*(disc*2.1+.67*halo+.005/(q+.002)+shaft*halo*.26);
    return half4(c,1);
 }
 ENDHLSL
 }
}
}
