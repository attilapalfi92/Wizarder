Shader "Wizarder/Abbey"
{
 Properties
 {
   [HideInInspector] _WearMark ("Impact",Vector)=(0,0,0,0)
   [HideInInspector] _WearSecond ("Previous impact",Vector)=(0,0,0,0)
   [HideInInspector] _WearThird ("Third impact",Vector)=(0,0,0,0)
   [HideInInspector] _WearFourth ("Fourth impact",Vector)=(0,0,0,0)
   [HideInInspector] _WearBurn ("Burn",Float)=0
   [HideInInspector] _AbbeyWeather ("Abbey ashlar and glazing",Float)=0
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Tags { "LightMode"="UniversalForwardOnly" }
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   #include "AbbeyTessera.hlsl"
   Texture2D _Rock_diff, _Rock_nor_gl, _Wall_diff, _Wall_nor_gl;
   float4 _Pressure;
   CBUFFER_START(UnityPerMaterial)
     float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
     float _WearBurn;
     float _AbbeyWeather;
   CBUFFER_END
   struct V { float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 q:TEXCOORD1;
              float3 p:TEXCOORD2;float3 tint:COLOR;float tag:TEXCOORD3; };
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 color:COLOR,float2 uv:TEXCOORD0)
   {
       V o;
       o.p=TransformObjectToWorld(p);o.n=n;o.q=p;o.tint=color.rgb;o.tag=uv.x;
       o.pos=TransformWorldToHClip(o.p);
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 eye=_WorldSpaceCameraPos;
       float3 face=normalize(i.n);
       float3 u=normalize(cross(abs(face.y)>.85?float3(0,0,1):float3(0,1,0),face));
       float3 v=cross(face,u);
       float2 uv=float2(dot(i.q,u),dot(i.q,v));
       float range=distance(i.p,eye);
       float metal=saturate(1.1-abs(i.tag+5)*1.4);
       float waymark=1-step(.052,abs(i.tag+4.267));
       metal=max(metal,waymark);
       float brass=saturate((i.tint.r-i.tint.b-.095)*6);
       float lamp=step(1.01,i.tint.r);
       float block=step(.139,i.tint.r)*(1-brass)*(1-metal);
       // Both projections live on the stone itself. Cast-off arch stones
       // keep their carved faces when the player knocks down the vault.
       float2 brick=uv*float2(.245,.239);
       float2 split=uv*.468+i.q.z*.044;
       float3 wall=_Wall_diff.Sample(sampler_TrilinearRepeat,brick).rgb;
       float3 rock=_Rock_diff.Sample(sampler_TrilinearRepeat,split).rgb;
       float2 bump=lerp(_Rock_nor_gl.Sample(sampler_TrilinearRepeat,split).rg,
           _Wall_nor_gl.Sample(sampler_TrilinearRepeat,brick).rg,block)*2-1;
       float stain=saturate(rock.r*3.8+wall.g*.92);
       float grain=lerp(.33+2.83*rock.b,.34+2.67*wall.g,block);
       float3 base=i.tint*grain*(.8+.34*stain);
       // Object-space courses keep their chipped edges on fragments.
       // Other landmarks sharing this shader retain their native finish.
       float glass=0;
       [branch] if(_AbbeyWeather>.5)
       {
           glass=1-step(.4,abs(i.tag+7));
           if(glass>.5)
           {
               lamp=0;brass=0;metal=0;
               base*=.067;
           }
           else if(abs(i.tag+8)<.4)
           {
               float knot=sin(uv.x*5.24+2.9*rock.b);
               float fibre=sin(133*uv.y+4*wall.r+2.6*knot);
               base=i.tint*(.52+rock.b*1.62+fibre*.138);
               bump*=.37;
               brass=0;metal=0;
           }
           else if(i.tag < -10.6)
           {
               // Pale wind crust settles in the pits of the granite.
               // Keep the frost in mesh space after a slab breaks free.
               float ridge=sin(1.49*uv.x+3.91*uv.y+rock.r*7+wall.g*3);
               float frost=smoothstep(.31,.875,2.72*rock.r+1.74*wall.g+.11*ridge
                      +.35*sin(1.7*uv.x+4.13*abs(i.tag+11)+uv.y*.84));
               float snowbank=1-step(.33,abs(i.tag+12));
               float crust=lerp(frost*saturate(face.y),1,snowbank);
               float3 slate=i.tint*(.53+2.57*rock.b+.48*wall.g);
               float3 snowTint=float3(.556,.652,.772)*(.876+.132*frost+.068*ridge);
               base=lerp(slate,snowTint,crust);
               bump=lerp(bump*.63,bump*.122,crust);
               metal=0;brass=0;
           }
           else if(brass<.1 && metal<.1 && lamp<.1)
           {
               float2 course=uv*float2(.77,1.66)+.042*(rock.rg-.153);
               float row=floor(course.y);
               course.x=course.x*(.88+.237*frac(row*.619))+row*.435;
               float2 tile=floor(course);
               float2 off=frac(course)-.5;
               float2 edge=(.5-abs(off))*float2(1.3,.602);
               float seam=min(edge.x,edge.y);
               float age=frac(52.982*frac(dot(tile,float2(.06711,.005838))));
               float worn=1-smoothstep(.009,.036+.019*rock.g,seam);
               float intact=1-smoothstep(32,97,range);
               float2 bevel=sign(off)*(1-smoothstep(.013,.066,edge));
               bump=bump*.57+bevel*intact*.83;
               base=lerp(i.tint*(.466+grain*.49),base,.37);
               base*=.827+age*.292;
               base*=1-.54*worn*intact;
               float moss=saturate((rock.b-rock.r)*4.7+.142-.19*age);
               base*=lerp(float3(1,1,1),float3(.64,.733,.569),moss);
               if(abs(i.tag+9)<.4 && face.y>.95)
               {
                   float phase=abs(i.tag+9)*18;
                   float drift=sin(i.q.x*1.6+phase+.87*sin(i.q.z*1.31))*.41;
                   drift+=.32*cos(i.q.z*.96+.74*phase)+.34*rock.g+.91*wall.r;
                   float charred=smoothstep(.44,.77,drift);
                   float ash=smoothstep(.69,1.06,drift+rock.g*.47);
                   base*=1-.56*charred;
                   base=lerp(base,float3(.303,.271,.253)*(.694+rock.g),ash);
                   bump*=1-.68*ash;
               }
           }
       }
       float3 n=TransformObjectToWorldNormal(normalize(face+(u*bump.x+v*bump.y)*lerp(.57,.18,max(brass,metal))));
       float3 dir=normalize(eye-i.p);
       float rim=pow(1-saturate(dot(n,dir)),3);
       float3 key=normalize(float3(-.69,.55,.47));
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float day=Sunlight(eye);
       float snow=smoothstep(.46,.94,n.y+.22*stain)*smoothstep(145,157,i.p.y)*(1-metal)*(1-brass);
       // The Archive stands above the world. Keep the frost baked into
       // its paving without adding a second snow cap to the whole model.
       if(eye.y>800)snow=0;
       base=lerp(base,float3(.57,.69,.81)*(.8+.57*stain),snow);
       float soot=.7+.3*smoothstep(-.6,4,i.q.y+1.6*stain);
       base=SpellScoring(base*soot,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
       float occlusion=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       float daylight=.29+.71*day;
       float3 bounce=float3(.243,.334,.477)*(.86+.32*n.y);
       float crypt=smoothstep(132,138,i.p.y);
       float3 sky=bounce*daylight*(.52+.48*crypt);
       float3 sun=float3(1.42,1.19,.935)*saturate(dot(key,n))*shade*daylight;
       float3 colour=base*((sky+sun*CloudShadow(i.p))*occlusion+FireLight(i.p));
       float metalness=max(metal,brass);
       float3 patina=lerp(float3(.176,.226,.293),float3(.56,.294,.077),brass);
       colour+=patina*metalness*(rim*.45+pow(saturate(dot(reflect(-dir,n),key)),44)*shade*1.26);
       colour+=lamp*i.tint*(.81+.16*sin(_Time.y*1.53+i.q.y)+rock.g);
       colour+=waymark*i.tint*(.313+.21*rock.g);
       if(_AbbeyWeather>.5 && abs(i.tag+10)<.35)
           colour+=i.tint*(.288+.158*rock.g);
       [branch] if(glass>.5)
       {
           float3 glow=Tessera(i.q.xy,i.tint,min(.4,.008+.003*range));
           colour+=glow*(.536+.67*rock.g+.46*wall.r)*(.63+.37*daylight)+rim*.21;
       }
       float fog=RoadMist(eye,i.p,range,day);
       float3 air=lerp(float3(.077,.098,.105),Horizon(eye),crypt);
       return float4(lerp(colour,air,fog)*(1-_Pressure.y),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
