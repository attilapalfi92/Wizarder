Shader "Wizarder/Portrait"
{
 Properties {
  _Portrait ("Albedo",2D)="white"{}
  _Part ("Surface",Float)=0
 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout"}
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Portrait;
   float _Part;
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float3 local:TEXCOORD3;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD1)
   {
       V o;
       o.pos=TransformObjectToHClip(p);o.p=TransformObjectToWorld(p);
       o.n=TransformObjectToWorldNormal(n);o.uv=uv;o.local=p;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float4 albedo=_Portrait.Sample(sampler_LinearClamp,i.uv);
       if(_Part>1.5)clip(albedo.a-.26);
       float3 v=normalize(_WorldSpaceCameraPos-i.p),n=normalize(i.n);
       float day=Sunlight(_WorldSpaceCameraPos);
       float studio=step(800,_WorldSpaceCameraPos.y);
       float3 l=normalize(lerp(float3(.38,.77,1),float3(.76,.92,.77),studio));
       float3 h=normalize(v+l);
       float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float3 key=lerp(float3(.48,.56,.71),float3(1.23,1.04,.84),day);
       float3 fill=lerp(float3(.14,.18,.22),float3(.245,.24,.24),day);
       float nl=saturate(dot(n,l)*.8+.2);
       float edge=pow(1-saturate(dot(n,v)),3);
       float3 light=key*nl*shadow+fill*(.69+.38*n.y)+FireLight(i.p);
       float3 p=i.local;
       float3 c;
       if(_Part<.5)
       {
           float2 xy=float2(abs(p.x),p.y);
           float sockets=exp(-dot(pow(abs((xy-float2(.031,.129))*float2(49,79)),2),float2(1,1)));
           float beard=(1-smoothstep(.038,.094,p.y)) * smoothstep(-.003,.041,p.z);
           float pepper=frac(sin(dot(floor(p.xy*1120+p.z*401),float2(43.39,35.177)))*17366.439);
           float stubble=beard*(1-smoothstep(.00036,.00148,length(fwidth(p))))*smoothstep(.22,.86,pepper);
           float3 skin=albedo.rgb*float3(.95,.83,.76)*(1-.26*sockets);
           skin*=(1-beard*float3(.39,.31,.22))*(1-.34*stubble)*(.93+.13*pepper);
           // Creases trace the brow, temple and lower eyelid.
           float brow=xy.y-.157-.003*cos(xy.x*86);
           float crease=abs(sin(531*brow+.22*sin(233*p.x)));
           float forehead=smoothstep(.147,.163,xy.y)*(1-smoothstep(.172,.193,xy.y));
           float lid=xy.y-.119-3.8*(xy.x-.031)*(xy.x-.031);
           float fold=exp(-abs(lid)*850)*(1-smoothstep(.012,.026,abs(xy.x-.031)));
           skin*=1-(.22*(1-smoothstep(.02,.53,crease))*forehead+.24*fold)*smoothstep(.02,.061,p.z);
           c=skin*(light+float3(.125,.049,.033)*(1-nl));
           c+=.097*pow(saturate(dot(n,h)),34)*shadow;
           c+=float3(.38,.173,.098)*edge*(.43+.57*day);
       }
       else if(_Part<1.5)
       {
           // Map the iris onto the convex corneal shell in head space.
           float2 pupil=float2(abs(p.x)-.0314,p.y-.1323);
           float3 iris=_Portrait.Sample(sampler_LinearClamp,float2(.705,.701)+pupil*18).rgb;
           float eyelid=.29+.28*(1-smoothstep(-.003,.004,pupil.y));
           c=iris*light*eyelid+.006;
           float d=length(pupil);
           float ring=smoothstep(.0018,.003,d)*(1-smoothstep(.0044,.0058,d));
           float fibers=.78+.22*sin(37*atan2(pupil.y,pupil.x)+d*691);
           c=lerp(c,float3(.071,.281,.299)*fibers*(.84+light),ring*.86);
           c+=pow(saturate(dot(h,n)),230)*1.35;
           c+=.74*exp(-length(pupil-float2(.0014,.0016))*1620);
       }
       else
       {
           c=lerp(float3(.067,.046,.039),.009,albedo.a*albedo.a)*light;
       }
       float contact=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       return float4(c*lerp(1,contact,.46),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
