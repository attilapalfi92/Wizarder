float Exterior(float3 eye) { return smoothstep(9,38,-eye.z); }
float Sunlight(float3 eye) { return Exterior(eye)*smoothstep(-28,-3,eye.x); }
float3 Horizon(float3 eye)
{
    return lerp(float3(.074,.102,.119),float3(.52,.48,.39),Sunlight(eye));
}
float4 _Ember;
float3 FireLight(float3 p)
{
    float3 d=p-_Ember.xyz;
    return float3(1,.24,.043)*_Ember.w/(1+dot(d,d)*.46);
}
