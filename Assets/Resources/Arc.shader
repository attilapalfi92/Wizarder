Shader "Wizarder/Arc"
{
 Properties { [HideInInspector] _SoftStrike ("Fade at surfaces",Float)=0 }
 SubShader
 {
  Tags {"Queue"="Transparent+5" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Blend One One
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   float _SoftStrike;
   struct V {float4 p:SV_POSITION;float3 uv:TEXCOORD0;float4 tint:COLOR;float depth:TEXCOORD1;};
   V vert(float3 p:POSITION,float3 uv:TEXCOORD0,float4 c:COLOR)
   {
       V o;o.p=TransformObjectToHClip(p);o.uv=uv;o.tint=c;
       o.depth=o.p.w;
       o.tint.rgb*=smoothstep(.09,.43,o.p.w);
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
       float2 i=floor(p),f=frac(p);
       f=f*f*(3-2*f);
       return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
   }
   float4 frag(V i):SV_Target
   {
       float3 c=i.tint.rgb;
       if(i.uv.z<.5)
       {
           float x=abs(i.uv.x),aa=max(fwidth(i.uv.x),.001);
           float core=saturate((.075-x)/aa+.5)*min(1,.16/aa);
           float glow=.57*exp(-x*10)+.11*pow(saturate(1-x),2);
           c=c*glow+(.48*c+.56*max(c.r,max(c.g,c.b)))*core;
       }
       else
       {
           float2 p=i.uv.xy;
           float d=saturate(1-length(p));
           if(i.uv.z>1.5)
           {
               float2 q=p*3+_Time.y*float2(.2,-.84);
               float cloud=noise(q)+.53*noise(q*2.7)+.27*noise(q*6.2);
               c*=d*d*smoothstep(.44,1.35,cloud);
           }
           else c*=d*d*d;
       }
       // Keep a struck silhouette visible through the sparks. These
       // particles can overlap six or more times in a rapid sequence.
       [branch] if(_SoftStrike>.5)
       {
           float depth=SampleSceneDepth(GetNormalizedScreenSpaceUV(i.p));
           float gap=LinearEyeDepth(depth,_ZBufferParams)-i.depth;
           float fog=step(1.5,i.uv.z);
           float amount=smoothstep(.03,lerp(1.18,2.18,fog),gap);
           c*=lerp(lerp(.32,.11,fog),1,amount);
       }
       return float4(c,0);
   }
   ENDHLSL
  }
 }
}
