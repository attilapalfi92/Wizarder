Shader "Wizarder/Brush"
{
 Properties
 {
    _Brush ("Leaf spray",2D)="white"{}
    _Needles ("Evergreen",Float)=0
 }
 SubShader
 {
  Tags { "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Brush;
   float4 _Pressure;
   CBUFFER_START(UnityPerMaterial)
   float _Needles;
   CBUFFER_END
   struct Input {float3 p:POSITION;float2 uv:TEXCOORD0;float2 root:TEXCOORD1;float4 tint:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float2 uv:TEXCOORD1; float3 c:COLOR;};
   V vert(Input i)
   {
       UNITY_SETUP_INSTANCE_ID(i);
       V o;
       o.p=BendLeaves(TransformObjectToWorld(i.p),i.uv,_Needles);
       float phase=dot(o.p.xz,float2(.47,.68));
       o.pos=TransformWorldToHClip(o.p);o.uv=i.uv;
       // Cull by the shared ground anchor, never by the windblown tip.
       [branch] if(abs(_Needles-2)<.5 && _ScarDomain.w>0)
           if(GroundScar(float3(i.root.x,0,i.root.y))>.48)o.pos=float4(0,0,-2,1);
       o.c=i.tint.rgb;
       if(_Needles>.5 && _Needles<1.5)
       {
           float high=Highlands(o.p);
           float3 pole=normalize(lerp(float3(.38,.77,1),float3(-.69,.55,.47),high));
           float3 branch=TransformObjectToWorldDir(float3(i.p.x,.69,i.p.z));
           float sun=saturate(dot(pole,branch));
           float snow=smoothstep(32,60,o.p.y+6*sin(phase))*high;
           snow*=smoothstep(.21,.72,i.uv.y)*(.77+.23*cos(phase*1.81));
           o.c=lerp(o.c,float3(.532,.651,.77),snow)*(.76+.59*sun);
       }
       o.c*=CloudShadow(o.p);
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float4 tex=_Brush.Sample(sampler_LinearClamp,i.uv);
       float d=distance(_WorldSpaceCameraPos,i.p);
       float fade=abs(_Needles-2)<.5?1-smoothstep(39,51,d):1;
       float sparse=abs(_Needles-1)<.5?.043:0;
       clip(tex.a*smoothstep(.25,1.35,d)*fade-lerp(.43,.17+sparse,saturate(d/42)));
       tex.rgb/=max(.32,tex.a);
       float day=Sunlight(_WorldSpaceCameraPos);
       float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       shade=lerp(shade,shade*(.74+.26*i.uv.y),saturate(_Needles));
       float3 c=i.c*tex.rgb*(.35+.65*shade)*lerp(float3(.085,.118,.16),float3(1.14,.94,.71),day);
       c+=i.c*tex.rgb*StarWash(i.p,_WorldSpaceCameraPos,day)*(.13+.57*shade);
       c+=i.c*FireLight(i.p);
       if(abs(_Needles-2)<.5)c+=i.c*tex.rgb*(.047+.076*FenMist(i.p));
       float fog=RoadMist(_WorldSpaceCameraPos,i.p,d,day);
       return float4(lerp(c,Horizon(_WorldSpaceCameraPos),fog)*(1-_Pressure.y),1);
   }
   ENDHLSL
  }
  Pass
  {
   Name "ShadowCaster"
   Tags { "LightMode"="ShadowCaster" }
   Cull Off
   ColorMask 0
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Marches.hlsl"
   Texture2D _Brush;
   CBUFFER_START(UnityPerMaterial)
   float _Needles;
   CBUFFER_END
   struct Input {float3 p:POSITION;float2 uv:TEXCOORD0;float2 root:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   V vert(Input i)
   {
       UNITY_SETUP_INSTANCE_ID(i);
       V o;
       float3 p=BendLeaves(TransformObjectToWorld(i.p),i.uv,_Needles);
       o.pos=TransformWorldToHClip(p);o.uv=i.uv;
       [branch] if(abs(_Needles-2)<.5 && _ScarDomain.w>0)
           if(GroundScar(float3(i.root.x,0,i.root.y))>.48)o.pos=float4(0,0,-2,1);
       return o;
   }
   float4 frag(V i):SV_Target
   {
       clip(_Brush.Sample(sampler_LinearClamp,i.uv).a-.36);
       return 0;
   }
   ENDHLSL
  }
 }
}
