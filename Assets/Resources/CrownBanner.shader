Shader "Wizarder/CrownBanner"
{
    Properties
    {
        [HideInInspector] _WearMark ("Impact",Vector)=(0,0,0,0)
        [HideInInspector] _WearSecond ("Previous impact",Vector)=(0,0,0,0)
        [HideInInspector] _WearThird ("Third impact",Vector)=(0,0,0,0)
        [HideInInspector] _WearFourth ("Fourth impact",Vector)=(0,0,0,0)
        [HideInInspector] _WearBurn ("Burn",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Marches.hlsl"
        float4 _Pressure;
        CBUFFER_START(UnityPerMaterial)
        float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
        float _WearBurn;
        CBUFFER_END
        struct V
        {
            float4 pos:SV_POSITION;
            float3 p:TEXCOORD0;
            float3 q:TEXCOORD1;
            float3 n:TEXCOORD2;
            float tag:TEXCOORD3;
            float3 dye:COLOR;
        };
        V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0,float4 tint:COLOR)
        {
            V o;
            o.q=p;
            o.tag=uv.x;
            o.dye=tint.rgb;
            o.n=TransformObjectToWorldNormal(n);
            float tip=saturate(-p.y*.167);
            float3 post=TransformObjectToWorld(float3(0,0,0));
            float t=_Time.y+dot(post.xz,float2(.163,.071));
            float curl=sin(p.y*2.68+t*2.31+.43*p.x);
            float breeze=sin(p.y*.94+t*1.74+1.39*p.x);
            p.x+=tip*(.105+.129*curl+.067*breeze);
            p.z+=tip*(.197+.158*breeze+.138*curl+.056*sin(5*p.x+1.82*t));
            p.y+=tip*(.068+.065*breeze);
            o.p=TransformObjectToWorld(p);
            o.p.xz+=tip*.172*SpellGust(o.p);
            o.pos=TransformWorldToHClip(o.p);
            return o;
        }
        float3 ClothNormal(V i)
        {
            float3 n=normalize(cross(ddy(i.p),ddx(i.p)));
            return dot(i.n,n)<0?-n:n;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            float stroke(float d,float w,float aa)
            {
                return 1-smoothstep(max(.001,w-aa),w+aa,abs(d));
            }
            float4 frag(V i):SV_Target
            {
                float3 eye=_WorldSpaceCameraPos;
                float3 n=ClothNormal(i);
                float3 dye=i.dye;
                float2 p=i.q.xy;
                float aa=clamp(.58*length(fwidth(p)),.001,.062);
                float gilding=0;
                if(i.tag < -8.5)
                {
                    // The northern convoy stitched a double crescent
                    // around an eight-point star. Work in rest space so
                    // the thread bends with the cloth and the torn edges.
                    float2 q=float2(abs(p.x),p.y+1.88);
                    float r=length(q);
                    float angle=atan2(q.y,q.x+.0001);
                    float teeth=.329+.574*pow(abs(cos(angle*4)),7);
                    float star=stroke(r-teeth,.041,aa)+stroke(r-.237,.034,aa);
                    float moon=stroke(r-1.183,.07,aa)+stroke(r-1.346,.021,aa);
                    float rail=stroke(q.y-1.636,.036,aa)+stroke(q.y-1.538,.012,aa);
                    float pennon=q.y-.19+.317*q.x-.471*sin(q.x*1.533+.39);
                    float bars=stroke(pennon,.044,aa)+stroke(pennon+.176,.022,aa);
                    float arrows=abs(frac(q.x*2.7)-.5)*.289;
                    float chevron=stroke(pennon+.347-arrows,.026,aa);
                    float wings=(bars+chevron)*smoothstep(1.296,1.434,q.x);
                    gilding=saturate(star+moon+rail+wings);
                    float fray=sin(p.x*17+1.87*q.y)*cos(p.y*8.76-1.21*p.x);
                    float weave=sin(p.x*102)*sin(p.y*163)*(1-smoothstep(.003,.014,aa));
                    dye*=.94+.079*fray+.17*weave-.29*smoothstep(2.3,7.14,-p.y);
                    dye=lerp(dye,float3(.074,.039,.05),.64*step(r,1.14));
                    dye=lerp(dye,float3(.968,.633,.249)*(.878+.121*fray+.114*weave),gilding);
                }
                else if(i.tag < -7.5)
                {
                    // The Last Canal, woven as a sun rising out of two
                    // opposed currents. Fine thread fades before it aliases.
                    float x=abs(p.x),y=p.y+2.492;
                    float radius=length(float2(x,y));
                    float a=atan2(y,x+.0001);
                    float teeth=.874+.17*pow(abs(cos(a*9)),8);
                    float rays=stroke(radius-teeth,.043,aa)*smoothstep(-.226,.174,y);
                    float edge=stroke(x-1.267,.045,aa)+stroke(x-1.376,.013,aa);
                    float chevron=abs(x-1.115)+abs(frac(p.y*2.188)*.455-.227);
                    edge+=stroke(chevron-.155,.022,aa)*step(.934,x);
                    float sun=stroke(radius-.688,.076,aa)+stroke(radius-.524,.016,aa)+rays;
                    float flame=length(float2(x*1.51,y-.046))+.317*y;
                    sun+=stroke(flame-.259,.051,aa);
                    float water=y+.913+.241*sin(x*4.975-.54);
                    float waves=stroke(water,.047,aa)+stroke(water+.259,.034,aa);
                    waves*=1-smoothstep(.91,1.043,x);
                    float fall=stroke(x-.118,.029,aa)*smoothstep(.74,1.131,-y);
                    float mark=stroke(y-1.87,.06,aa)+stroke(y-1.678,.01,aa);
                    float fray=sin(p.x*7.36-.17*y)*sin(y*8.9+2.24*p.x);
                    float fiber=sin(p.x*134)*sin(y*168)*(1-smoothstep(.002,.015,aa));
                    dye*=.88+.14*fray+.194*fiber+.12*cos(15.41*p.x+2.51*y);
                    dye=lerp(dye,float3(.081,.043,.049),.56*step(radius,.645));
                    gilding=saturate(edge+sun+waves+fall+mark);
                    float age=.74+.17*fray+.164*fiber;
                    dye=lerp(dye,float3(.976,.617,.211)*age,gilding);
                    dye*=1-.37*smoothstep(4.471,6.034,-p.y);
                }
                float day=Sunlight(eye);
                float3 key=normalize(float3(.38,.77,1));
                float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p))*CloudShadow(i.p);
                float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
                float3 light=(float3(.312,.333,.417)+StarWash(i.p,eye,day)*.27)*ao;
                light+=float3(1.32,1.168,.931)*abs(dot(n,key))*shadow*(.343+.657*day);
                light+=FireLight(i.p);
                float gloss=pow(saturate(dot(reflect(normalize(i.p-eye),n),key)),25);
                dye=SpellScoring(dye,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
                float3 colour=dye*light+float3(1,.633,.295)*gilding*gloss*.577*shadow;
                return float4(lerp(colour,Horizon(eye),RoadMist(eye,i.p,distance(eye,i.p),day))*(1-_Pressure.y),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex shade
            #pragma fragment frag
            float3 _LightDirection;
            V shade(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0,float4 c:COLOR)
            {
                V o=vert(p,n,uv,c);
                o.pos=TransformWorldToHClip(ApplyShadowBias(o.p,o.n,_LightDirection));
                return o;
            }
            half4 frag(V i):SV_Target{return 0;}
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i):SV_Target{return 0;}
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i):SV_Target{return half4(ClothNormal(i),0);}
            ENDHLSL
        }
    }
}
