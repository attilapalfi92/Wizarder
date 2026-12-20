Shader "Wizarder/Westreach grass"
{
 Properties
 {
    _Brush ("Grasses",2D)="white"{}
    _Ground ("Relief and verges",2D)="black"{}
    _Region ("Terrain grid",Vector)=(0,0,1,0)
 }
 SubShader
 {
  Tags { "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Brush, _Ground;
   float4 _Pressure;
   CBUFFER_START(UnityPerMaterial)
       float4 _Region;
   CBUFFER_END
   struct Input
   {
       float3 p:POSITION;
       float2 uv:TEXCOORD0;
       float2 root:TEXCOORD1;
       float4 tint:COLOR;
       UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float2 uv:TEXCOORD1; float3 c:COLOR;};

   // Match the two triangles in Marches.FarRead. Bilinear heights leave
   // floating clumps on convex banks and bury the turf at the foot of a rise.
   float4 TerrainAt(float2 xz,out float2 slope)
   {
       float2 grid=(xz-_Region.xy)*.5;
       int2 cell=(int2)clamp(floor(grid),0,_Region.z);
       float2 k=saturate(grid-cell);
       bool east=k.x>=k.y;
       float4 a=_Ground.Load(int3(cell,0));
       float4 b=_Ground.Load(int3(cell+(east?int2(1,0):int2(0,1)),0));
       float4 c=_Ground.Load(int3(cell+1,0));
       slope=.5*float2(b.r-a.r,c.r-b.r);
       slope=east?slope:slope.yx;
       return a*(1-max(k.x,k.y))+b*abs(k.x-k.y)+c*min(k.x,k.y);
   }
   V vert(Input i)
   {
       UNITY_SETUP_INSTANCE_ID(i);
       V o;
       float3 root=float3(i.root.x,0,i.root.y);
       float3 anchor=TransformObjectToWorld(root);
       float2 slope;
       float4 land=TerrainAt(anchor.xz,slope);
       anchor.y=land.r;
       float d=distance(anchor,_WorldSpaceCameraPos);
       float tip=step(.001,i.p.y);
       float extent=smoothstep(1.75,2.73,land.g+.39*i.tint.y)*smoothstep(.27,.87,land.a);
       extent*=smoothstep(.62,1.43,d)*(1-smoothstep(29,49,d+i.tint.z*4));
       extent*=1-smoothstep(.28,.58,dot(slope,slope));
       extent*=1-smoothstep(.29,.53,GroundScar(anchor));
       // Keep the same moving snowline as the ground. Let only tufts
       // with long silver tips emerge through the deeper drifts.
       float frost=smoothstep(25,54,Snowpack(anchor)+14*land.b);
       extent*=1-smoothstep(.55,1.13,frost*(.389+.82*i.tint.y));
       float3 blade=i.p-root;
       blade.y*=(lerp(.86,.56,saturate(_Region.w))+land.b*.52)*(1-.32*frost);
       blade.y+=dot(blade.xz,slope)*(1-tip);
       float sway=sin(_Time.y*2.1+dot(anchor.xz,float2(1.35,.67)));
       blade.x+=tip*(.052*sway+.029*sin(anchor.z*.15+_Time.y));
       blade.xz+=tip*SpellGust(anchor)*.24;
       o.p=anchor+blade*extent-float3(0,.042,0);
       o.pos=TransformWorldToHClip(o.p);
       o.uv=i.uv;
       float t=saturate(land.b+.36*(i.tint.x-.5));
       float3 fern=lerp(float3(.045,.107,.022),float3(.223,.285,.048),t);
       float3 straw=lerp(float3(.098,.146,.039),float3(.4,.308,.073),t);
       float3 hue=lerp(fern,straw,saturate(_Region.w*.72+.66*(1-land.a)));
       hue=lerp(hue,lerp(float3(.048,.035,.027),float3(.317,.173,.055),t),saturate(_Region.w-1));
       float3 rime=lerp(float3(.213,.215,.196),float3(.576,.678,.767),t);
       hue=lerp(hue,rime,frost*lerp(.59,.987,tip));
       o.c=hue*lerp(.31,1.54,tip)*(.79+.62*i.tint.z)*CloudShadow(anchor);
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float4 tex=_Brush.SampleBias(sampler_LinearClamp,i.uv,-.74);
       float d=distance(_WorldSpaceCameraPos,i.p);
       clip(tex.a-lerp(.37,.146,saturate(d/25)));
       tex.rgb/=max(.28,tex.a);
       float day=Sunlight(_WorldSpaceCameraPos);
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float3 c=i.c*tex.rgb*(.35+.65*shade)*lerp(float3(.098,.157,.21),float3(1.11,.94,.71),day);
       c+=i.c*tex.rgb*StarWash(i.p,_WorldSpaceCameraPos,day)*(.13+.57*shade);
       c+=i.c*FireLight(i.p);
       float fog=RoadMist(_WorldSpaceCameraPos,i.p,d,day);
       return float4(lerp(c,Horizon(_WorldSpaceCameraPos),fog)*(1-_Pressure.y),1);
   }
   ENDHLSL
  }
 }
}
