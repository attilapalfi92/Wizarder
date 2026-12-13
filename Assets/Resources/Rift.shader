Shader "Wizarder/Rift"
{
 SubShader
 {
  Tags { "Queue"="Transparent-100" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   struct V { float4 pos:SV_POSITION; float2 xy:TEXCOORD0; };
   float4 _Phase; // charge, time, amplitude, release
   V vert(float3 p:POSITION)
   {
       V o;
       o.pos=TransformObjectToHClip(p);
       o.xy=p.xy*2;
       // The held seam covers the view, even if the player faces a nearby wall.
       // After release the same quad uses its normal world depth.
       if(_Phase.w<.5) o.pos=float4(o.xy,UNITY_NEAR_CLIP_VALUE,1);
       return o;
   }
   float hash(float2 p)
   {
       float3 q=frac(p.xyx*float3(.1031,.103,.0973));
       q+=dot(q,q.yzx+33.33);
       return frac((q.x+q.y)*q.z);
   }
   float noise(float2 p)
   {
       float2 f=frac(p), i=floor(p);
       f=f*f*(3-2*f);
       return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                   lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
   }
   float plume(float2 p)
   {
       float2x2 r=float2x2(1.75,1.12,-1.12,1.75);
       float n=.55*noise(p);
       p=mul(r,p);
       n+=.28*noise(p);
       return n+.17*noise(mul(r,p));
   }
   float4 frag(V i):SV_Target
   {
       float2 p=i.xy;
       float t=_Phase.y, force=_Phase.z, fired=_Phase.w;
       float2 uv=GetNormalizedScreenSpaceUV(i.pos);
       float2 lens=0;
       if(fired<.5)
       {
           // Measure distance to the curved segment in units of viewport height.
           float aspect=_ScaledScreenParams.x/_ScaledScreenParams.y;
           float2 q=(uv-.5)*float2(aspect,1);
           float size=.32+.68*_Phase.x;
           float along=clamp(q.x/(.43*size),-1,1);
           float2 delta=q-float2(.43*size*along,-.009*size*along*along);
           float radius=length(delta);
           float falloff=rcp(1+4.6*radius+5*radius*radius);
           float breath=1+.09*sin(t*3.1-radius*13)+.045*sin(t*5+q.x*9);
           float2 pull=delta*rsqrt(dot(delta,delta)+.0007);
           pull.x+=.62*q.x+.045*sin(9*q.y+t*2.4);
           lens=-pull*float2(1/aspect,1)*.075*falloff*breath*smoothstep(0,1,_Phase.x);
           p=q*float2(1.87,-3.7)/size;
           if(dot(p,p)>1) return float4(SampleSceneColor(uv+lens),1);
       }
       float x=abs(p.x);
       float taper=1-smoothstep(.32,.92,x);
       float2 flow=p*float2(7,4)-float2(sign(p.x)*t*.7,t*1.7);
       float a=plume(flow);
       float b=plume(flow*2.8+3*a);
       float curl=(a-.5)*.23+(b-.5)*.08;
       float y=p.y-.05*p.x*p.x+curl*.09;
       float d=abs(y);
       float r=length(float2(p.x,p.y*1.2))+curl*.32;
       float rim=r-.23-.48*saturate(t*2);
       float ring=exp(-abs(rim)*42)*fired;
       float mask=(1-smoothstep(.76,1,length(p)))*force;
       float haze=saturate((a+b-.76)*2.5)*exp(-abs(y+curl)*5)*taper;
       float slit=exp(-d*14)*taper;
       float edge=exp(-d*150)*taper*(.45+b);
       float2 shift=float2(curl,sign(y)*(.55+b))*slit*.047;
       shift+=p*ring*.04+float2(a-.5,b-.5)*haze*.055;
       float3 scene=SampleSceneColor(saturate(uv+lens+shift*mask));
       float3 c=scene;
       float hot=.16+.84*fired;
       // A torn black seam with two displaced silver filaments.
       float voidMask=1-smoothstep(.005,.018,abs(y+curl*.37)-.101*taper*b);
       float thread=exp(-abs(y+curl*.78+.042)*185)*b;
       c*=1-saturate(taper*voidMask+haze*1.6);
       c+=float3(1,.96,.87)*hot*(edge*5.5+thread*taper*2+ring*.12);
       float alpha=mask*saturate(haze*4+slit*6+ring*3+taper*exp(-d*4)*2+fired*.15);
       if(fired<.5) return float4(lerp(scene,c,alpha),1);
       return float4(c,alpha);
   }
   ENDHLSL
  }
 }
}
