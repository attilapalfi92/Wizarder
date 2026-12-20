// Keep these five slots aligned with WaterWake. Water plane Y rejects
// impacts from a different pool. Only pixels inside the moving envelope
// pay for crests, backwash, and broken foam.
float4 _ReedStep[5];  // XZ, start time, strength
float4 _WaterRing[5]; // water level, water depth, width, phase
Texture2D _DriftNoise;
float2 WaterWakes(float3 p,float2 grain,out float foam)
{
    foam=0;
    float2 sum=0;
    float2 dx=ddx(p.xz),dy=ddy(p.xz);
    [unroll] for(int i=0;i<5;i++)
    {
        float4 wave=_ReedStep[i];
        float4 band=_WaterRing[i];
        float t=_Time.y-wave.z;
        float time=1.47+.48*wave.w;
        [branch] if(wave.w>.01 && t>=0 && t<time && abs(band.x-p.y)<.06)
        {
            float2 d=p.xz-wave.xy;
            float speed=1.37+1.03*wave.w;
            float front=band.z+t*speed;
            float breadth=.054+.068*band.z+.029*wave.w+.031*t;
            float r2=dot(d,d);
            float end=front+3.8*breadth;
            [branch] if(r2<end*end)
            {
                float r=sqrt(max(.0001,r2));
                float2 ray=d/r;
                // Advect bubbles out of the cavity. Break up the front
                // with two world-scale patterns rather than rays from
                // the centre. Use the water derivatives for distant foam.
                float2 drift=d-ray*min(r*.33,t*.39);
                float churn=_DriftNoise.SampleGrad(sampler_LinearRepeat,
                    drift*.0143+band.w,dx*.0143,dy*.0143).r;
                float fleck=_DriftNoise.SampleGrad(sampler_LinearRepeat,
                    drift*.0817+churn*.0023+.003*t,dx*.0817,dy*.0817).r;
                float tear=saturate(.12*grain.x+.58*churn+.52*fleck);
                float x=(r-front)/breadth+1.11*(churn-.49)+.51*(fleck-.49);
                float age=t/time;
                float fade=(1-smoothstep(.27,1,age))/(1+t*1.21);
                float energy=min(1.58,wave.w)*fade;
                float rim=exp2(-1.47*x*x);
                float echo=x+3.7+.29*churn;
                float back=exp2(-1.21*echo*echo)*smoothstep(.078,.33,t);
                float tail=echo+3.69;
                float third=exp2(-tail*tail)*smoothstep(.26,.66,t);
                float curl=sin(2.57*x)*rim-.71*sin(2.22*echo)*back+.51*sin(2.07*tail)*third;
                sum+=ray*(energy*.79*curl);
                float film=exp2(-.44*(x+1.46)*(x+1.46));
                float bubbles=smoothstep(.38,.681,tear);
                float broken=smoothstep(.536,.702,tear);
                float heart=exp2(-r2/(.037+band.z*band.z*3.71))*(1-smoothstep(.083,.49,age));
                float peaks=rim+.64*back+.42*third;
                float coat=peaks*(.34+1.25*bubbles)+.42*film*broken+heart*(.064+.68*broken);
                foam+=coat*energy*smoothstep(.01,.27,band.y);
            }
        }
    }
    foam=saturate(foam);
    return sum;
}
