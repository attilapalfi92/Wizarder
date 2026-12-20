Shader "Wizarder/Dawnwatch strings"
{
 Properties
 {
  [HideInInspector] _WearMark ("Impact",Vector)=(0,0,0,0)
  [HideInInspector] _WearSecond ("Previous impact",Vector)=(0,0,0,0)
  [HideInInspector] _WearThird ("Third impact",Vector)=(0,0,0,0)
  [HideInInspector] _WearFourth ("Fourth impact",Vector)=(0,0,0,0)
  [HideInInspector] _WearBurn ("Burn",Float)=0
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Tags { "LightMode"="UniversalForwardOnly" }
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Marches.hlsl"
   CBUFFER_START(UnityPerMaterial)
     float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
     float _WearBurn;
   CBUFFER_END
   struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float3 c:COLOR; float seed:TEXCOORD2; };
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
      V o;
      o.p=TransformObjectToWorld(p);
      o.n=TransformObjectToWorldNormal(n);
      // A distant wire can be narrower than a pixel. Preserve a connected
      // silhouette without inflating the brass when viewed at close range.
      float pitch=2*max(0,-TransformWorldToView(o.p).z)/(_ScreenParams.y*abs(UNITY_MATRIX_P._m11));
      float radius=c.a*length(mul((float3x3)GetObjectToWorldMatrix(),n));
      o.pos=TransformWorldToHClip(o.p+o.n*max(0,.947*pitch-radius));
      o.c=c.rgb;
      o.seed=GetObjectToWorldMatrix()._m03;
      return o;
   }
   float4 frag(V i):SV_Target
   {
      float3 eye=_WorldSpaceCameraPos;
      float day=Sunlight(eye);
      float d=distance(eye,i.p);
      float t=_Time.y;
      // A wave ripples across the strings. A second, narrower glint
      // travels up the metal when the wave crosses its sounding point.
      float note=.5+.5*cos(1.81*t-i.seed*.28);
      float z=.5+.5*sin(.63*i.p.y-4.07*t+.29*i.seed);
      float strike=pow(z,19)*pow(note,2);
      float rim=1-abs(dot(normalize(i.n),normalize(eye-i.p)));
      float3 glow=i.c*(.091+.072*note+.133*rim+.59*strike);
      glow+=float3(.97,.79,.53)*strike;
      float3 base=SpellScoring(glow,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
      float fog=RoadMist(eye,i.p,d,day);
      return float4(lerp(base,Horizon(eye),fog*(.73+.27*smoothstep(134,390,d))),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
