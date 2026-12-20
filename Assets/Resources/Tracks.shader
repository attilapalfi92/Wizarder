Shader "Wizarder/Sole in snow"
{
 SubShader
 {
  Tags {"Queue"="Transparent-180" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   ZWrite Off
   Cull Off
   Offset -1,-1
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Marches.hlsl"
   struct V {float4 pos:SV_POSITION;float4 uv:TEXCOORD0;float3 p:TEXCOORD1;};
   V vert(float3 p:POSITION,float4 uv:TEXCOORD0)
   {
       V o;
       o.pos=TransformWorldToHClip(p);o.p=p;
       float life=1-smoothstep(9,21,_Time.y-uv.z);
       float d=distance(_WorldSpaceCameraPos,p);
       o.uv=float4(uv.xy,life*(1-smoothstep(12,23,d)),uv.w);
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float2 p=i.uv.xy;
       // Rounded leather toe, narrower instep and the small nailed heel.
       float toe=length((p-float2(.046,.31))*float2(1.71,2.25));
       float heel=length((p+float2(.013,.529))*float2(2.06,4.64));
       float arch=length((p-float2(-.132,-.11))*float2(2.67,2.51));
       float grit=sin(i.p.x*153+i.p.z*179)*cos(i.p.z*224);
       float sole=min(min(toe,heel),arch)+.044*grit;
       float width=max(.041,fwidth(sole)*.63);
       float core=1-smoothstep(1-width,1+width,sole);
       float lip=(1-core)*(1-smoothstep(1.18-width,1.18+width,sole));
       // The shaded inner edge and the ridge of displaced snow on its
       // far side give the boot depth even when the sun is behind us.
       float bevel=saturate(.5+.56*p.x+.43*p.y);
       float grime=.47+.22*grit+.29*bevel;
       float nail=abs(frac(atan2(p.x,p.y+.529)*1.884f)-.5);
       float stamp=(1-smoothstep(.03,.19,nail))*(1-smoothstep(.046,.18,abs(heel-.64)));
       float snow=i.uv.w;
       float3 dark=lerp(float3(.089,.024,.007),float3(.027,.045,.083),snow);
       float3 bright=lerp(float3(.63,.27,.086),float3(.71,.79,.89),snow);
       float3 printCol=lerp(dark,bright,saturate(.088*grime+.24*stamp+(.31+.69*bevel)*lip));
       float sky=.52+.48*Sunlight(_WorldSpaceCameraPos);
       float alpha=(core*(.83-.18*grime)+lip*(.23+.31*bevel))*i.uv.z;
       // An excavation can take away the surface stamped a moment ago.
       alpha*=1-smoothstep(.08,.27,GroundScar(i.p));
       return float4(printCol*(sky+FireLight(i.p)),alpha);
   }
   ENDHLSL
  }
 }
}
