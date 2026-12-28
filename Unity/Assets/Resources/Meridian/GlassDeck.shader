Shader "Meridian/Wet enamel" {
Properties { _MainTex("Panel",2D)="white"{} _Mirror("Gallery",2D)="black"{} _Exposure("Exposure",Float)=1 _Grip("Tread laminate",2D)="white"{} }
SubShader{
Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
Pass{
 Tags{"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
            #pragma multi_compile_instancing
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
 TEXTURE2D(_Grip);SAMPLER(sampler_Grip);
 TEXTURE2D(_Mirror);SAMPLER(sampler_Mirror);
 float _Exposure;
 struct attrs { float4 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct odata { UNITY_VERTEX_OUTPUT_STEREO float4 clip:SV_POSITION;float3 p:TEXCOORD0;};
 odata vert(attrs incoming) {
                odata o;
                UNITY_SETUP_INSTANCE_ID(incoming);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 p=incoming.p;
                o.p=TransformObjectToWorld(p.xyz);o.clip=TransformWorldToHClip(o.p);return o;}
 half4 frag(odata i):SV_Target{
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

 float2 uv=i.p.xz/60;
 float2 pos=uv*2;
 // Hardware mip filtering integrates scratches and tread ribs at grazing angles.
 half3 tread=SAMPLE_TEXTURE2D(_Grip,sampler_Grip,pos/.384+float2(.183,.472)).rgb;
 half grain=tread.g;
 float3 plate=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
 float brush=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv*float2(2.97,4.17)).r;
 #if !defined(SHADER_API_MOBILE)
 float2 pixel=GetNormalizedScreenSpaceUV(i.clip.xy);
 #if UNITY_UV_STARTS_AT_TOP
 pixel.y=1-pixel.y;
 #endif


 float2 screen=pixel+float2(.00075*(grain-.5),.0015*grain+.004*(brush-.46));
 float3 reflected=SAMPLE_TEXTURE2D_LOD(_Mirror,sampler_Mirror,screen,1.6).rgb;
 #else
 float3 reflected=lerp(float3(.023,.096,.143),float3(.77,.43,.135),smoothstep(10,49,pos.y)*.51);
 #endif
 float3 eye=normalize(_WorldSpaceCameraPos-i.p);
 float grazing=pow(1-saturate(eye.y),3);
 float side=abs(pos.x);
 float3 base=side<2?float3(.032,.054,.062):side<6?float3(.16,.24,.23):float3(.07,.11,.14);
 float2 aa=clamp(fwidth(pos),.0002,.06);
 float tape=(1-smoothstep(.003-aa.y,.004+aa.y,abs(frac(pos.y*2)-.5)*.5))*
     (1-smoothstep(.025-aa.x,.03+aa.x,abs(side-1)))*(1-smoothstep(.005,.028,aa.y));
 float joint=saturate(plate.r*2.6);
 Light sun=GetMainLight(TransformWorldToShadowCoord(i.p));
 float3 c=(plate+.1)*base*(float3(.23,.4,.47)+sun.color*sun.shadowAttenuation)*_Exposure;
 c+=reflected*(.13+.145*grazing)*joint;
 c*=.85+.31*brush;
 c*=half3(.16,.17,.17)+tread*half3(1.66,1.77,1.81);
 c+=float3(.13,.47,.49)*tape;
 return half4(c,1);
 }
 ENDHLSL
}
}
}
