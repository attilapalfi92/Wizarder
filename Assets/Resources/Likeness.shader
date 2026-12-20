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
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Pigment;
   float4 _Pigment_TexelSize;
   float _Blink;
   float4x4 _CollarFrame,_JawFrame;
   // Small changes in pigmentation continue across the join under the
   // ears. Sample the bind position so the detail travels with the skin.
   float PigmentGrain(float3 p)
   {
       float3 f=frac(p);
       f=f*f*(3-2*f);
       float4 row=dot(floor(p),float3(1,61,173))+float4(0,1,61,62);
       float4 a=frac(row*.1031), b=frac((row+173)*.1031);
       a*=a+33.33;
       b*=b+33.33;
       float4 cell=lerp(frac(a*a*2),frac(b*b*2),f.z);
       float2 pair=lerp(cell.xz,cell.yw,f.x);
       return lerp(pair.x,pair.y,f.y)-.5;
   }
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
       float crease=-25+25*x*x;
       float rim=lerp(crease,1.5+16.5*span,t);
       float fold=smoothstep(crease-18,crease+2,y);
       float coverage=1-smoothstep(rim-1,rim+6,y);
       // The closed lid turns away from the brow before catching the
       // light at the centre. Soften the crease and the tapered ends.
       float arc=saturate((y-crease)/max(3,rim-crease));
       float3 lid=float3(.31,.14,.099)*(.72+.15*span+.17*sin(3.14159*arc));
       lid*=1-.24*exp(-abs(y-crease-3)*.26);
       lid*=1+.085*PigmentGrain(float3(eye.x*37,y*.48,t));
       float shade=exp(-abs(y-rim+2)*.19);
       lid*=1-.43*shade;
       float3 wet=lerp(pigment,lid,fold*coverage);
       float lash=1-smoothstep(.75,3.9,abs(y-rim));
       wet=lerp(wet,float3(.036,.014,.012),lash*.84);
       return lerp(pigment,wet,smoothstep(0,.11,t)*smoothstep(0,.16,span));
   }
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float3 local:TEXCOORD3;float4 joint:TEXCOORD4;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD1,float3 rest:TEXCOORD2)
   {
       V o;
       o.local=rest;
       if(_Blink>0 && rest.z>.034)
       {
           float2 orbit=Orbit(rest);
           float lid=exp(-orbit.x*orbit.x-orbit.y*orbit.y*.0011);
           p.z+=.00074*_Blink*lid;
       }
       o.pos=TransformObjectToHClip(p);o.p=TransformObjectToWorld(p);
       o.n=TransformObjectToWorldNormal(n);o.uv=uv;
       // The lining rolls in by about 13 mm at the neck. Its seam
       // slopes towards the breastbone and sits higher on the right.
       float3 chest=mul(_CollarFrame,float4(o.p,1)).xyz;
       float2 scarf=normalize(chest.xz-float2(0,.005));
       float hem=.518-.029*scarf.y+.008*scarf.x*scarf.y+.003*saturate(3*scarf.y-2);
       hem+=.005*(.58+.42*scarf.y);
       o.joint=float4(mul(_JawFrame,float4(o.p,1)).xyz,chest.y-hem);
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
       float lower=(1-smoothstep(.057,.094,i.local.y))*(1-smoothstep(-.012,.038,i.local.z));
       // Trace the two diagonal muscles from beneath the ears towards the
       // front of the collar. Keep the central hollow at the base of the nape.
       float ridge=(i.local.z+.018+.30*i.local.y)*74;
       float side=smoothstep(.026,.059,abs(i.local.x));
       float front=smoothstep(-.061,.017,i.local.z);
       float2 voice=float2(i.local.x*76,(i.local.y+.031)*81);
       float larynx=exp(-dot(voice,voice))*front;
       float groove=(1-smoothstep(.001,.017,abs(i.local.x)))*(1-smoothstep(-.081,-.04,i.local.z));
       float baseSlope=1-smoothstep(-.026,.039,i.local.y);
       float3 neck=normalize(float3(i.local.x,.031*baseSlope-.005,i.local.z+.038));
       float tendon=ridge*exp(-ridge*ridge)*side;
       float split=i.local.x/(abs(i.local.x)+.005);
       neck=normalize(neck+float3(-.18*split*groove,.27*tendon,.59*tendon)
           +float3(.27*voice.x,.33*voice.y,0)*larynx);
       n=normalize(lerp(n,TransformObjectToWorldNormal(neck),lower));
       // Use a single pigment field on the two overlapping loops. Their
       // UV angles do not agree where the narrower neck meets the jaw.
       float join=(1-smoothstep(.059,.084,i.local.y))*(1-smoothstep(-.02,.008,i.local.z));
       float hollow=.1*groove+.17*side*exp(-abs(ridge+.86)*1.7);
       float hairline=smoothstep(.031,.081,i.local.y);
       float muscle=(1-hollow)*(1-.28*hairline);
       base=lerp(base,float3(.46,.21,.144)*muscle,join);
       float day=Sunlight(_WorldSpaceCameraPos);
       float studio=step(800,_WorldSpaceCameraPos.y);
       float3 l=normalize(lerp(float3(.38,.77,1),float3(.76,.92,.88),studio));
       float3 h=normalize(v+l);
       float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
       // A shadow-map texel at portrait distance can span much of the
       // throat. Soften it into a contact shadow beneath the beard.
       float throat=step(.5,i.uv.x)*(1-step(.184,i.uv.y));
       float detail=max(join,throat);
       float footprint=length(fwidth(i.local));
       // Soften the regular point pattern on the clipped sides of
       // the scalp. Do not cross the atlas seam into the ear or neck.
       float clipper=side*smoothstep(.062,.096,i.local.y)*(1-smoothstep(.008,.044,i.local.z));
       clipper*=smoothstep(.191,.215,i.uv.y)*(1-smoothstep(.0012,.0028,footprint));
       if(clipper>.001)
       {
           float2 r=_Pigment_TexelSize.xy*1.23;
           float3 scalpMean=_Pigment.SampleLevel(sampler_LinearClamp,i.uv+float2(r.x,r.y),0).rgb;
           scalpMean+=_Pigment.SampleLevel(sampler_LinearClamp,i.uv+float2(-r.x,r.y),0).rgb;
           scalpMean+=_Pigment.SampleLevel(sampler_LinearClamp,i.uv+float2(r.x,-r.y),0).rgb;
           scalpMean+=_Pigment.SampleLevel(sampler_LinearClamp,i.uv-r,0).rgb;
           float hairGrain=PigmentGrain(i.local*float3(1324,588,1067));
           base=lerp(base,scalpMean*.25*(1+.28*hairGrain),clipper*.72);
       }
       // The underside of the beard faces away from the key. Recover
       // chestnut reflected light on that return, under the short fibres.
       // The photograph's projection converges on the underside. Fade
       // out that chart before its pole and grow the stubble in jaw space.
       float beard=(1-throat)*smoothstep(-.008-.019*side,.016-.014*side,i.local.z);
       beard*=1-smoothstep(.084,.096,i.local.z);
       beard*=1-smoothstep(.006,.029,i.local.y-.016*side);
       float beardDepth=smoothstep(.004,.081,i.local.z);
       base=lerp(base,float3(.103,.054,.032)*(.81+.43*beardDepth),beard);
       float whisker=0;
       if(detail+beard>.001 && footprint<.003)
       {
           float grain=PigmentGrain(i.local*124);
           float pores=PigmentGrain(i.local*897)*(1-smoothstep(.00041,.00154,footprint));
           // Fine grain follows the slant from ear to sternum. At the
           // chin it follows the direction the whiskers are combed.
           float3 comb=i.local+float3(-.21*split,0,.34)*i.local.y;
           whisker=PigmentGrain(comb*float3(1160,174,987))*(1-smoothstep(.00053,.0016,footprint));
           float3 color=grain*float3(.169,.128,.106)+pores*.268+whisker*.119;
           // Cooler stubble just beneath the swept hair, fading down
           // towards the collar. Keep the front of the throat warm.
           float fade=smoothstep(.017,.063,i.local.y+.006*grain)*(1-smoothstep(-.038,.018,i.local.z));
           color-=fade*(.062+.131*smoothstep(.14,.41,pores))*float3(1,.72,.49);
           base*=1+color*detail*(1-smoothstep(.0012,.003,footprint));
           float3 fibre=i.local+float3(.31*split,.45,0)*i.local.z;
           float bristle=PigmentGrain(fibre*float3(1097,583,139));
           base*=1+beard*(.42*grain+.23*pores+.81*bristle*(1-smoothstep(.00064,.0019,footprint)));
       }
       float chin=smoothstep(-.024,.019,i.local.z)*(1-smoothstep(.021,.066,abs(i.local.x)));
       float collar=1-smoothstep(.001,.024,i.joint.w);
       float tuck=1-smoothstep(-.002,.007,i.joint.w);
       // Approximate the low return of the fitted skull in its moving
       // frame. The shadow widens as the head tilts away from the neck.
       float jawX=i.joint.x*i.joint.x;
       float jawZ=clamp(i.joint.z,-.039,.032);
       float bone=-.0126+jawZ*(-.421+6.77*jawZ)+jawX*(3.92+446*jawX+46.5*jawZ);
       float below=bone-i.joint.y;
       float under=smoothstep(-.033,.014,i.joint.z)*(1-smoothstep(.046,.068,abs(i.joint.x)));
       float contact=under*(1-smoothstep(-.003,.018,below));
       float jaw=under*(1-smoothstep(.004,.044,below));
       // The lifted chin still shades the top of the throat even when
       // the jaw is no longer in contact with the skin underneath.
       jaw=max(jaw,.73*chin*smoothstep(-.045,.001,i.local.y));
       float stubble=contact*smoothstep(.04,.35,whisker);
       float roll=side*exp(-abs(ridge-.57)*2.1);
       float fold=side*exp(-abs(ridge-1.42)*2.6);
       float hollowAtBase=exp(-abs(voice.y+1.09)*2.5-abs(voice.x)*1.35)*front;
       float tone=.174*roll-.135*fold+.137*larynx-.164*hollowAtBase;
       float blocked=.21*collar+.36*tuck+.16*jaw+.22*contact+.16*stubble;
       base*=1+detail*(tone-min(.83,blocked));
       // At full neck flexion the lower curve of the skull becomes
       // visible beneath the hair. Give both overlapping loops the same
       // soft contact term so the edge cannot cut across the nape.
       float soft=max(.075,1-.45*jaw-.29*contact-.08*chin-.29*collar-.32*tuck);
       shadow=lerp(shadow,soft,detail*studio);
       float3 key=lerp(float3(.48,.56,.71),float3(1.19,1.02,.84),day);
       float3 fill=lerp(float3(.16,.19,.25),float3(.34,.35,.38),day);
       float nl=saturate(dot(n,l)*.64+.36);
       float edge=pow(1-saturate(dot(n,v)),3);
       float3 light=key*nl*shadow+fill*(.92+.29*n.y)+FireLight(i.p);

       float3 q=i.local;
       float2 eye=(float2(abs(q.x),q.y)-float2(.036,.1324))*float2(53,117);
       float socket=exp(-dot(eye,eye))*smoothstep(.039,.053,q.z);
       float facing=smoothstep(.013,.061,q.z)*smoothstep(.043,.092,q.y);
       if(facing>0 && footprint<.002)
       {
           // Keep the photograph's contrast at the eye and lip margins.
           // Only resolve extra fine texture while the head fills the view.
           float detailWeight=facing*(1-smoothstep(.00056,.00185,footprint));
           float3 diff=base-_Pigment.SampleLevel(sampler_LinearClamp,i.uv,2).rgb;
           base=max(0,base+diff*(.17+.41*socket)*detailWeight);
           float pores=PigmentGrain(q*923)*(1-smoothstep(.00041,.00137,footprint));
           float flesh=PigmentGrain(q*141);
           base*=1+(pores*.116+flesh*float3(.083,.067,.054))*detailWeight*(1-socket);
       }
       if(_Blink>0 && socket>.014)
           base=Blink(base,Orbit(q),_Blink);
       float skin=smoothstep(.065,.41,base.r);
       light=lerp(light,fill+.78*key,.55*socket*(1-.95*_Blink));
       // Cool shadows still carry a little red from scattering under the skin.
       base*=lerp(1,float3(1.047,.982,1.01),skin);
       float3 c=base*(light+float3(.12,.054,.036)*(1-nl)*skin);
       c+=float3(.032,.026,.025)*pow(saturate(dot(n,h)),39)*shadow*skin;
       // A glint on a curved cornea moves with the viewer instead of
       // staying printed over the iris. Clip the reflection at each lid.
       float2 orbit=Orbit(q);
       float opening=saturate(1-orbit.x*orbit.x);
       float lidOffset=orbit.y+5*orbit.x;
       float wet=smoothstep(-4,2,lidOffset+22*opening)*(1-smoothstep(-1,4,lidOffset-13*opening));
       float3 gaze=mul((float3x3)_JawFrame,h);
       float2 cornea=eye-float2(sign(q.x)*(.024+.22*gaze.x),.045+.31*gaze.y);
       cornea.x*=1.49;
       float catchlight=exp(-dot(cornea,cornea)*131);
       float meniscus=exp(-abs(lidOffset-12*opening)*.52)*opening;
       c+=socket*wet*(1-_Blink)*(.36*catchlight+.035*meniscus+.035*pow(saturate(dot(n,h)),21));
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
