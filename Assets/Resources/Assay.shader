Shader "Wizarder/Assay"
{
 Properties
 {
  [HideInInspector] _Stations ("Station centres",2D)="black"{}
  [HideInInspector] _Numerals ("Engraved numbers",2D)="black"{}
  [HideInInspector] _Marked ("Selected number",Float)=0
  [HideInInspector] _Grid ("Grid origin",Vector)=(0,0,1,0)
  [HideInInspector] _WearMark ("Impact",Vector)=(0,0,0,0)
  [HideInInspector] _WearSecond ("Second impact",Vector)=(0,0,0,0)
  [HideInInspector] _WearThird ("Third impact",Vector)=(0,0,0,0)
  [HideInInspector] _WearFourth ("Fourth impact",Vector)=(0,0,0,0)
  [HideInInspector] _WearBurn ("Burn",Float)=0
 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Tags {"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Marches.hlsl"
   Texture2D _Rock_diff,_Rock_nor_gl,_Wall_diff;
   Texture2D _Stations,_Numerals;
   SamplerState sampler_Numerals;
   float4 _Pressure,_Slice,_SlashColor;
   CBUFFER_START(UnityPerMaterial)
     float4 _WearMark,_WearSecond,_WearThird,_WearFourth,_Grid;
     float _WearBurn,_Marked;
   CBUFFER_END
   struct V
   {
     float4 pos:SV_POSITION;
     float3 world:TEXCOORD0;
     float3 n:TEXCOORD1;
     float3 q:TEXCOORD2;
     float2 at:TEXCOORD3;
     float kind:TEXCOORD4;
     float4 paint:COLOR;
   };
   V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR,float2 tag:TEXCOORD0,float2 at:TEXCOORD1)
   {
     V o;
     o.pos=TransformObjectToHClip(p);
     o.world=TransformObjectToWorld(p);
     o.n=TransformObjectToWorldNormal(n);
     o.kind=tag.x;
     o.paint=c;
     o.q=p;
     o.at=at;
     return o;
   }
   float bandLine(float d,float width,float blur)
   {
     return 1-smoothstep(width-blur,width+blur,abs(d));
   }
   float randomSlab(float2 p)
   {
     float3 r=frac(p.xyx*float3(.0973,.1151,.1323));
     r+=dot(r,r.yzx+39.357);
     return frac((r.x+r.y)*r.z);
   }
   float star(float2 d,float points,float lengthScale,float slender,float aa)
   {
     float interval=6.2831853/points;
     float a=atan2(d.y,d.x+.00001);
     a=frac(a/interval+.5)*interval-interval*.5;
     float r=length(d);
     float edge=r*(cos(a)+slender*abs(sin(a)))-lengthScale;
     return 1-smoothstep(-aa,aa,edge);
   }
   static const float3 Ink=float3(.041,.069,.087);
   static const float3 Gold=float3(.741,.437,.154);
   static const float3 Brass=float3(.493,.258,.077);
   static const float3 Cyan=float3(.127,.51,.522);

   // The compass is part of the stone. Its brass arms point directly
   // along the two aisles and only the north arrow is enamelled.
   void Compass(float2 p,float aa,inout float3 colour,inout float metal)
   {
     float r=length(p);
     float a=atan2(p.x,p.y+.00001);
     colour=lerp(colour,Ink,1-smoothstep(3.71,3.764,r));
     float outer=bandLine(r-3.671,.084,aa)+bandLine(r-3.474,.022,aa);
     float ticks=bandLine(sin(48*a),.127,min(.91,12*aa))*bandLine(r-3.292,.104,aa);
     float circles=bandLine(r-3.118,.037,aa)+bandLine(r-2.923,.024,aa);
     circles+=bandLine(r-1.68,.044,aa)+bandLine(r-1.574,.017,aa);
     float spokes=bandLine(sin(8*a),.034,min(.9,aa*4))*bandLine(r-2.38,.588,aa);
     float petal=star(p,8,2.895,5.427,aa);
     float shape=star(p,4,3.386,4.18,aa);
     float inner=star(p,4,3.061,5.19,aa);
     float face=petal*(1-shape)*(.68+.32*step(0,sin(8*a)));
     float wire=saturate(outer+ticks+circles+spokes);
     colour=lerp(colour,Brass,wire);
     colour=lerp(colour,Gold,face);
     float3 needle=lerp(Brass,Gold,step(0,sin(4*a)));
     if(p.y>abs(p.x))needle=lerp(Cyan*.41,Cyan,step(0,p.x));
     colour=lerp(colour,Gold,shape);
     colour=lerp(colour,needle,inner);
     colour=lerp(colour,Ink,1-smoothstep(.392,.419,r));
     colour=lerp(colour,Gold,bandLine(r-.322,.052,aa)+star(p,8,.227,1.962,aa));
     metal=saturate(wire+face+shape);
   }

   float Cipher(float2 d,float id)
   {
     // Draw the same leading zero as the directory for 01–09.
     float count=id<100?2:3;
     float2 q=d*float2(2.86,1.416)+float2(count*.5,.5);
     float pos=floor(q.x);
     float place=count-pos;
     float val=place>2.5?floor(id*.01):place>1.5?floor(id*.1):id;
     float digit=val-10*floor(val*.1+.0001);
     float2 coord=float2(.1*(digit+frac(q.x)),q.y);
     float2 deriv=q*float2(.1,1);
     float stroke=_Numerals.SampleGrad(sampler_Numerals,coord,ddx(deriv),ddy(deriv)).r;
     return q.x>=0 && q.x<count && q.y>=0 && q.y<1?stroke:0;
   }

   void Station(float2 d,float size,float elite,float aa,inout float3 tint,inout float metal)
   {
     float r=length(d);
     float2 q=abs(d);
     float majorAxis=max(q.x,q.y),minorAxis=min(q.x,q.y);
     float dial=1-smoothstep(size-.057,size+.033,r);
     float frame=bandLine(r-size,.048,aa);
     float etch=bandLine(r-size+.201,.019,aa);
     float tip=bandLine(abs(majorAxis-size)+minorAxis-.18,.047,aa);
     float radial=bandLine(majorAxis-size,.101,aa)*bandLine(minorAxis,.092,aa);
     float arc=saturate(frame+.71*etch)*(1-smoothstep(.246,.533,minorAxis));
     float3 bronze=elite< -1.5?Gold:Brass;
     tint=lerp(tint,tint*float3(.604,.697,.743),dial);
     tint=lerp(tint,Ink,frame*.7);
     tint=lerp(tint,bronze,saturate(arc+tip+radial));
     metal=max(metal,saturate(arc+tip));
   }

   // A plaque is engraved directly into the surface. Its colour, ID and
   // the surrounding corner cuts travel together through a spell cut.
   void Plaque(float2 d,float id,float aa,inout float3 tint,inout float metal,inout float3 glow)
   {
     float2 b=abs(d);
     float corner=max(max(b.x-.722,b.y-.476),b.x+b.y-1.068);
     float chosen=1-step(.48,abs(_Marked-id));
     float fill=1-smoothstep(-aa,aa,corner);
     float trim=bandLine(corner+.038,.023,aa);
     float digit=Cipher(d,id);
     float tips=1-smoothstep(.093-aa,.093+aa,abs(b.x-.833)+b.y);
     float notch=bandLine(b.y-.598,.019,aa)*bandLine(b.x-.566,.174,aa);
     float3 bronze=lerp(Gold,float3(.46,.991,1),chosen);
     tint=lerp(tint,lerp(Ink*.613,float3(.036,.179,.199),chosen),fill);
     float edge=saturate(trim+tips+notch);
     tint=lerp(tint,bronze,edge);
     tint=lerp(tint,float3(1,.861,.584),digit);
     glow+=bronze*(digit*(.461+chosen*.71)+edge*(.116+chosen*.49));
     metal=max(metal,max(digit,edge));
   }

   float3 Pavement(float2 p,float3 mineral,float vein,inout float metal,inout float3 light)
   {
     float2 pixel=fwidth(p);
     float aa=clamp(max(pixel.x,pixel.y)*.42,.003,.124);
     float2 joint=p/1.661;
     float2 f=frac(joint);
     float grout=min(min(f.x,1-f.x),min(f.y,1-f.y));
     float block=randomSlab(floor(joint));
     float3 granite=float3(.268,.289,.306)*(.838+.27*block);
     float3 ivory=float3(.507,.466,.375);
     float3 aisle=lerp(float3(.102,.103,.104),float3(.058,.116,.152),smoothstep(-3,4,p.y));
     float2 d=abs(p);
     float path=min(d.x,d.y);
     float3 c=lerp(granite,aisle,1-smoothstep(2.39,2.41,path));
     c=lerp(c,ivory,bandLine(path-2.818,.254,aa));
     c=lerp(c,Ink,bandLine(path-3.213,.137,aa));
     float3 accent=p.y<0?Gold:Cyan;
     float stripes=bandLine(path-2.41,.044,aa)+bandLine(path-2.53,.021,aa);
     stripes+=bandLine(path-3.192,.025,aa)+bandLine(path-3.337,.027,aa);
     c=lerp(c,Gold,saturate(stripes));metal=saturate(stripes);
     if(path<2.33)
     {
         float tick=abs(frac(max(d.x,d.y)/6+.5)-.5)*6;
         float shape=abs(path-2.133)+tick*.42;
         float notch=bandLine(shape-.169,.031,aa);
         c=lerp(c,accent,notch);
         metal=max(metal,notch);
     }
     if(max(d.x,d.y)<3.88)Compass(p,aa,c,metal);
     float4 item=_Stations.Load(int3(int2(floor((p-_Grid.xy)*_Grid.z)),0));
     if(item.a<0)Station(p-item.xy,item.z,item.a,aa,c,metal);
     if(item.a>0)Plaque((p-item.xy)/item.z,item.a,aa,c,metal,light);
     float stone=saturate(mineral.r*1.501+.11+vein*.36);
     c*=lerp(.653+stone*.738,.824+stone*.338,metal);
     c*=1-(1-metal)*.373*(1-smoothstep(.001,.008+aa*.35,grout))*(1-smoothstep(.03,.096,aa));
     return c;
   }

   float4 frag(V i):SV_Target
   {
     float3 eye=_WorldSpaceCameraPos,p=i.world;
     float range=distance(p,eye);
     float day=Sunlight(eye);
     float3 view=normalize(eye-p);
     float3 n=normalize(i.n);
     bool paving=abs(i.kind+4)<.01;
     float3 tangent=normalize(cross(abs(n.y)>.72?float3(0,0,1):float3(0,1,0),n));
     float3 binormal=cross(n,tangent);
     float2 uv=paving?i.at*.326:float2(dot(p,tangent),dot(p,binormal))*.371;
     float3 rock=_Rock_diff.Sample(sampler_TrilinearRepeat,uv).rgb;
     float2 relief=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,uv).rg*2-1;
     float vein=_Wall_diff.Sample(sampler_TrilinearRepeat,uv*.462).g;
     float3 light=0;
     float metal=0;
     float3 c=i.paint.rgb;
     float live=1-smoothstep(.015,.18,length((p.xz-float2(0,_Grid.w))-i.at)+abs(p.y-i.q.y));
     if(paving)c=Pavement(i.at,rock,vein,metal,light);
     else if(i.kind>=0)
     {
         c=lerp(c,float3(.31,.283,.254),.52)*(.58+1.073*rock);
     }
     else if(i.paint.a<.298)
     {
         // The white core occupies only a few facets. Keep amber in the
         // southern crystal and sea-green in the northern one even on LDR.
         float facet=saturate(.393+.364*n.y+.298*n.x+.216*n.z);
         float sparkle=pow(saturate(dot(n,normalize(view+float3(.61,.73,.31)))),23);
         float bands=.961+.039*sin(12.31*i.q.y+1.618*i.q.z);
         light=i.paint.rgb*bands*(.076+.157*facet+.098*(1-day))+.606*sparkle;
         c=float3(.064,.038,.016);
     }
     else if(i.paint.a<.618)
     {
         float fold=.917+.103*sin(24*i.q.x+1.08*i.q.y)+.077*sin(9.61*i.q.x-.93*i.q.y);
         c*=fold*(.79+.711*vein);
     }
     else if(i.paint.a<.843)
     {
         metal=1;
         float stain=smoothstep(.246,.334,vein+.26*rock.r);
         c=lerp(c*(.643+1.247*rock.r),float3(.072,.184,.159),stain*.51);
     }
     else c*=.726+1.06*rock+.377*vein;
     n=normalize(n+(tangent*relief.x+binormal*relief.y)*(paving?.146:.406)*(1-.81*metal));
     float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
     float3 key=normalize(float3(.38,.77,1));
     float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
     float diffuse=saturate(dot(n,key));
     float3 sky=lerp(float3(.151,.198,.276),float3(.384,.462,.548),day);
     float3 sun=lerp(float3(.231,.288,.428),float3(1.26,1.101,.933),day);
     float3 illumination=sky*(.819+.24*n.y)*ao+sun*diffuse*shade+FireLight(p);
     float spec=pow(saturate(dot(reflect(-view,n),key)),36)*shade;
     float rim=pow(1-saturate(dot(n,view)),3.5);
     c=SpellScoring(c,p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
     float3 glossy=metal*c*(.081+.237*rim+.746*spec)*(.36+.64*day);
     c=c*illumination+light*live+glossy;
     // Exposed cuts use the same timestamps as the surrounding field.
     // A travelling blade washes the floor even during a night assay.
     if(i.kind>=0)c+=_SlashColor.rgb*exp(-2.5*max(0,_Time.y-i.kind))*(.3+rock.r);
     float mist=RoadMist(eye,p,range,day);
     c=lerp(c,Horizon(eye),mist)*(1-_Pressure.y);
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
