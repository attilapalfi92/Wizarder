#ifndef WIZARDER_ABBEY_TESSERA
#define WIZARDER_ABBEY_TESSERA
// Both the pane and its image on the paving use the same lead seams.
// The projected image softens towards the floor.
float3 Tessera(float2 p,float3 glass,float blur)
{
    float2 uv=float2(p.x+.68*p.y,p.x-.68*p.y)*1.81;
    float2 cell=floor(uv);
    float2 edge=abs(frac(uv)-.5);
    float joint=smoothstep(.441-blur,.478+blur,max(edge.x,edge.y));
    float pin=1-smoothstep(.043,.116+blur,length(.5-edge));
    float variation=frac(52.982*frac(dot(cell,float2(.06711,.005838))));
    float3 jewel=lerp(glass,glass.brg,variation*.133)*(.72+variation*.36);
    float3 pigment=lerp(jewel,float3(.014,.019,.032),joint*(1-saturate(blur*3.6)));
    return lerp(pigment,float3(1.55,.81,.215),pin*.81*(1-saturate(blur*4)));
}
#endif
