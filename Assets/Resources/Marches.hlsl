float Exterior(float3 eye) { return smoothstep(9,38,-eye.z); }
float BasinLight(float3 p) {return smoothstep(229,271,-p.z);}
float Sunlight(float3 eye) { return lerp(Exterior(eye)*smoothstep(-28,-3,eye.x),.74,BasinLight(eye)); }
float3 Horizon(float3 eye)
{
    return lerp(lerp(float3(.074,.102,.119),float3(.52,.48,.39),Sunlight(eye)),float3(.68,.234,.099),BasinLight(eye));
}
float4 _StellarCast,_StellarTint;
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
    return star+float3(1,.088,.014)*fire+_Thunder*float3(.32,.36,.72)+float3(1,.139,.023)*_Ember.w/(1+dot(d,d)*.46)+_Hue.rgb*_Element.w/(1+dot(e,e)*1.5);
}
