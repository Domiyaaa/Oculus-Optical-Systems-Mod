#ifndef PILOTVISION_HMD_FRAME_INCLUDED
#define PILOTVISION_HMD_FRAME_INCLUDED

// Window rect in quad UV space:
// xy = center, zw = half extents.
float4 _PilotVisionWindow;
float _PilotVisionAspect;
float _PilotVisionCornerRadius;
float _PilotVisionFeather;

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
    float sdf = PilotVisionRoundedRectSDF(
        uv,
        _PilotVisionWindow,
        _PilotVisionCornerRadius,
        _PilotVisionAspect);
    float feather = max(_PilotVisionFeather, 0.00001);
    return 1.0 - smoothstep(-feather, feather, sdf);
}

float2 PilotVisionFeedUV(float2 uv)
{
    float2 windowMin = _PilotVisionWindow.xy - _PilotVisionWindow.zw;
    float2 windowSize = max(_PilotVisionWindow.zw * 2.0, 0.00001);
    return saturate((uv - windowMin) / windowSize);
}

#endif // PILOTVISION_HMD_FRAME_INCLUDED
