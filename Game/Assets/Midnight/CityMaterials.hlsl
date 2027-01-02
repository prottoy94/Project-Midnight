#ifndef MIDNIGHT_CITY_MATERIALS
#define MIDNIGHT_CITY_MATERIALS
// Old Quarter and Glass Mile. Finish codes from 32 share the market material, so
// a whole building stays in one batch. One quad carries a full elevation: the
// integer part of U holds bays*32+seed and the integer part of V the storeys.
TEXTURE2D(_SignSheet);
SAMPLER(sampler_SignSheet);
float _SignCount;

float3 bulbColour(float h)
{
    return h<.44?float3(1,.64,.34):h<.74?float3(1,.86,.66):h<.93?float3(.78,.92,1):float3(.60,1,.78);
}

// Signed distance to the character in cell units, positive inside.
float signDistance(float id,float2 uv,float2 gx,float2 gy)
{
    float row=floor(id/16);
    float2 at=(float2(id-row*16,row)+clamp(uv,.01,.99))/16;
    return (SAMPLE_TEXTURE2D_GRAD(_SignSheet,sampler_SignSheet,at,gx/16,gy/16).r-.5)*.21875;
}

void citySign(float2 raw,float2 gx,float2 gy,float3 tint,int kind,inout Material m)
{
    float id=floor(raw.x*.5+.125);
    float2 uv=float2(raw.x-2*id,raw.y);
    float d=-.1;
    float footprint=max(length(gx),length(gy));
    float aa=max(footprint*.75,.0012);
    if(id>0)
    {
        if(kind==44)
        {
            // Lamp matrix. Each dot takes the value at its centre.
            float2 dots=uv*30;
            float2 centre=(floor(dots)+.5)/30;
            float bead=1-smoothstep(.30,.46,length(frac(dots)-.5));
            float close=1-smoothstep(.25,.7,footprint*30);
            d=signDistance(id,lerp(uv,centre,close),gx,gy);
            float on=smoothstep(-aa,aa,d+.004)*lerp(.62,bead,close);
            m.glow=tint*1.9*on+tint*.012;
            m.albedo=.012;m.rough=.35;
            return;
        }
        d=signDistance(id,uv,gx,gy);
    }
    float letter=smoothstep(-aa,aa,d);
    float bright=luma(tint);
    if(kind==40)
    {
        // Back-lit acrylic with coloured characters.
        m.glow=lerp(float3(1,.92,.77)*.47,tint*.16,letter);
        m.albedo=.025;m.rough=.55;m.mirror=.2;
    }
    else if(kind==41)
    {
        // A coloured face with pale characters, or dark ones on yellow.
        float3 text=bright>.42?float3(.10,.008,.004):float3(1.05,.95,.78);
        m.glow=lerp(tint*.70,text,letter);
        m.albedo=.05;m.rough=.25;m.mirror=.3;
    }
    else if(kind==42)
    {
        // Glass tubes follow the outline of each character on a dark plate.
        float tube=abs(d-.006);
        float w=.0052;
        float stripe=(1-smoothstep(w-aa,w+aa,tube))*saturate(w*2.2/aa);
        float core=(1-smoothstep(0,w*.7+aa,tube))*saturate(w*2/aa);
        float halo=exp2(-tube*62)*.36+letter*.16;
        // At a distance the two sides of a tube merge into one bright stroke.
        float blend=smoothstep(.006,.022,aa);
        m.glow=tint*(stripe*2.6+halo)+core*.55;
        m.glow=lerp(m.glow,tint*(letter*1.5+halo*.8),blend);
        m.albedo=.014;m.rough=.4;
    }
    else if(kind==53)
    {
        // Gilded characters on lacquer, with a small lamp above the board.
        float3 gold=float3(1.0,.60,.17);
        m.glow=lerp(tint*.05,gold*.62,letter)*(.55+.45*uv.y);
        m.albedo=lerp(natural(tint,.95)*.42,gold*.6,letter);
        m.f0=lerp(.05,.45,letter);
        m.rough=.30;m.mirror=.25;
    }
    else
    {
        // Painted timber or metal, lit only by the street.
        float3 text=bright>.36?float3(.045,.012,.008):float3(.62,.50,.26);
        m.albedo=lerp(natural(tint,.95)*.5,text,letter);
        m.rough=.42;
    }
}

void cityFacade(float3 p,float3 n,float3 v,float2 raw,float2 gx,float2 gy,float3 tint,float dist,int kind,inout Material m)
{
    float idx=floor(raw.x*.5+.125), storeys=floor(raw.y*.5+.125);
    float2 uv=raw-2*float2(idx,storeys);
    float bays=floor(idx/32), id=idx-32*bays;
    float2 scale=max(1,float2(bays,storeys));
    float2 grid=uv*scale, cell=floor(min(grid,scale-.001)), f=grid-cell;
    float2 px=max(abs(gx)+abs(gy),.00005)*scale;
    if(kind==35)
    {
        // Offices use the walls of the towers behind them.
        officeWall(grid,scale,px,dot(floor(sqrt(tint)*255+.5),float3(1.3,2.7,.9)),id,max(p.y,0),1,tint,p,n,v,dist,m);
        return;
    }
    float wide=max(px.x,px.y);
    float fine=(1-smoothstep(.05,.22,wide))*(.35+.65*_MidnightDetail);
    float merge=smoothstep(.34,1.0,wide);
    // Interpolated colours differ in their last digits, so round before using them as a seed.
    float key=id*13.7+dot(floor(tint*255+.5),float3(1.3,2.7,.9));
    float r=hash(cell+float2(key,3.1)), q=hash(cell.yx+float2(9.7,key)), t=hash(cell*1.7+float2(key,21.3));
    float2 plane=float2(dot(p.xz,float2(-n.z,n.x)),p.y);
    float stain=noise(float2(plane.x*1.6,plane.y*.13+key));
    float grime=noise(plane*.5+key);
    float3 wall=natural(tint,.85)*.62*(.52+.38*grime+.42*stain*stain);
    float facing=max(dot(n,v),.06);
    float2 sight=float2(dot(cross(n,float3(0,1,0)),v),v.y)/(facing+.40);
    bool flats=kind==34, block=kind==33, side=kind==36;

    float4 rect=flats?float4(.06,.02,.94,.76):
        block?float4(.12,.33,.88,.82):side?float4(.30,.38,.70,.80):float4(.08,.30,.92,.85);
    float has=side?step(.62,q)*step(.25,frac(key*.17+cell.x*.37)):1;
    // Home-made extensions stand a little proud of the wall in their own colours.
    float extra=block?step(.70,t):kind==32?step(.88,t):0;
    if(extra>0)
    {
        rect=lerp(rect,float4(.05,.24,.95,.92),.8);
        float skin=opening(f,float4(.01,.10,.99,.955),px);
        float3 shade=r<.25?float3(.32,.20,.17):r<.5?float3(.17,.26,.24):r<.75?float3(.33,.31,.24):float3(.20,.24,.30);
        shade*=.62+.4*grime;
        shade*=1-.35*fine*step(.86,frac(f.x*13));
        wall=lerp(wall,shade,skin);
        wall*=1-.62*slab(f.y,.02,.10,px.y);
    }
    float window=opening(f,rect,px)*has;
    float2 pane=saturate((f-rect.xy)/(rect.zw-rect.xy));
    float2 back=pane-sight*float2(.19,.26);

    // Which rooms are awake, and what kind of lamp they use.
    // A family uses two or three windows, and most of the street is asleep.
    float family=hash(float2(floor((cell.x+floor(3*hash(float2(key,8.8))))/3)*1.3+key,cell.y*1.7));
    float awake=side?step(.80,r):step(family,.24+.34*hash(float2(key,1.7)))*step(.30,r)+step(.955,r);
    awake=saturate(awake);
    float3 bulb=bulbColour(q);
    float level=1.15*lampLevel(t);
    float room=.38+.70*saturate(back.y);
    float curtain=step(pane.x,.52*q)+step(1-.42*t,pane.x);
    curtain=saturate(curtain)*step(.30,hash(cell+7.7));
    float ceiling=1-smoothstep(.02,.10,abs(back.y-.82));
    room+=1.3*ceiling*step(.3,back.x)*step(back.x,.62);
    room*=1-.62*step(back.y,.22+.20*hash(float2(floor(back.x*5),r*91)));
    room=lerp(room,.62+.16*cos(pane.x*64)*fine,curtain);
    room=lerp(.62,room,saturate(fine+.25));
    // Aluminium frames: two to four sashes and a transom.
    float sashes=flats?2:side?2:4;
    float2 fw=px/(rect.zw-rect.xy);
    float gap=abs(frac(pane.x*sashes+.5)-.5)/sashes;
    float bars=1-smoothstep(.012,.012+fw.x+.004,gap);
    if(!flats) bars=max(bars,1-smoothstep(.012,.012+fw.y+.004,abs(pane.y-.70)));
    bars*=1-.75*smoothstep(.02,.12,fw.x);
    float3 light=bulb*level*awake*room*lerp(1,.72,curtain);
    m.glow=window*(1-bars)*light;

    float3 surface=wall;
    {
        // Floor stripe, reveal shadow, sill and the dirt that runs from it.
        float edge=slab(f.y,-.2,.05,px.y);
        surface=lerp(surface,wall*1.35+.02,edge*.8);
        surface*=1-.45*slab(f.y,.955,1.2,px.y);
        float run=slab(f.x,rect.x,rect.z,px.x)*slab(f.y,.0,rect.y,px.y)*has;
        surface*=1-.38*run*stain;
        if(!flats && !side && has>0)
        {
            // Air conditioners under the sill. Every one hums at a different age.
            float cooler=step(.50,hash(cell+float2(key,41)))*(1-extra);
            float4 unit=t<.5?float4(.54,.06,.86,.27):float4(.14,.06,.46,.27);
            float casing=opening(f,unit,px)*cooler;
            float2 u=(f-unit.xy)/(unit.zw-unit.xy);
            float fan=1-smoothstep(.34,.34+fw.x*2+.03,length((u-float2(.36,.5))*float2(1.45,1)));
            float3 metal=float3(.30,.30,.28)*(.55+.55*r);
            metal*=1-.72*fan*fine;
            metal*=1-.35*step(u.y,.12);
            surface*=1-.5*opening(f,unit+float4(-.02,-.07,.03,-.02),px)*cooler;
            surface=lerp(surface,metal,casing);
            // Washing on a rack in front of some windows.
            float stripe=step(.80,q)*(1-cooler)*slab(f.y,.07,.29,px.y)*slab(f.x,.12,.88,px.x);
            float cloth=hash(float2(floor(f.x*9),r*77));
            float3 dye=cloth<.3?float3(.42,.40,.37):cloth<.55?float3(.30,.05,.05):cloth<.78?float3(.05,.12,.26):float3(.34,.26,.07);
            surface=lerp(surface,dye*(.6+.5*frac(f.x*9)),stripe*step(.16,frac(f.x*9))*step(.10+.1*cloth,f.y));
        }
        // A drain pipe on some bays.
        float pipe=step(.72,hash(float2(cell.x,key)))*slab(f.x,.012,.055,px.x)*(1-extra);
        surface=lerp(surface,.11+.10*grime,pipe*(1-merge));
        if(kind==32 && frac(key*.31)<.45)
        {
            // Small mosaic tiles on the better blocks.
            float2 tile=abs(frac(plane*float2(9,9))-.5);
            surface*=1-.30*fine*smoothstep(.40,.47,max(tile.x,tile.y));
            m.rough=.42;
        }
    }
    float3 frame=.17*(.7+.5*grime);
    float dark=window*(1-bars);
    m.albedo=lerp(surface,frame,window*bars);
    m.albedo=lerp(m.albedo,.012,dark);
    m.rough=lerp(max(m.rough,.62),.10,dark);
    m.mirror=.65*dark;
    // The top of an opening sits in shadow.
    m.glow*=1-.5*slab(pane.y,.93,1.5,fw.y);

    // Rooms smaller than a pixel become an even glow instead of sparkling.
    float3 average=(side?.005:flats?.032:.026)*float3(1,.76,.50)*(.4+1.2*noise(grid*float2(.21,.15)+key));
    m.glow=lerp(m.glow,average,merge);
    m.albedo=lerp(m.albedo,wall*.55,merge);
    m.mirror*=1-.7*merge;
}

// Wall-sized displays. Slow, original pictures with no flashes.
void cityScreen(float2 raw,float2 gx,float2 gy,float3 tint,inout Material m)
{
    float idx=floor(raw.x*.5+.125), storeys=floor(raw.y*.5+.125);
    float2 uv=raw-2*float2(idx,storeys);
    float bays=floor(idx/32), id=idx-32*bays;
    float2 count=max(1,float2(bays,storeys))*7;
    float2 px=max(abs(gx)+abs(gy),.00005)*count;
    float close=1-smoothstep(.20,.62,max(px.x,px.y));
    float2 led=uv*count;
    float2 q=lerp(uv,(floor(led)+.5)/count,close);
    float ratio=count.x/count.y;
    float2 s=float2((q.x-.5)*ratio,q.y-.5);
    float time=_Time.y*(1-_MidnightStill)+id*17;
    float3 other=float3(tint.b,tint.r*.55+.10,tint.g*.8+.25);
    float3 c;
    float scene=fmod(id,5);
    if(scene<1)
    {
        // Moonrise over moving water.
        c=lerp(other*.30,tint*.55,saturate(q.y*1.3-.2));
        float2 moon=s-float2(.12*ratio,.12+.03*sin(time*.11));
        c=lerp(c,float3(1.1,.95,.75),1-smoothstep(.190,.205,length(moon)));
        [unroll] for(int k=0;k<4;k++)
        {
            float w=.36-.09*k+.030*sin(q.x*(7+2.3*k)+time*(.34+.11*k)+k*2);
            c=lerp(c,lerp(other,float3(.02,.05,.14),k*.28),smoothstep(-.006,.006,w-q.y));
        }
    }
    else if(scene<2)
    {
        // Large characters slide across two blocks of colour.
        float slope=s.x*.55+s.y+.22*sin(time*.19);
        c=lerp(tint*.50,other*.42,smoothstep(-.004,.004,slope));
        c=lerp(c,float3(1,.92,.80)*.55,smoothstep(-.004,.004,.030-abs(slope)));
        float along=(s.x+time*.055)/.62;
        float2 cell=float2(frac(along),(q.y-.21)/.58);
        float slot=1+floor(hash(float2(floor(along),id))*_SignCount);
        float2 lx=gx*ratio/.62,ly=gy*ratio/.62;
        float d=cell.y>.01 && cell.y<.99?signDistance(slot,cell,lx,ly):-.1;
        float soft=max(length(lx)+length(ly),.0012);
        c=lerp(c,float3(1.15,1.05,.92),smoothstep(-soft,soft,d));
    }
    else if(scene<3)
    {
        // Paper fish drifting past reeds.
        c=lerp(float3(.01,.06,.10),tint*.36,q.y);
        [unroll] for(int k=0;k<5;k++)
        {
            float2 o=float2((frac(hash(float2(k,id))+time*(.021+.007*k))-.5)*(ratio+.5),(hash(float2(id,k+3))-.5)*.72+.03*sin(time*.6+k));
            float2 e=(s-o)*float2(1,2.1);
            float body=length(e)-.095;
            float2 tail=s-o+float2(.115,0);
            float fin=max(abs(tail.x)-.045,abs(tail.y)-(.052-.55*tail.x-.02));
            c=lerp(c,k%2==0?float3(1.1,.34,.10):float3(1,.9,.74),1-smoothstep(-.004,.006,min(body,fin)));
        }
    }
    else if(scene<4)
    {
        // Slow columns of light, like a graphic equaliser.
        float column=floor(q.x*18);
        float high=.18+.62*(.5+.5*sin(time*(.35+.3*hash(float2(column,id)))+column*1.3));
        float band=step(q.y,high)*step(.18,frac(q.x*18))*step(.24,frac(q.y*22));
        c=lerp(float3(.012,.016,.035),lerp(tint,other,q.y*1.2)*1.05,band);
    }
    else
    {
        // City lights sliding by at two speeds.
        c=lerp(other*.42,float3(.03,.02,.09),q.y);
        [unroll] for(int k=0;k<2;k++)
        {
            float x=q.x*ratio*(5-1.6*k)+time*(.05+.06*k);
            float tall=.62-.22*k-.34*hash(float2(floor(x),k+id));
            float front=step(q.y,tall);
            float win=step(.45,frac(x*4))*step(.5,frac(q.y*30))*step(.52,hash(float2(floor(x*4),floor(q.y*30)+k)));
            c=lerp(c,(k==0?tint*.14:float3(.012,.012,.03))+win*lerp(float3(1,.72,.34),tint,.35)*(.5+.5*k),front);
        }
    }
    float2 bead=abs(frac(led)-.5);
    c*=lerp(1,1.55*(1-smoothstep(.30,.48,max(bead.x,bead.y))),close);
    m.glow=c*1.15;
    m.albedo=.015;
    m.rough=.3;
}

void cityMaterial(float3 p,inout float3 n,float3 v,float2 raw,float4 data,float dist,inout Material m)
{
    int kind=(int)floor(data.a*255+.5);
    float3 tint=data.rgb*data.rgb;
    float2 gx=ddx(raw), gy=ddy(raw);
    m.rough=.7;
    [branch] if(kind<=36) cityFacade(p,n,v,raw,gx,gy,tint,dist,kind,m);
    else if(kind==37)
    {
        // Dark window glass on vehicles and shelters.
        m.albedo=.012+tint*.02;
        m.rough=.10;
        m.mirror=1;
    }
    else if(kind==38)
    {
        // Leaves lit from below by the street. Clumps shade the ones inside.
        float leaf=noise(p.xz*8.3+p.y*6.1);
        float clump=noise(p.xz*1.9+p.y*1.4);
        if(raw.x>4)
        {
            n=crownNormal(raw);
            float3 turn=float3(noise(p.zy*5.3),noise(p.xz*5.3+9),noise(p.xy*5.3+4))-.5;
            n=normalize(n+turn*1.5);
        }
        m.albedo=lerp(float3(.0045,.0100,.0040),float3(.026,.043,.014),leaf*(.35+.8*clump));
        m.rough=.72;
    }
    else if(kind==46)
    {
        // Leaves and blossom in the colour of the tree.
        float leaf=leafGrain(p);
        float clump=noise(p.xz*1.9+p.y*1.4);
        if(raw.x>4)
        {
            n=crownNormal(raw);
            float3 turn=float3(noise(p.zy*5.3),noise(p.xz*5.3+9),noise(p.xy*5.3+4))-.5;
            n=normalize(n+turn*1.5);
        }
        m.albedo=natural(tint,.95)*.62*(.14+leaf*(.35+.8*clump));
        m.glow=m.albedo*float3(.10,.13,.18)*saturate(.4+.6*n.y);
        m.rough=.72;
    }
    else if(kind==63)
    {
        // Silver plumes of pampas grass. They let the light through.
        float thread=noise(float2(raw.x*58,raw.y*2.3))*.6+noise(float2(raw.x*131,raw.y*4.1))*.4;
        m.albedo=natural(tint,.95)*(.18+.44*thread);
        m.glow=m.albedo*float3(.11,.14,.19);
        m.rough=.85;
    }
    else if(kind==55)
    {
        // Needles in long sprays, darker below the next layer of branches.
        n=raw.y>-.5?crownNormal(raw):float3(0,-1,0);
        float3 turn=float3(noise(p.zy*7.3),noise(p.xz*7.3+9),noise(p.xy*7.3+4))-.5;
        n=normalize(n+turn*1.2);
        float spray=noise(float2(raw.x*31,raw.y*5))*.30+leafGrain(p)*.45+noise(float2(raw.x*61,raw.y*13))*.25;
        float up=raw.y>-.5?saturate((raw.y+.1)/.85):.9;
        m.albedo=natural(tint,.95)*.52*(.12+spray*spray*1.5)*lerp(1,.40,up);
        m.albedo*=1+daylight()*float3(.62,1.04,.65);
        m.glow=m.albedo*float3(.20,.26,.34)*saturate(.4+.6*n.y);
        m.rough=.8;
    }
    else if(kind==56)
    {
        // A spray of leaves. Its light and lean come from the sheet, its shade and
        // colour from the tree. Leaves let some light through from behind.
        float4 s=leafSpray(raw,gx,gy);
        float2 lean=(s.ba-.5)*2;
        float3 t=normalize(cross(n,float3(.13,1,.07)));
        n=normalize(n+(t*lean.x+cross(n,t)*lean.y)*.95+v*.38);
        float hue=noise(p.xz*1.7+p.y*1.3);
        float3 leaf=natural(tint,.95)*lerp(float3(.84,.95,1.10),float3(1.18,1.04,.80),hue);
        m.albedo=leaf*.92*(.10+1.05*s.g*s.g)*(.80+.40*noise(p.xy*2.3+p.z));
        // Leaf blades transmit a warm fraction of direct sun from behind.
        float through=saturate(-dot(n,_HarbourSun.xyz))*saturate(-dot(v,_HarbourSun.xyz));
        m.albedo*=1+daylight()*.30+_HarbourLight.rgb*through*.55;
        m.glow=m.albedo*float3(.10,.13,.18)*saturate(.4+.6*n.y);
        m.rough=.62;
    }
    else if(kind==57)
    {
        // Bark, ridged along the branch, paler where it flakes.
        float ridge=noise(float2(raw.x*13,raw.y*2.1))*.6+noise(float2(raw.x*31,raw.y*6.3+4))*.4;
        float flake=smoothstep(.56,.74,noise(raw*float2(3.1,1.7)+p.y));
        float plate=smoothstep(.10,.42,noise(float2(raw.x*7+3,raw.y*4.6)));
        m.albedo=tint*(.20+.62*ridge)*lerp(1,1.35,flake)*(.45+.55*plate);
        m.rough=.85;
    }
    else if(kind==47)
    {
        // Dry stone walls in uneven courses, with moss where water runs.
        float2 q=abs(n.y)>.68?p.xz:raw.x>4?raw:float2(dot(p.xz,float2(-n.z,n.x)),p.y);
        const float2 size=float2(.50,.26);
        float2 cell=q/size;
        cell.y+=.42*noise(q*float2(.55,.2))+.16*noise(q*float2(2.1,1.7));
        float course=floor(cell.y);
        cell.x+=7.3*hash(float2(course,3.1));
        // Every joint is moved to one side, so no two stones have the same length.
        float stone=floor(cell.x);
        float cut=.62*hash(float2(stone,course));
        if(frac(cell.x)<cut) { stone-=1;cut=.62*hash(float2(stone,course)); }
        float2 id=float2(stone,course);
        float after=1+.62*hash(float2(stone+1,course));
        float2 gap=float2(min(cell.x-stone-cut,stone+after-cell.x),min(frac(cell.y),1-frac(cell.y)))*size;
        float near=1-smoothstep(16,70,dist);
        // Rounded corners and rough faces that fall away to the joints.
        float inset=min(gap.x,gap.y)+.012*(noise(q*23)-.5)-.020*saturate(1-(gap.x+gap.y)/.07);
        float joint=(1-smoothstep(.004,.034,inset))*near;
        float tone=.58+.70*hash(id)*near+.34*noise(q*3.1)+.18*(noise(q*17)-.5)*near;
        float moss=smoothstep(.46,.78,noise(q*float2(.7,.32)+11))*(.35+.65*noise(q*4.3));
        m.albedo=.150*tone*lerp(float3(1,.97,.91),natural(tint,.6)*2.4,.35);
        m.albedo=lerp(m.albedo,float3(.030,.048,.016)*(.6+tone*.6),moss*.75);
        m.albedo*=1-.72*joint;
        m.rough=.85;
    }
    else if(kind==49)
    {
        // Painted beams: blue and green panels, gold edges and a flower.
        float idx=max(1,floor(raw.x*.5+.125));
        float at=(raw.x-2*floor(raw.x*.5+.125))*idx;
        float2 uv=float2(frac(at),raw.y);
        float px=max(fwidth(at),fwidth(raw.y));
        float close=1-smoothstep(.10,.45,px);
        float wave=.05*abs(sin(uv.y*9.42));
        float zone=abs(uv.x-.5)-.33+wave;
        float green=step(.5,frac(floor(at)*.5+step(0,zone)*.5));
        float3 c=lerp(float3(.012,.060,.260),float3(.010,.150,.085),green);
        float2 q=float2((uv.x-.5)*2.6,uv.y-.5);
        float r=length(q),petal=.24+.055*cos(atan2(q.y,q.x)*8);
        c=lerp(c,float3(.62,.50,.34),step(r,petal)*step(zone,-.02));
        c=lerp(c,float3(.45,.030,.014),step(r,.10)*step(zone,-.02));
        float gold=max(1-smoothstep(.012,.026,abs(zone)),step(.43,abs(uv.y-.5)));
        c=lerp(c,float3(.72,.42,.09),gold);
        c=lerp(float3(.12,.12,.12),c,close);
        m.albedo=c*(.75+.35*noise(p.xz*3+p.y*5));
        m.glow=m.albedo*.055;
        m.rough=.45;
    }
    else if(kind==52)
    {
        // Glazed roof tiles. U holds the number of rows across the panel.
        float idx=max(1,floor(raw.x*.5+.125));
        float across=(raw.x-2*floor(raw.x*.5+.125))*idx;
        float close=1-smoothstep(.12,.5,fwidth(across));
        float rib=.5+.5*cos(across*6.2832);
        float course=marketSeam(raw.y*4,.07)*close;
        m.albedo=natural(tint,.95)*.52*lerp(.72,.34+.72*rib,close)*(1-.4*course);
        m.albedo*=.80+.36*noise(p.xz*1.7+p.y);
        m.rough=lerp(.42,.24,rib*close);
        m.f0=.06;
        m.mirror=.45*rib;
    }
    else if(kind==54)
    {
        // Painted cloth scales, lit from inside like a lantern.
        float idx=max(1,floor(raw.x*.5+.125));
        float2 q=float2((raw.x-2*floor(raw.x*.5+.125))*idx,raw.y*3);
        q.x+=.5*fmod(floor(q.y),2);
        float2 f=frac(q)-float2(.5,1);
        float d=length(f*float2(1,.8));
        float close=1-smoothstep(.2,.6,fwidth(q.y));
        float edge=smoothstep(.40,.47,d)*(1-smoothstep(.50,.56,d))*close;
        m.glow=tint*(.42+.45*saturate(1-d))*(.7+.3*saturate(dot(n,v)));
        m.glow=lerp(m.glow,float3(.95,.60,.16)*.8,edge);
        m.albedo=tint*.35;
        m.rough=.6;
    }
    else if(kind==39)
    {
        // Paper screens behind a timber lattice.
        float idx=floor(raw.x*.5+.125), storeys=floor(raw.y*.5+.125);
        float2 uv=raw-2*float2(idx,storeys);
        float bays=floor(idx/32), id=idx-32*bays;
        float2 scale=max(1,float2(bays,storeys));
        float2 px=max(abs(gx)+abs(gy),.00005)*scale;
        float2 lattice=abs(frac(uv*scale+.5)-.5);
        float bar=max(1-smoothstep(.055,.055+px.x,lattice.x),1-smoothstep(.055,.055+px.y,lattice.y));
        bar=lerp(bar,.2,smoothstep(.4,1,max(px.x,px.y)));
        float room=hash(float2(id,floor(uv.x*4)));
        m.glow=tint*(.20+.34*room)*(.62+.38*uv.y)*(1-bar);
        m.albedo=lerp(tint*.3,float3(.035,.018,.010),bar);
    }
    else if(kind==45)
    {
        // A tall lobby with timber fins, a long desk and a row of ceiling lamps.
        float idx=floor(raw.x*.5+.125);
        float2 uv=float2(raw.x-2*idx,raw.y);
        float facing=max(dot(n,v),.06);
        float2 back=uv-float2(dot(cross(n,float3(0,1,0)),v),v.y)/(facing+.40)*float2(.26,.17);
        float fins=step(.55,frac(back.x*5+idx*.37))*step(.22,back.y)*step(back.y,.80);
        float3 c=tint*(.07+.22*saturate(back.y))*(1-.30*fins);
        c*=.62+.75*noise(float2(back.x*1.7+idx*3.1,back.y*1.3));
        if(fmod(idx,3)<1)
        {
            float2 art=abs(back-float2(.5,.47))-float2(.31,.17);
            float3 paint=lerp(float3(.05,.16,.22),float3(.42,.13,.05),smoothstep(.3,.7,noise(back*float2(5,9)+idx)));
            c=lerp(c,paint*.9,1-step(0,max(art.x,art.y)));
        }
        c=lerp(c,float3(.050,.034,.022),step(back.y,.17)*step(.12,back.x));
        c=lerp(c,tint*.14,step(back.y,.055));
        c+=tint*.85*step(.40,frac(back.x*4+.2))*(1-smoothstep(.012,.022,abs(back.y-.88)));
        float2 margin=min(uv,1-uv);
        float frame=step(min(margin.x*.6,margin.y),.012);
        m.glow=c*(.55+.45*facing)*(1-frame);
        m.albedo=.012;m.rough=.10;m.mirror=.9*(1-frame);
    }
    else if(kind==48) cityScreen(raw,gx,gy,tint,m);
    else if(kind==50)
    {
        // Safety netting that sags between the bamboo.
        float sag=noise(p.xz*1.3+p.y*.6);
        float weave=.86+.14*_MidnightDetail*sin(p.y*41)*(1-smoothstep(12,40,dist));
        m.albedo=natural(tint,.95)*.40*(.55+.75*sag)*weave;
        m.rough=.9;
    }
    else if(kind==51)
    {
        // Canvas awning stripes.
        float idx=floor(raw.x*.5+.125);
        float u=raw.x-2*idx;
        float stripe=step(.5,frac(u*max(1,idx)));
        m.albedo=lerp(natural(tint,.95)*.55,float3(.46,.42,.34),stripe*step(.5,idx))*(.7+.4*noise(p.xz*2));
        m.rough=.85;
    }
    else citySign(raw,gx,gy,tint,kind,m);
}
#endif
