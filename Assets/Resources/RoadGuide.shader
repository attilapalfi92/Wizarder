Shader "Wizarder/RoadGuide"
{
    Properties
    {
        _Letters ("Enamel",2D)="black"{}
        _Wood ("Ash",2D)="white"{}
        [HideInInspector] _WearMark ("Impact",Vector)=(0,0,0,0)
        [HideInInspector] _WearSecond ("Previous impact",Vector)=(0,0,0,0)
        [HideInInspector] _WearThird ("Third impact",Vector)=(0,0,0,0)
        [HideInInspector] _WearFourth ("Fourth impact",Vector)=(0,0,0,0)
        [HideInInspector] _WearBurn ("Burn",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Marches.hlsl"
            Texture2D _Wood,_Letters,_Rock_diff;
            SamplerState sampler_Letters;
            float4 _Pressure;
            CBUFFER_START(UnityPerMaterial)
            float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
            float _WearBurn;
            CBUFFER_END
            struct V
            {
                float4 pos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 q:TEXCOORD2;
                float3 tint:COLOR;
                float2 inscription:TEXCOORD3;
            };
            V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0,float4 c:COLOR)
            {
                V o;
                o.p=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.p);
                o.q=p;
                o.n=TransformObjectToWorldNormal(n);
                o.tint=c.rgb;
                o.inscription=uv;
                return o;
            }
            float4 frag(V i):SV_Target
            {
                float3 eye=_WorldSpaceCameraPos;
                float3 v=normalize(eye-i.p);
                float3 n=normalize(i.n);
                float day=Sunlight(eye);
                float d=distance(i.p,eye);
                float face=step(1.5,i.inscription.x);
                float2 uv=i.inscription-float2(2,0);
                // On an oblique board, the plank shrinks along its length
                // much faster than the letters shrink in height. Integrate
                // two overlapping footprints along the compressed strokes
                // before applying contrast. Keep the full vertical mip
                // footprint to avoid sparkling on the horizontal serifs.
                float2 dx=ddx(uv),dy=ddy(uv);
                float2 span=fwidth(i.q.xy);
                float letters=0;
                [branch] if(face>0)
                {
                    bool horizontal=abs(dx.x)>abs(dy.x);
                    float2 along=horizontal?dx:dy;
                    float2 across=horizontal?dy:dx;
                    float2 shift=.227*along;
                    float a=_Letters.SampleGrad(sampler_Letters,uv-shift,.79*along,across).r;
                    float b=_Letters.SampleGrad(sampler_Letters,uv+shift,.79*along,across).r;
                    float raw=.5*(a+b);
                    float fine=smoothstep(.018,.065,max(span.x,span.y));
                    letters=lerp(smoothstep(.095,.626,raw),saturate(1.14*raw),fine);
                }
                float2 bark=float2(i.q.x+.71*i.q.z,i.q.y+.35*i.q.z);
                // Grain follows the upright or the sawn length of a
                // finger. Use object space so the finish survives a cut.
                float2 fibers=abs(i.q.y)<.221?bark.yx:bark;
                float fiber=_Wood.Sample(sampler_TrilinearRepeat,fibers*float2(1.82,.57)).r;
                float patina=_Rock_diff.Sample(sampler_TrilinearRepeat,bark*3.21).r;
                float lamp=step(1.4,max(i.tint.r,i.tint.g));
                float brass=smoothstep(.31,.47,i.tint.r)*(1-lamp);
                float wear=saturate(.49+43*(patina-.016)+1.37*(fiber-.28));
                float edging=smoothstep(.128,.18,abs(i.q.y)+.033*(wear-.5))*face;
                float chip=smoothstep(.621,.898,wear)*(.26+.74*edging);
                float3 timber=float3(.176,.112,.066);
                float3 base=lerp(i.tint,timber,chip*face);
                base*=clamp(.96+.42*(wear-.5)+2.43*(fiber-.28),.24,1.68);
                float stone=step(.214,i.tint.g)*(1-step(.309,i.tint.r))*(1-lamp);
                base=lerp(base,i.tint*(.38+38*patina),stone);
                base*=1-.24*edging;
                base=lerp(base,float3(.955,.796,.516)*(.88+.22*wear),letters*(1-.39*chip));
                // Oxidation settles into the lower lips of each collar.
                base=lerp(base,float3(.036,.137,.129),brass*smoothstep(.633,.932,wear)*.68);
                base=SpellScoring(base,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
                float3 l=normalize(float3(.38,.77,1));
                float shadow=lerp(MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p)),1,GetMainLightShadowFade(i.p));
                float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
                float3 sky=lerp(float3(.188,.233,.342),float3(.343,.399,.452),day);
                float3 sunlight=lerp(float3(.51,.61,.82),float3(1.1,.978,.739),day);
                float3 fill=sky*(.86+.21*n.y)+StarWash(i.p,eye,day)*.25+FireLight(i.p);
                float3 lit=base*(fill*ao+sunlight*saturate(dot(n,l))*shadow*CloudShadow(i.p));
                lit+=sunlight*brass*pow(saturate(dot(n,normalize(l+v))),34)*(.88-.48*wear)*shadow;
                lit+=float3(1,.65,.26)*brass*(.073+.22*pow(1-saturate(dot(n,v)),3));
                lit+=i.tint*lamp*(.73+.07*sin(_Time.y*3.76+i.p.x));
                // Bone-white enamel returns a little light at either hour.
                // Keep it below the brass lantern and preserve the burn mark.
                lit+=base*letters*lerp(.62,.28,day);
                return float4(lerp(lit,Horizon(eye),RoadMist(eye,i.p,d,day))*(1-_Pressure.y),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
