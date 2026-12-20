Shader "Wizarder/RookStone"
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
    Texture2D _Rock_diff,_Rock_nor_gl,_Wall_diff;
    float4 _Pressure;
    CBUFFER_START(UnityPerMaterial)
      float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
      float _WearBurn;
      float4 _KilnLights[12];
    CBUFFER_END
    struct V {
      float4 pos:SV_POSITION;
      float3 p:TEXCOORD0;
      float3 q:TEXCOORD1;
      float3 normal:TEXCOORD2;
      float4 tint:COLOR;
    };
    V vert(float3 p:POSITION,float3 n:NORMAL,float4 color:COLOR)
    {
      V o;
      o.p=TransformObjectToWorld(p);
      o.pos=TransformWorldToHClip(o.p);
      o.q=p;o.normal=n;o.tint=color;
      return o;
    }
    float Mottle(float2 p)
    {
       return frac(52.982016*frac(dot(p,float2(.06711,.00584))));
    }
    float4 frag(V i):SV_Target
    {
       float3 eye=_WorldSpaceCameraPos;
       float range=distance(eye,i.p);
       float3 face=normalize(i.normal);
       float3 u=normalize(cross(abs(face.y)>.899?float3(0,0,1):float3(0,1,0),face));
       float3 v=cross(face,u);
       float2 uv=float2(dot(i.q,u),dot(i.q,v));
       float3 rock=_Rock_diff.Sample(sampler_TrilinearRepeat,uv*.386).rgb;
       float2 grain=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,uv*.61+.38).rg*2-1;
       float3 decay=_Wall_diff.Sample(sampler_TrilinearRepeat,uv*float2(.128,.213)).rgb;
       float material=i.tint.a;
       float3 tint=i.tint.rgb;
       float mottled=saturate(rock.r*2.7+decay.g*.88+.067);
       float detail=1-smoothstep(19,77,range);
       float polish=.096;
       float lamp=0;
       float3 high=float3(1,.86,.63);
       float2 bump=.325*grain;
       [branch] if(material>.852 && material<.90)
       {
          // Water in the low joints of the vault roof. Break up the
          // long stripes of the hidden barrel courses with short slates.
          float2 cell=uv/float2(.857,.73)+grain*.016;
          cell.x+=floor(cell.y)*.46;
          float2 lip=frac(cell)-.5;
          float2 border=.5-abs(lip);
          float lead=1-smoothstep(.007,.026,min(border.x,border.y));
          float choice=Mottle(floor(cell));
          float moist=smoothstep(.22,.47,decay.g+rock.g*1.61+.089*choice);
          float lichen=moist*smoothstep(.14,.299,rock.g+decay.r+lead*.067);
          tint*=.49+.46*mottled+.43*choice;
          tint=lerp(tint,float3(.09,.129,.062)*(.53+.66*mottled),lichen*.74);
          tint*=1-detail*lead*.79;
          bump+=.26*sign(lip)*(1-smoothstep(.01,.043,border))*detail;
          polish=.21+.55*moist;
       }
       else if(material>.78)
       {
          // Eroded joints on the walls. Limestone trim shares the same
          // texture scale but the mouldings have no projected paving seams.
          float jointed=step(.91,material);
          float2 course=float2(.903,.393);
          float2 cell=(uv+.04*(rock.rg-.18))/course;
          cell.x+=.5*floor(cell.y)+.086*decay.r;
          float random=Mottle(floor(cell));
          float2 side=frac(cell)-.5;
          float2 joint=(.5-abs(side))*course;
          float shadow=1-smoothstep(.002,.013+.011*rock.g,min(joint.x,joint.y));
          float2 reveal=sign(side)*(1-smoothstep(.004,.022,joint));
          bump+=.36*detail*jointed*reveal;
          tint*=.55+.83*mottled;
          tint*=lerp(1,.74+.55*random,detail*jointed);
          tint=lerp(tint,float3(.092,.080,.068)*(.5+mottled),shadow*jointed*detail);
          float damp=1-smoothstep(-4.6,-2.81,i.p.y-.21*decay.g);
          tint=lerp(tint,float3(.059,.071,.068)*(.57+mottled),damp*(.37+decay.g));
          polish+=.36*damp;
       }
       else if(material>.65)
       {
          // Staggered, round-ended slate shingles. The lip and its narrow
          // cast shadow follow the scallop, even on the conical turrets.
          float2 sheet=uv/float2(.313,.229);
          float row=floor(sheet.y);
          sheet.x+=.5*row;
          float2 tile=frac(sheet);
          float edge=abs(tile.x-.5);
          float lip=tile.y-.33+sqrt(max(0,.29-edge*edge))*.58;
          float under=step(lip,0);
          float choice=Mottle(float2(floor(sheet.x+.5*under),row-under));
          float groove=1-smoothstep(.005,.04,abs(lip));
          groove=max(groove,smoothstep(.454,.494,edge)*(1-under));
          tint*=.53+.59*mottled+.27*decay.r;
          tint*=lerp(1,(.78+.64*choice)*(1-.69*groove),detail);
          bump+=detail*float2((tile.x-.5)*.13,.33*groove-.09);
          polish=.42;
       }
       else if(material>.53)
       {
          float bronze=smoothstep(.08,.21,tint.r);
          tint*=.63+.63*mottled;
          float oxidation=smoothstep(.262,.415,decay.g+rock.b*.63);
          tint=lerp(tint,float3(.047,.181,.151),oxidation*.58*bronze);
          bump*=.34;
          high=lerp(float3(.64,.71,.796),float3(1,.71,.38),bronze);
          polish=.889;
       }
       else if(material>.41)
       {
          float across=uv.x+.067*rock.g+.043*sin(uv.y*3+decay.r);
          float rings=sin(across*97+2.38*sin(across*22)+1.33*rock.b);
          tint*=.614+.756*mottled+detail*.096*rings;
          bump*=float2(.716,.29);
          polish=.169;
       }
       else if(material>.28)
       {
          tint*=.81+.39*mottled;
          bump*=.16;
          polish=.253;
       }
       else if(material<.086)
       {
          // Each lancet has three colours of glass around a gilded
          // lozenge. Keep the lead strips in place when the pane falls.
          float slot=round(uv.x/1.194);
          float2 pane=float2(uv.x-slot*1.194,uv.y-2.837);
          float2 warped=pane+grain*.014*detail;
          float2 diamond=float2(warped.x*3.15+warped.y*2.19,
                                warped.x*3.15-warped.y*2.19);
          float2 cell=diamond+.5;
          float2 edge=.5-abs(frac(cell)-.5);
          float lead=1-smoothstep(.018,.052,min(edge.x,edge.y));
          float joint=1-smoothstep(.044,.091,length(edge));
          float id=Mottle(floor(cell)+float2(9*slot,4));
          float cool=step(i.tint.r,i.tint.b);
          float3 dark=lerp(float3(.478,.029,.014),float3(.024,.106,.35),cool);
          float3 bloom=lerp(float3(.98,.279,.043),float3(.037,.467,.486),cool);
          float band=abs(pane.x)*2.211+abs(pane.y)*.768;
          float border=smoothstep(.334,.386,abs(pane.x));
          float foil=1-smoothstep(.003,.021,abs(abs(pane.x)-.393));
          float3 panel=lerp(dark,bloom,.21+.57*id);
          panel=lerp(panel,i.tint.rgb*.69,saturate(.56+.48*id)*(1-smoothstep(.83,1.03,band)));
          panel=lerp(panel,dark*.61,border);
          panel*=.618+.37*mottled+.31*id;
          panel=lerp(panel,float3(.019,.014,.021),lead*detail*.935);
          panel=lerp(panel,float3(1.316,.615,.146),max(foil,joint)*detail*.83);
          tint=panel*.17;
          lamp=1;
          i.tint.rgb=panel;
          bump*=.26;
          polish=.53;
       }
       else
       {
          lamp=1;
          tint*=.117;
          polish=.68;
          bump*=.137;
       }
       float3 normal=TransformObjectToWorldNormal(normalize(face+u*bump.x+v*bump.y));
       float3 ray=normalize(i.p-eye);
       float3 reflected=reflect(ray,normal);
       float fresnel=pow(1-saturate(dot(-ray,normal)),3);
       float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p))*CloudShadow(i.p);
       float day=Sunlight(eye);
       float3 sky=Horizon(eye);
       float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       float3 key=normalize(float3(-.64,.58,.51));
       float3 beam=float3(1.47,1.13,.74)*shadow*saturate(dot(key,normal));
       float vault=(1-smoothstep(-2.94,.29,i.p.y))*smoothstep(58,62,i.p.x)*(1-smoothstep(87,90,i.p.x));
       float3 air=float3(.384,.438,.51)*(.773+.324*normal.y)*(1-.73*vault);
       float3 glint=sky*(.081+.61*fresnel)*saturate(.51+.83*reflected.y)*(1-.74*vault);
       glint+=high*shadow*pow(saturate(dot(key,reflected)),42)*(.47+.71*day);
       float3 spill=0;
       [branch] if(range<27 && i.p.z<0)
       {
          [unroll] for(int k=0;k<12;k++)
          {
             float4 fixture=_KilnLights[k];
             float3 d=fixture.xyz-i.p;
             float d2=dot(d,d)+.01;
             d*=rsqrt(d2);
             float power=saturate(1-.017*d2)*abs(fixture.w)/(1+.49*d2);
             float3 hue=fixture.w<0?float3(.198,.564,1.21):float3(1.24,.531,.13);
             float spot=pow(saturate(dot(d,reflected)),22);
             spill+=hue*power*(tint*(.226+.89*saturate(dot(normal,d)))+.284*polish*spot);
          }
          spill*=1-smoothstep(19,27,range);
       }
       tint=SpellScoring(tint,i.p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
       float3 rgb=tint*((air+beam)*(.51+.49*day)*ao+FireLight(i.p))+polish*glint+spill;
       rgb+=lamp*i.tint.rgb*(.65+.53*mottled+.034*sin(3.7*_Time.y+uv.x+2*uv.y));
       float fog=RoadMist(eye,i.p,range,day);
       fog*=lerp(.52,1,smoothstep(9,49,range))*(1-.282*lamp);
       return float4(lerp(rgb,sky,fog)*(1-_Pressure.y),1);
    }
    ENDHLSL
   }
   UsePass "Universal Render Pipeline/Lit/ShadowCaster"
   UsePass "Universal Render Pipeline/Lit/DepthOnly"
   UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
