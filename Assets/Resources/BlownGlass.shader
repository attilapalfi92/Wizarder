Shader "Wizarder/BlownGlass"
{
 SubShader
 {
  Tags {"Queue"="Transparent-43" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Cull Off
   ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 edge:TEXCOORD1;float4 heat:TEXCOORD2;};
   V vert(float3 p:POSITION,float3 uv:TEXCOORD0,float4 dye:COLOR)
   {
       V o;o.pos=TransformObjectToHClip(p);o.p=TransformObjectToWorld(p);
       o.edge=uv;o.heat=dye;return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 n=normalize(cross(ddy(i.p),ddx(i.p)));
       bool bubble=i.edge.z<-.5;
       float2 angle=i.edge.xy*float2(6.283185,3.141593);
       float2 sx=sin(angle),cx=cos(angle);
       if(bubble)n=normalize(lerp(n*sign(dot(n,float3(sx.x*sx.y,cx.y,cx.x*sx.y))),
           float3(sx.x*sx.y,cx.y,cx.x*sx.y),.8));
       float3 view=normalize(_WorldSpaceCameraPos-i.p);
       n*=dot(n,view)<0?-1:1;
       float rim=pow(1-saturate(dot(view,n)),2.7);
       float3 q=reflect(-view,n);
       float2 uv=GetNormalizedScreenSpaceUV(i.pos);
       float2 warp=mul((float3x3)UNITY_MATRIX_V,n).xy*(bubble?.029:.044);
       float3 scene=SampleSceneColor(saturate(uv+warp));
       float highlight=pow(saturate(dot(q,normalize(float3(.49,.85,.18)))),31);
       float3 edge=i.edge/max(.0001,fwidth(i.edge));
       float thread=bubble?.57*pow(saturate(.5+.5*sin(7*angle.x+2.8*sin(3*angle.y))),11):
           1-smoothstep(.12,1.18,min(edge.x,min(edge.y,edge.z)));
       float3 mint=float3(.069,.88,.554);
       float3 amber=float3(1.5,.432,.063);
       float3 color=scene*float3(.32,.71,.57)+mint*(.17+.17*q.y+.54*rim);
       color+=amber*pow(abs(q.y),3)*(.37+.66*i.heat.a);
       color+=float3(.82,1,.69)*(2.7*highlight+.43*rim+.51*thread);
       if(bubble)color+=amber*i.heat.x*.33*(1-abs(cx.y));
       else color*=.7+i.heat.a*.9;
       return float4(color,1);
   }
   ENDHLSL
  }
 }
}
