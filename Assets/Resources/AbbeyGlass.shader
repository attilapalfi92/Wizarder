Shader "Wizarder/Abbey glass"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-24" }
  Pass
  {
   Cull Front
   ZTest Always
   ZWrite Off
   Blend One One
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   #include "Marches.hlsl"
   #include "AbbeyTessera.hlsl"
   struct V { float4 pos:SV_POSITION;float3 world:TEXCOORD0;float4 glass:COLOR;float side:TEXCOORD1; };
   V vert(float3 p:POSITION,float4 c:COLOR,float2 uv:TEXCOORD0)
   {
       V o;
       o.world=TransformObjectToWorld(p);
       o.pos=TransformWorldToHClip(o.world);
       o.glass=c;
       o.side=uv.x;
       return o;
   }
   float3 unskew(float3 p,float3 bearing)
   {
       float along=p.z/bearing.z;
       return float3(p.xy-bearing.xy*along,along);
   }
   float lancet(float2 p,float w,float h,float blur)
   {
       float u=abs(p.x)/w;
       float top=h-w*u*(.67+.62*u);
       return smoothstep(0,blur,min(w-abs(p.x),min(p.y,top-p.y)));
   }
   float4 frag(V i):SV_Target
   {
       float3 eye=_WorldSpaceCameraPos;
       float3 ray=normalize(i.world-eye);
       // Intersect the eye ray with a box in coordinates of the pane.
       float3 bearing=i.side>0?float3(.47,-.55,.69):float3(.69,-.55,-.47);
       float3 a=unskew(TransformWorldToObject(eye),bearing);
       float3 v=unskew(TransformWorldToObjectDir(ray,false),bearing);
       float w=abs(i.side),h=i.glass.a;
       float3 inv=rcp(v+lerp(-.00001,.00001,step(0,v)));
       float3 p0=(float3(-w,0,0)-a)*inv,p1=(float3(w,h,35)-a)*inv;
       float3 low=min(p0,p1),high=max(p0,p1);
       float nearT=max(max(low.x,low.y),max(.03,low.z));
       float farT=min(min(high.x,high.y),high.z);
       float depth=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)),_ZBufferParams);
       float surface=depth/max(.001,-TransformWorldToViewDir(ray).z);
       // Do not paint the reverse of a pier or the underside of the loft.
       // Evaluate derivatives before branching at the silhouette.
       float3 hit=ray*surface;
       float3 face=cross(ddx(hit),ddy(hit));
       face*=rsqrt(max(1e-11,dot(face,face)));
       face=dot(face,ray)>0?-face:face;
       float facing=dot(face,float3(-.69,.55,.47));
       float stop=min(surface,farT);
       if(nearT>=stop || nearT>138)return 0;
       float mid=(stop+nearT)*.5;
       float3 q=a+v*mid;
       float3 tint=i.glass.rgb;
       float air=smoothstep(135.9,137.2,eye.y+ray.y*mid)*lancet(q.xy,w,h,.77);
       float3 light=tint*.011*min(9,stop-nearT)*air;
       if(surface<farT)
       {
           float3 b=a+v*surface;
           float mask=lancet(b.xy,w,h,.31)*smoothstep(135.82,136.06,eye.y+hit.y);
           mask*=smoothstep(.018,.635,facing);
           float3 stain=Tessera(b.xy,tint,.057);
           float2 p=b.xy-float2(0,(h-1.29*w)*.618);
           float ring=length(p)/w;
           float3 border=tint.r>1 && tint.g>.36?float3(1.29,.032,.093):float3(1.48,.591,.054);
           float2 petal=abs(p)/(.63*w);
           float flower=abs(max(petal.x,petal.y)-.5)+1.69*min(petal.x,petal.y);
           stain=lerp(stain,border,.72*(1-smoothstep(.32,.65,flower)));
           stain=lerp(stain,float3(1.37,1.22,.86),1-smoothstep(.03,.23,ring));
           stain*=.28+.72*smoothstep(.009,.11,abs(ring-.67));
           stain*=.4+.6*smoothstep(.02,.09,abs(abs(b.x)-w*.78));
           light+=stain*.151*mask*smoothstep(.9,2.6,b.z);
       }
       float daylight=Sunlight(eye);
       float distanceFade=1-smoothstep(32,125,mid);
       return float4(light*distanceFade*(.07+.93*daylight),0);
   }
   ENDHLSL
  }
 }
}
