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
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR,float3 web:TEXCOORD1)
   {
       V o;
       float3 bind=p;
       if(c.a<0)
       {
           float phase=_Time.y*2.31+p.y*4.7+p.z*2.8+GetObjectToWorldMatrix()._m03*.41;
           bool hair=c.a<=-1;
           float displacement=hair?c.a+1:c.a;
           p.xz-=displacement*float2(sin(phase)+.32*cos(phase*2+p.x*9),cos(phase*.87));
           c.a=hair?.14:.47;
       }
       o.pos=TransformObjectToHClip(p);o.p=TransformObjectToWorld(p);
       o.n=TransformObjectToWorldNormal(n);o.tint=c;o.q=dot(abs(web),float3(1,1,1))>.0001?web:bind;
       return o;
   }
   // Use the same two projections for pigment, ridged relief and specular breakup.
   // The packed slopes are rotated back into the joint frame, then projected onto
   // the surface. A folded sheet receives the same detail from either side.
   float2 Husk(float3 uv,float3 w,out float3 slope)
   {
       float4 x=_Detail.Sample(sampler_TrilinearRepeat,uv.zy);
       float4 y=_Detail.Sample(sampler_TrilinearRepeat,uv.xz);
       float4 z=_Detail.Sample(sampler_TrilinearRepeat,uv.xy);
       slope=(w.x*float3(0,x.g-.5,x.r-.5)+w.y*float3(y.r-.5,0,y.g-.5)+w.z*float3(z.r-.5,z.g-.5,0))*2;
       return x.ba*w.x+y.ba*w.y+z.ba*w.z;
   }
   float4 frag(V i):SV_Target
   {
       float3 view=_WorldSpaceCameraPos-i.p;
       float range=length(view);
       float3 v=view/max(.001,range);
       float3 base=SafeNormalize(i.n);
       float3 w=abs(TransformWorldToObjectDir(base,false));
       w*=w; w*=w; w/=max(.001,w.x+w.y+w.z);
       float3 uv=i.q*.78;
       float3 ground=_Skin.Sample(sampler_TrilinearRepeat,uv.zy).rgb*w.x+
                     _Skin.Sample(sampler_TrilinearRepeat,uv.xz).rgb*w.y+
                     _Skin.Sample(sampler_TrilinearRepeat,uv.xy).rgb*w.z;
       float3 broad,fine;
       float2 scab=Husk(i.q*1.48,w,broad);
       float2 grain=Husk(i.q*4.28+.31,w,fine);
       float resin=saturate(i.tint.a);
       float stone=_Mineral*(1-step(.39,resin));
       float wet=smoothstep(.49,.84,resin);
       float ivory=smoothstep(.18,.48,i.tint.g);
       float3 relief=TransformObjectToWorldDir(broad*.77+fine*.54,false);
       relief-=base*dot(base,relief);
       float3 n=SafeNormalize(base+relief*(1.08+.42*stone-.58*wet));
       n*=dot(base,v)<0?-1:1;
       float pat=saturate(scab.x*.78+grain.x*.39+grain.y*.33-.25);
       float stain=lerp(smoothstep(.06,.81,pat),.55,.46*wet);
       float3 albedo=i.tint.rgb;
       float grey=dot(albedo,float3(.32,.54,.14));
       albedo=lerp(albedo,grey.xxx,.33+.13*ivory);
       albedo*=lerp(float3(.22,.128,.102),float3(1.33,1.34,1.29),stain);
       albedo*=.56+.74*grain.y+.31*scab.y;
       // Pool dried pigment in sheltered channels and bleach the raised shell.
       float bruise=saturate((.55-scab.y)*2.7+(.41-grain.x)*1.3);
       albedo*=lerp(float3(1.02,1.03,.99),float3(.84,.54,.42),bruise*(.49+.45*ivory));
       albedo*=clamp(.8+ground.r*1.65,.8,1.36);
       albedo=lerp(albedo,albedo*lerp(float3(.46,.51,.49),ground*4.4,.65),stone);
       float contact=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       float stage=step(800,i.p.y);
       float day=Sunlight(_WorldSpaceCameraPos);
       float3 l=normalize(lerp(float3(.38,.77,1),float3(.91,.82,.49),stage));
       float shade=lerp(MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p)),1,stage);
       float3 lit=lerp(float3(.54,.63,.78),float3(1.23,1.04,.86),day);
       float3 sky=lerp(float3(.154,.183,.248),float3(.297,.303,.316),day);
       float3 back=normalize(float3(-.79,.55,-.48));
       float3 edge=float3(.37,.49,.61)*(.79+.52*stage);
       float key=saturate(dot(n,l)*.89+.11);
       float wrap=saturate(.16+.84*dot(n,back));
       float3 c=albedo*(lit*key*shade+FireLight(i.p)+sky*(.71+.43*n.y)+edge*wrap);
       // Dry bone has broad, broken reflections. Saliva and corneas keep sharp highlights.
       float rim=1-saturate(abs(dot(n,v)));
       float polish=saturate(.08+.67*wet+resin*.22+(scab.y-.5)*.53);
       float sharp=lerp(13,135,polish*polish);
       float glint=pow(saturate(dot(normalize(l+v),n)),sharp);
       float second=pow(saturate(dot(normalize(back+v),n)),sharp*.68);
       float spec=(.014+.63*polish*polish)*(.31+grain.y*1.16)*(.39+.87*stain);
       c+=spec*(lit*glint*shade+edge*second*1.57);
       c+=edge*rim*rim*(.034+.18*polish)*wrap*(.23+scab.y);
       c*=lerp(.08,1,contact);
       if(i.tint.r>1.5)c=i.tint.rgb*(.14+.33*pat);
       c=lerp(c,float3(.44,.74,.89)*(.41+pat+rim),_Frost*.75);
       c+=float3(.92,.105,.025)*_Wound;
       float fog=1-exp(-max(0,range-9)*lerp(.029,.0095,day));
       return float4(lerp(c,Horizon(_WorldSpaceCameraPos),fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
