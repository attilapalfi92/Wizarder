Shader "Wizarder/KilnStone"
{
 Properties
 {
   [HideInInspector] _WearMark ("Impact",Vector)=(0,0,0,0)
   [HideInInspector] _WearSecond ("Previous impact",Vector)=(0,0,0,0)
   [HideInInspector] _WearThird ("Third impact",Vector)=(0,0,0,0)
   [HideInInspector] _WearFourth ("Fourth impact",Vector)=(0,0,0,0)
   [HideInInspector] _WearBurn ("Burn",Float)=0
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
   Texture2D _Rock_diff, _Rock_nor_gl, _Wall_diff;
   float4 _Pressure;
   CBUFFER_START(UnityPerMaterial)
     float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
     float _WearBurn;
     float4 _KilnLights[12];
     float4 _KilnPots[13];
     float4 _KilnDark[13];
   CBUFFER_END
   struct V
   {
       float4 pos:SV_POSITION;
       float3 p:TEXCOORD0;
       float3 q:TEXCOORD1;
       float3 normal:TEXCOORD2;
       float4 tint:COLOR;
       float kind:TEXCOORD3;
   };
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 color:COLOR,float2 uv:TEXCOORD0)
   {
       V o;
       o.p=TransformObjectToWorld(p);
       o.pos=TransformWorldToHClip(o.p);
       o.q=p;o.normal=n;o.tint=color;o.kind=uv.x;
       return o;
   }
   float KilnNoise(float2 p)
   {
       return frac(52.98206*frac(dot(p,float2(.06711056,.00583715))));
   }
   // Each pot has four radial furnace mouths. Find the closest lit
   // opening, then project its circular aperture and five iron bars.
   float Firebars(float3 p)
   {
       float2 projected=0;
       float best=1;
       [unroll] for(int j=0;j<13;j++)
       {
           float4 source=_KilnPots[j];
           float2 ray=p.xz-source.xz;
           float2 delta=abs(ray);
           float axial=max(delta.x,delta.y)-source.w*3.03;
           float side=min(delta.x,delta.y);
           float2 uv=float2(side/(max(.1,source.w+.36*axial)),(axial-3.45)*.283);
           float r2=dot(uv,uv);
           if(source.w>.1 && r2<best)
           {
               float4 closed=_KilnDark[j];
               float sideMask=delta.y>delta.x?(ray.y>0?closed.x:closed.z):(ray.x<0?closed.y:closed.w);
               if(sideMask>.5)continue;
               best=r2;
               projected=uv;
           }
       }
       float bars=abs(frac(projected.x*3.05+.5)-.5);
       float shadow=smoothstep(.061,.234+.16*projected.y,bars);
       float pulse=.93+.07*sin(_Time.y*3.93+p.x*.19-p.z*.13);
       return (1-smoothstep(.58,1,best))*(.176+.824*shadow)*pulse;
   }
   float4 frag(V i):SV_Target
   {
       float3 eye=_WorldSpaceCameraPos;
       float3 view=normalize(eye-i.p);
       float range=distance(eye,i.p);
       float3 side=normalize(i.normal);
       float3 u=normalize(cross(abs(side.y)>.84?float3(0,0,1):float3(0,1,0),side));
       float3 v=cross(side,u);
       float2 uv=float2(dot(i.q,u),dot(i.q,v));
       float2 offset=uv*.38+i.q.zy*.033;
       float3 rock=_Rock_diff.Sample(sampler_TrilinearRepeat,offset).rgb;
       float2 bump=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,offset).rg*2-1;
       float3 stain=_Wall_diff.Sample(sampler_TrilinearRepeat,uv*.143).rgb;
       float glass=1-step(.35,i.tint.a);
       float metal=step(.35,i.tint.a)*(1-step(.71,i.tint.a));
       float waymark=1-step(.06,abs(i.kind+4.267));
       metal=max(metal,waymark);
       float stone=step(.72,i.tint.a)*(1-step(.91,i.tint.a));
       float damp=1-smoothstep(-.97,1.25,i.p.y-.24*rock.r-.62*stain.g);
       float wear=rock.g*.73+stain.r*.27;
       float3 base=i.tint.rgb;
       [branch] if(metal+glass<.5)
       {
           // Running bond, with short headers every fifth course. The
           // floor has fewer, wider setts polished by glassmakers' feet.
           float2 pitch=lerp(float2(.545,.209),float2(.99,.563),stone);
           float2 cell=(uv+.031*(rock.rg-.17))/pitch;
           float row=floor(cell.y);
           float header=step(.789,frac(row*.2))*(1-stone);
           cell.x*=1+.89*header;
           cell.x+=.5*row+.067*stain.r;
           float2 local=frac(cell)-.5;
           float2 joint=(.5-abs(local))*pitch;
           float variant=KilnNoise(floor(cell));
           float seam=min(joint.x,joint.y);
           float mortar=1-smoothstep(.003,.013+.021*rock.r,seam);
           float blend=1-smoothstep(13,48,range);
           float2 lip=sign(local)*(1-smoothstep(.008,.036,joint));
           bump=bump*.65+lip*.72*blend;
           float3 soot=lerp(float3(.71,.586,.492),float3(1.26,1.177,1.071),variant);
           base*=.52+1.51*wear;
           base*=lerp(.946,soot,blend);
           base=lerp(base,float3(.086,.081,.068)*(.59+wear),mortar*blend);
           float tide=damp*saturate((stain.g*.65+rock.b-.153)*4.8);
           base=lerp(base,float3(.042,.078,.046)*(.53+2.9*wear),tide*.68);
       }
       else if(metal>.5)
       {
           float burnish=saturate(.18+wear*3.41);
           float green=smoothstep(.198,.316,stain.g+.366*rock.b);
           base*=.49+.67*burnish;
           base=lerp(base,float3(.061,.223,.175),green*.55*(1-waymark));
           bump*=.244;
       }
       else
       {
           bump*=.084;
           base*=.044;
       }
       float3 n=TransformObjectToWorldNormal(normalize(side+(u*bump.x+v*bump.y)*.49));
       float3 reflected=reflect(-view,n);
       float edge=pow(1-saturate(dot(n,view)),3);
       float3 key=normalize(float3(-.69,.55,.47));
       float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float sky=Sunlight(eye);
       float light=.51+.49*sky;
       float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       float3 overhead=float3(.355,.448,.456)*(.82+n.y*.32);
       float3 sun=float3(1.4,1.16,.88)*saturate(dot(n,key))*shadow*CloudShadow(i.p);
       float polished=saturate(metal*.68+glass+.17*stone+damp*.47);
       float3 shine=Horizon(eye)*(.43*edge+.06)*saturate(.5+reflected.y);
       shine+=float3(.77,.55,.351)*shadow*pow(saturate(dot(reflected,key)),52)*light;
       float3 localLight=0;
       [branch] if(range<36 && i.p.z<0)
       {
           [unroll] for(int k=0;k<12;k++)
           {
               float4 source=_KilnLights[k];
               float3 d=source.xyz-i.p;
               float d2=dot(d,d)+.016;
               float3 l=d*rsqrt(d2);
               float power=saturate(1-d2*.015625)*abs(source.w)/(1+.32*d2);
               float3 hue=source.w<0?float3(.137,.927,.785):float3(1.31,.391,.067);
               float spec=pow(saturate(dot(l,reflected)),21);
               localLight+=hue*power*(base*(.15+.85*saturate(dot(l,n)))+.49*polished*spec);
           }
           [branch] if(n.y>.51 && i.p.y<.04 && i.p.y>-.88)
           {
               float streak=Firebars(i.p);
               localLight+=(.31+2*base)*float3(.338,.103,.023)*streak;
           }
           localLight*=1-smoothstep(25,36,range);
       }
       base=SpellScoring(base,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
       float3 colour=base*((overhead+sun)*ao*light+FireLight(i.p))+shine*polished+localLight;
       colour+=waymark*i.tint.rgb*.37;
       if(glass>.5)
       {
           float bubbles=.58+.38*rock.g+.61*stain.g+.089*sin(_Time.y*2.37+.73*i.q.y);
           colour+=i.tint.rgb*bubbles+edge*.18;
       }
       float fog=RoadMist(eye,i.p,range,sky);
       if(i.p.z<0)fog*=lerp(.716,1,smoothstep(16,48,range));
       // Hot glass remains distinguishable through the marsh haze.
       fog=lerp(fog,1-pow(max(.0001,1-fog),.61),glass);
       return float4(lerp(colour,Horizon(eye),fog)*(1-_Pressure.y),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
