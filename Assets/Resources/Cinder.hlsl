   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   TEXTURE3D(_Eddies);
   float4 _Span;
   struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;};
   V vert(float3 p:POSITION)
   {
       V o;
       o.world=TransformObjectToWorld(p);
       o.pos=TransformWorldToHClip(o.world);
       return o;
   }
   float noise(float3 p)
   {
       return SAMPLE_TEXTURE3D_LOD(_Eddies,sampler_LinearRepeat,p/48,0).r;
   }
   float billow(float3 p)
   {
       float n=noise(p);
       float detail=noise(p.zxy*2.37+n*1.64);
       return .54*n+.31*detail+.15*noise(p.yzx*5.8+detail*2.35);
   }
   float3 blackbody(float heat)
   {
       // Linear emission. Wide ranges of ember red and burnt orange leave
       // the hottest yellow-white highlights confined to narrow filaments.
       float3 c=lerp(float3(.015,.002,.001),float3(.59,.006,.002),smoothstep(.015,.31,heat));
       c+=float3(1.27,.038,.002)*smoothstep(.28,.54,heat);
       c+=float3(1.34,.415,.012)*smoothstep(.48,.8,heat);
       c+=float3(1.91,2.1,.62)*smoothstep(.78,1.17,heat);
       return c;
   }

   // Intersect a camera ray with a closed volume and clip against opaque depth.
   bool interval(V i,out float3 eye,out float3 ray,out float start,out float end)
   {
       float3 view=normalize(i.world-_WorldSpaceCameraPos);
       ray=mul((float3x3)UNITY_MATRIX_I_M,view)*_Span.xyz;
       eye=TransformWorldToObject(_WorldSpaceCameraPos)*_Span.xyz;
       float3 inv=rcp(lerp(ray,.00001,step(abs(ray),.00001)));
       float3 a=(-.5*_Span.xyz-eye)*inv, b=(.5*_Span.xyz-eye)*inv;
       float3 nearT=min(a,b), farT=max(a,b);
       start=max(.08,max(max(nearT.x,nearT.y),nearT.z));
       end=min(min(farT.x,farT.y),farT.z);
       float scene=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)),_ZBufferParams);
       end=min(end,scene/max(.001,-TransformWorldToViewDir(view).z));
       return end>start;
   }
