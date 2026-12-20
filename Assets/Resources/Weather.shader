Shader "Wizarder/Weather"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-72" }
  Pass
  {
   Cull Off
   ZWrite Off
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 4.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   #include "Marches.hlsl"
   Texture2D _DriftNoise;
   float _WeatherCover;
   struct V { float4 pos:SV_POSITION;float4 uv:TEXCOORD0;float4 tint:COLOR;float eyeZ:TEXCOORD1; };
   V vert(float3 p:POSITION,float4 uv:TEXCOORD0,float4 c:COLOR)
   {
       V o;
       float3 eye=_WorldSpaceCameraPos;
       float t=_Time.y;
       float phase=c.r*73.51;
       float fen=FenMist(eye),trees=Firwood(eye);
       float high=Highlands(eye);
       float snow=high*smoothstep(28,57,Snowpack(eye));
       float dust=BasinLight(eye)*max(smoothstep(94,165,-eye.x),.56*Sunlands(eye));
       float3 world;
       float2 size;
       float3 pigment;
       float opacity;
       if(c.a<.5)
       {
           // Give each population its own fixed velocity field and fade
           // between them. Varying speed with the camera position would
           // multiply each change in climate by the whole session length.
           float3 box=float3(31,16,31);
           float flake=1-step(.1,c.a),flower=step(.3,c.a);
           float sand=1-flake-flower;
           float3 drift=flake*float3(1.54,-1.36,.53)+sand*float3(4.1,-.24,-.56)+flower*float3(.36,-.12,.26);
           drift*=.72+.51*c.g;
           float3 travel=drift*t+float3(.63*cos(t*.67+phase),.19*sin(t*1.43+phase),.51*sin(t*.56+phase));
           float3 seed=frac(p+(travel-eye)/box)-.5;
           world=eye+seed*box;
           world.xz+=SpellGust(world)*.87;
           float edge=max(abs(seed.x),max(abs(seed.y),abs(seed.z)));
           float d=distance(eye,world);
           float meadow=max(.62*trees,high*(1-snow));
           float activity=meadow*flower+snow*flake+dust*sand*.88;
           float width=lerp(.003,.014,c.r)+flake*.011;
           size=width*float2(1+sand*4,1+flake*.46);
           pigment=lerp(float3(1,.69,.27),float3(.79,.864,1),flake);
           pigment=lerp(pigment,float3(1,.47,.134),sand);
           float light=sin(phase+2*t);
           opacity=(.36+.22*light)*activity*(1-smoothstep(.32,.49,edge))*smoothstep(.82,2.4,d);
           opacity*=1-_WeatherCover;
           if(eye.y>525 || eye.z>0)opacity=0;
       }
       else if(c.a<.92)
       {
           // Powder tears off the leeward side of a ridge. Anchor it
           // in world space so turning the camera never reverses the wind.
           bool summit=c.a>.72;
           float d=distance(eye,p);
           float beat=.5+.5*sin(.29*t+.015*p.x-.009*p.z+.74*sin(.55*t+phase));
           float gust=smoothstep(.03,.98,beat);
           float3 wind=float3(.947,0,.321);
           float head=summit ? 19+gust*14+c.g*7 : .7+3*gust;
           float width=summit ? 31+18*c.g+14*gust : 6.4+5.1*c.g+2.6*gust;
           float height=summit ? 5.6+6.9*c.b+3*gust : .69+.73*c.b+.44*gust;
           float along=head+width*uv.x;
           world=p+wind*along;
           world.y+=uv.y*height+(summit ? .17*along-1.1 : .11*sin(.83*t+phase)+.046*along);
           float side=dot(wind,UNITY_MATRIX_V[0].xyz);
           // Add depth when sighting directly along the wind.
           world+=UNITY_MATRIX_V[0].xyz*(height*uv.x*(side<0?-1:1)*(1-abs(side)));
           if(!summit)world.xz+=SpellGust(p)*.85;
           size=0;
           pigment=lerp(Horizon(eye),float3(.88,.923,1),.71+.23*gust);
           opacity=(.148+.34*gust)*Highlands(eye);
           opacity*=summit ? smoothstep(36,91,d)*(1-smoothstep(482,779,d))
                           : smoothstep(4,11,d)*(1-smoothstep(72,119,d));
           if(opacity<.001)world=p;
       }
       else
       {
           // Wisps stay in the dips, on the windward dunes, and over
           // flooded margins. Fade through nearby trunks and ridges.
           float d=distance(eye,p);
           world=p+float3(2.74*sin(phase+t*.129),.21*cos(phase+t*.32),1.37*cos(phase+t*.18));
           float height=1.26+1.89*c.b;
           size=float2(11.7+8.8*c.g,height);
           pigment=Horizon(eye)*lerp(float3(1.27,1.39,1.27),float3(1.39,1.14,.83),dust);
           float air=fen*.24+trees*.17+high*.13+dust*.23;
           opacity=air*smoothstep(7,19,d)*(1-smoothstep(72,114,d));
       }
       size*=step(.001,opacity);
       world+=UNITY_MATRIX_V[0].xyz*(size.x*uv.x)+UNITY_MATRIX_V[1].xyz*(size.y*uv.y);
       o.pos=TransformWorldToHClip(world);
       o.eyeZ=o.pos.w;
       o.uv=float4(uv.xy,phase,c.a);
       o.tint=float4(pigment,opacity);
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float2 p=i.uv.xy;
       float alpha=saturate(1-dot(p,p));
       if(i.uv.w>.5)
       {
           float t=_Time.y;
           bool powder=i.uv.w<.92;
           float2 field=powder ? p*float2(4.1,2.21)+float2(i.uv.z-t*(i.uv.w<.72?1.48:.69),.17*t)
                               : p*float2(4.6,1.38)+float2(i.uv.z-.46*t,.097*t);
           float density=_DriftNoise.SampleLevel(sampler_LinearRepeat,field/256,0).r;
           density+=.46*_DriftNoise.SampleLevel(sampler_LinearRepeat,field*.013,0).r;
           density+=.23*_DriftNoise.SampleLevel(sampler_LinearRepeat,field*.047,0).r;
           float depth=SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos));
           float surface=LinearEyeDepth(depth,_ZBufferParams);
           float contact=smoothstep(0,powder?(i.uv.w>.72?4.6:.56):1.17,surface-i.eyeZ);
           if(powder)
           {
               density+=.21*_DriftNoise.SampleLevel(sampler_LinearRepeat,
                   (field-float2(t*.52,.08*t))*float2(.037,.127),0).r-.041;
               alpha*=smoothstep(-.93,-.38,p.x);
           }
           alpha*=alpha*smoothstep(.37,1.44,density)*contact;
       }
       return float4(i.tint.rgb,i.tint.a*alpha);
   }
   ENDHLSL
  }
 }
}
