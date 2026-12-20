// The close, walkable range and the distant skyline share a westward
// sun, tilted seams and a second family of high-angle fractures. Sample
// those seams upright on both projections, even on near-vertical slopes.
void SnowFaces(float3 p,float3 geometric,float3 rockUV,float3 du,float3 dv,
               float side,float face,float elevation,float frost,float fray,
               inout float3 pigment,inout float3 crag,inout float settle)
{
    float stony=face*frost*smoothstep(42,94,elevation);
    [branch] if(stony>.001)
    {
        float3 a=float3(.74,1.14,.63);
        float3 b=float3(2.31,.49,2.19);
        float block=Veins(rockUV*a,du*a,dv*a,side);
        float joint=Veins(rockUV*b+float3(.381,.866,.14),du*b,dv*b,side);
        float mineral=saturate(.46+(block-.059)*8.35);
        float splinter=saturate(.5+(joint-.066)*7.24);
        // Snow gathers behind the long ribs of a massif. Sample across
        // the dip on an upright plane so narrow gullies continue down a
        // face even where it turns from north to west.
        float bed=p.y+.39*p.x-.24*p.z;
        float bow=sin(.038*p.z+.027*p.x-.048*p.y);
        float3 stratum=rockUV*float3(.221,.158,.247)+float3(.019,.171,.032)*bow;
        float shelf=Veins(stratum,du*float3(.221,.158,.247),dv*float3(.221,.158,.247),side);
        float seam=sin(bed*.191+bow*1.64+13.6*shelf);
        float dip=sin(bed*.233+mineral*2.06+splinter*1.25);
        float grain=.42*mineral+.34*splinter+.24*fray;
        float weather=smoothstep(.15,.86,grain+.14*dip);
        float3 slate=lerp(float3(.39,.46,.65),float3(1.34,1.16,1.08),weather);
        float gully=smoothstep(.42,.71,splinter)*smoothstep(.33,.73,mineral);
        float drift=saturate(.57-.37*geometric.x-.16*geometric.z);
        // Snow sits in sloping faults and on ledges. Near the very top
        // hanging fields spill out of the gullies on the sheltered side.
        float bench=saturate(.47+(shelf-.063)*6.4+.19*seam);
        float lee=geometric.y+.31*drift+.11*gully+.045*dip+.49*(grain-.46);
        lee+=.42*(bench-.41)+.136*smoothstep(143,304,elevation);
        float deposit=smoothstep(.63,.891,lee);
        settle=max(settle,stony*deposit);
        float2 fracture=float2(splinter-mineral,weather-.49);
        float3 relief=float3(fracture.x,-.64*fracture.y,.85*fracture.y-.49*fracture.x);
        crag=normalize(crag+relief*stony*.84);
        slate*=.851+.264*bench+.039*seam;
        pigment*=lerp(1,slate,stony);
    }
}

// A polished footpath crosses the wind ridges in the loose snow. Warp
// its banks in metres and let the crust break at the shoulders. Depth
// and contact marks continue to use the actual surface beneath it.
void WindCrust(float3 p,float d,float roadCoordinate,float weather,float chips,
               float powder,float grain,float amount,float2 detail,
               inout float3 drift,inout float3 n)
{
    float reach=amount*(1-smoothstep(67,168,d));
    [branch] if(reach>.001)
    {
        float q=dot(p.xz,float2(.822,.569));
        float v=dot(p.xz,float2(-.569,.822));
        float flow=q*2.44+sin(v*1.27+q*.54)*1.43+.63*sin(2.97*q+.61*v)+weather*3.19;
        float ridges=sin(flow+.54*sin(flow*1.75+v*.64));
        float tooth=saturate(.17+.32*weather+.43*powder+.26*grain);
        float aeolian=smoothstep(.2,.97,ridges)*smoothstep(.23,.91,tooth);
        float banks=roadCoordinate*8.47+.54*(weather-.45)+.42*(grain-.51);
        float worn=1-smoothstep(.28,2.17,banks+.42*tooth);
        float rubble=smoothstep(.21,.62,banks)*(1-smoothstep(1.45,2.48,banks));
        float stepEdge=smoothstep(.37,.76,powder+.37*grain+.19*ridges);
        float trail=saturate(.72*worn+.47*rubble*stepEdge);
        float scuff=sin(q*7.54+v*9.87+4.41*weather+powder*3.64);
        float sparkle=saturate(.57*grain+.22*chips+.41*powder);
        float cast=lerp(1.06-.16*aeolian+.063*ridges, .96-.19*(1-tooth)+scuff*.055,trail);
        float3 crust=lerp(drift*cast,float3(.213,.28,.346)*(.49+.71*tooth+.36*chips),trail*.82);
        float pebbles=rubble*smoothstep(.81,.97,sparkle+.28*scuff)*stepEdge;
        crust*=1-.42*pebbles;
        drift=lerp(drift,crust,reach);
        float ridge=cos(flow)*(.04+.11*aeolian)*(1-trail);
        float2 bump=ridge*float2(.822,.569)+detail*(.079+.26*trail);
        n=normalize(n+float3(bump.x,0,bump.y)*reach);
    }
}
