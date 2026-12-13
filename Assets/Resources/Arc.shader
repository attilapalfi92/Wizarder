Shader "Wizarder/Arc"
{
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Blend One One
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 tint:COLOR;};
   V vert(float3 p:POSITION,float2 uv:TEXCOORD0,float4 c:COLOR)
   {
       V o;o.p=TransformObjectToHClip(p);o.uv=uv;o.tint=c;return o;
   }
   float4 frag(V i):SV_Target
   {
       float d=abs(2*i.uv.y-1);
       return i.tint*exp(-d*d*6)*(.81+.19*sin(i.uv.x*96-_Time.y*61));
   }
   ENDHLSL
  }
 }
}
