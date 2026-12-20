float _Ascended;
Texture2D _Scars;
float4 _ScarDomain;
float GroundScar(float3 p)
{
    float2 uv=(p.xz+_ScarDomain.xy)*_ScarDomain.z;
    float density=0;
    [branch] if(_ScarDomain.w>0 && all(uv>=0) && all(uv<=1))
        density=_Scars.SampleLevel(sampler_LinearClamp,uv,0).r;
    return density;
}

// A local impact scar moves with a rolling cask. Intersect several rough
// fracture planes through the surface without projecting onto open air.
float3 SpellScoring(float3 colour,float3 world,float4 mark,float burn)
{
    [branch] if(mark.w>0)
    {
        float3 x=(world-TransformObjectToWorld(mark.xyz))/max(.01,mark.w);
        float r2=dot(x,x);
        [branch] if(r2<1)
        {
            float r=sqrt(r2);
            // Measure the radius in world metres first. Project only the
            // fracture pattern into the moving piece's signed unit axes.
            // Keeping all three columns preserves reflected exhibits too.
            float3x3 axes=transpose((float3x3)GetObjectToWorldMatrix());
            float3 lengths2=float3(dot(axes[0],axes[0]),dot(axes[1],axes[1]),dot(axes[2],axes[2]));
            x=mul(axes,x)*rsqrt(max(lengths2,1e-10));
            float3 seed=frac(mark.xyz*float3(2.13,3.01,1.77))-.5;
            float3 split=sin(23*x.yzx+.73*sin(49*x.zxy)+seed);
            float d=r+.061*dot(split,float3(.57,.86,.43));
            x+=.65*cross(x,seed);
            float3 planes=abs(float3(dot(x,float3(.78,-.61,.19)),
                dot(x,float3(.29,.38,-.87)),dot(x,float3(-.21,.66,.54)))+.039*split);
            float groove=min(planes.x,min(planes.y,planes.z));
            float crack=(1-smoothstep(.011,.034,groove))*(1-smoothstep(.39,.91,d));
            float chip=1-smoothstep(.192,.31,d);
            float rim=smoothstep(.168,.251,d)*(1-smoothstep(.29,.39,d));
            float ash=burn*(1-smoothstep(.2,.85,d));
            colour=colour*(1-.82*max(crack,chip))*(1-.81*ash)+
                rim*float3(.126,.093,.063)*(1-.71*ash);
        }
    }
    return colour;
}
// Keep intact stone on the short path. The sign of each previous
// radius identifies a burn without a second set of material flags.
float3 SpellScoring(float3 colour,float3 world,float4 mark,float burn,
                    float4 second,float4 third,float4 fourth)
{
    float3 result=colour;
    [branch] if(mark.w>0)
    {
        result=SpellScoring(result,world,mark,burn);
        [branch] if(second.w!=0)
            result=SpellScoring(result,world,float4(second.xyz,abs(second.w)),step(second.w,0));
        [branch] if(third.w!=0)
            result=SpellScoring(result,world,float4(third.xyz,abs(third.w)),step(third.w,0));
        [branch] if(fourth.w!=0)
            result=SpellScoring(result,world,float4(fourth.xyz,abs(fourth.w)),step(fourth.w,0));
    }
    return result;
}
float _ReviewDusk;
float Exterior(float3 eye) { return eye.z>3350 ? 1 : smoothstep(9,38,-eye.z); }
float FenMist(float3 p)
{
    return smoothstep(98,160,-p.x)*(1-smoothstep(205,264,-p.z))*(1-smoothstep(309,403,-p.x));
}
float Hartwood(float3 p){return smoothstep(312,422,-p.x)*(1-smoothstep(485,676,-p.z));}
float Firwood(float3 p)
{
    float east=smoothstep(105,166,p.x)*(1-smoothstep(210,300,-p.z))*(1-smoothstep(307,398,p.x));
    return max(east,.68*Hartwood(p));
}
float Sunlands(float3 p){return smoothstep(313,403,p.x)*(1-smoothstep(1320,1458,-p.z));}
float Highlands(float3 p)
{
    float plateau=smoothstep(370,466,-p.z);
    float high=max(plateau,smoothstep(85,174,p.x)*smoothstep(191,283,-p.z));
    high=lerp(high,smoothstep(415,679,-p.z),smoothstep(309,421,-p.x));
    return high*(1-Sunlands(p));
}
float StarsEnd(float3 p)
{
    float south=smoothstep(510,585,-p.z)*(1-smoothstep(687,832,-p.z));
    return south*(1-smoothstep(264,405,abs(p.x)));
}
float BasinLight(float3 p)
{
    float dust=smoothstep(229,271,-p.z)*(1-Highlands(p))*(1-smoothstep(315,388,-p.x));
    return max(dust,Sunlands(p));
}
float Snowpack(float3 p)
{
    float outer=max(smoothstep(312,426,abs(p.x)),smoothstep(694,838,-p.z));
    float snowline=lerp(0,52+9*sin(p.x*.021+p.z*.007),outer);
    return p.y-snowline;
}
// A walk from the open northern sky, through the dark pass, to totality.
// Keep the turntable's neutral studio illumination independent of the map.
float AbyssLight(float3 p) { return smoothstep(141,175,-p.z)*(1-smoothstep(205,234,-p.z))*(1-smoothstep(91,158,abs(p.x))); }
float Sunlight(float3 eye)
{
    if(eye.y>800)return 1;
    if(eye.z>3350)return lerp(.92,.06,_ReviewDusk);
    float valley=smoothstep(4,38,eye.x)*Exterior(eye)*(1-smoothstep(115,158,-eye.z));
    float lowlands=lerp(lerp(valley,.58,Firwood(eye)),.18,FenMist(eye));
    return lerp(lerp(lowlands,.62+.27*Sunlands(eye),BasinLight(eye)),1-.72*StarsEnd(eye),Highlands(eye));
}
float3 Horizon(float3 eye)
{
    float3 night=lerp(float3(.039,.067,.103),float3(.071,.044,.074),AbyssLight(eye));
    float3 mist=lerp(lerp(night,float3(.52,.48,.39),Sunlight(eye)),float3(.57,.177,.074),BasinLight(eye));
    mist=lerp(mist,float3(.104,.188,.122),FenMist(eye));
    mist=lerp(mist,float3(.235,.318,.303),Firwood(eye));
    mist=lerp(mist,float3(.78,.501,.258),Sunlands(eye));
    float3 snow=lerp(float3(.48,.625,.773),float3(.178,.229,.378),StarsEnd(eye));
    return lerp(mist,snow,Highlands(eye));
}
float RoadMist(float3 eye,float3 p,float d,float day)
{
    float fen=FenMist(eye);
    float extinction=lerp(.029,.0095,day)+Firwood(eye)*.005;
    if(eye.z>3350)extinction=.004;
    [branch] if(fen>0)
    {
        float ground=1-smoothstep(-.2,3.5,p.y+.46*sin(.43*p.x+.27*p.z+_Time.y*.28));
        extinction+=fen*(.005+.024*ground);
    }
    extinction=lerp(extinction,.0033,Highlands(eye));
    extinction=lerp(extinction,.0041,Sunlands(eye));
    extinction=lerp(extinction,.0084,Hartwood(eye));
    // Clear air above the lake. Keep a denser layer below a high
    // lookout so ridgelines separate as the valley falls away.
    float altitudeBand=smoothstep(1430,1610,-eye.z)*smoothstep(84,151,eye.y);
    float highAir=smoothstep(49,147,p.y);
    extinction*=1-.316*altitudeBand*highAir;
    float height=1-.6*smoothstep(10,90,p.y-eye.y);
    return 1-exp(-max(0,d-7)*extinction*height);
}
// Broken cloud shadows open onto colder pools of sky light. Keep the
// pattern in world space across the joins in terrain, grass and masonry.
float3 StarWash(float3 p,float3 eye,float day)
{
    float3 wash=0;
    [branch] if(day!=1)
    {
        float2 v=p.xz-float2(.49,.98)*p.y+float2(.024,-.041)*_Time.y;
        float opening=.48+.33*cos(.24*v.x+.13*v.y)+.23*sin(.31*v.y-.071*v.x);
        float3 light=lerp(float3(.22,.37,.53),float3(.73,.32,.16),AbyssLight(eye));
          light=lerp(light,float3(.31,.59,.51),.45*_Ascended);
        wash=light*smoothstep(.3,.85,opening)*(1-day)*(1-BasinLight(eye));
    }
    return wash;
}
float4 _StellarCast,_StellarTint,_TempestCast,_TempestTint,_AbyssCast,_AbyssTint,_AbyssRing;
float4 _OrraCast,_OrraTint;
float _Thunder;
float4 _StormAt,_Bonfire,_Ember,_Element,_Hue;
// Project the moving shadow along the sun vector. The same footprint
// crosses the turf, petals, exposed rock and snow on the higher branches.
float CloudShadow(float3 p)
{
    float high=Highlands(p),transmission=1;
    [branch] if(high>0)
    {
        float2 q=p.xz+p.y*float2(1.25,-.85)+_Time.y*float2(.65,.28);
        float cover=.45*sin(q.x*.071-q.y*.034)+.34*cos(q.y*.115+.81*sin(q.x*.034));
        cover+=.21*sin(q.x*.174+q.y*.091);
        transmission=1-.316*high*smoothstep(.04,.84,cover);
    }
    return transmission;
}
float2 PulseWind(float3 p,float4 source)
{
    float3 v=p-source.xyz;
    float falloff=saturate(1-dot(v,v)*.041);
    return v.xz*falloff*falloff*saturate(source.w*.29);
}
float2 SpellGust(float3 p)
{
    float2 gust=0;
    [branch] if(any(float4(_OrraCast.w,_TempestCast.w,_AbyssCast.w,_Ember.w)))
        gust=PulseWind(p,_OrraCast)+PulseWind(p,_TempestCast)-PulseWind(p,_AbyssCast)+PulseWind(p,_Ember);
    return gust;
}
// The lit and shadow passes use identical foliage positions. Page 2
// contains sixteen small plants. Page 3 has the trailing moss on the right.
float3 BendLeaves(float3 p,float2 uv,float page)
{
    float phase=dot(p.xz,float2(.47,.68));
    float tip=abs(page-2)<.5?frac(uv.y*4):uv.y;
    float moss=step(2.5,page)*step(.5,uv.x);
    p.x+=tip*(.054+.073*moss)*sin(phase+_Time.y*(2.4-1.35*moss));
    p.y+=tip*.023*sin(phase+.38*p.y+_Time.y*1.7);
    p.xz+=tip*SpellGust(p)*.18;
    return p;
}
// Keep each roof, its halo and the reflected light in agreement while
// the bell is ringing, even after the projectile leaves the chamber.
float4 _EastChime,_WestChime,_EastStation,_WestStation;
float4 _EastLamp,_WestLamp;
float3 SignalColour(float3 p,float3 current)
{
    float4 bell=p.x>0?_EastChime:_WestChime;
    float pulse=1+.18*sin(5.1*_Time.y-p.y*.59);
    float4 lamp=p.x>0?_EastLamp:_WestLamp;
    current=lerp(current,lamp.rgb*(3.17*pulse),lamp.w*.86);
    return lerp(current,bell.rgb*(3.94*pulse),smoothstep(0,.82,bell.w));
}
float3 SignalPool(float3 p)
{
    float4 bell=p.x>0?_EastChime:_WestChime;
    float3 source=p.x>0?_EastStation.xyz:_WestStation.xyz;
    float2 d=p.xz-source.xz;
    float pool=saturate(1-dot(d,d)/64);
    float phase=length(d)*4.1-_Time.y*7.2;
    return bell.rgb*(bell.w*pool*pool*(.39+.14*cos(phase)));
}
float3 LocalSpellLight(float3 p)
{
    float3 d=p-_Ember.xyz;
    float3 e=p-_Element.xyz;
    float3 f=p-_Bonfire.xyz;
    float radial=length(f.xz)-1.06;
    float fire=_Bonfire.w*2.45/(1+radial*radial*3.8+(f.y-.4)*(f.y-.4)*2.7);
    float3 trail=p-_StellarCast.xyz;
    float3 star=_StellarTint.rgb*(_StellarCast.w/(1+dot(trail,trail)*1.4));
    float3 spark=p-_OrraCast.xyz;
    star+=_OrraTint.rgb*(_OrraCast.w/(1+dot(spark,spark)*1.4));
    float3 wind=p-_TempestCast.xyz,sky=p-_AbyssCast.xyz,rim=p-_AbyssRing.xyz;
    float bowl=dot(sky,sky);
    if(_AbyssRing.w>0)
    {
        float delta=length(rim.xz)-_AbyssRing.w;
        bowl=min(bowl,(delta*delta+rim.y*rim.y)*.4624);
    }
    star+=_TempestTint.rgb*(_TempestCast.w/(1+dot(wind,wind)*1.4));
    star+=_AbyssTint.rgb*(_AbyssCast.w/(1+bowl*1.4));
    return star+float3(1,.088,.014)*fire+float3(1,.139,.023)*_Ember.w/(1+dot(d,d)*.46)+_Hue.rgb*_Element.w/(1+dot(e,e)*1.5);
}
float4 _HearthGlow;
float3 FireLight(float3 p)
{
    // The idle view shades a large amount of cutout foliage. Most of
    // the time none of the seven local spell lights is active.
    float3 light=_Thunder*float3(.32,.36,.72);
    // Amber before kindling, cool afterwards. The signal is independent
    // of spell lights so casting never extinguishes a nearby flame.
    [branch] if(_HearthGlow.w!=0 && _WorldSpaceCameraPos.y<800 && _WorldSpaceCameraPos.z<3350)
    {
        float3 d=p-_HearthGlow.xyz;
        float r2=dot(d,d);
        float rim=saturate(1-r2/64);
        float falloff=rim*rim*(1-.88*Sunlight(_WorldSpaceCameraPos))/(1+.69*r2);
        float3 hue=_HearthGlow.w>0?float3(.15,.69,1):float3(1,.345,.093);
        light+=hue*(2.36*abs(_HearthGlow.w)*falloff);
    }
    [branch] if(any(float4(_StellarCast.w,_TempestCast.w,_AbyssCast.w,_OrraCast.w)) ||
                any(float3(_Bonfire.w,_Ember.w,_Element.w)))
        light+=LocalSpellLight(p);
    return light;
}
