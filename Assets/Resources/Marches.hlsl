float Exterior(float3 eye) { return smoothstep(9,38,-eye.z); }
float BasinLight(float3 p) {return smoothstep(229,271,-p.z);}
// A walk from the open northern sky, through the dark pass, to totality.
// Keep the turntable's neutral studio illumination independent of the map.
float AbyssLight(float3 p) { return smoothstep(141,175,-p.z)*(1-smoothstep(205,234,-p.z)); }
float Sunlight(float3 eye)
{
    if(eye.y>800)return 1;
    float valley=smoothstep(4,38,eye.x)*Exterior(eye)*(1-smoothstep(115,158,-eye.z));
    return lerp(valley,.62,BasinLight(eye));
}
float3 Horizon(float3 eye)
{
    float3 night=lerp(float3(.039,.067,.103),float3(.071,.044,.074),AbyssLight(eye));
    return lerp(lerp(night,float3(.52,.48,.39),Sunlight(eye)),float3(.57,.177,.074),BasinLight(eye));
}
// Broken cloud shadows open onto colder pools of sky light. Keep the
// pattern in world space across the joins in terrain, grass and masonry.
float3 StarWash(float3 p,float3 eye,float day)
{
    float2 v=p.xz-float2(.49,.98)*p.y+float2(.024,-.041)*_Time.y;
    float opening=.48+.33*cos(.24*v.x+.13*v.y)+.23*sin(.31*v.y-.071*v.x);
    float3 light=lerp(float3(.22,.37,.53),float3(.73,.32,.16),AbyssLight(eye));
    return light*smoothstep(.3,.85,opening)*(1-day)*(1-BasinLight(eye));
}
float4 _StellarCast,_StellarTint,_TempestCast,_TempestTint,_AbyssCast,_AbyssTint,_AbyssRing;
float _Thunder;
float4 _StormAt,_Bonfire,_Ember,_Element,_Hue;
float3 FireLight(float3 p)
{
    float3 d=p-_Ember.xyz;
    float3 e=p-_Element.xyz;
    float3 f=p-_Bonfire.xyz;
    float radial=length(f.xz)-1.06;
    float fire=_Bonfire.w*2.45/(1+radial*radial*3.8+(f.y-.4)*(f.y-.4)*2.7);
    float3 trail=p-_StellarCast.xyz;
    float3 star=_StellarTint.rgb*(_StellarCast.w/(1+dot(trail,trail)*1.4));
    float3 wind=p-_TempestCast.xyz,sky=p-_AbyssCast.xyz,rim=p-_AbyssRing.xyz;
    float bowl=dot(sky,sky);
    if(_AbyssRing.w>0)
    {
        float delta=length(rim.xz)-_AbyssRing.w;
        bowl=min(bowl,(delta*delta+rim.y*rim.y)*.4624);
    }
    star+=_TempestTint.rgb*(_TempestCast.w/(1+dot(wind,wind)*1.4));
    star+=_AbyssTint.rgb*(_AbyssCast.w/(1+bowl*1.4));
    return star+float3(1,.088,.014)*fire+_Thunder*float3(.32,.36,.72)+float3(1,.139,.023)*_Ember.w/(1+dot(d,d)*.46)+_Hue.rgb*_Element.w/(1+dot(e,e)*1.5);
}
