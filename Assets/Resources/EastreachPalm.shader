Shader "Wizarder/EastreachPalm"
{
    Properties
    {
        _Needles ("Wind / shoreline grass",Float)=0
        [HideInInspector] _Planter ("Movable study",Float)=0
        _Brush ("Leaf spray",2D)="white"{}
        _Fiber ("Palm fibre",2D)="white"{}
        _Crown ("Fronds",Float)=0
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
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Marches.hlsl"
            Texture2D _Fiber;
            float4 _Pressure;
            CBUFFER_START(UnityPerMaterial)
            float _Crown,_Needles,_Planter;
            float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
            float _WearBurn;
            CBUFFER_END
            struct V
            {
                float4 clipPos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 q:TEXCOORD2;
                float2 uv:TEXCOORD3;
                float3 c:COLOR;
            };
            struct Input
            {
                float3 p:POSITION;
                float3 n:NORMAL;
                float2 uv:TEXCOORD0;
                float2 root:TEXCOORD1;
                float4 c:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            V vert(Input i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o;
                float3 p=TransformObjectToWorld(i.p);
                o.p=BendLeaves(p,i.uv,_Needles);
                bool removed=false;
                [branch] if(_Needles>1.5 && _Planter<.5)
                {
                    // Recede gradually into the opposite bank. Use the
                    // same footprint as the CPU's curved blade hit test.
                    float fade=smoothstep(66,98,distance(_WorldSpaceCameraPos.xz,i.root));
                    o.p.xz=lerp(o.p.xz,i.root,fade);
                    o.p.y-=1.63*fade;
                    if(_ScarDomain.w>0)removed=GroundScar(float3(i.root.x,0,i.root.y))>.48;
                }
                o.clipPos=removed?float4(0,0,-2,1):TransformWorldToHClip(o.p);
                float3 normal=i.n;
                if(_Needles<.5 && _Crown<.5)
                {
                    float3 radial=SafeNormalize(float3(i.p.x,.028,i.p.z));
                    normal=lerp(normal,radial,.47*(1-smoothstep(3.69,4.3,i.p.y)));
                }
                o.n=TransformObjectToWorldNormal(normal);
                o.q=i.p;
                o.uv=i.uv;
                o.c=i.c.rgb;
                return o;
            }
            float4 frag(V i):SV_Target
            {
                float3 eye=_WorldSpaceCameraPos,diff=eye-i.p;
                float3 v=normalize(diff);
                float3 n=SafeNormalize(i.n);
                n*=dot(n,v)<0?-1:1;
                float3 l=normalize(float3(.38,.77,1));
                float day=Sunlight(eye);
                float shade=lerp(MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p)),1,GetMainLightShadowFade(i.p));
                float3 light=lerp(float3(.31,.42,.59),float3(1.16,1,.76),day);
                float3 sky=lerp(float3(.119,.185,.244),float3(.323,.385,.425),day);
                float3 base=i.c;
                float3 gloss=0;
                float diffuse=saturate(dot(n,l));
                float3 p=i.q;
                float fiber=_Fiber.Sample(sampler_TrilinearRepeat,float2(p.x+.61*p.z,p.y+.31*p.z)*float2(1.21,.57)).r;
                [branch] if(_Needles>1.5)
                {
                    float blade=i.uv.x-.5;
                    float wide=abs(blade);
                    float vein=1-smoothstep(.014,.103+fwidth(blade),wide);
                    float edge=smoothstep(.24,.5,wide);
                    float stripe=sin(46*blade+2.9*fiber)*(1-smoothstep(.031,.26,fwidth(blade)));
                    float transmission=saturate(dot(-l,n));
                    base*=.88+.153*vein+.127*edge+.068*stripe+.32*(fiber-.19);
                    float dry=smoothstep(.17,.24,i.uv.y)*saturate(.4+edge-fiber);
                    base=lerp(base,float3(.548,.363,.139),dry*.49);
                    diffuse=.22+.65*diffuse+.365*transmission;
                    gloss=base*float3(.59,.47,.18)*transmission*shade*.44;
                }
                else if(_Crown>.5)
                {
                    // The leaflets return cool light on the upper surfaces
                    // and transmit warm light where the sun is behind them.
                    float tip=saturate(i.uv.y);
                    float rib=1-smoothstep(.013,.126+fwidth(i.uv.x),abs(i.uv.x-.5));
                    float wrap=saturate(.63+.37*n.y+.31*dot(n,l));
                    float back=pow(saturate(dot(-v,l)),3.8);
                    float thin=saturate(dot(-l,n))*(.46+.78*back);
                    float healthy=smoothstep(.77,1.64,base.g/max(.002,base.r));
                    float burn=smoothstep(.78,1,tip)*saturate(1-2.2*fiber);
                    base=lerp(base,float3(.443,.274,.068),burn*.83);
                    base*=(.73+.34*tip+.43*(fiber-.28))*(1-.17*rib);
                    diffuse=.18+.41*wrap+.56*diffuse+.44*thin;
                    gloss=base*float3(.59,.49,.096)*thin*shade*healthy;
                    gloss+=float3(.185,.241,.185)*shade*pow(saturate(dot(normalize(l+v),n)),28);
                }
                else
                {
                    base*=clamp(.433+1.97*fiber,.35,1.77);
                    base*=.72+.28*smoothstep(.07,1.04,p.y);
                    base=SpellScoring(base,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
                }
                float3 c=base*(sky*(.74+.33*n.y)+light*diffuse*shade+FireLight(i.p))+gloss;
                float haze=RoadMist(eye,i.p,length(diff),day);
                return float4(lerp(c,Horizon(eye),haze)*(1-_Pressure.y),1);
            }
            ENDHLSL
        }
        UsePass "Wizarder/Brush/ShadowCaster"
    }
}
