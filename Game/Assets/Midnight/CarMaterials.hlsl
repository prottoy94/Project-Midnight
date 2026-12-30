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
float plateText(float2 at,uint number)
{
    static const uint digit[10]={31599,11415,29671,29647,23497,31183,31215,29257,31727,31695};
    float2 grid=floor(float2(at.x/.0142+9.5,at.y/.0142+2.5));
    if(any(grid<0) || grid.x>18 || grid.y>4) return 0;
    uint2 cell=uint2(grid);
    uint column=cell.x&3u;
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
// Rows is 0 where a wall stands right behind the driver.
float3 cabin(float3 world,float3 v,float roof,float seat,int rows,bool driver,float person=-1)
{
    float3 o=TransformWorldToObject(world);
    float3 d=TransformWorldToObjectDir(-v);
    float best=6;
    float3 colour=0,n=0;
    for(int row=0;row<max(rows,1);row++)
        for(int s=-1;s<=1;s+=2)
        {
            float3 at=float3(s*.35,roof-.52,seat-row*.86),q=0;
            float t=egg(o,d,at,float3(.24,.33,.11),q);
            if(t<best) { best=t;n=q;colour=.10; }
            t=egg(o,d,at+float3(0,.355,-.02),float3(.125,.085,.055),q);
            if(t<best) { best=t;n=q;colour=.10; }
        }
    if(person>=0)
    {
        // Somebody on the way home, in everyday clothes.
        float3 q=0,at=float3(.35,roof-.30,seat+.13);
        float t=egg(o,d,at,float3(.078,.115,.098),q);
        if(t<best)
        {
            float3 on=o+d*t-at;
            best=t;n=q;
            float3 skin=lerp(float3(.20,.11,.065),float3(.42,.27,.19),frac(person*5.3));
            colour=on.z>.012 && on.y<.050-.02*frac(person*17)?skin:.018;
        }
        t=egg(o,d,at+float3(0,-.36,-.02),float3(.205,.255,.125),q);
        if(t<best) { best=t;n=q;colour=.03+.20*float3(frac(person*7.1),frac(person*11.7),frac(person*19.3)); }
    }
    else if(driver)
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
    if(best>5.5) return d.y>-.12 && rows>0?.5*skyGlow(-v):.006;
    float3 side=normalize(n);
    return colour*(.12+.10*side.y+.10*saturate(dot(side,-d)));
}

// Paint. _Second holds the livery's colour and its number, _State the finish and the size of the car.
float strip(float v,float a,float b,float w) { return saturate((v-a)/w+.5)*saturate((b-v)/w+.5); }
float livery(float3 p,float3 n)
{
    float3 o=TransformWorldToObject(p),d=abs(TransformWorldToObjectDir(n));
    float3 w=min(fwidth(o)+.0008,.08);
    float along=o.z/_State.y;
    float flank=smoothstep(.45,.62,d.x),upper=1-smoothstep(.72,.84,d.x);
    int kind=(int)(_Second.a+.5);
    // Two broad stripes from the nose over the roof to the tail.
    if(kind==1) return strip(abs(o.x),.070,.235,w.x)*upper;
    if(kind==2)
    {
        // Three leaning bars on the door, each narrower than the one before.
        float q=o.z-o.y*.62,b=w.z+w.y;
        return max(max(strip(q,.18,.56,b),strip(q,-.06,.10,b)),strip(q,-.20,-.13,b))*flank*saturate((_State.z*.60-o.y)/w.y+.5);
    }
    if(kind==3)
    {
        // The lower half changes colour, with a fine line above the cut.
        float cut=_State.z*.36+.035*_State.z*along;
        return max(1-saturate((o.y-cut)/w.y+.5),strip(o.y,cut+.022,cut+.034,w.y));
    }
    if(kind==4)
    {
        // Six-sided tiles that grow together towards the tail.
        float2 q=d.y>max(d.x,d.z)?float2(abs(o.x),o.z):d.x>d.z?float2(o.y,o.z):float2(abs(o.x),o.y);
        float at=d.z>max(d.x,d.y)?sign(o.z):along;
        q/=.105;
        float2 r=float2(1,1.7320508),h=r*.5,a=q-r*floor(q/r)-h,c=q-h-r*floor((q-h)/r)-h;
        float2 g=dot(a,a)<dot(c,c)?a:c,id=q-g;
        float edge=max(dot(abs(g),float2(.5,.8660254)),abs(g.x));
        float size=saturate(.35-at*1.05+(hash(floor(id*2+.5))-.5)*.75);
        return size<=.02?0:1-smoothstep(-1,1,(edge-size*.53)/max(w.y+w.z,.01)*.105);
    }
    if(kind==5)
    {
        // A swell that rises over the rear wheel, with two loose lines riding on it.
        float rise=smoothstep(.55,-.75,along);
        float top=_State.z*(.10+.42*rise)+(.045*sin(o.z*3.1+.6)+.020*sin(o.z*7.3+2))*(.5+rise);
        float f=max(1-saturate((o.y-top)/w.y+.5),strip(o.y,top+.030,top+.052,w.y));
        return max(f,strip(o.y,top+.080+.02*sin(o.z*2),top+.092+.02*sin(o.z*2),w.y));
    }
    // One wide stripe off the middle and a thin one beside it.
    return max(strip(o.x,-.50,-.17,w.x),strip(o.x,-.135,-.105,w.x))*upper;
}

void carPaint(float3 p,float3 n,float3 v,float3 base,float dist,inout Material m,inout float3 dye)
{
    int finish=(int)(_State.x+.5);
    float turned=saturate(dot(n,v));
    [branch] if(_Second.a>.5) base=lerp(base,_Second.rgb,livery(p,n));
    // Flake paint darkens as the panel turns away. Clear coat on top.
    m.albedo=base*.40*lerp(.22,1,saturate(turned*1.1));
    m.rough=.12;
    m.f0=.055;
    m.mirror=2.1;
    if(finish==1)
    {
        // Coarse flakes: bright where the panel faces you, dark at the edges, with single sparks close up.
        float3 cell=floor(TransformWorldToObject(p)*310);
        float spark=step(.90,hash(cell.xy+cell.z*float2(7.3,3.1)))*(1-smoothstep(4,13,dist));
        m.albedo=base*(.60*lerp(.10,1,turned*turned)+.55*spark*turned);
        m.f0=.095;
        m.mirror=1.75;
    }
    else if(finish==2)
    {
        // The colour leans towards its neighbour on the wheel at the edges.
        float shift=smoothstep(.28,.95,1-turned);
        float3 other=base*.55+base.gbr*.42+luma(base)*.18;
        m.albedo=lerp(base*.46,other*.52,shift)*lerp(.40,1,turned);
        m.f0=.085;
        m.mirror=1.8;
    }
    else if(finish==3)
    {
        m.albedo=base*.47*lerp(.55,1,turned);
        m.rough=.47;
        m.mirror=.38;
    }
    else if(finish==4)
    {
        m.albedo=base*.035;
        m.rough=.07;
        m.f0=.80;
        m.mirror=1.15;
        dye=lerp(1,base/max(.05,max(base.r,max(base.g,base.b))),.78);
    }
}

void carMaterial(float3 p,float3 v,float4 finish,float3 tint,inout Material m,inout float retro)
{
    int coat=(int)floor(finish.a*255+.5);
    bool high=_MidnightDetail>.5;
    m.glow=0;
    if(coat==1)
    {
        m.albedo=.004;
        m.rough=.07;
        m.f0=.045;
        m.mirror=1.15;
        m.glow=high?cabin(p,v,finish.r*1.275,finish.g*2.008-1,finish.b>.5?2:1,tint.g>.5)*.75:0;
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
        int model=(int)round(finish.g*255);
        float ink=plateText(float2(o.x,o.y-finish.r*.51),model==0?70316u:model==1?28409u:model==2?51827u:model==3?36174u:model==4?84250u:19603u);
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

// ---- The city's own traffic ----------------------------------------------------
// TrafficShapes.cs builds one mesh for a whole vehicle. _BaseColor is its paint, _Second its
// other colour with a random number in alpha. _State holds wheel turn, steering, brake and
// indicators: -1 left, 1 right, 2 both.

// Letters of the same 3 by 5 grid. 0 is empty, 1 to 26 are A to Z, 27 to 36 are digits.
uint glyph(uint id)
{
    static const uint face[37]={0,11245,27566,14627,27502,31143,31140,14699,23533,29847,4714,23469,18727,24429,24573,11114,27556,11097,27565,
        14478,29842,23407,23402,23421,23213,23186,29351,31599,11415,29671,29647,23497,31183,31215,29257,31727,31695};
    return face[min(id,36u)];
}
float letter(uint id,float2 q)
{
    if(any(q<0) || q.x>=3 || q.y>=5) return 0;
    uint2 c=uint2(q);
    return (glyph(id)>>(c.y*3u+2u-c.x))&1u;
}
// Amber dots that spell the route and where it goes.
float3 routeSign(float2 uv,bool wide,float seed,inout Material m)
{
    float2 size=wide?float2(43,8):float2(18,7);
    float2 q=uv*size,cell=floor(q);
    float2 at=cell-float2(wide?2:3,wide?2:1);
    uint route=2u+(uint)(seed*88);
    float ink=0;
    // Night routes start with an N.
    uint slot=(uint)max(0,at.x)/4u;
    if(at.x>=0 && slot<3u) ink=letter(slot==0u?14u:27u+(slot==1u?route/10u:route%10u),float2(at.x-slot*4.0,at.y));
    else if(wide && at.x>=13)
    {
        static const uint name[56]={17,21,1,25,0,0,0, 13,1,18,11,5,20,0, 4,15,3,11,19,0,0, 1,9,18,16,15,18,20,
            18,9,4,7,5,0,0, 8,1,18,2,15,21,18, 7,1,18,4,5,14,19, 20,5,13,16,12,5,0};
        float x=at.x-13;
        uint k=(uint)x/4u,to=(uint)(frac(seed*7.31)*8);
        if(k<7u) ink=letter(name[to*7u+k],float2(x-k*4.0,at.y));
    }
    float2 dot0=frac(q)-.5;
    float blur=max(fwidth(q.x),fwidth(q.y));
    float round0=lerp(smoothstep(.46,.30,length(dot0)),.52,saturate(blur*1.6-.35));
    m.albedo=.008;
    m.rough=.2;
    m.mirror=.6;
    return float3(1,.47,.07)*(ink*round0*(_MidnightDetail>.5?3.0:1.8)+.012*round0);
}

// A bus at night is a lit room on wheels. Walks the look through its windows past the rows
// of seats, the passengers, the hand rails and the lamps in the ceiling.
float3 passengers(float3 world,float3 v,bool bus,float3 cloth,float seed)
{
    float3 o=TransformWorldToObject(world),d=TransformWorldToObjectDir(-v);
    d+=(step(0,d)*2-1)*1e-4;
    bool upper=bus && o.y>2.25;
    float foot=bus?(upper?2.02:.05):.42,roof=bus?(upper?3.72:1.93):2.02,wide=bus?1.17:.94,ends=bus?5.35:3.3;
    float3 lo=float3(-wide,foot,-ends),hi=float3(wide,roof,bus && !upper?3.85:bus?ends:2.35);
    float3 t=max((lo-o)/d,(hi-o)/d);
    float last=min(t.x,min(t.y,t.z));
    if(last<=0) return .02;
    float3 q=o+d*last,c;
    // Two rows of lamps light everything from above.
    float down=saturate((q.y-foot)/(roof-foot));
    if(t.y<=last)
    {
        if(d.y>0)
        {
            float lamp=smoothstep(.11,.07,abs(abs(q.x)-wide*.52))*step(.10,abs(frac(q.z*.62)-.5));
            c=lerp(.40,2.6,lamp);
        }
        else c=.055;
    }
    else if(t.x<=last)
    {
        // The windows on the other side, with a pale wall under them.
        float h=q.y-foot;
        float glass=smoothstep(.80,.83,h)*smoothstep(roof-foot-.22,roof-foot-.25,h)*smoothstep(.47,.44,abs(frac(q.z/1.45+.3)-.5));
        c=lerp(.30+.22*down,.045,glass);
    }
    else c=(.24+.16*down)*lerp(1,cloth*1.6+.25,.35);
    c*=float3(1,.95,.84);
    // Seats stand across the look in rows. The nearest one that is hit covers the rest.
    const float pitch=.83;
    float way=d.z>0?1:-1,row=way>0?ceil(o.z/pitch):floor(o.z/pitch);
    int rows=_MidnightDetail>.5?5:2;
    [loop] for(int k=0;k<rows;k++,row+=way)
    {
        float at=(row*pitch-o.z)/d.z;
        if(at>=last) break;
        if(at<0) continue;
        float2 s=o.xy+d.xy*at;
        if(row*pitch>hi.z-.6) continue;
        float side=abs(s.x),h=s.y-foot,x=side-wide*.68;
        float place=hash(float2(row*3.1+(s.x>0?17:0)+(upper?41:0),seed*97+(x>0?5:0)));
        // Night services are never full.
        if(place>.62)
        {
            float px=abs(x)-.20;
            float head=length(float2(px,(h-1.27)*.82));
            float body=max(abs(px)*1.05+max(0,h-1.02)*1.1,.02);
            if(head<.105) { c=lerp(float3(.30,.19,.13),.035,step(.35,frac(place*31))*step(0,way)+step(way,0)*step(1.25,h));break; }
            if(body<.20 && h<1.13) { c=(.06+.30*float3(frac(place*7),frac(place*13),frac(place*29)))*(.55+.5*saturate(h));break; }
        }
        if(abs(x)<.41 && h<1.02 && h>.30) { c=(cloth*.55+.05)*(.35+.55*saturate(h-.2))*(1+.3*step(.95,h));break; }
        if(abs(side-wide*.23)<.017 && h<1.75) { c=float3(.75,.42,.05)*.7;break; }
    }
    return c;
}

void trafficMaterial(float3 p,float3 n,float3 v,float4 finish,inout Material m,inout float retro)
{
    int coat=(int)floor(finish.a*255+.5);
    float seed=_Second.a;
    bool high=_MidnightDetail>.5;
    m.glow=0;
    // Taxis with a passenger switch their roof lamp off.
    bool hired=frac(seed*5.77)<.42;
    if(coat==0 || coat==16)
    {
        float3 base=coat==0?_BaseColor.rgb:_Second.rgb;
        float3 o=TransformWorldToObject(p);
        // Road dirt climbs up the sills.
        float dirt=smoothstep(.42,-.18,o.y+.16*noise(p.xz*3+o.y*5))*(.25+.5*frac(seed*3.7));
        m.albedo=lerp(base*.42*lerp(.30,1,saturate(dot(n,v)*1.1)),.045,dirt);
        m.rough=lerp(.17,.5,dirt);
        m.f0=.05;
        m.mirror=1.35*(1-dirt);
    }
    else if(coat==1)
    {
        m.albedo=.004;
        m.rough=.07;
        m.f0=.045;
        m.mirror=1.1;
        m.glow=high?cabin(p,v,finish.r*2.125,finish.g*6.375-1,finish.b>.5?2:0,false,seed)*.75:.004;
    }
    else if(coat==8) carMaterial(p,v,finish,float3(_State.z,0,0),m,retro);
    else if(coat==11)
    {
        // White plate in front, yellow plate behind.
        float3 o=TransformWorldToObject(p);
        bool front=o.z>0;
        float ink=plateText(float2(front?-o.x:o.x,o.y-finish.r*2.55),10000u+(uint)(seed*89999));
        m.albedo=lerp(front?float3(.55,.55,.52):float3(.52,.33,.035),.012,ink);
        m.rough=.5;
        m.glow=m.albedo*(front?.03:.10);
        retro=.6;
    }
    else if(coat==17)
    {
        float left=TransformWorldToObject(p).x<0?1:0;
        float on=_State.w>1.5?1:_State.w<-.5?left:_State.w>.5?1-left:0;
        // Three flashes in two seconds. Reduced flashes keep the lamp steady.
        on*=_MidnightStill>.5?.55:step(frac(_Time.y*1.45+seed),.52);
        m.albedo=float3(.40,.15,.02);
        m.rough=.16;
        m.f0=.05;
        m.mirror=.8;
        m.glow=float3(1,.36,.02)*(on*(high?3.4:1.9)+.05);
    }
    else if(coat==18)
    {
        m.albedo=.004;
        m.rough=.07;
        m.f0=.045;
        m.mirror=.8;
        m.glow=passengers(p,v,finish.r*255>6.5,_Second.rgb,seed)*(high?.62:.5);
    }
    else if(coat==19)
    {
        int type=(int)floor(finish.b*255+.5);
        if(type==1 || type==3) m.glow=routeSign(finish.rg,type==1,frac(seed*41.7),m);
        else
        {
            float2 q=finish.rg*float2(19,7)-float2(2,1);
            float ink=0;
            if(type==0 && q.x>=0)
            {
                uint k=(uint)q.x/4u;
                ink=k<4u?letter(k==0u?20u:k==1u?1u:k==2u?24u:9u,float2(q.x-k*4.0,q.y)):0;
            }
            m.albedo=lerp(.4,.03,ink);
            m.rough=.3;
            m.glow=lerp(float3(1,.88,.58),float3(.55,.02,.01),ink)*(hired?.05:high?1.5:1.05);
        }
    }
    else if(coat==20)
    {
        // Painted aluminium, washed by rain and road spray.
        float3 o=TransformWorldToObject(p);
        float along=abs(n.y)>.5?o.x:abs(n.x)>abs(n.z)?o.z:o.x;
        float grime=noise(float2(along*5+seed*50,o.y*.7))*.5+noise(float2(along*17,o.y*2.1))*.25+smoothstep(1.1,.2,o.y)*.35;
        m.albedo=float3(.46,.455,.43)*(1-.42*grime)*(1-.35*smoothstep(.488,.495,abs(frac(along*.82)-.5)));
        m.rough=.45;
        m.mirror=.25;
    }
    else carMaterial(p,v,finish,1,m,retro);
}
#endif
