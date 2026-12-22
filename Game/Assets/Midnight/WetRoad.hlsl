#ifndef MIDNIGHT_WET_ROAD
#define MIDNIGHT_WET_ROAD
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

// Roads draw after everything else, so the finished street is available as an
// image. Reflections follow the mirrored view ray through that image until it
// meets a wall, sign, lantern or car.
float2 screenPoint(float4 clip)
{
    // The images use the same rows as the pixel position.
    float2 uv=clip.xy/clip.w*.5+.5;
#if UNITY_UV_STARTS_AT_TOP
    uv.y=1-uv.y;
#endif
    return uv;
}
float3 smear(float2 uv,float blur,float jitter)
{
    // Rough asphalt stretches a reflection vertically much more than sideways.
    float3 sum=0;
    float total=0;
    for(int i=-4;i<=4;i++)
    {
        float t=(i+jitter-.5)/4;
        float w=exp(-1.7*t*t);
        float2 at=uv+float2(t*blur*.045*(i&1?1:-1),t*blur);
        at=clamp(at,.002,.998);
        // Weight by brightness so a single lamp pixel cannot sparkle.
        float3 tap=min(SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture,sampler_LinearClamp,at,0).rgb,6);
        w/=1+luma(tap);
        sum+=tap*w;
        total+=w;
    }
    return sum/total;
}
float3 reflection(float3 p,float3 r,float rough,float2 pixel)
{
    float3 distant=sky(r);
    if(_MidnightDetail<.5) return distant;
    float jitter=frac(52.9829189*frac(dot(pixel,float2(.06711056,.00583715))));
    float4 origin=TransformWorldToHClip(p);
    float4 step4=mul(UNITY_MATRIX_VP,float4(r,0));
    float t=.22, last=0;
    float2 uv=0;
    bool hit=false;
    t*=1+.27*jitter;
    [loop] for(int i=0;i<30;i++)
    {
        float4 clip=origin+step4*t;
        if(clip.w<=.05) break;
        uv=screenPoint(clip);
        if(any(uv<0) || any(uv>1)) break;
        float depth=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
        float behind=clip.w-depth;
        if(behind>0)
        {
            // Refine, then reject a ray that only passed behind a thin object.
            float near=last,far=t;
            [loop] for(int k=0;k<5;k++)
            {
                float mid=(near+far)*.5;
                clip=origin+step4*mid;
                uv=screenPoint(clip);
                depth=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
                if(clip.w>depth) far=mid; else near=mid;
            }
            t=far;
            if(abs(clip.w-depth)<.35+.06*t) { hit=true;break; }
        }
        last=t;
        t*=1.29;
    }
    if(!hit)
    {
        // Nothing solid on the ray. Use the far view if it is still on screen.
        float4 clip=origin+step4*900;
        if(clip.w<=0) return distant;
        uv=screenPoint(clip);
        if(any(uv<0) || any(uv>1)) return distant;
        float depth=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
        if(depth<140) return distant;
        t=300;
    }
    float2 border=smoothstep(0,.09,uv)*smoothstep(0,.09,1-uv);
    float blur=rough*(.05+.24*saturate(t*.035));
    return lerp(distant,smear(uv,blur,jitter),border.x*border.y);
}

float marking(float delta,float halfSize,float footprint)
{
    float w=max(.002,footprint*.53);
    return (1-smoothstep(halfSize-w,halfSize+w,abs(delta)))*saturate(halfSize*1.85/w);
}

struct Pavement
{
    float3 albedo;
    float wet;    // depth of the water film
    float paint;  // lane marking coverage
    float shade;  // kerbs and barriers block the sky
    float steel;  // tram rails
};

Pavement asphalt(float3 p,float2 uv,float dist)
{
    Pavement s;
    bool tunnel=_Kind==15;
    bool market=_Kind==20 || _Kind==21;
    float2 q=p.xz;
    float x=abs(uv.x), z=uv.y;

    // Aggregate, old resurfacing cuts, sealed joints and stains in world space.
    float broad=noise(q*.29), mid=noise(q*2.7);
    float grit=gravel(q,dist);
    float2 cell=q/float2(7.4,11.2);
    float patch=hash(floor(cell));
    float2 cut=abs(frac(cell)-.5);
    float relaid=step(.80,patch);
    float seam=smoothstep(.491,.497,max(cut.x,cut.y))*relaid*(1-smoothstep(40,110,dist));
    float grey=.062*(.70+.34*broad+.22*mid+.95*(grit-.5));
    grey*=1-.15*relaid;
    grey*=1-.45*seam;

    // Tyres polish two bands in each lane and keep them drier.
    float laneWidth=market?3.6:6.5;
    float wheel=abs(frac((x-.12)/laneWidth)-.5);
    float track=_Kind==5 || _Kind==21?0:1-smoothstep(.05,.17,abs(wheel-.224));
    grey*=1-.15*track;
    if(_MidnightDetail>.5 && dist<70)
    {
        float2 t=q+float2(noise(q*1.6),noise(q*5.7))*.18;
        float split=abs(frac(t.x*.17+noise(t*.47)*.3)-.5);
        float crack=(1-smoothstep(.0008,.0042,split))*smoothstep(.56,.70,noise(q*.13+40));
        grey*=1-.5*crack*(1-smoothstep(16,60,dist));
    }
    s.albedo=grey*float3(1,.985,.96);

    // Water settles in shallow dips and along the gutters.
    float dip=noise(q*.115+7)*.58+noise(q*.41)*.42;
    float gutter=market?smoothstep(6.4,9,x)*.16:_Kind==5?0:smoothstep(10,13.6,x)*.16;
    float pool=smoothstep(.55,.71,dip+gutter-.05*track);
    s.wet=_MidnightWet*lerp(.40-.13*track,1,pool)*(tunnel?.10:1);

    s.paint=0;
    s.shade=1;
    s.steel=0;
    if(_Kind==21)
    {
        float outside=max(abs(uv.x),abs(uv.y))-9.2;
        float border=marking(outside,.175,fwidth(outside));
        float2 diagonal=float2(uv.x+uv.y,uv.y-uv.x)/3.68;
        float2 h=frac(diagonal+.5)-.5;
        float2 aa=fwidth(diagonal);
        float hatch=max(marking(h.x,.041,aa.x),marking(h.y,.041,aa.y));
        s.paint=max(border,hatch*step(outside,0))*(.70+.25*mid);
        s.albedo=lerp(s.albedo,float3(.52,.27,.045),s.paint);
    }
    else if(_Kind==5)
    {
        float radius=length(uv);
        float angle=atan2(uv.y,uv.x+.0001);
        float d=min(abs(radius-47),abs(radius-67));
        s.paint=marking(d,.13,fwidth(radius))*step(.46,frac(angle*9.5493))*(.62+.30*mid);
        s.albedo=lerp(s.albedo,.46,s.paint);
        s.shade=lerp(1,.55,smoothstep(97.4,100,radius));
    }
    else if(!market)
    {
        float lane=x-6.5;
        s.paint=marking(lane,.075,fwidth(x))*step(.54,frac(z/12))*(.62+.30*mid);
        s.albedo=lerp(s.albedo,.46,s.paint);
        s.shade=lerp(1,.45,smoothstep(12.3,14,x));
    }
    if(_Kind==11)
    {
        // Two tram tracks set in worn concrete slabs, 1.2 m between the rails.
        float foot=fwidth(uv.x);
        float off=abs(x-1.6);
        float slab=1-smoothstep(1.16-foot,1.16+foot,off);
        float joint=marking(abs(frac(z/2.6)-.5)*2.6,.022,fwidth(z))*slab;
        s.albedo=lerp(s.albedo,(.098+.040*mid+.060*(grit-.5))*float3(1,.97,.91),slab*.9);
        s.albedo*=1-.5*joint*(1-smoothstep(30,90,dist));
        s.steel=marking(off-.6,.042,foot);
        s.albedo=lerp(s.albedo,.010,marking(off-.530,.022,foot)*.8*(1-smoothstep(12,45,dist)));
        s.albedo=lerp(s.albedo,float3(.44,.42,.40),s.steel);
        s.wet=lerp(s.wet,.55,slab*.4);
    }
    s.wet*=1-.45*s.paint;
    return s;
}

float3 wetRoad(float3 p,float3 n,float3 v,float2 uv,float dist,float4 pixel)
{
    Pavement s=asphalt(p,uv,dist);
    float pool=saturate((s.wet-.45)*2);
    float fine=1-smoothstep(9,46,dist);
    // Stone texture breaks up the film. Standing water lies almost flat.
    float2 rubble=float2(noise(p.xz*7.1),noise(p.zx*7.1+31))-.5;
    if(_MidnightDetail>.5) rubble+=.8*(float2(noise(p.xz*23),noise(p.zx*23+17))-.5);
    // Beyond a few car lengths the texture is finer than a pixel. Blur instead.
    float bump=(.085*(1-pool)+.004)*fine;
    float3 bent=normalize(n+float3(rubble.x,0,rubble.y)*bump);
    float rough=lerp(.62,lerp(.36,.13,pool),saturate(s.wet*1.8));
    rough=min(.7,rough+(1-fine)*lerp(.15,.10,pool));

    Illumination lamps=cityLight(p,bent,v,rough,.03,false);
    float3 beams=headlights(p,n);
    float3 albedo=s.albedo*lerp(1,.44,s.wet*(1-s.paint));
    float3 c=albedo*(ambient(n)*s.shade+lamps.diffuse+beams*(1+1.3*s.paint));

    float3 r=reflect(-v,bent);
    r.y=max(r.y,.012);
    r=normalize(r);
    float facing=saturate(dot(bent,v));
    float mirror=.030+.970*pow(1-facing,4.6);
    float film=saturate(s.wet*1.3)*lerp(.78,1.15,pool);
    mirror*=film*lerp(1,.80,rough);
    // Wheels keep the tram rails polished, so they catch every sign.
    mirror=lerp(mirror,.34+.6*pow(1-facing,2.5),s.steel);
    rough=lerp(rough,.16,s.steel);
    // The image already contains most lamps, so keep the direct glint modest.
    c+=lamps.gloss*lerp(.10,1,film)*(_MidnightDetail>.5?.42:.85);
    [branch] if(mirror>.004) c=c*(1-mirror)+reflection(p,r,rough,pixel.xy)*mirror*s.shade;

    if(_MidnightFootprint.w>0)
    {
        // The space under the car is dark. Tail lamps and underglow stay close.
        float3 delta=p-_MidnightFootprint.xyz;
        float3 f=_MidnightDirection.xyz;
        float along=dot(delta,f), across=dot(delta.xz,float2(f.z,-f.x));
        float2 q=abs(float2(across,along));
        float depth=abs(delta.y-f.y*along);
        float contact=1-smoothstep(.5,1.18,depth);
        float2 edge=q-float2(_MidnightDirection.w-.06,_MidnightFootprint.w-.42);
        float d=length(max(edge,0))+min(0,max(edge.x,edge.y));
        c*=1-.94*contact*(1-smoothstep(-.42,.36,d));
        c+=_MidnightLight.rgb*contact*.42*exp2(-4.6*abs(d-.06))*(.45+s.wet);
        float cone=saturate(1-abs(q.x-.55)/(1.0+.24*q.y));
        float back=-along-_MidnightFootprint.w;
        c+=float3(.115,.0035,.004)*contact*cone*step(0,back)*exp2(-.85*max(back,0));
    }
    if(_MidnightDetail>.5 && dist<150)
    {
        float4 cars[3]={_PaceA,_PaceB,_PaceC};
        for(int j=0;j<3;j++)
        {
            float3 rel=p-cars[j].xyz;
            if(dot(cars[j],cars[j])==0 || abs(rel.y)>1.4 || dot(rel.xz,rel.xz)>30) continue;
            float2 f=float2(sin(cars[j].w),cos(cars[j].w));
            float along=dot(rel.xz,f);
            float2 q=abs(float2(dot(rel.xz,float2(f.y,-f.x)),along));
            float2 edge=q-float2(.76,1.72);
            float d=length(max(edge,0))+min(0,max(edge.x,edge.y));
            c*=1-.94*(1-smoothstep(-.42,.36,d));
            float back=-along-2.14;
            c+=float3(.115,.0035,.004)*saturate(1-abs(q.x-.55)/(1.0+.24*q.y))*step(0,back)*exp2(-.85*max(back,0));
        }
    }
    return c;
}
#endif
