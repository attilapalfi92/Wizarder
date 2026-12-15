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
           float wisps=pow(.5+.5*sin(91*u+2*sin(u*37+4*v)+7*v),6);
           float light=.12+.24*wisps+.49*pow(u,6)+1.31*exp(-abs(u-.98)*134);
           return float4(c*fade*light,fade*.17);
       }
       if(i.uv.z<2.5)
       {
           float vein=pow(.5+.5*cos(38*u+sin(16*v+5*u)*.54+3*v),15);
           float3 ember=lerp(float3(.05,.002,.001),float3(1,.19,.002),saturate(.87*v+vein*.56));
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
       float3 water=sea*float3(.45,.91,.97)+float3(.002,.054,.084);
       water+=float3(.16,.68,.74)*(fres*1.41+vein*.78+.14*saturate(eddy));
       water+=.67*pow(sheen,13);
       float alpha=i.tint.a*(front?.38:.62);
       return float4(water*alpha,alpha);
   }
   ENDHLSL
  }
 }
}
