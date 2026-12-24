#ifndef MIDNIGHT_NIGHT_WEATHER
#define MIDNIGHT_NIGHT_WEATHER

// CityWeather.cs sets these numbers once a frame. With the "Wet streets" numbers
// (.72, 760 m and zeros) every surface looks the way it did before weather existed.
float _MidnightWet;    // 0 dry, .72 damp with puddles, 1 running water
float4 _MidnightAir;   // haze in metres, light it carries, height of the cloud, drifting banks
float4 _MidnightSky;   // open sky, low cloud, veil over the mountains, unused
float4 _MidnightRain;  // share of drops falling, clock in seconds, wet cars, rings in puddles
float4 _MidnightTunnel; // where the tunnel roof starts and ends, in metres along its road

// Roofs near the camera that keep the rain off: the flyover, the tunnel and the garage.
float4 _RoofA[12],_RoofB[12]; // one end, height of the underside in y, half width in w
float _RoofCount;
bool covered(float3 p)
{
    int count=(int)_RoofCount;
    [loop] for(int i=0;i<count;i++)
    {
        float2 a=_RoofA[i].xz, d=_RoofB[i].xz-a;
        float t=dot(p.xz-a,d)/dot(d,d);
        if(abs(t-.5)>.54 || p.y>lerp(_RoofA[i].y,_RoofB[i].y,t)) continue;
        if(distance(p.xz,a+d*t)<_RoofA[i].w) return true;
    }
    return false;
}

// Share of the light from a surface that reaches the eye through the haze.
float airThrough(float3 p,float dist)
{
    float x=dist/_MidnightAir.x;
    [branch] if(_MidnightAir.w>0)
    {
        // Mist drifts past in banks. Far away they blend into one.
        float bank=noise(p.xz*.017+_MidnightRain.y*float2(.031,.022));
        x*=lerp(1,.50+.98*bank,_MidnightAir.w*exp(-dist/170));
    }
    float clear=exp(-pow(x,1.35));
    [branch] if(p.y>_MidnightAir.z)
    {
        // The upper floors of a tower stand in the cloud.
        float rise=max(1,p.y-GetCameraPositionWS().y);
        clear*=exp(-dist*(p.y-_MidnightAir.z)/rise*.020);
    }
    return clear;
}

// Every drop starts a ring that widens and fades. XY tilt the water, Z is the splash.
float3 ripples(float2 q)
{
    float3 sum=0;
    int layers=_MidnightDetail>.5?3:1;
    [loop] for(int i=0;i<layers;i++)
    {
        float2 g=q*(2.3+.8*i)+float2(13.7,5.1)*i;
        float2 id=floor(g), f=frac(g)-.5;
        float seed=hash(id+31.7*i);
        float t=_MidnightRain.y*(1.25+.5*frac(seed*7.31))+seed*9;
        float turn=floor(t);
        t-=turn;
        float2 key=id+float2(turn*1.71,turn*2.37)+i;
        if(hash(key+9.2)>_MidnightRain.w) continue;
        float2 away=f-(float2(hash(key),hash(key.yx+5.3))-.5)*.34;
        float r=length(away);
        float w=(r-t*.33)*30;
        float swell=sin(w)*exp(-w*w*.22)*(1-t)*(1-t);
        sum.xy+=away/max(r,.02)*swell;
        sum.z+=(1-smoothstep(.010,.034,r))*exp(-t*17);
    }
    return sum;
}

// How far rain has taken a surface beyond the damp look of "Wet streets".
float soaking() { return saturate((_MidnightWet-.72)*3.572); }

// Water on a car body. Beads stand on flat panels and run down the upright ones.
// Each size fades before it gets smaller than a few pixels.
float3 beaded(float3 p,float3 n,float dist)
{
    float texel=dist*2/(abs(UNITY_MATRIX_P._m11)*_ScaledScreenParams.y);
    [branch] if(texel>.0135) return n;
    float3 q=mul(UNITY_MATRIX_I_M,float4(p,1)).xyz, m=mul((float3x3)UNITY_MATRIX_I_M,n), a=abs(m);
    float2 uv=a.y>.6?q.xz:a.x>a.z?q.zy:q.xy;
    float3 ex=a.y>.6||a.x<=a.z?float3(1,0,0):float3(0,0,1), ey=a.y>.6?float3(0,0,1):float3(0,1,0);
    float2 tilt=0;
    float run=a.y>.6?0:_MidnightRain.y*.05;
    for(int i=0;i<2;i++)
    {
        float cells=i?31:57;
        float2 g=(uv+float2(0,run*(1+i)))*cells*(a.y>.6?float2(1,1):float2(1,.55))+i*7.7;
        float2 id=floor(g);
        float seed=hash(id);
        float2 f=frac(g)-.5-(float2(seed,hash(id+3.1))-.5)*.4;
        float r=length(f)/(.14+.19*frac(seed*13.1));
        tilt+=f/max(length(f),.02)*(1-smoothstep(.55,1,r))*r*step(a.y>.6?.58:.38,frac(seed*5.7))*(1-smoothstep(.13,.40,texel*cells));
    }
    return normalize(n+mul((float3x3)UNITY_MATRIX_M,ex*tilt.x+ey*tilt.y)*(a.y>.6?.20:.36)*_MidnightRain.z);
}
#endif
