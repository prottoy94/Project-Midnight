// People on the great crossings. CityCrowd.cs sends one line of numbers for each of them. The
// body (CrowdShapes.cs) stands straight, and the vertex program lets it walk, dress and turn.
Shader "Midnight/Crowd"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "../../CityNoise.hlsl"
        struct Person { float3 at;float yaw,phase,swing,tall;uint flags,skin,hair,top,legs; };
        StructuredBuffer<Person> _People;
        struct Input
        {
            float3 pos : POSITION;
            float3 normal : NORMAL;
            float4 part : TEXCOORD0; // stuff, limb, share of the lower joint, flag
            uint id : SV_InstanceID;
        };
        struct Varyings
        {
            float4 clipPos : SV_POSITION;
            float3 world : TEXCOORD0;
            float3 normal : TEXCOORD1;
            float3 cloth : TEXCOORD2;
            float3 rest : TEXCOORD3;
            nointerpolation float3 what : TEXCOORD4; // stuff, limb, random number
        };
        // Positive angles lift something that hangs down to the front.
        void turn(inout float3 p,inout float3 n,float2 pivot,float angle)
        {
            float s,c;
            sincos(angle,s,c);
            float2 d=p.yz-pivot;
            p.yz=pivot+float2(d.x*c+d.y*s,d.y*c-d.x*s);
            n.yz=float2(n.y*c+n.z*s,n.z*c-n.y*s);
        }
        float3 tint(uint rgb)
        {
            float3 c=float3((rgb>>16)&255,(rgb>>8)&255,rgb&255)/255;
            return c*c;
        }
        Varyings Vert(Input v)
        {
            Varyings o;
            Person who=_People[v.id];
            float3 p=v.pos,n=v.normal;
            int stuff=(int)round(v.part.x), limb=(int)round(v.part.y);
            uint flag=(uint)round(v.part.w), wears=who.flags;
            float bend=v.part.z, seed=((wears>>16)&255)/255.0, seedB=frac(seed*61.7), seedC=frac(seed*17.3);
            bool shown=flag==0 || (wears&flag)!=0;
            float swing=who.swing, s=sin(who.phase);
            float calm=(1-saturate(swing*5))*(1-_MidnightStill);
            [branch] if(limb==1 || limb==2)
            {
                float side=limb==1?1:-1, thigh=swing*s*side;
                float lift=.5+.5*cos(who.phase+.45+(limb==1?0:3.14159));
                float knee=.03+1.62*swing*lift*lift;
                // The sole stays flat while it carries the body.
                if(p.y<.115 && bend>.9) turn(p,n,float2(.08,0),-(thigh-knee)*.72);
                turn(p,n,float2(.48,.006),-knee*bend);
                turn(p,n,float2(.92,0),thigh);
            }
            else if(limb==3 || limb==4)
            {
                float side=limb==3?-1:1;
                bool holds=limb==4 && (wears&(32|64))!=0;
                float arm=holds?.36+.05*swing*s:swing*.82*s*side+.03*calm*sin(_Time.y*.9+seed*40);
                float elbow=holds?1.72:.16+swing*.85+.25*seedB*(1-saturate(swing*5));
                turn(p,n,float2(1.12,0),elbow*bend);
                turn(p,n,float2(1.42,0),arm);
            }
            else if(limb==6)
            {
                // Coats and skirts give way to the knees.
                p.z+=(p.z>0?1:-1)*abs(s)*swing*.30*bend*(.4+abs(n.z)*.6);
            }
            if((limb==5 || limb==0 && p.y>1.5) && (wears&64)!=0) turn(p,n,float2(1.52,0),-.42*saturate((p.y-1.46)*20));
            if(limb!=1 && limb!=2)
            {
                float up=max(0,p.y-.95);
                p.z+=up*(.02+max(0,swing-.36)*.42)+calm*.010*up*sin(_Time.y*.7+seed*50);
                p.x+=up*calm*.016*sin(_Time.y*.43+seedB*50)*(limb==7?0:1);
            }
            // Broad and slim people. The hip sinks as far as the leg that stands is tilted.
            float broad=lerp(.92,1.12,seedC);
            if(limb!=7) p.xz*=lerp(1,broad,limb==5?.3:1);
            p.y-=.90*(1-cos(swing*s));
            p*=who.tall;
            float sy,cy;
            sincos(who.yaw,sy,cy);
            float3 world=who.at+float3(p.x*cy+p.z*sy,p.y,p.z*cy-p.x*sy);
            o.normal=float3(n.x*cy+n.z*sy,n.y,n.z*cy-n.x*sy);
            o.world=world;
            o.clipPos=shown?TransformWorldToHClip(world):float4(2,2,2,1);
            o.rest=v.pos;
            float3 c=tint(who.skin);
            if(stuff==1) c=tint(who.hair);
            else if(stuff==2) c=tint(who.top);
            else if(stuff==3)
            {
                c=tint(who.legs);
                if((wears&4)!=0 && v.pos.y<.62) c=seedB<.55?float3(.012,.012,.015):tint(who.skin);
            }
            else if(stuff==4) c=seedB<.62?float3(.012,.011,.011):seedB<.85?float3(.62,.61,.58):float3(.14,.07,.035);
            else if(stuff==5) c=seedC<.3?float3(.035,.036,.042):seedC<.5?float3(.20,.13,.075):seedC<.66?float3(.42,.36,.27):seedC<.8?float3(.075,.10,.17):seedC<.9?float3(.34,.045,.05):float3(.10,.13,.09);
            else if(stuff==6) c=seedB<.46?float3(.62,.66,.70):seedB<.72?float3(.016,.017,.021):seedB<.82?float3(.45,.05,.055):seedB<.91?float3(.06,.12,.30):float3(.55,.36,.08);
            else if(stuff==7) c=float3(.022,.023,.027);
            o.cloth=c;
            o.what=float3(stuff,limb,seed);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "People"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "../../NightLight.hlsl"
            half4 Frag(Varyings i) : SV_Target
            {
                float3 p=i.world,n=normalize(i.normal),v=GetCameraPositionWS()-p;
                float dist=length(v);
                v/=max(dist,.001);
                int stuff=(int)round(i.what.x),limb=(int)round(i.what.y);
                float seed=i.what.z;
                float3 c=i.cloth;
                float rough=.86,f0=.035;
                float3 glow=0;
                [branch] if(dist<26)
                {
                    float fine=1-smoothstep(9,26,dist);
                    float3 q=i.rest;
                    if(stuff==2 || stuff==3 || stuff==5)
                    {
                        // Folds and weave.
                        float fold=noise(float2(q.x*23+q.z*17,q.y*9+seed*31))*.7+noise(float2(q.x*61-q.z*49,q.y*31))*.3;
                        c*=1+(fold-.5)*.55*fine;
                    }
                    if(stuff==1)
                    {
                        // Strands from the crown down.
                        float around=atan2(q.x,q.z+.02);
                        float strand=noise(float2(around*19+seed*50,q.y*7))*.65+noise(float2(around*47,q.y*11+seed*9))*.35;
                        c*=1+(strand-.45)*1.1*fine;
                    }
                    if(limb==0 && stuff==2 && q.z>.03)
                    {
                        float open=(q.y-1.24)*.30;
                        if(frac(seed*7.7)<.5 && q.y>1.24 && abs(q.x)<open) c=lerp(c,frac(seed*13.1)<.6?float3(.55,.55,.53):float3(.05,.06,.09),fine);
                        else if(abs(q.x)<.0045) c*=1-.6*fine;
                    }
                    if(stuff==0 && limb==5 && q.z>.05)
                    {
                        // Just enough of a face: eyes, brows and a mouth.
                        float close=1-smoothstep(6,15,dist);
                        float2 e=float2(abs(q.x)-.030,q.y-1.640);
                        float eye=1-smoothstep(.7,1.1,length(e/float2(.0125,.0058)));
                        float brow=1-smoothstep(.7,1.2,length((e-float2(.002,.0165+.12*e.x))/float2(.017,.0032)));
                        float mouth=1-smoothstep(.6,1.2,length(float2(q.x,q.y-1.578)/float2(.021,.0052)));
                        c=lerp(c,float3(.018,.013,.011),max(eye,brow*.75)*close);
                        c=lerp(c,c*float3(.62,.34,.32),mouth*close);
                        c*=1-.25*close*(1-smoothstep(.4,1.6,length((e+float2(0,.002))/float2(.022,.016))))*(1-eye);
                    }
                }
                if(stuff==1) { rough=.46;f0=.05; }
                else if(stuff==0) { rough=.60;c*=.92; }
                else if(stuff==4 || stuff==7) { rough=.42;f0=.045; }
                else if(stuff==6)
                {
                    rough=lerp(.55,.24,saturate(_MidnightRain.x*2));
                    // Clear plastic lets the street shine through.
                    if(c.r>.6 && c.b>.68) glow=skyGlow(-v)*.5;
                }
                float ao=occlusion(i.clipPos);
                Illumination lamps=cityLight(p,n,v,rough,f0,false);
                // Close to the ground there is less light, and legs shade each other.
                float low=lerp(.62,1,saturate(i.rest.y*1.1));
                float3 o=c*(ambient(n)*ao*low+lamps.diffuse*lerp(1,ao,.55)*low+headlights(p,n));
                o+=lamps.gloss*lerp(1,ao,.5)*(stuff==2 || stuff==3?.45:1);
                // Light from behind catches the edge of hair and cloth.
                float rim=pow(1-saturate(dot(n,v)),4);
                o+=(c*.6+.02)*lamps.diffuse*rim*.55;
                o+=glow*c;
                float fog=1-airThrough(p,dist);
                return half4(lerp(o,haze(-v),fog),1);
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
            float FragDepth(Varyings i) : SV_Target { return i.clipPos.z; }
            ENDHLSL
        }
    }
}
