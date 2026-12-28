#ifndef MIDNIGHT_CYBER_MATERIALS
#define MIDNIGHT_CYBER_MATERIALS
// The Cyberpunk District (_Kind 32). Alpha holds the code. Below 128 it is a wall: style * 16 + side.
// Styles: 0 capsules with portholes, 1 black towers with slits of light, 2 circuit lines, 3 ribbons of light,
// 4 plant, 5 light wall, 6 hull plates, 7 honeycomb. None of them has a grid of ordinary windows.
// The same colour bytes on all sides of a house give it one key, so its walls belong together.
static const float3 NeonCyan=float3(.07,.70,1.0), NeonRose=float3(1.0,.055,.36), NeonAmber=float3(1.0,.44,.045), NeonViolet=float3(.36,.15,1.0);
float3 neonTone(float h) { return h<.38?NeonCyan:h<.72?NeonRose:h<.87?NeonAmber:NeonViolet; }
float cyberTime() { return _Time.y*(1-_MidnightStill); }
// A thin line that stays visible when it is smaller than a pixel, only fainter.
float neonLine(float x,float w,float px)
{
    float k=max(w,px*1.15);
    return saturate((k*.5-abs(x))/max(px,.0001)+.5)*pow(saturate(w/k),.55);
}
// Distance to a box with round corners, and the part of a pixel that a shape covers.
float pill(float2 p,float2 b,float r) { float2 q=abs(p)-b+r; return length(max(q,0))+min(max(q.x,q.y),0)-r; }
float filled(float d,float px) { return saturate(.5-d/max(px,.0001)); }
// Honeycomb with cells one unit wide: distance to the border of the cell, and the middle of the cell.
float3 honey(float2 p)
{
    const float2 r=float2(1,1.7320508), h=r*.5;
    float2 a=p-r*floor(p/r)-h, b=(p-h)-r*floor((p-h)/r)-h;
    float2 g=dot(a,a)<dot(b,b)?a:b, id=p-g;
    g=abs(g);
    return float3(.5-max(g.x,dot(g,float2(.5,.8660254))),id);
}
// What glows behind the rounded glass of machines, stalls and shops. "at" is in metres.
float3 displayed(float2 at,float2 whole,float k,float3 ink,float pmax,float time)
{
    float2 c=at-whole*.5;
    float gone=smoothstep(.06,.20,pmax), kind=floor(k*4), h=frac(k*13.7), soft=.55+.45*at.y/whole.y;
    float3 light=0;
    if(whole.x>5.4)
    {
        // A bridge between two houses: lines of light above and below, and people who walk by.
        float band=slab(at.y,.24*whole.y,.80*whole.y,pmax);
        float2 q=float2(at.x*.62+time*(h>.5?.5:-.5)+k*40,at.y-.24*whole.y);
        float id=floor(q.x), x=(frac(q.x)-.5)/.62, tall=1.45+.35*hash(float2(id,3));
        float body=step(hash(float2(id,9)),.55)*saturate((.21-abs(x)-.10*step(tall-.34,q.y))/max(pmax,.01)+.5)*step(q.y,tall);
        light=ink*(band*.30*(1-.85*body*(1-gone))+.95*neonLine(at.y-.86*whole.y,.10,pmax)+.95*neonLine(at.y-.17*whole.y,.08,pmax));
        return light;
    }
    if(kind<1)
    {
        // Tanks of coloured liquid.
        const float lane=.31;
        float x=frac(at.x/lane)-.5, id=floor(at.x/lane), a=hash(float2(id,k*91));
        float level=whole.y*(.25+.6*a)+.05*sin(time*1.3+id*2.1);
        float tube=lerp(saturate((.33-abs(x))*lane/max(pmax,.004)+.5),.66,gone);
        float3 tone=lerp(ink,neonTone(frac(a*5.3)),step(.62,a));
        light=tone*tube*(at.y<level?.62*(1-1.1*abs(x)):.07)+tone*neonLine(at.y-level,.025,pmax)*tube*.9;
    }
    else if(kind<2)
    {
        // Capsules, one light for each.
        const float grid0=.36;
        float2 q=at/grid0, id=floor(q);
        float a=hash(id+k*57), r=length(q-id-.5)*grid0;
        float dot0=lerp(saturate((.125-r)/max(pmax,.004)+.5),.38,gone);
        light=lerp(ink,neonTone(frac(a*7.1)),step(.5,a))*dot0*(.18+.62*a)*lerp(1.25-r*4,1,gone);
        light+=ink*.05;
    }
    else if(kind<3)
    {
        // A screen: a dial that turns and bars that jump.
        float r=length(c-float2(-.18*whole.x,.02)), turn=atan2(c.y,c.x+.18*whole.x)/6.28318;
        float size=min(whole.x,whole.y)*.30;
        light=ink*(.07+.9*neonLine(r-size,.05,pmax)*step(frac(turn*3+time*.17),.72)+.7*neonLine(r-size*.62,.04,pmax)*step(frac(turn*2-time*.11),.55));
        float x=at.x-.62*whole.x, id=floor(x/.13), tall=.15+.65*noise(float2(id*3.1+k*9,time*1.7));
        float bar=step(0,x)*step(at.x,.93*whole.x)*slab(frac(x/.13),.2,.8,pmax/.13)*step(at.y,whole.y*(.12+.7*tall))*step(.12*whole.y,at.y);
        light+=lerp(ink,1,.25)*bar*.55*(1-.6*gone);
    }
    else
    {
        // A room behind blinds, with somebody in it now and then.
        float slats=lerp(slab(frac(at.y/.105),.12,.74,pmax/.105),.62,smoothstep(.02,.07,pmax));
        float2 b=float2(c.x-(h-.5)*whole.x*.5,at.y);
        float who=step(.45,frac(h*7.3))*saturate(max(.13-length(b-float2(0,whole.y*.62)),min(.27-abs(b.x),whole.y*.50-b.y))/max(pmax,.01)+.5);
        light=lerp(ink,float3(1,.80,.58),.35)*slats*soft*.46*(1-.88*who);
    }
    return light;
}
// Light of the street on the walls above it. It changes from block to block.
float3 cyberSpill(float3 p)
{
    float k=noise(p.xz*.012+7);
    float3 c=lerp(NeonRose,NeonCyan*.8,smoothstep(.32,.66,k));
    float dock=smoothstep(-2920,-3260,p.x)*smoothstep(-2240,-2560,p.z);
    c=lerp(c,NeonAmber,dock*.85);
    float east=smoothstep(-1980,-1760,p.x);
    return lerp(c,float3(1,.10,.10),east*.6);
}

void neonWall(int style,float2 g,float2 count,float2 px,float key,float face,float3 tint,float3 p,float3 n,float3 v,float dist,inout Material m)
{
    const float2 sizes[8]={float2(2.6,3.0),float2(2.6,3.9),float2(3.0,3.6),float2(2.4,3.9),float2(3.4,4.2),float2(2.8,3.6),float2(3.0,3.6),float2(3.4,3.4)};
    float2 size=sizes[style];
    g=clamp(g,.001,count-.001);
    float2 cell=floor(g), f=g-cell, at=g*size, whole=count*size, pm=px*size;
    float time=cyberTime();
    float a=hash(cell+float2(key,face*31)), b=hash(cell.yx*1.7+float2(face*13,key));
    float column=hash(float2(cell.x*1.9+face*7,key+5)), storey=hash(float2(key+face*3,cell.y*1.3));
    float pick=hash(float2(key,3.1)), mood=hash(float2(key,8.3));
    float3 tone=neonTone(pick), other=neonTone(frac(pick+.41));
    float fine=1-smoothstep(.05,.26,max(px.x,px.y));
    float gone=smoothstep(.40,1.1,max(px.x,px.y));
    float2 plane=float2(dot(p.xz,float2(-n.z,n.x)),p.y);
    float grime=noise(plane*.42+key), streak=noise(float2(plane.x*1.5,plane.y*.11+key));

    float4 rect=float4(.3,.3,.7,.7); float share=0, dim=1, has=0; float3 bulb=1; float3 wall=natural(tint,.75); float smooth0=.5, coat=0;
    float window=0, cover=0, hole=1; float3 glow=0;
    float pmax=max(pm.x,pm.y);
    [branch] if(style==0)
    {
        // Capsules: every home is a crate with round corners and a porthole or a wide oval pane.
        float2 c=(f-.5)*size;
        float q=frac(a*17.3);
        bulb=q<.40?float3(1,.56,.24):q<.58?float3(.80,.93,1):q<.76?float3(.20,.92,.80):q<.90?float3(1,.22,.50):float3(.52,.30,1);
        bool wide=column>.56 && column<.84, small=column>=.84;
        float2 at0=c-float2(0,.10);
        hole=wide?pill(at0,float2(.98,.40),.38):small?length(float2(abs(at0.x)-.52,at0.y))-.30:length(at0)-.74;
        rect=wide?float4(.12,.40,.88,.67):small?float4(.18,.43,.82,.64):float4(.215,.287,.785,.78);
        cover=wide?.19:small?.073:.22;
        has=1;share=.40+.18*mood;
        window=filled(hole,pmax);
        float patch0=hash(floor(cell*float2(.5,1))+key*1.7+face);
        wall*=.55+.85*patch0;
        wall=lerp(wall,patch0<.12?float3(.17,.055,.022):patch0>.90?float3(.03,.13,.14):patch0>.82?float3(.16,.12,.03):wall,.75);
        // The edge of the crate falls back, and light from the street catches its lower lip.
        float body=pill(c,size*.5-float2(.07,.09),.46), lip=smoothstep(-.30,-.02,body)*(1-gone);
        wall*=lerp(1,saturate(.75-c.y*.55),lip)*lerp(1,.10,filled(-body,pmax)*(1-gone));
        // A gasket, and on some homes a ring of light round the pane.
        wall*=1-.7*(1-gone)*neonLine(hole-.07,.10,pmax);
        glow+=lerp(tone,other,step(.6,b))*neonLine(hole-.16,.06,pmax)*step(a,.15)*(1-gone)*1.1;
    }
    else if(style==1)
    {
        // Black armour. Long slits of light, broken at random, and no window at all.
        smooth0=.13;coat=.9;
        bulb=lerp(float3(.62,.84,1),float3(1,.74,.44),step(.62,mood));
        const float lane=1.95;
        float n0=floor(at.x/lane), off=at.x-(n0+.5)*lane;
        float part=at.y/lerp(8,26,hash(float2(n0*1.7,key+face)))+hash(float2(n0,key))*9, seg=floor(part), along=part-seg;
        float h0=hash(float2(n0*3.1+seg*7.7,key+face));
        float lit=step(h0,.26)*slab(along,.05,.95,.02);
        glow+=(h0<.05?float3(1,.06,.07):bulb)*lerp(neonLine(off,.20,pm.x)*lit*(.45+2.2*h0),.020,gone);
        float course=hash(float2(floor(at.y/5.85),floor(at.x/7.8)+key));
        wall*=.7+.8*course;
        smooth0=.10+.22*course;
    }
    else if(style==2)
    {
        // Chips between the tracks, with a few lit pins.
        rect=float4(.16,.52,.84,.74);has=1;
        share=.07;bulb=lerp(float3(.75,.92,1),tone*1.2,.35);dim=.7;cover=.15;
        window=opening(f,rect,px);
    }
    else if(style==3)
    {
        // Every floor is a ribbon of light that swells and fades along the wall.
        smooth0=.10;coat=.8;
        float w1=noise(float2(at.x*.050+key,cell.y*.19+key*.3)), w2=noise(float2(at.x*.017-time*.05,cell.y*.055)+key+face);
        float half0=.33*smoothstep(.36,.80,w1*.55+w2*.45), y=abs(f.y-.5);
        float band0=lerp(saturate((half0-y)/max(px.y,.001)+.5)*step(.012,half0),2*half0,gone);
        bulb=lerp(float3(.10,.72,.95),float3(.50,.28,1),saturate(at.y/max(whole.y,60)*1.25-.12+.4*(mood-.5)));
        bulb=lerp(bulb,float3(.95,.93,1),.35*smoothstep(.5,.9,w1));
        float inside=.55+.45*noise(float2(at.x*.42,cell.y*3.1+key));
        glow+=bulb*band0*(.28+.42*w2)*lerp(1,inside,1-gone);
        glow+=bulb*neonLine(y-half0,.045,px.y)*step(.03,half0)*(1-gone)*.55;
        window=band0*(1-gone);
    }
    else if(style==4)
    {
        rect=float4(.26,.42,.74,.70);
        share=.16;bulb=float3(1,.58,.20);
        has=step(column,.42);cover=.07;
        window=filled(pill((f-float2(.5,.56))*size,float2(.80,.22),.22),pmax)*has;
    }
    else if(style==5)
    {
        rect=float4(.06,.30,.94,.80);has=1;
        share=.24;bulb=float3(.90,.88,1);dim=.7;cover=.44;
        window=opening(f,rect,px);
    }
    else if(style==6)
    {
        // Hull plates of a ship: two cut corners, smaller parts set into them, vents and lamps.
        smooth0=.30;coat=.30;
        float2 grid0=float2(6.4,4.2), q=at/grid0;
        q.x+=.5*step(.5,frac(floor(q.y)*.5));
        float2 id=floor(q), u=q-id;
        float h1=hash(id+key), h2=hash(id.yx*1.9+key+face), wide=grid0.x;
        if(h1>.52) { float k=step(.5,u.x);u.x=frac(u.x*2);wide*=.5;h2=frac(h2+k*.37);h1=frac(h1*7.3+k*.21); }
        float2 m0=u*float2(wide,grid0.y), e=min(m0,float2(wide,grid0.y)-m0);
        float2 mid=m0-.5*float2(wide,grid0.y);
        float cut0=mid.x*mid.y*(h2>.5?1:-1)>0?(e.x+e.y-1.25)*.7071:9;
        float rim0=min(min(e.x,e.y),cut0);
        // In the cut corners lies a lamp, and thin light runs along some of the cuts.
        glow+=tone*step(cut0,-.30)*step(min(e.x,e.y),.42)*step(.10,min(e.x,e.y))*step(h2,.34)*(1-gone)*.9;
        glow+=other*neonLine(cut0-.05,.06,pmax)*step(.74,h2)*(1-gone);
        float seam0=(1-smoothstep(.05,.05+pmax,rim0))*(1-gone);
        wall*=(.62+.62*h2)*(1-.72*seam0)*(1+.35*(1-gone)*(smoothstep(.55,.08,m0.y)-.6*smoothstep(.55,.08,grid0.y-m0.y))*step(.05,rim0));
        // A groove inside the edge, and small boxes and ducts on part of the plates.
        wall*=1-.55*(1-gone)*neonLine(rim0-.30,.045,pmax)*step(.22,h1);
        float2 small=floor(m0/float2(.62,.42)), in0=m0/float2(.62,.42)-small;
        float s0=hash(small+id*7.3+key), parts=step(.44,rim0)*step(.44,frac(h1*3.7))*smoothstep(.40,.60,noise(m0*float2(.50,.75)+id*5+key));
        float2 edge0=min(in0,1-in0)*float2(.62,.42);
        float ditch=1-smoothstep(.02,.02+pmax,min(edge0.x,edge0.y));
        wall*=lerp(1,(.45+1.1*s0)*(1-.7*ditch),parts*(1-smoothstep(.10,.30,pmax)));
        glow+=lerp(tone,other,step(.985,s0))*step(.955,s0)*parts*(1-ditch)*(1-gone)*.8;
        // Tall slits of light.
        float slit=step(.55,h1)*step(h1,.72)*slab(m0.y,.85,grid0.y-.85,pm.y);
        glow+=lerp(tone,float3(.80,.93,1),step(.5,h2))*neonLine(m0.x-wide*(.3+.4*h2),.10,pm.x)*slit*lerp(1,.4,gone)*1.05;
        // Vents
        float vent=step(h1,.13)*step(.7,rim0), slat=lerp(slab(frac(m0.y/.72),.22,.62,pm.y/.72),.4,smoothstep(.2,.6,pm.y/.72));
        wall*=1-.85*vent;
        glow+=lerp(tone,NeonAmber,step(.55,h2))*lerp(vent*slat*(.35+.45*h2),.034,gone);
        // Lamps in a row, smaller than any window
        float row0=step(.80,h1)*step(.5,rim0)*step(abs(m0.y-grid0.y*.5),.17);
        float dots=lerp(slab(frac(m0.x/.62),.20,.72,pm.x/.62),.5,smoothstep(.2,.6,pm.x/.62));
        glow+=float3(1,.80,.52)*row0*dots*(1-gone)*.85;
        // Light in the joint under some plates
        glow+=tone*neonLine(m0.y-.06,.09,pm.y)*step(frac(h2*5.3),.13)*(1-gone)*1.3;
    }
    else
    {
        // Honeycomb: cells of glass that glow from inside. Waves of light drift over the wall.
        smooth0=.22;coat=.45;
        const float comb=3.5;
        float3 k=honey(at/comb);
        float ph=pmax/comb, inside=lerp(saturate((k.x-.065)/max(ph,.001)+.5),.76,gone);
        float wave=noise(k.yz*.16+float2(time*.030,-time*.045)+key), h0=hash(k.yz*3.7+key+face);
        float level=smoothstep(.40,.74,wave)*(.45+.75*h0)+step(h0,.05)*.8;
        float deep=saturate(k.x*2);
        float3 ink=lerp(tone,other,smoothstep(.36,.64,noise(k.yz*.075+key+3)));
        ink=lerp(ink,float3(.92,.95,1),step(.95,h0)*.7);
        glow+=ink*level*inside*lerp(.16+.60*pow(1-deep,1.6),.30,gone);
        glow+=ink*neonLine(k.x-.075,.022,ph)*level*(1-gone)*.7;
        wall*=lerp(1.25,.16,inside);
        window=inside*(1-gone);
    }

    // Lit rooms behind panes. Small cells melt into the average of their wall.
    [branch] if(share>0)
    {
        float on=step(a,share)*has, level=lampLevel(b)*on*dim;
        float2 pane=saturate((f-rect.xy)/(rect.zw-rect.xy));
        float room=.30+.72*pane.y*pane.y;
        if(fine>.02)
        {
            // Lamps near the ceiling, furniture as dark shapes, and a blind now and then.
            float2 sight=float2(dot(cross(n,float3(0,1,0)),v),v.y)/(max(dot(n,v),.08)+.4);
            float2 back=pane-sight*float2(.20,.28);
            float seen=.34+.40*back.y+1.5*slab(frac(back.x*1.5+b),.28,.72,.05)*slab(back.y,.84,.95,.05);
            seen*=1-.55*step(back.y,.14+.30*hash(float2(floor(back.x*5),b*77)));
            seen=lerp(seen,.45+.12*cos(pane.y*70),step(.66,frac(a*31.7)));
            room=lerp(room,seen,fine);
        }
        float patchy=.45+1.1*noise(g*float2(.16,.12)+key+face*5);
        glow+=bulb*lerp(level*room*window,share*has*.30*dim*cover*patchy,gone);
    }

    // The wall itself: panels with joints, rust and water marks.
    float2 seam=min(f,1-f)*size;
    wall*=.55+.35*grime+.22*streak;
    if(style==4 || style==2) wall*=1-.45*fine*(1-smoothstep(.02,.05+pm.x,min(seam.x,seam.y)));
    if(style==4)
    {
        // Folded steel, and a painted band on some sides.
        wall*=.62+.38*lerp(.5+.5*sin(at.x*10.5),.5,smoothstep(.05,.22,pm.x));
        float band=step(hash(float2(key,face+21)),.4)*slab(at.y,8.4,10.6,pm.y);
        float stripe=smoothstep(-.12-pm.x,.12+pm.x,sin((at.x+at.y)*2.6));
        wall=lerp(wall,lerp(float3(.016,.016,.018),float3(.42,.27,.018),stripe),band*.9);
        // Reactor channels: a core of light climbs the hall behind a ladder of steel.
        float bay=at.x/17+hash(float2(key,face+5)), off0=(frac(bay)-.5)*17;
        float runs=step(hash(float2(floor(bay)+face*7,key)),.60)*step(1.9,min(at.x-off0,whole.x-at.x+off0))*slab(at.y,6.4,whole.y-2.4,pm.y);
        float shaft=slab(off0,-1.05,1.05,pm.x)*runs, rung=lerp(slab(frac(at.y/2.3),.02,.17,pm.y/2.3),.15,smoothstep(.15,.5,pm.y/2.3));
        float3 hot=pick<.34?float3(.16,1,.42):pick<.60?NeonCyan:NeonAmber;
        float flow=.40+.75*noise(float2(off0*1.6+key,at.y*.33-time*1.9))+.5*smoothstep(.80,1,frac(at.y/46-time*.42+mood));
        wall=lerp(wall,.018,shaft);
        glow=lerp(glow,hot*(exp(-off0*off0*7)*1.5+.10)*flow*(1-rung),shaft);
        glow+=hot*exp(-max(abs(off0)-1.05,0)*.75)*(1-shaft)*runs*.055*flow;
        // Work lamps above doors and catwalks.
        float2 spot=float2(frac(at.x/13.6)-.5,frac(at.y/12.6)-.62)*float2(13.6,12.6);
        float lit=step(hash(floor(float2(at.x/13.6,at.y/12.6))+key),.42);
        float r=length(spot*float2(1,spot.y<0?.55:1.8));
        glow+=NeonAmber*lit*(.85*saturate(1-r*3.2)+.20*exp(-r*.85));
    }
    float dark=lerp(window,cover*has+(style==3?.35:style==7?.7:0),gone);
    m.albedo=lerp(wall,.012,dark*(style==0 || style==4?.8:1));
    m.rough=lerp(smooth0,.09,dark);
    m.f0=.045;
    m.mirror=max(dark*.8,coat)*(1-.6*gone);

    // Lines of light on the outline of the house.
    float side=min(at.x,whole.x-at.x), top=whole.y-at.y;
    float lineOn=step(mood,style==1?.60:style==0?.16:style==4?.12:style==5?.50:.38);
    float3 rim=tone;
    if(style==1) rim=pick<.55?float3(1,.045,.06):float3(.75,.90,1);
    if(style==3) rim=lerp(NeonViolet,NeonCyan,saturate(at.y/max(whole.y,1)));
    float edges=neonLine(side-.22,.20,pm.x)*lineOn;
    float crown=neonLine(top-.42,.30,pm.y)*step(frac(mood*7.7),style==0?0:.55)*step(5,count.y);
    float3 neon=rim*(edges*.95+crown*1.25);

    if(style==0)
    {
        // A tube beside one stack of homes.
        float tubes=step(hash(float2(cell.x+face*11,key+9)),.085)*step(3,cell.y)*step(cell.y,count.y-3);
        float gap=step(.30,frac((at.y+column*30)/21));
        neon+=lerp(tone,other,step(.5,column))*neonLine((f.x-.035)*size.x,.13,pm.x)*tubes*gap*1.15;
    }
    else if(style==1)
    {
        float period=9+floor(7*frac(mood*13.1));
        float y=(cell.y+f.y)-period*floor((cell.y+f.y)/period+.5);
        neon+=rim*neonLine(y*size.y,.16,pm.y)*.85*step(3,cell.y);
        // Two seams run up the middle of the wall.
        neon+=rim*neonLine(abs(at.x-whole.x*.5)-1.15,.11,pm.x)*.7*step(.5,frac(mood*5.3));
    }
    else if(style==2)
    {
        // Tracks climb the wall, change lanes and carry pulses of light.
        const float lane=1.5, run=17;
        float track=floor(at.x/lane), rise=at.y/run+hash(float2(track,key+face));
        float part=floor(rise), along=frac(rise);
        float x0=.28+.94*step(.5,hash(float2(track*1.3+part,key))), x1=.28+.94*step(.5,hash(float2(track*1.3+part+1,key)));
        float x=lerp(x0,x1,saturate((along-.945)/.055));
        float busy=step(hash(float2(track*2.1+face*5,key+1)),.42);
        float off=at.x-track*lane-x;
        float wire=neonLine(off,.10,pm.x)*busy;
        float beat=frac(at.y/64-time*(.10+.10*hash(float2(track,key+4)))+hash(float2(track,key+2)));
        float pulse=exp(-(1-beat)*13)+.35*exp(-beat*30);
        float knot=smoothstep(.34+pm.x,.24,length(float2(off,(along-.94)*run)))*busy*(1-gone);
        float3 ink=lerp(tone,other,step(.72,hash(float2(track,key+6))));
        neon+=ink*(wire*(.30+2.1*pulse)+knot*.9);
        // Seen from far away the tracks become a faint shimmer.
        neon+=tone*.030*gone*(.5+.5*noise(float2(at.x*.1,at.y*.05-time*.4)+key));
    }
    else if(style==3)
    {
        glow+=bulb*.010;
    }
    else if(style==5 && count.y>4)
    {
        // Lamps in a net carry slow waves of colour across the whole wall.
        const float dot0=.72;
        float2 q=at/dot0, id=floor(q), w=q-id;
        float frame=slab(at.x,1.1,whole.x-1.1,pm.x)*slab(at.y,5.6,whole.y-1.6,pm.y);
        float2 drift=float2(.05*time,-.034*time);
        float n1=noise(id*float2(.055,.040)+drift+key), n2=noise(id*float2(.030,.052)-drift*.7+key+9), n3=noise(float2(id.x*.02+key,id.y*.16-time*.22));
        float power=smoothstep(.40,.82,n1)*.9+.35*smoothstep(.62,.9,n3)+.045;
        float3 ink=lerp(lerp(tone,other,smoothstep(.34,.66,n2)),float3(.85,.92,1),smoothstep(.80,.96,n1)*.6);
        float spots=lerp(opening(w,float4(.20,.20,.80,.80),pm/dot0+.06)*1.9,.68,smoothstep(.25,.8,max(pm.x,pm.y)/dot0));
        glow=lerp(glow,ink*power*spots*.62,frame);
        m.albedo=lerp(m.albedo,.012,frame);
        m.mirror*=1-.7*frame;
        neon+=rim*frame*0;
    }
    // Doors, shutters and shop fronts on the ground. Neon frames mark the open ones.
    [branch] if(at.y<5.2 && p.y<11)
    {
        float2 unit=float2(at.x/5.2,at.y), door=float2(frac(unit.x)*5.2,at.y);
        float id=floor(unit.x), h=hash(float2(id*1.7+face*3,key+2)), k=hash(float2(key,id+31));
        float open0=step(h,.60);
        // Openings with round or cut corners, wide ones for shops and narrow ones for airlocks.
        float slim=step(.72,k);
        float2 half0=lerp(float2(2.05,1.62),float2(1.15,1.72),slim), mid=door-float2(2.6,1.70);
        float2 out0=abs(mid)-half0;
        float shape=h*7.7-floor(h*7.7)<.5?pill(mid,half0,lerp(.55,1.1,slim)):max(max(out0.x,out0.y),(out0.x+out0.y+.85)*.7071);
        float inside=filled(shape,pmax);
        float frame=neonLine(shape-.14,.11,pmax);
        float3 ink=neonTone(k), lamp=lerp(ink,float3(1,.82,.62),.45);
        // A blast door in two halves with a step in the middle, and a lamp in the joint.
        float split=mid.x+(mid.y>.25?.45:mid.y<-.25?-.45:0);
        float slats=.75+.25*step(0,split)-.6*neonLine(abs(split)-.05,.06,pmax)-.35*neonLine(abs(mid.y)-1.05,.05,pmax);
        float danger=slab(door.y,.22,.52,pm.y)*smoothstep(-.1,.1,sin((door.x+door.y)*8))*(1-smoothstep(.05,.20,pmax));
        float tag=smoothstep(.50,.60,noise(door*float2(1.3,1.9)+key+id*7));
        float3 shutter=lerp(float3(.075,.080,.088),neonTone(frac(h*7.7))*.22,tag*.7)*slats;
        float street=1-smoothstep(4.4-pm.y,4.6+pm.y,at.y);
        m.albedo=lerp(m.albedo,lerp(wall*.8,lerp(shutter,.02,open0),inside),street);
        shutter=lerp(shutter,float3(.42,.27,.018),danger*.7);
        float2 room0=half0*2;
        glow=lerp(glow,displayed(mid+half0,room0,frac(k*3.3+h),lamp,pmax,time)*open0*inside*.95+ink*(1-open0)*inside*neonLine(split,.05,pmax)*.7,street);
        neon=lerp(neon,ink*frame*open0*1.35,street);
        neon+=ink*neonLine(at.y-4.52,.13,pm.y)*.9*step(hash(float2(key,face+44)),.6);
        m.mirror=lerp(m.mirror,.25*open0*inside,street);
    }
    m.glow=glow+neon*lerp(1,.62,gone);
    float rise=max(p.y-6,0);
    m.glow+=wall*(1-dark)*(cyberSpill(p)*(.36*exp(-rise*.034)+.030)+float3(.012,.018,.028));
    [branch] if(m.mirror>.05 && dist<300 && (style==1 || style==3))
    {
        float graze=pow(1-saturate(dot(n,v)),4);
        m.glow+=glassCity(p,n,v,cell,key,rise,1,dist)*(.16+.84*graze)*m.mirror*(1-smoothstep(180,300,dist));
    }
}

void neonCity(float3 p,float3 n,float3 v,float2 raw,float4 data,float dist,inout Material m)
{
    int code=(int)floor(data.a*255+.5);
    float3 tint=data.rgb*data.rgb;
    float2 px=max(abs(ddx(raw))+abs(ddy(raw)),.0001);
    float3 spill=cyberSpill(p);
    float rise=max(p.y-6,0);
    float3 night=spill*(.30*exp(-rise*.034)+.026)+float3(.012,.018,.028);
    [branch] if(code<128)
    {
        if(n.y>.72)
        {
            // Roofs: wet felt with puddles.
            float wet=step(.55,noise(p.xz*.17+data.r*91));
            m.albedo=.050*(.6+.7*noise(p.xz*.6))*lerp(1,.55,wet);
            m.glow=m.albedo*(night*1.6+float3(.05,.06,.08));
            m.rough=lerp(.8,.25,wet);
            m.mirror=.4*wet;
            return;
        }
        float3 rgb=floor(data.rgb*255+.5);
        float key=dot(rgb,float3(1.3,2.7,.9));
        float bays=floor(raw.x/64), floors=floor(raw.y/128);
        neonWall(code>>4,float2(raw.x-64*bays-1,raw.y-128*floors-1),float2(bays,floors),px,key,code&15,tint,p,n,v,dist,m);
        return;
    }
    float2 plane=abs(n.y)>.7?p.xz:float2(dot(p.xz,float2(-n.z,n.x)),p.y);
    float2 pw=max(abs(ddx(plane))+abs(ddy(plane)),.0001);
    float soft=max(pw.x,pw.y), near=1-smoothstep(.04,.30,soft);
    float grime=noise(plane*.55+3)*.6+noise(plane*2.3)*.4;
    if(code==129)
    {
        // Glass tubes and lit strips.
        m.albedo=0;
        m.glow=max(0,lerp(luma(tint).xxx,tint,1.12))*(_MidnightDetail>.5?1.75:1.3);
        return;
    }
    if(code==138)
    {
        m.albedo=0;
        m.glow=tint*(_MidnightDetail>.5?10:3.2);
        return;
    }
    if(code==130)
    {
        // Light runs along the strip in the direction of its metres.
        float x=raw.x-cyberTime()*34, beat=frac(x/84);
        float cells=lerp(slab(frac(raw.x*.5),.10,.90,px.x*.5),.8,smoothstep(.3,1,px.x*.5));
        m.albedo=.02;
        m.glow=tint*cells*(.42+1.5*exp(-(1-beat)*9)+.9*exp(-beat*34));
        return;
    }
    if(code==131)
    {
        // Plates on the ground between the houses.
        float2 q=plane/4.2, e=abs(frac(q)-.5);
        float joint=smoothstep(.488-pw.x/4.2,.496,max(e.x,e.y))*near;
        float wet=smoothstep(.46,.60,noise(plane*.11)+.24*noise(plane*.9));
        m.albedo=tint*(.55+.6*grime)*(1-.55*joint)*lerp(1,.6,wet);
        m.rough=lerp(.62,.16,wet);
        m.mirror=wet*.8;
        // Lamps in the alleys, too many to count.
        float2 id=floor(plane/17), at=(frac(plane/17)-.5)*17;
        float pick=hash(id);
        float pool=exp(-dot(at,at)*.035)*step(pick,.62);
        m.glow=m.albedo*night*2.2+neonTone(frac(pick*7.3))*pool*(.018+.020*wet)*(p.y<9?1:.2);
        return;
    }
    if(code==132)
    {
        // Barrier: dark panels, a rail of light on top and arrows now and then.
        float x=raw.x, y=raw.y;
        float joint=(1-smoothstep(.012,.012+px.x,min(frac(x/3),1-frac(x/3))*3))*near;
        m.albedo=float3(.045,.052,.064)*(.7+.6*grime)*(1-.6*joint);
        m.rough=.42;
        m.mirror=.25;
        float rail=slab(y,.90,1.00,px.y), low=neonLine(y-.16,.035,px.y)*.5;
        m.glow=tint*(rail*1.45+low);
        float unit=frac(x/54)*54;
        float chevron=slab(unit,1,7,px.x)*step(.34,y)*step(y,.76);
        float arrow=smoothstep(-.08,.08,sin((unit-abs(y-.55)*1.3)*4.2));
        m.glow+=tint*chevron*arrow*.36*near;
        m.glow+=m.albedo*night;
        return;
    }
    if(code==133)
    {
        // The seawall: cast in tall bays, stained by the tide.
        float2 q=float2(plane.x/9,p.y/3.4), e=abs(frac(q)-.5);
        float joint=smoothstep(.485,.496,max(e.x,e.y))*near;
        float tide=smoothstep(2.6,-.6,p.y+1.2*noise(float2(plane.x*.13,1)));
        float run=noise(float2(plane.x*.9,plane.y*.06));
        m.albedo=tint*(.45+.55*grime)*(.65+.5*run)*(1-.4*joint);
        m.albedo=lerp(m.albedo,float3(.012,.017,.014),tide*.8);
        m.rough=lerp(.85,.35,tide);
        m.glow=m.albedo*(float3(.10,.13,.16)+night);
        return;
    }
    if(code==134)
    {
        // Steel below and beside the raised roads.
        float rib=frac(plane.x/2.6);
        float bar=slab(rib,.03,.15,pw.x/2.6+.01);
        m.albedo=tint*(.5+.5*grime)*lerp(.72,1.2,bar*near);
        m.rough=.5;
        m.glow=m.albedo*(night*1.5+float3(.02,.03,.04));
        if(n.y<-.7)
        {
            // Long lamps under the deck light the city below it.
            float2 e=float2(frac(plane.x/21)-.5,frac(plane.y/21)-.5)*21;
            m.glow+=lerp(NeonCyan,NeonViolet,step(.5,hash(floor(plane/21))))*slab(e.x,-3,3,pw.x)*neonLine(e.y,.22,pw.y)*.55;
        }
        return;
    }
    if(code==137)
    {
        // A lit shop or cabin behind glass.
        float2 f=frac(raw*.5)*2;
        f=saturate(float2(raw.x-2*floor(raw.x*.5),raw.y-2*floor(raw.y*.5)));
        // The pane brings its own size along, in tenths of a metre.
        float2 slot=floor(raw*.5);
        float wide=floor(slot.x/32);
        float2 whole=max(float2(wide,slot.y)*.1,.3), at=f*whole;
        float k=hash(float2(slot.x-32*wide,slot.y)+3), pmax=max(px.x*whole.x,px.y*whole.y);
        float glass=pill(at-whole*.5,whole*.5-.05,min(.26,min(whole.x,whole.y)*.3)), in0=filled(glass,pmax);
        m.albedo=lerp(tint*.05+.02,.02,in0);
        m.glow=displayed(at,whole,k,tint,pmax,cyberTime())*in0*1.15+tint*neonLine(glass-.02,.04,pmax)*.35*(1-smoothstep(.05,.2,pmax));
        m.mirror=.3;
        m.rough=.1;
        return;
    }
    // 128 dark machine panels, 136 painted metal.
    float2 q=plane/(code==128?float2(2.4,1.8):float2(3.1,2.5));
    float2 e=abs(frac(q)-.5);
    float joint=smoothstep(.480,.496,max(e.x,e.y))*near;
    float unit=hash(floor(q)+tint.r*77);
    m.albedo=tint*(code==128?.75+.5*unit:.9)*(.55+.6*grime)*(1-.6*joint);
    m.rough=code==128?.40:.55;
    m.mirror=code==128?.22:.08;
    m.glow=m.albedo*(night*1.5+float3(.02,.028,.04));
    // Small status lamps on the panels.
    if(code==128) m.glow+=neonTone(frac(unit*19))*step(.90,unit)*near*slab(frac(q.x),.44,.56,.02)*slab(frac(q.y),.47,.53,.02)*.8;
}
#endif
