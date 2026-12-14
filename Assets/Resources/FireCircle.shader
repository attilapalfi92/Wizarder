Shader "Wizarder/CinderVolume"
{
 SubShader
 {
  Tags {"Queue"="Transparent-31" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   // The back of a closed box bounds the integration even from inside the fire.
   Cull Front
   ZTest Always
   ZWrite Off
   Blend One OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ DISC
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   TEXTURE3D(_Eddies);
   float4 _Field; // clock, strength, release progress, major radius
   float4 _Span, _Lean;
   struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;};
   V vert(float3 p:POSITION)
   {
       V o;
       o.world=TransformObjectToWorld(p);
       o.pos=TransformWorldToHClip(o.world);
       return o;
   }
   float noise(float3 p)
   {
       return SAMPLE_TEXTURE3D_LOD(_Eddies,sampler_LinearRepeat,p/48,0).r;
   }
   float billow(float3 p)
   {
       float n=noise(p);
       float detail=noise(p.zxy*2.37+n*1.64);
       return .54*n+.31*detail+.15*noise(p.yzx*5.8+detail*2.35);
   }
   float2 sampleFire(float3 p)
   {
       float t=_Field.x, charge=_Field.y, merge=_Field.z;
       #if defined(DISC)
           // A torus of liquid fire wrapped around a spinning, lenticular core.
           // Both the turbulent rim and the vortex inside have a vertical profile.
           float3 q=p/_Field.w;
           float r=length(q.xz);
           if(r>1.45 || abs(q.y)>.48)return 0;
           float a=4.4*r-3.6*t;
           float2 spiral=mul(float2x2(cos(a),sin(a),-sin(a),cos(a)),q.xz);
           float3 uv=float3(spiral*3.35,q.y*1.84-t*1.25);
           uv.xy+=.72*noise(float3(q.xz*5,t*1.94+q.y));
           float n=billow(uv);
           float vein=noise(uv*3.54+n*2.15);
           float fine=noise(uv*7.8+n*4.37+vein);
           float edge=r-.834+(n-.5)*.235;
           float shell=length(float2(edge,q.y*1.12));
           float core=.128-.058*r*r-abs(q.y)+(n-.5)*.19;
           float fire=.181-shell+(vein-.5)*.114+(n-.48)*.285;
           float2 u=spiral/max(.001,r);
           float arms=u.x*(4*u.x*u.x-3);
           float form=smoothstep(-.32,.22,arms*.62+charge*2.24-1.18+(vein-.5)*.42);
           float mass=max(fire,core-.23*(1-charge)-.62*smoothstep(.78,1.35,r));
           // Fine incandescent filaments between dark channels of swirling gas.
           float streak=abs(edge+.042+(vein-.5)*.062);
           float heat=.174+1.22*mass+.055*merge-.29*abs(q.y);
           heat+=(n-.46)*1.45+(vein-.52)*.68+(fine-.5)*.31;
           heat+=.45*exp(-streak*9)+.61*exp(-streak*83);
           heat+=.48*exp(-abs(q.y+.022*(vein-.5))*33)*smoothstep(.8,1.034,r);
           float density=smoothstep(-.073,.062,mass)*form*charge;
           density*=smoothstep(.045,.43,heat);
           return float2(density*10/max(.21,_Field.w),heat);
       #else
           // Feet, body and tips of each flame advect at different speeds.
           float h=p.y/_Lean.w+.5;
           float2 xz=p.xz-_Lean.xz*(h-.5);
           float radius=length(xz);
           float d=radius-_Field.w;
           if(abs(d)>.65 || h>1 || h<0)return 0;
           // Stretch eddies up into tapered, wind-swept tongues. The rolling
           // curls share a flow from front to back but vary across the fuel bed.
           float2 radial=xz/max(radius,.56);
           float2 tangent=float2(-radial.y,radial.x);
           float3 uv=float3(radial*4.4,h*2.84-t*3.65);
           float drift=noise(uv*.61+float3(0,0,t*.46));
           uv.xy+=tangent*(.91*h+(drift-.5)*2.1+.39*sin(t*2.5+h*5));
           uv.xy+=radial*d*1.47;
           float n=billow(uv);
           float fine=noise(uv*3.25+n*2.87);
           float offset=(drift-.5)*.44+(n-.5)*.18;
           float wall=abs(d-offset+.061*h);
           float plume=1.13-h*1.37-wall*(2.87+.94*h)+(n-.48)*2.23+(fine-.5)*.46;
           float heat=plume*.72+.21*(1-h)+.32*(fine-.35);
           float density=smoothstep(-.043,.25,plume)*(1-smoothstep(.87,1,h));
           density*=smoothstep(0,.19,charge)*(1-smoothstep(.61,1,merge));
           return float2(density*6.2,heat);
       #endif
   }
   float3 blackbody(float heat)
   {
       float3 c=float3(1.77,.043,.002)*smoothstep(.035,.33,heat);
       c+=float3(1.7,.64,.014)*smoothstep(.31,.68,heat);
       c+=float3(2.65,3.12,.91)*smoothstep(.6,.98,heat);
       return c;
   }
   float4 frag(V i):SV_Target
   {
       float3 view=normalize(i.world-_WorldSpaceCameraPos);
       float3 ray=mul((float3x3)UNITY_MATRIX_I_M,view)*_Span.xyz;
       float3 eye=TransformWorldToObject(_WorldSpaceCameraPos)*_Span.xyz;
       float3 inv=rcp(lerp(ray,.00001,step(abs(ray),.00001)));
       float3 a=(-.5*_Span.xyz-eye)*inv, b=(.5*_Span.xyz-eye)*inv;
       float3 nearT=min(a,b), farT=max(a,b);
       float start=max(.08,max(max(nearT.x,nearT.y),nearT.z));
       float end=min(min(farT.x,farT.y),farT.z);
       float scene=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)),_ZBufferParams);
       end=min(end,scene/max(.001,-TransformWorldToViewDir(view).z));
       if(end<=start)return 0;
       #if defined(DISC)
           const int count=28;
       #else
           // Clip against the slanted outer cylinder. Keep the sample grid
           // anchored to the entry point as terrain moves behind the flame.
           float2 axis=ray.xz-ray.y*_Lean.xz/_Lean.w;
           float2 base=eye.xz-eye.y*_Lean.xz/_Lean.w;
           float a2=dot(axis,axis);
           float b2=dot(base,axis);
           float outer=_Field.w+.65;
           float det=b2*b2-a2*(dot(base,base)-outer*outer);
           if(det<0)return 0;
           if(a2>1e-6)
           {
               float chord=sqrt(det);
               start=max(start,(-b2-chord)/a2);
               end=min(end,(-b2+chord)/a2);
           }
           if(end<=start)return 0;
           const int count=44;
       #endif
       float dt=(end-start)/count;
       #if !defined(DISC)
           dt=max(.047,dt);
       #endif
       float jitter=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
       float3 p=eye+ray*(start+dt*.5);
       float4 result=0;
       [loop] for(int k=0;k<count;k++)
       {
           float span=min(dt,end-start-k*dt);
           if(span<=0)break;
           // Stagger consecutive samples to avoid aligned bands at grazing angles.
           float2 f=sampleFire(p+ray*((jitter-.5)*.28*span+.5*(span-dt)));
           jitter=frac(jitter+.61803399);
           p+=ray*dt;
           float opacity=1-exp(-f.x*span);
           result+=(1-result.a)*opacity*float4(blackbody(f.y),1);
           if(result.a>.975)break;
       }
       return result;
   }
   ENDHLSL
  }
 }
}
