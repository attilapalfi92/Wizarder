Shader "Wizarder/WaterSpray"
{
    Properties { [HideInInspector] _WaterSlot ("Event", Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "DisableBatching"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Marches.hlsl"
            #include "WaterWakes.hlsl"
            float4 _Pressure;
            CBUFFER_START(UnityPerMaterial)
                float _WaterSlot;
            CBUFFER_END
            struct V
            {
                float4 pos:SV_POSITION;
                float3 sheet:TEXCOORD0;
                float3 flow:TEXCOORD1;
                float4 color:COLOR0;
            };
            V vert(float3 p:POSITION,float4 seedData:TEXCOORD0)
            {
                V o=(V)0;
                int k=(int)_WaterSlot;
                float4 wave=_ReedStep[k];
                float4 band=_WaterRing[k];
                float power=wave.w;
                float3 origin=float3(wave.x,band.x,wave.y);
                float3 eye=_WorldSpaceCameraPos;
                float age=_Time.y-wave.z;
                if(power<.01 || age<0 || age>2.1)
                {
                    o.pos=float4(0,0,-2,1);
                    return o;
                }
                float rotation=band.w;
                float2 dir=mul(float2x2(cos(rotation),-sin(rotation),sin(rotation),cos(rotation)),p.xz);
                float3 radius=float3(dir.x,0,dir.y);
                float3 up=float3(0,1,0);
                float3 world=origin;
                float opacity,gleam;
                if(p.y<1.5)
                {
                    // A low, scalloped curtain opens first. The centre
                    // rebounds after the cavity left by the spell closes.
                    float inner=p.y;
                    float t=max(0,age-inner*(.043+.033*power));
                    float heave=sin(31.416*seedData.x+3.19*band.w+.9*inner);
                    float speed=(1.43+2.39*power)*(.47+.67*seedData.z+.061*heave)*(.92+.13*inner);
                    float height=t*(speed-8.75*t);
                    float q=seedData.y;
                    float lip=band.z*(1-exp(-24*t));
                    float span=t*(.87+.94*power)*(.77+.33*seedData.w);
                    float fold=sin(147.65*seedData.x-3.11*q+9.86*t);
                    float phase=8.75*t/max(.01,speed);
                    float edge=lip+span*(.15+.88*q*q+.11*q*fold+.27*q*phase);
                    float core=(.74*lip+.15*span)*(1.04-.59*q+.12*q*fold);
                    world+=radius*lerp(edge,core,inner);
                    world+=float3(-dir.y,0,dir.x)*span*(.094*fold+.053*seedData.z)*q;
                    world.y+=max(0,height)*q*(1+.072*fold)+.006;
                    opacity=smoothstep(.007,.069,height)*(1-smoothstep(.44,.91,phase));
                    opacity*=.63+.27*q+.091*seedData.w;
                    gleam=.031+.49*q+.076*fold;
                    o.sheet=float3(seedData.x,seedData.y,inner);
                    o.flow=float3(t,phase,band.w);
                }
                else
                {
                    // Launch the tips on separate ballistic arcs. Orient
                    // each droplet with the current velocity, so it rounds
                    // at its apex and lengthens as it falls.
                    float seed=seedData.z,reach=seedData.w;
                    float t=max(0,age-seed*.108);
                    float speed=(1.84+2.82*power)*(.307+.88*reach);
                    // The low droplets peel out sideways from the rim.
                    // A small tangential speed carries them across one
                    // another instead of drawing radial spokes.
                    float spread=(.74+1.12*power)*(.57+.68*seed+.33*(1-reach));
                    float spin=.429*(frac(6.71*seed+8.46*reach)-.5);
                    float3 drift=(radius+float3(-dir.y,0,dir.x)*spin)*spread;
                    float height=t*(speed-8.75*t);
                    world+=radius*band.z*(.19+.73*seed)+t*drift+up*height;
                    float3 velocity=drift+up*(speed-17.5*t);
                    float3 view=SafeNormalize(eye-world);
                    float3 across=SafeNormalize(cross(view,velocity));
                    float3 along=cross(across,view);
                    float width=(.0047+.0098*sqrt(power))*(.28+.91*seed);
                    world+=width*(across*seedData.x+along*seedData.y*(1+.243*length(velocity)));
                    float count=.14+.26*power;
                    opacity=smoothstep(0,.041,height)*step(frac(5.17*seed+3.61*reach),count);
                    gleam=.75+.39*seed;
                    o.sheet=float3(seedData.xy,2);
                }
                float day=Sunlight(eye);
                float3 water=origin.y<0?float3(.083,.241,.137):
                    origin.x>336?float3(.031,.403,.394):float3(.046,.193,.316);
                float3 color=lerp(water,float3(.904,.997,1.04),saturate(gleam));
                float3 shade=lerp(float3(.33,.52,.72),float3(1.13,1.11,1.07),day);
                float d=distance(eye,origin);
                float haze=RoadMist(eye,origin,d,day);
                o.color=float4(lerp(color*shade,Horizon(eye),haze),opacity*(1-haze));
                o.pos=TransformWorldToHClip(world);
                o.color.a*=smoothstep(.17,.77,o.pos.w);
                return o;
            }
            float4 frag(V i):SV_Target
            {
                float alpha=i.color.a;
                if(i.sheet.z>1.5)
                {
                    alpha*=1-smoothstep(.42,1,dot(i.sheet.xy,i.sheet.xy));
                }
                else
                {
                    // Stretched membranes open first along the thinner
                    // ridges. Smaller beads separate from the frayed lip.
                    float h=i.sheet.y;
                    float2 uv=float2(i.sheet.x*41,h*3.74-4.09*i.flow.x);
                    uv.x+=.83*sin(uv.y*.91+2.73*i.flow.z)+i.sheet.z*3.6;
                    float fold=_DriftNoise.Sample(sampler_LinearRepeat,uv/256).r;
                    float bubble=_DriftNoise.Sample(sampler_LinearRepeat,
                        (uv*float2(3.41,2.67)+fold*.91)/256).r;
                    float scatter=_DriftNoise.Sample(sampler_LinearRepeat,
                        (uv*float2(6.36,5.32)+i.flow.x*2)/256).r;
                    float density=.51*fold+.32*bubble+.17*scatter;
                    float tear=.18*h*h+.22*smoothstep(.28,.84,i.flow.y);
                    float film=smoothstep(.28,.56,density-tear);
                    float strand=1-smoothstep(.017,.094,abs(density-tear-.43));
                    float lip=smoothstep(.69,.962,h+.267*(bubble-.52));
                    float sheen=saturate(.26*strand+.83*lip+.92*smoothstep(.47,.79,scatter));
                    i.color.rgb=lerp(i.color.rgb,float3(.864,.937,.991),sheen*.76);
                    float edge=h+.157*(.58-bubble)+.096*(.49-scatter);
                    float lace=1-smoothstep(.655,1.018,edge);
                    alpha*=lace*saturate(.026+film*(.29+.45*sheen)+.327*strand+.16*lip*bubble);
                }
                return float4(i.color.rgb*(1-_Pressure.y),alpha);
            }
            ENDHLSL
        }
    }
}
