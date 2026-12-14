Shader "Wizarder/Likeness"
{
 Properties { _Pigment ("Pigment",2D)="white"{} }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Pigment;
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float3 local:TEXCOORD3;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD1)
   {
       V o;
       o.pos=TransformObjectToHClip(p);o.p=TransformObjectToWorld(p);
       o.n=TransformObjectToWorldNormal(n);o.uv=uv;o.local=p;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 base=_Pigment.Sample(sampler_LinearClamp,i.uv).rgb;
       float3 v=normalize(_WorldSpaceCameraPos-i.p),n=normalize(i.n);
       float day=Sunlight(_WorldSpaceCameraPos);
       float studio=step(800,_WorldSpaceCameraPos.y);
       float3 l=normalize(lerp(float3(.38,.77,1),float3(.76,.92,.88),studio));
       float3 h=normalize(v+l);
       float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float3 key=lerp(float3(.48,.56,.71),float3(1.19,1.02,.84),day);
       float3 fill=lerp(float3(.16,.19,.25),float3(.33,.34,.37),day);
       float nl=saturate(dot(n,l)*.64+.36);
       float edge=pow(1-saturate(dot(n,v)),3);
       float3 light=key*nl*shadow+fill*(.92+.29*n.y)+FireLight(i.p);
       float skin=smoothstep(.065,.41,base.r);
       float3 c=base*(light+float3(.12,.054,.036)*(1-nl)*skin);
       c+=.035*pow(saturate(dot(n,h)),39)*shadow*skin;
       c+=float3(.083,.099,.124)*edge*(.42+.58*day);
       float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       return float4(c*lerp(1,ao,.4),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
