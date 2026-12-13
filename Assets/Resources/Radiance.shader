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
       return i.color*pow(saturate(1-d),3);
   }
   ENDHLSL
  }
 }
}
