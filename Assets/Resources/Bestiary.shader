Shader "Wizarder/Bestiary"
{
 Properties {
  _Skin("Skin detail",2D)="white"{}
  _Detail("Relief",2D)="white"{}
  _Mineral("Lichen",Float)=0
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
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Skin,_Detail;
   float _Wound,_Frost,_Mineral;
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 tint:COLOR;float3 q:TEXCOORD2;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       if(c.a<0)
       {
           float phase=_Time.y*2.31+p.y*4.7+p.z*2.8+GetObjectToWorldMatrix()._m03*.41;
           p.xz-=c.a*float2(sin(phase)+.32*cos(phase*2+p.x*9),cos(phase*.87));
           c.a=.47;
       }
       o.pos=TransformObjectToHClip(p);o.p=TransformObjectToWorld(p);
       o.n=TransformObjectToWorldNormal(n);o.tint=c;o.q=p;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.p);
       n*=dot(n,v)<0?-1:1;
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
       // Keep the contrast of bark, leather and cracked earth on the hide.
       float stain=saturate(pat*1.28);
       pat=pat*.63+m*1.18+pores*.72;
       float3 dx=ddx(i.p),dy=ddy(i.p);
       float3 a=cross(dy,n),b=cross(n,dx);
       float det=dot(dx,a);
       n=normalize(n-.007*sign(det)*(ddx(pat)*a+ddy(pat)*b)/max(abs(det),.000001));
       float3 l=normalize(lerp(float3(.38,.77,1),float3(.85,.96,.61),step(800,i.p.y)));
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float day=Sunlight(_WorldSpaceCameraPos);
       float3 lit=lerp(float3(.29,.36,.51),float3(1.06,.884,.658),day);
       float3 pigment=i.tint.rgb*(.54+1.08*saturate(.91*stain+.52*m))*clamp(.54+3.7*m+1.67*pores,.56,1.67);
       pigment*=lerp(float3(.62,.43,.37),float3(1.08,1.03,.97),smoothstep(.018,.18,pores+m));
       if(_Mineral>.5 && i.tint.a<.4)
       {
           float3 lichen=_Skin.Sample(sampler_TrilinearRepeat,i.p.xz*.24+i.p.y*float2(.135,.273)).rgb;
           pigment=i.tint.rgb*(.53+16*m+6*pores)*lerp(float3(.32,.401,.45),lichen*3.6,.46);
           pigment*=.61+.47*smoothstep(.017,.095,m);
       }
       // Broken capillaries under horn and wax, with a soft mask on
       // distant pixels so the network fades before it can shimmer.
       float marble=dot(i.q,float3(37,19,23))+sin(dot(i.q,float3(-48,43,27)))+pat*7;
       float pale=smoothstep(.28,.61,i.tint.g);
       float fissure=(1-smoothstep(.021,.153,abs(sin(marble))))*saturate(1-fwidth(marble)*.63);
       pigment*=1-pale*fissure*float3(.22,.48,.43);
       float3 fill=lerp(float3(.139,.183,.24),float3(.26,.244,.206),day);
       float3 c=pigment*(lit*(1.16*saturate(dot(l,n))*shade)+FireLight(i.p)+fill*(.68+.43*n.y));
       // A cool opposing light picks out the far contour of wax,
       // wet tissue and the facets of the shell in deep shadow.
       float3 back=normalize(float3(-.81,.47,-.36));
       float wrap=saturate(.29+.71*dot(n,back));
       c+=pigment*(float3(.19,.28,.44)*wrap*wrap+.076);
       float rim=pow(1-saturate(abs(dot(n,v))),3);
       float gloss=pow(saturate(dot(normalize(l+v),n)),lerp(22,87,saturate(pat)));
       c+=i.tint.a*(rim*float3(.22,.245,.294)+gloss*lit*.63*shade)*(.16+saturate(.57*pat));
       float wet=smoothstep(.46,.91,i.tint.a);
       float fresnel=rim*(.16+.84*wrap);
       c+=fresnel*float3(.135,.21,.306)*(.46+wet);
       c+=wet*pow(saturate(dot(n,normalize(back+v))),42)*float3(.22,.35,.46);
       float contact=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       c*=lerp(1,contact,.83);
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
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
