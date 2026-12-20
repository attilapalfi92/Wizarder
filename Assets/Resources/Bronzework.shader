Shader "Wizarder/Bronzework"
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
  Tags {"RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   TEXTURE3D(_Eddies);
   CBUFFER_START(UnityPerMaterial)
   float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
   float _WearBurn;
   CBUFFER_END
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float3 local:TEXCOORD2;float4 alloy:COLOR;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       o.p=TransformObjectToWorld(p);
       o.pos=TransformWorldToHClip(o.p);
       o.n=TransformObjectToWorldNormal(n);
       o.local=p;o.alloy=c;
       return o;
   }
   float Noise(float3 q){return SAMPLE_TEXTURE3D_LOD(_Eddies,sampler_LinearRepeat,q,0).r;}
   float4 frag(V i):SV_Target
   {
       float3 v=normalize(_WorldSpaceCameraPos-i.p), n=normalize(i.n);
       n*=dot(n,v)<0?-1:1;
       float3 l=normalize(float3(.38,.77,1));
       float day=Sunlight(_WorldSpaceCameraPos);
       float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       float metal=smoothstep(.21,.58,i.alloy.a);
       float brass=smoothstep(.66,.81,i.alloy.a);
       float gilt=smoothstep(.84,.91,i.alloy.a);
       // Oxide follows the casting, including during a full swing. Stretch
       // some of the streaks vertically where water runs down the metal.
       float3 q=i.local;
       float scale=length(fwidth(q));
       float wear=Noise(q*float3(.38,.174,.38));
       float crust=Noise(q*1.434+wear*.066);
       float grain=Noise(q*4.33+wear*.11)-.5;
       float fine=grain*(1-smoothstep(.002,.015,scale));
       float oxide=smoothstep(.527,.733,wear*.55+crust*.34+.11*grain+.072);
       float3 base=i.alloy.rgb*(.52+.53*wear+.32*crust+.45*fine);
       base=lerp(base,float3(.025,.093,.073)*(.84+crust),oxide*brass*(1-.88*gilt));
       base=SpellScoring(base,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
       float3 bump=cross(ddy(i.p),n)*ddx(crust)+cross(n,ddx(i.p))*ddy(crust);
       n=normalize(n-bump*min(1.e5,.003/max(1.e-8,length(cross(ddx(i.p),ddy(i.p))))));
       float3 r=reflect(-v,n);
       float sky=saturate(.5+.5*r.y);
       float3 sun=lerp(float3(.59,.67,.82),float3(1.24,1.02,.79),day);
       float3 fill=lerp(float3(.146,.185,.243),float3(.31,.313,.354),day);
       float3 light=sun*(.15+.85*saturate(dot(n,l)))*shadow;
       float3 fire=FireLight(i.p);
       float3 color=base*((light+fill*(.94+.31*n.y))*(1-.35*metal)+fire);
       // A cool strip of sky broken by dark ground and warm, narrow highlights.
       float fresnel=pow(1-saturate(dot(v,n)),4);
       float3 reflection=lerp(float3(.064,.052,.039),sun*.46+.16,sky*sky);
       reflection+=float3(.17,.23,.31)*exp(-abs(r.y-.08)*12);
       float spec=pow(saturate(dot(n,normalize(v+l))),lerp(21,108,brass)+16*grain);
       color+=spec*sun*shadow*(.085+metal*1.27)*(1-.6*oxide);
       color+=reflection*(base*.97+fresnel*.57)*metal*(1-.57*oxide);
       color+=gilt*float3(.066,.034,.009);
       color*=lerp(.19,1,ao);
       float mist=RoadMist(_WorldSpaceCameraPos,i.p,distance(i.p,_WorldSpaceCameraPos),day);
       return float4(lerp(color,Horizon(_WorldSpaceCameraPos),mist),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
