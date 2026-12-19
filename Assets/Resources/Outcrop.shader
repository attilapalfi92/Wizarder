Shader "Wizarder/Outcrop"
{
 Properties
 {
    _Sandstone ("Sandstone",2D)="white"{}
    _Lichen ("Lichen",2D)="white"{}
    _Scree ("Loose gravel",Float)=0
    [HideInInspector] _WearMark ("Impact",Vector)=(0,0,0,0)
    [HideInInspector] _WearBurn ("Burn",Float)=0
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Tags { "LightMode"="UniversalForwardOnly" }
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Rock_diff,_Rock_nor_gl,_Sandstone,_Lichen;
   CBUFFER_START(UnityPerMaterial)
   float _Scree;
   float4 _WearMark;
   float _WearBurn;
   CBUFFER_END
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       o.pos=TransformObjectToHClip(p);
       o.p=TransformObjectToWorld(p);
       o.n=TransformObjectToWorldNormal(n);
       o.c=c;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 p=i.p,eye=_WorldSpaceCameraPos;
       if(_Scree>.5)clip(.66-GroundScar(p));
       float d=distance(eye,p),day=Sunlight(eye);
       float3 n=normalize(i.n);
       float3 facet=normalize(cross(ddy(p),ddx(p)));
       n=normalize(lerp(n,facet*sign(dot(facet,n)),.44));
       // Project the grain in world space. Turning the UV axes with the
       // interpolated normal stretched a small crack across an entire face.
       float3 w=n*n;
       w*=w;
       w/=max(.0001,w.x+w.y+w.z);
       float3 q=p*.158;
       q.y+=dot(q.xz,float2(.21,-.17));
       float2 bx=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,q.zy).rg*2-1;
       float2 by=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,q.xz).rg*2-1;
       float2 bz=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,q.xy).rg*2-1;
       float3 bump=w.x*float3(0,bx.y,bx.x)+w.y*float3(by.x,0,by.y)+w.z*float3(bz.x,bz.y,0);
       bump-=n*dot(bump,n);
       float3 lichen=_Lichen.Sample(sampler_TrilinearRepeat,q.zy*.64).rgb*w.x
                    +_Lichen.Sample(sampler_TrilinearRepeat,q.xz*.64).rgb*w.y
                    +_Lichen.Sample(sampler_TrilinearRepeat,q.xy*.64).rgb*w.z;
       float2 strata=float2(dot(p.xz,float2(.77,.64)),p.y+.39*p.x-.24*p.z);
       float2 joints=float2(dot(p.xz,float2(-.62,.78)),p.y-.27*p.x-.19*p.z);
       float3 grain=_Rock_diff.Sample(sampler_TrilinearRepeat,joints*float2(.12,.196)).rgb;
       float3 patina=_Lichen.Sample(sampler_TrilinearRepeat,strata*float2(.028,.051)).rgb;
       float broad=saturate(lichen.g*4.1+grain.g*14+patina.r*2.8);
       float rusty=saturate(9*(patina.r-patina.b)+.29*grain.g);
       float bed=strata.y*.78+sin(joints.x*.56)*.16+.54*patina.r+.12*lichen.g;
       float seams=1-smoothstep(.008,.086,abs(frac(bed)-.5));
       float cleft=seams*smoothstep(.12,.74,.93-broad)+saturate(dot(bump,bump)*1.25);
       float3 granite=lerp(float3(.118,.134,.152),float3(.197,.135,.107),rusty);
       granite*=.54+.96*broad+.17*sin(bed*3.14);
       granite+=grain*2.37+lichen*.24;
       float2 sr=float2(joints.x*.081,p.y*.116+patina.r*.097);
       float3 sand=_Sandstone.Sample(sampler_TrilinearRepeat,sr).rgb;
       float bedding=p.y+.23*sin(p.x*.72+p.z*.28)+.48*sand.r;
       float weather=.78+.13*sin(bedding*2.18+p.x*.41+p.z*.29)+.09*sin(bedding*8.88+11*sand.r);
       float3 dune=(float3(.29,.079,.034)+sand*float3(1.74,.82,.42))*weather;
       float3 base=lerp(granite,dune,i.c.g)*(1-.38*saturate(cleft));
       // Lichen takes hold in fissures near the damp lower ledges. Powder
       // builds on the same uphill lips as the drift on the terrain below.
       float up=n.y+.42*bump.y;
       float growth=i.c.b*smoothstep(.19,.88,up*.41+lichen.g*3.2+patina.g*2.7+.18*cleft);
       float3 moss=lerp(float3(.074,.095,.028),float3(.173,.191,.054),broad);
       base=lerp(base,moss,growth);
       float lee=up-.086*n.x+.113*n.z+.51*(broad-.53)+.24*cleft;
       float snow=i.c.a*smoothstep(.15,.56,lee);
       base=lerp(base,float3(.639,.736,.869)*(.73+.31*broad),snow);
       n=normalize(n+bump*(1.12-.71*snow));
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
       float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       float3 L=normalize(lerp(float3(.38,.77,1),float3(-.69,.55,.47),Highlands(p)));
       float diffuse=saturate(dot(n,L))*shade;
       float3 ambient=lerp(float3(.13,.177,.275),float3(.246,.251,.267),day);
       float3 direct=lerp(float3(.44,.55,.78),float3(1.13,.921,.71),day);
       float3 lit=ambient*(.77+.37*n.y)+direct*diffuse;
       lit+=StarWash(p,eye,day)*(.21+.57*diffuse)+FireLight(p);
       lit+=snow*float3(.034,.118,.225)*(.78-.42*diffuse);
       base=SpellScoring(base,p,_WearMark,_WearBurn);
       float3 colour=base*lit*ao*i.c.r*CloudShadow(i.p);
       return float4(lerp(colour,Horizon(eye),RoadMist(eye,p,d,day)),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
