Shader "Wizarder/Cornea"
{
 Properties
 {
     _Watch ("Exposure",Float)=0
     _Open ("Aperture",Float)=.75
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Marches.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Open, _Watch;
   CBUFFER_END
   struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 uv:TEXCOORD1; };
   V vert(float3 p:POSITION,float4 tint:COLOR)
   {
       V o;
       o.pos=TransformObjectToHClip(p);
       o.p=TransformObjectToWorld(p);
       o.uv=tint.rgb;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float id=i.uv.z*79;
       float phase=_Time.y*(.81+.08*sin(id))+id;
       float blink=smoothstep(.98,1,sin(phase*1.63));
       float open=_Open*(1-blink);
       float2 p=i.uv.xy*2-1;
       float edge=abs(p.y+.14*(1-open))-open;
       float fold=saturate(.24+.37*sin(edge*14)+.18*cos(p.x*9+id));
       float3 skin=lerp(float3(.042,.009,.016),float3(.38,.124,.062),fold);
       float2 xy=float2(p.x,p.y*.76*sqrt(saturate(1-p.x*p.x)));
       xy-=float2(.13*sin(phase)+.043*sin(phase*15),.08*cos(phase))*(1-_Watch);
       float r=length(xy);
       float angle=atan2(xy.y,xy.x+.00001);
       float fibers=.45+.2*sin(angle*38+r*8)+.12*cos(angle*51-r*18)+.12*sin(angle*73+r*11);
       float branch=angle*19+1.1*sin(angle*13+r*11)+id;
       float vein=smoothstep(.84,1,sin(branch+.53*sin(r*26+id)));
       vein+=.45*smoothstep(.84,1,sin(1.49*branch-r*7+id));
       float3 sclera=lerp(float3(.62,.45,.29),float3(.18,.018,.014),saturate(vein+.61*r*r)*smoothstep(.46,.91,r));
       float3 iris=lerp(float3(.21,.092,.031),float3(1.46,.34,.071),_Watch)*fibers;
       iris+=float3(.62,.23,.081)*(.45+.25*cos(id))*exp(-27*abs(r-.31-.04*fibers));
       iris*=smoothstep(.24-.09*_Watch,.28-.09*_Watch,r)*(1-smoothstep(.44,.53,r));
       float3 eye=lerp(iris,sclera,smoothstep(.54,.59,r));
       eye*=.89-.71*smoothstep(-.54,.012,edge);
       eye+=float3(.18,.13,.11)*exp(-abs(edge+.048)*39)*saturate(-p.y);
       eye+=float3(1.63,1.74,2.16)*exp(-168*dot(xy-float2(.19,.21),xy-float2(.19,.21)));
       float3 c=lerp(eye,skin,smoothstep(-.04,.02,edge));
       c*=.83+FireLight(i.p)*.35;
       float3 camera=_WorldSpaceCameraPos;
       float fog=1-exp(-max(0,distance(camera,i.p)-9)*.029);
       return float4(lerp(c,Horizon(camera),fog),1);
   }
   ENDHLSL
  }
 }
}
