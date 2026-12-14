Shader "Wizarder/StoneDust"
{
    Properties { _MainTex("Dust",2D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR0; };
            V vert(float3 p:POSITION, float2 uv:TEXCOORD0, half4 color:COLOR)
            {
                V o;
                o.p=TransformObjectToHClip(p);
                o.uv=uv;
                o.color=color;
                o.color.a*=saturate((o.p.w-.7)*.48)*saturate((90-o.p.w)*.025);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half mask=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).r;
                return half4(i.color.rgb*(.8+.32*mask),i.color.a*mask);
            }
            ENDHLSL
        }
    }
}
