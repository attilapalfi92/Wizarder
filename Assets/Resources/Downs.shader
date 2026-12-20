Shader "Wizarder/Downs"
{
 Properties {
  _Dust ("Sandstone",2D)="white"{}
  _Cracks ("Dry mud",2D)="white"{}
  _Tile ("Observatory",2D)="white"{}
  _Lichen ("Granite",2D)="white"{}
  _Sod_diff ("Meadow",2D)="white"{}
  _Dirt_diff ("Trail",2D)="white"{}
  _Sod_nor_gl ("Meadow normal",2D)="bump"{}
  _Dirt_nor_gl ("Trail normal",2D)="bump"{}
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Tags { "LightMode"="UniversalForwardOnly" }
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   #include "EastreachRime.hlsl"
   Texture2D _Dust,_Cracks,_Tile,_Rock_diff,_Rock_nor_gl,_Lichen;
   Texture2D _Sod_diff,_Sod_nor_gl,_Dirt_diff,_Dirt_nor_gl;
   Texture2D _ValleyHorizon,_ValleyCrown;
   float4 _ValleyGrid;
   SamplerState sampler_ValleyHorizon;
   float4 _Pressure;
   float _Iris;
   float Veins(float3 strike,float3 du,float3 dv,float side)
   {
       return lerp(_Lichen.SampleGrad(sampler_TrilinearRepeat,strike.xy,du.xy,dv.xy).r,
                   _Lichen.SampleGrad(sampler_TrilinearRepeat,strike.zy,du.zy,dv.zy).r,side);
   }
   #include "AlpineSnow.hlsl"
   #include "CaravanSand.hlsl"
   float Engrave(float distanceFromLine,float width)
   {
       float pixel=max(.001,fwidth(distanceFromLine));
       return saturate((width-abs(distanceFromLine))/pixel+.5)*saturate(2*width/pixel);
   }
   // The summit paving is a sighting table. Its scale is set flush with
   // the snow so foot placement and projectiles still use the terrain.
   float3 Meridian(float3 p,float wear,inout float3 rock)
   {
       // The instrument sits 2.65 m beyond the summit arrival circle.
       float2 q=p.xz-float2(-12,-650.65);
       float r=length(q);
       float a=atan2(q.x,q.y+.0001)/6.2831853;
       float vane=abs(frac(a*8+.5)-.5);
       float stars=r+vane*9.7;
       float tick=(frac(a*96+.5)-.5)*r*.06545;
       float brass=Engrave(r-12.33,.067)+Engrave(r-11.05,.042)+Engrave(r-10.7,.032);
       brass+=Engrave(r-4.71,.113)+Engrave(r-2.36,.042);
       brass+=Engrave(stars-10.26,.066)+Engrave(stars-9.68,.043);
       brass+=Engrave(tick,.046)*step(11.38-vane*.36,r)*step(r,12.27);
       float axis=Engrave(vane*r,.069)*smoothstep(1.3,2.12,r)*(1-smoothstep(9.65,10.26,r));
       float weather=smoothstep(.19,.83,wear);
       float dusted=(1-smoothstep(12.48,13.22,r+wear*.36))*(1-.69*weather);
       float3 slab=float3(.17,.21,.26)*(.56+.83*wear);
       rock=lerp(rock,slab,dusted);
       float markings=saturate(brass+axis)*(.74+.26*weather);
       rock=lerp(rock,float3(.657,.332,.063),markings);
       float glow=exp(-.52*r)+.46*markings;
       float3 light=lerp(float3(.72,.221,.054),float3(.084,.812,1.14),_Iris);
       return light*glow*(.47+1.18*_Iris);
   }
   // Match the basin envelopes in Glassmere and Eastreach. Restrict wet
   // shingle by water level as well as radius. The height follows craters.
   float ShoreHeight(float3 p)
   {
       float height=3;
       if(abs(p.x-9)<147 && abs(p.z+1057)<155)
       {
           float2 r=(p.xz-float2(9,-1057))/float2(90,98);
           height=max(p.y-34,(dot(r,r)-1.47)*2.6);
       }
       else if(p.x>447 && p.x<936 && p.z< -232 && p.z> -975)
       {
           if(p.x>=704 && p.x<=748 && p.z>=-488 && p.z<=-450)
           {
               // In the Cistern only the cut channel and the two gauges
               // have damp margins. Keep the paved courts dry above them.
               float s=abs(p.z+466);
               float race=max(abs(p.x-730)-14,s-4.7);
               float pool=max(abs(p.x-732)-6.5,s-12.4);
               float bank=max(0,min(race,pool));
               height=p.y-31.71+bank*.78*smoothstep(31.66,31.96,p.y);
           }
           else
           {
               float4 lake=float4(839,-291,43,29);
               float level=19.5;
               if(p.z<=-710){lake=float4(887,-918,24,18);level=75;}
               else if(p.z<=-420){lake=float4(516,-531,34,23);level=37.5;}
               float2 q=(p.xz-lake.xy)/lake.zw;
               // Follow the scallops of the spring bed even on a bank
               // that has been struck away by a projectile.
               float bend=q.y+.12*sin(4*q.x+.6)+.045*sin(11*q.x-3*q.y);
               float edge=length(float2(q.x,bend))+.054*sin(6*q.y+q.x*2);
               height=max(p.y-level,(edge-1.06)*6.75);
           }
       }
       return min(3,height);
   }
   struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR; float bank:TEXCOORD2; float saddle:TEXCOORD3;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       o.pos=TransformObjectToHClip(p);o.p=p;o.n=n;o.c=c;
       o.bank=ShoreHeight(p);
       o.saddle=GlacierSaddle(p);
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 eye=_WorldSpaceCameraPos;
       float d=distance(eye,i.p),day=Sunlight(eye);
       float3 geometric=normalize(i.n);
       float slope=saturate(1-geometric.y);
       float3 n=geometric;
       // The painted road mask measures metres from the centre. Use the
       // existing turf, grit and pebble maps to break up its shoulders.
       float2 uv=i.p.xz*.31;
       float3 grass=_Sod_diff.Sample(sampler_TrilinearRepeat,uv).rgb;
       float3 soil=_Dirt_diff.Sample(sampler_TrilinearRepeat,uv*.87).rgb;
       float2 chalkUV=float2(dot(i.p.xz,float2(.081,.053)),dot(i.p.xz,float2(-.053,.081)));
       float3 boulder=_Rock_diff.Sample(sampler_TrilinearRepeat,chalkUV).rgb;
       float chips=saturate(26*boulder.r+.11);
       float basin=BasinLight(i.p);
       float saddle=i.saddle;
       float high=max(Highlands(i.p),saddle);
       float woods=Firwood(i.p);
       float grain=saturate(grass.g*1.48+chips*.59-.16);
       float track=i.c.x+.183*(i.c.y-.5)+.108*(grain-.45)+.083*(soil.g-.06);
       float road=1-smoothstep(.139,.421,track);
       float verge=4*road*(1-road);
       float3 moss=lerp(float3(.61,1.04,.79),float3(.94,1.02,.61),saturate(i.c.y*1.32-.21*grain));
       float3 base=grass*moss*lerp(float3(1,1,1),float3(.6,.81,.71),woods);
       float3 trail=soil*float3(1.39,1.54,1.39)+float3(.023,.018,.011);
       base=lerp(base,trail,road)*(.71+.48*i.c.y+.17*chips);
       base*=1-verge*(.077+.071*woods);
       float2 detail=lerp(_Sod_nor_gl.Sample(sampler_TrilinearRepeat,uv).rg,
             _Dirt_nor_gl.Sample(sampler_TrilinearRepeat,uv*.87).rg,road)*2-1;
       n=normalize(n+float3(detail.x,0,detail.y)*.85);

       // The same interpolated normal controls both the projection and
       // the coverage. A triangle normal here left sawteeth at cliff bases.
       float2 w=geometric.xz*geometric.xz;
       w*=w;
       float side=w.x/max(.0001,w.x+w.y);
       float wet=i.c.z*(1-smoothstep(-1.31,-.53,i.p.y));
       float mesa=0;
       // Carry both projections through the distant levels of detail.
       // One tilted plane stretched into stripes along the side of the
       // cistern when a wall ran parallel to its projection direction.
       float3 strike=float3(i.p.x+.153*i.p.z,i.p.y+.139*i.p.x-.196*i.p.z,
                            i.p.z-.123*i.p.x)*.0147;
       float3 du=ddx(strike),dv=ddy(strike);
       base=lerp(base,lerp(base*float3(.45,.94,.68),boulder*float3(.38,.4,.19),wet),i.c.z);
       if(basin>0)
       {
           float2 p=i.p.xz;
           float3 sand=_Dust.Sample(sampler_TrilinearRepeat,p*.165).rgb*float3(1.96,.86,.52);
           float3 cracks=_Cracks.Sample(sampler_TrilinearRepeat,p*.25).rgb*float3(2.95,1.04,.51);
           float3 tiles=_Tile.Sample(sampler_TrilinearRepeat,p*.26).rgb*float3(1.58,1.13,1.07);
           float avenue=1-smoothstep(2.9,3.38,abs(p.x)+i.c.y*.64);
           float plinth=1-smoothstep(21,22.5,distance(p,float2(-1,-319))+i.c.y);
           float3 floorColor=lerp(cracks,sand,smoothstep(.2,.74,i.c.y)*.81);
           float eastern=Sunlands(i.p);
           float dune=max(smoothstep(79,154,-p.x),eastern);
           float wind=dot(p,float2(2.64,1.35))+.78*sin(p.y*.91)+.6*i.c.y;
           float ripples=sin(wind*5.3)*.046*(1-smoothstep(5,23,d));
           float3 silt=lerp(float3(.408,.131,.036),float3(.837,.325,.075),i.c.y*.5+.18);
           floorColor=lerp(floorColor,silt*(.89+sand.r*.31+ripples)*(.97+.09*road),dune);
           // Wind concentrates fine, pale sand between outcrops. Expose
           // the darker, compacted layer along the caravan tracks.
           float reg=sin(.048*p.x-.031*p.y+1.83*sin(.02*p.y));
           float gravel=saturate(.19+.67*i.c.y+.157*reg+.36*(grain-.51));
           float3 grit=lerp(float3(.412,.197,.081),float3(.88,.574,.295),gravel);
           float3 intact=grit*(.542+1.18*sand.r+.168*cracks.r+ripples);
           float3 trackBed=soil*float3(2.34,1.94,1.65)+.18*intact;
           float3 route=lerp(intact,trackBed,road*.70);
           floorColor=lerp(floorColor,route*(1-.049*verge),eastern);
           // Follow the warp of the sandstone beds, fading fine strata
           // into the rock colour before they blur together at a distance.
           float bed=i.p.y+.24*sin(p.x*.52+p.y*.28)+.29*i.c.y+.025*p.x-.041*p.y;
           float shear=.167*bed+1.43*reg+.91*sin(.19*bed-.16*p.x+.13*p.y);
           float2 xFace=float2(p.y+shear,bed)*float2(.168,.191);
           float2 zFace=float2(p.x-shear,bed)*float2(.168,.191);
           float3 strata=lerp(_Dust.Sample(sampler_TrilinearRepeat,zFace).rgb,
                              _Dust.Sample(sampler_TrilinearRepeat,xFace).rgb,side);
           float2 cutX=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,xFace).rg*2-1;
           float2 cutZ=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,zFace).rg*2-1;
           float3 split=lerp(float3(cutZ,0),float3(0,cutX.y,cutX.x),side);
           float seam=sin(bed*1.73+1.83*reg+4*strata.g);
           float erosion=.87+.076*seam*(1-.74*smoothstep(88,271,d));
           erosion+=.074*sin(bed*6.72+17*strata.r)*(1-smoothstep(25,104,d));
           float ledge=smoothstep(.157,.49,slope+.12*(chips-.45)+.47*(strata.r-.17))*dune*(1-road);
           float3 cliff=(float3(.267,.082,.033)+strata*float3(1.91,1.03,.65))*erosion;
           // The tall steps of an eroded mesa expose broad bands of
           // pale sandstone and darker iron-rich stone. Let those carry
           // the contrast once the narrow gullies are lost in the haze.
           float2 headwall=(p-float2(737,-462))*float2(.0092,.0096);
           float2 rift=(p-float2(774,-598))*float2(.0125,.0157);
           float wallDistance=min(dot(headwall,headwall),dot(rift,rift));
           float quarry=(1-smoothstep(.45,1.21,wallDistance))*smoothstep(34,54,i.p.y);
           mesa=eastern*ledge*max(smoothstep(42,159,d),quarry*.85)*(1-saddle);
           [branch] if(mesa>.001)
           {
               float fleck=Veins(strike,du,dv,side);
               float oxide=saturate(.5+10.4*(fleck-.064));
               float band=sin(bed*.516+2*reg+1.71*oxide);
               cliff*=1+mesa*((oxide-.5)*float3(.35,.55,.82)+band*.057);
               // The pale walls immediately above the springs are cut
               // through older red beds. Sample the same projections at
               // a second scale so the broad rust stains continue across
               // the change in silhouette between distant terrain meshes.
               float2 reach=(p-float2(871,-247))*float2(.0063,.0054);
               float jade=max(1-smoothstep(.61,1.19,dot(reach,reach)),quarry);
               [branch] if(jade>.002)
               {
                   float3 stain=strike*.384+float3(.36,-.17,.82);
                   float bloom=Veins(stain,du*.384,dv*.384,side);
                   float veins=saturate(.44+9.2*(bloom-.053));
                   float dip=bed*.178+.74*reg+2.23*veins+.39*oxide;
                   float lip=.5+.5*sin(dip+.7*sin(dip*2.3));
                   float exposure=smoothstep(.22,.73,.43*veins+.31*oxide+.26*lip);
                   float cut=smoothstep(.58,.92,veins)*smoothstep(.24,.79,1-oxide);
                   float3 hematite=lerp(float3(.49,.404,.38),float3(1.21,1.37,1.49),exposure);
                   hematite*=1-.27*cut;
                   // Broken veins seep across the porous pale courses
                   // and darken the softer stone under each overhang.
                   float level=(i.p.y+.084*p.x-.146*p.y+.83*(veins-.5)+.39*reg)*.141;
                   float banding=cos(6.283185*level);
                   float crust=smoothstep(.14,.87,banding-.67*cut);
                   float seamDark=smoothstep(.37,.97,-banding+.74*cut);
                   float3 quarryTint=lerp(float3(.741,.526,.447),float3(1.36,1.48,1.71),crust);
                   quarryTint*=1-.27*seamDark;
                   hematite*=lerp(1,quarryTint,quarry*.74);
                   cliff*=lerp(1,hematite,jade*(.62+.33*mesa));
               }
           }
           floorColor=lerp(floorColor,cliff,ledge);
           [branch] if(i.bank<3 && eastern>.02)
           {
               // Patches of iron-rich silt and rush roots above the
               // water. Reuse the soil and grass samples under the sand.
               float stain=saturate(.37*grain+1.79*soil.g+.314*i.c.y+.21*chips);
               float watermark=i.bank+.57*(stain-.5)+.28*(.61-chips);
               float tide=(1-smoothstep(.51,2.67,watermark))*(1-smoothstep(2.53,3,i.bank));
               float roots=smoothstep(.317,.83,stain-.093*i.bank+.098*reg);
               float3 mud=lerp(float3(.258,.144,.063),float3(.068,.149,.049),roots);
               mud*=.561+.815*grain+1.16*soil.g+.19*chips;
               floorColor=lerp(floorColor,mud,tide*(1-.84*road)*eastern);
           }
           CaravanBed(i.p,d,slope,eastern,ledge,i.bank,i.c.y,grain,road,detail,cracks,floorColor,n);
           float3 roughFace=normalize(geometric+split*.83);
           n=normalize(lerp(n,roughFace,ledge*basin));
           base=lerp(base,lerp(floorColor,tiles,max(avenue,plinth)),basin);
       }
       float snow=0,cornice=0,ridgeRock=chips;
       if(high>.001)
       {
           // Use the existing top sample on the snowfield, transitioning
           // to vertical projections on crags. A single slanted projection
           // stretches into streaks wherever the hillside runs parallel.
           float2 xFace=float2(i.p.z,i.p.y+.16*i.p.z)*float2(.061,.086);
           float2 zFace=float2(i.p.x,i.p.y-.19*i.p.x)*float2(.084,.069);
           float stria=saturate(_Lichen.Sample(sampler_TrilinearRepeat,xFace).r*4.6);
           float flake=saturate(_Lichen.Sample(sampler_TrilinearRepeat,zFace).g*4.9);
           float2 cutX=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,xFace*1.73).rg*2-1;
           float2 cutZ=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,zFace*2.09).rg*2-1;
           float facing=smoothstep(.064,.431,slope);
           float fissures=lerp(flake,stria,side);
           ridgeRock=lerp(chips,fissures,facing);
           // Mix finer grains across the long mineral veins under the
           // snow. Only bare rock should bear the full fracture pattern.
           float powder=saturate(2.58*soil.g+.779*grass.g);
           float fray=lerp(.29*chips+.11*grain+.63*powder,fissures,facing);
           float steep=slope+.18*(.52-fray)+.105*(.5-i.c.y);
           float cuts=smoothstep(.124,.436,steep+.098*(1-i.c.a));
           float elevation=Snowpack(i.p)+16*i.c.y+14*fray-7;
           float alpine=smoothstep(16,47,elevation);
           float outcropWeight=high*max(cuts,alpine*.94)*(1-road*.84);
           float3 granite=lerp(float3(.047,.046,.064),float3(.179,.17,.191),fray);
           granite*=.83+.29*i.c.y+.20*chips;
           base=lerp(base,granite,outcropWeight);

           snow=high*smoothstep(31,59,elevation);
           float lee=.095*geometric.x+.076*geometric.z-.126*road-.14*(1-i.c.a);
           float settle=1-smoothstep(.163,.546,steep+lee+.41*(.34-fray));
           cornice=smoothstep(668,681,-i.p.z+1.4*i.c.y+fray)*(1-smoothstep(17,49,abs(i.p.x+12)))*(1-smoothstep(681,711,-i.p.z));
           settle=lerp(settle,1,cornice);
           float3 drift=lerp(float3(.41,.539,.728),float3(.742,.809,.896),
               saturate(.104+.436*i.c.y+.31*fray+.294*powder+.075*grain));
           float3 split=lerp(float3(cutZ,0),float3(0,cutX.y,cutX.x),side);
           float3 crag=normalize(geometric+split*.86);
           float southern=smoothstep(1390,1580,-i.p.z);
           SnowFaces(i.p,geometric,strike,du,dv,side,facing,elevation,snow*southern,fray,base,crag,settle);
           n=normalize(lerp(n,crag,facing*outcropWeight*.91));
           n=normalize(lerp(n,geometric,snow*settle*.78));
           float polar=southern*snow*settle*(1-.86*facing);
           drift*=1-.31*road*(1-polar*(1-smoothstep(67,168,d)));
           WindCrust(i.p,d,i.c.x,i.c.y,chips,powder,grain,polar,detail,drift,n);
           base=lerp(base,drift,snow*settle);
       }
       float bank=1-smoothstep(.047,.568,i.bank+.29*(grain-.48)+.17*(chips-.42));
       float3 shingle=soil*float3(.86,1.04,1.19)+chips*float3(.073,.108,.118);
       base=lerp(base,shingle,bank*(.87-.22*basin));
       wet=max(wet,bank);
       base*=.61+.52*lerp(i.c.a,.68,mesa*.92);
       float3 inlay=0;
       if(i.p.z< -635.65 && i.p.z> -665.65 && abs(i.p.x+12)<15)
           inlay=Meridian(i.p,saturate(.61*i.c.y+8*boulder.r),base);
       float scar=GroundScar(i.p);
       float clearing=0;
       [branch] if(scar>.013)
       {
           // Survey cuts and cold spells displace earth. Only the hot
           // band of the shared field (> .82) bakes it into charcoal.
           float grit=saturate(2.1*soil.g+1.24*boulder.r);
           float3 torn=soil*float3(1.17,.89,.67)+float3(.026,.018,.011);
           torn+=base*lerp(.073,.31,basin)*(.61+.54*chips);
           clearing=smoothstep(.117,.596,scar+.281*(grit-.27)+.109*(grain-.5));
           [branch] if(scar<.82)
           {
               // The ground survey conservatively clears one extra texel
               // around displaced roots. Feather that staircase through the
               // existing turf detail, without moving roots or the burn.
               float2 scatter=clamp(detail*.89+float2(chips-grain-.17,grit-.23),-1,1);
               float3 p=i.p+float3(scatter.x,0,scatter.y)*.38;
               float3 a=float3(.609,0,.184),b=float3(-.184,0,.609);
               float4 belt=float4(GroundScar(p+a),GroundScar(p-a),GroundScar(p+b),GroundScar(p-b));
               float density=dot(saturate(belt*1.527),float4(.25,.25,.25,.25));
               float fringe=saturate(1.91*(1-density));
               float soilEdge=lerp(scar,.65*density,.69*fringe);
               soilEdge+=fringe*(.21*(chips-.59)+.38*(grit-.31)+.21*(grain-.4));
               float coverage=smoothstep(.089,.639,soilEdge)*smoothstep(.013,.19,scar);
               clearing=lerp(clearing,coverage,smoothstep(.05,.33,density));

               // Light subsoil and small angular gravel on the slumped
               // shoulder. Use a tilted projection to avoid stretching
               // the stones into upright bars on the side of a steep cut.
               float cut=smoothstep(.008,.115,slope)*(1-smoothstep(.71,.82,scar));
               [branch] if(cut>.005)
               {
                   float2 gravelUV=(strike.xz+float2(-.24,.64)*strike.y)*31.7;
                   float2 u=(du.xz+float2(-.24,.64)*du.y)*31.7;
                   float2 v=(dv.xz+float2(-.24,.64)*dv.y)*31.7;
                   float flakes=_Rock_diff.SampleGrad(sampler_TrilinearRepeat,gravelUV,u,v).r;
                   float2 facets=_Rock_nor_gl.SampleGrad(sampler_TrilinearRepeat,gravelUV,u,v).rg*2-1;
                   float pale=smoothstep(.14,.93,16.4*flakes+.23*grain+.19*grit);
                   float3 dust=lerp(float3(.019,.012,.009),float3(.118,.091,.068),pale);
                   dust=lerp(dust,dust*float3(.83,.97,1.15),high);
                   torn=lerp(torn,torn*(.76+.49*pale)+dust*(.47+.67*grit),cut);
                   n=normalize(n+float3(facets.x,0,facets.y)*(.57*cut*clearing));
               }
           }
           [branch] if(scar>.82)
           {
               float chipsOfAsh=_Lichen.SampleGrad(sampler_TrilinearRepeat,
                   strike.xz*28,du.xz*28,dv.xz*28).g;
               float carbon=saturate((scar-.821)*5.59);
               float powder=saturate(3.9*chipsOfAsh+.32*grit+.28*grain+.15*chips);
               float ash=smoothstep(.29,.97,powder-.13*carbon+.113*i.c.y);
               float3 charred=lerp(float3(.032,.021,.017),float3(.239,.219,.194),ash);
               charred*=.59+.61*powder+.478*grit;
               float burn=smoothstep(.82,.947,scar+.22*(.31-powder)*saturate(3*carbon));
               torn=lerp(torn,charred,burn);
           }
           base=lerp(base,torn,clearing);
       }
       inlay*=1-clearing;
       snow*=1-clearing;
       // Respect the active cascade's fade. Sampling the last shadow
       // tile past its range left hard wedges behind the summit piers.
       float shade=1;
       float shadowFade=GetMainLightShadowFade(i.p);
       [branch] if(shadowFade<1)
           shade=lerp(MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p)),1,shadowFade);
       // Blend the two ridge horizons separately, keeping the open sky
       // visible at a pass. A near trunk still casts its own sharp shadow.
       float2 tile=i.p.xz+_ValleyGrid.xy;
       float2 heightBand=_ValleyHorizon.SampleLevel(sampler_ValleyHorizon,(tile+1)*_ValleyGrid.z,0).rg;
       float2 shadeBand=smoothstep(.48,4.7,heightBand-i.p.y);
       float ridge=lerp(shadeBand.x,shadeBand.y,high);
       float canopy=_ValleyCrown.SampleLevel(sampler_ValleyHorizon,(tile+16)*_ValleyGrid.w,0).r;
       if(_ValleyGrid.w>0)shade*=(1-.64*ridge)*(1-.78*canopy*smoothstep(16,32,d));
       float3 main=normalize(lerp(float3(.38,.77,1),float3(-.69,.55,.47),high));
       float diffuse=saturate(dot(n,main));
       diffuse=lerp(diffuse,.43,mesa*.39);
       float3 warm=float3(.24,.24,.25)+float3(1.08,.94,.71)*diffuse*shade;
       float3 cold=float3(.15,.19,.27)*(.4+.66*diffuse*shade);
       float3 col=lerp(dot(base,float3(.25,.64,.11)).xxx,base,.32+.68*day)*lerp(cold,warm,day);
       col+=base*snow*float3(.056,.133,.237)*(.87-.45*diffuse);
       col+=base*snow*saturate((1-i.n.y)*3)*float3(.29,.12,.061)*diffuse*shade;
       col*=lerp(float3(1,1,1),float3(.64,.78,1),cornice);
       col+=wet*.074*pow(1-saturate(dot(n,normalize(eye-i.p))),3)*float3(.58,.98,.82);
       col+=base*StarWash(i.p,eye,day)*(.22+.78*diffuse*shade)*(.63+road*.71);
       float contact=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       col*=lerp(1,contact,.89);
       col+=base*FireLight(i.p)+inlay;
       if(_EastChime.w+_WestChime.w>0)col+=base*SignalPool(i.p);
       // Keep lowland dapple on the canopy floor. A top-down pattern
       // stretches into columns when projected over a steep mesa.
       float dapple=sin(i.p.x*.41+sin(i.p.z*.39))*cos(i.p.z*.24);
       col*=lerp(.82+.18*dapple*(1-.93*smoothstep(.072,.34,slope)),CloudShadow(i.p),high);
       float fog=RoadMist(eye,i.p,d,day);
       // Above the mist the summit can still see clear sky. A cool,
       // grazing light picks out the ribs of the ridge against the stars
       // while low slopes recede behind trees and fires in the valley.
       float3 horizon=Horizon(eye);
       float summit=smoothstep(21,86,i.p.y-eye.y)*smoothstep(72,233,d);
       float night=summit*(1-day)*(1-FenMist(eye))*(1-.84*Firwood(eye));
       float moon=saturate(dot(lerp(geometric,n,.38),float3(-.72,.51,.466)));
       float altitude=smoothstep(70,197,i.p.y-eye.y);
       float crags=saturate(.39*moon+.42*ridgeRock+.19*i.c.y);
       // At skyline distances a single triangle spans the height of a
       // headwall. Follow the tilted strike of the rock there, so the
       // coarse mesh's long vertical seams don't become columns of light.
       float wall=smoothstep(125,316,d)*smoothstep(.146,.509,slope);
       [branch] if(night*wall>.001)
       {
           float vein=Veins(strike,du,dv,side);
           float shelf=saturate(.39+13.2*(vein-.064));
           crags=lerp(crags,.285*moon+.125*ridgeRock+.59*shelf,wall);
       }
       float3 pale=lerp(float3(.022,.036,.056),float3(.088,.134,.189),
           crags*(.25+.36*snow+.39*altitude));
       horizon=lerp(horizon,pale,night*.65);
       fog*=1-.15*summit*Highlands(eye);
       return float4(lerp(col,horizon,fog)*(1-_Pressure.y),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
