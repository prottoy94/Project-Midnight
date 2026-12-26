// Motion blur of the High preset. SpeedBlur.cs says how the camera and the cars moved while
// the shutter was open. The first pass finds the path of every pixel, the second follows it.
Shader "Midnight/NightSpeed"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off Blend Off
        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
        ENDHLSL
        Pass
        {
            Name "Paths"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            TEXTURE2D_X_FLOAT(_SpeedDepth);
            float4x4 _SpeedBack;     // where a point stood in this picture when the shutter opened
            float4 _SpeedCars[4];    // travel of each car meanwhile, 1 when it is there
            float4 _MidnightFootprint,_MidnightDirection,_PaceA,_PaceB,_PaceC,_PaceSpan[3];
            float2 Frag(Varyings i) : SV_Target
            {
                float2 uv=i.texcoord;
                float depth=SAMPLE_TEXTURE2D_X_LOD(_SpeedDepth,sampler_PointClamp,uv,0).r;
                float3 p=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP),was=p;
                float4 cars[4]={_MidnightFootprint,_PaceA,_PaceB,_PaceC};
                for(int c=0;c<4;c++)
                {
                    float3 rel=p-cars[c].xyz;
                    // Traffic comes in every size. The racing cars are close enough to each other for one box.
                    float3 span=c==0?(float3)0:_PaceSpan[max(c,1)-1].xyz;
                    if(_SpeedCars[c].w<.5 || dot(rel,rel)>12+(span.z>0?dot(span,span)*2.2:0)) continue;
                    float3 box=span.z>0?float3(span.x+.22,2*span.y+.1,span.z+.3):float3(1.14,1.5,2.55);
                    float3 f=c==0?_MidnightDirection.xyz:float3(sin(cars[c].w),0,cos(cars[c].w));
                    float3 side=normalize(float3(f.z,0,-f.x)+float3(.0001,0,0));
                    float up=dot(rel,cross(f,side));
                    if(abs(dot(rel,f))<box.z && abs(dot(rel,side))<box.x && up>-.34 && up<box.y) { was=p-_SpeedCars[c].xyz;break; }
                }
                was=mul(_SpeedBack,float4(was,1)).xyz;
                float4 clip=mul(UNITY_MATRIX_VP,float4(was,1));
                if(clip.w<.05) return 0;
                float2 path=uv-ComputeNormalizedDeviceCoordinates(was,UNITY_MATRIX_VP);
                // The longest streak is a twentieth of the picture height.
                float2 tall=path*float2(_ScreenParams.x/_ScreenParams.y,1);
                return path*min(1,.05/max(length(tall),.00001));
            }
            ENDHLSL
        }
        Pass
        {
            Name "Streaks"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            TEXTURE2D_X(_SpeedPaths);
            float4 Frag(Varyings i) : SV_Target
            {
                float2 uv=i.texcoord,size=_BlitTexture_TexelSize.zw;
                float4 here=SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,uv,0);
                float2 path=SAMPLE_TEXTURE2D_X_LOD(_SpeedPaths,sampler_PointClamp,uv,0).xy;
                float reach=length(path*size);
                if(reach<1) return here;
                float shift=InterleavedGradientNoise(i.positionCS.xy,0)-.5;
                float3 sum=here.rgb;
                float total=1;
                for(int k=0;k<8;k++)
                {
                    float t=(k+.5+shift)/8-.5;
                    float2 at=uv+path*t;
                    // Something that stands still in the picture, such as your own car, leaves no streak.
                    float2 other=SAMPLE_TEXTURE2D_X_LOD(_SpeedPaths,sampler_PointClamp,at,0).xy;
                    float w=saturate(length(other*size)*.6/max(abs(t)*reach,.5));
                    if(any(at!=saturate(at))) w=0;
                    sum+=SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,at,0).rgb*w;
                    total+=w;
                }
                return float4(sum/total,here.a);
            }
            ENDHLSL
        }
    }
}
