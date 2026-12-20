Shader "Wizarder/Heartwood"
{
 Properties
 {
  [HideInInspector] _WearMark ("Impact",Vector)=(0,0,0,0)
  [HideInInspector] _WearSecond ("Previous impact",Vector)=(0,0,0,0)
  [HideInInspector] _WearThird ("Third impact",Vector)=(0,0,0,0)
  [HideInInspector] _WearFourth ("Fourth impact",Vector)=(0,0,0,0)
  [HideInInspector] _WearBurn ("Burn",Float)=0
  [HideInInspector] _Growth ("Timber surface",Float)=0
 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Tags {"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Rock_diff,_Rock_nor_gl,_Wall_diff;
   float4 _Pressure;
   CBUFFER_START(UnityPerMaterial)
      float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
      float _WearBurn,_Growth;
   CBUFFER_END
   struct V
   {
      float4 pos:SV_POSITION;
      float3 p:TEXCOORD0;
      float3 q:TEXCOORD1;
      float3 n:TEXCOORD2;
      float4 tint:COLOR;
      float tag:TEXCOORD3;
      float2 flow:TEXCOORD4;
   };
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR,float2 uv:TEXCOORD0,float2 flow:TEXCOORD1)
   {
       V o;
       o.p=TransformObjectToWorld(p);
       o.pos=TransformWorldToHClip(o.p);
       o.q=p;o.n=n;o.tint=c;o.tag=uv.x;o.flow=flow;
       return o;
   }

   float2 AshHash(float2 p)
   {
       float3 h=frac(p.xyx*float3(.1099,.1183,.1378));
       h+=dot(h,h.yzx+31.728);
       return frac((h.xx+h.yz)*h.zy);
   }
   float AshNoise(float2 p)
   {
       float2 c=floor(p),s=frac(p);
       s=s*s*(3-2*s);
       return lerp(lerp(AshHash(c).x,AshHash(c+float2(1,0)).x,s.x),
                   lerp(AshHash(c+float2(0,1)).x,AshHash(c+1).x,s.x),s.y);
   }
   // The two nearest growth plates define an irregular network of
   // branching crevices. The finer strands of grain cross their edges.
   float3 BarkPlates(float2 p)
   {
       float2 c=floor(p),s=frac(p),offset=0;
       float first=12,second=12;
       [unroll] for(int y=-1;y<=1;y++)
       [unroll] for(int x=-1;x<=1;x++)
       {
           float2 j=float2(x,y);
           float2 v=j+.083+.834*AshHash(c+j)-s;
           float d=dot(v,v);
           if(d<first){second=first;first=d;offset=v;}
           else second=min(second,d);
       }
       return float3(offset,sqrt(second)-sqrt(first));
   }
   void LivingBark(float2 p,float up,float farAway,inout float3 tint,inout float2 bump)
   {
       float footprint=max(fwidth(p.x),fwidth(p.y)*.31);
       float fine=(1-smoothstep(.016,.103,footprint))*(1-smoothstep(29,78,farAway));
       float grit=_Rock_diff.Sample(sampler_TrilinearRepeat,p*3.29).r;
       float2 chip=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,p*float2(2.83,1.43)).rg*2-1;
       float mottles=AshNoise(p*float2(.79,.52)+6.37);
       float stain=AshNoise(p*float2(3.08,2.33)+8.77);
       float flecks=AshNoise(p*13.67);
       float brightness=.57*mottles+.28*stain+.15*flecks;
       // The fibres divert around each old branch socket. Only a few of
       // the candidate sockets are visible, and their widths vary.
       float2 grid=p*float2(.811,.426);
       float2 h=AshHash(floor(grid));
       float2 b=frac(grid)-(.296+.407*h);
       b.x+=.31*b.y*(2*h.y-1);
       float knot=length(b*float2(1.14,.972))*(.728+.59*h.y);
       float socket=step(.728,h.x)*(1-smoothstep(.107,.235,knot));
       float2 q=p;
       q.x-=b.x*socket*.691;
       q.x+=.48*(mottles-.5)+.131*(stain-.5)+.027*(flecks-.5)+.019*chip.x*fine;
       q.y+=.43*(stain-.5)+.057*chip.y*fine;
       float3 scales=BarkPlates(q*float2(4.38,.848));
       float grooves=1-smoothstep(.014,.087+.031*stain,scales.z);
       float ridges=smoothstep(.04,.31,scales.z);
       float grain=AshNoise(q*float2(36.9,4.167));
       float threads=smoothstep(.661,.904,grain+.102*chip.x);
       float valley=grooves*(.63+.37*stain)*(.41+.59*fine);
       float3 wood=lerp(float3(.124,.071,.048),float3(.388,.261,.164),brightness);
       wood=lerp(wood,tint,.274)*(.866+.21*ridges);
       wood*=1-.743*valley-.39*fine*threads;
       wood*=1+fine*((grit-.16)*.974+(flecks-.5)*.24+(grain-.5)*.146);
       float rings=.5+.5*sin(84*knot+1.73*stain+.97*flecks);
       wood=lerp(wood,wood*(.46+.83*rings)*smoothstep(.008,.081,knot),socket);
       // Pale crust grows above wet olive moss in sheltered pockets.
       float damp=.57*brightness+.32*stain+.21*flecks+.109*up+.143*(grit-.147);
       float moss=smoothstep(.675,.816,damp)*(1-.65*valley);
       float crust=smoothstep(.759,.818,stain*.417+mottles*.261+flecks*.322+.119*chip.y);
       wood=lerp(wood,float3(.117,.157,.051)*(.43+1.083*flecks+grit),moss);
       tint=lerp(wood,float3(.396,.413,.249)*(.63+1.28*grit),crust*.77);
       bump=chip*(.28+.28*fine)+bump*.26;
       bump+=scales.xy*float2(1.01,.38)*(.68+.67*valley)*(.47+.53*fine);
   }

   float3 WoodFloor(float2 p,float variation)
   {
       float r=length(p);
       float eddy=AshNoise(p*.63);
       float fleck=AshNoise(p*6.73);
       float uneven=AshNoise(p*1.99+.334);
       float radius=r+(eddy-.5)*.284+(uneven-.5)*.047+(fleck-.5)*.013;
       float phase=radius*24.14+sin(radius*7.71)*.718+variation*1.086;
       float grain=sin(phase);
       float focus=1-smoothstep(.49,3.7,fwidth(phase));
       float band=smoothstep(.644,.969,grain);
       float split=1-smoothstep(.01,.057,abs(p.x-.33*p.y-.16*(uneven-.5)));
       float3 c=float3(.203,.108,.063);
       c*=.87+.44*variation+.21*(eddy-.5)+.111*(fleck-.5);
       c*=1+focus*(.063*grain-.34*band);
       c*=1-.29*split*smoothstep(.38,1.17,r)*(1-smoothstep(1.5,3.6,r));
       return c;
   }

   // Axial cuts reveal long splitting fibres. Across the trunk these
   // resolve into eccentric rings and radial checks. Bend the heart with
   // height so a long vertical wound does not look like milled boards.
   float3 FreshAsh(float3 p,float2 uv,float upright,float variation,inout float2 bump)
   {
       float across=smoothstep(.31,.85,abs(upright));
       float width=max(fwidth(uv.x),fwidth(uv.y)*.426);
       float detail=1-smoothstep(.008,.066,width);
       float2 heart=p.xz+.176*sin(p.y*float2(.694,.956)+float2(3.21,1.072));
       float2 along=float2(uv.x+.079*sin(uv.y*.856),uv.y);
       float water=AshNoise(along*float2(1.12,.583)+5.531);
       float twoTone=AshNoise(along*float2(3.864,1.73)+13.21);
       float2 grid=along*float2(.915,.474);
       float2 h=AshHash(floor(grid));
       float2 v=frac(grid)-(.329+.342*h);
       float radial=length(v*float2(1.32,.96));
       float knot=step(.66,h.x)*(1-smoothstep(.073,.258,radial))*(1-across);
       along.x+=.181*(water-.5)+.047*(twoTone-.5)-knot*v.x*.826;
       float fibres=AshNoise(along*float2(47.11,2.947));
       float husk=AshNoise(along*float2(16.81,1.008)+2.764);
       float threads=AshNoise(along*float2(133.3,9.476));
       float rough=(fibres-.5)*.724+(threads-.5)*.453;
       float warp=AshNoise(heart*.796)+.196*AshNoise(heart*3.814);
       float r=length(heart*float2(.971,1.079))+.273*(warp-.61);
       r+=(.103*(water-.5)+.063*(husk-.5)+.022*rough)*(1-across);
       float angle=r*36.62+1.63*sin(r*6.249)+.533*cos(r*13.49)+variation*1.27;
       float phase=sin(angle);
       float focus=1-smoothstep(.53,3.2,fwidth(angle));
       float band=smoothstep(.57,.938,phase)*focus;
       float checks=1-smoothstep(.002,.037,abs(heart.x-.361*heart.y-(warp-.537)*.166));
       checks*=across*smoothstep(.426,.81,r)*(1-smoothstep(1.39,3.21,r));
       float3 c=lerp(float3(.358,.157,.069),float3(.751,.489,.267),
                     saturate(.481*water+.369*husk+.166*twoTone+.23*variation));
       float torn=smoothstep(.689,.897,fibres+.178*(threads-.41))*(1-across);
       float ridge=lerp(.056,.265,across)*(1.32-.681*twoTone);
       c*=1+detail*(rough*.37-.406*torn)-ridge*band-.437*checks;
       c*=1+knot*(.241*sin(137*radial+twoTone*4.26)-.576*(1-smoothstep(.012,.109,radial)));
       bump=bump*.37+float2(rough,.19*(threads-.47))*detail*(.614-.331*across);
       return c;
   }
   float4 frag(V i):SV_Target
   {
      float3 eye=_WorldSpaceCameraPos;
      float range=distance(i.p,eye);
      float3 view=normalize(eye-i.p);
      float3 n=normalize(i.n);
      float3 u=normalize(cross(abs(n.y)>.819?float3(0,0,1):float3(0,1,0),n));
      float3 v=cross(n,u);
      float2 uv=float2(dot(i.q,u),dot(i.q,v));
      float2 noiseUV=uv*.429;
      float3 rock=_Rock_diff.Sample(sampler_TrilinearRepeat,noiseUV).rgb;
      float2 bump=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,noiseUV).rg*2-1;
      float3 age=_Wall_diff.Sample(sampler_TrilinearRepeat,uv*.163).rgb;
      float3 streak=_Rock_diff.Sample(sampler_TrilinearRepeat,uv*float2(2.37,.133)).rgb;
      float3 worldNormal=TransformObjectToWorldNormal(n);
      float moss=saturate(.13+4.6*(rock.g+age.g*.7-.271)+.712*worldNormal.y);
      float variation=rock.g*.64+age.r*.36;
      float mark=1-step(.05,abs(i.tag+4.267));
      float lamp=1-step(.321,i.tint.a);
      float timber=step(.326,i.tint.a)*(1-step(.535,i.tint.a));
      float metal=max(mark,step(.536,i.tint.a)*(1-step(.72,i.tint.a)));
      float3 albedo=i.tint.rgb;
      bool tree=abs(_Growth-1)<.1;
      bool slice=tree && (i.tag>=0 || abs(i.tag+8.96)<.025);
      if(slice)
      {
          albedo=FreshAsh(i.q,uv,n.y,variation,bump);
          metal=0;lamp=0;
      }
      else if(_Growth>1.5 && timber>.5)
      {
          albedo=WoodFloor(TransformObjectToWorldDir(i.q,false).xz,variation);
          albedo=lerp(albedo,float3(.138,.158,.051),smoothstep(.81,.931,moss)*.366);
          bump*=.371;
          metal=0;lamp=0;
      }
      else if(tree && timber>.5)
      {
          float2 barkUV=abs(i.tag+8.17)<.02?i.flow:uv;
          LivingBark(barkUV,worldNormal.y,range,albedo,bump);
      }
      else if(timber>.5)
      {
          // Boards are sawn along the tree. On the long bridge the
          // grain follows each plank rather than circling its centre.
          float2 p=abs(n.y)>.61?i.q.zx:uv;
          p.x+=.032*sin(1.36*p.y)+.051*(streak.g-.14);
          float split=AshNoise(p*float2(49.83,1.37));
          float streaks=AshNoise(p*float2(16.94,.711));
          albedo*=.61+.736*variation+.48*streaks;
          albedo*=1-.46*smoothstep(.658,.891,split)*(1-smoothstep(.031,.121,fwidth(p.x)));
          albedo=lerp(albedo,float3(.146,.157,.072),smoothstep(.781,.941,moss)*.414);
          bump*=.514;
      }
      else if(metal>.5)
      {
          float stain=smoothstep(.188,.352,age.g*.9+rock.r*.55);
          albedo=lerp(albedo*(.55+1.74*variation),float3(.053,.175,.108),stain*.63*(1-mark));
          bump*=.26;
      }
      else if(lamp<.5)
      {
          float slab=.49+1.76*variation+.31*rock.r;
          float band=sin((uv.y+.12*sin(uv.x*3.36)+rock.y*.081)*17);
          float veins=1-smoothstep(.014,.113,abs(band+age.g-.17));
          albedo*=slab*(1+veins*.18);
          float grass=1-step(.93,i.tint.a);
          float3 green=lerp(float3(.047,.082,.018),float3(.253,.293,.061),saturate(3.79*variation-.08));
          float stain=max(grass,smoothstep(.528,.824,moss));
          albedo=lerp(albedo,green*(.59+2.03*rock.g),.846*stain);
          bump*=.67;
      }
      n=TransformObjectToWorldNormal(normalize(n+.574*(u*bump.x+v*bump.y)));
      float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
      float3 key=normalize(float3(-.69,.55,.47));
      float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p))*CloudShadow(i.p);
      float sky=Sunlight(eye);
      float day=.36+.64*sky;
      float3 ambient=float3(.317,.439,.411)*(.93+.328*n.y);
      float3 sun=float3(1.64,1.24,.771)*shade*saturate(dot(n,key));
      albedo=SpellScoring(albedo,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
      float3 colour=albedo*(day*ao*(ambient+sun)+FireLight(i.p));
      float edge=pow(1-saturate(dot(view,n)),3);
      float spec=pow(saturate(dot(reflect(-view,n),key)),37)*shade;
      colour+=metal*lerp(float3(.203,.317,.259),float3(.846,.496,.177),saturate(albedo.r*1.41))*
              (.51*edge+spec*1.44+.084);
      colour+=mark*i.tint.rgb*.28;
      colour+=lamp*i.tint.rgb*(.813+.661*rock.r+.063*sin(_Time.y*3.76+i.q.y));
      float fog=RoadMist(eye,i.p,range,sky);
      if(i.p.z<0)fog*=lerp(.614,1,smoothstep(20,78,range));
      return float4(lerp(colour,Horizon(eye),fog)*(1-_Pressure.y),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
