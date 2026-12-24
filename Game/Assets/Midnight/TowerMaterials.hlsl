#ifndef MIDNIGHT_TOWER_MATERIALS
#define MIDNIGHT_TOWER_MATERIALS
// Walls of offices and homes after dark. A wall is measured in bays and floors.
// The key belongs to the whole building, so all of its sides share one design,
// one kind of lamp and one level of activity. Rooms light up in groups: a company
// rents several bays or a full floor, and a family uses two or three windows.

float slab(float x,float lo,float hi,float w) { return saturate((x-lo)/w+.5)*saturate((hi-x)/w+.5); }
float opening(float2 f,float4 r,float2 w) { return slab(f.x,r.x,r.z,w.x)*slab(f.y,r.y,r.w,w.y); }

// Most rooms are dim and only a few are bright.
float lampLevel(float h) { return .072*exp2(h*3.6); }
// From a warm bulb to a cool tube.
float3 lampTone(float cool)
{
    return cool<.5?lerp(float3(1,.67,.37),float3(1,.87,.67),cool*2):lerp(float3(1,.87,.67),float3(.79,.91,1),cool*2-1);
}

// The buildings opposite, seen in the glass. Panes never sit perfectly flat, so
// each one shows a slightly different part of them. Signs is zero where the
// street below has none.
float3 glassCity(float3 p,float3 n,float3 v,float2 cell,float key,float rise,float signs,float dist)
{
    float3 side=normalize(cross(n,float3(0,1,0)));
    float2 tilt=(float2(hash(cell+key),hash(cell.yx+key+3))-.5)*.022;
    float3 r=reflect(-v,normalize(n+side*tilt.x+float3(0,tilt.y,0)));
    float reach=34/max(dot(r,n),.12);
    float along=dot(p+r*reach,side), up=rise+r.y*reach;
    float block=floor(along/23+key);
    float top=14+74*hash(float2(block,key));
    float inside=smoothstep(top+1.5,top-1.5,up)*smoothstep(0,1.5,up);
    // Their windows, on a grid of their own.
    float2 w=float2(along/3.1,up/3.4), id=floor(w), f=w-id;
    float2 soft=.10+dist*.0016;
    float lit=step(.70,hash(id+key));
    float3 c=lampTone(hash(id.yx+key))*lampLevel(hash(id*1.7+key))*lit*opening(f,float4(.16,.24,.84,.84),soft)*.72;
    c=(c+float3(.010,.011,.014))*inside;
    // Shop fronts glow near the pavement, in the colour of their signs.
    float hue=hash(float2(floor(along/5.5),key));
    float3 shop=lerp(float3(1,.84,.64),.55+.45*cos(6.283*(hue+float3(0,.33,.67))),signs*.6);
    c+=shop*exp(-abs(up-2.5)*.42)*(.05+.17*signs)*(.4+.6*hash(float2(floor(along/5.5),key+4)));
    return c;
}

void officeWall(float2 g,float2 count,float2 px,float key,float face,float rise,float signs,float3 tint,float3 p,float3 n,float3 v,float dist,inout Material m)
{
    const float2 size=float2(2.3,3.8);
    g=clamp(g,.001,count-.001);
    float2 cell=floor(g), f=g-cell;
    float2 plane=float2(dot(p.xz,float2(-n.z,n.x)),p.y);
    int style=(int)floor(hash(float2(key,7.7))*6);
    float busy=hash(float2(key,1.7)), cool=hash(float2(key,5.3));
    float fine=(1-smoothstep(.05,.24,max(px.x,px.y)))*(.35+.65*_MidnightDetail);

    // Six ways to clad a tower.
    float4 rect=float4(.022,.10,.978,.985);          // glass from floor to ceiling
    if(style==1) rect=float4(-1,.36,2,.93);          // long bands of window
    else if(style==2) rect=float4(.15,.05,.85,.985); // upright fins
    else if(style==3) rect=float4(.21,.24,.79,.86);  // openings cut in stone
    else if(style==4) rect=float4(fmod(cell.x+floor(count.x*.5),4)<1?.52:.03,.26,.97,.95); // groups between broad piers
    else if(style==5) rect=float4(.012,.03,.988,.995); // dark mirror glass
    // Pumps and lifts fill a whole floor now and then.
    float period=13+floor(8*hash(float2(key,6.1)));
    float plant=step(fmod(cell.y+floor(period*.45),period),.5)*step(9,count.y);
    float has=1-plant;

    // Who is still at work?
    float run=3+floor(6*hash(float2(key,9.1)));
    float shift=floor(run*hash(float2(cell.y,key+2.3)));
    float tenant=floor((cell.x+shift)/run)+face*19;
    float a=hash(float2(tenant*1.31+key,cell.y)), b=hash(float2(cell.y*1.7+key,tenant));
    float c=hash(cell+float2(face*31+key,key*.37));
    float whole=step(hash(float2(cell.y*1.37,key+7)),.15+.19*busy);
    a=lerp(a,hash(float2(cell.y*2.1,key+11)),whole);
    b=lerp(b,hash(float2(cell.y*3.3,key+13)),whole*.85);
    float share=(style==5?.13+.18*busy:.17+.40*busy*busy);
    float work=step(a,share);
    float guard=step(a,share+.26)*(1-work);          // only the safety lamps
    float seat=step(.955,c)*(1-work);                // one person working late
    float level=work*lampLevel(b)*(.80+.40*c)*step(.10,frac(c*17.3))+seat*.6*lampLevel(frac(c*91.7))+guard*.016;
    float3 bulb=lampTone(saturate(cool*1.3-.15+(hash(float2(tenant*.7,cell.y+key))-.5)*.55));

    // Look through the glass to the real position of the ceiling and the back wall.
    float room=.62;
    float2 pane=saturate((f-saturate(rect.xy))/(saturate(rect.zw)-saturate(rect.xy)));
    [branch] if(fine>.03 && level>.02)
    {
        float3 r=float3(-dot(cross(n,float3(0,1,0)),v),-v.y,max(dot(n,v),.02));
        float2 at=float2(g.x,f.y)*size;
        const float high=3.38;
        float back=(5+5*b)/r.z;
        float level2=r.y>0?(high-at.y)/max(r.y,.001):(.12-at.y)/min(r.y,-.001);
        level2=max(level2,0);
        float3 hit=float3(at,0)+r*min(back,level2);
        float seen;
        if(level2<back && r.y>0)
        {
            float2 tile=float2(hit.x/2.3+.2,hit.z/2.1+b*3);
            float2 soft=max(px*size*.6,.03);
            tile=frac(tile);
            seen=.34+2.3*slab(tile.x,.30,.72,soft.x)*slab(tile.y,.14,.86,soft.y);
        }
        else if(level2<back) seen=.15+.20*hash(floor(hit.xz*float2(.6,.55))+key);
        else
        {
            float2 unit=float2(floor(hit.x/1.5),tenant+cell.y*3);
            float tall=.4+1.9*hash(unit);
            seen=.42+.13*hit.y;
            seen*=1-.62*step(hit.y,tall)*step(.30,hash(unit.yx+5));
        }
        seen*=.30+.80*exp(-hit.z*.10);
        seen=lerp(seen,.10,step(high,at.y));
        // A few blinds are down.
        float drop=step(.76,frac(c*37.1))*(.25+.6*frac(c*73.3));
        seen=lerp(seen,.50+.10*cos(pane.y*88)*fine,step(1-drop,pane.y));
        room=lerp(.62,seen,saturate(fine*1.5));
    }

    float2 cover=saturate(rect.zw)-saturate(rect.xy);
    float2 mask=float2(slab(f.x,rect.x,rect.z,px.x),slab(f.y,rect.y,rect.w,px.y));
    float bars=0;
    if(style==1 || style==3)
    {
        float gap=style==1?min(f.x,1-f.x):abs(f.x-.5);
        bars=(1-smoothstep(.014,.014+px.x,gap))*(1-smoothstep(.2,.7,px.x));
    }
    else if(style!=2) bars=(1-smoothstep(.008,.008+px.y,abs(f.y-.80)))*(1-smoothstep(.1,.4,px.y))*.8;

    // Small bays merge into their company, then companies into an even glow.
    float mBay=smoothstep(.36,.95,px.x), mRun=smoothstep(.36,.95,px.x/run), mRow=smoothstep(.36,.95,px.y);
    float mean=(share*.30+.022)*.62;
    float patchy=.35+1.3*noise(g*float2(.13,.10)+key+face*7);
    float2 seenMask=float2(lerp(mask.x,cover.x,mBay),lerp(mask.y,cover.y,mRow));
    float window=seenMask.x*seenMask.y*has;
    float shine=lerp(level*room,(work*lampLevel(b)*.86+guard*.016+.010)*.60,mBay);
    shine=lerp(shine,mean*patchy,max(mRun,mRow));
    float3 glow=lerp(bulb,lampTone(saturate(cool*1.3-.15)),max(mRun,mRow))*shine*window*(1-bars);

    // The wall between the windows.
    float grime=noise(plane*.5+key), streak=noise(float2(plane.x*1.6,plane.y*.13+key));
    float3 wall;
    float smooth0=.45, coat=0;
    if(style==0 || style==5) { wall=lerp(float3(.018,.021,.027),natural(tint,.7)*.20,.6);smooth0=.14;coat=.8; }
    else if(style==1) wall=natural(tint,.45)*.55+.055;
    else if(style==2)
    {
        // Each fin turns one bright and one dark side to the street.
        float x=frac(f.x+.5);
        float fin=lerp(1,.45+1.1*slab(x,.34,.50,.03+px.x),1-mBay);
        wall=(natural(tint,.35)*.5+.085)*fin;
        smooth0=.32;
    }
    else
    {
        wall=lerp(natural(tint,.45)*.55,float3(.150,.138,.120),.45)+.020;
        float2 joint=abs(frac(plane*float2(.62,.95))-.5);
        wall*=1-.30*fine*smoothstep(.475,.492,max(joint.x,joint.y));
    }
    wall*=.66+.30*grime+.16*streak;
    wall*=1-.55*(1-mRow)*slab(f.y,-.2,.030,px.y);
    float slats=.55+.45*sin(f.y*52)*(1-smoothstep(.02,.10,px.y));
    wall=lerp(wall,float3(.035,.037,.040)*slats,plant*slab(f.y,.08,.94,px.y));

    float dark=window*(1-bars);
    m.albedo=lerp(wall,.030,seenMask.x*seenMask.y*has*bars);
    m.albedo=lerp(m.albedo,.010,dark);
    m.rough=lerp(smooth0,.08,dark);
    m.f0=.045;
    m.mirror=max(dark,coat*has)*(1-.55*mRow);
    m.glow=glow;
    // Spill from the street fades with height, so a tower darkens towards the sky.
    m.glow+=wall*(1-dark)*(float3(.100,.080,.062)*exp(-rise*.030)+float3(.016,.019,.026));
    [branch] if(m.mirror>.05 && dist<440)
    {
        float graze=pow(1-saturate(dot(n,v)),4);
        m.glow+=glassCity(p,n,v,cell,key,rise,signs,dist)*(.13+.87*graze)*m.mirror*(1-.7*saturate(shine*6))*(1-smoothstep(280,440,dist));
    }
}

void homeWall(float2 g,float2 count,float2 px,float key,float face,float rise,float3 tint,float3 p,float3 n,float3 v,float dist,inout Material m)
{
    const float2 size=float2(2.6,2.95);
    g=clamp(g,.001,count-.001);
    float2 cell=floor(g), f=g-cell;
    float2 plane=float2(dot(p.xz,float2(-n.z,n.x)),p.y);
    float fine=(1-smoothstep(.05,.24,max(px.x,px.y)))*(.35+.65*_MidnightDetail);
    float busy=hash(float2(key,1.7));
    bool balcony=hash(float2(key,7.7))<.36;

    // Every floor repeats one plan, and the plan is the same from the middle out.
    float column=min(cell.x,count.x-1-cell.x);
    float use=hash(float2(column*1.9+fmod(face,2)*5,key+2.1));
    float stairs=step(abs(cell.x-floor(count.x*(.30+.40*hash(float2(key,face+4))))),.5)*step(4,count.x)*step(fmod(face,2),.5);
    float4 rect=float4(.07,.14,.93,.86);
    float has=1;
    if(balcony) { rect=float4(.03,.33,.97,.93);has=step(use,.90); }
    else if(use<.38) rect=float4(.09,.16,.91,.86);
    else if(use<.74) rect=float4(.24,.32,.78,.84);
    else if(use<.88) rect=float4(.38,.50,.64,.80);
    else has=0;
    float4 landing=float4(.28,.18,.72,.88);
    rect=lerp(rect,landing,stairs);
    has=max(has,stairs);
    float small=(!balcony && use>=.74)?1:0;

    float unit=floor((cell.x+floor(3*hash(float2(key,8.8))))/3)+face*13;
    float q=hash(cell.yx+float2(9.7+face,key)), r=hash(cell+float2(key,face*29+3.1)), t=hash(cell*1.7+float2(key+face,21.3));
    float share=.36+.40*busy;
    float home=step(hash(float2(unit*1.3+key,cell.y*1.7)),share);
    float on=home*step(r,lerp(.70,.24,small))+(1-home)*step(r,.035);
    float level=on*lampLevel(t)*lerp(1,.5,small);
    float3 bulb=q<.44?float3(1,.60,.30):q<.72?float3(1,.81,.57):q<.95?float3(.86,.95,1):float3(.42,.60,1);
    // Curtains are closed in most rooms and colour the light a little.
    float curtain=step(.34,frac(q*13.7));
    float3 cloth=frac(q*5.1)<.5?1:frac(q*5.1)<.68?float3(1,.62,.45):frac(q*5.1)<.84?float3(.72,.95,.70):float3(.70,.82,1);
    bulb*=lerp(1,cloth*.72,curtain);

    float2 pane=saturate((f-rect.xy)/(rect.zw-rect.xy));
    float room=.62;
    if(fine>.03)
    {
        float2 sight=float2(dot(cross(n,float3(0,1,0)),v),v.y)/(max(dot(n,v),.06)+.40);
        float2 back=pane-sight*float2(.22,.30);
        float lamp=length((back-float2(.30+.4*r,.92))*float2(1.5,1));
        float seen=.30+.50*exp(-lamp*2.4)+1.4*(1-smoothstep(.05,.09,lamp));
        seen*=1-.60*step(back.y,.18+.34*hash(float2(floor(back.x*4),t*91)));
        float folds=.60+.13*cos(pane.x*58+q*9)+.20*pane.y;
        // Some curtains leave a gap in the middle.
        float drawn=curtain*max(step(.5,frac(r*7.7)),step(.17+.2*q,abs(pane.x-.5)));
        room=lerp(.62,lerp(seen,folds,drawn),saturate(fine*1.5));
    }
    float broken=step(hash(float2(cell.y,key+33)),.07);
    level=lerp(level,.085*(1-broken),stairs);
    bulb=lerp(bulb,float3(.80,.95,1),stairs);

    float2 cover=rect.zw-rect.xy;
    float2 fw=px/cover;
    float gap=abs(frac(pane.x*(balcony?3:2)+.5)-.5)/(balcony?3:2);
    float bars=(1-smoothstep(.016,.016+fw.x,gap))*(1-smoothstep(.08,.45,fw.x))*(1-stairs*.5);
    float mBay=smoothstep(.36,.95,px.x), mRow=smoothstep(.36,.95,px.y);
    float2 mask=float2(lerp(slab(f.x,rect.x,rect.z,px.x),cover.x,mBay),lerp(slab(f.y,rect.y,rect.w,px.y),cover.y,mRow));
    float window=mask.x*mask.y*has;
    float mean=share*.115*(.35+1.3*noise(g*float2(.21,.15)+key+face*7));
    float shine=lerp(level*room,mean,max(mBay,mRow));
    float3 glow=lerp(bulb,float3(1,.80,.58),max(mBay,mRow))*shine*window*(1-bars);

    // Painted concrete with stains below the sills and dark recesses between flats.
    float grime=noise(plane*.5+key), stain=noise(float2(plane.x*1.6,plane.y*.13+key));
    float3 wall=natural(tint,.80)*.52*(.50+.38*grime+.42*stain*stain);
    float recess=(!balcony && use>=.88)?1-stairs:0;
    wall*=1-.62*recess*(1-mBay);
    wall*=1-.40*(1-mRow)*slab(f.y,-.2,.045,px.y);
    float run=slab(f.x,rect.x,rect.z,px.x)*slab(f.y,0,rect.y,px.y)*has;
    wall*=1-.34*run*stain*(1-mRow);
    if(balcony)
    {
        // A pale parapet in front of each flat, open rails on others.
        float rail=slab(f.y,.02,.33,px.y)*has*(1-stairs);
        float bright=frac(key*.37)<.5?1.25:.55;
        wall=lerp(wall,wall*bright+.012,rail*(1-mRow));
        wall*=1-.35*(1-mBay)*(1-slab(f.x,.02,.98,px.x));
    }
    else
    {
        // Cooling units on brackets, one beside most bedrooms.
        float cooler=step(.42,hash(cell+float2(key,41)))*has*(1-stairs)*(1-small);
        float4 box=float4(.56,.03,.84,.15);
        wall*=1-.5*opening(f,box+float4(-.02,-.05,.03,-.02),px)*cooler*(1-mRow);
        wall=lerp(wall,.17*(.55+.55*r),opening(f,box,px)*cooler*(1-mRow));
    }
    float dark=window*(1-bars);
    m.albedo=lerp(wall,.10*(.7+.5*grime),window*bars);
    m.albedo=lerp(m.albedo,.012,dark);
    m.rough=lerp(.72,.12,dark);
    m.mirror=.55*dark*(1-.6*mRow);
    m.glow=glow*(1-.4*slab(pane.y,.93,1.5,fw.y)*(1-mRow));
    m.glow+=wall*(1-dark)*(float3(.120,.088,.062)*exp(-rise*.034)+float3(.018,.021,.028));
}

// A whole tower in one batch. U holds bays*64+1 plus the position in bays, and V
// holds floors*128+1 plus the position in floors. The last bits of the colour
// tell buildings apart. Alpha is 128 for offices and 64 for plant
// rooms and foundations, plus the side of the building.
void towerWall(float3 p,float3 n,float3 v,float2 raw,float4 data,float dist,inout Material m)
{
    float3 rgb=floor(data.rgb*255+.5);
    int code=(int)floor(data.a*255+.5);
    float2 px=max(abs(ddx(raw))+abs(ddy(raw)),.0001);
    float key=dot(rgb,float3(1.3,2.7,.9));
    float3 tint=data.rgb*data.rgb;
    if(n.y>.72)
    {
        // Roofs collect dust, puddles and the glow of the sky.
        m.albedo=.055*(.6+.7*noise(p.xz*.6))*lerp(1,.6,step(.55,noise(p.xz*.17+key)));
        m.glow=m.albedo*float3(.06,.07,.09);
        m.rough=.8;
        return;
    }
    if(code>=64 && code<128)
    {
        // Plant rooms and tanks: louvres, dust and a little light from the street.
        float slats=.62+.38*sin(p.y*17)*(1-smoothstep(60,170,dist));
        m.albedo=tint*.75*slats*(.6+.5*noise(float2(dot(p.xz,float2(-n.z,n.x))*1.3,p.y*.3)));
        m.glow=m.albedo*(float3(.120,.090,.066)*exp(-max(p.y,0)*.032)+float3(.018,.021,.028));
        m.rough=.8;
        return;
    }
    float bays=floor(raw.x/64), floors=floor(raw.y/128);
    float2 g=float2(raw.x-64*bays-1,raw.y-128*floors-1);
    // The first floor of the grid stands on the pavement.
    bool office=code>=128;
    float rise=max(g.y,0)*(office?3.8:2.95);
    if(office) officeWall(g,float2(bays,floors),px,key,code-128,rise,0,tint,p,n,v,dist,m);
    else homeWall(g,float2(bays,floors),px,key,code,rise,tint,p,n,v,dist,m);
    [branch] if(g.y<1+px.y)
    {
        // Shops, lobbies and shutters at street level.
        float unit=floor(g.x*.5), h=hash(float2(unit,key+code*3.1)), k=hash(float2(key+17,unit));
        float open0=step(h,.46);
        float2 f=float2(frac(g.x*.5),g.y);
        float2 fw=float2(px.x*.5,px.y);
        float front=opening(f,float4(.05,.04,.95,.74),fw), sign=opening(f,float4(.05,.79,.95,.94),fw);
        float inside=.55+.45*slab(frac(g.x*2.3+k),.10,.86,px.x*2.3)*(1-smoothstep(.3,.9,px.x));
        float3 tone=lampTone(.05+.62*k*k+.12*h);
        float street=1-smoothstep(1-px.y,1+px.y,g.y);
        float3 glow=tone*open0*(front*inside*(.05+.27*k*k)*(1-.45*f.y)+sign*step(.62,k)*.26);
        glow+=float3(1,.76,.5)*.012;
        m.glow=lerp(m.glow,glow,street);
        m.albedo=lerp(m.albedo,.035+.05*(1-front),street);
        m.mirror*=1-street;
        m.rough=lerp(m.rough,.5,street);
    }
}
#endif
