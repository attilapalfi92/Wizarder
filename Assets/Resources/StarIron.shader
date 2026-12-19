Shader "Wizarder/StarIron"
{
 SubShader
 {
  Tags { "Queue"="Transparent-7" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off
   Blend One OneMinusSrcAlpha
   ZWrite Off
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
   TEXTURE3D(_Eddies);
   struct V { float4 clip:SV_POSITION; float3 uv:TEXCOORD0; float3 p:TEXCOORD1; float4 color:COLOR; };
   V vert(float3 p:POSITION,float3 uv:TEXCOORD0,float4 color:COLOR)
   {
       V o;o.clip=TransformObjectToHClip(p);o.uv=uv;o.p=p;o.color=color;
       o.color.a*=smoothstep(.17,.71,o.clip.w);
       return o;
   }
   float F(float3 p){return SAMPLE_TEXTURE3D_LOD(_Eddies,sampler_LinearRepeat,p/48,0).r;}
   float4 frag(V i,bool front:SV_IsFrontFace):SV_Target
   {
       float3 n=normalize(cross(ddy(i.p),ddx(i.p)));
       float3 view=normalize(_WorldSpaceCameraPos-i.p);
       float2 screen=GetNormalizedScreenSpaceUV(i.clip);
       float fres=pow(1-saturate(abs(dot(n,view))),2.4);
       float u=i.uv.x*6.2831853,v=i.uv.y,t=_Time.y;
       float3 st=float3(cos(u),sin(u),v*3);
       float a=F(st*2.37+float3(0,0,t*1.9));
       float q=F(st*5.11+a*1.38+float3(0,0,t*4));
       float fine=F(st*10.63+q*.9);
       float2 bend=mul((float3x3)UNITY_MATRIX_V,n).xy;
       float3 col;
       float alpha=i.color.a;
       if(i.uv.z<.5)
       {
           // Water, with fine lines of entrained bubbles at the tail.
           float3 scene=SampleSceneColor(saturate(screen+bend*(.022+q*.039)));
           float r=smoothstep(.63,.95,q*.65+fine*.35);
           float flow=pow(saturate(.5+.5*cos(u*7-29*v+t*6+a*8)),13);
           float spec=pow(saturate(dot(reflect(-view,n),normalize(float3(-.63,.68,.27)))),16);
           col=scene*float3(.29,.78,.91)+float3(.012,.13,.26)*(.46+q);
           col+=float3(.19,.68,1.12)*(1.31*fres+.53*flow+1.35*r)+spec*1.9;
           alpha*=front?.64:.53;
       }
       else if(i.uv.z<1.5)
       {
           // A sliver of white heat deep inside an uneven red sheath.
           float channel=pow(.5+.5*sin(u*5+v*13-a*4-t*9),3);
           float heat=saturate(.27*channel+.46*q+.29*a+.43*(1-v)+.14*fine-.16);
           col=lerp(float3(.24,.004,.001),float3(1.72,.17,.003),smoothstep(.32,.74,heat));
           col+=float3(2.4,1.36,.46)*smoothstep(.7,1,heat)+fres*float3(1,.14,.013);
           alpha*=saturate((1-v)*1.91+q-.39);
       }
       else if(i.uv.z<2.5)
       {
           float3 displaced=SampleSceneColor(saturate(screen+bend*(.082+.021*a)));
           col=displaced*(.052+fres*.68)+float3(.52,.21,.98)*fres*(.47+q);
           col+=smoothstep(.62,.99,fres)*float3(.96,.81,1.36);
       }
       else
       {
           // Hot seams trace cells on the tumbling rock. Sampling in
           // material space keeps the crust attached throughout descent.
           float3 p=float3(cos(u)*sin(v*3.14159),cos(v*3.14159),sin(u)*sin(v*3.14159));
           float crust=F(p*3.1),flakes=F(p*14+crust),grit=F(p*46);
           float d=abs(.54-.68*crust-.24*flakes-.08*grit);
           float heat=(exp(-d*35)+.26*exp(-d*9))*smoothstep(.09,.63,flakes);
           float sun=saturate(dot(n,normalize(float3(-.71,.54,.32)))*.63+.42);
           col=float3(.111,.079,.073)*(.26+sun)*(.46+grit);
           col+=float3(2.4,.37,.04)*heat+float3(1.5,.94,.39)*smoothstep(.68,1.1,heat);
           col+=fres*float3(.51,.087,.031)*smoothstep(.06,.58,flakes);
       }
       alpha=saturate(alpha);
       return float4(col*i.color.rgb*alpha,alpha);
   }
   ENDHLSL
  }
 }
}
