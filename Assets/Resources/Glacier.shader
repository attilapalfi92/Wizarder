Shader "Wizarder/Glacier"
{
    Properties
    {
        [HideInInspector] _WearMark ("Impact",Vector)=(0,0,0,0)
        [HideInInspector] _WearSecond ("Previous impact",Vector)=(0,0,0,0)
        [HideInInspector] _WearThird ("Third impact",Vector)=(0,0,0,0)
        [HideInInspector] _WearFourth ("Fourth impact",Vector)=(0,0,0,0)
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
            Texture2D _Rock_nor_gl,_Road_nor_gl,_Rock_diff;
            float4 _Pressure;
            CBUFFER_START(UnityPerMaterial)
            float4 _WearMark,_WearSecond,_WearThird,_WearFourth;
            float _WearBurn;
            CBUFFER_END
            struct V
            {
                float4 pos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 tint:COLOR;
            };
            V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
            {
                V o;
                o.p=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.p);
                o.n=TransformObjectToWorldNormal(n);
                o.tint=c.rgb;
                return o;
            }

            // Use three upright projections. Turning a lake material on its
            // side stretches every small ripple from foot to summit.
            float3 windCuts(float3 p,float3 weights)
            {
                float3 q=p*float3(.166,.296,.171);
                q.y+=dot(q.xz,float2(.413,-.238));
                float2 a=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,q.zy).rg*2-1;
                float2 b=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,q.xz).rg*2-1;
                float2 c=_Rock_nor_gl.Sample(sampler_TrilinearRepeat,q.xy).rg*2-1;
                return weights.x*float3(0,a.y,a.x)+weights.y*float3(b.x,0,b.y)+weights.z*float3(c.x,c.y,0);
            }
            float2 faultSeed(float2 uv)
            {
                float3 s=frac(uv.xyx*float3(.1631,.1173,.13874));
                s+=dot(s,s.yzx+31.39);
                return frac((s.xx+s.yz)*s.zy);
            }
            float faultEdge(float2 p)
            {
                float2 cell=floor(p),f=frac(p);
                float first=9,second=9;
                [unroll] for(int j=-1;j<=1;j++)
                [unroll] for(int k=-1;k<=1;k++)
                {
                    float2 at=float2(j,k);
                    float2 v=at+.082+.836*faultSeed(cell+at)-f;
                    float r=dot(v,v);
                    second=min(second,max(r,first));
                    first=min(first,r);
                }
                return second-first;
            }
            float2 shear(float3 p)
            {
                float2 v=float2(dot(p.xz,float2(.773,.634))+.19*p.y,
                    p.y-.231*p.x+.437*p.z);
                return v*float2(.68,.32)+.121*sin(v.yx*.86+v*.33)+.016*sin(v*5.36);
            }
            float4 frag(V i):SV_Target
            {
                float3 p=i.p,eye=_WorldSpaceCameraPos;
                float d=distance(p,eye),day=Sunlight(eye);
                float3 view=normalize(eye-p);
                float3 geo=normalize(i.n);
                float3 facet=normalize(cross(ddy(p),ddx(p)));
                geo=normalize(lerp(geo,facet*sign(dot(facet,geo)),.51));
                float3 w=geo*geo;w*=w;
                w/=max(.001,w.x+w.y+w.z);
                float3 cuts=windCuts(p,w);
                cuts-=geo*dot(geo,cuts);
                float2 bed=float2(dot(p.xz,float2(-.616,.787))-.136*p.y,p.y+.434*p.x-.215*p.z);
                float2 grit=_Road_nor_gl.Sample(sampler_TrilinearRepeat,bed*.762).rg-.5;
                float2 plane=shear(p);
                float weather=_Rock_diff.Sample(sampler_TrilinearRepeat,plane*float2(.17,.57)).g;
                float abrasion=_Rock_diff.Sample(sampler_TrilinearRepeat,bed*float2(.12,.32)).g;
                // Compressed layers buckle over one another in long folds.
                // Let the white bands pinch out as the ice clears, even
                // on the same facet. Thin milkier seams spread from them.
                float polish=saturate(.24+weather*5.26+abrasion*4.27);
                float trough=sin(.61*bed.x-.38*bed.y+.54*plane.x+.89*sin(.93*plane.y));
                float wave=sin(.56*bed.y-.797*plane.x+1.25*trough);
                float tilt=bed.y+1.13*trough+.584*wave+.217*polish+.081*cuts.y;
                float2 seamUV=float2(plane.x*.203+.05*wave,tilt*.624+grit.x*.011);
                float inclusion=_Rock_diff.Sample(sampler_TrilinearRepeat,seamUV).r;
                float lens=saturate(.5+5.14*(inclusion-.066)+.18*wave+.16*trough);
                float seam=tilt*6.33+1.14*sin(tilt*1.77+.69*bed.x)+.49*grit.y;
                float lamina=sin(seam+.72*sin(seam*1.61+trough))*(.23+.77*lens);
                float bubbles=saturate(.67*(polish-.28)+.28*lens+.093*lamina+.15*wave-.04);
                float pack=geo.y-.158*geo.x+.21*geo.z+.84*cuts.y+.39*(polish-.62)+.16*grit.y;
                float snow=smoothstep(.433,.681,pack+.067*lamina);
                float3 fleck=float3(grit.x,-.64*grit.x+.25*grit.y,grit.y);
                float3 n=normalize(geo+cuts*(.49-.267*snow)+fleck*.149);

                // A refracted second set of cracks slides under the surface
                // when moving past the ice. Widths are in metres and fade
                // out before the near edges shrink to less than a pixel.
                float aa=clamp(length(fwidth(plane))*.55,.002,.21);
                float vein=0,rift=0,submerged=0;
                [branch] if(aa<.194 && snow<.998)
                {
                    float2 split=plane+.029*cuts.xy+.016*grit+.052*float2(wave,trough);
                    float e=faultEdge(split);
                    float3 ray=refract(-view,n,.763);
                    float depth=.13+.34*polish+.26*lens;
                    float back=faultEdge(shear(p+ray*depth)+.026*cuts.yz);
                    float openIce=saturate(.92+.34*sin(tilt*1.67)-.87*bubbles);
                    float fade=1-smoothstep(.031,.194,aa);
                    // The thin white lip is clearest in bare blue ice.
                    // Cut it into partial lines behind the opaque pockets.
                    vein=(1-smoothstep(.001,.008+aa,e))*fade*saturate(.021/aa)*(.22+.78*openIce);
                    rift=(1-smoothstep(.006,.081+aa,e))*openIce*fade;
                    submerged=(1-smoothstep(.011,.062+aa,back))*fade*openIce;
                }
                float3 sky=Horizon(eye);
                float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(p))*CloudShadow(p);
                float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
                float3 sun=normalize(float3(-.69,.55,.47));
                float along=dot(n,sun),diffuse=saturate(along);
                float3 r=reflect(-view,n);
                float glancing=pow(1-saturate(dot(n,view)),3.67);
                float transmission=saturate(-along)*saturate(dot(-view,sun));
                float height=saturate(.37+.31*i.tint.r+.17*geo.y+.23*cuts.x+.041*lamina+.09*wave);
                float3 deep=lerp(float3(.006,.043,.098),float3(.038,.313,.371),height);
                float3 glass=deep*(.85+.28*polish-.66*rift);
                glass+=float3(.087,.271,.337)*submerged;
                float frost=saturate(.13+.29*height+.61*bubbles+.22*cuts.y+.037*lamina-.34*rift);
                float3 body=lerp(glass,float3(.546,.762,.849),frost*frost);
                body+=float3(.641,.831,.899)*vein*(.63+.37*polish);
                body=lerp(body,float3(.706,.796,.909)*(.791+.21*polish+.13*lens),snow);
                float3 ambient=lerp(float3(.19,.264,.406),float3(.314,.414,.544),day);
                float3 direct=lerp(float3(.36,.486,.709),float3(1.13,.964,.817),day);
                float3 lights=ambient*(.83+.31*n.y)+direct*shade*diffuse;
                float3 colour=body*(lights+FireLight(p)+StarWash(p,eye,day)*.43);
                colour+=float3(.072,.304,.389)*transmission*(.32+.68*day)*(1-snow);
                float3 reflection=lerp(float3(.058,.117,.163),sky,saturate(.43+r.y*.77));
                colour=lerp(colour,reflection,(.021+.73*glancing)*(1-.82*snow));
                float spark=pow(saturate(dot(sun,r)),113);
                colour+=float3(1.24,1.17,1.13)*spark*shade*(1-.71*snow);
                colour=SpellScoring(colour*ao,p,_WearMark,_WearBurn,_WearSecond,_WearThird,_WearFourth);
                return float4(lerp(colour,sky,RoadMist(eye,p,d,day))*(1-_Pressure.y),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
