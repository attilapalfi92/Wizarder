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
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Dust,_Cracks,_Tile,_Rock_diff,_Rock_nor_gl,_Lichen;
   Texture2D _Sod_diff,_Sod_nor_gl,_Dirt_diff,_Dirt_nor_gl;
   float4 _Pressure;
   float _Iris;
   float Engrave(float distanceFromLine,float width)
   {
       float pixel=max(.001,fwidth(distanceFromLine));
       return saturate((width-abs(distanceFromLine))/pixel+.5)*saturate(2*width/pixel);
   }
   // The summit paving is a sighting table. Its scale is set flush with
   // the snow so foot placement and projectiles still use the terrain.
   float3 Meridian(float3 p,float wear,inout float3 rock)
   {
       float2 q=p.xz-float2(-12,-648);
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
   struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       o.pos=TransformObjectToHClip(p);o.p=p;o.n=n;o.c=c;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 eye=_WorldSpaceCameraPos;
       float d=distance(eye,i.p),day=Sunlight(eye);
       float3 base,soil;float road;
       float3 n=normalize(i.n);
       {
           float2 uv=i.p.xz*.31;
           float3 grass=_Sod_diff.Sample(sampler_TrilinearRepeat,uv).rgb;
           float3 path=_Dirt_diff.Sample(sampler_TrilinearRepeat,uv*.87).rgb;
           soil=path;
           road=1-smoothstep(.14,.31,i.c.x+.058*i.c.y-grass.g*.32);
           base=lerp(grass*float3(.85,1.04,.62),path*1.48,road)*(.72+.61*i.c.y);
           float3 m=lerp(_Sod_nor_gl.Sample(sampler_TrilinearRepeat,uv).xyz,
                 _Dirt_nor_gl.Sample(sampler_TrilinearRepeat,uv*.87).xyz,road)*2-1;
           n=normalize(n+float3(m.x,0,m.y)*.85);
       }

       float basin=BasinLight(i.p);
       float high=Highlands(i.p);
       float woods=Firwood(i.p);
       float3 slopeN=normalize(cross(ddy(i.p),ddx(i.p)));
       slopeN*=sign(slopeN.y);
       float wall=smoothstep(.28,.52,1-slopeN.y);
       float3 boulder=_Rock_diff.Sample(sampler_TrilinearRepeat,i.p.xz*.2).rgb;
       float outcrop=smoothstep(.43,.8,1-i.n.y+boulder.r*.86);
       base*=lerp(float3(1,1,1),float3(.54,.76,.64),woods);
       float wet=i.c.z*(1-smoothstep(-1.31,-.53,i.p.y));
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
           float reg=sin(.048*p.x-.031*p.y+1.83*sin(.02*p.y));
           float3 grit=lerp(float3(.38,.169,.067),float3(.73,.464,.228),saturate(.41+.43*i.c.y+.12*reg));
           float3 intact=grit*(.67+1.44*sand.r+.28*cracks.r+ripples);
           floorColor=lerp(floorColor,lerp(intact,soil*float3(2.3,1.7,1.36),road*.73),eastern);
           // Project the exposed beds of a cut dune along its face. Sand
           // viewed from below the rim otherwise stretches into long streaks.
           float bed=i.p.y+.21*sin(p.x*.72+p.y*.28);
           float2 xFace=float2(p.y,bed)*float2(.168,.191);
           float2 zFace=float2(p.x,bed)*float2(.168,.191);
           float2 w=lerp(i.n.xz,slopeN.xz,.62);
           w*=w;w*=w;
           float side=w.x/max(.0001,w.x+w.y);
           float3 strata=lerp(_Dust.Sample(sampler_TrilinearRepeat,zFace).rgb,
                              _Dust.Sample(sampler_TrilinearRepeat,xFace).rgb,side);
           float2 cutX=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,xFace).rg*2-1;
           float2 cutZ=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,zFace).rg*2-1;
           float3 split=lerp(float3(cutZ,0),float3(0,cutX.y,cutX.x),side);
           float erosion=.78+.13*sin(bed*2.18+p.x*.41+p.y*.29)+.09*sin(bed*8.88+11*strata.r);
           float ledge=max(wall,smoothstep(.23,.49,1-i.n.y))*dune*(1-road);
           float3 cliff=(float3(.29,.079,.034)+strata*float3(1.74,.82,.42))*erosion;
           floorColor=lerp(floorColor,cliff,ledge);
           float3 roughFace=normalize(lerp(i.n,slopeN,.32)+split*.83);
           n=normalize(lerp(n,roughFace,ledge*basin));
           base=lerp(base,lerp(floorColor,tiles,max(avenue,plinth)),basin);
       }
       float snow=0,cornice=0;
       if(high>.001)
       {
           float2 strata=float2(dot(i.p.xz,float2(.77,.64)),i.p.y+.39*i.p.x-.24*i.p.z);
           float2 joints=float2(dot(i.p.xz,float2(-.62,.78)),i.p.y-.27*i.p.x-.19*i.p.z);
           float stria=saturate(_Lichen.Sample(sampler_TrilinearRepeat,strata*float2(.034,.059)).r*4.6);
           float flake=saturate(_Lichen.Sample(sampler_TrilinearRepeat,joints*float2(.066,.023)).g*4.9);
           float2 surface=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,joints*.083).rg*2-1;
           float2 relief=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,strata*.209).rg*2-1;
           float fray=saturate(stria*.39+flake*.33+5.3*boulder.g);
           float steep=1-i.n.y+.31*(1-fray)-.071*i.c.y;
           float cuts=smoothstep(.23,.48,steep+.14*(1-i.c.a));
           float outcropWeight=max(max(cuts,outcrop),wall)*high*(1-road);
           float3 granite=float3(.161,.15,.176)*(.21+1.12*fray);
           base=lerp(base,granite,outcropWeight);
           snow=high*smoothstep(34,57,Snowpack(i.p)+15*i.c.y+11*stria-6);
           float lee=.11*i.n.x+.083*i.n.z-.146*road-.16*(1-i.c.a);
           float settle=1-smoothstep(.21,.51,steep+lee+.56*(.38-fray)+.19*surface.x);
           cornice=smoothstep(668,681,-i.p.z+1.4*i.c.y+fray)*(1-smoothstep(17,49,abs(i.p.x+12)))*(1-smoothstep(681,711,-i.p.z));
           settle=lerp(settle,1,cornice);
           float3 drift=float3(.633,.732,.85)*(.68+.21*i.c.y+.31*fray);
           base=lerp(base,drift*(1-.36*road),snow*settle);
           float3 rough=lerp(i.n,slopeN,.37);
           float2 chips=surface*.92+relief*.51;
           float3 crag=normalize(rough+float3(.69*chips.x,-.46*chips.y,.72*chips.y-.39*chips.x));
           n=normalize(lerp(lerp(n,i.n,snow*.69),crag,outcropWeight*.89*(1-.79*cornice)));
       }
       base*=.61+.52*i.c.a;
       float3 inlay=0;
       if(i.p.z< -633 && i.p.z> -663 && abs(i.p.x+12)<15)
           inlay=Meridian(i.p,saturate(.61*i.c.y+8*boulder.r),base);
       float scar=GroundScar(i.p);
       float grit=saturate(2.1*soil.g+1.24*boulder.r);
       float burn=smoothstep(.61,1,scar);
       float3 torn=soil*float3(.95,.73,.53)+float3(.022,.013,.008);
       float3 charred=(.016+.084*grit*grit)*float3(1.07,.93,.86);
       float clearing=smoothstep(.21,.63,scar+.34*(grit-.42));
       base=lerp(base,lerp(torn,charred,burn),clearing);
       inlay*=1-clearing;
       snow*=1-clearing;
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float3 main=normalize(lerp(float3(.38,.77,1),float3(-.69,.55,.47),high));
       float diffuse=saturate(dot(n,main));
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
       col*=lerp(.82+.18*sin(i.p.x*.41+sin(i.p.z*.39))*cos(i.p.z*.24),CloudShadow(i.p),high);
       float fog=RoadMist(eye,i.p,d,day);
       return float4(lerp(col,Horizon(eye),fog)*(1-_Pressure.y),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
