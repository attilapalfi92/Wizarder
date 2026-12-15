Shader "Wizarder/AbyssLens"
{
 SubShader
 {
  Tags { "Queue"="Transparent-87" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off
   ZWrite Off
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   TEXTURE3D(_Eddies);
   float4 _Field; // mode, strength, seconds, collapse
   struct V { float4 pos:SV_POSITION;float2 xy:TEXCOORD0;float2 center:TEXCOORD1; };
   V vert(float3 p:POSITION)
   {
       V o;o.pos=TransformObjectToHClip(p);
       float4 pivot=TransformObjectToHClip(float3(0,0,0));
       o.center=.5+.5*pivot.xy*float2(1,_ProjectionParams.x)/max(.001,pivot.w);
       o.xy=2*p.xy;
       return o;
   }
   float eddy(float3 p)
   {
       return SAMPLE_TEXTURE3D_LOD(_Eddies,sampler_LinearRepeat,p/48,0).r;
   }
   float3 refractScene(float2 uv,float2 offset)
   {
       // Fold samples falling beyond the viewport back into the frame to
       // keep the highly magnified inner image from streaking at the edge.
       float2 a=1-abs(frac((uv+offset)*.5)*2-1);
       return SampleSceneColor(a);
   }
   float3 gas(float along,float across,float time,float side)
   {
       // Kepler-like differential rotation. The approaching limb is bright
       // cream and the receding side red, with long dark lanes of cooler gas.
       float speed=1.7+1.45*saturate(1-abs(across));
       float3 p=float3(along*1.46-time*speed,across*4.9,time*.61);
       float swirl=eddy(p*float3(.56,.25,.51));
       p.y+=(swirl-.5)*2.4;
       float n=eddy(p);
       float streak=eddy(float3(p.x*2.2,p.y*3.6+n*3.8,p.z*1.8));
       float dust=eddy(p*float3(6.71,10.4,3.1)+streak);
       float h=n*.47+streak*.37+dust*.16;
       float lane=exp(-abs(across+.19*(swirl-.47))*6);
       float sheet=exp(-abs(across)*(1.98+2.8*(1-h)));
       float mass=(sheet*1.61+lane*.74)*(.28+3.5*h*h);
       float3 c=lerp(float3(1.04,.25,.061),float3(1.65,.96,.5),saturate(.52+side*.53));
       c+=float3(.6,.84,1.2)*smoothstep(.65,1.65,mass);
       return c*mass*(.86+.27*side);
   }
   float4 hole(float2 p,float2 uv,float2 delta)
   {
       float t=_Field.z;
       float a=.16+.047*sin(t*1.61);
       float2 q=mul(float2x2(cos(a),-sin(a),sin(a),cos(a)),p*5);
       float r=length(q);
       if(r>=5)return 0;
       float aa=clamp(fwidth(r),.004,.12);
       float fade=1-smoothstep(3.65,5,r);
       float side=q.x/max(.1,r);
       float outside=smoothstep(.997-aa,1.005+aa,r);
       // Thin lens equation, followed by the stronger deflection near the
       // photon orbit. The inner secondary image flips through the centre.
       float b=max(1,r);
       float deflection=(1.95/(b*b)+.61/(b*b*b))*fade;
       float2 shift=(-delta*deflection+float2(-delta.y,delta.x)*.09*deflection);
       float3 scene=refractScene(uv,shift)*(.62+.38*smoothstep(1,2.6,r));
       float edge=exp(-abs(r-1.036)*14);
       float orbit=exp(-abs(r-1.038)*min(98,1.8/aa));
       float second=exp(-abs(r-1.084)*min(158,2/aa));
       scene*=outside;
       scene+=float3(1,.72,.48)*(.48*edge+orbit*3.2+second*.43)*(.88+side*.26);
       // The far face of the disc reappears above and below the shadow.
       float x=abs(q.x);
       float factor=exp(-q.x*q.x*.38);
       float arc=abs(q.y)-(q.y>0?1.47:1.23)*factor-.058*x;
       float thick=.084+.43*factor;
       float rear=arc/thick;
       float taper=1-smoothstep(2.36,4.55,x);
       if(abs(rear)<3.5 && outside>0)
           scene+=gas(q.x,rear,t,-side)*taper*outside*(q.y>0?.67:.24);
       float front=(q.y+.126+.094*factor-.054*sin(q.x*1.37+t*.6))/(.148+.095*factor);
       if(abs(front)<4.3)
       {
           float3 lane=gas(-q.x,front,t,side);
           float flash=1+.66*exp(-abs(x-1.16)*3);
           scene=scene*(1-.68*exp(-abs(front)*2)*taper)+lane*flash*taper;
       }
       scene+=float3(.23,.078,.012)*outside*exp(-abs(q.y)*1.8-.21*x*x);
       return float4(scene,_Field.y*fade);
   }
   float4 canopy(float2 p,float2 uv,float2 delta)
   {
       float time=_Field.z;
       float2 q=p;
       q.y-=.19*(q.x*q.x-.26);
       float3 pos=float3(q*float2(4.1,1.8),time*.82);
       float n=eddy(pos),m=eddy(pos*3.64+n*2.51);
       float r=length(q);
       float life=1-smoothstep(.67,.98,r);
       if(life<=0)return 0;
       float depth=q.y+.105*(n-.5)+.026*(m-.5);
       float pull=exp(-abs(depth)*3.22-2*q.x*q.x);
       float2 shift=delta*float2(-.68,-3.48)*pull;
       shift.y+=.047*life*pull*(n-.38);
       float3 scene=refractScene(uv,shift);
       float iris=length(float2(q.x*1.52,depth*3.85));
       float rim=abs(iris-.955+.072*(m-.5));
       float bowl=1-smoothstep(.47,1,iris);
       float2 polar=q/ max(.04,r);
       float stream=eddy(float3(polar*5+iris,iris*9-time*3));
       float folds=exp(-abs(frac(iris*3.25-time*.71+(n-.5)*.33)-.5)*16);
       scene*=1-bowl*.94;
       scene+=float3(.27,.073,.68)*(.93*pull+.43*folds+exp(-rim*7))*life*stream;
       scene+=float3(.91,.84,1.17)*(exp(-rim*75)*1.5+exp(-rim*22)*.55)*(.37+m)*life;
       scene+=float3(.59,.42,1.06)*(1+_Field.w)*exp(-abs(depth)*65)*life*stream;
       return float4(scene,_Field.y*life);
   }
   float4 inversion(float2 p,float2 uv,float2 delta)
   {
       float time=_Field.z;
       float n=eddy(float3(p.x*6,p.y*2-time*2.9,time));
       float m=eddy(float3(p.x*16,p.y*6-time*7,n*3.5));
       float2 q=float2(p.x,p.y+.47*p.x*p.x+.03);
       float r=length(q*float2(1.06,1.14))+.096*(n-.5)+.037*(m-.5);
       float image=1-smoothstep(.41,.71,r);
       float fade=1-smoothstep(.7,.94,r);
       float2 shift=delta*float2(.22,-2.04)*image;
       shift.y+=(n-.47)*.16*fade;
       float3 c=refractScene(uv,shift)*lerp(1,float3(.55,1.31,1.4),image);
       float crest=abs(r-.665);
       float drape=eddy(float3(p.x*23,p.y*1.8-time*3,m*.88));
       c+=float3(.136,.99,.84)*(exp(-crest*9)*(.25+1.34*drape*drape)+image*.17*drape);
       c+=float3(.74,1.43,1.44)*exp(-crest*86)*(m+.27);
       return float4(c,_Field.y*fade);
   }
   float4 frag(V i):SV_Target
   {
       float2 uv=GetNormalizedScreenSpaceUV(i.pos);
       float2 d=uv-i.center;
       if(_Field.x<.5)return hole(i.xy,uv,d);
       if(_Field.x<1.5)return canopy(i.xy,uv,d);
       if(_Field.x<2.5)return inversion(i.xy,uv,d);
       float r=length(i.xy);
       float crest=exp(-abs(r-.69)*21);
       float3 color=refractScene(uv,-d*crest*.34);
       return float4(color+float3(.74,.65,1)*crest*1.53,crest*_Field.y);
   }
   ENDHLSL
  }
 }
}
