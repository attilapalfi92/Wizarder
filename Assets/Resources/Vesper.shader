Shader "Wizarder/Vesper"
{
 SubShader
 {
  Tags {"Queue"="Transparent+1" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   ZWrite Off
   Blend One OneMinusSrcAlpha
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   struct V {float4 p:SV_POSITION;float3 uv:TEXCOORD0;float4 tint:COLOR;float3 world:TEXCOORD1;};
   V vert(float3 p:POSITION,float3 uv:TEXCOORD0,float4 c:COLOR)
   {
       V o;o.p=TransformObjectToHClip(p);o.uv=uv;o.tint=c;o.world=p;
       return o;
   }
   float4 frag(V i, bool front:SV_IsFrontFace):SV_Target
   {
       float u=i.uv.x,v=i.uv.y,t=_Time.y;
       float3 c=i.tint.rgb;
       if(i.uv.z<.5)
       {
           // Hollow dark fuller between hot edges. Each bevel reflects a
           // different strip of the environment as the wrist rolls.
           float x=abs(frac(.5*u)*2-1);
           float2 uv=GetNormalizedScreenSpaceUV(i.p);
           float3 crystal=SampleSceneColor(saturate(uv+.027*float2(sin(u*3.14),cos(v*3.14))));
           float etch=smoothstep(.79,.95,sin(v*117+x*6))*smoothstep(.45,.32,x);
           float shine=pow(saturate(sin(v*8-t*12+x*.63)),16);
           float filigree=smoothstep(.87,.95,x)+.64*smoothstep(.033,.004,abs(x-.23));
           return float4(crystal*.37+c*(.09+.34*x+.42*etch+filigree+shine)+filigree*.47, .93);
       }
       if(i.uv.z<1.5)
       {
           float fade=pow(saturate(1-v),2)*smoothstep(0,.25,u);
           float wisps=pow(.5+.5*sin(48*u+2*sin(u*17+4*v)+7*v),5);
           float light=.14+.21*wisps+.63*pow(u,6)+1.47*exp(-abs(u-.98)*108);
           light*=.74+.26*sin(18*v+u*3);
           light+=.75*exp(-abs(v-.01)*45);
           return float4(c*fade*light,fade*.17);
       }
       if(i.uv.z<2.5)
       {
           float vein=pow(.5+.5*cos(38*u+sin(16*v+5*u)*.54+3*v),15);
           float3 ember=lerp(float3(.054,.002,.004),float3(.83,.103,.002),saturate(.57*v+vein*.81));
           ember*=.54+.46*sin(9*v+2*u);
           float ocellus=length((float2(u,v)-float2(.26,.67))*float2(1.9,1));
           ember*=smoothstep(.072,.11,ocellus);
           ember+=float3(1,.68,.23)*(smoothstep(.93,1,v)+smoothstep(.025,0,abs(ocellus-.113)));
           return float4(c*ember*i.tint.a,i.tint.a);
       }
       // Water shell. Displace the opaque scene by the optical thickness
       // normal. Reflections at grazing angles separate the two boundaries.
       float3 n=normalize(cross(ddy(i.world),ddx(i.world)));
       float3 view=normalize(_WorldSpaceCameraPos-i.world);
       float2 flow=float2(6.283185*u,3.14159*v);
       float a=flow.x,b=flow.y;
       float q=sin(7*a+4*b+t)+.5*cos(15*a-9*b-t);
       float eddy=cos(8*b+q-3*t)+.36*sin(31*b+3*q+4*t);
       float2 offset=mul((float3x3)UNITY_MATRIX_V,n).xy;
       float2 uv=GetNormalizedScreenSpaceUV(i.p);
       float fres=pow(1-saturate(abs(dot(view,n))),2.3);
       float3 sea=SampleSceneColor(saturate(uv+(.039+.006*eddy)*offset+.0019*float2(q,eddy)));
       float vein=pow(saturate(1-abs(sin(b*19+2*q+eddy+t*2))),11);
       float sheen=saturate(dot(n,normalize(float3(-.38,.64,-.46))));
       float3 water=sea*float3(.46,.88,.98)+float3(.003,.028,.055);
       water+=float3(.16,.68,.74)*(fres*1.41+vein*.78+.14*saturate(eddy));
       water+=.67*pow(sheen,13);
       float alpha=i.tint.a*(front?.28:.53);
       return float4(water*alpha,alpha);
   }
   ENDHLSL
  }
 }
}
