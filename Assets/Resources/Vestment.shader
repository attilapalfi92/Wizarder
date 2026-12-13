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
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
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
       float day=Sunlight(_WorldSpaceCameraPos);
       float studio=step(800,_WorldSpaceCameraPos.y);
       float3 l=normalize(lerp(float3(.38,.77,1),float3(.8,.73,.62),studio));
       float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
       float3 H=normalize(l+v);
       float m=i.tint.a;
       float metal=smoothstep(.44,.65,m);
       float leather=smoothstep(.24,.30,m)*(1-metal);
       float2 uv=float2(i.local.x+i.local.z*.53,i.local.y+i.local.z*.19);
       float brocade=_Weave.Sample(sampler_TrilinearRepeat,uv*2.12).r;
       float grain=_Hide.Sample(sampler_TrilinearRepeat,uv*2.66).r;
       float detail=lerp(brocade,grain,leather+metal);
       float3 dx=ddx(i.world),dy=ddy(i.world);
       float3 x=cross(dy,n),y=cross(n,dx);
       float det=dot(dx,x);
       float3 gradient=(ddx(detail)*x+ddy(detail)*y)*sign(det)/max(.00000001,abs(det));
       n=normalize(n-.0017*gradient);
       float rim=pow(1-saturate(abs(dot(n,v))),3);
       float diffuse=saturate(dot(n,l)*.9+.1);
       float3 direct=lerp(float3(.59,.67,.82),float3(1.24,1.02,.79),day);
       float3 ambient=lerp(float3(.13,.168,.226),float3(.246,.26,.29),day)*(.89+.36*n.y);
       float3 pigment=i.tint.rgb*(.66+min(.84,detail*1.98));
       float3 c=pigment*((direct*diffuse*shadow+ambient)*(1-.48*metal)+FireLight(i.world));
       float gloss=pow(saturate(dot(H,n)),lerp(14,67,metal+leather*.48));
       c+=(metal*1.21+leather*.19+.045)*gloss*direct*shadow*(.44+grain);
       c+=rim*(.035+.154*leather+.4*metal)*float3(.52,.65,.86);
       c+=metal*pigment*pow(abs(reflect(-v,n).y),4)*.82;
       return float4(c,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
