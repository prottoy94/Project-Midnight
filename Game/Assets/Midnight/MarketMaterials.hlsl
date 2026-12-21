// Moon Market. The alpha byte selects a surface from MarketBuilder.
// Face UVs repeat per quad. The spare integer bits identify lit rooms.
float marketSeam(float u,float w)
{
    float aa=max(.001,fwidth(u));
    float gap=abs(frac(u+.5)-.5);
    return (1-smoothstep(w-aa*.5,w+aa*.5,gap)) * saturate(1.35-aa);
}

float3 marketGlass(float3 n,float3 v,float2 uv,float id,float3 tint,float dist,int kind)
{
    bool shop=kind!=7;
    float which=hash(float2(id,11));
    float shade=hash(float2(id,47));
    float facing=max(dot(v,n),.035);
    float3 reflected=reflect(-v,n);
    float2 sight=float2(dot(cross(n,float3(0,1,0)),v),v.y);
    float2 back=uv-sight/(facing+.44)*float2(.24,.44);
    float2 inner=saturate(back);
    float2 margin=min(uv,1-uv);
    float light=step(.57,which)*(.18+shade*.61);
    float3 inRoom=float3(.013,.025,.052)+tint*light;
    float ceiling=smoothstep(.74,.8,inner.y);
    float sides=1-smoothstep(.01,.15,min(inner.x,1-inner.x));
    if(shop)
    {
        // Keep the shelving on the far wall as the eye moves past a display.
        float2 cell=inner*float2(10+floor(which*11),5+floor(shade*3));
        float product=hash(floor(cell)+float2(id,2));
        float height=.32+.49*product;
        float shelf=step(.13,inner.y)*step(inner.y,.662);
        float label=step(frac(cell.y),height)*step(.14,frac(cell.x));
        float3 carton=lerp(float3(.18,.041,.018),float3(.042,.18,.185),step(.45,product));
        carton+=tint*.35*step(.67,product);
        float3 stock=lerp(tint*.31,carton*(.51+.49*product),label);
        stock*=1-.81*step(.88,frac(cell.y));
        float lamp=(1-smoothstep(.014,.029,abs(inner.y-.81)))*step(.16,frac(inner.x*3+.23));
        inRoom=lerp(tint*(.48+.52*inner.y),stock,shelf*(1-smoothstep(36,78,dist)));
        if(kind==15)
        {
            // Counter, wooden stools, a menu rail and overhead lighting.
            float stoolX=abs(frac(inner.x*5)-.5);
            float stools=step(stoolX,.28)*step(.262,inner.y)*step(inner.y,.307);
            stools=max(stools,step(stoolX,.054)*step(inner.y,.274));
            float counter=step(inner.y,.428);
            float menu=step(.582,inner.y)*step(inner.y,.743)*step(.084,frac(inner.x*8));
            float lines=step(.5,frac(inner.y*36))*step(.24,frac(inner.x*8))*step(frac(inner.x*8),.86);
            float3 oak=tint*(.29+.18*noise(inner*float2(32,2)));
            inRoom=lerp(tint*(.38+.38*inner.y),oak,counter);
            inRoom=lerp(inRoom,float3(.061,.021,.016),max(stools,menu));
            inRoom+=tint*(menu*lines*.53+step(.405,inner.y)*counter*.92);
            inRoom*=1-.38*marketSeam(inner.x*12,.037);
        }
        inRoom*=1-.68*sides;
        inRoom+=tint*lamp*1.6+float3(.026,.057,.082);
        inRoom*=lerp(.24,1,smoothstep(.26,.32,inner.y));
    }
    else
    {
        // Side returns, a blind pulled partway down and furniture silhouettes.
        float curtain=smoothstep(.2,.28,shade)*step(inner.x,.27*shade);
        float blind=step(1-.61*shade,uv.y)*step(.33,which);
        float furniture=step(inner.y,.16+.22*hash(float2(floor(inner.x*6),id)));
        inRoom*=1-.43*sides-.26*ceiling;
        inRoom*=1-.74*furniture;
        inRoom*=1-curtain*(.51+.18*cos(uv.x*81));
        inRoom*=1-blind*(.41+.31*marketSeam(uv.y*26,.21));
        inRoom+=tint*light*.62*(1-smoothstep(.012,.046,abs(inner.y-.79)))*step(.15,inner.x)*step(inner.x,.66);
    }
    // Vertical reflections break into alternate warm and cool street lights.
    float angle=dot(reflected,float3(3.7,0,5.1));
    float3 glow=lerp(float3(.62,.085,.027),float3(.044,.38,.51),smoothstep(-.55,.31,sin(angle)));
    float skyline=noise(float2(angle*2.34,reflected.y*.41));
    float glint=smoothstep(.64,.88,skyline)*(1-smoothstep(.08,.75,abs(reflected.y)));
    float3 reflection=glow*(.035+.49*glint)+float3(.045,.072,.13)*saturate(.41+reflected.y);
    float3 pane=inRoom*(.41+.59*facing)+reflection*(1.31-facing*.79);
    float2 border=margin/float2(.026,.045);
    float frame=1-smoothstep(.73,1.15,min(border.x,border.y));
    if(!shop)
    {
        float bars=max(marketSeam(uv.x*3,.026),marketSeam(uv.y-.72,.019));
        frame=max(frame,bars);
    }
    return lerp(pane,float3(.014,.022,.033)+reflection*.18,frame);
}

// Street prints, product rows and projecting neon badges. These use the
// existing window ID for variation and need no textures or extra materials.
float3 marketPrint(float2 uv,float id,float3 tint,int kind)
{
    float2 q=uv-.5;
    float paper=1-.086*noise(uv*62);
    float3 ivory=float3(1,.83,.57);
    float3 ink=float3(.013,.023,.048);
    float3 c=ink;
    if(kind==16)
    {
        // A screen-printed harbour skyline, banded sun and footer.
        float sun=1-smoothstep(.207,.216,length((uv-float2(.52,.65))*float2(.76,1)));
        float tower=hash(float2(floor(uv.x*11),id));
        float harbour=step(uv.y,.29+.25*tower);
        float slit=marketSeam(uv.y*15,.092);
        c=lerp(tint*.17,ivory*.44,saturate(1-uv.y));
        c=lerp(c,tint*1.1,sun*(1-slit));
        c=lerp(c,ink,harbour);
        c+=ivory*.36*step(.92,frac(uv.y*14))*step(.81,frac(uv.x*44))*harbour;
        // Alternate the harbour print with a bold record sleeve and a
        // two-colour relief of mountain peaks. Seeded per sheet, never timed.
        float variant=frac(id*.376);
        float2 centred=float2(q.x*.76,q.y-.053);
        float r=length(centred);
        if(variant<.33)
        {
            c=lerp(ink,tint*.7,saturate(.12+uv.y));
            c=lerp(c,ink+marketSeam(r*21,.092)*.14,step(r,.297));
            c=lerp(c,ivory*.92,step(r,.116));
            c=lerp(c,tint*.67,step(r,.094));
            c=lerp(c,ink,step(r,.023));
        }
        else if(variant<.67)
        {
            c=lerp(tint*.78,ivory,sun);
            float ridge=abs(uv.x-.33)*.84+uv.y;
            c=lerp(c,ivory*.83,step(ridge,.74));
            c=lerp(c,ink,step(ridge,.62));
            c=lerp(c,tint*.27,step(abs(uv.x-.72)*.76+uv.y,.53));
        }
        c=lerp(c,ivory*.72,step(uv.y,.147));
        c*=1-.84*step(abs(q.x),.33)*step(abs(uv.y-.075),.029)*step(.51,frac(uv.x*14));
        c=lerp(c,ink,step(.461,max(abs(q.x),abs(q.y))));
    }
    else if(kind==17)
    {
        float2 grid=uv*float2(6,3);
        float seed=hash(floor(grid)+float2(id,31));
        float2 local=frac(grid);
        float2 d=abs(local-.5);
        float can=step(d.x,.28)*step(d.y,.307);
        float3 wrap=lerp(float3(.84,.034,.018),float3(.063,.38,.59),step(.41,seed));
        wrap=lerp(wrap,float3(.93,.62,.15),step(.78,seed));
        wrap=lerp(wrap,ivory,step(abs(local.y-.58+.25*(local.x-.5)),.088));
        wrap*=.52+.68*saturate(1-abs(local.x-.39)*4);
        c=lerp(float3(.81,1.03,1.22),wrap,can);
        c=lerp(c,ink,step(local.y,.19));
        c+=float3(.092,.83,1.28)*step(abs(local.y-.087),.033)*step(d.x,.21);
    }
    else if(kind==18)
    {
        float aa=clamp(fwidth(q.x)+fwidth(q.y),.009,.11);
        float r=length(q);
        float tube=abs(r-.427);
        float accent=1;
        if(id<.5)
        {
            // Record, centre label and pickup.
            tube=min(tube,abs(r-.288));
            accent=min(abs(r-.123),abs(r-.041));
            tube=min(tube,max(abs(q.x-.216+.41*q.y),abs(q.y-.065)-.145));
        }
        else if(id<1.5)
        {
            // Bowl with three rising curls of steam.
            float bowl=max(abs(length(float2(q.x,q.y*1.24))-.28),q.y+.022);
            float lip=max(abs(q.y+.016),abs(q.x)-.294);
            tube=min(tube,min(bowl,lip));
            float steam=abs(frac((q.x+.021*sin(33*q.y))*8+.5)-.5)*.125;
            accent=max(steam,max(abs(q.x)-.16,abs(q.y-.151)-.084));
        }
        else if(id<2.5)
        {
            // Two mountain ridges and a rising moon.
            float hill=max(abs(q.y+.11+(abs(q.x+.088)-.19)*1.35),abs(q.x+.088)-.20);
            tube=min(tube,min(hill,max(abs(q.y+.11+(abs(q.x-.116)-.136)*1.27),abs(q.x-.116)-.154)));
            accent=abs(length(q-float2(.136,.153))-.073);
        }
        else if(id<3.5)
        {
            // Station carriage, headlights and short rails.
            float2 side=abs(q-float2(0,.04))-float2(.206,.194);
            tube=min(tube,abs(length(max(side,0))+min(max(side.x,side.y),0)-.032));
            tube=min(tube,max(abs(q.y-.006),abs(q.x)-.235));
            tube=min(tube,max(abs(abs(q.x)-.054+.42*q.y),abs(q.y+.246)-.065));
            accent=abs(length(float2(abs(q.x)-.126,q.y+.087))-.031);
        }
        else
        {
            // A five-petal flower and a small enamel centre.
            float2 u=q;
            for(int j=0;j<5;j++)
            {
                tube=min(tube,abs(length(u-float2(0,.194))-.099));
                u=float2(.309*u.x-.951*u.y,.951*u.x+.309*u.y);
            }
            accent=abs(r-.057);
        }
        float2 bands=abs(float2(tube,accent));
        float2 core=1-smoothstep(.008,.022+aa*.58,bands);
        float2 halo=exp2(-bands*23);
        c+=tint*(1.9*core.x+.37*halo.x)+ivory*(1.57*core.y+.39*halo.y);
        c+=tint*halo.x*halo.x*.21;
    }
    else
    {
        // Menu on a chalk panel with a line of prices down the right.
        float k=floor(uv.y*10);
        float end=.43+.21*hash(float2(k,id));
        float lines=step(.58,frac(uv.y*10))*step(.11,uv.x)*step(uv.x,end);
        float price=step(.47,frac(uv.y*10))*step(.72,uv.x)*step(uv.x,.88);
        float mark=step(.21,frac(uv.x*24));
        c+=ivory*(lines*.68+price*.72)*mark*step(.14,uv.y)*step(uv.y,.76);
        c+=tint*step(abs(q.x),.36)*step(abs(q.y-.36),.046);
        c+=tint*.66*step(.425,max(abs(q.x),abs(q.y)));
    }
    return c*paper;
}

float3 marketMaterial(float3 p,float3 n,float3 v,float2 uv,float4 data,float dist)
{
    float id=floor(uv.x*.5+.125);
    uv.x-=2*id;
    int kind=(int)floor(data.a*255+.5);
    float3 tint=data.rgb*data.rgb;
    float detail=_MidnightDetail;
    float side=dot(n,float3(.39,.83,-.41));
    float3 lit=float3(.153,.199,.31)+float3(.129,.125,.144)*side;
    float2 plane=abs(n.y)>.68?p.xz:float2(dot(p.xz,float2(-n.z,n.x)),p.y);
    float worn=noise(plane*.82);
    float nearDetail=1-smoothstep(22,81,dist);
    float3 warm=float3(.97,.43,.17);
    float3 spill=lerp(warm,float3(.09,.54,.69),smoothstep(.38,.67,noise(p.xz*.066)));
    float halo=1-smoothstep(0,6,abs(p.y-4));
    lit+=spill*halo*(.29+.34*worn);
    float3 c=tint*lit*(.69+.4*worn);
    float storey=frac((p.y-4.85)/3.1);
    c*=1-.28*step(5,p.y)*smoothstep(.77,1,storey);
    c+=tint*pow(saturate(1-abs(p.y-4.15)*.62),3)*float3(.31,.19,.09);
    if(kind>=16) c=marketPrint(uv,id,tint,kind);
    else if(kind==7 || kind==8 || kind==15) c=marketGlass(n,v,uv,id,tint,dist,kind);
    else if(kind==9) c=tint*(1.15+.85*detail)+.015;
    else if(kind==11)
    {
        float ribs=marketSeam(p.y*12,.077);
        c=tint*(.84+detail*.48+.68*saturate(dot(n,v)))*(1-.25*ribs)+.016;
    }
    else if(kind==12)
    {
        // Slender rails thin out as they become subpixel.
        float bars=marketSeam(uv.x*14,.091);
        clip(max(bars,step(.87,uv.y))-.41);
        c+=float3(.026,.034,.051);
    }
    else if(kind==14)
    {
        float seam=max(marketSeam(p.x*1.65,.015),marketSeam(p.z*1.65,.015));
        float3 base=float3(.035,.044,.064)*(.65+noise(p.xz*4)*.66);
        if(id>0)
        {
            float radius=length(float2((uv.y-.5)*1.95,1-uv.x));
            base+=tint*(.14+.23*worn)*(1-smoothstep(.04,1.01,radius));
        }
        c=base*(1-seam*.63);
    }
    else if(kind==2 || kind==3)
    {
        float2 block=plane*(kind==2?float2(3.8,10.6):float2(5,5));
        if(kind==2) block.x+=floor(block.y)*.5;
        float mortar=max(marketSeam(block.x,.028),marketSeam(block.y,.052));
        c*=1+nearDetail*(hash(floor(block))-.5)*.34;
        c=lerp(c,float3(.027,.031,.043),mortar*.77);
        if(kind==3) c+=.034*spill*worn*worn;
    }
    if(kind==4)
    {
        float3 r=reflect(-v,n);
        float shine=pow(saturate(1-abs(r.y-.18)),13);
        c+=float3(.036,.063,.101)*(.31+.69*saturate(r.y));
        c+=spill*(.036+.22*shine)*(.25+.75*worn);
    }
    if(kind==5)
    {
        float grain=noise(plane*float2(29,1.8)+worn*.72);
        c*=.76+.46*grain-.42*marketSeam(plane.x*5,.032);
    }
    if(kind==6)
    {
        float slat=marketSeam(p.y*9,.109);
        c=c*(.91-.61*slat)+.054*spill*(1-slat);
    }
    if(kind==10)
    {
        float2 disk=(uv-float2(.31,.5))*float2(1.72,1);
        float fan=1-smoothstep(.38,.4,length(disk));
        c*=1-.83*fan-.14*marketSeam(uv.y*14,.23);
        c+=.061*marketSeam(length(disk)*19,.086)*fan;
    }
    if(kind==13)
        c*=.76+.33*cos(uv.x*31.416)*nearDetail+.32*marketSeam(uv.y,.061);
    if(detail>.5 && (kind<7 || kind==13)) c*=1+nearDetail*(noise(plane*32)-.5)*.25;
    return c;
}
