Shader "Wizarder/GlassmereWater"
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
                float4 pos:SV_POSITION;
                float3 p:TEXCOORD0;
                float eyeZ:TEXCOORD1;
                float lake:TEXCOORD2;
            };
            Surface vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                Surface o;
                o.p=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.p);
                o.eyeZ=o.pos.w;
                o.lake=uv.x;
                return o;
            }
            float linearDepth(float2 uv)
            {
                return LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
            }
            float2 wave(float2 d,float t,float w)
            {
                float r=max(.03,length(d));
                float front=r-1.74*t;
                return d/r*w*sin(front*21)*exp(-4.5*abs(front)-1.31*max(0,t));
            }
            // Ray march the opaque depth buffer, then refine the first hit
            // against the silhouette. No reflection camera or second scene.
            float3 reflection(float3 world,float3 ray,float3 sky)
            {
                float4 origin=TransformWorldToHClip(world+float3(0,.041,0));
                float4 delta=mul(UNITY_MATRIX_VP,float4(ray,0));
                float low=0,high=.28;
                float2 uv=.5;
                float confidence=0;
                [loop] for(int k=0;k<17;k++)
                {
                    float4 p=ComputeScreenPos(origin+delta*high);
                    if(p.w<.13)break;
                    uv=p.xy/p.w;
                    if(any(abs(uv-.5)>.5))break;
                    float d=linearDepth(uv);
                    if(p.w>=d)
                    {
                        float tolerance=.153+(high-low)*.18;
                        [unroll] for(int j=0;j<4;j++)
                        {
                            float t=.5*(high+low);
                            float4 probe=ComputeScreenPos(origin+delta*t);
                            float2 q=probe.xy/probe.w;
                            if(probe.w>=linearDepth(q))high=t;
                            else low=t;
                        }
                        float4 hit=ComputeScreenPos(origin+delta*high);
                        uv=hit.xy/hit.w;
                        confidence=1-smoothstep(tolerance,2*tolerance,hit.w-linearDepth(uv));
                        confidence*=smoothstep(.02,.29,high);
                        break;
                    }
                    low=high;
                    high=1.463*high+.42;
                }
                // The mountain skyline often extends beyond the screen.
                // A far projection catches this outline without reflecting
                // unrelated objects where the ray has left the viewport.
                float4 farSky=ComputeScreenPos(origin+delta*520);
                float2 farUV=farSky.xy/max(.001,farSky.w);
                float2 sampleUV=lerp(farUV,uv,step(.01,confidence));
                float edge=saturate(13*(.5-max(abs(sampleUV.x-.5),abs(sampleUV.y-.5))));
                float distant=smoothstep(124,328,linearDepth(saturate(farUV)));
                float weight=lerp(.81*distant,confidence,step(.01,confidence));
                return lerp(sky,SampleSceneColor(saturate(sampleUV)),weight*edge);
            }
            float4 frag(Surface i):SV_Target
            {
                clip(1.36-i.lake);
                float3 eye=_WorldSpaceCameraPos;
                float3 view=normalize(eye-i.p);
                float t=_Time.y;
                float2 p=i.p.xz;
                float2 uv=GetNormalizedScreenSpaceUV(i.pos);
                float depth=max(0,linearDepth(uv)-i.eyeZ);
                float thickness=depth*max(.106,abs(view.y));
                float2 drift=_Road_nor_gl.Sample(sampler_TrilinearRepeat,p*.251+t*float2(.023,.013)).rg;
                drift+=_Road_nor_gl.Sample(sampler_TrilinearRepeat,p.yx*.429+t*float2(-.019,.036)).gr;
                float2 waves=(drift-1)*.044+.003*sin(float2(.5*p.x+2.2*p.y,1.43*p.x-.6*p.y)+t);
                [unroll] for(int k=0;k<5;k++)
                    waves+=wave(p-_ReedStep[k].xy,t-_ReedStep[k].z,_ReedStep[k].w);
                float2 focus=p-_OrraCast.xz;
                waves+=.21*saturate(_OrraCast.w*.12)*saturate(1-length(focus)*.163)
                    *cos(length(focus)*9-t*8)*focus/max(.2,length(focus));
                float3 normal=normalize(float3(waves.x,1,waves.y));
                float3 ray=reflect(-view,normal);
                float3 mist=Horizon(eye);
                float3 sun=normalize(float3(.38,.77,1));
                float day=Sunlight(eye);
                float3 sky=lerp(mist,float3(.136,.299,.493),smoothstep(-.07,.78,ray.y));
                float3 mirror=reflection(i.p,ray,sky);
                float2 refractUV=saturate(uv+.136*waves*saturate(thickness*4));
                refractUV=lerp(uv,refractUV,smoothstep(0,.187,linearDepth(refractUV)-i.eyeZ));
                float3 floorColour=SampleSceneColor(refractUV);
                float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p))*CloudShadow(i.p);
                float3 glacial=lerp(float3(.044,.261,.319),float3(.006,.049,.119),smoothstep(.013,.93,thickness));
                float3 floorLight=lerp(floorColour*float3(.49,.823,.85),glacial*(.57+.43*shadow),
                    smoothstep(0,.71,thickness)*.78+.15);
                // Broken shafts of light on the bottom. Fade them under
                // grazing views so the reflected skyline stays legible.
                float2 current=p+.19*sin(p.yx*1.87+t*.637)+.56*(drift-1);
                float3 rings=sin(float3(dot(current,float2(4.72,-2.349)),
                    dot(current,float2(1.84,5.589)),dot(current,float2(-4.89,-3.25)))+t*float3(.393,-.557,.284));
                float net=pow(saturate(1-abs(rings.x+rings.y+.41*rings.z)),9);
                floorLight+=float3(.104,.267,.316)*net*shadow*saturate(.71-thickness)*smoothstep(.024,.39,view.y);
                float rim=pow(1-saturate(dot(view,normal)),2.78);
                float3 water=lerp(floorLight,mirror*float3(.718,.893,.99),.239+.684*rim);
                float shore=(1-smoothstep(.006,.108,thickness))*smoothstep(.61,1.22,drift.x+drift.y-.71);
                water+=float3(.123,.183,.211)*shore;
                water+=float3(1.17,1.18,1.27)*pow(saturate(dot(ray,sun)),257)*shadow;
                water+=FireLight(i.p)*(.54+rim);
                float haze=RoadMist(eye,i.p,distance(i.p,eye),day);
                float fade=smoothstep(0,.073,depth);
                return float4(lerp(water,mist,haze)*(1-_Pressure.y),fade);
            }
            ENDHLSL
        }
    }
}
