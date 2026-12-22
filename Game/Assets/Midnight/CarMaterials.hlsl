#ifndef MIDNIGHT_CAR_MATERIALS
#define MIDNIGHT_CAR_MATERIALS

// Everything on a car except its paint. The vertex alpha matches the Coat list in
// CarShape.cs. The material tint gives wheels and calipers their colour. On the
// body its red channel lights the stop lamps and green seats the driver.

// What polished bodywork sees at street level: lit shop fronts about 11 m away,
// a few windows above them, then the wet road. The picture slides as the car moves.
float3 streetMirror(float3 p,float3 r)
{
    float flat=max(.03,length(r.xz));
    float2 wall=p.xz+r.xz/flat*11;
    float up=.7+r.y/flat*11;
    float blur=max(.18,fwidth(up)*1.5);
    float shop=smoothstep(.2-blur,.3+blur,up)*(1-smoothstep(3.3-blur,3.5+blur,up));
    float open=smoothstep(.36,.52,noise(wall*.37));
    float3 c=float3(1,.86,.68)*shop*(.22+1.9*open);
    // Sign band over the shops, then rooms with their lights on.
    c+=lerp(float3(.9,.35,.45),float3(.35,.75,.85),noise(wall*.21+9))*
        smoothstep(3.6,3.8+blur,up)*(1-smoothstep(4.3,4.5+blur,up))*.9;
    float2 room=float2(dot(wall,float2(.31,.27)),up*.31);
    float2 cell=abs(frac(room)-.5);
    float lit=step(.70,hash(floor(room)))*smoothstep(.42,.34,max(cell.x,cell.y));
    c+=float3(1,.82,.60)*lit*step(4.7,up)*smoothstep(26,10,up)*smoothstep(1.1,.3,blur)*.55;
    return c*.68+.10*exp(-4*abs(r.y));
}

// Small number plates. Each digit is a 3 by 5 grid stored as 15 bits.
float plateText(float2 at,int model)
{
    static const uint digit[10]={31599,11415,29671,29647,23497,31183,31215,29257,31727,31695};
    float2 grid=floor(float2(at.x/.0142+9.5,at.y/.0142+2.5));
    if(any(grid<0) || grid.x>18 || grid.y>4) return 0;
    uint2 cell=uint2(grid);
    uint number=model==0?70316u:model==1?28409u:51827u,column=cell.x&3u;
    if(column==3u) return 0;
    for(uint k=cell.x>>2;k<4u;k++) number/=10u;
    return (digit[number%10u]>>(cell.y*3u+2u-column))&1u;
}

// Distance to a rounded shape along the view ray, or a large number for a miss.
float egg(float3 o,float3 d,float3 c,float3 r,inout float3 n)
{
    float3 q=(o-c)/r,e=d/r;
    float a=dot(e,e),b=dot(q,e),k=b*b-a*(dot(q,q)-1);
    if(k<0) return 99;
    float t=(-b-sqrt(k))/a;
    if(t<0) return 99;
    n=(q+e*t)/r;
    return t;
}

// Looks through the tinted glass at seats, dashboard and driver.
float3 cabin(float3 world,float3 v,float3 layout)
{
    float3 o=TransformWorldToObject(world);
    float3 d=TransformWorldToObjectDir(-v);
    float roof=layout.x*1.275,seat=layout.y*2.008-1;
    float best=6;
    float3 colour=0,n=0;
    int rows=layout.z>.5?2:1;
    for(int row=0;row<rows;row++)
        for(int s=-1;s<=1;s+=2)
        {
            float3 at=float3(s*.35,roof-.52,seat-row*.86),q=0;
            float t=egg(o,d,at,float3(.24,.33,.11),q);
            if(t<best) { best=t;n=q;colour=.10; }
            t=egg(o,d,at+float3(0,.355,-.02),float3(.125,.085,.055),q);
            if(t<best) { best=t;n=q;colour=.10; }
        }
    if(_BaseColor.g>.5)
    {
        // Right-hand drive, as in both cities.
        float3 q=0,at=float3(.35,roof-.215,seat+.12);
        float t=egg(o,d,at,float3(.115,.14,.135),q);
        if(t<best) { best=t;n=q;colour=float3(.55,.56,.58);if(q.z>3.6 && abs(o.y+d.y*t-at.y)<.045) colour=.02; }
        t=egg(o,d,at+float3(0,-.30,.02),float3(.225,.20,.13),q);
        if(t<best) { best=t;n=q;colour=float3(.24,.05,.045); }
    }
    float deck=(roof-.40-o.y)/min(d.y,-.001);
    if(d.y<0 && deck>0 && deck<best && o.z+d.z*deck>seat+.62) { best=deck;n=float3(0,1,0);colour=.035; }
    if(best>5.5) return d.y>-.12?.5*skyGlow(-v):.006;
    float3 side=normalize(n);
    return colour*(.12+.10*side.y+.10*saturate(dot(side,-d)));
}

void carMaterial(float3 p,float3 v,float4 finish,inout Material m,inout float retro)
{
    int coat=(int)floor(finish.a*255+.5);
    float3 tint=_BaseColor.rgb;
    bool high=_MidnightDetail>.5;
    m.glow=0;
    if(coat==1)
    {
        m.albedo=.004;
        m.rough=.07;
        m.f0=.045;
        m.mirror=1.15;
        m.glow=high?cabin(p,v,finish.rgb)*.75:0;
    }
    else if(coat==2)
    {
        m.albedo=.010;
        m.rough=.20;
        m.f0=.05;
        m.mirror=1.5;
    }
    else if(coat==3) { m.albedo=.014;m.rough=.85; }
    else if(coat==4) { m.albedo=.14;m.rough=.24;m.f0=.55;m.mirror=1; }
    else if(coat==5) { m.albedo=.2;m.glow=float3(1,.95,.86)*(high?8:3); }
    else if(coat==6) { m.albedo=.22;m.rough=.2;m.f0=.05;m.mirror=1; }
    else if(coat==7) { m.albedo=.1;m.glow=float3(.50,.004,.003); }
    else if(coat==8)
    {
        // Dark red lens until the driver brakes.
        m.albedo=float3(.16,.008,.008);
        m.rough=.16;
        m.f0=.05;
        m.mirror=.8;
        m.glow=lerp(float3(.14,.004,.004),float3(high?2.8:1.6,.030,.020),tint.r);
    }
    else if(coat==9) { m.albedo=float3(.45,.18,.02);m.rough=.3;m.glow=float3(.30,.11,.01); }
    else if(coat==10) { m.albedo=float3(.22,.01,.01);m.rough=.3;retro=6; }
    else if(coat==11)
    {
        // Yellow rear plate, as in Hong Kong, with a small lamp over it.
        float3 o=TransformWorldToObject(p);
        float ink=plateText(float2(o.x,o.y-finish.r*.255),(int)round(finish.g*255));
        m.albedo=lerp(float3(.52,.33,.035),.012,ink);
        m.rough=.5;
        m.glow=m.albedo*.10;
        retro=.6;
    }
    else if(coat==12) { m.albedo=.019;m.rough=.70; }
    else if(coat==13) { m.albedo=tint*.40;m.rough=.28;m.f0=.30*luma(tint)+.06;m.mirror=1; }
    else if(coat==14) { m.albedo=.13;m.rough=.36;m.f0=.38;m.mirror=.5; }
    else if(coat==15) { m.albedo=tint*.75;m.rough=.4; }
}
#endif
