#ifndef MIDNIGHT_NIGHT_LIGHT
#define MIDNIGHT_NIGHT_LIGHT

// One light model for every surface. CityLamps.cs records each street lamp,
// shop front and large sign, then sorts them into a map of 20 m squares. A
// pixel only reads the lamps listed for its own square, so the whole city is
// lit without any per-frame work on the CPU.
float4 _MidnightFootprint;  // player centre, half length
float4 _MidnightDirection;  // player heading, half track
float4 _MidnightLight;      // underglow
float4 _PaceA,_PaceB,_PaceC; // centre and yaw of the rivals, or of the nearest traffic
float4 _PaceSpan[3];         // traffic: half width, half height and half length, then how far it has faded in
float _MidnightDetail;      // 1 on High
float _MidnightFlash;       // added to the player's headlights while they flash
float4 _LampMap;            // origin x and z, squares per metre, lamps are present
float4 _LampSize;           // columns, rows, one texel of _LampRest
TEXTURE2D_FLOAT(_LampCells);
TEXTURE2D(_LampRest);       // 5 by 5 points a full square: light of the lamps it had no room for, ground height in A
TEXTURE2D_FLOAT(_LampList);
#if defined(_SCREEN_SPACE_OCCLUSION)
TEXTURE2D_X(_ScreenSpaceOcclusionTexture);
#endif

#include "NightWeather.hlsl"
#include "Daylight.hlsl"

// Fine stone texture. Fades out before it becomes smaller than a pixel.
float gravel(float2 p,float dist)
{
    float coarse=1-smoothstep(10,42,dist), close=1-smoothstep(3,13,dist);
    return .5+(noise(p*31)-.5)*.62*coarse+(noise(p.yx*83+7)-.5)*.62*close;
}
float luma(float3 c) { return dot(c,float3(.2126,.7152,.0722)); }

// The palette leans towards navy. Real concrete, steel and stone are close to grey.
float3 natural(float3 c,float keep) { return lerp(luma(c).xxx,c,keep); }
// Only the blue shades lose colour. Painted awnings and timber keep theirs.
float3 weathered(float3 c)
{
    float blue=saturate((c.b-max(c.r,c.g))/max(c.b,.001)*2.6);
    return natural(c,lerp(.82,.22,blue));
}

// City glow sits near the horizon and fades into a dark, neutral night.
// 1 when the camera is up in North Crest, far from the street light.
float mountains() { return smoothstep(2420,3080,GetCameraPositionWS().z); }
// How freely the moon shines: fully on a dry night, a little less on a damp one, not at all under low cloud.
float moonOpen() { return max(saturate(_MidnightSky.x),.72)*(1-saturate(_MidnightSky.y))*(1-daylight()); }
float3 skyGlow(float3 view)
{
    float3 c=lerp(float3(.066,.053,.049),float3(.040,.048,.064),saturate(view.z*.5+.5));
    // The Cyberpunk District colours its own air: magenta to the south and west, teal to the north and east.
    // From afar it is a violet glow over the sea.
    float neon=_MidnightSky.w;
    float2 way=float2(-2560,-2130)-GetCameraPositionWS().xz;
    float far=length(way), towards=saturate(dot(view.xz,way)/max(far,1));
    c+=float3(.040,.012,.058)*pow(towards,22)*(1-neon)*saturate(1.12-far/6500);
    return lerp(c,lerp(float3(.082,.030,.074),float3(.020,.068,.084),saturate(dot(view.xz,float2(.72,.69))*.62+.5)),neon*.88);
}
// Flat glass passes stars=0. One star would cover many of its pixels and flicker.
float3 nightSky(float3 view,float stars)
{
    float wild=mountains();
    float up=view.y;
    float3 glow=skyGlow(view)*lerp(1,float3(.72,.88,1.12),wild);
    float3 c=lerp(float3(.0042,.0060,.0115)+float3(.0012,.0042,.0110)*wild,glow,exp(-max(up,0)*lerp(4.6,8.4,wild)));
    float2 plane=view.xz/(.17+abs(up));
    float bank=noise(plane*.9)+.5*noise(plane*2.3)+.25*noise(plane*5.9);
    float cover=smoothstep(.70,1.28,bank)*smoothstep(.015,.17,up)*(1-_MidnightSky.x)*(1-.58*wild);
    c=lerp(c,lerp(glow*.62+float3(.0045,.0055,.008),float3(.019,.026,.041),wild),cover*.78);
    [branch] if(_MidnightSky.w>.01)
    {
        // Low smoke over the Cyberpunk District, lit from below by its signs.
        float smoke=smoothstep(.50,1.30,bank)*smoothstep(.0,.20,up);
        float3 lit=lerp(float3(.105,.022,.074),float3(.014,.070,.090),smoothstep(.36,.62,noise(plane*.42+11)));
        c=lerp(c,lit*(.30+.95*smoke),_MidnightSky.w*(.30+.55*smoke));
        cover=max(cover,_MidnightSky.w*(.55+.4*smoke));
    }
    float star=hash(floor(plane*230));
    // In the mountains the street light is far away: more stars, and a pale band across the sky.
    float river=0;
    [branch] if(wild*stars>.01 && up>0)
    {
        float d=dot(view,float3(-.813,.279,-.511));
        float dust=noise(view.xz*5.3+view.y*3.1)*.62+noise(view.xz*17+view.y*11)*.38;
        river=exp(-d*d*36)*(.30+1.15*dust)*(1-.62*exp(-pow((d+.03+.13*(dust-.5))*13,2)));
        c+=float3(.0145,.0160,.0225)*river*wild*saturate(up*5-.1)*(1-cover);
    }
    float bright=frac(star*7919);
    c+=step(lerp(.9988,.9966-.0022*river,wild*stars),star)*lerp(.05+.16*bright,.045+.42*pow(bright,5),wild)*saturate(up*lerp(3,5,wild)-.25)*(1-cover)*stars;
    float moon=distance(view,normalize(float3(.34,.29,1)));
    float seas=.72+.28*noise(view.xy*190);
    c+=float3(1.5,1.44,1.3)*seas*(1-smoothstep(.0125,.0137,moon))*(1-.6*cover);
    c+=float3(.050,.056,.066)*exp(-19*moon)*(1-.4*cover);
    // Moonlight in the clear mountain air.
    c+=float3(.021,.029,.045)*wild*(1-_MidnightSky.y)*exp(-2.7*moon)*saturate(up*6+.4);
    // Low cloud holds the light of the streets below. At the horizon it meets the haze.
    [branch] if(_MidnightSky.y>0)
    {
        float3 deck=glow*.62*_MidnightAir.y*lerp(1,.46,saturate(up*1.7))*lerp(1,.62+.44*bank,smoothstep(.02,.22,up));
        c=lerp(c,deck,_MidnightSky.y);
    }
    // Mountain silhouettes, continuous in world direction.
    float2 dir=view.xz/max(.01,length(view.xz));
    float ridge=.035+noise(dir*7)*.091+noise(dir*28)*.025+.023*dir.y;
    c=lerp(c,glow*.42+float3(.001,.002,.005),(1-smoothstep(ridge-.0025,ridge,up))*(1-_MidnightSky.z));
    float hill=.016+noise(dir*14)*.057+noise(dir*48)*.013;
    return lerp(c,glow*.20+float3(.001,.0015,.003),(1-smoothstep(hill-.002,hill,up))*(1-_MidnightSky.z));
}
float3 sky(float3 view,float stars=1,bool detailed=false)
{
    float day=daylight();
    [branch] if(day>=1) return sunlightSky(view,detailed);
    float3 c=nightSky(view,stars);
    [branch] if(day>0) c=lerp(c,sunlightSky(view,detailed),day);
    return c;
}
float3 haze(float3 view)
{
    float3 air=skyGlow(view)*.62*_MidnightAir.y*lerp(1,float3(.66,.90,1.24),mountains()*(1-_MidnightSky.y));
    air=lerp(air,lerp(float3(.008,.009,.012),air*.8,_MidnightSky.y),saturate(-view.y*3));
    float low=lerp(.54,.91,smoothstep(.00,.2,view.y));
    return lerp(air,horizonLight(view)*lerp(low,.83,_MidnightSky.y),daylight());
}

float3 ambient(float3 n)
{
    // Street light bounced from the ground, then the dim sky above.
    float3 c=lerp(float3(.108,.093,.082),float3(.088,.099,.126)*(1+.16*_MidnightSky.y),n.y*.5+.5);
    c=lerp(c,lerp(float3(.112,.074,.108),float3(.078,.100,.134),n.y*.5+.5),_MidnightSky.w);
    float3 fill=lerp(float3(.27,.23,.205),float3(.44,.56,.76),n.y*.5+.5);
    fill*=lerp(1,float3(.76,.57,.56),_HarbourLight.w*(1-_MidnightSky.y));
    return lerp(c,fill,daylight());
}

// A soft shadow of one car body for one lamp. The box follows the car's
// heading, and the edge blurs as the shadow travels away from it.
float carShadow(float3 rel,float2 f,float3 size,float3 l)
{
    float2 s=float2(f.y,-f.x);
    float3 o=float3(dot(rel.xz,s),rel.y,dot(rel.xz,f));
    float3 d=float3(dot(l.xz,s),l.y,dot(l.xz,f));
    d+=float3(abs(d.x)<.001,abs(d.y)<.001,abs(d.z)<.001)*.002;
    float3 inv=1/d;
    float3 mid=-o*inv, reach=abs(inv)*size;
    float enter=max(mid.x-reach.x,max(mid.y-reach.y,mid.z-reach.z));
    float leave=min(mid.x+reach.x,min(mid.y+reach.y,mid.z+reach.z));
    float soft=.16+.10*max(enter,0);
    return smoothstep(-soft,soft*2.4,leave-enter)*step(.02,leave);
}

struct Material
{
    float3 albedo;
    float3 glow;
    float rough;
    float f0;
    float mirror; // strength of the sky and street reflection
};
struct Illumination { float3 diffuse; float3 gloss; };

Illumination lampLight(float3 p,float3 n,float3 v,float rough,float f0,bool onCar)
{
    Illumination o;
    o.diffuse=0;
    o.gloss=0;
    if(_LampMap.w<.5) return o;
    float2 place=(p.xz-_LampMap.xy)*_LampMap.z;
    int2 cell=int2(floor(place));
    if(any(cell<0) || cell.x>=(int)_LampSize.x || cell.y>=(int)_LampSize.y) return o;
    // Lamps that found no room in this square arrive together as one soft light.
    float2 tiles=LOAD_TEXTURE2D_LOD(_LampCells,int2(cell.x*6+5,cell.y),0).xy;
    // From 42 m the long list is not worth its time. The short one with its own soft light
    // adds up to the same brightness. Whole squares change over, so both always match.
    float2 off=(cell+.5)/_LampMap.z+_LampMap.xy-GetCameraPositionWS().xz;
    bool fine=_MidnightDetail>.5 && dot(off,off)<42*42;
    int tile=(int)(fine?tiles.x:tiles.y);
    [branch] if(tile>=0)
    {
        float2 spot=float2(tile&127,tile>>7)*5+.5+(place-cell)*4;
        float4 rest=SAMPLE_TEXTURE2D_LOD(_LampRest,sampler_LinearClamp,spot*_LampSize.zw,0);
        o.diffuse=rest.rgb*exp2(-.18*max(0,abs(p.y-rest.a)-3));
    }

    // How far this point lies from the four edges of its square, 1 from 6 m.
    float2 low=(place-cell)/(_LampMap.z*6), high=1/(_LampMap.z*6)-low;
    float4 gap=saturate(float4(low.x,high.x,low.y,high.y));
    gap*=gap*(3-2*gap);
    float4 corner=max(gap.xyxy,gap.zzww);

    // Only cars close to this pixel can shade it.
    float4 cars[4]={float4(_MidnightFootprint.xyz,0),_PaceA,_PaceB,_PaceC};
    float3 player=float3(_MidnightDirection.w+.04,.42,max(.1,_MidnightFootprint.w-.14));
    int shades=0;
    if(!onCar)
    {
        float3 g=p-_MidnightFootprint.xyz;
        if(_MidnightFootprint.w>0 && dot(g,g)<150) shades=1;
        if(_MidnightDetail>.5)
            for(int j=1;j<4;j++)
            {
                g=p-cars[j].xyz;
                float span=_PaceSpan[j-1].z;
                if(dot(cars[j],cars[j])>0 && dot(g,g)<150+6*span*span) shades|=1<<j;
            }
    }

    // Car paint and glass are smooth enough to show a lamp as a small point.
    float a=max(onCar?.006:.022,rough*rough);
    float a2=a*a;
    // Flat car windows show each lamp at about its real size, with no wide glow.
    float trim=onCar && rough<.09?5000:0;
    float nv=max(.06,dot(n,v));
    int rows=fine?3:2;
    [loop] for(int r=0;r<rows;r++)
    {
        float4 set=LOAD_TEXTURE2D_LOD(_LampCells,int2(cell.x*6+(rows>2?r:3+r),cell.y),0);
        [loop] for(int k=0;k<4;k++)
        {
            int id=(int)set[k], edges=id>>15;
            if(id<0) return o;
            id&=32767;
            int2 at=int2((id&1023)*2,id>>10);
            float4 pos=LOAD_TEXTURE2D_LOD(_LampList,at,0);
            float3 l=pos.xyz-p;
            float d2=dot(l,l);
            float fade=saturate(1-d2*d2/(pos.w*pos.w*pos.w*pos.w));
            if(fade<=0) continue;
            // Many lamps of a square do not reach this pixel, so their colour is only read now.
            float4 tone=LOAD_TEXTURE2D_LOD(_LampList,at+int2(1,0),0);
            l*=rsqrt(max(d2,.0001));
            fade*=fade;
            float e=fade/(d2+.6);
            if(tone.a>0)
            {
                float level=smoothstep(-5.2,-3.2,p.y-(pos.y-tone.a));
                // Light returned by the street fills walls, ceilings and car sides.
                o.diffuse+=tone.rgb*fade*level*(.70-.30*n.y)*.045/(d2*.25+14);
                // Street lantern. Its optics push light along the road, it never
                // shines upwards, and it stops at the deck below it.
                e*=smoothstep(.02,.24,l.y)*lerp(1,2.6,saturate((.96-l.y)*1.7));
                e*=level;
            }
            if(e<=.00002) continue;
            float nl=dot(n,l);
            // Signs and shop windows are broad, so they wrap around corners.
            float facing=tone.a>0?saturate(nl):saturate(nl*.8+.2);
            [branch] if(shades!=0)
            {
                float open=1;
                [loop] for(int c=0;c<4;c++)
                {
                    if((shades&(1<<c))==0) continue;
                    float2 f=c==0?normalize(_MidnightDirection.xz+float2(0,.00001)):float2(sin(cars[c].w),cos(cars[c].w));
                    float4 span=_PaceSpan[max(c,1)-1];
                    bool racer=span.z==0;
                    float3 size=c==0?player:racer?float3(.87,.42,1.98):span.xyz;
                    float3 rel=p-cars[c].xyz-float3(0,size.y-.06,0);
                    open*=1-.93*(racer?1:span.w)*carShadow(rel,f,size,l);
                }
                e*=open;
            }
            float3 light=tone.rgb*e;
            o.diffuse+=light*facing;
            if(nl>0)
            {
                float3 h=normalize(l+v);
                float nh=saturate(dot(n,h));
                float q=nh*nh*(a2-1)+1;
                float spread=a2/(3.14159*q*q)*exp(-(1-nh)*trim);
                float mask=.5/max(.02,lerp(2*nl*nv,nl+nv,a));
                float fres=f0+(1-f0)*pow(1-saturate(dot(l,h)),5);
                float shine=min(9,nl*spread*mask*fres);
                // The next square may have had no room for this lamp, so its shine fades out before the edge.
                [branch] if(edges>0)
                {
                    float4 share=min((edges&int4(1,2,4,8))!=0?gap:(float4)1,(edges&int4(16,32,64,128))!=0?corner:(float4)1);
                    shine*=min(min(share.x,share.y),min(share.z,share.w));
                }
                o.gloss+=light*shine;
            }
        }
    }
    return o;
}

Illumination cityLight(float3 p,float3 n,float3 v,float rough,float f0,bool onCar)
{
    float power=streetPower();
    Illumination o=(Illumination)0;
    [branch] if(power>0)
    {
        o=lampLight(p,n,v,rough,f0,onCar);
        o.diffuse*=power;
        o.gloss*=power;
    }
    float nl=saturate(dot(n,_HarbourSun.xyz));
    [branch] if(nl>0 && _HarbourLight.x>0)
    {
        float3 direct=_HarbourLight.rgb*(nl*sunVisibility(p));
        o.diffuse+=direct;
        float nh=saturate(dot(n,normalize(v+_HarbourSun.xyz)));
        float a=max(.004,rough*rough*rough*rough);
        float d=1-(1-a)*nh*nh;
        o.gloss+=direct*min(2.5,f0*a/(d*d*3.14159));
    }
    return o;
}

// Dipped headlights with a cutoff just below the lamp height.
float3 headlight(float3 p,float3 n,float3 lamp,float3 f,float power)
{
    float3 rel=p-lamp;
    float along=dot(rel,f);
    if(along<.12 || along>95) return 0;
    float across=max(0,abs(dot(rel.xz,normalize(float2(f.z,-f.x))))-.5);
    float rise=(rel.y-f.y*along)/along;
    float width=.42+.27*along;
    float beam=exp2(-1.9*across*across/(width*width));
    beam*=lerp(.06,1,smoothstep(.045,-.012,rise))*smoothstep(-.62,-.13,rise);
    float facing=.17+.83*saturate(-dot(n,rel)/max(.01,length(rel)));
    return float3(1,.93,.80)*power*beam*facing/(1+.0105*along*along)*smoothstep(95,55,along);
}
float3 headlights(float3 p,float3 n)
{
    if(streetPower()<=0 && _MidnightFlash<=0) return 0;
    float3 light=0;
    if(_MidnightFootprint.w>0)
        light=headlight(p,n,_MidnightFootprint.xyz+_MidnightDirection.xyz*_MidnightFootprint.w+float3(0,.27,0),
            _MidnightDirection.xyz,6.8+_MidnightFlash);
    if(_MidnightDetail>.5)
    {
        float4 cars[3]={_PaceA,_PaceB,_PaceC};
        for(int j=0;j<3;j++)
        {
            float3 g=p-cars[j].xyz;
            if(dot(cars[j],cars[j])==0 || dot(g,g)>3600) continue;
            float3 f=float3(sin(cars[j].w),0,cos(cars[j].w));
            float4 span=_PaceSpan[j];
            light+=headlight(p,n,cars[j].xyz+f*(span.z>0?span.z:2.12)+float3(0,.27,0),f,span.z>0?4*span.w:5);
        }
    }
    return light*max(streetPower(),saturate(_MidnightFlash));
}

// Corner darkening from the depth image. High only.
float occlusion(float4 pixel)
{
#if defined(_SCREEN_SPACE_OCCLUSION)
    float2 uv=GetNormalizedScreenSpaceUV(pixel);
    return SAMPLE_TEXTURE2D_X(_ScreenSpaceOcclusionTexture,sampler_LinearClamp,uv).x;
#else
    return 1;
#endif
}
#endif
