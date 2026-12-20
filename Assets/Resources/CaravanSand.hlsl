// Wind and traffic use different directions. Ridges run with the local
// fetch across sand, then break into two ruts and a strip of churned
// gravel under the cart. Both live on the terrain, below spell scars.
Texture2D _CaravanTracks;
float4 _CaravanSheet;
float4 CaravanAt(float2 place)
{
    float2 uv=(place+_CaravanSheet.xy)*_CaravanSheet.zw;
    return _CaravanTracks.SampleLevel(sampler_LinearClamp,uv,0);
}
void CaravanBed(float3 p,float d,float slope,float eastern,float ledge,float bank,
                float weather,float grit,float road,float2 grain,float3 cracks,
                inout float3 colour,inout float3 normal)
{
    float reach=eastern*(1-smoothstep(49,101,d))*(1-smoothstep(.21,.51,slope));
    reach*=smoothstep(.4,2.87,bank)*(1-ledge);
    [branch] if(reach>.001)
    {
        float along=dot(p.xz,float2(.85,.52678));
        float across=dot(p.xz,float2(-.52678,.85));
        float wind=along+.114*sin(.97*across+.81*along)+.11*sin(.71*across)+.08*(weather-.5);
        float rake=wind*18.74+.69*sin(8.76*wind+.38*across)+.38*sin(across*3.18+weather);
        float drift=sin(rake)-.31*cos(2*rake);
        float dry=saturate(.47+.39*weather+.11*sin(.73*along+.52*across)-.48*road);
        float fine=1-smoothstep(12,41,d);
        float rise=(cos(rake)+.62*sin(2*rake))*dry*fine;
        float pebbles=saturate(.42*grit+.78*cracks.r+.61*grain.y);
        float grains=smoothstep(.74,.97,pebbles)*fine;
        float3 pigment=colour*(1+.133*drift*dry*fine-.34*grains);
        float2 bump=float2(.85,.52678)*.124*rise+.31*grain*grains;
        float4 track=CaravanAt(p.xz);
        [branch] if(track.b>.3 && _CaravanSheet.w>0)
        {
            float2 delta=(track.rg-.5)*10;
            float centre=length(delta);
            // Opposed vectors converge at forks. Where they cancel, fade
            // the grooves into the shared broad bed of the junction.
            float edge=abs(centre-5*(1-track.b));
            float trail=track.a*(1-smoothstep(.08,.66,edge))*(1-smoothstep(.96,2.69,centre));
            float2 lateral=delta/max(centre,.09);
            float weathering=.5+.32*sin(along*.27+across*.69+weather*2.7)+.18*sin(across*.51);
            float wear=saturate(.46+.47*weathering+.17*(grit-.52));
            float lane=centre-.816+.085*sin(.291*across+.18*along)+.083*(weather-.5);
            lane+=.026*grain.x+.019*(grit-.37);
            float tyre=1-smoothstep(.021,.126+.031*weathering,abs(lane));
            float lip=1-smoothstep(.021,.084,abs(abs(lane)-.176));
            float worn=1-smoothstep(.21,1.54,centre);
            float wheel=(1-smoothstep(24,70,d))*wear;
            float dark=(.43*tyre-.17*lip)*wheel;
            float3 rut=lerp(pigment,pigment*float3(.79,.747,.66),worn);
            rut=lerp(rut,rut*float3(.49,.388,.345),grains*wear);
            rut=lerp(rut,rut*float3(.641,.817,1.1),tyre*wheel*.44);
            pigment=lerp(pigment,rut*(1-dark),trail);
            float side=clamp(lane*18,-1,1)*(.21*tyre-.12*lip);
            bump-=lateral*side*wheel*trail;
        }
        colour=lerp(colour,pigment,reach);
        normal=normalize(normal+float3(bump.x,0,bump.y)*reach);
    }
}
