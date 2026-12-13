Shader "Wizarder/Pyre"
{
 SubShader
 {
  Tags { "Queue"="Transparent-30" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Blend One OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   float4 _Burn; // clock, charge, burst, plume seed
   struct V {float4 pos:SV_POSITION; float2 p:TEXCOORD0;};
   V vert(float3 p:POSITION)
   {
       V o;
       o.pos=TransformObjectToHClip(p);
       o.p=p.xy*2;
       return o;
   }
   float hash(float2 p)
   {
       float3 q=frac(p.xyx*float3(.1031,.103,.0973));
       q+=dot(q,q.yzx+33.33);
       return frac((q.x+q.y)*q.z);
   }
   float noise(float2 p)
   {
       float2 f=frac(p), i=floor(p);
       f=f*f*(3-2*f);
       return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                   lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
   }
   float turbulence(float2 p)
   {
       float sum=0;
       float amp=.53;
       [unroll] for(int j=0;j<5;j++)
       {
           sum+=amp*abs(2*noise(p)-1);
           amp*=.5;
           p=mul(float2x2(1.74,1.16,-1.16,1.74),p)+13;
       }
       return sum;
   }
   float3 flame(float heat)
   {
       float3 color=float3(1.8,.042,.001)*smoothstep(.04,.41,heat);
       color+=float3(2,.67,.014)*smoothstep(.31,.71,heat);
       color+=float3(3,3.7,1.16)*smoothstep(.59,.98,heat);
       return color;
   }
   float4 frag(V i):SV_Target
   {
       float2 p=i.p;
       float r=length(p);
       clip(1-r);
       float t=_Burn.x;
       if(_Burn.z<.5)
       {
           // The texture spirals across the face while the entire disc banks in world space.
           float a=3.9*r-t*3;
           float2 q=mul(float2x2(cos(a),sin(a),-sin(a),cos(a)),p);
           float f=turbulence(q*4.5+t*.55);
           float detail=turbulence(q*12+f*3-t);
           float edge=r-.54+.115*(f-.36);
           float crest=exp(-abs(edge)*12);
           float wisps=saturate(1-r*1.14);
           float heat=crest*.84+(f+detail-.49)*wisps*1.47+wisps*.14;
           heat+=exp(-abs(r-.46+.04*f)*105)*.56;
           float mask=smoothstep(.035,.36,heat)*(1-smoothstep(.72,.98,r));
           return float4((flame(heat)*mask+float3(.46,.036,.002)*crest)*_Burn.y,mask*_Burn.y);
       }
       float seed=_Burn.w;
       float2 q=p*2.5+seed*17-float2(.18,1.27)*t;
       float f=turbulence(q+turbulence(q*.91+t*.31));
       float billow=turbulence(q*1.86+f*2.8-t*.83);
       float rim=r+(f-.42)*.46+(billow-.41)*.23;
       float density=1-smoothstep(.34,.74,rim);
       float heat=1.02-rim*1.17+(billow-.27)*1.06-1.04*t+.38*exp(-14*t);
       float alpha=density*(1-smoothstep(.59,1.72,t))*(1-smoothstep(.78,1,r));
       float3 smoke=lerp(float3(.018,.012,.011),float3(.18,.136,.11),f);
       float3 c=smoke+flame(heat)*.87;
       float ring=exp(-abs(r-t*3.6)*53)*saturate(1-t*3.7)*(1-smoothstep(.87,1,r));
       float3 shock=SampleSceneColor(saturate(GetNormalizedScreenSpaceUV(i.pos)+p*.038*ring));
       return float4(c*alpha+(shock+.3)*ring*(1-alpha),alpha+ring*(1-alpha));
   }
   ENDHLSL
  }
 }
}
