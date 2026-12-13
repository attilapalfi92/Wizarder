Shader "Wizarder/Vestment"
{
 Properties { _Weave ("Weave",2D)="white"{} _Hide ("Leather",2D)="white"{} }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Marches.hlsl"
   Texture2D _Weave,_Hide;
   struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float4 tint:COLOR;float3 local:TEXCOORD2;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
   {
       V o;
       o.pos=TransformObjectToHClip(p);o.world=TransformObjectToWorld(p);
       o.n=TransformObjectToWorldNormal(n);o.tint=c;o.local=p;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.world);
       float rim=pow(1-saturate(abs(dot(n,v))),3);
       float3 l=normalize(float3(-.54,.78,-.44));
       float3 r=reflect(-v,n);
       float metal=i.tint.a;
       float silk=.92+.08*sin(i.local.y*710)*cos(i.local.x*410);
       float2 uv=float2(i.local.x+i.local.z*.37,i.local.y);
       float brocade=_Weave.Sample(sampler_TrilinearRepeat,uv*1.9).r;
       float grain=_Hide.Sample(sampler_TrilinearRepeat,uv*1.6).r;
       if(metal>.033 && metal<.15) silk*=.68+min(.85,brocade*2+grain*.68);
       float3 c=i.tint.rgb*silk*(.43+.84*saturate(dot(n,l))+.31*Sunlight(_WorldSpaceCameraPos));
       c+=metal*(.1+i.tint.rgb)*(.43*pow(abs(r.y),5)+2.6*pow(saturate(dot(r,l)),24));
       c+=float3(.27,.33,.46)*rim*(.22+metal);
       c+=i.tint.rgb*FireLight(i.world)*.48;
       float thread=sin(i.local.x*452+i.local.y*54)*sin(i.local.z*374-i.local.y*107);
       if(abs(metal-.025)<.0005)
       {
           // A warmer, softer key for skin. The robe's weave stops at the collar.
           float3 key=normalize(float3(-.46,.84,.62));
           float lit=.43+.77*saturate(dot(n,key))+.29*Sunlight(_WorldSpaceCameraPos);
           c=i.tint.rgb*(lit+.055*grain+FireLight(i.world)*.5);
           c+=float3(.21,.13,.087)*pow(saturate(dot(r,key)),38)*.45;
       }
       else
           c*=.78+.19*Sunlight(_WorldSpaceCameraPos)+.083*thread;
       return float4(c,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
