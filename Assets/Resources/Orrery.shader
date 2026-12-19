Shader "Wizarder/Orrery"
{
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
   float _Iris;
   struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 local:TEXCOORD1; float3 n:TEXCOORD2; float4 tint:COLOR; };
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       o.world=TransformObjectToWorld(p);
       o.pos=TransformWorldToHClip(o.world);
       o.n=TransformObjectToWorldNormal(n);
       o.tint=c;
       o.local=p;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 eye=_WorldSpaceCameraPos;
       float3 v=normalize(eye-i.world),n=normalize(i.n);
       n*=dot(n,v)<0?-1:1;
       float3 q=i.local;
       float3 metal=i.tint.rgb;
       float3 L=normalize(float3(-.71,.37,.54));
       float3 glint=lerp(float3(1,.44,.09),float3(.08,.71,1),_Iris);
       float rim=pow(1-saturate(dot(n,v)),3);
       float spec=pow(saturate(dot(reflect(-v,n),L)),36);
       float3 col=metal*(.48+.94*saturate(dot(n,L)))+(.48*rim+1.62*spec)*float3(1,.86,.72);
       col+=metal*FireLight(i.world);
       if(i.tint.a<=.1)
       {
           float t=_Time.y;
           float a=atan2(q.y,q.x+.00001);
           float d=length(q.xy);
           float burning=.8+.21*sin(a*7+t*2.85+cos(a*11-t*1.81)+d*3.2);
           if(i.tint.a<-.5)
           {
               // Occulted pupil with a thin incandescent limb.
               float edge=pow(rim,.7);
               float interference=sin(57*d+cos(a*31+t)*2.8-t*5);
               col=glint*(edge*5+(.038+.026*interference)*burning);
               col+=glint*_Iris*(2.37+.3*interference)*burning;
           }
           else col=metal*glint*burning*(1+1.9*_Iris);
       }
       float fog=RoadMist(eye,i.world,distance(i.world,eye),Sunlight(eye));
       return float4(lerp(col,Horizon(eye),fog),1);
   }
   ENDHLSL
  }
 }
}
