Shader "Meridian/Morning Star" {
Properties { _MainTex("Atmosphere",2D)="white"{} _Day("Light",Float)=1 }
SubShader {
Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
Cull Off ZWrite Off
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma multi_compile_instancing
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
float _Day;
float _Orbit;
struct attrs { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct OUT { UNITY_VERTEX_OUTPUT_STEREO float4 clip:SV_POSITION; float3 d:TEXCOORD0; };
OUT vert(attrs incoming) {
    OUT o;
    UNITY_SETUP_INSTANCE_ID(incoming);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.clip=TransformObjectToHClip(incoming.vertex.xyz);
    o.d=incoming.vertex.xyz;
    return o;
}

// A stationary field on the unit sphere. Each point fades before reaching
// its cell edges, including at the poles and across all six skybox faces.
half Starlight(float3 d) {
    float3 p=d*141.0;
    float3 delta=frac(p)-.5;
    float seed=frac(52.982*frac(dot(floor(p),float3(.06711,.00584,.75488))));
    half magnitude=saturate((seed-.9375)*16);
    float3 footprint=fwidth(p);
    float width=.027+min(.13,.108*dot(footprint,footprint));
    half core=saturate(1-dot(delta,delta)/width);
    return core*core*magnitude*magnitude*(.022/width);
}

half4 frag(OUT i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 d=normalize(i.d);
    // Apparent radius 76.5 degrees. The tangent crosses the forward rose
    // window at +18 degrees and the lab's starboard bay at +30 degrees.
    const float3 axis=float3(.633139,-.629738,.450073);
    const float3 east=float3(.579388,0,-.815052);
    const float3 north=float3(.513269,.776808,.364863);
    const float tangent=.233445;
    float facing=dot(d,axis);
    float altitude=tangent-facing;
    float aa=clamp(.5*fwidth(altitude),.00055,.006);

    // Stereographic cap. Only the cloud part of the existing painting is
    // sampled. Reserve its painted horizon so there is only one silhouette.
    float2 p=float2(dot(d,east),dot(d,north))*(1.268494/(1+max(facing,.23)));
    // Place the spiral at +19.5 degrees through the lab bay, above its sill
    // even with a floor-level eye on the centreline of the habitat.
    float2 uv=float2(.475,.299)+p*(float2(.282,.329)+float2(p.x*p.x,p.y)*float2(.158,.067));
    // Very slow advection beneath the limb. A second, wind-sheared
    // sample adds high cloud streaks without moving the stereo horizon.
    float2 wind=float2(.012,-.004)*_Orbit;
    float2 upper=float2(.45,.31)+p*float2(.46,.71)-wind*1.6;
    upper.x+=.034*sin(15*p.y+3*p.x+_Orbit*.42);
    half3 clouds=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+wind).rgb;
    half3 veil=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,clamp(upper,.08,.87)).rgb;
    half ridges=dot(veil,half3(.51,.37,.12))-.44;
    // High sulphur cloud crests catch the sun above cool violet troughs.
    half crest=smoothstep(.02,.31,ridges);
    half trough=smoothstep(.04,.36,-ridges);
    clouds=max(half3(0,0,0),clouds*(1+clamp(ridges,-.34,.39)*.55));
    clouds+=crest*half3(.087,.053,.016)+trough*half3(.009,.012,.046);
    clouds=lerp(clouds,clouds*half3(1.16,.89,.74),saturate(.3*_Orbit));

    // Direction back to the warm key in TerminusLighting.LightDeck.
    float sunDot=dot(d,float3(.495911,.615661,.612399));
    float angle2=max(0,2-2*sunDot);
    half daylight=lerp(.57,1.16,saturate(_Day));
    half light=saturate(.28+.72*sunDot);
    half3 planet=clouds*lerp(half3(.48,.40,.55),half3(1.11,1.08,1.01),light)*daylight;
    half3 space=half3(.00012,.00022,.00065)+Starlight(d)*half3(.82,.88,1);

    // Slant paths through the cloud tops grow longest at the tangent.
    // A thin warm rim sits inside a broader blue-green scattering layer.
    half haze=exp2(-abs(altitude)*36);
    half rim=exp2(-abs(altitude)*189);
    planet=lerp(planet,half3(.97,.63,.27)*daylight*(.19+.81*light),haze*.77);
    space+=half3(.034,.195,.227)*haze*(.22+.78*light)*daylight;
    half3 colour=lerp(planet,space,smoothstep(-aa,aa,altitude));
    colour+=half3(1.32,1.04,.49)*rim*(.09+.91*light)*daylight;

    float discAA=max(.000004,.5*fwidth(angle2));
    half disc=1-smoothstep(.000042-discAA,.000042+discAA,angle2);
    half glare=.0019/(angle2*(1+7*angle2)+.0029);
    colour+=half3(1,.758,.435)*daylight*(glare+disc*2.8);
    return half4(colour,1);
}
ENDHLSL
}
}
}
