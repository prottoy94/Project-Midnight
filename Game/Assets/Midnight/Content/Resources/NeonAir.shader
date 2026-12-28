// What floats and flies over the Cyberpunk District: holograms, flying traffic, searchlights,
// letters of light, flames and the beacon of the needle. NeonAir.cs builds the meshes once.
// Everything that moves is moved here, so it costs the processor nothing.
Shader "Midnight/NeonAir"
{
    Properties { _Part ("Part", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Neon air"
            Tags { "LightMode"="UniversalForward" }
            // Colour is light added to the picture. Alpha hides what is behind it.
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../../CityNoise.hlsl"
            #include "../../NightLight.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Part;
            CBUFFER_END
            TEXTURE2D_FLOAT(_SkyLanes); // one row for each way: place, and the length of the way
            float4 _SkyLanesSize;       // points on a way
            TEXTURE2D(_SignSheet);
            SAMPLER(sampler_SignSheet);

            struct Input
            {
                float3 at : POSITION;
                float3 way : NORMAL;
                float4 a : TEXCOORD0;
                float4 b : TEXCOORD1;
                float4 tone : COLOR;
            };
            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 data : TEXCOORD2;
                float4 tone : TEXCOORD3; // colour, and how much of it the haze lets through
                nointerpolation float kind : TEXCOORD4;
            };
            float clock() { return _Time.y*(1-_MidnightStill); }

            float3 lanePoint(int lane,float metre,out float3 forward)
            {
                float size=_SkyLanesSize.x, whole=LOAD_TEXTURE2D_LOD(_SkyLanes,int2(0,lane),0).w;
                float x=frac(metre/whole)*size;
                int i=(int)x%(int)size, j=(i+1)%(int)size, k=(i+2)%(int)size;
                float3 p=LOAD_TEXTURE2D_LOD(_SkyLanes,int2(i,lane),0).xyz, q=LOAD_TEXTURE2D_LOD(_SkyLanes,int2(j,lane),0).xyz, r=LOAD_TEXTURE2D_LOD(_SkyLanes,int2(k,lane),0).xyz;
                float t=x-floor(x);
                forward=normalize(lerp(q-p,r-q,t));
                return lerp(p,q,t);
            }
            float3 turned(float3 p,float g)
            {
                float2 s;
                sincos(g,s.x,s.y);
                return float3(p.x*s.y+p.z*s.x,p.y,p.z*s.y-p.x*s.x);
            }
            float seen(float3 p) { return airThrough(p,distance(p,GetCameraPositionWS())); }

            Varyings Vert(Input v)
            {
                Varyings o;
                o.clipPos=float4(2,2,2,1);
                o.world=0;o.normal=float3(0,1,0);o.data=0;o.tone=0;
                float kind=floor(v.a.x+.5), time=clock();
                o.kind=kind;
                float3 eye=GetCameraPositionWS(), tone=v.tone.rgb*v.tone.rgb;
                [branch] if(kind==0)
                {
                    // A figure made of light. It turns on the spot, swims in a circle or follows a way.
                    float3 p=v.at, n=v.way, world;
                    float bend=floor(v.a.y+.5);
                    if(bend==1)
                    {
                        // The whale. Its body follows the way, and its tail beats up and down.
                        float3 f;
                        float along=v.b.x+time*v.a.w;
                        float3 at=lanePoint((int)v.a.z,along+p.z,f);
                        float3 side=normalize(cross(float3(0,1,0),f)), up=cross(f,side);
                        float tail=saturate((8-p.z)/34);
                        at+=side*v.b.y+up*v.b.z;
                        p.y+=sin(p.z*.085+time*1.05)*3.4*tail*tail+sin(time*.21)*3;
                        world=at+side*p.x+up*p.y;
                        n=side*n.x+up*n.y+f*n.z;
                    }
                    else if(bend==2)
                    {
                        // A fish on a circle. A radius below zero is the other side of the same circle.
                        float r=v.a.z, g=time*v.a.w+p.z/abs(r);
                        float tail=saturate((4-p.z)/12);
                        float x=abs(r)+p.x+sin(p.z*.42+time*2.3)*1.5*tail;
                        float2 s;
                        sincos(g+(r<0?3.14159:0),s.x,s.y);
                        world=v.b.xyz+float3(s.x*x,p.y+sin(g*2)*2.2,s.y*x);
                        n=turned(n,g+(r<0?3.14159:0)+1.5708);
                    }
                    else
                    {
                        if(bend==3)
                        {
                            // The bell of the jellyfish opens and closes, and its arms follow.
                            float beat=sin(time*1.15+p.y*.10);
                            p.xz*=1+.10*beat*saturate(1-p.y*.05);
                            p.y+=1.3*sin(time*1.15-.9);
                            p.xz+=float2(sin(time*.7+p.y*.22+v.b.w),cos(time*.6+p.y*.19+v.b.w))*saturate(-p.y*.055)*2.4;
                        }
                        float g=time*v.a.z;
                        world=v.b.xyz+turned(p,g)+float3(0,sin(time*.4+v.b.x)*.7,0);
                        n=turned(n,g);
                    }
                    o.world=world;o.normal=n;
                    o.data=float4(v.at,bend);
                    o.tone=float4(tone,seen(world));
                    o.clipPos=TransformWorldToHClip(world);
                }
                else if(kind==1 || kind==6)
                {
                    // A shaft of light that always shows its broad side to the eye.
                    float3 way=v.way;
                    if(kind==1 && v.b.w!=0)
                    {
                        float phase=v.b.w*6.283;
                        way=normalize(way+float3(sin(time*.13+phase),0,cos(time*.11+phase*1.7))*.62);
                    }
                    float3 p=v.at+way*v.b.x*v.a.z;
                    float3 side=normalize(cross(way,p-eye)+1e-5);
                    float3 world=p+side*v.a.y*lerp(v.b.y,v.b.z,v.a.z);
                    float shown=1;
                    if(kind==6)
                    {
                        // The beacon stands on the horizon of the whole city, beyond the end of the picture too.
                        float3 to=world-eye;
                        float dist=length(to), end=_ProjectionParams.z*.93;
                        shown=saturate(1.15-dist/7200)*(1-_MidnightSky.y*.8);
                        // Beyond the end of the picture this shaft stands in for the needle itself.
                        if(v.b.w>.5) shown*=smoothstep(1250,1640,length(v.at-eye));
                        if(dist>end) world=eye+to*(end/dist);
                    }
                    else shown=seen(p);
                    o.world=world;
                    o.data=float4(v.a.y,v.a.z,kind==6?v.b.w:0,0);
                    o.tone=float4(tone,shown);
                    o.clipPos=TransformWorldToHClip(world);
                }
                else if(kind==2 || kind==3)
                {
                    float3 f;
                    float3 at=lanePoint((int)v.a.y,v.a.z+time*v.a.w,f);
                    float3 side=normalize(cross(float3(0,1,0),f)), up=cross(f,side);
                    at+=side*v.b.x+up*(sin(time*.8+v.a.z)*.25);
                    // A car vanishes as a whole.
                    if(kind==2 && distance(at,eye)>900) return o;
                    float3 world=at+side*v.at.x+up*v.at.y+f*v.at.z;
                    float dist=distance(world,eye);
                    if(kind==2)
                    {
                        o.normal=side*v.way.x+up*v.way.y+f*v.way.z;
                    }
                    else
                    {
                        float size=max(v.b.w,dist*.0021);
                        float dim=min(1,v.b.w*v.b.w/(size*size)*1.6);
                        // Lamps in front and behind are seen from their own side only.
                        float face=v.at.z>1?smoothstep(-.25,.45,dot(f,eye-world)/dist):v.at.z<-1?smoothstep(-.25,.45,-dot(f,eye-world)/dist):1;
                        world+=(UNITY_MATRIX_V[0].xyz*v.b.y+UNITY_MATRIX_V[1].xyz*v.b.z)*size+(eye-world)/dist*.8;
                        o.data=float4(v.b.yz,dim*face,0);
                    }
                    o.world=world;
                    o.tone=float4(tone,seen(world));
                    o.clipPos=TransformWorldToHClip(world);
                }
                else if(kind==4)
                {
                    float g=v.b.w>0?time*v.b.w:sin(time*.33+v.b.x*.1)*-v.b.w;
                    float3 world=v.b.xyz+turned(v.at-v.b.xyz,g);
                    o.world=world;
                    o.normal=turned(v.way,g);
                    // A word read from top to bottom turns its letters to whoever looks from behind.
                    // A word round a figure fades there, because another one faces that way.
                    float front=dot(o.normal,normalize(eye-world));
                    bool down=v.a.y>255.5;
                    o.data=float4(down?v.a.y-256:v.a.y,down && dot(o.normal,eye-v.b.xyz)<0?-v.a.z:v.a.z,v.a.w,0);
                    o.tone=float4(tone,seen(world)*(down?1:smoothstep(.02,.30,front)));
                    o.clipPos=TransformWorldToHClip(world);
                }
                else if(kind==5)
                {
                    float3 to=v.at-eye;
                    float3 side=normalize(cross(float3(0,1,0),to));
                    float3 world=v.at+side*v.a.y*v.a.w+float3(0,1,0)*(v.a.z*2.2+1.6)*v.a.w-normalize(to)*2;
                    o.world=world;
                    o.data=float4(v.a.y,v.a.z,v.b.x,v.a.w);
                    o.tone=float4(tone,seen(v.at));
                    o.clipPos=TransformWorldToHClip(world);
                }
                else if(kind==8)
                {
                    // Steam from a vent. Each puff rises, grows, leans over the street and is gone.
                    float t=frac(time*v.b.z+v.b.x);
                    float3 at=v.at+float3(0,t*6.8,0)+v.way*(t*t*2.6)+float3(sin(time*.5+v.b.x*40),0,cos(time*.4+v.b.x*31))*t*.55;
                    float dist=distance(at,eye);
                    if(dist>240) return o;
                    float size=lerp(.45,2.7,sqrt(t))*v.a.w;
                    float3 world=at+(UNITY_MATRIX_V[0].xyz*v.a.y+UNITY_MATRIX_V[1].xyz*v.a.z)*size+(eye-at)/dist*.7;
                    o.world=world;
                    o.data=float4(v.a.yz,v.b.x,t);
                    o.tone=float4(tone,seen(at)*smoothstep(0,.10,t)*(1-t)*(1-t)*smoothstep(1.5,6,dist)*(1-smoothstep(150,235,dist)));
                    o.clipPos=TransformWorldToHClip(world);
                }
                else if(kind==7)
                {
                    float3 to=normalize(v.at-eye), side=normalize(cross(float3(0,1,0),to)), up=cross(to,side);
                    float3 world=v.at+side*v.a.y*v.b.x+up*v.a.z*v.b.y;
                    o.world=world;
                    o.data=float4(v.a.yz,0,0);
                    o.tone=float4(tone,seen(v.at));
                    o.clipPos=TransformWorldToHClip(world);
                }
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float time=clock(), kind=floor(i.kind+.5);
                float3 v=normalize(GetCameraPositionWS()-i.world), tone=i.tone.rgb;
                float through=i.tone.a;
                [branch] if(kind==0)
                {
                    float3 n=normalize(i.normal);
                    float edge=1-abs(dot(n,v));
                    // Lines that run round the body, and a slow wave of light along it.
                    float3 q=i.data.xyz;
                    float across=i.data.w==1?q.z*.62:q.y*1.25, w=max(fwidth(across),.001);
                    float lines=lerp(smoothstep(.34+w,.34-w,abs(frac(across-time*.10)-.5)),.62,smoothstep(.35,1,w));
                    float longs=i.data.w==1?atan2(q.y,q.x)*3.5:atan2(q.z,q.x)*4.8, lw=max(fwidth(longs),.001);
                    float mesh=lerp(smoothstep(.10+lw,.0,abs(frac(longs)-.5)),.12,smoothstep(.3,.8,lw));
                    float wave=.72+.28*sin(q.z*.20-q.y*.24-time*1.3);
                    float light=(.045+.85*edge*edge*edge+.24*edge)*(.42+.58*lines)+mesh*.10;
                    // A warmer or cooler second colour in the outline.
                    float3 hue=lerp(tone,tone.brg*.6+tone*.55+.06,edge*edge*.55);
                    return half4(hue*light*wave*1.15*through,(.05+.16*edge)*through);
                }
                if(kind==1)
                {
                    float x=i.data.x, soft=(1-x*x);
                    float light=soft*soft*pow(1-i.data.y,1.4)*saturate(i.data.y*14+.15);
                    return half4(tone*light*through,0);
                }
                if(kind==6)
                {
                    float x=i.data.x, y=i.data.y;
                    if(i.data.z>.5) return half4(lerp(float3(.25,.05,.16),tone*.5,y)*(1-x*x)*(.55+.45*sin(y*70+x*5))*through*.16,0);
                    float core=exp(-x*x*26)*.8+(1-x*x)*(1-x*x)*.20;
                    float light=core*pow(1-y,1.7)*smoothstep(0,.02,y)*(.86+.14*sin(y*46-time*1.1));
                    return half4(lerp(tone,float3(.95,.10,.42),y*.8)*light*through*.42,0);
                }
                if(kind==2)
                {
                    float3 n=normalize(i.normal);
                    float3 c=tone*(.030+.030*saturate(n.y))+float3(.10,.02,.055)*saturate(-n.y)+float3(.02,.05,.06)*pow(1-abs(dot(n,v)),3);
                    return half4(lerp(haze(-v),c,through),1);
                }
                if(kind==3)
                {
                    float r=dot(i.data.xy,i.data.xy);
                    float spot=saturate(1-r);
                    return half4(tone*(spot*spot*spot*1.1+exp(-r*26)*1.6)*i.data.z*through,0);
                }
                if(kind==4)
                {
                    float id=i.data.x;
                    float2 uv=i.data.yz*.5+.5;
                    float row=floor(id/16);
                    // A thin slice of the letter slips sideways now and then.
                    float slip=step(.93,hash(float2(floor(uv.y*14),floor(time*.7)+id)))*(1-_MidnightStill);
                    float2 gx=ddx(uv), gy=ddy(uv);
                    uv.x+=slip*.035;
                    float2 at=(float2(id-row*16,row)+clamp(uv,.01,.99))/16;
                    float d=(SAMPLE_TEXTURE2D_GRAD(_SignSheet,sampler_SignSheet,at,gx/16,gy/16).r-.5)*.21875;
                    float aa=max(max(length(gx),length(gy))*.75,.0012);
                    float letter=smoothstep(-aa,aa,d), rim=(1-smoothstep(.004,.004+aa*1.5,abs(d)))*saturate(.010/aa);
                    float glow=exp2(min(d,0)*46)*.13;
                    float y=i.world.y*5.5, w=fwidth(y);
                    float scan=lerp(smoothstep(.40+w,.40-w,abs(frac(y+time*.4)-.5)),.75,smoothstep(.3,.9,w));
                    float2 rimUV=1-smoothstep(.40,.5,abs(i.data.yz*.5));
                    return half4(tone*(letter*.50*scan+rim*1.2+glow*rimUV.x*rimUV.y)*through,letter*.12*through);
                }
                if(kind==5)
                {
                    float2 q=i.data.xy;
                    float up=q.y*.5+.5;
                    float2 flow=float2(q.x*1.5+i.data.z*7,up*1.9-time*1.55);
                    float n=noise(flow*2.1)*.6+noise(flow*4.7+3)*.4;
                    float body=1-abs(q.x+(n-.5)*up*1.1)*(1.5+2.6*up);
                    float fire=saturate(body*1.35-up*.95+(n-.42)*1.1)*smoothstep(0,.07,up);
                    float3 c=lerp(float3(1,.16,.02),float3(1,.62,.20),saturate(fire*1.6))*fire*2.3;
                    c+=float3(1,.30,.07)*exp(-dot(q*float2(1.5,1.15),q*float2(1.5,1.15))*3.2)*.16;
                    return half4(c*through,saturate(fire)*.4*through);
                }
                if(kind==8)
                {
                    float r=dot(i.data.xy,i.data.xy);
                    float puff=noise(i.data.xy*1.7+i.data.z*37+float2(0,-time*.35))*.62+noise(i.data.xy*4.1+i.data.z*11)*.38;
                    float cover=saturate(1-r)*smoothstep(.18,.72,puff*.75+(1-r)*.42)*through;
                    return half4(tone*cover*.34,cover*.42);
                }
                // The eye. It looks at whoever drives below, and closes for a moment every ten seconds.
                float2 q=i.data.xy*float2(1.7,1);
                float t=time/10.7+.31, shut=1-smoothstep(.0,.030,abs(frac(t)-.5));
                shut*=1-_MidnightStill;
                float2 look=float2(sin(time*.23)*.16,sin(time*.31)*.07);
                float lid=(1-shut*.96)*(1-q.x*q.x*.36);
                float open=smoothstep(.0,.05,lid*.78-abs(q.y)), px=max(fwidth(q.y),.002);
                float r=length(q-look), g=atan2(q.y-look.y,q.x-look.x);
                float ray=.55+.45*noise(float2(g*9,r*5));
                float iris=smoothstep(.62+px,.62-px,r)*smoothstep(.20-px,.20+px,r);
                float ring=(1-smoothstep(.012,.012+px*1.5,abs(r-.62)))+(1-smoothstep(.010,.010+px*1.5,abs(r-.20)))*1.2+(1-smoothstep(.006,.006+px*1.5,abs(r-.42)))*.5;
                float spokes=step(.5,frac(g*3.8197+time*.05))*(1-smoothstep(.018,.018+px,abs(r-.70)))*.8;
                float light=open*(iris*ray*(.34+.5*smoothstep(.2,.62,r))+ring*.75+spokes);
                light+=(1-smoothstep(.016,.016+px*2,abs(abs(q.y)-lid*.78)))*step(abs(q.x),1.62)*.9;
                float y=i.world.y*1.8, w=fwidth(y);
                light*=lerp(.55+.45*smoothstep(.36+w,.36-w,abs(frac(y+time*.2)-.5)),.8,smoothstep(.3,.9,w));
                light+=exp(-dot(q,q)*1.9)*.028;
                float3 c=lerp(tone,float3(.20,.75,1),smoothstep(.40,.72,r)*.8);
                return half4(c*light*1.1*through,open*.18*through);
            }
            ENDHLSL
        }
    }
}
