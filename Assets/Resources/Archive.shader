Shader "Wizarder/Archive"
{
 Properties {
  _Stone ("Slate",2D)="white"{}
  _Backdrop ("Vault",Float)=0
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
   Texture2D _Stone;
   float _Backdrop;
   struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 q:TEXCOORD1;};
   V vert(float3 p:POSITION)
   {
       V o;
       o.pos=TransformObjectToHClip(p);
       o.p=TransformObjectToWorld(p);
       o.q=p;
       return o;
   }
   float etch(float d,float w) {return 1-smoothstep(w,w+fwidth(d),abs(d));}
   float4 frag(V i):SV_Target
   {
       float2 uv=i.pos.xy/_ScaledScreenParams.xy;
       float2 offset=uv-float2(.59,.42);
       float vignette=saturate(1-dot(offset*float2(1.74,1.31),offset*float2(1.74,1.31)));
       float3 ash=_Stone.Sample(sampler_TrilinearRepeat,uv*.79+_Time.y*float2(.002,-.003)).rgb;
       float3 field=float3(.003,.005,.008)+float3(.05,.072,.094)*pow(vignette,2)*(.58+ash.r*1.54);
       field+=float3(.068,.05,.031)*exp(-7*length(uv-float2(.57,.18)));
       if(_Backdrop>.5)return float4(field,1);

       float2 p=i.q.xz;
       float r=length(p),a=atan2(p.y,p.x);
       float patina=_Stone.Sample(sampler_TrilinearRepeat,p*.49).r;
       float3 slate=float3(.042,.05,.062)*(.29+patina*4);
       float band=etch(r-1.27,.008)+etch(r-1.36,.003)+etch(r-1.74,.006)
                +etch(r-1.79,.013)+etch(r-2.34,.003);
       band+=etch(sin(a*48),.037)*etch(r-1.46,.068);
       band+=etch(sin(a*12),.028)*etch(r-1.56,.131);
       band+=etch(r-1.59-.081*cos(a*24),.004);
       band+=etch(r-1.59+.081*cos(a*24),.004);
       float3 gold=float3(.37,.214,.075)*(.29+patina*2.12);
       float3 c=lerp(slate,gold,saturate(band));
       float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float contact=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       c*=(.22+.78*shadow)*smoothstep(0,.72,r)*contact;
       return float4(lerp(c,field,smoothstep(1.84,3.86,r)),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
