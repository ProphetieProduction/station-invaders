Shader "Meridian/Pressure shutter" {
 Properties { _Closed("Closed",Range(0,1))=0 }
 SubShader {
  Tags { "Queue"="Overlay-25" "RenderType"="Transparent" }
  Pass {
   Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float _Closed;
   struct Input { float4 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Output { float4 p:SV_POSITION; float3 axis:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
   Output vert(Input i)
   {
      UNITY_SETUP_INSTANCE_ID(i);
      Output o;
      UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
      o.p=TransformObjectToHClip(i.p.xyz);
      o.axis=i.p.xyz;
      return o;
   }
   half4 frag(Output i):SV_Target
   {
      UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
      float m=1-normalize(i.axis).z;
      float f=lerp(-.26,1.36,_Closed)+min(.36,m*.67);
      return half4(.001,.003,.009,smoothstep(.105,1.15,f));
   }
   ENDHLSL
  }
 }
}
