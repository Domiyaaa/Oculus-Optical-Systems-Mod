#ifndef PILOTVISION_HMD_FRAME_INCLUDED
#define PILOTVISION_HMD_FRAME_INCLUDED

// Window rect in quad UV space:
// xy = center, zw = half extents.
float4 _PilotVisionWindow;
float _PilotVisionAspect;
float _PilotVisionCornerRadius;
float _PilotVisionFeather;
float _PilotVisionWindowScale;
float _PilotVisionFrameStyle;
float _PilotVisionFrameAA;
float _PilotVisionSymbologyGlowIntensity;
float _PilotVisionSymbologyGlowRadius;
float _PilotVisionSymbologyGlowRadiusPx;
float _PilotVisionSymbologyGlowPower;
float _PilotVisionBootActive;
float _PilotVisionBootPhase;
float _PilotVisionBootPhaseProgress;
float _PilotVisionBootProgress;
float _PilotVisionBootFrameDraw;
float _PilotVisionBootScan;
float _PilotVisionBootGlowPulse;

float4 PilotVisionEffectiveWindow()
{
    float4 rect = _PilotVisionWindow;
    float scale = max(_PilotVisionWindowScale, 0.0001);
    rect.zw *= scale;
    return rect;
}

float PilotVisionRoundedRectSDF(float2 uv, float4 rect, float radius, float aspect)
{
    float2 p = (uv - rect.xy) / max(rect.zw, 0.00001);
    p.x *= aspect;

    float2 h = float2(aspect, 1.0);
    float r = min(max(radius, 0.0), min(h.x, h.y));
    float2 d = abs(p) - h + r;
    return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0) - r;
}

float PilotVisionWindowMask(float2 uv)
{
    float4 rect = PilotVisionEffectiveWindow();
    float sdf = PilotVisionRoundedRectSDF(
        uv,
        rect,
        _PilotVisionCornerRadius,
        _PilotVisionAspect);
    float feather = max(_PilotVisionFeather, 0.00001);
    return 1.0 - smoothstep(-feather, feather, sdf);
}

float2 PilotVisionFeedUV(float2 uv)
{
    float4 rect = PilotVisionEffectiveWindow();
    float2 windowMin = rect.xy - rect.zw;
    float2 windowSize = max(rect.zw * 2.0, 0.00001);
    return saturate((uv - windowMin) / windowSize);
}

float PilotVisionCubicOut(float t)
{
    t = saturate(t);
    float inv = 1.0 - t;
    return 1.0 - inv * inv * inv;
}

// Soft additive halo matching the game's Physical3D HUD glow composite:
// pow curve (optional), intensity scale, then soft compression so bright
// colors roll off instead of clipping.
float3 PilotVisionApplyGlow(float3 halo, float intensity, float power)
{
    halo = max(halo, 0.0);
    if (abs(power - 1.0) > 0.01)
    {
        halo = pow(halo, clamp(power, 0.75, 2.5));
    }

    halo *= max(intensity, 0.0);
    float peak = max(halo.r, max(halo.g, halo.b));
    if (peak > 0.001)
    {
        halo *= 1.0 / (1.0 + 0.35 * peak);
    }

    return halo;
}

float PilotVisionGlowFalloff(float dist, float radius)
{
    float r = max(radius, 0.0001);
    float n = saturate(dist / r);
    float f = 1.0 - n;
    return f * f * (3.0 - 2.0 * f);
}

float PilotVisionSdfBand(
    float insideDistance,
    float start,
    float end,
    float aa)
{
    float a = max(aa, 0.0001);
    return smoothstep(start - a, start + a, insideDistance) *
           (1.0 - smoothstep(end - a, end + a, insideDistance));
}

#endif // PILOTVISION_HMD_FRAME_INCLUDED
