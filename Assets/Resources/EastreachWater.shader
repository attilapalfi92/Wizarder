Shader "Wizarder/EastreachWater"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Marches.hlsl"
            Texture2D _Road_nor_gl;
            float4 _ReedStep[5], _Pressure;
            struct Surface
            {
                float4 clipPos:SV_POSITION;
                float3 p:TEXCOORD0;
                float shore:TEXCOORD1;
                float eyeZ:TEXCOORD2;
            };
            Surface vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                Surface o;
                o.p=TransformObjectToWorld(p);
                o.clipPos=TransformWorldToHClip(o.p);
                o.eyeZ=o.clipPos.w;
                o.shore=uv.x;
                return o;
            }
            float2 wave(float2 d,float t,float w)
            {
                float radius=max(.02,length(d));
                float front=radius-1.61*t;
                return d/radius*w*sin(front*28)*exp(-6*abs(front)-1.35*max(t,0));
            }
            float4 frag(Surface i):SV_Target
            {
                clip(1.14-i.shore);
                float t=_Time.y;
                float3 eye=_WorldSpaceCameraPos;
                float3 view=normalize(eye-i.p);
                float2 p=i.p.xz;
                float2 shimmer=_Road_nor_gl.Sample(sampler_TrilinearRepeat,p*.31+t*float2(.031,.015)).rg;
                shimmer+=_Road_nor_gl.Sample(sampler_TrilinearRepeat,p.yx*.52+t*float2(.024,-.023)).gr;
                shimmer=(shimmer-1)*.113+.012*sin(float2(p.x+4*p.y,3*p.x-p.y)+t*2);
                [unroll] for(int k=0;k<5;k++)
                    shimmer+=wave(p-_ReedStep[k].xy,t-_ReedStep[k].z,_ReedStep[k].w);
                float2 focus=p-_OrraCast.xz;
                shimmer+=.18*saturate(_OrraCast.w*.12)*saturate(1-length(focus)*.16)
                    *cos(length(focus)*11-t*9)*focus/max(.2,length(focus));
                float3 normal=normalize(float3(shimmer.x,1,shimmer.y));
                float3 ray=reflect(-view,normal);
                float rim=pow(1-saturate(dot(view,normal)),3.2);
                float2 uv=GetNormalizedScreenSpaceUV(i.clipPos);
                float nearest=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
                float waterDepth=max(0,nearest-i.eyeZ);
                float depth=saturate(waterDepth*max(.096,abs(view.y)));
                float3 bed=SampleSceneColor(saturate(uv+.043*shimmer*saturate(depth*3)));
                float3 mist=Horizon(eye);
                float4 source=ComputeScreenPos(TransformWorldToHClip(i.p+ray*14));
                float2 reflection=source.xy/max(.001,source.w);
                float visible=saturate(7*(.5-max(abs(reflection.x-.5),abs(reflection.y-.5))));
                float3 mirror=lerp(mist*float3(.63,1.01,1.21),
                    SampleSceneColor(saturate(reflection)),.84*visible);

                // A bright shelf of lime turns blue green over the source.
                float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
                float day=Sunlight(eye);
                float light=(.49+.51*shade)*(.51+.49*day);
                // Like Glassmere, use three oblique wave fronts. Disturb
                // them with the wizard's wake and fade them at a grazing
                // angle, where the reflected shore carries the silhouette.
                float2 current=p+.217*sin(p.yx*1.73+t*.579)+4.4*shimmer;
                float3 fronts=sin(float3(dot(current,float2(4.87,-2.41)),
                    dot(current,float2(1.77,6.12)),dot(current,float2(-5.11,-3.089)))+
                    t*float3(.414,-.621,.237));
                float lace=pow(saturate(1-abs(fronts.x+fronts.y+.63*fronts.z)),7);
                lace*=smoothstep(.023,.44,view.y)*(1-smoothstep(14,42,distance(i.p,eye)));
                float3 salt=lerp(float3(.081,.536,.389),float3(.003,.137,.166),depth);
                float3 pool=lerp(bed*float3(.58,.96,.81),salt*light,saturate(.46+depth*.51));
                pool+=float3(.108,.219,.168)*lace*light*(1-.89*depth);
                float3 glass=mirror*float3(.64,.92,.97);
                pool=lerp(pool,glass,.118+.61*rim);
                pool+=float3(1.3,1.1,.83)*pow(saturate(dot(ray,normalize(float3(.38,.77,1)))),186)*light;
                pool+=FireLight(i.p)*(.4+rim);
                float dist=distance(i.p,eye);
                float haze=RoadMist(eye,i.p,dist,day)*lerp(.79,1,smoothstep(49,109,dist));
                return float4(lerp(pool,mist,haze)*(1-_Pressure.y),smoothstep(0,.096,waterDepth));
            }
            ENDHLSL
        }
    }
}
