// Station Invaders - glue gelatineuse venusienne (nuage creme-peche translucide). T-000825.
Shader "StationInvaders/GlueSquishy"
{
    Properties
    {
        _BaseColor ("Base creme-peche", Color) = (0.98, 0.88, 0.74, 0.58)
        _CoreColor ("Coeur or pale", Color) = (1.0, 0.84, 0.50, 1)
        _RimColor ("Lisiere lavande", Color) = (0.84, 0.72, 0.90, 1)
        _Wobble ("Amplitude du jiggle (m)", Float) = 0.0016
        _WobbleSpeed ("Vitesse du jiggle", Float) = 3.4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half4 _RimColor;
                float _Wobble;
                float _WobbleSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = v.positionOS.xyz;
                float t = _Time.y * _WobbleSpeed;
                float w = sin(t + p.y * 90.0 + p.x * 55.0) * 0.6 + sin(t * 1.37 + p.z * 70.0) * 0.4;
                p += v.normalOS * w * _Wobble;
                VertexPositionInputs vi = GetVertexPositionInputs(p);
                o.positionCS = vi.positionCS;
                o.positionWS = vi.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light mainLight = GetMainLight();
                float ndl = dot(n, mainLight.direction);
                float wrap = saturate(ndl * 0.5 + 0.5);
                float fres = pow(1.0 - saturate(dot(n, v)), 2.2);
                float back = pow(saturate(dot(v, -mainLight.direction)), 2.0);
                half3 col = _BaseColor.rgb * (0.42 + 0.58 * wrap) * mainLight.color;
                col += _CoreColor.rgb * back * 0.28;
                col = lerp(col, _RimColor.rgb, fres * 0.55);
                float3 h = normalize(mainLight.direction + v);
                float spec = pow(saturate(dot(n, h)), 18.0) * 0.12;
                col += spec;
                half alpha = saturate(_BaseColor.a + fres * 0.28);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
