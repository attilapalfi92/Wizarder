Shader "Wizarder/EastreachStone"
{
    Properties
    {
        _North ("Slate and bronze",Float)=0
        [HideInInspector] _WearMark ("Impact",Vector)=(0,0,0,0)
        [HideInInspector] _WearBurn ("Burn",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Marches.hlsl"
            Texture2D _Rock_diff, _Rock_nor_gl, _Road_nor_gl;
            float4 _Pressure;
            CBUFFER_START(UnityPerMaterial)
            float _North;
            float4 _WearMark;
            float _WearBurn;
            CBUFFER_END
            struct V
            {
                float4 pos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 q:TEXCOORD2;
                float3 tint:COLOR;
                float tag:TEXCOORD3;
            };
            V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0,float4 c:COLOR)
            {
                V o;
                o.p=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.p);
                o.q=p;
                o.n=n;
                o.tint=c.rgb;
                o.tag=uv.x;
                return o;
            }
            float district(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.11731,.11963));
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.y)*q.z);
            }
            float sediment(float2 p)
            {
                float2 cell=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(district(cell),district(cell+float2(1,0)),f.x),
                        lerp(district(cell+float2(0,1)),district(cell+1),f.x),f.y);
            }
            float4 frag(V i):SV_Target
            {
                float3 eye=_WorldSpaceCameraPos;
                float3 view=normalize(eye-i.p);
                float3 normal=normalize(i.n);
                if(i.tag< -5.5)
                {
                    float3 plane=SafeNormalize(cross(ddy(i.q),ddx(i.q)));
                    normal=SafeNormalize(normal+.468*plane*sign(dot(normal,plane)));
                }
                float3 axis=abs(normal);
                float3 u=(axis.x>max(axis.z,axis.y))?float3(0,0,1):float3(1,0,0);
                float3 v=(axis.y>max(axis.z,axis.x))?float3(0,0,1):float3(0,1,0);
                float2 uv=float2(dot(i.q,u),dot(i.q,v));
                float2 along=mul(float2x2(.829,.559,-.559,.829),uv);
                float2 grain=_Road_nor_gl.Sample(sampler_TrilinearRepeat,along*.753).rg-.5;
                float2 wear=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,uv*.197).rg-.5;
                float fleck=_Rock_diff.Sample(sampler_TrilinearRepeat,along*.453).r;
                float stain=_Rock_diff.Sample(sampler_TrilinearRepeat,uv*.117).r;
                float aa=clamp(length(fwidth(uv))*.51,.001,.31);
                float iron=sediment(along*.581+wear*.083);
                float rust=sediment(uv*float2(2.87,.833)+.36*wear);
                float pores=sediment(along*17.73+grain*.31)-.5;
                float scale=saturate(.047/aa);
                float weather=saturate(.34*iron+.42*rust+.44*stain+.53*fleck+grain.x*.43);
                float3 base=i.tint*(.599+.434*weather+.24*pores*scale);
                float2 bump=.47*grain+.67*wear;
                float gloss=.035,hard=24;
                float3 glow=0;
                [branch] if(i.tint.r>1.02 || abs(i.tag+3)<.13)
                {
                    // Pierced enamel lamps. Leaded lozenges are deliberately
                    // finer than the gold ribs on the surrounding sun disks.
                    float2 lead=abs(frac(float2(uv.x+uv.y*.64,uv.x-uv.y*.64)*5)-.5);
                    float pane=smoothstep(.021,.08+aa*4,min(lead.x,lead.y));
                    glow=i.tint*(.37+.18*weather+.31*pane)*(.93+.07*sin(2.3*_Time.y+i.q.y*3));
                    bump*=.19;
                    base*=.07;
                }
                else if(i.tag< -5.5)
                {
                    // Weathering follows the tilted sediment, while pale
                    // windblown dust catches only on the upper surfaces.
                    float2 stone=float2(dot(i.q,float3(.896,.231,-.547)),dot(i.q,float3(.079,1.23,.187)));
                    float deposit=sediment(stone*1.679+wear*.31);
                    float seam=stone.y+.17*deposit+.041*rust+.033*pores*scale;
                    float ripple=sin(seam*36.72+2.79*rust)*scale+.59*sin(11.7*seam+1.53*iron);
                    float crack=smoothstep(.17,.43,pores+.37*wear.x)*scale;
                    float dust=smoothstep(.41,1.138,normal.y+.34*wear.y+.27*iron-.237*crack);
                    base=lerp(base,float3(.569,.351,.173)*(.59+.57*weather),dust*.47);
                    base*=.846+.29*deposit+.071*ripple-.24*crack;
                    bump*=1.17+1.33*crack;
                }
                else if(i.tag< -4.5 && _North>.5)
                {
                    float verdigris=smoothstep(.21,.68,.67*iron+.34*rust+.33*pores+.23*wear.y-.13);
                    base=lerp(float3(.445,.204,.051),float3(.047,.153,.152),verdigris);
                    base*=.8+.31*weather+.188*pores*scale;
                    gloss=1.172-.827*verdigris;
                    hard=47;
                    bump*=.237;
                }
                else if(i.tag< -4.5)
                {
                    // Wind-carved sediment continues across the angled faces
                    // of a pillar and never picks up joints from the walls.
                    float layer=i.q.y+dot(i.q.xz,float2(.064,-.039))+.057*sin(3*i.q.x+.4*i.q.z);
                    float ripple=sin(56*layer+wear.x*1.2)*scale+.55*sin(13*layer+fleck);
                    base*=.94+.113*ripple+.07*stain;
                    bump*=1.65;
                }
                else if(i.tint.b>i.tint.r*1.33 || (i.tint.r>.68 && i.tint.b<.17 && i.tint.g>.342)
                    || (i.tint.r>.391 && i.tint.r<.479 && i.tint.g>.197 && i.tint.b<.096))
                {
                    bool metal=i.tint.r>i.tint.b;
                    float patina=smoothstep(.443,.83,weather+pores*.16*scale);
                    float blue=metal?0:saturate(1.32*rust);
                    base=lerp(base,float3(.067,.194,.149),.58*patina);
                    base-=i.tint*pores*.038*scale;
                    base=lerp(base,float3(.419,.284,.142),.18*patina*blue);
                    gloss=(metal?.94:.571)*(1-.823*patina);
                    hard=metal?56:93;
                    bump*=metal?.373:.233;
                }
                else if((i.tint.r<.302 && i.tint.r>.197 && i.tint.b<.058)
                    || (_North>.5 && i.tint.r>i.tint.b*1.62))
                {
                    if(_North>.5 && axis.y>.51)uv=uv.yx;
                    float bark=sediment(uv*float2(25,2.1)+.28*wear);
                    float fibre=sin(39*uv.x+2.88*bark+1.63*rust);
                    base*=.646+.477*bark+.118*fibre*scale;
                    bump.x+=scale*(bark-.5)*.34;
                }
                else
                {
                    // Staggered dressed stone. Wind erosion rounds the
                    // arrises, picks out horizontal beds and opens the seams.
                    float2 block=uv+wear*.058+grain*.021+float2(rust,iron)*.034;
                    float row=floor(block.y/.633);
                    float2 size=float2(1.24+.34*district(row.xx),.633);
                    block.x+=.587*row+.37*district(row.xx+.561);
                    block/=size;
                    float value=district(floor(block));
                    float2 edge=frac(block)-.5;
                    float2 joint=(.5-abs(edge))*size;
                    float opening=min(joint.x,joint.y);
                    float cut=smoothstep(.43,.81,.44*value+.56*rust+.417*pores*scale);
                    float relief=1-smoothstep(.003,.024+aa+.039*cut,opening);
                    float f=saturate(.066/aa);
                    float2 bevel=(1-smoothstep(.013,.049+aa+.031*cut,joint))*sign(edge);
                    float band=sin(uv.y*41+4.73*iron+2.75*wear.x);
                    base*=float3(.853,.813,.782)+value*float3(.277,.321,.366)+band*.024*scale;
                    float chalk=smoothstep(.681,.913,iron*.53+rust*.31+.316*pores*scale+.282*stain);
                    base=lerp(base,float3(.723,.551,.325),chalk*.39);
                    float pit=smoothstep(.21,.46,pores+grain.y*.434)*scale;
                    base*=.916+.286*fleck+.17*(rust-.42)-.326*pit;
                    base*=1-relief*f*(.371+.21*value);
                    bump+=f*bevel*(.33+.25*value)+wear*(.31+pit);
                    if(_North>.5)
                    {
                        float rime=smoothstep(.62,.916,normal.y+wear.y*.57)*smoothstep(38,56,i.p.y+.75*iron);
                        base=lerp(base,float3(.527,.683,.849),rime);
                        base*=.69+.531*weather;
                    }
                }
                float3 n=TransformObjectToWorldNormal(normal+u*bump.x+v*bump.y);
                float3 l=normalize(float3(.38,.77,1));
                float3 ray=reflect(-view,n);
                float fresnel=pow(1-saturate(dot(view,n)),4);
                float3 mist=Horizon(eye);
                float day=Sunlight(eye);
                float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p))*CloudShadow(i.p);
                float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
                float3 fill=float3(.246,.267,.291)+day*float3(.177,.112,.073);
                fill+=float3(.142,.064,.027)*saturate(-n.y+.49)*day;
                float3 direct=float3(1.19,1.048,.861)*(.37+.63*day);
                float3 light=(fill*(.86+.28*n.y)+StarWash(i.p,eye,day)*.34)*ao;
                light+=direct*saturate(dot(n,l))*shadow+FireLight(i.p);
                glow+=gloss*(direct*pow(saturate(dot(ray,l)),hard)*shadow*1.53+
                    (.049+.553*fresnel)*lerp(float3(.17,.073,.036),mist,saturate(.5+ray.y)));
                base=SpellScoring(base,i.p,_WearMark,_WearBurn);
                float haze=RoadMist(eye,i.p,distance(eye,i.p),day);
                return float4(lerp(base*light+glow,mist,haze)*(1-_Pressure.y),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
