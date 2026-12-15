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
       float index=round(i.uv.z/.051);
       float cloud=step(.69,sin(index*1.27))*.79;
       float sick=saturate(.55-.62*cos(index*2.83));
       float phase=_Time.y*(.81+.08*sin(id))+id;
       float blink=smoothstep(.98,1,sin(phase*1.63));
       float open=_Open*(1-blink)*(1-.43*cloud-.15*sick);
       float2 p=i.uv.xy*2-1;
       float edge=abs(p.y+.24*(1-open)+.07*sin(id+3*p.x)+.031*cos(13*p.x+id))-open;
       float fold=saturate(.37+.23*sin(edge*14+sin(p.x*9+id))+.12*cos(p.x*13+id));
       float3 skin=lerp(float3(.026,.006,.008),float3(.223,.068,.046),fold);
       float2 xy=float2(p.x,p.y*.76*sqrt(saturate(1-p.x*p.x)));
       xy-=float2(.13*sin(phase)+.043*sin(phase*15),.08*cos(phase))*(1-_Watch)+float2(.11*sick,-.12*cloud);
       float r=length(xy);
       float angle=atan2(xy.y,xy.x+.00001);
       float striae=sin(29*angle+5*sin(7*angle+r*11)+id);
       float fibers=.47+.22*sin(angle*38+r*8+striae)+.16*cos(angle*51-r*18)+.17*sin(angle*73+r*11)+.12*striae;
       float branch=angle*19+1.1*sin(angle*13+r*11)+id;
       float vein=smoothstep(.84,1,sin(branch+.53*sin(r*26+id)));
       vein+=.45*smoothstep(.84,1,sin(1.49*branch-r*7+id));
       vein+=.29*smoothstep(.79,1,sin(angle*83+id+2.7*sin(r*26+angle*3)));
       float3 sclera=lerp(float3(.59,.421,.25),float3(.128,.011,.009),saturate(vein+.72*r*r+.23*sick)*smoothstep(.42,.86,r));
       float3 pigment=lerp(float3(.26,.108,.035),float3(.19,.218,.178),sick);
       float3 iris=lerp(pigment,float3(1.46,.34,.071),_Watch)*fibers;
       iris+=float3(.62,.23,.081)*(.45+.25*cos(id))*exp(-27*abs(r-.31-.04*fibers));
       float pupil=.231-.09*_Watch+.064*cos(id*2.74)+.014*striae;
       iris*=smoothstep(pupil,pupil+.029,r)*(1-smoothstep(.44,.53,r));
       float3 eye=lerp(iris,sclera,smoothstep(.54,.59,r));
       float haze=saturate(1.14-.51*r+.11*striae+.09*sin(r*51+id+angle*7));
       eye=lerp(eye,float3(.331,.399,.359),cloud*haze);
       eye*=.89-.71*smoothstep(-.54,.012,edge);
       eye+=float3(.18,.13,.11)*exp(-abs(edge+.048)*39)*saturate(-p.y);
       float2 glint=xy-float2(.19+.13*cos(id),.21+.088*sin(id));
       eye+=float3(1.63,1.74,2.16)*exp(-357*dot(glint,glint));
       glint+=float2(.09,-.047);
       eye+=.64*exp(-1270*dot(glint,glint));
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
