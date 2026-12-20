Shader "Wizarder/Falling leaf"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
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
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 light:TEXCOORD1; half4 tint:COLOR0; };
            V vert(float3 p:POSITION,float3 normal:NORMAL,float2 uv:TEXCOORD0,half4 c:COLOR0)
            {
                V o;
                float3 world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(world);
                float3 n=TransformObjectToWorldNormal(normal);
                float key=abs(dot(n,normalize(float3(.37,1,.6))));
                float3 eye=_WorldSpaceCameraPos;
                float d=distance(eye,world);
                float day=Sunlight(eye);
                o.light=float3((.53+.47*key)*(.63+.46*day),
                    saturate((d-.47)*1.7)*saturate((87-d)*.038),1-RoadMist(eye,world,d,day));
                o.uv=uv;
                o.tint=c;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float x=i.uv.x,y=i.uv.y;
                float vein=abs(frac(x*6.9-abs(y)*.74)-.5);
                float spine=exp2(-abs(y)*16);
                float rib=spine+.39*exp2(-vein*19);
                float gold=.75+.17*y+.25*abs(y)+.28*rib;
                float3 blade=i.tint.rgb*gold*i.light.x;
                // The blue channel marks a lit ember. As the exposed
                // edges consume the blade, leave a dark curled midrib.
                if(i.tint.b>.9)
                {
                    float heat=i.tint.r;
                    float burn=abs(y)*.49+.37*x+.12*sin(x*23+y*4)+.23*heat;
                    float front=(1-i.tint.a)*1.67;
                    float charred=smoothstep(front-.19,front+.11,burn);
                    float glow=exp2(-7*abs(burn-front))+.4*abs(y)*charred;
                    blade=float3(.381,.118,.019)*(.13+.87*charred)*gold+
                        float3(1.66,.44,.039)*glow*(.62+heat+.39*rib);
                }
                return half4(blade,smoothstep(0,.39,i.tint.a)*i.light.y*i.light.z);
            }
            ENDHLSL
        }
    }
}
