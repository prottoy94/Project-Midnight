#ifndef MIDNIGHT_CITY_NOISE
#define MIDNIGHT_CITY_NOISE
// Shared by the colour and depth passes, so cut-outs match in both.
float hash(float2 p)
{
    float3 v=frac(p.xyx * float3(.1031,.1030,.0973));
    v+=dot(v,v.yzx+33.33);
    return frac((v.x+v.y)*v.z);
}
float noise(float2 p)
{
    float2 a=floor(p), b=frac(p);
    b=b*b*(3-2*b);
    return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),
        lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
}

// Crowns carry their direction from the middle of the tree in the UVs.
float3 crownNormal(float2 raw)
{
    float g=raw.x-8,e=raw.y;
    return float3(cos(e)*cos(g),sin(e),cos(e)*sin(g));
}
// Small leaves with the same size in every direction.
float leafGrain(float3 p)
{
    float g=noise(p.xz*7.3+p.y*float2(5.1,-6.3))*.5+noise(p.yx*float2(9.1,6.7)+p.z*float2(3.7,-5.2))*.5;
    return saturate((g-.5)*1.7+.5);
}
float leafPattern(float2 raw,float3 p,float dist)
{
    float near=1-smoothstep(30,90,dist);
    return noise(float2(raw.x*5.1,raw.y*4.3)+p.y*.31)*.62+lerp(.19,leafGrain(p)*.38,near);
}
// The hem of a conifer branch. X runs round the trunk and Y from the hem to the tip.
float needles(float2 raw)
{
    float up=raw.y>-.5?(raw.y+.1)/.85:(raw.y+1.1)/.6;
    return up-noise(float2(raw.x*9,1.7))*.30-noise(float2(raw.x*27,4.2))*.14;
}
#endif
