// See-Through Airframe 1.7.0
Shader "SeeThroughAirframe/PilotVisionFeed"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _ZTest ("ZTest", Float) = 8
        _PilotVisionPanelTint ("Panel Tint", Color) = (1,1,1,1)
        _PilotVisionPanelOpacity ("Panel Opacity", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "DisableBatching" = "True"
        }

        Blend One OneMinusSrcAlpha
        ZWrite Off
        ZTest [_ZTest]
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"
            #include "HMDFrame.hlsl"

            #define PILOTVISION_TARGET_LIMIT 64
            #define PILOTVISION_TURRET_LIMIT 2
            #define PILOTVISION_PI 3.14159265

            sampler2D _MainTex;
            sampler2D _PilotVisionTargetTexture;

            float4 _PilotVisionPanelTint;
            float _PilotVisionPanelOpacity;
            float4 _PilotVisionOverlayColor;
            float _PilotVisionFlirActive;
            float _PilotVisionFlirIntensity;
            float _PilotVisionPolarity;
            float _PilotVisionGain;
            float _PilotVisionContrast;
            float _PilotVisionBrightness;
            float _PilotVisionGamma;
            float _PilotVisionNoise;
            float _PilotVisionScanlines;
            float _PilotVisionBlackLevel;
            float4 _PilotVisionFeedSize;
            float4 _PilotVisionDisplayPixels;
            float _PilotVisionArCanopyActive;
            float4 _PilotVisionPixelGrid;
            float _PilotVisionPixelSoftness;
            float _PilotVisionStartupMode;
            float _PilotVisionStartupProgress;
            float _PilotVisionStartupDirection;
            float _PilotVisionStartupSoftness;
            float _PilotVisionStartupBandCount;
            float _PilotVisionStartupLineThickness;
            float _PilotVisionStartupLineBrightness;
            float4 _PilotVisionStartupCenter;
            float _PilotVisionStartupGlitchIntensity;
            float _PilotVisionStartupGlitchFrequency;
            float _PilotVisionStartupBeamHeight;
            float _PilotVisionStartupBeamBrightness;
            float _PilotVisionNoiseReduction;
            float _PilotVisionExposure;
            float _PilotVisionManualGain;
            float _PilotVisionPerfMode;

            float4 _PilotVisionFrameColor;
            float _PilotVisionFrameBrightness;
            float _PilotVisionGlowBrightness;
            float _PilotVisionBorderWidth;
            float _PilotVisionGlowWidth;
            float _PilotVisionShadowWidth;
            float _PilotVisionShadowOpacity;
            float _PilotVisionFrameOpacity;

            float4 _PilotVisionTargets[PILOTVISION_TARGET_LIMIT];
            float4 _PilotVisionTargetMeta[PILOTVISION_TARGET_LIMIT];
            float _PilotVisionTargetCount;
            float4 _PilotVisionTargetColor;
            float _PilotVisionTargetOpacity;
            float _PilotVisionTargetLastKnownOpacity;
            float _PilotVisionTargetMarkerOpacity;
            float _PilotVisionTargetThickness;
            float _PilotVisionTargetStyle;
            float _PilotVisionTargetGap;
            float _PilotVisionTargetArmLength;
            float _PilotVisionTargetRotation;
            float _PilotVisionTargetUseTexture;
            float _PilotVisionTargetTextureUseColor;
            float _PilotVisionTargetTextureAspect;
            float4 _PilotVisionTargetContourColor;
            float _PilotVisionTargetContourActive;
            float _PilotVisionTargetContourThickness;
            float _PilotVisionTargetContourOpacity;
            float _PilotVisionTargetMaskFlipY;
            float _PilotVisionTargetMaskActive;
            float _PilotVisionTargetMaskFillOpacity;
            float _PilotVisionTargetMaskOutlineOpacity;
            float _PilotVisionTargetMaskOutlineThickness;
            float _PilotVisionTargetMaskDebug;
            float _PilotVisionTargetContourSmoothing;
            sampler2D _PilotVisionTargetMask;
            sampler2D _PilotVisionIrMask;
            float _PilotVisionIrMaskActive;
            float _PilotVisionIrMaskOpacity;
            float _PilotVisionIrMaskFlipY;
            float _PilotVisionIrMaskFeather;
            float _PilotVisionIrMaskGlow;
            float _PilotVisionIrMaskDebug;
            sampler2D _PilotVisionEffectMask;
            float _PilotVisionEffectMaskActive;
            float _PilotVisionEffectMaskOpacity;
            float _PilotVisionEffectMaskFlipY;
            float _PilotVisionEffectMaskFeather;
            float _PilotVisionEffectMaskGlow;
            float _PilotVisionZoom;
            float _PilotVisionVisionMode;
            float _PilotVisionHotEffects;
            float _PilotVisionLightAmpBloom;
            float _PilotVisionDigitalBlur;
            float _PilotVisionSensorDistortionActive;
            float _PilotVisionSensorDistortionStrength;
            float _PilotVisionSensorDistortionTime;
            float _PilotVisionSensorDistortionFrequency;
            float _PilotVisionSensorDistortionPixelSize;
            float _PilotVisionSensorDeadPixelActive;
            float _PilotVisionSensorDeadPixelCount;
            float _PilotVisionSensorDeadPixelSize;
            float _PilotVisionSensorDeadPixelSeed;
            float _PilotVisionSensorDeadPixelStyle;
            float _PilotVisionSensorDeadPixelOpacity;
            float4 _PilotVisionSensorDeadPixelColor;
            sampler2D _PilotVisionSensorDeadPixelMask;
            float4 _PilotVisionSensorDeadPixelMaskSize;

            float _PilotVisionTurretCount;
            float4 _PilotVisionTurretAim[PILOTVISION_TURRET_LIMIT];
            float4 _PilotVisionTurretMeta[PILOTVISION_TURRET_LIMIT];
            float4 _PilotVisionTurretAzLimits[PILOTVISION_TURRET_LIMIT];
            float4 _PilotVisionTurretElLimits[PILOTVISION_TURRET_LIMIT];
            float4 _PilotVisionTurretLimited[PILOTVISION_TURRET_LIMIT];
            float _PilotVisionTurretLayout;
            float4 _PilotVisionTurretBoxLabel;
            float4 _PilotVisionTurretBoxSize;
            float4 _PilotVisionTurretBoxMargin;
            float4 _PilotVisionTurretWindowPixels;
            float4 _PilotVisionTurretStyle;
            float4 _PilotVisionTurretFlags;
            float4 _PilotVisionTurretFlags2;
            float4 _PilotVisionTurretPrimaryColor;
            float4 _PilotVisionTurretSecondaryColor;
            float4 _PilotVisionTurretTextColor;
            float _PilotVisionTurretOpacity;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = UnityObjectToClipPos(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            float2 PilotVisionRotate(float2 p, float degrees)
            {
                float r = radians(degrees);
                float s = sin(r);
                float c = cos(r);
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            float PilotVisionRing(float value, float radius, float thickness, float aa)
            {
                return 1.0 - smoothstep(thickness, thickness + aa, abs(value - radius));
            }

            float PilotVisionProceduralShape(
                float2 p,
                float2 hp,
                float style,
                float thickness,
                float gap,
                float armLength,
                float aa)
            {
                float2 q = abs(p);
                float2 d = q - hp;

                if (style < 0.5)
                {
                    float cornerLength = max(min(hp.x, hp.y) * 0.65, thickness * 2.0);
                    float horizontal = (1.0 - smoothstep(thickness, thickness + aa, abs(d.y))) *
                                       (1.0 - smoothstep(cornerLength, cornerLength + aa, abs(d.x)));
                    float vertical = (1.0 - smoothstep(thickness, thickness + aa, abs(d.x))) *
                                     (1.0 - smoothstep(cornerLength, cornerLength + aa, abs(d.y)));
                    return saturate(horizontal + vertical);
                }

                if (style < 1.5)
                {
                    float boxSdf = length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
                    return 1.0 - smoothstep(thickness, thickness + aa, abs(boxSdf));
                }

                if (style < 2.5)
                {
                    float size = min(hp.x, hp.y);
                    float gapRadius = gap * size;
                    float arm = max(armLength, gap + thickness * 2.0) * size;
                    float horizontal = (1.0 - smoothstep(thickness, thickness + aa, abs(p.y))) *
                                       smoothstep(gapRadius, gapRadius + aa, abs(p.x)) *
                                       (1.0 - smoothstep(arm, arm + aa, abs(p.x)));
                    float vertical = (1.0 - smoothstep(thickness, thickness + aa, abs(p.x))) *
                                     smoothstep(gapRadius, gapRadius + aa, abs(p.y)) *
                                     (1.0 - smoothstep(arm, arm + aa, abs(p.y)));
                    return saturate(horizontal + vertical);
                }

                if (style < 3.5)
                {
                    float radius = min(hp.x, hp.y);
                    return PilotVisionRing(length(p), radius, thickness, aa);
                }

                if (style < 4.5)
                {
                    float size = min(hp.x, hp.y);
                    float diamond = (abs(p.x) / max(hp.x, 0.0001) +
                                     abs(p.y) / max(hp.y, 0.0001) - 1.0) * size;
                    return 1.0 - smoothstep(thickness, thickness + aa, abs(diamond));
                }

                if (style < 5.5)
                {
                    float size = min(hp.x, hp.y);
                    float slope = size / max(hp.x, 0.0001);
                    float lineY = size - abs(p.x) * slope;
                    float lineDistance = abs(p.y - lineY);
                    float mask = smoothstep(gap * size, gap * size + aa, p.y) *
                                 (1.0 - smoothstep(size, size + aa, p.y)) *
                                 (1.0 - smoothstep(hp.x, hp.x + aa, abs(p.x)));
                    return (1.0 - smoothstep(thickness, thickness + aa, lineDistance)) * mask;
                }

                if (style < 6.5)
                {
                    float radius = max(thickness * 3.0, min(hp.x, hp.y) * 0.14);
                    return 1.0 - smoothstep(radius, radius + aa, length(p));
                }

                return 0.0;
            }

            float PilotVisionLineMask(
                float2 p,
                float2 a,
                float2 b,
                float thickness)
            {
                float2 pa = p - a;
                float2 ba = b - a;
                float h = saturate(dot(pa, ba) / max(dot(ba, ba), 0.0001));
                float dist = length(pa - ba * h);
                float t = max(thickness, 0.25);
                return 1.0 - smoothstep(t, t + 1.0, dist);
            }

            float PilotVisionCircleMask(
                float2 p,
                float2 center,
                float radius,
                float thickness)
            {
                float t = max(thickness, 0.25);
                float dist = abs(length(p - center) - max(radius, 0.25));
                return 1.0 - smoothstep(t, t + 1.0, dist);
            }

            float PilotVisionGlyphStroke(
                float2 p,
                float2 topLeft,
                float2 size,
                float2 a,
                float2 b,
                float thickness)
            {
                float2 pa = float2(
                    topLeft.x + a.x * size.x,
                    topLeft.y - a.y * size.y);
                float2 pb = float2(
                    topLeft.x + b.x * size.x,
                    topLeft.y - b.y * size.y);
                return PilotVisionLineMask(p, pa, pb, thickness);
            }

            float PilotVisionDigitSegment(
                float2 p,
                float2 topLeft,
                float2 size,
                int segment,
                float thickness)
            {
                float left = 0.16;
                float right = 0.84;
                float top = 0.08;
                float middle = 0.5;
                float bottom = 0.92;
                float2 a = float2(left, top);
                float2 b = float2(right, top);

                if (segment == 1)
                {
                    a = float2(right, top);
                    b = float2(right, middle);
                }
                else if (segment == 2)
                {
                    a = float2(right, middle);
                    b = float2(right, bottom);
                }
                else if (segment == 3)
                {
                    a = float2(left, bottom);
                    b = float2(right, bottom);
                }
                else if (segment == 4)
                {
                    a = float2(left, middle);
                    b = float2(left, bottom);
                }
                else if (segment == 5)
                {
                    a = float2(left, top);
                    b = float2(left, middle);
                }
                else if (segment == 6)
                {
                    a = float2(left, middle);
                    b = float2(right, middle);
                }

                return PilotVisionGlyphStroke(p, topLeft, size, a, b, thickness);
            }

            float PilotVisionGlyphMaskAt(
                float2 p,
                float2 topLeft,
                float2 glyphSize,
                int glyph)
            {
                return 0.0;
#if 0
                float2 size = max(glyphSize, float2(1.0, 1.0));
                float thickness = max(1.35, size.y * 0.115);
                float mask = 0.0;

                if (glyph == 0)
                {
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 0, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 1, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 2, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 3, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 4, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 5, thickness));
                    return saturate(mask);
                }

                if (glyph == 1)
                {
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 1, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 2, thickness));
                    return saturate(mask);
                }

                if (glyph == 2)
                {
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 0, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 1, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 6, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 4, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 3, thickness));
                    return saturate(mask);
                }

                if (glyph == 3)
                {
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 0, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 1, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 6, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 2, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 3, thickness));
                    return saturate(mask);
                }

                if (glyph == 4)
                {
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 5, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 6, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 1, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 2, thickness));
                    return saturate(mask);
                }

                if (glyph == 5)
                {
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 0, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 5, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 6, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 2, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 3, thickness));
                    return saturate(mask);
                }

                if (glyph == 6)
                {
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 0, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 5, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 6, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 4, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 2, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 3, thickness));
                    return saturate(mask);
                }

                if (glyph == 7)
                {
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 0, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 1, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 2, thickness));
                    return saturate(mask);
                }

                if (glyph == 8)
                {
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 0, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 1, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 2, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 3, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 4, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 5, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 6, thickness));
                    return saturate(mask);
                }

                if (glyph == 9)
                {
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 0, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 1, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 2, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 3, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 5, thickness));
                    mask = max(mask, PilotVisionDigitSegment(p, topLeft, size, 6, thickness));
                    return saturate(mask);
                }

                if (glyph == 10)
                {
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.5), float2(0.84, 0.5), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.5, 0.2), float2(0.5, 0.8), thickness));
                    return saturate(mask);
                }

                if (glyph == 11)
                {
                    return PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.5), float2(0.84, 0.5), thickness);
                }

                if (glyph == 12)
                {
                    float2 center = float2(
                        topLeft.x + size.x * 0.5,
                        topLeft.y - size.y * 0.22);
                    return PilotVisionCircleMask(
                        p, center, size.x * 0.16, thickness * 0.85);
                }

                if (glyph == 13)
                {
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.16, 0.92), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.84, 0.92), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.84, 0.08), float2(0.84, 0.92), thickness));
                    return saturate(mask);
                }

                if (glyph == 14)
                {
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.5, 0.92), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.84, 0.08), float2(0.5, 0.92), thickness));
                    return saturate(mask);
                }

                if (glyph == 15)
                {
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.16, 0.92), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.92), float2(0.84, 0.92), thickness));
                    return saturate(mask);
                }

                if (glyph == 16)
                {
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.16, 0.92), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.84, 0.08), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.84, 0.08), float2(0.84, 0.46), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.46), float2(0.84, 0.46), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.58, 0.46), float2(0.84, 0.92), thickness));
                    return saturate(mask);
                }

                if (glyph == 17)
                {
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.92), float2(0.5, 0.08), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.84, 0.92), float2(0.5, 0.08), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.28, 0.58), float2(0.72, 0.58), thickness));
                    return saturate(mask);
                }

                if (glyph == 18)
                {
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.84, 0.08), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.84, 0.08), float2(0.16, 0.92), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.92), float2(0.84, 0.92), thickness));
                    return saturate(mask);
                }

                if (glyph == 19)
                {
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.16, 0.92), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.84, 0.08), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.5), float2(0.74, 0.5), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.92), float2(0.84, 0.92), thickness));
                    return saturate(mask);
                }

                if (glyph == 20)
                {
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.16, 0.92), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.84, 0.08), float2(0.84, 0.92), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.5, 0.55), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.84, 0.08), float2(0.5, 0.55), thickness));
                    return saturate(mask);
                }

                if (glyph == 21)
                {
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.84, 0.08), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.5, 0.08), float2(0.5, 0.92), thickness));
                    return saturate(mask);
                }

                if (glyph == 22)
                {
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.16, 0.92), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.08), float2(0.72, 0.08), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.72, 0.08), float2(0.84, 0.2), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.84, 0.2), float2(0.84, 0.8), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.72, 0.92), float2(0.84, 0.8), thickness));
                    mask = max(mask, PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.16, 0.92), float2(0.72, 0.92), thickness));
                    return saturate(mask);
                }

                if (glyph == 23)
                {
                    return PilotVisionGlyphStroke(
                        p, topLeft, size, float2(0.84, 0.08), float2(0.16, 0.92), thickness);
                }

                return 0.0;
#endif
            }

            float PilotVisionLabelMask(
                float2 p,
                float2 topLeft,
                float2 glyphSize,
                int labelGlyph,
                inout float cursorX)
            {
                if (labelGlyph < 0)
                {
                    return 0.0;
                }

                float mask = PilotVisionGlyphMaskAt(
                    p,
                    float2(topLeft.x + cursorX, topLeft.y),
                    glyphSize,
                    labelGlyph);
                cursorX += glyphSize.x;
                return mask;
            }

            float PilotVisionValueMask(
                float2 p,
                float2 topLeft,
                float2 glyphSize,
                float value,
                float signedValue,
                float degree,
                inout float cursorX)
            {
                float mask = 0.0;
                int rounded = (int)floor(abs(value) + 0.5);
                rounded = min(rounded, 999);

                if (signedValue > 0.5)
                {
                    int signGlyph = value < 0.0 && rounded != 0 ? 11 : 10;
                    mask = max(mask, PilotVisionGlyphMaskAt(
                        p,
                        float2(topLeft.x + cursorX, topLeft.y),
                        glyphSize,
                        signGlyph));
                    cursorX += glyphSize.x;
                }

                float roundedValue = (float)rounded;
                int hundreds = (int)floor(roundedValue * 0.01);
                int tens = (int)floor(roundedValue * 0.1) - hundreds * 10;
                int ones = rounded - (int)floor(roundedValue * 0.1) * 10;

                mask = max(mask, PilotVisionGlyphMaskAt(
                    p, float2(topLeft.x + cursorX, topLeft.y), glyphSize, hundreds));
                cursorX += glyphSize.x;
                mask = max(mask, PilotVisionGlyphMaskAt(
                    p, float2(topLeft.x + cursorX, topLeft.y), glyphSize, tens));
                cursorX += glyphSize.x;
                mask = max(mask, PilotVisionGlyphMaskAt(
                    p, float2(topLeft.x + cursorX, topLeft.y), glyphSize, ones));
                cursorX += glyphSize.x;

                if (degree > 0.5)
                {
                    mask = max(mask, PilotVisionGlyphMaskAt(
                        p,
                        float2(topLeft.x + cursorX, topLeft.y),
                        glyphSize,
                        12));
                    cursorX += glyphSize.x;
                }

                return mask;
            }

            float PilotVisionLimitMask(
                float2 p,
                float2 topLeft,
                float2 glyphSize,
                float minValue,
                float maxValue,
                float full360)
            {
                float cursorX = 0.0;
                float mask = 0.0;

                mask = max(mask, PilotVisionGlyphMaskAt(
                    p, float2(topLeft.x + cursorX, topLeft.y), glyphSize, 15));
                cursorX += glyphSize.x;
                mask = max(mask, PilotVisionGlyphMaskAt(
                    p, float2(topLeft.x + cursorX, topLeft.y), glyphSize, 20));
                cursorX += glyphSize.x;
                mask = max(mask, PilotVisionGlyphMaskAt(
                    p, float2(topLeft.x + cursorX, topLeft.y), glyphSize, 21));
                cursorX += glyphSize.x;
                cursorX += glyphSize.x;

                if (full360 > 0.5)
                {
                    mask = max(mask, PilotVisionValueMask(
                        p, topLeft, glyphSize, 360.0, 0.0, 1.0, cursorX));
                }
                else
                {
                    mask = max(mask, PilotVisionValueMask(
                        p, topLeft, glyphSize, minValue, 1.0, 1.0, cursorX));
                    mask = max(mask, PilotVisionGlyphMaskAt(
                        p, float2(topLeft.x + cursorX, topLeft.y), glyphSize, 23));
                    cursorX += glyphSize.x;
                    mask = max(mask, PilotVisionValueMask(
                        p, topLeft, glyphSize, maxValue, 1.0, 1.0, cursorX));
                }

                return mask;
            }

            float PilotVisionMap(
                float value,
                float minValue,
                float maxValue,
                float lo,
                float hi)
            {
                float range = maxValue - minValue;
                if (abs(range) < 0.0001)
                {
                    return (lo + hi) * 0.5;
                }

                return lo + saturate((value - minValue) / range) * (hi - lo);
            }

            float PilotVisionRectBorderMask(
                float2 p,
                float2 size,
                float thickness)
            {
                float2 d = min(p, size - p);
                float edge = min(d.x, d.y);
                float t = max(thickness, 0.25);
                return 1.0 - smoothstep(t, t + 1.0, edge);
            }

            float PilotVisionDotMask(
                float2 p,
                float2 center,
                float radius)
            {
                float r = max(radius, 0.5);
                return 1.0 - smoothstep(r, r + 1.0, length(p - center));
            }

            void PilotVisionComposite(
                inout float3 rgb,
                inout float alpha,
                float mask,
                float3 color)
            {
                mask = saturate(mask);
                rgb = color * mask + rgb * (1.0 - mask);
                alpha = mask + alpha * (1.0 - mask);
            }

            float PilotVisionLabeledLimitMask(
                float2 p,
                float2 topLeft,
                float2 glyphSize,
                int labelGlyph,
                float minValue,
                float maxValue,
                float full360)
            {
                float mask = PilotVisionGlyphMaskAt(
                    p,
                    topLeft,
                    glyphSize,
                    labelGlyph);
                mask = max(mask, PilotVisionLimitMask(
                    p,
                    float2(topLeft.x + glyphSize.x * 1.25, topLeft.y),
                    glyphSize,
                    minValue,
                    maxValue,
                    full360));
                return mask;
            }

            void PilotVisionDrawAzimuthGauge(
                float2 p,
                float gaugeY,
                float gaugeStart,
                float gaugeEnd,
                float azMin,
                float azMax,
                float full360,
                float aim,
                float3 color,
                float opacity,
                float thickness,
                float markerRadius,
                float tickHalf,
                float showFill,
                float showTicks,
                inout float3 outRgb,
                inout float outAlpha)
            {
                float baseMask = PilotVisionLineMask(
                    p,
                    float2(gaugeStart, gaugeY),
                    float2(gaugeEnd, gaugeY),
                    thickness * 0.75) * 0.45;
                PilotVisionComposite(outRgb, outAlpha, baseMask * opacity, color);

                float limitStart = PilotVisionMap(
                    azMin, azMin, azMax, gaugeStart, gaugeEnd);
                float limitEnd = PilotVisionMap(
                    azMax, azMin, azMax, gaugeStart, gaugeEnd);

                if (showFill > 0.5 && abs(limitEnd - limitStart) > 0.5)
                {
                    float fillMask = PilotVisionLineMask(
                        p,
                        float2(limitStart, gaugeY),
                        float2(limitEnd, gaugeY),
                        thickness * 3.0) * 0.18;
                    PilotVisionComposite(outRgb, outAlpha, fillMask * opacity, color);
                }

                float rangeMask = PilotVisionLineMask(
                    p,
                    float2(limitStart, gaugeY),
                    float2(limitEnd, gaugeY),
                    thickness) * 0.95;
                PilotVisionComposite(outRgb, outAlpha, rangeMask * opacity, color);

                if (showTicks > 0.5)
                {
                    float limitTick = max(
                        PilotVisionLineMask(
                            p,
                            float2(limitStart, gaugeY - tickHalf),
                            float2(limitStart, gaugeY + tickHalf),
                            thickness),
                        PilotVisionLineMask(
                            p,
                            float2(limitEnd, gaugeY - tickHalf),
                            float2(limitEnd, gaugeY + tickHalf),
                            thickness));
                    PilotVisionComposite(outRgb, outAlpha, limitTick * opacity, color);

                    if (full360 < 0.5 && azMin <= 0.0 && azMax >= 0.0)
                    {
                        float zeroX = PilotVisionMap(
                            0.0, azMin, azMax, gaugeStart, gaugeEnd);
                        float zeroTick = PilotVisionLineMask(
                            p,
                            float2(zeroX, gaugeY - tickHalf),
                            float2(zeroX, gaugeY + tickHalf),
                            thickness) * 0.8;
                        PilotVisionComposite(outRgb, outAlpha, zeroTick * opacity, color);
                    }
                }

                float markerX = PilotVisionMap(
                    aim,
                    azMin,
                    azMax,
                    gaugeStart,
                    gaugeEnd);
                float2 markerCenter = float2(markerX, gaugeY);
                float markerOutline = PilotVisionDotMask(
                    p,
                    markerCenter,
                    markerRadius + 2.0) * opacity;
                PilotVisionComposite(
                    outRgb,
                    outAlpha,
                    markerOutline,
                    float3(0.005, 0.02, 0.01));
                float marker = PilotVisionDotMask(
                    p,
                    markerCenter,
                    markerRadius) * opacity;
                PilotVisionComposite(outRgb, outAlpha, marker, color);
            }

            void PilotVisionDrawElevationGauge(
                float2 p,
                float gaugeX,
                float gaugeStart,
                float gaugeEnd,
                float elMin,
                float elMax,
                float aim,
                float3 color,
                float opacity,
                float thickness,
                float markerRadius,
                float tickHalf,
                float showFill,
                float showTicks,
                inout float3 outRgb,
                inout float outAlpha)
            {
                float baseMask = PilotVisionLineMask(
                    p,
                    float2(gaugeX, gaugeStart),
                    float2(gaugeX, gaugeEnd),
                    thickness * 0.75) * 0.45;
                PilotVisionComposite(outRgb, outAlpha, baseMask * opacity, color);

                float limitStart = PilotVisionMap(
                    elMin, elMin, elMax, gaugeStart, gaugeEnd);
                float limitEnd = PilotVisionMap(
                    elMax, elMin, elMax, gaugeStart, gaugeEnd);

                if (showFill > 0.5 && abs(limitEnd - limitStart) > 0.5)
                {
                    float fillMask = PilotVisionLineMask(
                        p,
                        float2(gaugeX, limitStart),
                        float2(gaugeX, limitEnd),
                        thickness * 3.0) * 0.18;
                    PilotVisionComposite(outRgb, outAlpha, fillMask * opacity, color);
                }

                float rangeMask = PilotVisionLineMask(
                    p,
                    float2(gaugeX, limitStart),
                    float2(gaugeX, limitEnd),
                    thickness) * 0.95;
                PilotVisionComposite(outRgb, outAlpha, rangeMask * opacity, color);

                if (showTicks > 0.5)
                {
                    float limitTick = max(
                        PilotVisionLineMask(
                            p,
                            float2(gaugeX - tickHalf, limitStart),
                            float2(gaugeX + tickHalf, limitStart),
                            thickness),
                        PilotVisionLineMask(
                            p,
                            float2(gaugeX - tickHalf, limitEnd),
                            float2(gaugeX + tickHalf, limitEnd),
                            thickness));
                    PilotVisionComposite(outRgb, outAlpha, limitTick * opacity, color);

                    if (elMin < 0.0 && elMax > 0.0)
                    {
                        float zeroY = PilotVisionMap(
                            0.0, elMin, elMax, gaugeStart, gaugeEnd);
                        float zeroTick = PilotVisionLineMask(
                            p,
                            float2(gaugeX - tickHalf, zeroY),
                            float2(gaugeX + tickHalf, zeroY),
                            thickness) * 0.8;
                        PilotVisionComposite(outRgb, outAlpha, zeroTick * opacity, color);
                    }
                }

                float markerY = PilotVisionMap(
                    aim,
                    elMin,
                    elMax,
                    gaugeStart,
                    gaugeEnd);
                float2 markerCenter = float2(gaugeX, markerY);
                float markerOutline = PilotVisionDotMask(
                    p,
                    markerCenter,
                    markerRadius + 2.0) * opacity;
                PilotVisionComposite(
                    outRgb,
                    outAlpha,
                    markerOutline,
                    float3(0.005, 0.02, 0.01));
                float marker = PilotVisionDotMask(
                    p,
                    markerCenter,
                    markerRadius) * opacity;
                PilotVisionComposite(outRgb, outAlpha, marker, color);
            }

            void PilotVisionDrawGunnerBox(
                float2 p,
                float2 size,
                int gunner,
                float windowMask,
                inout float3 outRgb,
                inout float outAlpha)
            {
                float inside = step(0.0, p.x) * step(p.x, size.x) *
                               step(0.0, p.y) * step(p.y, size.y);
                if (inside < 0.5 || gunner < 0 || gunner >= 2)
                {
                    return;
                }

                float opacity = _PilotVisionTurretOpacity * windowMask;
                float3 primary = _PilotVisionTurretPrimaryColor.rgb;
                float3 secondary = _PilotVisionTurretSecondaryColor.rgb;
                float3 textColor = _PilotVisionTurretTextColor.rgb;
                float3 gunnerColor = gunner == 0 ? primary : secondary;
                float thickness = max(_PilotVisionTurretStyle.x, 0.5);
                float markerRadius = max(_PilotVisionTurretStyle.y, 1.0);
                float glyphHeight = min(_PilotVisionTurretStyle.z, size.y * 0.11);
                float glyphWidth = min(
                    glyphHeight * 0.62,
                    max(2.0, (size.x - 16.0) / 12.0));
                glyphHeight = min(glyphHeight, glyphWidth / 0.62);
                float2 glyphSize = float2(glyphWidth, glyphHeight);
                float tickHalf = glyphHeight * 0.35;

                float background = inside * _PilotVisionTurretStyle.w * opacity;
                PilotVisionComposite(
                    outRgb,
                    outAlpha,
                    background,
                    float3(0.002, 0.008, 0.004));
                float border = PilotVisionRectBorderMask(p, size, thickness) * opacity;
                PilotVisionComposite(outRgb, outAlpha, border, primary);

                float topY = size.y - 6.0;
                if (_PilotVisionTurretFlags.x > 0.5)
                {
                    PilotVisionComposite(
                        outRgb,
                        outAlpha,
                        PilotVisionGlyphMaskAt(
                            p,
                            float2(8.0, topY),
                            glyphSize,
                            (int)_PilotVisionTurretMeta[gunner].x) * opacity,
                        gunnerColor);
                }

                float limitTop1 = topY - glyphHeight - 6.0;
                float limitTop2 = limitTop1 - glyphHeight - 2.0;
                float azMin = _PilotVisionTurretAzLimits[gunner].x;
                float azMax = _PilotVisionTurretAzLimits[gunner].y;
                float full = _PilotVisionTurretAzLimits[gunner].z;
                float elMin = _PilotVisionTurretElLimits[gunner].x;
                float elMax = _PilotVisionTurretElLimits[gunner].y;

                if (_PilotVisionTurretFlags.z > 0.5)
                {
                    float azLabel = PilotVisionGlyphMaskAt(
                        p, float2(8.0, limitTop1), glyphSize, 17);
                    azLabel = max(azLabel, PilotVisionGlyphMaskAt(
                        p, float2(8.0 + glyphWidth, limitTop1), glyphSize, 18));
                    azLabel = max(azLabel, PilotVisionLimitMask(
                        p,
                        float2(8.0 + glyphWidth * 2.6, limitTop1),
                        glyphSize,
                        azMin,
                        azMax,
                        full));
                    PilotVisionComposite(outRgb, outAlpha, azLabel * 0.9 * opacity, textColor);

                    float elLabel = PilotVisionGlyphMaskAt(
                        p, float2(8.0, limitTop2), glyphSize, 19);
                    elLabel = max(elLabel, PilotVisionGlyphMaskAt(
                        p, float2(8.0 + glyphWidth, limitTop2), glyphSize, 15));
                    elLabel = max(elLabel, PilotVisionLimitMask(
                        p,
                        float2(8.0 + glyphWidth * 2.6, limitTop2),
                        glyphSize,
                        elMin,
                        elMax,
                        0.0));
                    PilotVisionComposite(outRgb, outAlpha, elLabel * 0.9 * opacity, textColor);
                }

                float azGaugeY = size.y * 0.54;
                PilotVisionDrawAzimuthGauge(
                    p,
                    azGaugeY,
                    size.x * 0.10,
                    size.x * 0.90,
                    azMin,
                    azMax,
                    full,
                    _PilotVisionTurretAim[gunner].x,
                    gunnerColor,
                    opacity,
                    thickness,
                    markerRadius,
                    tickHalf,
                    _PilotVisionTurretFlags.w,
                    _PilotVisionTurretFlags2.x,
                    outRgb,
                    outAlpha);

                PilotVisionDrawElevationGauge(
                    p,
                    size.x * 0.84,
                    size.y * 0.24,
                    size.y * 0.44,
                    elMin,
                    elMax,
                    _PilotVisionTurretAim[gunner].y,
                    gunnerColor,
                    opacity,
                    thickness,
                    markerRadius,
                    tickHalf,
                    _PilotVisionTurretFlags.w,
                    _PilotVisionTurretFlags2.x,
                    outRgb,
                    outAlpha);

                if (_PilotVisionTurretFlags.y > 0.5)
                {
                    float row1 = 6.0 + glyphHeight;
                    float row2 = 6.0;
                    float cursorX = 0.0;
                    float azRow = PilotVisionGlyphMaskAt(
                        p, float2(8.0, row1), glyphSize, 17);
                    cursorX = glyphWidth * 1.25;
                    azRow = max(azRow, PilotVisionGlyphMaskAt(
                        p, float2(8.0 + glyphWidth, row1), glyphSize, 18));
                    cursorX = glyphWidth * 2.5;
                    azRow = max(azRow, PilotVisionValueMask(
                        p,
                        float2(8.0 + cursorX, row1),
                        glyphSize,
                        _PilotVisionTurretAim[gunner].x,
                        full > 0.5 ? 0.0 : 1.0,
                        1.0,
                        cursorX));
                    PilotVisionComposite(outRgb, outAlpha, azRow * opacity, textColor);

                    cursorX = 0.0;
                    float elRow = PilotVisionGlyphMaskAt(
                        p, float2(8.0, row2), glyphSize, 19);
                    elRow = max(elRow, PilotVisionGlyphMaskAt(
                        p, float2(8.0 + glyphWidth, row2), glyphSize, 15));
                    cursorX = glyphWidth * 2.5;
                    elRow = max(elRow, PilotVisionValueMask(
                        p,
                        float2(8.0 + cursorX, row2),
                        glyphSize,
                        _PilotVisionTurretAim[gunner].y,
                        1.0,
                        1.0,
                        cursorX));
                    PilotVisionComposite(outRgb, outAlpha, elRow * opacity, textColor);
                }
            }

            void PilotVisionDrawTurretBox(
                float2 p,
                float2 size,
                float isAzimuth,
                float windowMask,
                inout float3 outRgb,
                inout float outAlpha)
            {
                float inside = step(0.0, p.x) * step(p.x, size.x) *
                               step(0.0, p.y) * step(p.y, size.y);
                if (inside < 0.5)
                {
                    return;
                }

                float opacity = _PilotVisionTurretOpacity * windowMask;
                float3 primary = _PilotVisionTurretPrimaryColor.rgb;
                float3 secondary = _PilotVisionTurretSecondaryColor.rgb;
                float3 textColor = _PilotVisionTurretTextColor.rgb;
                float thickness = max(_PilotVisionTurretStyle.x, 0.5);
                float markerRadius = max(_PilotVisionTurretStyle.y, 1.0);
                float glyphHeight = min(_PilotVisionTurretStyle.z, size.y * 0.12);
                float glyphWidth = min(
                    glyphHeight * 0.62,
                    max(2.0, (size.x - 16.0) / 15.0));
                glyphHeight = min(glyphHeight, glyphWidth / 0.62);
                float2 glyphSize = float2(glyphWidth, glyphHeight);
                int count = (int)clamp(_PilotVisionTurretCount, 0.0, 2.0);

                float background = inside * _PilotVisionTurretStyle.w * opacity;
                PilotVisionComposite(
                    outRgb,
                    outAlpha,
                    background,
                    float3(0.002, 0.008, 0.004));

                float border = PilotVisionRectBorderMask(p, size, thickness) * opacity;
                PilotVisionComposite(outRgb, outAlpha, border, primary);

                if (_PilotVisionTurretFlags.x > 0.5)
                {
                    float topY = size.y - 6.0;
                    int labelCount = (int)clamp(_PilotVisionTurretBoxLabel.w, 0.0, 3.0);
                    float labelMask = 0.0;
                    if (labelCount > 0)
                    {
                        labelMask = max(labelMask, PilotVisionGlyphMaskAt(
                            p,
                            float2(8.0, topY),
                            glyphSize,
                            (int)_PilotVisionTurretBoxLabel.x));
                    }
                    if (labelCount > 1)
                    {
                        labelMask = max(labelMask, PilotVisionGlyphMaskAt(
                            p,
                            float2(8.0 + glyphWidth, topY),
                            glyphSize,
                            (int)_PilotVisionTurretBoxLabel.y));
                    }
                    if (labelCount > 2)
                    {
                        labelMask = max(labelMask, PilotVisionGlyphMaskAt(
                            p,
                            float2(8.0 + glyphWidth * 2.0, topY),
                            glyphSize,
                            (int)_PilotVisionTurretBoxLabel.z));
                    }
                    PilotVisionComposite(outRgb, outAlpha, labelMask * opacity, textColor);

                    float axisX = size.x - 8.0 - glyphWidth * 2.0;
                    float axisMask = 0.0;
                    if (isAzimuth > 0.5)
                    {
                        axisMask = max(axisMask, PilotVisionGlyphMaskAt(
                            p, float2(axisX, topY), glyphSize, 17));
                        axisMask = max(axisMask, PilotVisionGlyphMaskAt(
                            p, float2(axisX + glyphWidth, topY), glyphSize, 18));
                    }
                    else
                    {
                        axisMask = max(axisMask, PilotVisionGlyphMaskAt(
                            p, float2(axisX, topY), glyphSize, 19));
                        axisMask = max(axisMask, PilotVisionGlyphMaskAt(
                            p, float2(axisX + glyphWidth, topY), glyphSize, 15));
                    }
                    PilotVisionComposite(outRgb, outAlpha, axisMask * opacity, textColor);
                }

                float azMin = _PilotVisionTurretAzLimits[0].x;
                float azMax = _PilotVisionTurretAzLimits[0].y;
                float full360 = _PilotVisionTurretAzLimits[0].z;
                float elMin = _PilotVisionTurretElLimits[0].x;
                float elMax = _PilotVisionTurretElLimits[0].y;

                float limitTop = 6.0 + glyphHeight;
                float currentTop = _PilotVisionTurretFlags.z > 0.5
                    ? limitTop + glyphHeight + 4.0
                    : 6.0 + glyphHeight;
                float row0Top = currentTop + (count > 1 ? glyphHeight + 2.0 : 0.0);
                float row1Top = currentTop;

                if (isAzimuth > 0.5)
                {
                    if (_PilotVisionTurretLayout > 1.5 && count > 1)
                    {
                        for (int gi = 0; gi < PILOTVISION_TURRET_LIMIT; gi++)
                        {
                            if (gi >= count)
                            {
                                break;
                            }

                            float gaugeYI = size.y * 0.56 +
                                (gi == 0 ? -markerRadius * 2.2 : markerRadius * 2.2);
                            PilotVisionDrawAzimuthGauge(
                                p,
                                gaugeYI,
                                size.x * 0.10,
                                size.x * 0.90,
                                _PilotVisionTurretAzLimits[gi].x,
                                _PilotVisionTurretAzLimits[gi].y,
                                _PilotVisionTurretAzLimits[gi].z,
                                _PilotVisionTurretAim[gi].x,
                                gi == 0 ? primary : secondary,
                                opacity,
                                thickness,
                                markerRadius,
                                glyphHeight * 0.35,
                                _PilotVisionTurretFlags.w,
                                _PilotVisionTurretFlags2.x,
                                outRgb,
                                outAlpha);
                        }
                    }
                    else
                    {
                    float gaugeStart = size.x * 0.10;
                    float gaugeEnd = size.x * 0.90;
                    float gaugeY = size.y * 0.56;
                    float baseMask = PilotVisionLineMask(
                        p,
                        float2(gaugeStart, gaugeY),
                        float2(gaugeEnd, gaugeY),
                        thickness * 0.75) * 0.45;
                    PilotVisionComposite(outRgb, outAlpha, baseMask * opacity, primary);

                    float limitStart = PilotVisionMap(
                        azMin, azMin, azMax, gaugeStart, gaugeEnd);
                    float limitEnd = PilotVisionMap(
                        azMax, azMin, azMax, gaugeStart, gaugeEnd);

                    if (_PilotVisionTurretFlags.w > 0.5 &&
                        abs(limitEnd - limitStart) > 0.5)
                    {
                        float fillMask = PilotVisionLineMask(
                            p,
                            float2(limitStart, gaugeY),
                            float2(limitEnd, gaugeY),
                            thickness * 3.0) * 0.18;
                        PilotVisionComposite(outRgb, outAlpha, fillMask * opacity, primary);
                    }

                    float rangeMask = PilotVisionLineMask(
                        p,
                        float2(limitStart, gaugeY),
                        float2(limitEnd, gaugeY),
                        thickness) * 0.95;
                    PilotVisionComposite(outRgb, outAlpha, rangeMask * opacity, primary);

                    if (_PilotVisionTurretFlags2.x > 0.5)
                    {
                        float tickHalf = glyphHeight * 0.35;
                        float limitTick = max(
                            PilotVisionLineMask(
                                p,
                                float2(limitStart, gaugeY - tickHalf),
                                float2(limitStart, gaugeY + tickHalf),
                                thickness),
                            PilotVisionLineMask(
                                p,
                                float2(limitEnd, gaugeY - tickHalf),
                                float2(limitEnd, gaugeY + tickHalf),
                                thickness));
                        PilotVisionComposite(outRgb, outAlpha, limitTick * opacity, primary);

                        if (full360 < 0.5)
                        {
                            float zeroX = PilotVisionMap(
                                0.0, azMin, azMax, gaugeStart, gaugeEnd);
                            float zeroTick = PilotVisionLineMask(
                                p,
                                float2(zeroX, gaugeY - tickHalf),
                                float2(zeroX, gaugeY + tickHalf),
                                thickness) * 0.8;
                            PilotVisionComposite(outRgb, outAlpha, zeroTick * opacity, primary);
                        }
                    }

                    for (int i = 0; i < PILOTVISION_TURRET_LIMIT; i++)
                    {
                        if (i >= count)
                        {
                            break;
                        }

                        float markerX = PilotVisionMap(
                            _PilotVisionTurretAim[i].x,
                            azMin,
                            azMax,
                            gaugeStart,
                            gaugeEnd);
                        float offsetY = count > 1
                            ? ((i == 0) ? -markerRadius * 1.4 : markerRadius * 1.4)
                            : 0.0;
                        float3 markerColor = i == 0 ? primary : secondary;
                        float2 markerCenter = float2(markerX, gaugeY + offsetY);
                        float markerOutline = PilotVisionDotMask(
                            p,
                            markerCenter,
                            markerRadius + 2.0) * opacity;
                        PilotVisionComposite(
                            outRgb,
                            outAlpha,
                            markerOutline,
                            float3(0.005, 0.02, 0.01));
                        float marker = PilotVisionDotMask(
                            p,
                            markerCenter,
                            markerRadius) * opacity;
                        PilotVisionComposite(outRgb, outAlpha, marker, markerColor);
                    }
                    }

                    if (_PilotVisionTurretFlags.y > 0.5)
                    {
                        for (int i = 0; i < PILOTVISION_TURRET_LIMIT; i++)
                        {
                            if (i >= count)
                            {
                                break;
                            }

                            float rowTop = i == 0 ? row0Top : row1Top;
                            float cursorX = 0.0;
                            float rowMask = PilotVisionLabelMask(
                                p,
                                float2(8.0, rowTop),
                                glyphSize,
                                (int)_PilotVisionTurretMeta[i].x,
                                cursorX);
                            rowMask = max(rowMask, PilotVisionValueMask(
                                p,
                                float2(8.0, rowTop),
                                glyphSize,
                                _PilotVisionTurretAim[i].x,
                                _PilotVisionTurretAzLimits[i].z > 0.5 ? 0.0 : 1.0,
                                1.0,
                                cursorX));
                            float3 rowColor = textColor;
                            PilotVisionComposite(
                                outRgb, outAlpha, rowMask * opacity, rowColor);
                        }
                    }

                    if (_PilotVisionTurretFlags.z > 0.5)
                    {
                        if (count > 1)
                        {
                            float limitTop1 = size.y - 6.0 - glyphHeight - 6.0;
                            float limitTop2 = limitTop1 - glyphHeight - 2.0;
                            for (int i = 0; i < PILOTVISION_TURRET_LIMIT; i++)
                            {
                                if (i >= count)
                                {
                                    break;
                                }

                                float top = i == 0 ? limitTop1 : limitTop2;
                                float limitMask = PilotVisionLabeledLimitMask(
                                    p,
                                    float2(8.0, top),
                                    glyphSize,
                                    (int)_PilotVisionTurretMeta[i].x,
                                    _PilotVisionTurretAzLimits[i].x,
                                    _PilotVisionTurretAzLimits[i].y,
                                    _PilotVisionTurretAzLimits[i].z);
                                PilotVisionComposite(
                                    outRgb,
                                    outAlpha,
                                    limitMask * 0.85 * opacity,
                                    textColor);
                            }
                        }
                        else
                        {
                            float limitMask = PilotVisionLimitMask(
                                p,
                                float2(8.0, limitTop),
                                glyphSize,
                                azMin,
                                azMax,
                                full360);
                            PilotVisionComposite(
                                outRgb, outAlpha, limitMask * 0.8 * opacity, textColor);
                        }
                    }
                }
                else
                {
                    if (_PilotVisionTurretLayout > 1.5 && count > 1)
                    {
                        for (int gi = 0; gi < PILOTVISION_TURRET_LIMIT; gi++)
                        {
                            if (gi >= count)
                            {
                                break;
                            }

                            float gaugeXI = size.x * 0.50 +
                                (gi == 0 ? -markerRadius * 2.2 : markerRadius * 2.2);
                            PilotVisionDrawElevationGauge(
                                p,
                                gaugeXI,
                                size.y * 0.20,
                                size.y * 0.78,
                                _PilotVisionTurretElLimits[gi].x,
                                _PilotVisionTurretElLimits[gi].y,
                                _PilotVisionTurretAim[gi].y,
                                gi == 0 ? primary : secondary,
                                opacity,
                                thickness,
                                markerRadius,
                                glyphHeight * 0.35,
                                _PilotVisionTurretFlags.w,
                                _PilotVisionTurretFlags2.x,
                                outRgb,
                                outAlpha);
                        }
                    }
                    else
                    {
                    float gaugeX = size.x * 0.50;
                    float gaugeStart = size.y * 0.20;
                    float gaugeEnd = size.y * 0.78;
                    float baseMask = PilotVisionLineMask(
                        p,
                        float2(gaugeX, gaugeStart),
                        float2(gaugeX, gaugeEnd),
                        thickness * 0.75) * 0.45;
                    PilotVisionComposite(outRgb, outAlpha, baseMask * opacity, primary);

                    float limitStart = PilotVisionMap(
                        elMin, elMin, elMax, gaugeStart, gaugeEnd);
                    float limitEnd = PilotVisionMap(
                        elMax, elMin, elMax, gaugeStart, gaugeEnd);

                    if (_PilotVisionTurretFlags.w > 0.5 &&
                        abs(limitEnd - limitStart) > 0.5)
                    {
                        float fillMask = PilotVisionLineMask(
                            p,
                            float2(gaugeX, limitStart),
                            float2(gaugeX, limitEnd),
                            thickness * 3.0) * 0.18;
                        PilotVisionComposite(outRgb, outAlpha, fillMask * opacity, primary);
                    }

                    float rangeMask = PilotVisionLineMask(
                        p,
                        float2(gaugeX, limitStart),
                        float2(gaugeX, limitEnd),
                        thickness) * 0.95;
                    PilotVisionComposite(outRgb, outAlpha, rangeMask * opacity, primary);

                    if (_PilotVisionTurretFlags2.x > 0.5)
                    {
                        float tickHalf = glyphHeight * 0.35;
                        float limitTick = max(
                            PilotVisionLineMask(
                                p,
                                float2(gaugeX - tickHalf, limitStart),
                                float2(gaugeX + tickHalf, limitStart),
                                thickness),
                            PilotVisionLineMask(
                                p,
                                float2(gaugeX - tickHalf, limitEnd),
                                float2(gaugeX + tickHalf, limitEnd),
                                thickness));
                        PilotVisionComposite(outRgb, outAlpha, limitTick * opacity, primary);

                        if (elMin < 0.0 && elMax > 0.0)
                        {
                            float zeroY = PilotVisionMap(
                                0.0, elMin, elMax, gaugeStart, gaugeEnd);
                            float zeroTick = PilotVisionLineMask(
                                p,
                                float2(gaugeX - tickHalf, zeroY),
                                float2(gaugeX + tickHalf, zeroY),
                                thickness) * 0.8;
                            PilotVisionComposite(outRgb, outAlpha, zeroTick * opacity, primary);
                        }
                    }

                    for (int i = 0; i < PILOTVISION_TURRET_LIMIT; i++)
                    {
                        if (i >= count)
                        {
                            break;
                        }

                        float markerY = PilotVisionMap(
                            _PilotVisionTurretAim[i].y,
                            elMin,
                            elMax,
                            gaugeStart,
                            gaugeEnd);
                        float offsetX = count > 1
                            ? ((i == 0) ? -markerRadius * 1.4 : markerRadius * 1.4)
                            : 0.0;
                        float3 markerColor = i == 0 ? primary : secondary;
                        float2 markerCenter = float2(gaugeX + offsetX, markerY);
                        float markerOutline = PilotVisionDotMask(
                            p,
                            markerCenter,
                            markerRadius + 2.0) * opacity;
                        PilotVisionComposite(
                            outRgb,
                            outAlpha,
                            markerOutline,
                            float3(0.005, 0.02, 0.01));
                        float marker = PilotVisionDotMask(
                            p,
                            markerCenter,
                            markerRadius) * opacity;
                        PilotVisionComposite(outRgb, outAlpha, marker, markerColor);
                    }
                    }

                    if (_PilotVisionTurretFlags.y > 0.5)
                    {
                        for (int i = 0; i < PILOTVISION_TURRET_LIMIT; i++)
                        {
                            if (i >= count)
                            {
                                break;
                            }

                            float rowTop = i == 0 ? row0Top : row1Top;
                            float cursorX = 0.0;
                            float rowMask = PilotVisionLabelMask(
                                p,
                                float2(8.0, rowTop),
                                glyphSize,
                                (int)_PilotVisionTurretMeta[i].x,
                                cursorX);
                            rowMask = max(rowMask, PilotVisionValueMask(
                                p,
                                float2(8.0, rowTop),
                                glyphSize,
                                _PilotVisionTurretAim[i].y,
                                1.0,
                                1.0,
                                cursorX));
                            float3 rowColor = textColor;
                            PilotVisionComposite(
                                outRgb, outAlpha, rowMask * opacity, rowColor);
                        }
                    }

                    if (_PilotVisionTurretFlags.z > 0.5)
                    {
                        if (count > 1)
                        {
                            float limitTop1 = size.y - 6.0 - glyphHeight - 6.0;
                            float limitTop2 = limitTop1 - glyphHeight - 2.0;
                            for (int i = 0; i < PILOTVISION_TURRET_LIMIT; i++)
                            {
                                if (i >= count)
                                {
                                    break;
                                }

                                float top = i == 0 ? limitTop1 : limitTop2;
                                float limitMask = PilotVisionLabeledLimitMask(
                                    p,
                                    float2(8.0, top),
                                    glyphSize,
                                    (int)_PilotVisionTurretMeta[i].x,
                                    _PilotVisionTurretElLimits[i].x,
                                    _PilotVisionTurretElLimits[i].y,
                                    0.0);
                                PilotVisionComposite(
                                    outRgb,
                                    outAlpha,
                                    limitMask * 0.85 * opacity,
                                    textColor);
                            }
                        }
                        else
                        {
                            float limitMask = PilotVisionLimitMask(
                                p,
                                float2(8.0, limitTop),
                                glyphSize,
                                elMin,
                                elMax,
                                0.0);
                            PilotVisionComposite(
                                outRgb, outAlpha, limitMask * 0.8 * opacity, textColor);
                        }
                    }
                }

            }

            void PilotVisionTurretOverlay(
                float2 feedUV,
                float windowMask,
                inout float3 outRgb,
                inout float outAlpha)
            {
                if (_PilotVisionTurretOpacity <= 0.001 ||
                    _PilotVisionTurretCount < 0.5)
                {
                    return;
                }

                float2 windowPixels = max(
                    _PilotVisionTurretWindowPixels.xy,
                    float2(1.0, 1.0));
                float2 boxSize = max(
                    _PilotVisionTurretBoxSize.xy,
                    float2(1.0, 1.0));
                float2 margin = max(
                    _PilotVisionTurretBoxMargin.xy,
                    float2(0.0, 0.0));

                float2 azimuthMin = margin / windowPixels;
                float2 elevationMin = float2(
                    1.0 - (margin.x + boxSize.x) / windowPixels.x,
                    margin.y / windowPixels.y);

                int count = (int)clamp(_PilotVisionTurretCount, 0.0, 2.0);
                if (_PilotVisionTurretLayout > 0.5 &&
                    _PilotVisionTurretLayout < 1.5 &&
                    count > 1)
                {
                    PilotVisionDrawGunnerBox(
                        (feedUV - azimuthMin) * windowPixels,
                        boxSize,
                        0,
                        windowMask,
                        outRgb,
                        outAlpha);
                    PilotVisionDrawGunnerBox(
                        (feedUV - elevationMin) * windowPixels,
                        boxSize,
                        1,
                        windowMask,
                        outRgb,
                        outAlpha);
                }
                else
                {
                    PilotVisionDrawTurretBox(
                        (feedUV - azimuthMin) * windowPixels,
                        boxSize,
                        1.0,
                        windowMask,
                        outRgb,
                        outAlpha);
                    PilotVisionDrawTurretBox(
                        (feedUV - elevationMin) * windowPixels,
                        boxSize,
                        0.0,
                        windowMask,
                        outRgb,
                        outAlpha);
                }
            }

            float PilotVisionTargetMaskSample(float2 uv)
            {
                float center = tex2D(_PilotVisionTargetMask, uv).r;
                if (_PilotVisionPerfMode > 0.5)
                {
                    return center;
                }

                if (_PilotVisionTargetContourSmoothing <= 0.01)
                {
                    return center;
                }

                float2 texel = 1.0 / max(
                    _PilotVisionFeedSize.xy,
                    float2(1.0, 1.0));
                float2 offset = texel * _PilotVisionTargetContourSmoothing;
                float sum = center * 4.0;
                sum += tex2D(_PilotVisionTargetMask, uv + float2(offset.x, 0.0)).r;
                sum += tex2D(_PilotVisionTargetMask, uv + float2(-offset.x, 0.0)).r;
                sum += tex2D(_PilotVisionTargetMask, uv + float2(0.0, offset.y)).r;
                sum += tex2D(_PilotVisionTargetMask, uv + float2(0.0, -offset.y)).r;
                return saturate(sum / 8.0);
            }

            float PilotVisionTargetContour(float2 uv)
            {
                if (_PilotVisionTargetContourActive < 0.5 ||
                    _PilotVisionTargetContourOpacity <= 0.001)
                {
                    return 0.0;
                }

                if (_PilotVisionPerfMode > 0.5)
                {
                    return 0.0;
                }

                float2 maskUV = uv;
                if (_PilotVisionTargetMaskFlipY > 0.5)
                {
                    maskUV.y = 1.0 - maskUV.y;
                }

                float2 texel = 1.0 / max(
                    _PilotVisionFeedSize.xy,
                    float2(1.0, 1.0));
                float radius = max(_PilotVisionTargetContourThickness, 0.5);
                float2 offset = texel * radius;
                float center = PilotVisionTargetMaskSample(maskUV);
                float ring = 0.0;

                ring = max(ring, PilotVisionTargetMaskSample(maskUV + float2(offset.x, 0.0)));
                ring = max(ring, PilotVisionTargetMaskSample(maskUV + float2(offset.x, offset.y)));
                ring = max(ring, PilotVisionTargetMaskSample(maskUV + float2(0.0, offset.y)));
                ring = max(ring, PilotVisionTargetMaskSample(maskUV + float2(-offset.x, offset.y)));
                ring = max(ring, PilotVisionTargetMaskSample(maskUV + float2(-offset.x, 0.0)));
                ring = max(ring, PilotVisionTargetMaskSample(maskUV + float2(-offset.x, -offset.y)));
                ring = max(ring, PilotVisionTargetMaskSample(maskUV + float2(0.0, -offset.y)));
                ring = max(ring, PilotVisionTargetMaskSample(maskUV + float2(offset.x, -offset.y)));

                return saturate(ring - center) *
                       _PilotVisionTargetContourOpacity;
            }

            float2 PilotVisionSensorDistortUV(float2 uv)
            {
                if (_PilotVisionSensorDistortionActive < 0.5)
                {
                    return uv;
                }

                float t = _PilotVisionSensorDistortionTime *
                          max(_PilotVisionSensorDistortionFrequency, 0.5);
                float amp = max(_PilotVisionSensorDistortionStrength, 0.0);
                float2 warp = float2(
                    sin(uv.y * 23.0 + t * 1.7),
                    cos(uv.x * 19.0 + t * 1.3));
                warp += 0.5 * float2(
                    sin(uv.y * 9.0 - t * 1.1),
                    cos(uv.x * 11.0 + t * 0.9));
                float2 sway = float2(
                    sin(t * 0.63 + 1.7),
                    cos(t * 0.51 + 0.4));
                float2 warped = uv + (warp + sway * 0.65) * amp;

                // Quantize the warped feed into coarse blocks, then offset
                // each block slightly so the corrupted image visibly wobbles.
                float blockSize = max(
                    _PilotVisionSensorDistortionPixelSize,
                    2.0);
                float2 grid = max(
                    _PilotVisionFeedSize.xy / blockSize,
                    float2(1.0, 1.0));
                float2 block = floor(warped * grid);
                float2 blockWarp = float2(
                    sin(block.y * 1.37 + t * 1.9),
                    cos(block.x * 1.11 + t * 1.3));
                float2 pixelated =
                    (block + 0.5 + blockWarp * 0.35) / grid;
                float blend = smoothstep(
                    0.0,
                    1.0,
                    saturate(amp * 90.0));
                return saturate(lerp(uv, pixelated, blend));
            }

            uint PilotVisionDeadPixelHash(uint value)
            {
                value ^= value >> 16;
                value *= 0x7feb352du;
                value ^= value >> 15;
                value *= 0x846ca68bu;
                value ^= value >> 16;
                return value;
            }

            float PilotVisionSensorDeadPixelSize()
            {
                float size = max(_PilotVisionSensorDeadPixelSize, 1.0);
                float style = _PilotVisionSensorDeadPixelStyle;
                if (style > 1.5 && style < 2.5)
                {
                    // Cross needs a small footprint to keep its shape.
                    size = max(size, 3.0);
                }

                return size;
            }

            float PilotVisionSensorDeadPixel(float2 uv)
            {
                if (_PilotVisionArCanopyActive > 0.5 ||
                    _PilotVisionSensorDeadPixelActive < 0.5 ||
                    _PilotVisionSensorDeadPixelCount <= 0.01)
                {
                    return 0.0;
                }

                float2 maskSize = max(
                    _PilotVisionSensorDeadPixelMaskSize.xy,
                    float2(1.0, 1.0));
                float2 cell = floor(saturate(uv) * maskSize);
                float2 cellCenter = (cell + 0.5) / maskSize;
                float active = tex2D(
                    _PilotVisionSensorDeadPixelMask,
                    cellCenter).r;
                if (active < 0.5)
                {
                    return 0.0;
                }

                float style = _PilotVisionSensorDeadPixelStyle;
                float size = PilotVisionSensorDeadPixelSize();
                float2 deltaPixels =
                    (saturate(uv) - cellCenter) *
                    max(_PilotVisionDisplayPixels.xy, float2(1.0, 1.0));
                if (abs(deltaPixels.x) > size * 0.5 ||
                    abs(deltaPixels.y) > size * 0.5)
                {
                    return 0.0;
                }

                if (style < 0.5)
                {
                    return 1.0;
                }

                float2 local = deltaPixels / size + 0.5;
                uint seed = (uint)max(
                    _PilotVisionSensorDeadPixelSeed,
                    0.0);
                uint index =
                    (uint)cell.y * (uint)maskSize.x + (uint)cell.x;
                if (style < 1.5)
                {
                    uint subSize = max(1u, (uint)size);
                    uint localHash = PilotVisionDeadPixelHash(
                        seed ^ (index * 0x9e3779b9u));
                    uint2 subPick = uint2(
                        localHash % subSize,
                        PilotVisionDeadPixelHash(localHash) % subSize);
                    uint2 sub = min(
                        (uint2)floor(local * size),
                        uint2(subSize - 1u, subSize - 1u));
                    return all(sub == subPick) ? 1.0 : 0.0;
                }

                float2 centered = (local - 0.5) * size;
                return (abs(centered.x) <= 0.5 ||
                        abs(centered.y) <= 0.5)
                    ? 1.0
                    : 0.0;
            }

            float PilotVisionStartupHash(float2 p)
            {
                return frac(
                    sin(dot(p, float2(12.9898, 78.233))) *
                    43758.5453);
            }

            float PilotVisionStartupAxis(float2 uv)
            {
                float2 center = _PilotVisionStartupCenter.xy;
                float radius = saturate(length(uv - center) * 1.41421356);
                switch ((int)_PilotVisionStartupDirection)
                {
                    case 1:
                        return 1.0 - uv.y;
                    case 2:
                        return uv.x;
                    case 3:
                        return 1.0 - uv.x;
                    case 4:
                        return radius;
                    case 5:
                        return 1.0 - radius;
                    default:
                        return uv.y;
                }
            }

            void PilotVisionStartupMask(
                float2 uv,
                out float mask,
                out float glow)
            {
                mask = 1.0;
                glow = 0.0;
                float mode = _PilotVisionStartupMode;
                float progress = saturate(_PilotVisionStartupProgress);
                if (mode < 5.5 || progress >= 0.999)
                {
                    return;
                }

                float softness = max(_PilotVisionStartupSoftness, 0.001);
                float axis = PilotVisionStartupAxis(uv);
                if (mode < 7.5)
                {
                    float iris = saturate(length(
                        uv - _PilotVisionStartupCenter.xy) * 1.41421356);
                    if (mode > 6.5)
                    {
                        axis = iris;
                    }

                    mask = smoothstep(
                        axis - softness,
                        axis + softness,
                        progress);
                    glow = (1.0 - smoothstep(
                        0.0,
                        max(0.002, _PilotVisionStartupLineThickness),
                        abs(axis - progress))) *
                        max(0.0, _PilotVisionStartupLineBrightness);
                }
                else if (mode < 8.5)
                {
                    mask = smoothstep(
                        axis - softness,
                        axis + softness,
                        progress);
                }
                else if (mode < 9.5)
                {
                    float band = floor(
                        uv.y * max(1.0, _PilotVisionStartupGlitchFrequency));
                    float threshold = PilotVisionStartupHash(
                        float2(band, 1.0));
                    mask = smoothstep(
                        threshold - softness,
                        threshold + softness,
                        progress);
                }
                else if (mode < 10.5)
                {
                    float distance = saturate(abs(uv.y - 0.5) * 2.0);
                    mask = smoothstep(
                        distance - softness,
                        distance + softness,
                        progress);
                    glow = (1.0 - smoothstep(
                        0.0,
                        max(0.002, _PilotVisionStartupBeamHeight),
                        abs(distance - progress))) *
                        max(0.0, _PilotVisionStartupBeamBrightness);
                }
                else if (mode < 11.5)
                {
                    float bands = max(2.0, _PilotVisionStartupBandCount);
                    float band = floor(axis * bands);
                    float threshold = (band + 1.0) / (bands + 1.0);
                    mask = smoothstep(
                        threshold - softness,
                        threshold + softness,
                        progress);
                }
                else if (mode < 12.5)
                {
                    float2 cells = max(
                        _PilotVisionPixelGrid.xy,
                        float2(16.0, 16.0));
                    float threshold = PilotVisionStartupHash(
                        floor(uv * cells));
                    mask = smoothstep(
                        threshold - softness,
                        threshold + softness,
                        progress);
                }
                else if (mode < 13.5)
                {
                    // Radial Sweep: angular reveal around the startup center.
                    float2 delta = uv - _PilotVisionStartupCenter.xy;
                    float radius = saturate(length(delta) * 1.41421356);
                    float angle = atan2(delta.y, delta.x) / 6.2831853 + 0.5;
                    mask = smoothstep(
                        angle - softness,
                        angle + softness,
                        progress);
                    mask *= smoothstep(0.0, 0.08, radius);
                    glow = (1.0 - smoothstep(
                        0.0,
                        max(0.002, _PilotVisionStartupLineThickness),
                        abs(angle - progress))) *
                        max(0.0, _PilotVisionStartupLineBrightness) *
                        smoothstep(0.0, 0.08, radius);
                }
                else if (mode < 14.5)
                {
                    // Spiral Reveal: a rotating spiral wipes the feed in.
                    float2 delta = uv - _PilotVisionStartupCenter.xy;
                    float radius = saturate(length(delta) * 1.41421356);
                    float angle = atan2(delta.y, delta.x) / 6.2831853 + 0.5;
                    float turns = max(
                        1.0,
                        floor(_PilotVisionStartupBandCount * 0.25));
                    float spiral = frac(angle + radius * turns);
                    mask = smoothstep(
                        spiral - softness,
                        spiral + softness,
                        progress);
                    glow = (1.0 - smoothstep(
                        0.0,
                        max(0.002, _PilotVisionStartupLineThickness),
                        abs(spiral - progress))) *
                        max(0.0, _PilotVisionStartupLineBrightness) * 0.65;
                }
                else if (mode < 15.5)
                {
                    // Mosaic Dissolve: cells resolve in a stable random order.
                    float2 cells = max(
                        floor(_PilotVisionPixelGrid.xy * 0.5),
                        float2(16.0, 16.0));
                    float threshold = PilotVisionStartupHash(
                        floor(uv * cells));
                    mask = smoothstep(
                        threshold - softness,
                        threshold + softness,
                        progress);
                    glow = (1.0 - smoothstep(
                        0.0,
                        max(0.02, _PilotVisionStartupLineThickness * 2.0),
                        abs(threshold - progress))) *
                        max(0.0, _PilotVisionStartupLineBrightness) * 0.25;
                }
                else if (mode < 16.5)
                {
                    // Scan Sweep: bright sweep bar with a short trailing glow.
                    mask = smoothstep(
                        axis - softness,
                        axis + softness,
                        progress);
                    float trail = saturate(
                        (progress - axis) / max(softness * 3.0, 0.04));
                    glow = (1.0 - smoothstep(
                        0.0,
                        max(0.002, _PilotVisionStartupLineThickness),
                        abs(axis - progress))) *
                        max(0.0, _PilotVisionStartupLineBrightness);
                    glow += trail * 0.08 *
                        max(0.0, _PilotVisionStartupLineBrightness);
                }
                else if (mode < 17.5)
                {
                    // Hologram: flickering scan bands resolve into the feed.
                    float reveal = smoothstep(
                        axis - softness,
                        axis + softness,
                        progress);
                    float scan = 0.5 + 0.5 * sin(
                        (uv.y + _Time.y * 0.12) * 90.0);
                    float flicker = 0.72 + 0.28 * scan;
                    mask = saturate(reveal * lerp(flicker, 1.0, progress));
                    glow = (1.0 - smoothstep(
                        0.0,
                        max(0.002, _PilotVisionStartupLineThickness),
                        abs(axis - progress))) *
                        max(0.0, _PilotVisionStartupLineBrightness);
                    glow += scan * 0.04;
                }
                else if (mode < 18.5)
                {
                    // Block Wipe: direction-aware blocks reveal in order.
                    float2 cells = max(
                        floor(_PilotVisionPixelGrid.xy / 4.0),
                        float2(8.0, 8.0));
                    float2 snapped = (floor(uv * cells) + 0.5) / cells;
                    float blockAxis = PilotVisionStartupAxis(snapped);
                    mask = smoothstep(
                        blockAxis - softness,
                        blockAxis + softness,
                        progress);
                }
                else if (mode < 20.5)
                {
                    // Blinds Static: banded blinds combined with a random
                    // static pixel resolve.
                    float bands = max(2.0, _PilotVisionStartupBandCount);
                    float band = floor(axis * bands);
                    float threshold = (band + 1.0) / (bands + 1.0);
                    float blindsMask = smoothstep(
                        threshold - softness,
                        threshold + softness,
                        progress);
                    float2 cells = max(
                        _PilotVisionPixelGrid.xy,
                        float2(16.0, 16.0));
                    float2 cell = floor(uv * cells);
                    float noise = PilotVisionStartupHash(cell);
                    float staticMask = smoothstep(
                        noise - softness,
                        noise + softness,
                        progress);
                    mask = blindsMask * staticMask;
                    float sparkle = step(0.985, noise) *
                        saturate(1.0 - progress);
                    glow = sparkle * 0.35 *
                        max(0.0, _PilotVisionStartupLineBrightness);
                }
                else
                {
                    mask = smoothstep(
                        axis - softness,
                        axis + softness,
                        progress);
                }
            }

            float2 PilotVisionStartupSceneUV(
                float2 rawUV,
                float2 feedUV)
            {
                float2 sceneUV = feedUV;
                if (_PilotVisionPixelGrid.x > 0.5 &&
                    _PilotVisionPixelGrid.y > 0.5)
                {
                    sceneUV =
                        (floor(feedUV * _PilotVisionPixelGrid.xy) + 0.5) /
                        _PilotVisionPixelGrid.xy;
                }

                float progress = saturate(_PilotVisionStartupProgress);
                if (progress >= 0.999)
                {
                    return saturate(sceneUV);
                }

                float mode = _PilotVisionStartupMode;
                if (mode > 8.5 && mode < 9.5)
                {
                    float band = floor(
                        rawUV.y *
                        max(1.0, _PilotVisionStartupGlitchFrequency));
                    float glitch = PilotVisionStartupHash(
                        float2(band, floor(_Time.y * 24.0)));
                    sceneUV.x +=
                        (glitch - 0.5) * 2.0 *
                        _PilotVisionStartupGlitchIntensity *
                        (1.0 - progress);
                }
                else if (mode > 9.5 && mode < 10.5)
                {
                    float scale = max(0.01, progress);
                    sceneUV.y = 0.5 + (rawUV.y - 0.5) / scale;
                }
                else if (mode > 14.5 && mode < 15.5)
                {
                    float2 cells = max(
                        floor(_PilotVisionPixelGrid.xy * 0.5),
                        float2(16.0, 16.0));
                    sceneUV =
                        (floor(rawUV * cells) + 0.5) / cells;
                }

                return saturate(sceneUV);
            }

            void PilotVisionIrSilhouette(
                float2 uv,
                out float core,
                out float edge)
            {
                core = 0.0;
                edge = 0.0;
                if (_PilotVisionIrMaskActive < 0.5)
                {
                    return;
                }

                float2 maskUV = uv;
                if (_PilotVisionIrMaskFlipY > 0.5)
                {
                    maskUV.y = 1.0 - maskUV.y;
                }

                float2 texel = 1.0 / max(
                    _PilotVisionFeedSize.xy,
                    float2(1.0, 1.0));
                float2 offset = texel *
                    max(_PilotVisionIrMaskFeather, 0.5);
                float2 mask;
                if (_PilotVisionPerfMode > 0.5)
                {
                    mask = tex2D(_PilotVisionIrMask, maskUV).rg * 0.36;
                    mask += tex2D(_PilotVisionIrMask, maskUV + float2(offset.x, 0.0)).rg * 0.16;
                    mask += tex2D(_PilotVisionIrMask, maskUV - float2(offset.x, 0.0)).rg * 0.16;
                    mask += tex2D(_PilotVisionIrMask, maskUV + float2(0.0, offset.y)).rg * 0.16;
                    mask += tex2D(_PilotVisionIrMask, maskUV - float2(0.0, offset.y)).rg * 0.16;
                }
                else
                {
                    mask = tex2D(_PilotVisionIrMask, maskUV).rg * 0.28;
                    mask += tex2D(_PilotVisionIrMask, maskUV + float2(offset.x, 0.0)).rg * 0.09;
                    mask += tex2D(_PilotVisionIrMask, maskUV - float2(offset.x, 0.0)).rg * 0.09;
                    mask += tex2D(_PilotVisionIrMask, maskUV + float2(0.0, offset.y)).rg * 0.09;
                    mask += tex2D(_PilotVisionIrMask, maskUV - float2(0.0, offset.y)).rg * 0.09;
                    mask += tex2D(_PilotVisionIrMask, maskUV + offset).rg * 0.09;
                    mask += tex2D(_PilotVisionIrMask, maskUV - offset).rg * 0.09;
                    mask += tex2D(_PilotVisionIrMask, maskUV + float2(offset.x, -offset.y)).rg * 0.09;
                    mask += tex2D(_PilotVisionIrMask, maskUV + float2(-offset.x, offset.y)).rg * 0.09;
                }

                mask = saturate(mask);
                float shapeCore = smoothstep(0.42, 0.58, mask.g);
                core = saturate(mask.r) * shapeCore;
                edge = saturate(mask.g) *
                       (1.0 - shapeCore) *
                       max(saturate(_PilotVisionIrMaskGlow), 0.85);
            }

            void PilotVisionEffectMaskSample(
                float2 uv,
                out float hot,
                out float cold)
            {
                hot = 0.0;
                cold = 0.0;
                if (_PilotVisionEffectMaskActive < 0.5)
                {
                    return;
                }

                float2 maskUV = uv;
                if (_PilotVisionEffectMaskFlipY > 0.5)
                {
                    maskUV.y = 1.0 - maskUV.y;
                }

                float2 texel = 1.0 / max(
                    _PilotVisionFeedSize.xy,
                    float2(1.0, 1.0));
                float2 offset = texel *
                    max(_PilotVisionEffectMaskFeather, 0.5);
                float2 mask;
                if (_PilotVisionPerfMode > 1.5)
                {
                    mask = tex2D(_PilotVisionEffectMask, maskUV).rg;
                }
                else if (_PilotVisionPerfMode > 0.5)
                {
                    mask = tex2D(_PilotVisionEffectMask, maskUV).rg * 0.36;
                    mask += tex2D(_PilotVisionEffectMask, maskUV + float2(offset.x, 0.0)).rg * 0.16;
                    mask += tex2D(_PilotVisionEffectMask, maskUV - float2(offset.x, 0.0)).rg * 0.16;
                    mask += tex2D(_PilotVisionEffectMask, maskUV + float2(0.0, offset.y)).rg * 0.16;
                    mask += tex2D(_PilotVisionEffectMask, maskUV - float2(0.0, offset.y)).rg * 0.16;
                }
                else
                {
                    mask = tex2D(_PilotVisionEffectMask, maskUV).rg * 0.28;
                    mask += tex2D(_PilotVisionEffectMask, maskUV + float2(offset.x, 0.0)).rg * 0.09;
                    mask += tex2D(_PilotVisionEffectMask, maskUV - float2(offset.x, 0.0)).rg * 0.09;
                    mask += tex2D(_PilotVisionEffectMask, maskUV + float2(0.0, offset.y)).rg * 0.09;
                    mask += tex2D(_PilotVisionEffectMask, maskUV - float2(0.0, offset.y)).rg * 0.09;
                    mask += tex2D(_PilotVisionEffectMask, maskUV + offset).rg * 0.09;
                    mask += tex2D(_PilotVisionEffectMask, maskUV - offset).rg * 0.09;
                    mask += tex2D(_PilotVisionEffectMask, maskUV + float2(offset.x, -offset.y)).rg * 0.09;
                    mask += tex2D(_PilotVisionEffectMask, maskUV + float2(-offset.x, offset.y)).rg * 0.09;
                }

                mask = saturate(mask);
                float glow = max(
                    saturate(_PilotVisionEffectMaskGlow),
                    0.85);
                hot = saturate(mask.r) * glow;
                cold = saturate(mask.g) * glow;
            }

            void PilotVisionTargetFill(
                float2 uv,
                out float fill,
                out float outline)
            {
                fill = 0.0;
                outline = 0.0;
                if (_PilotVisionTargetMaskActive < 0.5)
                {
                    return;
                }

                float2 maskUV = uv;
                if (_PilotVisionTargetMaskFlipY > 0.5)
                {
                    maskUV.y = 1.0 - maskUV.y;
                }

                float2 texel = 1.0 / max(
                    _PilotVisionFeedSize.xy,
                    float2(1.0, 1.0));
                float centerR = tex2D(
                    _PilotVisionTargetMask,
                    maskUV).r;
                float centerG = tex2D(
                    _PilotVisionTargetMask,
                    maskUV).g;
                fill = smoothstep(0.45, 0.55, centerR);

                float thickness = max(
                    _PilotVisionTargetMaskOutlineThickness,
                    1.0);
                float2 offset = texel * thickness;
                float ring = 0.0;
                ring = max(ring, tex2D(_PilotVisionTargetMask, maskUV + float2(offset.x, 0.0)).g);
                ring = max(ring, tex2D(_PilotVisionTargetMask, maskUV - float2(offset.x, 0.0)).g);
                ring = max(ring, tex2D(_PilotVisionTargetMask, maskUV + float2(0.0, offset.y)).g);
                ring = max(ring, tex2D(_PilotVisionTargetMask, maskUV - float2(0.0, offset.y)).g);
                ring = max(ring, tex2D(_PilotVisionTargetMask, maskUV + offset).g);
                ring = max(ring, tex2D(_PilotVisionTargetMask, maskUV - offset).g);
                ring = max(ring, tex2D(_PilotVisionTargetMask, maskUV + float2(offset.x, -offset.y)).g);
                ring = max(ring, tex2D(_PilotVisionTargetMask, maskUV + float2(-offset.x, offset.y)).g);
                outline = saturate(ring - centerG);
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;

                // Large-HMD fast path. The HMD keeps a fixed angular size, so
                // cockpit zoom can grow its screen coverage to nearly the full
                // viewport. At that point the full feed shader (frame glow,
                // shadow, noise, scanlines, dead pixels, target/turret
                // overlays) becomes fill-rate bound. Keep the CCTV/
                // Light Amp palette and rounded window, but drop the optional
                // per-pixel effects while the projected HMD is large.
                if (_PilotVisionPerfMode > 1.5)
                {
                    float fastWindowMask = PilotVisionWindowMask(uv);
                    if (fastWindowMask <= 0.0001 ||
                        _PilotVisionFlirActive <= 0.0001)
                    {
                        discard;
                    }

                    float2 fastRawFeedUV = PilotVisionFeedUV(uv);
                    float2 fastFeedUV = PilotVisionSensorDistortUV(
                        fastRawFeedUV);
                    fastFeedUV = PilotVisionStartupSceneUV(
                        fastRawFeedUV,
                        fastFeedUV);
                    float4 fastSample = tex2D(_MainTex, fastFeedUV);
                    float3 fastScene = fastSample.rgb;
                    float fastCoverage = saturate(fastSample.a);
                    float fastPeak = max(
                        fastScene.r,
                        max(fastScene.g, fastScene.b));
                    float fastMin = min(
                        fastScene.r,
                        min(fastScene.g, fastScene.b));
                    float fastSaturation = (fastPeak - fastMin) /
                        max(fastPeak, 0.001);
                    float fastSky =
                        1.0 - smoothstep(0.0, 0.01, fastPeak);
                    float fastMaskHot;
                    float fastMaskCold;
                    PilotVisionEffectMaskSample(
                        fastFeedUV,
                        fastMaskHot,
                        fastMaskCold);
                    float fastEffect;
                    float fastColdEffect;
                    if (_PilotVisionEffectMaskActive > 0.5)
                    {
                        fastEffect = fastMaskHot *
                            _PilotVisionEffectMaskOpacity;
                        fastColdEffect = fastMaskCold *
                            _PilotVisionEffectMaskOpacity;
                    }
                    else
                    {
                        fastEffect = max(
                            (1.0 - fastCoverage) *
                            smoothstep(0.005, 0.08, fastPeak),
                            smoothstep(0.65, 0.95, fastPeak) *
                            smoothstep(0.25, 0.65, fastSaturation));
                        fastColdEffect = 0.0;
                    }
                    fastEffect *= _PilotVisionHotEffects;
                    fastEffect *= (1.0 - fastSky);
                    fastColdEffect *= _PilotVisionHotEffects;
                    fastColdEffect *= (1.0 - fastSky);
                    fastScene *= max(_PilotVisionExposure, 0.01);
                    float fastLuma = dot(
                        fastScene,
                        float3(0.299, 0.587, 0.114));
                    float fastSignal = saturate(
                        fastLuma * _PilotVisionContrast * _PilotVisionGain +
                        _PilotVisionBrightness);
                    fastSignal = pow(
                        fastSignal,
                        max(_PilotVisionGamma, 0.01));

                    float3 fastPalette;
                    if (_PilotVisionVisionMode < 1.5)
                    {
                        fastSignal = lerp(
                            fastSignal,
                            1.0 - fastSignal,
                            saturate(_PilotVisionPolarity));
                        fastPalette = lerp(
                            _PilotVisionOverlayColor.rgb *
                                max(_PilotVisionBlackLevel, 0.0),
                            _PilotVisionOverlayColor.rgb,
                            fastSignal);
                        fastPalette *= max(_PilotVisionFlirIntensity, 0.0);
                    }
                    else if (_PilotVisionVisionMode < 2.5)
                    {
                        float3 fastCctv = saturate(
                            fastScene * _PilotVisionContrast *
                                _PilotVisionGain +
                            _PilotVisionBrightness);
                        fastCctv = pow(
                            fastCctv,
                            max(_PilotVisionGamma, 0.01));
                        fastPalette = fastCctv *
                            _PilotVisionOverlayColor.rgb *
                            max(_PilotVisionFlirIntensity, 0.0);
                        fastPalette = max(
                            fastPalette,
                            _PilotVisionOverlayColor.rgb *
                                max(_PilotVisionBlackLevel, 0.0));
                    }
                    else
                    {
                        float3 fastAmp = saturate(
                            fastScene * _PilotVisionContrast *
                                _PilotVisionGain +
                            _PilotVisionBrightness);
                        fastAmp = pow(
                            fastAmp,
                            max(_PilotVisionGamma, 0.01));
                        fastPalette = fastAmp *
                            _PilotVisionOverlayColor.rgb *
                            max(_PilotVisionFlirIntensity, 0.0);
                        fastPalette = max(
                            fastPalette,
                            _PilotVisionOverlayColor.rgb *
                                max(_PilotVisionBlackLevel, 0.0));
                    }

                    fastPalette = max(fastPalette, 0.0);
                    fastPalette *= max(_PilotVisionManualGain, 0.0001);
                    if (fastSky > 0.5)
                    {
                        fastPalette = lerp(
                            float3(0.0, 0.0, 0.0),
                            float3(1.0, 1.0, 1.0),
                            saturate(_PilotVisionPolarity));
                    }

                    if (_PilotVisionVisionMode < 1.5)
                    {
                        float3 fastHotColor = lerp(
                            float3(1.0, 1.0, 1.0),
                            float3(0.0, 0.0, 0.0),
                            saturate(_PilotVisionPolarity));
                        float3 fastColdColor = lerp(
                            float3(0.0, 0.0, 0.0),
                            float3(1.0, 1.0, 1.0),
                            saturate(_PilotVisionPolarity));
                        fastPalette = lerp(
                            fastPalette,
                            fastColdColor,
                            saturate(fastColdEffect));
                        fastPalette = lerp(
                            fastPalette,
                            fastHotColor,
                            saturate(fastEffect));
                    }

                    float fastTargetFill;
                    float fastTargetOutline;
                    PilotVisionTargetFill(
                        fastRawFeedUV,
                        fastTargetFill,
                        fastTargetOutline);
                    if (fastTargetFill > 0.0001)
                    {
                        float3 silhouetteColor = lerp(
                            float3(1.0, 1.0, 1.0),
                            float3(0.0, 0.0, 0.0),
                            saturate(_PilotVisionPolarity));
                        fastPalette = lerp(
                            fastPalette,
                            silhouetteColor,
                            fastTargetFill *
                            saturate(_PilotVisionTargetMaskFillOpacity));
                    }
                    if (fastTargetOutline > 0.0001)
                    {
                        fastPalette = lerp(
                            fastPalette,
                            _PilotVisionTargetContourColor.rgb,
                            fastTargetOutline *
                            saturate(_PilotVisionTargetMaskOutlineOpacity));
                    }
                    if (_PilotVisionTargetMaskDebug > 0.5)
                    {
                        float2 debugMask = tex2D(
                            _PilotVisionTargetMask,
                            fastRawFeedUV).rg;
                        fastPalette = lerp(
                            fastPalette,
                            float3(debugMask.r, debugMask.g, 0.0),
                            0.9);
                    }

                    if (_PilotVisionIrMaskDebug > 0.5)
                    {
                        float2 debugMask = tex2D(
                            _PilotVisionIrMask,
                            fastRawFeedUV).rg;
                        fastPalette = lerp(
                            fastPalette,
                            float3(debugMask.r, debugMask.g, 0.0),
                            0.9);
                    }
                    float fastDeadPixel = PilotVisionSensorDeadPixel(
                        fastRawFeedUV) *
                        saturate(_PilotVisionSensorDeadPixelOpacity);
                    if (fastDeadPixel > 0.001)
                    {
                        fastPalette = lerp(
                            fastPalette,
                            _PilotVisionSensorDeadPixelColor.rgb,
                            fastDeadPixel);
                    }

                    float fastStartupProgress = saturate(
                        _PilotVisionStartupProgress);
                    if (_PilotVisionStartupMode > 5.5 &&
                        fastStartupProgress < 0.999)
                    {
                        float fastStartupMask;
                        float fastStartupGlow;
                        PilotVisionStartupMask(
                            fastRawFeedUV,
                            fastStartupMask,
                            fastStartupGlow);
                        fastPalette = fastPalette * fastStartupMask +
                            _PilotVisionOverlayColor.rgb *
                            fastStartupGlow;
                    }

                    float fastAlpha =
                        fastWindowMask * saturate(_PilotVisionFlirActive);
                    float fastBorderWidth =
                        max(_PilotVisionBorderWidth, 0.0001);
                    float fastSdf = PilotVisionRoundedRectSDF(
                        uv,
                        _PilotVisionWindow,
                        _PilotVisionCornerRadius,
                        _PilotVisionAspect);
                    float fastBorder = 1.0 - smoothstep(
                        fastBorderWidth,
                        fastBorderWidth +
                            max(_PilotVisionFeather, 0.0005),
                        abs(fastSdf));
                    float fastFrameAlpha = fastBorder *
                        _PilotVisionFrameBrightness *
                        _PilotVisionFrameOpacity *
                        _PilotVisionFrameColor.a;
                    float3 fastRgb =
                        _PilotVisionFrameColor.rgb * fastFrameAlpha +
                        fastPalette * (1.0 - fastFrameAlpha);
                    fastAlpha = fastFrameAlpha +
                        fastAlpha * (1.0 - fastFrameAlpha);

                    clip(fastAlpha - 0.001);
                    return fixed4(fastRgb, fastAlpha);
                }

                float windowMask = PilotVisionWindowMask(uv);
                float2 rawFeedUV = PilotVisionFeedUV(uv);
                float2 distortedFeedUV =
                    PilotVisionSensorDistortUV(rawFeedUV);
                float2 sceneFeedUV =
                    PilotVisionStartupSceneUV(rawFeedUV, distortedFeedUV);

                float startupProgress = saturate(_PilotVisionStartupProgress);
                float3 feedColor = float3(0.0, 0.0, 0.0);
                float feedAlpha = 0.0;

                if (_PilotVisionFlirActive > 0.001 && windowMask > 0.0001)
                {
                    float4 sceneSample = tex2D(_MainTex, sceneFeedUV);
                    float3 scene = sceneSample.rgb;
                    float sceneCoverage = saturate(sceneSample.a);
                    float scenePeak = max(
                        scene.r,
                        max(scene.g, scene.b));
                    float sceneMin = min(
                        scene.r,
                        min(scene.g, scene.b));
                    float sceneSaturation = (scenePeak - sceneMin) /
                        max(scenePeak, 0.001);
                    float sceneSky =
                        1.0 - smoothstep(0.0, 0.01, scenePeak);
                    float sceneMaskHot;
                    float sceneMaskCold;
                    PilotVisionEffectMaskSample(
                        sceneFeedUV,
                        sceneMaskHot,
                        sceneMaskCold);
                    float sceneEffect;
                    float sceneColdEffect;
                    if (_PilotVisionEffectMaskActive > 0.5)
                    {
                        sceneEffect = sceneMaskHot *
                            _PilotVisionEffectMaskOpacity;
                        sceneColdEffect = sceneMaskCold *
                            _PilotVisionEffectMaskOpacity;
                    }
                    else
                    {
                        sceneEffect = max(
                            (1.0 - sceneCoverage) *
                            smoothstep(0.005, 0.08, scenePeak),
                            smoothstep(0.65, 0.95, scenePeak) *
                            smoothstep(0.25, 0.65, sceneSaturation));
                        sceneColdEffect = 0.0;
                    }
                    sceneEffect *= _PilotVisionHotEffects;
                    sceneEffect *= (1.0 - sceneSky);
                    sceneColdEffect *= _PilotVisionHotEffects;
                    sceneColdEffect *= (1.0 - sceneSky);

                    if (_PilotVisionPerfMode < 0.5 &&
                        _PilotVisionPixelGrid.x > 0.5 &&
                        _PilotVisionPixelGrid.y > 0.5 &&
                        _PilotVisionDigitalBlur > 0.001)
                    {
                        float2 pixelStep = 1.0 / max(
                            _PilotVisionPixelGrid.xy,
                            float2(1.0, 1.0));
                        float2 offset =
                            pixelStep *
                            saturate(_PilotVisionDigitalBlur) *
                            1.5;
                        float3 blurred = scene * 0.36;
                        blurred += tex2D(_MainTex, sceneFeedUV + float2(offset.x, 0.0)).rgb * 0.16;
                        blurred += tex2D(_MainTex, sceneFeedUV - float2(offset.x, 0.0)).rgb * 0.16;
                        blurred += tex2D(_MainTex, sceneFeedUV + float2(0.0, offset.y)).rgb * 0.16;
                        blurred += tex2D(_MainTex, sceneFeedUV - float2(0.0, offset.y)).rgb * 0.16;
                        scene = blurred;
                    }

                    if (_PilotVisionPerfMode < 0.5 &&
                        _PilotVisionNoiseReduction > 0.001)
                    {
                        float2 texel = 1.0 / max(
                            _PilotVisionFeedSize.xy,
                            float2(1.0, 1.0));
                        float3 blur = scene * 2.0;
                        blur += tex2D(_MainTex, sceneFeedUV + float2(texel.x, 0.0)).rgb;
                        blur += tex2D(_MainTex, sceneFeedUV - float2(texel.x, 0.0)).rgb;
                        blur += tex2D(_MainTex, sceneFeedUV + float2(0.0, texel.y)).rgb;
                        blur += tex2D(_MainTex, sceneFeedUV - float2(0.0, texel.y)).rgb;
                        blur *= 1.0 / 6.0;
                        scene = lerp(
                            scene,
                            blur,
                            saturate(_PilotVisionNoiseReduction) * 0.82);
                    }

                    scene *= max(_PilotVisionExposure, 0.01);
                    float luma = dot(scene, float3(0.299, 0.587, 0.114));

                    float signal = saturate(
                        luma * _PilotVisionContrast * _PilotVisionGain +
                        _PilotVisionBrightness);
                    signal = pow(signal, max(_PilotVisionGamma, 0.01));

                    float2 pixel = sceneFeedUV * max(
                        _PilotVisionFeedSize.xy,
                        float2(1.0, 1.0));
                    float3 palette;

                    if (_PilotVisionVisionMode < 1.5)
                    {
                        signal = lerp(
                            signal,
                            1.0 - signal,
                            saturate(_PilotVisionPolarity));
                        palette = lerp(
                            _PilotVisionOverlayColor.rgb *
                                max(_PilotVisionBlackLevel, 0.0),
                            _PilotVisionOverlayColor.rgb,
                            signal);
                        palette *= max(_PilotVisionFlirIntensity, 0.0);
                    }
                    else if (_PilotVisionVisionMode < 2.5)
                    {
                        // CCTV keeps the normal camera colors and applies a
                        // conventional per-channel tone curve.
                        float3 cctv = saturate(
                            scene *
                            _PilotVisionContrast *
                            _PilotVisionGain +
                            _PilotVisionBrightness);
                        cctv = pow(
                            cctv,
                            max(_PilotVisionGamma, 0.01));
                        palette = cctv *
                            _PilotVisionOverlayColor.rgb *
                            max(_PilotVisionFlirIntensity, 0.0);
                        palette = max(
                            palette,
                            _PilotVisionOverlayColor.rgb *
                            max(_PilotVisionBlackLevel, 0.0));
                    }
                    else
                    {
                        // Light Amp: full-color per-channel amplification
                        // plus a colored bright-pass bloom around highlights.
                        float3 amplified = saturate(
                            scene *
                            _PilotVisionContrast *
                            _PilotVisionGain +
                            _PilotVisionBrightness);
                        amplified = pow(
                            amplified,
                            max(_PilotVisionGamma, 0.01));
                        palette = amplified *
                            _PilotVisionOverlayColor.rgb *
                            max(_PilotVisionFlirIntensity, 0.0);
                        palette = max(
                            palette,
                            _PilotVisionOverlayColor.rgb *
                            max(_PilotVisionBlackLevel, 0.0));

                        float2 bloomTexel = 1.0 / max(
                            _PilotVisionFeedSize.xy,
                            float2(1.0, 1.0));
                        float2 bloomOffset = bloomTexel * 4.0;
                        float3 bloomSample = tex2D(
                            _MainTex,
                            sceneFeedUV + float2(bloomOffset.x, 0.0)).rgb;
                        bloomSample += tex2D(
                            _MainTex,
                            sceneFeedUV - float2(bloomOffset.x, 0.0)).rgb;
                        bloomSample += tex2D(
                            _MainTex,
                            sceneFeedUV + float2(0.0, bloomOffset.y)).rgb;
                        bloomSample += tex2D(
                            _MainTex,
                            sceneFeedUV - float2(0.0, bloomOffset.y)).rgb;
                        bloomSample *= 0.25 * max(_PilotVisionExposure, 0.01);
                        float3 bloom = max(bloomSample - 0.55, 0.0) *
                            max(_PilotVisionLightAmpBloom, 0.0);
                        palette += bloom * _PilotVisionOverlayColor.rgb;
                    }

                    if (_PilotVisionNoise > 0.0001)
                    {
                        float noise = frac(
                            sin(dot(pixel + _Time.y * 37.0, float2(12.9898, 78.233))) *
                            43758.5453);
                        float noiseAmount =
                            _PilotVisionNoise *
                            (1.0 - saturate(_PilotVisionNoiseReduction) * 0.72);
                        palette += (noise - 0.5) * max(noiseAmount, 0.0);
                    }

                    if (_PilotVisionScanlines > 0.0001)
                    {
                        float scanline = 0.5 + 0.5 * sin(pixel.y * 1.7);
                        palette *= lerp(1.0, scanline, saturate(_PilotVisionScanlines));
                    }

                    palette = max(palette, 0.0);
                    palette *= max(_PilotVisionManualGain, 0.0001);
                    if (sceneSky > 0.5)
                    {
                        palette = lerp(
                            float3(0.0, 0.0, 0.0),
                            float3(1.0, 1.0, 1.0),
                            saturate(_PilotVisionPolarity));
                    }

                    if (_PilotVisionVisionMode < 1.5)
                    {
                        float3 hotEffectColor = lerp(
                            float3(1.0, 1.0, 1.0),
                            float3(0.0, 0.0, 0.0),
                            saturate(_PilotVisionPolarity));
                        float3 coldEffectColor = lerp(
                            float3(0.0, 0.0, 0.0),
                            float3(1.0, 1.0, 1.0),
                            saturate(_PilotVisionPolarity));
                        palette = lerp(
                            palette,
                            coldEffectColor,
                            saturate(sceneColdEffect));
                        palette = lerp(
                            palette,
                            hotEffectColor,
                            saturate(sceneEffect));
                    }

                    float targetFill;
                    float targetOutline;
                    PilotVisionTargetFill(
                        rawFeedUV,
                        targetFill,
                        targetOutline);
                    if (targetFill > 0.0001)
                    {
                        float3 silhouetteColor = lerp(
                            float3(1.0, 1.0, 1.0),
                            float3(0.0, 0.0, 0.0),
                            saturate(_PilotVisionPolarity));
                        palette = lerp(
                            palette,
                            silhouetteColor,
                            targetFill *
                            saturate(_PilotVisionTargetMaskFillOpacity));
                    }
                    if (targetOutline > 0.0001)
                    {
                        palette = lerp(
                            palette,
                            _PilotVisionTargetContourColor.rgb,
                            targetOutline *
                            saturate(_PilotVisionTargetMaskOutlineOpacity));
                    }
                    if (_PilotVisionTargetMaskDebug > 0.5)
                    {
                        float2 debugMask = tex2D(
                            _PilotVisionTargetMask,
                            rawFeedUV).rg;
                        palette = lerp(
                            palette,
                            float3(debugMask.r, debugMask.g, 0.0),
                            0.9);
                    }

                    if (_PilotVisionIrMaskDebug > 0.5)
                    {
                        float2 debugMask = tex2D(
                            _PilotVisionIrMask,
                            rawFeedUV).rg;
                        palette = lerp(
                            palette,
                            float3(debugMask.r, debugMask.g, 0.0),
                            0.9);
                    }

                    float deadPixel = PilotVisionSensorDeadPixel(
                        rawFeedUV) *
                        saturate(_PilotVisionSensorDeadPixelOpacity);
                    if (deadPixel > 0.001f)
                    {
                        palette = lerp(
                            palette,
                            _PilotVisionSensorDeadPixelColor.rgb,
                            deadPixel);
                    }

                    if (_PilotVisionStartupMode > 5.5 &&
                        startupProgress < 0.999)
                    {
                        float startupMask;
                        float startupGlow;
                        PilotVisionStartupMask(
                            rawFeedUV,
                            startupMask,
                            startupGlow);
                        palette = palette * startupMask +
                                  _PilotVisionOverlayColor.rgb *
                                  startupGlow;
                    }

                    feedColor = palette;
                    feedAlpha = windowMask * saturate(_PilotVisionFlirActive);
                }

                float targetMask = 0.0;
                float3 customColor = float3(0.0, 0.0, 0.0);
                float customWeight = 0.0;
                int targetCount = (int)_PilotVisionTargetCount;

                if (_PilotVisionTargetOpacity > 0.0001 && targetCount > 0)
                {
                    float thickness = max(_PilotVisionTargetThickness, 0.0005);
                    float aa = 1.5 / max(_PilotVisionFeedSize.y, 1.0);
                    float aspect = max(_PilotVisionAspect, 0.1);
                    float style = _PilotVisionTargetStyle;

                    for (int i = 0; i < PILOTVISION_TARGET_LIMIT; i++)
                    {
                        if (i >= targetCount)
                        {
                            break;
                        }

                        float4 target = _PilotVisionTargets[i];
                        float2 p = float2((rawFeedUV.x - target.x) * aspect, rawFeedUV.y - target.y);
                        p = PilotVisionRotate(p, -_PilotVisionTargetRotation);
                        float2 hp = float2(max(target.z, 0.0005) * aspect, max(target.w, 0.0005));

                        float shape = 0.0;
                        if (style < 6.5)
                        {
                            shape = PilotVisionProceduralShape(
                                p,
                                hp,
                                style,
                                thickness,
                                _PilotVisionTargetGap,
                                _PilotVisionTargetArmLength,
                                aa);
                        }
                        else if (style < 7.5 && _PilotVisionTargetUseTexture > 0.5)
                        {
                            float textureAspect = max(_PilotVisionTargetTextureAspect, 0.01);
                            float2 hs = hp;
                            if (textureAspect >= 1.0)
                            {
                                hs.y = hp.x / textureAspect;
                            }
                            else
                            {
                                hs.x = hp.y * textureAspect;
                            }

                            float2 textureUV = p / max(hs, 0.0001) * 0.5 + 0.5;
                            float inside = step(0.0, textureUV.x) * step(textureUV.x, 1.0) *
                                           step(0.0, textureUV.y) * step(textureUV.y, 1.0);
                            float4 marker = tex2D(_PilotVisionTargetTexture, saturate(textureUV));
                            shape = marker.a * inside;

                            if (_PilotVisionTargetTextureUseColor > 0.5)
                            {
                                customColor += marker.rgb * shape;
                                customWeight += shape;
                            }
                        }

                        float opacity = lerp(
                            _PilotVisionTargetLastKnownOpacity,
                            1.0,
                            _PilotVisionTargetMeta[i].x);
                        opacity *= _PilotVisionTargetMarkerOpacity;
                        targetMask = max(targetMask, shape * opacity);
                    }

                    targetMask *= windowMask;
                }

                float3 outRgb = feedColor * feedAlpha;
                float outAlpha = feedAlpha;

                float3 markerColor = _PilotVisionTargetColor.rgb;
                if (customWeight > 0.0001)
                {
                    markerColor = customColor / customWeight;
                }

                targetMask *= _PilotVisionTargetOpacity;
                outRgb = markerColor * targetMask +
                         outRgb * (1.0 - targetMask);
                outAlpha = targetMask + outAlpha * (1.0 - targetMask);

                PilotVisionTurretOverlay(
                    rawFeedUV,
                    windowMask,
                    outRgb,
                    outAlpha);

                float sdf = PilotVisionRoundedRectSDF(
                    uv,
                    _PilotVisionWindow,
                    _PilotVisionCornerRadius,
                    _PilotVisionAspect);
                float absoluteSdf = abs(sdf);

                float border = 1.0 - smoothstep(
                    _PilotVisionBorderWidth,
                    _PilotVisionBorderWidth + max(_PilotVisionFeather * 0.5, 0.0005),
                    absoluteSdf);

                float glow = 1.0 - smoothstep(
                    0.0,
                    max(_PilotVisionGlowWidth, 0.0001),
                    absoluteSdf);

                float shadow = 0.0;
                if (sdf > 0.0)
                {
                    shadow = 1.0 - smoothstep(
                        0.0,
                        max(_PilotVisionShadowWidth, 0.0001),
                        sdf);
                }

                float frameAlpha = saturate(
                    border * _PilotVisionFrameBrightness +
                    glow * _PilotVisionGlowBrightness * 0.35);
                frameAlpha *= _PilotVisionFrameOpacity * _PilotVisionFrameColor.a;

                outRgb = _PilotVisionFrameColor.rgb * frameAlpha +
                         outRgb * (1.0 - frameAlpha);
                outAlpha = frameAlpha + outAlpha * (1.0 - frameAlpha);

                float shadowAlpha = saturate(shadow * _PilotVisionShadowOpacity) *
                                    saturate(_PilotVisionFlirActive);
                outRgb *= (1.0 - shadowAlpha);
                outAlpha = outAlpha + shadowAlpha * (1.0 - outAlpha);

                float panelAlpha = saturate(
                    _PilotVisionPanelOpacity *
                    _PilotVisionPanelTint.a);
                outRgb *= _PilotVisionPanelTint.rgb * panelAlpha;
                outAlpha *= panelAlpha;

                clip(outAlpha - 0.001);
                return fixed4(outRgb, outAlpha);
            }
            ENDCG
        }
    }

    Fallback Off
}
