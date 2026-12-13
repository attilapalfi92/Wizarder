Shader "Wizarder/Bestiary"
{
 Properties {
  _Skin("Skin detail",2D)="white"{}
  _Detail("Relief",2D)="white"{}
  _Wound("Wound",Float)=0
  _Frost("Frost",Float)=0
 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Skin,_Detail;
   float _Wound,_Frost;
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 tint:COLOR;float3 q:TEXCOORD2;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       o.pos=TransformObjectToHClip(p);o.p=TransformObjectToWorld(p);
       o.n=TransformObjectToWorldNormal(n);o.tint=c;o.q=p;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.p);
       float3 w=abs(TransformWorldToObjectDir(n));
       w=w*w*w;w/=max(.001,w.x+w.y+w.z);
       float3 uv=i.q*.84;
       float pat=dot(w,float3(_Skin.Sample(sampler_TrilinearRepeat,uv.zy).r,
           _Skin.Sample(sampler_TrilinearRepeat,uv.xz).r,_Skin.Sample(sampler_TrilinearRepeat,uv.xy).r));
       float3 detailUV=uv*.52;
       float m=dot(w,float3(_Detail.Sample(sampler_TrilinearRepeat,detailUV.zy).r,
           _Detail.Sample(sampler_TrilinearRepeat,detailUV.xz).r,_Detail.Sample(sampler_TrilinearRepeat,detailUV.xy).r));
       float pores=dot(w,float3(_Detail.Sample(sampler_TrilinearRepeat,uv.zy*2.64).r,
           _Detail.Sample(sampler_TrilinearRepeat,uv.xz*2.64).r,_Detail.Sample(sampler_TrilinearRepeat,uv.xy*2.64).r));
       pat=saturate(pat*1.18+m*2.35+pores*.85);
       float3 dx=ddx(i.p),dy=ddy(i.p);
       float3 a=cross(dy,n),b=cross(n,dx);
       float det=dot(dx,a);
       n=normalize(n-.007*sign(det)*(ddx(pat)*a+ddy(pat)*b)/max(abs(det),.000001));
       float3 l=normalize(float3(.38,.77,1));
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float day=Sunlight(_WorldSpaceCameraPos);
       float3 lit=lerp(float3(.29,.36,.51),float3(1,.87,.62),day);
       float3 pigment=i.tint.rgb*(.11+min(1.7,pat*pat*4.2));
       float3 c=pigment*(lit*(.22+1.15*saturate(dot(l,n))*shade)+FireLight(i.p)+.08);
       float rim=pow(1-saturate(abs(dot(n,v))),3);
       c+=i.tint.a*(.24*lit*rim+pow(saturate(dot(reflect(-v,n),l)),22)*.43*shade)*(.41+pat);
       if(i.tint.r>1.5)c=i.tint.rgb*(.53+.7*pat);
       c=lerp(c,float3(.44,.74,.89)*(.41+pat+rim),_Frost*.75);
       c+=float3(.92,.105,.025)*_Wound;
       float fog=1-exp(-max(0,distance(i.p,_WorldSpaceCameraPos)-9)*lerp(.029,.0095,day));
       return float4(lerp(c,Horizon(_WorldSpaceCameraPos),fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
