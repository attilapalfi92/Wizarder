Shader "Wizarder/TreeBark"
{
 Properties
 {
  _Relic ("Bark plates",2D)="white"{}
  _Bark ("Species",Float)=1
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
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Relic;
   float4 _SlashColor,_Slice,_Pressure;
   CBUFFER_START(UnityPerMaterial)
      float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
      float _WearBurn,_Bark;
   CBUFFER_END

   struct Input
   {
      float3 p:POSITION;
      float3 n:NORMAL;
      float2 tag:TEXCOORD0;
      float2 flow:TEXCOORD1;
      float4 paint:COLOR;
      UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct V
   {
      float4 pos:SV_POSITION;
      float3 p:TEXCOORD0;
      float3 q:TEXCOORD1;
      float3 n:TEXCOORD2;
      float3 fibre:TEXCOORD3;
      float2 flow:TEXCOORD4;
      float tag:TEXCOORD5;
      float4 paint:COLOR;
   };
   V vert(Input i)
   {
      UNITY_SETUP_INSTANCE_ID(i);
      V o;
      o.p=TransformObjectToWorld(i.p);
      o.pos=TransformWorldToHClip(o.p);
      o.q=i.p;
      o.n=TransformObjectToWorldNormal(i.n);
      float3 tangent=cross(abs(i.n.y)>.94?float3(0,0,1):float3(0,1,0),i.n);
      o.fibre=TransformObjectToWorldDir(tangent);
      // Twigs are narrow enough to project in place. Larger limbs carry
      // continuous circumferential coordinates through bends and forks.
      o.flow=abs(i.tag.x+8.17)<.03?i.flow:float2(dot(i.p,tangent),i.p.y);
      o.paint=i.paint;
      o.tag=i.tag.x;
      return o;
   }

   float2 GrainSeed(float2 p)
   {
      float3 h=frac(p.xyx*float3(.1081,.1361,.1173));
      h+=dot(h,h.yzx+31.63);
      return frac((h.xx+h.yz)*h.zy);
   }

   // The shared jpg is imported as a linear mask. Convert its stored
   // sRGB values locally so the moss only fills sheltered furrows and
   // a few bright islands form lichen on the sun-facing ridges.
   float3 BarkField(float2 uv)
   {
      float3 t=_Relic.Sample(sampler_TrilinearRepeat,uv).rgb;
      return t*(t*(.305306*t+.682171)+.012523);
   }

   float4 frag(V i):SV_Target
   {
      float3 eye=_WorldSpaceCameraPos;
      float d=distance(eye,i.p);
      float3 n=normalize(i.n);
      float3 u=normalize(i.fibre),v=cross(n,u);
      float2 p=i.flow;
      float fir=step(1.5,_Bark);
      float cypress=fir*(1-step(.65,i.paint.a));
      float frost=Highlands(i.p);
      float closeup=1-smoothstep(17,42,d);
      float2 uv=p*float2(.61+.18*fir,.431);
      float3 field=BarkField(uv*.323+float2(.315,.672));
      // The furrows bend round an old branch collar. Vary each socket
      // separately, keeping its dark core small and its rim irregular.
      float2 cell=p*float2(1.73,1.12);
      float2 seed=GrainSeed(floor(cell));
      float2 offset=frac(cell)-(.33+.34*seed);
      offset.x+=offset.y*(seed.x-.51)*.392;
      float r=length(offset*float2(.942,1.22))+.083*(field.g-.231);
      float knot=step(.817,seed.y)*(1-smoothstep(.087,.24,r));
      uv.x-=knot*.26*offset.x;
      uv+=.037*(field.gr-.231);
      float3 flake=BarkField(uv);
      float3 split=BarkField(uv*float2(3.3,1.31)+float2(.71,.21));
      float crevice=1-smoothstep(.071,.249,flake.g+.083*split.r);
      float plate=smoothstep(.109,.422,flake.g);
      float fine=smoothstep(.111,.429,split.r);
      float3 pale=lerp(float3(.297,.227,.157),float3(.169,.114,.072),fir);
      pale=lerp(pale,float3(.228,.137,.084),cypress);
      float3 wood=lerp(pale,i.paint.rgb,.214);
      float grain=.611+.61*plate+.669*(field.r-.221)+closeup*(.364*fine-.184);
      wood*=grain*(1-.667*crevice);
      float rim=.59+.294*cos(135*r+field.r*5.18);
      wood=lerp(wood,wood*rim*smoothstep(.009,.049,r),knot*closeup);
      float moisture=1-smoothstep(.26,1.436+.74*cypress,i.q.y);
      float moss=smoothstep(.479,.719,field.g+.243*flake.r+.136*fine+.148*moisture+.072*n.y);
      wood=lerp(wood,float3(.119,.152,.051)*(.46+fine+.21*plate),moss*(.311+.542*moisture));
      float crust=smoothstep(.573,.725,field.r+.317*split.g+.233*flake.g);
      wood=lerp(wood,float3(.392,.437,.302)*(.73+.348*fine),crust*(.216+.439*closeup));
      wood*=1-.226*moisture;
      float frostLine=frost*fir*smoothstep(41,83,i.p.y+field.r*6);
      wood=lerp(wood,float3(.548,.622,.715),frostLine*smoothstep(.36,.876,n.y+split.g*.27));
      float2 relief=(float2(flake.g,split.r)-.23)*float2(.953,.476);
      n=normalize(n+(u*relief.x+v*relief.y)*closeup);

      // Interior wood keeps its own rings on falling trunks. Age the
      // short, bright edge of the cut using MeshCut's timestamp.
      float3 glow=0;
      if(i.tag>=0)
      {
          float radial=length(i.q.xz)+.036*(field.g-.215)+.007*split.r;
          float phase=radial*161+.63*sin(17*radial);
          float rings=smoothstep(.617,.97,sin(phase))*(1-smoothstep(.67,3.11,fwidth(phase)));
          float scar=1-smoothstep(.0014,.006,abs(i.q.x+.46*i.q.z-.026*(split.g-.21)));
          wood=lerp(float3(.49,.259,.121),float3(.63,.411,.201),fir);
          wood*=(.872+.497*field.g)*(1-.291*rings-.276*scar);
          glow=_SlashColor.rgb*.651*exp(-3.74*max(0,_Time.y-i.tag));
      }

      float3 sun=normalize(lerp(float3(.38,.77,1),float3(-.69,.55,.47),frost));
      float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p))*CloudShadow(i.p);
      float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
      float day=Sunlight(eye);
      float3 sky=lerp(float3(.133,.172,.236),float3(.382,.431,.443),day);
      float3 key=lerp(float3(.254,.314,.456),float3(1.467,1.146,.856),day);
      float3 light=sky*(.894+.216*n.y)*ao+key*shade*saturate(dot(sun,n));
      light+=StarWash(i.p,eye,day)*.391+FireLight(i.p);
      wood=SpellScoring(wood,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
      float3 c=wood*light+glow;
      c=lerp(c,Horizon(eye),RoadMist(eye,i.p,d,day))*(1-_Pressure.y);
      c+=_SlashColor.rgb*.68*_Slice.w*exp(-abs(i.p.y-_Slice.y)*4)*saturate(1-distance(i.p.xz,_Slice.xz)*.32);
      return float4(c,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
