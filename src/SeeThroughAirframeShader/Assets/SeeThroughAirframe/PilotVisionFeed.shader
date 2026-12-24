// See-Through Airframe 1.7.0
Shader "SeeThroughAirframe/PilotVisionFeed"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _ZTest ("ZTest", Float) = 8
        _STARevision ("STA Shader Revision", Float) = 16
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
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex Vert
            #pragma fragment Frag

            #include "UnityCG.cginc"
            #include "HMDFrame.hlsl"

            #define PILOTVISION_TARGET_LIMIT 64
            #define PILOTVISION_THERMAL_LIMIT 32
            #define PILOTVISION_PI 3.14159265

            sampler2D _MainTex;
            sampler2D _PilotVisionTargetTexture;

            float4 _PilotVisionOverlayColor;
            float _PilotVisionFlirActive;
            float _PilotVisionFlirIntensity;
            float _PilotVisionPolarity;
            float _PilotVisionGain;
            float _PilotVisionContrast;
            float _PilotVisionBrightness;
            float _PilotVisionGamma;
            float _PilotVisionToneKnee;
            float _PilotVisionWhiteClipKnee;
            float _PilotVisionNoise;
            float _PilotVisionScanlines;
            float _PilotVisionBlackLevel;
            float4 _PilotVisionFeedSize;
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
            float _PilotVisionTargetContourSmoothing;
            float4 _PilotVisionTargetMaskSize;
            sampler2D _PilotVisionTargetMask;

            float _PilotVisionThermalCount;
            float4 _PilotVisionThermalSources[PILOTVISION_THERMAL_LIMIT];
            float4 _PilotVisionThermalSourceMeta[PILOTVISION_THERMAL_LIMIT];
            float4 _PilotVisionThermalColor;
            float _PilotVisionThermalIntensity;
            float _PilotVisionThermalSoftness;
            float _PilotVisionThermalContourEnabled;
            float4 _PilotVisionThermalContourColor;
            float _PilotVisionThermalContourOpacity;
            float _PilotVisionThermalContourBands;
            float _PilotVisionThermalContourThickness;
            sampler2D _PilotVisionThermalMask;
            float _PilotVisionThermalMaskActive;
            float _PilotVisionThermalMaskOpacity;
            float _PilotVisionThermalMaskHasHeat;
            float4 _PilotVisionThermalMaskSize;
            float _PilotVisionThermalMaskFlipY;
            float _PilotVisionThermalMaskFeather;
            float _PilotVisionThermalMaskGlow;
            float _PilotVisionThermalFireballThreshold;
            float _PilotVisionThermalFireballFeather;
            float _PilotVisionThermalHeatOpacity;
            float _PilotVisionAircraftBodyGlow;
            float _PilotVisionThermalEngineHotspot;
            float _PilotVisionThermalBodyHalo;
            float _PilotVisionThermalExplosionHalo;
            float _PilotVisionThermalBloom;
            float _PilotVisionThermalNoise;
            float _PilotVisionThermalEffectOpacity;
            float _PilotVisionFireCoreBoost;
            float _PilotVisionFireBloom;
            float _PilotVisionRawFireHeat;
            float _PilotVisionRawFireStrength;
            float _PilotVisionRawFireThreshold;
            float _PilotVisionRawFireFeather;
            float _PilotVisionRawFireDetail;
            float _PilotVisionRawFireWarm;
            float _PilotVisionRawFireDilate;
            float _PilotVisionRawFirePolarityAssist;
            float _PilotVisionRawFireDebug;
            float _PilotVisionRawFireGlow;
            float _PilotVisionRawFireGlowRadius;
            float _PilotVisionRawFireGlowLevel;
            float _PilotVisionRawFireGlowFeather;
            float _PilotVisionRawFireGlowRed;
            float _PilotVisionRawFireFillLevel;
            float _PilotVisionExplosionThermalCore;
            float _PilotVisionExplosionThermalHotSmoke;
            float _PilotVisionExplosionGlowRadiusScale;
            sampler2D _PilotVisionFireMask;
            float _PilotVisionFireMaskActive;
            float _PilotVisionFireExplosionActive;
            sampler2D _PilotVisionExplosionMask;
            float _PilotVisionExplosionActive;
            sampler2D _PilotVisionSceneDepth;
            float4 _PilotVisionSceneZBufferParams;
            float _PilotVisionSceneDepthValid;
            float _PilotVisionExplosionCoreBoost;
            float _PilotVisionExplosionSmokeDarken;
            float _PilotVisionExplosionDust;
            float4 _PilotVisionExplosionGlow;
            float4 _PilotVisionExplosionGlowColor;
            float _PilotVisionExplosionEmbers;
            float _PilotVisionExplosionShock;
            float _PilotVisionExplosionInsideSmoke;
            float _PilotVisionExplosionDebug;
            float _PilotVisionExplosionNukeActive;
            float4 _PilotVisionExplosionNukeColor;
            float _PilotVisionExplosionNukeOpacity;
            float _PilotVisionFireMaskOpacity;
            float _PilotVisionFireMaskGlow;
            sampler2D _PilotVisionPlumeMask;
            float _PilotVisionPlumeActive;
            float _PilotVisionPlumeOpacity;
            float _PilotVisionHeatHazeOpacity;
            float _PilotVisionFireSmokeSuppression;
            float _PilotVisionFireballScanlineBoost;
            float _PilotVisionFireballScanlineFrequency;
            float _PilotVisionZoom;
            float _PilotVisionVisionMode;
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
            float4 _PilotVisionSensorDeadPixelColor;

            #include "PilotVisionCloud.hlsl"
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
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


            float PilotVisionTargetMaskSample(float2 uv)
            {
                float center = tex2D(_PilotVisionTargetMask, uv).r;
                if (_PilotVisionTargetContourSmoothing <= 0.01)
                {
                    return center;
                }

                float2 feedTexel = 1.0 / max(
                    _PilotVisionFeedSize.xy,
                    float2(1.0, 1.0));
                float2 offset = feedTexel *
                    max(_PilotVisionTargetContourSmoothing, 0.0);
                float sum = center * 4.0;
                sum += tex2D(_PilotVisionTargetMask, uv + float2(offset.x, 0.0)).r;
                sum += tex2D(_PilotVisionTargetMask, uv + float2(-offset.x, 0.0)).r;
                sum += tex2D(_PilotVisionTargetMask, uv + float2(0.0, offset.y)).r;
                sum += tex2D(_PilotVisionTargetMask, uv + float2(0.0, -offset.y)).r;
                return saturate(sum / 8.0);
            }

            bool PilotVisionPixelGridOn()
            {
                return _PilotVisionPixelGrid.x > 0.5 &&
                       _PilotVisionPixelGrid.y > 0.5;
            }

            float2 PilotVisionPixelSnapUV(float2 uv)
            {
                if (!PilotVisionPixelGridOn())
                {
                    return uv;
                }

                return (floor(uv * _PilotVisionPixelGrid.xy) + 0.5) /
                       _PilotVisionPixelGrid.xy;
            }

            float2 PilotVisionPixelBlockUV()
            {
                return 1.0 / max(
                    _PilotVisionPixelGrid.xy,
                    float2(1.0, 1.0));
            }

            float PilotVisionPixelBlockPx()
            {
                float2 block = max(
                    _PilotVisionFeedSize.xy,
                    float2(1.0, 1.0)) /
                    max(_PilotVisionPixelGrid.xy, float2(1.0, 1.0));
                return max(0.5 * (block.x + block.y), 1.0);
            }

            float PilotVisionTargetContour(float2 uv, out float glow)
            {
                glow = 0.0;
                if (_PilotVisionTargetContourActive < 0.5 ||
                    _PilotVisionTargetContourOpacity <= 0.001)
                {
                    return 0.0;
                }

                float pixelated = PilotVisionPixelGridOn() ? 1.0 : 0.0;
                float2 maskUV = PilotVisionPixelSnapUV(uv);
                if (_PilotVisionTargetMaskFlipY > 0.5)
                {
                    maskUV.y = 1.0 - maskUV.y;
                }

                float2 feedTexel = 1.0 / max(
                    _PilotVisionFeedSize.xy,
                    float2(1.0, 1.0));
                float thickness = _PilotVisionTargetContourThickness;
                if (_PilotVisionVisionMode > 1.5)
                {
                    thickness *= 0.7;
                }

                // The rewrite uses a 1:1 mask. Keep the line width in
                // feed pixels so zoom and mask changes cannot scale it.
                // Under digital zoom, tap whole digital blocks so the
                // outline stays continuous and matches the pixelated feed.
                float radius = max(thickness, 1.5);
                float2 offset = feedTexel * radius;
                if (pixelated > 0.5)
                {
                    // One whole digital cell keeps the outline continuous
                    // at every zoom level; sub-block widths collapse when
                    // the grid is coarser than the configured line.
                    offset = PilotVisionPixelBlockUV();
                }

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

                if (_PilotVisionSymbologyGlowIntensity > 0.001 &&
                    _PilotVisionSymbologyGlowRadiusPx > 0.25)
                {
                    float glowRadius = max(
                        _PilotVisionSymbologyGlowRadiusPx,
                        radius);
                    float2 glowOffset = feedTexel * (radius + glowRadius);
                    if (pixelated > 0.5)
                    {
                        glowOffset = PilotVisionPixelBlockUV() * 2.0;
                    }

                    float wideRing = 0.0;
                    wideRing = max(wideRing, PilotVisionTargetMaskSample(maskUV + float2(glowOffset.x, glowOffset.y)));
                    wideRing = max(wideRing, PilotVisionTargetMaskSample(maskUV + float2(-glowOffset.x, glowOffset.y)));
                    wideRing = max(wideRing, PilotVisionTargetMaskSample(maskUV + float2(glowOffset.x, -glowOffset.y)));
                    wideRing = max(wideRing, PilotVisionTargetMaskSample(maskUV + float2(-glowOffset.x, -glowOffset.y)));
                    float wideEdge = saturate(wideRing - center);
                    wideEdge = smoothstep(0.04, 0.42, wideEdge);
                    float core = smoothstep(0.08, 0.45, saturate(ring - center));
                    glow = saturate(wideEdge - core * 0.55) *
                           _PilotVisionTargetContourOpacity;
                }

                float edge = saturate(ring - center);
                if (pixelated > 0.5)
                {
                    // fwidth is degenerate across piecewise-constant
                    // snapped UVs; use the fixed block edge ramp.
                    edge = smoothstep(0.08, 0.45, edge);
                }
                else
                {
                    float aa = clamp(
                        fwidth(center) * 1.5,
                        0.02,
                        0.35);
                    edge = smoothstep(
                        0.08 + aa * 0.25,
                        0.45 + aa,
                        edge);
                }
                return edge * _PilotVisionTargetContourOpacity;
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
                return saturate(pixelated);
            }

            void PilotVisionThermalSilhouette(
                float2 uv,
                out float core,
                out float heat,
                out float edge)
            {
                core = 0.0;
                heat = 0.0;
                edge = 0.0;
                if (_PilotVisionThermalMaskActive < 0.5)
                {
                    return;
                }

                float pixelated = PilotVisionPixelGridOn() ? 1.0 : 0.0;
                float2 maskUV = PilotVisionPixelSnapUV(uv);
                if (_PilotVisionThermalMaskFlipY > 0.5)
                {
                    maskUV.y = 1.0 - maskUV.y;
                }

                float2 feedTexel = 1.0 / max(
                    _PilotVisionFeedSize.xy,
                    float2(1.0, 1.0));
                float feather = max(
                    _PilotVisionThermalMaskFeather,
                    0.5);
                float2 nearOffset = feedTexel * feather;
                float2 wideOffset = feedTexel * feather * 2.0;
                if (pixelated > 0.5)
                {
                    // Tap whole digital blocks so the silhouette halo
                    // survives when the zoom grid is coarser than the
                    // configured feather.
                    float blockPx = PilotVisionPixelBlockPx();
                    float2 blockUV = PilotVisionPixelBlockUV();
                    float blocks = max(
                        1.0,
                        round(feather / max(blockPx, 0.001)));
                    nearOffset = blockUV * blocks;
                    wideOffset = blockUV * max(blocks * 2.0, blocks + 1.0);
                }
                float2 center = tex2D(
                    _PilotVisionThermalMask,
                    maskUV).rg;
                float2 near = float2(0.0, 0.0);
                near += tex2D(
                    _PilotVisionThermalMask,
                    maskUV - float2(nearOffset.x, 0.0)).rg;
                near += tex2D(
                    _PilotVisionThermalMask,
                    maskUV + float2(nearOffset.x, 0.0)).rg;
                near += tex2D(
                    _PilotVisionThermalMask,
                    maskUV - float2(0.0, nearOffset.y)).rg;
                near += tex2D(
                    _PilotVisionThermalMask,
                    maskUV + float2(0.0, nearOffset.y)).rg;
                float2 wide = float2(0.0, 0.0);
                wide += tex2D(
                    _PilotVisionThermalMask,
                    maskUV - float2(wideOffset.x, 0.0)).rg;
                wide += tex2D(
                    _PilotVisionThermalMask,
                    maskUV + float2(wideOffset.x, 0.0)).rg;
                wide += tex2D(
                    _PilotVisionThermalMask,
                    maskUV - float2(0.0, wideOffset.y)).rg;
                wide += tex2D(
                    _PilotVisionThermalMask,
                    maskUV + float2(0.0, wideOffset.y)).rg;
                near *= 0.25;
                wide *= 0.25;
                // Center coverage owns the solid mesh fill. The neighbour
                // taps only widen the soft halo; averaging them into the
                // core eroded thin wings and distant silhouettes.
                float coverage = saturate(center.r);
                heat = saturate(center.g);
                float halo = saturate(max(near.r, wide.r));
                if (_PilotVisionThermalMaskHasHeat < 0.5)
                {
                    // Legacy/fallback R8 mask: R is intensity. Normalize
                    // low intensities into visible coverage.
                    coverage = smoothstep(0.02, 0.35, coverage);
                    halo = smoothstep(0.02, 0.35, halo);
                    heat = coverage;
                }
                core = smoothstep(0.12, 0.88, coverage);
                edge = saturate(halo - core) *
                       saturate(_PilotVisionThermalMaskGlow);
            }

            float4 PilotVisionFireMaskSample(float2 uv)
            {
                if (_PilotVisionFireMaskActive < 0.5)
                {
                    return float4(0.0, 0.0, 0.0, 0.0);
                }

                return tex2D(_PilotVisionFireMask, uv);
            }

            float PilotVisionFireMaskGlow(float2 uv)
            {
                if (_PilotVisionFireMaskActive < 0.5 ||
                    (_PilotVisionFireMaskGlow <= 0.001 &&
                     _PilotVisionFireBloom <= 0.001))
                {
                    return 0.0;
                }

                float2 texel = 1.0 / max(
                    _PilotVisionFeedSize.xy,
                    float2(1.0, 1.0));
                float2 nearOffset = texel * 1.5;
                float2 wideOffset = texel * 3.0;
                float glow = 0.0;
                glow += tex2D(
                    _PilotVisionFireMask,
                    uv + float2(nearOffset.x, 0.0)).r;
                glow += tex2D(
                    _PilotVisionFireMask,
                    uv - float2(nearOffset.x, 0.0)).r;
                glow += tex2D(
                    _PilotVisionFireMask,
                    uv + float2(0.0, nearOffset.y)).r;
                glow += tex2D(
                    _PilotVisionFireMask,
                    uv - float2(0.0, nearOffset.y)).r;

                float wide = 0.0;
                wide += tex2D(
                    _PilotVisionFireMask,
                    uv + float2(wideOffset.x, 0.0)).r;
                wide += tex2D(
                    _PilotVisionFireMask,
                    uv - float2(wideOffset.x, 0.0)).r;
                wide += tex2D(
                    _PilotVisionFireMask,
                    uv + float2(0.0, wideOffset.y)).r;
                wide += tex2D(
                    _PilotVisionFireMask,
                    uv - float2(0.0, wideOffset.y)).r;

                return saturate(
                    (glow + wide * _PilotVisionFireBloom) * 0.25);
            }

            float PilotVisionThermalHash(float2 p, float seed)
            {
                return frac(
                    sin(dot(p + seed, float2(12.9898, 78.233))) *
                    43758.5453);
            }

            float PilotVisionRawWarmth(float3 c)
            {
                float yellow = saturate((min(c.r, c.g) - c.b) * 6.0);
                float red = saturate((c.r - max(c.g, c.b)) * 3.0);
                return max(yellow, red);
            }

            bool PilotVisionSourceInFront(
                float2 uv,
                float eyeDepth)
            {
                if (_PilotVisionSceneDepthValid < 0.5)
                {
                    return false;
                }

                float raw = tex2Dlod(
                    _PilotVisionSceneDepth,
                    float4(uv, 0.0, 0.0)).r;
                float sceneEye = PilotVisionSceneEyeDepth(raw);
                return sceneEye + 1.0 >= eyeDepth;
            }

            float PilotVisionThermalEffectHeat(float2 uv, float luma)
            {
                int count = (int)_PilotVisionThermalCount;
                if (count <= 0 ||
                    _PilotVisionThermalEffectOpacity <= 0.0001)
                {
                    return 0.0;
                }

                float aspect = max(_PilotVisionAspect, 0.1);
                float threshold = max(
                    _PilotVisionThermalFireballThreshold,
                    0.001);
                float feather = max(
                    _PilotVisionThermalFireballFeather,
                    0.001);
                float hot = smoothstep(
                    threshold,
                    threshold + feather,
                    luma);
                float heat = 0.0;

                for (int i = 0; i < PILOTVISION_THERMAL_LIMIT; i++)
                {
                    if (i >= count)
                    {
                        break;
                    }

                    float4 meta = _PilotVisionThermalSourceMeta[i];
                    if (meta.x < 0.5 || meta.y < 1.5)
                    {
                        continue;
                    }

                    float4 source = _PilotVisionThermalSources[i];
                    float2 sourceUV = PilotVisionSensorDistortUV(
                        source.xy);
                    if (meta.z > 0.01 &&
                        !PilotVisionSourceInFront(sourceUV, meta.z))
                    {
                        continue;
                    }
                    float2 delta = (uv - sourceUV) *
                        float2(aspect, 1.0);
                    float distance = length(delta);
                    float radius = max(source.z, 0.0005);
                    float noise = PilotVisionThermalHash(
                        uv * _PilotVisionFeedSize.xy,
                        _Time.y + source.x * 17.0);
                    float noiseMix = saturate(
                        _PilotVisionThermalNoise);

                    if (meta.y > 1.5 && meta.y < 2.5)
                    {
                        // Retired flare kind. Never draw a flare overlay.
                        continue;
                    }
                    else if (meta.y < 3.5)
                    {
                        if (_PilotVisionFireExplosionActive > 0.5)
                        {
                            // Actual explosion particle renderers now
                            // provide the fireball. Do not add a second
                            // screen-space dot on top.
                            continue;
                        }

                        radius = min(radius, 0.20);
                        float angle = atan2(delta.y, delta.x);
                        float edgeNoise = PilotVisionThermalHash(
                            float2(angle * 3.0, source.x * 9.0),
                            _Time.y * 0.7);
                        float shapeRadius = radius *
                            (1.0 + (edgeNoise - 0.5) * 0.45);
                        float core = 1.0 - smoothstep(
                            0.0,
                            shapeRadius * 0.45,
                            distance);
                        float halo = 1.0 - smoothstep(
                            shapeRadius * 0.30,
                            shapeRadius * 1.5,
                            distance);
                        float bloom = (1.0 - smoothstep(
                            shapeRadius * 0.8,
                            shapeRadius * 2.8,
                            distance)) *
                            _PilotVisionThermalBloom;
                        float turbulence = 1.0 +
                            (noise - 0.5) * noiseMix * 0.75;
                        float lumaMix = lerp(
                            0.70,
                            1.0,
                            saturate(hot));
                        heat = max(
                            heat,
                            (core +
                             halo * _PilotVisionThermalExplosionHalo +
                             bloom) *
                            saturate(source.w) *
                            turbulence *
                            lumaMix);
                    }
                }

                return saturate(heat * 1.15);
            }

            float PilotVisionThermalBodyGlow(float2 uv)
            {
                int count = (int)_PilotVisionThermalCount;
                if (count <= 0 ||
                    _PilotVisionAircraftBodyGlow <= 0.0001 ||
                    _PilotVisionThermalHeatOpacity <= 0.0001)
                {
                    return 0.0;
                }

                float aspect = max(_PilotVisionAspect, 0.1);
                float glow = 0.0;
                for (int i = 0; i < PILOTVISION_THERMAL_LIMIT; i++)
                {
                    if (i >= count)
                    {
                        break;
                    }

                    float4 meta = _PilotVisionThermalSourceMeta[i];
                    if (meta.x >= 0.5 || meta.y < 0.5 || meta.y > 1.5)
                    {
                        continue;
                    }

                    float4 source = _PilotVisionThermalSources[i];
                    float2 sourceUV = PilotVisionSensorDistortUV(
                        source.xy);
                    if (meta.z > 0.01 &&
                        !PilotVisionSourceInFront(sourceUV, meta.z))
                    {
                        continue;
                    }
                    float2 delta = (uv - sourceUV) *
                        float2(aspect, 1.0);
                    float distance = length(delta);
                    float radius = clamp(
                        source.z,
                        0.012,
                        0.14);
                    float core = 1.0 - smoothstep(
                        radius * 0.25,
                        radius,
                        distance);
                    float halo = 1.0 - smoothstep(
                        radius,
                        radius * 1.8,
                        distance);
                    glow += (core +
                             halo * _PilotVisionThermalBodyHalo) *
                        saturate(source.w);
                }

                return saturate(
                    glow * _PilotVisionAircraftBodyGlow * 1.15);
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

            float PilotVisionSensorDeadPixel(float2 uv)
            {
                if (_PilotVisionSensorDeadPixelActive < 0.5 ||
                    _PilotVisionSensorDeadPixelCount <= 0.01)
                {
                    return 0.0;
                }

                float style = _PilotVisionSensorDeadPixelStyle;
                float size = max(_PilotVisionSensorDeadPixelSize, 1.0);
                if (style > 1.5 && style < 2.5)
                {
                    // Cross needs a small footprint to keep its shape.
                    size = max(size, 3.0);
                }

                float2 cells = max(
                    _PilotVisionFeedSize.xy / size,
                    float2(1.0, 1.0));
                uint gridWidth = max(1u, (uint)cells.x);
                uint gridHeight = max(1u, (uint)cells.y);
                uint2 cell = min(
                    (uint2)floor(saturate(uv) * cells),
                    uint2(gridWidth - 1u, gridHeight - 1u));
                uint totalCells = gridWidth * gridHeight;
                uint count = (uint)clamp(
                    round(_PilotVisionSensorDeadPixelCount),
                    1.0,
                    64.0);
                count = min(count, totalCells);

                // Pick exactly one cell per band instead of thresholding a
                // hash. A threshold on a tiny density is dominated by hash
                // precision and gives zero or hundreds of blocks.
                uint index = cell.y * gridWidth + cell.x;
                uint band = (index * count) / totalCells;
                uint bandStart =
                    (band * totalCells + count - 1u) / count;
                uint bandEnd =
                    ((band + 1u) * totalCells + count - 1u) / count;
                uint bandSize = max(1u, bandEnd - bandStart);
                uint seed = (uint)max(
                    _PilotVisionSensorDeadPixelSeed,
                    0.0);
                uint pick = bandStart +
                    (PilotVisionDeadPixelHash(
                        seed ^ (band * 0x9e3779b9u)) %
                     bandSize);
                if (index != pick)
                {
                    return 0.0;
                }

                if (style < 0.5)
                {
                    return 1.0;
                }

                float2 local = frac(saturate(uv) * cells);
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

            float PilotVisionThermalGlow(float2 uv)
            {
                int count = (int)_PilotVisionThermalCount;
                if (count <= 0 ||
                    _PilotVisionThermalIntensity <= 0.0001)
                {
                    return 0.0;
                }

                float aspect = max(_PilotVisionAspect, 0.1);
                float softness = saturate(_PilotVisionThermalSoftness);
                float glow = 0.0;
                for (int i = 0; i < PILOTVISION_THERMAL_LIMIT; i++)
                {
                    if (i >= count)
                    {
                        break;
                    }

                    float4 source = _PilotVisionThermalSources[i];
                    float2 delta = (uv - source.xy) *
                        float2(aspect, 1.0);
                    float distance = length(delta);
                    float radius = max(source.z, 0.0005);
                    float inner = radius * lerp(0.15, 0.65, softness);
                    float outer = radius * lerp(1.4, 3.0, softness);
                    float core = 1.0 - smoothstep(
                        inner,
                        radius,
                        distance);
                    float halo = 1.0 - smoothstep(
                        radius,
                        outer,
                        distance);
                    glow += (core + halo * 0.45) *
                        max(source.w, 0.0);
                }

                return saturate(glow * 1.15);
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

            float PilotVisionSrgbToLinear1(float c)
            {
                c = max(c, 0.0);
                return c <= 0.04045
                    ? c / 12.92
                    : pow((c + 0.055) / 1.055, 2.4);
            }

            float PilotVisionLinearToSrgb1(float c)
            {
                c = max(c, 0.0);
                return c <= 0.0031308
                    ? c * 12.92
                    : 1.055 * pow(c, 1.0 / 2.4) - 0.055;
            }

            float3 PilotVisionLinearToSrgb3(float3 c)
            {
                return float3(
                    PilotVisionLinearToSrgb1(c.r),
                    PilotVisionLinearToSrgb1(c.g),
                    PilotVisionLinearToSrgb1(c.b));
            }

            float3 PilotVisionSrgbToLinear3(float3 c)
            {
                return float3(
                    PilotVisionSrgbToLinear1(c.r),
                    PilotVisionSrgbToLinear1(c.g),
                    PilotVisionSrgbToLinear1(c.b));
            }

            float PilotVisionToneShoulder(float x, float knee)
            {
                x = max(x, 0.0);
                if (knee <= 0.001)
                {
                    return saturate(x);
                }

                knee = min(knee, 0.95);
                if (x <= knee)
                {
                    return x;
                }

                float width = max(1.0 - knee, 0.001);
                return knee + (1.0 - knee) *
                    (1.0 - exp(-(x - knee) / width));
            }

            float3 PilotVisionSoftClipColor(float3 color, float knee)
            {
                return float3(
                    PilotVisionToneShoulder(color.r, knee),
                    PilotVisionToneShoulder(color.g, knee),
                    PilotVisionToneShoulder(color.b, knee));
            }

            void PilotVisionApplySensorNoiseAndScanlines(
                inout float3 palette,
                float2 pixel)
            {
                if (_PilotVisionNoise > 0.0001)
                {
                    float noise = frac(
                        sin(dot(pixel + _Time.y * 37.0, float2(12.9898, 78.233))) *
                        43758.5453);
                    float noiseAmount =
                        _PilotVisionNoise *
                        (1.0 - saturate(_PilotVisionNoiseReduction) * 0.72);
                    // Add sensor grain in display space so dark linear
                    // values do not receive an oversized linear offset.
                    float3 display = float3(
                        PilotVisionLinearToSrgb1(palette.r),
                        PilotVisionLinearToSrgb1(palette.g),
                        PilotVisionLinearToSrgb1(palette.b));
                    display += (noise - 0.5) * max(noiseAmount, 0.0);
                    display = max(display, 0.0);
                    palette = float3(
                        PilotVisionSrgbToLinear1(display.r),
                        PilotVisionSrgbToLinear1(display.g),
                        PilotVisionSrgbToLinear1(display.b));
                }

                if (_PilotVisionScanlines > 0.0001)
                {
                    float scanline = 0.5 + 0.5 * sin(pixel.y * 1.7);
                    palette *= lerp(
                        1.0,
                        scanline,
                        saturate(_PilotVisionScanlines));
                }
            }

            float PilotVisionRawFireGlowWeight(
                float3 raw,
                float level,
                float feather,
                float warmMin,
                float redness)
            {
                raw = max(raw, 0.0);
                float l = dot(raw, float3(0.299, 0.587, 0.114));
                float warm = saturate((min(raw.r, raw.g) - raw.b) * 6.0);
                float red = saturate((raw.r - raw.b) / max(raw.r, 0.001));
                float warmGate = smoothstep(0.05, max(warmMin, 0.10), warm);
                float redFloor = min(max(redness, 0.26), 0.82);
                float redGate = smoothstep(redFloor, redFloor + 0.18, red);
                return smoothstep(level, level + max(feather, 0.001), l) *
                       warmGate *
                       redGate;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.uv;
                float windowMask = PilotVisionWindowMask(uv);
                float2 rawFeedUV = PilotVisionFeedUV(uv);
                float2 distortedFeedUV =
                    PilotVisionSensorDistortUV(rawFeedUV);
                float2 sceneFeedUV = distortedFeedUV;

                if (_PilotVisionPixelGrid.x > 0.5 && _PilotVisionPixelGrid.y > 0.5)
                {
                    sceneFeedUV = (floor(distortedFeedUV * _PilotVisionPixelGrid.xy) + 0.5) /
                                  _PilotVisionPixelGrid.xy;
                }

                // Masks and the target-sharp scene sample share one
                // snapped UV so the contour, silhouette, and target pixels
                // stay co-registered with the digital zoom grid.
                float2 maskFeedUV = PilotVisionPixelSnapUV(rawFeedUV);

                float startupProgress = saturate(_PilotVisionStartupProgress);
                if (_PilotVisionStartupMode > 8.5 &&
                    _PilotVisionStartupMode < 9.5 &&
                    startupProgress < 0.999)
                {
                    float band = floor(
                        rawFeedUV.y *
                        max(1.0, _PilotVisionStartupGlitchFrequency));
                    float glitch = PilotVisionStartupHash(
                        float2(band, floor(_Time.y * 24.0)));
                    sceneFeedUV.x +=
                        (glitch - 0.5) * 2.0 *
                        _PilotVisionStartupGlitchIntensity *
                        (1.0 - startupProgress);
                    sceneFeedUV = saturate(sceneFeedUV);
                }
                else if (_PilotVisionStartupMode > 9.5 &&
                         _PilotVisionStartupMode < 10.5 &&
                         startupProgress < 0.999)
                {
                    float scale = max(0.01, startupProgress);
                    sceneFeedUV.y = 0.5 +
                        (rawFeedUV.y - 0.5) / scale;
                }
                else if (_PilotVisionStartupMode > 14.5 &&
                         _PilotVisionStartupMode < 15.5 &&
                         startupProgress < 0.999)
                {
                    float2 cells = max(
                        floor(_PilotVisionPixelGrid.xy * 0.5),
                        float2(16.0, 16.0));
                    sceneFeedUV = (floor(rawFeedUV * cells) + 0.5) / cells;
                }

                float3 feedColor = float3(0.0, 0.0, 0.0);
                float feedAlpha = 0.0;
                float bodyFillCoverage = 0.0;
                float bodyFillHeat = 0.0;
                float bodyFillEdge = 0.0;
                float bodyFillAlpha = 0.0;

                if (_PilotVisionFlirActive > 0.001 && windowMask > 0.0001)
                {
                    // Keep the selected target co-registered with the
                    // contour mask. Under digital zoom this shares the
                    // snapped mask cell instead of bypassing pixelation.
                    float2 targetMaskUV = maskFeedUV;
                    if (_PilotVisionTargetMaskFlipY > 0.5)
                    {
                        targetMaskUV.y = 1.0 - targetMaskUV.y;
                    }
                    float targetCoverage =
                        _PilotVisionTargetContourActive > 0.5
                            ? tex2D(
                                _PilotVisionTargetMask,
                                targetMaskUV).r
                            : 0.0;
                    float2 colorUV = lerp(
                        sceneFeedUV,
                        maskFeedUV,
                        smoothstep(0.02, 0.30, targetCoverage));
                    float3 scene = tex2D(_MainTex, colorUV).rgb;

                    if (_PilotVisionPixelGrid.x > 0.5 &&
                        _PilotVisionPixelGrid.y > 0.5 &&
                        _PilotVisionDigitalBlur > 0.001)
                    {
                        float2 pixelStep = 1.0 / max(
                            _PilotVisionPixelGrid.xy,
                            float2(1.0, 1.0));
                        float2 offset =
                            pixelStep *
                            saturate(_PilotVisionDigitalBlur) *
                            0.5;
                        float3 blurred = scene * 0.36;
                        blurred += tex2D(_MainTex, colorUV + float2(offset.x, 0.0)).rgb * 0.16;
                        blurred += tex2D(_MainTex, colorUV - float2(offset.x, 0.0)).rgb * 0.16;
                        blurred += tex2D(_MainTex, colorUV + float2(0.0, offset.y)).rgb * 0.16;
                        blurred += tex2D(_MainTex, colorUV - float2(0.0, offset.y)).rgb * 0.16;
                        scene = blurred;
                    }

                    if (_PilotVisionNoiseReduction > 0.001)
                    {
                        float2 texel = 1.0 / max(
                            _PilotVisionFeedSize.xy,
                            float2(1.0, 1.0));
                        float3 blur = scene * 2.0;
                        blur += tex2D(_MainTex, colorUV + float2(texel.x, 0.0)).rgb;
                        blur += tex2D(_MainTex, colorUV - float2(texel.x, 0.0)).rgb;
                        blur += tex2D(_MainTex, colorUV + float2(0.0, texel.y)).rgb;
                        blur += tex2D(_MainTex, colorUV - float2(0.0, texel.y)).rgb;
                        blur *= 1.0 / 6.0;
                        scene = lerp(
                            scene,
                            blur,
                            saturate(_PilotVisionNoiseReduction) * 0.82);
                    }

                    float3 rawScene = scene;
                    scene *= max(_PilotVisionExposure, 0.01);
                    float luma = dot(
                        scene,
                        float3(0.299, 0.587, 0.114));
                    // Cloud-shaded ground cooling affects the shared
                    // WHOT-domain thermal tone only; raw luma and
                    // fire/effect gating are untouched.
                    float groundCold = PilotVisionGroundColdWeight(
                        sceneFeedUV);
                    float toneLuma = luma * (1.0 - groundCold);

                    // Tone curve output is display-referred brightness:
                    // convert once to linear before the palette/tint math so
                    // Linear color space does not apply a second gamma.
                    float drive = max(toneLuma, 0.0) *
                                  max(_PilotVisionContrast, 0.01) *
                                  max(_PilotVisionGain, 0.01);
                    float shapedDrive = PilotVisionToneShoulder(
                        drive,
                        _PilotVisionToneKnee);
                    float displaySignal = saturate(
                        pow(
                            saturate(shapedDrive),
                            max(_PilotVisionGamma, 0.01)) +
                        _PilotVisionBrightness);
                    float signal = PilotVisionSrgbToLinear1(displaySignal);

                    float2 pixel = sceneFeedUV * max(
                        _PilotVisionFeedSize.xy,
                        float2(1.0, 1.0));
                    float3 palette;

                    if (_PilotVisionVisionMode < 1.5)
                    {
                        palette = lerp(
                            _PilotVisionOverlayColor.rgb *
                                max(_PilotVisionBlackLevel, 0.0),
                            _PilotVisionOverlayColor.rgb,
                            signal);
                        palette *= max(_PilotVisionFlirIntensity, 0.0);
                    }
                    else if (_PilotVisionVisionMode < 2.5)
                    {
                        // CCTV captures the raw linear HDR scene (on the
                        // game's main renderer) into a linear HDR RT. The
                        // game's postProcessingRenderer overlay applies the
                        // outdoor ACES/exposure/bloom grade once to the final
                        // composite, so pass linear HDR through here without
                        // sRGB round-tripping or clamping highlights. Neutral
                        // defaults (contrast 1, gamma 1, brightness 0, white
                        // tint) match the outside view exactly.
                        float3 cctv = max(scene, 0.0);
                        cctv *= max(_PilotVisionContrast, 0.01) *
                                max(_PilotVisionGain, 0.01);
                        cctv += _PilotVisionBrightness;
                        cctv = pow(
                            max(cctv, 0.0),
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
                        // Light Amp: original 4.3.4 full-color per-channel
                        // amplification evaluated on the game's linear HDR
                        // scene through an extended display-referred space
                        // (no LDR clamping), then returned to linear HDR for
                        // the single outer game grade. Neutral controls
                        // round-trip to the original game-lit linear scene.
                        float3 tint = max(
                            _PilotVisionOverlayColor.rgb,
                            float3(0.0, 0.0, 0.0));
                        float3 displayScene = max(
                            PilotVisionLinearToSrgb3(
                                max(rawScene, float3(0.0, 0.0, 0.0))),
                            float3(0.0, 0.0, 0.0));
                        displayScene *= max(_PilotVisionExposure, 0.01);
                        float3 amplified = max(
                            displayScene *
                            max(_PilotVisionContrast, 0.01) *
                            max(_PilotVisionGain, 0.01) +
                            _PilotVisionBrightness,
                            float3(0.0, 0.0, 0.0));
                        amplified = pow(
                            amplified,
                            max(_PilotVisionGamma, 0.01));
                        palette = PilotVisionSrgbToLinear3(
                            max(amplified, float3(0.0, 0.0, 0.0)));
                        palette *= tint *
                            max(_PilotVisionFlirIntensity, 0.0);
                        float blackLevel = max(_PilotVisionBlackLevel, 0.0);
                        float blackLinear = blackLevel <= 0.04045
                            ? blackLevel / 12.92
                            : pow(
                                (blackLevel + 0.055) / 1.055,
                                2.4);
                        palette = max(palette, tint * blackLinear);

                        if (_PilotVisionLightAmpBloom > 0.001)
                        {
                            float2 bloomTexel = 1.0 / max(
                                _PilotVisionFeedSize.xy,
                                float2(1.0, 1.0));
                            float2 bloomOffset = bloomTexel * 4.0;
                            float3 bloomSample = PilotVisionLinearToSrgb3(
                                max(
                                    tex2D(
                                        _MainTex,
                                        sceneFeedUV + float2(bloomOffset.x, 0.0)).rgb,
                                    0.0));
                            bloomSample += PilotVisionLinearToSrgb3(
                                max(
                                    tex2D(
                                        _MainTex,
                                        sceneFeedUV - float2(bloomOffset.x, 0.0)).rgb,
                                    0.0));
                            bloomSample += PilotVisionLinearToSrgb3(
                                max(
                                    tex2D(
                                        _MainTex,
                                        sceneFeedUV + float2(0.0, bloomOffset.y)).rgb,
                                    0.0));
                            bloomSample += PilotVisionLinearToSrgb3(
                                max(
                                    tex2D(
                                        _MainTex,
                                        sceneFeedUV - float2(0.0, bloomOffset.y)).rgb,
                                    0.0));
                            bloomSample *= 0.25 *
                                max(_PilotVisionExposure, 0.01);
                            float3 bloomDisplay = max(
                                bloomSample - 0.55,
                                float3(0.0, 0.0, 0.0));
                            float3 bloomLinear = PilotVisionSrgbToLinear3(
                                bloomDisplay) *
                                max(_PilotVisionLightAmpBloom, 0.0);
                            palette += bloomLinear * tint;
                        }
                    }

                    if (_PilotVisionVisionMode >= 1.5)
                    {
                        PilotVisionApplySensorNoiseAndScanlines(
                            palette,
                            pixel);
                    }

                    palette = max(palette, 0.0);
                    palette *= max(_PilotVisionManualGain, 0.0001);
                palette *= 1.0 - saturate(
                    _PilotVisionExplosionInsideSmoke) * 0.45;

                    float3 rawFireDebugChannels = float3(0.0, 0.0, 0.0);
                    if (_PilotVisionVisionMode < 1.5)
                    {
                        float flirPeak = max(
                            max(_PilotVisionOverlayColor.r,
                                max(_PilotVisionOverlayColor.g,
                                    _PilotVisionOverlayColor.b)),
                            0.0) *
                            max(_PilotVisionFlirIntensity, 0.0) *
                            max(_PilotVisionManualGain, 0.0001);
                        float heatPeak = max(1.0, flirPeak);
                        float3 heatColor = float3(
                            heatPeak,
                            heatPeak,
                            heatPeak);

                        // Raw-fire presentation. The game's fire owns the
                        // particle shape; this layer only lifts structured
                        // fire pixels toward white-hot (and lets BHOT invert
                        // them to black). It never draws a quad or changes
                        // exposure.
                        if ((_PilotVisionRawFireHeat > 0.5 ||
                             _PilotVisionRawFireDebug > 0.5) &&
                            _PilotVisionFireMaskActive < 0.5)
                        {
                            float2 fireTexel = 1.0 / max(
                                _PilotVisionFeedSize.xy,
                                float2(1.0, 1.0));
                            float fireDilate = max(
                                _PilotVisionRawFireDilate,
                                0.5);
                            float2 fireOx = float2(
                                fireTexel.x * fireDilate,
                                0.0);
                            float2 fireOy = float2(
                                0.0,
                                fireTexel.y * fireDilate);
                            float fireExposure = max(
                                _PilotVisionExposure,
                                0.01);
                            float3 cL = tex2D(
                                _MainTex,
                                sceneFeedUV - fireOx).rgb * fireExposure;
                            float3 cR = tex2D(
                                _MainTex,
                                sceneFeedUV + fireOx).rgb * fireExposure;
                            float3 cD = tex2D(
                                _MainTex,
                                sceneFeedUV - fireOy).rgb * fireExposure;
                            float3 cU = tex2D(
                                _MainTex,
                                sceneFeedUV + fireOy).rgb * fireExposure;

                            float3 rawFireCenter = tex2D(
                                _MainTex,
                                colorUV).rgb * fireExposure;
                            float fireL = dot(
                                rawFireCenter,
                                float3(0.299, 0.587, 0.114));
                            float fireLn = 0.25 * (
                                dot(cL, float3(0.299, 0.587, 0.114)) +
                                dot(cR, float3(0.299, 0.587, 0.114)) +
                                dot(cD, float3(0.299, 0.587, 0.114)) +
                                dot(cU, float3(0.299, 0.587, 0.114)));

                            float fireDetail = saturate(
                                (fireL - fireLn) /
                                max(fireLn, 0.02) *
                                _PilotVisionRawFireDetail);
                            float warm0 = PilotVisionRawWarmth(rawFireCenter);
                            float warmL = PilotVisionRawWarmth(cL);
                            float warmR = PilotVisionRawWarmth(cR);
                            float warmD = PilotVisionRawWarmth(cD);
                            float warmU = PilotVisionRawWarmth(cU);
                            float fireWarm = max(
                                warm0,
                                max(max(warmL, warmR),
                                    max(warmD, warmU)));

                            // Detail alone is a one-sided unsharp mask;
                            // neutral building and terrain edges must
                            // never qualify as fire. Require warmth.
                            float fireWarmGate = smoothstep(
                                0.05,
                                max(_PilotVisionRawFireWarm, 0.10),
                                fireWarm);
                            float redDom = saturate(
                                (rawFireCenter.r - max(
                                    rawFireCenter.g,
                                    rawFireCenter.b)) /
                                max(rawFireCenter.r, 0.0001));
                            float fireRedGate = smoothstep(
                                0.06,
                                0.18,
                                redDom);
                            float fireDetailGated =
                                fireDetail * fireWarmGate * fireRedGate;
                            float rawFireLuma = fireL / fireExposure;
                            float fireGate = smoothstep(
                                _PilotVisionRawFireThreshold,
                                _PilotVisionRawFireThreshold +
                                    _PilotVisionRawFireFeather,
                                rawFireLuma);
                            float fillLevel = clamp(
                                _PilotVisionRawFireFillLevel,
                                0.05,
                                0.99);
                            float fireClip = smoothstep(
                                fillLevel,
                                min(fillLevel + 0.12, 0.999),
                                rawFireLuma);
                            float fireCoreFill =
                                fireClip *
                                smoothstep(0.10, 0.45, fireWarm) *
                                fireRedGate;
                            float fireCore = saturate(max(
                                fireGate * fireDetailGated,
                                fireCoreFill));
                            fireCore *= 1.0 - saturate(
                                _PilotVisionExplosionInsideSmoke) * 0.45;

                            // Soft glow halo around hot fire pixels using
                            // the existing dilation taps plus an optional
                            // wider ring, gated by raw pre-AE luma, warmth
                            // and red dominance (rejects sunlit sand).
                            float rawGlowLevel = clamp(
                                _PilotVisionRawFireGlowLevel,
                                0.0,
                                1.0);
                            float rawGlowFeather = max(
                                _PilotVisionRawFireGlowFeather,
                                0.001);
                            float rawGlowWarm = max(
                                _PilotVisionRawFireWarm,
                                0.10);
                            float rawGlowRed = clamp(
                                _PilotVisionRawFireGlowRed,
                                0.0,
                                1.0);
                            float invFireExposure = 1.0 / max(
                                fireExposure,
                                0.01);
                            float3 rawL = cL * invFireExposure;
                            float3 rawR = cR * invFireExposure;
                            float3 rawD = cD * invFireExposure;
                            float3 rawU = cU * invFireExposure;
                            float glowRing = 0.25 * (
                                PilotVisionRawFireGlowWeight(
                                    rawL,
                                    rawGlowLevel,
                                    rawGlowFeather,
                                    rawGlowWarm,
                                    rawGlowRed) +
                                PilotVisionRawFireGlowWeight(
                                    rawR,
                                    rawGlowLevel,
                                    rawGlowFeather,
                                    rawGlowWarm,
                                    rawGlowRed) +
                                PilotVisionRawFireGlowWeight(
                                    rawD,
                                    rawGlowLevel,
                                    rawGlowFeather,
                                    rawGlowWarm,
                                    rawGlowRed) +
                                PilotVisionRawFireGlowWeight(
                                    rawU,
                                    rawGlowLevel,
                                    rawGlowFeather,
                                    rawGlowWarm,
                                    rawGlowRed));
                            // Require a genuinely filled fire neighbour (or
                            // own core) so sunlit warm terrain never glows.
                            float neighborFill = 0.25 * (
                                PilotVisionRawFireGlowWeight(
                                    rawL,
                                    fillLevel,
                                    0.12,
                                    rawGlowWarm,
                                    rawGlowRed) +
                                PilotVisionRawFireGlowWeight(
                                    rawR,
                                    fillLevel,
                                    0.12,
                                    rawGlowWarm,
                                    rawGlowRed) +
                                PilotVisionRawFireGlowWeight(
                                    rawD,
                                    fillLevel,
                                    0.12,
                                    rawGlowWarm,
                                    rawGlowRed) +
                                PilotVisionRawFireGlowWeight(
                                    rawU,
                                    fillLevel,
                                    0.12,
                                    rawGlowWarm,
                                    rawGlowRed));
                            bool glowNearFire =
                                fireCore > 0.005 || neighborFill > 0.005;
                            if (!glowNearFire)
                            {
                                glowRing = 0.0;
                            }
                            if (_PilotVisionRawFireGlow > 0.0001 &&
                                glowNearFire)
                            {
                                float2 wideStep = fireTexel * max(
                                    _PilotVisionRawFireGlowRadius,
                                    fireDilate * 1.5);
                                if (PilotVisionPixelGridOn())
                                {
                                    float2 block =
                                        PilotVisionPixelBlockUV();
                                    wideStep = float2(
                                        max(block.x, wideStep.x),
                                        max(block.y, wideStep.y));
                                }

                                float2 diag = float2(
                                    wideStep.x,
                                    wideStep.y) * 0.70710678;
                                float wideRing = 0.25 * (
                                    PilotVisionRawFireGlowWeight(
                                        tex2D(_MainTex, sceneFeedUV + float2(diag.x, diag.y)).rgb,
                                        rawGlowLevel,
                                        rawGlowFeather,
                                        rawGlowWarm,
                                        rawGlowRed) +
                                    PilotVisionRawFireGlowWeight(
                                        tex2D(_MainTex, sceneFeedUV + float2(-diag.x, diag.y)).rgb,
                                        rawGlowLevel,
                                        rawGlowFeather,
                                        rawGlowWarm,
                                        rawGlowRed) +
                                    PilotVisionRawFireGlowWeight(
                                        tex2D(_MainTex, sceneFeedUV + float2(diag.x, -diag.y)).rgb,
                                        rawGlowLevel,
                                        rawGlowFeather,
                                        rawGlowWarm,
                                        rawGlowRed) +
                                    PilotVisionRawFireGlowWeight(
                                        tex2D(_MainTex, sceneFeedUV + float2(-diag.x, -diag.y)).rgb,
                                        rawGlowLevel,
                                        rawGlowFeather,
                                        rawGlowWarm,
                                        rawGlowRed));
                                glowRing = saturate(max(
                                    glowRing,
                                    wideRing * 0.85));
                            }

                            if (fireCore > 0.0001)
                            {
                                float fireTintLuma = dot(
                                    max(
                                        _PilotVisionOverlayColor.rgb,
                                        float3(0.0, 0.0, 0.0)),
                                    float3(0.299, 0.587, 0.114));
                                float fireColorLuma = dot(
                                    palette,
                                    float3(0.299, 0.587, 0.114));
                                float fireRequired = saturate(
                                    (fireTintLuma - fireColorLuma) /
                                    max(
                                        1.0 - fireColorLuma,
                                        0.0001));
                                float fireStrong = smoothstep(
                                    0.45,
                                    0.75,
                                    fireCore);
                                float fireLift = saturate(max(
                                    fireCore *
                                        max(_PilotVisionRawFireStrength, 0.0),
                                    fireRequired *
                                        fireStrong *
                                        _PilotVisionRawFirePolarityAssist));
                                palette = lerp(
                                    palette,
                                    heatColor,
                                    fireLift);
                            }

                            float fireGlow = saturate(
                                glowRing *
                                max(_PilotVisionRawFireGlow, 0.0) *
                                1.6);
                            if (fireGlow > 0.0001)
                            {
                                float fireTintLuma = dot(
                                    max(
                                        _PilotVisionOverlayColor.rgb,
                                        float3(0.0, 0.0, 0.0)),
                                    float3(0.299, 0.587, 0.114));
                                float fireColorLuma = dot(
                                    palette,
                                    float3(0.299, 0.587, 0.114));
                                float glowRequired = saturate(
                                    (fireTintLuma - fireColorLuma) /
                                    max(1.0 - fireColorLuma, 0.0001));
                                float glowStrong = smoothstep(
                                    0.25,
                                    0.65,
                                    fireGlow);
                                float glowLift = saturate(max(
                                    fireGlow * 0.85,
                                    glowRequired *
                                        glowStrong *
                                        _PilotVisionRawFirePolarityAssist));
                                palette = lerp(
                                    palette,
                                    heatColor,
                                    glowLift);
                            }

                            if (_PilotVisionRawFireDebug > 0.5)
                            {
                                rawFireDebugChannels = float3(
                                    fireCore,
                                    fireWarm,
                                    fireDetail);
                            }
                        }

                        float silhouetteCoverage;
                        float silhouetteHeat;
                        float silhouetteEdge;
                        PilotVisionThermalSilhouette(
                            maskFeedUV,
                            silhouetteCoverage,
                            silhouetteHeat,
                            silhouetteEdge);
                        float4 fireSample =
                            PilotVisionFireMaskSample(sceneFeedUV);
                        float smokeMask = fireSample.g;
                        float smokeSuppression = saturate(
                            _PilotVisionFireSmokeSuppression);
                        float fireMask = saturate(
                            fireSample.r -
                            smokeMask * smokeSuppression);
                        float fireCore = saturate(
                            smoothstep(0.02, 0.24, fireMask) *
                            _PilotVisionFireCoreBoost);
                        float effectHeat =
                            PilotVisionThermalEffectHeat(
                                sceneFeedUV,
                                luma);
                        float bodyGlow = 0.0;
                        if (_PilotVisionThermalMaskActive < 0.5)
                        {
                            // Ground/ship fallback only. Aircraft body heat
                            // is always drawn from the mesh mask.
                            bodyGlow =
                                PilotVisionThermalBodyGlow(sceneFeedUV);
                        }

                        effectHeat *= (1.0 - fireCore);
                        // Mesh silhouette fill is deferred until after the
                        // BHOT inversion so its color cannot be inverted a
                        // second time. Coverage drives shape; heat only
                        // drives tone.
                        bodyFillCoverage = saturate(max(
                            silhouetteCoverage,
                            bodyGlow));
                        bodyFillHeat = saturate(max(
                            silhouetteHeat,
                            bodyGlow));
                        bodyFillEdge = saturate(silhouetteEdge);
                        bodyFillAlpha = _PilotVisionThermalMaskActive > 0.5
                            ? saturate(_PilotVisionThermalMaskOpacity)
                            : saturate(_PilotVisionThermalHeatOpacity);

                        if (effectHeat > 0.0001)
                        {
                            palette = lerp(
                                palette,
                                heatColor,
                                saturate(
                                    effectHeat *
                                    _PilotVisionThermalEffectOpacity));
                        }

                        float heatHaze = saturate(fireSample.b);
                        if (heatHaze > 0.0001)
                        {
                            float haze = smoothstep(
                                0.02,
                                0.40,
                                heatHaze);
                            palette = lerp(
                                palette,
                                heatColor,
                                saturate(
                                    haze *
                                    _PilotVisionHeatHazeOpacity));
                        }

                        if (fireCore > 0.0001)
                        {
                            palette = lerp(
                                palette,
                                heatColor,
                                saturate(
                                    fireCore *
                                    _PilotVisionFireMaskOpacity));
                        }

                        if (_PilotVisionPlumeActive > 0.5)
                        {
                            float plume = tex2D(
                                _PilotVisionPlumeMask,
                                sceneFeedUV).r;
                            float plumeGlow =
                                tex2D(
                                    _PilotVisionPlumeMask,
                                    sceneFeedUV +
                                    float2(0.003, 0.0)).r +
                                tex2D(
                                    _PilotVisionPlumeMask,
                                    sceneFeedUV -
                                    float2(0.003, 0.0)).r;
                            plume = saturate(
                                plume + plumeGlow * 0.18);
                            if (plume > 0.0001)
                            {
                                palette = lerp(
                                    palette,
                                    heatColor,
                                    saturate(
                                        plume *
                                        _PilotVisionPlumeOpacity));
                            }
                        }

                        float fireGlow =
                            PilotVisionFireMaskGlow(sceneFeedUV);
                        if (fireGlow > 0.0001)
                        {
                            palette = lerp(
                                palette,
                                heatColor,
                                saturate(
                                    fireGlow *
                                    _PilotVisionFireMaskGlow));
                        }

                        float zoomScan = lerp(
                            0.35,
                            1.0,
                            saturate((_PilotVisionZoom - 1.0) / 9.0));
                        float localScan = 0.5 + 0.5 * sin(
                            pixel.y *
                            max(_PilotVisionFireballScanlineFrequency, 0.2));
                        float scanBoost =
                            saturate(_PilotVisionFireballScanlineBoost) *
                            saturate(effectHeat + bodyFillHeat * 0.5) *
                            zoomScan;
                        if (scanBoost > 0.0001)
                        {
                            palette *= lerp(1.0, localScan, scanBoost);
                        }

                        if (_PilotVisionExplosionDebug < 0.5 &&
                            _PilotVisionRawFireDebug < 0.5 &&
                            bodyFillAlpha > 0.0001)
                        {
                            // Thermal silhouette fill is composited in the
                            // shared WHOT-domain tone image. The final BHOT
                            // inversion automatically turns hot silhouettes
                            // dark/black with the same shape and gradient.
                            float heat = saturate(bodyFillHeat);
                            float heatPresence =
                                smoothstep(0.02, 0.35, heat);
                            float intensity = max(
                                _PilotVisionFlirIntensity,
                                0.0);
                            float3 tint = max(
                                _PilotVisionOverlayColor.rgb,
                                0.0);
                            float3 fillColor = tint *
                                PilotVisionSrgbToLinear1(
                                    lerp(0.68, 1.0, heat)) *
                                intensity * 1.15;
                            float fillAlpha = saturate(
                                bodyFillCoverage *
                                bodyFillAlpha *
                                heatPresence);
                            if (fillAlpha > 0.0001)
                            {
                                palette = lerp(
                                    palette,
                                    fillColor,
                                    fillAlpha);
                            }

                            float edgeAlpha = saturate(
                                bodyFillEdge *
                                bodyFillAlpha *
                                0.48 *
                                heatPresence);
                            if (edgeAlpha > 0.0001)
                            {
                                palette = lerp(
                                    palette,
                                    fillColor,
                                    edgeAlpha);
                            }
                        }

                    }

                    if (_PilotVisionExplosionActive > 0.5)
                    {
                        float4 explosion = tex2D(
                            _PilotVisionExplosionMask,
                            sceneFeedUV);
                        // Thermal modes use the FLIR palette. Natural
                        // modes keep the game's raw fire/smoke and only
                        // add a warm fire core + dust tint.
                        bool thermalMode =
                            _PilotVisionVisionMode < 1.5;
                        float3 flirTint =
                            _PilotVisionOverlayColor.rgb;
                        float3 hotCore = lerp(
                            flirTint,
                            float3(1.0, 1.0, 1.0),
                            thermalMode
                                ? clamp(
                                    _PilotVisionExplosionThermalCore,
                                    0.0,
                                    1.0)
                                : 0.45);
                        float3 explosionHeat = hotCore;
                        float3 dustColor = hotCore * 0.55;
                        float3 naturalFireColor =
                            float3(1.0, 0.42, 0.12);
                        float3 naturalDustColor =
                            float3(0.48, 0.44, 0.38);

                        float explosionCore = saturate(
                            explosion.r *
                            max(_PilotVisionExplosionCoreBoost, 0.0));
                        // G = hot smoke (emits), A = cooled smoke
                        // (absorbs). The prefab path splits smoke by
                        // age, so the cloud warms then inverts.
                        float explosionHotSmoke = saturate(
                            explosion.g *
                            (_PilotVisionVisionMode >= 1.5
                                ? 1.35
                                : 1.0));
                        float explosionColdSmoke = saturate(
                            explosion.a *
                            saturate(_PilotVisionExplosionSmokeDarken) *
                            1.25);
                        float explosionDust = saturate(
                            explosion.b *
                            saturate(_PilotVisionExplosionDust));

                        if (thermalMode)
                        {
                            palette = lerp(
                                palette,
                                explosionHeat,
                                explosionCore);
                            palette = lerp(
                                palette,
                                explosionHeat,
                                explosionHotSmoke *
                                (thermalMode
                                    ? clamp(
                                        _PilotVisionExplosionThermalHotSmoke,
                                        0.0,
                                        1.0)
                                    : 0.35));
                            palette *= 1.0 - explosionColdSmoke;

                            palette = lerp(
                                palette,
                                dustColor,
                                explosionDust * 0.35);
                        }
                        else
                        {
                            // Natural presentation: the raw scene already
                            // carries fire and smoke. Add only a warm
                            // fire-core tint and a subtle dust wash.
                            palette = lerp(
                                palette,
                                naturalFireColor,
                                explosionCore * 0.45);
                            palette = lerp(
                                palette,
                                naturalDustColor,
                                explosionDust * 0.15);
                        }

                        if (_PilotVisionExplosionNukeActive > 0.5)
                        {
                            float nukeGlow = saturate(
                                explosion.b *
                                max(
                                    _PilotVisionExplosionNukeOpacity,
                                    0.0));
                            palette = lerp(
                                palette,
                                _PilotVisionExplosionNukeColor.rgb,
                                nukeGlow);
                        }

                        float explosionScan =
                            0.5 +
                            0.5 * sin(
                                sceneFeedUV.y *
                                max(_PilotVisionFeedSize.y, 1.0) *
                                1.7);
                        float explosionScanBoost =
                            saturate(explosionCore) *
                            saturate(_PilotVisionFireballScanlineBoost) *
                            0.35;
                        palette *= lerp(
                            1.0,
                            explosionScan,
                            explosionScanBoost);

                        float debugCoverage = max(
                            explosion.r,
                            max(
                                explosion.g,
                                max(explosion.b, explosion.a)));
                        if (_PilotVisionExplosionDebug > 0.5 &&
                            debugCoverage > 0.02)
                        {
                            float3 debugColor = float3(
                                explosion.r,
                                explosion.g,
                                explosion.b);
                            if (_PilotVisionExplosionNukeActive > 0.5)
                            {
                                debugColor = lerp(
                                    debugColor,
                                    _PilotVisionExplosionNukeColor.rgb,
                                    0.55);
                            }

                            palette = lerp(
                                palette,
                                debugColor,
                                0.25);
                        }

                        if (_PilotVisionExplosionGlow.w > 0.0001 &&
                            PilotVisionSourceInFront(
                                _PilotVisionExplosionGlow.xy,
                                _PilotVisionExplosionGlowColor.a))
                        {
                            float glowAspect = max(
                                _PilotVisionAspect,
                                0.1);
                            float2 glowDelta =
                                (sceneFeedUV -
                                 _PilotVisionExplosionGlow.xy) *
                                float2(glowAspect, 1.0);
                            float glowRadius = max(
                                _PilotVisionExplosionGlow.z,
                                0.001);
                            float glow = 1.0 - smoothstep(
                                glowRadius * 0.15,
                                glowRadius,
                                length(glowDelta));
                            palette +=
                                _PilotVisionExplosionGlowColor.rgb *
                                glow *
                                _PilotVisionExplosionGlow.w;
                        }

                        if (_PilotVisionExplosionEmbers > 0.0001 &&
                            explosionCore > 0.05)
                        {
                            float2 emberCell = floor(pixel * 0.75);
                            float emberHash = frac(
                                sin(dot(
                                    emberCell +
                                    floor(_Time.y * 8.0),
                                    float2(12.9898, 78.233))) *
                                43758.5453);
                            float ember = step(0.996, emberHash) *
                                smoothstep(0.05, 0.5, explosionCore);
                            float3 emberColor = thermalMode
                                ? explosionHeat
                                : float3(1.0, 0.55, 0.16);
                            palette += emberColor * ember *
                                _PilotVisionExplosionEmbers;
                        }
                    }

                    if (_PilotVisionVisionMode < 1.5)
                    {
                        if (_PilotVisionRawFireDebug > 0.5)
                        {
                            palette = saturate(rawFireDebugChannels);
                        }
                        else
                        {
                            // Soft clip the shared WHOT-domain palette in
                            // display space before the polarity flip so the
                            // knee is independent of palette intensity/tint
                            // and BHOT is an exact inversion of the same
                            // clipped thermal image.
                            float3 clippedDisplay = float3(
                                PilotVisionLinearToSrgb1(palette.r),
                                PilotVisionLinearToSrgb1(palette.g),
                                PilotVisionLinearToSrgb1(palette.b));
                            clippedDisplay = PilotVisionSoftClipColor(
                                max(clippedDisplay, 0.0),
                                _PilotVisionWhiteClipKnee);
                            palette = float3(
                                PilotVisionSrgbToLinear1(clippedDisplay.r),
                                PilotVisionSrgbToLinear1(clippedDisplay.g),
                                PilotVisionSrgbToLinear1(clippedDisplay.b));
                        }
                    }

                    // WHOT is the shared thermal image. BHOT is one exact
                    // display-space polarity inversion of the finished WHOT
                    // image: neutral palettes become the literal negative
                    // (1 - display), colored palettes keep their hue while
                    // their luminance is inverted. Exposure, tone, overlays
                    // and white clip are already shared here, and sensor
                    // noise/scanlines are applied after polarity.
                    if (_PilotVisionPolarity > 0.5 &&
                        _PilotVisionVisionMode < 1.5 &&
                        _PilotVisionExplosionDebug < 0.5 &&
                        _PilotVisionRawFireDebug < 0.5)
                    {
                        float3 whotDisplay = float3(
                            saturate(PilotVisionLinearToSrgb1(palette.r)),
                            saturate(PilotVisionLinearToSrgb1(palette.g)),
                            saturate(PilotVisionLinearToSrgb1(palette.b)));
                        float3 lumaWeights = float3(0.299, 0.587, 0.114);
                        float whotLuma = dot(whotDisplay, lumaWeights);
                        float bhotLuma = saturate(1.0 - whotLuma);
                        float3 chroma;
                        if (whotLuma > 0.001)
                        {
                            chroma = whotDisplay / whotLuma;
                        }
                        else
                        {
                            float3 tint = max(
                                _PilotVisionOverlayColor.rgb,
                                float3(0.0, 0.0, 0.0));
                            float tintLuma = dot(tint, lumaWeights);
                            chroma = tintLuma > 0.0001
                                ? tint / tintLuma
                                : float3(1.0, 1.0, 1.0);
                        }

                        // Preserve the inverted luminance and hue without
                        // a saturated color plateau: when the scaled chroma
                        // exceeds display white, desaturate toward white
                        // instead of clipping channels.
                        float3 bhotDisplay = chroma * bhotLuma;
                        float maxC = max(
                            bhotDisplay.r,
                            max(bhotDisplay.g, bhotDisplay.b));
                        if (maxC > 1.0)
                        {
                            float3 whitePoint = float3(
                                bhotLuma,
                                bhotLuma,
                                bhotLuma);
                            float desat = saturate(
                                (maxC - 1.0) /
                                max(maxC - bhotLuma, 0.0001));
                            bhotDisplay = lerp(
                                bhotDisplay,
                                whitePoint,
                                desat);
                        }

                        bhotDisplay = saturate(bhotDisplay);
                        palette = float3(
                            PilotVisionSrgbToLinear1(bhotDisplay.r),
                            PilotVisionSrgbToLinear1(bhotDisplay.g),
                            PilotVisionSrgbToLinear1(bhotDisplay.b));
                    }

                    if (_PilotVisionVisionMode < 1.5 &&
                        _PilotVisionRawFireDebug < 0.5)
                    {
                        palette = max(palette, 0.0);
                        PilotVisionApplySensorNoiseAndScanlines(
                            palette,
                            pixel);
                        palette = max(palette, 0.0);
                    }

                    float deadPixel = PilotVisionSensorDeadPixel(
                        rawFeedUV);
                    if (_PilotVisionRawFireDebug < 0.5 &&
                        deadPixel > 0.5)
                    {
                        palette = lerp(
                            palette,
                            _PilotVisionSensorDeadPixelColor.rgb,
                            1.0);
                    }

                    if (_PilotVisionRawFireDebug < 0.5 &&
                        _PilotVisionStartupMode > 5.5 &&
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

                if (_PilotVisionTargetOpacity > 0.0001 &&
                    targetCount > 0 &&
                    _PilotVisionRawFireDebug < 0.5)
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

                        // Cheap bounds reject: most screen pixels miss
                        // every marker, so avoid shape/texture evaluation.
                        float2 local = abs(p) - hp;
                        float bounds = thickness * 2.0 + aa * 2.0;
                        if (local.x > bounds || local.y > bounds)
                        {
                            continue;
                        }

                        float shape = 0.0;
                        bool customTextureColor = false;
                        float3 markerRgb = _PilotVisionTargetColor.rgb;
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
                            float4 marker = tex2Dlod(
                                _PilotVisionTargetTexture,
                                float4(saturate(textureUV), 0.0, 0.0));
                            shape = marker.a * inside;
                            customTextureColor = _PilotVisionTargetTextureUseColor > 0.5;

                            if (customTextureColor)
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

                // Match target markers: sample the contour in raw camera
                // space, snapped to the digital zoom grid when active, so
                // pixelation and sensor distortion cannot drift the
                // outline away from the mask.
                float contourGlow = 0.0;
                float contour = 0.0;
                if (windowMask > 0.0001 &&
                    _PilotVisionRawFireDebug < 0.5)
                {
                    contour = PilotVisionTargetContour(
                        maskFeedUV,
                        contourGlow) * windowMask;
                }
                if (contour > 0.0001)
                {
                    PilotVisionComposite(
                        outRgb,
                        outAlpha,
                        contour,
                        _PilotVisionTargetContourColor.rgb);
                }

                if (contourGlow > 0.0001 &&
                    _PilotVisionSymbologyGlowIntensity > 0.001)
                {
                    outRgb += PilotVisionApplyGlow(
                        _PilotVisionTargetContourColor.rgb *
                        contourGlow * windowMask,
                        _PilotVisionSymbologyGlowIntensity,
                        _PilotVisionSymbologyGlowPower);
                }

                float3 markerColor = _PilotVisionTargetColor.rgb;
                if (customWeight > 0.0001)
                {
                    markerColor = customColor / customWeight;
                }

                targetMask *= _PilotVisionTargetOpacity;
                outRgb = markerColor * targetMask +
                         outRgb * (1.0 - targetMask);
                outAlpha = targetMask + outAlpha * (1.0 - targetMask);


                // Game-tied HMD boot reveal. Phases:
                // 1 initial delay (nothing), 2 ladder (frame draw-on),
                // 3 tape (scan reveal), 4 zoom/lock, 5 apps, 6 hold.
                float bootReveal = 1.0;
                if (_PilotVisionBootActive > 0.5)
                {
                    float bootPhase = _PilotVisionBootPhase;
                    if (bootPhase < 1.5)
                    {
                        bootReveal = 0.0;
                    }
                    else if (bootPhase < 2.5)
                    {
                        bootReveal = 0.0;
                    }
                    else if (bootPhase < 3.5)
                    {
                        float scan = saturate(_PilotVisionBootScan);
                        float v = rawFeedUV.y;
                        bootReveal = smoothstep(
                            1.0 - scan - 0.06,
                            1.0 - scan + 0.02,
                            v);
                    }
                    else if (bootPhase < 4.5)
                    {
                        bootReveal = smoothstep(
                            0.0,
                            0.35,
                            saturate(_PilotVisionBootPhaseProgress));
                    }
                }

                outRgb *= bootReveal;
                outAlpha *= bootReveal;

                float4 frameRect = PilotVisionEffectiveWindow();
                float sdf = PilotVisionRoundedRectSDF(
                    uv,
                    frameRect,
                    _PilotVisionCornerRadius,
                    _PilotVisionAspect);
                float inside = -sdf;
                float aa = max(_PilotVisionFrameAA, 0.0005);
                float borderWidth = max(_PilotVisionBorderWidth, 0.0001);
                float glowWidth = max(_PilotVisionGlowWidth, 0.0001);
                float frameCore = 0.0;
                float frameGlow = 0.0;
                float shadow = 0.0;
                if (_PilotVisionFrameStyle > 2.5)
                {
                    float absoluteSdf = abs(sdf);
                    frameCore = 1.0 - smoothstep(
                        borderWidth,
                        borderWidth + max(_PilotVisionFeather * 0.5, aa),
                        absoluteSdf);
                    frameGlow = 1.0 - smoothstep(
                        0.0,
                        glowWidth,
                        absoluteSdf);
                    if (sdf > 0.0)
                    {
                        shadow = 1.0 - smoothstep(
                            0.0,
                            max(_PilotVisionShadowWidth, 0.0001),
                            sdf);
                    }
                }
                else
                {
                    float edgeIn = smoothstep(-aa, aa, inside);
                    frameCore = edgeIn * (1.0 - smoothstep(
                        borderWidth - aa,
                        borderWidth + aa,
                        inside));
                    if (_PilotVisionFrameStyle > 1.5)
                    {
                        float ringInset = borderWidth * 2.2;
                        float ringWidth = borderWidth * 0.65;
                        float ring = PilotVisionSdfBand(
                            inside,
                            ringInset,
                            ringInset + ringWidth,
                            aa);
                        frameCore = max(frameCore, ring * 0.85);
                    }

                    float glowFalloff = saturate(
                        1.0 - max(inside, 0.0) / glowWidth);
                    frameGlow = pow(glowFalloff, 1.6) * edgeIn;
                }

                // Ladder phase: reveal the frame perimeter clockwise with
                // a soft leading head.
                float sweepMask = 1.0;
                float bootHead = 0.0;
                if (_PilotVisionBootActive > 0.5 &&
                    _PilotVisionBootPhase <= 2.5)
                {
                    float draw = saturate(_PilotVisionBootFrameDraw);
                    if (draw < 0.999)
                    {
                        float2 rel = (uv - frameRect.xy) /
                            max(frameRect.zw, 0.00001);
                        float angle01 = frac(
                            atan2(rel.x, rel.y) / 6.2831853 + 1.0);
                        sweepMask = draw <= 0.0005
                            ? 0.0
                            : 1.0 - smoothstep(
                                draw - 0.006,
                                draw + 0.006,
                                angle01);
                        if (draw > 0.001)
                        {
                            bootHead = exp(-pow(
                                (angle01 - draw) / 0.035,
                                2.0));
                        }
                    }
                }

                frameCore *= sweepMask;
                frameGlow *= sweepMask;

                float frameColorAlpha = saturate(_PilotVisionFrameColor.a);
                float frameVisibility = _PilotVisionFrameOpacity *
                                        frameColorAlpha;
                float frameAlpha = saturate(
                    frameCore * _PilotVisionFrameBrightness +
                    frameGlow * _PilotVisionGlowBrightness * 0.35);
                frameAlpha *= frameVisibility;

                // Classic outward shadow is only available in Classic style
                // and scales with frame visibility instead of lingering when
                // the frame is hidden.
                float shadowAlpha = 0.0;
                if (_PilotVisionFrameStyle > 2.5 &&
                    sdf > 0.0 &&
                    _PilotVisionShadowOpacity > 0.001 &&
                    frameVisibility > 0.001)
                {
                    shadowAlpha = saturate(
                        shadow *
                        _PilotVisionShadowOpacity *
                        frameVisibility);
                    outRgb *= (1.0 - shadowAlpha);
                    outAlpha = outAlpha + shadowAlpha * (1.0 - outAlpha);
                }

                float3 frameRgb = _PilotVisionFrameColor.rgb;
                outRgb = frameRgb * frameAlpha +
                         outRgb * (1.0 - frameAlpha);
                outAlpha = frameAlpha + outAlpha * (1.0 - frameAlpha);

                // Subtle additive symbology glow on the frame, matching the
                // game's 0.2-intensity soft-compressed HUD halo.
                if (_PilotVisionSymbologyGlowIntensity > 0.001 &&
                    _PilotVisionSymbologyGlowRadius > 0.0001 &&
                    frameVisibility > 0.001)
                {
                    float borderDistance;
                    if (_PilotVisionFrameStyle > 2.5)
                    {
                        borderDistance = max(
                            abs(sdf) - borderWidth,
                            0.0);
                    }
                    else
                    {
                        // Distance from the inset border band.
                        borderDistance = max(
                            max(inside - borderWidth, -inside),
                            0.0);
                    }

                    float haloRadius = max(
                        _PilotVisionSymbologyGlowRadius,
                        0.0001);
                    float halo = PilotVisionGlowFalloff(
                        borderDistance,
                        haloRadius);
                    if (_PilotVisionFrameStyle <= 2.5)
                    {
                        halo *= smoothstep(
                            -aa * 2.0,
                            aa * 2.0,
                            inside);
                    }

                    halo *= sweepMask;
                    outRgb += PilotVisionApplyGlow(
                        frameRgb * halo * frameVisibility,
                        _PilotVisionSymbologyGlowIntensity,
                        _PilotVisionSymbologyGlowPower);
                }

                if (bootHead > 0.0001)
                {
                    outRgb += frameRgb * bootHead *
                              frameVisibility * 0.85;
                }

                // Tape phase scan bar across the window.
                if (_PilotVisionBootActive > 0.5 &&
                    _PilotVisionBootPhase > 2.5 &&
                    _PilotVisionBootPhase < 3.5 &&
                    frameVisibility > 0.001)
                {
                    float scan = saturate(_PilotVisionBootScan);
                    float scanY = 1.0 - scan;
                    float scanBand = exp(-pow(
                        (rawFeedUV.y - scanY) / 0.026,
                        2.0)) *
                        (1.0 - smoothstep(0.97, 1.0, scan));
                    outRgb += frameRgb * scanBand * windowMask *
                              frameVisibility * 0.55;
                }

                clip(max(
                    outAlpha,
                    max(outRgb.r, max(outRgb.g, outRgb.b))) - 0.001);
                return float4(outRgb, outAlpha);
            }
            ENDCG
        }
    }

    Fallback Off
}
