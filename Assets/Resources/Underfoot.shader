Shader "Wizarder/Underfoot"
{
 SubShader
 {
  Tags { "Queue"="Transparent-185" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
  Pass
  {
   Name "Underfoot"
   ZWrite Off
   ZTest Greater
   Cull Front
   Blend Zero SrcColor
   ColorMask RGB
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   struct V
   {
       float4 p:SV_POSITION;
       nointerpolation float4 origin:TEXCOORD0;
       nointerpolation float4 frame:TEXCOORD1;
       nointerpolation half opacity:TEXCOORD2;
   };
   V vert(float3 p:POSITION,float4 anchor:TEXCOORD0,float4 axes:TEXCOORD1,float2 weight:TEXCOORD2)
   {
       V o;
       o.p=TransformWorldToHClip(p);
       o.origin=anchor;
       o.frame=axes;
       o.opacity=weight.x;
       return o;
   }
   half4 frag(V i):SV_Target
   {
       float2 screen=GetNormalizedScreenSpaceUV(i.p);
       float z=SampleSceneDepth(screen);
       #if !UNITY_REVERSED_Z
         z=lerp(UNITY_NEAR_CLIP_VALUE,1,z);
       #endif
       float3 w=ComputeWorldSpacePosition(screen,z,UNITY_MATRIX_I_VP);
       float3 q=w-i.origin.xyz;
       float2 d=float2(dot(q.xz,i.frame.xy),dot(q.xz,i.frame.zw));
       // Favour horizontal receivers. The derivative also detects
       // silhouettes in the depth buffer at a drop or a broken stair.
       float3 n=cross(ddx(w),ddy(w));
       float horizontal=n.y*n.y/max(dot(n,n),1e-17);
       half falloff=saturate(1-dot(d,d));
       half contact=falloff*falloff*(1-smoothstep(.22,1,abs(q.y)*i.origin.w));
       half a=contact*i.opacity*smoothstep(.14,.71,horizontal);
       return half4(1-a*half3(1,.966,.897),1);
   }
   ENDHLSL
  }
 }
}
