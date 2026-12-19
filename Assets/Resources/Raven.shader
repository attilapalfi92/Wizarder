Shader "Wizarder/Raven"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10"}
  Pass
  {
   Cull Off
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   float4 _Sway;
   struct V
   {
       float4 pos:SV_POSITION;
       float3 p:TEXCOORD0;
       float3 n:TEXCOORD1;
       float3 axis:TEXCOORD2;
       float3 dye:TEXCOORD3;
       float2 coverage:TEXCOORD4;
   };
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 tangent:TANGENT,float4 c:COLOR)
   {
       V o;
       float wind=smoothstep(.154,.234,p.y)*c.x*c.x;
       p.x+=wind*(.045*_Sway.x+.0013*sin(2.4*_Time.y+31*p.z));
       p.z+=wind*(.041*_Sway.y+.0009*sin(3.6*_Time.y+13*p.x));
       o.p=TransformObjectToWorld(p);
       o.n=TransformObjectToWorldNormal(n);
       o.axis=TransformObjectToWorldDir(tangent.xyz);
       float3 axis=cross(o.axis,GetWorldSpaceNormalizeViewDir(o.p));
       axis*=rsqrt(max(.0001,dot(axis,axis)));
       float pixel=2*abs(TransformWorldToView(o.p).z)/(_ScaledScreenParams.y*abs(UNITY_MATRIX_P._m11));
       float width=abs(c.z)*(1-.95*c.x*c.x);
       float radius=.5*width+.73*pixel;
       o.pos=TransformWorldToHClip(o.p+axis*sign(c.z)*radius);
       o.coverage=float2(sign(c.z),saturate(width/radius));
       o.dye=c.xyw;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.p);
       float3 l=normalize(lerp(float3(.38,.77,1),float3(.76,.92,.88),step(800,_WorldSpaceCameraPos.y)));
       float3 h=normalize(l+v);
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float day=Sunlight(_WorldSpaceCameraPos);
       float nl=saturate(dot(n,l)*.65+.35)*shade;
       float bias=i.dye.y,beard=i.dye.z;
       float3 base=lerp(float3(.013,.009,.009),float3(.057,.032,.022),beard);
       base*=.49+1.67*bias*bias;
       base=lerp(base,float3(.19,.161,.129),smoothstep(.93,1,bias));
       float tangent=dot(normalize(i.axis),h);
       float sheen=pow(saturate(1-tangent*tangent),28)*pow(saturate(dot(n,h)),3);
       float3 color=base*(.32+nl*(.56+.51*day)+FireLight(i.p));
       color+=lerp(float3(.061,.071,.083),float3(.054,.039,.032),beard)*sheen*(.22+bias)*shade;
       color+=float3(.041,.048,.062)*pow(1-saturate(dot(n,v)),3)*(.3+bias);
       float alpha=i.coverage.y*saturate(1-i.coverage.x*i.coverage.x);
       alpha*=lerp(.81,.61,beard)*lerp(.48,1,smoothstep(0,.23,i.dye.x));
       return float4(color*lerp(.63,1,smoothstep(0,.55,i.dye.x)),alpha);
   }
   ENDHLSL
  }
 }
}
