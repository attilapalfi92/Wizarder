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
   #include "Cinder.hlsl"
   float4 _Field; // clock, strength, release progress, major radius
   float4 _Lean, _NearArc;
   float2 sampleFire(float3 p)
   {
       float t=_Field.x, charge=_Field.y, merge=_Field.z;
       #if defined(DISC)
           // A torus of liquid fire wrapped around a spinning, lenticular core.
           // Both the turbulent rim and the vortex inside have a vertical profile.
           float3 q=p/_Field.w;
           // Compress the volume along its normal, keeping a rounded cross-section.
           q.y*=1.75;
           float r=length(q.xz);
           if(r>1.45 || abs(q.y)>.48)return 0;
           float warp=noise(float3(q.xz*2.6,t*1.53));
           float a=3.72*r-3.18*t+.38*(warp-.5);
           float2 spiral=mul(float2x2(cos(a),sin(a),-sin(a),cos(a)),q.xz);
           float3 uv=float3(spiral*3.35,q.y*1.84-t*1.25);
           uv.xy+=.72*noise(float3(q.xz*5,t*1.94+q.y));
           float n=billow(uv);
           float vein=noise(uv*3.54+n*2.64);
           float fine=noise(uv*7.8+n*4.37+vein);
           float edge=r-.804+(n-.5)*.28+(warp-.5)*.11;
           float shell=length(float2(edge,q.y*1.12));
           float core=.128-.058*r*r-abs(q.y)+(n-.5)*.19;
           float fire=.172-shell+(vein-.5)*.137+(n-.48)*.31;
           float2 u=spiral/max(.001,r);
           float arms=u.x*(4*u.x*u.x-3);
           float form=smoothstep(-.32,.22,arms*.62+charge*2.24-1.18+(vein-.5)*.42);
           float mass=max(fire,core-.23*(1-charge)-.62*smoothstep(.78,1.35,r));
           // Fine incandescent filaments between dark channels of swirling gas.
           float streak=abs(edge+.042+(vein-.5)*.062);
           float heat=.207+1.21*mass+.05*merge-.29*abs(q.y);
           heat+=(n-.46)*1.45+(vein-.52)*.68+(fine-.5)*.31;
           heat+=.28*exp(-streak*11)+.51*exp(-streak*68);
           heat+=.24*exp(-abs(q.y+.022*(vein-.5))*33)*smoothstep(.8,1.034,r);
           heat+=.41*exp(-r*r*7.4);
           float thread=abs(fine-.42+.24*(vein-.5));
           heat+=.39*exp(-thread*24)*smoothstep(.22,.87,n)-.08*smoothstep(.49,.72,vein);
           // Thin tongues of cooler gas peel off the hot spinning rim.
           float wake=1.02-r+(n-.46)*.81+(vein-.5)*.28-abs(q.y)*2.1;
           float red=smoothstep(-.055,.12,wake)*smoothstep(.83,1.06,r)*(1-smoothstep(1.24,1.4,r));
           float density=smoothstep(-.073,.062,mass)*form*charge;
           density*=smoothstep(.018,.32,heat);
           heat=lerp(heat,.34+.32*(vein-.5),red*.87);
           density+=red*form*charge*.71;
           return float2(density*17.5/max(.21,_Field.w),heat);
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
           // Retain tall fire at the sides and back. Shorten the arc between the eye and Aurel.
           float nearSide=smoothstep(.24,.97,dot(radial,_NearArc.xz));
           h*=1+.67*nearSide*(1-merge);
           if(h>=1)return 0;
           float2 tangent=float2(-radial.y,radial.x);
           float3 uv=float3(radial*4.4,h*2.84-t*3.65);
           float drift=noise(uv*.61+float3(0,0,t*.46));
           uv.xy+=tangent*(.91*h+(drift-.5)*2.1+.39*sin(t*2.5+h*5));
           uv.xy+=radial*d*1.47;
           float n=billow(uv);
           float fine=noise(uv*3.85+n*3.28);
           float offset=(drift-.5)*.44+(n-.5)*.18;
           float wall=abs(d-offset+.061*h);
           float curl=abs(2*fine-1);
           float plume=1.09-h*1.31-wall*(2.97+1.08*h)+(n-.48)*2.54+(fine-.5)*.53;
           plume+=.22*(curl-.33);
           float heat=plume*.73+.14*(1-h)+.54*(fine-.33)-.115*h;
           float density=smoothstep(-.1,.24,plume)*(1-smoothstep(.87,1,h));
           density*=smoothstep(0,.19,charge)*(1-smoothstep(.61,1,merge));
           return float2(density*5.74,heat);
       #endif
   }
   float4 frag(V i):SV_Target
   {
       float3 eye,ray;
       float start,end;
       if(!interval(i,eye,ray,start,end))return 0;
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
           float2 f=sampleFire(p+ray*((jitter-.5)*.18*span+.5*(span-dt)));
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
