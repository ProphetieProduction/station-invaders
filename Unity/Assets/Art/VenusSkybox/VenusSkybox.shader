// Station Invaders (PICO Space Program) - Venus cloud skybox, T-000824.
// Panoramic (equirectangular) skybox: ONE texture sample per pixel, no volumetrics.
// Optional very slow drift around the vertical axis and a slow brightness breathing
// (cloud thickness), never a day/night cycle. Both are driven by VenusSkyEnvironment.
Shader "StationInvaders/VenusSkybox"
{
    Properties
    {
        _MainTex ("Panorama (equirectangular)", 2D) = "grey" {}
        [HDR] _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Exposure ("Exposure", Range(0, 8)) = 1.0
        _Rotation ("Rotation (degrees)", Range(0, 360)) = 0
        _DriftDegrees ("Drift offset (degrees, script)", Float) = 0
        _Breathe ("Brightness breathing (script)", Float) = 1
        [Toggle] _MirrorOnBack ("Mirror back hemisphere", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Tint;
                half _Exposure;
                float _Rotation;
                float _DriftDegrees;
                half _Breathe;
                half _MirrorOnBack;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirOS : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dirOS = input.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dirOS);
                float rot = radians(_Rotation + _DriftDegrees);
                float s, c;
                sincos(rot, s, c);
                d.xz = float2(c * d.x - s * d.z, s * d.x + c * d.z);

                float lon = atan2(d.x, d.z);          // 0 at +Z, increases toward +X
                float lat = asin(clamp(d.y, -1.0, 1.0));
                float2 uv = float2(lon / (2.0 * PI) + 0.5, lat / PI + 0.5);
                if (_MirrorOnBack > 0.5 && d.z < 0) uv.x = 1.0 - uv.x;

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half3 col = tex.rgb * _Tint.rgb * _Exposure * _Breathe;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
