#ifndef PILOTVISION_CLOUD_INCLUDED
#define PILOTVISION_CLOUD_INCLUDED

// Cloud-shaded ground cooling.
// Samples the game's main-light cloud shadow cookie at the ground world
// position reconstructed from the FLIR capture depth. No clouds are rendered
// by the feed camera; this is a read-only lookup of the game's own cookie.
sampler2D _PilotVisionCloudShadow;
float _PilotVisionCloudActive;
float _PilotVisionCloudStrength;
float _PilotVisionCloudCookieAlpha;
float4x4 _PilotVisionCloudWorldToLight;
float4 _PilotVisionCloudCookieOffsetSize;
float4 _PilotVisionFeedCamPos;
float4 _PilotVisionFeedCamRight;
float4 _PilotVisionFeedCamUp;
float4 _PilotVisionFeedCamForward;
float _PilotVisionFeedTanHalfFov;
float _PilotVisionFeedAspect;
float _PilotVisionFeedFarClip;

float PilotVisionSceneEyeDepth(float raw)
{
    return 1.0 /
        (_PilotVisionSceneZBufferParams.z * raw +
         _PilotVisionSceneZBufferParams.w);
}

float PilotVisionCloudColdWeightFromWorld(float3 worldPos)
{
    if (_PilotVisionCloudActive <= 0.001 ||
        _PilotVisionCloudStrength <= 0.0001)
    {
        return 0.0;
    }

    float3 lightPos = mul(
        _PilotVisionCloudWorldToLight,
        float4(worldPos, 1.0)).xyz;
    float2 cookieSize = max(
        _PilotVisionCloudCookieOffsetSize.zw,
        float2(0.001, 0.001));
    float2 cookieUV =
        (lightPos.xy - _PilotVisionCloudCookieOffsetSize.xy) /
        cookieSize + 0.5;
    if (cookieUV.x < 0.0 || cookieUV.x > 1.0 ||
        cookieUV.y < 0.0 || cookieUV.y > 1.0)
    {
        return 0.0;
    }

    float4 cookieSample = tex2Dlod(
        _PilotVisionCloudShadow,
        float4(cookieUV, 0.0, 0.0));
    float transmittance = saturate(
        lerp(cookieSample.r, cookieSample.a, _PilotVisionCloudCookieAlpha));
    float shade = saturate(1.0 - transmittance);
    return saturate(shade * max(_PilotVisionCloudStrength, 0.0));
}

// Combined ground cooling entry point shared by the feed and the AE meter.
// Uses one depth lookup and world-position reconstruction for the
// cloud-shadow cookie lookup. Returns the cold weight in the shared WHOT
// pre-tone domain.
float PilotVisionGroundColdWeight(float2 sceneUV)
{
    if (_PilotVisionVisionMode >= 1.5 ||
        _PilotVisionSceneDepthValid < 0.5)
    {
        return 0.0;
    }

    if (_PilotVisionCloudActive <= 0.001 ||
        _PilotVisionCloudStrength <= 0.0001)
    {
        return 0.0;
    }

    float raw = tex2Dlod(
        _PilotVisionSceneDepth,
        float4(sceneUV, 0.0, 0.0)).r;
    float eyeDepth = PilotVisionSceneEyeDepth(raw);
    float farClip = max(_PilotVisionFeedFarClip, 1.0);
    if (!(eyeDepth > 0.0) ||
        eyeDepth >= farClip * 0.999 ||
        eyeDepth > 500000.0)
    {
        return 0.0;
    }

    float2 ndc = sceneUV * 2.0 - 1.0;
    float2 viewXY = float2(
        ndc.x * _PilotVisionFeedTanHalfFov * _PilotVisionFeedAspect,
        ndc.y * _PilotVisionFeedTanHalfFov);
    float3 viewDir =
        _PilotVisionFeedCamForward.xyz +
        _PilotVisionFeedCamRight.xyz * viewXY.x +
        _PilotVisionFeedCamUp.xyz * viewXY.y;
    float3 worldPos =
        _PilotVisionFeedCamPos.xyz + viewDir * eyeDepth;
    return saturate(PilotVisionCloudColdWeightFromWorld(worldPos));
}

#endif
