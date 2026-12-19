Shader "Wizarder/Meadow"
{
 Properties
 {
    _Brush ("Grasses",2D)="white"{}
    _Relief ("Ground",2D)="black"{}
    _Extent ("Extent",Vector)=(0,0,1,0)
 }
 SubShader
 {
  Tags { "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Brush, _Relief;
   float4 _Pressure;
   CBUFFER_START(UnityPerMaterial)
       float4 _Extent;
   CBUFFER_END
   struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float2 uv:TEXCOORD1; float3 c:COLOR;};
   V vert(float3 p:POSITION,float2 uv:TEXCOORD0,float2 root:TEXCOORD1,float4 c:COLOR)
   {
       V o;
       float3 anchor=TransformObjectToWorld(float3(root.x,0,root.y));
       float4 land=_Relief.SampleLevel(sampler_LinearClamp,(anchor.xz+_Extent.xy)*_Extent.z,0);
       anchor.y=land.r;
       float d=distance(anchor,_WorldSpaceCameraPos);
       float tip=step(.001,p.y);
       float3 rand=c.rgb/lerp(.29,1,tip);
       float high=Highlands(anchor);
       float forest=Firwood(anchor);
       float reed=land.a*(1-smoothstep(.05,.55,abs(anchor.y-_Extent.w)));
       float snow=smoothstep(28,53,anchor.y+16*land.b)*high;
       float sand=BasinLight(anchor);
       float near=smoothstep(.63,1.45,d)*(1-smoothstep(31,50,d+rand.y*5));
       float extent=smoothstep(1.37,2.31,land.g+.56*rand.y)*near*smoothstep(12,18,-anchor.z);
       extent*=1-smoothstep(.31,.45,(_Extent.w-land.r)*land.a);
       extent*=1-smoothstep(1-rand.z,1.14-rand.z,snow*1.43+sand*1.13+forest*.26);
       extent*=1-smoothstep(44,52,anchor.y);
       extent*=1-smoothstep(.29,.53,GroundScar(anchor));
       float sway=sin(_Time.y*2.1+dot(anchor.xz,float2(1.35,.67)));
       float3 card=p-float3(root.x,0,root.y);
       card.x+=tip*(.052*sway+.029*sin(anchor.z*.15+_Time.y));
       card.xz+=tip*SpellGust(anchor)*.24;
       card.y*=.82+land.b*.71+reed*1.16;
       o.p=anchor+card*extent-float3(0,.071,0);
       o.pos=TransformWorldToHClip(o.p);
       o.uv=uv;
       float shade=land.b+.29*(rand.x-.52);
       float3 tint=lerp(float3(.056,.171,.018),float3(.54,.349,.038),shade);
       tint=lerp(tint,lerp(float3(.046,.104,.023),float3(.177,.257,.05),shade),max(forest,land.a));
       tint=lerp(tint,lerp(float3(.056,.172,.022),float3(.294,.414,.069),shade),high);
       tint=lerp(tint,float3(.39,.247,.091),saturate(sand+snow));
       o.c=tint*lerp(.35,1.59,tip)*(.8+.67*rand.z)*CloudShadow(anchor);
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float4 tex=_Brush.SampleBias(sampler_LinearClamp,i.uv,-.74);
       float d=distance(_WorldSpaceCameraPos,i.p);
       clip(tex.a-lerp(.37,.146,saturate(d/25)));
       tex.rgb/=max(.28,tex.a);
       float day=Sunlight(_WorldSpaceCameraPos);
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float3 c=i.c*tex.rgb*(.35+.65*shade)*lerp(float3(.098,.157,.21),float3(1.11,.94,.71),day);
       c+=i.c*tex.rgb*StarWash(i.p,_WorldSpaceCameraPos,day)*(.13+.57*shade);
       c+=i.c*FireLight(i.p);
       float fog=RoadMist(_WorldSpaceCameraPos,i.p,d,day);
       return float4(lerp(c,Horizon(_WorldSpaceCameraPos),fog)*(1-_Pressure.y),1);
   }
   ENDHLSL
  }
 }
}
