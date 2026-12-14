Shader "Wizarder/Likeness"
{
 Properties { _Pigment ("Pigment",2D)="white"{} _Blink ("Blink",Range(0,1))=0 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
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
   Texture2D _Pigment;
   float _Blink;
   // Joint-space dimensions come from the fitted orbital section. Reproduce
   // its projection only inside the eye, at the original measurement scale.
   float2 Orbit(float3 p)
   {
       float y=2010-p.y/.000222;
       float d=296-p.z/.000222;
       float x=-p.x/.000230214*(.994-d*.00035)+.141*d;
       return float2((abs(x)-157)/81,y-1414-(x>0?-1:1));
   }
   float3 Blink(float3 pigment,float2 eye,float t)
   {
       float x=eye.x, y=eye.y+5*x;
       float span=saturate(1-x*x);
       float crease=-25+27*x*x;
       float rim=lerp(crease,3+20*span,t);
       float fold=smoothstep(crease-18,crease+2,y);
       float coverage=1-smoothstep(rim-1,rim+2,y);
       float3 lid=float3(.503,.271,.198)*(.73+.24*span+.13*smoothstep(crease,rim+1,y));
       float shade=exp(-abs(y-rim+2)*.19);
       lid*=1-.38*shade;
       float3 wet=lerp(pigment,lid,fold*coverage);
       float lash=1-smoothstep(1,5,abs(y-rim));
       wet=lerp(wet,float3(.047,.018,.014),lash*.86);
       return lerp(pigment,wet,smoothstep(0,.11,t)*smoothstep(0,.16,span));
   }
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float3 local:TEXCOORD3;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD1)
   {
       V o;
       o.local=p;
       if(_Blink>0 && p.z>.034)
       {
           float2 orbit=Orbit(p);
           float lid=exp(-orbit.x*orbit.x-orbit.y*orbit.y*.0011);
           p.z+=.00074*_Blink*lid;
       }
       o.pos=TransformObjectToHClip(p);o.p=TransformObjectToWorld(p);
       o.n=TransformObjectToWorldNormal(n);o.uv=uv;
       return o;
   }
   float4 frag(V i):SV_Target
   {
       float3 base=_Pigment.Sample(sampler_LinearClamp,i.uv).rgb;
       if(i.uv.y<.185 && i.uv.x<.5)
       {
           float2 k=(i.uv-float2(i.uv.x>.25?.377:.127,.09375))*float2(9.31,11.57);
           base*=1-.22*smoothstep(.94,1.04,length(k));
       }
       float3 v=normalize(_WorldSpaceCameraPos-i.p),n=normalize(i.n);
       // Blend the nape into the continuous neck beneath the hairline.
       float lower=(1-smoothstep(.064,.1,i.local.y))*(1-smoothstep(-.019,.033,i.local.z));
       // Trace the two diagonal muscles from beneath the ears towards the
       // front of the collar. Keep the central hollow at the base of the nape.
       float ridge=(i.local.z+.029+.58*i.local.y)*62;
       float side=smoothstep(.026,.059,abs(i.local.x));
       float groove=1-smoothstep(.001,.017,abs(i.local.x));
       float3 neck=normalize(float3(i.local.x,.011,i.local.z+.044));
       float tendon=ridge*exp(-ridge*ridge)*side;
       neck=normalize(neck+float3(-.058*sign(i.local.x)*groove,.18*tendon,.34*tendon));
       n=normalize(lerp(n,TransformObjectToWorldNormal(neck),lower));
       // Use a single pigment field on the two overlapping loops. Their
       // UV angles do not agree where the narrower neck meets the jaw.
       float join=(1-smoothstep(.062,.079,i.local.y))*(1-smoothstep(-.018,.007,i.local.z));
       float hollow=.13*groove+.16*side*exp(-abs(ridge-.96)*2);
       float hairline=smoothstep(.019,.078,i.local.y);
       float collar=1-smoothstep(-.043,.009,i.local.y);
       float muscle=(1-hollow)*(1-.24*hairline-.36*collar);
       base=lerp(base,float3(.462,.209,.143)*muscle,join);
       float day=Sunlight(_WorldSpaceCameraPos);
       float studio=step(800,_WorldSpaceCameraPos.y);
       float3 l=normalize(lerp(float3(.38,.77,1),float3(.76,.92,.88),studio));
       float3 h=normalize(v+l);
       float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       float3 key=lerp(float3(.48,.56,.71),float3(1.19,1.02,.84),day);
       float3 fill=lerp(float3(.16,.19,.25),float3(.34,.35,.38),day);
       float nl=saturate(dot(n,l)*.64+.36);
       float edge=pow(1-saturate(dot(n,v)),3);
       float3 light=key*nl*shadow+fill*(.92+.29*n.y)+FireLight(i.p);

       float3 q=i.local;
       float2 eye=(float2(abs(q.x),q.y)-float2(.036,.1324))*float2(53,117);
       float socket=exp(-dot(eye,eye))*smoothstep(.039,.053,q.z);
       if(_Blink>0 && socket>.014)
           base=Blink(base,Orbit(q),_Blink);
       float skin=smoothstep(.065,.41,base.r);
       light=lerp(light,fill+.78*key,.55*socket);
       // Cool shadows still carry a little red from scattering under the skin.
       base*=lerp(1,float3(1.047,.982,1.01),skin);
       float3 c=base*(light+float3(.12,.054,.036)*(1-nl)*skin);
       c+=float3(.032,.026,.025)*pow(saturate(dot(n,h)),39)*shadow*skin;
       float2 cornea=eye-float2(sign(q.x)*.094,.176);
       float catchlight=exp(-dot(cornea,cornea)*248);
       c+=socket*(1-_Blink)*(.32*catchlight+.027*pow(saturate(dot(n,h)),21));
       c+=float3(.046,.058,.072)*edge*(.42+.58*day)*smoothstep(.0,.53,dot(n,l)+.28);
       float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
       return float4(c*lerp(1,ao,.4),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
