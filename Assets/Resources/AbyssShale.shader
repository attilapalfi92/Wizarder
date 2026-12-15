Shader "Wizarder/AbyssShale"
{
 SubShader
 {
  Tags {"Queue"="Geometry+32" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 face:TEXCOORD1;float heat:TEXCOORD2;};
   V vert(float3 p:POSITION,float3 bary:TEXCOORD0,float4 color:COLOR)
   {
       V o;o.world=TransformObjectToWorld(p);
       o.pos=TransformWorldToHClip(o.world);o.face=bary;o.heat=color.a;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 normal=normalize(cross(ddy(i.world),ddx(i.world)));
       float light=saturate(.46+.47*dot(normal,float3(.15,.59,.79)));
       float d=min(i.face.x,min(i.face.y,i.face.z));
       float edge=exp(-d*34);
       float3 color=float3(.018,.018,.024)+float3(.162,.136,.147)*light*light;
       if(i.heat<=0)color+=float3(.32,.26,.57)*edge*(-i.heat);
       else color+=i.heat*(float3(1.6,.147,.009)*(.18+.72*light)+float3(2.5,.93,.17)*edge);
       return float4(color,1);
   }
   ENDHLSL
  }
 }
}
