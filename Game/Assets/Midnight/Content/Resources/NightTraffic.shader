// The light that traffic gives off: lamp flares, headlight pools and streaks on the road, and
// the shadow under every vehicle. TrafficLights.cs places the quads. The vehicles nearest to the
// camera leave their pools and shadows to the road shader, which draws them exactly.
Shader "Midnight/NightTraffic"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Traffic"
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

            struct Input
            {
                float3 at : POSITION;
                float4 shape : TEXCOORD0; // corner or metres, size, part: 0 flare, 1 indicator, 2 pool, 3 shadow, 4 tail light on the road, 5 streak
                float4 tone : TEXCOORD1;
                float4 way : TEXCOORD2;   // heading, random number
            };
            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float4 shape : TEXCOORD0;
                float4 tone : TEXCOORD1;
                float3 world : TEXCOORD2;
            };

            // Ground quads lie a few centimetres over the road. Their depth is judged a little nearer,
            // so a crest or a dip does not swallow them.
            float4 onRoad(float3 p,float dist)
            {
                float4 c=TransformWorldToHClip(p), near=TransformWorldToHClip(p+(GetCameraPositionWS()-p)*min(.03,1.2/max(dist,1)));
                c.z=near.z/near.w*c.w;
                return c;
            }

            Varyings Vert(Input v)
            {
                Varyings o;
                o.clipPos=float4(2,2,2,1);
                o.shape=v.shape;
                o.tone=v.tone;
                o.world=v.at;
                float3 eye=GetCameraPositionWS(), to=v.at-eye;
                float dist=max(length(to),.1), air=airThrough(v.at,dist);
                int part=(int)round(v.shape.w);
                if(part<2)
                {
                    if(part==1) o.tone.rgb*=_MidnightStill>.5?.5:step(frac(_Time.y*1.45+v.way.w),.52);
                    float4 c=TransformWorldToHClip(v.at-to/dist*min(.5,dist*.1));
                    if(c.w<.3 || dot(o.tone.rgb,1)<.002) return o;
                    // A lamp far away never becomes smaller than a few pixels.
                    float tall=_ScaledScreenParams.y*.5, size=v.shape.z*abs(UNITY_MATRIX_P._m11)*tall/c.w;
                    size=max(size,2.5*tall/540);
                    c.xy+=v.shape.xy*size/(_ScaledScreenParams.xy*.5)*c.w;
                    o.clipPos=c;
                    o.tone.rgb*=air*lerp(1,.5,saturate(dist/420));
                    return o;
                }
                o.tone.rgb*=air;
                if(part==3) o.tone.a*=1-smoothstep(150,210,dist);
                if(part==5)
                {
                    // A lamp mirrored by a wet street: a long streak from under the lamp towards the eye.
                    float h=v.shape.z,over=eye.y-(v.at.y-h);
                    float2 flat0=eye.xz-v.at.xz;
                    float far=length(flat0);
                    if(_MidnightWet<.05 || over<.25 || far<3) return o;
                    flat0/=far;
                    float middle=far*h/(h+over),first=middle*.12,last=min(middle+(far-middle)*.62,middle*3.6+2);
                    float s=lerp(first,last,v.shape.y*.5+.5),wide=.20+min(.85,far*.0085);
                    float2 side=float2(-flat0.y,flat0.x);
                    float grade=dot(flat0,v.way.xz)*v.way.y/max(.2,dot(v.way.xz,v.way.xz));
                    float3 p=float3(v.at.x,v.at.y-h+.035,v.at.z);
                    p.xz+=flat0*s+side*(v.shape.x*wide);
                    p.y+=grade*s;
                    // Water mirrors far more at a flat angle.
                    float cosine=over/length(float2(over,far-middle));
                    float mirror=.03+.97*pow(1-cosine,5);
                    o.tone.rgb*=mirror*_MidnightWet*(covered(v.at)?.1:1);
                    o.shape=float4(v.shape.x,(s-middle)/(s<middle?middle*.62:(last-middle)*.55),far,5);
                    o.world=p;
                    o.clipPos=onRoad(p,dist);
                    return o;
                }
                o.clipPos=onRoad(v.at,dist);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                int part=(int)round(i.shape.w);
                [branch] if(part<2)
                {
                    float r=dot(i.shape.xy,i.shape.xy);
                    if(r>1) return 0;
                    float soft=1-r;
                    return half4(i.tone.rgb*(exp(-r*22)+.13*soft*soft*soft),0);
                }
                [branch] if(part==2)
                {
                    // The same beam as headlight() in NightLight.hlsl, seen on asphalt.
                    float across=max(0,abs(i.shape.x)-.5),along=max(i.shape.y,.12),width=.42+.27*along;
                    float beam=exp2(-1.9*across*across/(width*width))*smoothstep(-.62,-.13,-.62/along);
                    beam*=(.17+.83*.62/length(float2(along,.62)))/(1+.0105*along*along)*smoothstep(33,14,along);
                    return half4(i.tone.rgb*beam*(.62+.76*noise(i.world.xz*2.7)),0);
                }
                [branch] if(part==3)
                {
                    float2 edge=abs(i.shape.xy)-i.tone.xy;
                    float d=length(max(edge,0))+min(0,max(edge.x,edge.y));
                    return half4(0,0,0,i.tone.a*(1-smoothstep(-.42,.36,d)));
                }
                [branch] if(part==4)
                {
                    float spread=.5+.5*i.shape.y,off=max(0,abs(i.shape.x)-i.shape.z);
                    return half4(i.tone.rgb*exp2(-2.2*off*off/(spread*spread))*exp2(-i.shape.y*1.1)*smoothstep(0,.12,i.shape.y),0);
                }
                float x=i.shape.x,y=i.shape.y;
                float ripple=.45+1.1*noise(i.world.xz*float2(3.1,2.3));
                return half4(i.tone.rgb*exp(-x*x*3.4)*saturate(1-x*x)*exp(-y*y*1.4)*ripple,0);
            }
            ENDHLSL
        }
    }
}
