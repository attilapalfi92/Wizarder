Shader "Wizarder/Arena inlay"
{
 Properties
 {
    [HideInInspector] _WearMark ("Impact",Vector)=(0,0,0,0)
    [HideInInspector] _WearSecond ("Previous impact",Vector)=(0,0,0,0)
    [HideInInspector] _WearThird ("Third impact",Vector)=(0,0,0,0)
    [HideInInspector] _WearFourth ("Fourth impact",Vector)=(0,0,0,0)
    [HideInInspector] _WearBurn ("Burn",Float)=0
    [HideInInspector] _Dial ("Polar dial",Float)=0
    [HideInInspector] _Radius ("Radius",Float)=12
 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Tags {"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Rock_diff,_Wall_diff;
   CBUFFER_START(UnityPerMaterial)
       float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
       float _WearBurn,_Dial,_Radius;
   CBUFFER_END
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 q:TEXCOORD1;};
   V vert(float3 p:POSITION)
   {
       V o;
       o.q=p;
       o.p=TransformObjectToWorld(p);
       o.pos=TransformWorldToHClip(o.p);
       return o;
   }
   float Engrave(float d,float w,float aa)
   {
       return 1-smoothstep(w-aa,w+aa,abs(d));
   }
   // Turn each sector into a symmetric local coordinate system.
   float2 Fan(float turn,float n,float radius)
   {
       float a=(frac(turn*n+.5)-.5)*6.2831853/n;
       return radius*float2(sin(a),cos(a));
   }
   float4 frag(V i):SV_Target
   {
       float2 p=i.q.xz*(12/_Radius);
       float aa=clamp(length(fwidth(p))*.42,.002,.41);
       float turn=atan2(p.x,p.y+.00001)/6.2831853;
       float r=length(p);
       float3 rock=_Rock_diff.Sample(sampler_TrilinearRepeat,p*.263).rgb;
       float3 grain=_Wall_diff.Sample(sampler_TrilinearRepeat,p*.421+rock.rb*.024).rgb;
       float dust=sin(p.x*.891+p.y*.69)+.7*sin(p.y*1.781)+.6*cos(p.x*1.43-p.y*.467);
       float drift=smoothstep(-.49,1.91,dust*.644+rock.b*1.34+grain.r*.47);
       float3 tint;
       float gilt=0,cut=0;
       if(_Dial>.5)
       {
           // A twelve-rayed polar chart, with longer principal arms,
           // dark blue enamel facets and a graduated silver limb.
           float2 f=Fan(turn,12,r);
           float principal=step(.83,cos(round(turn*12)*2.094395));
           float reach=7.27+principal*2.35;
           float width=min((f.y-.97)*.281,(reach-f.y)*(.207+.04*(1-principal)));
           float spike=abs(f.x)-width;
           float3 shale=lerp(float3(.208,.294,.383),float3(.361,.486,.609),saturate(.28+rock.g));
           tint=lerp(shale,float3(.132,.228,.327),smoothstep(9.98,10.04,r));
           float3 facet=lerp(float3(.055,.128,.198),float3(.188,.313,.426),smoothstep(-aa,aa,f.x));
           tint=lerp(tint,facet,1-smoothstep(-aa,aa,spike));
           float2 tick=Fan(turn,60,r);
           float major=1-smoothstep(.024,.088,abs(f.x)/max(.02,r));
           float notch=max(abs(tick.x)-(.027+.027*major),abs(r-10.69)-(.199+.253*major));
           gilt=max(1-smoothstep(-aa,aa,notch),Engrave(spike,.055,aa));
           gilt=max(gilt,max(Engrave(r-9.93,.049,aa),Engrave(r-11.49,.126,aa)));
           gilt=max(gilt,max(Engrave(r-1.24,.091,aa),Engrave(r-2.79,.032,aa)));
           float pearl=length(float2(abs(f.x)-1.88,f.y-8.61));
           tint=lerp(tint,float3(.617,.748,.787),1-smoothstep(.109-aa,.109+aa,pearl));
           gilt=max(gilt,Engrave(pearl-.204,.038,aa));
           float crack=rock.r+grain.b*.29+.036*sin(p.y*2.1);
           cut=Engrave(crack-.251,.006,.005+aa*.061)*saturate(grain.r*1.4);
           cut=max(cut,Engrave(abs(f.x)-.267949*f.y,.024,aa));
       }
       else
       {
           // Echo the eight paired lancets and the cut petals in the
           // choir screen. Fine curved seams follow the grain of the wood.
           float2 f=Fan(turn,8,r);
           float petal=length(float2(abs(f.x)+2.06,(f.y-5.49)*.91))-3.989;
           float deuce=length(float2(abs(f.x)-1.12,f.y-6.06))-1.094;
           float heart=length(float2(f.x,f.y-7.0))-1.044;
           float trefoil=min(deuce,heart);
           float ray=.52+.48*sin(44.3*(f.x+.083*sin(f.y*1.57))+.961*rock.b);
           float3 oak=lerp(float3(.143,.077,.043),float3(.248,.176,.112),ray);
           tint=lerp(float3(.088,.118,.164),oak,1-smoothstep(-aa,aa,petal));
           tint=lerp(tint,float3(.103,.194,.195),1-smoothstep(-aa,aa,trefoil));
           tint=lerp(tint,float3(.161,.052,.056),smoothstep(9.48,9.58,r));
           float diamond=abs(Fan(turn,24,r).x)+.816*abs(r-10.38);
           tint=lerp(tint,float3(.309,.321,.299),1-smoothstep(.51-aa,.51+aa,diamond));
           gilt=max(Engrave(petal,.082,aa),Engrave(trefoil,.048,aa));
           gilt=max(gilt,max(Engrave(r-9.46,.084,aa),Engrave(r-11.32,.154,aa)));
           gilt=max(gilt,max(Engrave(diamond-.578,.052,aa),Engrave(r-1.91,.111,aa)));
           gilt=max(gilt,Engrave(.749+.271*cos(turn*50.265)-r,.061,aa));
           cut=max(Engrave(abs(f.x)-.414214*f.y,.034,aa),Engrave(r-11.71,.023,aa));
       }
       // Patchy, wind-polished snow breaks up the silhouette of the
       // inlay. The restrained old metal stays below spell indicators.
       float3 enamel=lerp(float3(.571,.361,.134),float3(.628,.541,.333),_Dial);
       float3 base=lerp(tint,enamel,gilt)*(.741+.626*rock.r+.41*grain.b)*(1-.53*cut);
       float cover=saturate(.069+drift*.53+.38*smoothstep(10.22,12.23,r));
       base=lerp(base,float3(.486,.575,.663)*(.826+.487*rock.b),cover);
       base=lerp(float3(.096,.119,.139),base,smoothstep(-.026,.012,i.q.y));
       base=SpellScoring(base,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
       float3 eye=_WorldSpaceCameraPos;
       float3 dir=normalize(eye-i.p);
       float3 n=TransformObjectToWorldNormal(normalize(float3((rock.g-.24)*.124,1,(grain.b-.224)*.163)));
       float day=Sunlight(eye);
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       float3 sun=normalize(float3(-.69,.55,.47));
       float3 ambient=float3(.314,.433,.614)*(.32+.68*day)*ao;
       float3 key=float3(1.43,1.17,.96)*shade*saturate(dot(sun,n))*day*CloudShadow(i.p);
       float3 c=base*(ambient+key+FireLight(i.p));
       float reflection=pow(saturate(dot(reflect(-dir,n),sun)),25);
       c+=gilt*enamel*(1-cover)*(.119+.416*reflection*shade*day);
       float fog=RoadMist(eye,i.p,distance(i.p,eye),day);
       return float4(lerp(c,Horizon(eye),fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
