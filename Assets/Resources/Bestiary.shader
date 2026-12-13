Shader "Wizarder/Bestiary"
{
 Properties {
  _Skin("Skin detail",2D)="white"{}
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
   Texture2D _Skin;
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
       float3 uv=i.q*1.17;
       float pat=dot(w,float3(_Skin.Sample(sampler_TrilinearRepeat,uv.zy).r,
           _Skin.Sample(sampler_TrilinearRepeat,uv.xz).r,_Skin.Sample(sampler_TrilinearRepeat,uv.xy).r));
       float3 dx=ddx(i.p),dy=ddy(i.p);
       float3 a=cross(dy,n),b=cross(n,dx);
       float det=dot(dx,a);
       n=normalize(n-.018*sign(det)*(ddx(pat)*a+ddy(pat)*b)/max(abs(det),.000001));
       float3 l=normalize(float3(.38,.77,1));
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float day=Sunlight(_WorldSpaceCameraPos);
       float3 lit=lerp(float3(.29,.36,.51),float3(1,.87,.62),day);
       float3 pigment=i.tint.rgb*(.54+min(1.75,pat*4.8));
       float3 c=pigment*(lit*(.55+.83*saturate(dot(l,n))*shade)+FireLight(i.p)+.12);
       float rim=pow(1-saturate(abs(dot(n,v))),3);
       c+=i.tint.a*(.29*lit*rim+pow(saturate(dot(reflect(-v,n),l)),32)*.68*shade);
       if(i.tint.r>1.5)c=i.tint.rgb;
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
