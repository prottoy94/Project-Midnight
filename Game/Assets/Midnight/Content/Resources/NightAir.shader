// What hangs in the air: rain, the glow around lamps, tyre spray and headlight beams.
// CityWeather.cs builds three meshes of quads. The vertex stage places each quad.
Shader "Midnight/NightAir"
{
    Properties { _Part ("Part", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Air"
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "../../CityNoise.hlsl"
            #include "../../NightLight.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Part; // 0 rain, 1 lamps, 2 spray and beams, 3 mist
            CBUFFER_END
            float4 _MidnightPace; // camera movement in metres a second
            float4 _MidnightVale; // height of the lake, thickness of its mist, place of the pavilion
            float4 _MidnightHalo; // glow around lamps, brightness of drops, of spray
            TEXTURE2D(_MidnightVapour); // torn cloud in red, threads of water in green

            struct Input
            {
                float3 at : POSITION;
                float4 shape : TEXCOORD0;
                float4 tone : TEXCOORD1;
                float ground : TEXCOORD2; // spray only
            };
            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float4 shape : TEXCOORD0;
                float4 light : TEXCOORD1;
                nointerpolation float4 lamp : TEXCOORD2; // headlights: place, then strength. Spray: size, seed, 0.
                float3 way : TEXCOORD3;  // headlight direction or view ray through the lantern
            };

            // Lamp light on something small. Water passes light on, so a lamp behind
            // a drop counts for much more than one beside it.
            float3 airLight(float3 p,float3 away,int rows,float through,float most)
            {
                float3 sum=0;
                if(_LampMap.w<.5) return sum;
                int2 cell=int2(floor((p.xz-_LampMap.xy)*_LampMap.z));
                if(any(cell<0) || cell.x>=(int)_LampSize.x || cell.y>=(int)_LampSize.y) return sum;
                [loop] for(int r=0;r<rows;r++)
                {
                    float4 set=LOAD_TEXTURE2D_LOD(_LampCells,int2(cell.x*6+(_MidnightDetail>.5?r:3+r),cell.y),0);
                    [loop] for(int k=0;k<4;k++)
                    {
                        int id=(int)set[k];
                        if(id<0) continue;
                        id&=32767;
                        int2 at=int2((id&1023)*2,id>>10);
                        float4 pos=LOAD_TEXTURE2D_LOD(_LampList,at,0);
                        float4 tone=LOAD_TEXTURE2D_LOD(_LampList,at+int2(1,0),0);
                        float3 l=pos.xyz-p;
                        float d2=dot(l,l);
                        float fade=saturate(1-d2*d2/(pos.w*pos.w*pos.w*pos.w));
                        if(fade<=0) continue;
                        l*=rsqrt(max(d2,.0001));
                        float e=min(fade*fade/(d2+.6),most);
                        if(tone.a>0)
                            e*=smoothstep(.02,.24,l.y)*lerp(1,2.6,saturate((.96-l.y)*1.7))*smoothstep(-5.2,-3.2,p.y-(pos.y-tone.a));
                        float behind=saturate(dot(l,away));
                        behind*=behind;
                        sum+=tone.rgb*e*(1+through*behind*behind);
                    }
                }
                return sum;
            }
            float3 beamLight(float3 p)
            {
                if(_MidnightFootprint.w<=0) return 0;
                float3 lamp=_MidnightFootprint.xyz+_MidnightDirection.xyz*_MidnightFootprint.w+float3(0,.27,0);
                return headlight(p,normalize(lamp-p),lamp,_MidnightDirection.xyz,6.8);
            }

            // Drops fill a box that travels with the camera. Each one keeps its own place
            // in the street, and only the box around it moves.
            void rain(Input v,inout Varyings o)
            {
                float id=v.shape.z;
                bool far=v.shape.w>.5;
                if(id>_MidnightRain.x) return;
                float3 eye=GetCameraPositionWS();
                float3 size=far?float3(96,30,96):float3(24,11,24);
                float3 fall=float3(.9,-lerp(7.4,9.8,frac(id*61.7)),.5);
                float3 ahead=float3(-UNITY_MATRIX_V[2].x,0,-UNITY_MATRIX_V[2].z);
                ahead/=max(length(ahead),.001);
                float3 mid=eye+ahead*size.x*(far?.46:.40)+float3(0,far?8:2.2,0);
                float3 q=frac((v.at*size+fall*_MidnightRain.y-mid)/size+.5)-.5;
                float3 p=mid+q*size, to=p-eye;
                float dist=length(to);
                to/=dist;
                float3 edge=.5-abs(q);
                float show=saturate(min(edge.x,min(edge.y,edge.z))*9)*(far?smoothstep(10,19,dist):smoothstep(1.2,4.2,dist));
                if(show<.01 || covered(p)) return;
                // The eye joins about a thirtieth of a second, so a drop is a streak along its path past the camera.
                float3 path=fall-_MidnightPace.xyz;
                float open=far?.040:.031, still=length(fall)*open, streak=max(.001,length(path)*open);
                path*=open*min(1,(far?2.3:1.25)/streak);
                // At speed the same light is spread along a longer streak.
                show*=pow(saturate(still/streak),.55);
                float4 a=TransformWorldToHClip(p-path*.5), b=TransformWorldToHClip(p+path*.5);
                if(min(a.w,b.w)<.3) return;
                float2 screen=_ScaledScreenParams.xy*.5;
                float2 way=b.xy/b.w*screen-a.xy/a.w*screen;
                float span=length(way);
                way=span>.01?way/span:float2(0,1);
                float4 c=v.shape.y>0?b:a;
                // Drops that come straight at the eye would be bright dots over the road ahead. Let them fade.
                float across=span*c.w/max(.001,length(path)*abs(UNITY_MATRIX_P._m11)*screen.y);
                show*=lerp(.18,1,smoothstep(.05,.45,across));
                // Never thinner than a pixel. A thinner drop is fainter instead.
                float thin=lerp(.0018,.0030,frac(id*37.3))*abs(UNITY_MATRIX_P._m11)*screen.y/c.w;
                float wide=max(thin,.66);
                c.xy+=(float2(-way.y,way.x)*v.shape.x+way*v.shape.y)*wide/screen*c.w;
                float3 light=airLight(p,to,_MidnightDetail>.5?3:2,6,.055)*.34;
                light+=beamLight(p)*.06+skyGlow(to)*.38*_MidnightAir.y;
                light=lerp(light,float3(.22,.27,.34),daylight());
                o.clipPos=c;
                o.shape=float4(v.shape.xy,0,0);
                o.light=float4(light*airThrough(p,dist)*_MidnightHalo.y,.05)*show*min(1,thin/wide*(far?1.9:1.25));
            }

            // The air around a lamp. A street lantern lights a cone below its hood.
            void halo(Input v,inout Varyings o)
            {
                float3 eye=GetCameraPositionWS(), to=v.at-eye;
                float dist=length(to), radius=v.shape.z;
                bool street=v.shape.w>.5;
                float reach=street?460:270;
                float show=_MidnightHalo.x*streetPower()*(1-smoothstep(reach*.55,reach,dist))*smoothstep(2.5,9,dist);
                if(show<.004 || dot(to,-UNITY_MATRIX_V[2].xyz)<-radius) return;
                show*=airThrough(v.at,dist);
                float3 side=normalize(cross(float3(0,1,0),to)+float3(1e-4,0,0));
                float3 up=street?float3(0,1,0):normalize(cross(to,side));
                float2 q=float2(v.shape.x,street?(v.shape.y>0?.34:-1):v.shape.y)*radius;
                float3 world=v.at+side*q.x+up*q.y;
                o.clipPos=TransformWorldToHClip(world);
                // Judge depth a little nearer, so the pole or sign behind does not cut the glow.
                float4 near=TransformWorldToHClip(world-normalize(world-eye)*min(1.4,dist*.12));
                o.clipPos.z=near.z/near.w*o.clipPos.w;
                o.shape=float4(q,radius,street?1:0);
                o.light=float4(v.tone.rgb*show,o.clipPos.w);
                o.way=world-eye;
                o.lamp=float4(to,v.tone.w);
            }

            // Small finite cones below the lamp hoods. Integrate only the
            // portion in front of the first solid object, down to the deck.
            float lantern(Varyings i,float depth)
            {
                float3 ray=normalize(i.way);
                float centre=dot(i.lamp.xyz,ray);
                float radius=i.shape.z;
                float start=max(.1,centre-radius);
                float end=min(centre+radius,depth/max(.04,dot(ray,-UNITY_MATRIX_V[2].xyz)));
                if(end<=start) return 0;
                int count=_HarbourScatter.x>8?8:4;
                float stride=(end-start)/count;
                float sum=0;
                [loop] for(int j=0;j<count;j++)
                {
                    float3 q=ray*(start+(j+.5)*stride)-i.lamp.xyz;
                    float width=.3-.67*min(q.y,0);
                    float core=saturate(1-dot(q.xz,q.xz)/(width*width));
                    float high=smoothstep(0,1,-q.y)*(1-smoothstep(.64,1,-q.y/max(.1,i.lamp.w)));
                    sum+=core*core*high/(3+dot(q,q));
                }
                return sum*stride*.38;
            }

            void puff(Input v,inout Varyings o)
            {
                float3 eye=GetCameraPositionWS(), to=v.at-eye;
                float dist=max(length(to),.01), size=v.shape.z;
                float show=smoothstep(size*.5,size*1.4+1.6,dist)*airThrough(v.at,dist), thick=v.shape.w;
                if(show<.004) return;
                // A cloud drawn out along the road: round from behind, long from the side.
                float3 look=to/dist, drawn=float3(v.tone.x,0,v.tone.z);
                float3 axis=drawn-look*dot(drawn,look);
                float seen=length(axis);
                axis=seen>.02?axis/seen:UNITY_MATRIX_V[0].xyz;
                float3 other=normalize(cross(look,axis));
                float2 radii=float2(sqrt(size*size+seen*seen),size*.85);
                float3 world=v.at+axis*v.shape.x*radii.x+other*v.shape.y*radii.y;
                o.clipPos=TransformWorldToHClip(world);
                o.shape=float4(v.shape.xy,world.y-v.ground,0);
                // Threads of water follow the flow.
                o.lamp=float4(radii*float2(lerp(.50,.17,saturate(seen*1.4)),.50),v.tone.a*35,0);
                o.way=dot(to,-UNITY_MATRIX_V[2].xyz);
                float3 light=float3(1,.05,.05)*v.tone.y;
                light+=airLight(v.at,look,2,2.2,.05)*.34+beamLight(v.at)*.10;
                light+=ambient(float3(0,1,0))*.30;
                light*=thick*_MidnightHalo.z;
                o.light=float4(light*show,thick*show*.55);
            }

            // Headlights show in wet air as a low, wide sheet of light. One quad per car covers
            // the sheet on screen at the depth of the lamps. The fragment stage adds up the light.
            static const float BeamEnd=34;
            void beam(Input v,inout Varyings o)
            {
                if(streetPower()<=0) return;
                float4 centre=TransformWorldToHClip(v.at);
                if(centre.w<.8) return;
                float3 f=v.tone.xyz, side=normalize(cross(float3(0,1,0),f)), up=cross(f,side);
                float2 low=1, high=-1;
                for(int k=0;k<8;k++)
                {
                    float along=(k&1)?BeamEnd:.2;
                    float4 c=TransformWorldToHClip(v.at+f*along+side*((k&2)?1:-1)*(1.6+.36*along)+up*((k&4)?.2+.03*along:-.66));
                    if(c.w<.2) { low=-1;high=1;break; }
                    low=min(low,c.xy/c.w);
                    high=max(high,c.xy/c.w);
                }
                float2 at=lerp(max(low,-1),min(high,1),v.shape.xy*.5+.5);
                if(high.x<=-1 || high.y<=-1 || low.x>=1 || low.y>=1) return;
                o.clipPos=float4(at*centre.w,centre.z,centre.w);
                float3 across=UNITY_MATRIX_V[0].xyz/UNITY_MATRIX_P._m00, rise=UNITY_MATRIX_V[1].xyz/UNITY_MATRIX_P._m11;
                o.shape=float4(GetCameraPositionWS()+(across*at.x+rise*at.y-UNITY_MATRIX_V[2].xyz)*centre.w,1);
                o.lamp=float4(v.at,v.shape.z);
                o.way=f;
            }
            float3 beamGlow(Varyings i)
            {
                float3 eye=GetCameraPositionWS(), look=normalize(i.shape.xyz-eye), f=i.way;
                float3 side=normalize(cross(float3(0,1,0),f)), up=cross(f,side), o=eye-i.lamp.xyz;
                float3 a=float3(dot(o,side),dot(o,up),dot(o,f)), b=float3(dot(look,side),dot(look,up),dot(look,f));
                b+=1e-5*(step(0,b)*2-1);
                // The part of the look between the road, the top of the sheet and its sides.
                float3 t0=(float3(-15,-.64,.15)-a)/b, t1=(float3(15,.75,BeamEnd)-a)/b;
                float3 first=min(t0,t1), last=max(t0,t1);
                float from=max(max(first.x,first.y),max(first.z,.3)), to=min(last.x,min(last.y,last.z));
                bool fine=_MidnightDetail>.5;
                [branch] if(fine)
                    to=min(to,LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.clipPos)),_ZBufferParams)/max(.05,dot(look,-UNITY_MATRIX_V[2].xyz)));
                if(to<=from) return 0;
                int steps=_HarbourScatter.x>8?10:5;
                float part=(to-from)/steps, sum=0;
                [loop] for(int k=0;k<steps;k++)
                {
                    float3 q=a+b*(from+(k+.5)*part);
                    float along=max(q.z,.1), wide=.42+.27*along, off=max(0,abs(q.x)-.5)/wide, rise=q.y/along;
                    float lit=exp2(-1.9*off*off)*lerp(.05,1,smoothstep(.05,-.015,rise))*smoothstep(BeamEnd,BeamEnd*.45,along)/(1+.0105*along*along);
                    if(fine)
                    {
                        // Mist and fine rain cross the beam in wisps.
                        float3 p=eye+look*(from+(k+.5)*part);
                        lit*=.45+1.1*noise(p.xz*.62+float2(p.y*1.7+_MidnightRain.y*.45,_MidnightRain.y*.21));
                    }
                    sum+=lit;
                }
                return float3(1,.93,.80)*i.lamp.w*sum*part*streetPower();
            }

            // Maple leaves drift down around the eye. Like the rain, each one keeps its place in the world.
            float _MidnightLeaves;
            void leaf(Input v,inout Varyings o)
            {
                float id=v.shape.z, seed=frac(id*61.7), time=_MidnightRain.y;
                if(id>_MidnightLeaves) return;
                float3 eye=GetCameraPositionWS(), size=float3(46,13,46);
                float3 ahead=float3(-UNITY_MATRIX_V[2].x,0,-UNITY_MATRIX_V[2].z);
                ahead/=max(length(ahead),.001);
                float3 mid=eye+ahead*size.x*.38+float3(0,2.6,0);
                // The clock runs from 0 to 512, so every speed is a whole number of boxes in that time.
                float3 fall=float3(floor(lerp(3,7,seed)),-floor(lerp(26,46,frac(id*17.3))),floor(lerp(1,5,frac(id*29.1))))/512;
                float3 q=frac(v.at+fall*time-mid/size+.5)-.5;
                float sway=time*lerp(1.5,2.9,frac(id*41))+seed*40;
                float3 p=mid+q*size+float3(sin(sway),.18*sin(sway*2),cos(sway*.8))*.42;
                float3 to=p-eye;
                float dist=length(to);
                to/=dist;
                float3 rim=.5-abs(q);
                float show=saturate(min(rim.x,min(rim.y,rim.z))*8)*smoothstep(2.2,5,dist)*(1-smoothstep(26,40,dist));
                if(show<.02 || covered(p)) return;
                float turn=sway*1.7;
                float3 a=normalize(float3(cos(turn),.45*sin(sway*1.3),sin(turn))), b=normalize(cross(a,float3(.35*cos(sway),1,.4*sin(sway*.7))));
                float wide=lerp(.055,.098,frac(id*83));
                o.clipPos=TransformWorldToHClip(p+(a*v.shape.x+b*v.shape.y)*wide*1.3);
                o.shape=float4(v.shape.xy,0,1);
                o.lamp=float4(0,0,0,-2);
                float3 hue=lerp(float3(.74,.10,.035),float3(.86,.42,.07),smoothstep(.35,.95,frac(id*131)));
                float3 light=airLight(p,to,_MidnightDetail>.5?3:2,1.4,.09)*1.1+beamLight(p)*.30+ambient(float3(0,1,0));
                light+=float3(.05,.07,.10)*moonOpen();
                o.light=float4(hue*min(light,1.6)*airThrough(p,dist),1)*show;
            }

            // Mist over the lake and at the falls: wide, slow sheets that fade before the eye reaches them.
            void sheet(Input v,inout Varyings o)
            {
                float time=_Time.y*(1-_MidnightStill), seed=v.tone.y, lake=smoothstep(.5,.9,v.tone.x), size=v.shape.z;
                float3 at=v.at+float3(sin(time*.043+seed*39),0,cos(time*.031+seed*71))*11*v.tone.x;
                float3 eye=GetCameraPositionWS(), to=at-eye;
                float dist=max(length(to),.01);
                float show=smoothstep(size*.6,size*2.1,dist)*(1-smoothstep(620,1050,dist))*airThrough(at,dist);
                if(show<.01 || dot(to,-UNITY_MATRIX_V[2].xyz)<-size) return;
                float3 look=to/dist, side=normalize(cross(float3(0,1,0),look)+float3(1e-4,0,0)), up=cross(look,side);
                // Sheets on the lake lie flat. The spray of the falls is a round cloud.
                float2 radii=size*lerp(float2(.95,.95),float2(1.55,.34),lake);
                float3 world=at+side*v.shape.x*radii.x+up*v.shape.y*radii.y;
                o.clipPos=TransformWorldToHClip(world);
                // The third number is the height above the water, or a large one away from the lake.
                o.shape=float4(v.shape.xy,lake>.5 && _MidnightVale.x>at.y-9?world.y-_MidnightVale.x:99,dot(world-eye,-UNITY_MATRIX_V[2].xyz));
                o.lamp=float4(radii*.0125,seed*17+time*.006,-1);
                float moon=pow(saturate(dot(look,normalize(float3(.34,.29,1)))),4)*moonOpen();
                float3 light=float3(.060,.074,.098)*(.75+.25*_MidnightAir.y)+float3(.060,.070,.088)*moon;
                float3 warm=min(airLight(at,look,2,1.8,.035)*.20,float3(.16,.12,.085));
                // Spray scatters white, whatever lamp is near.
                light+=lerp(dot(warm,.333)*float3(.84,1.0,1.20),warm,lake);
                light=lerp(light,horizonLight(look)*.75,daylight());
                float thick=v.shape.w*show;
                o.light=float4(light*thick,thick);
            }

            Varyings Vert(Input v)
            {
                Varyings o;
                o.clipPos=float4(2,2,2,1);
                o.shape=0;
                o.light=0;
                o.lamp=0;
                o.way=0;
                [branch] if(_Part<.5) rain(v,o);
                else if(_Part<1.5) halo(v,o);
                else if(_Part>2.5) { [branch] if(v.tone.x>1.5) leaf(v,o); else sheet(v,o); }
                else if(v.tone.a<.5) puff(v,o);
                else beam(v,o);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                [branch] if(_Part<.5)
                {
                    float cover=(1-i.shape.x*i.shape.x)*saturate((1-abs(i.shape.y))*1.7);
                    return half4(i.light*cover);
                }
                [branch] if(_Part<1.5)
                {
                    // Light scattered along a straight look past a lamp falls with 1 / distance.
                    float r=length(i.shape.xy), x=saturate(r/i.shape.z);
                    float glow=(1-x*x)*(1-x*x)/(r+.30);
                    // The quad of a street lantern ends a third of its radius above the lamp. The glow is gone by then.
                    if(i.shape.w>.5) glow*=lerp(.16,1,smoothstep(-.10,.62,-i.shape.y/(r+.05)))*smoothstep(.33,.02,i.shape.y/i.shape.z);
                    [branch] if(_MidnightDetail>.5)
                    {
                        // Fade where a wall or a car stands inside the glow.
                        float scene=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.clipPos)),_ZBufferParams);
                        glow*=saturate((scene-i.light.a)*.55+.75);
                        [branch] if(i.lamp.w>0 && _HarbourScatter.x>0 && i.light.a<95)
                            glow+=lantern(i,scene)*(1-smoothstep(64,95,i.light.a))*saturate(1-x*x);
                    }
                    return half4(i.light.rgb*glow,0);
                }
                [branch] if(i.lamp.w>0) return half4(beamGlow(i),0);
                [branch] if(i.lamp.w<-1.5)
                {
                    // Five points around a stalk.
                    float2 q=i.shape.xy;
                    float g=atan2(q.x,q.y), r=length(q);
                    float edge=.34+.62*pow(abs(cos(g*2.5)),1.6)*lerp(1,.62,saturate(abs(g)*.42));
                    return half4(i.light*smoothstep(edge,edge-.12,r));
                }
                [branch] if(i.lamp.w<0)
                {
                    float round=saturate(1-dot(i.shape.xy,i.shape.xy));
                    float cloud=SAMPLE_TEXTURE2D(_MidnightVapour,sampler_LinearRepeat,i.shape.xy*i.lamp.xy+i.lamp.z*float2(.61,.37)).r;
                    float cover=round*round*(1.6-.6*round)*smoothstep(.18,.95,cloud*.75+round*.50);
                    // It thins out towards the water and towards anything that stands in it.
                    cover*=smoothstep(-.1,5.2,i.shape.z);
                    [branch] if(_MidnightDetail>.5)
                    {
                        float gap=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.clipPos)),_ZBufferParams)-i.shape.w;
                        cover*=smoothstep(-1,17,gap);
                    }
                    return half4(i.light*cover);
                }
                // Torn edges and fine threads, with a soft start above the road.
                float soft=saturate(1-dot(i.shape.xy,i.shape.xy));
                float2 mist=SAMPLE_TEXTURE2D(_MidnightVapour,sampler_LinearRepeat,i.shape.xy*i.lamp.xy+i.lamp.z*float2(.37,.71)).rg;
                soft*=smoothstep(.22,.90,mist.r*.80+soft*.46)*(.50+1.0*mist.g)*smoothstep(-.02,.30,i.shape.z);
                [branch] if(_MidnightDetail>.5)
                    soft*=saturate((LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.clipPos)),_ZBufferParams)-i.way.x)*1.6+.25);
                return half4(i.light*soft);
            }
            ENDHLSL
        }
    }
}
