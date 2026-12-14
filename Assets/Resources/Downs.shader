Shader "Wizarder/Downs"
{
 Properties {
  _Dust ("Sandstone",2D)="white"{}
  _Cracks ("Dry mud",2D)="white"{}
  _Tile ("Observatory",2D)="white"{}
  _Sod_diff ("Meadow",2D)="white"{}
  _Dirt_diff ("Trail",2D)="white"{}
  _Sod_nor_gl ("Meadow normal",2D)="bump"{}
  _Dirt_nor_gl ("Trail normal",2D)="bump"{}
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Tags { "LightMode"="UniversalForwardOnly" }
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Dust,_Cracks,_Tile;
   Texture2D _Sod_diff,_Sod_nor_gl,_Dirt_diff,_Dirt_nor_gl;
   float4 _Pressure;
   struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       o.pos=TransformObjectToHClip(p);o.p=p;o.n=n;o.c=c;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 eye=_WorldSpaceCameraPos;
       float d=distance(eye,i.p),day=Sunlight(eye);
       float3 base;float road;
       float3 n=normalize(i.n);
       {
           float2 uv=i.p.xz*.31;
           float3 grass=_Sod_diff.Sample(sampler_TrilinearRepeat,uv).rgb;
           float3 path=_Dirt_diff.Sample(sampler_TrilinearRepeat,uv*.87).rgb;
           road=1-smoothstep(.14,.31,i.c.x+.058*i.c.y-grass.g*.32);
           base=lerp(grass*float3(.85,1.04,.62),path*1.48,road)*(.72+.61*i.c.y);
           float3 m=lerp(_Sod_nor_gl.Sample(sampler_TrilinearRepeat,uv).xyz,
                 _Dirt_nor_gl.Sample(sampler_TrilinearRepeat,uv*.87).xyz,road)*2-1;
           n=normalize(n+float3(m.x,0,m.y)*.85);
       }

       float basin=BasinLight(i.p);
       if(basin>0)
       {
           float2 p=i.p.xz;
           float3 sand=_Dust.Sample(sampler_TrilinearRepeat,p*.165).rgb*float3(1.96,.86,.52);
           float3 cracks=_Cracks.Sample(sampler_TrilinearRepeat,p*.25).rgb*float3(2.95,1.04,.51);
           float3 tiles=_Tile.Sample(sampler_TrilinearRepeat,p*.26).rgb*float3(1.58,1.13,1.07);
           float avenue=1-smoothstep(2.9,3.38,abs(p.x)+i.c.y*.64);
           float plinth=1-smoothstep(21,22.5,distance(p,float2(-1,-319))+i.c.y);
           float3 floorColor=lerp(cracks,sand,smoothstep(.2,.74,i.c.y)*.81);
           base=lerp(base,lerp(floorColor,tiles,max(avenue,plinth)),basin);
       }
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float diffuse=saturate(dot(n,normalize(float3(.38,.77,1))));
       float3 warm=float3(.24,.24,.25)+float3(1.08,.94,.71)*diffuse*shade;
       float3 cold=float3(.15,.19,.27)*(.4+.66*diffuse*shade);
       float3 col=lerp(dot(base,float3(.25,.64,.11)).xxx,base,.32+.68*day)*lerp(cold,warm,day);
       col+=base*StarWash(i.p,eye,day)*(.22+.78*diffuse*shade)*(.63+road*.71);
       float contact=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       col*=lerp(1,contact,.89);
       col+=base*FireLight(i.p);
       col*=.82+.18*sin(i.p.x*.41+sin(i.p.z*.39))*cos(i.p.z*.24);
       float fog=1-exp(-max(0,d-8)*lerp(.029,.0095,day));
       return float4(lerp(col,Horizon(eye),fog)*(1-_Pressure.y),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
