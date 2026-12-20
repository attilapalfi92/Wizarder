Shader "Wizarder/Southern beacons"
{
 SubShader
 {
  Tags { "Queue"="Transparent+5" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off
   ZWrite Off
   Blend One One
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Marches.hlsl"
   struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 glow:COLOR;float twist:TEXCOORD1;};
   V vert(float3 p:POSITION,float4 uv:TEXCOORD0,float4 c:COLOR)
   {
       V o;
       float3 world=TransformObjectToWorld(p);
       float phase=dot(p,float3(.617,2.283,1.742));
       float t=_Time.y+phase;
       float mote=step(1.5,c.a);
       world+=mote*float3(.39*cos(t*.72),.29*sin(t*1.31),.41*sin(t*.8));
       float d=distance(world,_WorldSpaceCameraPos);
       float day=Sunlight(_WorldSpaceCameraPos);
       float light=smoothstep(.6,3.2,d)*(1-smoothstep(394,595,d));
       light*=lerp(.85,1.37,1-day)*(.94+.067*sin(t*2.1)+.047*sin(t*.73));
       float air=1-RoadMist(_WorldSpaceCameraPos,world,d,day);
       light*=lerp(pow(saturate(air),.42),.39,smoothstep(113,440,d));
       float2 corner=uv.xy*uv.zw;
       world+=UNITY_MATRIX_V[0].xyz*corner.x+UNITY_MATRIX_V[1].xyz*corner.y;
       o.pos=TransformWorldToHClip(world);
       o.glow=float4(c.rgb*light,mote);
       o.uv=uv.xy;
       o.twist=sin(.19*_Time.y+phase)*.24;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float2 p=i.uv;
       float r=length(p);
       float veil=pow(saturate(1-r),3);
       float2 arm=abs(float2(p.x+i.twist*p.y,p.y-i.twist*p.x));
       float glint=exp2(-min(arm.x,arm.y)*111)*saturate(1-r);
       float core=exp2(-r*r*53);
       float ring=exp2(-abs(r-.39)*128)*.024;
       float flame=veil*.21+glint*.084+core*.39+ring;
       return float4(i.glow.rgb*lerp(flame,core*.59+veil*.21,i.glow.a),1);
   }
   ENDHLSL
  }
 }
}
