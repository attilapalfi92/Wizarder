Shader "Wizarder/Brush"
{
 Properties { _Brush ("Leaf spray",2D)="white"{} }
 SubShader
 {
  Tags { "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Brush;
   float4 _Pressure;
   struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float2 uv:TEXCOORD1; float3 c:COLOR;};
   V vert(float3 p:POSITION,float2 uv:TEXCOORD0,float4 c:COLOR)
   {
       V o;
       p.x+=uv.y*.067*sin(p.z*1.4+p.x+_Time.y*2.6);
       o.pos=TransformObjectToHClip(p);o.p=TransformObjectToWorld(p);o.uv=uv;o.c=c.rgb;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float4 tex=_Brush.Sample(sampler_LinearClamp,i.uv);
       float d=distance(_WorldSpaceCameraPos,i.p);
       clip(tex.a*smoothstep(.25,1.35,d)-lerp(.48,.17,saturate(d/32)));
       float day=Sunlight(_WorldSpaceCameraPos);
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float3 c=i.c*tex.rgb*(.35+.65*shade)*lerp(float3(.085,.118,.16),float3(1.14,.94,.71),day);
       c+=i.c*tex.rgb*StarWash(i.p,_WorldSpaceCameraPos,day)*(.13+.57*shade);
       c+=i.c*FireLight(i.p);
       float fog=1-exp(-max(0,d-8)*lerp(.029,.0095,day));
       return float4(lerp(c,Horizon(_WorldSpaceCameraPos),fog)*(1-_Pressure.y),1);
   }
   ENDHLSL
  }
 }
}
