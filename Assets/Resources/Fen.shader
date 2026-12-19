Shader "Wizarder/Fen"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100"}
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   #include "Marches.hlsl"
   Texture2D _Road_nor_gl, _Rock_diff, _DriftNoise;
   float4 _Pressure;
   float4 _ReedStep[5];
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float depth:TEXCOORD1;};
   V vert(float3 p:POSITION,float2 uv:TEXCOORD0)
   {
       V o;o.pos=TransformWorldToHClip(p);
       o.p=p;o.depth=uv.x;
       return o;
   }
   float2 ripple(float2 p,float4 wave)
   {
       float2 delta=p-wave.xy;
       float life=_Time.y-wave.z;
       float d=max(.001,length(delta));
       float edge=d-1.61*life;
       float energy=wave.w*exp(-8*abs(edge)-1.56*life);
       return (delta/d)*sin(edge*31)*energy;
   }
   float4 frag(V i):SV_Target
   {
       clip(i.depth);
       float3 eye=_WorldSpaceCameraPos;
       float t=_Time.y;
       float d=distance(eye,i.p),day=Sunlight(eye);
       float2 p=i.p.xz;
       float2 textureWave=_Road_nor_gl.Sample(sampler_TrilinearRepeat,p*float2(.25,.31)+t*.017).xy-.5;
       textureWave+=_Road_nor_gl.Sample(sampler_TrilinearRepeat,p.yx*float2(.56,.37)-t*.015).yx-.5;
       float2 waves=textureWave*.18;
       waves+=.014*sin(float2(p.x*.92+p.y*4.3+t*2.1,p.y*5.6+p.x*2.5-t*1.45));
       [unroll] for(int k=0;k<5;k++)waves+=ripple(p,_ReedStep[k]);
       float2 impact=p-_OrraCast.xz;
       float fall=saturate(_OrraCast.w*.11)*saturate(1-length(impact)*.19);
       waves+=fall*.23*cos(length(impact)*12-t*10)*impact/max(.21,length(impact));
       float3 n=normalize(float3(waves.x,1,waves.y));
       float3 view=normalize(eye-i.p);
       float grazing=1-saturate(dot(view,n));
       float3 r=reflect(-view,n);
       float fresnel=.22+.72*pow(grazing,2.64);
       float grit=_Rock_diff.Sample(sampler_TrilinearRepeat,p*.34+waves*.16).r;
       float2 uv=GetNormalizedScreenSpaceUV(i.pos);
       float3 bottom=SampleSceneColor(saturate(uv+waves*.027*saturate(i.depth*4)));
       // Reflect the visible shore along a perturbed line of sight. Fade to
       // the green sky for offscreen samples and steep downwards views.
       float4 reflected=ComputeScreenPos(TransformWorldToHClip(i.p+r*18));
       float2 mirror=reflected.xy/max(.001,reflected.w);
       float edgeFade=saturate(1.04-2*max(abs(mirror.x-.5),abs(mirror.y-.5)));
       float3 canopy=SampleSceneColor(saturate(mirror));
       float3 reflection=Horizon(eye)*(.38+.61*saturate(r.y*4));
       float variation=_DriftNoise.SampleLevel(sampler_LinearRepeat,p*.0032+waves*.021,0).r;
       reflection=lerp(reflection,canopy,saturate(edgeFade*6)*.84)*(.64+.47*variation);
       float3 depthColor=float3(.011,.039,.028);
       float3 water=lerp(bottom*float3(.54,.86,.52),depthColor,saturate(i.depth*2.35));
       float3 sheen=lerp(water,reflection,fresnel);
       float grain=smoothstep(.19,.32,grit);
       float edge=1-smoothstep(.014,.082,i.depth);
       sheen=lerp(sheen,float3(.127,.172,.054)*(1+grit),grain*edge);
       sheen+=float3(.14,.31,.242)*pow(saturate(dot(r,normalize(float3(.44,.26,-.78)))),142);
       sheen+=float3(.041,.112,.057)*saturate(dot(waves,waves)*8.4);
       sheen+=FireLight(i.p)*(.23+1.35*fresnel)*(.57+3.12*grit);
       float fog=RoadMist(eye,i.p,d,day);
       return float4(lerp(sheen,Horizon(eye),fog)*(1-_Pressure.y),smoothstep(0,.037,i.depth));
   }
   ENDHLSL
  }
 }
}
