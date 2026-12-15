Shader "Wizarder/AbyssFire"
{
 SubShader
 {
  Tags { "Queue"="Transparent-28" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Front
   ZTest Always
   ZWrite Off
   Blend One OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Cinder.hlsl"
   float4 _Field; // time, fuel, seconds after release, radius
   float4 _Flow;  // crown or vent, seed, rise, reserved

   float4 ash(float fuel,float heat,float turbulence,float h,float smoke)
   {
       float burn=smoothstep(-.04,.27,heat);
       float scatter=saturate(.71*turbulence+.63*h-.2);
       float3 soot=lerp(float3(.017,.008,.007),float3(.162,.129,.107),scatter*scatter);
       float3 hot=blackbody(heat)*burn;
       float3 color=lerp(soot,hot,1-smoke);
       color+=float3(.31,.023,.003)*smoke*(1-h);
       return float4(color,fuel);
   }
   float4 crown(float3 p,float3 eye)
   {
       float time=_Field.x,age=max(0,_Field.z),rise=_Flow.z;
       float r=length(p.xz);
       float d=r-_Field.w;
       float h=.5+p.y/_Span.y;
       float2 outward=p.xz/max(.1,r);
       float2 tangent=float2(-outward.y,outward.x);
       // Cut a low trough behind the shoulder. The rest of the fire rises
       // uninterrupted when the leading edge has passed the camera.
       float nearArc=smoothstep(.33,.96,dot(outward,eye.xz/max(length(eye.xz),.1)));
       float trough=nearArc*(1-smoothstep(0,.43,age));
       h*=1+2.2*trough;
       float width=.59+.92*rise;
       float x=d/width;
       if(h>1 || x>1.65 || x< -2.35)return 0;
       // A rolling front. Hot gas runs outward along the base, tumbles
       // over the lip and folds back into the updraft behind it.
       float2 whirl=float2(x*.63+.21,(h-.51)*1.61);
       float curl=1.95*rise*exp(-dot(whirl,whirl)*2.56);
       float2 rolled=mul(float2x2(cos(curl),-sin(curl),sin(curl),cos(curl)),whirl);
       float spin=.73*time+h*.92;
       float2 axis=mul(float2x2(cos(spin),-sin(spin),sin(spin),cos(spin)),outward);
       float3 flow=float3(axis*(4.7+rise*3.8),h*2.64-time*2.6+_Flow.y);
       float drift=noise(flow*.68);
       float2 wind=tangent*(rise*(1.3*h-.43)+1.79*(drift-.48));
       float3 p0=float3(p.xz*.99+wind+outward*(rolled.x*1.67-.51*x-age*2.63),
           h*3.96+rolled.y*.88-time*4.54+_Flow.y);
       float n=billow(p0+drift*1.37);
       float fine=noise(p0*4.74+n*3.11);
       float grain=noise(p0*9.68+fine+3.4*n);
       float turbulence=(n-.46)*1.78+(fine-.5)*.47+(drift-.48)*.94;
       float offset=(drift-.5)*.68+(n-.42)*.35+.22*h-.63*rise*h*h;
       float shell=abs(x-offset);
       float fire=1.1-h*1.37-shell*(1.23+.36*h)+turbulence;
       // A second breaker trails the tall wall and throws off shorter,
       // hotter tongues at a different phase around the circumference.
       float wake=1-h*2.49-abs(x+1.22+.21*drift)*(1.8+h)+turbulence*.83;
       fire=max(fire,wake-(1-rise)*2);
       float fringe=exp(-abs(fine-.47+.32*(n-.48))*22);
       float flame=.19+fire*.51+.79*(n-.47)+.51*(fine-.51)+.25*(grain-.5);
       flame+=.25*fringe-.27*h-.22*smoothstep(.85,1.57,age);
       float cool=smoothstep(1.26,2.2,age);
       float smoke=max(cool,smoothstep(.53,.97,h)*.74);
       float mass=smoothstep(-.12,.24,fire)*(1-smoothstep(.84,1,h))*(1-smoothstep(1.41,1.65,x));
       mass*=smoothstep(-.45,-.28,p.y+.5*_Span.y);
       return ash(mass*(4.2-2*rise),flame-cool*.86,n,h,smoke);
   }
   float4 geyser(float3 p)
   {
       float age=_Field.z;
       float h=p.y/_Span.y+.5;
       float2 q=p.xz/_Field.w;
       float drift=noise(float3(q*.87,h*1.5+_Flow.y-age*2.1));
       float bend=h*(drift-.48);
       q+=float2(bend,-bend*.68);
       float r=length(q);
       float3 uv=float3(q*2.8+drift,h*3.7+_Flow.y-age*5.9);
       float n=billow(uv);
       float fine=noise(uv*3.83+n*4.9);
       float grain=noise(uv*6.61+fine);
       // The narrow incandescent throat mushrooms into a red cloud and
       // detaches from the ground as the pressure subsides.
       float cloud=exp(-abs(h-.68)*6.18);
       float edge=r-.35*cloud-.11*exp(-h*9);
       float shape=.46-edge-.18*h+.76*(drift-.5)+1.18*(n-.45)+.37*(fine-.5);
       float smoke=smoothstep(.31,.89,h)*.75+.67*smoothstep(.42,1.25,age);
       float heat=.25+shape*.89+(n-.38)*1.26+(fine-.51)*.56+(grain-.47)*.39;
       heat+=.55*exp(-r*8)-h*.4-age*.52;
       float density=smoothstep(-.09,.23,shape)*(1-smoothstep(.84,1,h));
       density*=(1-smoothstep(.81,1,length(p.xz)/_Field.w));
       density*=smoothstep(-.24,.09,h-.66*smoothstep(.6,2.2,age));
       return ash(density*3.71,heat,n,h,saturate(smoke));
   }
   // Draw the molten joints on the actual opaque surface, including the
   // jagged top of a lifted stone, instead of a flat patch over the ground.
   float4 basalt(float3 p)
   {
       float height=p.y+.5*_Span.y-.28;
       float r=length(p.xz);
       float edge=(1-smoothstep(1.02,1.93,r))*(1-smoothstep(.21,.73,abs(height)));
       if(edge<=0)return 0;
       float2 uv=p.xz*1.57+_Flow.y+.16*noise(p*6.4);
       float2 tile=floor(uv);
       float d1=5,d2=5;
       [unroll] for(int j=0;j<9;j++)
       {
           float2 offset=float2(j%3,j/3)-1;
           float2 cell=tile+offset;
           float2 jitter=frac(sin(mul(float2x2(19.81,78.34,42.51,15.29),cell))*1439.58);
           float2 v=cell+.12+jitter*.76-uv;
           float d=dot(v,v);
           d2=min(d2,max(d1,d));
           d1=min(d1,d);
       }
       float gap=d2-d1;
       float heat=exp(-gap*22)+.31*exp(-gap*6)+.72*exp(-r*3);
       float3 color=float3(.031,.014,.008)+blackbody(heat);
       return float4(color,1)*edge;
   }
   float4 frag(V i):SV_Target
   {
       float3 eye,ray;
       float start,end;
       if(!interval(i,eye,ray,start,end))return 0;
       bool ring=_Flow.x<.5;
       float outer=.5*_Span.x;
       float inner=ring?max(0,_Field.w-1.4-2.16*_Flow.z):0;
       // Skip the empty centre of the cylinder analytically. Looking over
       // the shoulder from inside a wide ring costs only one short chord.
       float a=dot(ray.xz,ray.xz),b=dot(ray.xz,eye.xz);
       float c=dot(eye.xz,eye.xz);
       float skipAt=end,resume=end;
       if(a>1e-6)
       {
           float det=b*b-a*(c-outer*outer);
           if(det<=0)return 0;
           float chord=sqrt(det);
           start=max(start,(-b-chord)/a);
           end=min(end,(-b+chord)/a);
           if(end<=start)return 0;
           float gap=b*b-a*(c-inner*inner);
           if(gap>0)
           {
               float h=sqrt(gap);
               skipAt=clamp((-b-h)/a,start,end);
               resume=clamp((-b+h)/a,start,end);
           }
       }
       float path=(end-start)-(resume-skipAt);
       if(path<=.0001)return 0;
       float ds=path/(ring?26:22);
       float jitter=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
       float4 sum=0;
       [loop] for(int k=0;k<26;k++)
       {
           float distance=start+ds*(k+.39+.22*jitter);
           if(distance>skipAt)distance+=resume-skipAt;
           if(distance>end)break;
           float3 p=eye+distance*ray;
           float4 f;
           if(ring)f=crown(p,eye);else f=geyser(p);
           float opacity=1-exp(-f.a*ds*_Field.y*smoothstep(.44,1.31,distance));
           sum+=(1-sum.a)*opacity*float4(f.rgb,1);
           jitter=frac(jitter+.61803399);
           if(sum.a>.977)break;
       }
       if(!ring && sum.a<.975)
       {
           float depth=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)),_ZBufferParams);
           float3 p=eye+ray*(depth/max(.001,-TransformWorldToViewDir(ray).z));
           sum+=(1-sum.a)*basalt(p);
       }
       return sum*_Field.y;
   }
   ENDHLSL
  }
 }
}
