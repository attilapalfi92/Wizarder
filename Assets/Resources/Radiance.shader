Shader "Wizarder/Radiance"
{
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Blend One One
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float _Cinder;
   struct V {float4 p:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR;};
   V vert(float3 p:POSITION,float2 uv:TEXCOORD0,float4 c:COLOR)
   {
       V o;
       o.p=TransformObjectToHClip(p);
       o.uv=uv*2-1;
       o.color=c;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float d=length(i.uv);
       float falloff=saturate(1-d);
       // Keep a narrow incandescent centre in the stretched ember trails.
       float3 glow=i.color.rgb*(falloff*falloff*falloff);
       glow+=_Cinder*i.color.rgb*float3(3.4,2.85,1.9)*smoothstep(.27,.91,falloff);
       return float4(glow,i.color.a*falloff*falloff*falloff);
   }
   ENDHLSL
  }
 }
}
