#include "UnityCG.cginc"
float _Evening;
float _RiverTime;
float3 _SunDir;

float hash21(float2 p)
{
    float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
    q += dot(q,q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}
float mist(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f*f*(3-2*f);
    return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),
                lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
}
float3 fogColor()
{
    return lerp(float3(.83,.91,.98),float3(.81,.55,.64),_Evening);
}
float3 haze(float3 rgb, float3 p)
{
    float d = length(p - _WorldSpaceCameraPos.xyz) * lerp(.017,.015,_Evening);
    return lerp(fogColor(),rgb,exp(-d*d));
}
float4 displayColor(float3 rgb, float alpha)
{
    #ifndef UNITY_COLORSPACE_GAMMA
        rgb = GammaToLinearSpace(saturate(rgb));
    #endif
    return float4(rgb,alpha);
}
