Shader "Wizarder/Briar"
{
 SubShader
 {
  Tags {"Queue"="Geometry" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 4.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE3D(_Eddies);
   float Rough(float3 q) { return SAMPLE_TEXTURE3D_LOD(_Eddies,sampler_LinearRepeat,q/48,0).r; }
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 uv:TEXCOORD1;float4 tint:COLOR;};
   V vert(float3 p:POSITION,float3 uv:TEXCOORD0,float4 c:COLOR)
   {
       V o;o.pos=TransformObjectToHClip(p);o.p=TransformObjectToWorld(p);
       o.uv=uv;o.tint=c;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 n=SafeNormalize(cross(ddy(i.p),ddx(i.p))),v=SafeNormalize(_WorldSpaceCameraPos-i.p);
       n*=dot(n,v)<0?-1:1;
       float3 l=normalize(float3(.35,.8,.5));
       float edge=pow(1-saturate(dot(v,n)),3);
       if(i.uv.z>.5)
       {
           float polish=smoothstep(.6,.8,i.tint.a);
           float3 r=reflect(-v,n);
           // The third coordinate seeds one unchanging material sample per
           // facet. Veins stay attached to the fragments as they travel.
           float3 q=float3(i.uv.xy,frac(i.uv.z)*17);
           float layers=Rough(q*float3(3,5,1));
           float grit=Rough(q*float3(12,19,2)+layers*.67);
           float dust=Rough(q*float3(27,39,2)+grit);
           float vein=exp(-abs(.51-.74*layers-.26*grit)*52);
           float relief=.18+.38*layers+.48*grit+.44*dust;
           float3 stone=i.tint.rgb*(.23+.93*saturate(dot(n,l)))*relief;
           stone*=lerp(.47,1.1,smoothstep(.02,.71,i.uv.y));
           stone+=float3(.135,.137,.171)*polish*(.09+.48*saturate(r.y)+.83*edge);
           float facet=1-smoothstep(.0,.048,min(i.uv.x,1-i.uv.x));
           float3 ember=lerp(float3(.62,.35,.14),float3(1,.21,.023),polish);
           stone+=ember*vein*(.31+.51*polish)*grit;
           stone+=ember*(.36*facet+.84*pow(saturate(i.uv.y),6))*polish;
           stone+=float3(1.24,.94,.72)*pow(saturate(dot(r,l)),33)*(.17+.83*polish);
           return float4(stone,1);
       }
       float u=i.uv.x+.136*sin(i.uv.y*7+sin(i.uv.x*3))+.067*cos(i.uv.y*19+i.uv.x*6);
       float grain=(sin(u*25+i.uv.y*2.9)*.39+sin(u*13-i.uv.y*4.3)*.46+.15*cos(u*57+i.uv.y*7));
       float3 c=i.tint.rgb*(.31+.61*saturate(dot(n,l))+.29*grain);
       c*=.29+.71*smoothstep(.02,.54,i.uv.y);
       c+=float3(1,.26,.024)*(.06*edge+.47*pow(saturate(i.uv.y),6)+
           .31*smoothstep(.77,.97,grain)*smoothstep(.18,.69,i.uv.y))*i.tint.a;
       return float4(c,1);
   }
   ENDHLSL
  }
 }
}
