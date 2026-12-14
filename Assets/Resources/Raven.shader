Shader "Wizarder/Raven"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   float4 _Sway;
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float strand:TEXCOORD2;float3 axis:TEXCOORD3;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       float fall=smoothstep(.0,.33,-p.y);
       p.x+=fall*(_Sway.x+.009*sin(_Time.y*3.7+p.y*18+c.r*.09));
       p.z+=fall*(_Sway.y+sign(p.z)*.014);
       o.pos=TransformObjectToHClip(p);
       o.p=TransformObjectToWorld(p);o.n=TransformObjectToWorldNormal(n);o.strand=c.r;
       o.axis=TransformObjectToWorldDir(c.gba);
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.p);
       float3 l=normalize(float3(.46,.77,1)),h=normalize(l+v);
       float3 along=normalize(i.axis);
       float u=i.strand*6.283185+.12*sin(8*along.y+.9*i.strand);
       float band=sin(u*7+sin(u*12)*.62)*.15+sin(u*3)*.18;
       float fine=(sin(18*u)+sin(31*u)*.64)*(1-smoothstep(.006,.037,fwidth(i.strand)));
       float fiber=.76+.93*band+.23*fine;
       float edge=pow(1-saturate(dot(n,v)),3);
       float sun=Sunlight(_WorldSpaceCameraPos);
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float nl=saturate(dot(n,l)*.76+.24)*shade;
       float tangent=dot(along,h);
       float sheen=pow(saturate(1-tangent*tangent),24)*pow(saturate(dot(n,h)),4);
       float3 light=.27+(.73+.38*sun)*nl+FireLight(i.p);
       float3 c=float3(.014,.013,.016)*light*(.64+.53*fiber);
       c+=float3(.043,.049,.065)*sheen*nl*fiber*fiber;
       c+=float3(.048,.061,.082)*edge*fiber*(.38+.62*saturate(n.y+.5));
       float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       return float4(c*lerp(.43,1,ao),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
