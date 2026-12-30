#ifndef MIDNIGHT_NORTH_WATER
#define MIDNIGHT_NORTH_WATER
// North Crest: the lake and its stream, the falls, and the mist that lies over them.
float4 _MidnightVale; // height of the lake, thickness of the mist, place of the pavilion
static const float3 MoonWay=normalize(float3(.34,.29,1));

// Moonlight on land, trees and rock. It comes in a little higher than the moon stands,
// so that the slopes catch it as well as the cliffs.
float3 moonShade(float3 p,float3 n)
{
    float lit=saturate(dot(n,normalize(float3(.34,.62,1)))*.86+.14);
    return float3(.170,.215,.300)*lit*smoothstep(2700,3350,p.z)*moonOpen();
}

// Kind.r holds the depth, kind.g the white water and kind.a is 1 where the water runs.
float3 openWater(float3 p,float3 v,float2 uv,float4 kind,float dist,float4 pixel)
{
    float time=_Time.y*(1-_MidnightStill);
    float depth=kind.r*4, white=kind.g;
    bool runs=kind.a>.5;
    float2 q=runs?float2(uv.x,uv.y-time*lerp(1.1,3.4,white)):p.xz;
    // Long, low waves far out and small ripples close to the eye.
    float fine=1-smoothstep(30,210,dist), broad=1-smoothstep(260,900,dist);
    float2 a=q*.17+time*float2(.050,.034), b=q.yx*.71-time*float2(.12,.08), c=q*2.6+time*float2(.31,-.22);
    float3 lean=0;
    lean.xz+=(float2(noise(a),noise(a.yx+31))-.5)*.026*broad;
    lean.xz+=(float2(noise(b),noise(b.yx+17))-.5)*.034*(.25+.75*fine);
    lean.xz+=(float2(noise(c),noise(c.yx+53))-.5)*.030*fine;
    if(runs) lean.xz*=2.6+3.4*white;
    float splash=0;
    [branch] if(_MidnightRain.w>.01 && dist<40)
    {
        float3 ring=ripples(p.xz)*(1-smoothstep(16,40,dist));
        lean.xz+=ring.xy*.13;
        splash=ring.z;
    }
    float3 n=normalize(float3(0,1,0)+lean);
    float rough=.045+.11*smoothstep(60,600,dist)+.22*white+.05*_MidnightRain.w;

    // Clear water over a dark bed. The shallows show pebbles.
    float clear=exp(-max(depth,0)*.85);
    float3 bed=float3(.052,.048,.036)*(.55+.9*noise(p.xz*3.1));
    float3 body=lerp(float3(.0055,.0145,.0185),bed,clear);
    Illumination lamps=cityLight(p,n,v,max(rough,.16),.03,false);
    float3 beams=headlights(p,n);
    float3 col=body*(ambient(n)+lamps.diffuse+beams);
    col+=lamps.diffuse*float3(.010,.022,.026)*(1-clear);
    col+=lamps.gloss*.55;

    float3 r=reflect(-v,n);
    r.y=max(r.y,.012);
    r=normalize(r);
    // Small waves turn part of the water towards the eye, so a lake mirrors more than flat glass.
    float edge=runs?.022+.978*pow(1-saturate(dot(n,v)),5):.045+.955*pow(1-saturate(dot(n,v)),3.4);
    col=col*(1-edge)+reflection(p,r,rough,pixel.xy,edge<.08)*edge;

    // The moon draws a path of broken light across the lake. It is widest near the eye.
    float open=moonOpen();
    [branch] if(!runs && open>.01)
    {
        float2 to=-v.xz/max(.001,length(v.xz)), way=normalize(MoonWay.xz);
        float down=saturate(v.y), aside=to.x*way.y-to.y*way.x;
        float path=exp(-aside*aside/pow(.030+.23*down,2))*step(0,dot(to,way))*exp(-pow((down-.20)/.25,2))*smoothstep(0,.02,down);
        float2 g=float2(dot(p.xz,float2(way.y,-way.x)),dot(p.xz,way));
        float broken=noise(float2(g.x*.42+time*.21,g.y*1.55-time*.55))*.55+noise(float2(g.x*1.35-time*.3,g.y*4.7-time*1.2))*.45;
        float spark=lerp(smoothstep(.50,.80,broken),.24,smoothstep(150,620,dist));
        col+=float3(.80,.90,1.05)*path*spark*1.25*open;
        // A breath of moonlight on the whole surface.
        col+=float3(.0045,.0078,.0125)*open*(.55+.9*noise(p.xz*.045+time*.02));
    }

    // Foam in the stream and a thin wet line along the shore.
    float torn=noise(q*float2(1.5,.55))*.62+noise(q*float2(4.7,1.9))*.38;
    float foam=runs?smoothstep(.80-.48*white,1.06-.44*white,torn+.18*(1-saturate(depth*1.4))):0;
    if(!runs) foam=.35*smoothstep(.42,.05,depth)*smoothstep(.35,.75,noise(p.xz*1.3+time*.16));
    col=lerp(col,float3(.40,.44,.47)*(ambient(n)+lamps.diffuse+beams)+float3(.020,.026,.034)*open,saturate(foam)*.88);
    return col+(lamps.diffuse*.35+.010)*splash;
}

// Water that falls down the cliff. The same pattern cuts the ragged gaps in CutRails.
void fallingWater(float3 p,float2 uv,float4 kind,inout Material m)
{
    float body=curtain(uv), torn=body+kind.g*.42;
    float bright=smoothstep(.62,1.12,torn);
    m.albedo=lerp(float3(.27,.34,.40),float3(.84,.89,.93),bright);
    m.rough=.9;
    // Moonlight and the light that passes from drop to drop.
    m.glow=float3(.050,.066,.090)*(.42+1.25*bright)*(1+.35*smoothstep(20,75,uv.y))*(.45+.55*moonOpen());
}

// A layer of mist that is thickest on the lake and thins out with height. From the
// crest road it looks like a sea with the lanterns glowing through it.
float3 vale(float3 c,float3 p,float3 v,float dist)
{
    if(_MidnightVale.y<=0 || p.z<3470) return c;
    const float high=21;
    float eye=GetCameraPositionWS().y;
    float a=max(0,p.y-_MidnightVale.x)/high, b=max(0,eye-_MidnightVale.x)/high;
    float mean=abs(a-b)<.02?exp(-a):(exp(-a)-exp(-b))/(b-a);
    float tau=_MidnightVale.y*mean*dist;
    if(tau<.004) return c;
    float time=_Time.y*(1-_MidnightStill);
    float over=saturate((eye-_MidnightVale.x-20)/70);
    float drift=noise(p.xz*.0098+time*float2(.011,.004))*.58+noise(p.xz*.027-time*float2(.013,.009))*.29+noise(p.xz*.071+time*.02)*.13;
    tau*=lerp(.7+.6*drift,.10+2.5*smoothstep(.30,.74,drift),over);
    tau*=smoothstep(3470,3620,p.z)*(1-smoothstep(1250,1520,p.x));
    float moon=saturate(dot(-v,MoonWay));
    float open=moonOpen();
    // The tops of the banks catch the moon, and the hollows between them stay dark.
    float crown=smoothstep(.34,.72,drift);
    float3 tone=lerp(float3(.052,.060,.074),lerp(float3(.062,.080,.112),float3(.128,.156,.200),crown),open)*(.72+.42*drift)*(.7+.3*_MidnightAir.y);
    tone+=float3(.110,.128,.155)*pow(moon,4)*open*(.5+crown);
    // Lanterns and floodlights colour the mist around them.
    float2 hall=p.xz-_MidnightVale.zw, foot=p.xz-float2(-612,3556);
    tone+=float3(1,.60,.28)*(.34*exp(-dot(hall,hall)/2100)+.055*exp(-dot(hall,hall)/42000));
    tone+=float3(.70,.84,1)*.30*exp(-dot(foot,foot)/2600);
    tone=lerp(tone,horizonLight(-v)*(.54+.48*crown),daylight());
    return lerp(c,tone,1-exp(-tau));
}
#endif
