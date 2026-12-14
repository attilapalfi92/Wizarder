Shader "Wizarder/Close"
{
 Properties {
   _Bark ("Bark", Float) = 0
   _Sky ("Sky dome", Float) = 0
   _Relic ("Relic albedo", 2D) = "white" {}
   [HideInInspector] _Cull ("Cull", Float) = 2
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Tags { "LightMode"="UniversalForwardOnly" }
   Cull [_Cull]
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 4.5
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Road_diff, _Road_nor_gl, _Road_arm;
   Texture2D _Rock_diff, _Rock_nor_gl, _Rock_arm;
   Texture2D _Wall_diff, _Wall_nor_gl, _Wall_arm;
   Texture2D _Relic;
   struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float3 local:TEXCOORD2; float tag:TEXCOORD3; float3 tint:COLOR; float2 modelUV:TEXCOORD4; };
   float4 _Slice;
   float4 _Pressure;
   float4 _SlashColor;
   float4 _Gas[4];
   float4 _Lanterns[3];
   CBUFFER_START(UnityPerMaterial)
   float _Sky, _Bark;
   CBUFFER_END
   V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0,float2 modelUV:TEXCOORD1,float4 c:COLOR)
   {
       V o;
       o.world=TransformObjectToWorld(p);
       o.pos=TransformWorldToHClip(o.world);
       o.n=TransformObjectToWorldNormal(n);
       o.local=p;
       o.tint=c.rgb;
       o.tag=uv.x;
       o.modelUV=modelUV;
       return o;
   }
   float hash(float2 p)
   {
       float3 q=frac(p.xyx*.1031);
       q+=dot(q,q.yzx+33.33);
       return frac((q.x+q.y)*q.z);
   }
   float noise(float2 p)
   {
       float2 i=floor(p), f=frac(p);
       f=f*f*(3-2*f);
       return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
   }
   float cloud(float2 p) { return noise(p)*.52+noise(p*2.1)*.27+noise(p*5.1)*.14+noise(p*11.3)*.07; }
   float band(float d,float width)
   {
       float aa=clamp(fwidth(d)*.52,.003,.022);
       return 1-smoothstep(width+.002-aa,width+.002+aa,abs(d));
   }
   float4 frag(V i):SV_Target
   {
       float3 p=i.world, n=normalize(i.n), q=i.local;
       float3 eye=_WorldSpaceCameraPos, ray=normalize(p-eye);
       float3 mist=Horizon(eye);
       float day=Sunlight(eye);
       float3 moon=normalize(float3(.188,.496,1));
       float r=length(ray-moon);
       if(_Sky>.5)
       {
           float2 uv=ray.xz/(max(ray.y,0)+.18);
           float f=cloud(uv*float2(3.2,6.8)+cloud(uv*6)*.72+_Time.y*.01);
           f+=.25*(cloud(uv*25+f)-.5);
           float3 sky=lerp(mist,float3(.005,.009,.014),saturate(ray.y*1.6))*(.08+2.1*f);
           sky+=float3(.76,.86,.91)*(.014/(.014+r*r*4))*smoothstep(.25,.85,f);
           float crater=_Rock_diff.Sample(sampler_TrilinearRepeat,(ray.xy-moon.xy)*4).r;
           sky+=float3(1.21,1.13,.94)*(1-smoothstep(.042,.044,r))*(.22+crater*4)*smoothstep(.14,.68,f);
           float sun=length(ray-normalize(float3(.42,.37,-1)));
           float3 azure=lerp(mist,float3(.069,.245,.49),saturate(ray.y*1.65));
           azure=lerp(azure,float3(1,.86,.63),smoothstep(.51,.84,f)*saturate(ray.y*4));
           azure+=float3(1,.7,.35)*(.025/(sun*sun+.009)+4*(1-smoothstep(.038,.04,sun)));
           float3 sunset=lerp(mist,float3(.076,.048,.109),saturate(ray.y*1.65))*(.52+f*.96);
           float eclipse=length(ray-normalize(float3(.24,.32,-1)));
           sunset+=float3(1,.37,.069)*(.016/(.017+abs(eclipse-.088)) + 3.8*exp(-abs(eclipse-.088)*210));
           sunset*=.04+.96*smoothstep(.082,.086,eclipse);
           float3 cloudDir=normalize(_StormAt.xyz+float3(0,9,0)-eye);
           float thunder=_Thunder*(.19+f*f)*(.52+3.7*pow(saturate(dot(ray,cloudDir)),6));
           float3 clouds=lerp(lerp(sky,azure,day),sunset,BasinLight(eye));
           clouds=lerp(mist,clouds,smoothstep(-.005,.135,ray.y));
           return float4(clouds+float3(.26,.32,.71)*thunder,1);
       }
       bool stone=i.tag > -1.5;
       bool road=i.tag < -3.5 && i.tag > -4.5;
       float3 localN=TransformWorldToObjectDir(n);
       float3 axis=abs(localN.y)>.8 ? float3(0,0,1) : float3(0,1,0);
       float3 u=normalize(cross(axis,localN)), v=cross(localN,u);
       float2 uv=float2(dot(q,u),dot(q,v))/(road?2.6:stone?1.75:3.8);
       float3 albedo, bump, arm;
       #define SAMPLE_SET(P) albedo=P##_diff.Sample(sampler_TrilinearRepeat,uv).rgb; bump=P##_nor_gl.Sample(sampler_TrilinearRepeat,uv).xyz*2-1; arm=P##_arm.Sample(sampler_TrilinearRepeat,uv).rgb;
       if(road) { SAMPLE_SET(_Road) }
       else if(stone || i.tag < -4.5) { SAMPLE_SET(_Rock) }
       else { SAMPLE_SET(_Wall) }
       float patina=albedo.r;
       float wet=road ? smoothstep(.16,.6,noise(q.xz*.87)*.52+.59*(1-arm.g)) : .1;
       n=normalize(n+TransformObjectToWorldDir(u*bump.x+v*bump.y,false)*(road?1.42:stone?.65:.52)*(1-wet*.57));
       float3 base=albedo*i.tint*(stone?4.8:road?2.8:3.7);
       if(i.tag < -5.5)
       {
           base=_Relic.Sample(sampler_TrilinearRepeat,i.modelUV).rgb*1.45;
           n=normalize(lerp(n,i.n,.84));
       }
       if(_Bark>.5)
       {
           float2 scale=float2(.72,.48);
           float3 wood=lerp(_Relic.Sample(sampler_TrilinearRepeat,q.xy*scale).rgb,
                            _Relic.Sample(sampler_TrilinearRepeat,q.zy*scale).rgb,
                            smoothstep(.38,.82,abs(localN.x)));
           base=wood*float3(.68,.49,.33)*(.61+.52*noise(q.xz+q.y*.57));
       }
       base=lerp(base,dot(base,float3(.25,.65,.10)).xxx,.49-.41*day);
       base*=1-.36*wet;
       float3 L=normalize(float3(.38,.77,1));
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
       float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion*arm.r;
       float3 lighting=float3(.115,.154,.185)*(.58+.42*n.y)*ao+float3(.54,.69,.79)*saturate(dot(n,L))*shade;
       float3 glow=0;
       float3 reflectDir=reflect(ray,n);
       [unroll] for(int j=0;j<3;j++)
       {
           float3 l=_Lanterns[j].xyz-p;
           float light=(1-_Pressure.x)*pow(saturate(1-dot(l,l)*.36),2)/(1+dot(l,l)*6);
           lighting+=float3(5.8,2.31,.52)*light*(.27+saturate(dot(n,normalize(l))))*ao;
           glow+=float3(.21,.084,.024)*light;
       }
       float fresnel=pow(1-saturate(dot(-ray,n)),4);
       if(i.tag < -4.5 && i.tag > -5.5 && abs(p.x)<8.5 && abs(p.z)<8.5 && p.y>0)
       {
           float scale=cloud(q.xy*10+q.z*6);
           float tarnish=smoothstep(.36,.66,scale);
           base=lerp(float3(.048,.057,.06),float3(.17,.094,.04),tarnish);
           glow+=float3(.21,.28,.32)*fresnel*(.33+.67*patina);
           glow+=float3(.26,.16,.067)*pow(saturate(dot(reflectDir,normalize(float3(.2,.7,-1)))),18)*scale;
       }
       float rough=saturate(arm.g-.33*wet);
       float gloss=lerp(118,9,rough);
       float flame=0;
       [unroll] for(int k=0;k<4;k++)
       {
           float3 lamp=_Gas[k].xyz-p;
           float d2=dot(lamp,lamp);
           float pressure=(1-_Pressure.x)*_Gas[k].w*(.96+.04*sin(11*_Time.y+k*9));
           float3 warm=float3(8,3.53,1.35)*pressure*pow(saturate(1-d2*.017),2)/(1+d2*.86);
           lighting+=warm*(.025+saturate(dot(normalize(lamp),n)))*ao;
           glow+=warm*pow(saturate(dot(reflectDir,normalize(lamp))),gloss)*(.08+wet+fresnel)*ao;
           flame+=pressure*saturate(1-d2*3);
       }
       glow+=float3(.46,.66,.96)*pow(saturate(dot(reflectDir,L)),gloss)*shade*(.12+wet);
       if(road)
       {
           glow+=mist*wet*fresnel;
           float2 pool=p.xz+reflectDir.xz*3/max(.09,reflectDir.y);
           [unroll] for(int j=0;j<4;j++)
           {
               float2 d=(pool-_Gas[j].xz)*float2(1.9,.55);
               glow+=float3(1.33,.62,.21)*(1-_Pressure.x)*_Gas[j].w*wet/(1+dot(d,d)*3);
           }
           glow+=float3(.58,.78,1.1)*pow(saturate(dot(reflectDir,moon)),155)*wet*shade;
           lighting*=.3+.7*smoothstep(.85,1.65,length(p.xz));
       }
       if(stone)
       {
           float y=q.y;
           float x=abs(q.x);
           float weather=saturate((patina-.03)*5.3+noise(uv*97)*.74);
           float2 a=float2(x,y-2.03)+.005*bump.xy;
           float radial=length(a), angle=atan2(a.y,a.x+.00001);
           float face=1-smoothstep(.37,.435,x);
           float border=abs(y-1.62)+pow(x*1.75,3);
           float trim=band(border-1.33,.012)+band(border-1.39,.004);
           trim+=band(abs(y-.3)-.068,.014)+band(y-2.97,.018);
           trim+=face*(band(radial-.327,.006)+band(radial-.24,.004)+
                 band(radial-.287,.027)*band(sin(angle*47),.12));
           float relief=band(border-1.26,.035)+band(abs(y-.3)-.13,.042);
           relief+=band(radial-.368,.016)*face;
           float rune=face*(band(radial-.214,.004)+band(a.x,.004)*step(-1.25,a.y)*step(a.y,.66)
                    +band(radial-.131-.069*cos(7*angle),.0035)
                    +band(abs(a.y+.31)-a.x*1.64,.004)*step(a.x,.15));
           float fissure=abs(noise(uv*8)+.24*noise(uv*46)-.6);
           base=(base*1.35+.028)*(1-.72*saturate(relief+band(fissure,.008)+band(y-.15,.1)));
           base=lerp(base,float3(.58,.375,.16)*(.25+patina*2.4),weather*saturate(trim));
           glow+=float3(.92,.73,.47)*(weather*.75+.25)*rune*(.78+.18*sin(_Time.y*2));
           glow+=float3(.24,.16,.09)*exp(-radial*7)*(.27+.73*weather);
           lighting+=float3(.29,.37,.41)*(.78+.59*n.x)*smoothstep(0,.42,y);
           lighting+=float3(.44,.24,.1)*saturate(-n.x)*(.24+weather);
           glow+=float3(.46,.53,.6)*fresnel*(.24+weather);
           if(i.tag>=0)
           {
               glow=_SlashColor.rgb*exp(-2.5*max(0,_Time.y-i.tag))*(.3+patina);
               base=float3(.42,.41,.4)*patina;
           }
       }
       if(i.tag < -2.5 && i.tag > -3.5)
       {
           float2 pane=uv*float2(30,18);
           float lead=min(abs(frac(pane.x+pane.y)-.5),abs(frac(pane.x-pane.y)-.5));
           float glass=(.12+.78*noise(uv*48))*(.28+.72*smoothstep(.012,.105,lead));
           if(p.z< -246)
           {
               float2 plume=float2(p.x+p.z,p.y-_Time.y*.92);
               float flicker=noise(plume*5)+.4*noise(plume*10);
               float heat=q.y>4 ? .62+.26*sin(_Time.y*3)+.48*glass : .23+.91*flicker;
               base*=.06;
               glow=i.tint*heat*float3(1,.68,.38);
           }
           else glow=flame>0 ? float3(8.8,4,1.22)*flame*flame*(.48+noise(uv*110)) : i.tint*glass*.35;
       }
       if(i.tag < -7.5)
       {
           float h=abs(q.y-3);
           float scorch=saturate(1.18-h*3.8+noise(uv*80)*.37);
           float lattice=abs(frac((q.x+q.z+q.y)*7)-.5);
           glow=float3(8.3,4.26,1.64)*scorch*flame*flame*(.43+.64*noise(uv*105))*
               (.38+.62*smoothstep(.008,.07,lattice));
       }
       else if(i.tag < -6.5)
       {
           float active=0;
           [unroll] for(int j=0;j<3;j++) active+=saturate(1-distance(_Lanterns[j].xyz,p)*2);
           glow=i.tint*active*(1-_Pressure.x)*(.65+.09*sin(_Time.y*8))*(.45+noise(i.modelUV*82));
       }
       float dist=distance(p,eye);
       float drift=cloud(p.xz*.34+min(2,p.y)*1.45+_Time.y*.065);
       float fog=1-exp(-max(0,dist-5)*(.031+.18*drift*drift*exp(-abs(p.y)*.91)));
       fog=lerp(fog,1-exp(-max(0,dist-8)*lerp(.029,.0095,day)),Exterior(eye));
       lighting+=day*(.23+float3(.74,.57,.42)*shade*saturate(dot(n,L)))+FireLight(p);
       fog*=1-_Pressure.z*saturate(1-distance(p.xz,_Slice.xz)*.24);
       float3 c=lerp(base*lighting+glow,mist*(.7+.46*drift),fog);
       c*=lerp(.89,1.1,smoothstep(.016,.21,c.g));
       c*=1-_Pressure.y;
       c+=_SlashColor.rgb*.68*_Slice.w*exp(-abs(p.y-_Slice.y)*4)*saturate(1-distance(p.xz,_Slice.xz)*.32);
       return float4(c,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
