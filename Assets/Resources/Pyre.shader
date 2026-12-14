Shader "Wizarder/Pyre"
{
 SubShader
 {
  Tags { "Queue"="Transparent-30" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Blend One OneMinusSrcAlpha
   ZWrite Off
   ZTest Always
   Cull Front
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Cinder.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   float4 _Burn;     // seconds, turbulence seed, normal incidence, flame radius
   float4 _Surface;  // contact plane in local metres
   float4 _Up;

   // Gas initially moves downrange. The pressure front spreads out across
   // the struck surface and the cooler smoke rises through the dying flame.
   float4 plume(float3 p,float t)
   {
       float3 q=p/_Burn.w;
       float rise=dot(q,_Up.xyz);
       float skin=dot(float4(p,1),_Surface);
       float compression=_Burn.z*exp(-8*t);
       float3 lobe=q;
       lobe.z-=.26;
       lobe.z*=lerp(.74,1.48,compression);
       float dist=min(length(lobe),length(q+float3(0,0,.2))+.13);
       if(dist>1.42)return 0;
       float3 uv=(q-_Up.xyz*(t*.56))*2.54+_Burn.y;
       uv.z-=1.31*t;
       float swell=noise(uv*.78);
       float n=billow(uv+swell*1.66);
       float detail=noise(uv*4.21+n*3.85);
       float turbulence=(swell-.5)*.49+(n-.5)*.86+(detail-.5)*.17;
       // Instability at the edge of the front stretches small tongues out
       // from the core and leaves cooler pockets between them.
       float3 radial=q/max(.31,length(q));
       float ridges=noise(radial*4.8+float3(_Burn.y,t*2,0)+swell);
       float jets=smoothstep(.44,.91,ridges)*exp(-t*3.25);
       float lobes=dist-turbulence+.106-.49*jets;
       float burn=1-smoothstep(.18,.81,t);
       float fuel=.84-lobes+.11*rise;
       float surge=exp(-t*13);
       // A thin hot skirt splays out from the point of contact.
       float skirt=exp(-abs(skin)*5.8-6*t)*_Burn.z;
       fuel=max(fuel,.93-length(q)-.43+skirt*.8+turbulence*.55);
       float density=smoothstep(-.10,.26,fuel)*(1-smoothstep(1.16,1.41,dist));
       float heat=.17+fuel*1.04+(n-.46)*1.76+(detail-.52)*.61+surge*.79+skirt*.54;
       heat+=.47*jets+.18*exp(-abs(lobes-.42)*16)-.13*smoothstep(.57,.85,dist);
       heat+=.14*exp(-abs(lobes-.64)*17);
       heat-=t*1.24+.12*rise;
       float shadow=saturate(.48+.33*rise+.76*(n-.52)+.46*(swell-.5));
       float3 soot=lerp(float3(.008,.006,.006),float3(.112,.097,.085),shadow*shadow);
       float3 light=blackbody(heat)*burn*smoothstep(-.07,.27,heat);
       light+=float3(.29,.032,.002)*exp(-t*3.7)*saturate(fuel+.31);
       return float4(soot+light, density*(2.75+burn*2.3)/_Burn.w);
   }
   float4 frag(V i):SV_Target
   {
       float3 eye,ray;
       float start,end;
       if(!interval(i,eye,ray,start,end))return 0;
       float t=_Burn.x;
       // Trim the empty corners of the box before integration.
       float along=-dot(eye,ray);
       float3 close=eye+ray*along;
       float halfSpan=sqrt(max(0,2.89*_Burn.w*_Burn.w-dot(close,close)));
       start=max(start,along-halfSpan);
       end=min(end,along+halfSpan);
       if(end<=start)return 0;
       const int count=36;
       float dt=(end-start)/count;
       float jitter=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
       float4 result=0;
       float3 p=eye+ray*(start+dt*.5);
       [loop] for(int k=0;k<count;k++)
       {
           float4 f=plume(p+ray*((jitter-.5)*dt*.19),t);
           float opacity=1-exp(-f.a*dt);
           result+=(1-result.a)*opacity*float4(f.rgb,1);
           if(result.a>.974)break;
           p+=ray*dt;
           jitter=frac(jitter+.61803);
       }
       // A brief refractive pressure front around the gas, clipped by terrain.
       if(t<.25)
       {
           float3 nearest=eye+ray*clamp(-dot(eye,ray),start,end);
           float radius=length(nearest)/_Burn.w;
           float wave=exp(-abs(radius-1.14-t)*19)*(1-smoothstep(.04,.25,t));
           float2 uv=GetNormalizedScreenSpaceUV(i.pos);
           float2 shift=TransformWorldToViewDir(TransformObjectToWorldDir(nearest,false),false).xy/_Span.x/_Burn.w;
           float3 air=SampleSceneColor(saturate(uv-shift*(.018*wave)));
           result+=(1-result.a)*wave*float4(air,1);
       }
       return result*(1-smoothstep(.65,1.76,t));
   }
   ENDHLSL
  }
 }
}
