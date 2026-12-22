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
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "CityNoise.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _Kind;
        CBUFFER_END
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
            if(_Kind==23)
            {
                float x=i.road.x,y=i.road.y;
                float solid=max(max(step(.931,frac(x*.5+.035)),step(.83,frac(x*4))),max(step(.947,y),1-step(.34,y)));
                clip(solid+step(90,dist)-.5);
            }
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
            if(_Kind==24 && code==55) clip(needles(i.road));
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
            #include "NightLight.hlsl"
            #include "WetRoad.hlsl"
            #include "MarketMaterials.hlsl"
            #include "CityMaterials.hlsl"
            #include "CarMaterials.hlsl"

            // Rooms behind glass. Most are dark at this hour. Lit rooms differ in
            // lamp colour, brightness, blinds and furniture.
            void tower(float3 p,float3 n,float3 base,float dist,bool office,inout Material m)
            {
                float3 tone=natural(base,.22);
                float block=hash(floor(p.xz*.021));
                m.albedo=(.13+.11*block)*lerp(1,tone/max(.004,luma(tone)),.55);
                m.rough=.8;
                if(abs(n.y)>.75) { m.albedo*=.7;return; }
                float across=dot(p.xz,float2(n.z,-n.x));
                float2 tile=float2(across/(office?2.4:3.2),p.y/3.35);
                float2 id=floor(tile), uv=frac(tile);
                float2 edge=abs(uv-.5);
                float pane=hash(id+floor(p.xz*.003));
                float unit=hash(float2(floor(id.x*.25),id.y)+block*41);
                float2 margins=office?float2(.478,.391):float2(.34,.27);
                float2 aa=max(fwidth(tile)*.6,.006);
                float2 mask=1-smoothstep(margins-aa,margins+aa,edge);
                float window=mask.x*mask.y;
                // Whole office floors stay on, homes switch on one at a time.
                float on=office?step(.70,unit)*step(.16,pane)+step(.94,pane):step(.71,pane);
                on=saturate(on);
                float warmth=hash(float2(unit*97,office?id.y:id.x+id.y*7));
                float3 bulb=warmth<.55?float3(1,.62,.31):warmth<.84?float3(1,.82,.60):float3(.74,.88,1);
                if(office) bulb=warmth<.30?float3(1,.72,.44):warmth<.74?float3(1,.90,.76):float3(.78,.91,1);
                float level=.10+.55*pane*pane;
                float room=.45+.75*uv.y;
                if(_MidnightDetail>.5 && dist<260)
                {
                    float mullion=smoothstep(.009,.028,abs(uv.x-.5));
                    float blinds=step(.80,frac(pane*7))*step(.46,uv.y)*step(.42,frac(uv.y*17));
                    float furniture=step(uv.y,.25+hash(float2(floor(uv.x*6),pane))*.19)*step(.45,warmth);
                    float ceiling=1-smoothstep(.015,.05,abs(uv.y-.80));
                    room*=(.25+.75*mullion)*(1-.55*blinds-.62*furniture);
                    room+=ceiling*.8*(office?1:.25);
                    m.albedo*=.86+.28*noise(float2(across*.8,p.y*.21));
                }
                m.glow=window*on*bulb*level*room;
                // Distant rooms merge into an even glow instead of flickering.
                float2 span=fwidth(tile);
                float merge=smoothstep(.38,1.1,max(span.x,span.y));
                m.glow=lerp(m.glow,float3(1,.76,.50)*(office?.052:.040),merge);
                m.albedo=lerp(m.albedo,.012,window);
                m.rough=lerp(m.rough,.10,window);
                m.mirror=window*(office?1:.75);
                // Floor edges collect dirt and shade.
                m.albedo*=.62+.38*step(.075,uv.y);
            }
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
            void landscape(float3 p,float3 n,float3 v,float dist,inout Material m)
            {
                if(p.y< -6.19)
                {
                    // Open water. Quayside lights break into long moving streaks.
                    float time=_Time.y*(1-_MidnightStill);
                    float w=noise(p.xz*float2(.07,.63)+time*.28);
                    float stripe=pow(abs(sin(p.x*.049+p.z*.014+w*.9)),23);
                    float3 lamp=lerp(float3(.95,.62,.33),float3(.70,.80,.95),step(.35,sin(.017*p.x)));
                    m.albedo=float3(.004,.006,.008);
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
                m.albedo=lerp(rock,grass,smoothstep(.55,.88,n.y));
                m.rough=.95;
                // Moonlight on the open slopes, so the hills keep their shape at night.
                float open=smoothstep(34,90,p.y)*saturate(.35+dot(n,normalize(float3(.34,.6,1)))*.8);
                m.glow=m.albedo*float3(.16,.21,.29)*open*(.6+.7*noise(p.xz*.017+3));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p=i.world;
                float3 n=normalize(i.normal);
                float3 v=GetCameraPositionWS()-p;
                float dist=length(v);
                v/=max(.001,dist);
                if(_Kind==9) return half4(sky(-v),1);
                if(_Kind==26)
                {
                    float spot=saturate(1-dot(i.road,i.road));
                    spot*=spot;
                    float power=spot*i.finish.a*lerp(1,.42,saturate(dist/5200));
                    clip(power-.012);
                    float3 behind=lerp(haze(-v),sky(-v),smoothstep(_ProjectionParams.z*.66,_ProjectionParams.z*.96,dist));
                    return half4(behind+i.finish.rgb*i.finish.rgb*power*2.6,1);
                }
                CutRails(i,dist);

                float3 c;
                bool road=_Kind==5 || _Kind==20 || _Kind==21 || (_Kind>=10 && _Kind<=15);
                bool car=_Kind==2 || _Kind==25;
                [branch] if(road) c=wetRoad(p,n,v,i.road,dist,i.clipPos);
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
                    [branch] if(_Kind==24)
                    {
                        [branch] if(i.finish.a*255>31.5) cityMaterial(p,n,v,i.road,i.finish,dist,m);
                        else marketMaterial(p,n,v,i.road,i.finish,dist,m);
                    }
                    else if(_Kind==1 || _Kind==19) tower(p,n,base,dist,_Kind==19,m);
                    else if(_Kind==17) landscape(p,n,v,dist,m);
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
                    else if(_Kind==2)
                    {
                        // Flake paint darkens as the panel turns away. Clear coat on top.
                        m.albedo=base*.40*lerp(.22,1,saturate(dot(n,v)*1.1));
                        m.rough=.12;
                        m.f0=.055;
                        m.mirror=2.1;
                    }
                    else if(_Kind==25) carMaterial(p,v,i.finish,m,retro);
                    else if(_Kind==22)
                    {
                        float wear=noise(p.xz*7.4)*.55+gravel(p.xz,dist)*.45;
                        m.albedo=natural(base,.85)*(.40+.52*wear);
                        m.rough=lerp(.7,.34,_MidnightWet);
                        retro=1.5;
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
                        m.albedo=0;
                        m.glow=base*(_MidnightDetail>.5?11:3.2);
                    }
                    else if(_Kind==3)
                    {
                        // Roadside reflectors answer the headlights.
                        m.albedo=base*.35;
                        m.glow=base*.38;
                        retro=9;
                    }

                    float ao=occlusion(i.clipPos);
                    float3 beams=_Kind==9?0:headlights(p,n);
                    Illumination lamps=cityLight(p,n,v,m.rough,m.f0,car);
                    c=m.albedo*(ambient(n)*ao+lamps.diffuse*lerp(1,ao,.55)+beams*(1+retro));
                    c+=lamps.gloss*lerp(1,ao,.5)*(1-.6*step(.9,m.rough));
                    [branch] if(m.mirror>0)
                    {
                        float3 r=reflect(-v,n);
                        float3 seen=r.y>0?sky(r,car?1:0):float3(.008,.009,.011);
                        // Nearby lamps light the street that polished surfaces see.
                        if(car) seen+=streetMirror(p,r)*(lamps.diffuse+.03);
                        else seen+=lamps.diffuse*.16*exp(-5*abs(r.y-.06));
                        float edge=pow(1-saturate(dot(n,v)),5);
                        c+=seen*(m.f0+(1-m.f0)*edge)*m.mirror*lerp(1,ao,.7);
                    }
                    c+=m.glow;
                }
                float fog=1-exp(-pow(dist/760,1.35));
                float3 air=haze(-v);
                float fadeOut=smoothstep(_ProjectionParams.z*.66,_ProjectionParams.z*.96,dist);
                if(fadeOut>0) air=lerp(air,sky(-v),fadeOut);
                return half4(lerp(c,air,max(fog,fadeOut)),1);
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
