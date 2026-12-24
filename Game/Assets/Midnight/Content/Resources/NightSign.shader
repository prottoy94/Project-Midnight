// Every mark in the interface. One mesh carries lettering, plates, arcs and lines, so a
// whole screen is a few draw calls. Distances are in pixels unless _Scale says otherwise.
Shader "Midnight/NightSign"
{
    Properties { _MainTex("Lettering",2D)="black" {} }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Clip;     // centre and half size in screen pixels
            float4 _Line;     // map line radius, pixels per unit, clip corner, fade
            float4 _Tint;     // replaces the colour of map lines when alpha is above zero

            struct Input
            {
                float3 vertex:POSITION;
                float4 colour:COLOR;
                float4 second:TEXCOORD2;
                float4 a:TEXCOORD0;
                float4 b:TEXCOORD1;
            };
            struct Mark
            {
                float4 vertex:SV_POSITION;
                float4 colour:COLOR0;
                float4 second:COLOR1;
                float4 a:TEXCOORD0;
                nointerpolation float4 b:TEXCOORD1;
                float2 at:TEXCOORD2;
            };
            Mark vert(Input v)
            {
                Mark o;
                o.vertex=UnityObjectToClipPos(float4(v.vertex,1));
                o.at=mul(unity_ObjectToWorld,float4(v.vertex,1)).xy;
                // The interface is drawn after the picture is encoded for the screen, so sRGB stays as it is.
                o.colour=v.colour;
                o.second=v.second;
                o.a=v.a;
                o.b=v.b;
                return o;
            }
            float plate(float2 p,float2 size,float r)
            {
                float2 q=abs(p)-size+r;
                return length(max(q,0))+min(max(q.x,q.y),0)-r;
            }
            float4 frag(Mark i):SV_Target
            {
                float4 c=i.colour;
                int kind=(int)(i.b.x+.5);
                float cover=1;
                if(kind==0)
                {
                    // Lettering stores the distance to the centre of the pen stroke.
                    float d=tex2Dlod(_MainTex,float4(i.a.xy,0,0)).r*i.b.z;
                    if(i.b.w>0) { float g=saturate(1-d/i.b.w);cover=g*g; }
                    else cover=saturate(.5-(d-i.b.y));
                }
                else if(kind==1)
                {
                    float d=plate(i.a.xy,i.a.zw,i.b.y);
                    cover=saturate(.5-d);
                    float rim=saturate(.5-(abs(d+i.b.z+i.b.w*.5)-i.b.w*.5))*(i.b.w>0)*i.second.a;
                    float total=rim+c.a*(1-rim);
                    c=float4((i.second.rgb*rim+c.rgb*c.a*(1-rim))/max(total,.001),total);
                }
                else if(kind==2)
                {
                    float g=saturate(1-max(plate(i.a.xy,i.a.zw,i.b.y),0)/i.b.z);
                    cover=g*g;
                }
                else if(kind==3)
                {
                    float r=length(i.a.xy);
                    float s,k;
                    sincos(i.a.z,s,k);
                    float2 p=float2(i.a.x*k+i.a.y*s,i.a.y*k-i.a.x*s);
                    float d=max(abs(r-i.b.y)-i.b.z,(abs(atan2(p.y,p.x))-i.a.w)*r);
                    cover=saturate(.5-d);
                }
                else if(kind==4)
                    cover=saturate(.5-(length(float2(max(abs(i.a.x)-i.a.z,0),i.a.y))-i.b.y));
                else if(kind==5)
                    c=lerp(c,i.second,saturate((i.b.y>0?i.a.y/i.a.w:i.a.x/i.a.z)*.5+.5));
                else if(kind==6)
                {
                    float d=length(float2(max(abs(i.a.x)-i.a.z,0),i.a.y))-_Line.x;
                    cover=saturate(.5-d*_Line.y);
                    if(_Tint.a>0) c=_Tint;
                    c.a*=_Line.w;
                }
                cover*=saturate(.5-plate(i.at-_Clip.xy,_Clip.zw,_Line.z));
                c.a*=cover;
                clip(c.a-.002);
                return c;
            }
            ENDHLSL
        }
    }
}
