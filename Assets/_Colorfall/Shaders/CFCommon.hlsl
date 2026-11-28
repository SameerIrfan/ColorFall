#ifndef CF_COMMON_INCLUDED
#define CF_COMMON_INCLUDED

// Global restoration state (set by RestorationController):
//  _CF_RestoreCenter.xz : world position the colour wave starts from
//  _CF_RestoreRadius    : current radius of the restored area (negative = fully pale)
//  _CF_RestoreSoft      : width of the soft edge
float4 _CF_RestoreCenter;
float _CF_RestoreRadius;
float _CF_RestoreSoft;
// Ambient gradient (sky/equator/ground) for stylised lighting
float4 _CF_SkyColor;
float4 _CF_GroundColor;
float4 _CF_PaleTint;

float CF_Luma(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }

float CF_RestoreMask(float3 positionWS)
{
    float d = distance(positionWS.xz, _CF_RestoreCenter.xz);
    return saturate((_CF_RestoreRadius - d) / max(0.001, _CF_RestoreSoft));
}

// Pale porcelain version of a colour: desaturated, lifted toward cream.
float3 CF_Pale(float3 c)
{
    // Keep the shading and a hint of the original hue so the pale world still reads as a diorama.
    float l = CF_Luma(c);
    float3 tint = _CF_PaleTint.a > 0 ? _CF_PaleTint.rgb : float3(0.94, 0.93, 0.90);
    float3 muted = lerp(l.xxx, c, 0.28);
    return lerp(muted, muted * tint * 1.05, 0.5);
}

float3 CF_Ambient(float3 n)
{
    float3 sky = _CF_SkyColor.a > 0 ? _CF_SkyColor.rgb : float3(0.62, 0.66, 0.72);
    float3 ground = _CF_GroundColor.a > 0 ? _CF_GroundColor.rgb : float3(0.42, 0.38, 0.34);
    return lerp(ground, sky, saturate(n.y * 0.5 + 0.5));
}

#endif
