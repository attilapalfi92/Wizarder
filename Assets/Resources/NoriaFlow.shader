Shader "Wizarder/NoriaFlow"
{
    Properties
    {
        [HideInInspector] _Well("Pool",Vector) = (-7.59,7.72,.094,.148)
        [HideInInspector] _Tray("Fall",Vector) = (6.659,.021,1.18,24.8)
        [HideInInspector] _Gear("Rotor",Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-42" "DisableBatching"="True" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Marches.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Well,_Tray,_Gear;
            CBUFFER_END
            #include "WaterWakes.hlsl"
            float4 _Pressure;
            struct V
            {
                float4 pos:SV_POSITION;
                float4 color:COLOR;
                float3 wet:TEXCOORD0;
                float3 world:TEXCOORD1;
            };
            V vert(float3 code:POSITION,float4 seed:TEXCOORD0)
            {
                V o=(V)0;
                float side=code.y,t=code.z,angle=_Gear.x+seed.x+_Well.z;
                float clock=_Gear.y;
                float3 eye=_WorldSpaceCameraPos;
                float3 p=0;
                float3 adjustment=0;
                float alpha=0,shine=0;
                o.wet=float3(side,t,code.x);
                if(code.x<.5)
                {
                    // A cup tips over the lip as it crosses twelve o'clock.
                    // Each parcel leaves with the tangential speed it had
                    // at release. A lost tray sends it back to the spring.
                    float floorY=lerp(_Well.x,_Tray.x-.013,_Gear.z);
                    float age=t*lerp(1.76,.46,_Gear.z);
                    float2 dir=0;
                    float3 velocity=0;
                    [unroll] for(int stepIndex=0;stepIndex<3;stepIndex++)
                    {
                        float at=angle-_Well.w*age;
                        dir=float2(cos(at),sin(at));
                        p=float3(dir*(_Well.y-.049),-.963);
                        velocity=float3(-p.y*_Well.w,p.x*_Well.w,-lerp(2.65,1.58,_Gear.z));
                        age=t*max(0,velocity.y+sqrt(max(0,velocity.y*velocity.y+19.62*(p.y-floorY))))/9.81;
                    }
                    float opening=smoothstep(-.19,-.093,dir.x)*(1-smoothstep(.124,.211,dir.x))*step(.9,dir.y);
                    p+=age*velocity;
                    p.y-=4.905*age*age;
                    float wrinkle=sin(42*age-17*clock+seed.w*6);
                    p.x+=side*(.071+.071*opening+.042*t+.019*wrinkle)+.043*t*wrinkle;
                    p.z+=t*.079*sin(67*age+seed.y*3-11*clock);
                    shine=.45+.17*wrinkle+.23*t;
                    alpha=opening*.84;
                    o.wet.y=age;
                }
                else if(code.x<1.5)
                {
                    // Water retained on each ascending stave falls in beads
                    // whose start time and orbit are tied to that same cup.
                    float life=.87+seed.z*.93;
                    float age=life*frac(clock/life+seed.y);
                    float a=angle-_Well.w*age;
                    float2 axis=float2(cos(a),sin(a));
                    p=float3(axis*(_Well.y+.081),1.88*(seed.w-.5));
                    float3 v=float3(-p.y*_Well.w+.43*seed.w,p.x*_Well.w*.89,.8*(seed.w-.5));
                    bool splash=abs(seed.x)>7;
                    if(splash)
                    {
                        // One small crown of displaced water per paddle.
                        // Release the spray and rings on the same stroke.
                        float radius=_Well.y+.13;
                        float crossing=asin(clamp(_Well.x/radius,-1,1));
                        if(seed.x<0)crossing=-PI-crossing;
                        age=frac((_Gear.x+_Well.z-crossing)*18/PI-.134*seed.y)*PI/(18*_Well.w);
                        float end=sign(seed.x);
                        float bank=sign(seed.w-.5);
                        p=float3(radius*cos(crossing),_Well.x+.03,bank*(.49+.51*seed.z));
                        v=float3(end*(1.34*seed.y-.42),1.04+1.56*seed.z,bank*(.48+1.734*seed.w));
                    }
                    p+=age*v;
                    p.y-=4.905*age*age;
                    v.y-=9.81*age;
                    float3 look=SafeNormalize(eye-TransformObjectToWorld(p));
                    float3 across=SafeNormalize(cross(look,TransformObjectToWorldDir(v)));
                    float3 along=cross(across,look);
                    float width=(.014+.016*seed.y)*(splash?1.46:1);
                    adjustment=width*(side*across+(t*2-1)*along*(1+.173*length(v)));
                    shine=.81+.188*seed.z;
                    alpha=(splash?.88:smoothstep(.036,.21,axis.x))*smoothstep(_Well.x,_Well.x+.05,p.y);
                    o.wet.y=t*2-1;
                }
                else if(code.x<2.5)
                {
                    // Solve the two waterline crossings for the actual
                    // radius. Rings expand at the entry and exit separately.
                    float radius=_Well.y+.13;
                    float crossing=asin(clamp(_Well.x/radius,-1,1));
                    if(seed.x<0)crossing=-PI-crossing;
                    float count=abs(seed.x)-1+frac((_Gear.x+_Well.z-crossing)*18/PI);
                    float age=count*PI/(18*_Well.w);
                    float2 dir=float2(cos(2*PI*t),sin(2*PI*t));
                    float wave=.10+1.61*age+.094*side+.027*sin(12*PI*t+5*age);
                    p=float3(radius*cos(crossing),_Well.x+.018,0);
                    p.xz+=float2(wave,.87+wave*.91)*dir;
                    shine=.63+.21*cos(36*PI*t+clock);
                    alpha=.61*(1-smoothstep(.2,2.24,age));
                    o.wet.y=t*11+age*.46;
                }
                else
                {
                    // The fall of the shallow water exactly follows the
                    // sloping masonry. Distance increases toward the tower.
                    float along=t*20;
                    float width=lerp(2.612,.925,saturate(along/2.5));
                    float x=width*side;
                    float wave=sin(5*along-6.3*clock+1.23*x);
                    p=float3(x,_Tray.x-_Tray.y*(along+.109)+.009*wave,-_Tray.z-.109-along);
                    alpha=_Gear.w*.82;
                    shine=.176+.093*wave+.38*(1-smoothstep(.2,2.7,along));
                    o.wet.y=along;
                }
                float3 world=TransformObjectToWorld(p)+adjustment;
                float day=Sunlight(eye);
                float distanceToEye=distance(eye,world);
                float mist=RoadMist(eye,world,distanceToEye,day);
                float3 color=lerp(float3(.022,.356,.349),float3(.933,1.062,.988),saturate(shine));
                color*=lerp(float3(.28,.45,.62),float3(.95,1.026,.984),day);
                o.color=float4(lerp(color,Horizon(eye),mist),alpha*(1-smoothstep(61,170,distanceToEye)));
                o.pos=TransformWorldToHClip(world);
                o.world=world;
                o.color.a*=smoothstep(.16,.77,o.pos.w);
                return o;
            }

            float4 frag(V i):SV_Target
            {
                clip(i.color.a-.002);
                float alpha=i.color.a;
                float3 color=i.color.rgb;
                float2 uv=i.wet.xy;
                if(i.wet.z>.5 && i.wet.z<1.5)
                {
                    alpha*=1-smoothstep(.37,1,dot(uv,uv));
                }
                else
                {
                    float stream=i.wet.z<.5?1:0;
                    float depth=uv.y-_Gear.y*lerp(1.26,1,stream);
                    float2 flow=float2(uv.x*lerp(11,3.3,stream),depth*lerp(3.1,17,stream));
                    float detail=_DriftNoise.Sample(sampler_LinearRepeat,flow/256).r;
                    float bubble=_DriftNoise.Sample(sampler_LinearRepeat,(flow*float2(4,2.1)+1.4*detail)/256).r;
                    float ripple=sin(14.7*depth+6.64*detail+4.56*bubble);
                    float glint=smoothstep(.715,.968,.69*bubble+.31*detail+.19*ripple);
                    color+=glint*float3(.33,.44,.51)+.079*ripple;
                    if(i.wet.z<2.5)
                    {
                        float film=smoothstep(.15,.61,.59*detail+.41*bubble);
                        alpha*=film*(1-smoothstep(.32,1,abs(uv.x)+.33*detail-.21));
                    }
                    else
                    {
                        float foam=0;
                        float2 wake=WaterWakes(i.world,float2(detail,bubble),foam);
                        color+=float3(.771,.82,.848)*foam+.35*length(wake);
                        alpha*=saturate(.68+.32*bubble+.59*foam);
                    }
                }
                return float4(max(0,color)*(1-_Pressure.y),alpha);
            }
            ENDHLSL
        }
    }
}
