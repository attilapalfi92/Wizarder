Shader "Wizarder/Lantern glass"
{
 SubShader
 {
  Tags { "Queue"="Transparent+4" "RenderPipeline"="UniversalPipeline" }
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
   float _Iris;
   struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 tint:COLOR; float phase:TEXCOORD1; };
   V vert(float3 p:POSITION,float4 uv:TEXCOORD0,float4 c:COLOR)
   {
       V o;
       float3 world=TransformObjectToWorld(p);
       float phase=p.x*.73+p.y*2.95+p.z*4.65;
       float t=_Time.y;
       float flicker=1+.083*sin(t*3.1+phase)+.041*cos(t*8-phase*2);
       // Moths wander about fixed pools. Light at the Last Lens changes
       // colour as the sighting rings align.
       if(c.a>1.5 && c.a<2.5)
       {
           world+=float3(cos(t*.52+phase)*.84,sin(t+phase)*.32,sin(.36*t+phase*2)*.83);
           flicker*=pow(.54+.46*cos(t*1.65+phase),2);
       }
       if(c.a>2.5 && c.a<4.5)
       {
           float3 light=lerp(float3(1,.47,.13),float3(.09,.78,1),_Iris);
           if(c.a>3.5)light=SignalColour(world,light)*.73;
           flicker*=1+_Iris*.82;
           c.rgb*=light;
       }
       // Each tongue rises from its own coal and bends into a passing
       // spell. Keep a fixed root on the bowl when the camera pitches.
       if(c.a>4.5)
       {
           phase+=world.z*1.78+world.x*.63+p.x*9.18;
           float2 gust=SpellGust(world);
           if(c.a>5.5)
           {
               float age=frac(phase*.764+t*(.65+.25*sin(phase*3.1)));
               float plume=age*(1.45+.71*sin(phase));
               world.y+=plume;
               world.xz+=plume*(float2(.32+.17*cos(phase+age*7),.19*sin(phase*3-age*4))+.71*gust);
               flicker*=sin(3.14159*age)*(1-age);
           }
           else
           {
               float h=uv.y*.5+.5;
               world.xz+=h*h*(float2(.181+.1*cos(t*4.9+phase),.063*sin(t*6.2-phase))+.45*gust);
               world.y+=h*uv.w*(.21*sin(t*7.2+phase)+.073*cos(t*13.1-phase));
           }
       }
       float3 eye=_WorldSpaceCameraPos;
       float d=distance(eye,world);
       float air=1-RoadMist(eye,world,d,Sunlight(eye));
       float visibility=smoothstep(.4,2.7,d)*smoothstep(540,338,d);
       float2 corner=uv.xy*uv.zw;
       float3 vertical=(c.a>4.5 && c.a<5.5)?float3(0,1,0):UNITY_MATRIX_V[1].xyz;
       world+=UNITY_MATRIX_V[0].xyz*corner.x+vertical*corner.y;
       o.pos=TransformWorldToHClip(world);
       o.tint=float4(c.rgb*flicker*visibility*pow(saturate(air),.69),c.a);
       o.uv=uv.xy;
       o.phase=phase;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float2 p=i.uv;
       float r=length(p);
       float flare=saturate(1-r);
       float hotSpot=exp2(-r*31);
       float star=exp2(-min(abs(p.x)*83,abs(p.y)*123)-r*9);
       float intensity=flare*flare*flare*.27;
       float3 shade=i.tint.rgb;
       if(i.tint.a>5.5)intensity=flare*flare;
       else if(i.tint.a>4.5)
       {
           float h=p.y*.5+.5;
           float t=_Time.y;
           float wave=h*9.8-t*9.1+i.phase;
           float curl=sin(wave+.51*cos(wave*1.9))+.51*sin(wave*2.31-t*2.2);
           float core=1-abs(p.x+curl*(.08+.125*h))-.88*h;
           float heat=saturate(core+.09*sin(31*p.x+wave));
           float fade=(1-smoothstep(.69,1,h))*(1-smoothstep(.77,1,abs(p.x)));
           intensity=heat*fade*smoothstep(0,.16,h)*.79;
           shade*=lerp(float3(1,.29,.054),float3(1.4,1.22,1.17),smoothstep(.24,.87,heat));
       }
       else if(i.tint.a>.5)intensity+=hotSpot*2.7+star*.63;
       return float4(intensity*shade,0);
   }
   ENDHLSL
  }
 }
}
