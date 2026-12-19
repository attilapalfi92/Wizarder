Shader "Wizarder/Portrait"
{
 Properties {
  _Portrait ("Albedo",2D)="white"{}
  _Part ("Surface",Float)=0
  _Blink ("Blink",Range(0,1))=0
 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout"}
  Pass
  {
   Cull Off
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Portrait;
   float _Part,_Blink;
   float4x4 _CollarFrame;
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float3 local:TEXCOORD3;float2 growth:TEXCOORD4;float collar:TEXCOORD5;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD1,float2 growth:TEXCOORD2)
   {
       V o;
       if(_Part>1.5)p.y+=lerp(.0021,-.0014,smoothstep(.011,.052,abs(p.x)));
       // Unlike the fitted portrait, the bundled head has a separate
       // corneal shell and true lid margins. Roll the upper lid over it
       // and lift the lower lid slightly, keeping both corners anchored.
       if(_Blink>0 && _Part<1.5)
       {
           float x=(abs(p.x)-.0314)/.016;
           float y=p.y-.130-.001*x;
           float corner=1-smoothstep(.63,1.09,abs(x));
           if(_Part<.5)
           {
               float eyelid=corner*(1-smoothstep(.0044,.011,abs(y)))*smoothstep(.058,.073,p.z);
               float lash=.128+.001*x+.002*x*x;
               float margin=lash+sign(y)*(.48*max(0,abs(y)-.004)-.00012);
               p.y=lerp(p.y,margin,_Blink*eyelid);
               p.z+=_Blink*eyelid*.0021;
           }
           else p.z-=.0038*_Blink*_Blink;
       }
       o.pos=TransformObjectToHClip(p);o.p=TransformObjectToWorld(p);
       o.n=TransformObjectToWorldNormal(n);o.uv=uv;o.local=p;o.growth=growth;
       float3 chest=mul(_CollarFrame,float4(o.p,1)).xyz;
       float2 scarf=normalize(chest.xz-float2(0,.005));
       o.collar=chest.y-(.518-.029*scarf.y+.008*scarf.x*scarf.y+.003*saturate(3*scarf.y-2));
       o.collar-=.005*(.58+.42*scarf.y);
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float4 albedo=_Portrait.Sample(sampler_LinearClamp,i.uv);
       if(_Part>1.5)clip(albedo.a-.07);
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
           float beard=i.growth.y;
           float crop=i.growth.x;
           float pepper=frac(sin(dot(floor(p.xy*1120+p.z*401),float2(43.39,35.177)))*17366.439);
           float stubble=beard*(1-smoothstep(.00036,.00148,length(fwidth(p))))*smoothstep(.22,.86,pepper);
           float3 skin=albedo.rgb*float3(.91,.86,.85)*(1-.19*sockets);
           float neck=(1-smoothstep(.029,.067,p.y))*(1-smoothstep(.009,.038,p.z));
           float tendon=(p.z+.018+.30*p.y)*74;
           skin*=1-neck*(.29*(1-smoothstep(-.029,.04,p.y))+.14*exp(-abs(tendon+.83)*1.7));
           float shade=(1-smoothstep(.001,.021,i.collar))*.26+(1-smoothstep(-.003,.006,i.collar))*.33;
           float throat=exp(-abs(tendon-.58)*2.1)*smoothstep(.029,.055,abs(p.x));
           skin*=1+neck*.115*throat-(1-smoothstep(.021,.045,p.z))*shade;
           skin=lerp(skin,float3(.062,.032,.022)*(.55+.64*pepper),smoothstep(.0,.95,beard)*.89);
           skin*=(1-.41*stubble)*(.95+.1*pepper);
           float comb=sin(637*p.z+331*p.x+sin(194*p.z+84*p.x));
           float3 raven=float3(.019,.013,.012)*(.86+.19*comb+.21*pepper);
           skin=lerp(skin,raven,smoothstep(.04,.82,crop));
           // Creases trace the brow, temple and lower eyelid.
           float brow=xy.y-.157-.003*cos(xy.x*86);
           float crease=abs(sin(531*brow+.22*sin(233*p.x)));
           float forehead=smoothstep(.147,.163,xy.y)*(1-smoothstep(.172,.193,xy.y));
           float lid=xy.y-.119-3.8*(xy.x-.031)*(xy.x-.031);
           float fold=exp(-abs(lid)*850)*(1-smoothstep(.012,.026,abs(xy.x-.031)));
           skin*=1-(.085*(1-smoothstep(.02,.53,crease))*forehead+.24*fold)*smoothstep(.02,.061,p.z);
           float dx=(xy.x-.0314)/.016;
           float lash=exp(-abs(xy.y-.128-.001*dx-.002*dx*dx)*1880);
           skin*=1-.82*lash*(1-smoothstep(.68,1.05,abs(dx)))*_Blink*smoothstep(.06,.074,p.z);
           c=skin*(light+float3(.136,.066,.047)*(1-nl));
           float skinGloss=1-.79*max(crop,beard);
           c+=.054*pow(saturate(dot(n,h)),34)*shadow*skinGloss;
           c+=float3(.081,.075,.086)*edge*(.38+.62*day)*skinGloss;
       }
       else if(_Part<1.5)
       {
           // Map the iris onto the convex corneal shell in head space.
           float2 pupil=float2(abs(p.x)-.0314,p.y-.1323);
           float3 iris=_Portrait.Sample(sampler_LinearClamp,float2(.705,.701)+pupil*18).rgb;
           float eyelid=.48+.38*(1-smoothstep(-.003,.004,pupil.y));
           c=iris*light*eyelid+.006;
           float d=length(pupil);
           float ring=smoothstep(.0018,.003,d)*(1-smoothstep(.0044,.0058,d));
           float fibers=.78+.22*sin(37*atan2(pupil.y,pupil.x)+d*691);
           c=lerp(c,float3(.073,.048,.029)*fibers*(.74+light),ring*.85);
           c+=pow(saturate(dot(h,n)),230)*.88;
           c+=.84*exp(-length(pupil-float2(.0014,.0016))*1540);
       }
       else
       {
           c=(.93*albedo.rgb+float3(.016,.009,.006))*(light+.24);
       }
       float contact=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       return float4(c*lerp(1,contact,.46),_Part>1.5?.98*sqrt(albedo.a):1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
