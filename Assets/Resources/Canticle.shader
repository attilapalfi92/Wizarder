Shader "Wizarder/Canticle"
{
 SubShader
 {
  Tags {"Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline"}
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

   struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 uv:TEXCOORD1; float4 ink:COLOR; };
   V vert(float3 p:POSITION,float3 uv:TEXCOORD0,float4 c:COLOR)
   {
       V o;
       o.pos=TransformObjectToHClip(p);
       o.p=p;o.uv=uv;o.ink=c;
       return o;
   }
   float Hash(float2 p)
   {
       float3 q=frac(p.xyx*float3(.097,.155,.176));
       q+=dot(q,q.yxz+19.37);
       return frac((q.x+q.z)*q.y);
   }
   float Ripple(float2 p)
   {
       float2 i=floor(p),f=frac(p);
       f=f*f*(3-2*f);
       return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                   lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
   }
   float4 frag(V i):SV_Target
   {
       float x=i.uv.x,y=i.uv.y;
       float time=i.ink.r,heat=i.ink.g;
       float alpha=i.ink.a*smoothstep(.17,.65,distance(i.p,_WorldSpaceCameraPos));
       float grain=Ripple(i.p.xz*5.3+i.p.y);
       if(i.uv.z<.5)
       {
           // A thin skin of dark rime cracks just before each string sounds.
           // Lateral bounds are shared with the collision code. Both sides
           // remain visible on a sunlit snowfield under the bright filament.
           float split=abs(x+.46*(Ripple(float2(y*37,time*2))-.5)+.17*(grain-.5));
           float cold=1-smoothstep(.12,.78,split);
           float edge=smoothstep(.83,.97,abs(x));
           float fault=1-smoothstep(.016,.05,split);
           float flute=pow(saturate(.5+.5*sin(63*y+3*grain+18*time)),9);
           float3 dark=lerp(float3(.008,.027,.078),float3(.017,.226,.356),(.21+.68*grain)*cold);
           float3 blue=float3(.15,.91,1.42);
           dark+=blue*((.32+.38*heat)*edge+fault*.42+flute*heat*.32*cold);
           float veil=1-smoothstep(.92,1,abs(x));
           veil*=smoothstep(0,.018,min(y,1-y));
           return float4(dark,alpha*veil*(.48+.32*cold+.16*heat));
       }
       if(i.uv.z<1.5)
       {
           float r=length(i.uv.xy);
           float a=atan2(y,x+.00001);
           float tooth=sin(a*9+time*2);
           float leaf=smoothstep(.39,.8,r)*smoothstep(-.49,.8,tooth-r+.76);
           float edge=smoothstep(.77,.94,r);
           float vein=pow(saturate(1-abs(r-.57-.093*tooth)),35);
           float3 dye=lerp(float3(.073,.008,.014),float3(.526,.078,.016),edge+.31*leaf);
           dye+=float3(1.48,.61,.086)*vein*(.21+.64*heat);
           return float4(dye,alpha*(1-smoothstep(.89,1,r))*(.42+.24*grain+.36*leaf));
       }
       if(i.uv.z<2.5)
       {
           // The leading footprint of the wave, including its moving gap.
           float trail=1-smoothstep(.56,1,abs(x));
           float sand=Ripple(float2(y*118-4*time,x*3-time*7));
           return float4(lerp(float3(.004,.038,.103),float3(.018,.186,.241),sand),
               alpha*trail*(.63+.29*grain));
       }
       if(i.uv.z>3.5)
       {
           // The vane on the ground points in the direction of flight.
           // Dark ink remains legible on yellow dirt, a hot gilt keyline
           // holds the same edge against the shadows inside the post house.
           float shaft=1-smoothstep(.012,.096,abs(x));
           float vane=abs(frac(7*y+.19*abs(x)-time*2.6)-.5);
           float fleck=1-smoothstep(.012,.064,vane);
           float edge=smoothstep(.89,.98,abs(x));
           float3 paper=lerp(float3(.012,.01,.021),float3(.184,.02,.021),grain);
           paper+=float3(1.47,.37,.061)*(.73*edge+(.29+.24*heat)*(shaft+fleck));
           return float4(paper,alpha*(.66+.27*grain+.14*edge));
       }
       // A curling sheet with a crest of broken foam. Its normal comes
       // from the animated mesh. Current flows along the arc towards shore.
       float3 n=normalize(cross(ddy(i.p),ddx(i.p)));
       float3 view=normalize(_WorldSpaceCameraPos-i.p);
       n*=dot(n,view)<0?-1:1;
       float2 q=float2(x*53-5.4*time,y*2.6-3*time);
       float ripple=Ripple(q+float2(grain,y*.52));
       float fine=Ripple(q*float2(3.1,4.7)-float2(4*time,1.6*time));
       float edge=pow(1-saturate(dot(n,view)),3);
       float foam=smoothstep(.85,1.09,y+.43*(ripple-.45)+.37*(fine-.36));
       foam+=.48*(1-smoothstep(.02,.25,y+fine*.081));
       float2 shift=mul((float3x3)UNITY_MATRIX_V,n).xy*(.006+.016*ripple);
       shift+=.016*(float2(fine,ripple)-.5);
       float3 rear=SampleSceneColor(saturate(GetNormalizedScreenSpaceUV(i.pos)+shift));
       float3 c=rear*float3(.08,.51,.61)+float3(.003,.129,.217)*(.54+ripple+edge);
       c+=float3(.021,.32,.39)*saturate(.31+edge+fine*.21);
       c=lerp(c,float3(.71,1.27,1.49),saturate(foam));
       return float4(c,alpha*saturate(.71+.3*foam+.2*edge));
   }
   ENDHLSL
  }
 }
}
