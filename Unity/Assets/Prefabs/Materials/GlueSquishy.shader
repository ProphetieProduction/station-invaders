// Station Invaders - translucent Venusian cloud / soft ectoplasm URP shader.
// No green slime: warm cream-peach & golden-amber internal glow, soft Fresnel rim,
// +10% cartoon saturation, Single Pass Instanced VR stereo-safe, C#-driven viscoelastic squash & 2 cm flatten.
Shader "StationInvaders/GlueSquishy"
{
    Properties
    {
        _BaseColor ("Base Venusian Cream-Peach", Color) = (0.99, 0.87, 0.72, 0.62)
        _CoreColor ("Internal Golden-Amber Glow", Color) = (1.0, 0.79, 0.40, 1.0)
        _SubsurfaceColor ("Subsurface Warm Cloud", Color) = (1.0, 0.68, 0.46, 1.0)
        _RimColor ("Soft Nacre-Lavender Rim", Color) = (0.88, 0.74, 0.94, 1.0)
        _RefugeGlowColor ("Bio-Refuge Calm Tint", Color) = (1.0, 0.86, 0.58, 1.0)

        _SaturationBoost ("Cartoon Saturation Boost", Range(0.8, 1.5)) = 1.10
        _SubsurfaceStrength ("Subsurface Translucency", Range(0.0, 1.5)) = 0.48
        _InnerGlow ("Internal Cloud Glow", Range(0.0, 1.0)) = 0.26
        _FresnelPower ("Fresnel Rim Power", Range(1.0, 5.0)) = 2.4
        _FresnelStrength ("Fresnel Rim Strength", Range(0.0, 1.0)) = 0.58

        _Wobble ("Micro-jiggle Amplitude (m)", Float) = 0.0012
        _WobbleSpeed ("Micro-jiggle Speed", Float) = 2.6
        _BreathAmplitude ("Soft Breathing Amplitude (m)", Float) = 0.0008
        _BreathSpeed ("Soft Breathing Speed", Float) = 1.6

        // Driven from GlueViscoelasticBody via MaterialPropertyBlock
        _SquashAmount ("Impact Squash (0-1)", Range(0.0, 1.0)) = 0.0
        _FlattenAmount ("Flatten-to-2cm (0-1)", Range(0.0, 1.0)) = 0.0
        _ImpactHeightRatio ("Current Height Ratio", Float) = 1.0
        _HorizontalSpread ("Volume-Preserving Radial Spread", Float) = 1.0
        _SquashPivotY ("Contact Base Y (m)", Float) = 0.0
        _RefugeCalm01 ("Biological Refuge Calm (0-1)", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half4 _SubsurfaceColor;
                half4 _RimColor;
                half4 _RefugeGlowColor;
                float _SaturationBoost;
                float _SubsurfaceStrength;
                float _InnerGlow;
                float _FresnelPower;
                float _FresnelStrength;
                float _Wobble;
                float _WobbleSpeed;
                float _BreathAmplitude;
                float _BreathSpeed;
                float _SquashAmount;
                float _FlattenAmount;
                float _ImpactHeightRatio;
                float _HorizontalSpread;
                float _SquashPivotY;
                float _RefugeCalm01;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float height01 : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half3 AdjustSaturation(half3 color, half saturation)
            {
                half luma = dot(color, half3(0.2126h, 0.7152h, 0.0722h));
                return saturate(lerp(half3(luma, luma, luma), color, saturation));
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 p = v.positionOS.xyz;
                float3 n = v.normalOS;

                // Normalize vertical position inside the 6 cm nominal body (0 = floor contact, 1 = crown).
                float relY = max(0.0, p.y - _SquashPivotY);
                float height01 = saturate(relY / 0.060);

                // Viscoelastic volume-preserving squash & flatten deformation anchored to the floor contact base.
                float heightRatio = max(0.20, _ImpactHeightRatio);
                float radialSpread = max(0.65, _HorizontalSpread);

                // Extra soft belly bulge near the bottom during impact splat or flatten-to-2cm (B.O.B. / sponge silhouette).
                float smush = saturate(max(_SquashAmount, _FlattenAmount * 0.85));
                float bellyProfile = sin(height01 * 3.14159265) * (1.0 - height01 * 0.35);
                float radialFactor = radialSpread * (1.0 + smush * 0.10 * bellyProfile);

                p.x *= radialFactor;
                p.z *= radialFactor;
                p.y = _SquashPivotY + relY * heightRatio;

                // Soft damped micro-jiggle & gentle biological breathing (attenuated when fully flattened).
                float aliveMask = 1.0 - _FlattenAmount * 0.65;
                float t = _Time.y * _WobbleSpeed;
                float w = (sin(t + p.y * 85.0 + p.x * 52.0) * 0.6 + sin(t * 1.31 + p.z * 68.0) * 0.4);
                float breath = sin(_Time.y * _BreathSpeed) * _BreathAmplitude;
                p += n * ((w * _Wobble + breath) * aliveMask * (0.25 + 0.75 * height01));

                // Re-orient normal approximately for non-uniform volume-preserving deformation.
                float3 deformedNormalOS = normalize(float3(n.x / radialFactor, n.y / heightRatio, n.z / radialFactor));

                VertexPositionInputs vi = GetVertexPositionInputs(p);
                o.positionCS = vi.positionCS;
                o.positionWS = vi.positionWS;
                o.normalWS = TransformObjectToWorldNormal(deformedNormalOS);
                o.height01 = height01;
                o.fogFactor = ComputeFogFactor(vi.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light mainLight = GetMainLight();

                float ndv = saturate(dot(n, v));
                float ndl = dot(n, mainLight.direction);
                float wrapDiffuse = saturate(ndl * 0.5 + 0.5);

                // Soft milky Fresnel rim (ectoplasm cloud edge).
                float fresnel = pow(1.0 - ndv, _FresnelPower);

                // Forward-scattering / fake subsurface glow through the translucent Venusian cloud body.
                float backScatter = pow(saturate(dot(v, -mainLight.direction + n * 0.35)), 2.2);
                float coreThickness = pow(ndv, 1.35) * (0.65 + 0.35 * sin(i.height01 * 3.14159265));

                half3 diffuse = _BaseColor.rgb * (0.48h + 0.52h * (half)wrapDiffuse) * mainLight.color;
                half3 sss = _SubsurfaceColor.rgb * (half)(backScatter * _SubsurfaceStrength) * mainLight.color;
                half3 innerCore = _CoreColor.rgb * (half)(coreThickness * _InnerGlow);

                // Subtle warm golden-amber calm glow when sheltered in a biological refuge (plant in a jar).
                half3 refugeBoost = _RefugeGlowColor.rgb * (half)(_RefugeCalm01 * (0.12 + 0.16 * fresnel));

                half3 col = diffuse + sss + innerCore + refugeBoost;
                col = lerp(col, _RimColor.rgb, (half)(fresnel * _FresnelStrength));

                // Soft gelatinous highlight (never wet-mirror sharp).
                float3 halfVec = normalize(mainLight.direction + v);
                float softSpec = pow(saturate(dot(n, halfVec)), 16.0) * 0.14;
                col += (half)softSpec * mainLight.color;

                // +10% cartoon saturation boost per Station Invaders aesthetic direction.
                col = AdjustSaturation(col, (half)_SaturationBoost);
                col = MixFog(col, i.fogFactor);

                half alpha = saturate(_BaseColor.a + (half)(fresnel * 0.28 + coreThickness * 0.10));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
