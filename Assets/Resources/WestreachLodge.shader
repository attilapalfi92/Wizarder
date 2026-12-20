Shader "Wizarder/Westreach Lodge"
{
 Properties
 {
  _Ash ("Sawn ash",2D)="white"{}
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
   Texture2D _Ash,_Rock_diff;
   float4 _SlashColor,_Slice,_Pressure;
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
     float4 pigment:COLOR;
     float tag:TEXCOORD3;
   };
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR,float2 uv:TEXCOORD0)
   {
      V o;
      o.p=TransformObjectToWorld(p);
      o.pos=TransformWorldToHClip(o.p);
      o.q=p;
      o.n=n;
      o.tag=uv.x;
      o.pigment=c;
      return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 eye=_WorldSpaceCameraPos;
       float d=distance(i.p,eye);
       float3 dir=normalize(eye-i.p);
       float3 face=normalize(i.n);
       float3 q=i.q;
       float3 dye=i.pigment.rgb;
       // The channel travels with the timber through a breach. Horizontal
       // boards are sawn in two directions, all uprights along the tree.
       float kind=i.pigment.a;
       float3 axis=abs(kind-.79)<.03?float3(1,0,0):
                   abs(kind-.61)<.03?float3(0,0,1):float3(0,1,0);
       float cut=step(.9,abs(dot(axis,face)));
       float3 across=axis.z>.5?float3(0,1,0):float3(0,0,1);
       float3 right=normalize(cross(cut>.5?across:axis,face));
       float3 grain=cross(face,right);
       float2 plane=float2(dot(q,right),dot(q,grain));
       float2 uv=plane*float2(2.87,.46);
       float salt=_Rock_diff.Sample(sampler_TrilinearRepeat,plane*.513).r;
       float defect=_Ash.Sample(sampler_TrilinearRepeat,plane*.336+q.y*.079).g;
       float drift=sin(plane.y*1.86+defect*7.8)*.042+.032*(defect-.5);
       uv.x+=drift;
       float splinter=_Ash.Sample(sampler_TrilinearRepeat,uv).r;
       float chip=_Ash.Sample(sampler_TrilinearRepeat,uv*float2(2.58,2.09)).g;
       float close=1-smoothstep(16,53,d);
       // Filter fine striations on the miniature and at grazing angles.
       float phase=115*plane.x+19*defect+7*drift;
       float slit=sin(phase)*(1-smoothstep(.53,2.87,fwidth(phase)));
       float gap=saturate((.5-splinter)*5.8);
       float grainValue=.82+2.83*(splinter-.51)+1.46*(defect-.514)+close*(.119*slit+.84*(chip-.49));
       float3 timber=dye*clamp(grainValue,.226,1.68)*(1-.43*gap);
       float end=sin(length(plane)*118+5*chip);
       timber=lerp(timber,dye*(.64+.08*end+.44*defect),cut*.73);
       float stain=smoothstep(.59,.712,defect+.53*salt+.068*gap);
       timber=lerp(timber,float3(.075,.101,.045)*(.47+chip),stain*.35);

       float lamp=step(1.1,dye.r);
       float brass=max(1-step(.034,abs(kind-.34)),step(.502,dye.r)*step(.9,kind));
       float iron=1-step(.078,dye.r);
       float metal=saturate(brass+iron)*(1-lamp);
       float horn=1-step(.038,abs(kind-.236));
       float shingle=1-step(.038,abs(kind-.118));
       float3 colour=lerp(timber,dye*(.55+.71*defect+4.46*salt),saturate(horn+metal+shingle));
       float weather=saturate((defect-.547)*4.17+4*salt);
       colour=lerp(colour,float3(.063,.182,.166)*(.39+.51*splinter),weather*brass*.77);
       float bump=(splinter-.55)*.86+(chip-.53)*.42;
       float3 n=TransformObjectToWorldNormal(normalize(face+right*bump*close*(1-.64*horn-.58*metal)));
       float3 light=normalize(float3(.38,.77,1));
       float day=Sunlight(eye);
       float shade=lerp(MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p)),1,GetMainLightShadowFade(i.p));
       float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       float3 key=lerp(float3(.39,.461,.771),float3(1.48,1.16,.796),day);
       float3 fill=lerp(float3(.189,.233,.309),float3(.387,.432,.509),day)*(.94+.28*n.y);
       fill+=StarWash(i.p,eye,day)*.19+FireLight(i.p);
       float3 glow=lamp*dye*(.827+.137*sin(5.75*_Time.y+i.p.y*3));
       if(i.tag>=0)
       {
           colour=float3(.55,.331,.184)*(.72+.48*defect+.11*end);
           glow=_SlashColor.rgb*.52*exp(-3.7*max(0,_Time.y-i.tag));
           metal=0;
       }
       colour=SpellScoring(colour,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
       float3 sheen=metal*lerp(float3(.219,.305,.421),float3(.846,.523,.194),brass);
       float rim=pow(1-saturate(dot(n,dir)),3.7);
       glow+=sheen*(.083+.29*rim+pow(saturate(dot(n,normalize(light+dir))),34)*shade);
       float3 lit=colour*(fill*ao+key*shade*saturate(dot(n,light))*CloudShadow(i.p))+glow;
       lit+=_SlashColor.rgb*.68*_Slice.w*exp(-abs(i.p.y-_Slice.y)*4)*saturate(1-distance(i.p.xz,_Slice.xz)*.32);
       return float4(lerp(lit,Horizon(eye),RoadMist(eye,i.p,d,day))*(1-_Pressure.y),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
