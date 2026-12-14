Shader "Wizarder/Rime"
{
 SubShader
 {
  Tags {"Queue"="Transparent-45" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Cull Off
   ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 edge:TEXCOORD1;float heat:TEXCOORD2;};
   V vert(float3 p:POSITION,float3 uv:TEXCOORD0,float4 c:COLOR)
   {
       V o;o.pos=TransformObjectToHClip(p);o.p=TransformObjectToWorld(p);
       o.edge=uv;o.heat=c.a;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 n=normalize(cross(ddy(i.p),ddx(i.p))),v=normalize(_WorldSpaceCameraPos-i.p);
       n*=dot(n,v)<0?-1:1;
       float rim=pow(1-saturate(dot(v,n)),3);
       float3 r=reflect(-v,n);
       float3 d=i.edge/max(.0001,fwidth(i.edge));
       float cut=1-smoothstep(.02,.88,min(d.x,min(d.y,d.z)));
       float2 uv=GetNormalizedScreenSpaceUV(i.pos);
       float2 bend=mul((float3x3)UNITY_MATRIX_V,n).xy*.046;
       float3 scene=SampleSceneColor(saturate(uv+bend));
       float key=saturate(dot(r,normalize(float3(-.46,.82,.32))));
       float vein=pow(abs(sin(i.edge.z*24+sin(i.edge.x*12)*.6)),12);
       float3 ice=lerp(float3(.004,.038,.128),float3(.13,.61,.78),saturate(.37+.67*r.y+.13*r.x));
       ice+=scene*float3(.34,.68,.86)+float3(.14,.39,.48)*vein*.23;
       ice+=float3(.54,.96,1.12)*(rim*.53+.69*cut+pow(key,12)*2);
       return float4(ice*(.54+.62*i.heat),1);
   }
   ENDHLSL
  }
 }
}
