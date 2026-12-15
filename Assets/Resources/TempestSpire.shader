Shader "Wizarder/TempestSpire"
{
 SubShader
 {
  Tags { "Queue"="Transparent-22" "RenderPipeline"="UniversalPipeline" }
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
   float4 _Spin;

   float4 funnel(float3 p)
   {
       float t=_Spin.x;
       float h=saturate(p.y/15+.495);
       float2 center=h*float2(1.64*sin(t*1.42+h*6),1.28*cos(t*1.83+h*4));
       float2 delta=p.xz-center;
       float radius=length(delta);
       float trough=.51+1.73*h+2.34*h*h*h;
       float ground=exp(-h*13);
       float limit=trough+1.4+ground*3.46;
       if(radius>limit)return 0;

       // Shearing wind rolls layers into spirals. Rotating the sample domain
       // avoids a hard seam at the back of the funnel.
       float a=t*4.64-h*19.4+radius*.74;
       float s,c;
       sincos(a,s,c);
       float2 curl=float2(dot(delta,float2(c,s)),dot(delta,float2(-s,c)));
       float3 wind=float3(curl,h*14-t*3.7);
       wind.xy*=1.94/(1+h*2);
       float swell=noise(wind*.81+_Spin.z);
       float folds=noise(wind.yzx*float3(2.31,5.66,2.31)+swell*1.81);
       float detail=noise(wind*float3(5.37,5.37,11.4)+folds*1.37);
       float n=.48*swell+.33*folds+.19*detail;
       float edge=trough-radius+(n-.43)*(1.62+trough*.55);
       float dust=ground*saturate(1-radius*.21)*saturate(n*2.32-.54);
       float ramp=1-smoothstep(.76+.13*n,1,h);
       float wall=smoothstep(-.46,.33,edge)*ramp;
       float density=(wall*(.96+1.58*n)+dust*1.77)*smoothstep(0,.52,limit-radius);
       if(density<.002)return 0;

       float key=dot(delta,float2(-.79,.61))/max(.25,radius);
       float wash=saturate(.024+.53*key+.67*n+.16*h);
       float3 shade=lerp(float3(.006,.012,.022),float3(.22,.36,.41),wash*wash);
       float rim=exp(-abs(edge)*2.7);
       shade+=float3(.16,.32,.3)*(rim*(.08+.94*folds*folds)+.37*pow(folds,6));
       float seams=smoothstep(.74,.94,detail*.49+folds*.51);
       shade+=float3(.3,.49,.46)*seams;
       shade=lerp(shade,float3(.23,.172,.114)*(.28+wash),dust);
       return float4(shade,density);
   }

   float4 frag(V i):SV_Target
   {
       float3 eye,ray;
       float start,end;
       if(!interval(i,eye,ray,start,end))return 0;
       const int steps=32;
       float dt=(end-start)/steps;
       float jitter=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
       float4 sum=0;
       [loop] for(int j=0;j<steps;j++)
       {
           float depth=start+(j+.22+.56*jitter)*dt;
           float4 fog=funnel((eye+ray*depth)/_Spin.y);
           float alpha=(1-exp(-dt*fog.a))*smoothstep(.51,2.19,depth);
           sum+=(1-sum.a)*alpha*float4(fog.rgb,1);
           if(sum.a>.97)break;
           jitter=frac(jitter+.61803);
       }
       return sum*_Spin.y;
   }
   ENDHLSL
  }
 }
}
