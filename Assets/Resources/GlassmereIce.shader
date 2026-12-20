Shader "Wizarder/GlassmereIce"
{
    Properties
    {
        _Fissure ("Crevasse strength",Range(0,1))=.56
        _Windward ("Lake ice",Range(0,1))=0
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
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Marches.hlsl"
            Texture2D _Rock_nor_gl, _Road_nor_gl, _Rock_diff;
            float4 _Pressure;
            CBUFFER_START(UnityPerMaterial)
            float _Fissure;
            float _Windward;
            float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
            float _WearBurn;
            CBUFFER_END
            struct V
            {
                float4 pos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 tint:COLOR;
            };
            V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
            {
                V o;
                o.p=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.p);
                o.n=TransformObjectToWorldNormal(n);
                o.tint=c.rgb;
                return o;
            }
            float2 fracturePoint(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.11369,.13787));
                q+=dot(q,q.yzx+19.19);
                return frac((q.xx+q.yz)*q.zy);
            }
            // Distance between neighbouring crystal fronts. Project through
            // the volume to keep veins continuous over the broken edges.
            float fracture(float2 uv)
            {
                float2 tile=floor(uv),inside=frac(uv);
                float a=9,b=9;
                [unroll] for(int x=-1;x<=1;x++)
                [unroll] for(int y=-1;y<=1;y++)
                {
                    float2 offset=float2(x,y);
                    float2 delta=offset+.14+.72*fracturePoint(tile+offset)-inside;
                    float d=dot(delta,delta);
                    b=min(b,max(d,a));
                    a=min(d,a);
                }
                return b-a;
            }
            float4 frag(V i):SV_Target
            {
                float3 eye=_WorldSpaceCameraPos;
                float3 view=normalize(eye-i.p);
                float3 n=normalize(i.n);
                float2 q=i.p.xz+float2(-.276,.457)*i.p.y;
                float2 ridge=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,q*.385).rg-.5;
                float2 grain=_Road_nor_gl.Sample(sampler_TrilinearRepeat,q*1.17).rg-.5;
                float scale=_Rock_diff.Sample(sampler_TrilinearRepeat,q*.268).r;
                float aa=clamp(length(fwidth(q))*.53,.006,.233);
                float2 seam=q*float2(.374,.591)+ridge*.066+.024*sin(q.yx*4.7);
                seam+=.154*sin(q*.74+q.yx*.3);
                float fault=fracture(seam);
                float weather=_Fissure*smoothstep(-.08,.431,scale+ridge.x+.127*sin(q.y*.714));
                float cracks=(1-smoothstep(.002,.009+aa,fault))*saturate(.041/aa)*weather;
                float fissure=(1-smoothstep(.01,.058+aa,fault))*weather;
                float snow=smoothstep(.76,1.18,n.y+.341*scale+.274*ridge.x+.34*grain.y);
                float drift=smoothstep(.22,.69,n.y+.42*ridge.x+.371*grain.y+.27*scale);
                float seamIce=sin(i.p.y*5.7+.83*sin(q.y*.77)+3.9*ridge.y+grain.x);
                snow=max(snow,drift*_Windward*saturate(.58+.52*scale-.22*seamIce));
                float3 sky=Horizon(eye);
                float day=Sunlight(eye);
                float3 light=normalize(float3(.38,.77,1));
                float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p))*CloudShadow(i.p);
                float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
                float2 facet=ridge*.213+grain*.091;
                n=normalize(n+float3(facet.x,-.43*facet.y,facet.y));
                float3 r=reflect(-view,n);
                float3 blue=lerp(float3(.021,.134,.236),float3(.194,.536,.651),
                    saturate(.41+.27*n.y+.167*n.x+ridge.x+scale*.43));
                blue*=lerp(.682,1.077,saturate(i.tint));
                blue*=lerp(1,float3(.94,.847,.887)+seamIce*.071+ridge.y*.28,_Windward);
                blue+=_Windward*smoothstep(.77,.98,seamIce)*float3(.041,.062,.071);
                blue=lerp(blue,float3(.061,.443,.753),fissure);
                blue=lerp(blue,float3(.697,.873,.987),snow);
                blue*=.62+.35*day+.55*scale+grain.y*.14;
                float diffuse=saturate(dot(light,n));
                float3 ambient=(float3(.42,.531,.666)+StarWash(i.p,eye,day)*.23)*ao;
                float3 lit=ambient+float3(1,.915,.862)*diffuse*shade*(.54+.46*day);
                float rim=pow(1-saturate(dot(view,n)),3.6);
                float3 surface=blue*(lit+FireLight(i.p));
                surface+=float3(.26,.708,1.18)*cracks*lerp(.86,.29,snow)*(.42+.58*day);
                surface+=float3(.19,.421,.512)*saturate(-dot(light,n))*max(0,dot(light,-view))*.72;
                surface+=lerp(float3(.044,.156,.242),sky,saturate(r.y+.6))*rim*(.71-.57*snow);
                surface+=float3(1.05,1.29,1.7)*pow(saturate(dot(light,r)),117)*shade;
                // Sparse specular returns from windblown frost. A passing
                // sheet of snow gives each crystal a brief turn in sunlight.
                // Fade above one pixel per patch to avoid a noisy skyline.
                float glitter=0;
                [branch] if(aa<.137 && shade>.01)
                {
                    float2 frostUV=q*2.41+.237*ridge;
                    float2 seed=fracturePoint(floor(frostUV));
                    float2 uv=frac(frostUV)-(.17+.66*seed);
                    float spot=1-smoothstep(.041,.074+aa*1.16,length(uv));
                    float wind=.69*q.x+.31*q.y+_Time.y*1.39;
                    float wink=smoothstep(.827,.996,sin(wind+seed.y*6.28));
                    float sheen=pow(saturate(.53+.47*dot(light,r)),4);
                    glitter=spot*wink*smoothstep(.42,.93,seed.x)*(.137+.87*sheen);
                    glitter*=shade*(.26+.74*day)*(1-smoothstep(.029,.137,aa));
                }
                surface+=float3(1.53,1.93,2.27)*glitter;
                surface=SpellScoring(surface,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
                float mist=RoadMist(eye,i.p,distance(i.p,eye),day);
                return float4(lerp(surface,sky,mist)*(1-_Pressure.y),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
