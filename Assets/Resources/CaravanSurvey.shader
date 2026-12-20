Shader "Hidden/Wizarder/CaravanSurvey"
{
 Properties { [HideInInspector] _Samples("Survey positions",2D)="black"{} }
 SubShader
 {
  Pass
  {
   Cull Off ZWrite Off ZTest Always
   HLSLPROGRAM
   #pragma target 4.0
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "CaravanSand.hlsl"
   Texture2D _Samples;
   float4 vert(float2 uv:TEXCOORD0):SV_POSITION { return float4(uv*2-1,.5,1); }
   float4 frag(float4 position:SV_POSITION):SV_Target
   {
       float2 place=_Samples.Load(int3((int)position.x,0,0)).xy;
       float2 arrow=CaravanAt(place).xy;
       return float4(arrow,place);
   }
   ENDHLSL
  }
 }
}
