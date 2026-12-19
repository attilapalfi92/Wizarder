Shader "Wizarder/Vestment"
{
 Properties {
  _Silk_nor_gl ("Brocade relief",2D)="bump"{}
  _Calf_nor_gl ("Leather relief",2D)="bump"{}
  _Silk_arm ("Brocade response",2D)="white"{}
  _Calf_arm ("Leather response",2D)="white"{}
  _Weave ("Weave",2D)="white"{} _Hide ("Leather",2D)="white"{} }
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
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Weave,_Hide;
   Texture2D _Silk_nor_gl,_Calf_nor_gl,_Silk_arm,_Calf_arm;
   struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float4 tint:COLOR;float3 local:TEXCOORD2;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       o.pos=TransformObjectToHClip(p);o.world=TransformObjectToWorld(p);
       o.n=TransformObjectToWorldNormal(n);o.tint=c;o.local=p;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.world);
       n*=dot(n,v)<0?-1:1;
       float day=Sunlight(_WorldSpaceCameraPos);
       float studio=step(800,_WorldSpaceCameraPos.y);
       float3 l=normalize(lerp(float3(.38,.77,1),float3(.8,.73,.62),studio));
       float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
       float3 H=normalize(l+v);
       float m=i.tint.a;
       // The narrow folds immediately beneath the beard are smaller
       // than a studio shadow texel. Use a soft fill there, preserving
       // real-time lighting in the field and on the piping and clasp.
       float scarf=studio*step(abs(m-.21),.004);
       shadow=lerp(shadow,.41,.84*scarf);
       float metal=smoothstep(.44,.65,m);
       float leather=smoothstep(.24,.30,m)*(1-metal);
       float2 uv=float2(i.local.x+i.local.z*.53,i.local.y+i.local.z*.19);
       float brocade=_Weave.Sample(sampler_TrilinearRepeat,uv*1.09).r;
       float grain=_Hide.Sample(sampler_TrilinearRepeat,uv*1.43).r;
       float leatherOrMetal=saturate(leather+metal);
       float detail=lerp(brocade,grain,leatherOrMetal);
       float3 arm=lerp(_Silk_arm.Sample(sampler_TrilinearRepeat,uv*1.09).rgb,
                _Calf_arm.Sample(sampler_TrilinearRepeat,uv*1.43).rgb,leatherOrMetal);
       float2 weave=lerp(_Silk_nor_gl.Sample(sampler_TrilinearRepeat,uv*1.09).xy,
                _Calf_nor_gl.Sample(sampler_TrilinearRepeat,uv*1.43).xy,leatherOrMetal)*2-1;
       // Reconstruct the tangent frame from the same local projection as the albedo.
       float3 dpdx=ddx(i.world),dpdy=ddy(i.world);
       float2 a=ddx(uv),b=ddy(uv);
       float3 x=cross(dpdy,n),y=cross(n,dpdx);
       float3 T=x*a.x+y*b.x,B=x*a.y+y*b.y;
       float scale=rsqrt(max(1.e-17,max(dot(T,T),dot(B,B))));
       n=normalize(n+(weave.x*T+weave.y*B)*scale*lerp(1.38,.46,metal));
       float polish=1-arm.g;
       float rim=pow(1-saturate(abs(dot(n,v))),3);
       float diffuse=saturate(dot(n,l)*.9+.1);
       float3 direct=lerp(float3(.59,.67,.82),float3(1.24,1.02,.79),day);
       float3 ambient=lerp(float3(.13,.168,.226),float3(.246,.26,.29),day)*(.89+.36*n.y);
       float3 pigment=i.tint.rgb*lerp(.27+2.36*detail,.41+6.2*detail,leatherOrMetal)*(.54+.46*arm.r);
       float3 c=pigment*((direct*diffuse*shadow+ambient)*(1-.48*metal)+FireLight(i.world));
       float gloss=pow(saturate(dot(H,n)),lerp(14,87,metal+leather*.41)+polish*16);
       c+=(metal*1.21+leather*.19+.045)*gloss*direct*shadow*(.35+grain+polish);
       c+=rim*(.035+.154*leather+.4*metal)*float3(.52,.65,.86);
       c+=pigment*(.068+.17*saturate(-n.x+.3*n.y))*float3(.76,.87,1.06);
       c+=metal*pigment*pow(abs(reflect(-v,n).y),4)*.82;
       if(m>.98)c=i.tint.rgb*(.58+diffuse*.33+rim*.68)+FireLight(i.world)*.66+gloss;
       float contact=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       contact=lerp(contact,.64,.73*scarf);
       return float4(c*lerp(1,contact,.81),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
