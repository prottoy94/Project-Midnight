Shader "Midnight/HarbourNight"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Kind ("Surface", Float) = 0
        // Traffic only: a second colour with a random number, then wheel turn, steering, brake and indicators.
        _Second ("Second colour", Vector) = (0,0,0,0)
        _State ("State", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "CityNoise.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _Second;
            float4 _State;
            float _Kind;
        CBUFFER_END
        // Car paint has a build of its own (TrainingGround.Tint asks for it). Inside the big one its
        // finishes and liveries cost every wall and road 5% more, though no wall ever used them.
        #if defined(_CAR_PAINT)
        #define _Kind 2
        #endif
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
            [branch] if(_Kind==28 && uv.x>-50)
            {
                // A wheel turns around its hub. The front pair also steers.
                float2 turn;
                sincos(_State.x,turn.x,turn.y);
                float3 arm=float3(pos.x,pos.y-uv.y,pos.z-uv.x);
                arm.yz=float2(arm.y*turn.y-arm.z*turn.x,arm.y*turn.x+arm.z*turn.y);
                normal.yz=float2(normal.y*turn.y-normal.z*turn.x,normal.y*turn.x+normal.z*turn.y);
                if(uv.x>0)
                {
                    sincos(_State.y,turn.x,turn.y);
                    float hub=colour.r*1.275*(pos.x<0?-1:1);
                    arm.xz=float2(hub+(arm.x-hub)*turn.y+arm.z*turn.x,arm.z*turn.y-(arm.x-hub)*turn.x);
                    normal.xz=float2(normal.x*turn.y+normal.z*turn.x,normal.z*turn.y-normal.x*turn.x);
                }
                pos=arm+float3(0,uv.y,uv.x);
            }
            o.world = TransformObjectToWorld(pos);
            o.clipPos = TransformWorldToHClip(o.world);
            o.normal = TransformObjectToWorldNormal(normal);
            o.road=uv;
            o.finish=colour;
            if(_Kind==24 && (int)floor(colour.a*255+.5)==56)
            {
                // A light wind. Each spray moves a few centimetres.
                float time=_Time.y*(1-_MidnightStill);
                float gust=.5+.5*sin(time*.37+o.world.x*.021);
                float3 at=o.world;
                o.world+=float3(sin(time*1.3+at.x*.7+at.y*.9),.5*sin(time*1.9+at.z*1.3),cos(time*1.1+at.z*.8+at.y))*(.012+.026*gust);
                o.clipPos=TransformWorldToHClip(o.world);
            }
            if(_Kind==9)
                o.clipPos.z=UNITY_RAW_FAR_CLIP_VALUE*o.clipPos.w;
            if(_Kind==26)
            {
                // City lights seen from the hills. Each one keeps a size of about
                // two pixels, however far away it is, and rises out of the streets
                // only for a camera well above it.
                float3 eye=GetCameraPositionWS();
                float dist=distance(eye,o.world);
                float seen=smoothstep(430,680,dist)*smoothstep(26,78,eye.y-o.world.y);
                // A light on a wall must not sink into its own building.
                float3 near=lerp(eye,o.world,1-min(.16,70/max(dist,1)));
                o.clipPos=TransformWorldToHClip(near);
                float size=lerp(2.5,1.35,saturate(dist/5200))*_ScreenParams.y/1080*step(.01,seen);
                o.clipPos.xy+=uv*size*2/_ScreenParams.xy*o.clipPos.w;
                if(dist>_ProjectionParams.z*.9) o.clipPos.z=UNITY_RAW_FAR_CLIP_VALUE*o.clipPos.w;
                o.finish.a*=seen;
            }
            return o;
        }
        float marketSeam(float u,float w)
        {
            float aa=max(.001,fwidth(u));
            float gap=abs(frac(u+.5)-.5);
            return (1-smoothstep(w-aa*.5,w+aa*.5,gap)) * saturate(1.35-aa);
        }
        // Railings are one flat panel each. Remove the gaps between their bars
        // in both the colour and depth images.
        void CutRails(Varyings i,float dist)
        {
            float2 gx=ddx(i.road),gy=ddy(i.road);
            float3 px0=ddx(i.world),py0=ddy(i.world);
            if(_Kind==23)
            {
                float x=i.road.x,y=i.road.y;
                float solid=max(max(step(.931,frac(x*.5+.035)),step(.83,frac(x*4))),max(step(.947,y),1-step(.34,y)));
                clip(solid+step(90,dist)-.5);
            }
            if(_Kind==30) clip(curtain(i.road)+i.finish.g*.86-.74);
            if(_Kind==24 && (int)floor(i.finish.a*255+.5)==12)
            {
                float u=i.road.x-2*floor(i.road.x*.5+.125);
                clip(max(marketSeam(u*14,.091),step(.87,i.road.y))-.41);
            }
            int code=(int)floor(i.finish.a*255+.5);
            if(_Kind==24 && (code==38 || code==46) && i.road.x>4)
            {
                // Tree crowns break up into leaves towards their outline.
                float3 round=crownNormal(i.road);
                float edge=dot(round,normalize(GetCameraPositionWS()-i.world));
                clip(edge*1.25+leafPattern(i.road,i.world,dist)-.86);
            }
            if(_Kind==24 && (code==55 || code==63)) clip(needles(i.road));
            if(_Kind==24 && code==56)
            {
                // A card seen from its edge would show as a streak, so it thins out.
                float3 flat0=normalize(cross(px0,py0)+1e-9);
                float turn=abs(dot(flat0,normalize(GetCameraPositionWS()-i.world)));
                clip(leafSpray(i.road,gx,gy).r-.5-.5*(1-smoothstep(.04,.24,turn)));
            }
        }
        ENDHLSL

        Pass
        {
            Name "Night"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_local_fragment _ _CAR_PAINT
            #include "NightLight.hlsl"
            #include "WetRoad.hlsl"
            #include "MarketMaterials.hlsl"
            #include "NorthWater.hlsl"
            #include "TowerMaterials.hlsl"
            #include "CityMaterials.hlsl"
            #include "CyberMaterials.hlsl"
            #include "CarMaterials.hlsl"

            void frontage(float3 p,float3 n,float3 tint,inout Material m)
            {
                float along=dot(p.xz,float2(n.z,-n.x));
                float2 q=float2(along*.51,p.y*.29);
                float2 uv=frac(q);
                float tintId=hash(floor(q));
                float bright=step(.22,tintId);
                float pane=step(.048,uv.x)*step(.07,uv.y);
                float interior=step(.57,uv.y)*.36+step(.25,uv.y)*.25+.28;
                float stock=step(.45,hash(floor(float2(along*4,p.y*2.1))))*step(uv.y,.58);
                float blinds=step(.78,tintId)*step(.52,frac(p.y*7));
                float3 shop=lerp(natural(tint,.6),float3(.62,.45,.27),.62);
                m.glow=pane*shop*(.05+bright*interior)*(1-.45*stock-.42*blinds)*1.1;
                m.glow+=pane*float3(1.05,.86,.58)*step(.945,uv.y)*bright;
                m.albedo=lerp(.05,.02,pane);
                m.rough=lerp(.5,.10,pane);
                m.mirror=pane*.8;
            }
            // Side streets on the level ground between the towers. They wander, so
            // no two crossings are alike, and a lamp stands every so often.
            void sideStreets(float3 p,float3 n,float dist,inout Material m)
            {
                float flat0=smoothstep(.975,.995,n.y)*smoothstep(-3.4,-2.6,p.y)*(1-smoothstep(5,9,p.y));
                if(flat0<.01) return;
                float2 wander=float2(noise(p.xz*.0061),noise(p.zx*.0053+17))*74+float2(noise(p.xz*.021+5),noise(p.zx*.019+9))*13;
                float2 q=float2(p.x*.924-p.z*.383,p.x*.383+p.z*.924)+wander;
                const float2 size=float2(58,83);
                float2 id=floor(q/size), f=(q/size-id-.5)*size;
                // Distance to the middle of the nearest street in both directions.
                float2 off=size*.5-abs(f);
                float road=1-smoothstep(3.2,3.9+dist*.004,min(off.x,off.y));
                // Lamps along both kinds of street, some of them out.
                float2 step0=float2(27,23);
                float2 k=floor(q/step0), g=(q/step0-k-.5)*step0;
                float2 lane=floor(q/size+.5);
                float la=exp(-(off.x*off.x*.030+g.y*g.y*.022))*step(.24,hash(float2(lane.x*3.1,k.y)));
                float lb=exp(-(off.y*off.y*.030+g.x*g.x*.022))*step(.24,hash(float2(k.x,lane.y*5.3+7)));
                float yard=smoothstep(.45,.75,noise(p.xz*.037+31));
                float3 tone=lerp(float3(1,.66,.36),float3(1,.86,.68),hash(lane));
                m.albedo=lerp(m.albedo,.050+.030*noise(p.xz*.9),flat0*max(road,yard*.7));
                m.glow+=tone*flat0*(.105*max(la,lb)*(.55+.45*road)+.0045*road+.0030*yard);
            }

            void landscape(float3 p,float3 n,float3 v,float dist,inout Material m)
            {
                if(p.y< -6.19)
                {
                    // Open water. Quayside lights break into long moving streaks.
                    float time=_Time.y*(1-_MidnightStill);
                    float w=noise(p.xz*float2(.07,.63)+time*.28);
                    float stripe=pow(abs(sin(p.x*.049+p.z*.014+w*.9)),23);
                    float3 lamp=lerp(float3(.95,.62,.33),float3(.70,.80,.95),step(.35,sin(.017*p.x)));
                    // The Cyberpunk District paints the sea around it.
                    float neon=1-smoothstep(1300,2350,distance(p.xz,float2(-2560,-2130)));
                    lamp=lerp(lamp,lerp(NeonRose,NeonCyan,step(-.1,sin(.0137*p.x+.004*p.z)))*1.15,neon);
                    m.albedo=lerp(float3(.004,.006,.008),float3(.012,.088,.115)*(.65+.6*w),daylight());
                    m.glow=lamp*stripe*(.10+.30*w)*(1-smoothstep(120,700,dist));
                    m.rough=.18;
                    m.mirror=1;
                    return;
                }
                float grove=noise(p.xz*.041);
                float detail=noise(p.xz*.63)*.6+noise(p.xz*2.9)*.4;
                // Blades and tufts where the ground is close enough to see them.
                float close=1-smoothstep(14,70,dist);
                float blades=noise(p.xz*float2(13,17))*.45+noise(p.zx*float2(31,37)+5)*.55;
                detail*=lerp(1,.38+1.24*blades,close);
                float3 rock=float3(.115,.106,.094)*(.6+.8*detail);
                float3 grass=lerp(float3(.040,.054,.028),float3(.070,.082,.041),grove)*(.55+.9*detail);
                [branch] if(daylight()>0)
                {
                    // Heather, patches of dry turf and seams of exposed stone.
                    float soil=noise(p.xz*.012+p.y*.023);
                    float fleck=noise(p.xz*.17+grove*.72);
                    float moss=smoothstep(.31,.76,.60*soil+.25*grove+.15*fleck);
                    float3 turf=lerp(float3(.043,.097,.037),float3(.20,.174,.063),moss);
                    grass=lerp(grass,turf*(.42+.76*detail+.39*fleck),daylight());
                    float strata=noise(float2(dot(p.xz,float2(.071,.09)),p.y*.85+soil*5));
                    rock*=1+daylight()*(strata-.41)*.90;
                }
                m.albedo=lerp(rock,grass,smoothstep(.55,.88,n.y));
                m.rough=.95;
                // Moonlight on the open slopes, so the hills keep their shape at night.
                float open=smoothstep(34,90,p.y)*saturate(.35+dot(n,normalize(float3(.34,.6,1)))*.8);
                m.glow=m.albedo*float3(.16,.21,.29)*open*(.6+.7*noise(p.xz*.017+3));
                sideStreets(p,n,dist,m);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p=i.world;
                float3 n=normalize(i.normal);
                float3 v=GetCameraPositionWS()-p;
                float dist=length(v);
                v/=max(.001,dist);
                if(_Kind==9) return half4(sky(-v,1,true)+shafts(-v,dist,i.clipPos.xy),1);
                if(_Kind==26)
                {
                    float spot=saturate(1-dot(i.road,i.road));
                    spot*=spot;
                    float power=spot*i.finish.a*lerp(1,.42,saturate(dist/5200))*streetPower();
                    // Thicker air than on a clear night hides the lights of the far city.
                    power*=min(1.25,exp(pow(dist/760,1.35)-pow(dist/_MidnightAir.x,1.35)));
                    clip(power-.012);
                    float3 behind=lerp(haze(-v),sky(-v),smoothstep(_ProjectionParams.z*.66,_ProjectionParams.z*.96,dist));
                    return half4(behind+i.finish.rgb*i.finish.rgb*power*2.6,1);
                }
                CutRails(i,dist);
                [branch] if((_Kind==2 || _Kind==25 || _Kind==28) && _MidnightRain.z>.01) n=beaded(p,n,dist);

                float3 c;
                bool road=_Kind==5 || _Kind==20 || _Kind==21 || (_Kind>=10 && _Kind<=15);
                bool car=_Kind==2 || _Kind==25 || _Kind==28;
                [branch] if(road) c=wetRoad(p,n,v,i.road,dist,i.clipPos);
                else if(_Kind==29) c=openWater(p,v,i.road,i.finish,dist,i.clipPos);
                else
                {
                    float3 base=_BaseColor.rgb;
                    Material m;
                    m.albedo=weathered(base)*1.25+.014;
                    m.glow=0;
                    m.rough=.55;
                    m.f0=.04;
                    m.mirror=0;
                    float retro=0;
                    // Tinted chrome colours what it reflects.
                    float3 dye=1;
                    #if defined(_CAR_PAINT)
                    carPaint(p,n,v,base,dist,m,dye);
                    #else
                    [branch] if(_Kind==24)
                    {
                        [branch] if(i.finish.a*255>31.5) cityMaterial(p,n,v,i.road,i.finish,dist,m);
                        else marketMaterial(p,n,v,i.road,i.finish,dist,m);
                    }
                    else if(_Kind==27) towerWall(p,n,v,i.road,i.finish,dist,m);
                    else if(_Kind==32) neonCity(p,n,v,i.road,i.finish,dist,m);
                    else if(_Kind==17) landscape(p,n,v,dist,m);
                    else if(_Kind==30) fallingWater(p,i.road,i.finish,m);
                    else if(_Kind==7) frontage(p,n,base,m);
                    else if(_Kind==18)
                    {
                        // Paving slabs, darker where feet and rain collect.
                        float2 grid=p.xz*float2(.91,1.34);
                        float2 edge=abs(frac(grid)-.5);
                        float fine=1-smoothstep(18,60,dist);
                        m.albedo=natural(base,.35)*1.5+.035;
                        m.albedo*=.72+.30*noise(p.xz*.7)+.22*(hash(floor(grid))-.5)*fine;
                        m.albedo*=1-.55*smoothstep(.470,.488,max(edge.x,edge.y))*fine;
                        m.albedo*=lerp(1,.68,_MidnightWet);
                        m.rough=lerp(.8,.38,_MidnightWet);
                        m.mirror=.35*_MidnightWet;
                    }
                    else if(_Kind==16)
                    {
                        // Cast concrete with shutter joints, runoff and a dirty foot.
                        float across=dot(p.xz,float2(n.z,-n.x));
                        float joint=smoothstep(.485,.495,abs(frac(across*.25)-.5));
                        float runoff=noise(float2(across*2.3,p.y*.16));
                        m.albedo=.155*(.60+.38*runoff+.30*noise(float2(across,p.y)*1.7));
                        m.albedo*=1-.45*joint;
                        m.albedo*=lerp(float3(1,.985,.955),natural(base,.3)/max(.004,luma(base)),.35);
                        m.rough=.8;
                    }
                    else if(_Kind==25) carMaterial(p,v,i.finish,base,m,retro);
                    else if(_Kind==28) trafficMaterial(p,n,v,i.finish,m,retro);
                    else if(_Kind==22 || _Kind==31)
                    {
                        float wear=noise(p.xz*7.4)*.55+gravel(p.xz,dist)*.45;
                        m.albedo=natural(base,.85)*(.40+.52*wear);
                        m.rough=lerp(.7,.34,_MidnightWet);
                        retro=1.5;
                        // The pictures on the mountain junctions glow a little by themselves.
                        if(_Kind==31) m.glow=natural(base,.9)*float3(.105,.112,.128)*(.55+.6*wear);
                    }
                    else if(_Kind==23)
                    {
                        float y=i.road.y,x=i.road.x;
                        float post=step(.931,frac(x*.5+.035));
                        float bar=max(step(.947,y),1-step(.34,y));
                        float kerb=1-step(.18,y);
                        m.albedo=lerp(.20,.30,max(bar,post))*float3(.96,.98,1);
                        m.albedo=lerp(m.albedo,.24*(.55+noise(p.xz*7)*.6),kerb);
                        m.rough=.42;
                        m.f0=lerp(.32,.04,kerb);
                        m.albedo=lerp(m.albedo,float3(.62,.30,.05),step(.82,y)*step(y,.92)*post);
                        retro=step(.82,y)*step(y,.92)*post*3;
                    }
                    else if(_Kind==6)
                    {
                        // Tubes and lit panels. Held below white so their colour survives exposure.
                        m.albedo=0;
                        m.glow=max(0,lerp(luma(base).xxx,base,1.18))*(_MidnightDetail>.5?1.12:.95);
                    }
                    else if(_Kind==8)
                    {
                        m.albedo=base*daylight()*.34;
                        m.glow=base*(_MidnightDetail>.5?11:3.2)*streetPower();
                    }
                    else if(_Kind==3)
                    {
                        // Roadside reflectors answer the headlights.
                        m.albedo=base*.35;
                        m.glow=base*.38;
                        retro=9;
                    }
                    #endif

                    // Rain darkens the ground and leaves a thin shine on it. Sheltered places stay dry.
                    float soak=car?0:soaking(), splash=0, puddle=0;
                    [branch] if(soak>0)
                    {
                        // Roofs are only known near the camera, so walls farther away keep their dry look.
                        float level=smoothstep(.45,.9,n.y), film=soak*(level+.30*saturate(1-2*abs(n.y))*(1-smoothstep(55,88,dist)));
                        [branch] if(film>.01 && !covered(p))
                        {
                            puddle=noise(p.xz*.47+3)*.62+noise(p.xz*1.6)*.38;
                            puddle=film*level*smoothstep(.50-.08*soak,.72-.08*soak,puddle)*(1-smoothstep(60,120,dist));
                            m.albedo*=1-.52*film-.18*puddle;
                            m.rough=lerp(lerp(m.rough,.26,film*.85),.15,puddle);
                            m.mirror=max(m.mirror,lerp(.50*film,1,puddle));
                            [branch] if(_MidnightDetail>.5 && level>.95 && dist<22)
                            {
                                float3 ring=ripples(p.xz)*(1-smoothstep(9,22,dist));
                                n=normalize(n+float3(ring.x,0,ring.y)*.09);
                                splash=ring.z;
                            }
                        }
                    }

                    float ao=occlusion(i.clipPos);
                    float3 beams=_Kind==9?0:headlights(p,n);
                    Illumination lamps=cityLight(p,n,v,m.rough,m.f0,car);
                    if(_Kind==2)
                    {
                        m.albedo*=1+.48*daylight();
                        m.mirror*=1-.28*daylight();
                    }
                    c=m.albedo*(ambient(n)*ao+lamps.diffuse*lerp(1,ao,.55)+beams*(1+retro));
                    // Far from the city the moon gives the mountains, the forest and the falls their shape.
                    [branch] if(p.z>2650 && _Kind!=9) c+=m.albedo*moonShade(p,n)*lerp(1,ao,.8);
                    c+=lamps.gloss*lerp(1,ao,.5)*(1-.6*step(.9,m.rough));
                    c+=(lamps.diffuse*.45+.012)*splash;
                    [branch] if(m.mirror>0)
                    {
                        float3 r=reflect(-v,n);
                        float3 seen=r.y>0?sky(r,car?1:0):float3(.008,.009,.011);
                        // Windows see the block across the road below the
                        // skyline, and a cooler sky above its roof line.
                        [branch] if(!car && daylight()>0 && abs(n.y)<.15 && m.rough<.32 && dist<360)
                        {
                            float along=dot((p+r*(32/max(.24,dot(r,n)))).xz,float2(n.z,-n.x));
                            float elevation=p.y*0.48+r.y*46;
                            float2 bay=float2(along*.33,elevation*.31);
                            float block=hash(float2(floor(along/21),5));
                            float roof=smoothstep(4+block*49,6+block*49,elevation);
                            float2 inset=abs(frac(bay)-.5);
                            float pane=1-smoothstep(.28,.43,max(inset.x,inset.y));
                            float3 reflected=lerp(float3(.09,.13,.17),float3(.26,.28,.29),block);
                            reflected*=1-.54*pane*(1-smoothstep(55,190,dist));
                            float3 glass=lerp(reflected,seen*float3(.65,.88,1.04),roof);
                            float weight=daylight()*(1-smoothstep(210,360,dist));
                            seen=lerp(seen,glass,weight);
                            m.f0=lerp(m.f0,max(m.f0,.155),weight);
                        }
                        // Nearby lamps light the street that polished surfaces see.
                        if(car) seen+=streetMirror(p,r)*lerp(lamps.diffuse+.03,.09+.15*lamps.diffuse,daylight());
                        else seen+=lamps.diffuse*.16*exp(-5*abs(r.y-.06));
                        // Standing water shows a darker picture of the shops than the dry stone around it.
                        [branch] if(puddle>.01) seen=lerp(seen,sky(r,0)+streetMirror(p,r)*min(lamps.diffuse*.22+.02,.16),puddle*.85);
                        float edge=pow(1-saturate(dot(n,v)),5);
                        c+=seen*dye*(m.f0+(1-m.f0)*edge)*m.mirror*lerp(1,ao,.7);
                    }
                    // Glazing, windows and signs retain their colour in the sun.
                    m.glow*=lerp(1,car?.72:_Kind==6 || _Kind==27 || _Kind==32?.53:.21,daylight());
                    c+=m.glow;
                    // Lamps carry farther through the haze than the walls around them.
                    if(_Kind==27 || _Kind==32) c+=m.glow*(1-exp(-pow(dist/_MidnightAir.x,1.35)))*1.3;
                }
                c=vale(c,p,v,dist);
                float fog=1-airThrough(p,dist);
                float3 air=haze(-v);
                float fadeOut=smoothstep(_ProjectionParams.z*.66,_ProjectionParams.z*.96,dist);
                if(fadeOut>0) air=lerp(air,sky(-v),fadeOut);
                return half4(lerp(c,air,max(fog,fadeOut))+shafts(-v,dist,i.clipPos.xy),1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Sun shadow"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            Varyings ShadowVert(float3 pos : POSITION,float3 normal : NORMAL,float2 uv : TEXCOORD0,float4 colour : COLOR)
            {
                Varyings o=Vert(pos,normal,uv,colour);
                float3 p=ApplyShadowBias(o.world,o.normal,_LightDirection);
                o.clipPos=TransformWorldToHClip(p);
                #if UNITY_REVERSED_Z
                    o.clipPos.z=min(o.clipPos.z,UNITY_NEAR_CLIP_VALUE);
                #else
                    o.clipPos.z=max(o.clipPos.z,UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            half4 ShadowFrag(Varyings i) : SV_Target
            {
                CutRails(i,distance(GetCameraPositionWS(),i.world));
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "Depth"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment FragDepth
            float FragDepth(Varyings i) : SV_Target
            {
                CutRails(i,distance(GetCameraPositionWS(),i.world));
                return i.clipPos.z;
            }
            ENDHLSL
        }
    }
}
