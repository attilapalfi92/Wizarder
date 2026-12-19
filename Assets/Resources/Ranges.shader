Shader "Wizarder/Ranges"
{
 Properties
 {
    _Lichen ("Granite",2D)="white"{}
    _Talus ("Talus",2D)="bump"{}
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-490" }
  Pass
  {
   Tags { "LightMode"="UniversalForwardOnly" }
   Cull Back
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite On
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Marches.hlsl"
   Texture2D _Rock_diff,_Lichen,_Talus,_DriftNoise;
   float4 _Pressure;
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float3 c:COLOR;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       o.pos=TransformWorldToHClip(p);o.p=p;o.n=n;o.c=c.rgb;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 eye=_WorldSpaceCameraPos,p=i.p;
       float3 faceN=normalize(cross(ddy(p),ddx(p)));
       float3 n=normalize(lerp(i.n,faceN*sign(faceN.y),.36));
       float d=distance(eye,p);
       float day=Sunlight(eye);
       float high=Highlands(eye), dusk=StarsEnd(eye);
       float basin=BasinLight(eye);
       float3 mist=Horizon(eye);
       // Inclined strata cross a second, roughly vertical joint set. Deposits
       // break up where fractured facets are exposed to the prevailing wind.
       float2 strata=float2(dot(p.xz,float2(.77,.64)),p.y+.39*p.x-.24*p.z);
       float2 joints=float2(dot(p.xz,float2(-.62,.78)),p.y-.27*p.x-.19*p.z);
       float band=saturate(_Lichen.Sample(sampler_TrilinearRepeat,strata*float2(.004,.012)).r*4.2);
       float cuts=saturate(_Lichen.Sample(sampler_TrilinearRepeat,joints*float2(.013,.003)).g*6.4);
       float fissure=saturate(_Rock_diff.Sample(sampler_TrilinearRepeat,strata*.014).r*24);
       float2 fall=_Talus.Sample(sampler_TrilinearRepeat,joints*.0096).xy*2-1;
       float rough=.41*band+.34*cuts+.25*fissure;
       n=normalize(n+float3(.67*fall.x,-.44*fall.y,.66*fall.y-.43*fall.x));
       float3 sun=normalize(float3(-.69,.55,.47));
       float face=saturate(dot(n,sun));
       float snowLine=lerp(144,53,high);
       float altitude=smoothstep(snowLine-47,snowLine+137,p.y);
       float drift=saturate(.67-n.x*.42-n.z*.17);
       float shelf=n.y+drift*.31+(rough-.4)*1.21+.42*altitude;
       float snow=smoothstep(.94,1.17,shelf)*smoothstep(snowLine-36,snowLine+34,p.y);
       float3 stone=float3(.145,.135,.148)*(.23+1.21*rough);
       float3 base=lerp(stone,float3(.76,.837,.998)*(.84+.31*rough),snow);
       float3 scattered=lerp(float3(.181,.284,.481),float3(.149,.206,.475),dusk);
       float3 direct=lerp(float3(1.49,1.16,.776),float3(1.67,.63,.367),dusk);
       float3 color=base*(scattered*(.52+.4*n.y)+direct*face)*(.38+.81*i.c.r);
       color*=.27+.73*day;
       color=lerp(color,color*float3(1.96,.82,.42),basin);
       float low=1-smoothstep(24,196,p.y-eye.y);
       float haze=max(FenMist(eye),Firwood(eye));
       float density=lerp(.0026,.00072,high)+.009*haze+.0012*basin;
       float fog=1-exp(-max(0,d-10)*density*(.49+1.63*low));
       float nearFog=RoadMist(eye,p,d,day);
       fog=lerp(nearFog,fog,i.c.g);
       fog=lerp(fog,1,i.c.b);
       float3 air=lerp(mist,mist*float3(.64,.76,1.05),high*(1-low));
       color=lerp(color,air,fog);
       // A broken inversion layer separates the foot of each mountain from
       // the high ridges behind it. Sample along the sight line, not on rock.
       float3 ray=(p-eye)/d;
       float reach=min(d,max(110,(112-eye.y)/max(.06,ray.y)));
       float2 field=(eye+ray*reach).xz+float2(2,1.3)*_Time.y;
       float clouds=_DriftNoise.SampleLevel(sampler_LinearRepeat,field*.000039,0).r;
       clouds+=.36*_DriftNoise.SampleLevel(sampler_LinearRepeat,field*.000193,0).r;
       clouds+=.18*_DriftNoise.SampleLevel(sampler_LinearRepeat,field*.00048,0).r;
       float bank=smoothstep(.61,1.2,clouds)*smoothstep(51,93,p.y);
       float body=smoothstep(86,124,p.y)*smoothstep(170,510,d);
       float broad=saturate((d-128)*.0034)*(1-smoothstep(63,166,p.y));
       float veil=high*bank*(.52*body*exp(-2.4*abs(ray.y-.14))+.38*broad);
       color=lerp(color,mist*float3(1.34,1.23,1.16),veil);
       float starlight=(1-smoothstep(131,270,-eye.z))*(1-smoothstep(69,145,abs(eye.x)));
       float altitudeFade=smoothstep(.026,.254,ray.y);
       float skyHaze=max(max(starlight,FenMist(eye)),max(.92*Firwood(eye),.88*basin));
       float opacity=1-skyHaze*altitudeFade;
       return float4(color*(1-_Pressure.y),opacity);
   }
   ENDHLSL
  }
 }
}
