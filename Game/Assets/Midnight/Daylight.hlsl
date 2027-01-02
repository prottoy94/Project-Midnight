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

// Rotate successive cloud layers to keep the grain out of alignment with
// the streets. The broad shape is also sampled towards the sun for shade.
float cloudMass(float2 q)
{
    float2 r=float2(.8*q.x-.6*q.y,.6*q.x+.8*q.y);
    return .56*noise(q)+.28*noise(r*2.16+7.1)+.16*noise(q*4.91+12.4);
}
float3 coastalClouds(float3 ray,float height,float3 colour,float3 fire,float gap,out float veil)
{
    float storm=_MidnightSky.y;
    float2 drift=_Time.y*(1-_MidnightStill)*float2(.004,-.0013);
    float2 plane=ray.xz/(.10+height);
    float2 q=plane*1.42+drift+GetCameraPositionWS().xz*.00038;
    // High cirrus stretched along the wind, well above the puffy layer.
    float2 sweep=plane*float2(.92,4.6)+drift*1.7;
    sweep.y+=noise(sweep*.52)*1.2;
    float wisp=smoothstep(.50,.79,cloudMass(sweep));
    colour=lerp(colour,fire*.86,wisp*.22*smoothstep(.07,.36,height)*(1-storm));
    float2 curl=float2(noise(q*3.3+14),noise(q.yx*3.7))-.5;
    q+=curl*.17;
    float mass=cloudMass(q);
    float detail=noise(q*10.3+drift)*.53+noise(q.yx*24.7)*.31+noise(q*54.3)*.16;
    float bank=mass+(detail-.5)*.19;
    float edge=.515+.066*_MidnightSky.x-.22*storm;
    veil=smoothstep(edge-.039,edge+.054,bank)*smoothstep(.022,.14,height);
    float facing=mass-cloudMass(q+_HarbourSun.xz*.16);
    float sunward=saturate(.54+facing*3.4+.55*(detail-.5));
    float silver=1-smoothstep(edge+.012,edge+.19,bank);
    float3 shade=lerp(float3(.29,.40,.55),float3(.18,.115,.20),_HarbourLight.w);
    float3 cloud=shade+fire*(.13+.51*sunward+silver*(.31+1.15*exp(-3*gap)));
    cloud=lerp(cloud,float3(.29,.36,.45)*(.44+.46*sunward+.29*silver),storm);
    return lerp(colour,cloud,veil*.97);
}

float3 sunlightSky(float3 ray,bool detailed)
{
    float height=saturate(ray.y);
    float3 rim=horizonLight(ray);
    float3 deep=lerp(float3(.018,.125,.40),float3(.042,.068,.19),_HarbourLight.w);
    float storm=_MidnightSky.y;
    float3 colour=lerp(rim,lerp(deep,float3(.115,.155,.205),storm),1-exp(-height*5.1));
    float gap=distance(ray,_HarbourSun.xyz);
    float3 fire=lerp(float3(1,.88,.63),float3(1,.44,.12),_HarbourLight.w);
    float veil=0;
    if(detailed) colour=coastalClouds(ray,height,colour,fire,gap,veil);
    float glow=.36*exp(-3.9*gap)+.87*exp(-21*gap)+2.5*exp(-68*gap);
    float disk=1-smoothstep(.013,.0148,gap);
    colour+=(fire*glow+float3(10,8,5)*disk)*(1-.95*veil)*(1-storm)*smoothstep(-.05,.025,_HarbourSun.y);
    if(height<.22)
    {
        float2 dir=ray.xz/max(.01,length(ray.xz));
        float ridge=.035+noise(dir*7)*.091+noise(dir*28)*.025+.023*dir.y;
        float hill=.016+noise(dir*14)*.057+noise(dir*48)*.013;
        float cuts=0, fold=.5;
        if(detailed)
        {
            cuts=.009*(noise(dir*74)-.5)+.004*(noise(dir*162)-.5);
            float2 spur=dir*34+height*float2(11,-14);
            fold=noise(spur)*.67+noise(spur*2.8)*.33;
        }
        float3 farTone=rim*float3(.50,.60,.73)*(.89+.24*fold);
        float3 nearTone=rim*float3(.28,.41,.51)*(.80+.42*fold);
        // Each foot disappears into its own bank of haze.
        farTone=lerp(farTone,rim*.86,saturate((ridge-height)*7));
        nearTone=lerp(nearTone,rim*float3(.43,.50,.60),saturate((hill-height)*16));
        colour=lerp(colour,farTone,(1-smoothstep(ridge-.0018,ridge,height-cuts))*(1-storm));
        colour=lerp(colour,nearTone,(1-smoothstep(hill-.0014,hill,height+cuts*.62))*(1-storm));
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
