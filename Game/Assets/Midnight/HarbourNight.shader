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
            };
            Varyings Vert(float3 pos : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.world = TransformObjectToWorld(pos);
                o.clipPos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.road=uv;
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
                float2 plane=view.xz/(.14+abs(view.y));
                float clouds=noise(plane*1.5)+.46*noise(plane*4.3);
                float3 base=lerp(float3(.122,.084,.234),float3(.008,.014,.061),smoothstep(.015,.48,view.y));
                base+=float3(.065,.026,.071)*clouds*(1-smoothstep(.16,.72,view.y));
                float moon=distance(view,normalize(float3(.34,.29,1)));
                base+=float3(.82,.93,1)*(1-smoothstep(.032,.033,moon)) + float3(.23,.26,.45)*exp(-12*moon);
                return base+step(.998,hash(floor(plane*183)))*.23*saturate(view.y*3);
            }
            float shadow(float3 p,float4 pos)
            {
                float3 rel=p-pos.xyz;
                if(abs(rel.y)>1.4 || dot(rel.xz,rel.xz)>9) return 0;
                float2 f=float2(sin(pos.w),cos(pos.w));
                float2 q=abs(float2(dot(rel.xz,f),dot(rel.xz,float2(f.y,-f.x))));
                return .78*(1-smoothstep(.86,1.29,max(q.x*.46,q.y)));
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
                base+=signColor*sheen*sheen*(.065+.18*shine+.115*streak)*(.68+.64*dry+grain*.45);
                base+=float3(.058,.082,.142)*pow(fade,5);
                if(tunnel) base+=float3(.2,.12,.034)*pow(abs(cos(z*.087)),8)*.42;
                if(_Kind==5)
                {
                    base+=float3(.032,.06,.11)*pow(abs(sin((p.x+p.z)*.2)),6)*dry;
                    float2 grid=abs(frac(p.xz*.43)-.5);
                    base*=.78+.22*smoothstep(.0,.012,min(grid.x,grid.y));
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
                if (_Kind==1)
                {
                    float2 tile=float2(dot(p.xz,float2(n.z,-n.x))*.35,p.y*.318);
                    float2 uv=abs(frac(tile)-.5);
                    float lit=hash(floor(tile)+floor(p.xz*.001));
                    float mask=(1-smoothstep(.31,.37,uv.x))*(1-smoothstep(.19,.26,uv.y));
                    float floorBand=step(.84,frac(p.y*.318));
                    float stripe=step(.472,uv.x);
                    c*=.5+.22*n.x+.22*saturate(p.y/40)-.24*floorBand-.18*stripe;
                    float3 windows=lerp(float3(.19,.52,.84),float3(.97,.58,.265),step(.77,lit));
                    c+=windows*mask*(.035+.57*smoothstep(.55,.97,lit))*saturate((p.y-3)*.28);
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
                if (_Kind==5 || (_Kind>=10 && _Kind<=15)) c=street(p,v,i.road,c,dist);
                if (_Kind==6) c=c*1.38+.038;
                if (_Kind==7)
                {
                    float a=dot(p.xz,float2(n.z,-n.x));
                    float rib=step(.065,frac(a*.85))*step(.082,frac(p.y*.78));
                    c=c*(.33+rib*.91)+.026;
                }
                if (_Kind==8)
                {
                    float a=sin(p.z*7+p.x*.28+_Time.y*(1-_MidnightStill));
                    float w=pow(abs(cos(p.x*.026+a*.36)),10);
                    c+=float3(.21,.18,.25)*w*(.54+hash(floor(p.xz*4)));
                }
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
                float3 haze=lerp(float3(.054,.068,.157),float3(.183,.097,.22),saturate(-v.y*2));
                float fog=.69*smoothstep(24,445,dist)+.30*smoothstep(380,1450,dist);
                float fadeOut=smoothstep(_ProjectionParams.z*.66,_ProjectionParams.z*.96,dist);
                if(fadeOut>0) haze=lerp(haze,sky(-v),fadeOut);
                return half4(lerp(c,haze,max(fog,fadeOut)),1);
            }
            ENDHLSL
        }
    }
}
