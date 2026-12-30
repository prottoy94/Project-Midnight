#ifndef MIDNIGHT_DAYLIGHT
#define MIDNIGHT_DAYLIGHT

float4 _HarbourSun;      // direction towards the sun, daylight
float4 _HarbourLight;    // direct irradiance, warmth
float4 _HarbourScatter;  // samples, density per metre, tunnel openness, shadow reach
float daylight() { return _HarbourSun.w*_HarbourScatter.z; }
float streetPower()
{
    return 1-smoothstep(.3,1,daylight())*(1-.17*_MidnightSky.y);
}
float3 horizonLight(float3 ray)
{
    float toward=saturate(dot(ray.xz,_HarbourSun.xz)*.5+.5);
    float3 copper=lerp(float3(.39,.29,.43),float3(1.40,.47,.18),toward*toward);
    float3 rim=lerp(float3(.55,.76,.96),copper,_HarbourLight.w);
    return lerp(rim,float3(.37,.44,.52),_MidnightSky.y*.91);
}
float3 sunlightSky(float3 ray,bool detailed)
{
    float height=saturate(ray.y);
    float3 rim=horizonLight(ray);
    float3 deep=lerp(float3(.023,.16,.53),float3(.042,.068,.19),_HarbourLight.w);
    float storm=_MidnightSky.y;
    float3 colour=lerp(rim,lerp(deep,float3(.115,.155,.205),storm),1-exp(-height*5.1));
    float gap=distance(ray,_HarbourSun.xyz);
    float3 fire=lerp(float3(1,.88,.63),float3(1,.44,.12),_HarbourLight.w);
    float veil=0;
    if(detailed)
    {
        // Two wind speeds, with the smaller curls catching the last low light.
        float2 q=ray.xz/(.085+height)*1.65;
        float2 drift=_Time.y*(1-_MidnightStill)*float2(.005,.0018);
        q+=drift;
        float bank=noise(q)*.54+noise(q*2.17+7)*.26+noise(q*5.21+drift)*.13+noise(q*12.3)*.07;
        float edge=.52+.085*_MidnightSky.x-.24*storm;
        veil=smoothstep(edge-.06,edge+.105,bank)*smoothstep(.015,.14,height);
        float silver=1-smoothstep(edge,edge+.22,bank);
        float3 cloud=lerp(float3(.49,.60,.76),float3(.28,.15,.23),_HarbourLight.w);
        cloud+=fire*(.38+.86*exp(-3*gap))*silver;
        cloud=lerp(cloud,float3(.32,.38,.45)*(.54+.62*silver),storm);
        colour=lerp(colour,cloud,veil*.94);
    }
    float glow=.36*exp(-3.9*gap)+.87*exp(-21*gap)+2.5*exp(-68*gap);
    float disk=1-smoothstep(.013,.0148,gap);
    colour+=(fire*glow+float3(10,8,5)*disk)*(1-.95*veil)*(1-storm)*smoothstep(-.05,.025,_HarbourSun.y);
    if(height<.22)
    {
        float2 dir=ray.xz/max(.01,length(ray.xz));
        float ridge=.035+noise(dir*7)*.091+noise(dir*28)*.025+.023*dir.y;
        float hill=.016+noise(dir*14)*.057+noise(dir*48)*.013;
        colour=lerp(colour,rim*float3(.63,.68,.79),(1-smoothstep(ridge-.0025,ridge,height))*(1-storm));
        colour=lerp(colour,rim*float3(.43,.50,.60),(1-smoothstep(hill-.002,hill,height))*(1-storm));
    }
    return colour;
}

#if defined(_MAIN_LIGHT_SHADOWS)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
// Single orthographic map. Hardware comparison filters the edge of each shadow.
float sunSample(float3 at)
{
    return SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture,sampler_LinearClampCompare,at);
}
float sunVisibility(float3 p)
{
    float3 d=p-GetCameraPositionWS();
    float reach=_HarbourScatter.w;
    float fade=smoothstep(.48,1,dot(d,d)/(reach*reach));
    if(fade>=1) return 1;
    float3 at=mul(_MainLightWorldToShadow[0],float4(p,1)).xyz;
    return lerp(sunSample(at),1,fade);
}

// Integrate single scattering in the light volume between the eye and the
// actual fragment. This also stops at wet roads drawn after the depth copy.
float3 shafts(float3 ray,float dist,float2 pixel)
{
    int count=(int)_HarbourScatter.x;
    if(count==0 || _HarbourLight.x<=.001) return 0;
    float reach=min(_HarbourScatter.w*.64,dist);
    float stride=reach/count;
    float jitter=frac(52.9829189*frac(dot(pixel,float2(.06711056,.00583715))));
    float3 eye=GetCameraPositionWS();
    float3 pos=mul(_MainLightWorldToShadow[0],float4(eye,1)).xyz;
    float3 stepUV=mul((float3x3)_MainLightWorldToShadow[0],ray)*stride;
    pos+=stepUV*jitter;
    float sum=0;
    [loop] for(int k=0;k<count;k++)
    {
        float t=(k+jitter)*stride;
        // Haze is concentrated near the street and attenuates along the ray.
        sum+=sunSample(pos)*rcp(1+t*(.013+.048*abs(ray.y)));
        pos+=stepUV;
    }
    float mu=saturate(dot(ray,_HarbourSun.xyz));
    float phase=.28+.16/(1.12-mu);
    return _HarbourLight.rgb*(_HarbourScatter.y*phase*stride*sum);
}
#else
float sunVisibility(float3 p) { return 1; }
float3 shafts(float3 ray,float dist,float2 pixel) { return 0; }
#endif
#endif
