Shader "Wizarder/Groom"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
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
   struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 axis:TEXCOORD1; float3 n:TEXCOORD2; float2 dye:TEXCOORD3; float2 coverage:TEXCOORD4;};
   V vert(float3 p:POSITION,float3 axis:NORMAL,float2 dye:TEXCOORD1)
   {
       V o;
       float side=sign(dye.y);
       float width=(floor(abs(dye.y))-.5)*.00002775;
       dye.y=frac(abs(dye.y))/.99;
       float wind=smoothstep(.17,.235,p.y)*dye.y*dye.y;
       // Lift the tips a few millimetres in the slipstream. The roots,
       // sideburns and whiskers stay registered to their skin positions.
       p.x+=wind*(.045*_Sway.x+.0014*sin(2.4*_Time.y+31*p.z));
       p.y+=wind*(.012*abs(_Sway.y)+.0008*sin(3.6*_Time.y+13*p.x));
       p.z+=wind*.045*_Sway.y;
       axis.xz+=wind*.64*_Sway.xy;
       o.p=TransformObjectToWorld(p);
       float3 n=float3(p.x*1.19,(p.y-(dye.x>=1?.055:.144))*1.28,p.z+.016);
       o.n=TransformObjectToWorldNormal(normalize(n));
       o.axis=TransformObjectToWorldDir(axis);
       // Filter thin ends across a pixel footprint instead of flickering
       // between full coverage and nothing during a turn.
       float3 normal=cross(o.axis,GetWorldSpaceNormalizeViewDir(o.p));
       float3 right=normal*rsqrt(max(.0001,dot(normal,normal)));
       float pixel=2*abs(TransformWorldToView(o.p).z)/(_ScaledScreenParams.y*abs(UNITY_MATRIX_P._m11));
       float diameter=width*(1-.95*dye.y*dye.y);
       // The sideburns fade into the clipped stubble, following the
       // rising angle of the jaw. Long ends here used to extend onto
       // the moving neck, well beyond their follicle pigment.
       float jaw=step(1,dye.x)*(1-smoothstep(.071,.099,p.y));
       float trim=smoothstep(-.005,.017,p.z+(.039-p.y)*.15);
       diameter*=lerp(1,trim,jaw);
       // The short hairs at the base of the skull fade out before
       // the neck turns. Continue the rising cut behind each ear.
       float back=smoothstep(.038,.071,-p.z);
       float cut=.063+.025*smoothstep(.009,.074,abs(p.x));
       float fade=smoothstep(-.015,.026,p.y-cut);
       diameter*=lerp(1,fade*fade,back);
       float radius=.5*diameter+.74*pixel;
       o.pos=TransformWorldToHClip(o.p+right*side*radius);
       o.coverage=float2(side,saturate(diameter/radius));
       o.dye=dye;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.p);
       float3 l=normalize(lerp(float3(.38,.77,1),float3(.76,.92,.88),step(800,_WorldSpaceCameraPos.y)));
       float3 h=normalize(l+v);
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float day=Sunlight(_WorldSpaceCameraPos);
       float nl=saturate(dot(n,l)*.66+.34)*shade;
       float bias=frac(i.dye.x);
       float beard=step(1,i.dye.x);
       float3 base=lerp(float3(.012,.008,.008),float3(.077,.038,.021),beard);
       base*=.5+2.31*bias*bias;
       float ash=smoothstep(.758,.938,bias)*beard;
       base=lerp(base,lerp(float3(.26,.209,.158),float3(.334,.259,.186),ash),smoothstep(.77,.97,bias));
       float tangent=dot(normalize(i.axis),h);
       float sheen=pow(saturate(1-tangent*tangent),38)*pow(saturate(dot(n,h)),3);
       float3 gloss=lerp(float3(.075,.081,.094),float3(.069,.048,.039),beard);
       float3 c=base*(.32+nl*(.56+.51*day)+FireLight(i.p));
       c+=gloss*sheen*(.26+bias)*shade;
       c+=float3(.024,.029,.038)*pow(1-saturate(dot(n,v)),3)*(.3+bias);
       float alpha=i.coverage.y*saturate(1-i.coverage.x*i.coverage.x);
       alpha*=lerp(.817,.649+.071*ash,beard)*lerp(.42,1,smoothstep(0,.28,i.dye.y));
       return float4(c*lerp(.63,1,smoothstep(0,.58,i.dye.y)),alpha);
   }
   ENDHLSL
  }
 }
}
