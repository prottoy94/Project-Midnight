Shader "Midnight/HarbourNight"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Kind ("Surface", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Kind;
            CBUFFER_END
            float4 _MidnightFootprint;
            float4 _MidnightDirection;
            float4 _MidnightLight;
            float4 _PaceA, _PaceB, _PaceC;
            float _MidnightDetail;
            float _MidnightStill;
            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 road : TEXCOORD2;
                float4 finish : TEXCOORD3;
            };
            Varyings Vert(float3 pos : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0, float4 colour : COLOR)
            {
                Varyings o;
                o.world = TransformObjectToWorld(pos);
                o.clipPos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.road=uv;
                o.finish=colour;
                if(_Kind==9)
                    o.clipPos.z=UNITY_RAW_FAR_CLIP_VALUE*o.clipPos.w;
                return o;
            }
            float hash(float2 p)
            {
                float3 v=frac(p.xyx * float3(.1031,.1030,.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float noise(float2 p)
            {
                float2 a=floor(p), b=frac(p);
                b=b*b*(3-2*b);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),
                    lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
            }
            float3 sky(float3 view)
            {
                float2 plane=view.xz/(.17+abs(view.y));
                float clouds=noise(plane*1.35)+.46*noise(plane*3.7)+.16*noise(plane*8);
                float3 horizon=lerp(float3(.069,.039,.15),float3(.22,.065,.14),saturate(view.z*-.5+.38));
                float3 base=lerp(horizon,float3(.003,.009,.045),smoothstep(.01,.34,view.y));
                base+=float3(.046,.047,.105)*smoothstep(.6,1.37,clouds)*(1-smoothstep(.13,.6,view.y));
                float moon=distance(view,normalize(float3(.34,.29,1)));
                base+=float3(.89,1,1.3)*(1-smoothstep(.031,.033,moon)) + float3(.20,.31,.55)*exp(-14*moon);
                base+=step(.998,hash(floor(plane*182)))*.24*saturate(view.y*3);
                // Continuous mountain silhouettes in world direction, including the western seam.
                float2 dir=view.xz/max(.01,length(view.xz));
                float ridge=.035+noise(dir*7)*.091+noise(dir*28)*.025+.023*dir.y;
                base=lerp(base,float3(.051,.052,.145),1-smoothstep(ridge-.003,ridge,view.y));
                float hill=.016+noise(dir*14)*.057+noise(dir*48)*.013;
                return lerp(base,float3(.021,.033,.086),1-smoothstep(hill-.002,hill,view.y));
            }
            float3 facade(float3 p,float3 n,float3 v,float3 base,float dist,bool office)
            {
                if(abs(n.y)>.75) return base*.83;
                float across=dot(p.xz,float2(n.z,-n.x));
                float2 tile=float2(across/(office?2.4:3.2),p.y/3.35);
                float2 id=floor(tile);
                float2 uv=frac(tile);
                float2 edge=abs(uv-.5);
                float pane=hash(id+floor(p.xz*.003));
                float unit=hash(float2(floor(id.x*.25),id.y));
                float band=step(.78,unit);
                float night=saturate(.5+.45*n.x-.26*n.z);
                float3 concrete=base*(.27+.24*night+.21*step(.52,hash(floor(tile*.17))));
                float glow=smoothstep(.60,.91,pane+.17*band);
                float2 margins=office?float2(.478,.391):float2(.38,.288);
                float2 aa=max(fwidth(tile)*.6,.006);
                float2 mask=1-smoothstep(margins-aa,margins+aa,edge);
                float3 emitted=lerp(float3(.17,.44,.84),float3(1,.52,.17),step(office?.86:.48,unit));
                float3 reflection=float3(.018,.058,.126)*(.51+night*.7+pane*.38);
                float3 glass=reflection+emitted*(.008+.53*glow)*(.67+.56*uv.y);
                if(office)
                {
                    glass+=float3(.06,.16,.33)*smoothstep(.06,.76,1-abs(dot(v,n)));
                    glass+=float3(.1,.32,.47)*pow(abs(sin(across*.16+p.y*.018)),12)*.42;
                }
                if(_MidnightDetail>.5 && dist<260)
                {
                    float mullion=smoothstep(.009,.028,abs(uv.x-.5));
                    float blinds=step(.72,pane)*step(.56,uv.y)*step(.5,frac(uv.y*17));
                    float furniture=step(uv.y,.25+hash(float2(floor(uv.x*6),pane))*.19)*step(.6,unit);
                    glass*=(.34+.66*mullion)*(1-.48*blinds-.63*furniture);
                }
                concrete*=.43+.57*step(.075,uv.y);
                float floorTrim=office?step(.94,uv.y)*step(.65,band)*.22:0;
                return lerp(concrete,glass,mask.x*mask.y)+floorTrim*float3(.14,.69,.86);
            }
            float3 frontage(float3 p,float3 n,float3 v,float3 tint)
            {
                float along=dot(p.xz,float2(n.z,-n.x));
                float2 q=float2(along*.51,p.y*.29);
                float2 uv=frac(q);
                float tintId=hash(floor(q));
                float bright=step(.12,tintId);
                float pane=step(.048,uv.x)*step(.07,uv.y);
                float interior=step(.57,uv.y)*.36+step(.25,uv.y)*.25+.28;
                float stock=step(.45,hash(floor(float2(along*4,p.y*2.1))))*step(uv.y,.58);
                float blinds=step(.78,tintId)*step(.52,frac(p.y*7));
                float3 shop=(tint+.032)*(.16+bright*interior)*(1-.4*stock-.42*blinds);
                shop+=float3(.76,.72,.43)*step(.933,uv.y)*bright;
                shop+=float3(.023,.07,.13)*pow(1-saturate(dot(v,n)),2);
                return lerp(float3(.009,.016,.035),shop,pane);
            }
            float3 landscape(float3 p,float3 n,float dist)
            {
                float3 colour=0;
                if(p.y< -6.19)
                {
                    float w=noise(p.xz*float2(.07,.63)+_Time.y*.28*(1-_MidnightStill));
                    float stripe=pow(abs(sin(p.x*.049+p.z*.014+w*.9)),17);
                    float3 glow=lerp(float3(.014,.14,.31),float3(.48,.12,.085),step(0,sin(.017*p.x)));
                    float ripples=.27+.73*w;
                    colour=float3(.008,.026,.064)+glow*stripe*ripples*(1-smoothstep(80,630,dist));
                }
                else
                {
                    float grove=noise(p.xz*.041);
                    float3 rock=lerp(float3(.012,.021,.054),float3(.052,.072,.142),saturate(.46+.35*n.x+.3*n.z));
                    float3 top=lerp(float3(.009,.044,.071),float3(.018,.101,.115),grove);
                    float flats=smoothstep(.55,.88,n.y);
                    colour=lerp(rock,top,flats)*(.71+.52*grove)*(.67+.33*smoothstep(0,160,p.y));
                }
                return colour;
            }
            float shadow(float3 p,float4 pos)
            {
                float3 rel=p-pos.xyz;
                if(abs(rel.y)>1.4 || dot(rel.xz,rel.xz)>9) return 0;
                float2 f=float2(sin(pos.w),cos(pos.w));
                float2 q=abs(float2(dot(rel.xz,f),dot(rel.xz,float2(f.y,-f.x))));
                return .78*(1-smoothstep(.86,1.29,max(q.x*.46,q.y)));
            }
            // At the market, use world coordinates for resurfacing cuts and
            // aggregate so they continue uninterrupted over the five seams.
            float marking(float delta,float halfSize,float footprint)
            {
                float w=max(.002,footprint*.53);
                return (1-smoothstep(halfSize-w,halfSize+w,abs(delta)))*saturate(halfSize*1.85/w);
            }
            float3 marketAsphalt(float3 p,float2 uv,float dist,float3 asphalt,float grain)
            {
                float2 q=p.xz;
                float2 cell=q/float2(3.85,5.46);
                float patch=hash(floor(cell));
                float2 cut=abs(frac(cell)-.5);
                float seal=smoothstep(.489,.499,max(cut.x,cut.y))*step(.76,patch);
                float grit=noise(q*2.7);
                float stain=noise(q*.29);
                float3 c=asphalt*(.55+.46*stain+.54*grain+.27*grit-.27*step(.82,patch)-.57*seal);
                float x=abs(uv.x);
                float z=uv.y;
                float wheel=abs(frac((x-.12)/3.6)-.5);
                float track=1-smoothstep(.045,.129,abs(wheel-.224));
                float r=length(uv);
                float crossFade=_Kind==21?smoothstep(28,75,r):1;
                float rough=_MidnightDetail>.5?noise(q*float2(6.8,9.3)):grit;
                float wet=smoothstep(.18,.83,stain+rough*.23);
                float fade=1-smoothstep(45,130,dist);
                if(_Kind==20)
                {
                    c*=1-.21*track*fade;
                    c*=1-.34*smoothstep(7,9,x);
                    // Alternating pools of warm light and reflected shop signs.
                    float distanceToLamp=abs(frac(z/30+sign(uv.x)*.25)-.5)*30;
                    float lamp=exp2(-.026*distanceToLamp*distanceToLamp-.083*(x-6)*(x-6));
                    float glitter=noise(float2(uv.x*3.6,z*.34));
                    float blink=.42+.58*noise(float2(floor(z*.068),sign(uv.x)));
                    float3 tint=lerp(float3(.96,.126,.067),float3(.06,.46,.66),step(.58,blink));
                    c+=float3(.123,.087,.048)*lamp*(.57+.72*rough+grain*.3);
                    c+=tint*wet*blink*(.04+.35*pow(glitter,4))*smoothstep(2,7,x);
                }
                else
                {
                    float scuff=pow(.5+.5*sin(r*2.9+stain*3),6);
                    c*=1-.18*scuff;
                    c+=float3(.018,.016,.026)*crossFade;
                    c+=float3(.042,.027,.015)*smoothstep(.55,.88,stain)*rough;
                    // Filter diagonal paint in surface space. Thin geometry
                    // vanished at the low camera angle approaching the box.
                    float outside=max(abs(uv.x),abs(uv.y))-9.2;
                    float border=marking(outside,.175,fwidth(outside));
                    float2 diagonal=float2(uv.x+uv.y,uv.y-uv.x)/3.68;
                    float2 h=frac(diagonal+.5)-.5;
                    float2 aa=fwidth(diagonal);
                    float hatch=max(marking(h.x,.041,aa.x),marking(h.y,.041,aa.y));
                    float paintMask=max(border,hatch*step(outside,0));
                    c=lerp(c,float3(.76,.38,.053),paintMask*(.65+.24*rough+.18*grain));
                }
                if(_MidnightDetail>.5 && dist<85)
                {
                    // Broken tar cracks, with a second edge at larger repairs.
                    float2 t=q+float2(noise(q*1.6),noise(q*5.7))*.18;
                    float split=abs(frac(t.x*.17+noise(t*.47)*.3)-.5);
                    float crack=(1-smoothstep(.001,.006,split))*smoothstep(.53,.77,grit);
                    c*=1-.72*crack*(1-smoothstep(16,48,dist));
                }
                return c+float3(.009,.017,.029)*(.41+wet);
            }
            float3 street(float3 p,float3 v,float2 road,float3 asphalt,float dist)
            {
                float x=road.x,z=road.y;
                bool tunnel=_Kind==15;
                float dry=noise(p.xz*float2(.73,.36));
                float grain=hash(floor(p.xz*26))-.5;
                float ripple=_MidnightDetail>.5 ? noise(float2(x*17,z*4)+p.xz*3.2)-.5 : 0;
                float3 base=asphalt*(.31+.29*dry+.16*grain);
                float3 cold=_Kind==11?float3(1,.092,.135):float3(.036,.64,1);
                float3 warm=(_Kind==10 || _Kind==11 || tunnel)?float3(1,.39,.068):float3(.68,.04,.49);
                float tile=(z+2*ripple+.5*grain+sign(x)*6*dry)/37;
                tile=lerp(tile,z/85,_MidnightStill);
                float sheen=saturate(1-abs(abs(x)-8.5+1.1*ripple)*.12);
                float fade=saturate((1-v.y)*.92);
                float shine=pow(abs(sin(3.14159*tile)),6);
                float3 signColor=lerp(cold,warm,smoothstep(-.33,.33,sin(tile*3.14159+x*.13)));
                float streak=pow(max(0,1-abs(frac(x*.21+.45*ripple+.06*grain)-.5)*2),3);
                base+=signColor*sheen*sheen*(.045+.21*shine+.115*streak)*(.61+.68*dry+grain*.37);
                if(_Kind>=20) base=marketAsphalt(p,road,dist,asphalt,grain);
                else if(_Kind!=5)
                {
                    float lane=abs(abs(x)-6.5);
                    float longitudinal=1-smoothstep(.033,.087,lane+fwidth(x)*.17);
                    float dash=step(.54,frac(z/12));
                    float paint=longitudinal*dash*(1-smoothstep(60,145,dist));
                    base=lerp(base,float3(.34,.40,.52),paint*.62);
                    float pools=pow(max(0,cos(z*.17453)),6)*smoothstep(4,12,abs(x));
                    base+=pools*float3(.092,.113,.135);
                    float drizzle=noise(float2(z*1.8,x*.36));
                    float terrace=pow(abs(sin(z*.078+drizzle*.46+sign(x)*.63+x*.042)),10);
                    base+=signColor*terrace*sheen*drizzle*(.35+.45*grain);
                    base*=.61+.55*smoothstep(.23,.91,dry);
                }
                base+=float3(.058,.082,.142)*pow(fade,5)*(_Kind>=20?.29:1);
                if(tunnel) base+=float3(.2,.12,.034)*pow(abs(cos(z*.087)),8)*.42;
                if(_Kind==5)
                {
                    float radius=length(road);
                    float angle=atan2(road.y,road.x+.0001);
                    float scuff=pow(.5+.5*cos(radius*3.8+dry*4),5);
                    float d=min(abs(radius-47),abs(radius-67));
                    float dash=step(.46,frac(angle*9.5493));
                    float paintMask=(1-smoothstep(.095,.19,d+fwidth(radius)*.15))*dash;
                    base*=.72+.27*grain+.23*dry-.19*scuff;
                    base+=float3(.009,.024,.041)*smoothstep(22,92,radius);
                    base+=float3(.38,.42,.5)*paintMask;
                    base+=float3(.026,.059,.075)*smoothstep(71,98,radius)*pow(abs(cos(angle*12)),6);
                }
                if(_MidnightFootprint.w>0)
                {
                    float3 delta=p-_MidnightFootprint.xyz;
                    float3 f=_MidnightDirection.xyz;
                    float along=dot(delta,f), across=dot(delta.xz,float2(f.z,-f.x));
                    float2 q=abs(float2(across,along));
                    float depth=abs(delta.y-f.y*along);
                    float contact=1-smoothstep(.5,1.18,depth);
                    float2 edge=q-float2(_MidnightDirection.w,_MidnightFootprint.w-.35);
                    float d=length(max(edge,0))+min(0,max(edge.x,edge.y));
                    base*=1-.84*contact*(1-smoothstep(-.16,.52,d));
                    base+=_MidnightLight.rgb*contact*.66*exp2(-4.6*abs(d-.06));
                    float side=abs(q.x-.65);
                    float cone=saturate(1-side/(1.3+.19*q.y));
                    float headlights=smoothstep(1.8,5,along)*(1-smoothstep(8,38,along))*cone;
                    float taillights=(1-smoothstep(-3.3,-1.7,along))*smoothstep(-8,-2,along)*pow(cone,4);
                    base+=(float3(.11,.15,.185)*headlights+float3(.66,.008,.048)*taillights)*saturate(1.3-depth*.3)*(.69+dry*.5+grain*.18);
                }
                if(_MidnightDetail>.5 && dist<140)
                    base*=1-max(shadow(p,_PaceA),max(shadow(p,_PaceB),shadow(p,_PaceC)));
                return base;
            }
            #include "MarketMaterials.hlsl"

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p=i.world;
                float3 n=normalize(i.normal);
                float3 v=GetCameraPositionWS()-p;
                float dist=length(v);
                v/=max(.001,dist);
                float3 c=_BaseColor.rgb;
                float rim=1-saturate(dot(n,v));
                if(_Kind==9) return half4(sky(-v),1);
                if (_Kind==24) c=marketMaterial(p,n,v,i.road,i.finish,dist);
                if (_Kind==1 || _Kind==19) c=facade(p,n,v,c,dist,_Kind==19);
                if (_Kind==17) c=landscape(p,n,dist);
                if (_Kind==18)
                {
                    float2 edge=abs(frac(p.xz*float2(.91,1.34))-.5);
                    c*=.62+.29*noise(p.xz*2)-.31*step(.47,max(edge.x,edge.y));
                }
                if (_Kind==2) // clear coat
                {
                    float3 refl=reflect(-v,n);
                    float sky=saturate(refl.y*1.8+.4);
                    c*=.27+.64*saturate(n.y)+.13*n.x;
                    float glint=pow(abs(sin(refl.x*12+refl.z*4)),16)*smoothstep(-.36,.7,refl.y);
                    c+=float3(.32,.48,.69)*glint;
                    c+=float3(.06,.11,.20)*sky*(.28+rim*rim);
                    float stripe=1-smoothstep(.025,.08,abs(refl.y-.21));
                    c+=lerp(float3(.02,.30,.36),float3(.46,.02,.08),.5+.5*refl.x)*stripe;
                }
                if(_Kind==22)
                {
                    float wear=noise(p.xz*7.4)*.55+hash(floor(p.xz*34))*.45;
                    c*=lerp(.21+.72*wear,.57,smoothstep(6,62,dist));
                    float3 gap=p-_MidnightFootprint.xyz;
                    float reach=saturate(1-dot(gap,gap)*.014);
                    c+=_MidnightLight.rgb*.028*reach;
                }
                if(_Kind==23)
                {
                    float y=i.road.y;
                    float x=i.road.x;
                    float post=step(.931,frac(x*.5+.035));
                    float bars=step(.83,frac(x*4));
                    float bar=max(step(.947,y),1-step(.34,y));
                    float kerb=1-step(.18,y);
                    float solid=max(max(post,bars),bar);
                    clip(solid+step(90,dist)-.5);
                    float bevel=pow(.5+.5*cos((y-.99)*59),2);
                    c=lerp(float3(.033,.048,.078),c*1.12,bar*bevel);
                    c+=float3(.054,.071,.084)*post;
                    c=lerp(c,float3(.14,.16,.19)*(.57+noise(p.xz*7)*.61),kerb);
                    c+=step(.82,y)*step(y,.92)*post*float3(.64,.34,.062);
                }
                if (_Kind==5 || _Kind==20 || _Kind==21 || (_Kind>=10 && _Kind<=15)) c=street(p,v,i.road,c,dist);
                if (_Kind==6) c=c*(_MidnightDetail>.5?2.28:1.35)+.009;
                if (_Kind==7) c=frontage(p,n,v,c);
                if (_Kind==16)
                {
                    float bar=frac(p.y*1.2);
                    c*=.41+.16*step(.81,bar)+.22*step(.13,bar)+.32*smoothstep(1.2,3.2,p.y+15);
                    c+=float3(.13,.079,.04)*pow(abs(sin((p.x+p.z)*.063)),6);
                }
                if (_Kind==4) // blue safety glass
                {
                    float3 r=reflect(-v,n);
                    float band=1-smoothstep(.01,.075,abs(r.y-.31));
                    c=c*(.42+.76*saturate(r.y)) + float3(.07,.18,.32)*(rim*rim+.62*band);
                }
                float3 haze=lerp(float3(.023,.036,.088),float3(.113,.068,.183),saturate(-v.y*2));
                float fog=.54*smoothstep(35,475,dist)+.45*smoothstep(340,1440,dist);
                float fadeOut=smoothstep(_ProjectionParams.z*.66,_ProjectionParams.z*.96,dist);
                if(fadeOut>0) haze=lerp(haze,sky(-v),fadeOut);
                return half4(lerp(c,haze,max(fog,fadeOut)),1);
            }
            ENDHLSL
        }
    }
}
