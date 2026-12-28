Shader "Station Invaders/Creature focus"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

        float _LabUnits;

        half3 LightAt(float2 uv)
        {
            return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,uv,0).rgb;
        }

        half4 Reduce(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 uv=input.texcoord;
            float2 d=1.0/_ScaledScreenParams.xy;
            return half4((LightAt(uv+d)+LightAt(uv-d)+LightAt(uv+float2(d.x,-d.y))+
                          LightAt(uv+float2(-d.x,d.y)))*0.25h,1);
        }

        half4 Focus(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 uv=input.texcoord;
            float depth=SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
                depth=lerp(UNITY_NEAR_CLIP_VALUE,1.0,depth);
            #endif
            float3 p=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
            float metres=distance(p,GetCameraPositionWS())/_LabUnits;
            float loss=smoothstep(1.65,5.8,metres);
            // Fixed angular footprint across render scales. Retain broad
            // luminance gradients and silhouette contrast even at infinity.
            float2 radius=(0.001+0.0035*loss)*_ScaledScreenParams.y/_ScaledScreenParams.xy;
            float2 a=radius*float2(0.92,0.38);
            float2 b=radius*float2(-0.38,0.92);
            half3 soft=(LightAt(uv)*2+LightAt(uv+a)+LightAt(uv-a)+LightAt(uv+b)+LightAt(uv-b))/6;
            return half4(lerp(soft,Luminance(soft).xxx,0.23h*loss),loss);
        }
        ENDHLSL

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Reduce
            ENDHLSL
        }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Focus
            ENDHLSL
        }
    }
}
