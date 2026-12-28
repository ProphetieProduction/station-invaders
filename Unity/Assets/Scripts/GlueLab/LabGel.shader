Shader "StationInvaders/LabGel"
{
    Properties
    {
        _Color("Tint", Color) = (0.77,0.87,0.96,0.41)
        _Membrane("Living membrane", Float) = 0
        _Nucleus("Inner volume", Float) = 0
        _Tendon("Elastic strand", Float) = 0
        _Eye("First person", Float) = 0
        _LifeFlow("Living shelter", Vector) = (0,0,0,0)
        _Current("Stored charge", Vector) = (0,0,0,0)
        _Jet("Exhaust and heat", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float4 _Color;
            float _Membrane;
            float _Eye;
            float _Tendon;
            float _Nucleus;
            float4 _LifeFlow;
            float4 _Jet;
            float4 _Current;
            struct attrs { float4 vertex:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { UNITY_VERTEX_OUTPUT_STEREO  float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; };
            Varyings vert(attrs incoming) {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(incoming);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 vertex=incoming.vertex; float3 normal=incoming.normal;
                
                o.world = TransformObjectToWorld(vertex.xyz);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                return o;
            }
            half4 frag(Varyings i, bool front : SV_IsFrontFace):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                // A view inside clear gel has no air/skin interface across
                // the floor. Only local chemical emissions reach the eye.
                bool inside = _Membrane > .5 && _Eye > .01;
                if (!front && !inside) discard;
                float3 n = normalize(i.normal);
                float3 eye = GetCameraPositionWS() - i.world;
                float3 v = normalize(eye);
                float facing = saturate(abs(dot(n,v)));
                float rim = (1-facing)*(1-facing);
                // The skin brightens on the side facing a source of life.
                // Use the same world normal for the inner and outer membrane.
                half lightward=saturate(dot(n,_LifeFlow.xyz));
                half3 returnGlow=half3(.87h,.52h,.14h)*(_LifeFlow.w*.55h)
                    +half3(.34h,.84h,.49h)*(lightward*lightward*1.65h);
                // A moving hot meniscus, anchored to the skin, leaves the
                // centre of the binocular field clear during acceleration.
                half heat=0;
                if(_Jet.w>0)
                {
                    float vent=dot(n,_Jet.xyz);
                    float flow=vent*13+_Jet.w*5+n.x*3;
                    heat=_Jet.w*smoothstep(-.58,.94,vent)*(.74+.26*sin(flow));
                    returnGlow+=heat*half3(1.45h,.38h,.048h);
                }
                if(_Current.x+_Current.y>0)
                {
                    float phase=n.y*11+n.z*6+_Current.z*2;
                    float channel=abs(n.x+.23*sin(phase)+.07*sin(3*phase+n.z));
                    half filament=1-smoothstep(.014,.09,channel);
                    returnGlow+=half3(.075h,.54h,1.0h)*(_Current.x*(.38h+filament*1.8h)+_Current.y*.24h);
                }
                if (inside)
                {
                    float3 ray = mul((float3x3)UNITY_MATRIX_V,-v);
                    float perimeter=smoothstep(.51,.82,max(abs(ray.x),abs(ray.y)));
                    float glow=saturate(max(returnGlow.r,max(returnGlow.g,returnGlow.b)));
                    float a=perimeter*glow*.42;
                    if(!front)return half4(returnGlow,a*_Eye);
                    if(_Eye>.999)discard;
                }

                Light key=GetMainLight();
                float3 r=reflect(-v,n);
                float3 l=key.direction;
                float ndl=dot(n,l);
                float wrap=saturate((ndl+.58)/1.58);
                half3 ambient=clamp(SampleSH(n),.05,.82);
                // Thickness through a convex, water-rich surface. Attenuation
                // follows the chord, with warm wrap from the far side.
                float thickness=facing*(2-facing);
                float3 absorb=exp2(-thickness*float3(1.72,.68,.29));
                float scatter=saturate(-ndl*.72+.28)*(.32+.68*thickness);
                float fresnel=.024+.976*rim*rim*(1-facing);
                float grazing=smoothstep(.06,.38,facing);
                float keySpot=pow(saturate(dot(r,l)),74);
                float skylight=smoothstep(.42,.94,r.y);
                float stripe=1-smoothstep(.018,.105,abs(dot(r,float3(.66,.24,-.71))-.18));
                float secondary=pow(saturate(dot(r,normalize(float3(-.41,.79,.45)))),18);
                float satin=.16*skylight+.86*stripe*skylight+.67*keySpot+.35*secondary;

                if(_Nucleus>.5)
                {
                    // Draw the inner mesh before the membrane, including the
                    // smaller inset lobes of the authored meridional profile.
                    float3 q=TransformWorldToObject(i.world);
                    float wave=sin(q.x*9+q.y*6+sin(q.z*7+_Time.y*.8)+_Time.y*1.35);
                    float pulse=.5+.5*sin(_Time.y*3.3);
                    half3 deep=half3(.043,.085,.25);
                    half3 ember=lerp(half3(.39,.16,.21),half3(1,.58,.225),wrap);
                    half3 seed=lerp(deep,ember,smoothstep(.19,.95,facing));
                    seed+=half3(.26,.12,.038)*(.65+.35*pulse)*(.5+.5*wave)*thickness;
                    seed+=half3(.33,.57,.74)*(rim*.6+satin*.22);
                    return half4(seed,.58+.33*thickness);
                }

                half3 edge=lerp(half3(.085,.165,.34),half3(.35,.77,.87),wrap);
                half3 color=_Color.rgb*(.28+.34*ambient+.44*wrap)*absorb
                    +half3(.29,.19,.245)*scatter+edge*(.13+.33*fresnel);
                color=lerp(edge*.48,color,grazing);
                color+=half3(.85,.955,1)*satin+returnGlow;
                float opacity=min(.84,_Color.a+.39*fresnel+.08*thickness+.42*satin);
                if(_Tendon>.5)
                {
                    // A dark absorption band, a narrow reflected strip and a
                    // transmitted centre keep the tube legible against both
                    // bright enamel and unlit recesses at grazing incidence.
                    float silk=1-smoothstep(.045,.155,abs(facing-.34));
                    float ridge=1-smoothstep(.04,.21,abs(n.y-.68));
                    float light=saturate(.72*silk+.53*ridge+.68*satin);
                    half3 tint=lerp(half3(.014,.039,.093),half3(.114,.38,.49),wrap*thickness);
                    color=lerp(tint,half3(.57,.88,1),light)+.085*scatter;
                    opacity=clamp(_Color.a+.49*(1-grazing)+.28*light+.13*rim,.32,.91)
                        *smoothstep(.105,.36,length(eye));
                }
                if(inside)opacity*=1-_Eye;
                return half4(color, opacity);
            }
            ENDHLSL
        }
    }
}
