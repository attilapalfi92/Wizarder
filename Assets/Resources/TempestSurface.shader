Shader "Wizarder/TempestSurface"
{
 SubShader
 {
  Tags { "Queue"="Transparent-11" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Blend One OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   TEXTURE3D(_Eddies);
   float hash3(float3 p){return SAMPLE_TEXTURE3D_LOD(_Eddies,sampler_LinearRepeat,p/48,0).r;}
   struct Out
   {
       float4 pos:SV_POSITION;
       float3 p:TEXCOORD0;
       float3 n:TEXCOORD1;
       float3 uv:TEXCOORD2;
       float4 color:COLOR;
   };
   Out vert(float3 p:POSITION,float3 n:NORMAL,float3 uv:TEXCOORD0,float4 tint:COLOR)
   {
       Out o;
       o.p=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.p);
       o.n=n;o.uv=uv;o.color=tint;
       o.color.a*=smoothstep(.21,.86,o.pos.w);
       return o;
   }
   float4 frag(Out i):SV_Target
   {
       float3 view=normalize(_WorldSpaceCameraPos-i.p);
       float2 screen=GetNormalizedScreenSpaceUV(i.pos);
       float2 q=i.uv.xy;
       float alpha=saturate(i.color.a);
       float3 c;
       if(i.uv.z<.5)
       {
           // Flow coordinates are advected with the water in C#. Crossing
           // scales of capillary ripples break up the mirror and feed foam.
           float3 st=float3(cos(q.x)*3,sin(q.x)*3,q.y*1.7);
           float swell=hash3(st);
           float3 ripples=st*2.7+swell*1.34;
           float a=hash3(ripples), b=hash3(ripples.yzx+1.47);
           float froth=hash3(st*8.3+float3(a,b,swell)*1.73);
           float3 n=normalize(i.n+float3(a-.5,b-.5,swell-.5)*.76);
           n=dot(n,view)<0?-n:n;
           float grazing=pow(1-saturate(dot(view,n)),3);
           float3 r=reflect(-view,n);
           float2 bend=TransformWorldToViewDir(n,false).xy*(.027+.03*a);
           float3 refracted=SampleSceneColor(saturate(screen+bend));
           float3 depths=lerp(float3(.002,.018,.043),float3(.004,.196,.29),swell*.74+b*.26);
           float3 sky=lerp(float3(.014,.041,.069),float3(.26,.53,.67),saturate(.31+.7*r.y));
           c=depths+refracted*float3(.17,.53,.64);
           c=lerp(c,sky,.13+.73*grazing);
           float spec=pow(saturate(dot(r,normalize(float3(-.44,.88,.31)))),27);
           float ridge=smoothstep(.66,.94,b*.47+froth*.53);
           c+=float3(.78,1.22,1.49)*(spec*1.86+ridge*.5);
           float bubbles=smoothstep(.68,.9,.27*a+.33*swell+.4*froth+i.color.r);
           c=lerp(c,float3(.66,1.04,1.21)*(.76+froth*.47),bubbles);
       }
       else if(i.uv.z>1.5 && i.uv.z<3.5)
       {
           if(i.uv.z<2.5)
           {
               float d=dot(q,q);
               alpha*=1-smoothstep(.58,1,d);
               float pearl=pow(saturate(1-length(q-float2(-.27,.32))),4);
               c=i.color.rgb*(.31+.57*d+pearl*3.36);
           }
           else
           {
               alpha*=1-smoothstep(.67,1,abs(q.x+.17*q.y)*.75+abs(q.y)*.6);
               c=i.color.rgb*lerp(.35,1.24,step(q.x,q.y));
           }
       }
       else if(i.uv.z>4.5)
       {
           float x=.5+.5*q.x;
           float crest=exp(-abs(x-.11)*37);
           float2 direction=normalize(float2(ddx(x),ddy(x))+.000001);
           float2 bend=direction*(.049*cos(x*8))*saturate(1-x);
           float3 scene=SampleSceneColor(saturate(screen+bend));
           float pulse=.48+.52*hash3(float3(q.y*3,8*x,_Time.y*4));
           c=scene*(.71+.47*pulse)+i.color.rgb*pulse*(crest+.041);
           alpha*=smoothstep(0,.081,x)*(1-smoothstep(.22,.96,x));
       }
       else
       {
           // A compressed leading edge followed by stretched vapor filaments.
           float x=q.x*.5+.5;
           float3 st=float3(q.y*1.62,x*5.5,_Time.y*1.93);
           float cloud=hash3(st);
           float ripple=hash3(st*float3(1.41,3.7,1)+cloud*.62);
           float threads=hash3(st*float3(2.13,7.1,1)+ripple*.39);
           float a=saturate(.18+.53*cloud+.29*ripple);
           float band=saturate(x+(.13*ripple-.06)*x);
           float rise=smoothstep(0,.09,band);
           float edge=exp(-abs(band-.103)*35);
           float body=rise*(1-smoothstep(.11,.97,band))*a;
           float streak=pow(saturate(threads*.58+ripple*.42),5);
           float2 normal=normalize(float2(ddx(x),ddy(x))+.000001);
           float2 offset=normal*(.011+.019*cloud)*(band-.64);
           float3 scene=SampleSceneColor(saturate(screen+offset));
           float rim=i.uv.z>3.5?1.46:.86;
           c=scene*(.37+.41*a)+i.color.rgb*(.09+.31*ripple+streak*2.6+edge*rim);
           alpha*=saturate(body*(.58+threads)+edge*.78);
       }
       return float4(c*alpha,alpha);
   }
   ENDHLSL
  }
 }
}
