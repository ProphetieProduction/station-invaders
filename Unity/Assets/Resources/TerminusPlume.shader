Shader "Station Invaders/Reaction plume"
{
    Properties { _Burn("Pulse",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent+65" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Flow
            #pragma fragment Flame
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Burn;
            struct Inlet
            {
                float3 p:POSITION;
                float2 uv:TEXCOORD0;
                float2 strand:TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Jet
            {
                float4 clip:SV_POSITION;
                float4 field:TEXCOORD0;
                half exposure:TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Jet Flow(Inlet v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Jet o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float t=v.uv.y, seed=v.strand.x, layer=v.strand.y;
                float a=v.uv.x+seed+2.4*t+_Burn*3;
                float phase=t*18-_Burn*34+seed*13;
                float wave=sin(phase)*.11+sin(a*3-phase*.6)*.18;
                float3 p=v.p;
                p.xy*=1+wave*t;
                p.xy+=float2(cos(a),sin(a))*t*t*.019;
                p.z*=1+wave*.18;
                o.clip=TransformObjectToHClip(p);
                o.field=float4(a,t,phase,layer);
                // The eyes are inside the overlapping flame shells during
                // thrust. Reduce their summed opacity in that near field.
                float eye=distance(GetCameraPositionWS(),TransformObjectToWorld(float3(0,0,0)));
                o.exposure=lerp(.22h,1.0h,smoothstep(1.6,3.4,eye));
                return o;
            }
            half4 Flame(Jet i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float a=i.field.x,t=i.field.y,p=i.field.z,layer=i.field.w;
                float flame=t+.09*sin(5*a+p)+.05*sin(8*a-p*.7)+.045*sin(3*p+a);
                half fade=(1-smoothstep(.47,1.0,flame))*(1-smoothstep(.37,1.0,_Burn));
                half3 gold=lerp(half3(1.7,.86,.24),half3(1.1,.055,.006),smoothstep(.12,.67,flame));
                half3 heat=lerp(half3(.12,.89,1.8),gold,smoothstep(.01,.19,flame));
                half opacity=layer<.5?.44h:layer<1.5?.19h:.065h;
                half ripple=.52h+.48h*sin(4*a-p);
                half power=i.exposure*fade*opacity*(.45h+.8h*ripple);
                return half4(heat*power*1.65h,power*.78h);
            }
            ENDHLSL
        }
    }
}
