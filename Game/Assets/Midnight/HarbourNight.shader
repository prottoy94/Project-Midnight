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
            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };
            Varyings Vert(float3 pos : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.world = TransformObjectToWorld(pos);
                o.clipPos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                return o;
            }
            float hash(float2 p)
            {
                float3 v=frac(p.xyx * float3(.1031,.1030,.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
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
                if (_Kind==1) // office windows, generated in metres so floors align across batches
                {
                    float2 tile=float2(dot(p.xz,float2(n.z,-n.x))*.43,p.y*.32);
                    float2 uv=abs(frac(tile)-.5);
                    float light=hash(floor(tile)+floor(p.xz*.001));
                    float mask=(1-smoothstep(.29,.34,uv.x))*(1-smoothstep(.19,.23,uv.y));
                    c*=.55+.23*n.x+.25*saturate(p.y/25);
                    float3 windows=lerp(float3(.10,.39,.58),float3(.96,.47,.18),step(.91,light));
                    c+=windows*mask*smoothstep(.65,.95,light)*.55*saturate((p.y-3)*.3)*saturate(1-dist/210);
                }
                if (_Kind==2) // clear coat
                {
                    float3 refl=reflect(-v,n);
                    float sky=saturate(refl.y*1.8+.4);
                    c*=.46+.53*saturate(n.y)+.17*n.x;
                    c+=float3(.06,.11,.20)*sky*(.28+rim*rim);
                    float stripe=1-smoothstep(.025,.08,abs(refl.y-.21));
                    c+=lerp(float3(.02,.30,.36),float3(.46,.02,.08),.5+.5*refl.x)*stripe;
                }
                if (_Kind==3) // wet quay, with a broken reflection of the alternating shopfronts
                {
                    float grain=hash(floor(p.xz*float2(22,8)));
                    float ripple=hash(floor(p.xz*float2(2,17)));
                    float lane=p.x-1380.25;
                    float z=p.z+115.74;
                    float cast=z+(lane+16.4)*v.z/(abs(v.x)+.42)*.19;
                    float panel=(cast+175+(ripple-.5)*1.7)/20;
                    float3 neon=lerp(float3(.01,.52,.64),float3(.8,.016,.15),step(.5,frac((panel+.5)*.5)));
                    float beam=1-smoothstep(.1,.43,abs(frac(panel+.5)-.5));
                    float fade=saturate(1-abs(lane+8)*.067)*smoothstep(12,19,abs(z));
                    c=c*(.54+grain*.27)+float3(.024,.047,.092)*pow(rim,6);
                    c+=neon*fade*fade*beam*(.08+.68*ripple*ripple);
                    c+=float3(.85,.04,.125)*smoothstep(7,10,lane)*(.01+.13*grain);
                }
                if (_Kind==4) // blue safety glass
                {
                    float3 r=reflect(-v,n);
                    float band=1-smoothstep(.01,.075,abs(r.y-.31));
                    c=c*(.42+.76*saturate(r.y)) + float3(.07,.18,.32)*(rim*rim+.62*band);
                }
                if ((_Kind==5 || _Kind==3) && _MidnightFootprint.w>0)
                {
                    float3 delta=p-_MidnightFootprint.xyz;
                    float3 f=_MidnightDirection.xyz;
                    float2 q=abs(float2(dot(delta.xz,float2(f.z,-f.x)),dot(delta,f)));
                    float depth=abs(delta.y-f.y*dot(delta,f));
                    float contact=1-smoothstep(.5,1.18,depth);
                    float2 edge=q-float2(_MidnightDirection.w,_MidnightFootprint.w-.35);
                    float d=length(max(edge,0))+min(0,max(edge.x,edge.y));
                    c*=1-.84*contact*(1-smoothstep(-.16,.52,d));
                    c+=_MidnightLight.rgb*contact*.66*exp2(-4.6*abs(d-.06));
                }
                return half4(lerp(c,float3(.013,.018,.058),smoothstep(40,430,dist)*.95),1);
            }
            ENDHLSL
        }
    }
}
