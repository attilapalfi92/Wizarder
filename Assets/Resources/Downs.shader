Shader "Wizarder/Downs"
{
 Properties {
  _Sod_diff ("Meadow",2D)="white"{}
  _Dirt_diff ("Trail",2D)="white"{}
  _Sod_nor_gl ("Meadow normal",2D)="bump"{}
  _Dirt_nor_gl ("Trail normal",2D)="bump"{}
  _Leaves ("Foliage",Float)=0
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
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Sod_diff,_Sod_nor_gl,_Dirt_diff,_Dirt_nor_gl;
   float _Leaves;
   float4 _Pressure;
   struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       if(_Leaves>.5) p.x+=c.a*.075*sin(p.z*1.4+p.x+_Time.y*2.6);
       o.pos=TransformObjectToHClip(p);o.p=p;o.n=n;o.c=c;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 eye=_WorldSpaceCameraPos;
       float d=distance(eye,i.p),day=Sunlight(eye);
       float3 base=i.c.rgb;
       float3 n=normalize(i.n);
       if(_Leaves<.5)
       {
           float2 uv=i.p.xz*.31;
           float3 grass=_Sod_diff.Sample(sampler_TrilinearRepeat,uv).rgb;
           float3 path=_Dirt_diff.Sample(sampler_TrilinearRepeat,uv*.87).rgb;
           float road=1-smoothstep(.14,.31,i.c.x+.058*i.c.y-grass.g*.32);
           base=lerp(grass*float3(.85,1.04,.62),path*1.48,road)*(.72+.61*i.c.y);
           float3 m=lerp(_Sod_nor_gl.Sample(sampler_TrilinearRepeat,uv).xyz,
                 _Dirt_nor_gl.Sample(sampler_TrilinearRepeat,uv*.87).xyz,road)*2-1;
           n=normalize(n+float3(m.x,0,m.y)*.85);
       }
       else n=normalize(float3(n.x*.57,1,n.z*.57));
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float diffuse=saturate(dot(n,normalize(float3(.38,.77,1))));
       float3 warm=float3(.24,.24,.25)+float3(1.08,.94,.71)*diffuse*shade;
       float3 cold=float3(.15,.19,.27)*(.4+.66*diffuse*shade);
       float3 col=lerp(dot(base,float3(.25,.64,.11)).xxx,base,.32+.68*day)*lerp(cold,warm,day);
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
