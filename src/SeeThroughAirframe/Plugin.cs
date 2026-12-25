using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Configuration;
using Stopwatch = System.Diagnostics.Stopwatch;
using NuclearOption.MissionEditorScripts;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SeeThroughAirframe
{
    [BepInPlugin(Guid, Name, Version)]
    [DefaultExecutionOrder(50)]
    public sealed class SeeThroughAirframePlugin : BaseUnityPlugin
    {
        public const string Guid = "com.yaeger.hmdfliroverlay.openbeta";
        public const string Name = "OculusOpticalSystem.01";
#if STA_VULKAN
        // BepInEx parses this as System.Version, so it must be numeric.
        public const string Version = "1.0.1.3";
        public const string BuildLabel = "OculusOpticalSystem.01 Vulkan";
        public const bool IsVulkanBuild = true;
#else
        public const string Version = "1.0.1.3";
        public const string BuildLabel = "OculusOpticalSystem.01";
        public const bool IsVulkanBuild = false;
#endif

        private const string FactoryDayPresetBase64 =
            "eyJUb25lU2NoZW1hIjozLCJBdXRvRXhwb3N1cmUiOnRydWUsIkF1dG9FeHBvc3VyZUJyaWdodG5lc3NUYXJnZXQiOjAuNSwiQXV0b0V4cG9zdXJlU3BlZWQiOjEuOCwiQXV0b0V4cG9zdXJlTWV0ZXJpbmciOjAsIkF1dG9FeHBvc3VyZUJsYWNrU2t5TW9kZSI6MCwiQXV0b0V4cG9zdXJlQmxhY2tTa3lUcmltIjowLjMsIkF1dG9FeHBvc3VyZURlYWRiYW5kIjowLjE1LCJBdXRvRXhwb3N1cmVVcGRhdGVSYXRlIjowLjQsIkV4cG9zdXJlQ29tcGVuc2F0aW9uIjowLjAsIk1hbnVhbEV4cG9zdXJlRXYiOjAuMCwiQXV0b0V4cG9zdXJlR2FpbiI6MS4wLCJGbGlySW50ZW5zaXR5IjoxLjE1LCJGbGlyR2FpbiI6MC42Mzc4NDUzLCJGbGlyQ29udHJhc3QiOjEuMzgyLCJGbGlyQnJpZ2h0bmVzcyI6MC4wLCJGbGlyR2FtbWEiOjAuNDA0LCJGbGlySGlnaGxpZ2h0SGVhZHJvb20iOjEuMjUsIkZsaXJXaGl0ZUNsaXBLbmVlIjowLjg1LCJGbGlyQmxhY2tMZXZlbCI6MC4wLCJGbGlyTm9pc2UiOjAuMDgsIkZsaXJTY2FubGluZXMiOjAuMDY3LCJOb2lzZVJlZHVjdGlvbiI6MC4zNSwiSG1kT3BhY2l0eSI6MS4wLCJGbGlyUG9sYXJpdHkiOjEsIkZsaXJDb2xvclIiOjAuOTQ5MDE5NiwiRmxpckNvbG9yRyI6MC45NDkwMTk2LCJGbGlyQ29sb3JCIjowLjk0OTAxOTYsIkZsaXJDb2xvckEiOjEuMH0=";

        private const string FactoryNightPresetBase64 =
            "eyJUb25lU2NoZW1hIjozLCJBdXRvRXhwb3N1cmUiOnRydWUsIkF1dG9FeHBvc3VyZUJyaWdodG5lc3NUYXJnZXQiOjAuNSwiQXV0b0V4cG9zdXJlU3BlZWQiOjEuOCwiQXV0b0V4cG9zdXJlTWV0ZXJpbmciOjAsIkF1dG9FeHBvc3VyZUJsYWNrU2t5TW9kZSI6MCwiQXV0b0V4cG9zdXJlQmxhY2tTa3lUcmltIjowLjMsIkF1dG9FeHBvc3VyZURlYWRiYW5kIjowLjE1LCJBdXRvRXhwb3N1cmVVcGRhdGVSYXRlIjowLjQsIkV4cG9zdXJlQ29tcGVuc2F0aW9uIjowLjAsIk1hbnVhbEV4cG9zdXJlRXYiOjAuMCwiQXV0b0V4cG9zdXJlR2FpbiI6MS4wLCJGbGlySW50ZW5zaXR5IjoxLjE1LCJGbGlyR2FpbiI6MC42Mzc4NDUzLCJGbGlyQ29udHJhc3QiOjEuMzgyLCJGbGlyQnJpZ2h0bmVzcyI6MC4wLCJGbGlyR2FtbWEiOjAuNDA0LCJGbGlySGlnaGxpZ2h0SGVhZHJvb20iOjEuMjUsIkZsaXJXaGl0ZUNsaXBLbmVlIjowLjg1LCJGbGlyQmxhY2tMZXZlbCI6MC4wLCJGbGlyTm9pc2UiOjAuMDgsIkZsaXJTY2FubGluZXMiOjAuMDY3LCJOb2lzZVJlZHVjdGlvbiI6MC4zNSwiSG1kT3BhY2l0eSI6MS4wLCJGbGlyUG9sYXJpdHkiOjAsIkZsaXJDb2xvclIiOjAuOTQ5MDE5NiwiRmxpckNvbG9yRyI6MC45NDkwMTk2LCJGbGlyQ29sb3JCIjowLjk0OTAxOTYsIkZsaXJDb2xvckEiOjEuMH0=";

        private const float WindowPadding = FlirFeedQuad.WindowPadding;
        private const float IsolationRefreshInterval = 15f;
        private const string PodAircraftPlaceholder = "Select aircraft...";

        private static readonly string[][] TesterTabGroups =
        {
            new[] { "Overview", "Input / UI", "Scene" },
            new[] { "IR Glow", "Targets", "FLIR / AE", "HUD" },
            new[] { "Performance", "Render / RT", "Isolation" },
            new[] { "Logs", "Report" }
        };

        private static readonly string[] TesterTabGroupNames =
        {
            "LIVE", "SYSTEMS", "PERFORMANCE", "DATA"
        };

        private static readonly FieldInfo ConfigDescriptionField =
            typeof(ConfigEntryBase).GetField(
                "<Description>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private static Type _configurationManagerType;
        private static PropertyInfo _configurationManagerWindowProperty;
        private static bool _configurationManagerLookupDone;
        private bool _configurationManagerCloseWarningLogged;

        private static readonly string[] FallbackPodAircraftNames =
        {
            "A-19 Brawler",
            "CI-22 Cricket",
            "EW-25 Medusa",
            "F-99 Shrike",
            "FS-12 Revoker",
            "FS-20 Vortex",
            "KR-67 Ifrit",
            "SAH-46 Chicane",
            "SFB-81 Darkreach",
            "T/A-30 Compass",
            "UH-90 Ibis",
            "VL-49 Tarantula"
        };

        private ConfigEntry<SeeThroughMode> _mode;
        private ConfigEntry<KeyboardShortcut> _toggleKey;
        private ConfigEntry<KeyboardShortcut> _resetColorsKey;
        private ConfigEntry<KeyboardShortcut> _settingsKey;
        private ConfigEntry<bool> _configurationManagerMenu;
        private ConfigEntry<string> _presetDaySnapshot;
        private ConfigEntry<string> _presetNightSnapshot;
        private ConfigEntry<KeyboardShortcut> _presetDayKey;
        private ConfigEntry<KeyboardShortcut> _presetNightKey;
        private ConfigEntry<KeyboardShortcut> _cctvModeKey;
        private ConfigEntry<KeyboardShortcut> _lightAmpModeKey;
        private ConfigEntry<float> _fadeDuration;
        private ConfigEntry<StartupEffect> _startupEffect;
        private ConfigEntry<float> _startupDuration;
        private ConfigEntry<float> _startupDelay;
        private ConfigEntry<float> _startupPixelScale;
        private ConfigEntry<StartupCurve> _startupCurve;
        private ConfigEntry<StartupDirection> _startupDirection;
        private ConfigEntry<float> _startupRevealSoftness;
        private ConfigEntry<int> _startupBandCount;
        private ConfigEntry<float> _startupLineThickness;
        private ConfigEntry<float> _startupLineBrightness;
        private ConfigEntry<float> _startupIrisCenterX;
        private ConfigEntry<float> _startupIrisCenterY;
        private ConfigEntry<float> _startupGlitchIntensity;
        private ConfigEntry<float> _startupGlitchFrequency;
        private ConfigEntry<float> _startupBeamHeight;
        private ConfigEntry<float> _startupBeamBrightness;
        private ConfigEntry<bool> _startupOpacityFade;
        private ConfigEntry<float> _startupMinOpacity;
        private ConfigEntry<float> _startupFlickerIntensity;
        private ConfigEntry<float> _startupFlickerRate;
        private ConfigEntry<StartupReplayMode> _startupReplayMode;
        private ConfigEntry<StartupState> _startupState;
        private ConfigEntry<bool> _showNotification;
        private ConfigEntry<bool> _logRendererReport;

        private ConfigEntry<bool> _enableFlirTint;
        private ConfigEntry<FlirPolarity> _flirPolarity;
        private ConfigEntry<Color> _flirColor;
        private ConfigEntry<float> _flirIntensity;
        private ConfigEntry<float> _flirGain;
        private ConfigEntry<float> _flirContrast;
        private ConfigEntry<float> _flirBrightness;
        private ConfigEntry<float> _flirGamma;
        private ConfigEntry<float> _flirHighlightHeadroom;
        private ConfigEntry<float> _flirWhiteClipKnee;
        private ConfigEntry<bool> _cloudGroundCooling;
        private ConfigEntry<float> _cloudGroundColdStrength;
        private ConfigEntry<float> _flirNoise;
        private ConfigEntry<float> _flirScanlines;
        private ConfigEntry<float> _flirBlackLevel;
        private ConfigEntry<float> _noiseReduction;
        private ConfigEntry<float> _cctvExposure;
        private ConfigEntry<float> _cctvBrightness;
        private ConfigEntry<float> _cctvContrast;
        private ConfigEntry<float> _cctvGamma;
        private ConfigEntry<float> _cctvBlackLevel;
        private ConfigEntry<float> _cctvScanlines;
        private ConfigEntry<float> _cctvNoise;
        private ConfigEntry<float> _cctvIntensity;
        private ConfigEntry<Color> _cctvTint;
        private ConfigEntry<float> _lightAmpUpdateInterval;
        private ConfigEntry<float> _lightAmpBrightnessTarget;
        private ConfigEntry<float> _lightAmpMinGain;
        private ConfigEntry<float> _lightAmpMaxGain;
        private ConfigEntry<float> _lightAmpGammaMin;
        private ConfigEntry<float> _lightAmpGammaMax;
        private ConfigEntry<float> _lightAmpContrast;
        private ConfigEntry<float> _lightAmpBloom;
        private ConfigEntry<float> _lightAmpScanlines;
        private ConfigEntry<float> _lightAmpNoise;
        private ConfigEntry<float> _lightAmpBlackLevel;
        private ConfigEntry<float> _lightAmpIntensity;
        private ConfigEntry<Color> _lightAmpColor;
        private ConfigEntry<float> _exposureCompensation;
        private ConfigEntry<float> _manualExposureEv;
        private ConfigEntry<bool> _autoExposure;
        private ConfigEntry<float> _autoExposureBrightnessTarget;
        private ConfigEntry<float> _autoExposureSpeed;
        private ConfigEntry<float> _autoExposureGain;
        private ConfigEntry<float> _autoExposureUpdateRate;
        private ConfigEntry<AutoExposureMetering> _autoExposureMetering;
        private ConfigEntry<AutoExposureMeteringRegion> _autoExposureMeteringRegion;
        private ConfigEntry<AutoExposureBlackSkyMode> _autoExposureBlackSkyMode;
        private ConfigEntry<bool> _autoExposureDebug;
        private ConfigEntry<float> _autoExposureBlackSkyTrim;
        private ConfigEntry<float> _autoExposureDeadband;
        private ConfigEntry<bool> _exposureDefaultsMigrated;
        private ConfigEntry<KeyboardShortcut> _testerConsoleKey;
        private ConfigEntry<float> _contourMaskUpdateRate;
        private ConfigEntry<float> _targetOutlineUpdateRate;

        private ConfigEntry<bool> _showHmdFrame;
        private ConfigEntry<Color> _hmdFrameColor;
        private ConfigEntry<float> _hmdFrameBrightness;
        private ConfigEntry<float> _hmdGlowBrightness;
        private ConfigEntry<float> _hmdFrameOpacity;
        private ConfigEntry<float> _hmdOpacity;
        private ConfigEntry<float> _hmdBorderWidth;
        private ConfigEntry<float> _hmdGlowWidth;
        private ConfigEntry<float> _hmdShadowWidth;
        private ConfigEntry<float> _hmdShadowOpacity;
        private ConfigEntry<HmdFitMode> _hmdFitMode;
        private ConfigEntry<float> _hmdSafeWidthFraction;
        private ConfigEntry<float> _hmdSafeHeightFraction;
        private ConfigEntry<float> _hmdFitMargin;
        private ConfigEntry<HmdFrameStyle> _hmdFrameStyle;
        private ConfigEntry<bool> _hmdFrameFollowsOpacity;
        private ConfigEntry<bool> _symbologyGlowEnabled;
        private ConfigEntry<float> _symbologyGlowIntensity;
        private ConfigEntry<float> _symbologyGlowRadius;
        private ConfigEntry<float> _symbologyGlowPower;
        private ConfigEntry<int> _visualRevision;
        private ConfigEntry<bool> _useGameHmdBoot;
        private ConfigEntry<HmdBootFallback> _hmdBootFallback;
        private ConfigEntry<float> _bootGlowPulse;

        private ConfigEntry<float> _windowWidth;
        private ConfigEntry<float> _windowHeight;
        private ConfigEntry<float> _windowOffsetX;
        private ConfigEntry<float> _windowOffsetY;
        private ConfigEntry<int> _windowWidthPixels;
        private ConfigEntry<int> _windowHeightPixels;
        private ConfigEntry<float> _windowOffsetXPixels;
        private ConfigEntry<float> _windowOffsetYPixels;
        private ConfigEntry<float> _hmdHorizontalFov;
        private ConfigEntry<float> _hmdVerticalFov;
        private ConfigEntry<bool> _hmdAspectLock;
        private ConfigEntry<bool> _hmdFovMigrated;
        private ConfigEntry<int> _hmdFovMigrationRevision;
        private ConfigEntry<bool> _windowPixelsMigrated;
        private ConfigEntry<bool> _zoomCornerMigrated;
        private ConfigEntry<bool> _standardClarityMigrated;
        private ConfigEntry<bool> _windowPixelRepairDone;
        private ConfigEntry<bool> _adaptiveFpsDefaultMigrated;
        private ConfigEntry<bool> _zoomPixelationOverhaulMigrated;
        private ConfigEntry<bool> _zoomPodPixelationDefaultMigrated;
        private ConfigEntry<bool> _irGlowDefaultsMigrated;
        private ConfigEntry<bool> _irOverlayDefaultsMigrated;
        private ConfigEntry<bool> _lightAmpFullColorMigrated;
        private ConfigEntry<float> _feedUpdateRate;
        private ConfigEntry<bool> _adaptiveFeedRate;
        private float _nextFeedRender;
        private float _adaptiveFeedFrameMs = 16.7f;
        private float _feedFrameMs = 12f;
        private int _lastFlirRenderFrame = -999;
        private float _lastFlirRenderWallTime;
        private float _nextThermalGlowUpdate;
        private string _adaptiveSkipReason = "none";
        private int _sessionFeedRenderStart;
        private string _cachedPodTokens;
        private string[] _cachedPodParts = new string[0];
        private float _effectiveFeedRate = 60f;
        private ConfigEntry<bool> _syncOverlaysToFeed;
        private ConfigEntry<float> _overlayBudgetMs;
#if STA_VULKAN
        private ConfigEntry<int> _vulkanPerformanceRevision;
#endif
        private ConfigEntry<float> _cornerRadius;
        private ConfigEntry<float> _feather;
        private ConfigEntry<CockpitOverlayMode> _cockpitOverlay;
        private ConfigEntry<float> _feedPlaneDistance;
        private ConfigEntry<bool> _vrCompatibility;
        private ConfigEntry<float> _vrFeedDistance;
        private ConfigEntry<float> _vrFeedZoom;
        private ConfigEntry<float> _vrHudOffsetX;
        private ConfigEntry<float> _vrHudOffsetY;
        private ConfigEntry<CockpitDisplayHideMode> _cockpitDisplayHideMode;
        private ConfigEntry<int> _feedRenderQueue;
        private ConfigEntry<string> _cockpitDisplayFilters;


        private ConfigEntry<ColorPreset> _colorPreset;

        private ConfigEntry<KeyboardShortcut> _zoomInKey;
        private ConfigEntry<KeyboardShortcut> _zoomOutKey;
        private ConfigEntry<KeyboardShortcut> _zoomResetKey;
        private ConfigEntry<float> _standardMaxZoom;
        private ConfigEntry<float> _podMaxZoom;
        private ConfigEntry<string> _podAircraftTokens;
        private ConfigEntry<float> _zoomSpeed;
        private ConfigEntry<float> _zoomAcceleration;
        private ConfigEntry<float> _zoomSmoothing;
        private ConfigEntry<ZoomCurve> _zoomCurve;
        private ConfigEntry<bool> _linkFlirToCockpitFov;
        private ConfigEntry<float> _flirBaseFov;
        private ConfigEntry<StandardClarityPreset> _standardClarityPreset;
        private ConfigEntry<float> _standardResolutionScale;
        private ConfigEntry<bool> _adaptiveResolution;
        private ConfigEntry<float> _adaptiveTargetFps;
        private ConfigEntry<float> _adaptiveMinScale;
        private ConfigEntry<float> _adaptiveAdjustInterval;
        private ConfigEntry<float> _adaptiveStep;
        private ConfigEntry<float> _podResolutionScale;
        private ConfigEntry<FlirFilterMode> _standardFilterMode;
        private ConfigEntry<bool> _standardDigitalZoomPixelation;
        private ConfigEntry<float> _standardMaxZoomPixelScale;
        private ConfigEntry<float> _standardPixelationStartZoom;
        private ConfigEntry<bool> _podDigitalZoomPixelation;
        private ConfigEntry<float> _podMaxZoomPixelScale;
        private ConfigEntry<float> _podPixelationStartZoom;
        private ConfigEntry<bool> _zoomHudEnabled;
        private ConfigEntry<ZoomHudCorner> _zoomHudCorner;
        private ConfigEntry<ZoomHudFormat> _zoomHudFormat;
        private ConfigEntry<ZoomHudStyle> _zoomHudStyle;
        private ConfigEntry<float> _zoomHudFontSize;
        private ConfigEntry<float> _zoomHudSize;
        private ConfigEntry<Color> _zoomHudColor;
        private ConfigEntry<float> _zoomHudOffsetX;
        private ConfigEntry<float> _zoomHudOffsetY;
        private ConfigEntry<bool> _zoomHudBackground;
        private ConfigEntry<float> _zoomHudOpacity;
        private ConfigEntry<bool> _zoomHudFade;
        private ConfigEntry<float> _zoomHudFadeDelay;
        private ConfigEntry<bool> _zoomHudOnlyWhileZooming;
        private ConfigEntry<bool> _zoomHudAvoidOverlap;


        private ConfigEntry<string> _legacyCrosshairsMergedVersion;
        private ConfigEntry<bool> _irGlowSilhouetteFillMigrated;

        private ConfigEntry<Color> _uiAccentColor;
        private ConfigEntry<Color> _uiTextColor;
        private ConfigEntry<Color> _uiWindowColor;
        private ConfigEntry<Color> _uiFieldColor;
        private ConfigEntry<Color> _uiSliderTrackColor;
        private ConfigEntry<Color> _uiSliderThumbColor;
        private ConfigEntry<float> _uiFontScale;
        private ConfigEntry<Color> _hmdColorMaster;
        private ConfigEntry<bool> _hmdColorFollowsFrame;
        private ConfigEntry<bool> _hmdColorFollowsZoom;
        private ConfigEntry<bool> _hmdColorFollowsTarget;
        private ConfigEntry<bool> _hmdColorFollowsContour;
        private ConfigEntry<bool> _hmdColorFollowsFeed;
        private ConfigEntry<bool> _hmdColorFollowsUi;
        private bool _applyingHmdColor;

        private ConfigEntry<bool> _showTargetOutlines;
        private ConfigEntry<bool> _enemiesOnly;
        private ConfigEntry<bool> _showLastKnownTargets;
        private ConfigEntry<TargetMarkingMode> _targetMarkingMode;
        private ConfigEntry<bool> _targetEnemyAircraft;
        private ConfigEntry<bool> _targetEnemyGround;
        private ConfigEntry<bool> _targetEnemyShips;
        private ConfigEntry<bool> _targetEnemyBuildings;
        private ConfigEntry<bool> _targetNeutrals;
        private ConfigEntry<bool> _targetUnknown;
        private ConfigEntry<float> _targetViewportMargin;
        private ConfigEntry<Color> _targetColor;
        private ConfigEntry<float> _targetMaxRange;
        private ConfigEntry<int> _targetMaxCount;
        private ConfigEntry<float> _targetBorderWidth;
        private ConfigEntry<float> _targetGap;
        private ConfigEntry<float> _targetArmLength;
        private ConfigEntry<float> _targetRotation;
        private ConfigEntry<float> _targetMarkerOpacity;
        private ConfigEntry<float> _targetLastKnownOpacity;
        private ConfigEntry<float> _targetSizeScale;
        private ConfigEntry<TargetScaleMode> _targetScaleMode;
        private ConfigEntry<float> _targetScreenSize;
        private ConfigEntry<float> _targetMinScreenSize;
        private ConfigEntry<float> _targetMaxScreenSize;
        private ConfigEntry<TargetOutlineStyle> _targetStyle;
        private ConfigEntry<TargetContourScope> _targetContourScope;
        private ConfigEntry<TargetContourScope> _targetContourCctvScope;
        private ConfigEntry<bool> _targetContourOverlay;
        private ConfigEntry<Color> _targetContourColor;
        private ConfigEntry<float> _targetContourThickness;
        private ConfigEntry<float> _targetContourOpacity;
        private ConfigEntry<bool> _targetContourMaskFlipY;
        private ConfigEntry<float> _targetContourSmoothing;
        private ConfigEntry<bool> _targetContourKeepPrevious;
        private ConfigEntry<int> _targetContourMaxTargets;
        private ConfigEntry<float> _targetContourResolutionScale;
        private ConfigEntry<float> _targetLastKnownMaxAge;
        private ConfigEntry<int> _targetMarkerDefaultsRevision;
        private ConfigEntry<bool> _markerStyleUserApplied;

        private ConfigEntry<bool> _irGlowEnabled;
        private ConfigEntry<float> _irGlowIntensity;
        private ConfigEntry<float> _irGlowRadiusScale;
        private ConfigEntry<float> _irGlowBodyHalo;
        private ConfigEntry<float> _irGlowExplosionHalo;
        private ConfigEntry<float> _irGlowThermalBloom;
        private ConfigEntry<float> _irGlowThermalNoise;
        private ConfigEntry<float> _irGlowBodyPartGradient;
        private ConfigEntry<float> _irGlowThermalEffectOpacity;
        private ConfigEntry<int> _irGlowMaxSources;
        private ConfigEntry<float> _irGlowMaxRange;
        private ConfigEntry<float> _irGlowUpdateRate;
        private ConfigEntry<bool> _irGlowAircraft;
        private ConfigEntry<bool> _irGlowGround;
        private ConfigEntry<bool> _irGlowShips;
        private ConfigEntry<bool> _irGlowExplosions;
        private ConfigEntry<bool> _irGlowExplosionsRaw;
        private ConfigEntry<float> _irGlowFiringBuildRate;
        private ConfigEntry<float> _irGlowFiringCoolRate;
        private ConfigEntry<float> _irGlowExplosionHeat;
        private ConfigEntry<float> _irGlowExplosionRadiusScale;
        private ConfigEntry<float> _irGlowExplosionDuration;
        private ConfigEntry<bool> _irGlowSilhouetteFill;
        private ConfigEntry<float> _irGlowSilhouetteOpacity;
        private ConfigEntry<float> _irGlowSilhouetteFeather;
        private ConfigEntry<float> _irGlowSilhouetteGlow;
        private ConfigEntry<bool> _thermalMaskFlipY;
        private ConfigEntry<bool> _thermalMaskFlipMigrated;
        private ConfigEntry<int> _flirVisualDefaultsRevision;
        private ConfigEntry<int> _cctvColorPipelineRevision;
        private ConfigEntry<int> _colorDefaultsRevision;
        private ConfigEntry<float> _irGlowFireballThreshold;
        private ConfigEntry<float> _irGlowFireballFeather;
        private ConfigEntry<float> _irGlowFireballScanlineBoost;
        private ConfigEntry<float> _irGlowFireballScanlineFrequency;
        private ConfigEntry<float> _digitalZoomBlur;
        private ConfigEntry<bool> _nukeEffectsEnabled;
        private ConfigEntry<float> _nukeYieldThreshold;
        private ConfigEntry<float> _nukeDistortionStrength;
        private ConfigEntry<float> _nukeDistortionDuration;
        private ConfigEntry<float> _nukeDistortionFrequency;
        private ConfigEntry<float> _nukeDistortionPixelSize;
        private ConfigEntry<bool> _nukeDeadPixels;
        private ConfigEntry<float> _nukeDeadPixelCount;
        private ConfigEntry<float> _nukeDeadPixelSize;
        private ConfigEntry<DeadPixelStyle> _nukeDeadPixelStyle;
        private ConfigEntry<Color> _nukeDeadPixelColor;
        private ConfigEntry<int> _nukeDefaultsRevision;
        private ConfigEntry<float> _irGlowAircraftIRBody;
        private ConfigEntry<float> _thermalBodyResolutionScale;
        private ConfigEntry<bool> _thermalMaskDiagnostics;
        private ConfigEntry<float> _irGlowGroundBody;
        private ConfigEntry<float> _irGlowShipBody;
        private ConfigEntry<float> _irGlowGroundStrength;
        private ConfigEntry<float> _irGlowShipStrength;
        private ConfigEntry<float> _irGlowGroundIdle;
        private ConfigEntry<float> _irGlowGroundMoving;
        private ConfigEntry<float> _irGlowGroundFiring;
        private ConfigEntry<float> _irGlowShipIdle;
        private ConfigEntry<float> _irGlowShipThrottle;
        private ConfigEntry<float> _irGlowMuzzle;
        private ConfigEntry<float> _irGlowBurning;
        private ConfigEntry<float> _fireMaskResolutionScale;
        private ConfigEntry<bool> _plumeEnabled;
        private ConfigEntry<float> _plumeOpacity;
        private ConfigEntry<float> _plumeLength;
        private ConfigEntry<float> _plumeWidth;
        private ConfigEntry<float> _missilePlumeLength;
        private ConfigEntry<float> _missilePlumeWidth;
        private ConfigEntry<float> _plumeTurbulence;
        private ConfigEntry<float> _plumeMaxRange;
        private ConfigEntry<bool> _explosionOverhaulEnabled;
        private ConfigEntry<bool> _explosionRawPassthrough;
        private ConfigEntry<bool> _rawFireHeatEnabled;
        private ConfigEntry<float> _rawFireHeatStrength;
        private ConfigEntry<float> _rawFireHeatThreshold;
        private ConfigEntry<float> _rawFireHeatFeather;
        private ConfigEntry<float> _rawFireHeatDetail;
        private ConfigEntry<float> _rawFireHeatWarm;
        private ConfigEntry<float> _rawFireHeatDilate;
        private ConfigEntry<float> _rawFireHeatPolarityAssist;
        private ConfigEntry<bool> _rawFireHeatDebug;
        private ConfigEntry<float> _rawFireHeatGlow;
        private ConfigEntry<float> _rawFireHeatGlowRadius;
        private ConfigEntry<float> _rawFireHeatGlowLevel;
        private ConfigEntry<float> _rawFireHeatGlowFeather;
        private ConfigEntry<float> _rawFireHeatGlowRed;
        private ConfigEntry<float> _rawFireHeatFillLevel;
        private ConfigEntry<float> _explosionIntensity;
        private ConfigEntry<float> _explosionCoreBoost;
        private ConfigEntry<float> _explosionSmokeDarken;
        private ConfigEntry<float> _explosionDust;
        private ConfigEntry<float> _explosionNaturalGlow;
        private ConfigEntry<float> _explosionThermalGlow;
        private ConfigEntry<float> _explosionThermalCore;
        private ConfigEntry<float> _explosionThermalHotSmoke;
        private ConfigEntry<float> _explosionThermalEmbers;
        private ConfigEntry<float> _explosionGlowRadiusScale;
        private ConfigEntry<float> _explosionNaturalEmbers;
        private ConfigEntry<float> _explosionShockwave;
        private ConfigEntry<bool> _explosionSyntheticShockwave;
        private ConfigEntry<bool> _explosionNukeGlowEnabled;
        private ConfigEntry<float> _explosionNukeGlowOpacity;
        private ConfigEntry<Color> _explosionNukeGlowColor;
        private ConfigEntry<float> _explosionMaskScale;
        private ConfigEntry<int> _explosionMaxActive;
        private ConfigEntry<bool> _explosionLiveParticles;
        private ConfigEntry<bool> _explosionLiveHeavy;
        private ConfigEntry<bool> _explosionStrategicLive;
        private ConfigEntry<bool> _explosionUnknownScan;
        private ConfigEntry<float> _explosionUnknownYield;
        private ConfigEntry<bool> _explosionUnknownScanMigrated;
        private ConfigEntry<bool> _explosionDebug;
        private ConfigEntry<bool> _explosionStrictMerge;
        private ConfigEntry<bool> _explosionMotionProbe;
        private ConfigEntry<float> _explosionProbeInterval;
        private ConfigEntry<float> _explosionSmokeDriftLimit;
        private ConfigEntry<float> _explosionSmokeRiseLimit;
        private ConfigEntry<float> _explosionMaskExtentLimit;
        private ConfigEntry<float> _explosionDustRadiusScale;
        private ConfigEntry<float> _explosionDebrisExtentScale;
        private ConfigEntry<float> _explosionMaskDrawMaxAge;
        private ConfigEntry<bool> _explosionMaskFeedSync;
        private ConfigEntry<bool> _explosionAnchorMarker;
        private ConfigEntry<bool> _suppressTankSmoke;
        private readonly List<ParticleSystemRenderer> _storageTankRenderers =
            new List<ParticleSystemRenderer>();
        private readonly List<ParticleSystemRenderer> _storageTankHidden =
            new List<ParticleSystemRenderer>();
        private readonly List<bool> _storageTankPriorEnabled =
            new List<bool>();
        private readonly HashSet<int> _storageTankRendererIds =
            new HashSet<int>();
        private float _nextStorageTankScan;
        private int _lastStorageTankHidden;
        private readonly Dictionary<Light, bool> _explosionHiddenLights =
            new Dictionary<Light, bool>();
        private readonly Dictionary<ParticleSystemRenderer, bool>
            _explosionHiddenFlashRenderers =
                new Dictionary<ParticleSystemRenderer, bool>();
        private int _lastExplosionHiddenLights;
        private int _lastExplosionHiddenFlashRenderers;
        private readonly Dictionary<ParticleSystemRenderer, bool>
            _thermalHiddenRenderers =
                new Dictionary<ParticleSystemRenderer, bool>();
        private readonly List<ParticleSystemRenderer>
            _thermalSourceRenderers =
                new List<ParticleSystemRenderer>(64);
        private int _lastHiddenFireRenderers;
        private int _lastHiddenExplosionParticles;
        private bool _depthCopySucceeded;
        private string _depthCopySource = "none";
        private string _depthCopySourceFormat = "none";
        private string _depthSourceIdentity = string.Empty;
        private int _depthSourceCacheId;
        private string _depthSourceCacheTag = string.Empty;
        private bool _depthCopyWarned;
        private bool _flirDepthValid;
        private bool _depthVerified;
        private string _depthCopyFailureReason = "none";
        private Vector4 _sceneZBufferParams;
        private bool _depthReadbackPending;
        private float _depthReadbackCenter;
        private float _depthReadbackMin;
        private float _depthReadbackMax;
        private float _depthReadbackMean;
        private float _depthReadbackStdDev;
        private bool _depthReadbackInvalid;
        private int _depthInvalidReadbackStreak;
        private float _depthReadbackTime;
        private float _depthReadbackRequestedTime;
        private float _depthReadbackPendingSince;
        private int _depthReadbackErrorCount;
        private int _depthReadbackGeneration;
        private int _depthReadbackGenerationAtRequest;
        private int _depthReadbackTextureInstanceAtRequest;
        private bool _depthReadbackUnsupportedLogged;
        private int _depthReadbackWidth;
        private int _depthReadbackHeight;
        private static readonly int DepthSourceId =
            Shader.PropertyToID("_PilotVisionSourceDepth");
        private static readonly int ZBufferParamsId =
            Shader.PropertyToID("_ZBufferParams");
        private float _insideSmoke;
        private readonly HashSet<int> _explosionRootIds = new HashSet<int>();
        private readonly HashSet<int> _explosionRendererIds =
            new HashSet<int>();
        private float _lastExplosionGlowStrength;
        private readonly List<ExplosionBlastVolume> _explosionBlastVolumes =
            new List<ExplosionBlastVolume>();
        private int _explosionResetCount;
        private readonly List<string> _recorderLines =
            new List<string>(300);
        private float _nextRecorderSample;
        private const int RecorderCapacity = 300;
        private float _lastFeedRenderTime;
        private bool _globalsOffApplied;
        private int _overlayBudgetFrame = -1;
        private float _overlayBudgetUsedMs;
        private float _maskFeedAgeMs;
        private float _maskBuildRate;
        private float _maskRateWindowStart;
        private int _maskRateWindowCount;
        private int _maskBuildCount;
        private Matrix4x4 _feedVp;
        private Vector3 _feedRight;
        private Vector3 _feedUp;
        private Vector3 _feedPos;
        private Vector3 _feedForward;
        private float _feedTanHalfFov = 1f;
        private float _feedAspect = 1f;
        private float _feedFarClip = 1000f;
        private Matrix4x4 _cloudWorldToLight = Matrix4x4.identity;
        private Vector4 _cloudCookieOffsetSize = new Vector4(0f, 0f, 1f, 1f);
        private bool _cloudActive;
        private bool _cloudCookieAvailable;
        private bool _cloudCookieAlpha;
        private string _cloudStatus = "none";
        private string _cloudActiveLightName = "none";
        private string _cloudCookieInfo = "none";
        private Vector2 _cloudCookieOffset;
        private Vector2 _cloudCookieSize;
        private bool _cloudUseVolumetricClouds;
        private float _cloudConditions;
        private float _cloudWeatherCoverage;
        private float _cloudWeatherDensity;
        private int _cloudCookieInstanceId;
        private int _cloudLightInstanceId;
        private bool _cloudQueryWarningLogged;
        private bool _cloudCacheValid;
        private float _cloudNextQueryTime;
        private Light _cloudCachedLight;
        private Texture _cloudCachedCookie;
        private UniversalAdditionalLightData _cloudCachedLightData;
        private bool _flirFogSaved;
        private bool _flirFogWasEnabled;
        private Color _flirFogWasColor = Color.black;
        private float _flirFogWasDensity;
        private bool _feedPending;
        private int _feedVpAgeFrames;
        private float _maskBuildPoseDelta;
        private GameObject _anchorMarker;
        private MeshRenderer _anchorMarkerRenderer;
        private Material _anchorMarkerMaterial;
        private bool ExplosionAnchorMarkerVisible =>
            _explosionAnchorMarker != null &&
            _explosionAnchorMarker.Value &&
            _explosionDebug != null &&
            _explosionDebug.Value &&
            _testerConsoleOpen;

        private bool ShouldRunExplosionDirector()
        {
            bool overhaul =
                _explosionOverhaulEnabled != null &&
                _explosionOverhaulEnabled.Value;
            bool rawPassthrough =
                _explosionRawPassthrough != null &&
                _explosionRawPassthrough.Value;
            if (overhaul && !rawPassthrough)
            {
                return true;
            }

            if (ExplosionAnchorMarkerVisible)
            {
                return true;
            }

            return _testerConsoleOpen &&
                   _explosionDebug != null &&
                   _explosionDebug.Value;
        }

        private ConfigEntry<bool> _showPerformanceStats;

        private AssetBundle _bundle;
        private Font _hudFont;
        private Font _uiBodyFont;
        private Font _uiHeaderFont;
        private bool _uiFontsApplied;
        private GUIStyle _f1ButtonStyle;
        private Font _f1ButtonFont;
        private Shader _feedShader;
        private Shader _targetMaskShader;
        private Shader _explosionMaskShader;
        private Shader _plumeShader;
        private Shader _thermalBodyMaskShader;
        private Shader _depthCopyShader;
        private Shader _depthPrefillShader;
        private Shader _meterShader;
        private Material _meterMaterial;
        private Material _depthCopyMaterial;
        private readonly CommandBuffer _depthCopyCommand =
            new CommandBuffer();
        private TargetContourRenderer _targetContour;
        private FlirFeedQuad _feedQuad;
        private FlirCameraRig _flirRig;
        private OwnAircraftIsolation _isolation;
        private TargetOutlineTracker _outlineTracker;
        private ThermalGlowTracker _thermalGlow;
        private ThermalMaskRenderer _thermalMaskRenderer;
        private ExplosionDirector _explosionDirector;
        private bool _explosionDirectorActive;
        private ExplosionMaskRenderer _explosionMaskRenderer;
        private ThermalPlumeRenderer _plumeRenderer;
        private SensorEffectController _sensorEffects;
        private const int MaxThermalMaskUnits = 32;
        private readonly List<Unit> _thermalMaskUnits = new List<Unit>();
        private readonly HashSet<Unit> _thermalMaskUnitSet =
            new HashSet<Unit>();
        private readonly List<float> _thermalMaskIntensities = new List<float>();
        private float _nextThermalMaskUpdate;
        private float _localIRIntensity;
        private bool _thermalGlowLogged;
        private bool _thermalGlowNoCandidateLogged;
        private CrosshairEditor _crosshairEditor;
        private SettingsWindow _settingsWindow;
        private HotasInput _hotas;
        private AircraftProfileStore _profiles;
        private MenuAnimationSettings _menuAnimation;
        private TooltipSettings _tooltips;
        private bool _applyingColorPreset;
        private ColorConfigGuard _colorGuard;
        private float _nextColorGuardCheck;
        private float _suppressColorGuardUntil;

        private Aircraft _profileAircraft;
        private Camera _mainCamera;
        private Camera _cockpitCamera;
        private Camera _vrHudCamera;
        private int _vrHudLayer = -1;
        private Camera _panelCamera;
        private GameObject _panelCameraObject;
        private CockpitOverlayMode _appliedOverlayMode;
        private int _mainMaskOriginal;
        private int _cockpitMaskOriginal;
        private bool _masksSaved;
        private bool _vrHudMainMaskWasSet;
        private bool _vrHudCockpitMaskWasSet;
        private bool _sessionActive;

        private SeeThroughMode _currentMode;
        private SeeThroughMode _lastVisionMode;
        private float _flirBlend;
        private float _zoom = 1f;
        private float _zoomTarget = 1f;
        private float _maxZoom = 4f;
        private float _lastEffectiveZoom = 1f;
        private float _lastPixelationT;
        private float _lastPixelGridX;
        private float _lastPixelGridY;
        private float _lastUploadedPixelGridX = -1f;
        private float _lastUploadedPixelGridY = -1f;
        private float _resolutionScale = 0.5f;
        private float _adaptiveScale = 1f;
        private float _adaptiveTimer;
        private float _adaptiveFrameAccum;
        private int _adaptiveFrames;
        private bool _isPodAircraft;
        private float _isolationRefreshTimer;
        private float _startupTimer;
        private float _startupDelayRemaining;
        private float _startupProgress;
        private float _startupOpacity = 1f;
        private float _hmdVisibility;
        private float _hmdFrameVisibility;
        private bool _headTrackingActiveCached;
        private float _nextHeadTrackingProbe;
        private static FieldInfo _headTrackingUseField;
        private static FieldInfo _headTrackingTypeField;
        private bool _startupEffectActive;
        private bool _startupPlayed;
        private bool _previousWantFlir;
        private StartupEffect _activeStartupEffect = StartupEffect.PixelFade;
        private float _activeStartupDuration = 1f;
        private float _activeStartupPixelScale = 0.02f;
        private float _activeStartupDelay;
        private StartupCurve _activeStartupCurve = StartupCurve.Smooth;
        private StartupDirection _activeStartupDirection =
            StartupDirection.TopToBottom;
        private float _activeStartupRevealSoftness = 0.15f;
        private int _activeStartupBandCount = 12;
        private float _activeStartupLineThickness = 0.03f;
        private float _activeStartupLineBrightness = 1.2f;
        private Vector2 _activeStartupCenter = new Vector2(0.5f, 0.5f);
        private float _activeStartupGlitchIntensity = 0.25f;
        private float _activeStartupGlitchFrequency = 30f;
        private float _activeStartupBeamHeight = 0.04f;
        private float _activeStartupBeamBrightness = 1f;
        private bool _activeStartupOpacityFade;
        private float _activeStartupMinOpacity = 0.25f;
        private float _activeStartupFlickerIntensity;
        private float _activeStartupFlickerRate = 20f;
        private float _startupFlickerPhase;
        private readonly List<string> _podAircraftOptions = new List<string>();
        private float _nextPodAircraftScan;
        private string _podAircraftListSignature;
        private Vector2 _podAircraftScroll;
        private bool _podAircraftDropdownOpen;

        private float _sceneLumaEstimate = 0.4f;
        private float _autoExposureRuntimeGain = 1f;
        private float _autoExposureRuntimeEv;
        private float _autoExposureDesiredEv;
        private float _autoExposureMeasuredSignal;
        private float _autoExposureEffectiveTarget;
        private float _autoExposureWhotTarget = 0.5f;
        private float _toneKnee;
        private float _autoExposureTrimmedLuma;
        private float _autoExposureErrorEv;
        private float _autoExposureMeterAge;
        private float _autoExposureResume;
        private bool _autoExposureFeedWaiting;
        private bool _autoExposureMeterSamplesValid;
        private int _autoExposureMeterStart;
        private int _autoExposureMeterEnd;
        private float _shaderExposure = 1f;
        private float _manualExposureGain = 1f;
        private float _exposure = 1f;
        private float _lightAmpMeasuredLuma;
        private float _lightAmpRuntimeGain = 1f;
        private float _lightAmpTargetGain = 1f;
        private float _lightAmpRuntimeGamma = 1f;
        private float _lightAmpTargetGamma = 1f;
        private float _lightAmpRuntimeBrightness;
        private float _lightAmpTargetBrightness;

        private string _visionStatus = "OFF";
        private string _autoExposureStatus = "OFF";
        private string _autoExposureDebugInfo = string.Empty;
        private readonly float[] _meterLumaScratch = new float[32 * 32];
        private readonly float[] _meterWeightScratch = new float[32 * 32];
        private readonly List<AutoExposureTraceSample> _autoExposureTrace =
            new List<AutoExposureTraceSample>();
        private readonly List<string> _testerLogLines =
            new List<string>();
        private int _autoExposureIncludedSamples;
        private float _autoExposureBlackCutoff;
        private float _autoExposureMeasuredPrePolarity;
        private bool _testerConsoleOpen;
        private Rect _testerConsoleRect = new Rect(100f, 70f, 1180f, 760f);
        private Vector2 _testerConsoleScroll;
        private readonly Dictionary<string, Vector2> _testerConsoleScrolls =
            new Dictionary<string, Vector2>();
        private string _testerConsoleTab = "Overview";
        private bool _testerConsoleCursorSaved;
        private bool _testerPrevCursorVisible;
        private CursorLockMode _testerPrevCursorLock;
        private bool _testerConsoleDragging;
        private bool _testerConsoleResizing;
        private bool _testerRectLoaded;
        private float _testerConsoleOpenedAt;
        private bool _testerConsoleClosing;
        private WindowAnimator _testerAnimator;
        private bool _testerConsoleDrawLogged;
        private string _testerLogFilter = string.Empty;
        private bool _testerLogAutoScroll = true;
        private string _testerConsoleStatus = string.Empty;
        private GUIStyle _testerHeaderStyle;
        private string _lastReportPath = string.Empty;
        private PerformanceMonitor _performance;
        private readonly List<TargetDebugInfo> _testerTargets =
            new List<TargetDebugInfo>();
        private readonly float[] _testerFrameSamples =
            new float[600];
        private FlirMetering _flirMetering;
        private float _nextExposureUpdate;
        private float _performanceWindowStart;
        private int _performanceFrames;
        private float _performanceDeltaSum;
        private int _feedRenderCount;
        private int _lastFeedRenderCount;
        private float _nextContourRenderTime;
        private float _nextOutlineUpdateTime;
        private bool _windowGeometryMigrationChecked;
        private bool _applyingHmdFov;


        private float _zoomHoldTime;
        private float _maxZoomPixelScale = 0.05f;
        private float _pixelationStartZoom = 1.5f;
        private bool _digitalZoomPixelation = true;
        private ZoomCurve _activeZoomCurve = ZoomCurve.Linear;
        private FlirFilterMode _activeFilterMode = FlirFilterMode.Point;
        private string _profileUnitName = string.Empty;
        private GUIStyle _zoomHudLabelStyle;
        private GUIStyle _zoomHudSmallStyle;
        private GUIStyle _autoExposureDebugStyle;
        private GUIStyle _rawFireDebugLegendStyle;
        private int _zoomHudStyleFontSize;
        private Font _zoomHudStyleFont;
        private float _zoomHudLastChange;
        private float _zoomHudLastValue = 1f;
        private Volume _nightVisionVolume;
        private NightVision _nightVisionOwner;
        private bool _nightVisionWasEnabled;
        private bool _nightVisionSuppressed;
        private static readonly FieldInfo NightVisionPostProcessingField =
            typeof(NightVision).GetField(
                "postProcessing",
                BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo NightVisionSetActiveMethod =
            typeof(NightVision).GetMethod(
                "SetActive",
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(bool) },
                null);

        private HmdBootSync _hmdBootSync;
        private HmdBootVisualState _standaloneBootState;
        private bool _standaloneBootActive;
        private float _standaloneBootElapsed;
        private float _standaloneBootDuration = 3.35f;
        private bool _bootHidden;
        private bool _bootActiveCached;
        private bool _gameBootWasActive;
        private float _lastBootCompleteTime = -1000f;

        private float _notificationTimer;
        private string _notificationText = string.Empty;
        private GUIStyle _notificationStyle;
        private int _notificationStyleFontSize;
        private bool _shortcutErrorLogged;
        private bool _shaderMissingLogged;
        private bool _cctvPipelineLogged;
        private bool _missingCockpitCameraLogged;

        private void Awake()
        {
            ImportLegacyConfig();
            bool configExistedAtLoad = File.Exists(Config.ConfigFilePath);
            try
            {
                if (ConfigMigration.MigrateBeforeBind(Config.ConfigFilePath))
                {
                    Config.Reload();
                }
            }
            catch (Exception exception)
            {
                Logger.LogWarning("Config migration failed: " + exception.Message);
            }

            BindConfiguration();
            if (!string.Equals(
                    _legacyCrosshairsMergedVersion.Value,
                    BuildLabel,
                    StringComparison.Ordinal))
            {
                CopyLegacyCrosshairs();
                _legacyCrosshairsMergedVersion.Value = BuildLabel;
                Config.Save();
            }

            if (!_irGlowSilhouetteFillMigrated.Value)
            {
                // Existing profiles may have the fill disabled. Restore
                // it once so aircraft hulls, vehicles, and ships show the
                // intended thermal silhouette.
                _irGlowSilhouetteFill.Value = true;
                _irGlowSilhouetteFillMigrated.Value = true;
                Config.Save();
            }
            ForceFullOverlayMode();
            MigrateIrGlowDefaults();
            MigrateIrOverlayDefaults();
            MigrateLightAmpFullColor();
            MigrateExplosionUnknownScan();
            MigrateNukeDefaults();
            MigrateFlirToneDefaults();
            MigrateCctvColorPipelineDefaults();
            MigrateColorDefaults();
            MigrateTargetMarkerDefaults();
            MigrateThermalMaskFlip();
            EnsureFlirPresets();
            if (!configExistedAtLoad && !_windowPixelsMigrated.Value)
            {
                // New installs keep the pixel defaults; only existing configs are
                // converted from the pre-1.8 fractional window geometry.
                _windowPixelsMigrated.Value = true;
                Config.Save();
            }

            MigrateExposureDefaults();
            if (configExistedAtLoad)
            {
                if (_hmdFovMigrated.Value &&
                    _hmdFovMigrationRevision.Value < 2)
                {
                    _hmdFovMigrated.Value = false;
                    _hmdFovMigrationRevision.Value = 2;
                    Config.Save();
                }
            }
            else
            {
                _hmdFovMigrated.Value = true;
                _hmdFovMigrationRevision.Value = 2;
                Config.Save();
            }

            MigrateStandardClarity();
            MigrateAdaptiveFpsDefault();
            MigrateZoomPixelationOverhaul();
            MigrateZoomPodPixelationDefault();
            NormalizeStartupEffectConfig();
            MigrateHmdVisualDefaults();
#if STA_VULKAN
            ApplyVulkanPerformanceProfileIfNeeded();
#endif
            if (!_zoomCornerMigrated.Value)
            {
                if (_zoomHudCorner.Value == ZoomHudCorner.BottomRight)
                {
                    _zoomHudCorner.Value = ZoomHudCorner.TopRight;
                }

                _zoomCornerMigrated.Value = true;
                Config.Save();
            }
            _menuAnimation = new MenuAnimationSettings(Config);
            _testerAnimator = new WindowAnimator(_menuAnimation, true);
            _tooltips = new TooltipSettings(Config);
            _hmdBootSync = new HmdBootSync(Logger.LogInfo);
            _hmdBootSync.Install();
            _performance = new PerformanceMonitor(BuildPerformanceContext);
            _profiles = new AircraftProfileStore(Config);
            _hotas = new HotasInput(Config, Logger.LogInfo);
            _currentMode = _mode.Value;
            _lastVisionMode = _currentMode != SeeThroughMode.Off
                ? _currentMode
                : SeeThroughMode.Off;
            if (_startupState.Value == StartupState.AlwaysOff)
            {
                _currentMode = SeeThroughMode.Off;
                _mode.Value = SeeThroughMode.Off;
            }
            else if (_startupState.Value == StartupState.AlwaysFlir)
            {
                _currentMode = SeeThroughMode.FLIR;
                _mode.Value = SeeThroughMode.FLIR;
            }

            if (_currentMode != SeeThroughMode.Off)
            {
                _lastVisionMode = _currentMode;
            }

            RefreshPodAircraftOptions();

            LoadShaderBundle();

            _feedQuad = new FlirFeedQuad();
            _flirRig = new FlirCameraRig();
            _flirMetering = new FlirMetering(
                message =>
                {
                    Logger.LogInfo(message);
                    RecordTesterLog("Meter: " + message);
                })
            {
                MeterMaterial = _meterMaterial
            };
            _isolation = new OwnAircraftIsolation();
            _outlineTracker = new TargetOutlineTracker();
            _thermalGlow = new ThermalGlowTracker();
        _thermalGlow.SuppressedExplosionRoots = _explosionRootIds;
            _thermalMaskRenderer = new ThermalMaskRenderer
            {
                Log = Logger.LogInfo
            };
            ExplosionEventHooks.Install(Logger.LogInfo);
            GunfireFlirVisuals.Install(Logger.LogInfo);
            _explosionDirector = new ExplosionDirector(Logger.LogInfo);
            _explosionMaskRenderer = new ExplosionMaskRenderer();
            _plumeRenderer = new ThermalPlumeRenderer(
                Logger.LogInfo);
            _plumeRenderer.UnitHeatResolver = ResolvePlumeHeat;
            _plumeRenderer.BodyMaskUnitFilter = IsPlumeBodyMaskUnit;
            _sensorEffects = new SensorEffectController();
            _targetContour = new TargetContourRenderer
            {
                Log = Logger.LogInfo,
                Warning = Logger.LogWarning
            };
            _targetContour.Ensure(_targetMaskShader);
            _crosshairEditor = new CrosshairEditor(
                Config,
                Logger.LogInfo,
                _targetStyle,
                _targetContourScope,
                _targetContourCctvScope,
                _targetContourOverlay,
                _targetContourColor,
                _targetContourThickness,
                _targetContourOpacity,
                _targetContourMaskFlipY,
                _targetContourSmoothing,
                _targetContourKeepPrevious,
                _targetContourMaxTargets,
                _menuAnimation,
                _tooltips);
            _crosshairEditor.MarkerApplied = () =>
            {
                _markerStyleUserApplied.Value = true;
                Config.Save();
            };
            _colorGuard = new ColorConfigGuard(
                Config,
                _flirColor,
                _hmdFrameColor,
                _targetColor,
                Logger.LogInfo,
                Logger.LogWarning);
            _settingsWindow = new SettingsWindow(
                Config,
                _settingsKey,
                Logger.LogInfo,
                GetAircraftOptions,
                OpenCrosshairEditorFromSettings,
                ReloadPngFromSettings,
                _profiles,
                _hotas,
                AddPodAircraftToken,
                ApplyColorPresetFromUi,
                ResetFlirTone,
                ResetNukeDefaults,
                () => ExportTesterReport(),
                ToggleTesterConsole,
                _menuAnimation,
                _tooltips,
                () => _autoExposureStatus,
                () => _visionStatus,
                RecordTesterLog,
                ReplayStartupEffect,
                ApplyDayPreset,
                ApplyNightPreset,
                CaptureDayPreset,
                CaptureNightPreset,
                ResetFlirPresetDefaults,
                ReapplyVulkanPerformanceProfile);

            if (_colorPreset.Value != ColorPreset.Custom)
            {
                ApplyColorPreset(_colorPreset.Value, false);
            }

            _colorPreset.SettingChanged += OnColorPresetChanged;
            _standardClarityPreset.SettingChanged += OnStandardClarityChanged;
            _flirColor.SettingChanged += OnColorSettingChanged;
            _hmdFrameColor.SettingChanged += OnColorSettingChanged;
            _targetColor.SettingChanged += OnColorSettingChanged;
            _targetContourColor.SettingChanged += OnColorSettingChanged;
            _zoomHudColor.SettingChanged += OnColorSettingChanged;
            _uiAccentColor.SettingChanged += OnColorSettingChanged;
            _uiTextColor.SettingChanged += OnColorSettingChanged;
            _uiWindowColor.SettingChanged += OnColorSettingChanged;
            _uiFieldColor.SettingChanged += OnColorSettingChanged;
            _uiSliderTrackColor.SettingChanged += OnColorSettingChanged;
            _uiSliderThumbColor.SettingChanged += OnColorSettingChanged;
            _hmdColorMaster.SettingChanged += OnHmdColorChanged;
            _hmdColorFollowsFrame.SettingChanged += OnHmdColorChanged;
            _hmdColorFollowsZoom.SettingChanged += OnHmdColorChanged;
            _hmdColorFollowsTarget.SettingChanged += OnHmdColorChanged;
            _hmdColorFollowsContour.SettingChanged += OnHmdColorChanged;
            _hmdColorFollowsFeed.SettingChanged += OnHmdColorChanged;
            _hmdColorFollowsUi.SettingChanged += OnHmdColorChanged;
            _hmdHorizontalFov.SettingChanged += OnHmdHorizontalFovChanged;
            _hmdVerticalFov.SettingChanged += OnHmdVerticalFovChanged;
            _hmdAspectLock.SettingChanged += OnHmdAspectLockChanged;
            _windowWidthPixels.SettingChanged += OnHmdResolutionChanged;
            _windowHeightPixels.SettingChanged += OnHmdResolutionChanged;
            Config.ConfigReloaded += OnConfigReloaded;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;

            ConfigureF1Menu();
            Logger.LogInfo(Name + " " + BuildLabel + " loaded.");
            RecordTesterLog(Name + " " + BuildLabel + " loaded.");
            Logger.LogInfo(
                "FLIR feed shader: " + (_feedShader != null ? _feedShader.name : "missing"));
            Logger.LogInfo(
                "Graphics API: " + SystemInfo.graphicsDeviceVersion +
                " supported=" + (_feedShader != null && _feedShader.isSupported));
        }

        private void ImportLegacyConfig()
        {
            string newPath = Config.ConfigFilePath;
            if (File.Exists(newPath))
            {
                return;
            }

            string oldPath = Path.Combine(
                Paths.ConfigPath,
                "com.yaeger.seethroughairframe.cfg");
            if (!File.Exists(oldPath))
            {
                return;
            }

            try
            {
                string text = File.ReadAllText(oldPath);
                text = RemoveConfigSection(text, "Targeting Pod");
                text = RemoveConfigSection(text, "AR Canopy");
                string[] removedKeys =
                {
                    "Pod HUD Box Style Migrated",
                    "Pod HUD Color Preset Initialized",
                    "Pod Edge Cues Migrated",
                    "Pod 4.2.5 Defaults Migrated",
                    "Pod TD Cursor 4.3.1 Migrated"
                };
                for (int i = 0; i < removedKeys.Length; i++)
                {
                    text = Regex.Replace(
                        text,
                        @"(?m)^" + Regex.Escape(removedKeys[i]) +
                        @"\s*=.*(?:\r?\n)?",
                        string.Empty);
                }

                File.WriteAllText(newPath, text);
                Config.Reload();
                CopyLegacyCrosshairs();
                Logger.LogInfo(
                    "Imported legacy FLIR config into HMDFLIROverlay.OpenBeta.3.");
            }
            catch (Exception exception)
            {
                Logger.LogWarning(
                    "Legacy config import failed: " + exception.Message);
            }
        }

        private static string RemoveConfigSection(
            string text,
            string section)
        {
            return Regex.Replace(
                text,
                @"(?ms)^\[" + Regex.Escape(section) +
                @"\]\s*\r?\n.*?(?=^\[|\z)",
                string.Empty);
        }

        private void CopyLegacyCrosshairs()
        {
            string source = Path.Combine(
                Paths.PluginPath,
                "SeeThroughAirframe",
                "Crosshairs");
            string destination = Path.Combine(
                Paths.PluginPath,
                "HMDFLIROverlay",
                "Crosshairs");
            if (!Directory.Exists(source))
            {
                return;
            }

            int copied = 0;
            try
            {
                Directory.CreateDirectory(destination);
                string[] files = Directory.GetFiles(
                    source,
                    "*",
                    SearchOption.AllDirectories);
                for (int i = 0; i < files.Length; i++)
                {
                    string relative = files[i]
                        .Substring(source.Length)
                        .TrimStart('\\', '/');
                    string target = Path.Combine(destination, relative);
                    string parent = Path.GetDirectoryName(target);
                    if (!string.IsNullOrEmpty(parent))
                    {
                        Directory.CreateDirectory(parent);
                    }

                    bool missing = !File.Exists(target);
                    if (missing)
                    {
                        File.Copy(files[i], target, false);
                        copied++;
                    }
                    else if (File.GetLastWriteTimeUtc(files[i]) >
                             File.GetLastWriteTimeUtc(target) ||
                             new FileInfo(files[i]).Length !=
                             new FileInfo(target).Length)
                    {
                        File.Copy(files[i], target, true);
                        copied++;
                    }
                }
            }
            catch (Exception exception)
            {
                Logger.LogWarning(
                    "Legacy crosshair merge failed: " +
                    exception.Message);
            }

            if (copied > 0)
            {
                Logger.LogInfo(
                    "Merged " + copied +
                    " legacy crosshair file(s) into " + destination);
            }
        }

        private void BindConfiguration()
        {
            _mode = Config.Bind(
                "General",
                "Mode",
                SeeThroughMode.Off,
                "Current vision mode: OFF, FLIR, CCTV, or Light Amp.");

            _toggleKey = Config.Bind(
                "General",
                "Toggle Key",
                new KeyboardShortcut(KeyCode.F9),
                "Cycle vision modes: OFF, FLIR, CCTV, Light Amp.");

            _resetColorsKey = Config.Bind(
                "General",
                "Reset Colors Key",
                new KeyboardShortcut(KeyCode.F6),
                "Reset FLIR, frame, and target colors to the default green without restarting.");

            _settingsKey = Config.Bind(
                "General",
                "Settings Key",
                new KeyboardShortcut(KeyCode.F10),
                "Open or close the compact HMD FLIR Overlay settings window. F1 opens the quick-action menu.");

            _configurationManagerMenu = Config.Bind(
                "General",
                "Configuration Manager Menu",
                false,
                new ConfigDescription(
                    "Open the tester menu, settings, cycle vision mode, or open the crosshair editor.",
                    null,
                    new ConfigurationManagerAttributes
                    {
                        Browsable = true,
                        IsAdvanced = false,
                        HideSettingName = true,
                        HideDefaultButton = true,
                        Order = -1000,
                        CustomDrawer = DrawConfigurationManagerMenu
                    }));

            _testerConsoleKey = Config.Bind(
                "Advanced",
                "Tester Console Key",
                new KeyboardShortcut(KeyCode.F11),
                "Open or close the master tester debugging console.");

            _presetDaySnapshot = Config.Bind(
                "FLIR",
                "Day Preset Snapshot",
                FactoryDayPresetBase64,
                "Serialized full-FLIR Day preset. Factory snapshot by default; use F10 > FLIR > Capture Day for a custom look.");

            _presetNightSnapshot = Config.Bind(
                "FLIR",
                "Night Preset Snapshot",
                FactoryNightPresetBase64,
                "Serialized full-FLIR Night preset. Factory snapshot by default; use F10 > FLIR > Capture Night for a custom look.");

            _presetDayKey = Config.Bind(
                "Controls",
                "Preset Day Key",
                new KeyboardShortcut(KeyCode.None),
                "Apply the Day FLIR preset.");

            _presetNightKey = Config.Bind(
                "Controls",
                "Preset Night Key",
                new KeyboardShortcut(KeyCode.None),
                "Apply the Night FLIR preset.");

            _cctvModeKey = Config.Bind(
                "Controls",
                "CCTV Mode Key",
                new KeyboardShortcut(KeyCode.None),
                "Switch directly to CCTV mode.");

            _lightAmpModeKey = Config.Bind(
                "Controls",
                "Light Amp Mode Key",
                new KeyboardShortcut(KeyCode.None),
                "Switch directly to Light Amp mode.");

            _fadeDuration = Config.Bind(
                "General",
                "Fade Duration",
                0.2f,
                new ConfigDescription(
                    "Fade time in seconds for entering and leaving the vision feed.",
                    new AcceptableValueRange<float>(0f, 2f)));

            _startupEffect = Config.Bind(
                "Startup",
                "Startup Effect",
                StartupEffect.FadeAndPixel,
                "Fade: alpha fade. PixelStart: coarse sensor grid resolves to the operational display. FadeAndPixel: blend both (default). Flicker: sensor flicker with opacity fade. Scanline/Iris/Wipe/Glitch/CRT/Blinds/Static/RadialSweep/Hologram are shape-based reveals. FlickerPixel, BlindsStatic, and ScanlinePixel combine those effects. Instant: no transition.");

            _startupDuration = Config.Bind(
                "Startup",
                "Startup Duration",
                1f,
                new ConfigDescription(
                    "Startup resolution time in seconds.",
                    new AcceptableValueRange<float>(0.1f, 10f)));

            _startupPixelScale = Config.Bind(
                "Startup",
                "Startup Pixel Scale",
                0.02f,
                new ConfigDescription(
                    "Initial pixel-fade sampling scale. Lower values start with larger pixels.",
                    new AcceptableValueRange<float>(0.005f, 1f)));

            _startupDelay = Config.Bind(
                "Startup",
                "Startup Delay",
                0f,
                new ConfigDescription(
                    "Delay before the startup effect begins when entering FLIR.",
                    new AcceptableValueRange<float>(0f, 10f)));

            _startupCurve = Config.Bind(
                "Startup",
                "Startup Curve",
                StartupCurve.Smooth,
                "Timing curve for the startup transition.");

            _startupDirection = Config.Bind(
                "Startup",
                "Startup Direction",
                StartupDirection.TopToBottom,
                "Direction used by Scanline, Wipe, and Blinds.");

            _startupRevealSoftness = Config.Bind(
                "Startup",
                "Startup Reveal Softness",
                0.15f,
                new ConfigDescription(
                    "Edge softness for Wipe, Scanline, Iris, Blinds, and CRT reveals.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _startupBandCount = Config.Bind(
                "Startup",
                "Startup Band Count",
                12,
                new ConfigDescription(
                    "Number of bands used by Blinds.",
                    new AcceptableValueRange<int>(2, 64)));

            _startupLineThickness = Config.Bind(
                "Startup",
                "Startup Line Thickness",
                0.03f,
                new ConfigDescription(
                    "Scanline and CRT beam thickness in feed UV units.",
                    new AcceptableValueRange<float>(0.002f, 0.5f)));

            _startupLineBrightness = Config.Bind(
                "Startup",
                "Startup Line Brightness",
                1.2f,
                new ConfigDescription(
                    "Brightness of the Scanline and CRT beam.",
                    new AcceptableValueRange<float>(0f, 3f)));

            _startupIrisCenterX = Config.Bind(
                "Startup",
                "Iris Center X",
                0.5f,
                new ConfigDescription(
                    "Horizontal Iris center in feed UV space.",
                    new AcceptableValueRange<float>(-1f, 2f)));

            _startupIrisCenterY = Config.Bind(
                "Startup",
                "Iris Center Y",
                0.5f,
                new ConfigDescription(
                    "Vertical Iris center in feed UV space.",
                    new AcceptableValueRange<float>(-1f, 2f)));

            _startupGlitchIntensity = Config.Bind(
                "Startup",
                "Glitch Intensity",
                0.25f,
                new ConfigDescription(
                    "Horizontal tearing strength for Glitch.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _startupGlitchFrequency = Config.Bind(
                "Startup",
                "Glitch Frequency",
                30f,
                new ConfigDescription(
                    "Glitch band frequency.",
                    new AcceptableValueRange<float>(1f, 120f)));

            _startupBeamHeight = Config.Bind(
                "Startup",
                "CRT Beam Height",
                0.04f,
                new ConfigDescription(
                    "Initial CRT beam half-height in feed UV units.",
                    new AcceptableValueRange<float>(0.001f, 0.5f)));

            _startupBeamBrightness = Config.Bind(
                "Startup",
                "CRT Beam Brightness",
                1f,
                new ConfigDescription(
                    "CRT beam and glow brightness.",
                    new AcceptableValueRange<float>(0f, 3f)));

            _startupOpacityFade = Config.Bind(
                "Startup",
                "Opacity Fade",
                true,
                "Fade the feed opacity during startup. Disable for a pure pixel resolve.");

            _startupMinOpacity = Config.Bind(
                "Startup",
                "Minimum Startup Opacity",
                0.15f,
                new ConfigDescription(
                    "Starting opacity when opacity fade is enabled.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _startupFlickerIntensity = Config.Bind(
                "Startup",
                "Flicker Intensity",
                0.35f,
                new ConfigDescription(
                    "Strength of the startup flicker blend.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _startupFlickerRate = Config.Bind(
                "Startup",
                "Flicker Rate",
                18f,
                new ConfigDescription(
                    "Startup flicker cycles per second.",
                    new AcceptableValueRange<float>(0.1f, 120f)));

            _startupReplayMode = Config.Bind(
                "Startup",
                "Replay Mode",
                StartupReplayMode.EveryEntry,
                "EveryEntry plays the startup effect each time FLIR is enabled. FirstEntryOnly plays it once per aircraft.");

            _startupState = Config.Bind(
                "Startup",
                "Startup State",
                StartupState.RestoreLast,
                "RestoreLast keeps the saved mode. AlwaysOff and AlwaysFlir force the mode when the plugin loads.");

            _showNotification = Config.Bind(
                "General",
                "Show Notification",
                true,
                "Show the on-screen mode notification.");

            _logRendererReport = Config.Bind(
                "General",
                "Log Renderer Report",
                false,
                "Log each own-aircraft renderer moved to an exclusion layer or hidden as a weapon/store.");

            _colorPreset = Config.Bind(
                "Colors",
                "Color Preset",
                ColorPreset.Custom,
                new ConfigDescription(
                    "Apply a complete color theme to the FLIR feed and HUD. LIMITS stays red.",
                    null,
                    new ConfigurationManagerAttributes
                    {
                        CustomDrawer = DrawColorPresetDrawer,
                        HideDefaultButton = true
                    }));

            _uiAccentColor = Config.Bind(
                "UI Theme",
                "Accent Color",
                new Color(0f, 1f, 0f, 1f),
                "Accent color for headings, tabs, and active controls in the F10 settings window.");

            _uiTextColor = Config.Bind(
                "UI Theme",
                "Text Color",
                new Color(0.82f, 0.95f, 0.86f, 1f),
                "Primary text color in the F10 settings window.");

            _uiWindowColor = Config.Bind(
                "UI Theme",
                "Window Color",
                new Color(0.012f, 0.032f, 0.024f, 0.965f),
                "Background color of the F10 settings window.");

            _uiFieldColor = Config.Bind(
                "UI Theme",
                "Field Color",
                new Color(0.04f, 0.08f, 0.06f, 1f),
                "Background color for text fields and buttons in the F10 settings window.");

            _uiSliderTrackColor = Config.Bind(
                "UI Theme",
                "Slider Track Color",
                new Color(0.05f, 0.11f, 0.08f, 1f),
                "Background color of slider bars in the F10 settings window.");

            _uiSliderThumbColor = Config.Bind(
                "UI Theme",
                "Slider Thumb Color",
                new Color(0f, 1f, 0f, 1f),
                "Thumb color of slider bars in the F10 settings window.");

            _uiFontScale = Config.Bind(
                "UI Theme",
                "Font Scale",
                1f,
                new ConfigDescription(
                    "Scale for text in the F10 settings window.",
                    new AcceptableValueRange<float>(0.8f, 1.5f)));

            _hmdColorMaster = Config.Bind(
                "Colors",
                "HMD Color Master",
                new Color(1f, 1f, 1f, 1f),
                "Master HMD chrome color. Followers are selected below.");
            _hmdColorFollowsFrame = Config.Bind(
                "Colors", "HMD Color Follows Frame/Glow", true,
                "Apply the HMD Color Master to the frame and glow.");
            _hmdColorFollowsZoom = Config.Bind(
                "Colors", "HMD Color Follows Zoom HUD", true,
                "Apply the HMD Color Master to the zoom HUD.");
            _hmdColorFollowsTarget = Config.Bind(
                "Colors", "HMD Color Follows Target Outline", true,
                "Apply the HMD Color Master to target brackets.");
            _hmdColorFollowsContour = Config.Bind(
                "Colors", "HMD Color Follows Contour", true,
                "Apply the HMD Color Master to the target contour.");
            _hmdColorFollowsFeed = Config.Bind(
                "Colors", "HMD Color Follows Feed Tint", false,
                "Apply the HMD Color Master to the FLIR feed palette.");
            _hmdColorFollowsUi = Config.Bind(
                "Colors", "HMD Color Follows UI Accent", false,
                "Apply the HMD Color Master to the settings UI accent.");

            _enableFlirTint = Config.Bind(
                "FLIR",
                "Enable Vision Feed",
                true,
                "Master switch for the vision feed in FLIR, CCTV, and Light Amp modes.");

            _flirPolarity = Config.Bind(
                "FLIR",
                "FLIR Polarity",
                FlirPolarity.WhiteHot,
                "White Hot: bright areas are bright overlay color. Black Hot: bright areas are dark.");

            _flirColor = Config.Bind(
                "FLIR",
                "FLIR Overlay Color",
                new Color(0f, 1f, 0f, 1f),
                "Color of the FLIR palette. Use the F1 color picker.");

            _flirIntensity = Config.Bind(
                "FLIR",
                "FLIR Intensity",
                1.15f,
                new ConfigDescription(
                    "Overall FLIR palette intensity.",
                    new AcceptableValueRange<float>(0f, 2f)));

            _flirGain = Config.Bind(
                "FLIR",
                "FLIR Gain",
                0.6378453f,
                new ConfigDescription(
                    "FLIR luminance gain, applied identically to WHOT and BHOT.",
                    new AcceptableValueRange<float>(0.1f, 6f)));

            _flirContrast = Config.Bind(
                "FLIR",
                "FLIR Contrast",
                1.382f,
                new ConfigDescription(
                    "FLIR luminance contrast.",
                    new AcceptableValueRange<float>(0.1f, 4f)));

            _flirBrightness = Config.Bind(
                "FLIR",
                "FLIR Brightness",
                0f,
                new ConfigDescription(
                    "FLIR brightness offset.",
                    new AcceptableValueRange<float>(-0.5f, 0.5f)));

            _flirGamma = Config.Bind(
                "FLIR",
                "FLIR Gamma",
                0.404f,
                new ConfigDescription(
                    "FLIR gamma curve, applied identically to WHOT and BHOT.",
                    new AcceptableValueRange<float>(0.2f, 3f)));

            _flirHighlightHeadroom = Config.Bind(
                "FLIR",
                "FLIR Highlight Headroom",
                1.25f,
                new ConfigDescription(
                    "Highlight headroom before the tone shoulder in stops above the WHOT brightness target. Keeps highlight texture instead of clipping early. 0 disables the shoulder.",
                    new AcceptableValueRange<float>(0f, 4f)));

            _flirWhiteClipKnee = Config.Bind(
                "FLIR",
                "FLIR White Clip Knee",
                0.85f,
                new ConfigDescription(
                    "Soft per-channel white clip knee for FLIR palette, fire glow, and intensity headroom. 0 disables.",
                    new AcceptableValueRange<float>(0f, 0.98f)));

            _cloudGroundCooling = Config.Bind(
                "FLIR",
                "Cloud Ground Cooling",
                false,
                "Cool ground and structures shaded by clouds in FLIR WHOT/BHOT using the game's cloud-shadow cookie. Off by default. Volumetric clouds are never rendered on the feed.");

            _cloudGroundColdStrength = Config.Bind(
                "FLIR",
                "Cloud Ground Cold Strength",
                0.65f,
                new ConfigDescription(
                    "Cooling applied where cloud shadow is strongest in the shared WHOT/BHOT thermal tone. 0 disables, 1 cools fully toward the black floor.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _flirNoise = Config.Bind(
                "FLIR",
                "FLIR Noise",
                0.08f,
                new ConfigDescription(
                    "FLIR sensor noise.",
                    new AcceptableValueRange<float>(0f, 0.5f)));

            _flirScanlines = Config.Bind(
                "FLIR",
                "FLIR Scanlines",
                0.067f,
                new ConfigDescription(
                    "FLIR scanline strength.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _flirBlackLevel = Config.Bind(
                "FLIR",
                "FLIR Black Level",
                0f,
                new ConfigDescription(
                    "Shared black lift in the thermal tone curve, applied in linear palette space. Keep at 0 for true black; values near 0.1 become ~35% sRGB grey. Applied identically to both polarities so BHOT is a true display inversion.",
                    new AcceptableValueRange<float>(0f, 0.5f)));

            _noiseReduction = Config.Bind(
                "FLIR",
                "Noise Reduction",
                0.35f,
                new ConfigDescription(
                    "Spatial noise reduction for the feed. 0 disables the extra samples.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _exposureCompensation = Config.Bind(
                "FLIR",
                "Exposure Compensation",
                0f,
                new ConfigDescription(
                    "Scene exposure trim in EV applied before the shared thermal tone curve. Positive values brighten WHOT and darken BHOT as exact opposites.",
                    new AcceptableValueRange<float>(-3f, 3f)));

            _manualExposureEv = Config.Bind(
                "FLIR",
                "Manual Exposure EV",
                0f,
                new ConfigDescription(
                    "Scene exposure in EV used when Auto Exposure is off. Spans day and night without affecting the shared WHOT/BHOT tone curve.",
                    new AcceptableValueRange<float>(-12f, 12f)));

            _autoExposure = Config.Bind(
                "FLIR",
                "Auto Exposure",
                true,
                "Adapt the feed exposure to the measured linear scene brightness before the shared thermal tone curve.");

            _autoExposureSpeed = Config.Bind(
                "FLIR",
                "Auto Exposure Speed",
                1.3f,
                new ConfigDescription(
                    "Base auto exposure response speed in EV per second.",
                    new AcceptableValueRange<float>(0.2f, 20f)));

            _autoExposureDeadband = Config.Bind(
                "FLIR",
                "Auto Exposure Deadband",
                0.07f,
                new ConfigDescription(
                    "Exposure error in EV that is ignored to prevent auto exposure hunting.",
                    new AcceptableValueRange<float>(0f, 0.5f)));

            _autoExposureGain = Config.Bind(
                "FLIR",
                "Auto Exposure Gain",
                1f,
                new ConfigDescription(
                    "Exposure multiplier applied before the thermal tone curve in both auto and manual modes.",
                    new AcceptableValueRange<float>(0.25f, 4f)));

            _autoExposureMetering = Config.Bind(
                "FLIR",
                "Auto Exposure Metering",
                AutoExposureMetering.Feed,
                "Feed meters the actual FLIR render texture. Ambient uses the old lighting estimate and is mainly a debugging fallback.");

            _autoExposureBrightnessTarget = Config.Bind(
                "FLIR",
                "Auto Exposure Brightness Target",
                0.5f,
                new ConfigDescription(
                    "Shared thermal tone target in WHOT polarity; BHOT is the exact display-space inverse at the same exposure. At 0.5 both polarities have the same mean brightness. Lower values protect highlights.",
                    new AcceptableValueRange<float>(0.05f, 0.95f)));

            _autoExposureMeteringRegion = Config.Bind(
                "FLIR",
                "Auto Exposure Metering Region",
                AutoExposureMeteringRegion.FullFrame,
                "Full Frame meters the whole image. Center50 uses the central half. Spot25 uses the central quarter. Samples outside the selected region are excluded.");

            _autoExposureBlackSkyTrim = Config.Bind(
                "FLIR",
                "Auto Exposure Black Sky Trim",
                0.3f,
                new ConfigDescription(
                    "Fraction of the darkest samples ignored by feed metering. Use this to keep the black FLIR sky from raising exposure.",
                    new AcceptableValueRange<float>(0f, 0.8f)));

            _autoExposureBlackSkyMode = Config.Bind(
                "FLIR",
                "Auto Exposure Black Sky Mode",
                AutoExposureBlackSkyMode.Trim,
                "Trim ignores black sky samples. Include keeps them. PolarityAware is a legacy alias for Trim; metering is polarity-independent and targets the shared WHOT-domain thermal tone.");

            _autoExposureDebug = Config.Bind(
                "FLIR",
                "Auto Exposure Debug",
                false,
                "Show an on-screen auto-exposure meter readout and log each metering update.");

            _autoExposureUpdateRate = Config.Bind(
                "FLIR",
                "Auto Exposure Update Rate",
                0.4f,
                new ConfigDescription(
                    "How often the metering estimate updates. Higher values reduce overhead.",
                    new AcceptableValueRange<float>(0.1f, 2f)));

            _exposureDefaultsMigrated = Config.Bind(
                "Advanced",
                "Exposure Defaults Migrated",
                false,
                "Internal migration flag.");

            _flirVisualDefaultsRevision = Config.Bind(
                "Advanced",
                "FLIR Visual Defaults Revision",
                0,
                "Internal migration revision for symmetric WHOT/BHOT tone and linear float auto-exposure defaults.");

            _cctvColorPipelineRevision = Config.Bind(
                "Advanced",
                "CCTV Color Pipeline Revision",
                0,
                "Internal migration revision for the linear HDR CCTV color match.");

            _colorDefaultsRevision = Config.Bind(
                "Advanced",
                "Color Defaults Revision",
                0,
                "Internal migration flag.");

            _targetMarkerDefaultsRevision = Config.Bind(
                "Advanced",
                "Target Marker Defaults Revision",
                0,
                "Internal migration flag.");

            _thermalMaskFlipMigrated = Config.Bind(
                "Advanced",
                "Thermal Mask Flip Migrated",
                false,
                "Internal migration flag.");

            _contourMaskUpdateRate = Config.Bind(
                "FLIR",
                "Contour Mask Update Rate",
                10f,
                new ConfigDescription(
                    "Maximum contour mask collection and render rate.",
                    new AcceptableValueRange<float>(1f, 30f)));

            _targetOutlineUpdateRate = Config.Bind(
                "FLIR",
                "Target Outline Update Rate",
                20f,
                new ConfigDescription(
                    "Maximum target bracket update rate.",
                    new AcceptableValueRange<float>(1f, 60f)));

#if STA_VULKAN
            const float defaultFeedUpdateRate = 30f;
#else
            const float defaultFeedUpdateRate = 60f;
#endif
            _feedUpdateRate = Config.Bind(
                "FLIR",
                "Feed Update Rate",
                defaultFeedUpdateRate,
                new ConfigDescription(
                    "FLIR camera render rate in Hz. Lower values reduce the second-scene render cost; the last frame is reused between updates. The HMD still updates at full frame rate. Default 60 on DX11 and 30 on Vulkan.",
                    new AcceptableValueRange<float>(15f, 144f)));

            _adaptiveFeedRate = Config.Bind(
                "FLIR",
                "Adaptive Feed Rate",
                true,
                "Automatically lower the FLIR camera rate when frame time rises: about 30 Hz below 50 FPS and 15 Hz below 33 FPS. Disable to keep the configured Feed Update Rate fixed.");

            _syncOverlaysToFeed = Config.Bind(
                "FLIR",
                "Sync Overlays To Feed",
                true,
                "Update fire, thermal body, contour, and outline overlays no faster than the FLIR feed cadence. Each overlay's configured update rate still caps it, and discovery scans stay at their own lower rates.");

            _overlayBudgetMs = Config.Bind(
                "FLIR",
                "Overlay Budget Ms",
                4f,
                new ConfigDescription(
                    "Maximum per-feed-frame time for optional contour and outline updates before they are deferred.",
                    new AcceptableValueRange<float>(1f, 12f)));

            _showHmdFrame = Config.Bind(
                "HMD Frame",
                "Show HMD Frame",
                true,
                "Draw the rounded frame and glow around the FLIR window.");

            _hmdFrameColor = Config.Bind(
                "HMD Frame",
                "HMD Frame Color",
                new Color(1f, 1f, 1f, 1f),
                "Color of the HMD frame and glow. Use the F1 color picker.");

            _hmdFrameBrightness = Config.Bind(
                "HMD Frame",
                "Frame Brightness",
                1f,
                new ConfigDescription(
                    "HMD border brightness.",
                    new AcceptableValueRange<float>(0f, 3f)));

            _hmdGlowBrightness = Config.Bind(
                "HMD Frame",
                "Glow Brightness",
                0.5f,
                new ConfigDescription(
                    "HMD inward frame glow brightness.",
                    new AcceptableValueRange<float>(0f, 3f)));

            _hmdFrameOpacity = Config.Bind(
                "HMD Frame",
                "Legacy Frame Opacity",
                1f,
                new ConfigDescription(
                    "Legacy border-only opacity multiplier. HMD Opacity controls overall transparency; see Frame Follows HMD Opacity.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _hmdOpacity = Config.Bind(
                "HMD Frame",
                "HMD Opacity",
                1f,
                new ConfigDescription(
                    "Overall HMD opacity. Values below 1 make the feed, frame (with Frame Follows HMD Opacity enabled), targets, contour, and HUD translucent so cockpit geometry and MFDs can show through.",
                    new AcceptableValueRange<float>(0.05f, 1f)));

            _hmdBorderWidth = Config.Bind(
                "HMD Frame",
                "Border Width",
                0.0024f,
                new ConfigDescription(
                    "HMD frame border thickness in screen-height units.",
                    new AcceptableValueRange<float>(0.0001f, 0.03f)));

            _hmdGlowWidth = Config.Bind(
                "HMD Frame",
                "Glow Width",
                0.008f,
                new ConfigDescription(
                    "HMD frame inward glow width in screen-height units.",
                    new AcceptableValueRange<float>(0f, 0.1f)));

            _hmdShadowWidth = Config.Bind(
                "HMD Frame",
                "Shadow Width",
                0f,
                new ConfigDescription(
                    "Optional classic outward HMD shadow width in screen-height units. 0 disables the outer shadow.",
                    new AcceptableValueRange<float>(0f, 0.15f)));

            _hmdShadowOpacity = Config.Bind(
                "HMD Frame",
                "Shadow Opacity",
                0f,
                new ConfigDescription(
                    "Optional classic outer shadow opacity.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _hmdFitMode = Config.Bind(
                "HMD Frame",
                "HMD Fit Mode",
                HmdFitMode.FitGameHmd,
                "FitGameHmd keeps the FLIR window inside the game's Physical3D HMD panel safe aperture with a margin. Manual uses the HMD FOV values directly.");

            _hmdSafeWidthFraction = Config.Bind(
                "HMD Frame",
                "HMD Safe Width Fraction",
                0.3270f,
                new ConfigDescription(
                    "Measured game Physical3D HMD panel width as a fraction of screen width at 2560x1080 (reference aspect 21:9). Scaled for other aspect ratios.",
                    new AcceptableValueRange<float>(0.05f, 0.95f)));

            _hmdSafeHeightFraction = Config.Bind(
                "HMD Frame",
                "HMD Safe Height Fraction",
                0.4454f,
                new ConfigDescription(
                    "Measured game Physical3D HMD panel height as a fraction of screen height.",
                    new AcceptableValueRange<float>(0.05f, 0.95f)));

            _hmdFitMargin = Config.Bind(
                "HMD Frame",
                "HMD Fit Margin",
                0.03f,
                new ConfigDescription(
                    "Extra margin kept inside the measured HMD panel aperture.",
                    new AcceptableValueRange<float>(0f, 0.25f)));

            _hmdFrameStyle = Config.Bind(
                "HMD Frame",
                "HMD Frame Style",
                HmdFrameStyle.InsetSingle,
                "InsetSingle draws a crisp border inside the window edge. InsetGlow adds an inward glow band. DoubleRing adds an intentional inner ring. ClassicOutward is the older centered/outward border.");

            _hmdFrameFollowsOpacity = Config.Bind(
                "HMD Frame",
                "Frame Follows HMD Opacity",
                true,
                "When on (default), HMD Opacity fades the frame, glow, and shadow along with the feed and symbology. Turn off to keep the frame at its own brightness.");

            _symbologyGlowEnabled = Config.Bind(
                "HMD Frame",
                "Symbology Glow",
                true,
                "Draw a subtle game-style glow around frame, markers, contours, and HUD text.");

            _symbologyGlowIntensity = Config.Bind(
                "HMD Frame",
                "Symbology Glow Intensity",
                0.2f,
                new ConfigDescription(
                    "Glow strength. Matches the game Physical3D HUD glow default of 0.2 with soft compression.",
                    new AcceptableValueRange<float>(0f, 1.5f)));

            _symbologyGlowRadius = Config.Bind(
                "HMD Frame",
                "Symbology Glow Radius",
                3f,
                new ConfigDescription(
                    "Glow halo radius in pixels at 1080p.",
                    new AcceptableValueRange<float>(0f, 12f)));

            _symbologyGlowPower = Config.Bind(
                "HMD Frame",
                "Symbology Glow Power",
                1f,
                new ConfigDescription(
                    "Glow curve power (1 = linear; higher narrows the halo).",
                    new AcceptableValueRange<float>(0.75f, 2.5f)));

            _visualRevision = Config.Bind(
                "Advanced",
                "HMD Visual Revision",
                0,
                "Internal migration revision for HMD frame/glow/boot visuals.");

            _useGameHmdBoot = Config.Bind(
                "HMD Boot",
                "Use Game HMD Boot",
                true,
                "Tie the mod HMD startup animation to the game's Physical3D loading screen boot (started by the first throttle when landed).");

            _hmdBootFallback = Config.Bind(
                "HMD Boot",
                "Fallback Boot",
                HmdBootFallback.LegacyStartup,
                "Used when the game boot is unavailable or already finished: LegacyStartup plays the Startup effect, StandaloneBoot plays the synced HMD boot timeline, Off shows the feed instantly.");

            _bootGlowPulse = Config.Bind(
                "HMD Boot",
                "Boot Glow Pulse",
                0.4f,
                new ConfigDescription(
                    "Small glow pulse during boot reveal and end hold.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _windowWidth = Config.Bind(
                "HMD Window",
                "Window Width",
                0.55f,
                new ConfigDescription(
                    "FLIR window width as a fraction of the screen.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _windowHeight = Config.Bind(
                "HMD Window",
                "Window Height",
                0.75f,
                new ConfigDescription(
                    "FLIR window height as a fraction of the screen.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _windowOffsetX = Config.Bind(
                "HMD Window",
                "Window Offset X",
                0f,
                new ConfigDescription(
                    "Horizontal window offset. 0 centers the window on the gun sight.",
                    new AcceptableValueRange<float>(-0.5f, 0.5f)));

            _windowOffsetY = Config.Bind(
                "HMD Window",
                "Window Offset Y",
                0f,
                new ConfigDescription(
                    "Vertical window offset. 0 centers the window on the gun sight.",
                    new AcceptableValueRange<float>(-0.5f, 0.5f)));

            _windowWidthPixels = Config.Bind(
                "HMD Window",
                "Window Width Pixels",
                1408,
                new ConfigDescription(
                    "HMD native render width in pixels. This controls feed sharpness, not projected size.",
                    new AcceptableValueRange<int>(320, 4096)));

            _windowHeightPixels = Config.Bind(
                "HMD Window",
                "Window Height Pixels",
                810,
                new ConfigDescription(
                    "HMD native render height in pixels. This controls feed sharpness, not projected size.",
                    new AcceptableValueRange<int>(240, 2160)));

            _windowOffsetXPixels = Config.Bind(
                "HMD Window",
                "Window Offset X Pixels",
                0f,
                new ConfigDescription(
                    "Horizontal HMD projection offset in native pixels. Scales with the projected HMD.",
                    new AcceptableValueRange<float>(-4096f, 4096f)));

            _windowOffsetYPixels = Config.Bind(
                "HMD Window",
                "Window Offset Y Pixels",
                0f,
                new ConfigDescription(
                    "Vertical HMD projection offset in native pixels. Scales with the projected HMD.",
                    new AcceptableValueRange<float>(-2160f, 2160f)));

            _hmdHorizontalFov = Config.Bind(
                "HMD Window",
                "HMD Horizontal FOV",
                37.5f,
                new ConfigDescription(
                    "Horizontal angular size of the projected HMD image when HMD Fit Mode is Manual, or the aspect/sensor reference in FitGameHmd. Vanilla FOV determines how much of it is visible.",
                    new AcceptableValueRange<float>(5f, 170f)));

            _hmdVerticalFov = Config.Bind(
                "HMD Window",
                "HMD Vertical FOV",
                22.1f,
                new ConfigDescription(
                    "Vertical angular size of the projected HMD image when HMD Fit Mode is Manual; FitGameHmd fits inside the measured game HMD panel. When this matches vanilla FOV, the display fills the screen vertically.",
                    new AcceptableValueRange<float>(5f, 170f)));

            _hmdAspectLock = Config.Bind(
                "HMD Window",
                "Lock HMD Aspect",
                true,
                "Keep the horizontal and vertical HMD FOVs matched to the native image aspect. Unlock only for an intentional stretched projection.");

            _windowPixelsMigrated = Config.Bind(
                "Advanced",
                "Window Pixels Migrated",
                false,
                "Internal migration flag.");

            _hmdFovMigrated = Config.Bind(
                "Advanced",
                "HMD FOV Migrated",
                false,
                "Internal migration flag.");

            _hmdFovMigrationRevision = Config.Bind(
                "Advanced",
                "HMD FOV Migration Revision",
                0,
                "Internal migration revision.");

            _zoomCornerMigrated = Config.Bind(
                "Advanced",
                "Zoom Corner Migrated",
                false,
                "Internal migration flag.");

            _standardClarityMigrated = Config.Bind(
                "Advanced",
                "Standard Clarity Migrated",
                false,
                "Internal migration flag.");

            _windowPixelRepairDone = Config.Bind(
                "Advanced",
                "Window Pixel Repair Done",
                false,
                "Internal migration flag.");

            _adaptiveFpsDefaultMigrated = Config.Bind(
                "Advanced",
                "Adaptive FPS Default Migrated",
                false,
                "Internal migration flag.");

            _zoomPixelationOverhaulMigrated = Config.Bind(
                "Advanced",
                "Zoom Pixelation Overhaul Migrated",
                false,
                "Internal migration flag for the 4.4 zoom pixelation endpoint defaults.");

            _zoomPodPixelationDefaultMigrated = Config.Bind(
                "Advanced",
                "Zoom Pod Pixelation Default Migrated",
                false,
                "Internal migration flag for the optical pod max-zoom pixelation default.");

            _irGlowDefaultsMigrated = Config.Bind(
                "Advanced",
                "IR Glow Defaults Migrated",
                false,
                "Internal migration flag for the raised thermal fill defaults.");

            _irOverlayDefaultsMigrated = Config.Bind(
                "Advanced",
                "IR Overlay Defaults Migrated",
                false,
                "Internal migration flag for the translucent 4.3.4 IR overlay defaults.");

            _lightAmpFullColorMigrated = Config.Bind(
                "Advanced",
                "Light Amp Full Color Migrated",
                false,
                "Internal migration flag for the full-color Light Amp default.");

            _nukeDefaultsRevision = Config.Bind(
                "Advanced",
                "Nuke Defaults Revision",
                0,
                "Internal migration revision for nuke sensor defaults.");
#if STA_VULKAN
            _vulkanPerformanceRevision = Config.Bind(
                "Advanced",
                "Vulkan Performance Revision",
                0,
                "Internal revision for the Vulkan performance profile.");
#endif

            _cornerRadius = Config.Bind(
                "HMD Window",
                "Corner Radius",
                0.045f,
                new ConfigDescription(
                    "Window corner radius in screen-height units.",
                    new AcceptableValueRange<float>(0f, 0.2f)));

            _feather = Config.Bind(
                "HMD Window",
                "Edge Feather",
                0.002f,
                new ConfigDescription(
                    "Window edge softness in screen-height units.",
                    new AcceptableValueRange<float>(0.0001f, 0.05f)));

            _cockpitOverlay = Config.Bind(
                "HMD Window",
                "Cockpit Overlay",
                CockpitOverlayMode.FullOverlay,
                "FullOverlay only. SeeThroughCanopy and BehindPanel were removed; older values are migrated to FullOverlay.");

            _feedPlaneDistance = Config.Bind(
                "HMD Window",
                "Feed Plane Distance",
                0.55f,
                new ConfigDescription(
                    "Cockpit-camera feed plane distance in meters.",
                    new AcceptableValueRange<float>(0.05f, 2f)));

            _vrCompatibility = Config.Bind(
                "HMD Window",
                "VR Compatibility",
                true,
                "Use NOVR's tracked main camera and stereo HUD camera when present.");

            _vrFeedDistance = Config.Bind(
                "HMD Window",
                "VR Feed Distance",
                1000f,
                new ConfigDescription(
                    "Head-locked VR feed plane distance in meters. Larger values give more comfortable stereo depth.",
                    new AcceptableValueRange<float>(1f, 5000f)));

            _vrFeedZoom = Config.Bind(
                "HMD Window",
                "VR Feed Zoom",
                1.15f,
                new ConfigDescription(
                    "VR-only feed zoom. Higher values narrow the FLIR sensor FOV and the HMD window together.",
                    new AcceptableValueRange<float>(0.5f, 3f)));

            _vrHudOffsetX = Config.Bind(
                "HMD Window",
                "VR HUD Offset X",
                0f,
                new ConfigDescription(
                    "Manual horizontal VR HUD alignment in degrees. Positive shifts right.",
                    new AcceptableValueRange<float>(-15f, 15f)));

            _vrHudOffsetY = Config.Bind(
                "HMD Window",
                "VR HUD Offset Y",
                0f,
                new ConfigDescription(
                    "Manual vertical VR HUD alignment in degrees. Positive shifts up.",
                    new AcceptableValueRange<float>(-15f, 15f)));

            _cockpitDisplayHideMode = Config.Bind(
                "HMD Window",
                "Hide Cockpit Displays",
                CockpitDisplayHideMode.Never,
                "Cockpit display suppression mode. Never and WhenOpaque keep all cockpit MFDs, tacscreens and screens enabled; the opaque feed already occludes only the area it covers. Always is an explicit opt-in that hides detected cockpit display renderers while the feed is visible.");

            _feedRenderQueue = Config.Bind(
                "HMD Window",
                "Feed Render Queue",
                0,
                new ConfigDescription(
                    "Cockpit feed render queue. 0 = auto (above detected cockpit display queues).",
                    new AcceptableValueRange<int>(0, 5000)));

            _cockpitDisplayFilters = Config.Bind(
                "Advanced",
                "Cockpit Display Name Filters",
                "mfd,display,screen,instrument,targetscreen",
                "Comma-separated cockpit display name terms used by display hiding and auto feed queue detection.");

            _zoomInKey = Config.Bind(
                "Zoom",
                "Zoom In Key",
                new KeyboardShortcut(KeyCode.Equals),
                "Hold to zoom the FLIR feed in. Keypad plus also works.");

            _zoomOutKey = Config.Bind(
                "Zoom",
                "Zoom Out Key",
                new KeyboardShortcut(KeyCode.Minus),
                "Hold to zoom the FLIR feed out.");

            _zoomResetKey = Config.Bind(
                "Zoom",
                "Zoom Reset Key",
                new KeyboardShortcut(KeyCode.Home),
                "Reset FLIR zoom to 1x.");

            _standardMaxZoom = Config.Bind(
                "Zoom",
                "Standard Max Zoom",
                10f,
                new ConfigDescription(
                    "Maximum FLIR zoom for aircraft without the optical-pod zoom profile.",
                    new AcceptableValueRange<float>(1f, 60f)));

            _podMaxZoom = Config.Bind(
                "Zoom",
                "Optical Pod Max Zoom",
                20f,
                new ConfigDescription(
                    "Maximum FLIR zoom for aircraft with the optical-pod zoom profile.",
                    new AcceptableValueRange<float>(1f, 60f)));

            _podAircraftTokens = Config.Bind(
                "Zoom",
                "Optical Pod Aircraft Tokens",
                "Chicane,Cricket,Medusa,Darkreach,CAS1,A-19 Brawler",
                "Comma-separated aircraft unit-name tokens that receive the optical-pod zoom profile.");

            _zoomSpeed = Config.Bind(
                "Zoom",
                "Zoom Speed",
                1.5f,
                new ConfigDescription(
                    "Exponential zoom change per second while a zoom key is held.",
                    new AcceptableValueRange<float>(0.1f, 8f)));

            _zoomAcceleration = Config.Bind(
                "Zoom",
                "Zoom Acceleration",
                0.8f,
                new ConfigDescription(
                    "Ramp-up while the zoom control is held. 0 is constant speed.",
                    new AcceptableValueRange<float>(0f, 5f)));

            _zoomCurve = Config.Bind(
                "Zoom",
                "Zoom Curve",
                ZoomCurve.Linear,
                "Response curve for zoom input.");

            _linkFlirToCockpitFov = Config.Bind(
                "Zoom",
                "Link FLIR FOV To Cockpit FOV",
                false,
                "When off, manual cockpit FOV changes do not alter the FLIR zoom, pixelation, or HUD.");

            _flirBaseFov = Config.Bind(
                "Zoom",
                "FLIR Base FOV",
                0f,
                new ConfigDescription(
                    "Base vertical FOV for the FLIR camera when cockpit FOV linking is off. 0 uses the game's default FOV.",
                    new AcceptableValueRange<float>(0f, 120f)));

            _standardClarityPreset = Config.Bind(
                "Zoom",
                "Standard Clarity",
                StandardClarityPreset.High,
                "Clarity preset for non-optical aircraft. High gives a clearer default with digital pixelation starting at 3x.");

            _zoomSmoothing = Config.Bind(
                "Zoom",
                "Zoom Smoothing",
                8f,
                new ConfigDescription(
                    "Zoom smoothing speed.",
                    new AcceptableValueRange<float>(0.1f, 30f)));

            _standardResolutionScale = Config.Bind(
                "Zoom",
                "Standard Resolution Scale",
                0.70f,
                new ConfigDescription(
                    "How sharp the FLIR image is for standard aircraft. Lower = smoother performance but a softer image; higher = clearer but more demanding. Adaptive Resolution can lower it automatically.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _adaptiveResolution = Config.Bind(
                "Zoom",
                "Adaptive Resolution",
                true,
                "Automatically lower image sharpness to keep the frame rate up. The manual resolution scale is the maximum.");

            _adaptiveTargetFps = Config.Bind(
                "Zoom",
                "Adaptive Target FPS",
                50f,
                new ConfigDescription(
                    "The frame rate adaptive resolution tries to keep. Set this no higher than your monitor's refresh rate.",
                    new AcceptableValueRange<float>(30f, 240f)));

            _adaptiveMinScale = Config.Bind(
                "Zoom",
                "Adaptive Minimum Scale",
                0.5f,
                new ConfigDescription(
                    "The lowest sharpness adaptive resolution may use. Higher keeps the image clearer but may cost frames.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _adaptiveAdjustInterval = Config.Bind(
                "Zoom",
                "Adaptive Adjust Interval",
                2f,
                new ConfigDescription(
                    "Seconds between adaptive resolution adjustments.",
                    new AcceptableValueRange<float>(0.5f, 10f)));

            _adaptiveStep = Config.Bind(
                "Zoom",
                "Adaptive Step",
                0.05f,
                new ConfigDescription(
                    "How much sharpness changes each time adaptive resolution adjusts. Higher reacts faster but can look jumpy.",
                    new AcceptableValueRange<float>(0.01f, 0.2f)));

            _podResolutionScale = Config.Bind(
                "Zoom",
                "Optical Pod Resolution Scale",
                1f,
                new ConfigDescription(
                    "How sharp the optical pod image is. Lower = smoother performance; higher = clearer picture.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _standardFilterMode = Config.Bind(
                "Zoom",
                "Standard Filter Mode",
                FlirFilterMode.Bilinear,
                "How the image is smoothed when scaled. Bilinear is softer; Point keeps hard pixel edges.");

            _standardDigitalZoomPixelation = Config.Bind(
                "Zoom",
                "Standard Digital-Zoom Pixelation",
                true,
                "Make the zoomed image look blocky like a digital camera. This does not reduce frame rate.");

            _standardMaxZoomPixelScale = Config.Bind(
                "Zoom",
                "Standard Max-Zoom Pixel Scale",
                0.07f,
                new ConfigDescription(
                    "How blocky the image looks when fully zoomed in, as a fraction of the native window width. Lower = bigger, chunkier pixels; higher = clearer image.",
                    new AcceptableValueRange<float>(0.01f, 0.30f)));

            _standardPixelationStartZoom = Config.Bind(
                "Zoom",
                "Standard Pixelation Start Zoom",
                3f,
                new ConfigDescription(
                    "The zoom level where the image starts looking blocky. Lower starts sooner.",
                    new AcceptableValueRange<float>(1f, 60f)));

            _podDigitalZoomPixelation = Config.Bind(
                "Zoom",
                "Optical Pod Digital-Zoom Pixelation",
                true,
                "Make the zoomed optical pod image look blocky like a digital camera.");

            _podMaxZoomPixelScale = Config.Bind(
                "Zoom",
                "Optical Pod Max-Zoom Pixel Scale",
                0.055f,
                new ConfigDescription(
                    "How blocky the optical pod image looks when fully zoomed in, as a fraction of the native window width. Lower = bigger, chunkier pixels; higher = clearer.",
                    new AcceptableValueRange<float>(0.01f, 0.30f)));

            _podPixelationStartZoom = Config.Bind(
                "Zoom",
                "Optical Pod Pixelation Start Zoom",
                1.5f,
                new ConfigDescription(
                    "The zoom level where the optical pod image starts looking blocky. Lower starts sooner.",
                    new AcceptableValueRange<float>(1f, 60f)));

            _zoomHudEnabled = Config.Bind(
                "Zoom",
                "Zoom HUD",
                true,
                "Draw the current FLIR zoom readout over the feed.");

            _zoomHudCorner = Config.Bind(
                "Zoom",
                "Zoom HUD Corner",
                ZoomHudCorner.TopRight,
                "Corner or edge used by the zoom readout.");

            _zoomHudFormat = Config.Bind(
                "Zoom",
                "Zoom HUD Format",
                ZoomHudFormat.Multiplier,
                "Multiplier (2.4x), Fov (18 deg), or Both.");

            _zoomHudStyle = Config.Bind(
                "Zoom",
                "Zoom HUD Style",
                ZoomHudStyle.CompactScale,
                "Text is a minimal readout. CompactScale adds a slim magnification scale. FullScale adds tick labels and FOV.");

            _zoomHudFontSize = Config.Bind(
                "Zoom",
                "Zoom HUD Font Size",
                18f,
                new ConfigDescription(
                    "Zoom readout text size in screen pixels.",
                    new AcceptableValueRange<float>(10f, 48f)));

            _zoomHudSize = Config.Bind(
                "Zoom",
                "Zoom HUD Size",
                1f,
                new ConfigDescription(
                    "Overall zoom HUD size multiplier. Scales the text, scale bar, and backing together.",
                    new AcceptableValueRange<float>(0.5f, 2f)));

            _zoomHudColor = Config.Bind(
                "Zoom",
                "Zoom HUD Color",
                new Color(0f, 1f, 0f, 1f),
                "Color of the zoom readout.");

            _zoomHudOffsetX = Config.Bind(
                "Zoom",
                "Zoom HUD Offset X",
                0f,
                new ConfigDescription(
                    "Horizontal offset from the selected corner in screen pixels.",
                    new AcceptableValueRange<float>(-500f, 500f)));

            _zoomHudOffsetY = Config.Bind(
                "Zoom",
                "Zoom HUD Offset Y",
                0f,
                new ConfigDescription(
                    "Vertical offset from the selected corner in screen pixels.",
                    new AcceptableValueRange<float>(-500f, 500f)));

            _zoomHudBackground = Config.Bind(
                "Zoom",
                "Zoom HUD Background",
                true,
                "Draw a dark backing behind the zoom readout.");

            _zoomHudOpacity = Config.Bind(
                "Zoom",
                "Zoom HUD Opacity",
                0.85f,
                new ConfigDescription(
                    "Overall opacity of the zoom readout.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _zoomHudFade = Config.Bind(
                "Zoom",
                "Zoom HUD Fade",
                true,
                "Fade the zoom readout after the zoom level stops changing.");

            _zoomHudFadeDelay = Config.Bind(
                "Zoom",
                "Zoom HUD Fade Delay",
                2f,
                new ConfigDescription(
                    "Seconds before the zoom readout fades while idle.",
                    new AcceptableValueRange<float>(0.25f, 10f)));

            _zoomHudOnlyWhileZooming = Config.Bind(
                "Zoom",
                "Zoom HUD Only While Zooming",
                false,
                "Show the readout only while the zoom level is changing or fading out.");

            _zoomHudAvoidOverlap = Config.Bind(
                "Zoom",
                "Zoom HUD Avoid Overlap",
                true,
                "Automatically move the zoom HUD away from the center HUD area.");

            _showTargetOutlines = Config.Bind(
                "Targets",
                "Target Outlines",
                true,
                "Draw known enemy target brackets in the FLIR feed.");

            _enemiesOnly = Config.Bind(
                "Targets",
                "Enemies Only",
                true,
                "Only outline hostile units.");

            _showLastKnownTargets = Config.Bind(
                "Targets",
                "Show Last Known Targets",
                true,
                "Keep outlining targets at their last known position when they are not currently observed.");

            _targetLastKnownMaxAge = Config.Bind(
                "Targets",
                "Last Known Target Max Age",
                5f,
                new ConfigDescription(
                    "Seconds to keep an unobserved last-known target marker after its last live observation. Set to 0 to disable aging.",
                    new AcceptableValueRange<float>(0f, 60f)));

            _targetMarkingMode = Config.Bind(
                "Targets",
                "Target Marking Mode",
                TargetMarkingMode.AllEnemyCategories,
                "AllEnemyCategories marks all enemy categories. EnemyAircraftGroundShips excludes buildings. ExplicitTargetsOnly marks only the target list.");

            _targetEnemyAircraft = Config.Bind(
                "Targets",
                "Enemy Aircraft",
                true,
                "Mark enemy aircraft.");

            _targetEnemyGround = Config.Bind(
                "Targets",
                "Enemy Ground Vehicles",
                true,
                "Mark enemy ground vehicles.");

            _targetEnemyShips = Config.Bind(
                "Targets",
                "Enemy Ships",
                true,
                "Mark enemy ships.");

            _targetEnemyBuildings = Config.Bind(
                "Targets",
                "Enemy Buildings",
                true,
                "Mark enemy buildings when the marking mode allows buildings.");

            _targetNeutrals = Config.Bind(
                "Targets",
                "Neutral / Unfactioned",
                false,
                "Mark neutral or unfactioned units. Off by default.");

            _targetUnknown = Config.Bind(
                "Targets",
                "Unknown / Missiles",
                false,
                "Mark units that cannot be classified as aircraft, ground, ship, or building.");

            _targetViewportMargin = Config.Bind(
                "Targets",
                "Viewport Margin",
                0.02f,
                new ConfigDescription(
                    "Extra normalized margin around the FLIR viewport for visible-target checks.",
                    new AcceptableValueRange<float>(0f, 0.2f)));

            _targetColor = Config.Bind(
                "Targets",
                "Target Outline Color",
                new Color(1f, 0.078431f, 0.039216f, 1f),
                "Color of target brackets. Alpha controls outline opacity.");

            _targetMaxRange = Config.Bind(
                "Targets",
                "Target Max Range",
                8000f,
                new ConfigDescription(
                    "Maximum target range in meters.",
                    new AcceptableValueRange<float>(100f, 50000f)));

            _targetMaxCount = Config.Bind(
                "Targets",
                "Target Max Count",
                32,
                new ConfigDescription(
                    "Maximum number of target brackets drawn at once.",
                    new AcceptableValueRange<int>(1, 64)));

            _targetBorderWidth = Config.Bind(
                "Targets",
                "Target Marker Border Width",
                0.003f,
                new ConfigDescription(
                    "Target marker border/line width as a fraction of feed height.",
                    new AcceptableValueRange<float>(0.0005f, 0.02f)));

            _targetGap = Config.Bind(
                "Targets",
                "Target Marker Gap",
                0.25f,
                new ConfigDescription(
                    "Center gap for crosshair-style target markers.",
                    new AcceptableValueRange<float>(0f, 0.9f)));

            _targetArmLength = Config.Bind(
                "Targets",
                "Target Marker Arm Length",
                0.55f,
                new ConfigDescription(
                    "Crosshair arm length as a fraction of the marker radius.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _targetRotation = Config.Bind(
                "Targets",
                "Target Marker Rotation",
                0f,
                new ConfigDescription(
                    "Target marker rotation in degrees.",
                    new AcceptableValueRange<float>(-180f, 180f)));

            _targetMarkerOpacity = Config.Bind(
                "Targets",
                "Target Marker Opacity",
                1f,
                new ConfigDescription(
                    "Opacity multiplier for target markers.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _targetLastKnownOpacity = Config.Bind(
                "Targets",
                "Target Last Known Opacity",
                0.45f,
                new ConfigDescription(
                    "Opacity multiplier for brackets at a last known position.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _targetSizeScale = Config.Bind(
                "Targets",
                "Target Size Scale",
                1f,
                new ConfigDescription(
                    "Multiplier for target bracket size.",
                    new AcceptableValueRange<float>(0.1f, 4f)));

            _targetScaleMode = Config.Bind(
                "Targets",
                "Target Scale Mode",
                TargetScaleMode.Hybrid,
                "WorldSize scales from the target radius and distance. ScreenSize uses a fixed viewport size. Hybrid uses world size clamped to the min/max screen size.");

            _targetScreenSize = Config.Bind(
                "Targets",
                "Target Screen Size",
                0.05f,
                new ConfigDescription(
                    "Half-height of the target marker as a fraction of the viewport when using ScreenSize.",
                    new AcceptableValueRange<float>(0.005f, 0.4f)));

            _targetMinScreenSize = Config.Bind(
                "Targets",
                "Target Min Screen Size",
                0.02f,
                new ConfigDescription(
                    "Minimum target marker half-height as a fraction of the viewport.",
                    new AcceptableValueRange<float>(0.005f, 0.4f)));

            _targetMaxScreenSize = Config.Bind(
                "Targets",
                "Target Max Screen Size",
                0.14f,
                new ConfigDescription(
                    "Maximum target marker half-height as a fraction of the viewport.",
                    new AcceptableValueRange<float>(0.005f, 0.4f)));

            _targetStyle = Config.Bind(
                "Targets",
                "Target Outline Style",
                TargetOutlineStyle.CornerBrackets,
                "CornerBrackets, Box, Crosshair, Circle, Diamond, Chevron, Dot, CustomTexture, or Contour.");

            _markerStyleUserApplied = Config.Bind(
                "Targets",
                "Marker Style User Applied",
                false,
                "Internal flag set when the F8 marker editor applies a custom style. Prevents the default-style migration from overriding it.");

            _targetContourScope = Config.Bind(
                "Targets",
                "Target Contour Scope",
                TargetContourScope.SelectedTarget,
                "Which targets get outlines in FLIR. Off = none; Selected = only your locked target; Target List = locked and tracked targets; All Known = every known target.");

            _targetContourCctvScope = Config.Bind(
                "Targets",
                "CCTV / Light Amp Contour Scope",
                TargetContourScope.AllKnown,
                "Which targets get outlines in CCTV and Light Amp. Defaults to every known target.");

            _targetContourOverlay = Config.Bind(
                "Targets",
                "Selected Target Contour",
                true,
                "Draw outlines around target silhouettes in FLIR, CCTV, and Light Amp. Use the scope settings above to choose which targets.");

            _targetContourColor = Config.Bind(
                "Targets",
                "Target Contour Color",
                new Color(0f, 1f, 0f, 1f),
                "Color of the target silhouette outline.");

            _targetContourThickness = Config.Bind(
                "Targets",
                "Target Contour Thickness",
                2f,
                new ConfigDescription(
                    "How thick the target outline is.",
                    new AcceptableValueRange<float>(0.5f, 8f)));

            _targetContourOpacity = Config.Bind(
                "Targets",
                "Target Contour Opacity",
                1f,
                new ConfigDescription(
                    "How strongly the target outline shows over the image.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _targetContourMaskFlipY = Config.Bind(
                "Targets",
                "Contour Mask Flip Y",
                false,
                "Turn on if target outlines appear upside down.");

            _targetContourSmoothing = Config.Bind(
                "Targets",
                "Contour Smoothing",
                1f,
                new ConfigDescription(
                    "Round off jagged outline edges. Higher = softer and fills small gaps.",
                    new AcceptableValueRange<float>(0f, 4f)));

            _targetContourKeepPrevious = Config.Bind(
                "Targets",
                "Keep Previous Contours",
                true,
                "Keep the last target outlined briefly after it leaves view.");

            _targetContourMaxTargets = Config.Bind(
                "Targets",
                "Max Contour Targets",
                24,
                new ConfigDescription(
                    "Limit how many targets get outlines. Lower is faster.",
                    new AcceptableValueRange<int>(1, 64)));

            _targetContourResolutionScale = Config.Bind(
                "Targets",
                "Target Contour Resolution Scale",
                1f,
                new ConfigDescription(
                    "How closely outlines follow the target shape. Lower = faster but rougher.",
                    new AcceptableValueRange<float>(0.25f, 1f)));

            _irGlowEnabled = Config.Bind(
                "IR Glow",
                "Enable IR Glow",
                true,
                "Draw visual-only infrared glow for aircraft, ground vehicles, and ships. Buildings are excluded.");

            _irGlowIntensity = Config.Bind(
                "IR Glow",
                "Glow Intensity",
                1f,
                new ConfigDescription(
                    "How bright the heat silhouette looks. Higher = brighter.",
                    new AcceptableValueRange<float>(0f, 3f)));

            _irGlowRadiusScale = Config.Bind(
                "IR Glow",
                "Glow Radius Scale",
                1f,
                new ConfigDescription(
                    "Scales the screen-space size of thermal glow sources.",
                    new AcceptableValueRange<float>(0.25f, 3f)));

            _irGlowBodyHalo = Config.Bind(
                "IR Glow",
                "Body Halo",
                0.25f,
                new ConfigDescription(
                    "Soft body-source halo around aircraft.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _irGlowExplosionHalo = Config.Bind(
                "IR Glow",
                "Explosion Halo",
                0.50f,
                new ConfigDescription(
                    "Halo strength around explosion cores.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _irGlowThermalBloom = Config.Bind(
                "IR Glow",
                "Thermal Bloom",
                0.30f,
                new ConfigDescription(
                    "Local bloom around thermal cores. Does not add a full-screen effect.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _irGlowThermalNoise = Config.Bind(
                "IR Glow",
                "Thermal Noise",
                0.10f,
                new ConfigDescription(
                    "Flicker and turbulence inside thermal source halos.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _irGlowBodyPartGradient = Config.Bind(
                "IR Glow",
                "Body Part Gradient",
                0.50f,
                new ConfigDescription(
                    "How much heat varies between parts of ground vehicles. Aircraft and ships use one even heat level.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _irGlowThermalEffectOpacity = Config.Bind(
                "IR Glow",
                "Thermal Effect Opacity",
                0.80f,
                new ConfigDescription(
                    "Brightness of explosions and muzzle flashes, independent of body fill.",
                    new AcceptableValueRange<float>(0f, 1.5f)));

            _irGlowMaxSources = Config.Bind(
                "IR Glow",
                "Max IR Sources",
                16,
                new ConfigDescription(
                    "Limit how many heat sources are drawn. Lower is faster.",
                    new AcceptableValueRange<int>(1, 20)));

            _irGlowMaxRange = Config.Bind(
                "IR Glow",
                "Max IR Range",
                15000f,
                new ConfigDescription(
                    "Maximum distance in meters for thermal sources. IR fades out over the last 20% of this range.",
                    new AcceptableValueRange<float>(500f, 15000f)));

            _irGlowUpdateRate = Config.Bind(
                "IR Glow",
                "IR Update Rate",
                10f,
                new ConfigDescription(
                    "How often heat strengths are refreshed. Their screen positions still update every frame.",
                    new AcceptableValueRange<float>(2f, 30f)));

            _irGlowAircraft = Config.Bind(
                "IR Glow",
                "Aircraft IR Glow",
                true,
                "Use the aircraft's real IRSource engine intensities.");

            _irGlowGround = Config.Bind(
                "IR Glow",
                "Ground Vehicle IR Glow",
                true,
                "Synthesize thermal glow for ground vehicles.");

            _irGlowShips = Config.Bind(
                "IR Glow",
                "Ship IR Glow",
                true,
                "Synthesize thermal glow for ships.");

            _irGlowExplosions = Config.Bind(
                "IR Glow",
                "Explosion IR Glow",
                true,
                "Draw large thermal signatures for active explosions.");

            _irGlowExplosionsRaw = Config.Bind(
                "IR Glow",
                "Explosion IR Glow In Raw Passthrough",
                false,
                "Also draw the IR Glow explosion signature while Raw Explosion Passthrough is active. This is a mod overlay and can double-draw with the game's raw fireball.");

            _irGlowFiringBuildRate = Config.Bind(
                "IR Glow",
                "Firing Heat Build Rate",
                4f,
                new ConfigDescription(
                    "Heat per second added while a ground vehicle is firing.",
                    new AcceptableValueRange<float>(0.5f, 12f)));

            _irGlowFiringCoolRate = Config.Bind(
                "IR Glow",
                "Firing Heat Cool Rate",
                1.5f,
                new ConfigDescription(
                    "Heat per second dissipated after a ground vehicle stops firing.",
                    new AcceptableValueRange<float>(0.1f, 8f)));

            _irGlowExplosionHeat = Config.Bind(
                "IR Glow",
                "Explosion Heat",
                12f,
                new ConfigDescription(
                    "Maximum visual heat for an explosion.",
                    new AcceptableValueRange<float>(4f, 12f)));

            _irGlowExplosionRadiusScale = Config.Bind(
                "IR Glow",
                "Explosion Radius Scale",
                0.35f,
                new ConfigDescription(
                    "Explosion glow radius as a fraction of blast radius.",
                    new AcceptableValueRange<float>(0.05f, 1f)));

            _irGlowExplosionDuration = Config.Bind(
                "IR Glow",
                "Explosion Duration",
                2.5f,
                new ConfigDescription(
                    "Base visual duration of an explosion signature.",
                    new AcceptableValueRange<float>(0.5f, 10f)));

            _irGlowSilhouetteFill = Config.Bind(
                "IR Glow",
                "Silhouette Fill",
                true,
                "Fill IR-emitting aircraft, ground vehicles, and ships with the thermal contour color. Explosions remain radial glow.");

            _irGlowSilhouetteOpacity = Config.Bind(
                "IR Glow",
                "Silhouette Fill Opacity",
                0.85f,
                new ConfigDescription(
                    "Opacity of the filled thermal silhouette.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _irGlowSilhouetteFeather = Config.Bind(
                "IR Glow",
                "Silhouette Feather",
                2f,
                new ConfigDescription(
                    "Soften the edge of the heat silhouette. Higher = softer.",
                    new AcceptableValueRange<float>(0f, 12f)));

            _irGlowSilhouetteGlow = Config.Bind(
                "IR Glow",
                "Silhouette Edge Glow",
                0.35f,
                new ConfigDescription(
                    "Soft edge glow around the filled silhouette, not a ring.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _thermalMaskFlipY = Config.Bind(
                "IR Glow",
                "Thermal Mask Flip Y",
                false,
                "Turn on if the heat silhouette appears upside down. This is separate from the target outline flip.");

            _irGlowFireballThreshold = Config.Bind(
                "IR Glow",
                "Fireball Luma Threshold",
                0.30f,
                new ConfigDescription(
                    "Brightness threshold used to contour the hot core of explosions.",
                    new AcceptableValueRange<float>(0.02f, 0.9f)));

            _irGlowFireballFeather = Config.Bind(
                "IR Glow",
                "Fireball Edge Feather",
                0.10f,
                new ConfigDescription(
                    "Soft edge width for the luminance-based fireball contour.",
                    new AcceptableValueRange<float>(0.005f, 0.4f)));

            _irGlowFireballScanlineBoost = Config.Bind(
                "IR Glow",
                "Explosion Scanline Strength",
                0.7f,
                new ConfigDescription(
                    "Scanline contrast around the brightest explosion/fireball area. A base amount applies at 1x; zoom increases it.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _irGlowFireballScanlineFrequency = Config.Bind(
                "IR Glow",
                "Explosion Scanline Frequency",
                1.7f,
                new ConfigDescription(
                    "Scanline frequency used around the explosion/fireball area.",
                    new AcceptableValueRange<float>(0.2f, 12f)));

            _digitalZoomBlur = Config.Bind(
                "Zoom",
                "Digital Zoom Blur",
                0.10f,
                new ConfigDescription(
                    "Blur applied to the FLIR feed as digital zoom pixelates. Increase for a softer sensor image; 0 keeps blocks crisp.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _cctvExposure = Config.Bind(
                "CCTV",
                "CCTV Exposure",
                1f,
                new ConfigDescription(
                    "Exposure multiplier for the full-color CCTV feed.",
                    new AcceptableValueRange<float>(0.1f, 8f)));

            _cctvBrightness = Config.Bind(
                "CCTV",
                "CCTV Brightness",
                0f,
                new ConfigDescription(
                    "Brightness offset for the CCTV feed.",
                    new AcceptableValueRange<float>(-0.5f, 0.5f)));

            _cctvContrast = Config.Bind(
                "CCTV",
                "CCTV Contrast",
                1f,
                new ConfigDescription(
                    "Contrast for the CCTV feed. 1 matches the outside view; applied to the linear HDR scene before the game's outdoor grade.",
                    new AcceptableValueRange<float>(0.1f, 4f)));

            _cctvGamma = Config.Bind(
                "CCTV",
                "CCTV Gamma",
                1f,
                new ConfigDescription(
                    "Gamma for the CCTV feed.",
                    new AcceptableValueRange<float>(0.1f, 4f)));

            _cctvBlackLevel = Config.Bind(
                "CCTV",
                "CCTV Black Level",
                0f,
                new ConfigDescription(
                    "Black lift for the CCTV feed.",
                    new AcceptableValueRange<float>(0f, 0.5f)));

            _cctvScanlines = Config.Bind(
                "CCTV",
                "CCTV Scanlines",
                0.30f,
                new ConfigDescription(
                    "Full-frame scanline strength for CCTV.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _cctvNoise = Config.Bind(
                "CCTV",
                "CCTV Noise",
                0.02f,
                new ConfigDescription(
                    "Sensor noise strength for CCTV.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _cctvIntensity = Config.Bind(
                "CCTV",
                "CCTV Intensity",
                1f,
                new ConfigDescription(
                    "Overall CCTV feed intensity.",
                    new AcceptableValueRange<float>(0f, 2f)));

            _cctvTint = Config.Bind(
                "CCTV",
                "CCTV Tint",
                Color.white,
                "Tint applied to the CCTV feed. White keeps the matched outside-view colors.");

            _lightAmpUpdateInterval = Config.Bind(
                "Light Amp",
                "Light Amp Update Interval",
                1f,
                new ConfigDescription(
                    "Seconds between Light Amp auto-exposure adjustments.",
                    new AcceptableValueRange<float>(0.25f, 5f)));

            _lightAmpBrightnessTarget = Config.Bind(
                "Light Amp",
                "Light Amp Brightness Target",
                0.55f,
                new ConfigDescription(
                    "Final brightness target for Light Amp auto exposure.",
                    new AcceptableValueRange<float>(0.05f, 0.95f)));

            _lightAmpMinGain = Config.Bind(
                "Light Amp",
                "Light Amp Min Gain",
                1f,
                new ConfigDescription(
                    "Minimum Light Amp gain.",
                    new AcceptableValueRange<float>(1f, 8f)));

            _lightAmpMaxGain = Config.Bind(
                "Light Amp",
                "Light Amp Max Gain",
                12f,
                new ConfigDescription(
                    "Maximum Light Amp gain.",
                    new AcceptableValueRange<float>(1f, 64f)));

            _lightAmpGammaMin = Config.Bind(
                "Light Amp",
                "Light Amp Gamma Min",
                0.55f,
                new ConfigDescription(
                    "Minimum auto-tuned Light Amp gamma.",
                    new AcceptableValueRange<float>(0.2f, 3f)));

            _lightAmpGammaMax = Config.Bind(
                "Light Amp",
                "Light Amp Gamma Max",
                1.8f,
                new ConfigDescription(
                    "Maximum auto-tuned Light Amp gamma.",
                    new AcceptableValueRange<float>(0.2f, 3f)));

            _lightAmpContrast = Config.Bind(
                "Light Amp",
                "Light Amp Contrast",
                1.1f,
                new ConfigDescription(
                    "Contrast for the amplified night-vision feed.",
                    new AcceptableValueRange<float>(0.1f, 4f)));

            _lightAmpBloom = Config.Bind(
                "Light Amp",
                "Light Amp Bloom",
                0.35f,
                new ConfigDescription(
                    "Bright-pass bloom strength around highlights.",
                    new AcceptableValueRange<float>(0f, 2f)));

            _lightAmpScanlines = Config.Bind(
                "Light Amp",
                "Light Amp Scanlines",
                0.35f,
                new ConfigDescription(
                    "Full-frame scanline strength for Light Amp.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _lightAmpNoise = Config.Bind(
                "Light Amp",
                "Light Amp Noise",
                0.03f,
                new ConfigDescription(
                    "Sensor noise strength for Light Amp.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _lightAmpBlackLevel = Config.Bind(
                "Light Amp",
                "Light Amp Black Level",
                0f,
                new ConfigDescription(
                    "Black lift for the Light Amp feed.",
                    new AcceptableValueRange<float>(0f, 0.5f)));

            _lightAmpIntensity = Config.Bind(
                "Light Amp",
                "Light Amp Intensity",
                1f,
                new ConfigDescription(
                    "Overall Light Amp feed intensity.",
                    new AcceptableValueRange<float>(0f, 2f)));

            _lightAmpColor = Config.Bind(
                "Light Amp",
                "Light Amp Color",
                Color.white,
                "Optional tint for the full-color Light Amp feed. White preserves the original scene colors.");

            _nukeEffectsEnabled = Config.Bind(
                "Sensor Effects",
                "Nuke Effects",
                true,
                "Enable large-explosion screen distortion and persistent dead pixels on the vision feed.");

            _nukeYieldThreshold = Config.Bind(
                "Sensor Effects",
                "Nuke Yield Threshold",
                1.5f,
                new ConfigDescription(
                    "Minimum Shockwave yield in kilotons before nuke sensor effects trigger.",
                    new AcceptableValueRange<float>(0.1f, 10000f)));

            _nukeDistortionStrength = Config.Bind(
                "Sensor Effects",
                "Distortion Strength",
                0.012f,
                new ConfigDescription(
                    "Maximum UV warp strength on the vision feed.",
                    new AcceptableValueRange<float>(0f, 0.08f)));

            _nukeDistortionDuration = Config.Bind(
                "Sensor Effects",
                "Distortion Duration",
                10f,
                new ConfigDescription(
                    "Seconds of pixelated screen distortion after a large explosion.",
                    new AcceptableValueRange<float>(0.2f, 20f)));

            _nukeDistortionFrequency = Config.Bind(
                "Sensor Effects",
                "Distortion Frequency",
                15f,
                new ConfigDescription(
                    "Pixel-block wobble speed.",
                    new AcceptableValueRange<float>(0.5f, 30f)));

            _nukeDistortionPixelSize = Config.Bind(
                "Sensor Effects",
                "Distortion Pixel Size",
                8f,
                new ConfigDescription(
                    "Pixel block size in feed pixels for nuke distortion.",
                    new AcceptableValueRange<float>(2f, 32f)));

            _nukeDeadPixels = Config.Bind(
                "Sensor Effects",
                "Dead Pixels",
                true,
                "Leave fixed dead pixels on the vision feed after a large explosion. They persist until the player enters a new aircraft.");

            _nukeDeadPixelCount = Config.Bind(
                "Sensor Effects",
                "Dead Pixel Count",
                40f,
                new ConfigDescription(
                    "Number of dead-pixel blocks left after a large explosion.",
                    new AcceptableValueRange<float>(1f, 64f)));

            _nukeDeadPixelSize = Config.Bind(
                "Sensor Effects",
                "Dead Pixel Size",
                2f,
                new ConfigDescription(
                    "Dead-pixel block size in feed pixels.",
                    new AcceptableValueRange<float>(1f, 12f)));

            _nukeDeadPixelStyle = Config.Bind(
                "Sensor Effects",
                "Dead Pixel Style",
                DeadPixelStyle.Block,
                "Dead-pixel shape: Block, Speckle, or Cross. Cross uses a minimum 3x3 footprint.");

            _nukeDeadPixelColor = Config.Bind(
                "Sensor Effects",
                "Dead Pixel Color",
                Color.black,
                "Color of fixed dead pixels on the vision feed.");

            _irGlowAircraftIRBody = Config.Bind(
                "IR Glow",
                "Aircraft IR Body Glow",
                0.65f,
                new ConfigDescription(
                    "How bright the aircraft heat silhouette is, based on the cockpit heat reading.",
                    new AcceptableValueRange<float>(0f, 1.5f)));

            _thermalBodyResolutionScale = Config.Bind(
                "IR Glow",
                "Thermal Body Resolution Scale",
                0.75f,
                new ConfigDescription(
                    "How detailed the heat silhouette is. Lower = faster but softer.",
                    new AcceptableValueRange<float>(0.5f, 1f)));

            _thermalMaskDiagnostics = Config.Bind(
                "IR Glow",
                "Thermal Mask Diagnostics",
                false,
                "Log diagnostic counts when the heat silhouette rebuilds. Only needed for troubleshooting.");

            _irGlowGroundBody = Config.Bind(
                "IR Glow",
                "Ground Body Glow",
                0.6f,
                new ConfigDescription(
                    "Hull glow strength relative to ground vehicle engine heat.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _irGlowShipBody = Config.Bind(
                "IR Glow",
                "Ship Body Glow",
                0.8f,
                new ConfigDescription(
                    "Hull glow strength relative to ship engine heat.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _irGlowGroundStrength = Config.Bind(
                "IR Glow",
                "Ground Glow Strength",
                1f,
                new ConfigDescription(
                    "Brightness multiplier for ground vehicle thermal sources.",
                    new AcceptableValueRange<float>(0f, 2f)));

            _irGlowShipStrength = Config.Bind(
                "IR Glow",
                "Ship Glow Strength",
                1f,
                new ConfigDescription(
                    "Brightness multiplier for ship thermal sources.",
                    new AcceptableValueRange<float>(0f, 2f)));

            _irGlowGroundIdle = Config.Bind(
                "IR Glow",
                "Ground Idle Heat",
                1f,
                new ConfigDescription(
                    "Ground vehicle heat while stationary, on the 0-12 IR scale.",
                    new AcceptableValueRange<float>(0f, 12f)));

            _irGlowGroundMoving = Config.Bind(
                "IR Glow",
                "Ground Moving Heat",
                7f,
                new ConfigDescription(
                    "Ground vehicle heat at full speed, on the 0-12 IR scale.",
                    new AcceptableValueRange<float>(0f, 12f)));

            _irGlowGroundFiring = Config.Bind(
                "IR Glow",
                "Ground Firing Heat",
                2.5f,
                new ConfigDescription(
                    "Extra ground vehicle heat after firing.",
                    new AcceptableValueRange<float>(0f, 8f)));

            _irGlowShipIdle = Config.Bind(
                "IR Glow",
                "Ship Idle Heat",
                1.2f,
                new ConfigDescription(
                    "Ship heat while idle, on the 0-12 IR scale.",
                    new AcceptableValueRange<float>(0f, 12f)));

            _irGlowShipThrottle = Config.Bind(
                "IR Glow",
                "Ship Throttle Heat",
                5f,
                new ConfigDescription(
                    "Ship heat at full throttle, on the 0-12 IR scale.",
                    new AcceptableValueRange<float>(0f, 12f)));

            _irGlowMuzzle = Config.Bind(
                "IR Glow",
                "Muzzle Heat",
                2f,
                new ConfigDescription(
                    "Temporary thermal flash intensity after a weapon fires.",
                    new AcceptableValueRange<float>(0f, 8f)));

            _irGlowBurning = Config.Bind(
                "IR Glow",
                "Burning Heat",
                10f,
                new ConfigDescription(
                    "Heat assigned to burning vehicles and ships.",
                    new AcceptableValueRange<float>(0f, 12f)));

            _fireMaskResolutionScale = Config.Bind(
                "Fire Effects",
                "Fire Mask Resolution Scale",
                0.65f,
                new ConfigDescription(
                    "Procedural afterburner/missile plume mask resolution relative to the FLIR feed. Capped at 768 px.",
                    new AcceptableValueRange<float>(0.2f, 1f)));

            _plumeEnabled = Config.Bind(
                "Fire Effects",
                "Afterburner Plume",
                true,
                "Draw a procedural turbulent exhaust column for aircraft in afterburner.");

            _plumeOpacity = Config.Bind(
                "Fire Effects",
                "Plume Opacity",
                0.85f,
                new ConfigDescription(
                    "Opacity of the procedural afterburner plume.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _plumeLength = Config.Bind(
                "Fire Effects",
                "Plume Length",
                6f,
                new ConfigDescription(
                    "Base plume length in meters. Scales with afterburner amount.",
                    new AcceptableValueRange<float>(2f, 20f)));

            _plumeWidth = Config.Bind(
                "Fire Effects",
                "Plume Width",
                1.2f,
                new ConfigDescription(
                    "Base plume width in meters. Scales with afterburner amount.",
                    new AcceptableValueRange<float>(0.2f, 4f)));

            _missilePlumeLength = Config.Bind(
                "Fire Effects",
                "Missile Plume Length",
                2.5f,
                new ConfigDescription(
                    "Base procedural motor plume length for active missiles, in meters.",
                    new AcceptableValueRange<float>(0.5f, 20f)));

            _missilePlumeWidth = Config.Bind(
                "Fire Effects",
                "Missile Plume Width",
                0.4f,
                new ConfigDescription(
                    "Base procedural motor plume width for active missiles, in meters.",
                    new AcceptableValueRange<float>(0.05f, 3f)));

            _plumeTurbulence = Config.Bind(
                "Fire Effects",
                "Plume Turbulence",
                0.65f,
                new ConfigDescription(
                    "Procedural breakup and noise in the afterburner plume.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _plumeMaxRange = Config.Bind(
                "Fire Effects",
                "Plume Range",
                15000f,
                new ConfigDescription(
                    "Maximum distance for the afterburner plume.",
                    new AcceptableValueRange<float>(500f, 15000f)));

            _explosionOverhaulEnabled = Config.Bind(
                "Explosions",
                "Cauliflower Overhaul",
                true,
                "Enable the layered Cauliflower explosion overhaul.");

            _explosionRawPassthrough = Config.Bind(
                "Explosions",
                "Raw Explosion Passthrough",
                true,
                "Show the game's raw explosion particles, flash, and light in the FLIR feed and disable the Cauliflower explosion mask. Use false to test the mask path.");

            _rawFireHeatEnabled = Config.Bind(
                "Explosions",
                "Raw Fire Heat",
                true,
                "Lift structured raw fire pixels toward white-hot in FLIR. This is a feed-shader presentation layer; it does not replace or hide the game's fire particles.");

            _rawFireHeatStrength = Config.Bind(
                "Explosions",
                "Raw Fire Strength",
                1.0f,
                new ConfigDescription(
                    "White-hot lift applied to detected fire pixels.",
                    new AcceptableValueRange<float>(0f, 1.5f)));

            _rawFireHeatThreshold = Config.Bind(
                "Explosions",
                "Raw Fire Threshold",
                0.35f,
                new ConfigDescription(
                    "Scene luminance gate for raw fire detection.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _rawFireHeatFeather = Config.Bind(
                "Explosions",
                "Raw Fire Feather",
                0.10f,
                new ConfigDescription(
                    "Softness of the raw fire luminance gate.",
                    new AcceptableValueRange<float>(0.01f, 0.5f)));

            _rawFireHeatDetail = Config.Bind(
                "Explosions",
                "Raw Fire Detail",
                0.75f,
                new ConfigDescription(
                    "Local-contrast gain for the clipped fire core.",
                    new AcceptableValueRange<float>(0f, 4f)));

            _rawFireHeatWarm = Config.Bind(
                "Explosions",
                "Raw Fire Warm Seed",
                0.45f,
                new ConfigDescription(
                    "Yellow/orange fringe weight for fire detection.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _rawFireHeatDilate = Config.Bind(
                "Explosions",
                "Raw Fire Dilate",
                3f,
                new ConfigDescription(
                    "Warm-seed dilation in feed texels.",
                    new AcceptableValueRange<float>(0.5f, 6f)));

            _rawFireHeatPolarityAssist = Config.Bind(
                "Explosions",
                "Raw Fire Polarity Assist",
                0.1f,
                new ConfigDescription(
                    "Extra white lift needed to reach a true black core in BHOT across color presets.",
                    new AcceptableValueRange<float>(0f, 0.5f)));

            _rawFireHeatDebug = Config.Bind(
                "Explosions",
                "Raw Fire Debug",
                false,
                "FLIR only. Diagnostic RGB channels: R=fireCore (detected fire), G=fireWarm (warm-colour gate; terrain is green, fire adds red for yellow/orange), B=fireDetail (local contrast). Clean diagnostic output: bypasses palette, BHOT, white clip, noise/scanlines, dead pixels, startup and thermal/fire overlays.");

            _rawFireHeatGlow = Config.Bind(
                "Explosions",
                "Raw Fire Glow",
                1.0f,
                new ConfigDescription(
                    "Strength of the bright halo around hot FLIR fire/explosion pixels. 0 disables.",
                    new AcceptableValueRange<float>(0f, 4f)));

            _rawFireHeatGlowRadius = Config.Bind(
                "Explosions",
                "Raw Fire Glow Radius",
                3.0f,
                new ConfigDescription(
                    "Outer halo radius in feed texels.",
                    new AcceptableValueRange<float>(1f, 12f)));

            _rawFireHeatGlowLevel = Config.Bind(
                "Explosions",
                "Raw Fire Glow Level",
                0.55f,
                new ConfigDescription(
                    "Raw pre-exposure linear luma needed for a neighbour pixel to contribute fire halo.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _rawFireHeatGlowFeather = Config.Bind(
                "Explosions",
                "Raw Fire Glow Feather",
                0.15f,
                new ConfigDescription(
                    "Softness of the raw fire glow luma gate.",
                    new AcceptableValueRange<float>(0.01f, 0.5f)));

            _rawFireHeatGlowRed = Config.Bind(
                "Explosions",
                "Raw Fire Glow Redness",
                0.62f,
                new ConfigDescription(
                    "Minimum red dominance ((r-b)/r) for a neighbour pixel to glow, avoiding sunlit sand.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _rawFireHeatFillLevel = Config.Bind(
                "Explosions",
                "Raw Fire Fill Level",
                0.80f,
                new ConfigDescription(
                    "Raw pre-exposure linear luma at which bright fire fills white-hot.",
                    new AcceptableValueRange<float>(0.3f, 0.99f)));

            _explosionIntensity = Config.Bind(
                "Explosions",
                "Explosion Intensity",
                1f,
                new ConfigDescription(
                    "Overall intensity of the Cauliflower fire, smoke, dust, and debris layers.",
                    new AcceptableValueRange<float>(0.1f, 2f)));

            _explosionCoreBoost = Config.Bind(
                "Explosions",
                "Explosion Core Boost",
                1.25f,
                new ConfigDescription(
                    "Brightness multiplier for the explosion core before sensor palette replacement.",
                    new AcceptableValueRange<float>(0.25f, 3f)));

            _explosionSmokeDarken = Config.Bind(
                "Explosions",
                "Explosion Smoke Darken",
                0.72f,
                new ConfigDescription(
                    "How strongly explosion smoke darkens the feed. This is what makes LLTV smoke read black.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _explosionDust = Config.Bind(
                "Explosions",
                "Explosion Dust",
                0.55f,
                new ConfigDescription(
                    "Strength of the ground dust/ash ring.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _explosionNaturalGlow = Config.Bind(
                "Explosions",
                "Natural Fire Glow",
                0.35f,
                new ConfigDescription(
                    "Warm local glow added around explosions in CCTV and Light Amp. This never becomes a global flash.",
                    new AcceptableValueRange<float>(0f, 1.5f)));

            _explosionThermalGlow = Config.Bind(
                "Explosions",
                "Thermal Fire Glow",
                0.45f,
                new ConfigDescription(
                    "Additional localized heat glow around explosions in FLIR.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _explosionThermalCore = Config.Bind(
                "Explosions",
                "Thermal Core Whiteness",
                0.85f,
                new ConfigDescription(
                    "How strongly FLIR explosion cores blend to white.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _explosionThermalHotSmoke = Config.Bind(
                "Explosions",
                "Thermal Hot Smoke",
                0.65f,
                new ConfigDescription(
                    "How strongly hot smoke glows in FLIR explosion masks.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _explosionThermalEmbers = Config.Bind(
                "Explosions",
                "Thermal Embers",
                0.6f,
                new ConfigDescription(
                    "Sparse ember sparkle inside the fire core in FLIR.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _explosionGlowRadiusScale = Config.Bind(
                "Explosions",
                "Thermal Glow Radius Scale",
                1.15f,
                new ConfigDescription(
                    "Scale of the additive explosion glow radius in FLIR.",
                    new AcceptableValueRange<float>(0.5f, 3f)));

            _explosionNaturalEmbers = Config.Bind(
                "Explosions",
                "Natural Embers",
                0.35f,
                new ConfigDescription(
                    "Sparse ember sparkle inside the fire core in CCTV and Light Amp.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _explosionShockwave = Config.Bind(
                "Explosions",
                "Explosion Shockwave",
                0.6f,
                new ConfigDescription(
                    "Strength of the expanding shockwave ring. Used only when Synthetic Shockwave is enabled.",
                    new AcceptableValueRange<float>(0f, 1.5f)));

            _explosionSyntheticShockwave = Config.Bind(
                "Explosions",
                "Synthetic Shockwave",
                false,
                "Draw a Cauliflower shockwave ring. Off by default; the game's own shockwave visual remains in the raw feed.");

            _explosionMaskScale = Config.Bind(
                "Explosions",
                "Explosion Mask Scale",
                0.5f,
                new ConfigDescription(
                    "Resolution scale of the explosion mask render target.",
                    new AcceptableValueRange<float>(0.25f, 1f)));

            _explosionNukeGlowEnabled = Config.Bind(
                "Explosions",
                "Nuke Glow",
                true,
                "Draw a localized purple/blue glow for strategic nuclear clouds.");

            _explosionNukeGlowOpacity = Config.Bind(
                "Explosions",
                "Nuke Glow Opacity",
                0.18f,
                new ConfigDescription(
                    "Opacity of the localized nuclear glow.",
                    new AcceptableValueRange<float>(0f, 0.6f)));

            _explosionNukeGlowColor = Config.Bind(
                "Explosions",
                "Nuke Glow Color",
                new Color(0.62f, 0.35f, 1f, 1f),
                "Color of the localized nuclear glow.");

            _explosionMaxActive = Config.Bind(
                "Explosions",
                "Explosion Max Active",
                8,
                new ConfigDescription(
                    "Maximum simultaneous tracked explosions.",
                    new AcceptableValueRange<int>(1, 16)));

            _explosionLiveParticles = Config.Bind(
                "Explosions",
                "Explosion Live Particles",
                true,
                "Reserve live game particle renderers for explosions. The procedural layers remain active.");

            _explosionLiveHeavy = Config.Bind(
                "Explosions",
                "Heavy Live Particles",
                false,
                "Allow heavy explosion particle renderers to be drawn into the explosion mask.");

            _explosionStrategicLive = Config.Bind(
                "Explosions",
                "Strategic Live Particles",
                false,
                "Allow the huge strategic/nuke particle renderers to be drawn into the explosion mask.");

            _explosionUnknownScan = Config.Bind(
                "Explosions",
                "Unknown Explosion Scan",
                false,
                "Register particle-only explosion effects that do not provide Shockwave or ExplosionAudio components.");

            _explosionUnknownYield = Config.Bind(
                "Explosions",
                "Unknown Explosion Yield Kg",
                100f,
                new ConfigDescription(
                    "Yield assigned to an explosion effect with no readable kg/kt yield in its name.",
                    new AcceptableValueRange<float>(0.5f, 1000000f)));

            _explosionDebug = Config.Bind(
                "Explosions",
                "Explosion Debug",
                false,
                "Log the Cauliflower explosion state when a detonation is registered.");

            _explosionStrictMerge = Config.Bind(
                "Explosions",
                "Strict Explosion Merge",
                true,
                "Merge explosions only when they are close in space and time. Disable only for A/B diagnosis of the old unconditional same-root merge.");

            _explosionMotionProbe = Config.Bind(
                "Explosions",
                "Explosion Motion Probe",
                true,
                "Track per-axis world/camera movement of each explosion anchor for the report.");

            _explosionProbeInterval = Config.Bind(
                "Explosions",
                "Explosion Probe Interval",
                0.2f,
                new ConfigDescription(
                    "Seconds between explosion motion-probe samples.",
                    new AcceptableValueRange<float>(0.05f, 2f)));

            _explosionSmokeDriftLimit = Config.Bind(
                "Explosions",
                "Smoke Drift Limit",
                0.35f,
                new ConfigDescription(
                    "Maximum wind drift of explosion smoke as a fraction of the smoke radius. Prevents a long cookoff cloud walking away from the blast.",
                    new AcceptableValueRange<float>(0f, 2f)));

            _explosionSmokeRiseLimit = Config.Bind(
                "Explosions",
                "Smoke Rise Limit",
                0.15f,
                new ConfigDescription(
                    "Maximum vertical rise of explosion smoke as a fraction of the smoke radius. Keeps the cloud attached to the blast point.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _explosionMaskExtentLimit = Config.Bind(
                "Explosions",
                "Mask Extent Limit",
                90f,
                new ConfigDescription(
                    "Hard cap, in metres, on how far any single explosion mask layer may extend from its anchor. Set to 0 to disable.",
                    new AcceptableValueRange<float>(0f, 500f)));

            _explosionDustRadiusScale = Config.Bind(
                "Explosions",
                "Dust Radius Scale",
                0.35f,
                new ConfigDescription(
                    "Scale applied to the explosion dust ring and puff radius.",
                    new AcceptableValueRange<float>(0.05f, 1f)));

            _explosionDebrisExtentScale = Config.Bind(
                "Explosions",
                "Debris Extent Scale",
                0.45f,
                new ConfigDescription(
                    "Scale applied to explosion debris spread and height.",
                    new AcceptableValueRange<float>(0.05f, 1f)));

            _explosionMaskDrawMaxAge = Config.Bind(
                "Explosions",
                "Mask Draw Max Age",
                45f,
                new ConfigDescription(
                    "Stop drawing non-strongest, non-strategic explosions older than this many seconds. Kept long enough to cover the full smoke lifetime.",
                    new AcceptableValueRange<float>(1f, 60f)));

            _explosionMaskFeedSync = Config.Bind(
                "Explosions",
                "Mask Follow Feed",
                true,
                "Rebuild the explosion mask only on frames where the FLIR feed is re-rendered. Keeps the mask aligned with the terrain; disable only to reproduce the older drifting behaviour.");

            _explosionAnchorMarker = Config.Bind(
                "Explosions",
                "Explosion Anchor Marker",
                false,
                "Draw a world-space marker at the active explosion anchor only while the F11 tester console is open and Explosion Debug is enabled. Used to separate anchor errors from projection errors.");

            _suppressTankSmoke = Config.Bind(
                "Explosions",
                "Suppress Tank Smoke",
                true,
                "Hide oversized storage-tank smoke from the FLIR camera while flying inside it, keeping a bounded smoke veil.");

            _showPerformanceStats = Config.Bind(
                "Advanced",
                "Show Performance Stats",
                false,
                "Log the configured feed, contour, and target update rates once per second.");


            _legacyCrosshairsMergedVersion = Config.Bind(
                "Advanced",
                "Legacy Crosshairs Merged Version",
                string.Empty,
                "Internal marker: legacy crosshair files were merged for this build.");

            _irGlowSilhouetteFillMigrated = Config.Bind(
                "Advanced",
                "Silhouette Fill Restored",
                false,
                "Internal marker: the thermal silhouette fill was restored once for this build.");

            MarkAdvanced(
                _logRendererReport,
                _startupDuration,
                _startupDelay,
                _startupPixelScale,
                _startupCurve,
                _startupOpacityFade,
                _startupMinOpacity,
                _startupFlickerIntensity,
                _startupFlickerRate,
                _startupReplayMode,
                _startupState,
                _flirGain,
                _flirContrast,
                _flirBrightness,
                _flirGamma,
                _flirNoise,
                _flirScanlines,
                _flirBlackLevel,
                _noiseReduction,
                _exposureCompensation,
                _autoExposure,
                _autoExposureSpeed,
                _contourMaskUpdateRate,
                _targetOutlineUpdateRate,
                _hmdFrameBrightness,
                _hmdGlowBrightness,
                _hmdBorderWidth,
                _hmdGlowWidth,
                _hmdShadowWidth,
                _hmdShadowOpacity,
                _cornerRadius,
                _feather,
                _feedPlaneDistance,
                _zoomSpeed,
                _zoomAcceleration,
                _zoomSmoothing,
                _zoomCurve,
                _standardResolutionScale,
                _podResolutionScale,
                _standardFilterMode,
                _standardDigitalZoomPixelation,
                _standardMaxZoomPixelScale,
                _standardPixelationStartZoom,
                _podDigitalZoomPixelation,
                _podMaxZoomPixelScale,
                _podPixelationStartZoom,
                _zoomHudEnabled,
                _zoomHudCorner,
                _zoomHudFormat,
                _zoomHudFontSize,
                _zoomHudColor,
                _zoomHudOffsetX,
                _zoomHudOffsetY,
                _zoomHudBackground,
                _targetMaxRange,
                _targetMaxCount,
                _targetBorderWidth,
                _targetGap,
                _targetArmLength,
                _targetRotation,
                _targetMarkerOpacity,
                _targetLastKnownOpacity,
                _targetSizeScale,
                _targetStyle,
                _targetContourScope,
                _targetContourCctvScope,
                _targetContourColor,
                _targetContourThickness,
                _targetContourOpacity,
                _targetContourSmoothing,
                _targetContourMaskFlipY,
                _targetContourKeepPrevious,
                _targetContourMaxTargets,
                _showPerformanceStats);

            MarkAllAdvancedExcept(
                _mode,
                _toggleKey,
                _settingsKey,
                _showNotification);
        }

        private void EnsureWindowGeometryMigration()
        {
            if (_windowGeometryMigrationChecked ||
                Screen.width <= 100 ||
                Screen.height <= 100)
            {
                return;
            }

            _windowGeometryMigrationChecked = true;

            bool badMigration =
                !_windowPixelRepairDone.Value &&
                _windowPixelsMigrated.Value &&
                _windowWidthPixels.Value == 320 &&
                _windowHeightPixels.Value == 240 &&
                Mathf.Abs(_windowOffsetXPixels.Value) < 0.5f &&
                Mathf.Abs(_windowOffsetYPixels.Value) < 0.5f;
            if (_windowPixelsMigrated.Value && !badMigration)
            {
                if (!_windowPixelRepairDone.Value)
                {
                    _windowPixelRepairDone.Value = true;
                    Config.Save();
                }

                return;
            }

            if (badMigration)
            {
                _windowPixelRepairDone.Value = true;
                Logger.LogInfo(
                    "Repairing HMD window migration that ran before the screen size was available.");
                _windowPixelsMigrated.Value = false;
            }

            MigrateWindowGeometry();
        }

        private void NormalizeStartupEffectConfig()
        {
            StartupEffect normalized = StartupEffectCatalog.Normalize(
                _startupEffect.Value);
            if (normalized != _startupEffect.Value)
            {
                _startupEffect.Value = normalized;
                Config.Save();
                Logger.LogInfo(
                    "Startup effect migrated to " + normalized + ".");
            }
        }

        private void MigrateHmdVisualDefaults()
        {
            if (_visualRevision == null ||
                _visualRevision.Value >= 2)
            {
                return;
            }

            int previousRevision = _visualRevision.Value;
            _visualRevision.Value = 2;
            try
            {
                if (previousRevision < 1)
                {
                    // Old default/auto-migrated FOVs produced a window larger
                    // than the game's Physical3D HMD panel. Only rewrite known
                    // generated values; custom FOVs are preserved and clamped
                    // by FitGameHmd / selectable via Manual mode.
                    bool oldFov =
                        NearValue(_hmdHorizontalFov.Value, 62.6f, 0.15f) &&
                        NearValue(_hmdVerticalFov.Value, 38.5f, 0.15f) ||
                        NearValue(_hmdHorizontalFov.Value, 45.57f, 0.15f) &&
                        NearValue(_hmdVerticalFov.Value, 27.17f, 0.15f) ||
                        NearValue(_hmdHorizontalFov.Value, 48.30111f, 0.05f) &&
                        NearValue(_hmdVerticalFov.Value, 28.9279f, 0.05f);
                    if (oldFov)
                    {
                        _applyingHmdFov = true;
                        _hmdHorizontalFov.Value = 37.5f;
                        _hmdVerticalFov.Value = 22.1f;
                        _applyingHmdFov = false;
                    }

                    if (NearValue(_hmdBorderWidth.Value, 0.004f, 0.0003f))
                    {
                        _hmdBorderWidth.Value = 0.0024f;
                    }

                    if (NearValue(_hmdGlowWidth.Value, 0.02f, 0.002f))
                    {
                        _hmdGlowWidth.Value = 0.008f;
                    }

                    if (NearValue(_hmdShadowWidth.Value, 0.03f, 0.003f))
                    {
                        _hmdShadowWidth.Value = 0f;
                    }

                    if (NearValue(_hmdShadowOpacity.Value, 0.55f, 0.05f))
                    {
                        _hmdShadowOpacity.Value = 0f;
                    }

                    if (NearValue(_cornerRadius.Value, 0.05f, 0.003f))
                    {
                        _cornerRadius.Value = 0.045f;
                    }

                    if (NearValue(_feather.Value, 0.008f, 0.001f))
                    {
                        _feather.Value = 0.002f;
                    }

                    if (NearValue(_hmdGlowBrightness.Value, 0.6f, 0.05f))
                    {
                        _hmdGlowBrightness.Value = 0.5f;
                    }
                }

                if (previousRevision < 2)
                {
                    // Revision 1 shipped with Frame Follows HMD Opacity
                    // defaulting to false, leaving the frame opaque while
                    // the feed dimmed. Restore whole-HMD fading by default.
                    _hmdFrameFollowsOpacity.Value = true;
                }
            }
            catch (Exception exception)
            {
                Logger.LogWarning(
                    "HMD visual default migration failed: " + exception.Message);
            }

            Config.Save();
            Logger.LogInfo("HMD visual defaults migrated to revision 2.");
        }

        private static bool NearValue(float a, float b, float tolerance)
        {
            return Mathf.Abs(a - b) <= tolerance;
        }

        private void MigrateHmdFov()
        {
            if (_hmdFovMigrated.Value)
            {
                return;
            }

            if (Screen.width <= 100 || Screen.height <= 100)
            {
                return;
            }

            float screenHeight = Mathf.Max(1f, Screen.height);
            float defaultFov = Mathf.Clamp(PlayerSettings.defaultFoV, 1f, 179f);
            float halfTan = Mathf.Tan(defaultFov * 0.5f * Mathf.Deg2Rad);
            float heightRatio = Mathf.Max(
                0f,
                _windowHeightPixels.Value / screenHeight);
            float widthRatio = Mathf.Max(
                0f,
                _windowWidthPixels.Value / screenHeight);
            float vertical = 2f * Mathf.Atan(
                halfTan * heightRatio) * Mathf.Rad2Deg;
            float horizontal = 2f * Mathf.Atan(
                halfTan * widthRatio) * Mathf.Rad2Deg;

            _applyingHmdFov = true;
            _hmdVerticalFov.Value = Mathf.Clamp(vertical, 5f, 170f);
            _hmdHorizontalFov.Value = Mathf.Clamp(horizontal, 5f, 170f);
            _applyingHmdFov = false;
            _hmdFovMigrated.Value = true;
            _hmdFovMigrationRevision.Value = 2;
            Config.Save();
            Logger.LogInfo(
                "Migrated HMD projection to angular FOV: H " +
                _hmdHorizontalFov.Value.ToString("0.0") +
                " V " + _hmdVerticalFov.Value.ToString("0.0") +
                " from " + _windowWidthPixels.Value + "x" +
                _windowHeightPixels.Value + " pixels at screen " +
                Screen.width + "x" + Screen.height +
                " and default FOV " + defaultFov.ToString("0.0"));
        }

        private void EnsureHmdFovMigration()
        {
            if (_hmdFovMigrated.Value ||
                Screen.width <= 100 ||
                Screen.height <= 100)
            {
                return;
            }

            MigrateHmdFov();
        }

        private void ApplyFactoryFlirToneDefaults()
        {
            _flirIntensity.Value = 1.15f;
            _flirGain.Value = 0.6378453f;
            _flirContrast.Value = 1.382f;
            _flirBrightness.Value = 0f;
            _flirGamma.Value = 0.404f;
            _flirHighlightHeadroom.Value = 1.25f;
            _flirWhiteClipKnee.Value = 0.85f;
            // Revision 4: black level is linear-space lift; 0.1 became a
            // fixed ~35% sRGB grey floor and compressed the whole image.
            _flirBlackLevel.Value = 0f;
            _flirNoise.Value = 0.08f;
            _flirScanlines.Value = 0.067f;
            _noiseReduction.Value = 0.35f;
            _exposureCompensation.Value = 0f;
            _manualExposureEv.Value = 0f;
            _autoExposure.Value = true;
            _autoExposureBrightnessTarget.Value = 0.5f;
            _autoExposureSpeed.Value = 1.3f;
            _autoExposureDeadband.Value = 0.07f;
            _autoExposureUpdateRate.Value = 0.4f;
            _autoExposureGain.Value = 1f;
            _autoExposureMetering.Value = AutoExposureMetering.Feed;
            _autoExposureMeteringRegion.Value =
                AutoExposureMeteringRegion.FullFrame;
            _autoExposureBlackSkyTrim.Value = 0.3f;
            _autoExposureBlackSkyMode.Value =
                AutoExposureBlackSkyMode.Trim;
        }

        private void MigrateFlirToneDefaults()
        {
            if (_flirVisualDefaultsRevision == null ||
                _flirVisualDefaultsRevision.Value >= 5)
            {
                return;
            }

            int previousRevision = _flirVisualDefaultsRevision.Value;
            if (previousRevision < 1)
            {
                if (NearValue(_rawFireHeatStrength.Value, 0.85f, 0.01f))
                {
                    _rawFireHeatStrength.Value = 1.0f;
                }

                if (NearValue(_explosionThermalGlow.Value, 0.12f, 0.005f))
                {
                    _explosionThermalGlow.Value = 0.45f;
                }
            }

            if (previousRevision < 3)
            {
                // Revision 3 replaces the asymmetric BHOT post-curve and the
                // post-tone palette exposure trim with one symmetric shared
                // WHOT/BHOT thermal tone and linear-HDR auto exposure. Reset
                // FLIR tone/exposure to the new calibrated factory baseline.
                ApplyFactoryFlirToneDefaults();
            }
            else if (previousRevision < 4)
            {
                // Revision 3 shipped FLIR Black Level=0.1, which in linear
                // palette space lifts zero signal to ~0.353 sRGB and squeezes
                // both polarities into a low-contrast grey band. Repair only
                // the known factory value; preserve other user tone tuning.
                if (NearValue(_flirBlackLevel.Value, 0.1f, 0.005f))
                {
                    _flirBlackLevel.Value = 0f;
                }
            }

            if (previousRevision < 5)
            {
                // Revision 5 retunes the auto-exposure loop: a narrower
                // deadband, slower base response, per-tick EV step cap and a
                // resume ramp after feed waits. Migrate only untouched
                // factory values so user tuning survives.
                if (NearValue(_autoExposureSpeed.Value, 1.8f, 0.01f))
                {
                    _autoExposureSpeed.Value = 1.3f;
                }

                if (NearValue(_autoExposureDeadband.Value, 0.15f, 0.005f))
                {
                    _autoExposureDeadband.Value = 0.07f;
                }
            }

            _flirVisualDefaultsRevision.Value = 5;
            Config.Save();
            Logger.LogInfo(
                "FLIR symmetric WHOT/BHOT tone and auto-exposure defaults migrated to revision 5 (black floor fixed, AE tuned).");
        }

        private void MigrateCctvColorPipelineDefaults()
        {
            if (_cctvColorPipelineRevision == null ||
                _cctvColorPipelineRevision.Value >= 1)
            {
                return;
            }

            if (NearValue(_cctvContrast.Value, 1.05f, 0.005f))
            {
                _cctvContrast.Value = 1f;
            }

            _cctvColorPipelineRevision.Value = 1;
            Config.Save();
        }

        private void MigrateColorDefaults()
        {
            if (_colorDefaultsRevision == null ||
                _colorDefaultsRevision.Value >= 1)
            {
                return;
            }

            if (_colorPreset.Value == ColorPreset.Custom)
            {
                Color oldGreen = new Color(0.08f, 1f, 0.22f, 1f);
                Color pureGreen = new Color(0f, 1f, 0f, 1f);
                if (NearColor(_flirColor.Value, oldGreen))
                {
                    _flirColor.Value = pureGreen;
                }
                if (NearColor(_hmdFrameColor.Value, oldGreen))
                {
                    _hmdFrameColor.Value = pureGreen;
                }
                if (NearColor(_targetContourColor.Value, oldGreen))
                {
                    _targetContourColor.Value = pureGreen;
                }
                if (NearColor(_zoomHudColor.Value, oldGreen))
                {
                    _zoomHudColor.Value = pureGreen;
                }
                if (NearColor(_targetColor.Value, oldGreen))
                {
                    _targetColor.Value =
                        new Color(1f, 0.078431f, 0.039216f, 1f);
                }
            }

            _colorDefaultsRevision.Value = 1;
            Config.Save();
        }

        private static bool NearColor(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) <= 0.01f &&
                   Mathf.Abs(a.g - b.g) <= 0.01f &&
                   Mathf.Abs(a.b - b.b) <= 0.01f &&
                   Mathf.Abs(a.a - b.a) <= 0.01f;
        }

        private void MigrateTargetMarkerDefaults()
        {
            if (_targetMarkerDefaultsRevision == null ||
                _targetMarkerDefaultsRevision.Value >= 3)
            {
                return;
            }

            // Revision 3 recovers the default style after the shared config
            // was written by the stable branch, but never overrides a style
            // the user explicitly applied in the F8 marker editor.
            if (!_markerStyleUserApplied.Value &&
                _targetStyle.Value == TargetOutlineStyle.CustomTexture)
            {
                _targetStyle.Value = TargetOutlineStyle.CornerBrackets;
            }

            _targetMarkerDefaultsRevision.Value = 3;
            Config.Save();
        }

        private void MigrateThermalMaskFlip()
        {
            if (_thermalMaskFlipMigrated == null ||
                _thermalMaskFlipMigrated.Value)
            {
                return;
            }

            _thermalMaskFlipY.Value = _targetContourMaskFlipY.Value;
            _thermalMaskFlipMigrated.Value = true;
            Config.Save();
        }

        private void MigrateExposureDefaults()
        {
            if (_exposureDefaultsMigrated.Value)
            {
                return;
            }

            if (Mathf.Abs(_exposureCompensation.Value - 3f) < 0.001f)
            {
                _exposureCompensation.Value = 0f;
                Logger.LogInfo("Reset legacy +3 EV exposure compensation default to 0.");
            }

            _exposureDefaultsMigrated.Value = true;
            Config.Save();
        }

        private void MigrateWindowGeometry()
        {
            if (_windowPixelsMigrated.Value)
            {
                return;
            }

            float screenWidth = Mathf.Max(1f, Screen.width);
            float screenHeight = Mathf.Max(1f, Screen.height);
            _windowWidthPixels.Value = Mathf.Clamp(
                Mathf.RoundToInt(screenWidth * Mathf.Clamp01(_windowWidth.Value)),
                320,
                Mathf.Max(320, Mathf.RoundToInt(screenWidth)));
            _windowHeightPixels.Value = Mathf.Clamp(
                Mathf.RoundToInt(screenHeight * Mathf.Clamp01(_windowHeight.Value)),
                240,
                Mathf.Max(240, Mathf.RoundToInt(screenHeight)));
            _windowOffsetXPixels.Value = _windowOffsetX.Value * screenWidth;
            _windowOffsetYPixels.Value = _windowOffsetY.Value * screenHeight;
            _windowPixelsMigrated.Value = true;
            Config.Save();
            Logger.LogInfo(
                "Migrated HMD window to pixels: " +
                _windowWidthPixels.Value + "x" + _windowHeightPixels.Value +
                " offset " + _windowOffsetXPixels.Value.ToString("0") +
                "," + _windowOffsetYPixels.Value.ToString("0"));
        }

        private void MigrateStandardClarity()
        {
            if (_standardClarityMigrated.Value)
            {
                return;
            }

            bool oldStandardDefaults =
                Mathf.Abs(_standardResolutionScale.Value - 0.3f) < 0.001f &&
                _standardFilterMode.Value == FlirFilterMode.Point &&
                Mathf.Abs(_standardMaxZoomPixelScale.Value - 0.05f) < 0.001f &&
                Mathf.Abs(_standardPixelationStartZoom.Value - 1.5f) < 0.001f;
            if (oldStandardDefaults)
            {
                ApplyStandardClarityPreset(StandardClarityPreset.High, false);
                Logger.LogInfo("Migrated standard-aircraft clarity to High.");
            }

            _standardClarityMigrated.Value = true;
            Config.Save();
        }

        private void MigrateAdaptiveFpsDefault()
        {
            if (_adaptiveFpsDefaultMigrated.Value)
            {
                return;
            }

            if (Mathf.Abs(_adaptiveTargetFps.Value - 90f) < 0.01f)
            {
                _adaptiveTargetFps.Value = 50f;
                Logger.LogInfo(
                    "Migrated adaptive resolution default from 90 FPS to 50 FPS.");
            }

            _adaptiveFpsDefaultMigrated.Value = true;
            Config.Save();
        }

        private void MigrateZoomPodPixelationDefault()
        {
            if (_zoomPodPixelationDefaultMigrated.Value)
            {
                return;
            }

            if (Mathf.Abs(_podMaxZoomPixelScale.Value - 0.30f) < 0.001f ||
                Mathf.Abs(_podMaxZoomPixelScale.Value - 0.08f) < 0.001f)
            {
                _podMaxZoomPixelScale.Value = 0.055f;
                Logger.LogInfo(
                    "Migrated optical pod max-zoom pixel scale to 0.055 " +
                    "for harsher max-zoom pixelation.");
            }

            _zoomPodPixelationDefaultMigrated.Value = true;
            Config.Save();
        }

        private void MigrateZoomPixelationOverhaul()
        {
            if (_zoomPixelationOverhaulMigrated.Value)
            {
                return;
            }

            bool changed = false;
            float standardPixel = _standardMaxZoomPixelScale.Value;
            if (_standardClarityPreset.Value == StandardClarityPreset.Low &&
                Mathf.Abs(standardPixel - 0.15f) < 0.001f)
            {
                _standardMaxZoomPixelScale.Value = 0.12f;
                changed = true;
            }
            else if (_standardClarityPreset.Value == StandardClarityPreset.Medium &&
                     Mathf.Abs(standardPixel - 0.12f) < 0.001f)
            {
                _standardMaxZoomPixelScale.Value = 0.085f;
                changed = true;
            }
            else if (Mathf.Abs(standardPixel - 0.10f) < 0.001f)
            {
                _standardMaxZoomPixelScale.Value = 0.07f;
                changed = true;
            }

            if (Mathf.Abs(_podMaxZoomPixelScale.Value - 0.08f) < 0.001f)
            {
                _podMaxZoomPixelScale.Value = 0.055f;
                changed = true;
            }

            if (Mathf.Abs(_digitalZoomBlur.Value - 0.55f) < 0.001f)
            {
                _digitalZoomBlur.Value = 0.10f;
                changed = true;
            }

            _zoomPixelationOverhaulMigrated.Value = true;
            if (changed)
            {
                Logger.LogInfo(
                    "Migrated zoom pixelation defaults: max-zoom blocks are " +
                    "harsher and post-snap blur is reduced.");
            }

            Config.Save();
        }

#if STA_VULKAN
        private void ApplyVulkanPerformanceProfileIfNeeded()
        {
            if (_vulkanPerformanceRevision == null ||
                _vulkanPerformanceRevision.Value >= 1)
            {
                return;
            }

            ApplyVulkanPerformanceProfile();
        }
#endif

        private void ApplyVulkanPerformanceProfile()
        {
#if STA_VULKAN
            _vulkanPerformanceRevision.Value = 1;

            // Performance-first Vulkan defaults. The feed is the dominant
            // cost, so reduce its render rate and resolution before trimming
            // the cheaper marker and contour systems.
            _standardClarityPreset.Value = StandardClarityPreset.Low;
            ApplyStandardClarityPreset(StandardClarityPreset.Low, false);
            _windowWidthPixels.Value = 1280;
            _windowHeightPixels.Value = 736;
            _podResolutionScale.Value = 0.65f;
            _adaptiveResolution.Value = true;
            _adaptiveTargetFps.Value = 60f;
            _adaptiveMinScale.Value = 0.35f;
            _adaptiveAdjustInterval.Value = 1.5f;
            _adaptiveStep.Value = 0.05f;
            _feedUpdateRate.Value = 30f;
            _flirNoise.Value = 0f;
            _flirScanlines.Value = 0f;
            _noiseReduction.Value = 0f;
            _digitalZoomBlur.Value = 0f;
            _targetOutlineUpdateRate.Value = 8f;
            _contourMaskUpdateRate.Value = 3f;
            _targetMaxCount.Value = 12;
            _targetContourMaxTargets.Value = 8;
            _targetContourResolutionScale.Value = 0.5f;
            _targetStyle.Value = TargetOutlineStyle.CornerBrackets;
            _irGlowMaxSources.Value = 6;
            _irGlowUpdateRate.Value = 4f;
            _irGlowSilhouetteFill.Value = false;
            _autoExposureUpdateRate.Value = 0.75f;
            _startupEffect.Value = StartupEffect.Instant;
            Config.Save();
            Logger.LogInfo(
                "Applied Vulkan 4.3.4.beta1 heavy performance profile: " +
                "Low clarity, 1280x736 feed, 0.4/0.65 resolution scales, " +
                "adaptive 60 FPS to 0.35, 30 Hz feed updates, " +
                "noise/scanlines/blur off, 8 Hz outlines, 3 Hz contours, " +
                "12/8 target caps, silhouette fill off, instant startup.");
            RecordTesterLog("Applied Vulkan heavy performance profile.");
#endif
        }

        private void ReapplyVulkanPerformanceProfile()
        {
#if STA_VULKAN
            ApplyVulkanPerformanceProfile();
#endif
        }

        private void ApplyStandardClarityPreset(
            StandardClarityPreset preset,
            bool save)
        {
            switch (preset)
            {
                case StandardClarityPreset.Low:
                    _standardResolutionScale.Value = 0.4f;
                    _standardFilterMode.Value = FlirFilterMode.Bilinear;
                    _standardDigitalZoomPixelation.Value = true;
                    _standardPixelationStartZoom.Value = 2.5f;
                    _standardMaxZoomPixelScale.Value = 0.12f;
                    break;
                case StandardClarityPreset.Medium:
                    _standardResolutionScale.Value = 0.55f;
                    _standardFilterMode.Value = FlirFilterMode.Bilinear;
                    _standardDigitalZoomPixelation.Value = true;
                    _standardPixelationStartZoom.Value = 3f;
                    _standardMaxZoomPixelScale.Value = 0.085f;
                    break;
                case StandardClarityPreset.Ultra:
                    _standardResolutionScale.Value = 1f;
                    _standardFilterMode.Value = FlirFilterMode.Bilinear;
                    _standardDigitalZoomPixelation.Value = false;
                    _standardPixelationStartZoom.Value = 3f;
                    _standardMaxZoomPixelScale.Value = 0.07f;
                    break;
                default:
                    _standardResolutionScale.Value = 0.7f;
                    _standardFilterMode.Value = FlirFilterMode.Bilinear;
                    _standardDigitalZoomPixelation.Value = true;
                    _standardPixelationStartZoom.Value = 3f;
                    _standardMaxZoomPixelScale.Value = 0.07f;
                    break;
            }

            if (save)
            {
                Config.Save();
            }
        }

        private void ResetFlirTone()
        {
            ApplyFactoryFlirToneDefaults();
            ResetAutoExposureRuntime();
            _nextExposureUpdate = 0f;
            _visionStatus = "FLIR";
            _autoExposureStatus = "FLIR";
            _autoExposureDebugInfo = string.Empty;
            Config.Save();
            RecordTesterLog(
                "FLIR tone and auto-exposure reset to factory defaults.");
            ShowNotification("FLIR TONE RESET");
        }

        private void ResetAutoExposureRuntime()
        {
            _autoExposureRuntimeEv = 0f;
            _autoExposureRuntimeGain = 1f;
            _autoExposureDesiredEv = 0f;
            _autoExposureErrorEv = 0f;
            _autoExposureResume = 0f;
            _autoExposureFeedWaiting = false;
            _autoExposureMeterSamplesValid = false;
            _autoExposureMeterStart = 0;
            _autoExposureMeterEnd = 0;
            _autoExposureMeasuredSignal = 0f;
            _autoExposureMeasuredPrePolarity = 0f;
            _autoExposureTrimmedLuma = 0f;
            _autoExposureIncludedSamples = 0;
            _autoExposureBlackCutoff = 0f;
            _autoExposureMeterAge = 0f;
            _exposure = 1f;
            _manualExposureGain = 1f;
            _shaderExposure = 1f;
            _flirMetering?.Reset();
        }

        private void ResetNukeDefaults()
        {
            _nukeEffectsEnabled.Value = true;
            _nukeYieldThreshold.Value = 1.5f;
            _nukeDistortionStrength.Value = 0.012f;
            _nukeDistortionDuration.Value = 10f;
            _nukeDistortionFrequency.Value = 15f;
            _nukeDistortionPixelSize.Value = 8f;
            _nukeDeadPixels.Value = true;
            _nukeDeadPixelCount.Value = 40f;
            _nukeDeadPixelStyle.Value = DeadPixelStyle.Block;
            _nukeDeadPixelSize.Value = 2f;
            _nukeDeadPixelColor.Value = Color.black;
            _irGlowFireballScanlineBoost.Value = 0.7f;
            _irGlowFireballScanlineFrequency.Value = 1.7f;
            Config.Save();
            RecordTesterLog("Nuke sensor defaults reset.");
            ShowNotification("NUKE DEFAULTS RESET");
        }

        private static void MarkAdvanced(params ConfigEntryBase[] entries)
        {
            if (entries == null)
            {
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i];
                if (entry == null)
                {
                    continue;
                }

                ConfigDescription description = entry.Description;
                if (description == null)
                {
                    continue;
                }

                object[] tags = description.Tags;
                ConfigurationManagerAttributes existing = null;
                if (tags != null)
                {
                    for (int tagIndex = 0; tagIndex < tags.Length; tagIndex++)
                    {
                        ConfigurationManagerAttributes candidate =
                            tags[tagIndex] as ConfigurationManagerAttributes;
                        if (candidate != null)
                        {
                            existing = candidate;
                            break;
                        }
                    }
                }

                if (existing != null)
                {
                    existing.IsAdvanced = true;
                    continue;
                }

                if (ConfigDescriptionField == null)
                {
                    continue;
                }

                object[] newTags = tags == null || tags.Length == 0
                    ? new object[]
                    {
                        new ConfigurationManagerAttributes { IsAdvanced = true }
                    }
                    : new object[tags.Length + 1];
                if (tags != null && tags.Length > 0)
                {
                    Array.Copy(tags, newTags, tags.Length);
                    newTags[tags.Length] = new ConfigurationManagerAttributes
                    {
                        IsAdvanced = true
                    };
                }

                ConfigDescriptionField.SetValue(
                    entry,
                    new ConfigDescription(
                        description.Description,
                        description.AcceptableValues,
                        newTags));
            }
        }

        private void MarkAllAdvancedExcept(params ConfigEntryBase[] keepVisible)
        {
            ConfigEntryBase[] entries = ConfigEntryUtil.GetAllEntries(Config);
            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i];
                bool keep = false;
                if (keepVisible != null)
                {
                    for (int j = 0; j < keepVisible.Length; j++)
                    {
                        if (ReferenceEquals(entry, keepVisible[j]))
                        {
                            keep = true;
                            break;
                        }
                    }
                }

                if (!keep)
                {
                    MarkAdvanced(entry);
                }
            }
        }

        private void MigrateIrGlowDefaults()
        {
            if (_irGlowDefaultsMigrated == null ||
                _irGlowDefaultsMigrated.Value)
            {
                return;
            }

            if (Mathf.Abs(_irGlowSilhouetteOpacity.Value - 0.45f) < 0.001f)
            {
                _irGlowSilhouetteOpacity.Value = 0.65f;
            }

            if (Mathf.Abs(_irGlowSilhouetteGlow.Value - 0.25f) < 0.001f)
            {
                _irGlowSilhouetteGlow.Value = 0.35f;
            }

            _irGlowDefaultsMigrated.Value = true;
            Config.Save();
        }

        private void MigrateIrOverlayDefaults()
        {
            if (_irOverlayDefaultsMigrated == null ||
                _irOverlayDefaultsMigrated.Value)
            {
                return;
            }

            if (Mathf.Abs(_irGlowSilhouetteOpacity.Value - 0.65f) < 0.001f)
            {
                _irGlowSilhouetteOpacity.Value = 0.85f;
            }

            if (Mathf.Abs(_irGlowMaxRange.Value - 8000f) < 0.001f)
            {
                _irGlowMaxRange.Value = 15000f;
            }


            if (Mathf.Abs(_irGlowThermalEffectOpacity.Value - 1f) < 0.001f)
            {
                _irGlowThermalEffectOpacity.Value = 0.80f;
            }

            _irOverlayDefaultsMigrated.Value = true;
            Config.Save();
        }

        private void MigrateExplosionUnknownScan()
        {
            _explosionUnknownScanMigrated = Config.Bind(
                "Advanced",
                "Explosion Unknown Scan Migrated",
                false,
                "Internal migration flag for the conservative explosion root scan.");
            if (_explosionUnknownScanMigrated.Value)
            {
                return;
            }

            if (_explosionUnknownScan != null &&
                _explosionUnknownScan.Value)
            {
                _explosionUnknownScan.Value = false;
            }

            _explosionUnknownScanMigrated.Value = true;
        }

        private void MigrateLightAmpFullColor()
        {
            if (_lightAmpFullColorMigrated == null ||
                _lightAmpFullColorMigrated.Value)
            {
                return;
            }

            Color current = _lightAmpColor.Value;
            Color oldGreen = new Color(0.08f, 1f, 0.22f, 1f);
            if (Mathf.Abs(current.r - oldGreen.r) < 0.02f &&
                Mathf.Abs(current.g - oldGreen.g) < 0.02f &&
                Mathf.Abs(current.b - oldGreen.b) < 0.02f)
            {
                _lightAmpColor.Value = Color.white;
            }

            _lightAmpFullColorMigrated.Value = true;
            Config.Save();
        }
        private void MigrateNukeDefaults()
        {
            if (_nukeDefaultsRevision == null)
            {
                return;
            }

            bool changed = false;
            if (_nukeDefaultsRevision.Value < 1)
            {
                _nukeYieldThreshold.Value = 1.5f;
                _nukeDistortionDuration.Value = 10f;
                _nukeDistortionFrequency.Value = 15f;
                _nukeDeadPixelCount.Value = 40f;
                _nukeDefaultsRevision.Value = 1;
                changed = true;
            }

            if (_nukeDefaultsRevision.Value < 2)
            {
                if (_irGlowFireballScanlineBoost != null &&
                    _irGlowFireballScanlineBoost.Value <= 0.36f)
                {
                    _irGlowFireballScanlineBoost.Value = 0.7f;
                }

                _nukeDefaultsRevision.Value = 2;
                changed = true;
            }

            if (changed)
            {
                Config.Save();
                Logger.LogInfo(
                    "Nuke/sensor defaults updated: 1.5 kt, 10 s, 15 Hz, 40 pixels, stronger explosion scanlines.");
            }
        }

        private void EnsureFlirPresets()
        {
            bool changed = false;
            string dayStored = _presetDaySnapshot.Value;
            string dayJson = DecodePreset(dayStored);
            if (!IsPresetJson(dayJson) || IsLegacyPreset(dayJson))
            {
                _presetDaySnapshot.Value = FactoryDayPresetBase64;
                dayJson = DecodePreset(FactoryDayPresetBase64);
                changed = true;
            }
            else if (RepairLegacyFactoryTonePreset(ref dayJson))
            {
                _presetDaySnapshot.Value = EncodePreset(dayJson);
                changed = true;
            }
            else if (!IsBase64Preset(dayStored))
            {
                _presetDaySnapshot.Value = EncodePreset(dayJson);
                changed = true;
            }

            string nightStored = _presetNightSnapshot.Value;
            string nightJson = DecodePreset(nightStored);
            if (!IsPresetJson(nightJson) || IsLegacyPreset(nightJson))
            {
                _presetNightSnapshot.Value = FactoryNightPresetBase64;
                changed = true;
            }
            else if (RepairLegacyFactoryTonePreset(ref nightJson))
            {
                _presetNightSnapshot.Value = EncodePreset(nightJson);
                changed = true;
            }
            else if (!IsBase64Preset(nightStored))
            {
                _presetNightSnapshot.Value = EncodePreset(nightJson);
                changed = true;
            }

            if (changed)
            {
                Config.Save();
                Logger.LogInfo("Day/Night FLIR presets saved.");
            }
        }

        private static bool RepairLegacyFactoryTonePreset(ref string json)
        {
            if (string.IsNullOrEmpty(json) ||
                json.IndexOf("\"ToneSchema\":3", StringComparison.Ordinal) < 0 ||
                json.IndexOf("\"FlirGain\":0.6378453", StringComparison.Ordinal) < 0)
            {
                return false;
            }

            bool changed = false;
            if (json.IndexOf("\"FlirBlackLevel\":0.1", StringComparison.Ordinal) >= 0)
            {
                json = json.Replace(
                    "\"FlirBlackLevel\":0.1",
                    "\"FlirBlackLevel\":0.0");
                changed = true;
            }

            if (json.IndexOf("\"HmdOpacity\":0.8", StringComparison.Ordinal) >= 0)
            {
                json = json.Replace(
                    "\"HmdOpacity\":0.8",
                    "\"HmdOpacity\":1.0");
                changed = true;
            }

            return changed;
        }

        private static bool IsBase64Preset(string stored)
        {
            if (string.IsNullOrEmpty(stored))
            {
                return false;
            }

            try
            {
                string decoded = Encoding.UTF8.GetString(
                    Convert.FromBase64String(stored));
                return IsPresetJson(decoded);
            }
            catch
            {
                return false;
            }
        }

        private static string EncodePreset(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return string.Empty;
            }

            return Convert.ToBase64String(
                Encoding.UTF8.GetBytes(json));
        }

        private static string DecodePreset(string stored)
        {
            if (string.IsNullOrEmpty(stored))
            {
                return string.Empty;
            }

            try
            {
                string decoded = Encoding.UTF8.GetString(
                    Convert.FromBase64String(stored));
                if (IsPresetJson(decoded))
                {
                    return decoded;
                }
            }
            catch
            {
            }

            return stored
                .Replace("\\\"", "\"")
                .Replace("\\\\", "\\");
        }

        private static bool IsPresetJson(string json)
        {
            return !string.IsNullOrEmpty(json) &&
                   json.TrimStart().StartsWith("{", StringComparison.Ordinal);
        }

        private static bool IsLegacyPreset(string json)
        {
            try
            {
                FlirLookSnapshot snapshot =
                    JsonUtility.FromJson<FlirLookSnapshot>(json);
                return snapshot == null || snapshot.ToneSchema < 3;
            }
            catch
            {
                return true;
            }
        }

        private FlirLookSnapshot CaptureFlirLook()
        {
            Color color = _flirColor.Value;
            return new FlirLookSnapshot
            {
                ToneSchema = 3,
                AutoExposure = _autoExposure.Value,
                AutoExposureBrightnessTarget =
                    _autoExposureBrightnessTarget.Value,
                AutoExposureSpeed = _autoExposureSpeed.Value,
                AutoExposureMetering = (int)_autoExposureMetering.Value,
                AutoExposureMeteringRegion =
                    (int)_autoExposureMeteringRegion.Value,
                AutoExposureBlackSkyMode =
                    (int)_autoExposureBlackSkyMode.Value,
                AutoExposureBlackSkyTrim = _autoExposureBlackSkyTrim.Value,
                AutoExposureDeadband = _autoExposureDeadband.Value,
                AutoExposureUpdateRate = _autoExposureUpdateRate.Value,
                ExposureCompensation = _exposureCompensation.Value,
                ManualExposureEv = _manualExposureEv.Value,
                AutoExposureGain = _autoExposureGain.Value,
                FlirIntensity = _flirIntensity.Value,
                FlirGain = _flirGain.Value,
                FlirContrast = _flirContrast.Value,
                FlirBrightness = _flirBrightness.Value,
                FlirGamma = _flirGamma.Value,
                FlirHighlightHeadroom = _flirHighlightHeadroom.Value,
                FlirWhiteClipKnee = _flirWhiteClipKnee.Value,
                FlirBlackLevel = _flirBlackLevel.Value,
                FlirNoise = _flirNoise.Value,
                FlirScanlines = _flirScanlines.Value,
                NoiseReduction = _noiseReduction.Value,
                HmdOpacity = _hmdOpacity.Value,
                FlirPolarity = (int)_flirPolarity.Value,
                FlirColorR = color.r,
                FlirColorG = color.g,
                FlirColorB = color.b,
                FlirColorA = color.a
            };
        }

        private FlirLookSnapshot CaptureFlirDefaultLook()
        {
            Color color = (Color)_flirColor.DefaultValue;
            return new FlirLookSnapshot
            {
                ToneSchema = 3,
                AutoExposure = (bool)_autoExposure.DefaultValue,
                AutoExposureBrightnessTarget =
                    (float)_autoExposureBrightnessTarget.DefaultValue,
                AutoExposureSpeed = (float)_autoExposureSpeed.DefaultValue,
                AutoExposureMetering = (int)
                    (AutoExposureMetering)_autoExposureMetering.DefaultValue,
                AutoExposureMeteringRegion = (int)
                    (AutoExposureMeteringRegion)_autoExposureMeteringRegion.DefaultValue,
                AutoExposureBlackSkyMode = (int)
                    (AutoExposureBlackSkyMode)_autoExposureBlackSkyMode.DefaultValue,
                AutoExposureBlackSkyTrim =
                    (float)_autoExposureBlackSkyTrim.DefaultValue,
                AutoExposureDeadband =
                    (float)_autoExposureDeadband.DefaultValue,
                AutoExposureUpdateRate =
                    (float)_autoExposureUpdateRate.DefaultValue,
                ExposureCompensation =
                    (float)_exposureCompensation.DefaultValue,
                ManualExposureEv =
                    (float)_manualExposureEv.DefaultValue,
                AutoExposureGain =
                    (float)_autoExposureGain.DefaultValue,
                FlirIntensity = (float)_flirIntensity.DefaultValue,
                FlirGain = (float)_flirGain.DefaultValue,
                FlirContrast = (float)_flirContrast.DefaultValue,
                FlirBrightness = (float)_flirBrightness.DefaultValue,
                FlirGamma = (float)_flirGamma.DefaultValue,
                FlirHighlightHeadroom =
                    (float)_flirHighlightHeadroom.DefaultValue,
                FlirWhiteClipKnee =
                    (float)_flirWhiteClipKnee.DefaultValue,
                FlirBlackLevel = (float)_flirBlackLevel.DefaultValue,
                FlirNoise = (float)_flirNoise.DefaultValue,
                FlirScanlines = (float)_flirScanlines.DefaultValue,
                NoiseReduction = (float)_noiseReduction.DefaultValue,
                HmdOpacity = (float)_hmdOpacity.DefaultValue,
                FlirPolarity = (int)
                    (FlirPolarity)_flirPolarity.DefaultValue,
                FlirColorR = color.r,
                FlirColorG = color.g,
                FlirColorB = color.b,
                FlirColorA = color.a
            };
        }

        private void ApplyFlirLook(
            string json,
            string label)
        {
            if (string.IsNullOrEmpty(json))
            {
                return;
            }

            FlirLookSnapshot snapshot =
                JsonUtility.FromJson<FlirLookSnapshot>(
                    DecodePreset(json));
            if (snapshot == null)
            {
                Logger.LogWarning("FLIR " + label + " preset could not be parsed.");
                return;
            }

            if (snapshot.ToneSchema < 3)
            {
                // Old presets carry the asymmetric BHOT post-curve and
                // post-tone palette exposure trim. Map them to the new
                // symmetric factory tone while keeping the preset's
                // polarity, color, and HMD opacity.
                FlirLookSnapshot legacyDefaults =
                    CaptureFlirDefaultLook();
                legacyDefaults.FlirPolarity = snapshot.FlirPolarity;
                legacyDefaults.FlirColorR = snapshot.FlirColorR;
                legacyDefaults.FlirColorG = snapshot.FlirColorG;
                legacyDefaults.FlirColorB = snapshot.FlirColorB;
                legacyDefaults.FlirColorA = snapshot.FlirColorA;
                legacyDefaults.HmdOpacity = snapshot.HmdOpacity;
                snapshot = legacyDefaults;
            }

            _autoExposure.Value = snapshot.AutoExposure;
            _autoExposureBrightnessTarget.Value =
                snapshot.AutoExposureBrightnessTarget;
            _autoExposureSpeed.Value = snapshot.AutoExposureSpeed;
            _autoExposureMetering.Value =
                (AutoExposureMetering)snapshot.AutoExposureMetering;
            _autoExposureBlackSkyMode.Value =
                (AutoExposureBlackSkyMode)snapshot.AutoExposureBlackSkyMode;
            _autoExposureMeteringRegion.Value =
                (AutoExposureMeteringRegion)snapshot.AutoExposureMeteringRegion;
            _autoExposureBlackSkyTrim.Value =
                snapshot.AutoExposureBlackSkyTrim;
            _autoExposureDeadband.Value = snapshot.AutoExposureDeadband;
            _autoExposureUpdateRate.Value = snapshot.AutoExposureUpdateRate;
            _exposureCompensation.Value = snapshot.ExposureCompensation;
            _manualExposureEv.Value = snapshot.ManualExposureEv;
            _autoExposureGain.Value = snapshot.AutoExposureGain;
            _flirIntensity.Value = snapshot.FlirIntensity;
            _flirGain.Value = snapshot.FlirGain;
            _flirContrast.Value = snapshot.FlirContrast;
            _flirBrightness.Value = snapshot.FlirBrightness;
            _flirGamma.Value = snapshot.FlirGamma;
            _flirHighlightHeadroom.Value = snapshot.FlirHighlightHeadroom;
            _flirWhiteClipKnee.Value = snapshot.FlirWhiteClipKnee;
            float presetBlackLevel = snapshot.FlirBlackLevel;
            if (NearValue(presetBlackLevel, 0.1f, 0.005f) &&
                NearValue(snapshot.FlirGain, 0.6378453f, 0.001f))
            {
                // Old rev-3 snapshots baked the linear 0.1 black lift.
                presetBlackLevel = 0f;
            }
            _flirBlackLevel.Value = presetBlackLevel;
            _flirNoise.Value = snapshot.FlirNoise;
            _flirScanlines.Value = snapshot.FlirScanlines;
            _noiseReduction.Value = snapshot.NoiseReduction;
            // HMD Opacity is a user display/accessibility setting, not part
            // of the FLIR tone preset. Legacy presets baked 0.8 and made the
            // feed wash out over the normal-colour cockpit, so presets no
            // longer overwrite the user's current opacity.
            _flirPolarity.Value = (FlirPolarity)snapshot.FlirPolarity;
            _flirColor.Value = new Color(
                snapshot.FlirColorR,
                snapshot.FlirColorG,
                snapshot.FlirColorB,
                snapshot.FlirColorA);
            ResetAutoExposureRuntime();
            _nextExposureUpdate = 0f;
            Config.Save();
            RecordTesterLog("Applied FLIR " + label + " preset.");
            ShowNotification("FLIR PRESET: " + label.ToUpperInvariant());
        }

        private void ApplyDayPreset()
        {
            ApplyFlirLook(_presetDaySnapshot.Value, "Day");
        }

        private void ApplyNightPreset()
        {
            ApplyFlirLook(_presetNightSnapshot.Value, "Night");
        }

        private void CaptureDayPreset()
        {
            _presetDaySnapshot.Value =
                EncodePreset(JsonUtility.ToJson(CaptureFlirLook()));
            Config.Save();
            RecordTesterLog("Captured FLIR Day preset.");
            ShowNotification("FLIR DAY PRESET CAPTURED");
        }

        private void CaptureNightPreset()
        {
            _presetNightSnapshot.Value =
                EncodePreset(JsonUtility.ToJson(CaptureFlirLook()));
            Config.Save();
            RecordTesterLog("Captured FLIR Night preset.");
            ShowNotification("FLIR NIGHT PRESET CAPTURED");
        }

        private void ResetFlirPresetDefaults()
        {
            _presetDaySnapshot.Value = FactoryDayPresetBase64;
            _presetNightSnapshot.Value = FactoryNightPresetBase64;
            Config.Save();
            RecordTesterLog("Reset Day/Night FLIR preset defaults.");
            ShowNotification("FLIR PRESETS RESET");
        }

        private void HandlePresetKeys()
        {
            if (_presetDayKey == null || _presetNightKey == null)
            {
                return;
            }

            if ((_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen) ||
                InputFieldChecker.InsideInputField)
            {
                return;
            }

            if (ShortcutDown(_presetDayKey.Value) ||
                (_hotas != null &&
                 _hotas.WasPressed(HotasAction.PresetDay)))
            {
                ApplyDayPreset();
            }

            if (ShortcutDown(_presetNightKey.Value) ||
                (_hotas != null &&
                 _hotas.WasPressed(HotasAction.PresetNight)))
            {
                ApplyNightPreset();
            }
        }

        private void ForceFullOverlayMode()
        {
            if (_cockpitOverlay == null)
            {
                return;
            }

            if (_cockpitOverlay.Value != CockpitOverlayMode.FullOverlay)
            {
                _cockpitOverlay.Value = CockpitOverlayMode.FullOverlay;
                Config.Save();
            }

            _cockpitOverlay.SettingChanged -= OnCockpitOverlaySettingChanged;
            _cockpitOverlay.SettingChanged += OnCockpitOverlaySettingChanged;
        }

        private void OnCockpitOverlaySettingChanged(object sender, EventArgs e)
        {
            if (_cockpitOverlay != null &&
                _cockpitOverlay.Value != CockpitOverlayMode.FullOverlay)
            {
                _cockpitOverlay.Value = CockpitOverlayMode.FullOverlay;
                Config.Save();
            }
        }

        private void ConfigureF1Menu()
        {
            // F10 is the full settings UI. Show one compact menu entry in
            // BepInEx Configuration Manager and keep all other rows hidden.
            ConfigEntryBase[] entries = ConfigEntryUtil.GetAllEntries(Config);
            int hidden = 0;
            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i];
                if (entry == null)
                {
                    continue;
                }

                ConfigurationManagerAttributes attributes =
                    GetOrCreateConfigurationAttributes(entry);
                if (attributes == null)
                {
                    continue;
                }

                if (ReferenceEquals(entry, _configurationManagerMenu))
                {
                    attributes.Browsable = true;
                    attributes.IsAdvanced = false;
                    attributes.Order = -1000;
                    attributes.HideSettingName = true;
                    attributes.HideDefaultButton = true;
                    attributes.CustomDrawer = DrawConfigurationManagerMenu;
                    continue;
                }

                attributes.Browsable = false;
                attributes.IsAdvanced = true;
                hidden++;
            }

            Logger.LogInfo(
                "Configuration Manager menu enabled; hidden=" + hidden);
        }

        private static ConfigurationManagerAttributes
            GetOrCreateConfigurationAttributes(ConfigEntryBase entry)
        {
            if (entry == null || entry.Description == null)
            {
                return null;
            }

            ConfigDescription description = entry.Description;
            object[] tags = description.Tags;
            if (tags != null)
            {
                for (int i = 0; i < tags.Length; i++)
                {
                    ConfigurationManagerAttributes candidate =
                        tags[i] as ConfigurationManagerAttributes;
                    if (candidate != null)
                    {
                        return candidate;
                    }
                }
            }

            ConfigurationManagerAttributes attributes =
                new ConfigurationManagerAttributes();
            if (ConfigDescriptionField == null)
            {
                return attributes;
            }

            object[] newTags;
            if (tags == null || tags.Length == 0)
            {
                newTags = new object[] { attributes };
            }
            else
            {
                newTags = new object[tags.Length + 1];
                Array.Copy(tags, newTags, tags.Length);
                newTags[tags.Length] = attributes;
            }

            ConfigDescriptionField.SetValue(
                entry,
                new ConfigDescription(
                    description.Description,
                    description.AcceptableValues,
                    newTags));
            return attributes;
        }

        private void DrawConfigurationManagerMenu(ConfigEntryBase entry)
        {
            if (_f1ButtonStyle == null ||
                _f1ButtonFont != _uiBodyFont)
            {
                _f1ButtonFont = _uiBodyFont;
                _f1ButtonStyle = new GUIStyle(GUI.skin.button)
                {
                    font = _uiBodyFont
                };
            }

            GUILayout.BeginVertical();
            bool testerAllowed = IsTesterConsoleAllowed();
            Color oldBackground = GUI.backgroundColor;
            if (!testerAllowed)
            {
                GUI.backgroundColor = new Color(0.55f, 0.55f, 0.55f, 1f);
            }
            if (GUILayout.Button(
                    testerAllowed
                        ? "Open Testers Menu"
                        : "Open Testers Menu (Singleplayer Only)",
                    _f1ButtonStyle,
                    GUILayout.Height(28f),
                    GUILayout.ExpandWidth(true)))
            {
                if (testerAllowed)
                {
                    GUI.FocusControl(null);
                    CloseConfigurationManagerWindow();
                    SetTesterConsoleOpen(true);
                }
                else
                {
                    ShowNotification("TESTER CONSOLE: SINGLEPLAYER ONLY");
                }
            }
            GUI.backgroundColor = oldBackground;

            if (GUILayout.Button(
                    "Open Settings",
                    _f1ButtonStyle,
                    GUILayout.Height(28f),
                    GUILayout.ExpandWidth(true)))
            {
                GUI.FocusControl(null);
                CloseConfigurationManagerWindow();
                _settingsWindow?.Open();
            }

            string visionLabel =
                "Cycle Vision Mode (" + ModeNames.DisplayName(_currentMode) + ")";
            if (GUILayout.Button(
                    visionLabel,
                    _f1ButtonStyle,
                    GUILayout.Height(28f),
                    GUILayout.ExpandWidth(true)))
            {
                GUI.FocusControl(null);
                CloseConfigurationManagerWindow();
                SetVisionMode(
                    ModeNames.Next(_currentMode),
                    "Configuration Manager");
            }

            if (GUILayout.Button(
                    "Open Crosshair Editor",
                    _f1ButtonStyle,
                    GUILayout.Height(28f),
                    GUILayout.ExpandWidth(true)))
            {
                GUI.FocusControl(null);
                CloseConfigurationManagerWindow();
                _crosshairEditor?.ShowEditor();
            }

            GUILayout.EndVertical();
        }

        private void CloseConfigurationManagerWindow()
        {
            try
            {
                if (!_configurationManagerLookupDone)
                {
                    _configurationManagerLookupDone = true;
                    _configurationManagerType = Type.GetType(
                        "ConfigurationManager.ConfigurationManager, ConfigurationManager");
                    if (_configurationManagerType != null)
                    {
                        _configurationManagerWindowProperty =
                            _configurationManagerType.GetProperty(
                                "DisplayingWindow",
                                BindingFlags.Instance | BindingFlags.Public);
                    }
                }

                if (_configurationManagerType == null ||
                    _configurationManagerWindowProperty == null)
                {
                    return;
                }

                UnityEngine.Object[] managers =
                    UnityEngine.Object.FindObjectsByType(
                        _configurationManagerType,
                        FindObjectsInactive.Exclude,
                        FindObjectsSortMode.None);
                for (int i = 0; i < managers.Length; i++)
                {
                    if (managers[i] == null)
                    {
                        continue;
                    }

                    _configurationManagerWindowProperty.SetValue(
                        managers[i],
                        false,
                        null);
                }
            }
            catch (Exception exception)
            {
                if (!_configurationManagerCloseWarningLogged)
                {
                    _configurationManagerCloseWarningLogged = true;
                    Logger.LogWarning(
                        "Could not close the F1 Configuration Manager window: " +
                        exception.Message);
                }
            }
        }

        private void LoadFontsFromBundleOrOs()
        {
            try
            {
                _hudFont = HudFontProvider.Load(_bundle, Logger.LogInfo);
                _uiBodyFont = HudFontProvider.LoadBodyFont(
                    _bundle,
                    Logger.LogInfo);
                _uiHeaderFont = HudFontProvider.LoadHeaderFont(
                    _bundle,
                    Logger.LogInfo);
                _uiFontsApplied = false;
            }
            catch (Exception exception)
            {
                Logger.LogWarning(
                    "Font loading failed; Unity fallback fonts will be used: " +
                    exception.Message);
            }
        }

        private void LoadShaderBundle()
        {
            _feedShader = null;
            _targetMaskShader = null;
            _explosionMaskShader = null;
            _plumeShader = null;
            _thermalBodyMaskShader = null;
            _depthCopyShader = null;
            _depthPrefillShader = null;
            _meterShader = null;
            MaskDepthPrefill.SetShader(null);
            if (_depthCopyMaterial != null)
            {
                UnityEngine.Object.Destroy(_depthCopyMaterial);
                _depthCopyMaterial = null;
            }
            if (_meterMaterial != null)
            {
                UnityEngine.Object.Destroy(_meterMaterial);
                _meterMaterial = null;
            }
            if (_flirMetering != null)
            {
                _flirMetering.MeterMaterial = null;
            }



            try
            {
                string directory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (string.IsNullOrEmpty(directory))
                {
                    directory = Path.Combine(Paths.PluginPath, "HMDFLIROverlay");
                }

                string bundlePath = Path.Combine(directory, "hmdfliroverlay.bundle");
                if (!File.Exists(bundlePath))
                {
                    bundlePath = Path.Combine(directory, "hmdfliroverlay");
                }

                if (!File.Exists(bundlePath))
                {
                    Logger.LogError("Shader bundle not found. Expected hmdfliroverlay.bundle next to HMDFLIROverlay.dll.");
                    LoadFontsFromBundleOrOs();
                    return;
                }

                _bundle = AssetBundle.LoadFromFile(bundlePath);
                if (_bundle == null)
                {
                    Logger.LogError("Shader bundle could not be loaded: " + bundlePath);
                    LoadFontsFromBundleOrOs();
                    return;
                }

                Shader[] shaders = _bundle.LoadAllAssets<Shader>();
                for (int i = 0; i < shaders.Length; i++)
                {
                    Shader shader = shaders[i];
                    if (shader == null)
                    {
                        continue;
                    }

                    if (shader.name == "SeeThroughAirframe/PilotVisionFeed")
                    {
                        _feedShader = shader;
                    }
                    else if (shader.name == "SeeThroughAirframe/TargetMask")
                    {
                        _targetMaskShader = shader;
                    }
                    else if (shader.name == "SeeThroughAirframe/ExplosionMask")
                    {
                        _explosionMaskShader = shader;
                    }
                    else if (shader.name == "SeeThroughAirframe/ThermalPlume")
                    {
                        _plumeShader = shader;
                    }
                    else if (shader.name == "SeeThroughAirframe/ThermalBodyMask")
                    {
                        _thermalBodyMaskShader = shader;
                    }
                    else if (shader.name == "SeeThroughAirframe/DepthCopy")
                    {
                        _depthCopyShader = shader;
                    }
                    else if (shader.name == "SeeThroughAirframe/DepthPrefill")
                    {
                        _depthPrefillShader = shader;
                    }
                    else if (shader.name == "SeeThroughAirframe/PilotVisionMeter")
                    {
                        _meterShader = shader;
                    }

                }

                MaskDepthPrefill.SetShader(_depthPrefillShader);
                LoadFontsFromBundleOrOs();

                if (_feedShader == null)
                {
                    Logger.LogError("Shader bundle loaded, but SeeThroughAirframe/PilotVisionFeed was not found.");
                }
                else if (!_feedShader.isSupported)
                {
                    Logger.LogError(
                        "SeeThroughAirframe/PilotVisionFeed is not supported on " +
                        SystemInfo.graphicsDeviceVersion +
                        ". Install the package that matches the game's graphics API " +
                        "(DX11 or Vulkan).");
                }
                else
                {
                    Logger.LogInfo(
                        "FLIR feed shader revision: " +
                        FlirFeedQuad.ReadShaderRevision(_feedShader));
                }

                if (_targetMaskShader == null)
                {
                    Logger.LogWarning(
                        "Shader bundle loaded, but SeeThroughAirframe/TargetMask was not found. " +
                        "Target contouring will be unavailable.");
                }
                else if (!_targetMaskShader.isSupported)
                {
                    Logger.LogWarning(
                        "SeeThroughAirframe/TargetMask is not supported on " +
                        SystemInfo.graphicsDeviceVersion +
                        ". Contour rendering will be unavailable.");
                }

                if (_explosionMaskShader == null)
                {
                    Logger.LogWarning(
                        "Shader bundle loaded, but SeeThroughAirframe/ExplosionMask was not found. " +
                        "Cauliflower explosion masks will be unavailable.");
                }


                if (_plumeShader == null)
                {
                    Logger.LogWarning(
                        "Shader bundle loaded, but SeeThroughAirframe/ThermalPlume was not found. " +
                        "Procedural afterburner plumes will be unavailable.");
                }

                if (_thermalBodyMaskShader == null)
                {
                    Logger.LogWarning(
                        "Shader bundle loaded, but SeeThroughAirframe/ThermalBodyMask was not found. " +
                        "Aircraft IR body glow will fall back to the binary thermal mask.");
                }


                if (_depthCopyShader == null)
                {
                    Logger.LogWarning(
                        "Shader bundle loaded, but SeeThroughAirframe/DepthCopy was not found. " +
                        "Thermal masks cannot be depth-occluded.");
                }
                else
                {
                    if (_depthCopyMaterial != null)
                    {
                        UnityEngine.Object.Destroy(_depthCopyMaterial);
                    }

                    _depthCopyMaterial = new Material(_depthCopyShader)
                    {
                        name = "PilotVisionDepthCopyMaterial",
                        hideFlags = HideFlags.DontSave
                    };
                    _depthCopyCommand.name = "PilotVisionDepthCopy";
                }

                if (_meterShader == null)
                {
                    Logger.LogWarning(
                        "Shader bundle loaded, but SeeThroughAirframe/PilotVisionMeter was not found. " +
                        "Cloud ground cooling will not affect auto-exposure metering.");
                }
                else
                {
                    if (_meterMaterial != null)
                    {
                        UnityEngine.Object.Destroy(_meterMaterial);
                    }

                    _meterMaterial = new Material(_meterShader)
                    {
                        name = "PilotVisionMeterMaterial",
                        hideFlags = HideFlags.DontSave
                    };
                    if (_flirMetering != null)
                    {
                        _flirMetering.MeterMaterial = _meterMaterial;
                    }
                }
            }
            catch (Exception exception)
            {
                Logger.LogError("Failed to load shader bundle: " + exception);
                if (_hudFont == null &&
                    _uiBodyFont == null &&
                    _uiHeaderFont == null)
                {
                    LoadFontsFromBundleOrOs();
                }
            }
        }

        private void ReloadShaderBundle()
        {
            if (_bundle != null)
            {
                try
                {
                    _bundle.Unload(false);
                }
                catch
                {
                }

                _bundle = null;
            }

            _feedShader = null;
            _targetMaskShader = null;
            _explosionMaskShader = null;
            _plumeShader = null;
            _thermalBodyMaskShader = null;
            LoadShaderBundle();
            _targetContour?.Ensure(_targetMaskShader);
            _thermalMaskRenderer?.Ensure(
                _thermalBodyMaskShader != null
                    ? _thermalBodyMaskShader
                    : _targetMaskShader);
            _explosionMaskRenderer?.Ensure(_explosionMaskShader);
            _plumeRenderer?.Ensure(_plumeShader);
        }

        private void Update()
        {
            _hotas?.Update();
            HandleToggleKey();
            HandleVisionModeKeys();
            HandleResetColorsKey();
            HandlePresetKeys();
            HandleHotasActions();
            _settingsWindow?.Update();
            bool testerAllowed = IsTesterConsoleAllowed();
            if (!testerAllowed &&
                (_testerConsoleOpen || _testerConsoleClosing))
            {
                ForceCloseTesterConsole();
            }
            else if (ShortcutDown(_testerConsoleKey.Value))
            {
                if (!testerAllowed)
                {
                    ShowNotification("TESTER CONSOLE: SINGLEPLAYER ONLY");
                }
                else if ((_settingsWindow == null ||
                          !_settingsWindow.IsOpen) &&
                         (_crosshairEditor == null ||
                          !_crosshairEditor.IsOpen))
                {
                    ToggleTesterConsole();
                }
            }

            if (_testerConsoleOpen &&
                _settingsWindow != null &&
                _settingsWindow.IsOpen)
            {
                SetTesterConsoleOpen(false);
            }

            if (_testerConsoleOpen &&
                _crosshairEditor != null &&
                _crosshairEditor.IsOpen)
            {
                SetTesterConsoleOpen(false);
            }

            if (_settingsWindow != null &&
                _settingsWindow.IsOpen &&
                _crosshairEditor != null &&
                _crosshairEditor.IsOpen)
            {
                _crosshairEditor.CloseImmediate();
            }

            UpdateColorGuard();
            UpdatePodAircraftOptions();
            UpdatePerformanceStats();
            UpdateNotification();

            if (_settingsWindow == null || !_settingsWindow.IsOpen)
            {
                _crosshairEditor?.Update();
            }

            _testerAnimator?.Update(Time.unscaledDeltaTime);
            if (_testerConsoleClosing &&
                _testerAnimator != null &&
                _testerAnimator.IsClosed)
            {
                FinalizeTesterConsoleClose();
            }

            _performance?.RecordFrame(Time.unscaledDeltaTime);
        }

        private void HandleHotasActions()
        {
            if (_hotas == null ||
                (_settingsWindow != null && _settingsWindow.IsOpen) ||
                InputFieldChecker.InsideInputField)
            {
                return;
            }

            if (_hotas.WasPressed(HotasAction.CrosshairEditor))
            {
                _crosshairEditor?.ToggleEditor();
            }

            if (_hotas.WasPressed(HotasAction.ReloadPng))
            {
                _crosshairEditor?.ReloadConfiguredPng(true);
            }
        }

        private void UpdatePodAircraftOptions()
        {
            bool uiOpen =
                (_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen);
            if (!uiOpen ||
                Time.unscaledTime < _nextPodAircraftScan)
            {
                return;
            }

            _nextPodAircraftScan = Time.unscaledTime + 3f;
            RefreshPodAircraftOptions();
        }

        private void RefreshPodAircraftOptions()
        {
            SortedSet<string> names = new SortedSet<string>(
                StringComparer.OrdinalIgnoreCase);
            AircraftDefinition[] definitions =
                Resources.FindObjectsOfTypeAll<AircraftDefinition>();
            for (int i = 0; i < definitions.Length; i++)
            {
                AircraftDefinition definition = definitions[i];
                if (definition != null && !string.IsNullOrEmpty(definition.unitName))
                {
                    names.Add(definition.unitName);
                }
            }

            for (int i = 0; i < FallbackPodAircraftNames.Length; i++)
            {
                names.Add(FallbackPodAircraftNames[i]);
            }

            string signature = string.Join("|", names);
            if (signature == _podAircraftListSignature)
            {
                return;
            }

            _podAircraftListSignature = signature;
            _podAircraftOptions.Clear();
            _podAircraftOptions.AddRange(names);
            Logger.LogInfo(
                "Optical pod aircraft list refreshed: " +
                _podAircraftOptions.Count + " aircraft available.");
        }

        private void DrawAddPodAircraftDrawer(ConfigEntryBase entry)
        {
            if (GUILayout.Button(
                    _podAircraftDropdownOpen
                        ? "Select an aircraft..."
                        : "Add aircraft...",
                    GUILayout.ExpandWidth(true)))
            {
                _podAircraftDropdownOpen = !_podAircraftDropdownOpen;
            }

            if (!_podAircraftDropdownOpen)
            {
                return;
            }

            _podAircraftScroll = GUILayout.BeginScrollView(
                _podAircraftScroll,
                GUILayout.Height(180f));

            if (_podAircraftOptions.Count == 0)
            {
                GUILayout.Label("No aircraft loaded yet.");
            }
            else
            {
                for (int i = 0; i < _podAircraftOptions.Count; i++)
                {
                    string name = _podAircraftOptions[i];
                    if (GUILayout.Button(name))
                    {
                        AddPodAircraftToken(name);
                        _podAircraftDropdownOpen = false;
                        break;
                    }
                }
            }

            GUILayout.EndScrollView();
        }

        private IList<string> GetAircraftOptions()
        {
            return _podAircraftOptions;
        }

        private void AddPodAircraftToken(string selected)
        {
            string tokens = _podAircraftTokens.Value ?? string.Empty;
            if (TokenMatchesAny(tokens, selected))
            {
                Logger.LogInfo(
                    selected + " is already covered by the optical pod tokens.");
                return;
            }

            tokens = string.IsNullOrWhiteSpace(tokens)
                ? selected
                : tokens.TrimEnd() + "," + selected;
            _podAircraftTokens.Value = tokens;
            Config.Save();
            Logger.LogInfo("Added optical pod aircraft token: " + selected);
        }

        private void OpenCrosshairEditorFromSettings()
        {
            _settingsWindow?.CloseImmediate();
            _crosshairEditor?.ShowEditor();
        }

        private void ReloadPngFromSettings()
        {
            _crosshairEditor?.ReloadConfiguredPng(true);
        }

        private static bool TokenMatchesAny(string tokens, string aircraftName)
        {
            if (string.IsNullOrEmpty(tokens) || string.IsNullOrEmpty(aircraftName))
            {
                return false;
            }

            string[] parts = tokens.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string token = parts[i].Trim();
                if (token.Length > 0 &&
                    aircraftName.IndexOf(
                        token,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void HandleResetColorsKey()
        {
            bool pressed;
            try
            {
                pressed = _resetColorsKey.Value.IsDown();
            }
            catch (Exception exception)
            {
                if (!_shortcutErrorLogged)
                {
                    _shortcutErrorLogged = true;
                    Logger.LogWarning("Unable to read the reset-colors key: " + exception.Message);
                }

                return;
            }

            pressed = pressed ||
                      (_hotas != null && _hotas.WasPressed(HotasAction.ResetColors));
            if (!pressed ||
                InputFieldChecker.InsideInputField ||
                (_settingsWindow != null && _settingsWindow.IsOpen))
            {
                return;
            }

            ResetColors();
        }

        private void OnHmdColorChanged(object sender, EventArgs e)
        {
            if (_applyingColorPreset)
            {
                return;
            }

            if (ReferenceEquals(sender, _hmdColorMaster) &&
                _colorPreset != null &&
                _colorPreset.Value != ColorPreset.Custom)
            {
                _applyingColorPreset = true;
                try
                {
                    _colorPreset.Value = ColorPreset.Custom;
                }
                finally
                {
                    _applyingColorPreset = false;
                }
            }

            ApplyHmdColorMaster(sender);
        }

        private void ApplyHmdColorMaster(object sender = null)
        {
            if (_applyingHmdColor ||
                _hmdColorMaster == null)
            {
                return;
            }

            bool masterChanged =
                sender == null ||
                ReferenceEquals(sender, _hmdColorMaster);
            _applyingHmdColor = true;
            try
            {
                Color color = _hmdColorMaster.Value;
                if ((masterChanged || ReferenceEquals(sender, _hmdColorFollowsFrame)) &&
                    _hmdColorFollowsFrame.Value)
                {
                    _hmdFrameColor.Value = color;
                }
                if ((masterChanged || ReferenceEquals(sender, _hmdColorFollowsZoom)) &&
                    _hmdColorFollowsZoom.Value)
                {
                    _zoomHudColor.Value = color;
                }
                if ((masterChanged || ReferenceEquals(sender, _hmdColorFollowsTarget)) &&
                    _hmdColorFollowsTarget.Value)
                {
                    _targetColor.Value = color;
                }
                if ((masterChanged || ReferenceEquals(sender, _hmdColorFollowsContour)) &&
                    _hmdColorFollowsContour.Value)
                {
                    _targetContourColor.Value = color;
                }
                if ((masterChanged || ReferenceEquals(sender, _hmdColorFollowsFeed)) &&
                    _hmdColorFollowsFeed.Value)
                {
                    _flirColor.Value = color;
                }
                if ((masterChanged || ReferenceEquals(sender, _hmdColorFollowsUi)) &&
                    _hmdColorFollowsUi.Value)
                {
                    _uiAccentColor.Value = color;
                    _uiSliderThumbColor.Value = color;
                }
            }
            finally
            {
                _applyingHmdColor = false;
            }

            Config.Save();
        }

        private void OnColorSettingChanged(object sender, EventArgs e)
        {
            if (_applyingHmdColor)
            {
                return;
            }

            _suppressColorGuardUntil = Time.unscaledTime + 2f;

            if (!_applyingColorPreset &&
                _colorPreset != null &&
                _colorPreset.Value != ColorPreset.Custom &&
                IsPresetManagedColor(sender))
            {
                _applyingColorPreset = true;
                try
                {
                    _colorPreset.Value = ColorPreset.Custom;
                }
                finally
                {
                    _applyingColorPreset = false;
                }
            }
        }

        private bool IsPresetManagedColor(object sender)
        {
            return ReferenceEquals(sender, _flirColor) ||
                   ReferenceEquals(sender, _hmdFrameColor) ||
                   ReferenceEquals(sender, _targetColor) ||
                   ReferenceEquals(sender, _targetContourColor) ||
                   ReferenceEquals(sender, _zoomHudColor) ||
                   ReferenceEquals(sender, _uiAccentColor) ||
                   ReferenceEquals(sender, _uiTextColor) ||
                   ReferenceEquals(sender, _uiWindowColor) ||
                   ReferenceEquals(sender, _uiFieldColor) ||
                   ReferenceEquals(sender, _uiSliderTrackColor) ||
                   ReferenceEquals(sender, _uiSliderThumbColor);
        }


        private void OnHmdHorizontalFovChanged(object sender, EventArgs e)
        {
            if (_applyingHmdFov || !_hmdAspectLock.Value)
            {
                return;
            }

            float aspect = _windowWidthPixels.Value /
                           (float)Mathf.Max(1, _windowHeightPixels.Value);
            float vertical = 2f * Mathf.Atan(
                Mathf.Tan(Mathf.Clamp(_hmdHorizontalFov.Value, 5f, 170f) *
                          0.5f * Mathf.Deg2Rad) /
                Mathf.Max(aspect, 0.01f)) * Mathf.Rad2Deg;
            _applyingHmdFov = true;
            _hmdVerticalFov.Value = Mathf.Clamp(vertical, 5f, 170f);
            _applyingHmdFov = false;
        }

        private void OnHmdVerticalFovChanged(object sender, EventArgs e)
        {
            if (_applyingHmdFov || !_hmdAspectLock.Value)
            {
                return;
            }

            float aspect = _windowWidthPixels.Value /
                           (float)Mathf.Max(1, _windowHeightPixels.Value);
            float horizontal = 2f * Mathf.Atan(
                Mathf.Tan(Mathf.Clamp(_hmdVerticalFov.Value, 5f, 170f) *
                          0.5f * Mathf.Deg2Rad) *
                Mathf.Max(aspect, 0.01f)) * Mathf.Rad2Deg;
            _applyingHmdFov = true;
            _hmdHorizontalFov.Value = Mathf.Clamp(horizontal, 5f, 170f);
            _applyingHmdFov = false;
        }

        private void OnHmdAspectLockChanged(object sender, EventArgs e)
        {
            if (!_hmdAspectLock.Value || _applyingHmdFov)
            {
                return;
            }

            OnHmdVerticalFovChanged(sender, e);
        }

        private void OnHmdResolutionChanged(object sender, EventArgs e)
        {
            if (_applyingHmdFov || !_hmdAspectLock.Value)
            {
                return;
            }

            OnHmdVerticalFovChanged(sender, e);
        }

        private void OnStandardClarityChanged(object sender, EventArgs e)
        {
            ApplyStandardClarityPreset(_standardClarityPreset.Value, true);
        }

        private void OnColorPresetChanged(object sender, EventArgs e)
        {
            if (_applyingColorPreset || _colorPreset.Value == ColorPreset.Custom)
            {
                return;
            }

            ApplyColorPreset(_colorPreset.Value, true);
        }

        private void ApplyColorPreset(ColorPreset preset, bool save)
        {
            if (preset == ColorPreset.Custom)
            {
                return;
            }

            ColorPresetPalette palette = ColorPresets.Get(preset);
            _applyingColorPreset = true;
            try
            {
                SetPresetColor(_flirColor, palette.Flir);
                SetPresetColor(_hmdFrameColor, palette.Frame);
                SetPresetColor(_targetColor, palette.Target);
                SetPresetColor(_targetContourColor, palette.Contour);
                SetPresetColor(_zoomHudColor, palette.Flir);
                SetPresetColor(_hmdColorMaster, palette.Frame);
                SetPresetColor(_uiAccentColor, palette.Flir);
                SetPresetColor(
                    _uiTextColor,
                    Color.Lerp(Color.white, palette.Flir, 0.28f));
                SetPresetColor(
                    _uiWindowColor,
                    Color.Lerp(Color.black, palette.Flir, 0.035f),
                    0.965f);
                SetPresetColor(
                    _uiFieldColor,
                    Color.Lerp(Color.black, palette.Flir, 0.09f));
                SetPresetColor(
                    _uiSliderTrackColor,
                    Color.Lerp(Color.black, palette.Flir, 0.16f));
                SetPresetColor(_uiSliderThumbColor, palette.Flir);
            }
            finally
            {
                _applyingColorPreset = false;
            }

            _suppressColorGuardUntil = Time.unscaledTime + 2f;
            ApplyColorGlobals();
            if (save)
            {
                Config.Save();
            }

            Logger.LogInfo("Applied color preset: " + preset);
        }

        private static void SetPresetColor(
            ConfigEntry<Color> entry,
            Color color,
            float alpha = 1f)
        {
            color.a = alpha;
            entry.Value = color;
        }

        private void ApplyColorPresetFromUi(ColorPreset preset)
        {
            ApplyColorPreset(preset, true);
        }

        private void DrawColorPresetDrawer(ConfigEntryBase entry)
        {
            GUILayout.BeginHorizontal();
            DrawPresetButton(ColorPreset.Custom, "Custom", new Color(0.45f, 0.45f, 0.45f));
            DrawPresetButton(ColorPreset.Green, "Green", ColorPresets.Swatch(ColorPreset.Green));
            DrawPresetButton(ColorPreset.Orange, "Orange", ColorPresets.Swatch(ColorPreset.Orange));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawPresetButton(ColorPreset.Blue, "Blue", ColorPresets.Swatch(ColorPreset.Blue));
            DrawPresetButton(ColorPreset.White, "White", ColorPresets.Swatch(ColorPreset.White));
            DrawPresetButton(ColorPreset.Cyan, "Cyan", ColorPresets.Swatch(ColorPreset.Cyan));
            GUILayout.EndHorizontal();
        }

        private void DrawPresetButton(ColorPreset preset, string label, Color color)
        {
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = color;
            string text = _colorPreset.Value == preset ? label + " *" : label;
            if (GUILayout.Button(text, GUILayout.Width(76f)))
            {
                if (_colorPreset.Value == preset)
                {
                    ApplyColorPreset(preset, true);
                }
                else
                {
                    _colorPreset.Value = preset;
                }
            }

            GUI.backgroundColor = previous;
        }

        private void UpdateColorGuard()
        {
            if (!_sessionActive || _colorGuard == null)
            {
                return;
            }

            if (Time.unscaledTime < _suppressColorGuardUntil)
            {
                return;
            }

            if (Time.unscaledTime < _nextColorGuardCheck)
            {
                return;
            }

            _nextColorGuardCheck = Time.unscaledTime + 1f;
            if (_colorGuard.Guard())
            {
                ApplyColorGlobals();
            }
        }

        private void ResetColors()
        {
            Color green = new Color(0f, 1f, 0f, 1f);
            _applyingColorPreset = true;
            try
            {
                _colorPreset.Value = ColorPreset.Custom;
                _flirColor.Value = green;
                _hmdFrameColor.Value = green;
                _targetColor.Value = green;
                _targetContourColor.Value = green;
                _hmdColorMaster.Value = green;
                _zoomHudColor.Value = green;
                _uiAccentColor.Value = green;
                _uiTextColor.Value = Color.Lerp(Color.white, green, 0.28f);
                _uiWindowColor.Value = new Color(0.012f, 0.032f, 0.024f, 0.965f);
                _uiFieldColor.Value = new Color(0.04f, 0.08f, 0.06f, 1f);
                _uiSliderTrackColor.Value = new Color(0.05f, 0.11f, 0.08f, 1f);
                _uiSliderThumbColor.Value = green;
            }
            finally
            {
                _applyingColorPreset = false;
            }

            Config.Save();

            ApplyColorGlobals();
            if (_feedQuad != null && _feedShader != null)
            {
                _feedQuad.RecreateMaterial(_feedShader);
            }

            ShowNotification("FLIR COLORS RESET");
            Logger.LogInfo("FLIR/frame/target colors reset to defaults.");
        }

        private void OnConfigReloaded(object sender, EventArgs e)
        {
            if (_colorGuard == null)
            {
                return;
            }

            if (Time.unscaledTime >= _suppressColorGuardUntil &&
                _colorGuard.Guard())
            {
                ApplyColorGlobals();
            }

            Logger.LogInfo("Config reloaded; color guard checked.");
            ForceFullOverlayMode();
        }

        private static Camera GetPhysicalHudOverlayCamera()
        {
            NuclearOption.PhysicalHUD.PhysicalHUDRoot root =
                NuclearOption.PhysicalHUD.PhysicalHUDRoot.i;
            return root != null ? root.HUDOverlayCamera : null;
        }

        private void RestoreFlirFog()
        {
            if (!_flirFogSaved)
            {
                return;
            }

            RenderSettings.fog = _flirFogWasEnabled;
            RenderSettings.fogColor = _flirFogWasColor;
            RenderSettings.fogDensity = _flirFogWasDensity;
            _flirFogSaved = false;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera == null)
            {
                return;
            }

            Camera hudOverlayCamera = GetPhysicalHudOverlayCamera();
            if (hudOverlayCamera != null && camera == hudOverlayCamera)
            {
                return;
            }

            if (_flirRig != null && camera == _flirRig.Camera)
            {
                _feedRenderCount++;
                _lastFlirRenderFrame = Time.frameCount;
                _lastFlirRenderWallTime = Time.unscaledTime;
                if (GetEffectiveVisionMode() == SeeThroughMode.FLIR)
                {
                    GunfireFlirVisuals.BeginFlirRender();
                }
                _isolation?.BeginFeedRender();
                RestoreFlirFog();
                SeeThroughMode captureMode = GetEffectiveVisionMode();
                if (captureMode == SeeThroughMode.FLIR)
                {
                    _flirFogWasEnabled = RenderSettings.fog;
                    _flirFogWasColor = RenderSettings.fogColor;
                    _flirFogWasDensity = RenderSettings.fogDensity;
                    _flirFogSaved = true;
                    RenderSettings.fog = false;
                }
                // Capture the exact matrices this feed frame is rendered
                // with. The feed image is displayed one frame later, so the
                // explosion mask must be projected with these, not with the
                // camera pose of the frame that builds it.
                _feedVp = GL.GetGPUProjectionMatrix(
                    camera.projectionMatrix,
                    true) *
                    camera.worldToCameraMatrix;
                _feedRight = camera.transform.right;
                _feedUp = camera.transform.up;
                _feedPos = camera.transform.position;
                _feedForward = camera.transform.forward;
                _feedTanHalfFov = Mathf.Tan(
                    Mathf.Max(0.01f, camera.fieldOfView) *
                    0.5f *
                    Mathf.Deg2Rad);
                _feedAspect = Mathf.Max(0.01f, camera.aspect);
                _feedFarClip = Mathf.Max(
                    camera.nearClipPlane + 1f,
                    camera.farClipPlane);
                _feedPending = true;

                UpdateAnchorMarker(ExplosionAnchorMarkerVisible);
                HideStorageTankForFeed(camera);
                HideExplosionForFeed(camera);
                HideThermalParticlesForFeed();
            }

            if (!_sessionActive)
            {
                return;
            }


            if (_cockpitCamera != null && camera == _cockpitCamera)
            {
                _isolation?.BeginCockpitRender();
            }

            if (camera == _mainCamera || camera == _cockpitCamera || camera == _panelCamera)
            {
                ApplyColorGlobals();
            }
        }

        private void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera == null)
            {
                return;
            }

            Camera hudOverlayCamera = GetPhysicalHudOverlayCamera();
            if (hudOverlayCamera != null && camera == hudOverlayCamera)
            {
                return;
            }

            if (_flirRig != null && camera == _flirRig.Camera)
            {
                // Restore isolation display/feed-hidden state first so an
                // exception in later cleanup can never leave cockpit screens
                // disabled with _feedRenderActive stuck true.
                _isolation?.EndFeedRender();
                GunfireFlirVisuals.EndFlirRender();
                RestoreFlirFog();
                CaptureFlirDepth(context);

                // Build the depth-test masks only after the feed camera has
                // rendered and its depth has been copied. The masks then use
                // the same VP and depth as the feed image they annotate.
                if (_sessionActive &&
                    _profileAircraft != null &&
                    _flirRig != null &&
                    _flirRig.Camera != null)
                {
                    UpdateThermalGlow(_profileAircraft);
                    UpdateThermalSilhouette(_profileAircraft);
                    UpdateTargetContour(_profileAircraft);
                }

                RestoreThermalParticlesForFeed();
                RestoreExplosionForFeed();
                RestoreStorageTankForFeed();
                if (_anchorMarkerRenderer != null)
                {
                    _anchorMarkerRenderer.enabled = false;
                }
            }

            if (_cockpitCamera != null && camera == _cockpitCamera)
            {
                _isolation?.EndCockpitRender();
            }
        }

        private void CaptureFlirDepth(ScriptableRenderContext context)
        {
            _depthCopySucceeded = false;
            _depthCopySource = "none";
            _depthCopySourceFormat = "none";
            if (_depthCopyMaterial == null ||
                _flirRig == null ||
                _flirRig.DepthTexture == null)
            {
                FailClosedFlirDepth("missing depth resources");
                return;
            }

            // URP 17 RenderGraph clears the legacy _CameraDepthTexture
            // global after graph execution, so endCameraRendering can no
            // longer read it. RawDepthHistory is URP's per-camera public
            // depth copy; fall back to the legacy global for non-RenderGraph
            // pipelines or compatibility diagnostics.
            string historyDiagnostic = "not queried";
            RenderTexture depthSource =
                _flirRig.GetHistoryDepthTexture(out historyDiagnostic);
            string sourceTag = "RawDepthHistory";

            if (depthSource == null ||
                depthSource.width < 8 ||
                depthSource.height < 8 ||
                !depthSource.IsCreated())
            {
                depthSource = null;
                try
                {
                    depthSource =
                        Shader.GetGlobalTexture("_CameraDepthTexture")
                            as RenderTexture;
                }
                catch
                {
                    depthSource = null;
                }

                if (depthSource != null &&
                    (depthSource.width < 8 ||
                     depthSource.height < 8 ||
                     !depthSource.IsCreated() ||
                     string.Equals(
                         depthSource.name,
                         "UnityBlack",
                         StringComparison.Ordinal)))
                {
                    depthSource = null;
                }

                if (depthSource != null)
                {
                    sourceTag = "GlobalDepth";
                }
            }

            if (depthSource == null)
            {
                _depthCopySource =
                    "RawDepthHistory unavailable (" + historyDiagnostic + ")";
                FailClosedFlirDepth(
                    "camera depth unavailable: " + historyDiagnostic);
                return;
            }

            int depthSourceId = depthSource.GetInstanceID();
            if (_depthSourceIdentity.Length == 0 ||
                depthSourceId != _depthSourceCacheId ||
                !string.Equals(
                    _depthSourceCacheTag,
                    sourceTag,
                    StringComparison.Ordinal))
            {
                _depthSourceCacheId = depthSourceId;
                _depthSourceCacheTag = sourceTag;
                _depthCopySource = sourceTag + ":" +
                    (string.IsNullOrEmpty(depthSource.name)
                        ? "(unnamed)"
                        : depthSource.name);
                _depthCopySourceFormat =
                    depthSource.format +
                    " gfx=" + depthSource.graphicsFormat +
                    " depth=" + depthSource.depth +
                    " depthStencil=" + depthSource.depthStencilFormat +
                    " " + depthSource.width + "x" + depthSource.height;
                string sourceIdentity =
                    sourceTag + "|" +
                    depthSource.name + "|" +
                    depthSource.format + "|" +
                    depthSource.graphicsFormat + "|" +
                    depthSource.depthStencilFormat + "|" +
                    depthSource.width + "x" + depthSource.height;
                if (!string.Equals(
                        _depthSourceIdentity,
                        sourceIdentity,
                        StringComparison.Ordinal))
                {
                    _depthSourceIdentity = sourceIdentity;
                    ResetDepthVerification("depth source changed");
                }
            }

            RenderTexture previousActive = RenderTexture.active;
            try
            {
                _depthCopyCommand.Clear();
                // A depth-only RenderTexture is not a color texture.
                // RenderTextureSubElement.Depth only selects the depth
                // attachment of a color RT, so it sampled Unity's gray
                // default on the depth-only _CameraDepthTexture.
                bool hasDepthPlane =
                    depthSource.depth > 0 ||
                    depthSource.format == RenderTextureFormat.Depth;
                if (hasDepthPlane)
                {
                    _depthCopyCommand.SetGlobalTexture(
                        DepthSourceId,
                        new RenderTargetIdentifier(
                            depthSource.depthBuffer));
                }
                else
                {
                    // R32F copy-depth source: a color texture with no
                    // depth attachment. The depth-declared shader reads
                    // its R channel directly.
                    _depthCopyCommand.SetGlobalTexture(
                        DepthSourceId,
                        new RenderTargetIdentifier(depthSource));
                }

                // Force a point-sampled copy; filtering reversed-Z depth
                // between mismatched sizes would fabricate bogus mid-air
                // depths around silhouettes.
                FilterMode previousDepthFilter = depthSource.filterMode;
                if (previousDepthFilter != FilterMode.Point)
                {
                    depthSource.filterMode = FilterMode.Point;
                }

                try
                {
                    _depthCopyCommand.Blit(
                        Texture2D.whiteTexture,
                        _flirRig.DepthTexture,
                        _depthCopyMaterial);
                    // Execute immediately. The source is a mod-owned persistent
                    // history texture (or legacy global), and the copy must land
                    // before the next feed frame reuses the history buffer.
                    Graphics.ExecuteCommandBuffer(_depthCopyCommand);
                }
                finally
                {
                    if (depthSource != null &&
                        depthSource.filterMode != previousDepthFilter)
                    {
                        depthSource.filterMode = previousDepthFilter;
                    }
                }

                _depthCopyCommand.Clear();
                _depthCopySucceeded = true;
                _flirDepthValid =
                    _depthVerified && !_depthReadbackInvalid;
                _depthCopyFailureReason = _flirDepthValid
                    ? "none"
                    : (_depthVerified
                        ? "constant depth readback"
                        : "depth not verified");
            }
            catch (Exception exception)
            {
                _depthCopyCommand.Clear();
                FailClosedFlirDepth(exception.Message);
                return;
            }
            finally
            {
                _depthCopyCommand.Clear();
                try
                {
                    if (RenderTexture.active != previousActive)
                    {
                        RenderTexture.active = previousActive;
                    }
                }
                catch
                {
                }
            }

            Camera depthCamera = _flirRig.Camera;
            float near = depthCamera != null
                ? Mathf.Max(0.01f, depthCamera.nearClipPlane)
                : 0.1f;
            float far = depthCamera != null
                ? Mathf.Max(near + 1f, depthCamera.farClipPlane)
                : 10000f;
            bool reversed = SystemInfo.usesReversedZBuffer;
            float z = reversed
                ? 1f / near - 1f / far
                : 1f / far - 1f / near;
            float w = reversed ? 1f / far : 1f / near;
            _sceneZBufferParams = new Vector4(0f, 0f, z, w);

            if (_flirDepthValid)
            {
                MaskDepthPrefill.SetSceneDepth(
                    _flirRig.DepthTexture);
                Shader.SetGlobalTexture(
                    PilotVisionGlobals.SceneDepth,
                    _flirRig.DepthTexture);
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.SceneDepthValid,
                    1f);
                Shader.SetGlobalVector(
                    PilotVisionGlobals.SceneZBufferParams,
                    _sceneZBufferParams);
            }
            else
            {
                MaskDepthPrefill.SetSceneDepth(null);
                Shader.SetGlobalTexture(
                    PilotVisionGlobals.SceneDepth,
                    Texture2D.blackTexture);
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.SceneDepthValid,
                    0f);
                Shader.SetGlobalVector(
                    PilotVisionGlobals.SceneZBufferParams,
                    Vector4.zero);
                ClearFireMaskGlobals();
            }

            RequestDepthReadback();
        }

        private void ResetDepthVerification(string reason)
        {
            _depthVerified = false;
            _depthReadbackInvalid = false;
            _depthInvalidReadbackStreak = 0;
            _depthReadbackPending = false;
            _depthReadbackRequestedTime = 0f;
            _depthReadbackTime = 0f;
            _depthReadbackCenter = 0f;
            _depthReadbackMin = 0f;
            _depthReadbackMax = 0f;
            _depthReadbackMean = 0f;
            _depthReadbackStdDev = 0f;
            _depthReadbackWidth = 0;
            _depthReadbackHeight = 0;
            _depthReadbackTextureInstanceAtRequest = 0;
            _depthReadbackGeneration++;
            _depthReadbackGenerationAtRequest = 0;
            _depthCopyWarned = false;
            _flirDepthValid = false;
            _depthCopyFailureReason = reason;
        }

        private void FailClosedFlirDepth(string reason)
        {
            _depthCopySucceeded = false;
            _depthVerified = false;
            _flirDepthValid = false;
            _depthCopyFailureReason = reason;
            MaskDepthPrefill.SetSceneDepth(null);
            Shader.SetGlobalTexture(
                PilotVisionGlobals.SceneDepth,
                Texture2D.blackTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SceneDepthValid,
                0f);
            Shader.SetGlobalVector(
                PilotVisionGlobals.SceneZBufferParams,
                Vector4.zero);
            ClearFireMaskGlobals();
            if (!_depthCopyWarned)
            {
                _depthCopyWarned = true;
                Logger.LogWarning(
                    "FLIR depth is invalid; thermal masks are fail-closed: " +
                    reason +
                    " source=" + _depthCopySource +
                    " format=" + _depthCopySourceFormat);
            }
        }

        private void RequestDepthReadback()
        {
            if (_flirRig == null || _flirRig.DepthTexture == null)
            {
                return;
            }

            if (!SystemInfo.supportsAsyncGPUReadback)
            {
                if (!_depthReadbackUnsupportedLogged)
                {
                    _depthReadbackUnsupportedLogged = true;
                    FailClosedFlirDepth(
                        "async GPU readback unsupported");
                }

                return;
            }

            if (_depthReadbackPending)
            {
                if (Time.unscaledTime - _depthReadbackPendingSince <= 3f)
                {
                    return;
                }

                _depthReadbackPending = false;
                _depthReadbackErrorCount++;
                _depthReadbackGeneration++;
                FailClosedFlirDepth("depth readback timeout");
                return;
            }

            if (Time.unscaledTime - _depthReadbackRequestedTime < 10f)
            {
                return;
            }

            RenderTexture depthTexture = _flirRig.DepthTexture;
            int width = depthTexture.width;
            int height = depthTexture.height;
            if (width < 8 || height < 8)
            {
                return;
            }

            _depthReadbackWidth = width;
            _depthReadbackHeight = height;
            _depthReadbackTextureInstanceAtRequest =
                depthTexture.GetInstanceID();
            _depthReadbackPending = true;
            _depthReadbackPendingSince = Time.unscaledTime;
            _depthReadbackRequestedTime = Time.unscaledTime;
            _depthReadbackGenerationAtRequest =
                _depthReadbackGeneration;
            try
            {
                AsyncGPUReadback.Request(
                    depthTexture,
                    0,
                    TextureFormat.RFloat,
                    OnDepthReadback);
            }
            catch (Exception exception)
            {
                _depthReadbackPending = false;
                _depthReadbackErrorCount++;
                _depthReadbackGeneration++;
                FailClosedFlirDepth(
                    "depth readback request failed: " + exception.Message);
            }
        }

        private void OnDepthReadback(
            AsyncGPUReadbackRequest request)
        {
            if (_depthReadbackGenerationAtRequest !=
                _depthReadbackGeneration)
            {
                return;
            }

            _depthReadbackPending = false;
            if (!_sessionActive ||
                _flirRig == null ||
                _flirRig.DepthTexture == null ||
                _flirRig.DepthTexture.GetInstanceID() !=
                    _depthReadbackTextureInstanceAtRequest)
            {
                return;
            }

            try
            {
                HandleDepthReadback(request);
            }
            catch (Exception exception)
            {
                _depthReadbackErrorCount++;
                _depthReadbackGeneration++;
                FailClosedFlirDepth(
                    "depth readback exception: " + exception.Message);
            }
        }

        private float SceneEyeDepthFromRaw(float raw)
        {
            float denominator =
                _sceneZBufferParams.z * raw + _sceneZBufferParams.w;
            if (Mathf.Abs(denominator) < 1e-12f)
            {
                return float.PositiveInfinity;
            }

            return 1f / denominator;
        }

        private void HandleDepthReadback(
            AsyncGPUReadbackRequest request)
        {
            if (request.hasError)
            {
                _depthReadbackErrorCount++;
                _depthReadbackGeneration++;
                FailClosedFlirDepth("depth readback request error");
                return;
            }

            Unity.Collections.NativeArray<float> data =
                request.GetData<float>();
            int width = _depthReadbackWidth;
            int height = _depthReadbackHeight;
            if (width < 1 || height < 1 ||
                data.Length < width * height)
            {
                _depthReadbackErrorCount++;
                _depthReadbackGeneration++;
                FailClosedFlirDepth("depth readback size mismatch");
                return;
            }

            int stride = Mathf.Max(1, data.Length / 60000);
            int count = 0;
            float min = float.PositiveInfinity;
            float max = float.NegativeInfinity;
            double sum = 0.0;
            double sumSquares = 0.0;
            bool nonFinite = false;
            bool outOfRange = false;
            for (int i = 0; i < data.Length; i += stride)
            {
                float value = data[i];
                if (float.IsNaN(value) || float.IsInfinity(value))
                {
                    nonFinite = true;
                    continue;
                }

                if (value < -0.001f || value > 1.001f)
                {
                    outOfRange = true;
                }

                min = Mathf.Min(min, value);
                max = Mathf.Max(max, value);
                sum += value;
                sumSquares += (double)value * value;
                count++;
            }

            float center = data[(height / 2) * width + (width / 2)];
            if (float.IsNaN(center) || float.IsInfinity(center))
            {
                nonFinite = true;
            }
            else if (center < -0.001f || center > 1.001f)
            {
                outOfRange = true;
            }

            _depthReadbackCenter = center;
            _depthReadbackMin = count > 0 ? min : 0f;
            _depthReadbackMax = count > 0 ? max : 0f;
            _depthReadbackMean = count > 0
                ? (float)(sum / count)
                : 0f;
            float variance = count > 0
                ? Mathf.Max(
                    0f,
                    (float)(sumSquares / count) -
                    _depthReadbackMean * _depthReadbackMean)
                : 0f;
            _depthReadbackStdDev = Mathf.Sqrt(variance);
            float range = count > 0 ? max - min : 0f;
            float eyeMin = count > 0
                ? SceneEyeDepthFromRaw(min)
                : float.PositiveInfinity;
            float eyeMax = count > 0
                ? SceneEyeDepthFromRaw(max)
                : float.NegativeInfinity;
            float eyeRange = count > 0
                ? Mathf.Abs(eyeMax - eyeMin)
                : 0f;
            bool allSky = count > 0 &&
                max <= 0.0005f &&
                min >= -0.0001f;
            bool defaultGray =
                Mathf.Abs(_depthReadbackMean - 0.2158203f) < 0.0005f &&
                range < 0.00001f;
            // Reversed-Z depth compresses distant ranges to tiny raw
            // deltas, so compare reconstructed eye-depth range instead of
            // raw range. A uniform sky/far buffer is valid depth, not a
            // failed readback; default gray and truly constant non-sky
            // buffers are still rejected.
            bool constant =
                count == 0 ||
                (!allSky &&
                 (range <= 1e-12f ||
                  float.IsNaN(eyeRange) ||
                  float.IsInfinity(eyeRange) ||
                  eyeRange < 0.01f));
            bool invalidNow =
                nonFinite ||
                outOfRange ||
                defaultGray ||
                constant;
            _depthInvalidReadbackStreak = invalidNow
                ? _depthInvalidReadbackStreak + 1
                : 0;
            _depthReadbackInvalid =
                invalidNow &&
                (_depthInvalidReadbackStreak >= 2 || !_depthVerified);
            _depthReadbackTime = Time.unscaledTime;

            if (_depthReadbackInvalid)
            {
                _depthVerified = false;
                _flirDepthValid = false;
                _depthCopyFailureReason =
                    "constant/invalid depth readback";
                MaskDepthPrefill.SetSceneDepth(null);
                Shader.SetGlobalTexture(
                    PilotVisionGlobals.SceneDepth,
                    Texture2D.blackTexture);
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.SceneDepthValid,
                    0f);
                Shader.SetGlobalVector(
                    PilotVisionGlobals.SceneZBufferParams,
                    Vector4.zero);
                ClearFireMaskGlobals();
                if (!_depthCopyWarned)
                {
                    _depthCopyWarned = true;
                    Logger.LogWarning(
                        "FLIR depth readback is invalid (constant/default " +
                        "gray/out-of-range); thermal masks are fail-closed. source=" +
                        _depthCopySource +
                        " format=" + _depthCopySourceFormat +
                        " center=" + _depthReadbackCenter.ToString("0.000000") +
                        " min=" + _depthReadbackMin.ToString("0.000000") +
                        " max=" + _depthReadbackMax.ToString("0.000000") +
                        " mean=" + _depthReadbackMean.ToString("0.000000") +
                        " std=" + _depthReadbackStdDev.ToString("0.000000"));
                }
            }
            else
            {
                _depthVerified = true;
                _flirDepthValid = true;
                _depthCopyFailureReason = "none";
                MaskDepthPrefill.SetSceneDepth(
                    _flirRig.DepthTexture);
                Shader.SetGlobalVector(
                    PilotVisionGlobals.SceneZBufferParams,
                    _sceneZBufferParams);
                Shader.SetGlobalTexture(
                    PilotVisionGlobals.SceneDepth,
                    _flirRig.DepthTexture);
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.SceneDepthValid,
                    1f);
                if (_depthCopyWarned)
                {
                    _depthCopyWarned = false;
                    Logger.LogInfo(
                        "FLIR depth readback recovered; thermal masks are " +
                        "enabled again. source=" + _depthCopySource +
                        " format=" + _depthCopySourceFormat +
                        " center=" + _depthReadbackCenter.ToString("0.000000") +
                        " min=" + _depthReadbackMin.ToString("0.000000") +
                        " max=" + _depthReadbackMax.ToString("0.000000") +
                        " mean=" + _depthReadbackMean.ToString("0.000000") +
                        " std=" + _depthReadbackStdDev.ToString("0.000000"));
                }
            }
        }

        private void LateUpdate()
        {
            EnsureWindowGeometryMigration();
            EnsureHmdFovMigration();
            UpdateModeFromConfig();

            bool isCockpit = IsLocalCockpitView(out Aircraft aircraft);
            TickBoot(isCockpit, aircraft);
            if (!isCockpit || aircraft == null)
            {
                _flirBlend = 0f;
                _startupTimer = 0f;
                _startupEffectActive = false;
                _previousWantFlir = false;
                _standaloneBootActive = false;
                StopFlirSession();
                ResetZoom();
                UpdateHmdVisibility(0f);
                ApplyGlobals(0f);
                return;
            }

            if (_profileAircraft != aircraft)
            {
                StopFlirSession();
                _profileAircraft = aircraft;
                _startupPlayed = false;
                UpdateAircraftProfile(aircraft);
            }


            bool wantFlir =
                _currentMode != SeeThroughMode.Off &&
                _enableFlirTint.Value &&
                _feedShader != null;

            if (wantFlir && _feedShader == null && !_shaderMissingLogged)
            {
                _shaderMissingLogged = true;
                Logger.LogError("Vision feed is unavailable because the feed shader did not load.");
            }

            float duration = Mathf.Max(_fadeDuration.Value, 0.001f);
            float deltaTime = Time.unscaledDeltaTime;
            bool gameBootDriven =
                _useGameHmdBoot.Value &&
                _hmdBootSync != null &&
                (_hmdBootSync.Active || _hmdBootSync.PreBootSuppressed);

            if (gameBootDriven &&
                (_startupEffectActive || _standaloneBootActive))
            {
                // The game boot owns the HMD reveal; do not layer the
                // legacy startup effect underneath it.
                _startupEffectActive = false;
                _startupDelayRemaining = 0f;
                _startupProgress = 1f;
                _startupOpacity = 1f;
                _standaloneBootActive = false;
                if (wantFlir)
                {
                    _flirBlend = 1f;
                }
            }

            if (wantFlir != _previousWantFlir)
            {
                _previousWantFlir = wantFlir;
                _startupEffectActive = false;
                _startupTimer = 0f;
                _startupDelayRemaining = 0f;
                _startupProgress = 0f;
                _startupOpacity = 1f;

                if (wantFlir)
                {
                    ApplyStartupProfile(_profileUnitName);
                    bool useGameBoot = _useGameHmdBoot.Value &&
                                       _hmdBootSync != null;
                    if (gameBootDriven)
                    {
                        _startupPlayed = true;
                        _startupProgress = 1f;
                        _startupOpacity = 1f;
                        _flirBlend = 1f;
                    }
                    else if (useGameBoot &&
                             _hmdBootFallback.Value == HmdBootFallback.StandaloneBoot)
                    {
                        _startupPlayed = true;
                        _startupProgress = 1f;
                        _startupOpacity = 1f;
                        _flirBlend = 1f;
                        StartStandaloneBoot();
                    }
                    else if (useGameBoot &&
                             _hmdBootFallback.Value == HmdBootFallback.Off)
                    {
                        _startupPlayed = true;
                        _startupProgress = 1f;
                        _startupOpacity = 1f;
                        _flirBlend = 1f;
                    }
                    else
                    {
                        bool playStartup =
                            _startupReplayMode.Value == StartupReplayMode.EveryEntry ||
                            !_startupPlayed;

                        if (playStartup &&
                            _activeStartupEffect != StartupEffect.Instant)
                        {
                            _startupPlayed = true;
                            _startupDelayRemaining = _activeStartupDelay;
                            float effectDuration =
                                _activeStartupEffect == StartupEffect.Fade
                                    ? duration
                                    : Mathf.Max(0.1f, _activeStartupDuration);
                            _startupTimer = effectDuration;
                            _startupEffectActive = true;
                            _flirBlend = 0f;
                        }
                        else
                        {
                            _flirBlend = 1f;
                        }
                    }
                }
                else if (_activeStartupEffect == StartupEffect.Instant)
                {
                    _flirBlend = 0f;
                }
            }

            if (wantFlir)
            {
                if (gameBootDriven)
                {
                    _startupEffectActive = false;
                    _startupDelayRemaining = 0f;
                    _startupProgress = 1f;
                    _startupOpacity = 1f;
                    _flirBlend = 1f;
                }
                else if (_standaloneBootActive)
                {
                    _startupEffectActive = false;
                    _startupDelayRemaining = 0f;
                    _startupProgress = 1f;
                    _startupOpacity = 1f;
                    _flirBlend = 1f;
                }
                else if (_startupDelayRemaining > 0f)
                {
                    _startupDelayRemaining = Mathf.Max(
                        0f,
                        _startupDelayRemaining - deltaTime);
                    _flirBlend = 0f;
                    _startupOpacity = 1f;
                }
                else if (_startupEffectActive)
                {
                    _startupTimer = Mathf.Max(0f, _startupTimer - deltaTime);
                    float effectDuration =
                        _activeStartupEffect == StartupEffect.Fade
                            ? duration
                            : Mathf.Max(0.1f, _activeStartupDuration);
                    float t = 1f - Mathf.Clamp01(_startupTimer / effectDuration);
                    t = EvaluateStartupCurve(t);
                    _startupProgress = t;

                    switch (_activeStartupEffect)
                    {
                        case StartupEffect.Fade:
                            _flirBlend = t;
                            _startupOpacity = 1f;
                            break;

                        case StartupEffect.PixelFade:
                            _flirBlend = 1f;
                            _startupOpacity = 1f;
                            break;

                        case StartupEffect.FadeAndPixel:
                            _flirBlend = t;
                            _startupOpacity = StartupOpacityAt(t);
                            break;

                        case StartupEffect.Flicker:
                        case StartupEffect.FlickerPixel:
                            _flirBlend = 1f;
                            _startupFlickerPhase +=
                                deltaTime *
                                Mathf.Max(_activeStartupFlickerRate, 1f) *
                                Mathf.PI * 2f;
                            float flicker = 0.5f +
                                            0.5f *
                                            Mathf.Sin(_startupFlickerPhase);
                            _startupOpacity = Mathf.Clamp01(
                                1f -
                                _activeStartupFlickerIntensity *
                                flicker *
                                (1f - t));
                            break;

                        case StartupEffect.Scanline:
                        case StartupEffect.Iris:
                        case StartupEffect.Wipe:
                        case StartupEffect.Glitch:
                        case StartupEffect.CRT:
                        case StartupEffect.Blinds:
                        case StartupEffect.StaticNoise:
                        case StartupEffect.RadialSweep:
                        case StartupEffect.SpiralReveal:
                        case StartupEffect.MosaicDissolve:
                        case StartupEffect.ScanSweep:
                        case StartupEffect.Hologram:
                        case StartupEffect.BlockWipe:
                        case StartupEffect.BlindsStatic:
                        case StartupEffect.ScanlinePixel:
                            _flirBlend = 1f;
                            _startupOpacity = 1f;
                            break;

                        default:
                            _flirBlend = 1f;
                            _startupOpacity = 1f;
                            break;
                    }

                    if (_startupTimer <= 0f)
                    {
                        _startupEffectActive = false;
                        _startupProgress = 1f;
                        _startupOpacity = 1f;
                        _flirBlend = 1f;
                    }
                }
                else
                {
                    _flirBlend = 1f;
                    _startupOpacity = 1f;
                }
            }
            else
            {
                _startupEffectActive = false;
                _startupDelayRemaining = 0f;
                _startupProgress = 0f;
                _startupOpacity = 1f;
                if (_activeStartupEffect == StartupEffect.Instant)
                {
                    _flirBlend = 0f;
                }
                else
                {
                    _flirBlend = Mathf.MoveTowards(
                        _flirBlend,
                        0f,
                        deltaTime / duration);
                }
            }

            UpdateHmdVisibility(_flirBlend);

            if (wantFlir && _flirBlend > 0.001f)
            {
                if (!_sessionActive)
                {
                    StartFlirSession(aircraft);
                }
            }

            if (_sessionActive)
            {
                UpdateFlir(aircraft, wantFlir);
            }

            if (_flirBlend <= 0.001f && !wantFlir)
            {
                StopFlirSession();
                ResetZoom();
                UpdateHmdVisibility(0f);
            }

            ApplyGlobals(_flirBlend);
        }

        private void TickBoot(bool isCockpit, Aircraft aircraft)
        {
            if (_hmdBootSync != null)
            {
                _hmdBootSync.Tick(isCockpit, aircraft);
            }

            bool gameEnabled = _useGameHmdBoot.Value && _hmdBootSync != null;
            bool gamePre = gameEnabled && _hmdBootSync.PreBootSuppressed;
            bool gameActive = gameEnabled && _hmdBootSync.Active;
            if (gamePre && _standaloneBootActive)
            {
                _standaloneBootActive = false;
            }

            if (_standaloneBootActive)
            {
                float dt = Time.deltaTime;
                if (dt > 0f)
                {
                    _standaloneBootElapsed = Mathf.Min(
                        _standaloneBootDuration,
                        _standaloneBootElapsed + dt);
                }

                _standaloneBootState = HmdBootTimeline.Evaluate(
                    _standaloneBootElapsed,
                    HmdBootTimeline.DefaultInitialDelay,
                    HmdBootTimeline.DefaultLadder,
                    HmdBootTimeline.DefaultTape,
                    HmdBootTimeline.DefaultIndex,
                    HmdBootTimeline.DefaultZoom,
                    HmdBootTimeline.DefaultAppAnim,
                    HmdBootTimeline.DefaultHold,
                    HmdBootTimeline.DefaultAppCount,
                    0f,
                    false);
                if (_standaloneBootElapsed >= _standaloneBootDuration - 0.0001f)
                {
                    _standaloneBootActive = false;
                    _standaloneBootState = default(HmdBootVisualState);
                }
            }

            _bootHidden = gamePre;
            _bootActiveCached = gameActive || _standaloneBootActive;
            if (gameActive && !_gameBootWasActive)
            {
                RecordTesterLog(
                    "Game HMD boot active (" +
                    (_hmdBootSync.Source ?? "poll") + "): " +
                    _hmdBootSync.AppCount + " apps.");
            }

            if (_gameBootWasActive && !gameActive)
            {
                _lastBootCompleteTime = Time.unscaledTime;
                RecordTesterLog("Game HMD boot finished.");
                ShowNotification("HMD ONLINE");
            }

            _gameBootWasActive = gameActive;
        }

        private void StartStandaloneBoot()
        {
            _standaloneBootActive = true;
            _standaloneBootElapsed = 0f;
            _standaloneBootDuration =
                HmdBootTimeline.DefaultInitialDelay +
                HmdBootTimeline.DefaultLadder +
                HmdBootTimeline.DefaultTape +
                HmdBootTimeline.DefaultIndex +
                HmdBootTimeline.DefaultZoom +
                HmdBootTimeline.DefaultAppAnim * HmdBootTimeline.DefaultAppCount +
                HmdBootTimeline.DefaultHold;
            _standaloneBootState = HmdBootTimeline.Evaluate(
                0f,
                HmdBootTimeline.DefaultInitialDelay,
                HmdBootTimeline.DefaultLadder,
                HmdBootTimeline.DefaultTape,
                HmdBootTimeline.DefaultIndex,
                HmdBootTimeline.DefaultZoom,
                HmdBootTimeline.DefaultAppAnim,
                HmdBootTimeline.DefaultHold,
                HmdBootTimeline.DefaultAppCount,
                0f,
                false);
            RecordTesterLog("Standalone HMD boot started.");
        }

        private bool TryGetBootState(out HmdBootVisualState state)
        {
            if (_useGameHmdBoot.Value &&
                _hmdBootSync != null &&
                _hmdBootSync.Active)
            {
                state = _hmdBootSync.State;
                return true;
            }

            if (_standaloneBootActive)
            {
                state = _standaloneBootState;
                return true;
            }

            state = default(HmdBootVisualState);
            return false;
        }

        private bool IsBootHidingHud()
        {
            return _bootHidden || _bootActiveCached;
        }

        private void HandleToggleKey()
        {
            bool pressed;
            try
            {
                pressed = _toggleKey.Value.IsDown();
            }
            catch (Exception exception)
            {
                if (!_shortcutErrorLogged)
                {
                    _shortcutErrorLogged = true;
                    Logger.LogWarning("Unable to read the toggle key: " + exception.Message);
                }

                return;
            }

            pressed = pressed ||
                      (_hotas != null && _hotas.WasPressed(HotasAction.ToggleFlir));
            if (!pressed ||
                InputFieldChecker.InsideInputField ||
                (_settingsWindow != null && _settingsWindow.IsOpen))
            {
                return;
            }

            SetVisionMode(
                ModeNames.Next(_currentMode),
                "cycle key");
        }

        private void HandleVisionModeKeys()
        {
            if (InputFieldChecker.InsideInputField ||
                (_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen))
            {
                return;
            }

            if (_cctvModeKey != null &&
                ShortcutDown(_cctvModeKey.Value))
            {
                SetVisionMode(SeeThroughMode.CCTV, "CCTV key");
            }

            if (_lightAmpModeKey != null &&
                ShortcutDown(_lightAmpModeKey.Value))
            {
                SetVisionMode(SeeThroughMode.LightAmp, "Light Amp key");
            }
        }


        private void SetVisionMode(
            SeeThroughMode mode,
            string source)
        {

            _currentMode = mode;
            if (mode != SeeThroughMode.Off)
            {
                _lastVisionMode = mode;
            }

            _mode.Value = mode;
            ResetLightAmpExposure();
            ResetAutoExposureRuntime();
            _nextExposureUpdate = 0f;
            switch (mode)
            {
                case SeeThroughMode.LightAmp:
                    _visionStatus = "LIGHT AMP: waiting";
                    break;
                case SeeThroughMode.CCTV:
                    _visionStatus = "CCTV";
                    break;
                case SeeThroughMode.FLIR:
                    _visionStatus = "FLIR";
                    break;
                default:
                    _visionStatus = "OFF";
                    break;
            }

            ShowNotification(ModeNames.Notification(mode));
            RecordTesterLog(
                "Vision mode: " + ModeNames.DisplayName(mode) +
                " (" + source + ")");
            Logger.LogInfo(
                "Vision mode: " + ModeNames.DisplayName(mode) +
                " (" + source + ")");
            Config.Save();
        }

        private void UpdateModeFromConfig()
        {
            if (_mode.Value == _currentMode)
            {
                return;
            }

            _currentMode = _mode.Value;

            if (_currentMode != SeeThroughMode.Off)
            {
                _lastVisionMode = _currentMode;
            }

            ResetLightAmpExposure();
            ResetAutoExposureRuntime();
            _nextExposureUpdate = 0f;
            switch (_currentMode)
            {
                case SeeThroughMode.LightAmp:
                    _visionStatus = "LIGHT AMP: waiting";
                    break;
                case SeeThroughMode.CCTV:
                    _visionStatus = "CCTV";
                    break;
                case SeeThroughMode.FLIR:
                    _visionStatus = "FLIR";
                    break;
                default:
                    _visionStatus = "OFF";
                    break;
            }

            ShowNotification(ModeNames.Notification(_currentMode));
            RecordTesterLog(
                "Vision mode from config: " +
                ModeNames.DisplayName(_currentMode));
            Logger.LogInfo(
                "Vision mode from config: " +
                ModeNames.DisplayName(_currentMode));
        }

        private void UpdateAircraftProfile(Aircraft aircraft)
        {
            if (aircraft == null)
            {
                return;
            }

            string unitName = aircraft.definition != null
                ? aircraft.definition.unitName
                : aircraft.unitName;
            _profileUnitName = unitName ?? string.Empty;

            ApplyZoomProfile(unitName);
            ApplyStartupProfile(unitName);

            _zoom = 1f;
            _zoomTarget = 1f;

            Logger.LogInfo(
                "FLIR profile: aircraft='" + (unitName ?? "unknown") +
                "' pod=" + _isPodAircraft +
                " maxZoom=" + _maxZoom.ToString("0.0") +
                " resolutionScale=" + _resolutionScale.ToString("0.00") +
                " pixelation=" + _digitalZoomPixelation +
                " pixelStart=" + _pixelationStartZoom.ToString("0.0") +
                " startup=" + _activeStartupEffect +
                " startupDuration=" + _activeStartupDuration.ToString("0.00"));
        }

        private void ApplyZoomProfile(string unitName)
        {
            bool pod = IsPodAircraft(unitName);
            _isPodAircraft = pod;
            _maxZoom = pod ? _podMaxZoom.Value : _standardMaxZoom.Value;
            _resolutionScale = pod
                ? _podResolutionScale.Value
                : _standardResolutionScale.Value;
            _activeFilterMode = pod ||
                                _standardFilterMode.Value == FlirFilterMode.Bilinear
                ? FlirFilterMode.Bilinear
                : FlirFilterMode.Point;
            _digitalZoomPixelation = pod
                ? _podDigitalZoomPixelation.Value
                : _standardDigitalZoomPixelation.Value;
            _maxZoomPixelScale = pod
                ? _podMaxZoomPixelScale.Value
                : _standardMaxZoomPixelScale.Value;
            _pixelationStartZoom = pod
                ? _podPixelationStartZoom.Value
                : _standardPixelationStartZoom.Value;
            _activeZoomCurve = _zoomCurve.Value;

            ZoomAircraftProfile profile = _profiles != null
                ? _profiles.FindZoom(unitName)
                : null;
            if (profile == null)
            {
                return;
            }

            _maxZoom = Mathf.Clamp(profile.MaxZoom, 1f, 60f);
            _resolutionScale = Mathf.Clamp(profile.ResolutionScale, 0.1f, 1f);
            _activeFilterMode = profile.FilterMode;
            _digitalZoomPixelation = profile.DigitalZoomPixelation;
            _maxZoomPixelScale = Mathf.Clamp(profile.MaxZoomPixelScale, 0.01f, 0.3f);
            _pixelationStartZoom = Mathf.Clamp(
                profile.PixelationStartZoom,
                1f,
                Mathf.Max(1f, _maxZoom));
            _activeZoomCurve = profile.Curve;
        }

        private void ApplyStartupProfile(string unitName)
        {
            _activeStartupEffect = StartupEffectCatalog.Normalize(
                _startupEffect.Value);
            _activeStartupDuration = _startupDuration.Value;
            _activeStartupPixelScale = _startupPixelScale.Value;
            _activeStartupDelay = _startupDelay.Value;
            _activeStartupCurve = _startupCurve.Value;
            _activeStartupDirection = _startupDirection.Value;
            _activeStartupRevealSoftness = _startupRevealSoftness.Value;
            _activeStartupBandCount = _startupBandCount.Value;
            _activeStartupLineThickness = _startupLineThickness.Value;
            _activeStartupLineBrightness = _startupLineBrightness.Value;
            _activeStartupCenter = new Vector2(
                _startupIrisCenterX.Value,
                _startupIrisCenterY.Value);
            _activeStartupGlitchIntensity = _startupGlitchIntensity.Value;
            _activeStartupGlitchFrequency = _startupGlitchFrequency.Value;
            _activeStartupBeamHeight = _startupBeamHeight.Value;
            _activeStartupBeamBrightness = _startupBeamBrightness.Value;
            _activeStartupOpacityFade = _startupOpacityFade.Value;
            _activeStartupMinOpacity = _startupMinOpacity.Value;
            _activeStartupFlickerIntensity = _startupFlickerIntensity.Value;
            _activeStartupFlickerRate = _startupFlickerRate.Value;

            StartupAircraftProfile profile = _profiles != null
                ? _profiles.FindStartup(unitName)
                : null;
            if (profile == null)
            {
                return;
            }

            _activeStartupEffect = StartupEffectCatalog.Normalize(
                profile.Effect);
            _activeStartupDuration = Mathf.Clamp(
                profile.Duration,
                0.1f,
                10f);
            _activeStartupPixelScale = Mathf.Clamp(
                profile.PixelScale,
                0.005f,
                1f);
            _activeStartupCurve = profile.Curve;
        }

        private void ReplayStartupEffect()
        {
            if (!_sessionActive || _flirBlend <= 0.001f)
            {
                _startupPlayed = false;
                RecordTesterLog(
                    "Startup replay queued for the next FLIR entry.");
                return;
            }

            ApplyStartupProfile(_profileUnitName);
            if (_activeStartupEffect == StartupEffect.Instant)
            {
                RecordTesterLog("Startup replay skipped: effect is Instant.");
                return;
            }

            float duration = _activeStartupEffect == StartupEffect.Fade
                ? Mathf.Max(_fadeDuration.Value, 0.1f)
                : Mathf.Max(_activeStartupDuration, 0.1f);
            _startupDelayRemaining = _activeStartupDelay;
            _startupTimer = duration;
            _startupEffectActive = true;
            _startupProgress = 0f;
            _startupOpacity = 1f;
            _startupFlickerPhase = 0f;
            _flirBlend = _activeStartupEffect == StartupEffect.Fade
                ? 0f
                : 1f;
            _startupPlayed = true;
            RecordTesterLog(
                "Startup effect replayed: " + _activeStartupEffect +
                " duration=" + duration.ToString("0.00"));
        }


        private void StartFlirSession(Aircraft aircraft)
        {
            MaskDepthPrefill.ResetSessionFailures();
            ResetDepthVerification("session started");
            _depthSourceIdentity = string.Empty;
            _depthSourceCacheId = 0;
            _depthSourceCacheTag = string.Empty;
            ResetExplosionState("start-session");
            NovrCompatibility.Refresh();
            _vrHudCamera = null;
            _vrHudLayer = -1;
            if (_vrCompatibility != null &&
                _vrCompatibility.Value)
            {
                _vrHudCamera = NovrCompatibility.HudCamera;
                _vrHudLayer = NovrCompatibility.HudLayer;
            }

            Camera mainCamera = FindMainCamera();
            if (mainCamera == null)
            {
                return;
            }

            if (_vrHudCamera != null)
            {
                NovrCompatibility.EnsureHudCameraInStack(
                    mainCamera,
                    _vrHudCamera);
            }

            Camera cockpitCamera = FindCockpitCamera(mainCamera);
            if (cockpitCamera == null && !_missingCockpitCameraLogged)
            {
                _missingCockpitCameraLogged = true;
                Logger.LogWarning(
                    "Cockpit overlay camera was not found; the FLIR feed cannot be composited behind the panel.");
            }

            _mainCamera = mainCamera;
            _cockpitCamera = cockpitCamera;

            if (_colorGuard != null)
            {
                _colorGuard.Guard();
                ApplyColorGlobals();
            }

            if (_feedShader == null || !_feedShader.isSupported)
            {
                Logger.LogWarning("FLIR feed shader was invalid after reload; reloading the shader bundle.");
                ReloadShaderBundle();
            }

            _feedQuad.Ensure(mainCamera, _feedShader, OwnAircraftIsolation.FeedLayer);
            if (_feedShader != null)
            {
                _feedQuad.RecreateMaterial(_feedShader);
            }

            _flirRig.Ensure(mainCamera);
            _thermalMaskRenderer?.Ensure(
                _thermalBodyMaskShader != null
                    ? _thermalBodyMaskShader
                    : _targetMaskShader);
            _explosionMaskRenderer?.Ensure(_explosionMaskShader);
            _plumeRenderer?.Ensure(_plumeShader);

            if (_feedQuad.HasValidMaterial)
            {
                Logger.LogInfo("Feed material shader: " + _feedQuad.ShaderName);
            }
            else
            {
                Logger.LogError("Feed material shader is invalid after session start.");
            }

            _mainMaskOriginal = mainCamera.cullingMask;
            _cockpitMaskOriginal = cockpitCamera != null ? cockpitCamera.cullingMask : 0;
            _vrHudMainMaskWasSet =
                _vrHudLayer >= 0 &&
                (_mainMaskOriginal & (1 << _vrHudLayer)) != 0;
            _vrHudCockpitMaskWasSet =
                _vrHudLayer >= 0 &&
                (_cockpitMaskOriginal & (1 << _vrHudLayer)) != 0;
            _masksSaved = true;

            ApplyCameraMasks();

            _isolation.DisplayNameFilters =
                _cockpitDisplayFilters.Value;
            _isolation.Apply(
                aircraft,
                aircraft.cockpit != null ? aircraft.cockpit.transform : null,
                _mainMaskOriginal,
                _cockpitMaskOriginal,
                _cockpitOverlay.Value == CockpitOverlayMode.SeeThroughCanopy,
                _logRendererReport.Value,
                message => Logger.LogInfo(message));

            _isolationRefreshTimer = IsolationRefreshInterval;
            _appliedOverlayMode = _cockpitOverlay.Value;
            _nextContourRenderTime = 0f;
            _nextOutlineUpdateTime = 0f;
            _nextThermalMaskUpdate = 0f;
            _nextExposureUpdate = 0f;
            _thermalGlow?.Reset();
            _thermalGlowLogged = false;
            _thermalGlowNoCandidateLogged = false;
            _adaptiveScale = 1f;
            _adaptiveTimer = 0f;
            _adaptiveFrameAccum = 0f;
            _adaptiveFrames = 0;
            ResetAutoExposureRuntime();
            _sceneLumaEstimate = Mathf.Max(EstimateAmbientLuma(), 0.001f);
            _zoomHudLastChange = Time.unscaledTime;
            _zoomHudLastValue = _zoom;
            _sessionActive = true;
            _sessionFeedRenderStart = _feedRenderCount;
            _nextThermalGlowUpdate = 0f;
            _feedFrameMs = 12f;
            ExplosionEventHooks.Enabled = ShouldRunExplosionDirector();
            _globalsOffApplied = false;
            _lastUploadedPixelGridX = -1f;
            _lastUploadedPixelGridY = -1f;
            _thermalMaskUnitSet.Clear();
            SuppressNightVisionForFeed();

            Logger.LogInfo(
                "FLIR session started. main=" + CameraName(_mainCamera) +
                " cockpit=" + CameraName(_cockpitCamera) +
                " mainMask=" + _mainMaskOriginal +
                " cockpitMask=" + _cockpitMaskOriginal +
                " airframeLayer=" + OwnAircraftIsolation.CockpitExternalLayer +
                "/" + OwnAircraftIsolation.WorldOnlyLayer +
                " feedLayer=" + OwnAircraftIsolation.FeedLayer +
                " vrMain=" + CameraName(
                    NovrCompatibility.TrackedMainCamera) +
                " vrHud=" + CameraName(_vrHudCamera) +
                " vrHudLayer=" + _vrHudLayer +
                " vrDistance=" + _vrFeedDistance.Value.ToString("0"));
        }

        private void StopFlirSession()
        {
            if (!_sessionActive)
            {
                return;
            }

            GunfireFlirVisuals.EndFlirRender();
            ExplosionEventHooks.Enabled = false;
            _explosionDirectorActive = false;
            bool wasActive = _sessionActive;
            RestoreFlirFog();

            _feedQuad.SetVisible(false);
            _flirRig.SetEnabled(false);
#if STA_VULKAN
            _nextFeedRender = 0f;
#endif
            RemovePanelCamera();
            _isolation.Restore();
            MaskDepthPrefill.SetSceneDepth(null);
            ResetDepthVerification("session stopped");
            _depthSourceIdentity = string.Empty;
            _depthSourceCacheId = 0;
            _depthSourceCacheTag = string.Empty;
            _depthCopySucceeded = false;
            Shader.SetGlobalTexture(
                PilotVisionGlobals.SceneDepth,
                Texture2D.blackTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SceneDepthValid,
                0f);
            Shader.SetGlobalVector(
                PilotVisionGlobals.SceneZBufferParams,
                Vector4.zero);
            ClearGroundCoolingGlobals();
            RestoreThermalParticlesForFeed();
            RestoreExplosionForFeed();
            RestoreStorageTankForFeed();
            _insideSmoke = 0f;
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionInsideSmoke,
                0f);
            RestoreCameraMasks();
            _cockpitCamera = null;
            _outlineTracker.ResetSession();
            _targetContour?.ResetState();
            _thermalMaskRenderer?.SetActive(false);
            ClearFireMaskGlobals();
            if (wasActive)
            {
                ResetExplosionState("stop-session");
            }
            _thermalMaskUnits.Clear();
            _thermalMaskUnitSet.Clear();
            _lastUploadedPixelGridX = -1f;
            _lastUploadedPixelGridY = -1f;
            _nextThermalMaskUpdate = 0f;
            _thermalGlow?.Reset();
            _thermalGlowLogged = false;
            _thermalGlowNoCandidateLogged = false;
            RestoreNightVisionAfterFeed();

            _sessionActive = false;
            _isolationRefreshTimer = 0f;
            _nextContourRenderTime = 0f;
            _nextOutlineUpdateTime = 0f;
            _adaptiveScale = 1f;
            _adaptiveTimer = 0f;
            _adaptiveFrameAccum = 0f;
            _adaptiveFrames = 0;
            ResetAutoExposureRuntime();
            _autoExposureStatus = "OFF";
            ResetLightAmpExposure();
            _visionStatus = "OFF";
            _autoExposureDebugInfo = string.Empty;

            if (wasActive)
            {
                Logger.LogInfo("Vision feed session ended; camera masks and own-aircraft layers restored.");
            }
        }

        private void UpdateFlir(Aircraft aircraft, bool allowInput)
        {
            NovrCompatibility.Refresh();
            _vrHudCamera = null;
            _vrHudLayer = -1;
            if (_vrCompatibility != null &&
                _vrCompatibility.Value)
            {
                Camera tracked = NovrCompatibility.TrackedMainCamera;
                if (tracked != null &&
                    !ReferenceEquals(tracked, _mainCamera))
                {
                    Logger.LogInfo(
                        "VR main camera changed: " +
                        CameraName(_mainCamera) +
                        " -> " + tracked.name);
                    StopFlirSession();
                    StartFlirSession(aircraft);
                    return;
                }

                _vrHudCamera = NovrCompatibility.HudCamera;
                _vrHudLayer = NovrCompatibility.HudLayer;
                if (_vrHudCamera != null &&
                    _mainCamera != null)
                {
                    NovrCompatibility.EnsureHudCameraInStack(
                        _mainCamera,
                        _vrHudCamera);
                }
            }

            if (_mainCamera == null)
            {
                _mainCamera = FindMainCamera();
            }

            if (_mainCamera == null)
            {
                return;
            }

            if (_cockpitCamera == null)
            {
                _cockpitCamera = FindCockpitCamera(_mainCamera);
            }

            bool vrHud = _vrCompatibility != null &&
                         _vrCompatibility.Value &&
                         _vrHudCamera != null &&
                         _vrHudLayer >= 0;

            if (_appliedOverlayMode != _cockpitOverlay.Value)
            {
                StopFlirSession();
                StartFlirSession(aircraft);
                return;
            }

            ApplyCameraMasks();
            SuppressNightVisionForFeed();

            string unitName = aircraft.definition != null
                ? aircraft.definition.unitName
                : aircraft.unitName;
            _profileUnitName = unitName ?? string.Empty;
            ApplyZoomProfile(unitName);
            ApplyStartupProfileIfIdle(unitName);

            FilterMode filterMode = _activeFilterMode == FlirFilterMode.Bilinear
                ? FilterMode.Bilinear
                : FilterMode.Point;

            HandleZoom(allowInput);
            UpdateExposureEstimate();
            _isolation.DisplayNameFilters =
                _cockpitDisplayFilters.Value;
            _isolationRefreshTimer -= Time.unscaledDeltaTime;
            if (_isolationRefreshTimer <= 0f)
            {
                _isolationRefreshTimer = IsolationRefreshInterval;
                _performance?.Begin(PerfSection.Isolation);
                _isolation.Refresh();
                _performance?.End(PerfSection.Isolation);
            }

            bool feedInCockpit =
                _cockpitCamera != null &&
                _cockpitOverlay.Value != CockpitOverlayMode.BehindPanel;
            if (_cockpitOverlay.Value == CockpitOverlayMode.SeeThroughCanopy &&
                _cockpitCamera != null)
            {
                EnsurePanelCamera(_mainCamera, _cockpitCamera);
            }
            else
            {
                RemovePanelCamera();
            }

            Camera feedCamera = feedInCockpit ? _cockpitCamera : _mainCamera;
            float windowWidth;
            float windowHeight;
            GetHmdScreenFractions(feedCamera, out windowWidth, out windowHeight);
            int feedWidthPixels = _windowWidthPixels.Value;
            int feedHeightPixels = _windowHeightPixels.Value;

            float sensorFov = _linkFlirToCockpitFov.Value
                ? _mainCamera.fieldOfView
                : (_flirBaseFov.Value > 0.1f
                    ? _flirBaseFov.Value
                    : GetHmdEffectiveVerticalFov(feedCamera));
            float vrFeedVerticalFov = Mathf.Clamp(
                _hmdVerticalFov.Value /
                Mathf.Max(0.1f, _vrFeedZoom.Value),
                1f,
                179f);
            if (vrHud)
            {
                sensorFov = vrFeedVerticalFov;
            }

            UpdateAdaptiveResolution(Time.unscaledDeltaTime);
            float feedResolutionScale = Mathf.Clamp(
                _resolutionScale * _adaptiveScale,
                0.1f,
                1f);
            RenderTexture previousFeed = _flirRig.Texture;
            int previousFeedWidth = previousFeed != null
                ? previousFeed.width
                : 0;
            int previousFeedHeight = previousFeed != null
                ? previousFeed.height
                : 0;
            SeeThroughMode skyMode = GetEffectiveVisionMode();
            bool renderSkybox =
                skyMode == SeeThroughMode.CCTV ||
                skyMode == SeeThroughMode.LightAmp;
            // CCTV and Light Amp use the game's linear-HDR capture, HDR,
            // shadows, and outer outdoor grade so they fit the current game
            // lighting. FLIR keeps its raw LDR thermal capture path.
            bool matchGameColorPipeline =
                skyMode == SeeThroughMode.CCTV ||
                skyMode == SeeThroughMode.LightAmp;
            // The cockpit camera is an overlay camera with a cockpit-only
            // culling mask. The FLIR sensor must use the main camera's world
            // mask and range; when the feed is shown in the cockpit, align
            // the sensor pose to the cockpit eye afterwards.
            _flirRig.Ensure(_mainCamera);
            bool runExplosionDirector = ShouldRunExplosionDirector();
            ExplosionEventHooks.Enabled = runExplosionDirector;
            if (_explosionDirector != null)
            {
                if (runExplosionDirector)
                {
                    _explosionDirectorActive = true;
                    _explosionDirector.Update(_flirRig.Camera, Time.time);
                    _explosionDirector.UnknownScan =
                        _explosionUnknownScan == null ||
                        _explosionUnknownScan.Value;
                    _explosionDirector.UnknownYieldKg =
                        _explosionUnknownYield != null
                            ? _explosionUnknownYield.Value
                            : 100f;
                    _explosionDirector.StrictMerge =
                        _explosionStrictMerge == null ||
                        _explosionStrictMerge.Value;
                    _explosionDirector.MotionProbe =
                        _explosionMotionProbe == null ||
                        _explosionMotionProbe.Value;
                    _explosionDirector.ProbeInterval =
                        _explosionProbeInterval != null
                            ? Mathf.Clamp(
                                _explosionProbeInterval.Value,
                                0.05f,
                                2f)
                            : 0.2f;
                    _explosionDirector.SmokeDriftLimit =
                        _explosionSmokeDriftLimit != null
                            ? Mathf.Clamp(
                                _explosionSmokeDriftLimit.Value,
                                0f,
                                2f)
                            : 0.35f;
                    try
                    {
                        LevelInfo levelInfo =
                            NetworkSceneSingleton<LevelInfo>.i;
                        _explosionDirector.WindVelocity =
                            levelInfo != null
                                ? levelInfo.windVelocity
                                : Vector3.zero;
                    }
                    catch
                    {
                        _explosionDirector.WindVelocity = Vector3.zero;
                    }

                    _explosionDirector.CopyActiveRootIds(_explosionRootIds);
                    _explosionDirector.CopyPrefabRendererIds(
                        _explosionRendererIds);
                    if (_explosionMaskRenderer != null)
                    {
                        _explosionMaskRenderer.ClaimedRootIds =
                            _explosionRootIds;
                    }
                }
                else if (_explosionDirectorActive)
                {
                    _explosionDirectorActive = false;
                    _explosionDirector.Reset();
                    ExplosionEventHooks.Pending.Clear();
                    _explosionRootIds.Clear();
                    _explosionRendererIds.Clear();
                    if (_explosionMaskRenderer != null)
                    {
                        _explosionMaskRenderer.ClaimedRootIds =
                            _explosionRootIds;
                    }
                }
            }
            _flirRig.Configure(
                _mainCamera,
                feedWidthPixels,
                feedHeightPixels,
                sensorFov,
                _zoom,
                feedResolutionScale,
                filterMode,
                ComputeFlirCullingMask(_mainCamera),
                renderSkybox,
                matchGameColorPipeline);
            if (matchGameColorPipeline && !_cctvPipelineLogged)
            {
                _cctvPipelineLogged = true;
                RenderTexture cctvTexture = _flirRig.Texture;
                Logger.LogInfo(
                    "Vision color pipeline (" + skyMode + "): hdrLinear=" +
                    _flirRig.HdrLinearTexture +
                    " format=" +
                    (cctvTexture != null
                        ? cctvTexture.format.ToString()
                        : "none") +
                    " allowHDR=" +
                    (_flirRig.Camera != null &&
                     _flirRig.Camera.allowHDR) +
                    " effectiveZoom=" +
                    _flirRig.EffectiveZoom.ToString("0.00"));
            }
            else if (!matchGameColorPipeline)
            {
                _cctvPipelineLogged = false;
            }

            float frameDtMs = Mathf.Clamp(
                Time.unscaledDeltaTime * 1000f,
                0.1f,
                200f);
            if (Time.frameCount - _lastFlirRenderFrame == 1)
            {
                _feedFrameMs = Mathf.Lerp(_feedFrameMs, frameDtMs, 0.25f);
            }
            _adaptiveFeedFrameMs = Mathf.Lerp(
                _adaptiveFeedFrameMs,
                frameDtMs,
                0.1f);
            float effectiveFeedRate = Mathf.Clamp(
                _feedUpdateRate.Value,
                15f,
                144f);
            if (_adaptiveFeedRate.Value)
            {
                if (_feedFrameMs > 28f)
                {
                    effectiveFeedRate = Mathf.Min(effectiveFeedRate, 15f);
                }
                else if (_feedFrameMs > 19f)
                {
                    effectiveFeedRate = Mathf.Min(effectiveFeedRate, 20f);
                }
                else if (_feedFrameMs > 15.5f)
                {
                    effectiveFeedRate = Mathf.Min(effectiveFeedRate, 30f);
                }
            }

            _effectiveFeedRate = Mathf.Clamp(
                effectiveFeedRate,
                15f,
                144f);
            float feedInterval = 1f / _effectiveFeedRate;
            bool refreshFeed = Time.unscaledTime >= _nextFeedRender;
            if (refreshFeed &&
                _adaptiveFeedRate.Value &&
                _effectiveFeedRate <= 60.5f &&
                _feedFrameMs > 15.5f &&
                Time.frameCount - _lastFlirRenderFrame < 2)
            {
                refreshFeed = false;
            }

            RenderTexture currentFeed = _flirRig.Texture;
            if (previousFeed != currentFeed ||
                (currentFeed != null &&
                 (currentFeed.width != previousFeedWidth ||
                  currentFeed.height != previousFeedHeight)))
            {
                // Never leave a freshly resized target showing an empty frame.
                refreshFeed = true;
            }

            if (refreshFeed)
            {
                _nextFeedRender += feedInterval;
                if (_nextFeedRender <= Time.unscaledTime)
                {
                    _nextFeedRender = Time.unscaledTime + feedInterval;
                }
            }

            _flirRig.SetEnabled(refreshFeed);
            if (refreshFeed)
            {
                _performance?.Begin(PerfSection.RenderTarget);
                _flirRig.RefreshRenderTarget();
                _performance?.End(PerfSection.RenderTarget);
                _lastFeedRenderTime = Time.unscaledTime;
            }

            float feedDistance = Mathf.Max(
                1f,
                _mainCamera.nearClipPlane + 0.1f);
            CompareFunction zTest = CompareFunction.Always;
            int renderQueue = 2900;
            if (vrHud)
            {
                renderQueue = 2900;
            }
            else if (feedInCockpit)
            {
                int configuredQueue = _feedRenderQueue.Value;
                if (configuredQueue > 0)
                {
                    renderQueue = Mathf.Clamp(
                        configuredQueue,
                        3000,
                        5000);
                }
                else
                {
                    int displayQueue = _isolation != null
                        ? _isolation.CockpitDisplayMaxQueue
                        : 0;
                    renderQueue = displayQueue >= 3900
                        ? Mathf.Clamp(
                            displayQueue + 1,
                            3900,
                            5000)
                        : 3900;
                }
            }

            if (vrHud)
            {
                feedDistance = Mathf.Clamp(
                    _vrFeedDistance.Value,
                    1f,
                    5000f);
            }
            else if (feedInCockpit)
            {
                feedDistance = Mathf.Clamp(
                    _feedPlaneDistance.Value,
                    _cockpitCamera.nearClipPlane + 0.02f,
                    Mathf.Max(_cockpitCamera.nearClipPlane + 0.03f, _cockpitCamera.farClipPlane - 0.05f));
            }

            _feedQuad.SetLayer(vrHud
                ? _vrHudLayer
                : OwnAircraftIsolation.FeedLayer);
            _feedQuad.Configure(zTest, renderQueue);
            float feedOffsetX = _windowOffsetXPixels.Value;
            float feedOffsetY = _windowOffsetYPixels.Value;

            if (vrHud)
            {
                float feedAspect = _windowWidthPixels.Value /
                    (float)Mathf.Max(
                        1,
                        _windowHeightPixels.Value);
                _feedQuad.UpdateTransformForVrAligned(
                    _vrHudCamera,
                    feedDistance,
                    vrFeedVerticalFov,
                    feedAspect,
                    feedOffsetX / Mathf.Max(
                        1f,
                        (float)feedWidthPixels),
                    feedOffsetY / Mathf.Max(
                        1f,
                        (float)feedHeightPixels),
                    WindowPadding,
                    _vrHudOffsetX.Value,
                    _vrHudOffsetY.Value);
            }
            else
            {
                _feedQuad.UpdateTransform(
                    feedCamera,
                    feedDistance,
                    windowWidth,
                    windowHeight,
                    feedOffsetX / Mathf.Max(
                        1f,
                        (float)feedWidthPixels),
                    feedOffsetY / Mathf.Max(
                        1f,
                        (float)feedHeightPixels),
                    WindowPadding);
            }

            _feedQuad.SetVisible(true);
            _feedQuad.SetTexture(_flirRig.Texture);

            // Display overlap uses the freshly positioned feed quad and the
            // current-frame game camera pose (plugin runs at execution order
            // 50, after CameraStateManager order 2 and PhysicalHUDRoot 3).
            bool feedVisible =
                _flirBlend > 0.01f && _enableFlirTint.Value;
            bool hideCockpitDisplays = false;
            bool overlapCockpitDisplays = false;
            switch (_cockpitDisplayHideMode.Value)
            {
                case CockpitDisplayHideMode.Always:
                    hideCockpitDisplays = feedVisible;
                    break;
                case CockpitDisplayHideMode.WhenOpaque:
                    // Keep cockpit displays enabled, matching the pre-4.4
                    // behavior. The opaque HMD feed is rendered above the
                    // detected display queue (auto queue 3900 vs 2000) and
                    // occludes only the pixels it covers; suppressing the
                    // shared cockpit screen renderer removed every MFD page
                    // and tacscreen page at once.
                    hideCockpitDisplays = false;
                    overlapCockpitDisplays = false;
                    break;
            }

            Camera displayCamera = _cockpitCamera != null
                ? _cockpitCamera
                : GetFeedCamera();
            Rect displayFeedRect = default;
            bool hasDisplayFeedRect = false;
            if (hideCockpitDisplays && overlapCockpitDisplays)
            {
                Camera hmdFeedCamera = GetFeedQuadCamera();
                if (hmdFeedCamera != null && _feedQuad != null)
                {
                    hasDisplayFeedRect =
                        _feedQuad.TryGetInnerWindowScreenRect(
                            hmdFeedCamera,
                            WindowPadding,
                            GetHmdContentInsetPixels(),
                            out displayFeedRect);
                    if (hasDisplayFeedRect)
                    {
                        displayFeedRect = ClampRectToScreen(
                            displayFeedRect);
                    }
                }
            }

            _isolation.SetCockpitDisplaysHidden(
                hideCockpitDisplays,
                displayCamera,
                displayFeedRect,
                overlapCockpitDisplays);

            if (refreshFeed)
            {
                // Marker publication is cheap and must never be deferred
                // behind the contour/thermal mask work. Otherwise the
                // shader keeps the previous target positions while the feed
                // and camera move, which reads as frozen crosshairs.
                UpdateTargetOutlines(aircraft);
                UpdateFireEffectMask();
                UpdateSensorEffects(aircraft);
            }

            UpdateExplosionMask();
            UpdateFlightRecorder();
        }

        private float FeedInterval =>
            1f / Mathf.Max(1f, _effectiveFeedRate);

        private static float ElapsedMs(long start)
        {
            long elapsed = Stopwatch.GetTimestamp() - start;
            return (float)(
                elapsed * 1000.0 /
                Stopwatch.Frequency);
        }

        private void HandleZoom(bool allowInput)
        {
            float deltaTime = Time.unscaledDeltaTime;
            bool zoomIn = false;
            bool zoomOut = false;
            bool reset = false;
            bool uiOpen =
                (_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen);

            if (allowInput && !uiOpen && !InputFieldChecker.InsideInputField)
            {
                zoomIn = IsZoomHeld(_zoomInKey.Value) ||
                         (_hotas != null && _hotas.IsHeld(HotasAction.ZoomIn));
                zoomOut = IsZoomHeld(_zoomOutKey.Value) ||
                          (_hotas != null && _hotas.IsHeld(HotasAction.ZoomOut));
                reset = ShortcutDown(_zoomResetKey.Value) ||
                        (_hotas != null && _hotas.WasPressed(HotasAction.ZoomReset));
            }

            if (reset)
            {
                ResetZoom();
                return;
            }

            if (zoomIn ^ zoomOut)
            {
                _zoomHoldTime = Mathf.Min(_zoomHoldTime + deltaTime, 2.5f);
                float acceleration = Mathf.Max(_zoomAcceleration.Value, 0f);
                float speed = Mathf.Max(_zoomSpeed.Value, 0.01f) *
                              (1f + acceleration * _zoomHoldTime);
                float curve = ZoomCurveMultiplier(
                    Mathf.InverseLerp(1f, Mathf.Max(_maxZoom, 1f), _zoomTarget));
                float direction = zoomIn ? 1f : -1f;
                _zoomTarget *= Mathf.Exp(direction * speed * curve * deltaTime);
            }
            else
            {
                _zoomHoldTime = Mathf.Max(0f, _zoomHoldTime - deltaTime * 2f);
            }

            _zoomTarget = Mathf.Clamp(_zoomTarget, 1f, Mathf.Max(_maxZoom, 1f));
            float smoothing = Mathf.Max(_zoomSmoothing.Value, 0.01f);
            _zoom = Mathf.Lerp(
                _zoom,
                _zoomTarget,
                1f - Mathf.Exp(-smoothing * deltaTime));
            _zoom = Mathf.Clamp(_zoom, 1f, Mathf.Max(_maxZoom, 1f));
        }


        private float ZoomCurveMultiplier(float normalized)
        {
            normalized = Mathf.Clamp01(normalized);
            switch (_activeZoomCurve)
            {
                case ZoomCurve.Exponential:
                    return Mathf.Lerp(0.55f, 1.9f, normalized);
                case ZoomCurve.Smooth:
                    return Mathf.Lerp(
                        0.65f,
                        1.35f,
                        Mathf.SmoothStep(0f, 1f, normalized));
                default:
                    return 1f;
            }
        }


        private void SuppressNightVisionForFeed()
        {
            NightVision nightVision = NightVision.i;
            if (nightVision != null &&
                !ReferenceEquals(nightVision, _nightVisionOwner))
            {
                if (_nightVisionSuppressed)
                {
                    RestoreNightVisionAfterFeed();
                }

                _nightVisionOwner = nightVision;
                _nightVisionVolume = NightVisionPostProcessingField != null
                    ? NightVisionPostProcessingField.GetValue(nightVision)
                        as Volume
                    : null;
            }

            if (_nightVisionOwner == null || _nightVisionVolume == null)
            {
                return;
            }

            if (!_nightVisionSuppressed)
            {
                // In game 0.35 NightVision.SetActive/Toggle use
                // postProcessing.enabled as the active-state flag; the old
                // nightVisActive field no longer exists.
                _nightVisionWasEnabled = _nightVisionVolume.enabled;
                _nightVisionSuppressed = true;
            }
            else if (_nightVisionVolume.enabled && !_nightVisionWasEnabled)
            {
                // The player re-enabled night vision during the feed;
                // remember that intent so it is restored after the feed.
                _nightVisionWasEnabled = true;
            }

            if (_nightVisionVolume.enabled)
            {
                _nightVisionVolume.enabled = false;
            }

            LevelInfo levelInfo = NetworkSceneSingleton<LevelInfo>.i;
            if (levelInfo != null && levelInfo.PostProcessing != null)
            {
                levelInfo.PostProcessing.enabled = true;
            }
        }

        private void RestoreNightVisionAfterFeed()
        {
            if (!_nightVisionSuppressed)
            {
                return;
            }

            _nightVisionSuppressed = false;
            Volume volume = _nightVisionVolume;
            NightVision nightVision = NightVision.i;
            bool active = _nightVisionWasEnabled;
            _nightVisionOwner = null;
            _nightVisionVolume = null;

            if (volume == null)
            {
                return;
            }

            LevelInfo levelInfo = NetworkSceneSingleton<LevelInfo>.i;
            bool restored = false;
            if (nightVision != null &&
                NightVisionSetActiveMethod != null &&
                levelInfo != null &&
                levelInfo.PostProcessing != null)
            {
                try
                {
                    NightVisionSetActiveMethod.Invoke(
                        nightVision,
                        new object[] { active });
                    restored = true;
                }
                catch
                {
                    restored = false;
                }
            }

            if (!restored)
            {
                try
                {
                    volume.enabled = active;
                }
                catch
                {
                }

                if (levelInfo != null &&
                    levelInfo.PostProcessing != null)
                {
                    try
                    {
                        levelInfo.PostProcessing.enabled = !active;
                    }
                    catch
                    {
                    }
                }
                return;
            }

            // SetActive early-outs when the volume already matches the
            // target state, so explicitly keep LevelInfo.PostProcessing
            // inverse-synchronized.
            if (levelInfo != null &&
                levelInfo.PostProcessing != null)
            {
                try
                {
                    levelInfo.PostProcessing.enabled = !volume.enabled;
                }
                catch
                {
                }
            }
        }

        private float GetFlirToneFloor()
        {
            // Brightness is a post-gamma display lift now. A negative
            // value clamps to true black.
            return Mathf.Clamp01(_flirBrightness.Value);
        }

        private float ClampExposureTarget(float target)
        {
            float floor = Mathf.Clamp(
                GetFlirToneFloor() + 0.10f,
                0.02f,
                0.95f);
            return Mathf.Clamp(target, floor, 0.98f);
        }

        private void UpdateExposureEstimate()
        {
            SeeThroughMode mode = GetEffectiveVisionMode();
            if (mode == SeeThroughMode.CCTV)
            {
                _visionStatus = "CCTV";
                _autoExposureStatus = "CCTV";
                return;
            }

            if (mode == SeeThroughMode.LightAmp)
            {
                UpdateLightAmpExposure();
                return;
            }

            float interval = Mathf.Clamp(_autoExposureUpdateRate.Value, 0.1f, 2f);
            if (Time.unscaledTime < _nextExposureUpdate)
            {
                return;
            }

            _nextExposureUpdate = Time.unscaledTime + interval;

            bool auto = _autoExposure.Value;
            bool needMetering = auto || _autoExposureDebug.Value;
            bool feedMetering =
                needMetering &&
                _autoExposureMetering.Value == AutoExposureMetering.Feed &&
                _flirMetering != null &&
                !_flirMetering.IsUnsupported &&
                _flirRig != null &&
                _flirRig.Texture != null;
            if (feedMetering)
            {
                _performance?.Begin(PerfSection.Metering);
                _flirMetering.Request(_flirRig.Texture);
                _performance?.End(PerfSection.Metering);
            }

            float target = ClampExposureTarget(Mathf.Clamp(
                _autoExposureBrightnessTarget.Value,
                0.05f,
                0.95f));
            float whotTarget = ComputeWhotTarget(target);
            _toneKnee = ComputeToneKnee(whotTarget);
            _autoExposureEffectiveTarget = target;
            _autoExposureWhotTarget = whotTarget;
            float desiredEv;
            float measuredSignal = _autoExposureMeasuredSignal;
            bool meterHasResult =
                feedMetering &&
                _flirMetering != null &&
                _flirMetering.HasResult;
            bool meterFresh =
                meterHasResult &&
                Time.unscaledTime - _flirMetering.LastUpdateTime <=
                    Mathf.Max(0.5f, interval * 2f);
            _autoExposureMeterAge = meterHasResult
                ? Mathf.Max(
                    0f,
                    Time.unscaledTime - _flirMetering.LastUpdateTime)
                : 0f;
            _autoExposureFeedWaiting = feedMetering && !meterFresh;
            bool haveFeedSamples = false;
            if (meterFresh)
            {
                desiredEv = ComputeFeedExposureEv(
                    whotTarget,
                    out measuredSignal);
                _sceneLumaEstimate = Mathf.Max(
                    _flirMetering.LastLuma,
                    0.0001f);
                haveFeedSamples = _autoExposureMeterSamplesValid;
                if (haveFeedSamples)
                {
                    _autoExposureResume = Mathf.Min(
                        1f,
                        _autoExposureResume + interval / 0.75f);
                }
                else
                {
                    // Empty ROI / black frame: hold and re-arm the resume
                    // ramp so exposure does not snap when pixels return.
                    _autoExposureResume = 0f;
                    desiredEv = _autoExposureRuntimeEv;
                }
            }
            else if (feedMetering)
            {
                // Feed metering exists but has no fresh readback yet (startup,
                // mode switch, paused/black feed). Hold the last applied EV
                // and re-arm the ramp; never import the ambient lighting
                // estimate in feed metering mode.
                _autoExposureResume = 0f;
                desiredEv = _autoExposureRuntimeEv;
            }
            else
            {
                // Ambient fallback is only used when the user explicitly
                // selected Ambient metering.
                _autoExposureResume = 1f;
                float ambient = Mathf.Max(EstimateAmbientLuma(), 0.0001f);
                float smoothing = 1f - Mathf.Exp(
                    -Mathf.Max(_autoExposureSpeed.Value, 0.1f) * interval);
                _sceneLumaEstimate = Mathf.Lerp(
                    _sceneLumaEstimate,
                    ambient,
                    smoothing);
                desiredEv = ComputeAmbientExposureEv(
                    _sceneLumaEstimate,
                    whotTarget,
                    out measuredSignal);
            }

            _autoExposureDesiredEv = desiredEv;

            float currentEv = _autoExposureRuntimeEv;
            if (!auto)
            {
                currentEv = 0f;
            }
            else
            {
                float error = desiredEv - currentEv;
                if (Mathf.Abs(error) > _autoExposureDeadband.Value)
                {
                    float speed = Mathf.Max(_autoExposureSpeed.Value, 0.1f);
                    // Darken/attack faster to protect highlights; brighten
                    // slightly slower for stable night recovery.
                    float response = error < 0f
                        ? speed * 1.35f
                        : speed * 0.9f;
                    float ramp = Mathf.Clamp01(
                        0.15f + 0.85f * _autoExposureResume);
                    float step = error *
                        (1f - Mathf.Exp(-response * interval)) *
                        ramp;
                    float maxStep = Mathf.Max(
                        0.2f,
                        speed * interval * 1.15f);
                    step = Mathf.Clamp(step, -maxStep, maxStep);
                    currentEv = Mathf.Clamp(
                        currentEv + step,
                        -14f,
                        14f);
                }
            }

            _autoExposureRuntimeEv = currentEv;
            float autoGain = auto ? Mathf.Pow(2f, currentEv) : 1f;
            _autoExposureRuntimeGain = autoGain;
            float manualGain = Mathf.Clamp(_autoExposureGain.Value, 0.25f, 4f);
            float manualEv = auto
                ? Mathf.Clamp(_exposureCompensation.Value, -3f, 3f)
                : Mathf.Clamp(
                    _manualExposureEv.Value +
                    _exposureCompensation.Value,
                    -12f,
                    12f);
            float compensation = Mathf.Pow(2f, manualEv);
            _manualExposureGain = manualGain * compensation;
            _exposure = Mathf.Clamp(
                autoGain * _manualExposureGain,
                0.0001f,
                65536f);
            _autoExposureErrorEv = desiredEv - _autoExposureRuntimeEv;

            // Report the signal the tone curve actually produces at the
            // applied runtime exposure (not at the not-yet-applied solved EV).
            float appliedPre;
            if (haveFeedSamples && _autoExposureMeterSamplesValid)
            {
                appliedPre = EvaluateMeterSamples(
                    Mathf.Log(Mathf.Max(_exposure, 0.0001f), 2f),
                    _autoExposureMeterStart,
                    _autoExposureMeterEnd);
            }
            else
            {
                appliedPre = EvaluateToneSignal(
                    Mathf.Max(_sceneLumaEstimate, 0f),
                    _exposure);
            }

            appliedPre = Mathf.Clamp01(appliedPre);
            _autoExposureMeasuredPrePolarity = appliedPre;
            _autoExposureMeasuredSignal =
                _flirPolarity.Value == FlirPolarity.BlackHot
                    ? 1f - appliedPre
                    : appliedPre;
            UpdateAutoExposureStatus(
                feedMetering,
                target,
                manualGain,
                compensation);
            _visionStatus = "FLIR AE " + (auto ? "ON" : "OFF");
            AppendAutoExposureTrace(
                feedMetering,
                target,
                manualGain,
                compensation);
        }

        private void UpdateLightAmpExposure()
        {
            float interval = Mathf.Clamp(
                _lightAmpUpdateInterval.Value,
                0.25f,
                5f);
            if (Time.unscaledTime < _nextExposureUpdate)
            {
                return;
            }

            _nextExposureUpdate = Time.unscaledTime + interval;

            bool feedMetering =
                _flirMetering != null &&
                !_flirMetering.IsUnsupported &&
                _flirRig != null &&
                _flirRig.Texture != null;
            if (feedMetering)
            {
                _performance?.Begin(PerfSection.Metering);
                _flirMetering.Request(_flirRig.Texture);
                _performance?.End(PerfSection.Metering);
            }

            float luma = feedMetering && _flirMetering.HasResult
                ? Mathf.Max(_flirMetering.LastDisplayLuma, 0.00001f)
                : Mathf.Max(EstimateAmbientLuma(), 0.0001f);
            _lightAmpMeasuredLuma = luma;
            _sceneLumaEstimate = luma;

            float target = Mathf.Clamp(
                _lightAmpBrightnessTarget.Value,
                0.05f,
                0.95f);
            float minGain = Mathf.Clamp(
                _lightAmpMinGain.Value,
                0.1f,
                64f);
            float maxGain = Mathf.Clamp(
                _lightAmpMaxGain.Value,
                minGain,
                64f);
            float gammaMin = Mathf.Clamp(
                _lightAmpGammaMin.Value,
                0.05f,
                4f);
            float gammaMax = Mathf.Clamp(
                _lightAmpGammaMax.Value,
                gammaMin,
                4f);

            _lightAmpTargetGain = Mathf.Clamp(
                target / Mathf.Max(luma, 0.0001f),
                minGain,
                maxGain);

            float amplified = Mathf.Clamp(
                luma * _lightAmpTargetGain,
                0.01f,
                0.98f);
            float gamma = Mathf.Log(Mathf.Max(target, 0.01f)) /
                          Mathf.Log(amplified);
            _lightAmpTargetGamma = Mathf.Clamp(
                gamma,
                gammaMin,
                gammaMax);
            _lightAmpTargetBrightness = Mathf.Clamp(
                target - Mathf.Pow(amplified, _lightAmpTargetGamma),
                -0.2f,
                0.2f);

            _visionStatus =
                "LIGHT AMP  luma=" + luma.ToString("0.000") +
                "  gain=" + _lightAmpTargetGain.ToString("0.00") +
                "  gamma=" + _lightAmpTargetGamma.ToString("0.00") +
                "  bright=" + _lightAmpTargetBrightness.ToString("+0.000;-0.000;0.000");
            _autoExposureStatus = _visionStatus;
        }

        private void UpdateLightAmpRuntime()
        {
            float dt = Mathf.Max(Time.unscaledDeltaTime, 0f);
            float smoothing = 1f - Mathf.Exp(-dt / 0.25f);
            _lightAmpRuntimeGain = Mathf.Lerp(
                _lightAmpRuntimeGain,
                _lightAmpTargetGain,
                smoothing);
            _lightAmpRuntimeGamma = Mathf.Lerp(
                _lightAmpRuntimeGamma,
                _lightAmpTargetGamma,
                smoothing);
            _lightAmpRuntimeBrightness = Mathf.Lerp(
                _lightAmpRuntimeBrightness,
                _lightAmpTargetBrightness,
                smoothing);
        }

        private void ResetLightAmpExposure()
        {
            _lightAmpMeasuredLuma = 0f;
            _lightAmpRuntimeGain = 1f;
            _lightAmpTargetGain = 1f;
            _lightAmpRuntimeGamma = 1f;
            _lightAmpTargetGamma = 1f;
            _lightAmpRuntimeBrightness = 0f;
            _lightAmpTargetBrightness = 0f;
            _visionStatus = _currentMode == SeeThroughMode.LightAmp
                ? "LIGHT AMP: waiting"
                : "OFF";
            _nextExposureUpdate = 0f;
        }

        private void AppendAutoExposureTrace(
            bool feedMetering,
            float target,
            float manualGain,
            float compensation)
        {
            const int maxSamples = 300;
            if (_autoExposureTrace.Count >= maxSamples)
            {
                _autoExposureTrace.RemoveAt(0);
            }

            _autoExposureTrace.Add(new AutoExposureTraceSample
            {
                Time = Time.unscaledTime,
                Polarity = _flirPolarity.Value == FlirPolarity.BlackHot
                    ? "BHOT"
                    : "WHOT",
                Source = feedMetering
                    ? (_autoExposureFeedWaiting
                        ? "FEED WAIT"
                        : "FEED")
                    : "AMBIENT",
                Region = _autoExposureMeteringRegion.Value.ToString(),
                BlackSkyMode = _autoExposureBlackSkyMode.Value.ToString(),
                RawLuma = _sceneLumaEstimate,
                TrimmedLuma = _autoExposureTrimmedLuma,
                SignalPre = _autoExposureMeasuredPrePolarity,
                SignalPost = _autoExposureMeasuredSignal,
                Target = target,
                EV = _autoExposureRuntimeEv,
                DesiredEV = _autoExposureDesiredEv,
                ErrorEV = _autoExposureErrorEv,
                AutoGain = _autoExposureRuntimeGain,
                ManualGain = manualGain,
                Compensation = compensation,
                Exposure = _exposure,
                Samples = _autoExposureIncludedSamples,
                MeterAgeMs = _autoExposureMeterAge * 1000f,
                Mode = GetEffectiveVisionMode().ToString(),
                Error = feedMetering && _flirMetering != null
                    ? _flirMetering.LastError
                    : "ambient fallback"
            });
        }

        private float ComputeFeedExposureEv(
            float target,
            out float measuredSignal)
        {
            measuredSignal = target;
            _autoExposureIncludedSamples = 0;
            _autoExposureBlackCutoff = 0f;
            _autoExposureMeasuredPrePolarity = 0f;
            _autoExposureTrimmedLuma = 0f;
            _autoExposureMeterSamplesValid = false;
            _autoExposureMeterStart = 0;
            _autoExposureMeterEnd = 0;

            if (_flirMetering == null ||
                !_flirMetering.HasResult ||
                _flirMetering.SampleSize <= 0)
            {
                return 0f;
            }

            float[] samples = _flirMetering.LumaSamples;
            int size = _flirMetering.SampleSize;
            int available = size * size;
            if (samples == null || samples.Length < available)
            {
                return 0f;
            }

            float blackCutoff = DisplayToSceneLinear(0.0015f);
            bool includeBlackSky =
                _autoExposureBlackSkyMode.Value == AutoExposureBlackSkyMode.Include;
            int count = 0;
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float raw = samples[y * size + x];
                    if (!includeBlackSky && raw <= blackCutoff)
                    {
                        continue;
                    }

                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float weight = GetMeteringRegionWeight(nx, ny);
                    if (weight <= 0.0001f)
                    {
                        continue;
                    }

                    _meterLumaScratch[count] = raw;
                    _meterWeightScratch[count] = weight;
                    count++;
                }
            }

            if (count == 0)
            {
                // The selected metering region has no usable samples. Do
                // not leak to a full-frame fallback: hold the last EV and
                // let the caller re-arm the resume ramp.
                measuredSignal = target;
                return _autoExposureRuntimeEv;
            }

            Array.Sort(
                _meterLumaScratch,
                _meterWeightScratch,
                0,
                count);

            int trimCount = 0;
            if (!includeBlackSky)
            {
                float trimFraction = Mathf.Clamp01(
                    _autoExposureBlackSkyTrim.Value);
                // Black sky is dark, not merely the darkest fraction
                // of the frame. Trimming by count on a ground scene
                // excludes the terrain and over-exposes the sky/smoke.
                float lumaThreshold = DisplayToSceneLinear(Mathf.Lerp(
                    0.0015f,
                    0.08f,
                    trimFraction));
                int darkCount = 0;
                for (int i = 0; i < count; i++)
                {
                    if (_meterLumaScratch[i] <= lumaThreshold)
                    {
                        darkCount++;
                    }
                }

                int maxTrim = Mathf.FloorToInt(
                    count * trimFraction);
                trimCount = Mathf.Clamp(
                    darkCount,
                    0,
                    Mathf.Max(0, maxTrim));
                if (count - trimCount <
                    Mathf.Max(8, count / 4))
                {
                    trimCount = 0;
                }
            }
            int highlightTrim = Mathf.Clamp(
                Mathf.RoundToInt(count * 0.02f),
                0,
                Mathf.Max(0, count / 4));
            int start = trimCount;
            int end = Mathf.Clamp(count - highlightTrim, start + 1, count);
            int included = end - start;
            int minSamples = Mathf.Max(
                16,
                Mathf.CeilToInt(available * 0.01f));
            if (included < minSamples && trimCount > 0)
            {
                trimCount = 0;
                start = 0;
                end = Mathf.Clamp(count - highlightTrim, 1, count);
                included = end - start;
            }

            if (included < minSamples ||
                _meterLumaScratch[count - 1] <
                    DisplayToSceneLinear(0.002f))
            {
                _autoExposureIncludedSamples = 0;
                _autoExposureBlackCutoff = 0f;
                _autoExposureTrimmedLuma = 0f;
                _autoExposureMeasuredPrePolarity = 0f;
                measuredSignal = target;
                return _autoExposureRuntimeEv;
            }

            _autoExposureIncludedSamples = included;
            _autoExposureBlackCutoff = start > 0 ? _meterLumaScratch[start] : 0f;
            _autoExposureTrimmedLuma = WeightedLumaAverage(start, end);
            _autoExposureMeterStart = start;
            _autoExposureMeterEnd = end;
            _autoExposureMeterSamplesValid = true;

            float ev = FindExposureEvForSamples(
                target,
                start,
                end);
            float p98Luma = WeightedPercentileLuma(start, end, 0.98f);
            float evCap = FindExposureEvForSingleLuma(
                p98Luma,
                0.95f);
            if (ev > evCap)
            {
                ev = evCap;
            }

            float prePolarity = EvaluateMeterSamples(ev, start, end);
            _autoExposureMeasuredPrePolarity = prePolarity;
            // Auto exposure solves the shared WHOT-domain tone before
            // polarity; BHOT is an exact display-space inversion at the
            // same exposure.
            measuredSignal = prePolarity;
            return ev;
        }

        private float ComputeAmbientExposureEv(
            float luma,
            float target,
            out float measuredSignal)
        {
            _autoExposureIncludedSamples = 0;
            _autoExposureBlackCutoff = 0f;
            _autoExposureTrimmedLuma = Mathf.Max(luma, 0f);
            float low = -16f;
            float high = 16f;
            for (int i = 0; i < 28; i++)
            {
                float mid = (low + high) * 0.5f;
                float signal = EvaluateToneSignal(
                    luma,
                    Mathf.Pow(2f, mid));
                if (signal < target)
                {
                    low = mid;
                }
                else
                {
                    high = mid;
                }
            }

            float ev = (low + high) * 0.5f;
            float prePolarity = EvaluateToneSignal(
                luma,
                Mathf.Pow(2f, ev));
            _autoExposureMeasuredPrePolarity = prePolarity;
            measuredSignal = prePolarity;
            return ev;
        }

        private float WeightedLumaAverage(int start, int end)
        {
            float sum = 0f;
            float weightSum = 0f;
            for (int i = start; i < end; i++)
            {
                float weight = _meterWeightScratch[i];
                if (weight <= 0.0001f)
                {
                    continue;
                }

                sum += _meterLumaScratch[i] * weight;
                weightSum += weight;
            }

            return weightSum > 0.0001f ? sum / weightSum : 0f;
        }

        private float FindExposureEvForSamples(
            float target,
            int start,
            int end)
        {
            float low = -16f;
            float high = 16f;
            for (int i = 0; i < 28; i++)
            {
                float mid = (low + high) * 0.5f;
                float signal = EvaluateMeterSamples(mid, start, end);
                if (signal < target)
                {
                    low = mid;
                }
                else
                {
                    high = mid;
                }
            }

            return (low + high) * 0.5f;
        }

        private float FindExposureEvForSingleLuma(
            float luma,
            float target)
        {
            float low = -16f;
            float high = 16f;
            for (int i = 0; i < 28; i++)
            {
                float mid = (low + high) * 0.5f;
                float signal = EvaluateToneSignal(
                    luma,
                    Mathf.Pow(2f, mid));
                if (signal < target)
                {
                    low = mid;
                }
                else
                {
                    high = mid;
                }
            }

            return (low + high) * 0.5f;
        }

        private float WeightedPercentileLuma(
            int start,
            int end,
            float fraction)
        {
            float totalWeight = 0f;
            for (int i = start; i < end; i++)
            {
                totalWeight += Mathf.Max(_meterWeightScratch[i], 0f);
            }

            if (totalWeight <= 0.0001f)
            {
                return 0f;
            }

            float targetWeight = totalWeight *
                                 Mathf.Clamp01(fraction);
            float accumulated = 0f;
            for (int i = start; i < end; i++)
            {
                accumulated += Mathf.Max(_meterWeightScratch[i], 0f);
                if (accumulated >= targetWeight)
                {
                    return _meterLumaScratch[i];
                }
            }

            return _meterLumaScratch[end - 1];
        }

        private float EvaluateMeterSamples(float ev, int start, int end)
        {
            float gain = Mathf.Pow(2f, ev);
            float sum = 0f;
            float weightSum = 0f;
            for (int i = start; i < end; i++)
            {
                float weight = _meterWeightScratch[i];
                if (weight <= 0.0001f)
                {
                    continue;
                }

                sum += EvaluateToneSignal(_meterLumaScratch[i], gain) * weight;
                weightSum += weight;
            }

            return weightSum > 0.0001f ? sum / weightSum : 0f;
        }

        private float EvaluateToneSignal(float rawLuma, float gain)
        {
            float exposed = Mathf.Max(rawLuma, 0f) * Mathf.Max(gain, 0.0001f);
            float drive = exposed *
                          Mathf.Max(_flirContrast.Value, 0.01f) *
                          Mathf.Max(_flirGain.Value, 0.01f);
            float shaped = ApplyToneShoulder(drive, _toneKnee);
            float display = Mathf.Clamp01(
                Mathf.Pow(
                    Mathf.Clamp01(shaped),
                    Mathf.Max(_flirGamma.Value, 0.01f)) +
                _flirBrightness.Value);
            // Shared black lift, then convert back to display-referred
            // tone. This is the exact scalar the shader inverts for BHOT.
            float blackLevel = Mathf.Clamp01(_flirBlackLevel.Value);
            float linearTone =
                blackLevel +
                (1f - blackLevel) * SrgbToLinearExact(display);
            return LinearToSrgbExact(linearTone);
        }

        private float ComputeWhotTarget(float displayTarget)
        {
            // The target is the shared WHOT-domain thermal tone. Both
            // polarities use the same exposure/tone solve; BHOT is the
            // exact display inversion of WHOT.
            return Mathf.Clamp(displayTarget, 0.02f, 0.98f);
        }

        private static float SrgbToLinearExact(float c)
        {
            c = Mathf.Max(c, 0f);
            return c <= 0.04045f
                ? c / 12.92f
                : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
        }

        private static float LinearToSrgbExact(float c)
        {
            c = Mathf.Clamp01(c);
            return c <= 0.0031308f
                ? c * 12.92f
                : 1.055f * Mathf.Pow(c, 1f / 2.4f) - 0.055f;
        }

        private float ComputeToneKnee(float whotTarget)
        {
            float headroom = _flirHighlightHeadroom != null
                ? Mathf.Clamp(_flirHighlightHeadroom.Value, 0f, 4f)
                : 0f;
            if (headroom <= 0.001f)
            {
                return 0f;
            }

            float gamma = Mathf.Max(_flirGamma.Value, 0.01f);
            return Mathf.Clamp(
                Mathf.Pow(Mathf.Max(whotTarget, 0.001f), 1f / gamma) *
                Mathf.Pow(2f, headroom),
                0.02f,
                0.95f);
        }

        private static float ApplyToneShoulder(float value, float knee)
        {
            value = Mathf.Max(value, 0f);
            if (knee <= 0.001f)
            {
                return Mathf.Clamp01(value);
            }

            knee = Mathf.Min(knee, 0.95f);
            if (value <= knee)
            {
                return value;
            }

            float width = Mathf.Max(1f - knee, 0.001f);
            return knee + (1f - knee) *
                   (1f - Mathf.Exp(-(value - knee) / width));
        }

        private static float DisplayToSceneLinear(float value)
        {
            return QualitySettings.activeColorSpace == ColorSpace.Linear
                ? SrgbToLinearExact(Mathf.Max(value, 0f))
                : Mathf.Max(value, 0f);
        }

        private float GetMeteringRegionWeight(float nx, float ny)
        {
            switch (_autoExposureMeteringRegion.Value)
            {
                case AutoExposureMeteringRegion.Center50:
                    return Mathf.Abs(nx) <= 0.5f && Mathf.Abs(ny) <= 0.5f
                        ? 1f
                        : 0f;
                case AutoExposureMeteringRegion.Spot25:
                    return Mathf.Abs(nx) <= 0.25f && Mathf.Abs(ny) <= 0.25f
                        ? 1f
                        : 0f;
                default:
                    return 1f;
            }
        }

        private float EstimateAmbientLuma()
        {
            Color ambient = RenderSettings.ambientLight;
            float ambientLuma = Mathf.Max(
                ambient.r,
                Mathf.Max(ambient.g, ambient.b)) *
                Mathf.Max(RenderSettings.ambientIntensity, 0f);
            float sun = RenderSettings.sun != null
                ? Mathf.Clamp01(RenderSettings.sun.intensity / 2.5f)
                : 0f;
            return Mathf.Clamp01(ambientLuma * 1.6f + sun * 0.72f);
        }

        private void UpdateAutoExposureStatus(
            bool feedMetering,
            float target,
            float manualGain,
            float compensation)
        {
            string source = feedMetering
                ? (_flirMetering != null && _flirMetering.HasResult
                    ? "FEED"
                    : "FEED WAIT")
                : "AMBIENT";
            string auto = _autoExposure.Value ? "ON" : "OFF";
            string polarity = _flirPolarity.Value == FlirPolarity.BlackHot
                ? "BHOT"
                : "WHOT";
            string region = _autoExposureMeteringRegion.Value.ToString();
            _autoExposureDebugInfo =
                source +
                " luma=" + _sceneLumaEstimate.ToString("0.0000") +
                " trimLuma=" + _autoExposureTrimmedLuma.ToString("0.0000") +
                " signal=" + _autoExposureMeasuredSignal.ToString("0.000") +
                " pre=" + _autoExposureMeasuredPrePolarity.ToString("0.000") +
                " target=" + target.ToString("0.000") +
                " tone=" + _autoExposureWhotTarget.ToString("0.000") +
                " knee=" + _toneKnee.ToString("0.000") +
                " mode=" + _autoExposureBlackSkyMode.Value +
                " trim=" + (_autoExposureBlackSkyTrim.Value * 100f).ToString("0") +
                "%" +
                " cut=" + _autoExposureBlackCutoff.ToString("0.0000") +
                " samples=" + _autoExposureIncludedSamples +
                " region=" + region +
                " " + polarity +
                " EV=" + _autoExposureRuntimeEv.ToString("+0.00;-0.00;0.00") +
                " desiredEV=" + _autoExposureDesiredEv.ToString("+0.00;-0.00;0.00") +
                " errorEV=" + _autoExposureErrorEv.ToString("+0.00;-0.00;0.00") +
                " meterAge=" + (_autoExposureMeterAge * 1000f).ToString("0") + "ms" +
                " mode=" + GetEffectiveVisionMode() +
                " auto=" + auto +
                " manual=" + manualGain.ToString("0.00") +
                " comp=" + compensation.ToString("0.00") +
                " exp=" + _exposure.ToString("0.00") +
                " shaderExp=" + _shaderExposure.ToString("0.00");
            _autoExposureStatus =
                auto + " | " + _autoExposureDebugInfo;

            if (_autoExposureDebug.Value)
            {
                Logger.LogInfo("Auto exposure: " + _autoExposureDebugInfo);
            }
        }

        private void ApplyStartupProfileIfIdle(string unitName)
        {
            if (_startupEffectActive || _startupDelayRemaining > 0f)
            {
                return;
            }

            ApplyStartupProfile(unitName);
        }

        private float EvaluateStartupCurve(float t)
        {
            t = Mathf.Clamp01(t);
            switch (_activeStartupCurve)
            {
                case StartupCurve.Smooth:
                    return Mathf.SmoothStep(0f, 1f, t);
                case StartupCurve.EaseIn:
                    return t * t;
                case StartupCurve.EaseOut:
                    return 1f - (1f - t) * (1f - t);
                case StartupCurve.Exponential:
                    return Mathf.Pow(t, 2.4f);
                case StartupCurve.EaseInOut:
                    return t * t * (3f - 2f * t);
                case StartupCurve.Bounce:
                {
                    const float n1 = 7.5625f;
                    const float d1 = 2.75f;
                    if (t < 1f / d1)
                    {
                        return n1 * t * t;
                    }

                    if (t < 2f / d1)
                    {
                        t -= 1.5f / d1;
                        return n1 * t * t + 0.75f;
                    }

                    if (t < 2.5f / d1)
                    {
                        t -= 2.25f / d1;
                        return n1 * t * t + 0.9375f;
                    }

                    t -= 2.625f / d1;
                    return n1 * t * t + 0.984375f;
                }
                case StartupCurve.Elastic:
                {
                    if (t <= 0f)
                    {
                        return 0f;
                    }

                    if (t >= 1f)
                    {
                        return 1f;
                    }

                    float p = 0.3f;
                    return Mathf.Pow(2f, -10f * t) *
                           Mathf.Sin((t - p * 0.25f) *
                                     (2f * Mathf.PI) / p) +
                           1f;
                }
                default:
                    return t;
            }
        }

        private float StartupOpacityAt(float t)
        {
            if (!_activeStartupOpacityFade)
            {
                return 1f;
            }

            return Mathf.Lerp(_activeStartupMinOpacity, 1f, t);
        }

        private static bool ShortcutDown(KeyboardShortcut shortcut)
        {
            try
            {
                return shortcut.MainKey != KeyCode.None && shortcut.IsDown();
            }
            catch
            {
                return false;
            }
        }

        private void ResetZoom()
        {
            _zoom = 1f;
            _zoomTarget = 1f;
            _zoomHoldTime = 0f;
        }

        private void ApplyCameraMasks()
        {
            if (!_masksSaved || _mainCamera == null)
            {
                return;
            }

            bool feedInCockpit =
                _cockpitOverlay.Value != CockpitOverlayMode.BehindPanel &&
                _cockpitCamera != null;

            bool vrHud = _vrCompatibility != null &&
                         _vrCompatibility.Value &&
                         _vrHudCamera != null &&
                         _vrHudLayer >= 0;

            // Only the mod's private layers are owned here. Everything else
            // (including layer 9, which PhysicalHUDRoot adds/removes as the
            // 0.35 Physical3D HUD mode changes) stays under game control.
            int modLayerBits =
                (1 << OwnAircraftIsolation.PanelLayer) |
                (1 << OwnAircraftIsolation.CockpitExternalLayer) |
                (1 << OwnAircraftIsolation.FeedLayer) |
                (1 << OwnAircraftIsolation.WorldOnlyLayer);

            int mainMask = _mainCamera.cullingMask & ~modLayerBits;
            mainMask |= 1 << OwnAircraftIsolation.CockpitExternalLayer;
            mainMask |= 1 << OwnAircraftIsolation.WorldOnlyLayer;
            if (!feedInCockpit && !vrHud)
            {
                mainMask |= 1 << OwnAircraftIsolation.FeedLayer;
            }

            if (vrHud)
            {
                mainMask &= ~(1 << _vrHudLayer);
                NovrCompatibility.EnsureHudCameraInStack(
                    _mainCamera,
                    _vrHudCamera);
            }

            _mainCamera.cullingMask = mainMask;

            if (_cockpitCamera != null)
            {
                int cockpitMask =
                    _cockpitCamera.cullingMask & ~modLayerBits;
                cockpitMask |= 1 << OwnAircraftIsolation.CockpitExternalLayer;
                if (feedInCockpit && !vrHud)
                {
                    cockpitMask |= 1 << OwnAircraftIsolation.FeedLayer;
                }

                if (vrHud)
                {
                    cockpitMask &= ~(1 << _vrHudLayer);
                }

                _cockpitCamera.cullingMask = cockpitMask;
            }
        }

        private void RestoreCameraMasks()
        {
            if (!_masksSaved)
            {
                return;
            }

            int modLayerBits =
                (1 << OwnAircraftIsolation.PanelLayer) |
                (1 << OwnAircraftIsolation.CockpitExternalLayer) |
                (1 << OwnAircraftIsolation.FeedLayer) |
                (1 << OwnAircraftIsolation.WorldOnlyLayer);

            if (_mainCamera != null)
            {
                int mainMask = _mainCamera.cullingMask & ~modLayerBits;
                if (_vrHudLayer >= 0 && _vrHudMainMaskWasSet)
                {
                    mainMask |= 1 << _vrHudLayer;
                }

                _mainCamera.cullingMask = mainMask;
            }

            if (_cockpitCamera != null)
            {
                int cockpitMask = _cockpitCamera.cullingMask & ~modLayerBits;
                if (_vrHudLayer >= 0 && _vrHudCockpitMaskWasSet)
                {
                    cockpitMask |= 1 << _vrHudLayer;
                }

                _cockpitCamera.cullingMask = cockpitMask;
            }

            _masksSaved = false;
            _mainMaskOriginal = 0;
            _cockpitMaskOriginal = 0;
            _vrHudMainMaskWasSet = false;
            _vrHudCockpitMaskWasSet = false;
        }

        private int ComputeFlirCullingMask(Camera mainCamera)
        {
            int mask = mainCamera.cullingMask;
            mask &= ~(1 << OwnAircraftIsolation.PanelLayer);
            mask &= ~(1 << OwnAircraftIsolation.CockpitExternalLayer);
            mask &= ~(1 << OwnAircraftIsolation.FeedLayer);
            mask &= ~(1 << OwnAircraftIsolation.WorldOnlyLayer);
            if (_vrCompatibility != null &&
                _vrCompatibility.Value &&
                _vrHudLayer >= 0)
            {
                mask &= ~(1 << _vrHudLayer);
            }

            mask &= ~(1 << 3);
            mask &= ~(1 << 5);
            mask &= ~(1 << 7);
            mask &= ~(1 << 8);
            mask &= ~(1 << 9);
            // Layer 13 is named Exclusion Zones, but the game also
            // places missile/rocket/SAM bodies and their exhaust
            // particles there. Keep it in the feed so base effects
            // are not silently culled.
            mask |= (1 << 13);
            // Layer 12 ("Sun") carries the nuke mushroom, stem,
            // cloud rings, and some shockwave decals. The main camera
            // normally includes it; force it so a changed main mask
            // cannot silently remove the strategic explosion.
            mask |= (1 << 12);
            mask &= ~(1 << 17);
            mask &= ~(1 << 18);
            return mask;
        }

        private void UpdateAdaptiveResolution(float deltaTime)
        {
            if (!_adaptiveResolution.Value)
            {
                _adaptiveScale = 1f;
                _adaptiveTimer = 0f;
                _adaptiveFrameAccum = 0f;
                _adaptiveFrames = 0;
                return;
            }

            bool zoomAdjusting = _sessionActive && (_zoomHoldTime > 0.001f || Mathf.Abs(_zoom - _zoomTarget) > Mathf.Max(0.05f, _zoomTarget * 0.01f));


            if (!_sessionActive ||
                _flirBlend <= 0.001f ||
                Time.timeScale <= 0.0001f ||
                deltaTime <= 0.000001f)
            {
                return;
            }

            if ((_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen) ||
                Cursor.visible)
            {
                _adaptiveSkipReason = "cursor or UI";
                _adaptiveTimer = 0f;
                _adaptiveFrameAccum = 0f;
                _adaptiveFrames = 0;
                return;
            }
            _adaptiveSkipReason = zoomAdjusting ? "zoom-down-only" : "none";

            _adaptiveTimer += deltaTime;
            _adaptiveFrameAccum += deltaTime;
            _adaptiveFrames++;
            float interval = Mathf.Max(0.5f, _adaptiveAdjustInterval.Value);
            if (_adaptiveTimer < interval)
            {
                return;
            }

            float target = Mathf.Max(30f, _adaptiveTargetFps.Value);
            float targetMs = 1000f / target;
            float minimum = Mathf.Clamp01(_adaptiveMinScale.Value);
            float step = Mathf.Max(0.01f, _adaptiveStep.Value);
            if (_feedFrameMs > targetMs * 1.05f)
            {
                _adaptiveScale = Mathf.Max(minimum, _adaptiveScale - step);
            }
            else if (!zoomAdjusting && _feedFrameMs < targetMs * 0.95f)
            {
                _adaptiveScale = Mathf.Min(1f, _adaptiveScale + step);
            }

            _adaptiveTimer = 0f;
            _adaptiveFrameAccum = 0f;
            _adaptiveFrames = 0;
        }

        private void UpdateTargetOutlines(Aircraft aircraft)
        {
            if (_showTargetOutlines.Value &&
                _hmdVisibility > 0.001f &&
                _flirRig != null &&
                _flirRig.Camera != null)
            {
                float rateInterval = 1f / Mathf.Clamp(
                    _targetOutlineUpdateRate.Value,
                    1f,
                    60f);
                float interval = _syncOverlaysToFeed.Value
                    ? Mathf.Max(FeedInterval, rateInterval)
                    : rateInterval;
                if (Time.unscaledTime < _nextOutlineUpdateTime)
                {
                    if (IsHeadTrackingActive() && _syncOverlaysToFeed.Value)
                    {
                        _outlineTracker.Reproject(
                            _flirRig.Camera,
                            _hmdVisibility,
                            _targetViewportMargin.Value);
                    }

                    return;
                }

                _nextOutlineUpdateTime = Time.unscaledTime + interval;
                if (_overlayBudgetFrame != Time.frameCount)
                {
                    _overlayBudgetFrame = Time.frameCount;
                    _overlayBudgetUsedMs = 0f;
                }

                TargetOutlineStyle style = _targetStyle.Value;
                if (style == TargetOutlineStyle.CustomTexture &&
                    (_crosshairEditor == null || _crosshairEditor.ActiveTexture == null))
                {
                    style = TargetOutlineStyle.CornerBrackets;
                }

                float markerScale = 1f;
                float markerAspect = 1f;
                if (style == TargetOutlineStyle.CustomTexture &&
                    _crosshairEditor != null)
                {
                    markerScale = _crosshairEditor.ActiveTargetScale;
                    markerAspect = _crosshairEditor.ActiveAspect;
                }

                long outlineBudgetStart = Stopwatch.GetTimestamp();
                _performance?.Begin(PerfSection.Outlines);
                _outlineTracker.UpdateGlobals(
                    aircraft,
                    _flirRig.Camera,
                    _targetMaxRange.Value,
                    _targetMaxCount.Value,
                    _showLastKnownTargets.Value,
                    _targetLastKnownMaxAge.Value,
                    _targetMarkingMode.Value,
                    _targetEnemyAircraft.Value,
                    _targetEnemyGround.Value,
                    _targetEnemyShips.Value,
                    _targetEnemyBuildings.Value,
                    _targetNeutrals.Value,
                    _targetUnknown.Value,
                    _targetViewportMargin.Value,
                    true,
                    _hmdVisibility,
                    _targetColor.Value,
                    _targetLastKnownOpacity.Value,
                    _targetBorderWidth.Value,
                    _targetGap.Value,
                    _targetArmLength.Value,
                    _targetRotation.Value,
                    _targetMarkerOpacity.Value,
                    style,
                    _targetSizeScale.Value,
                    _targetScaleMode.Value,
                    _targetScreenSize.Value,
                    _targetMinScreenSize.Value,
                    _targetMaxScreenSize.Value,
                    markerScale,
                    markerAspect);
                _performance?.End(PerfSection.Outlines);
                _overlayBudgetUsedMs += ElapsedMs(outlineBudgetStart);
            }
            else
            {
                _outlineTracker.Reset();
            }
        }

        private void UpdateTargetContour(Aircraft aircraft)
        {
            if (_targetContour == null ||
                _flirRig == null ||
                _flirRig.Camera == null ||
                _flirRig.Texture == null)
            {
                return;
            }

            bool contourWanted =
                _targetContourOverlay.Value ||
                _targetStyle.Value == TargetOutlineStyle.Contour;
            bool styleContour =
                _targetStyle.Value == TargetOutlineStyle.Contour;
            TargetContourScope scope =
                GetEffectiveVisionMode() == SeeThroughMode.FLIR
                    ? _targetContourScope.Value
                    : _targetContourCctvScope.Value;

            if (scope == TargetContourScope.Off ||
                !contourWanted ||
                _targetContourOpacity.Value <= 0.001f)
            {
                _targetContour.ResetState();
                return;
            }

            float configuredContourRate = Mathf.Clamp(
                _contourMaskUpdateRate.Value,
                1f,
                30f);
            bool followEveryFeed = IsHeadTrackingActive() &&
                                   _syncOverlaysToFeed.Value;
            float rateInterval = followEveryFeed
                ? 0f
                : 1f / configuredContourRate;
            float interval = _syncOverlaysToFeed.Value
                ? Mathf.Max(FeedInterval, rateInterval)
                : rateInterval;
            if (!followEveryFeed &&
                Time.unscaledTime < _nextContourRenderTime)
            {
                return;
            }

            if (_overlayBudgetFrame != Time.frameCount)
            {
                _overlayBudgetFrame = Time.frameCount;
                _overlayBudgetUsedMs = 0f;
            }

            if (_overlayBudgetUsedMs >= _overlayBudgetMs.Value)
            {
                // Optional contour work yields to the next frame when this
                // frame's overlay budget is already spent.
                return;
            }

            _nextContourRenderTime = followEveryFeed
                ? 0f
                : Time.unscaledTime + interval;
            _targetContour.Ensure(_targetMaskShader);

            long contourBudgetStart = Stopwatch.GetTimestamp();
            _performance?.Begin(PerfSection.Contours);
            _targetContour.UpdateMask(
                aircraft,
                _flirRig.Camera,
                _flirRig.Texture,
                _targetContourResolutionScale.Value,
                styleContour,
                scope,
                _enemiesOnly.Value,
                _targetMaxRange.Value,
                _targetContourMaxTargets.Value,
                _targetContourKeepPrevious.Value,
                _feedVp);
            _targetContour.Render();
            _performance?.End(PerfSection.Contours);
            float contourElapsedMs = ElapsedMs(contourBudgetStart);
            _overlayBudgetUsedMs += contourElapsedMs;
            float budgetMs = Mathf.Max(1f, _overlayBudgetMs.Value);
            if (contourElapsedMs > budgetMs)
            {
                float over = Mathf.Clamp(
                    contourElapsedMs / budgetMs,
                    1f,
                    4f);
                _nextContourRenderTime = Time.unscaledTime +
                    interval * (over - 1f);
            }
        }

        private float ResolvePlumeHeat(Unit unit)
        {
            if (_thermalGlow == null || unit == null)
            {
                return 0f;
            }

            float raw = Mathf.Max(
                _thermalGlow.GetUnitSignature(unit),
                _thermalGlow.GetUnitIRIntensity(unit));
            return Mathf.Clamp01(
                Mathf.Pow(
                    Mathf.Clamp01(raw / 12f),
                    0.55f) * 1.15f);
        }

        private bool IsPlumeBodyMaskUnit(Unit unit)
        {
            return unit is Aircraft &&
                   _irGlowAircraft.Value &&
                   _thermalMaskUnitSet.Contains(unit);
        }

        private void UpdateThermalSilhouette(Aircraft aircraft)
        {
            if (_thermalMaskRenderer == null ||
                _thermalGlow == null ||
                _flirRig == null ||
                _flirRig.Camera == null ||
                _flirRig.Texture == null)
            {
                return;
            }

            if (GetEffectiveVisionMode() != SeeThroughMode.FLIR)
            {
                _thermalMaskRenderer.SetActive(false);
                return;
            }

            bool enabled =
                _irGlowEnabled.Value &&
                _irGlowSilhouetteFill.Value &&
                _irGlowSilhouetteOpacity.Value > 0.001f &&
                _flirBlend > 0.001f;
            if (!enabled)
            {
                _thermalMaskRenderer.SetActive(false);
                return;
            }

            float configuredThermalRate = Mathf.Clamp(
                _contourMaskUpdateRate.Value,
                1f,
                30f);
            bool followEveryFeed = IsHeadTrackingActive() &&
                                   _syncOverlaysToFeed.Value;
            float rateInterval = followEveryFeed
                ? 0f
                : 1f / configuredThermalRate;
            float interval = _syncOverlaysToFeed.Value
                ? Mathf.Max(FeedInterval, rateInterval)
                : rateInterval;
            if (!followEveryFeed &&
                Time.unscaledTime < _nextThermalMaskUpdate)
            {
                return;
            }

            _nextThermalMaskUpdate = followEveryFeed
                ? 0f
                : Time.unscaledTime + interval;
            _performance?.Begin(PerfSection.ThermalMask);
            _thermalGlow.CopyVisibleUnits(_thermalMaskUnits);
            _thermalMaskUnitSet.Clear();
            for (int i = 0; i < _thermalMaskUnits.Count; i++)
            {
                if (_thermalMaskUnits[i] != null)
                {
                    _thermalMaskUnitSet.Add(_thermalMaskUnits[i]);
                }
            }
            float maxRange = Mathf.Clamp(
                _irGlowMaxRange.Value,
                500f,
                15000f);
            float fadeStart = maxRange * 0.8f;

            // Ensure target-list aircraft/ground/ships still receive a mesh
            // silhouette when they have no active heat candidate. Buildings
            // remain excluded from the thermal mask.
            List<Unit> maskTargets = aircraft != null &&
                                     aircraft.weaponManager != null
                ? aircraft.weaponManager.GetTargetList()
                : null;
            if (maskTargets != null)
            {
                for (int i = 0; i < maskTargets.Count; i++)
                {
                    if (_thermalMaskUnitSet.Count >= MaxThermalMaskUnits)
                    {
                        break;
                    }

                    Unit unit = maskTargets[i];
                    if (unit == null ||
                        unit == aircraft ||
                        unit.disabled ||
                        unit.transform == null ||
                        (!(unit is Aircraft) &&
                         !(unit is GroundVehicle) &&
                         !(unit is Ship)) ||
                        (unit is Aircraft && !_irGlowAircraft.Value) ||
                        (unit is GroundVehicle && !_irGlowGround.Value) ||
                        (unit is Ship && !_irGlowShips.Value) ||
                        _thermalMaskUnitSet.Contains(unit) ||
                        _thermalMaskUnitSet.Count >= MaxThermalMaskUnits)
                    {
                        continue;
                    }

                    Vector3 viewport =
                        _flirRig.Camera.WorldToViewportPoint(
                            unit.transform.position);
                    if (viewport.z <= 0f ||
                        viewport.x < -0.2f ||
                        viewport.x > 1.2f ||
                        viewport.y < -0.2f ||
                        viewport.y > 1.2f)
                    {
                        continue;
                    }

                    float distance = Vector3.Distance(
                        _flirRig.Camera.transform.position,
                        unit.transform.position);
                    if (distance > maxRange)
                    {
                        continue;
                    }

                    _thermalMaskUnits.Add(unit);
                    _thermalMaskUnitSet.Add(unit);
                }
            }

            // Marker/tracking contacts do not always survive the thermal
            // candidate filters. Add live class-valid tracked units so the
            // mesh silhouette population matches the marker population.
            FactionHQ thermalHq = aircraft != null
                ? aircraft.NetworkHQ
                : null;
            if (thermalHq != null)
            {
                foreach (KeyValuePair<PersistentID, TrackingInfo> entry
                         in thermalHq.trackingDatabase)
                {
                    if (_thermalMaskUnitSet.Count >= MaxThermalMaskUnits)
                    {
                        break;
                    }

                    TrackingInfo info = entry.Value;
                    Unit unit;
                    if (info == null ||
                        !info.Observed() ||
                        !info.TryGetUnit(out unit) ||
                        unit == null ||
                        unit == aircraft ||
                        unit.disabled ||
                        unit.transform == null ||
                        (!(unit is Aircraft) &&
                         !(unit is GroundVehicle) &&
                         !(unit is Ship)) ||
                        (unit is Aircraft && !_irGlowAircraft.Value) ||
                        (unit is GroundVehicle && !_irGlowGround.Value) ||
                        (unit is Ship && !_irGlowShips.Value) ||
                        _thermalMaskUnitSet.Contains(unit) ||
                        _thermalMaskUnitSet.Count >= MaxThermalMaskUnits)
                    {
                        continue;
                    }

                    Vector3 viewport =
                        _flirRig.Camera.WorldToViewportPoint(
                            unit.transform.position);
                    if (viewport.z <= 0f ||
                        viewport.x < -0.2f ||
                        viewport.x > 1.2f ||
                        viewport.y < -0.2f ||
                        viewport.y > 1.2f)
                    {
                        continue;
                    }

                    float distance = Vector3.Distance(
                        _flirRig.Camera.transform.position,
                        unit.transform.position);
                    if (distance > maxRange)
                    {
                        continue;
                    }

                    _thermalMaskUnits.Add(unit);
                    _thermalMaskUnitSet.Add(unit);
                }
            }

            if (_thermalMaskUnits.Count > MaxThermalMaskUnits)
            {
                _thermalMaskUnits.RemoveRange(
                    MaxThermalMaskUnits,
                    _thermalMaskUnits.Count - MaxThermalMaskUnits);
                _thermalMaskUnitSet.Clear();
                for (int i = 0; i < _thermalMaskUnits.Count; i++)
                {
                    if (_thermalMaskUnits[i] != null)
                    {
                        _thermalMaskUnitSet.Add(_thermalMaskUnits[i]);
                    }
                }
            }

            _thermalMaskIntensities.Clear();
            float bodyGlow = Mathf.Clamp(
                _irGlowAircraftIRBody.Value,
                0f,
                1.5f);
            float shipBodyGlow = Mathf.Clamp(
                _irGlowShipBody.Value,
                0f,
                1f);
            Vector3 maskCameraPosition =
                _flirRig.Camera.transform.position;
            for (int i = 0; i < _thermalMaskUnits.Count; i++)
            {
                Unit unit = _thermalMaskUnits[i];
                if (unit == null || unit.transform == null)
                {
                    _thermalMaskIntensities.Add(0f);
                    continue;
                }

                float raw = _thermalGlow.GetUnitSignature(unit);
                if (unit is Aircraft)
                {
                    // The cockpit IR gauge is the authoritative aircraft
                    // heat value; use whichever source is hotter.
                    raw = Mathf.Max(
                        raw,
                        _thermalGlow.GetUnitIRIntensity(unit));
                }

                float heat01 = Mathf.Clamp01(raw / 12f);
                float normalized;
                if (unit is Ship)
                {
                    // Ships have no IR gauge. Lift the low end so an idle
                    // hull is visible but still clearly cooler than a
                    // moving ship.
                    normalized = Mathf.Pow(heat01, 0.55f) *
                                 shipBodyGlow;
                }
                else
                {
                    normalized = Mathf.Pow(heat01, 0.8f);
                    if (unit is Aircraft)
                    {
                        normalized = Mathf.Clamp01(
                            normalized * bodyGlow * 1.5f);
                    }
                }

                float distance = Vector3.Distance(
                    maskCameraPosition,
                    unit.transform.position);
                float fadeT = Mathf.InverseLerp(
                    fadeStart,
                    maxRange,
                    distance);
                normalized *= 1f - Mathf.SmoothStep(0f, 1f, fadeT);
                if (distance >= maxRange)
                {
                    normalized = 0f;
                }

                // Keep a visible mesh floor for aircraft and ships even
                // when their heat signature is cold. Ground vehicles have
                // the dedicated GroundMinimumIntensity floor in the mask
                // renderer.
                if (unit is Aircraft)
                {
                    normalized = Mathf.Max(normalized, 0.18f);
                }
                else if (unit is Ship)
                {
                    normalized = Mathf.Max(normalized, 0.12f);
                }

                _thermalMaskIntensities.Add(
                    Mathf.Clamp01(normalized));
            }

            _thermalMaskRenderer.Ensure(
                _thermalBodyMaskShader != null
                    ? _thermalBodyMaskShader
                    : _targetMaskShader);
            _thermalMaskRenderer.AfterburnerPlumeMesh =
                _plumeEnabled.Value &&
                _irGlowSilhouetteFill.Value &&
                _plumeRenderer != null &&
                _plumeRenderer.MaskReady
                    ? _plumeRenderer.MaskMesh
                    : null;
            _thermalMaskRenderer.DiagnosticLog =
                _thermalMaskDiagnostics.Value;
            _thermalMaskRenderer.BodyPartGradient =
                Mathf.Clamp01(_irGlowBodyPartGradient.Value);
            _thermalMaskRenderer.GroundMinimumIntensity =
                Mathf.Clamp01(_irGlowGroundBody.Value);
            _thermalMaskRenderer.SetBuildProjection(_feedVp);
            _thermalMaskRenderer.Update(
                _flirRig.Camera,
                _flirRig.Texture,
                _thermalBodyResolutionScale.Value,
                _thermalMaskUnits,
                _thermalMaskIntensities,
                enabled);
            _thermalMaskRenderer.Render();
            _performance?.End(PerfSection.ThermalMask);
        }

        private void UpdateFireEffectMask()
        {
            if (_flirRig == null ||
                _flirRig.Camera == null ||
                _flirRig.Texture == null)
            {
                    ClearFireMaskGlobals();
                return;
            }

            // The legacy radial fire mask is retired. Raw particles own
            // the FLIR fire look; only the afterburner/missile plume
            // overlay remains live in this path.
            ClearFireMaskOnlyGlobals();
            _performance?.Begin(PerfSection.FireMask);
            UpdateThermalPlumeOverlay();
            _performance?.End(PerfSection.FireMask);
        }

        private void UpdateThermalPlumeOverlay()
        {
            if (GetEffectiveVisionMode() != SeeThroughMode.FLIR)
            {
                _plumeRenderer?.SetActive(false);
                return;
            }
            bool plumeEnabled =
                _plumeEnabled.Value &&
                _plumeShader != null &&
                _plumeRenderer != null &&
                MaskDepthPrefill.IsAvailable;
            if (plumeEnabled)
            {
                _plumeRenderer.Ensure(_plumeShader);
                _plumeRenderer.LocalAircraft = _profileAircraft;
                _plumeRenderer.PlumeLength = _plumeLength.Value;
                _plumeRenderer.PlumeWidth = _plumeWidth.Value;
                _plumeRenderer.MissilePlumeLength =
                    _missilePlumeLength.Value;
                _plumeRenderer.MissilePlumeWidth =
                    _missilePlumeWidth.Value;
                _plumeRenderer.PlumeTurbulence = _plumeTurbulence.Value;
                _plumeRenderer.PlumeOpacity = _plumeOpacity.Value;
                _plumeRenderer.Update(
                    _flirRig.Camera,
                    _flirRig.Texture,
                    _fireMaskResolutionScale.Value,
                    Mathf.Min(
                        _plumeMaxRange.Value,
                        _irGlowMaxRange.Value),
                    _profileAircraft,
                    true);
                _plumeRenderer.Render();
            }
            else
            {
                _plumeRenderer?.SetActive(false);
            }

            bool plumeActive =
                plumeEnabled &&
                _plumeRenderer != null &&
                _plumeRenderer.IsActive &&
                _plumeRenderer.Texture != null;
            Shader.SetGlobalTexture(
                PilotVisionGlobals.ThermalPlumeMask,
                plumeActive
                    ? (Texture)_plumeRenderer.Texture
                    : Texture2D.blackTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalPlumeActive,
                plumeActive ? 1f : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalPlumeOpacity,
                plumeActive
                    ? Mathf.Clamp01(_plumeOpacity.Value)
                    : 0f);
        }

        private readonly System.Text.StringBuilder _recorderBuilder =
            new System.Text.StringBuilder(192);

        private void EnsureAnchorMarker()
        {
            if (_anchorMarker != null)
            {
                return;
            }

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            if (shader == null)
            {
                return;
            }

            _anchorMarker = new GameObject(
                "SeeThroughAirframe_AnchorMarker");
            _anchorMarker.hideFlags = HideFlags.DontSave;

            Mesh mesh = new Mesh
            {
                name = "PilotVisionAnchorMarker"
            };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            MeshFilter filter = _anchorMarker.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            _anchorMarkerRenderer =
                _anchorMarker.AddComponent<MeshRenderer>();
            _anchorMarkerMaterial = new Material(shader)
            {
                name = "PilotVisionAnchorMarker",
                hideFlags = HideFlags.DontSave
            };
            Color markerColor = new Color(1f, 0.1f, 1f, 1f);
            if (_anchorMarkerMaterial.HasProperty("_BaseColor"))
            {
                _anchorMarkerMaterial.SetColor(
                    "_BaseColor",
                    markerColor);
            }

            if (_anchorMarkerMaterial.HasProperty("_Color"))
            {
                _anchorMarkerMaterial.SetColor("_Color", markerColor);
            }
            _anchorMarkerRenderer.sharedMaterial =
                _anchorMarkerMaterial;
            _anchorMarkerRenderer.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            _anchorMarkerRenderer.receiveShadows = false;
            _anchorMarkerRenderer.enabled = false;
        }

        private void UpdateAnchorMarker(bool visible)
        {
            EnsureAnchorMarker();
            if (_anchorMarkerRenderer == null)
            {
                return;
            }

            if (!visible ||
                _explosionDirector == null ||
                _explosionDirector.Strongest == null)
            {
                _anchorMarkerRenderer.enabled = false;
                return;
            }

            ExplosionInstance strongest = _explosionDirector.Strongest;
            Transform marker = _anchorMarker.transform;
            marker.position = strongest.Position + Vector3.up * 2f;
            Camera camera = _flirRig != null ? _flirRig.Camera : null;
            if (camera != null)
            {
                marker.rotation = camera.transform.rotation;
                float scale = Mathf.Clamp(
                    Vector3.Distance(
                        camera.transform.position,
                        strongest.Position) * 0.01f,
                    2f,
                    8f);
                marker.localScale = new Vector3(scale, scale, scale);
            }

            _anchorMarkerRenderer.enabled = true;
        }

        private static bool IsStorageTankRenderer(Transform transform)
        {
            if (transform == null)
            {
                return false;
            }

            Transform current = transform;
            for (int i = 0; i < 8 && current != null; i++)
            {
                string name = current.name;
                if (name.IndexOf(
                        "fire_storagetank",
                        StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf(
                        "storagetankexplosion",
                        StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf(
                        "storagetank",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        private void RefreshStorageTankRenderers()
        {
            if (Time.unscaledTime < _nextStorageTankScan)
            {
                return;
            }

            _nextStorageTankScan = Time.unscaledTime + 0.5f;
            _storageTankRenderers.Clear();
            _storageTankRendererIds.Clear();

            ParticleSystemRenderer[] all =
                UnityEngine.Object.FindObjectsByType<
                    ParticleSystemRenderer>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                ParticleSystemRenderer renderer = all[i];
                if (renderer == null ||
                    !IsStorageTankRenderer(renderer.transform))
                {
                    continue;
                }

                _storageTankRenderers.Add(renderer);
                _storageTankRendererIds.Add(
                    renderer.GetInstanceID());
            }

            if (_explosionDirector == null)
            {
                return;
            }

            IReadOnlyList<ExplosionInstance> active =
                _explosionDirector.Active;
            for (int i = 0; i < active.Count; i++)
            {
                ExplosionInstance instance = active[i];
                if (instance == null ||
                    instance.PrefabName == null ||
                    instance.PrefabName.IndexOf(
                        "StorageTankExplosion",
                        StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                for (int s = 0; s < instance.PrefabSources.Count; s++)
                {
                    PrefabParticleSource source =
                        instance.PrefabSources[s];
                    if (source == null || source.Renderer == null)
                    {
                        continue;
                    }

                    if (_storageTankRendererIds.Add(
                            source.Renderer.GetInstanceID()))
                    {
                        _storageTankRenderers.Add(source.Renderer);
                    }
                }
            }
        }

        private void HideStorageTankForFeed(Camera camera)
        {
            RestoreStorageTankForFeed();
            if (GetEffectiveVisionMode() != SeeThroughMode.FLIR)
            {
                _lastStorageTankHidden = 0;
                UpdateInsideSmoke(false);
                return;
            }
            if (_explosionRawPassthrough != null &&
                _explosionRawPassthrough.Value)
            {
                // Raw passthrough must keep the base tank fire and smoke
                // visible. Suppression remains available for mask mode.
                _lastStorageTankHidden = 0;
                UpdateInsideSmoke(false);
                return;
            }

            if (_suppressTankSmoke == null ||
                !_suppressTankSmoke.Value)
            {
                UpdateInsideSmoke(false);
                return;
            }

            RefreshStorageTankRenderers();
            bool near = false;
            Vector3 position = camera != null
                ? camera.transform.position
                : Vector3.zero;
            for (int i = 0; i < _storageTankRenderers.Count; i++)
            {
                ParticleSystemRenderer renderer =
                    _storageTankRenderers[i];
                if (renderer == null)
                {
                    continue;
                }

                Bounds bounds = renderer.bounds;
                float margin = Mathf.Max(
                    2f,
                    bounds.extents.magnitude * 0.6f);
                if (bounds.SqrDistance(position) <= margin * margin)
                {
                    near = true;
                }

                if (!renderer.enabled)
                {
                    continue;
                }

                _storageTankHidden.Add(renderer);
                _storageTankPriorEnabled.Add(true);
                renderer.enabled = false;
            }

            _lastStorageTankHidden = _storageTankHidden.Count;
            UpdateInsideSmoke(near);
        }

        private void UpdateInsideSmoke(bool active)
        {
            _insideSmoke = active
                ? 1f
                : Mathf.MoveTowards(
                    _insideSmoke,
                    0f,
                    Time.unscaledDeltaTime * 2f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionInsideSmoke,
                Mathf.Clamp01(_insideSmoke));
        }

        private void RestoreStorageTankForFeed()
        {
            for (int i = 0; i < _storageTankHidden.Count; i++)
            {
                ParticleSystemRenderer renderer =
                    _storageTankHidden[i];
                if (renderer != null &&
                    !renderer.enabled &&
                    i < _storageTankPriorEnabled.Count &&
                    _storageTankPriorEnabled[i])
                {
                    renderer.enabled = true;
                }
            }

            _storageTankHidden.Clear();
            _storageTankPriorEnabled.Clear();
        }

        private void HideThermalParticlesForFeed()
        {
            RestoreThermalParticlesForFeed();
            if (_explosionRawPassthrough != null &&
                _explosionRawPassthrough.Value)
            {
                _lastHiddenFireRenderers = 0;
                _lastHiddenExplosionParticles = 0;
                return;
            }

            if (GetEffectiveVisionMode() != SeeThroughMode.FLIR ||
                _flirBlend <= 0.001f ||
                !MaskDepthPrefill.IsAvailable ||
                !_flirDepthValid ||
                _explosionOverhaulEnabled == null ||
                !_explosionOverhaulEnabled.Value ||
                _explosionMaskShader == null)
            {
                _lastHiddenFireRenderers = 0;
                _lastHiddenExplosionParticles = 0;
                return;
            }

            if (_explosionDirector != null &&
                _explosionMaskRenderer != null &&
                _explosionMaskRenderer.PrefabMode &&
                _explosionMaskRenderer.HasContent &&
                _explosionDirector.ActiveCount > 0)
            {
                IReadOnlyList<ExplosionInstance> active =
                    _explosionDirector.Active;
                for (int i = 0; i < active.Count; i++)
                {
                    ExplosionInstance instance = active[i];
                    if (instance == null)
                    {
                        continue;
                    }

                    List<PrefabParticleSource> sources =
                        instance.PrefabSources;
                    if (sources == null)
                    {
                        continue;
                    }

                    for (int s = 0; s < sources.Count; s++)
                    {
                        PrefabParticleSource source = sources[s];
                        if (source != null &&
                            source.Renderer != null &&
                            _explosionMaskRenderer
                                .IsPrefabSourceAccepted(
                                    source.Renderer))
                        {
                            HideThermalRenderer(source.Renderer);
                        }
                    }
                }
            }

            _lastHiddenFireRenderers = 0;
            _lastHiddenExplosionParticles = 0;
            foreach (KeyValuePair<ParticleSystemRenderer, bool> entry in
                     _thermalHiddenRenderers)
            {
                if (entry.Key == null)
                {
                    continue;
                }

                if (entry.Key.name.IndexOf(
                        "explosion",
                        StringComparison.OrdinalIgnoreCase) >= 0 ||
                    entry.Key.name.IndexOf(
                        "fireball",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _lastHiddenExplosionParticles++;
                }
                else
                {
                    _lastHiddenFireRenderers++;
                }
            }
        }

        private void HideThermalRenderer(
            ParticleSystemRenderer renderer)
        {
            if (renderer == null ||
                !renderer.enabled ||
                _thermalHiddenRenderers.ContainsKey(renderer))
            {
                return;
            }

            _thermalHiddenRenderers[renderer] = true;
            renderer.enabled = false;
        }

        private void RestoreThermalParticlesForFeed()
        {
            foreach (KeyValuePair<ParticleSystemRenderer, bool> entry in
                     _thermalHiddenRenderers)
            {
                if (entry.Key != null)
                {
                    entry.Key.enabled = entry.Value;
                }
            }

            _thermalHiddenRenderers.Clear();
        }

        private void HideExplosionForFeed(Camera camera)
        {
            RestoreExplosionForFeed();
            if (_explosionRawPassthrough != null &&
                _explosionRawPassthrough.Value)
            {
                _lastExplosionHiddenLights = 0;
                _lastExplosionHiddenFlashRenderers = 0;
                return;
            }

            if (_explosionDirector == null ||
                _explosionOverhaulEnabled == null ||
                !_explosionOverhaulEnabled.Value ||
                _explosionMaskShader == null ||
                GetEffectiveVisionMode() != SeeThroughMode.FLIR ||
                _flirBlend <= 0.001f ||
                !MaskDepthPrefill.IsAvailable ||
                !_flirDepthValid ||
                _explosionDirector.ActiveCount <= 0 ||
                _explosionMaskRenderer == null ||
                !_explosionMaskRenderer.PrefabMode ||
                !_explosionMaskRenderer.HasContent)
            {
                _lastExplosionHiddenLights = 0;
                _lastExplosionHiddenFlashRenderers = 0;
                return;
            }

            IReadOnlyList<ExplosionInstance> active =
                _explosionDirector.Active;
            for (int i = 0; i < active.Count; i++)
            {
                ExplosionInstance instance = active[i];
                if (instance == null)
                {
                    continue;
                }

                Light light = instance.PrefabLight;
                if (light != null && light.enabled)
                {
                    _explosionHiddenLights[light] = true;
                    light.enabled = false;
                }

                List<PrefabParticleSource> sources =
                    instance.PrefabSources;
                if (sources == null)
                {
                    continue;
                }

                for (int s = 0; s < sources.Count; s++)
                {
                    PrefabParticleSource source = sources[s];
                    if (source == null ||
                        source.Renderer == null ||
                        source.Class != ExplosionParticleClass.Flash ||
                        !source.Renderer.enabled)
                    {
                        continue;
                    }

                    _explosionHiddenFlashRenderers[source.Renderer] = true;
                    source.Renderer.enabled = false;
                }
            }

            _lastExplosionHiddenLights =
                _explosionHiddenLights.Count;
            _lastExplosionHiddenFlashRenderers =
                _explosionHiddenFlashRenderers.Count;
        }

        private void RestoreExplosionForFeed()
        {
            foreach (KeyValuePair<Light, bool> entry in
                     _explosionHiddenLights)
            {
                if (entry.Key != null)
                {
                    entry.Key.enabled = entry.Value;
                }
            }

            _explosionHiddenLights.Clear();
            foreach (KeyValuePair<ParticleSystemRenderer, bool> entry in
                     _explosionHiddenFlashRenderers)
            {
                if (entry.Key != null)
                {
                    entry.Key.enabled = entry.Value;
                }
            }

            _explosionHiddenFlashRenderers.Clear();
        }

        private void DisposeAnchorMarker()
        {
            if (_anchorMarker != null)
            {
                UnityEngine.Object.Destroy(_anchorMarker);
                _anchorMarker = null;
                _anchorMarkerRenderer = null;
            }

            if (_anchorMarkerMaterial != null)
            {
                UnityEngine.Object.Destroy(_anchorMarkerMaterial);
                _anchorMarkerMaterial = null;
            }
        }

        private void UpdateFlightRecorder()
        {
            if (Time.unscaledTime < _nextRecorderSample)
            {
                return;
            }

            _nextRecorderSample = Time.unscaledTime + 0.1f;
            System.Text.StringBuilder row = _recorderBuilder;
            row.Length = 0;
            row.Append("t=").Append(Time.time.ToString("0.0"));
            row.Append(" u=").Append(Time.unscaledTime.ToString("0.00"));
            row.Append(" z=").Append(_zoom.ToString("0.00"));
            row.Append(" fm=").Append(_feedFrameMs.ToString("0.00"));
            row.Append(" fps=").Append(
                (1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f))
                    .ToString("0"));
            row.Append(" feed=").Append(_effectiveFeedRate.ToString("0"));
            row.Append(" fa=").Append(_maskFeedAgeMs.ToString("0"));
            row.Append(" mb=").Append(_maskBuildRate.ToString("0"));

            Camera camera = _flirRig != null ? _flirRig.Camera : null;
            if (camera != null)
            {
                Vector3 position = camera.transform.position;
                Vector3 rotation = camera.transform.eulerAngles;
                row.Append(" cam=")
                    .Append(position.x.ToString("0")).Append(',')
                    .Append(position.y.ToString("0")).Append(',')
                    .Append(position.z.ToString("0"));
                row.Append(" rot=")
                    .Append(rotation.x.ToString("0")).Append(',')
                    .Append(rotation.y.ToString("0")).Append(',')
                    .Append(rotation.z.ToString("0"));
                row.Append(" fov=").Append(
                    camera.fieldOfView.ToString("0.00"));
                if (_flirRig != null)
                {
                    row.Append(" pfov=")
                        .Append(_flirRig.ProjectionFov.ToString("0.00"));
                    row.Append(" base=")
                        .Append(_flirRig.BaseFov.ToString("0.00"));
                }
            }

            ExplosionMaskRenderer mask = _explosionMaskRenderer;
            row.Append(" q=").Append(mask != null ? mask.QuadCount : 0);
            row.Append(" r=").Append(
                mask != null
                    ? mask.MaskRadius.ToString("0.0")
                    : "0.0");
            row.Append(" vg=").Append(
                mask != null ? mask.VisibleGroups : 0);
            row.Append(" md=").Append(
                mask != null
                    ? mask.MaskCenterDeltaWorld.magnitude
                        .ToString("0.00")
                    : "0.00");

            ExplosionInstance strongest = _explosionDirector != null
                ? _explosionDirector.Strongest
                : null;
            if (strongest != null)
            {
                Vector3 anchor = strongest.Position;
                Vector3 anchorViewport = Vector3.zero;
                if (_feedPending || _feedVpAgeFrames > 0)
                {
                    Vector4 clip = _feedVp * new Vector4(
                        anchor.x,
                        anchor.y,
                        anchor.z,
                        1f);
                    if (clip.w > 0.0001f)
                    {
                        anchorViewport = new Vector3(
                            (clip.x / clip.w) * 0.5f + 0.5f,
                            1f - ((clip.y / clip.w) * 0.5f + 0.5f),
                            0f);
                    }
                }

                Vector3 maskViewport = mask != null
                    ? mask.MaskCenterViewport
                    : Vector3.zero;
                row.Append(" as=")
                    .Append(anchorViewport.x.ToString("0.000"))
                    .Append(',')
                    .Append(anchorViewport.y.ToString("0.000"));
                row.Append(" ms=")
                    .Append(maskViewport.x.ToString("0.000"))
                    .Append(',')
                    .Append(maskViewport.y.ToString("0.000"));
                row.Append(" sd=")
                    .Append(
                        Vector2.Distance(
                            new Vector2(
                                anchorViewport.x,
                                anchorViewport.y),
                            new Vector2(
                                maskViewport.x,
                                maskViewport.y))
                        .ToString("0.000"));

                row.Append(" g=").Append(strongest.Id)
                    .Append(':')
                    .Append(strongest.Position.ToString("0"))
                    .Append(':')
                    .Append(ExplosionProfile.YieldLabel(
                        strongest.YieldKg))
                    .Append(':')
                    .Append(strongest.MergedEvents);
            }

            if (_recorderLines.Count >= RecorderCapacity)
            {
                _recorderLines.RemoveAt(0);
            }

            _recorderLines.Add(row.ToString());
        }

        private ReportEntry[] BuildAssertionEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            ExplosionInstance strongest = _explosionDirector != null
                ? _explosionDirector.Strongest
                : null;
            ExplosionMaskRenderer mask = _explosionMaskRenderer;
            bool maskOn = mask != null && mask.HasContent;
            float groupExtent;
            float groupOffset;
            float groupMerge;
            GroupExtremes(
                out groupExtent,
                out groupOffset,
                out groupMerge);
            float extentLimit = mask != null
                ? mask.MaskExtentLimit
                : 90f;

            AddAssertion(
                entries,
                "AnchorStatic",
                strongest == null
                    ? (bool?)null
                    : strongest.MaxDrift <= 0.5f,
                strongest == null
                    ? "no active group"
                    : strongest.MaxDrift.ToString("0.00") +
                      " m (limit 0.50)");

            AddAssertion(
                entries,
                "AnchorNotCameraCoupled",
                strongest == null
                    ? (bool?)null
                    : Mathf.Abs(strongest.Coupling) <= 0.2f,
                strongest == null
                    ? "no active group"
                    : strongest.Coupling.ToString("0.00") +
                      " (limit 0.20)");

            AddAssertion(
                entries,
                "MaskWorldLocked",
                maskOn
                    ? (bool?)(mask.MaskCenterDeltaWorld.magnitude <= 0.5f)
                    : null,
                maskOn
                    ? mask.MaskCenterDeltaWorld.magnitude.ToString(
                        "0.00") + " m/s (limit 0.50)"
                    : "mask inactive");

            AddAssertion(
                entries,
                "GroupExtentSane",
                maskOn
                    ? (bool?)(groupExtent <= extentLimit)
                    : null,
                maskOn
                    ? groupExtent.ToString("0.0") +
                      " m (limit " + extentLimit.ToString("0") + ")"
                    : "mask inactive");

            AddAssertion(
                entries,
                "MaskFollowsFeed",
                maskOn
                    ? (bool?)(!(_explosionMaskFeedSync == null ||
                                 _explosionMaskFeedSync.Value) ||
                              _feedVpAgeFrames <= 1)
                    : null,
                maskOn
                    ? _feedVpAgeFrames.ToString() +
                      " frame vp age (limit 1)"
                    : "mask inactive");

            AddAssertion(
                entries,
                "GroupAnchorOffsetSane",
                strongest == null
                    ? (bool?)null
                    : groupOffset <= 25f,
                strongest == null
                    ? "no active group"
                    : groupOffset.ToString("0.0") +
                      " m (limit 25)");

            AddAssertion(
                entries,
                "GroupNotAbsorbing",
                strongest == null
                    ? (bool?)null
                    : groupMerge <= 40f,
                strongest == null
                    ? "no active group"
                    : groupMerge.ToString("0.0") +
                      " m merge spread (limit 40)");

            AddAssertion(
                entries,
                "NoUnitBoundGroups",
                _explosionDirector == null
                    ? (bool?)null
                    : CountUnitBoundGroups() == 0,
                _explosionDirector == null
                    ? "no director"
                    : CountUnitBoundGroups().ToString() +
                      " groups (limit 0)");

            AddAssertion(
                entries,
                "ResetCountSane",
                _explosionResetCount <= 3,
                _explosionResetCount.ToString() + " (limit 3)");

            bool hasStrategic = false;
            bool strongestStrategic = strongest != null &&
                strongest.Profile.Strategic;
            if (_explosionDirector != null)
            {
                IReadOnlyList<ExplosionInstance> active =
                    _explosionDirector.Active;
                for (int i = 0; i < active.Count; i++)
                {
                    if (active[i].Profile.Strategic)
                    {
                        hasStrategic = true;
                    }
                }
            }

            AddAssertion(
                entries,
                "NukeSeparateGroup",
                hasStrategic
                    ? (bool?)strongestStrategic
                    : null,
                hasStrategic
                    ? (strongestStrategic
                        ? "strategic is strongest"
                        : "strategic merged into non-strategic")
                    : "no strategic group");

            return entries.ToArray();
        }

        private void GroupExtremes(
            out float maxExtent,
            out float maxOffset,
            out float maxMerge)
        {
            maxExtent = 0f;
            maxOffset = 0f;
            maxMerge = 0f;
            if (_explosionDirector == null)
            {
                return;
            }

            IReadOnlyList<ExplosionInstance> active =
                _explosionDirector.Active;
            for (int i = 0; i < active.Count; i++)
            {
                ExplosionInstance group = active[i];
                if (group.CloudExtent > maxExtent)
                {
                    maxExtent = group.CloudExtent;
                }

                float offset = Vector3.Distance(
                    group.Position,
                    group.AnchorPosition);
                if (offset > maxOffset)
                {
                    maxOffset = offset;
                }

                if (group.MaxMergeDistance > maxMerge)
                {
                    maxMerge = group.MaxMergeDistance;
                }
            }
        }

        private float MaskSpread()
        {
            if (_explosionDirector == null)
            {
                return 0f;
            }

            IReadOnlyList<ExplosionInstance> active =
                _explosionDirector.Active;
            float spread = 0f;
            for (int i = 0; i < active.Count; i++)
            {
                for (int j = i + 1; j < active.Count; j++)
                {
                    float distance = Vector3.Distance(
                        active[i].Position,
                        active[j].Position);
                    if (distance > spread)
                    {
                        spread = distance;
                    }
                }
            }

            return spread;
        }

        private int CountUnitBoundGroups()
        {
            if (_explosionDirector == null)
            {
                return 0;
            }

            int count = 0;
            IReadOnlyList<ExplosionInstance> active =
                _explosionDirector.Active;
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].UnitBound)
                {
                    count++;
                }
            }

            return count;
        }

        private static void AddAssertion(
            List<ReportEntry> entries,
            string name,
            bool? pass,
            string detail)
        {
            entries.Add(new ReportEntry(
                name,
                (pass == null
                    ? "SKIP"
                    : pass.Value ? "PASS" : "FAIL") + " " + detail));
        }

        private void UpdateExplosionMask()
        {
            if (_explosionMaskRenderer == null ||
                _explosionMaskShader == null ||
                _explosionDirector == null ||
                _flirRig == null ||
                _flirRig.Camera == null ||
                _flirRig.Texture == null)
            {
                _explosionMaskRenderer?.SetActive(false);
                ClearExplosionGlobals();
                _feedPending = false;
                return;
            }

            bool enabled =
                _explosionOverhaulEnabled.Value &&
                GetEffectiveVisionMode() != SeeThroughMode.Off &&
                _flirBlend > 0.001f &&
                MaskDepthPrefill.IsAvailable;
            if (_explosionRawPassthrough != null &&
                _explosionRawPassthrough.Value)
            {
                _explosionMaskRenderer.SetActive(false);
                ClearExplosionGlobals();
                _feedPending = false;
                return;
            }

            if (!enabled)
            {
                _explosionMaskRenderer.SetActive(false);
                ClearExplosionGlobals();
                _feedPending = false;
                return;
            }

            if (_explosionDirector.ActiveCount <= 0)
            {
                _explosionMaskRenderer.SetActive(false);
                ClearExplosionGlobals();
                _feedPending = false;
                return;
            }

            // The displayed feed image is always the previous FLIR render.
            // Build the mask one frame after that render, projected with the
            // exact matrices captured at it, so the two images share a pose.
            bool followFeed =
                _explosionMaskFeedSync == null ||
                _explosionMaskFeedSync.Value;
            if (followFeed && !_feedPending)
            {
                return;
            }

            _maskFeedAgeMs = _lastFeedRenderTime > 0f
                ? (Time.unscaledTime - _lastFeedRenderTime) * 1000f
                : 0f;

            _explosionMaskRenderer.Ensure(_explosionMaskShader);
            _explosionMaskRenderer.AllowHeavyLive =
                _explosionLiveHeavy.Value;
            _explosionMaskRenderer.DebugMode =
                _explosionDebug.Value;
            _explosionMaskRenderer.NukeGlowEnabled =
                _explosionNukeGlowEnabled.Value;
            _explosionMaskRenderer.NukeGlowOpacity = 1f;
            _explosionMaskRenderer.SmokeRiseLimit =
                _explosionSmokeRiseLimit != null
                    ? Mathf.Clamp(
                        _explosionSmokeRiseLimit.Value,
                        0f,
                        1f)
                    : 0.15f;
            _explosionMaskRenderer.MaskExtentLimit =
                _explosionMaskExtentLimit != null
                    ? Mathf.Clamp(
                        _explosionMaskExtentLimit.Value,
                        0f,
                        500f)
                    : 90f;
            _explosionMaskRenderer.DustRadiusScale =
                _explosionDustRadiusScale != null
                    ? Mathf.Clamp(
                        _explosionDustRadiusScale.Value,
                        0.05f,
                        1f)
                    : 0.35f;
            _explosionMaskRenderer.DebrisExtentScale =
                _explosionDebrisExtentScale != null
                    ? Mathf.Clamp(
                        _explosionDebrisExtentScale.Value,
                        0.05f,
                        1f)
                    : 0.45f;
            _explosionMaskRenderer.MaskDrawMaxAge =
                _explosionMaskDrawMaxAge != null
                    ? Mathf.Clamp(
                        _explosionMaskDrawMaxAge.Value,
                        1f,
                        60f)
                    : 12f;
            _explosionMaskRenderer.PrefabMode = true;
            _explosionMaskRenderer.NaturalMode =
                _currentMode != SeeThroughMode.FLIR;
            _explosionDirector.MaxActive = Mathf.Clamp(
                _explosionMaxActive.Value,
                1,
                16);
            _explosionDirector.DebugLog = _explosionDebug.Value;
            _performance?.Begin(PerfSection.ExplosionMask);
            if (followFeed)
            {
                _explosionMaskRenderer.SetBuildProjection(
                    _feedVp,
                    _feedRight,
                    _feedUp);
                _maskBuildPoseDelta = Vector3.Distance(
                    _feedPos,
                    _flirRig.Camera.transform.position);
                _feedVpAgeFrames = 1;
                _feedPending = false;
            }
            else
            {
                _maskBuildPoseDelta = 0f;
                _feedVpAgeFrames = 0;
            }

            if (_suppressTankSmoke != null &&
                _suppressTankSmoke.Value)
            {
                RefreshStorageTankRenderers();
                _explosionMaskRenderer.SuppressedPrefabRendererIds =
                    _storageTankRendererIds;
            }
            else
            {
                _explosionMaskRenderer.SuppressedPrefabRendererIds =
                    null;
            }

            _explosionMaskRenderer.Update(
                _flirRig.Camera,
                _flirRig.Texture,
                Mathf.Clamp01(_explosionMaskScale.Value),
                _explosionDirector,
                true,
                _explosionLiveParticles.Value,
                _explosionStrategicLive.Value,
                Mathf.Clamp(_explosionIntensity.Value, 0.1f, 2f),
                _explosionSyntheticShockwave.Value
                    ? Mathf.Clamp(
                        _explosionShockwave.Value,
                        0f,
                        1.5f)
                    : 0f);
            _performance?.End(PerfSection.ExplosionMask);

            _maskBuildCount++;
            _maskRateWindowCount++;
            if (_maskRateWindowStart <= 0f)
            {
                _maskRateWindowStart = Time.unscaledTime;
            }
            else
            {
                float rateElapsed =
                    Time.unscaledTime - _maskRateWindowStart;
                if (rateElapsed >= 1f)
                {
                    _maskBuildRate = _maskRateWindowCount /
                                     rateElapsed;
                    _maskRateWindowStart = Time.unscaledTime;
                    _maskRateWindowCount = 0;
                }
            }

            bool active =
                _explosionDirector.ActiveCount > 0 &&
                _explosionMaskRenderer.HasContent &&
                MaskDepthPrefill.IsAvailable;
            if (!active)
            {
                ClearExplosionGlobals();
                return;
            }

            float smokeDarken = Mathf.Clamp01(
                _explosionSmokeDarken.Value);
            float dustStrength = Mathf.Clamp01(
                _explosionDust.Value);
            ExplosionInstance strongest = _explosionDirector.Strongest;
            if (strongest != null && strongest.Profile != null)
            {
                if (strongest.Profile.Strategic)
                {
                    smokeDarken *= 0.50f;
                    dustStrength *= 0.35f;
                }
                else if (strongest.Profile.Class == ExplosionClass.Heavy)
                {
                    smokeDarken *= 0.80f;
                    dustStrength *= 0.75f;
                }
            }

            Shader.SetGlobalTexture(
                PilotVisionGlobals.ExplosionMask,
                active
                    ? (Texture)_explosionMaskRenderer.Texture
                    : Texture2D.blackTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionActive,
                active ? 1f : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionCoreBoost,
                Mathf.Clamp(
                    _explosionCoreBoost.Value,
                    0.25f,
                    3f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionSmokeDarken,
                smokeDarken);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionDust,
                dustStrength);

            bool naturalMode = GetEffectiveVisionMode() != SeeThroughMode.FLIR;
            Vector4 glow = Vector4.zero;
            Color glowColor = Color.white;
            if (active &&
                _explosionMaskRenderer != null &&
                _explosionMaskRenderer.MaskRadius > 0.1f &&
                _flirRig != null &&
                _flirRig.Camera != null)
            {
                Vector3 viewport =
                    _explosionMaskRenderer.MaskCenterViewport;
                if (viewport.z > 0f)
                {
                    float distance = Vector3.Distance(
                        _flirRig.Camera.transform.position,
                        _explosionMaskRenderer.MaskCenterWorld);
                    float halfFovTan = Mathf.Tan(
                        _flirRig.Camera.fieldOfView *
                        0.5f *
                        Mathf.Deg2Rad);
                    float radius =
                        _explosionMaskRenderer.MaskRadius /
                        Mathf.Max(distance * halfFovTan, 0.001f);
                    if (!naturalMode)
                    {
                        radius *= Mathf.Clamp(
                            _explosionGlowRadiusScale.Value,
                            0.5f,
                            3f);
                    }

                    radius = Mathf.Clamp(radius, 0.01f, 4.5f);
                    float strength = naturalMode
                        ? _explosionNaturalGlow.Value
                        : _explosionThermalGlow.Value;
                    glow = new Vector4(
                        viewport.x,
                        viewport.y,
                        radius,
                        strength);
                    glowColor = naturalMode
                        ? new Color(1f, 0.42f, 0.12f, viewport.z)
                        : new Color(1f, 1f, 1f, viewport.z);
                }
            }

            _lastExplosionGlowStrength = glow.w;
            Shader.SetGlobalVector(
                PilotVisionGlobals.ExplosionGlow,
                glow);
            SetShaderColor(
                PilotVisionGlobals.ExplosionGlowColor,
                glowColor);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionEmbers,
                naturalMode
                    ? _explosionNaturalEmbers.Value
                    : _explosionThermalEmbers.Value);

            bool nukeActive =
                strongest != null &&
                strongest.Profile != null &&
                strongest.Profile.Strategic &&
                _explosionNukeGlowEnabled.Value;
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionNukeActive,
                nukeActive ? 1f : 0f);
            SetShaderColor(
                PilotVisionGlobals.ExplosionNukeColor,
                _explosionNukeGlowColor.Value);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionNukeOpacity,
                Mathf.Clamp(
                    _explosionNukeGlowOpacity.Value,
                    0f,
                    0.6f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionShock,
                Mathf.Clamp01(_explosionDirector.Shock));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionDebug,
                _explosionDebug.Value ? 1f : 0f);
        }

        private void ClearExplosionGlobals()
        {
            Shader.SetGlobalTexture(
                PilotVisionGlobals.ExplosionMask,
                Texture2D.blackTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionActive,
                0f);
            Shader.SetGlobalVector(
                PilotVisionGlobals.ExplosionGlow,
                Vector4.zero);
            SetShaderColor(
                PilotVisionGlobals.ExplosionGlowColor,
                Color.white);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionEmbers,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionShock,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionNukeActive,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionNukeOpacity,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionCoreBoost,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionSmokeDarken,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionDust,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ExplosionDebug,
                0f);
            _lastExplosionGlowStrength = 0f;
        }

        private void ResetExplosionState(string reason)
        {
            if (string.Equals(
                    reason,
                    "start-session",
                    StringComparison.Ordinal))
            {
                // Count unexpected resets within one active session; normal
                // start/stop pairs used to trip the ResetCountSane assertion.
                _explosionResetCount = 0;
            }
            else
            {
                _explosionResetCount++;
            }
            _explosionDirectorActive = false;
            _explosionDirector?.Reset();
            _explosionMaskRenderer?.Reset();
            ExplosionEventHooks.Pending.Clear();
            _explosionRootIds.Clear();
            _explosionRendererIds.Clear();
            _explosionBlastVolumes.Clear();
            _thermalMaskRenderer?.Reset();
            _thermalMaskUnits.Clear();
            _thermalMaskUnitSet.Clear();
            _thermalGlow?.Reset();
            Shader.SetGlobalTexture(
                PilotVisionGlobals.ThermalMask,
                Texture2D.blackTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalMaskActive,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalMaskOpacity,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalHeatOpacity,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalEffectOpacity,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalCount,
                0f);
            if (_explosionDebug != null &&
                _explosionMaskRenderer != null)
            {
                _explosionMaskRenderer.DebugMode =
                    _explosionDebug.Value &&
                    (_explosionRawPassthrough == null ||
                     !_explosionRawPassthrough.Value);
            }

            ClearExplosionGlobals();
            RecordTesterLog(
                "Explosion state reset: " + reason);
        }


        private void ClearFireMaskOnlyGlobals()
        {
            Shader.SetGlobalTexture(
                PilotVisionGlobals.FireMask,
                Texture2D.blackTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FireMaskActive,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FireExplosionActive,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.HeatHazeOpacity,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FireMaskOpacity,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FireMaskGlow,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FireSmokeSuppression,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FireCoreBoost,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FireBloom,
                0f);
        }

        private void ClearFireMaskGlobals()
        {
            ClearFireMaskOnlyGlobals();
            Shader.SetGlobalTexture(
                PilotVisionGlobals.ThermalPlumeMask,
                Texture2D.blackTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalPlumeActive,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalPlumeOpacity,
                0f);
            ClearExplosionGlobals();
        }

        private void UpdateSensorEffects(Aircraft aircraft)
        {
            if (_sensorEffects == null)
            {
                return;
            }

            _sensorEffects.Update(
                aircraft,
                BuildSensorEffectSettings());
        }

        private SensorEffectSettings BuildSensorEffectSettings()
        {
            return new SensorEffectSettings
            {
                Enabled = _nukeEffectsEnabled.Value,
                YieldThresholdKilotons = _nukeYieldThreshold.Value,
                DistortionStrength = _nukeDistortionStrength.Value,
                DistortionDuration = _nukeDistortionDuration.Value,
                DistortionFrequency = _nukeDistortionFrequency.Value,
                DistortionPixelSize = _nukeDistortionPixelSize.Value,
                DeadPixels = _nukeDeadPixels.Value,
                DeadPixelCount = _nukeDeadPixelCount.Value,
                DeadPixelSize = _nukeDeadPixelSize.Value,
                DeadPixelStyle = _nukeDeadPixelStyle.Value,
                DeadPixelColor = _nukeDeadPixelColor.Value
            };
        }

        private void UpdateThermalGlow(Aircraft aircraft)
        {
            if (_thermalGlow == null)
            {
                return;
            }

            if (GetEffectiveVisionMode() != SeeThroughMode.FLIR ||
                _flirRig == null ||
                _flirRig.Camera == null ||
                _flirBlend <= 0.001f)
            {
                _thermalGlow.Clear();
                return;
            }

            if (_irGlowEnabled.Value)
            {
                bool followEveryFeed = IsHeadTrackingActive() &&
                                       _syncOverlaysToFeed.Value;
                float irInterval = followEveryFeed
                    ? 0f
                    : 1f / Mathf.Clamp(_irGlowUpdateRate.Value, 1f, 30f);
                if (!followEveryFeed &&
                    Time.unscaledTime < _nextThermalGlowUpdate)
                {
                    return;
                }
                _nextThermalGlowUpdate = followEveryFeed
                    ? 0f
                    : Time.unscaledTime + irInterval;
            }
            Color glowColor = Color.white;
            glowColor.a = 1f;
            ThermalGlowSettings settings = new ThermalGlowSettings
            {
                Enabled = _irGlowEnabled.Value,
                Intensity = _irGlowIntensity.Value,
                Color = glowColor,
                RadiusScale = _irGlowRadiusScale.Value,
                BodyHalo = _irGlowBodyHalo.Value,
                ExplosionHalo = _irGlowExplosionHalo.Value,
                ThermalBloom = _irGlowThermalBloom.Value,
                ThermalNoise = _irGlowThermalNoise.Value,
                MaxSources = _irGlowMaxSources.Value,
                MaxRange = _irGlowMaxRange.Value,
                UpdateRate = _irGlowUpdateRate.Value,
                Aircraft = _irGlowAircraft.Value,
                GroundVehicles = _irGlowGround.Value,
                Ships = _irGlowShips.Value,
                IncludeExplosions =
                    _irGlowExplosions.Value &&
                    (_explosionRawPassthrough != null &&
                     _explosionRawPassthrough.Value
                        ? _irGlowExplosionsRaw.Value
                        : (!_explosionOverhaulEnabled.Value ||
                           _explosionMaskShader == null)),
                AircraftIRBodyGlow =
                    _irGlowAircraftIRBody.Value,
                GroundBodyGlow = _irGlowGroundBody.Value,
                ShipBodyGlow = _irGlowShipBody.Value,
                GroundStrength = _irGlowGroundStrength.Value,
                ShipStrength = _irGlowShipStrength.Value,
                GroundIdleHeat = _irGlowGroundIdle.Value,
                GroundMovingHeat = _irGlowGroundMoving.Value,
                GroundFiringHeat = _irGlowGroundFiring.Value,
                ShipIdleHeat = _irGlowShipIdle.Value,
                ShipThrottleHeat = _irGlowShipThrottle.Value,
                MuzzleHeat = _irGlowMuzzle.Value,
                BurningHeat = _irGlowBurning.Value,
                FiringHeatBuildRate = _irGlowFiringBuildRate.Value,
                FiringHeatCoolRate = _irGlowFiringCoolRate.Value,
                ExplosionHeat = _irGlowExplosionHeat.Value,
                ExplosionRadiusScale =
                    _irGlowExplosionRadiusScale.Value,
                ExplosionDuration = _irGlowExplosionDuration.Value
            };

            _performance?.Begin(PerfSection.Thermal);
            _localIRIntensity =
                _thermalGlow.GetUnitIRIntensity(aircraft);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.AircraftBodyGlow,
                Mathf.Clamp(
                    _irGlowAircraftIRBody.Value * 1.5f,
                    0f,
                    1.5f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalBodyHalo,
                Mathf.Clamp01(_irGlowBodyHalo.Value));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalExplosionHalo,
                Mathf.Clamp01(_irGlowExplosionHalo.Value));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalBloom,
                Mathf.Clamp01(_irGlowThermalBloom.Value));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalNoise,
                Mathf.Clamp01(_irGlowThermalNoise.Value));
            _thermalGlow.UpdateGlobals(
                aircraft,
                _flirRig.Camera,
                _flirBlend,
                settings);
            _performance?.End(PerfSection.Thermal);

            if (!_thermalGlowLogged)
            {
                ThermalGlowSnapshot snapshot = _thermalGlow.Snapshot;
                if (snapshot.CandidateCount > 0)
                {
                    _thermalGlowLogged = true;
                    Logger.LogInfo(
                        "IR glow: registry=" + snapshot.UnitRegistryCount +
                        " loaded=" + snapshot.LoadedUnitCount +
                        " targets=" + snapshot.TargetListCount +
                        " aircraftUnits=" + snapshot.AircraftUnits +
                        " groundUnits=" + snapshot.GroundUnits +
                        " shipUnits=" + snapshot.ShipUnits +
                        " effectUnits=" + snapshot.EffectUnits +
                        " candidates=" + snapshot.CandidateCount +
                        " visible=" + snapshot.VisibleCount +
                        " shown=" + snapshot.ShownCount);
                }
                else if (!_thermalGlowNoCandidateLogged &&
                         _irGlowEnabled.Value)
                {
                    _thermalGlowNoCandidateLogged = true;
                    Logger.LogWarning(
                        "IR glow: no candidates. registry=" +
                        snapshot.UnitRegistryCount +
                        " loaded=" + snapshot.LoadedUnitCount +
                        " targets=" + snapshot.TargetListCount +
                        " aircraft=" + _irGlowAircraft.Value +
                        " ground=" + _irGlowGround.Value +
                        " ships=" + _irGlowShips.Value +
                        " range=" + _irGlowMaxRange.Value);
                }
            }
        }

        private SeeThroughMode GetEffectiveVisionMode()
        {
            return _currentMode == SeeThroughMode.Off &&
                   _lastVisionMode != SeeThroughMode.Off
                ? _lastVisionMode
                : _currentMode;
        }

        private static Color ToShaderColor(Color color)
        {
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                Color linear = color.linear;
                linear.a = color.a;
                return linear;
            }

            return color;
        }

        private static void SetShaderColor(int nameId, Color color)
        {
            Shader.SetGlobalColor(nameId, ToShaderColor(color));
        }

        private void ApplyColorGlobals()
        {
            if (GetEffectiveVisionMode() == SeeThroughMode.FLIR)
            {
                Color flirColor = _flirColor.Value;
                flirColor.a = 1f;
                SetShaderColor(
                    PilotVisionGlobals.OverlayColor,
                    flirColor);
            }

            Color frameColor = _hmdFrameColor.Value;
            SetShaderColor(PilotVisionGlobals.FrameColor, frameColor);

            SetShaderColor(PilotVisionGlobals.TargetColor, _targetColor.Value);
        }

        private void ClearGroundCoolingGlobals()
        {
            _cloudActive = false;
            _cloudCookieAvailable = false;
            _cloudCookieAlpha = false;
            _cloudStatus = "none";
            _cloudActiveLightName = "none";
            _cloudCookieInfo = "none";
            _cloudCookieOffset = Vector2.zero;
            _cloudCookieSize = Vector2.zero;
            _cloudWorldToLight = Matrix4x4.identity;
            _cloudCookieOffsetSize = new Vector4(0f, 0f, 1f, 1f);
            _cloudUseVolumetricClouds = false;
            _cloudConditions = 0f;
            _cloudWeatherCoverage = 0f;
            _cloudWeatherDensity = 0f;
            _cloudCookieInstanceId = 0;
            _cloudLightInstanceId = 0;
            _cloudCacheValid = false;
            _cloudNextQueryTime = 0f;
            _cloudCachedLight = null;
            _cloudCachedCookie = null;
            _cloudCachedLightData = null;

            if (_flirMetering != null)
            {
                _flirMetering.MeterMaterial = null;
            }

            Shader.SetGlobalFloat(PilotVisionGlobals.CloudActive, 0f);
            Shader.SetGlobalFloat(PilotVisionGlobals.CloudStrength, 0f);
            Shader.SetGlobalFloat(PilotVisionGlobals.CloudCookieAlpha, 0f);
            Shader.SetGlobalTexture(
                PilotVisionGlobals.CloudShadow,
                Texture2D.whiteTexture);
            Shader.SetGlobalMatrix(
                PilotVisionGlobals.CloudWorldToLight,
                Matrix4x4.identity);
            Shader.SetGlobalVector(
                PilotVisionGlobals.CloudCookieOffsetSize,
                new Vector4(0f, 0f, 1f, 1f));
        }

        private void UploadFeedCameraGlobals()
        {
            Shader.SetGlobalVector(
                PilotVisionGlobals.FeedCamPos,
                new Vector4(
                    _feedPos.x,
                    _feedPos.y,
                    _feedPos.z,
                    0f));
            Shader.SetGlobalVector(
                PilotVisionGlobals.FeedCamRight,
                new Vector4(
                    _feedRight.x,
                    _feedRight.y,
                    _feedRight.z,
                    0f));
            Shader.SetGlobalVector(
                PilotVisionGlobals.FeedCamUp,
                new Vector4(
                    _feedUp.x,
                    _feedUp.y,
                    _feedUp.z,
                    0f));
            Shader.SetGlobalVector(
                PilotVisionGlobals.FeedCamForward,
                new Vector4(
                    _feedForward.x,
                    _feedForward.y,
                    _feedForward.z,
                    0f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FeedTanHalfFov,
                Mathf.Max(_feedTanHalfFov, 0.001f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FeedAspect,
                Mathf.Max(_feedAspect, 0.01f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FeedFarClip,
                Mathf.Max(_feedFarClip, 1f));
        }

        private void ApplyCloudGroundCoolingGlobals()
        {
            _cloudActive = false;
            _cloudCookieAvailable = false;
            if (_cloudGroundCooling == null ||
                !_cloudGroundCooling.Value)
            {
                _cloudCacheValid = false;
                _cloudNextQueryTime = 0f;
                _cloudStatus = "disabled";
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.CloudActive,
                    0f);
                return;
            }

            float strength = _cloudGroundColdStrength != null
                ? Mathf.Clamp01(_cloudGroundColdStrength.Value)
                : 0f;
            if (strength <= 0.0001f)
            {
                _cloudCacheValid = false;
                _cloudNextQueryTime = 0f;
                _cloudStatus = "strength zero";
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.CloudActive,
                    0f);
                return;
            }

            if (!_sessionActive)
            {
                _cloudStatus = "no session";
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.CloudActive,
                    0f);
                return;
            }

            float now = Time.unscaledTime;
            if (_cloudCacheValid &&
                (_cloudCachedLight == null ||
                 _cloudCachedCookie == null ||
                 _cloudCachedLightData == null))
            {
                _cloudCacheValid = false;
                _cloudNextQueryTime = 0f;
            }

            if (now >= _cloudNextQueryTime)
            {
                _cloudNextQueryTime = now + 0.25f;
                _cloudCacheValid = QueryCloudGroundCooling();
            }

            if (!_cloudCacheValid)
            {
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.CloudActive,
                    0f);
                return;
            }

            _cloudActive = true;
            _cloudCookieAvailable = true;
            _cloudStatus = "active";
            Shader.SetGlobalTexture(
                PilotVisionGlobals.CloudShadow,
                _cloudCachedCookie);
            Shader.SetGlobalMatrix(
                PilotVisionGlobals.CloudWorldToLight,
                _cloudWorldToLight);
            Shader.SetGlobalVector(
                PilotVisionGlobals.CloudCookieOffsetSize,
                _cloudCookieOffsetSize);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.CloudStrength,
                strength);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.CloudCookieAlpha,
                _cloudCookieAlpha ? 1f : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.CloudActive,
                1f);
        }

        private bool QueryCloudGroundCooling()
        {
            try
            {
                LevelInfo level = NetworkSceneSingleton<LevelInfo>.i;
                if (level == null)
                {
                    _cloudStatus = "no level";
                    return false;
                }

                _cloudUseVolumetricClouds = level.useVolumetricClouds;
                _cloudConditions = level.conditions;
                try
                {
                    var weather = level.GetVolumetricCloudWeather();
                    _cloudWeatherCoverage = weather.baseCoverage;
                    _cloudWeatherDensity = weather.densityMultiplier;
                }
                catch
                {
                    _cloudWeatherCoverage = 0f;
                    _cloudWeatherDensity = 0f;
                }

                Light light = level.GetActiveDirectLight();
                if (light == null)
                {
                    _cloudStatus = "no active light";
                    return false;
                }

                if (_cloudLightInstanceId != light.GetInstanceID())
                {
                    _cloudLightInstanceId = light.GetInstanceID();
                    _cloudActiveLightName = light.name;
                }

                Texture cookie = light.cookie;
                if (cookie == null)
                {
                    _cloudStatus = "no cloud cookie";
                    return false;
                }

                if (cookie is RenderTexture cookieRt &&
                    (!cookieRt.IsCreated() ||
                     cookieRt.width < 2 ||
                     cookieRt.height < 2))
                {
                    _cloudStatus = "cookie not created";
                    return false;
                }

                if (cookie.width < 2 || cookie.height < 2)
                {
                    _cloudStatus = "invalid cookie size";
                    return false;
                }

                UniversalAdditionalLightData lightData =
                    light.GetComponent<UniversalAdditionalLightData>();
                if (lightData == null)
                {
                    _cloudStatus = "no light data";
                    return false;
                }

                Vector2 offset = lightData.lightCookieOffset;
                Vector2 size = lightData.lightCookieSize;
                if (!(size.x > 0.001f) ||
                    !(size.y > 0.001f) ||
                    float.IsNaN(offset.x) ||
                    float.IsNaN(offset.y) ||
                    float.IsNaN(size.x) ||
                    float.IsNaN(size.y) ||
                    float.IsInfinity(offset.x) ||
                    float.IsInfinity(offset.y) ||
                    float.IsInfinity(size.x) ||
                    float.IsInfinity(size.y))
                {
                    _cloudStatus = "invalid cookie bounds";
                    return false;
                }

                int cookieId = cookie.GetInstanceID();
                if (cookieId != _cloudCookieInstanceId)
                {
                    _cloudCookieInstanceId = cookieId;
                    string cookieFormat = cookie is RenderTexture rtFormat
                        ? rtFormat.format.ToString()
                        : (cookie is Texture2D texFormat
                            ? texFormat.format.ToString()
                            : "unknown");
                    _cloudCookieInfo =
                        cookie.name + " " +
                        cookie.width + "x" + cookie.height + " " +
                        cookieFormat;
                }

                _cloudCookieOffset = offset;
                _cloudCookieSize = size;
                _cloudCookieAlpha =
                    cookie is Texture2D cookieTex &&
                    cookieTex.format == TextureFormat.Alpha8;
                _cloudWorldToLight = light.transform.worldToLocalMatrix;
                _cloudCookieOffsetSize = new Vector4(
                    offset.x,
                    offset.y,
                    size.x,
                    size.y);
                _cloudCachedLight = light;
                _cloudCachedCookie = cookie;
                _cloudCachedLightData = lightData;
                return true;
            }
            catch (Exception exception)
            {
                if (!_cloudQueryWarningLogged)
                {
                    _cloudQueryWarningLogged = true;
                    Logger.LogWarning(
                        "Cloud ground cooling query failed: " +
                        exception.Message);
                }

                _cloudStatus = "error: " + exception.Message;
                return false;
            }
        }
        private void ApplyGroundCoolingGlobals()
        {
            _cloudActive = false;
            _cloudCookieAvailable = false;

            bool cloudEnabled =
                _cloudGroundCooling != null && _cloudGroundCooling.Value;
            float cloudStrength = _cloudGroundColdStrength != null
                ? Mathf.Clamp01(_cloudGroundColdStrength.Value)
                : 0f;
            bool cloudWanted =
                cloudEnabled && cloudStrength > 0.0001f && _sessionActive;

            if (cloudWanted)
            {
                ApplyCloudGroundCoolingGlobals();
            }
            else if (!cloudEnabled)
            {
                _cloudStatus = "disabled";
            }
            else if (cloudStrength <= 0.0001f)
            {
                _cloudStatus = "strength zero";
            }
            else
            {
                _cloudStatus = "no session";
            }

            if (cloudWanted)
            {
                UploadFeedCameraGlobals();
            }

            if (_flirMetering != null)
            {
                _flirMetering.MeterMaterial =
                    _cloudActive ? _meterMaterial : null;
            }
        }

        private void ApplyVisionToneGlobals()
        {
            SeeThroughMode toneMode = GetEffectiveVisionMode();
            if (toneMode == SeeThroughMode.LightAmp)
            {
                UpdateLightAmpRuntime();
            }

            Shader.SetGlobalFloat(
                PilotVisionGlobals.VisionMode,
                (float)toneMode);
            // Raw fire heat is a FLIR-only presentation layer.
            Shader.SetGlobalFloat(
                PilotVisionGlobals.RawFireHeat,
                0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.RawFireDebug,
                0f);
            // Cloud ground cooling is a FLIR-only overlay. Clear it first
            // so CCTV, Light Amp, and faded-out non-FLIR states never
            // inherit it.
            Shader.SetGlobalFloat(
                PilotVisionGlobals.CloudActive,
                0f);
            _cloudActive = false;
            _cloudCookieAvailable = false;
            _cloudStatus = "inactive";
            if (_flirMetering != null)
            {
                _flirMetering.MeterMaterial = null;
            }

            switch (toneMode)
            {
                case SeeThroughMode.CCTV:
                {
                    Color tint = _cctvTint.Value;
                    tint.a = 1f;
                    SetShaderColor(
                        PilotVisionGlobals.OverlayColor,
                        tint);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.FlirIntensity,
                        Mathf.Max(_cctvIntensity.Value, 0f));
                    Shader.SetGlobalFloat(PilotVisionGlobals.Polarity, 0f);
                    Shader.SetGlobalFloat(PilotVisionGlobals.Gain, 1f);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Contrast,
                        Mathf.Max(_cctvContrast.Value, 0.01f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Brightness,
                        _cctvBrightness.Value);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Gamma,
                        Mathf.Max(_cctvGamma.Value, 0.01f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Noise,
                        Mathf.Clamp01(_cctvNoise.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Scanlines,
                        Mathf.Clamp01(_cctvScanlines.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.BlackLevel,
                        Mathf.Clamp01(_cctvBlackLevel.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.NoiseReduction,
                        0f);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Exposure,
                        Mathf.Clamp(_cctvExposure.Value, 0.01f, 64f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.ManualGain,
                        1f);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.LightAmpBloom,
                        0f);
                    return;
                }

                case SeeThroughMode.LightAmp:
                {
                    Color color = _lightAmpColor.Value;
                    color.a = 1f;
                    SetShaderColor(
                        PilotVisionGlobals.OverlayColor,
                        color);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.FlirIntensity,
                        Mathf.Max(_lightAmpIntensity.Value, 0f));
                    Shader.SetGlobalFloat(PilotVisionGlobals.Polarity, 0f);
                    Shader.SetGlobalFloat(PilotVisionGlobals.Gain, 1f);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Contrast,
                        Mathf.Max(_lightAmpContrast.Value, 0.01f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Brightness,
                        _lightAmpRuntimeBrightness);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Gamma,
                        Mathf.Max(_lightAmpRuntimeGamma, 0.01f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Noise,
                        Mathf.Clamp01(_lightAmpNoise.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Scanlines,
                        Mathf.Clamp01(_lightAmpScanlines.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.BlackLevel,
                        Mathf.Clamp01(_lightAmpBlackLevel.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.NoiseReduction,
                        0f);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Exposure,
                        Mathf.Clamp(
                            _lightAmpRuntimeGain,
                            0.01f,
                            65536f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.ManualGain,
                        1f);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.LightAmpBloom,
                        Mathf.Max(_lightAmpBloom.Value, 0f));
                    return;
                }

                default:
                {
                    Color flirColor = _flirColor.Value;
                    flirColor.a = 1f;
                    SetShaderColor(
                        PilotVisionGlobals.OverlayColor,
                        flirColor);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.FlirIntensity,
                        Mathf.Max(_flirIntensity.Value, 0f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Polarity,
                        _flirPolarity.Value == FlirPolarity.BlackHot
                            ? 1f
                            : 0f);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Gain,
                        Mathf.Max(_flirGain.Value, 0.01f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Contrast,
                        Mathf.Max(_flirContrast.Value, 0.01f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Brightness,
                        _flirBrightness.Value);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Gamma,
                        Mathf.Max(_flirGamma.Value, 0.01f));
                    float displayTarget = ClampExposureTarget(Mathf.Clamp(
                        _autoExposureBrightnessTarget.Value,
                        0.05f,
                        0.95f));
                    float whotTarget = ComputeWhotTarget(displayTarget);
                    float toneKnee = ComputeToneKnee(whotTarget);
                    _toneKnee = toneKnee;
                    _autoExposureWhotTarget = whotTarget;
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.ToneKnee,
                        toneKnee);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.WhiteClipKnee,
                        Mathf.Clamp(_flirWhiteClipKnee.Value, 0f, 0.98f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.ExplosionThermalCore,
                        Mathf.Clamp01(_explosionThermalCore.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.ExplosionThermalHotSmoke,
                        Mathf.Clamp01(_explosionThermalHotSmoke.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.ExplosionGlowRadiusScale,
                        Mathf.Clamp(_explosionGlowRadiusScale.Value, 0.5f, 3f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Noise,
                        Mathf.Clamp01(_flirNoise.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Scanlines,
                        Mathf.Clamp01(_flirScanlines.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.BlackLevel,
                        Mathf.Clamp01(_flirBlackLevel.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.NoiseReduction,
                        Mathf.Clamp01(_noiseReduction.Value));
                    _shaderExposure = Mathf.Clamp(
                        _exposure,
                        0.0001f,
                        65536f);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Exposure,
                        _shaderExposure);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.ManualGain,
                        1f);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.LightAmpBloom,
                        0f);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireHeat,
                        _rawFireHeatEnabled.Value ? 1f : 0f);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireStrength,
                        Mathf.Clamp(
                            _rawFireHeatStrength.Value,
                            0f,
                            1.5f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireThreshold,
                        Mathf.Clamp01(_rawFireHeatThreshold.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireFeather,
                        Mathf.Clamp(
                            _rawFireHeatFeather.Value,
                            0.01f,
                            0.5f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireDetail,
                        Mathf.Clamp(
                            _rawFireHeatDetail.Value,
                            0f,
                            4f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireWarm,
                        Mathf.Clamp01(_rawFireHeatWarm.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireDilate,
                        Mathf.Clamp(
                            _rawFireHeatDilate.Value,
                            0.5f,
                            6f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFirePolarityAssist,
                        Mathf.Clamp(
                            _rawFireHeatPolarityAssist.Value,
                            0f,
                            0.5f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireDebug,
                        _rawFireHeatDebug.Value ? 1f : 0f);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireGlow,
                        Mathf.Clamp(_rawFireHeatGlow.Value, 0f, 4f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireGlowRadius,
                        Mathf.Clamp(_rawFireHeatGlowRadius.Value, 1f, 12f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireGlowLevel,
                        Mathf.Clamp01(_rawFireHeatGlowLevel.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireGlowFeather,
                        Mathf.Clamp(_rawFireHeatGlowFeather.Value, 0.01f, 0.5f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireGlowRed,
                        Mathf.Clamp01(_rawFireHeatGlowRed.Value));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.RawFireFillLevel,
                        Mathf.Clamp(_rawFireHeatFillLevel.Value, 0.3f, 0.99f));
                    if (toneMode == SeeThroughMode.FLIR)
                    {
                        ApplyGroundCoolingGlobals();
                    }

                    return;
                }
            }
        }

        private void UpdateHmdVisibility(float blend)
        {
            bool enabled = _enableFlirTint.Value && !_bootHidden;
            float baseVisibility = enabled
                ? Mathf.Clamp01(blend * _startupOpacity)
                : 0f;
            float opacity = Mathf.Clamp01(_hmdOpacity.Value);
            _hmdVisibility = enabled
                ? Mathf.Clamp01(baseVisibility * opacity)
                : 0f;
            _hmdFrameVisibility = _hmdFrameFollowsOpacity.Value
                ? _hmdVisibility
                : baseVisibility;
        }

        private bool IsHeadTrackingActive()
        {
            float now = Time.unscaledTime;
            if (now < _nextHeadTrackingProbe)
            {
                return _headTrackingActiveCached;
            }

            _nextHeadTrackingProbe = now + 0.5f;
            bool active = false;
            try
            {
                if (_headTrackingUseField == null &&
                    _headTrackingTypeField == null)
                {
                    Type settingsType = Type.GetType(
                        "PlayerSettings, Assembly-CSharp");
                    if (settingsType != null)
                    {
                        _headTrackingUseField = settingsType.GetField(
                            "useTrackIR",
                            BindingFlags.Public | BindingFlags.Static);
                        _headTrackingTypeField = settingsType.GetField(
                            "headTrackerType",
                            BindingFlags.Public | BindingFlags.Static);
                    }
                }

                if (_headTrackingUseField != null &&
                    _headTrackingUseField.FieldType == typeof(bool))
                {
                    active = (bool)_headTrackingUseField.GetValue(null);
                }

                if (active && _headTrackingTypeField != null)
                {
                    object typeValue =
                        _headTrackingTypeField.GetValue(null);
                    if (typeValue != null &&
                        Convert.ToInt32(typeValue) == 0)
                    {
                        active = false;
                    }
                }
            }
            catch
            {
                active = false;
            }

            _headTrackingActiveCached = active;
            return active;
        }

        private void ApplyGlobals(float blend)
        {
            bool off = blend <= 0.0001f;
            if (off && !_sessionActive && _globalsOffApplied)
            {
                return;
            }

            _globalsOffApplied = off && !_sessionActive;
            ApplyColorGlobals();

            float windowWidth = GetWindowWidthFraction();
            float windowHeight = GetWindowHeightFraction();
            float windowHeightPixels = Mathf.Max(1f, Screen.height * windowHeight);

            Camera feedCameraForAspect = GetFeedCamera();
            float screenAspect = feedCameraForAspect != null &&
                                 feedCameraForAspect.aspect > 0.01f
                ? feedCameraForAspect.aspect
                : Screen.width / Mathf.Max(1f, (float)Screen.height);
            float windowAspect = screenAspect * windowWidth /
                                 Mathf.Max(windowHeight, 0.0001f);

            HmdBootVisualState bootState = default(HmdBootVisualState);
            bool bootActive = TryGetBootState(out bootState);

            float half = 0.5f / (1f + WindowPadding * 2f);
            Shader.SetGlobalVector(
                PilotVisionGlobals.Window,
                new Vector4(0.5f, 0.5f, half, half));
            Shader.SetGlobalFloat(PilotVisionGlobals.Aspect, windowAspect);
            Shader.SetGlobalFloat(PilotVisionGlobals.WindowScale, 1f);

            float normalization = 1f / Mathf.Max(windowHeight * 0.5f, 0.0001f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.CornerRadius,
                Mathf.Max(_cornerRadius.Value, 0f) * normalization);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.Feather,
                Mathf.Max(_feather.Value, 0.00001f) * normalization);
            float frameAA = 2f / windowHeightPixels;
            Shader.SetGlobalFloat(PilotVisionGlobals.FrameAA, frameAA);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FrameStyle,
                (float)_hmdFrameStyle.Value);

            float visibility = _hmdVisibility;

            Shader.SetGlobalFloat(
                PilotVisionGlobals.FlirActive,
                visibility);
            ApplyVisionToneGlobals();

            Shader.SetGlobalFloat(
                PilotVisionGlobals.FrameBrightness,
                Mathf.Max(_hmdFrameBrightness.Value, 0f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.GlowBrightness,
                Mathf.Max(_hmdGlowBrightness.Value, 0f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.BorderWidth,
                Mathf.Max(_hmdBorderWidth.Value, 0.0001f) * normalization);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.GlowWidth,
                Mathf.Max(_hmdGlowWidth.Value, 0f) * normalization);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ShadowWidth,
                Mathf.Max(_hmdShadowWidth.Value, 0f) * normalization);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ShadowOpacity,
                Mathf.Clamp01(_hmdShadowOpacity.Value));
            float frameVisibility = _hmdFrameVisibility;

            Shader.SetGlobalFloat(
                PilotVisionGlobals.FrameOpacity,
                !_showHmdFrame.Value
                    ? 0f
                    : frameVisibility * Mathf.Clamp01(_hmdFrameOpacity.Value));

            bool glowEnabled =
                _symbologyGlowEnabled.Value &&
                _symbologyGlowIntensity.Value > 0.0001f &&
                _symbologyGlowRadius.Value > 0.01f;
            float glowPulse = bootActive
                ? 1f + bootState.GlowPulse * Mathf.Clamp01(_bootGlowPulse.Value)
                : 1f;
            float glowIntensity = glowEnabled
                ? _symbologyGlowIntensity.Value * glowPulse
                : 0f;
            float glowRadiusPx = Mathf.Max(0f, _symbologyGlowRadius.Value) *
                                 Mathf.Max(1f, Screen.height) / 1080f;
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SymbologyGlowIntensity,
                glowIntensity);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SymbologyGlowRadius,
                glowRadiusPx / Mathf.Max(windowHeightPixels * 0.5f, 0.5f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SymbologyGlowRadiusPx,
                glowRadiusPx);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SymbologyGlowPower,
                Mathf.Clamp(_symbologyGlowPower.Value, 0.75f, 2.5f));

            Shader.SetGlobalFloat(
                PilotVisionGlobals.BootActive,
                bootActive ? 1f : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.BootPhase,
                bootActive ? (float)bootState.Phase : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.BootPhaseProgress,
                bootActive ? bootState.PhaseProgress : 1f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.BootProgress,
                bootActive ? bootState.OverallProgress : 1f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.BootFrameDraw,
                bootActive ? bootState.FrameDraw : 1f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.BootScan,
                bootActive ? bootState.ScanProgress : 1f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.BootGlowPulse,
                bootActive ? bootState.GlowPulse : 0f);

            RenderTexture texture = _flirRig != null ? _flirRig.Texture : null;
            Shader.SetGlobalVector(
                PilotVisionGlobals.FeedSize,
                texture != null
                    ? new Vector4(texture.width, texture.height, 0f, 0f)
                    : new Vector4(1f, 1f, 0f, 0f));

            float pixelRatio = 1f;
            float effectiveZoom =
                _flirRig != null && _flirRig.Camera != null
                    ? _flirRig.EffectiveZoom
                    : _zoom;
            _lastEffectiveZoom = effectiveZoom;
            if (texture != null &&
                _digitalZoomPixelation &&
                _maxZoom > 1.001f &&
                _pixelationStartZoom < _maxZoom - 0.001f)
            {
                float cameraZoom = 1f;
                if (_linkFlirToCockpitFov.Value &&
                    _mainCamera != null &&
                    _mainCamera.fieldOfView > 0.1f)
                {
                    // When linking is enabled, cockpit FOV changes feed the
                    // digital pixel grid just like FLIR zoom.
                    float defaultFov = Mathf.Clamp(PlayerSettings.defaultFoV, 1f, 179f);
                    float defaultHalf = defaultFov * 0.5f * Mathf.Deg2Rad;
                    float currentHalf = _mainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad;
                    float tanDefault = Mathf.Tan(defaultHalf);
                    float tanCurrent = Mathf.Max(Mathf.Tan(currentHalf), 0.0001f);
                    cameraZoom = Mathf.Clamp(tanDefault / tanCurrent, 0.1f, 20f);
                }

                float totalZoom = Mathf.Max(1f, effectiveZoom * cameraZoom);
                float startZoom = Mathf.Max(1f, _pixelationStartZoom);
                float endZoom = Mathf.Max(startZoom + 0.001f, _maxZoom);
                if (totalZoom > startZoom + 0.001f)
                {
                    // Log-zoom ramp: pixelation progresses smoothly across
                    // high zoom ranges instead of rushing at the endpoint.
                    float logRange = Mathf.Log(endZoom / startZoom);
                    float zoomT = logRange > 0.0001f
                        ? Mathf.Log(totalZoom / startZoom) / logRange
                        : 1f;
                    zoomT = Mathf.Clamp01(zoomT);
                    _lastPixelationT = zoomT;

                    // Cell count at max zoom is expressed in native window
                    // pixels so adaptive resolution and resolution scale do
                    // not accidentally change max-zoom blockiness.
                    float maxCellScale = Mathf.Clamp(
                        _maxZoomPixelScale,
                        0.005f,
                        0.5f);
                    float targetGridX = Mathf.Max(
                        8f,
                        _windowWidthPixels.Value * maxCellScale);
                    float endGridX = Mathf.Min(texture.width, targetGridX);
                    float gridXAtZoom = Mathf.Lerp(
                        texture.width,
                        endGridX,
                        zoomT);
                    float ratio = Mathf.Clamp(
                        gridXAtZoom / Mathf.Max(1f, texture.width),
                        0.01f,
                        1f);
                    pixelRatio = Mathf.Min(pixelRatio, ratio);
                }
            }
            _lastPixelGridX = texture != null
                ? texture.width * pixelRatio
                : 0f;
            _lastPixelGridY = texture != null
                ? texture.height * pixelRatio
                : 0f;

            bool startupPixels =
                _activeStartupEffect == StartupEffect.PixelFade ||
                _activeStartupEffect == StartupEffect.FadeAndPixel ||
                _activeStartupEffect == StartupEffect.FlickerPixel ||
                _activeStartupEffect == StartupEffect.ScanlinePixel ||
                _activeStartupEffect == StartupEffect.BlindsStatic;
            if (texture != null &&
                _startupEffectActive &&
                startupPixels &&
                _startupProgress < 0.999f)
            {
                float startupRatio = Mathf.Clamp(
                    _activeStartupPixelScale /
                    Mathf.Max(_resolutionScale, 0.0001f),
                    0.01f,
                    1f);
                float curve = Mathf.Lerp(
                    startupRatio,
                    1f,
                    Mathf.Clamp01(_startupProgress));
                pixelRatio = Mathf.Min(pixelRatio, curve);
            }

            float gridX = 0f;
            float gridY = 0f;
            if (texture != null && pixelRatio < 0.999f)
            {
                gridX = Mathf.Max(1f, texture.width * pixelRatio);
                gridY = Mathf.Max(1f, texture.height * pixelRatio);
            }

            if (bootActive &&
                bootState.Phase == 3 &&
                texture != null &&
                !_bootHidden)
            {
                // Tape/index phase: feed resolves from a coarse pixel
                // grid behind the scan line, matching the game's app
                // reveal cadence.
                float resolve = HmdBootTimeline.EaseOutCubic(
                    Mathf.Clamp01(bootState.ScanProgress));
                float bootGrid = Mathf.Lerp(0.08f, 1f, resolve);
                gridX = Mathf.Max(8f, texture.width * bootGrid);
                gridY = Mathf.Max(8f, texture.height * bootGrid);
            }

            if (Mathf.Abs(gridX - _lastUploadedPixelGridX) > 0.01f ||
                Mathf.Abs(gridY - _lastUploadedPixelGridY) > 0.01f)
            {
                Shader.SetGlobalVector(
                    PilotVisionGlobals.PixelGrid,
                    new Vector4(gridX, gridY, 0f, 0f));
                _lastUploadedPixelGridX = gridX;
                _lastUploadedPixelGridY = gridY;
            }


            bool legacyStartupActive = _startupEffectActive && !bootActive;
            float startupMode = legacyStartupActive
                ? (float)StartupEffectCatalog.ShaderMode(
                    _activeStartupEffect)
                : 0f;
            float startupProgress = legacyStartupActive
                ? Mathf.Clamp01(_startupProgress)
                : 1f;
            Shader.SetGlobalFloat(
                PilotVisionGlobals.StartupMode,
                startupMode);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.StartupProgress,
                startupProgress);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.StartupDirection,
                (float)_activeStartupDirection);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.StartupSoftness,
                Mathf.Max(0.001f, _activeStartupRevealSoftness));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.StartupBandCount,
                Mathf.Max(2f, _activeStartupBandCount));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.StartupLineThickness,
                Mathf.Max(0.001f, _activeStartupLineThickness));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.StartupLineBrightness,
                Mathf.Max(0f, _activeStartupLineBrightness));
            Shader.SetGlobalVector(
                PilotVisionGlobals.StartupCenter,
                new Vector4(
                    _activeStartupCenter.x,
                    _activeStartupCenter.y,
                    0f,
                    0f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.StartupGlitchIntensity,
                Mathf.Clamp01(_activeStartupGlitchIntensity));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.StartupGlitchFrequency,
                Mathf.Max(1f, _activeStartupGlitchFrequency));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.StartupBeamHeight,
                Mathf.Max(0.001f, _activeStartupBeamHeight));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.StartupBeamBrightness,
                Mathf.Max(0f, _activeStartupBeamBrightness));

            bool contourActive =
                _targetContour != null &&
                _targetContour.IsActive &&
                blend > 0.001f;
            Color contourColor = _targetContourColor.Value;
            float contourOpacity = contourActive
                ? visibility *
                  Mathf.Clamp01(_targetContourOpacity.Value) *
                  Mathf.Clamp01(contourColor.a)
                : 0f;
            Shader.SetGlobalTexture(
                PilotVisionGlobals.TargetMask,
                contourActive && _targetContour.Texture != null
                    ? (Texture)_targetContour.Texture
                    : Texture2D.blackTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetContourActive,
                contourOpacity > 0.001f ? 1f : 0f);
            SetShaderColor(
                PilotVisionGlobals.TargetContourColor,
                new Color(contourColor.r, contourColor.g, contourColor.b, 1f));
            float feedScale = texture != null
                ? texture.width / Mathf.Max(
                    1f,
                    Screen.width * GetWindowWidthFraction())
                : 1f;
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetContourThickness,
                Mathf.Max(0.5f, _targetContourThickness.Value * feedScale));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetContourOpacity,
                contourOpacity);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetMaskFlipY,
                _targetContourMaskFlipY.Value ? 1f : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetContourSmoothing,
                Mathf.Clamp(_targetContourSmoothing.Value, 0f, 4f));

            bool thermalMaskActive =
                _thermalMaskRenderer != null &&
                _thermalMaskRenderer.IsActive &&
                _irGlowEnabled.Value &&
                _irGlowSilhouetteFill.Value &&
                _irGlowSilhouetteOpacity.Value > 0.001f &&
                blend > 0.001f;
            Shader.SetGlobalTexture(
                PilotVisionGlobals.ThermalMask,
                thermalMaskActive && _thermalMaskRenderer.Texture != null
                    ? (Texture)_thermalMaskRenderer.Texture
                    : Texture2D.blackTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalMaskActive,
                thermalMaskActive ? 1f : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalMaskOpacity,
                thermalMaskActive
                    ? Mathf.Clamp01(_irGlowSilhouetteOpacity.Value)
                    : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalMaskHasHeat,
                _thermalMaskRenderer != null &&
                _thermalMaskRenderer.HasHeatChannel
                    ? 1f
                    : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalHeatOpacity,
                _irGlowEnabled.Value && _irGlowSilhouetteFill.Value
                    ? Mathf.Clamp01(_irGlowSilhouetteOpacity.Value) *
                      Mathf.Clamp01(_irGlowIntensity.Value)
                    : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalEffectOpacity,
                _irGlowEnabled.Value
                    ? Mathf.Clamp01(_irGlowIntensity.Value) *
                      Mathf.Clamp01(
                          _irGlowThermalEffectOpacity.Value)
                    : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalMaskFlipY,
                _thermalMaskFlipY.Value ? 1f : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalMaskFeather,
                Mathf.Max(0f, _irGlowSilhouetteFeather.Value));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalMaskGlow,
                Mathf.Clamp01(_irGlowSilhouetteGlow.Value));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalFireballThreshold,
                Mathf.Clamp(_irGlowFireballThreshold.Value, 0.02f, 0.9f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalFireballFeather,
                Mathf.Clamp(_irGlowFireballFeather.Value, 0.005f, 0.4f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FireballScanlineBoost,
                Mathf.Clamp01(_irGlowFireballScanlineBoost.Value));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FireballScanlineFrequency,
                Mathf.Max(0.2f, _irGlowFireballScanlineFrequency.Value));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.Zoom,
                Mathf.Max(1f, _lastEffectiveZoom));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.DigitalBlur,
                GetEffectiveVisionMode() == SeeThroughMode.FLIR
                    ? Mathf.Clamp01(_digitalZoomBlur.Value)
                    : 0f);

            bool nukeEffects =
                _nukeEffectsEnabled.Value && _sensorEffects != null;
            bool sensorDistortion =
                nukeEffects && _sensorEffects.DistortionActive;
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SensorDistortionActive,
                sensorDistortion ? 1f : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SensorDistortionStrength,
                sensorDistortion ? _sensorEffects.DistortionStrength : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SensorDistortionTime,
                sensorDistortion ? _sensorEffects.DistortionTime : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SensorDistortionFrequency,
                sensorDistortion ? _sensorEffects.DistortionFrequency : 1f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SensorDistortionPixelSize,
                sensorDistortion
                    ? Mathf.Clamp(
                        _sensorEffects.DistortionPixelSize,
                        2f,
                        32f)
                    : 8f);
            bool sensorDeadPixels =
                nukeEffects &&
                _nukeDeadPixels.Value &&
                _sensorEffects.DeadPixelsActive;
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SensorDeadPixelActive,
                sensorDeadPixels ? 1f : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SensorDeadPixelCount,
                sensorDeadPixels ? _sensorEffects.DeadPixelCount : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SensorDeadPixelSize,
                sensorDeadPixels
                    ? Mathf.Max(1f, _sensorEffects.DeadPixelSize)
                    : 1f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SensorDeadPixelSeed,
                sensorDeadPixels ? _sensorEffects.DeadPixelSeed : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SensorDeadPixelStyle,
                sensorDeadPixels
                    ? (float)_sensorEffects.DeadPixelStyle
                    : 0f);
            SetShaderColor(
                PilotVisionGlobals.SensorDeadPixelColor,
                sensorDeadPixels
                    ? _sensorEffects.DeadPixelColor
                    : Color.black);

            Texture2D customMarker = _crosshairEditor != null
                ? _crosshairEditor.ActiveTexture
                : null;
            bool useCustomMarker =
                _targetStyle.Value == TargetOutlineStyle.CustomTexture &&
                customMarker != null;
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetUseTexture,
                useCustomMarker ? 1f : 0f);
            Shader.SetGlobalTexture(
                PilotVisionGlobals.TargetTexture,
                useCustomMarker ? (Texture)customMarker : Texture2D.whiteTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetTextureUseColor,
                _crosshairEditor != null && !_crosshairEditor.UseTargetColor ? 1f : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetTextureAspect,
                useCustomMarker
                    ? _crosshairEditor.ActiveAspect
                    : 1f);
        }

        private Camera GetFeedCamera()
        {
            if (_cockpitOverlay != null &&
                _cockpitOverlay.Value != CockpitOverlayMode.BehindPanel &&
                _cockpitCamera != null)
            {
                return _cockpitCamera;
            }

            return _mainCamera;
        }

        private Camera GetFeedQuadCamera()
        {
            if (_vrCompatibility != null &&
                _vrCompatibility.Value &&
                _vrHudCamera != null &&
                _vrHudLayer >= 0)
            {
                return _vrHudCamera;
            }

            return GetFeedCamera();
        }

        private void GetHmdScreenFractions(
            Camera camera,
            out float widthFraction,
            out float heightFraction)
        {
            float eyeVerticalFov = camera != null && camera.fieldOfView > 0.1f
                ? camera.fieldOfView
                : Mathf.Clamp(PlayerSettings.defaultFoV, 1f, 179f);
            float aspect = camera != null && camera.aspect > 0.01f
                ? camera.aspect
                : Screen.width / Mathf.Max(1f, (float)Screen.height);
            float hmdVerticalFov = Mathf.Clamp(
                _hmdVerticalFov.Value,
                1f,
                179f);
            float hmdHorizontalFov = Mathf.Clamp(
                _hmdHorizontalFov.Value,
                1f,
                179f);
            float eyeHalfTan = Mathf.Max(
                Mathf.Tan(eyeVerticalFov * 0.5f * Mathf.Deg2Rad),
                0.0001f);
            float eyeHalfTanHorizontal = Mathf.Max(
                eyeHalfTan * Mathf.Max(aspect, 0.01f),
                0.0001f);
            float hmdHalfTanVertical = Mathf.Tan(
                hmdVerticalFov * 0.5f * Mathf.Deg2Rad);
            float hmdHalfTanHorizontal = Mathf.Tan(
                hmdHorizontalFov * 0.5f * Mathf.Deg2Rad);

            heightFraction = Mathf.Clamp(
                hmdHalfTanVertical / eyeHalfTan,
                0.001f,
                32f);
            widthFraction = Mathf.Clamp(
                hmdHalfTanHorizontal / eyeHalfTanHorizontal,
                0.001f,
                32f);

            if (_hmdFitMode != null &&
                _hmdFitMode.Value == HmdFitMode.FitGameHmd)
            {
                float safeHeight = Mathf.Clamp(
                    _hmdSafeHeightFraction.Value,
                    0.05f,
                    1f);
                float safeWidthRef = Mathf.Clamp(
                    _hmdSafeWidthFraction.Value,
                    0.05f,
                    1f);
                // Safe width was measured against the 2560x1080 (21:9)
                // reference. The game's Physical3D HMD panel is
                // collimated, so its pixel width scales with height and
                // panel aspect while the available screen aspect changes.
                const float referenceAspect = 2560f / 1080f;
                float panelAspect =
                    (safeWidthRef / safeHeight) * referenceAspect;
                float screenAspect =
                    Screen.width / Mathf.Max(1f, (float)Screen.height);
                float safeWidth = safeHeight * panelAspect /
                                  Mathf.Max(screenAspect, 0.01f);
                float margin = 1f - Mathf.Clamp(
                    _hmdFitMargin.Value,
                    0f,
                    0.25f);
                float maxWidth = safeWidth * margin;
                float maxHeight = safeHeight * margin;
                float fit = 1f;
                if (widthFraction > maxWidth)
                {
                    fit = Mathf.Min(
                        fit,
                        maxWidth / Mathf.Max(widthFraction, 0.0001f));
                }

                if (heightFraction > maxHeight)
                {
                    fit = Mathf.Min(
                        fit,
                        maxHeight / Mathf.Max(heightFraction, 0.0001f));
                }

                if (fit < 1f)
                {
                    widthFraction = Mathf.Max(0.001f, widthFraction * fit);
                    heightFraction = Mathf.Max(0.001f, heightFraction * fit);
                }
            }
        }

        private float GetHmdEffectiveVerticalFov(Camera camera)
        {
            if (_hmdFitMode != null &&
                _hmdFitMode.Value == HmdFitMode.FitGameHmd)
            {
                float eyeFov = camera != null && camera.fieldOfView > 0.1f
                    ? camera.fieldOfView
                    : Mathf.Clamp(PlayerSettings.defaultFoV, 1f, 179f);
                float width;
                float height;
                GetHmdScreenFractions(camera, out width, out height);
                float effective = 2f * Mathf.Atan(
                    Mathf.Tan(eyeFov * 0.5f * Mathf.Deg2Rad) *
                    Mathf.Max(0.0001f, height)) * Mathf.Rad2Deg;
                return Mathf.Clamp(effective, 1f, 179f);
            }

            return Mathf.Clamp(_hmdVerticalFov.Value, 1f, 179f);
        }

        private float GetHmdContentInsetPixels()
        {
            if (_showHmdFrame == null || !_showHmdFrame.Value)
            {
                return 0f;
            }

            float borderPx = Mathf.Max(_hmdBorderWidth.Value, 0f) *
                             Mathf.Max(1f, Screen.height);
            float styleScale = _hmdFrameStyle != null &&
                               _hmdFrameStyle.Value == HmdFrameStyle.DoubleRing
                ? 3.1f
                : 1f;
            return borderPx * styleScale + 1.5f;
        }


        private float GetWindowWidthFraction()
        {
            float width;
            float height;
            GetHmdScreenFractions(GetFeedCamera(), out width, out height);
            return width;
        }

        private float GetWindowHeightFraction()
        {
            float width;
            float height;
            GetHmdScreenFractions(GetFeedCamera(), out width, out height);
            return height;
        }

        private bool IsPodAircraft(string unitName)
        {
            if (string.IsNullOrEmpty(unitName))
            {
                return false;
            }

            string tokens = _podAircraftTokens.Value;
            if (string.IsNullOrEmpty(tokens))
            {
                return false;
            }
            if (!string.Equals(_cachedPodTokens, tokens, StringComparison.Ordinal))
            {
                _cachedPodTokens = tokens;
                _cachedPodParts = tokens.Split(',');
            }
            string[] parts = _cachedPodParts;
            for (int i = 0; i < parts.Length; i++)
            {
                string token = parts[i].Trim();
                if (token.Length > 0 &&
                    unitName.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsZoomHeld(KeyboardShortcut shortcut)
        {
            if (shortcut.MainKey == KeyCode.Equals)
            {
                return UnityInput.Current.GetKey(KeyCode.Equals) ||
                       UnityInput.Current.GetKey(KeyCode.KeypadPlus);
            }

            if (shortcut.MainKey == KeyCode.Minus)
            {
                return UnityInput.Current.GetKey(KeyCode.Minus) || UnityInput.Current.GetKey(KeyCode.KeypadMinus);
            }

            return IsHeld(shortcut);
        }

        private static bool IsHeld(KeyboardShortcut shortcut)
        {
            if (!UnityInput.Current.GetKey(shortcut.MainKey))
            {
                return false;
            }

            if (shortcut.Modifiers != null)
            {
                foreach (KeyCode modifier in shortcut.Modifiers)
                {
                    if (!UnityInput.Current.GetKey(modifier))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private Camera FindMainCamera()
        {
            NovrCompatibility.Refresh();
            if (_vrCompatibility != null &&
                _vrCompatibility.Value)
            {
                Camera tracked = NovrCompatibility.TrackedMainCamera;
                if (tracked != null)
                {
                    return tracked;
                }
            }

            CameraStateManager cameraManager = SceneSingleton<CameraStateManager>.i;
            Camera main = cameraManager != null
                ? cameraManager.mainCamera
                : null;
            if (main != null && main.isActiveAndEnabled)
            {
                return main;
            }

            Camera unityMain = Camera.main;
            if (unityMain != null)
            {
                return unityMain;
            }

            return main;
        }

        private static string CameraName(Camera camera)
        {
            return camera != null ? camera.name : "none";
        }

        private void EnsurePanelCamera(Camera mainCamera, Camera cockpitCamera)
        {
            if (mainCamera == null || cockpitCamera == null)
            {
                return;
            }

            if (_panelCameraObject == null || _panelCamera == null)
            {
                _panelCameraObject = new GameObject("SeeThroughAirframe_PanelCamera");
                _panelCameraObject.hideFlags = HideFlags.DontSave;
                _panelCameraObject.transform.SetParent(cockpitCamera.transform, false);

                _panelCamera = _panelCameraObject.AddComponent<Camera>();
                _panelCamera.enabled = false;
                _panelCamera.clearFlags = CameraClearFlags.Nothing;
                _panelCamera.depth = 0f;
                _panelCamera.allowHDR = cockpitCamera.allowHDR;
                _panelCamera.allowMSAA = false;
                _panelCamera.useOcclusionCulling = false;
                _panelCamera.cullingMask = 1 << OwnAircraftIsolation.PanelLayer;

                UniversalAdditionalCameraData cameraData =
                    _panelCamera.GetUniversalAdditionalCameraData();
                if (cameraData != null)
                {
                    cameraData.renderType = CameraRenderType.Overlay;
                    cameraData.renderShadows = false;
                    cameraData.renderPostProcessing = false;
                    cameraData.requiresDepthTexture = false;
                    cameraData.requiresColorTexture = false;

                    UniversalAdditionalCameraData cockpitData =
                        cockpitCamera.GetUniversalAdditionalCameraData();
                    if (cockpitData != null)
                    {
                        // URP 17 has no public rendererIndex getter; read
                        // the cockpit index and apply it via public SetRenderer.
                        object rendererIndex = GetPrivateField(
                            cockpitData,
                            "m_RendererIndex");
                        if (rendererIndex is int)
                        {
                            cameraData.SetRenderer((int)rendererIndex);
                        }
                    }
                }
            }

            _panelCameraObject.transform.SetParent(cockpitCamera.transform, false);
            _panelCameraObject.transform.localPosition = Vector3.zero;
            _panelCameraObject.transform.localRotation = Quaternion.identity;
            _panelCamera.fieldOfView = cockpitCamera.fieldOfView;
            _panelCamera.nearClipPlane = cockpitCamera.nearClipPlane;
            _panelCamera.farClipPlane = cockpitCamera.farClipPlane;
            _panelCamera.aspect = cockpitCamera.aspect;
            _panelCamera.rect = cockpitCamera.rect;
            _panelCamera.allowHDR = cockpitCamera.allowHDR;
            _panelCamera.cullingMask = 1 << OwnAircraftIsolation.PanelLayer;
            _panelCamera.enabled = true;

            UniversalAdditionalCameraData mainData = mainCamera.GetUniversalAdditionalCameraData();
            if (mainData == null)
            {
                return;
            }

            List<Camera> stack = mainData.cameraStack;
            if (stack == null || stack.Contains(_panelCamera))
            {
                return;
            }

            int cockpitIndex = stack.IndexOf(cockpitCamera);
            int insertIndex = cockpitIndex >= 0 ? cockpitIndex + 1 : stack.Count;
            stack.Insert(Mathf.Clamp(insertIndex, 0, stack.Count), _panelCamera);
            Logger.LogInfo("Panel camera inserted after cockpit camera in the URP stack.");
        }

        private void RemovePanelCamera()
        {
            if (_mainCamera != null && _panelCamera != null)
            {
                UniversalAdditionalCameraData mainData = _mainCamera.GetUniversalAdditionalCameraData();
                if (mainData != null)
                {
                    List<Camera> stack = mainData.cameraStack;
                    if (stack != null)
                    {
                        stack.Remove(_panelCamera);
                    }
                }
            }

            if (_panelCamera != null)
            {
                _panelCamera.enabled = false;
            }
        }

        private static object GetPrivateField(object target, string fieldName)
        {
            if (target == null)
            {
                return null;
            }

            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null ? field.GetValue(target) : null;
        }

        private Camera FindCockpitCamera(Camera mainCamera)
        {
            if (mainCamera == null)
            {
                return null;
            }

            Camera hudOverlayCamera = GetPhysicalHudOverlayCamera();
            Camera flirCamera = _flirRig != null ? _flirRig.Camera : null;
            UniversalAdditionalCameraData cameraData =
                mainCamera.GetUniversalAdditionalCameraData();
            List<Camera> stack = cameraData != null
                ? cameraData.cameraStack
                : null;

            if (_cockpitCamera != null &&
                _cockpitCamera != hudOverlayCamera &&
                _cockpitCamera != flirCamera &&
                stack != null &&
                stack.Contains(_cockpitCamera))
            {
                return _cockpitCamera;
            }

            _cockpitCamera = null;
            if (stack != null)
            {
                CameraStateManager cameraState =
                    SceneSingleton<CameraStateManager>.i;
                Camera stateCockpitCamera = cameraState != null
                    ? cameraState.cockpitCamRender
                    : null;
                if (stateCockpitCamera != null &&
                    stateCockpitCamera != hudOverlayCamera &&
                    stateCockpitCamera != flirCamera &&
                    stack.Contains(stateCockpitCamera))
                {
                    _cockpitCamera = stateCockpitCamera;
                    return _cockpitCamera;
                }

                for (int i = 0; i < stack.Count; i++)
                {
                    Camera stacked = stack[i];
                    if (stacked == null ||
                        stacked == hudOverlayCamera ||
                        stacked == flirCamera)
                    {
                        continue;
                    }

                    if (stacked.name.IndexOf(
                            "cockpit",
                            StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _cockpitCamera = stacked;
                        return _cockpitCamera;
                    }
                }
            }

            // Some camera stacks are rebuilt or hidden by the VR mod. Fall
            // back to a cockpit-named camera parented under the main rig.
            Camera[] cameras = Camera.allCameras;
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera candidate = cameras[i];
                if (candidate == null ||
                    candidate == hudOverlayCamera ||
                    candidate == flirCamera ||
                    !candidate.isActiveAndEnabled ||
                    candidate.targetTexture != null ||
                    candidate.name.IndexOf(
                        "cockpit",
                        StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                if (candidate.transform == mainCamera.transform ||
                    candidate.transform.IsChildOf(mainCamera.transform))
                {
                    _cockpitCamera = candidate;
                    return _cockpitCamera;
                }
            }

            return null;
        }

        private bool IsLocalCockpitView(out Aircraft localAircraft)
        {
            localAircraft = null;

            CameraStateManager cameraManager = SceneSingleton<CameraStateManager>.i;
            if (cameraManager == null || cameraManager.currentState != cameraManager.cockpitState)
            {
                return false;
            }

            if (!(cameraManager.followingUnit is Aircraft followingAircraft))
            {
                return false;
            }

            if (!GameManager.GetLocalAircraft(out localAircraft) || localAircraft == null)
            {
                return false;
            }

            return followingAircraft == localAircraft;
        }

        private void ShowNotification(string text)
        {
            _notificationText = text;
            _notificationTimer = 2.2f;
        }

        private void UpdatePerformanceStats()
        {
            if (!_showPerformanceStats.Value)
            {
                _performanceFrames = 0;
                _performanceDeltaSum = 0f;
                _performanceWindowStart = Time.unscaledTime;
                return;
            }

            _performanceFrames++;
            _performanceDeltaSum += Time.unscaledDeltaTime;
            if (Time.unscaledTime - _performanceWindowStart < 5f)
            {
                return;
            }

            float averageFps = _performanceFrames /
                               Mathf.Max(_performanceDeltaSum, 0.0001f);
            float averageMs = _performanceDeltaSum * 1000f /
                              Mathf.Max(_performanceFrames, 1);
            int rendered = _feedRenderCount;
            int feedRenders = rendered - _lastFeedRenderCount;
            _lastFeedRenderCount = rendered;
            _performanceFrames = 0;
            _performanceDeltaSum = 0f;
            _performanceWindowStart = Time.unscaledTime;

            Logger.LogInfo(
                "Performance: fps=" + averageFps.ToString("0.0") +
                " frameMs=" + averageMs.ToString("0.00") +
                " mode=" + _currentMode +
                " session=" + _sessionActive +
                " flirCamRenders=" + feedRenders +
                " contourRate=" + _contourMaskUpdateRate.Value.ToString("0") +
                " outlineRate=" + _targetOutlineUpdateRate.Value.ToString("0") +
                " zoom=" + _zoom.ToString("0.0") +
                " effZoom=" + _lastEffectiveZoom.ToString("0.0") +
                " fov=" + (_flirRig != null && _flirRig.Camera != null
                    ? _flirRig.Camera.fieldOfView.ToString("0.000")
                    : "0") +
                " projFov=" + (_flirRig != null
                    ? _flirRig.ProjectionFov.ToString("0.000")
                    : "0") +
                " exposure=" + _exposure.ToString("0.00") +
                " autoEV=" + _autoExposureRuntimeEv.ToString("+0.00;-0.00;0.00") +
                " luma=" + _sceneLumaEstimate.ToString("0.0000") +
                " signal=" + _autoExposureMeasuredSignal.ToString("0.000") +
                " trim=" + (_autoExposureBlackSkyTrim.Value * 100f).ToString("0") +
                "% samples=" + _autoExposureIncludedSamples +
                " hmd=" + GetWindowWidthFraction().ToString("0.00") +
                "x" + GetWindowHeightFraction().ToString("0.00"));
        }

        private string BuildPerformanceContext()
        {
            return
                "scene=" + SceneManager.GetActiveScene().name +
                " mode=" + _currentMode +
                " flir=" + _sessionActive +
                " ir=" + (_thermalGlow != null
                    ? _thermalGlow.Snapshot.SourceCount
                    : 0) +
                " targets=" + (_outlineTracker != null
                    ? _outlineTracker.ActiveCount
                    : 0) +
                " input=" + InputFieldChecker.InsideInputField +
                " settings=" + (_settingsWindow != null &&
                                _settingsWindow.IsOpen) +
                " console=" + _testerConsoleOpen;
        }

        private void UpdateNotification()
        {
            if (_notificationTimer > 0f)
            {
                _notificationTimer = Mathf.Max(0f, _notificationTimer - Time.unscaledDeltaTime);
            }
        }

        private static Rect ClampRectToScreen(Rect rect)
        {
            float xMin = Mathf.Max(0f, rect.xMin);
            float yMin = Mathf.Max(0f, rect.yMin);
            float xMax = Mathf.Min(Screen.width, rect.xMax);
            float yMax = Mathf.Min(Screen.height, rect.yMax);
            if (xMax <= xMin || yMax <= yMin)
            {
                // An off-screen/behind-camera rect is empty, never full-screen.
                // Callers treat an empty rect as "not visible" or "no overlap".
                return default(Rect);
            }

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }


        private void DrawZoomHud()
        {
            if (!_zoomHudEnabled.Value ||
                !_sessionActive ||
                _flirBlend <= 0.001f ||
                IsBootHidingHud() ||
                (_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen))
            {
                return;
            }

            if (Event.current != null &&
                Event.current.type != EventType.Repaint)
            {
                return;
            }

            float displayZoom =
                _flirRig != null &&
                _flirRig.Camera != null &&
                _flirRig.Camera.fieldOfView > 0.0001f
                    ? _flirRig.EffectiveZoom
                    : _zoom;
            if (Mathf.Abs(displayZoom - _zoomHudLastValue) > 0.0005f)
            {
                _zoomHudLastValue = displayZoom;
                _zoomHudLastChange = Time.unscaledTime;
            }

            float idle = Time.unscaledTime - _zoomHudLastChange;
            float fade = 1f;
            if (_zoomHudFade.Value)
            {
                float delay = Mathf.Max(0.25f, _zoomHudFadeDelay.Value);
                if (idle > delay)
                {
                    fade = 1f - Mathf.Clamp01((idle - delay) / 0.6f);
                }
            }

            if (_zoomHudOnlyWhileZooming.Value &&
                idle > Mathf.Max(0.5f, _zoomHudFadeDelay.Value) + 0.6f)
            {
                fade = 0f;
            }

            fade *= _zoomHudOpacity.Value *
                    Mathf.Clamp01(_hmdVisibility);
            if (fade <= 0.001f)
            {
                return;
            }

            Camera feedCamera = GetFeedQuadCamera();
            if (feedCamera == null ||
                _feedQuad == null ||
                !_feedQuad.TryGetInnerWindowScreenRect(
                    feedCamera,
                    WindowPadding,
                    GetHmdContentInsetPixels(),
                    out Rect windowRect))
            {
                return;
            }

            windowRect = ClampRectToScreen(windowRect);
            if (windowRect.width <= 1f || windowRect.height <= 1f)
            {
                return;
            }

            float fov = _flirRig != null && _flirRig.Camera != null
                ? _flirRig.Camera.fieldOfView
                : 0f;
            string valueText;
            switch (_zoomHudFormat.Value)
            {
                case ZoomHudFormat.Fov:
                    valueText = "FOV " + fov.ToString("0.0") + "�";
                    break;
                case ZoomHudFormat.Both:
                    valueText = displayZoom.ToString("0.0") + "x  FOV " +
                                fov.ToString("0.0") + "�";
                    break;
                default:
                    valueText = displayZoom.ToString("0.0") + "x";
                    break;
            }

            int fontSize = Mathf.Max(
                10,
                Mathf.RoundToInt(
                    _zoomHudFontSize.Value *
                    Mathf.Clamp(_zoomHudSize.Value, 0.5f, 2f)));
            if (_zoomHudLabelStyle == null ||
                _zoomHudStyleFontSize != fontSize ||
                !ReferenceEquals(_zoomHudStyleFont, _uiBodyFont))
            {
                _zoomHudLabelStyle = new GUIStyle(GUI.skin.label)
                {
                    font = _uiBodyFont,
                    fontSize = fontSize,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    wordWrap = false,
                    clipping = TextClipping.Overflow,
                    padding = new RectOffset(0, 0, 0, 0),
                    richText = false
                };
                _zoomHudStyleFontSize = fontSize;
                _zoomHudStyleFont = _uiBodyFont;
                _zoomHudSmallStyle = new GUIStyle(GUI.skin.label)
                {
                    font = _uiBodyFont,
                    fontSize = Mathf.Max(
                        8,
                        Mathf.RoundToInt(fontSize * 0.68f)),
                    alignment = TextAnchor.MiddleLeft,
                    wordWrap = false,
                    clipping = TextClipping.Overflow,
                    padding = new RectOffset(0, 0, 0, 0),
                    richText = false
                };
            }

            ZoomHudStyle style = _zoomHudStyle.Value;
            float padding = Mathf.Max(6f, fontSize * 0.38f);
            Vector2 textSize = _zoomHudLabelStyle.CalcSize(
                new GUIContent(valueText));
            bool scaleStyle = style != ZoomHudStyle.Text;
            float width = scaleStyle
                ? Mathf.Max(fontSize * 9.5f, textSize.x + padding * 2f)
                : textSize.x + padding * 2f;
            float valueLineHeight = Mathf.Max(
                fontSize * 1.35f,
                textSize.y);
            float height;
            if (scaleStyle)
            {
                float scaleHeight =
                    fontSize *
                    (style == ZoomHudStyle.FullScale ? 3.2f : 2.35f) +
                    padding;
                float minimumHeight =
                    valueLineHeight +
                    padding +
                    (style == ZoomHudStyle.FullScale ? 32f : 18f);
                height = Mathf.Max(scaleHeight, minimumHeight);
            }
            else
            {
                height = valueLineHeight + padding * 1.2f;
            }

            Rect rect = FindZoomHudRect(windowRect, width, height);

            int originalDepth = GUI.depth;
            Color originalGuiColor = GUI.color;
            GUI.depth = -900;
            Color hudColor = _zoomHudColor.Value;
            hudColor.a = 1f;
            Color background = new Color(0.01f, 0.035f, 0.025f, 0.38f * fade);
            if (_zoomHudBackground.Value)
            {
                GUI.color = background;
                GUI.DrawTexture(
                    new Rect(rect.x, rect.y, rect.width, rect.height),
                    Texture2D.whiteTexture);
            }

            Color textColor = new Color(
                hudColor.r,
                hudColor.g,
                hudColor.b,
                fade);
            _zoomHudLabelStyle.normal.textColor = textColor;
            if (_zoomHudSmallStyle != null)
            {
                _zoomHudSmallStyle.normal.textColor = new Color(
                    hudColor.r,
                    hudColor.g,
                    hudColor.b,
                    fade * 0.62f);
            }

            bool zoomGlow = _symbologyGlowEnabled.Value &&
                            _symbologyGlowIntensity.Value > 0.001f;
            float glowSpread = zoomGlow
                ? Mathf.Clamp(GlowRadiusPxForUi(), 1f, 5f)
                : 0f;
            float glowScale = zoomGlow
                ? Mathf.Clamp01(0.55f + _symbologyGlowIntensity.Value * 1.5f)
                : 0f;
            Rect valueRect = new Rect(
                rect.x + padding,
                rect.y + padding * 0.15f,
                Mathf.Max(1f, rect.width - padding * 2f),
                valueLineHeight);
            GUI.color = Color.white;
            if (zoomGlow)
            {
                _zoomHudLabelStyle.normal.textColor = new Color(
                    hudColor.r,
                    hudColor.g,
                    hudColor.b,
                    fade * 0.22f * glowScale);
                GUI.Label(
                    new Rect(valueRect.x - glowSpread, valueRect.y, valueRect.width, valueRect.height),
                    valueText,
                    _zoomHudLabelStyle);
                GUI.Label(
                    new Rect(valueRect.x + glowSpread, valueRect.y, valueRect.width, valueRect.height),
                    valueText,
                    _zoomHudLabelStyle);
                GUI.Label(
                    new Rect(valueRect.x, valueRect.y - glowSpread, valueRect.width, valueRect.height),
                    valueText,
                    _zoomHudLabelStyle);
                GUI.Label(
                    new Rect(valueRect.x, valueRect.y + glowSpread, valueRect.width, valueRect.height),
                    valueText,
                    _zoomHudLabelStyle);
                _zoomHudLabelStyle.normal.textColor = textColor;
            }

            GUI.Label(valueRect, valueText, _zoomHudLabelStyle);

            if (!scaleStyle)
            {
                GUI.color = originalGuiColor;
                GUI.depth = originalDepth;
                return;
            }

            float scaleLeft = rect.x + padding;
            float scaleRight = rect.xMax - padding;
            float scaleY = rect.yMax - padding * 0.9f;
            float scaleWidth = Mathf.Max(1f, scaleRight - scaleLeft);
            float maxZoom = Mathf.Max(1f, _maxZoom);
            float normalized = Mathf.InverseLerp(1f, maxZoom, displayZoom);

            if (zoomGlow)
            {
                GUI.color = new Color(
                    hudColor.r,
                    hudColor.g,
                    hudColor.b,
                    fade * 0.14f * glowScale);
                GUI.DrawTexture(
                    new Rect(
                        scaleLeft - glowSpread * 0.5f,
                        scaleY - glowSpread,
                        scaleWidth + glowSpread,
                        glowSpread * 2f + 1f),
                    Texture2D.whiteTexture);
            }

            GUI.color = new Color(hudColor.r, hudColor.g, hudColor.b, fade * 0.28f);
            GUI.DrawTexture(
                new Rect(scaleLeft, scaleY, scaleWidth, 1f),
                Texture2D.whiteTexture);

            GUI.color = new Color(hudColor.r, hudColor.g, hudColor.b, fade * 0.72f);
            GUI.DrawTexture(
                new Rect(scaleLeft, scaleY - 1f, scaleWidth * normalized, 2f),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(
                    scaleLeft + scaleWidth * normalized - 1f,
                    scaleY - 5f,
                    2f,
                    10f),
                Texture2D.whiteTexture);

            for (int tick = 0; tick <= 4; tick++)
            {
                float tickX = scaleLeft + scaleWidth * (tick / 4f);
                float tickHeight = tick == 0 || tick == 4 ? 5f : 3f;
                GUI.DrawTexture(
                    new Rect(tickX, scaleY - tickHeight + 1f, 1f, tickHeight),
                    Texture2D.whiteTexture);
            }

            if (style == ZoomHudStyle.FullScale && _zoomHudSmallStyle != null)
            {
                float smallHeight = Mathf.CeilToInt(
                    Mathf.Max(8f, fontSize * 0.68f) * 1.45f);
                float smallY = scaleY - 6f - smallHeight;
                GUI.Label(
                    new Rect(scaleLeft, smallY, 58f, smallHeight),
                    "1x",
                    _zoomHudSmallStyle);
                string maxText = maxZoom.ToString("0.#") + "x";
                GUI.Label(
                    new Rect(
                        scaleRight - 58f,
                        smallY,
                        58f,
                        smallHeight),
                    maxText,
                    _zoomHudSmallStyle);
            }

            GUI.color = originalGuiColor;
            GUI.depth = originalDepth;
        }

        private Rect PlaceHudRect(
            Rect windowRect,
            float width,
            float height,
            ZoomHudCorner corner,
            float marginX,
            float marginY,
            float offsetX,
            float offsetY)
        {
            float x;
            float y;
            switch (corner)
            {
                case ZoomHudCorner.TopLeft:
                    x = windowRect.xMin + marginX;
                    y = windowRect.yMin + marginY;
                    break;
                case ZoomHudCorner.TopRight:
                    x = windowRect.xMax - width - marginX;
                    y = windowRect.yMin + marginY;
                    break;
                case ZoomHudCorner.BottomLeft:
                    x = windowRect.xMin + marginX;
                    y = windowRect.yMax - height - marginY;
                    break;
                case ZoomHudCorner.BottomRight:
                    x = windowRect.xMax - width - marginX;
                    y = windowRect.yMax - height - marginY;
                    break;
                case ZoomHudCorner.TopCenter:
                    x = windowRect.center.x - width * 0.5f;
                    y = windowRect.yMin + marginY;
                    break;
                case ZoomHudCorner.MiddleLeft:
                    x = windowRect.xMin + marginX;
                    y = windowRect.center.y - height * 0.5f;
                    break;
                case ZoomHudCorner.MiddleRight:
                    x = windowRect.xMax - width - marginX;
                    y = windowRect.center.y - height * 0.5f;
                    break;
                case ZoomHudCorner.BottomCenter:
                    x = windowRect.center.x - width * 0.5f;
                    y = windowRect.yMax - height - marginY;
                    break;
                default:
                    x = windowRect.center.x - width * 0.5f;
                    y = windowRect.center.y - height * 0.5f;
                    break;
            }

            return new Rect(
                x + offsetX,
                y + offsetY,
                width,
                height);
        }

        private Rect FindZoomHudRect(
            Rect windowRect,
            float width,
            float height)
        {
            ZoomHudCorner requested = _zoomHudCorner.Value;
            Rect requestedRect = PlaceHudRect(
                windowRect,
                width,
                height,
                requested,
                12f,
                12f,
                _zoomHudOffsetX.Value,
                _zoomHudOffsetY.Value);
            if (!_zoomHudAvoidOverlap.Value)
            {
                return requestedRect;
            }

            List<Rect> obstacles = new List<Rect>();

            // Keep the HUD away from the center crosshair/game HUD band.
            float centerWidth = Mathf.Clamp(windowRect.width * 0.45f, 120f, 420f);
            float centerHeight = Mathf.Clamp(windowRect.height * 0.45f, 90f, 300f);
            obstacles.Add(new Rect(
                windowRect.center.x - centerWidth * 0.5f,
                windowRect.center.y - centerHeight * 0.5f,
                centerWidth,
                centerHeight));
            if (obstacles.Count == 0)
            {
                return requestedRect;
            }

            Rect padded = new Rect(
                requestedRect.x - 6f,
                requestedRect.y - 6f,
                requestedRect.width + 12f,
                requestedRect.height + 12f);
            bool overlaps = false;
            for (int i = 0; i < obstacles.Count; i++)
            {
                if (padded.Overlaps(obstacles[i]))
                {
                    overlaps = true;
                    break;
                }
            }

            if (!overlaps)
            {
                return requestedRect;
            }

            ZoomHudCorner[] order =
            {
                ZoomHudCorner.TopRight,
                ZoomHudCorner.TopLeft,
                ZoomHudCorner.BottomRight,
                ZoomHudCorner.BottomLeft,
                ZoomHudCorner.MiddleRight,
                ZoomHudCorner.MiddleLeft,
                ZoomHudCorner.TopCenter,
                ZoomHudCorner.BottomCenter,
                ZoomHudCorner.Center
            };
            for (int i = 0; i < order.Length; i++)
            {
                if (order[i] == requested)
                {
                    continue;
                }

                Rect candidate = PlaceHudRect(
                    windowRect,
                    width,
                    height,
                    order[i],
                    12f,
                    12f,
                    0f,
                    0f);
                bool blocked = false;
                for (int j = 0; j < obstacles.Count; j++)
                {
                    if (candidate.Overlaps(obstacles[j]))
                    {
                        blocked = true;
                        break;
                    }
                }

                if (!blocked)
                {
                    return candidate;
                }
            }

            return requestedRect;
        }

        private static void DrawRectOutline(Rect rect, float thickness)
        {
            GUI.DrawTexture(
                new Rect(rect.xMin, rect.yMin, rect.width, thickness),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(rect.xMin, rect.yMax - thickness, rect.width, thickness),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(rect.xMin, rect.yMin, thickness, rect.height),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(rect.xMax - thickness, rect.yMin, thickness, rect.height),
                Texture2D.whiteTexture);
        }

        private void RecordTesterLog(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            if (_testerLogLines.Count >= 200)
            {
                _testerLogLines.RemoveAt(0);
            }

            _testerLogLines.Add(
                DateTime.Now.ToString("HH:mm:ss") + " " + message);
        }

        private string ExportTesterReport()
        {
            try
            {
                StaReport report = new StaReport
                {
                    SchemaVersion = 6,
                    ModVersion = BuildLabel,
                    Timestamp = DateTime.Now.ToString("o"),
                    GameVersion = Application.version,
                    UnityVersion = Application.unityVersion,
                    BepInExVersion = typeof(BaseUnityPlugin)
                        .Assembly.GetName().Version.ToString(),
                    OS = SystemInfo.operatingSystem,
                    CPU = SystemInfo.processorType + " / " +
                          SystemInfo.processorCount + " cores",
                    GPU = SystemInfo.graphicsDeviceName + " / " +
                          SystemInfo.graphicsDeviceVersion,
                    GraphicsApi = SystemInfo.graphicsDeviceVersion,
                    FeedShaderSupported =
                        _feedShader != null && _feedShader.isSupported,
                    TargetMaskShaderSupported =
                        _targetMaskShader != null && _targetMaskShader.isSupported,
                    VulkanBuild = IsVulkanBuild,
                    ScreenWidth = Screen.width,
                    ScreenHeight = Screen.height,
                    Fps = 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f),
                    FrameMs = Time.unscaledDeltaTime * 1000f,
                    AdaptiveScale = _adaptiveScale,
                    AdaptiveTargetFps = _adaptiveTargetFps.Value,
                    FlirResolutionScale = _resolutionScale * _adaptiveScale,
                    TargetContourResolutionScale =
                        _targetContourResolutionScale.Value,
                    Config = BuildConfigReportEntries(),
                    Hmd = BuildHmdReportEntries(),
                    Plume = BuildPlumeReportEntries(),
                    Explosion = BuildExplosionReportEntries(),
                    Assertions = BuildAssertionEntries(),
                    AutoExposure = BuildAutoExposureReportEntries(),
                    Targets = BuildTargetReportEntries(),
                    Thermal = BuildThermalGlowReports(),
                    ThermalGlow = BuildThermalGlowReportEntries(),
                    Gunfire = BuildGunfireReportEntries(),
                    Zoom = BuildZoomReportEntries(),
                    Isolation = BuildIsolationReportEntries(),
                    Depth = BuildDepthReportEntries(),
                    Meter = BuildMeterReportEntries(),
                    InputUI = _settingsWindow != null
                        ? _settingsWindow.BuildInputUiReportEntries()
                        : new ReportEntry[0],
                    Scene = BuildSceneReportEntries(),
                    Performance = _performance != null
                        ? _performance.BuildReportEntries()
                        : new ReportEntry[0],
                    Recorder = _recorderLines.ToArray(),
                    Logs = _testerLogLines.ToArray(),
                    Trace = _autoExposureTrace.ToArray()
                };

                string directory = Path.Combine(
                    Paths.PluginPath,
                    "HMDFLIROverlay",
                    "Reports");
                Directory.CreateDirectory(directory);
                string path = Path.Combine(
                    directory,
                    "STA-report-" +
                    DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") +
                    ".json");
                File.WriteAllText(path, TesterReportJson.ToJson(report));
                _lastReportPath = path;
                Logger.LogInfo("Tester report exported: " + path);
                RecordTesterLog("Exported JSON report: " + path);
                return path;
            }
            catch (Exception exception)
            {
                Logger.LogWarning("Tester report export failed: " + exception.Message);
                RecordTesterLog("Report export failed: " + exception.Message);
                return string.Empty;
            }
        }

        private ReportEntry[] BuildConfigReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            ConfigEntryBase[] configEntries = ConfigEntryUtil.GetAllEntries(Config);
            uint hash = 2166136261u;
            int changed = 0;
            for (int i = 0; i < configEntries.Length; i++)
            {
                ConfigEntryBase entry = configEntries[i];
                string key = entry.Definition.Section + "/" +
                             entry.Definition.Key;
                string value = entry.BoxedValue != null
                    ? entry.BoxedValue.ToString()
                    : string.Empty;
                hash = MixConfigHash(hash, key);
                hash = MixConfigHash(hash, value);

                object defaultValue = entry.DefaultValue;
                bool isDefault = defaultValue == null
                    ? entry.BoxedValue == null
                    : defaultValue.Equals(entry.BoxedValue);
                if (isDefault)
                {
                    continue;
                }

                changed++;
                AddReportEntry(entries, key, entry.BoxedValue);
            }

            AddReportEntry(entries, "Config Changed Count", changed);
            AddReportEntry(entries, "Config Hash", hash.ToString("X8"));
            return entries.ToArray();
        }

        private static uint MixConfigHash(uint hash, string value)
        {
            if (value == null)
            {
                return hash;
            }

            for (int i = 0; i < value.Length; i++)
            {
                hash = (hash ^ value[i]) * 16777619u;
            }

            return hash;
        }

        private ReportEntry[] BuildExplosionReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            AddReportEntry(
                entries,
                "Cauliflower Enabled",
                _explosionOverhaulEnabled != null &&
                _explosionOverhaulEnabled.Value);
            AddReportEntry(
                entries,
                "Explosion Raw Passthrough",
                _explosionRawPassthrough != null &&
                _explosionRawPassthrough.Value);
            AddReportEntry(
                entries,
                "Raw Fire Heat",
                _rawFireHeatEnabled != null &&
                _rawFireHeatEnabled.Value);
            AddReportEntry(
                entries,
                "Raw Fire Strength",
                _rawFireHeatStrength != null
                    ? _rawFireHeatStrength.Value
                    : 0f);
            AddReportEntry(entries, "Raw Fire Debug", _rawFireHeatDebug != null &&
                                                      _rawFireHeatDebug.Value);
            AddReportEntry(entries, "Raw Fire Glow", _rawFireHeatGlow.Value);
            AddReportEntry(entries, "Raw Fire Glow Radius", _rawFireHeatGlowRadius.Value);
            AddReportEntry(entries, "Raw Fire Glow Level", _rawFireHeatGlowLevel.Value);
            AddReportEntry(entries, "Raw Fire Glow Feather", _rawFireHeatGlowFeather.Value);
            AddReportEntry(entries, "Raw Fire Glow Redness", _rawFireHeatGlowRed.Value);
            AddReportEntry(entries, "Raw Fire Fill Level", _rawFireHeatFillLevel.Value);
            try
            {
                AddReportEntry(
                    entries,
                    "Explosion Test Mission",
                    MissionManager.CurrentMission != null
                        ? MissionManager.CurrentMission.Name
                        : "none");
            }
            catch
            {
                AddReportEntry(
                    entries,
                    "Explosion Test Mission",
                    "unavailable");
            }
            AddReportEntry(
                entries,
                "Cauliflower Shader",
                _explosionMaskShader != null &&
                _explosionMaskShader.isSupported);
            AddReportEntry(
                entries,
                "Cauliflower Mask Active",
                _explosionMaskRenderer != null &&
                _explosionMaskRenderer.HasContent);
            AddReportEntry(
                entries,
                "Cauliflower Mask Has Content",
                _explosionMaskRenderer != null &&
                _explosionMaskRenderer.HasContent);
            AddReportEntry(
                entries,
                "Cauliflower Mask Content Source",
                _explosionMaskRenderer == null
                    ? "none"
                    : _explosionMaskRenderer.QuadCount > 0 &&
                      _explosionMaskRenderer.LiveSourceCount > 0
                        ? "quads+live"
                        : _explosionMaskRenderer.QuadCount > 0
                            ? "quads"
                            : _explosionMaskRenderer.LiveSourceCount > 0
                                ? "live"
                                : "none");
            AddReportEntry(
                entries,
                "Cauliflower Raw Game Likely",
                _explosionDirector != null &&
                _explosionDirector.ActiveCount > 0 &&
                (_explosionMaskRenderer == null ||
                 !_explosionMaskRenderer.HasContent));
            AddReportEntry(
                entries,
                "Cauliflower Mask Size",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.MaskSize
                    : "none");
            AddReportEntry(
                entries,
                "Cauliflower Mask Quads",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.QuadCount
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Mask Rejected",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.RejectedCount
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Mask Center World",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.MaskCenterWorld.ToString(
                        "0.0")
                    : "none");
            AddReportEntry(
                entries,
                "Cauliflower Mask Center D X",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.MaskCenterDeltaWorld.x
                        .ToString("0.00")
                    : "0");
            AddReportEntry(
                entries,
                "Cauliflower Mask Center D Y",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.MaskCenterDeltaWorld.y
                        .ToString("0.00")
                    : "0");
            AddReportEntry(
                entries,
                "Cauliflower Mask Center D Z",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.MaskCenterDeltaWorld.z
                        .ToString("0.00")
                    : "0");
            AddReportEntry(
                entries,
                "Cauliflower Mask Center D Screen",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.MaskCenterDeltaScreen
                        .ToString("0.00")
                    : "0");
            AddReportEntry(
                entries,
                "Cauliflower Mask Anchor Kind",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.MaskAnchorKind
                    : "none");
            AddReportEntry(
                entries,
                "Cauliflower Anchor Rank",
                _explosionDirector != null &&
                _explosionDirector.Strongest != null
                    ? _explosionDirector.Strongest.AnchorRank
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Anchor Marker",
                _explosionAnchorMarker != null &&
                _explosionAnchorMarker.Value);
            AddReportEntry(
                entries,
                "Cauliflower Anchor Marker Visible",
                ExplosionAnchorMarkerVisible);
            AddReportEntry(
                entries,
                "Cauliflower Mask Radius",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.MaskRadius.ToString(
                        "0.0")
                    : "0");
            AddReportEntry(
                entries,
                "Cauliflower Mask Bounds Span",
                _explosionMaskRenderer != null
                    ? (_explosionMaskRenderer.MaskRadius * 2f)
                        .ToString("0.0")
                    : "0");
            AddReportEntry(
                entries,
                "Cauliflower Mask Spread",
                MaskSpread().ToString("0.0"));
            AddReportEntry(
                entries,
                "Cauliflower Mask Suppressed Stale",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.SuppressedStale
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Mask Extent Limit",
                _explosionMaskExtentLimit != null
                    ? _explosionMaskExtentLimit.Value
                    : 90f);
            AddReportEntry(
                entries,
                "Cauliflower Dust Radius Scale",
                _explosionDustRadiusScale != null
                    ? _explosionDustRadiusScale.Value
                    : 0.35f);
            AddReportEntry(
                entries,
                "Cauliflower Debris Extent Scale",
                _explosionDebrisExtentScale != null
                    ? _explosionDebrisExtentScale.Value
                    : 0.45f);
            AddReportEntry(
                entries,
                "Cauliflower Mask Draw Max Age",
                _explosionMaskDrawMaxAge != null
                    ? _explosionMaskDrawMaxAge.Value
                    : 45f);
            AddReportEntry(
                entries,
                "Cauliflower Mask Follow Feed",
                _explosionMaskFeedSync == null ||
                _explosionMaskFeedSync.Value);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Mode",
                true);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Sources",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabSourceCount
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Particles",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabParticleCount
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Rejected Oversize",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabOversizeRejected
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Largest Source",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabLargestSourceName
                    : "none");
            AddReportEntry(
                entries,
                "Cauliflower Prefab Largest Screen",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer
                        .PrefabLargestScreenFraction
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Coverage",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabCoverage
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Capped",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabCapped
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Prefab First Source",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabFirstSourceName
                    : "none");
            AddReportEntry(
                entries,
                "Cauliflower Prefab First Class",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabFirstSourceClass
                    : "none");
            AddReportEntry(
                entries,
                "Cauliflower Prefab First Screen",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabFirstSourceScreen
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Prefab First Area",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabFirstSourceArea
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Skipped Flash",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabSkippedFlash
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Skipped Natural Smoke",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabSkippedNaturalSmoke
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Profile Fallback",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.ProfileFallbackCount
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Scene Depth",
                MaskDepthPrefill.IsAvailable);
            AddReportEntry(
                entries,
                "Cauliflower Depth Texture",
                _flirRig != null &&
                _flirRig.DepthTexture != null
                    ? _flirRig.DepthTexture.width + "x" +
                      _flirRig.DepthTexture.height
                    : "none");
            AddReportEntry(
                entries,
                "Cauliflower Depth Copy",
                _depthCopySucceeded);
            AddReportEntry(
                entries,
                "Cauliflower Depth Source",
                _depthCopySource);
            AddReportEntry(
                entries,
                "Cauliflower Depth Source Format",
                _depthCopySourceFormat);
            AddReportEntry(
                entries,
                "Cauliflower Depth Verified",
                _depthVerified);
            AddReportEntry(
                entries,
                "Cauliflower Depth Valid",
                _flirDepthValid);
            AddReportEntry(
                entries,
                "Cauliflower Depth Failure",
                _depthCopyFailureReason);
            AddReportEntry(
                entries,
                "Cauliflower Depth Readback Center",
                _depthReadbackCenter);
            AddReportEntry(
                entries,
                "Cauliflower Depth Readback Min",
                _depthReadbackMin);
            AddReportEntry(
                entries,
                "Cauliflower Depth Readback Max",
                _depthReadbackMax);
            AddReportEntry(
                entries,
                "Cauliflower Depth Readback Mean",
                _depthReadbackMean);
            AddReportEntry(
                entries,
                "Cauliflower Depth Readback Std Dev",
                _depthReadbackStdDev);
            AddReportEntry(
                entries,
                "Cauliflower Depth Readback Invalid",
                _depthReadbackInvalid);
            AddReportEntry(
                entries,
                "Cauliflower Depth Readback Age Ms",
                _depthReadbackTime > 0f
                    ? (Time.unscaledTime - _depthReadbackTime) * 1000f
                    : -1f);
            AddReportEntry(
                entries,
                "Cauliflower Depth Readback Errors",
                _depthReadbackErrorCount);
            AddReportEntry(
                entries,
                "Cauliflower Depth Reversed Z",
                SystemInfo.usesReversedZBuffer);
            AddReportEntry(
                entries,
                "Cauliflower Depth ZBuffer",
                _sceneZBufferParams.ToString("F6"));
            AddReportEntry(
                entries,
                "Cauliflower Mask Depth Bits",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.TextureDepthBits
                    : 0);
            AddReportEntry(
                entries,
                "Mask Prefill Failures",
                MaskDepthPrefill.FailureCount);
            AddReportEntry(
                entries,
                "Mask Prefill Session Failures",
                MaskDepthPrefill.SessionFailureCount);
            AddReportEntry(
                entries,
                "Mask Prefill Last Failure",
                MaskDepthPrefill.LastFailure);
            AddReportEntry(
                entries,
                "Cauliflower Hidden Fire Particles",
                _lastHiddenFireRenderers);
            AddReportEntry(
                entries,
                "Cauliflower Hidden Explosion Particles",
                _lastHiddenExplosionParticles);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Global Attenuated",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabGlobalAttenuated
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Prefab First Clamped",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabFirstSourceClamped
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Invalid Projection",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabInvalidProjection
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Skipped Trail",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabSkippedTrail
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Skipped Textureless",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer
                        .PrefabSkippedTextureless
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Prefab Skipped Tank",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.PrefabSkippedTank
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Inside Smoke",
                _insideSmoke);
            AddReportEntry(
                entries,
                "Cauliflower Hidden Tank Smoke",
                _lastStorageTankHidden);
            AddReportEntry(
                entries,
                "Cauliflower Hidden Explosion Lights",
                _lastExplosionHiddenLights);
            AddReportEntry(
                entries,
                "Cauliflower Hidden Explosion Flash Renderers",
                _lastExplosionHiddenFlashRenderers);
            AddReportEntry(
                entries,
                "Cauliflower Feed Age Ms",
                _maskFeedAgeMs);
            AddReportEntry(
                entries,
                "Cauliflower Mask Build Rate",
                _maskBuildRate);
            AddReportEntry(
                entries,
                "Cauliflower Mask Feed Synced",
                !(_explosionMaskFeedSync == null ||
                  _explosionMaskFeedSync.Value) ||
                _feedVpAgeFrames <= 1
                    ? "synced"
                    : "unsynced");
            AddReportEntry(
                entries,
                "Cauliflower Feed Vp Age Frames",
                _feedVpAgeFrames);
            AddReportEntry(
                entries,
                "Cauliflower Mask Build Pose Delta",
                _maskBuildPoseDelta);
            AddReportEntry(
                entries,
                "Cauliflower Quads Fire",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LayerQuads(0) +
                      _explosionMaskRenderer.LayerQuads(1)
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Quads Smoke",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LayerQuads(2)
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Quads Dust",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LayerQuads(3)
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Quads Shock",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LayerQuads(4)
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Quads Debris",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LayerQuads(5)
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Extent Fire",
                _explosionMaskRenderer != null
                    ? Mathf.Max(
                        _explosionMaskRenderer.LayerExtent(0),
                        _explosionMaskRenderer.LayerExtent(1))
                      .ToString("0.0")
                    : "0");
            AddReportEntry(
                entries,
                "Cauliflower Extent Smoke",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LayerExtent(2)
                        .ToString("0.0")
                    : "0");
            AddReportEntry(
                entries,
                "Cauliflower Extent Dust",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LayerExtent(3)
                        .ToString("0.0")
                    : "0");
            AddReportEntry(
                entries,
                "Cauliflower Extent Debris",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LayerExtent(5)
                        .ToString("0.0")
                    : "0");
            AddReportEntry(
                entries,
                "Cauliflower Extent Shock",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LayerExtent(4)
                        .ToString("0.0")
                    : "0");
            AddReportEntry(
                entries,
                "Cauliflower Mask Visible Groups",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.VisibleGroups
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Mask Rejected Distance",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.RejectedDistance
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Mask Rejected Viewport",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.RejectedViewport
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Cloud Basis",
                "world");
            AddReportEntry(
                entries,
                "Cauliflower Smoke Rise Limit",
                _explosionSmokeRiseLimit != null
                    ? _explosionSmokeRiseLimit.Value
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Live Sources",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LiveSourceCount
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Live Particles",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LiveParticleCount
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Live Rejected",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LiveRejectedCount
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Build Ms",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LastBuildMs
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Draw Ms",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.LastDrawMs
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Intensity",
                _explosionIntensity != null
                    ? _explosionIntensity.Value
                    : 1f);
            AddReportEntry(
                entries,
                "Cauliflower Smoke Darken",
                _explosionSmokeDarken != null
                    ? _explosionSmokeDarken.Value
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Natural Fire Glow",
                _explosionNaturalGlow != null
                    ? _explosionNaturalGlow.Value
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Thermal Fire Glow",
                _explosionThermalGlow != null
                    ? _explosionThermalGlow.Value
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Natural Embers",
                _explosionNaturalEmbers != null
                    ? _explosionNaturalEmbers.Value
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Explosion Glow",
                _lastExplosionGlowStrength);
            AddReportEntry(
                entries,
                "Cauliflower Synthetic Shockwave",
                _explosionSyntheticShockwave != null &&
                _explosionSyntheticShockwave.Value);
            AddReportEntry(
                entries,
                "Cauliflower Nuke Glow",
                _explosionNukeGlowEnabled != null &&
                _explosionNukeGlowEnabled.Value);
            AddReportEntry(
                entries,
                "Cauliflower Nuke Glow Opacity",
                _explosionNukeGlowOpacity != null
                    ? _explosionNukeGlowOpacity.Value
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Nuke Glow Color",
                _explosionNukeGlowColor != null
                    ? _explosionNukeGlowColor.Value.ToString()
                    : "none");
            AddReportEntry(
                entries,
                "Cauliflower Live Particles Enabled",
                _explosionLiveParticles != null &&
                _explosionLiveParticles.Value);
            AddReportEntry(
                entries,
                "Cauliflower Strategic Live",
                _explosionStrategicLive != null &&
                _explosionStrategicLive.Value);
            AddReportEntry(
                entries,
                "Cauliflower Heavy Live",
                _explosionLiveHeavy != null &&
                _explosionLiveHeavy.Value);
            AddReportEntry(
                entries,
                "Cauliflower Unknown Scan",
                _explosionUnknownScan != null &&
                _explosionUnknownScan.Value);
            AddReportEntry(
                entries,
                "Cauliflower Unknown Yield Kg",
                _explosionUnknownYield != null
                    ? _explosionUnknownYield.Value
                    : 0f);
            AddReportEntry(
                entries,
                "Raw Fire Gate",
                "warmth + red dominance");
            AddReportEntry(
                entries,
                "Cauliflower Explosion Debug",
                _explosionDebug != null &&
                _explosionDebug.Value);
            AddReportEntry(
                entries,
                "Cauliflower Strict Merge",
                _explosionStrictMerge == null ||
                _explosionStrictMerge.Value);
            AddReportEntry(
                entries,
                "Cauliflower Motion Probe",
                _explosionMotionProbe == null ||
                _explosionMotionProbe.Value);
            AddReportEntry(
                entries,
                "Cauliflower Probe Interval",
                _explosionProbeInterval != null
                    ? _explosionProbeInterval.Value
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Smoke Drift Limit",
                _explosionSmokeDriftLimit != null
                    ? _explosionSmokeDriftLimit.Value
                    : 0f);
            AddReportEntry(
                entries,
                "Cauliflower Reset Count",
                _explosionResetCount);
            AddReportEntry(
                entries,
                "Cauliflower Mask Camera",
                _explosionMaskRenderer != null
                    ? _explosionMaskRenderer.MaskCameraPosition.ToString(
                        "0.0")
                    : "none");
            AddReportEntry(
                entries,
                "Cauliflower Polarity",
                _flirPolarity != null
                    ? _flirPolarity.Value.ToString()
                    : "unknown");
            AddReportEntry(
                entries,
                "Cauliflower Max Active",
                _explosionMaxActive != null
                    ? _explosionMaxActive.Value
                    : 0);
            AddReportEntry(
                entries,
                "Cauliflower Hook Error",
                ExplosionEventHooks.LastError);
            if (_explosionDirector != null)
            {
                entries.AddRange(
                    _explosionDirector.BuildReportEntries());
            }
            else
            {
                AddReportEntry(
                    entries,
                    "Explosion Active",
                    0);
            }

            return entries.ToArray();
        }

        private ReportEntry[] BuildPlumeReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            ThermalPlumeRenderer plume = _plumeRenderer;
            RenderTexture plumeRt = plume != null ? plume.Texture : null;
            AddReportEntry(entries, "Plume Enabled", _plumeEnabled.Value);
            AddReportEntry(entries, "Plume Active", plume != null && plume.IsActive);
            AddReportEntry(entries, "Plume Count", plume != null ? plume.PlumeCount : 0);
            AddReportEntry(entries, "Missile Plume Count", plume != null ? plume.MissilePlumeCount : 0);
            AddReportEntry(entries, "Missile Candidates", plume != null ? plume.MissileCandidates : 0);
            AddReportEntry(entries, "Missile Engines", plume != null ? plume.MissileEngines : 0);
            AddReportEntry(entries, "Plume Mask Ready", plume != null && plume.MaskReady);
            AddReportEntry(entries, "Plume RT", plumeRt != null
                ? plumeRt.width + "x" + plumeRt.height + " " + plumeRt.format
                : "none");
            AddReportEntry(entries, "Plume Build ms", plume != null ? plume.LastBuildMs : 0f);
            AddReportEntry(entries, "Plume Draw ms", plume != null ? plume.LastDrawMs : 0f);
            AddReportEntry(entries, "Plume Shader", _plumeShader != null ? _plumeShader.name : "missing");
            AddReportEntry(entries, "Plume Depth Mask", MaskDepthPrefill.IsAvailable);
            return entries.ToArray();
        }

        private ReportEntry[] BuildHmdReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            AddReportEntry(entries, "HMD Opacity", _hmdOpacity.Value);
            AddReportEntry(
                entries,
                "Frame Follows HMD Opacity",
                _hmdFrameFollowsOpacity.Value);
            AddReportEntry(
                entries,
                "Legacy Frame Opacity",
                _hmdFrameOpacity.Value);
            AddReportEntry(entries, "Shadow Opacity", _hmdShadowOpacity.Value);
            AddReportEntry(entries, "HMD Effective Visibility", _hmdVisibility);
            AddReportEntry(
                entries,
                "HMD Frame Effective Visibility",
                _hmdFrameVisibility);
            AddReportEntry(
                entries,
                "HMD Frame Color Alpha",
                _hmdFrameColor.Value.a);
            AddReportEntry(
                entries,
                "Feed Shader Revision",
                _feedQuad != null ? _feedQuad.ShaderRevision : 0);
            AddReportEntry(entries, "TrackIR Active", IsHeadTrackingActive());
            Camera flirCamera = _flirRig != null ? _flirRig.Camera : null;
            AddReportEntry(
                entries,
                "FLIR Expected Culling Mask",
                _mainCamera != null
                    ? ComputeFlirCullingMask(_mainCamera)
                    : 0);
            AddReportEntry(
                entries,
                "FLIR Camera Near",
                flirCamera != null ? flirCamera.nearClipPlane : 0f);
            AddReportEntry(
                entries,
                "FLIR Camera Far",
                flirCamera != null ? flirCamera.farClipPlane : 0f);
            AddReportEntry(
                entries,
                "FLIR Camera Clear Flags",
                flirCamera != null
                    ? flirCamera.clearFlags.ToString()
                    : "none");
            AddReportEntry(
                entries,
                "FLIR Camera Allow HDR",
                flirCamera != null && flirCamera.allowHDR);
            AddReportEntry(entries, "HMD Horizontal FOV", _hmdHorizontalFov.Value);
            AddReportEntry(entries, "HMD Vertical FOV", _hmdVerticalFov.Value);
            AddReportEntry(entries, "HMD Aspect Lock", _hmdAspectLock.Value);
            AddReportEntry(entries, "Native Width Pixels", _windowWidthPixels.Value);
            AddReportEntry(entries, "Native Height Pixels", _windowHeightPixels.Value);
            AddReportEntry(entries, "Screen Width Fraction", GetWindowWidthFraction());
            AddReportEntry(entries, "Screen Height Fraction", GetWindowHeightFraction());
            AddReportEntry(entries, "Overlay Mode", _cockpitOverlay.Value);
            AddReportEntry(
                entries,
                "Main Camera Mask",
                _mainCamera != null ? _mainCamera.cullingMask : 0);
            AddReportEntry(
                entries,
                "Cockpit Camera Mask",
                _cockpitCamera != null
                    ? _cockpitCamera.cullingMask
                    : 0);
            AddReportEntry(
                entries,
                "FLIR Camera Mask",
                _flirRig != null && _flirRig.Camera != null
                    ? _flirRig.Camera.cullingMask
                    : 0);
            AddReportEntry(entries, "Show HMD Frame", _showHmdFrame.Value);
            AddReportEntry(entries, "VR Compatibility", _vrCompatibility.Value);
            AddReportEntry(entries, "VR XR Active", NovrCompatibility.IsXrActive);
            AddReportEntry(
                entries,
                "VR Main Camera",
                CameraName(NovrCompatibility.TrackedMainCamera));
            AddReportEntry(
                entries,
                "VR HUD Camera",
                CameraName(_vrHudCamera));
            AddReportEntry(entries, "VR HUD Layer", _vrHudLayer);
            AddReportEntry(
                entries,
                "VR HUD In Stack",
                NovrCompatibility.IsHudInStack(
                    _mainCamera,
                    _vrHudCamera));
            AddReportEntry(
                entries,
                "VR Feed Parent",
                _feedQuad != null ? _feedQuad.ParentName : "none");
            AddReportEntry(
                entries,
                "VR Feed Distance",
                _vrFeedDistance.Value);
            AddReportEntry(
                entries,
                "VR Feed Queue",
                _feedQuad != null ? _feedQuad.Queue : -1);
            AddReportEntry(
                entries,
                "Feed Render Queue",
                _feedQuad != null ? _feedQuad.Queue : -1);
            AddReportEntry(
                entries,
                "Feed Queue Auto",
                _feedRenderQueue.Value == 0);
            AddReportEntry(
                entries,
                "Cockpit Display Hide",
                _cockpitDisplayHideMode.Value);

            AddReportEntry(entries, "VR Feed Zoom", _vrFeedZoom.Value);
            AddReportEntry(entries, "VR HUD Offset X", _vrHudOffsetX.Value);
            AddReportEntry(entries, "VR HUD Offset Y", _vrHudOffsetY.Value);
            AddReportEntry(
                entries,
                "VR Feed Vertical FOV",
                Mathf.Clamp(
                    _hmdVerticalFov.Value /
                    Mathf.Max(0.1f, _vrFeedZoom.Value),
                    1f,
                    179f));
            if (_flirRig != null && _flirRig.Camera != null)
            {
                AddReportEntry(
                    entries,
                    "FLIR Sensor FOV",
                    _flirRig.BaseFov);
                AddReportEntry(
                    entries,
                    "FLIR Applied FOV",
                    _flirRig.AppliedFov);
                AddReportEntry(
                    entries,
                    "FLIR Effective FOV",
                    _flirRig.Camera.fieldOfView);
                AddReportEntry(
                    entries,
                    "FLIR Projection FOV",
                    _flirRig.ProjectionFov);
                AddReportEntry(
                    entries,
                    "FLIR Effective Zoom",
                    _flirRig.EffectiveZoom);
                AddReportEntry(
                    entries,
                    "FLIR Base FOV",
                    _flirRig.BaseFov);
                AddReportEntry(entries, "Zoom Current", _zoom);
                AddReportEntry(entries, "Zoom Target", _zoomTarget);
                AddReportEntry(entries, "Zoom Max", _maxZoom);
                AddReportEntry(entries, "Pixel Grid X", _lastPixelGridX);
                AddReportEntry(entries, "Pixel Grid Y", _lastPixelGridY);
                AddReportEntry(entries, "Pixelation Progress", _lastPixelationT);
            }

            AddReportEntry(entries, "HMD Fit Mode", _hmdFitMode.Value);
            AddReportEntry(entries, "HMD Safe Width Fraction", _hmdSafeWidthFraction.Value);
            AddReportEntry(entries, "HMD Safe Height Fraction", _hmdSafeHeightFraction.Value);
            AddReportEntry(entries, "HMD Frame Style", _hmdFrameStyle.Value);
            AddReportEntry(entries, "HMD Corner Radius", _cornerRadius.Value);
            AddReportEntry(entries, "HMD Edge Feather", _feather.Value);
            AddReportEntry(entries, "Symbology Glow", _symbologyGlowEnabled.Value);
            AddReportEntry(entries, "Symbology Glow Intensity", _symbologyGlowIntensity.Value);
            AddReportEntry(entries, "Symbology Glow Radius", _symbologyGlowRadius.Value);
            AddReportEntry(entries, "Symbology Glow Power", _symbologyGlowPower.Value);
            AddReportEntry(entries, "Window Padding", WindowPadding);
            AddReportEntry(entries, "HMD Content Inset Pixels", GetHmdContentInsetPixels());
            AddReportEntry(entries, "Use Game HMD Boot", _useGameHmdBoot.Value);
            AddReportEntry(entries, "HMD Boot Fallback (Config)", _hmdBootFallback.Value);
            AddReportEntry(entries, "HMD Boot Installed", _hmdBootSync != null && _hmdBootSync.Installed);
            AddReportEntry(entries, "HMD Boot Hook Error", _hmdBootSync != null ? _hmdBootSync.HookError : "none");
            AddReportEntry(entries, "HMD Boot Active", _hmdBootSync != null && _hmdBootSync.Active);
            AddReportEntry(entries, "HMD Boot PreBoot Suppressed", _hmdBootSync != null && _hmdBootSync.PreBootSuppressed);
            AddReportEntry(entries, "HMD Boot Completed", _hmdBootSync != null && _hmdBootSync.CompletedThisMission);
            AddReportEntry(entries, "Loading Screen Present", _hmdBootSync != null && _hmdBootSync.BootAvailableThisMission);
            AddReportEntry(entries, "HMD Boot Just Completed", _hmdBootSync != null && _hmdBootSync.JustCompleted);
            AddReportEntry(entries, "HMD Boot Status", _hmdBootSync != null ? _hmdBootSync.Status : "none");
            AddReportEntry(entries, "HMD Boot Source", _hmdBootSync != null ? _hmdBootSync.Source : "none");
            AddReportEntry(entries, "HMD Boot Duration", _hmdBootSync != null ? _hmdBootSync.Duration : 0f);
            AddReportEntry(entries, "HMD Boot App Count", _hmdBootSync != null ? _hmdBootSync.AppCount : 0);
            if (_hmdBootSync != null)
            {
                HmdBootVisualState bootState = _hmdBootSync.State;
                AddReportEntry(entries, "HMD Boot Phase", bootState.Phase);
                AddReportEntry(entries, "HMD Boot Phase Progress", bootState.PhaseProgress);
                AddReportEntry(entries, "HMD Boot Progress", bootState.OverallProgress);
                AddReportEntry(entries, "HMD Boot Frame Draw", bootState.FrameDraw);
                AddReportEntry(entries, "HMD Boot Scan Progress", bootState.ScanProgress);
                AddReportEntry(entries, "HMD Boot Glow Pulse", bootState.GlowPulse);
            }

            if (_feedQuad != null && _vrHudCamera != null)
            {
                Vector3 feedViewport =
                    _vrHudCamera.WorldToViewportPoint(
                        _feedQuad.WorldCenter);
                AddReportEntry(
                    entries,
                    "VR Feed Screen Center",
                    feedViewport.x.ToString("0.000") + ", " +
                    feedViewport.y.ToString("0.000"));
                AddReportEntry(
                    entries,
                    "VR Feed World Scale",
                    _feedQuad.WorldScale.ToString("0.0"));
            }

            if (_vrHudCamera != null &&
                NovrCompatibility.TrackedMainCamera != null)
            {
                Vector3 hudForward =
                    _vrHudCamera.transform.forward;
                Vector3 mainForward =
                    NovrCompatibility.TrackedMainCamera.transform.forward;
                AddReportEntry(
                    entries,
                    "VR HUD Forward Dot Main",
                    Vector3.Dot(hudForward, mainForward));
                AddReportEntry(
                    entries,
                    "VR HUD Position Delta",
                    Vector3.Distance(
                        _vrHudCamera.transform.position,
                        NovrCompatibility.TrackedMainCamera
                            .transform.position));
            }

            Camera feedCamera = GetFeedQuadCamera();
            if (feedCamera != null &&
                _feedQuad != null &&
                _feedQuad.TryGetInnerWindowScreenRect(
                    feedCamera,
                    WindowPadding,
                    GetHmdContentInsetPixels(),
                    out Rect windowRect))
            {
                windowRect = ClampRectToScreen(windowRect);
                AddReportEntry(entries, "Window Rect X", windowRect.x);
                AddReportEntry(entries, "Window Rect Y", windowRect.y);
                AddReportEntry(entries, "Window Rect Width", windowRect.width);
                AddReportEntry(entries, "Window Rect Height", windowRect.height);
            }
            else
            {
                AddReportEntry(entries, "Window Rect", "unavailable");
            }


            AddReportEntry(
                entries,
                "Digital Zoom Pixelation",
                _digitalZoomPixelation);
            AddReportEntry(
                entries,
                "Pixelation Start Zoom",
                _pixelationStartZoom);
            AddReportEntry(
                entries,
                "Max Zoom Pixel Scale",
                _maxZoomPixelScale);
            AddReportEntry(
                entries,
                "Contour Resolution Scale",
                _targetContourResolutionScale.Value);

            return entries.ToArray();
        }

        private ReportEntry[] BuildGunfireReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            AddReportEntry(entries, "Gunfire FLIR Hooks", GunfireFlirVisuals.Installed);
            AddReportEntry(entries, "Gunfire FLIR Hook Error", GunfireFlirVisuals.LastError);
            AddReportEntry(entries, "Gunfire FLIR Registered Guns", GunfireFlirVisuals.RegisteredGunCount);
            AddReportEntry(entries, "Gunfire FLIR Tracers Registered", GunfireFlirVisuals.RegisteredTracerCount);
            AddReportEntry(entries, "Gunfire FLIR Muzzle Renderers", GunfireFlirVisuals.RegisteredMuzzleCount);
            AddReportEntry(entries, "Gunfire FLIR Muzzle Systems", GunfireFlirVisuals.MuzzleSystemCount);
            AddReportEntry(entries, "Gunfire FLIR Last Swapped Tracers", GunfireFlirVisuals.LastSwappedTracers);
            AddReportEntry(entries, "Gunfire FLIR Last Swapped Muzzles", GunfireFlirVisuals.LastSwappedMuzzles);
            AddReportEntry(entries, "Gunfire FLIR Total Swapped Tracers", GunfireFlirVisuals.TotalSwappedTracers);
            AddReportEntry(entries, "Gunfire FLIR Total Swapped Muzzles", GunfireFlirVisuals.TotalSwappedMuzzles);
            AddReportEntry(entries, "Gunfire FLIR Swap Active", GunfireFlirVisuals.SwapRendererCount);
            AddReportEntry(entries, "Gunfire FLIR Tracer Material Ready", GunfireFlirVisuals.TracerMaterialReady);
            AddReportEntry(entries, "Gunfire FLIR Tracer Texture", GunfireFlirVisuals.TracerTextureSummary);
            AddReportEntry(entries, "Gunfire FLIR Created Materials", GunfireFlirVisuals.CreatedMaterialCount);
            AddReportEntry(entries, "Gunfire FLIR Muzzle Material Cache", GunfireFlirVisuals.ParticleMaterialCacheCount);
            AddReportEntry(entries, "Gunfire FLIR Tracer Scale", GunfireFlirVisuals.TracerScaleSummary);
            AddReportEntry(
                entries,
                "Raw Fire Effective",
                GetEffectiveVisionMode() == SeeThroughMode.FLIR &&
                _rawFireHeatEnabled.Value &&
                _rawFireHeatStrength.Value > 0f);
            AddReportEntry(entries, "Raw Fire Gate", "warmth + red dominance");
            AddReportEntry(entries, "Raw Fire Strength", _rawFireHeatStrength.Value);
            AddReportEntry(entries, "Raw Fire Threshold", _rawFireHeatThreshold.Value);
            AddReportEntry(entries, "Raw Fire Feather", _rawFireHeatFeather.Value);
            AddReportEntry(entries, "Raw Fire Detail", _rawFireHeatDetail.Value);
            AddReportEntry(entries, "Raw Fire Warm", _rawFireHeatWarm.Value);
            AddReportEntry(entries, "Raw Fire Dilate", _rawFireHeatDilate.Value);
            AddReportEntry(entries, "Raw Fire Polarity Assist", _rawFireHeatPolarityAssist.Value);
            AddReportEntry(entries, "Raw Fire Fill Level", _rawFireHeatFillLevel.Value);
            AddReportEntry(entries, "Explosion Thermal Core Whiteness", _explosionThermalCore.Value);
            AddReportEntry(entries, "Explosion Thermal Hot Smoke", _explosionThermalHotSmoke.Value);
            AddReportEntry(entries, "Explosion Thermal Embers", _explosionThermalEmbers.Value);
            AddReportEntry(entries, "Explosion Thermal Glow Radius Scale", _explosionGlowRadiusScale.Value);
            AddReportEntry(entries, "Explosion Event Hooks Installed", ExplosionEventHooks.Installed);
            AddReportEntry(entries, "Explosion Event Hooks Enabled", ExplosionEventHooks.Enabled);
            AddReportEntry(entries, "Explosion Event Pending", ExplosionEventHooks.Pending.Count);
            return entries.ToArray();
        }

        private ReportEntry[] BuildZoomReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            bool hasCamera = _flirRig != null && _flirRig.Camera != null;
            float baseFov = hasCamera ? _flirRig.BaseFov : 0f;
            float appliedFov = hasCamera ? _flirRig.AppliedFov : 0f;
            float cameraFov = hasCamera ? _flirRig.Camera.fieldOfView : 0f;
            float projectionFov = hasCamera ? _flirRig.ProjectionFov : 0f;
            AddReportEntry(entries, "FLIR Sensor FOV", baseFov);
            AddReportEntry(
                entries,
                "FLIR Requested FOV",
                Mathf.Clamp(baseFov / Mathf.Max(_zoom, 1f), 0.01f, 170f));
            AddReportEntry(entries, "FLIR Applied FOV", appliedFov);
            AddReportEntry(entries, "FLIR Effective FOV", cameraFov);
            AddReportEntry(entries, "FLIR Projection FOV", projectionFov);
            AddReportEntry(entries, "FLIR Projection Delta", projectionFov - appliedFov);
            AddReportEntry(entries, "FLIR Projection Mode", "StandardCamera");
            AddReportEntry(entries, "FLIR Custom Projection Active", false);
            AddReportEntry(entries, "FLIR Projection M11", hasCamera
                ? Mathf.Abs(_flirRig.Camera.projectionMatrix.m11)
                : 0f);
            AddReportEntry(entries, "FLIR Effective Zoom", hasCamera
                ? _flirRig.EffectiveZoom
                : _zoom);
            AddReportEntry(entries, "Zoom Current", _zoom);
            AddReportEntry(entries, "Zoom Target", _zoomTarget);
            AddReportEntry(entries, "Zoom Max", _maxZoom);
            AddReportEntry(entries, "Zoom Link Cockpit FOV", _linkFlirToCockpitFov.Value);
            AddReportEntry(entries, "FLIR Base FOV Config", _flirBaseFov.Value);
            AddReportEntry(entries, "FLIR HDR Linear", hasCamera && _flirRig.HdrLinearTexture);
            AddReportEntry(entries, "FLIR RT Name", hasCamera && _flirRig.Texture != null
                ? _flirRig.Texture.name
                : "none");
            AddReportEntry(entries, "FLIR RT Format", hasCamera && _flirRig.Texture != null
                ? _flirRig.Texture.format.ToString()
                : "none");
            AddReportEntry(entries, "FLIR RT Size", hasCamera && _flirRig.Texture != null
                ? _flirRig.Texture.width + "x" + _flirRig.Texture.height
                : "none");
            AddReportEntry(entries, "Feed Tan Half FOV", _feedTanHalfFov);
            AddReportEntry(entries, "Feed Aspect", _feedAspect);
            AddReportEntry(entries, "Feed Far Clip", _feedFarClip);
            AddReportEntry(entries, "Pixel Grid X", _lastPixelGridX);
            AddReportEntry(entries, "Pixel Grid Y", _lastPixelGridY);
            AddReportEntry(entries, "Pixel Grid Uploaded X", _lastUploadedPixelGridX);
            AddReportEntry(entries, "Pixel Grid Uploaded Y", _lastUploadedPixelGridY);
            AddReportEntry(entries, "Pixelation Progress", _lastPixelationT);

            AddReportEntry(entries, "Digital Zoom Pixelation", _digitalZoomPixelation);
            AddReportEntry(entries, "Pixelation Start Zoom", _pixelationStartZoom);
            AddReportEntry(entries, "Max Zoom Pixel Scale", _maxZoomPixelScale);
            AddReportEntry(entries, "Adaptive Resolution", _adaptiveResolution.Value);
            AddReportEntry(entries, "Adaptive Scale", _adaptiveScale);
            AddReportEntry(entries, "Adaptive Target FPS", _adaptiveTargetFps.Value);
            AddReportEntry(entries, "Adaptive Min Scale", _adaptiveMinScale.Value);
            AddReportEntry(entries, "Adaptive Step", _adaptiveStep.Value);
            AddReportEntry(entries, "Adaptive Adjust Interval", _adaptiveAdjustInterval.Value);
            AddReportEntry(entries, "Adaptive Timer", _adaptiveTimer);
            AddReportEntry(entries, "Adaptive Frames", _adaptiveFrames);
            AddReportEntry(entries, "Adaptive Frame Ms", _adaptiveFeedFrameMs);
            AddReportEntry(entries, "Resolution Scale Base", _resolutionScale);
            AddReportEntry(entries, "Resolution Scale Applied", _resolutionScale * _adaptiveScale);
            AddReportEntry(entries, "Filter Mode", _activeFilterMode);
            AddReportEntry(entries, "Adaptive Skip Reason", _adaptiveSkipReason);
            AddReportEntry(entries, "Zoom Hold Time", _zoomHoldTime);
            AddReportEntry(entries, "Zoom Curve", _activeZoomCurve);
            AddReportEntry(entries, "Feed Camera FOV", GetFeedCamera() != null ? GetFeedCamera().fieldOfView : 0f);
            AddReportEntry(entries, "Base FOV Source",
                _linkFlirToCockpitFov.Value ? "CockpitLink" :
                (_flirBaseFov.Value > 0.1f ? "BaseFovConfig" : "HmdFit"));
            return entries.ToArray();
        }

        private ReportEntry[] BuildIsolationReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            OwnAircraftIsolation isolation = _isolation;
            AddReportEntry(entries, "Isolation Active", isolation != null && isolation.IsActive);
            AddReportEntry(entries, "Isolation Aircraft", isolation != null && isolation.Aircraft != null
                ? isolation.Aircraft.name
                : "none");
            AddReportEntry(entries, "Isolation Cockpit Root", isolation != null
                ? isolation.CockpitRootName
                : "none");
            AddReportEntry(entries, "Isolation Moved", isolation != null ? isolation.MovedCount : 0);
            AddReportEntry(entries, "Isolation Hidden", isolation != null ? isolation.HiddenCount : 0);
            AddReportEntry(entries, "Isolation Feed Hidden Total", isolation != null ? isolation.FeedHiddenCount : 0);
            AddReportEntry(entries, "Isolation Feed Hidden Interior", isolation != null ? isolation.FeedHiddenInteriorCount : 0);
            AddReportEntry(entries, "Isolation Feed Hidden Exterior", isolation != null ? isolation.FeedHiddenExteriorCount : 0);
            AddReportEntry(entries, "Isolation Weapon Candidates", isolation != null ? isolation.WeaponCandidateCount : 0);
            AddReportEntry(entries, "Isolation Weapon Renderers Protected", isolation != null ? isolation.WeaponRendererCount : 0);
            AddReportEntry(entries, "Isolation Weapon Model Renderers", isolation != null ? isolation.ProtectedWeaponModelCount : 0);
            AddReportEntry(entries, "Isolation Weapon Gun FX Renderers", isolation != null ? isolation.ProtectedGunFxCount : 0);
            AddReportEntry(entries, "Isolation Weapon Hardware Excluded", isolation != null ? isolation.HardwareExcludedCount : 0);
            AddReportEntry(entries, "Isolation Mixed Weapon Groups", isolation != null ? isolation.MixedWeaponGroupCount : 0);
            AddReportEntry(entries, "Isolation Weapon Protected Groups", isolation != null ? isolation.WeaponProtectedGroupCount : 0);
            AddReportEntry(entries, "Isolation Weapon Visible", isolation != null ? isolation.WeaponVisibleCount : 0);
            AddReportEntry(entries, "Isolation Weapon Samples", isolation != null ? isolation.WeaponSamples : "none");
            AddReportEntry(entries, "Isolation Protected Paths", isolation != null ? isolation.GetProtectedWeaponPaths() : "none");
            AddReportEntry(entries, "Isolation Hardware Terms", isolation != null ? isolation.WeaponHardwareTermsSummary : "none");
            AddReportEntry(entries, "Isolation Excluded Types", "MountedCargo,MountedTroops,MountedRadar,MountedJATO");
            AddReportEntry(entries, "Isolation Layers",
                "Panel=" + OwnAircraftIsolation.PanelLayer +
                " CockpitExternal=" + OwnAircraftIsolation.CockpitExternalLayer +
                " Feed=" + OwnAircraftIsolation.FeedLayer +
                " WorldOnly=" + OwnAircraftIsolation.WorldOnlyLayer);
            return entries.ToArray();
        }

        private ReportEntry[] BuildDepthReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            RenderTexture depthTex = _flirRig != null ? _flirRig.DepthTexture : null;
            AddReportEntry(entries, "Depth Copy Succeeded", _depthCopySucceeded);
            AddReportEntry(entries, "Depth Source", _depthCopySource);
            AddReportEntry(entries, "Depth Source Format", _depthCopySourceFormat);
            AddReportEntry(entries, "Depth Verified", _depthVerified);
            AddReportEntry(entries, "Depth Valid", _flirDepthValid);
            AddReportEntry(entries, "Depth Failure Reason", _depthCopyFailureReason);
            AddReportEntry(entries, "Depth Texture", depthTex != null
                ? depthTex.width + "x" + depthTex.height + " " + depthTex.format
                : "none");
            AddReportEntry(entries, "Depth Readback Pending", _depthReadbackPending);
            AddReportEntry(entries, "Depth Readback Pending Age Ms",
                _depthReadbackPending
                    ? Mathf.Max(0f, (Time.unscaledTime - _depthReadbackPendingSince) * 1000f)
                    : 0f);
            AddReportEntry(entries, "Depth Readback Center", _depthReadbackCenter);
            AddReportEntry(entries, "Depth Readback Min", _depthReadbackMin);
            AddReportEntry(entries, "Depth Readback Max", _depthReadbackMax);
            AddReportEntry(entries, "Depth Readback Mean", _depthReadbackMean);
            AddReportEntry(entries, "Depth Readback Std Dev", _depthReadbackStdDev);
            AddReportEntry(entries, "Depth Readback Invalid", _depthReadbackInvalid);
            AddReportEntry(entries, "Depth Readback Invalid Streak", _depthInvalidReadbackStreak);
            AddReportEntry(entries, "Depth Readback Age Ms",
                _depthReadbackTime > 0f
                    ? Mathf.Max(0f, (Time.unscaledTime - _depthReadbackTime) * 1000f)
                    : 0f);
            AddReportEntry(entries, "Depth Readback Errors", _depthReadbackErrorCount);
            AddReportEntry(entries, "Depth Readback Size", _depthReadbackWidth + "x" + _depthReadbackHeight);
            AddReportEntry(entries, "Depth Readback Generation", _depthReadbackGeneration);
            AddReportEntry(entries, "Depth Readback Generation At Request", _depthReadbackGenerationAtRequest);
            AddReportEntry(entries, "Depth Readback Texture Id", _depthReadbackTextureInstanceAtRequest);
            AddReportEntry(entries, "Depth Readback Unsupported", _depthReadbackUnsupportedLogged);
            AddReportEntry(entries, "Depth Async Readback Supported", SystemInfo.supportsAsyncGPUReadback);
            AddReportEntry(entries, "Depth Copy Warned", _depthCopyWarned);
            AddReportEntry(entries, "Depth Source Cache Tag", _depthSourceCacheTag);
            AddReportEntry(entries, "Depth Source Cache Id", _depthSourceCacheId);
            AddReportEntry(entries, "Depth ZBuffer", _sceneZBufferParams.ToString("F6"));
            AddReportEntry(entries, "Depth Scene Mask Available", MaskDepthPrefill.IsAvailable);
            return entries.ToArray();
        }

        private ReportEntry[] BuildMeterReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            FlirMetering meter = _flirMetering;
            AddReportEntry(entries, "Meter Present", meter != null);
            AddReportEntry(entries, "Meter Unsupported", meter != null && meter.IsUnsupported);

            AddReportEntry(entries, "Meter RT", meter != null && meter.MeterTexture != null
                ? meter.MeterTexture.width + "x" + meter.MeterTexture.height + " " +
                  meter.MeterTexture.format
                : "none");
            AddReportEntry(entries, "Meter Has Result", meter != null && meter.HasResult);
            AddReportEntry(entries, "Meter Last Luma", meter != null ? meter.LastLuma : 0f);
            AddReportEntry(entries, "Meter Age Ms", meter != null && meter.HasResult
                ? Mathf.Max(0f, (Time.unscaledTime - meter.LastUpdateTime) * 1000f)
                : 0f);
            AddReportEntry(entries, "Meter Sample Size", meter != null ? meter.SampleSize : 0);
            AddReportEntry(entries, "Meter Error", meter != null ? meter.LastError : "none");
            AddReportEntry(
                entries,
                "Meter Cloud Overlay Material",
                meter != null && meter.MeterMaterial != null
                    ? meter.MeterMaterial.name
                    : "none");
            AddReportEntry(
                entries,
                "Meter Cloud Overlay Active",
                _cloudActive &&
                meter != null &&
                meter.MeterMaterial != null);
            AddReportEntry(
                entries,
                "Meter Ground Overlay Active",
                _cloudActive &&
                meter != null &&
                meter.MeterMaterial != null);
            return entries.ToArray();
        }

        private ReportEntry[] BuildAutoExposureReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            AddReportEntry(entries, "Vision Mode", _currentMode);
            AddReportEntry(entries, "Vision Status", _visionStatus);
            AddReportEntry(entries, "Light Amp Measured Luma", _lightAmpMeasuredLuma);
            AddReportEntry(entries, "Light Amp Target Gain", _lightAmpTargetGain);
            AddReportEntry(entries, "Light Amp Runtime Gain", _lightAmpRuntimeGain);
            AddReportEntry(entries, "Light Amp Target Gamma", _lightAmpTargetGamma);
            AddReportEntry(entries, "Light Amp Runtime Gamma", _lightAmpRuntimeGamma);
            AddReportEntry(entries, "Light Amp Target Brightness", _lightAmpTargetBrightness);
            AddReportEntry(entries, "Light Amp Runtime Brightness", _lightAmpRuntimeBrightness);
            AddReportEntry(entries, "Auto Exposure", _autoExposure.Value);
            AddReportEntry(entries, "Metering", _autoExposureMetering.Value);
            AddReportEntry(entries, "Metering Region", _autoExposureMeteringRegion.Value);
            AddReportEntry(entries, "Black Sky Mode", _autoExposureBlackSkyMode.Value);
            AddReportEntry(entries, "Black Sky Trim", _autoExposureBlackSkyTrim.Value);
            AddReportEntry(entries, "Brightness Target", _autoExposureBrightnessTarget.Value);
            AddReportEntry(entries, "Brightness Target Effective", _autoExposureEffectiveTarget);
            AddReportEntry(entries, "Whot Target", _autoExposureWhotTarget);
            AddReportEntry(entries, "Tone Knee", _toneKnee);
            AddReportEntry(entries, "Highlight Headroom", _flirHighlightHeadroom.Value);
            AddReportEntry(entries, "White Clip Knee", _flirWhiteClipKnee.Value);
            AddReportEntry(entries, "Tone Floor", GetFlirToneFloor());
            AddReportEntry(entries, "Raw Luma", _sceneLumaEstimate);
            AddReportEntry(entries, "Trimmed Luma", _autoExposureTrimmedLuma);
            AddReportEntry(entries, "AE Meter Polarity", "WHOT");
            AddReportEntry(entries, "AE Target WHOT", _autoExposureWhotTarget);
            AddReportEntry(entries, "Signal Pre Polarity", _autoExposureMeasuredPrePolarity);
            AddReportEntry(entries, "Signal Post Polarity", _autoExposureMeasuredSignal);
            AddReportEntry(entries, "Desired EV", _autoExposureDesiredEv);
            AddReportEntry(entries, "Runtime EV", _autoExposureRuntimeEv);
            AddReportEntry(entries, "Auto Gain", _autoExposureRuntimeGain);
            AddReportEntry(entries, "Manual Gain", _autoExposureGain.Value);
            AddReportEntry(entries, "Manual Exposure EV", _manualExposureEv.Value);
            AddReportEntry(entries, "Compensation", _exposureCompensation.Value);
            AddReportEntry(entries, "Exposure", _exposure);
            AddReportEntry(entries, "Shader Exposure", _shaderExposure);
            AddReportEntry(entries, "Flir Blend", _flirBlend);
            AddReportEntry(entries, "Startup Progress", _startupProgress);
            AddReportEntry(entries, "Startup Effect", _activeStartupEffect.ToString());
            AddReportEntry(entries, "Flir Tint Enabled", _enableFlirTint.Value);
            AddReportEntry(entries, "HMD Opacity", _hmdOpacity.Value);
            AddReportEntry(entries, "FLIR Gain", _flirGain.Value);
            AddReportEntry(entries, "FLIR Contrast", _flirContrast.Value);
            AddReportEntry(entries, "FLIR Brightness", _flirBrightness.Value);
            AddReportEntry(entries, "FLIR Gamma", _flirGamma.Value);
            AddReportEntry(entries, "FLIR Black Level", _flirBlackLevel.Value);
            AddReportEntry(entries, "FLIR Intensity", _flirIntensity.Value);
            AddReportEntry(entries, "Included Samples", _autoExposureIncludedSamples);
            AddReportEntry(entries, "Black Cutoff", _autoExposureBlackCutoff);
            AddReportEntry(entries, "Auto Exposure Feed Waiting", _autoExposureFeedWaiting);
            AddReportEntry(entries, "Auto Exposure Resume", _autoExposureResume);
            AddReportEntry(entries, "Auto Exposure Meter Samples Valid", _autoExposureMeterSamplesValid);
            AddReportEntry(entries, "Auto Exposure Meter Age Ms", _autoExposureMeterAge * 1000f);
            AddReportEntry(entries, "Auto Exposure Error EV", _autoExposureErrorEv);
            AddReportEntry(entries, "Session Mode Effective", GetEffectiveVisionMode());
            AddReportEntry(entries, "Polarity", _flirPolarity.Value);
            AddReportEntry(entries, "Readback Error", _flirMetering != null
                ? _flirMetering.LastError
                : "none");
            return entries.ToArray();
        }

        private ReportEntry[] BuildSceneReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            Scene scene = SceneManager.GetActiveScene();
            AddReportEntry(entries, "Scene", scene.name);
            AddReportEntry(entries, "Scene Path", scene.path);
            AddReportEntry(entries, "Build Index", scene.buildIndex);
            AddReportEntry(entries, "Loaded", scene.isLoaded);
            AddReportEntry(entries, "Time Scale", Time.timeScale);
            AddReportEntry(entries, "App Focused", Application.isFocused);
            AddReportEntry(entries, "Screen", Screen.width + "x" + Screen.height);
            AddReportEntry(entries, "Game Version", Application.version);
            AddReportEntry(entries, "Unity Version", Application.unityVersion);
            AddReportEntry(entries, "Mode", _currentMode);
            AddReportEntry(entries, "Session Active", _sessionActive);
            AddReportEntry(
                entries,
                "Game Unit System",
                PlayerSettings.unitSystem.ToString());
            AddReportEntry(entries, "Profile Aircraft", _profileUnitName);
            AddReportEntry(
                entries,
                "Own Altitude Absolute",
                _profileAircraft != null
                    ? _profileAircraft.transform.position.GlobalY()
                    : 0f);
            AddReportEntry(
                entries,
                "Own Radar Altitude",
                _profileAircraft != null
                    ? _profileAircraft.radarAlt
                    : 0f);
            AddReportEntry(
                entries,
                "Cloud Ground Cooling Enabled",
                _cloudGroundCooling != null && _cloudGroundCooling.Value);
            AddReportEntry(
                entries,
                "Cloud Ground Cold Strength",
                _cloudGroundColdStrength != null
                    ? _cloudGroundColdStrength.Value
                    : 0f);
            AddReportEntry(
                entries,
                "Cloud Ground Cooling Active",
                _cloudActive);
            AddReportEntry(
                entries,
                "Cloud Ground Cooling Status",
                _cloudStatus);
            AddReportEntry(
                entries,
                "Cloud Ground Active Light",
                _cloudActiveLightName);
            AddReportEntry(
                entries,
                "Cloud Ground Cookie Available",
                _cloudCookieAvailable);
            AddReportEntry(
                entries,
                "Cloud Ground Cookie",
                _cloudCookieInfo);
            AddReportEntry(
                entries,
                "Cloud Ground Cookie Offset",
                _cloudCookieOffset.x.ToString("0.0") + ", " +
                _cloudCookieOffset.y.ToString("0.0"));
            AddReportEntry(
                entries,
                "Cloud Ground Cookie Size",
                _cloudCookieSize.x.ToString("0.0") + " x " +
                _cloudCookieSize.y.ToString("0.0"));
            AddReportEntry(
                entries,
                "Cloud Ground Cookie Alpha Channel",
                _cloudCookieAlpha);
            AddReportEntry(
                entries,
                "Cloud Ground Volumetric Clouds",
                _cloudUseVolumetricClouds);
            AddReportEntry(
                entries,
                "Cloud Ground Conditions",
                _cloudConditions);
            AddReportEntry(
                entries,
                "Cloud Ground Weather Coverage",
                _cloudWeatherCoverage);
            AddReportEntry(
                entries,
                "Cloud Ground Weather Density",
                _cloudWeatherDensity);
            AddReportEntry(
                entries,
                "Cloud Ground Meter Material",
                _meterMaterial != null ? _meterMaterial.name : "none");
            AddReportEntry(entries, "Settings Open", _settingsWindow != null &&
                                                    _settingsWindow.IsOpen);
            AddReportEntry(entries, "Console Open", _testerConsoleOpen);
            AddReportEntry(entries, "Inside Input Field",
                InputFieldChecker.InsideInputField);
            AddReportEntry(entries, "Cursor", Cursor.visible + "/" +
                                             Cursor.lockState);
            AddReportEntry(entries, "Adaptive Scale", _adaptiveScale);
            AddReportEntry(entries, "Adaptive Skip Reason", _adaptiveSkipReason);
            AddReportEntry(entries, "FLIR Resolution Scale",
                _resolutionScale * _adaptiveScale);
            AddReportEntry(entries, "Feed Frame Ms", _feedFrameMs);
            AddReportEntry(entries, "Feed Renders Session", _feedRenderCount - _sessionFeedRenderStart);
            AddReportEntry(entries, "Unscaled Time", Time.unscaledTime);
            AddReportEntry(entries, "Last FLIR Render Age Ms",
                _lastFlirRenderWallTime > 0f
                    ? Mathf.Max(0f, (Time.unscaledTime - _lastFlirRenderWallTime) * 1000f)
                    : 0f);
            AddReportEntry(
                entries,
                "Gunfire FLIR Hooks",
                GunfireFlirVisuals.Installed);
            AddReportEntry(
                entries,
                "Gunfire FLIR Tracers Registered",
                GunfireFlirVisuals.RegisteredTracerCount);
            AddReportEntry(
                entries,
                "Gunfire FLIR Muzzle Renderers",
                GunfireFlirVisuals.RegisteredMuzzleCount);
            AddReportEntry(
                entries,
                "Gunfire FLIR Last Swapped",
                GunfireFlirVisuals.LastSwappedTracers + "/" +
                GunfireFlirVisuals.LastSwappedMuzzles);
            AddReportEntry(
                entries,
                "Thermal Mask Units Collected",
                _thermalMaskUnits.Count);
            if (_profileAircraft != null &&
                _profileAircraft.NetworkHQ != null &&
                _profileAircraft.NetworkHQ.trackingDatabase != null)
            {
                AddReportEntry(
                    entries,
                    "Tracking Database Entries",
                    _profileAircraft.NetworkHQ.trackingDatabase.Count);
            }

            Camera camera = _mainCamera != null
                ? _mainCamera
                : (_flirRig != null ? _flirRig.Camera : null);
            if (camera != null)
            {
                AddReportEntry(entries, "Camera", camera.name);
                AddReportEntry(entries, "Camera Enabled", camera.isActiveAndEnabled);
                AddReportEntry(entries, "Camera Stereo Eye", camera.stereoTargetEye);
                AddReportEntry(entries, "Camera Position",
                    camera.transform.position.ToString("0.0"));
                AddReportEntry(entries, "Camera Rotation",
                    camera.transform.eulerAngles.ToString("0.0"));
                AddReportEntry(entries, "Camera FOV", camera.fieldOfView);
                AddReportEntry(entries, "Camera Near/Far",
                    camera.nearClipPlane.ToString("0.00") + "/" +
                    camera.farClipPlane.ToString("0"));
                AddReportEntry(entries, "Camera Local Position",
                    camera.transform.localPosition.ToString("0.000"));
                AddReportEntry(entries, "Camera Local Rotation",
                    camera.transform.localRotation.eulerAngles.ToString("0.0"));
                if (_cockpitCamera != null && _cockpitCamera != camera)
                {
                    AddReportEntry(entries, "Cockpit Camera Position",
                        _cockpitCamera.transform.position.ToString("0.0"));
                    AddReportEntry(entries, "Cockpit Camera Rotation",
                        _cockpitCamera.transform.eulerAngles.ToString("0.0"));
                }
                Camera hudOverlay = GetPhysicalHudOverlayCamera();
                if (hudOverlay != null)
                {
                    AddReportEntry(entries, "HUD Overlay Camera Position",
                        hudOverlay.transform.position.ToString("0.0"));
                    AddReportEntry(entries, "HUD Overlay Camera Rotation",
                        hudOverlay.transform.eulerAngles.ToString("0.0"));
                }
            }

            if (_flirRig != null && _flirRig.Texture != null)
            {
                AddReportEntry(entries, "FLIR RT",
                    _flirRig.Texture.width + "x" + _flirRig.Texture.height +
                    " " + _flirRig.Texture.format);
            }

            AddReportEntry(entries, "Feed Update Rate", _feedUpdateRate.Value);
            AddReportEntry(entries, "Adaptive Feed Rate", _adaptiveFeedRate.Value);
            AddReportEntry(
                entries,
                "Effective Feed Rate",
                _effectiveFeedRate);
            AddReportEntry(entries, "Feed Renders", _feedRenderCount);

            if (_targetContour != null && _targetContour.Texture != null)
            {
                AddReportEntry(entries, "Contour RT",
                    _targetContour.Texture.width + "x" +
                    _targetContour.Texture.height + " " +
                    _targetContour.Texture.format);
                AddReportEntry(
                    entries,
                    "Contour Mask Passes",
                    _targetContour.MaskPassCount);
                AddReportEntry(
                    entries,
                    "Contour GPU Instancing",
                    _targetContour.InstancingEnabled);
                AddReportEntry(
                    entries,
                    "Contour Batches",
                    _targetContour.LastBatchCount);
                AddReportEntry(
                    entries,
                    "Contour Draw Commands",
                    _targetContour.LastDrawCommands);
            }

            if (_isolation != null)
            {
                AddReportEntry(entries, "Isolation Active", _isolation.IsActive);
                AddReportEntry(entries, "Isolation Moved", _isolation.MovedCount);
                AddReportEntry(entries, "Isolation Hidden", _isolation.HiddenCount);
                AddReportEntry(
                    entries,
                    "Isolation Feed Hidden",
                    _isolation.FeedHiddenCount);
                AddReportEntry(
                    entries,
                    "Isolation Weapon Renderers",
                    _isolation.WeaponRendererCount);
                AddReportEntry(
                    entries,
                    "Isolation Weapon Protected Groups",
                    _isolation.WeaponProtectedGroupCount);
                AddReportEntry(
                    entries,
                    "Isolation Weapon Visible",
                    _isolation.WeaponVisibleCount);
                AddReportEntry(
                    entries,
                    "Isolation Weapon Samples",
                    _isolation.WeaponSamples);
                AddReportEntry(
                    entries,
                    "Cockpit Display Renderers",
                    _isolation.CockpitDisplayRendererCount);
                AddReportEntry(
                    entries,
                    "Cockpit Display Canvases",
                    _isolation.CockpitDisplayCanvasCount);
                AddReportEntry(
                    entries,
                    "Cockpit Display Max Queue",
                    _isolation.CockpitDisplayMaxQueue);
                AddReportEntry(
                    entries,
                    "Cockpit Displays Hidden",
                    _isolation.CockpitDisplaysHidden);
                AddReportEntry(
                    entries,
                    "Cockpit Displays Suppressed",
                    _isolation.CockpitDisplaysSuppressed);
                AddReportEntry(
                    entries,
                    "Cockpit Display Overlap",
                    _isolation.LastDisplayOverlapOnly);
                AddReportEntry(
                    entries,
                    "Cockpit Display Feed Rect",
                    _isolation.LastDisplayFeedRect.width > 1f
                        ? _isolation.LastDisplayFeedRect.x.ToString("0") +
                          ", " +
                          _isolation.LastDisplayFeedRect.y.ToString("0") +
                          " " +
                          _isolation.LastDisplayFeedRect.width.ToString("0") +
                          "x" +
                          _isolation.LastDisplayFeedRect.height.ToString("0")
                        : "none");
                AddReportEntry(
                    entries,
                    "Cockpit Display Names",
                    _isolation.CockpitDisplayNames);
                AddReportEntry(
                    entries,
                    "Cockpit Display Filters",
                    _cockpitDisplayFilters.Value);
            }

            if (_thermalGlow != null)
            {
                ThermalGlowSnapshot snapshot = _thermalGlow.Snapshot;
                AddReportEntry(entries, "IR Sources", snapshot.SourceCount);
                AddReportEntry(entries, "IR Visible", snapshot.VisibleCount);
                AddReportEntry(entries, "IR Effects", snapshot.EffectSources);
                AddReportEntry(entries, "IR Unit Registry", snapshot.UnitRegistryCount);
                AddReportEntry(entries, "IR Loaded Units", snapshot.LoadedUnitCount);
                AddReportEntry(entries, "IR Target List", snapshot.TargetListCount);
                AddReportEntry(entries, "IR Candidates", snapshot.CandidateCount);
            }

            if (_thermalMaskRenderer != null)
            {
                AddReportEntry(
                    entries,
                    "Thermal Mask Active",
                    _thermalMaskRenderer.IsActive);
                AddReportEntry(
                    entries,
                    "Thermal Mask Renderers",
                    _thermalMaskRenderer.RendererCount);
                AddReportEntry(
                    entries,
                    "Thermal Mask Skipped Hull",
                    _thermalMaskRenderer.LastSkippedHull);
                AddReportEntry(
                    entries,
                    "Thermal Mask Drawn Renderers",
                    _thermalMaskRenderer.LastDrawnRenderers);
                AddReportEntry(
                    entries,
                    "Thermal GPU Instancing",
                    _thermalMaskRenderer.InstancingEnabled);
                AddReportEntry(
                    entries,
                    "Thermal Mask Batches",
                    _thermalMaskRenderer.LastBatchCount);
                AddReportEntry(
                    entries,
                    "Thermal Mask Draw Commands",
                    _thermalMaskRenderer.LastDrawCommands);
                AddReportEntry(
                    entries,
                    "Thermal Mask Drawn Parts",
                    _thermalMaskRenderer.LastDrawnParts);
                AddReportEntry(
                    entries,
                    "Thermal Mask Format",
                    _thermalMaskRenderer.MaskFormat);
                AddReportEntry(
                    entries,
                    "Thermal Mask Has Heat",
                    _thermalMaskRenderer.HasHeatChannel);
                AddReportEntry(
                    entries,
                    "Thermal Mask Units",
                    _thermalMaskRenderer.LastUnitCount);
                AddReportEntry(
                    entries,
                    "Thermal Mask Ground Units",
                    _thermalGlow != null
                        ? _thermalGlow.Snapshot.GroundUnits
                        : 0);
                AddReportEntry(
                    entries,
                    "Thermal Ground Min Intensity",
                    _thermalMaskRenderer.GroundMinimumIntensity);
                AddReportEntry(
                    entries,
                    "Thermal Mask Parts",
                    _thermalMaskRenderer.LastPartCount);
                AddReportEntry(
                    entries,
                    "Thermal Mask Hierarchy",
                    _thermalMaskRenderer.LastHierarchyRenderers);
                AddReportEntry(
                    entries,
                    "Thermal Mask Skipped Layer",
                    _thermalMaskRenderer.LastSkippedLayer);
                AddReportEntry(
                    entries,
                    "Thermal Mask Skipped Camera Layer",
                    _thermalMaskRenderer.LastSkippedCameraLayer);
                AddReportEntry(
                    entries,
                    "Thermal Mask Skipped Collision",
                    _thermalMaskRenderer.LastSkippedCollisionProxy);
                AddReportEntry(
                    entries,
                    "Thermal Mask Skipped Duplicate",
                    _thermalMaskRenderer.LastSkippedDuplicate);
                AddReportEntry(
                    entries,
                    "Thermal Mask Skipped Unit",
                    _thermalMaskRenderer.LastSkippedOtherUnit);
                AddReportEntry(
                    entries,
                    "Thermal Mask Capped",
                    _thermalMaskRenderer.LastCappedRenderers);
                AddReportEntry(
                    entries,
                    "Thermal Mask Capped Units",
                    _thermalMaskRenderer.LastCappedUnits);
                AddReportEntry(
                    entries,
                    "Thermal Mask Camera Layer Units",
                    _thermalMaskRenderer.LastCameraLayerUnits);
                AddReportEntry(
                    entries,
                    "Thermal Mask Duplicate Units",
                    _thermalMaskRenderer.LastDuplicateUnits);
                AddReportEntry(
                    entries,
                    "Thermal Mask Unit Diagnostics",
                    _thermalMaskRenderer.LastUnitDiagnostics);
                AddReportEntry(
                    entries,
                    "Thermal Mask Hot Exhaust",
                    _thermalMaskRenderer.LastHotExhaustRenderers);
                AddReportEntry(
                    entries,
                    "Thermal Mask Rear Hot Pass", _thermalMaskRenderer != null && _thermalMaskRenderer.LastHotExhaustRenderers > 0);
                AddReportEntry(
                    entries,
                    "Thermal Mask Names",
                    _thermalMaskRenderer.LastRendererNames);
                AddReportEntry(
                    entries,
                    "Thermal Mask RT",
                    _thermalMaskRenderer.Texture != null
                        ? _thermalMaskRenderer.Texture.width + "x" +
                          _thermalMaskRenderer.Texture.height
                        : "none");
            }

            if (_sensorEffects != null)
            {
                ReportEntry[] sensorEntries =
                    _sensorEffects.BuildReportEntries();
                for (int i = 0; i < sensorEntries.Length; i++)
                {
                    entries.Add(sensorEntries[i]);
                }
            }

            if (_outlineTracker != null)
            {
                AddReportEntry(entries, "Target Candidates",
                    _outlineTracker.ActiveCount);
            }

            AddReportEntry(
                entries,
                "Contour Active",
                _targetContour != null && _targetContour.IsActive);
            AddReportEntry(
                entries,
                "Contour Scope",
                _targetContour != null
                    ? _targetContour.Scope.ToString()
                    : "none");
            AddReportEntry(
                entries,
                "Contour Target",
                _targetContour != null
                    ? _targetContour.SelectedTargetLabel
                    : "none");
            AddReportEntry(
                entries,
                "Contour Target List",
                _targetContour != null
                    ? _targetContour.LastTargetListCount
                    : 0);
            AddReportEntry(
                entries,
                "Contour Renderers",
                _targetContour != null
                    ? _targetContour.RendererCount
                    : 0);
            AddReportEntry(
                entries,
                "Contour History",
                _targetContour != null
                    ? _targetContour.HistoryCount
                    : 0);
            AddReportEntry(
                entries,
                "Contour Mask Size",
                _targetContour != null &&
                _targetContour.Texture != null
                    ? _targetContour.Texture.width + "x" +
                      _targetContour.Texture.height
                    : "none");
            AddReportEntry(
                entries,
                "Contour Thickness",
                _targetContourThickness.Value);
            AddReportEntry(
                entries,
                "Contour Mask Flip Y",
                _targetContourMaskFlipY.Value);
            AddReportEntry(
                entries,
                "Thermal Mask Flip Y",
                _thermalMaskFlipY.Value);
            AddReportEntry(
                entries,
                "Last Known Target Max Age",
                _targetLastKnownMaxAge.Value);

            return entries.ToArray();
        }


        private ReportEntry[] BuildTargetReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            AddReportEntry(entries, "Show Outlines", _showTargetOutlines.Value);
            AddReportEntry(entries, "Marking Mode", _targetMarkingMode.Value);
            AddReportEntry(entries, "Enemy Aircraft", _targetEnemyAircraft.Value);
            AddReportEntry(entries, "Enemy Ground", _targetEnemyGround.Value);
            AddReportEntry(entries, "Enemy Ships", _targetEnemyShips.Value);
            AddReportEntry(entries, "Enemy Buildings", _targetEnemyBuildings.Value);
            AddReportEntry(entries, "Neutrals", _targetNeutrals.Value);
            AddReportEntry(entries, "Unknown", _targetUnknown.Value);
            AddReportEntry(entries, "Line Of Sight", "Always required");
            AddReportEntry(entries, "Max Range", _targetMaxRange.Value);
            AddReportEntry(entries, "Max Count", _targetMaxCount.Value);
            AddReportEntry(entries, "Active Candidates", _outlineTracker != null
                ? _outlineTracker.ActiveCount
                : 0);
            AddReportEntry(entries, "Published Markers", _outlineTracker != null
                ? _outlineTracker.PublishedCount
                : 0);
            AddReportEntry(entries, "Published Live", _outlineTracker != null
                ? _outlineTracker.PublishedLiveCount
                : 0);
            AddReportEntry(entries, "Published Last Known", _outlineTracker != null
                ? _outlineTracker.PublishedLastKnownCount
                : 0);
            AddReportEntry(entries, "Last Known Max Age", _targetLastKnownMaxAge.Value);
            AddReportEntry(entries, "Outline Style", _targetStyle.Value);
            AddReportEntry(
                entries,
                "Marker Style User Applied",
                _markerStyleUserApplied != null &&
                _markerStyleUserApplied.Value);
            return entries.ToArray();
        }

        private ReportEntry[] BuildThermalGlowReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            AddReportEntry(entries, "IR Glow", _irGlowEnabled.Value);
            AddReportEntry(entries, "Glow Intensity", _irGlowIntensity.Value);
            AddReportEntry(entries, "Max Sources", _irGlowMaxSources.Value);
            AddReportEntry(entries, "Max Range", _irGlowMaxRange.Value);
            AddReportEntry(
                entries,
                "Range Fade Start",
                _irGlowMaxRange.Value * 0.8f);
            AddReportEntry(entries, "Update Rate", _irGlowUpdateRate.Value);
            AddReportEntry(entries, "Body Halo", _irGlowBodyHalo.Value);
            AddReportEntry(entries, "Explosion Halo", _irGlowExplosionHalo.Value);
            AddReportEntry(entries, "Thermal Bloom", _irGlowThermalBloom.Value);
            AddReportEntry(entries, "Thermal Noise", _irGlowThermalNoise.Value);
            AddReportEntry(entries, "Body Part Gradient", _irGlowBodyPartGradient.Value);
            AddReportEntry(entries, "Thermal Effect Opacity", _irGlowThermalEffectOpacity.Value);
            AddReportEntry(entries, "Aircraft Body Glow (shader)", _irGlowAircraftIRBody.Value > 0.0001f);
            AddReportEntry(entries, "Body Mask Depth Test", _thermalMaskRenderer != null && _thermalMaskRenderer.HasHeatChannel);
            AddReportEntry(entries, "Afterburner Contour", _plumeRenderer != null && _plumeRenderer.MaskReady ? "plume-mask" : "none");
            AddReportEntry(entries, "Local IR Gauge", _localIRIntensity);
            AddReportEntry(
                entries,
                "Aircraft IR Body Glow",
                _irGlowAircraftIRBody.Value);
            AddReportEntry(
                entries,
                "Ship IR Body Glow",
                _irGlowShipBody.Value);
            AddReportEntry(
                entries,
                "Silhouette Fill Opacity",
                _irGlowSilhouetteOpacity.Value);
            AddReportEntry(
                entries,
                "Body Mask Shader",
                _thermalBodyMaskShader != null
                    ? _thermalBodyMaskShader.name
                    : "fallback");
            if (_thermalMaskRenderer != null)
            {
                AddReportEntry(
                    entries,
                    "Body Mask Min Intensity",
                    _thermalMaskRenderer.LastMinIntensity);
                AddReportEntry(
                    entries,
                    "Body Mask Max Intensity",
                    _thermalMaskRenderer.LastMaxIntensity);
                AddReportEntry(
                    entries,
                    "Body Mask Units",
                    _thermalMaskRenderer.LastIntensityCount);
            }

            AddReportEntry(entries, "Line Of Sight", "Always required");
            AddReportEntry(entries, "Aircraft", _irGlowAircraft.Value);
            AddReportEntry(entries, "Ground Vehicles", _irGlowGround.Value);
            AddReportEntry(entries, "Ships", _irGlowShips.Value);
            AddReportEntry(entries, "Silhouette Fill", _irGlowSilhouetteFill.Value);
            AddReportEntry(entries, "Silhouette Feather", _irGlowSilhouetteFeather.Value);
            AddReportEntry(entries, "Silhouette Edge Glow", _irGlowSilhouetteGlow.Value);
            AddReportEntry(entries, "Fireball Luma Threshold", _irGlowFireballThreshold.Value);
            AddReportEntry(entries, "Fireball Edge Feather", _irGlowFireballFeather.Value);
            AddReportEntry(entries, "Explosion Scanline Strength", _irGlowFireballScanlineBoost.Value);
            AddReportEntry(entries, "Explosion Scanline Frequency", _irGlowFireballScanlineFrequency.Value);
            AddReportEntry(entries, "Digital Zoom Blur", _digitalZoomBlur.Value);
            if (_thermalMaskRenderer != null)
            {
                AddReportEntry(entries, "Thermal Mask Active", _thermalMaskRenderer.IsActive);
                AddReportEntry(entries, "Thermal Mask Renderers", _thermalMaskRenderer.RendererCount);
                AddReportEntry(entries, "Thermal Mask Units", _thermalMaskRenderer.LastUnitCount);
                AddReportEntry(
                    entries,
                    "Thermal Mask Ground Units",
                    _thermalGlow != null
                        ? _thermalGlow.Snapshot.GroundUnits
                        : 0);
                AddReportEntry(
                    entries,
                    "Thermal Ground Min Intensity",
                    _thermalMaskRenderer.GroundMinimumIntensity);
                AddReportEntry(entries, "Thermal Mask Parts", _thermalMaskRenderer.LastPartCount);
                AddReportEntry(entries, "Thermal Mask Hierarchy", _thermalMaskRenderer.LastHierarchyRenderers);
                AddReportEntry(entries, "Thermal Mask Skipped Layer", _thermalMaskRenderer.LastSkippedLayer);
                AddReportEntry(entries, "Thermal Mask Skipped Camera Layer", _thermalMaskRenderer.LastSkippedCameraLayer);
                AddReportEntry(entries, "Thermal Mask Skipped Collision", _thermalMaskRenderer.LastSkippedCollisionProxy);
                AddReportEntry(entries, "Thermal Mask Skipped Duplicate", _thermalMaskRenderer.LastSkippedDuplicate);
                AddReportEntry(entries, "Thermal Mask Skipped Unit", _thermalMaskRenderer.LastSkippedOtherUnit);
                AddReportEntry(entries, "Thermal Mask Capped", _thermalMaskRenderer.LastCappedRenderers);
                AddReportEntry(entries, "Thermal Mask Capped Units", _thermalMaskRenderer.LastCappedUnits);
                AddReportEntry(entries, "Thermal Mask Camera Layer Units", _thermalMaskRenderer.LastCameraLayerUnits);
                AddReportEntry(entries, "Thermal Mask Duplicate Units", _thermalMaskRenderer.LastDuplicateUnits);
                AddReportEntry(entries, "Thermal Mask Unit Diagnostics", _thermalMaskRenderer.LastUnitDiagnostics);
                AddReportEntry(entries, "Thermal Mask Hot Exhaust", _thermalMaskRenderer.LastHotExhaustRenderers);
                AddReportEntry(entries, "Thermal Mask Rear Hot Pass", _thermalMaskRenderer != null && _thermalMaskRenderer.LastHotExhaustRenderers > 0);
                AddReportEntry(entries, "Thermal Mask Names", _thermalMaskRenderer.LastRendererNames);
                AddReportEntry(
                    entries,
                    "Thermal Mask RT",
                    _thermalMaskRenderer.Texture != null
                        ? _thermalMaskRenderer.Texture.width + "x" +
                          _thermalMaskRenderer.Texture.height
                        : "none");
            }

            ThermalGlowSnapshot snapshot = _thermalGlow != null
                ? _thermalGlow.Snapshot
                : null;
            if (snapshot != null)
            {
                AddReportEntry(entries, "Candidates", snapshot.CandidateCount);
                AddReportEntry(entries, "Report Sources", snapshot.SourceCount);
                AddReportEntry(entries, "Visible Sources", snapshot.VisibleCount);
                AddReportEntry(entries, "Occluded Sources", snapshot.OccludedCount);
                AddReportEntry(entries, "Shown Sources", snapshot.ShownCount);
                AddReportEntry(entries, "Shader Source Slots", snapshot.ShownCount);
                AddReportEntry(entries, "Mask-Only Sources", snapshot.MaskOnlySources);
                AddReportEntry(entries, "Aircraft Units", snapshot.AircraftUnits);
                AddReportEntry(entries, "Ground Units", snapshot.GroundUnits);
                AddReportEntry(entries, "Ship Units", snapshot.ShipUnits);
                AddReportEntry(entries, "Effect Units", snapshot.EffectUnits);
                AddReportEntry(entries, "Effects", snapshot.EffectSources);
                AddReportEntry(entries, "Engine Sources", snapshot.EngineSources);
                AddReportEntry(entries, "Body Sources", snapshot.BodySources);
                AddReportEntry(entries, "Muzzle Sources", snapshot.MuzzleSources);
                AddReportEntry(entries, "Explosion Sources", snapshot.ExplosionSources);
                AddReportEntry(entries, "Clamped Sources", snapshot.ClampedSources);
                AddReportEntry(entries, "Max Source Screen Radius", snapshot.MaxSourceScreenRadius);
                AddReportEntry(entries, "Scan Rebuild ms", snapshot.RebuildMs);
                AddReportEntry(entries, "Scan Visible ms", snapshot.VisibleMs);
                AddReportEntry(entries, "Scan LOS queries", snapshot.LosQueries);
            }

            return entries.ToArray();
        }

        private ThermalGlowReport[] BuildThermalGlowReports()
        {
            if (_thermalGlow == null)
            {
                return new ThermalGlowReport[0];
            }

            ThermalGlowSnapshot snapshot = _thermalGlow.Snapshot;
            int count = Mathf.Min(
                snapshot.SourceCount,
                ThermalGlowSnapshot.MaxReportSources);
            List<ThermalGlowReport> reports =
                new List<ThermalGlowReport>(count);
            for (int i = 0; i < count; i++)
            {
                ThermalSourceSnapshot source = snapshot.Sources[i];
                if (source == null ||
                    string.IsNullOrEmpty(source.UnitName))
                {
                    continue;
                }

                reports.Add(new ThermalGlowReport
                {
                    UnitName = source.UnitName,
                    UnitClass = source.UnitClass,
                    Kind = source.Kind,
                    Intensity = source.Intensity,
                    Distance = source.Distance,
                    ScreenX = source.ScreenX,
                    ScreenY = source.ScreenY,
                    ScreenRadius = source.ScreenRadius,
                    Occluded = source.Occluded,
                    Selected = source.Selected
                });
            }

            return reports.ToArray();
        }

        private static void AddReportEntry(
            List<ReportEntry> entries,
            string key,
            object value)
        {
            entries.Add(new ReportEntry(
                key,
                value != null ? value.ToString() : "null"));
        }

        private void DrawTesterConsole()
        {
            if (!_testerConsoleOpen || !IsTesterConsoleAllowed())
            {
                return;
            }

            if (!_testerConsoleDrawLogged)
            {
                _testerConsoleDrawLogged = true;
                Logger.LogInfo(
                    "Debug Center first draw: screen=" +
                    Screen.width + "x" + Screen.height);
            }

            if (!_testerRectLoaded)
            {
                LoadTesterConsoleRect();
            }

            StaUi.Ensure(
                _uiAccentColor.Value,
                _uiTextColor.Value,
                _uiWindowColor.Value,
                _uiFieldColor.Value,
                _uiFontScale.Value);
            EnsureTesterConsoleStyles();
            GUI.depth = -1000;
            Rect rect = _testerConsoleRect;
            rect.width = Mathf.Clamp(
                rect.width,
                900f,
                Mathf.Max(900f, Screen.width - 20f));
            rect.height = Mathf.Clamp(
                rect.height,
                560f,
                Mathf.Max(560f, Screen.height - 20f));
            rect.x = Mathf.Clamp(
                rect.x,
                0f,
                Mathf.Max(0f, Screen.width - rect.width));
            rect.y = Mathf.Clamp(
                rect.y,
                0f,
                Mathf.Max(0f, Screen.height - rect.height));
            _testerConsoleRect = rect;

            Event currentEvent = Event.current;
            if (currentEvent != null &&
                currentEvent.type == EventType.KeyDown &&
                currentEvent.keyCode == KeyCode.Escape)
            {
                SetTesterConsoleOpen(false);
                currentEvent.Use();
                return;
            }

            float alpha = _testerAnimator != null
                ? _testerAnimator.Alpha
                : 1f;
            if (_testerAnimator != null)
            {
                Vector2 offset = _testerAnimator.Offset;
                rect.x += offset.x;
                rect.y += offset.y;
            }

            Color previousColor = GUI.color;
            StaUi.DrawPanel(
                rect,
                new Color(
                    StaUi.Window.r,
                    StaUi.Window.g,
                    StaUi.Window.b,
                    0.97f * alpha));
            StaUi.DrawOutline(
                rect,
                new Color(
                    StaUi.Accent.r,
                    StaUi.Accent.g,
                    StaUi.Accent.b,
                    0.65f * alpha));

            Rect titleRect = new Rect(rect.x, rect.y, rect.width, 32f);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(
                new Rect(
                    rect.x + 12f,
                    rect.y + 4f,
                    rect.width - 120f,
                    24f),
                "HMD FLIR OVERLAY  /  DEBUG CENTER  " + BuildLabel,
                StaUi.Title);
            if (GUI.Button(
                    new Rect(rect.xMax - 72f, rect.y + 5f, 62f, 22f),
                    "Close",
                    StaUi.Button))
            {
                SetTesterConsoleOpen(false);
                GUI.color = previousColor;
                return;
            }

            HandleTesterConsoleDrag(titleRect);

            float pad = 10f;
            float footerHeight = 24f;
            float sidebarWidth = 188f;
            Rect sidebarRect = new Rect(
                rect.x + pad,
                rect.y + 34f,
                sidebarWidth,
                rect.height - 34f - footerHeight - pad);
            StaUi.DrawPanel(
                sidebarRect,
                new Color(
                    StaUi.Panel.r,
                    StaUi.Panel.g,
                    StaUi.Panel.b,
                    0.98f));
            StaUi.DrawOutline(
                sidebarRect,
                new Color(
                    StaUi.Accent.r,
                    StaUi.Accent.g,
                    StaUi.Accent.b,
                    0.18f));

            GUILayout.BeginArea(
                new Rect(
                    sidebarRect.x + 6f,
                    sidebarRect.y + 6f,
                    sidebarRect.width - 12f,
                    sidebarRect.height - 12f));
            GUILayout.BeginVertical();
            for (int groupIndex = 0;
                 groupIndex < TesterTabGroups.Length;
                 groupIndex++)
            {
                GUILayout.Label(
                    TesterTabGroupNames[groupIndex],
                    StaUi.SidebarGroup);
                string[] tabs = TesterTabGroups[groupIndex];
                for (int i = 0; i < tabs.Length; i++)
                {
                    string tab = tabs[i];
                    GUIStyle style = _testerConsoleTab == tab
                        ? StaUi.SidebarActive
                        : StaUi.Sidebar;
                    if (GUILayout.Button(
                            new GUIContent(tab, TesterTabTip(tab)),
                            style,
                            GUILayout.Height(24f)))
                    {
                        SelectTesterTab(tab);
                    }
                }

                GUILayout.Space(4f);
            }

            GUILayout.EndVertical();
            GUILayout.EndArea();

            Rect contentRect = new Rect(
                sidebarRect.xMax + 10f,
                sidebarRect.y,
                rect.xMax - sidebarRect.xMax - 20f,
                sidebarRect.height);
            Rect headerRect = new Rect(
                contentRect.x,
                contentRect.y,
                contentRect.width,
                28f);
            GUI.Label(
                new Rect(
                    headerRect.x,
                    headerRect.y + 2f,
                    headerRect.width - 250f,
                    22f),
                _testerConsoleTab,
                StaUi.Header);
            float actionX = headerRect.xMax - 252f;
            if (GUI.Button(
                    new Rect(actionX, headerRect.y + 2f, 120f, 22f),
                    "Export JSON",
                    StaUi.PrimaryButton))
            {
                string path = ExportTesterReport();
                _testerConsoleStatus = string.IsNullOrEmpty(path)
                    ? "Report export failed."
                    : "Report: " + path;
            }

            if (GUI.Button(
                    new Rect(
                        actionX + 126f,
                        headerRect.y + 2f,
                        120f,
                        22f),
                    "Copy Report Path",
                    StaUi.Button))
            {
                if (!string.IsNullOrEmpty(_lastReportPath))
                {
                    GUIUtility.systemCopyBuffer = _lastReportPath;
                    _testerConsoleStatus = "Path copied.";
                }
            }

            Rect scrollRect = new Rect(
                contentRect.x,
                contentRect.y + 32f,
                contentRect.width,
                contentRect.height - 32f);
            GUILayout.BeginArea(scrollRect);
            Vector2 scroll = GetTesterScroll(_testerConsoleTab);
            scroll = GUILayout.BeginScrollView(scroll);
            switch (_testerConsoleTab)
            {
                case "Input / UI":
                    DrawTesterInputTab();
                    break;
                case "Scene":
                    DrawTesterSceneTab();
                    break;
                case "IR Glow":
                    DrawTesterThermalTab();
                    break;
                case "Targets":
                    DrawTesterTargetsTab();
                    break;
                case "FLIR / AE":
                    DrawTesterAutoExposureTab();
                    break;
                case "HUD":
                    DrawTesterHudTab();
                    break;
                case "Performance":
                    DrawTesterPerformanceTab();
                    break;
                case "Render / RT":
                    DrawTesterRenderTab();
                    break;
                case "Isolation":
                    DrawTesterIsolationTab();
                    break;
                case "Logs":
                    DrawTesterLogsTab();
                    break;
                case "Report":
                    DrawTesterReportTab();
                    break;
                default:
                    DrawTesterOverviewTab();
                    break;
            }

            GUILayout.EndScrollView();
            SetTesterScroll(_testerConsoleTab, scroll);
            GUILayout.EndArea();

            Rect footerRect = new Rect(
                rect.x + pad,
                rect.yMax - footerHeight,
                rect.width - pad * 2f,
                footerHeight - 4f);
            GUI.Label(
                new Rect(
                    footerRect.x,
                    footerRect.y,
                    footerRect.width * 0.55f,
                    footerRect.height),
                string.IsNullOrEmpty(_testerConsoleStatus)
                    ? "Live sampling"
                    : _testerConsoleStatus,
                StaUi.Small);
            GUI.Label(
                new Rect(
                    footerRect.x + footerRect.width * 0.55f,
                    footerRect.y,
                    footerRect.width * 0.45f,
                    footerRect.height),
                "FPS " + (_performance != null
                    ? _performance.Fps.ToString("0.0")
                    : "-") +
                "   Scene " + SceneManager.GetActiveScene().name +
                "   Mode " + _currentMode,
                StaUi.Small);
            HandleTesterConsoleResize(rect);
            GUI.color = previousColor;
        }

        private void DrawTesterAutoExposureTab()
        {
            StaUi.BeginCard("Auto Exposure", _autoExposureStatus);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "Trim",
                    _autoExposureBlackSkyMode.Value ==
                    AutoExposureBlackSkyMode.Trim
                        ? StaUi.PrimaryButton
                        : StaUi.Button,
                    GUILayout.Width(90f)))
            {
                _autoExposureBlackSkyMode.Value = AutoExposureBlackSkyMode.Trim;
                RecordTesterLog("Black sky mode: Trim");
            }

            if (GUILayout.Button(
                    "Include",
                    _autoExposureBlackSkyMode.Value ==
                    AutoExposureBlackSkyMode.Include
                        ? StaUi.PrimaryButton
                        : StaUi.Button,
                    GUILayout.Width(90f)))
            {
                _autoExposureBlackSkyMode.Value = AutoExposureBlackSkyMode.Include;
                RecordTesterLog("Black sky mode: Include");
            }

            if (GUILayout.Button(
                    "PolarityAware",
                    _autoExposureBlackSkyMode.Value ==
                    AutoExposureBlackSkyMode.PolarityAware
                        ? StaUi.PrimaryButton
                        : StaUi.Button,
                    GUILayout.Width(130f)))
            {
                _autoExposureBlackSkyMode.Value =
                    AutoExposureBlackSkyMode.PolarityAware;
                RecordTesterLog("Black sky mode: PolarityAware");
            }

            GUILayout.EndHorizontal();
            StaUi.Divider();
            DrawReportEntries(BuildAutoExposureReportEntries());
            StaUi.EndCard();

            StaUi.BeginCard("AE Trace", "Latest 40 samples");
            int start = Mathf.Max(0, _autoExposureTrace.Count - 40);
            for (int i = start; i < _autoExposureTrace.Count; i++)
            {
                AutoExposureTraceSample sample = _autoExposureTrace[i];
                GUILayout.Label(
                    "t=" + sample.Time.ToString("0.0") +
                    " " + sample.Polarity +
                    " " + sample.Source +
                    " " + sample.BlackSkyMode +
                    " raw=" + sample.RawLuma.ToString("0.0000") +
                    " trim=" + sample.TrimmedLuma.ToString("0.0000") +
                    " pre=" + sample.SignalPre.ToString("0.000") +
                    " post=" + sample.SignalPost.ToString("0.000") +
                    " target=" + sample.Target.ToString("0.000") +
                    " EV=" + sample.EV.ToString("+0.00;-0.00;0.00") +
                    " auto=" + sample.AutoGain.ToString("0.00") +
                    " man=" + sample.ManualGain.ToString("0.00") +
                    " exp=" + sample.Exposure.ToString("0.00") +
                    " samples=" + sample.Samples,
                    StaUi.Small);
            }

            StaUi.EndCard();
        }

        private void DrawTesterOverviewTab()
        {
            StaUi.BeginCard("Session", "Live scene and input state");
            StaUi.Row("Version", BuildLabel);
            StaUi.Row("Scene", SceneManager.GetActiveScene().name);
            StaUi.Row("Mode", _currentMode.ToString());
            StaUi.Row("Session", _sessionActive ? "active" : "inactive");
            StaUi.Row("Profile", string.IsNullOrEmpty(_profileUnitName) ? "-" : _profileUnitName);
            StaUi.Row("Input focus", InputFieldChecker.InsideInputField ? "yes" : "no");
            StaUi.Row("Cursor", Cursor.visible + " / " + Cursor.lockState);
            StaUi.Row("Settings", _settingsWindow != null && _settingsWindow.IsOpen ? "open" : "closed");
            StaUi.EndCard();

            StaUi.BeginCard("Performance", "Sampling is always on and cheap");
            StaUi.Row("FPS", _performance != null ? _performance.Fps.ToString("0.0") : "-");
            StaUi.Row("Frame ms", _performance != null ? _performance.AverageMs.ToString("0.00") : "-");
            StaUi.Row("1% low", _performance != null ? _performance.OnePercentLowFps.ToString("0.0") : "-");
            StaUi.Row("Max ms", _performance != null ? _performance.MaxMs.ToString("0.00") : "-");
            StaUi.Row("Spikes", _performance != null ? _performance.Spikes.Count.ToString() : "0");
            StaUi.EndCard();

            StaUi.BeginCard("Sensors");
            ThermalGlowSnapshot thermal = _thermalGlow != null
                ? _thermalGlow.Snapshot
                : null;
            StaUi.Row("IR sources", thermal != null ? thermal.SourceCount.ToString() : "0");
            StaUi.Row("IR visible", thermal != null ? thermal.VisibleCount.ToString() : "0");
            StaUi.Row("IR effects", thermal != null ? thermal.EffectSources.ToString() : "0");
            StaUi.Row("Targets", _outlineTracker != null ? _outlineTracker.ActiveCount.ToString() : "0");
            StaUi.Row("AE", _autoExposureStatus);
            StaUi.EndCard();

            StaUi.BeginCard("Report");
            StaUi.Row("Last report", string.IsNullOrEmpty(_lastReportPath) ? "none" : _lastReportPath);
            if (GUILayout.Button(
                    "Export JSON Report",
                    StaUi.PrimaryButton,
                    GUILayout.Width(180f)))
            {
                string path = ExportTesterReport();
                _testerConsoleStatus = string.IsNullOrEmpty(path)
                    ? "Report export failed."
                    : "Report: " + path;
            }

            StaUi.EndCard();
        }

        private void DrawTesterInputTab()
        {
            ReportEntry[] entries = _settingsWindow != null
                ? _settingsWindow.BuildInputUiReportEntries()
                : new ReportEntry[0];
            StaUi.BeginCard(
                "Input / UI",
                "Use this when a hotkey does not open a menu.");
            DrawReportEntries(entries);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "Clear Game Input Focus",
                    StaUi.DangerButton,
                    GUILayout.Width(180f)))
            {
                _settingsWindow?.ClearGameplayInputFocus();
                _testerConsoleStatus = "Game input focus cleared.";
            }

            if (GUILayout.Button(
                    "Copy Input State",
                    StaUi.Button,
                    GUILayout.Width(150f)))
            {
                GUIUtility.systemCopyBuffer = BuildReportText(entries);
                _testerConsoleStatus = "Input state copied.";
            }

            if (GUILayout.Button(
                    "Open Settings",
                    StaUi.Button,
                    GUILayout.Width(120f)))
            {
                _settingsWindow?.Toggle();
            }

            GUILayout.EndHorizontal();
            StaUi.EndCard();

            StaUi.BeginCard("Recent Hotkey Log", "Last 20 matching lines");
            int shown = 0;
            for (int i = _testerLogLines.Count - 1;
                 i >= 0 && shown < 20;
                 i--)
            {
                string line = _testerLogLines[i];
                if (line.IndexOf(
                        "Settings hotkey",
                        StringComparison.OrdinalIgnoreCase) < 0 &&
                    line.IndexOf(
                        "Settings focus",
                        StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                DrawTesterLogLine(line);
                shown++;
            }

            StaUi.EndCard();
        }

        private void DrawTesterSceneTab()
        {
            ReportEntry[] entries = BuildSceneReportEntries();
            StaUi.BeginCard("Scene / World", "Camera, render targets, and session state");
            DrawReportEntries(entries);
            if (GUILayout.Button(
                    "Copy Scene State",
                    StaUi.Button,
                    GUILayout.Width(150f)))
            {
                GUIUtility.systemCopyBuffer = BuildReportText(entries);
                _testerConsoleStatus = "Scene state copied.";
            }

            StaUi.EndCard();
        }

        private void DrawTesterThermalTab()
        {
            StaUi.BeginCard("Thermal Plume", "Missile/afterburner plume overlay");
            DrawReportEntries(BuildPlumeReportEntries());
            StaUi.EndCard();

            StaUi.BeginCard("Gunfire / Raw Fire", "Tracer swap and raw-fire state");
            DrawReportEntries(BuildGunfireReportEntries());
            StaUi.EndCard();

            StaUi.BeginCard("IR Glow", "Visual-only thermal sources");
            DrawReportEntries(BuildThermalGlowReportEntries());
            StaUi.EndCard();

            if (_thermalGlow == null)
            {
                return;
            }

            ThermalGlowSnapshot snapshot = _thermalGlow.Snapshot;
            int count = Mathf.Min(
                snapshot.SourceCount,
                ThermalGlowSnapshot.MaxReportSources);
            StaUi.BeginCard("IR Sources", count + " active");
            for (int i = 0; i < count; i++)
            {
                ThermalSourceSnapshot source = snapshot.Sources[i];
                if (source == null ||
                    string.IsNullOrEmpty(source.UnitName))
                {
                    continue;
                }

                GUILayout.Label(
                    source.UnitClass + " / " + source.Kind +
                    "  " + source.UnitName +
                    "  heat=" + source.Intensity.ToString("0.0") +
                    "  dist=" + source.Distance.ToString("0") +
                    "m  rad=" + source.ScreenRadius.ToString("0.000") +
                    "  occluded=" + source.Occluded +
                    "  selected=" + source.Selected,
                    StaUi.Small);
            }

            StaUi.EndCard();
        }

        private void DrawTesterTargetsTab()
        {
            StaUi.BeginCard("Targets");
            DrawReportEntries(BuildTargetReportEntries());
            StaUi.EndCard();

            _testerTargets.Clear();
            if (_outlineTracker != null)
            {
                _outlineTracker.BuildDebugInfo(
                    _testerTargets,
                    _flirRig != null ? _flirRig.Camera : null);
            }

            StaUi.BeginCard("Candidates", _testerTargets.Count + " active");
            for (int i = 0; i < _testerTargets.Count; i++)
            {
                TargetDebugInfo target = _testerTargets[i];
                GUILayout.Label(
                    target.Name +
                    "  [" + target.Class + "]" +
                    "  dist=" + target.Distance.ToString("0") +
                    "m  live=" + target.Live +
                    "  enemy=" + target.Enemy +
                    "  onScreen=" + target.OnScreen,
                    StaUi.Small);
            }

            StaUi.EndCard();
        }


        private void DrawTesterHudTab()
        {
            StaUi.BeginCard("HMD");
            DrawReportEntries(BuildHmdReportEntries());
            StaUi.EndCard();
        }

        private void DrawTesterPerformanceTab()
        {
            StaUi.BeginCard(
                "Frame Time",
                "Last 600 frames. Green = target, amber = near threshold, red = spike.");
            if (_performance != null)
            {
                StaUi.Row("Now", _performance.LastMs.ToString("0.00") + " ms");
                StaUi.Row("Average", _performance.AverageMs.ToString("0.00") + " ms");
                StaUi.Row(
                    "1% low",
                    _performance.OnePercentLowFps.ToString("0.0") + " FPS");
                StaUi.Row("Maximum", _performance.MaxMs.ToString("0.00") + " ms");
                StaUi.Row(
                    "Spikes (10 s)",
                    _performance.WindowSpikeCount.ToString());
                StaUi.Row(
                    "Spikes (session)",
                    _performance.SessionSpikeCount.ToString());
                StaUi.Row(
                    "GC memory",
                    (GC.GetTotalMemory(false) / (1024f * 1024f))
                        .ToString("0.0") + " MB");
            }

            Rect graph = GUILayoutUtility.GetRect(
                10f,
                150f,
                GUILayout.ExpandWidth(true));
            int count = _performance != null
                ? _performance.CopyFrameSamples(_testerFrameSamples)
                : 0;
            float graphMax = _performance != null
                ? Mathf.Max(33f, _performance.MaxMs * 1.1f)
                : 33f;
            StaUi.FrameTimeGraph(
                graph,
                _testerFrameSamples,
                count,
                graphMax,
                1000f / 60f,
                _performance != null ? _performance.SpikeThresholdMs : 20f,
                _performance != null ? _performance.AverageMs : 0f,
                _performance != null ? _performance.LastMs : 0f);
            GUILayout.Label(
                "Green = 60 FPS target (16.7 ms)   Amber = 16.7-20 ms   Red = 20 ms spike threshold   White = average",
                StaUi.Small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "Reset Stats",
                    StaUi.Button,
                    GUILayout.Width(110f)))
            {
                _performance?.Reset();
                _testerConsoleStatus = "Performance stats reset.";
            }

            if (GUILayout.Button(
                    "Copy Summary",
                    StaUi.Button,
                    GUILayout.Width(120f)))
            {
                GUIUtility.systemCopyBuffer = _performance != null
                    ? _performance.BuildSummary()
                    : string.Empty;
                _testerConsoleStatus = "Performance summary copied.";
            }

            GUILayout.EndHorizontal();
            StaUi.EndCard();

            StaUi.BeginCard("Subsystem Cost", "Last, average, and max milliseconds");
            float sectionScale = 5f;
            bool anySection = false;
            if (_performance != null)
            {
                for (int i = 0; i < _performance.SectionCount; i++)
                {
                    if (_performance.TryGetSectionStats(
                            i,
                            out string sectionNameOne,
                            out float lastMsOne,
                            out float averageMsOne,
                            out float maxMsOne,
                            out int samplesOne) &&
                        samplesOne > 0)
                    {
                        anySection = true;
                        sectionScale = Mathf.Max(
                            sectionScale,
                            maxMsOne * 1.1f);
                    }
                }

                for (int i = 0; i < _performance.SectionCount; i++)
                {
                    if (!_performance.TryGetSectionStats(
                            i,
                            out string sectionNameTwo,
                            out float lastMsTwo,
                            out float averageMsTwo,
                            out float maxMsTwo,
                            out int samplesTwo) ||
                        samplesTwo <= 0)
                    {
                        continue;
                    }

                    GUILayout.BeginHorizontal();
                    GUILayout.Label(sectionNameTwo, StaUi.Small, GUILayout.Width(150f));
                    Rect bar = GUILayoutUtility.GetRect(
                        10f,
                        14f,
                        GUILayout.ExpandWidth(true));
                    StaUi.MeterBar(
                        bar,
                        lastMsTwo,
                        sectionScale,
                        lastMsTwo >= 5f ? StaUi.Warning : StaUi.Success);
                    GUILayout.Label(
                        lastMsTwo.ToString("0.00") + " / " +
                        averageMsTwo.ToString("0.00") + " / " +
                        maxMsTwo.ToString("0.00") + " ms",
                        StaUi.Small,
                        GUILayout.Width(170f));
                    GUILayout.EndHorizontal();
                }
            }

            if (!anySection)
            {
                GUILayout.Label(
                    "No subsystem samples yet. Enter FLIR to populate this panel.",
                    StaUi.Small);
            }

            StaUi.EndCard();

            StaUi.BeginCard(
                "Spike Log",
                "Only frames at or above the threshold; session entries are retained until reset.");
            if (_performance == null || _performance.Spikes.Count == 0)
            {
                GUILayout.Label("No spikes captured.", StaUi.Small);
            }
            else
            {
                int first = Mathf.Max(0, _performance.Spikes.Count - 10);
                for (int i = first; i < _performance.Spikes.Count; i++)
                {
                    DrawTesterLogLine(_performance.Spikes[i]);
                }
            }

            if (GUILayout.Button(
                    "Clear Spike Log",
                    StaUi.Button,
                    GUILayout.Width(130f)))
            {
                _performance?.ClearSpikeLog();
                _testerConsoleStatus = "Spike log cleared.";
            }

            StaUi.EndCard();
        }

        private void DrawTesterRenderTab()
        {
            StaUi.BeginCard("Render Targets", "FLIR and contour allocations");
            if (_flirRig != null && _flirRig.Texture != null)
            {
                StaUi.Row(
                    "FLIR RT",
                    _flirRig.Texture.width + "x" +
                    _flirRig.Texture.height + " " +
                    _flirRig.Texture.format);
            }
            else
            {
                StaUi.Row("FLIR RT", "unavailable");
            }

            if (_targetContour != null && _targetContour.Texture != null)
            {
                StaUi.Row(
                    "Contour RT",
                    _targetContour.Texture.width + "x" +
                    _targetContour.Texture.height + " " +
                    _targetContour.Texture.format);
            }

            if (_thermalMaskRenderer != null)
            {
                StaUi.Row(
                    "Thermal mask",
                    (_thermalMaskRenderer.IsActive ? "active" : "inactive") +
                    "  " + _thermalMaskRenderer.RendererCount + " renderers" +
                    (_thermalMaskRenderer.Texture != null
                        ? "  " + _thermalMaskRenderer.Texture.width + "x" +
                          _thermalMaskRenderer.Texture.height
                        : "  no RT"));
            }

            if (_flirMetering != null && _flirMetering.MeterTexture != null)
            {
                StaUi.Row(
                    "Meter RT",
                    _flirMetering.MeterTexture.width + "x" +
                    _flirMetering.MeterTexture.height);
            }

            StaUi.Row("Adaptive scale", _adaptiveScale.ToString("0.000"));
            StaUi.Row("Resolution scale", _resolutionScale.ToString("0.000"));
            StaUi.Row("Target contours", _targetContour != null && _targetContour.IsActive ? "active" : "inactive");
            StaUi.Row("Shaders", (_feedShader != null ? _feedShader.name : "feed missing") +
                                 " / " +
                                 (_targetMaskShader != null ? _targetMaskShader.name : "mask missing"));
            StaUi.Row("Isolation", _isolation != null && _isolation.IsActive
                ? "moved " + _isolation.MovedCount + " hidden " + _isolation.HiddenCount
                : "inactive");
            if (_sensorEffects != null)
            {
                StaUi.Row(
                    "Sensor distortion",
                    _sensorEffects.DistortionActive
                        ? "active  " + _sensorEffects.DistortionStrength.ToString("0.000") +
                          "  " + _sensorEffects.LastYieldKilotons.ToString("0.0") + " kt"
                        : "inactive");
                StaUi.Row(
                    "Dead pixels",
                    _sensorEffects.DeadPixelsActive
                        ? _sensorEffects.DeadPixelCount.ToString("0") +
                          " pixels  size " +
                          _sensorEffects.DeadPixelSize.ToString("0.0")
                        : "inactive");
            }

            StaUi.EndCard();

            StaUi.BeginCard("Zoom / FOV / Projection", "Camera zoom and projection diagnostics");
            DrawReportEntries(BuildZoomReportEntries());
            StaUi.EndCard();

            StaUi.BeginCard("Depth", "Depth copy and readback state");
            DrawReportEntries(BuildDepthReportEntries());
            StaUi.EndCard();

            StaUi.BeginCard("Render Actions");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "Refresh FLIR RT",
                    StaUi.Button,
                    GUILayout.Width(140f)))
            {
                _flirRig?.RefreshRenderTarget();
                _testerConsoleStatus = "FLIR render target refreshed.";
            }

            if (GUILayout.Button(
                    "Clear Sensor Damage",
                    StaUi.Button,
                    GUILayout.Width(150f)))
            {
                _sensorEffects?.ClearAll();
                _testerConsoleStatus = "Sensor damage cleared.";
            }

            if (GUILayout.Button(
                    "Test Nuke FX",
                    StaUi.Button,
                    GUILayout.Width(110f)))
            {
                _sensorEffects?.TriggerTest(
                    Mathf.Max(1f, _nukeYieldThreshold.Value * 2f),
                    BuildSensorEffectSettings());
                _testerConsoleStatus = "Test nuke sensor effect triggered.";
            }

            if (GUILayout.Button(
                    "Copy Render State",
                    StaUi.Button,
                    GUILayout.Width(150f)))
            {
                GUIUtility.systemCopyBuffer =
                    "flirRT=" + (_flirRig != null && _flirRig.Texture != null
                        ? _flirRig.Texture.width + "x" + _flirRig.Texture.height
                        : "none") +
                    " adaptive=" + _adaptiveScale.ToString("0.000") +
                    " contour=" + (_targetContour != null && _targetContour.IsActive) +
                    " sensorDistortion=" + (_sensorEffects != null && _sensorEffects.DistortionActive) +
                    " deadPixels=" + (_sensorEffects != null && _sensorEffects.DeadPixelsActive);
                _testerConsoleStatus = "Render state copied.";
            }

            GUILayout.EndHorizontal();
            StaUi.EndCard();
        }

        private void DrawTesterIsolationTab()
        {
            StaUi.BeginCard("Own Aircraft Isolation", "Hidden renderers, weapons, hardware exclusions");
            DrawReportEntries(BuildIsolationReportEntries());
            StaUi.Row("Refresh interval", IsolationRefreshInterval.ToString("0") + " s");
            if (GUILayout.Button(
                    "Refresh Now",
                    StaUi.Button,
                    GUILayout.Width(120f)))
            {
                _isolation?.Refresh();
                _testerConsoleStatus = "Isolation refreshed.";
            }

            StaUi.EndCard();
        }

        private void DrawTesterLogsTab()
        {
            GUILayout.BeginHorizontal();
            _testerLogFilter = GUILayout.TextField(
                _testerLogFilter ?? string.Empty,
                StaUi.TextField,
                GUILayout.ExpandWidth(true));
            if (GUILayout.Button(
                    "Clear Filter",
                    StaUi.Button,
                    GUILayout.Width(90f)))
            {
                _testerLogFilter = string.Empty;
            }

            if (GUILayout.Button(
                    "Copy Logs",
                    StaUi.Button,
                    GUILayout.Width(90f)))
            {
                GUIUtility.systemCopyBuffer = string.Join(
                    "\n",
                    _testerLogLines.ToArray());
                _testerConsoleStatus = "Logs copied.";
            }

            if (GUILayout.Button(
                    "Clear Logs",
                    StaUi.DangerButton,
                    GUILayout.Width(90f)))
            {
                _testerLogLines.Clear();
                _testerConsoleStatus = "Logs cleared.";
            }

            GUILayout.EndHorizontal();
            _testerLogAutoScroll = GUILayout.Toggle(
                _testerLogAutoScroll,
                "Latest 200",
                StaUi.Label);
            string filter = _testerLogFilter ?? string.Empty;
            int start = _testerLogAutoScroll
                ? Mathf.Max(0, _testerLogLines.Count - 200)
                : 0;
            int end = _testerLogAutoScroll
                ? _testerLogLines.Count
                : Mathf.Min(200, _testerLogLines.Count);
            for (int i = start; i < end; i++)
            {
                string line = _testerLogLines[i];
                if (filter.Length > 0 &&
                    line.IndexOf(
                        filter,
                        StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                DrawTesterLogLine(line);
            }
        }

        private void DrawTesterReportTab()
        {
            StaUi.BeginCard("Report", "Schema 6 diagnostics");
            StaUi.Row("Last report", string.IsNullOrEmpty(_lastReportPath)
                ? "none"
                : _lastReportPath);
            StaUi.Row("Folder", Path.Combine(
                Paths.PluginPath,
                "HMDFLIROverlay",
                "Reports"));
            StaUi.Row("Logs", _testerLogLines.Count.ToString());
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "Export JSON",
                    StaUi.PrimaryButton,
                    GUILayout.Width(110f)))
            {
                string path = ExportTesterReport();
                _testerConsoleStatus = string.IsNullOrEmpty(path)
                    ? "Report export failed."
                    : "Report: " + path;
            }

            if (GUILayout.Button(
                    "Copy Path",
                    StaUi.Button,
                    GUILayout.Width(100f)))
            {
                if (!string.IsNullOrEmpty(_lastReportPath))
                {
                    GUIUtility.systemCopyBuffer = _lastReportPath;
                    _testerConsoleStatus = "Path copied.";
                }
            }

            if (GUILayout.Button(
                    "Copy Diagnostics",
                    StaUi.Button,
                    GUILayout.Width(140f)))
            {
                GUIUtility.systemCopyBuffer = BuildDiagnosticText();
                _testerConsoleStatus = "Diagnostics copied.";
            }

            GUILayout.EndHorizontal();
            StaUi.EndCard();

            StaUi.BeginCard("Actions");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "Reset FLIR Tone",
                    StaUi.Button,
                    GUILayout.Width(130f)))
            {
                ResetFlirTone();
            }

            if (GUILayout.Button(
                    _autoExposureDebug.Value
                        ? "AE Debug: ON"
                        : "AE Debug: OFF",
                    StaUi.Button,
                    GUILayout.Width(120f)))
            {
                _autoExposureDebug.Value = !_autoExposureDebug.Value;
                RecordTesterLog(
                    "AE Debug " + (_autoExposureDebug.Value ? "ON" : "OFF"));
            }

            if (GUILayout.Button(
                    "Clear Trace",
                    StaUi.Button,
                    GUILayout.Width(100f)))
            {
                _autoExposureTrace.Clear();
                RecordTesterLog("AE trace cleared.");
            }

            if (GUILayout.Button(
                    "Open Settings",
                    StaUi.Button,
                    GUILayout.Width(110f)))
            {
                _settingsWindow?.Toggle();
            }

            GUILayout.EndHorizontal();
            StaUi.EndCard();

            StaUi.BeginCard("Diagnostic Text", "Copy this into a bug report");
            GUILayout.Label(BuildDiagnosticText(), StaUi.Small);
            StaUi.EndCard();
        }

        private void DrawReportEntries(ReportEntry[] entries)
        {
            if (entries == null)
            {
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                ReportEntry entry = entries[i];
                if (entry == null)
                {
                    continue;
                }

                StaUi.Row(entry.Key, entry.Value, 190f);
            }
        }

        private void DrawTesterLogLine(string line)
        {
            Color previous = GUI.contentColor;
            if (line.IndexOf("Exception", StringComparison.OrdinalIgnoreCase) >= 0 ||
                line.IndexOf("Error", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                GUI.contentColor = StaUi.Error;
            }
            else if (line.IndexOf("Warning", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                GUI.contentColor = StaUi.Warning;
            }

            GUILayout.Label(line, StaUi.Small);
            GUI.contentColor = previous;
        }

        private static string BuildReportText(ReportEntry[] entries)
        {
            StringBuilder builder = new StringBuilder(512);
            if (entries != null)
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    ReportEntry entry = entries[i];
                    if (entry == null)
                    {
                        continue;
                    }

                    builder.Append(entry.Key);
                    builder.Append(": ");
                    builder.Append(entry.Value);
                    builder.Append('\n');
                }
            }

            return builder.ToString();
        }

        private string BuildDiagnosticText()
        {
            StringBuilder builder = new StringBuilder(1024);
            builder.Append("HMD FLIR Overlay ").Append(BuildLabel).Append('\n');
            builder.Append("Scene: ")
                .Append(SceneManager.GetActiveScene().name)
                .Append('\n');
            builder.Append("Mode: ").Append(_currentMode)
                .Append("  session=").Append(_sessionActive)
                .Append('\n');
            builder.Append("Input: inside=")
                .Append(InputFieldChecker.InsideInputField)
                .Append("  cursor=").Append(Cursor.visible)
                .Append('/').Append(Cursor.lockState)
                .Append('\n');
            if (_performance != null)
            {
                builder.Append("Perf: ")
                    .Append(_performance.BuildSummary())
                    .Append('\n');
            }

            if (_thermalGlow != null)
            {
                ThermalGlowSnapshot thermal = _thermalGlow.Snapshot;
                builder.Append("IR: sources=").Append(thermal.SourceCount)
                    .Append(" visible=").Append(thermal.VisibleCount)
                    .Append(" effects=").Append(thermal.EffectSources)
                    .Append('\n');
            }

            if (_outlineTracker != null)
            {
                builder.Append("Targets: ")
                    .Append(_outlineTracker.ActiveCount)
                    .Append('\n');
            }

            builder.Append("HMD: opacity=")
                .Append(_hmdOpacity.Value.ToString("0.00"))
                .Append(" vis=").Append(_hmdVisibility.ToString("0.00"))
                .Append(" frameVis=").Append(_hmdFrameVisibility.ToString("0.00"))
                .Append(" frameFollows=").Append(_hmdFrameFollowsOpacity.Value)
                .Append(" frameColorA=")
                .Append(_hmdFrameColor.Value.a.ToString("0.00"))
                .Append('\n');

            if (_flirRig != null && _flirRig.Camera != null)
            {
                builder.Append("Zoom: eff=").Append(_flirRig.EffectiveZoom.ToString("0.00"))
                    .Append(" fov=").Append(_flirRig.Camera.fieldOfView.ToString("0.000"))
                    .Append(" proj=").Append(_flirRig.ProjectionFov.ToString("0.000"))
                    .Append(" feedMs=").Append(_feedFrameMs.ToString("0.00"))
                    .Append(" rate=").Append(_effectiveFeedRate.ToString("0"))
                    .Append(" adaptive=").Append(_adaptiveScale.ToString("0.00"))
                    .Append(" skip=").Append(_adaptiveSkipReason)
                    .Append('\n');
            }
            builder.Append("Gunfire: hooks=").Append(GunfireFlirVisuals.Installed)
                .Append(" guns=").Append(GunfireFlirVisuals.RegisteredGunCount)
                .Append(" tracers=").Append(GunfireFlirVisuals.RegisteredTracerCount)
                .Append(" swaps=").Append(GunfireFlirVisuals.TotalSwappedTracers)
                .Append('/').Append(GunfireFlirVisuals.TotalSwappedMuzzles)
                .Append('\n');
            builder.Append("Isolation: moved=")
                .Append(_isolation != null ? _isolation.MovedCount : 0)
                .Append(" feedHidden=")
                .Append(_isolation != null ? _isolation.FeedHiddenCount : 0)
                .Append(" protected=")
                .Append(_isolation != null ? _isolation.WeaponRendererCount : 0)
                .Append('\n');
            builder.Append("Depth: valid=").Append(_flirDepthValid)
                .Append(" verified=").Append(_depthVerified)
                .Append(" source=").Append(_depthCopySource)
                .Append('\n');
            builder.Append("Last report: ")
                .Append(string.IsNullOrEmpty(_lastReportPath)
                    ? "none"
                    : _lastReportPath);
            return builder.ToString();
        }
        private void SelectTesterTab(string tab)
        {
            if (string.IsNullOrEmpty(tab) ||
                string.Equals(tab, _testerConsoleTab, StringComparison.Ordinal))
            {
                return;
            }

            _testerConsoleTab = tab;
            _testerConsoleScroll = GetTesterScroll(tab);
        }

        private static string TesterTabTip(string tab)
        {
            switch (tab)
            {
                case "Overview":
                    return "At-a-glance session, performance, sensors, and report state.";
                case "Input / UI":
                    return "Settings hotkey, focused UI object, chat, cursor, and focus cleanup.";
                case "Scene":
                    return "Active scene, camera, render targets, and session state.";
                case "IR Glow":
                    return "Thermal source list and effect diagnostics.";
                case "Targets":
                    return "Target candidates, distance, and on-screen state.";
                case "FLIR / AE":
                    return "Auto exposure settings, state, and recent trace.";
                case "HUD":
                    return "HMD geometry and feed configuration.";
                case "Performance":
                    return "Frame time, 1% low, subsystem timings, and spike capture.";
                case "Render / RT":
                    return "FLIR, contour, and meter render targets.";
                case "Isolation":
                    return "Own-aircraft renderer isolation state.";
                case "Logs":
                    return "Filter, copy, and clear the tester log.";
                case "Report":
                    return "Export JSON, copy diagnostics, and run debug actions.";
                default:
                    return tab;
            }
        }

        private Vector2 GetTesterScroll(string tab)
        {
            Vector2 value;
            return _testerConsoleScrolls.TryGetValue(tab, out value)
                ? value
                : Vector2.zero;
        }

        private void SetTesterScroll(string tab, Vector2 value)
        {
            _testerConsoleScroll = value;
            if (!string.IsNullOrEmpty(tab))
            {
                _testerConsoleScrolls[tab] = value;
            }
        }

        private void LoadTesterConsoleRect()
        {
            _testerRectLoaded = true;
            float width = PlayerPrefs.GetFloat("STA.Tester.W", 1180f);
            float height = PlayerPrefs.GetFloat("STA.Tester.H", 760f);
            float x = PlayerPrefs.GetFloat("STA.Tester.X", 100f);
            float y = PlayerPrefs.GetFloat("STA.Tester.Y", 70f);
            _testerConsoleRect = new Rect(
                x,
                y,
                Mathf.Max(900f, width),
                Mathf.Max(560f, height));
        }

        private void SaveTesterConsoleRect()
        {
            PlayerPrefs.SetFloat("STA.Tester.X", _testerConsoleRect.x);
            PlayerPrefs.SetFloat("STA.Tester.Y", _testerConsoleRect.y);
            PlayerPrefs.SetFloat("STA.Tester.W", _testerConsoleRect.width);
            PlayerPrefs.SetFloat("STA.Tester.H", _testerConsoleRect.height);
            PlayerPrefs.Save();
        }

        private void EnsureTesterConsoleStyles()
        {
            if (_testerHeaderStyle != null)
            {
                return;
            }

            _testerHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                richText = false
            };
        }

        private void HandleTesterConsoleDrag(Rect titleRect)
        {
            Event current = Event.current;
            if (current == null)
            {
                return;
            }

            if (current.type == EventType.MouseDown &&
                current.button == 0 &&
                titleRect.Contains(current.mousePosition))
            {
                _testerConsoleDragging = true;
            }
            else if (current.type == EventType.MouseDrag &&
                     _testerConsoleDragging)
            {
                _testerConsoleRect.x += current.delta.x;
                _testerConsoleRect.y += current.delta.y;
                current.Use();
            }
            else if (current.type == EventType.MouseUp)
            {
                if (_testerConsoleDragging)
                {
                    _testerConsoleDragging = false;
                    SaveTesterConsoleRect();
                }
            }
        }

        private void HandleTesterConsoleResize(Rect rect)
        {
            Rect grip = new Rect(
                rect.xMax - 20f,
                rect.yMax - 20f,
                20f,
                20f);
            GUI.Label(grip, "//", StaUi.Small);
            Event current = Event.current;
            if (current == null)
            {
                return;
            }

            if (current.type == EventType.MouseDown &&
                current.button == 0 &&
                grip.Contains(current.mousePosition))
            {
                _testerConsoleResizing = true;
                current.Use();
            }
            else if (current.type == EventType.MouseDrag &&
                     _testerConsoleResizing)
            {
                _testerConsoleRect.width = Mathf.Clamp(
                    _testerConsoleRect.width + current.delta.x,
                    900f,
                    Mathf.Max(900f, Screen.width - 20f));
                _testerConsoleRect.height = Mathf.Clamp(
                    _testerConsoleRect.height + current.delta.y,
                    560f,
                    Mathf.Max(560f, Screen.height - 20f));
                current.Use();
            }
            else if (current.type == EventType.MouseUp &&
                     _testerConsoleResizing)
            {
                _testerConsoleResizing = false;
                SaveTesterConsoleRect();
                current.Use();
            }
        }

        private static bool IsTesterConsoleAllowed()
        {
            return GameManager.gameState == GameState.SinglePlayer;
        }

        private void ForceCloseTesterConsole()
        {
            if (_testerConsoleOpen)
            {
                SetTesterConsoleOpen(false);
            }
            if (_testerConsoleOpen)
            {
                FinalizeTesterConsoleClose();
            }
        }

        private void ToggleTesterConsole()
        {
            if (!IsTesterConsoleAllowed())
            {
                ShowNotification("TESTER CONSOLE: SINGLEPLAYER ONLY");
                return;
            }
            SetTesterConsoleOpen(!_testerConsoleOpen);
        }

        private void SetTesterConsoleOpen(bool open)
        {
            if (open)
            {
                if (!IsTesterConsoleAllowed())
                {
                    ShowNotification("TESTER CONSOLE: SINGLEPLAYER ONLY");
                    return;
                }
                if (_testerConsoleOpen && !_testerConsoleClosing)
                {
                    return;
                }

                _testerConsoleOpen = true;
                _testerConsoleClosing = false;
                _testerConsoleStatus = string.Empty;
                _testerConsoleOpenedAt = Time.unscaledTime;
                _testerConsoleDrawLogged = false;
                Logger.LogInfo("Debug Center opened.");
                RecordTesterLog("Debug Center opened.");
                if (!_testerRectLoaded)
                {
                    LoadTesterConsoleRect();
                }

                if (_settingsWindow != null && _settingsWindow.IsOpen)
                {
                    _settingsWindow.CloseImmediate();
                }

                if (_crosshairEditor != null && _crosshairEditor.IsOpen)
                {
                    _crosshairEditor.CloseImmediate();
                }

                if (!_testerConsoleCursorSaved)
                {
                    _testerPrevCursorVisible = Cursor.visible;
                    _testerPrevCursorLock = Cursor.lockState;
                    _testerConsoleCursorSaved = true;
                }

                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
                _testerAnimator?.Open();
                return;
            }

            if (!_testerConsoleOpen || _testerConsoleClosing)
            {
                return;
            }

            _testerConsoleClosing = true;
            _testerAnimator?.Close();
            if (_testerAnimator == null || _testerAnimator.IsClosed)
            {
                FinalizeTesterConsoleClose();
            }
        }

        private void FinalizeTesterConsoleClose()
        {
            if (!_testerConsoleOpen)
            {
                return;
            }

            _testerConsoleOpen = false;
            _testerConsoleClosing = false;
            if (_testerConsoleCursorSaved)
            {
                Cursor.visible = _testerPrevCursorVisible;
                Cursor.lockState = _testerPrevCursorLock;
                _testerConsoleCursorSaved = false;
            }

            SaveTesterConsoleRect();
        }


        private void DrawAutoExposureDebug()
        {
            if (!_autoExposureDebug.Value ||
                !_sessionActive ||
                GetEffectiveVisionMode() != SeeThroughMode.FLIR ||
                (_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen))
            {
                return;
            }

            if (Event.current != null &&
                Event.current.type != EventType.Repaint)
            {
                return;
            }

            if (_autoExposureDebugStyle == null)
            {
                _autoExposureDebugStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    richText = false
                };
            }

            float width = 1000f;
            float height = _flirMetering != null &&
                           _flirMetering.MeterTexture != null
                ? 126f
                : 48f;
            Rect panel = new Rect(
                12f,
                Screen.height - height - 12f,
                width,
                height);
            GUI.depth = -920;
            GUI.color = new Color(0.01f, 0.03f, 0.02f, 0.72f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;

            _autoExposureDebugStyle.normal.textColor =
                new Color(0.55f, 1f, 0.65f, 1f);
            GUI.Label(
                new Rect(
                    panel.x + 8f,
                    panel.y + 4f,
                    panel.width - 16f,
                    20f),
                "AUTO EXPOSURE: " + _autoExposureDebugInfo,
                _autoExposureDebugStyle);

            if (_flirMetering != null && _flirMetering.MeterTexture != null)
            {
                Rect meterRect = new Rect(
                    panel.x + 8f,
                    panel.y + 26f,
                    92f,
                    92f);
                GUI.color = Color.white;
                GUI.DrawTexture(
                    meterRect,
                    _flirMetering.MeterTexture,
                    ScaleMode.StretchToFill,
                    false);

                float inset = 0f;
                if (_autoExposureMeteringRegion.Value ==
                    AutoExposureMeteringRegion.Center50)
                {
                    inset = meterRect.width * 0.25f;
                }
                else if (_autoExposureMeteringRegion.Value ==
                         AutoExposureMeteringRegion.Spot25)
                {
                    inset = meterRect.width * 0.375f;
                }

                Rect regionRect = new Rect(
                    meterRect.x + inset,
                    meterRect.y + inset,
                    meterRect.width - inset * 2f,
                    meterRect.height - inset * 2f);
                GUI.color = new Color(1f, 1f, 1f, 0.9f);
                DrawRectOutline(regionRect, 1.5f);

                string error = _flirMetering.LastError;
                if (!string.IsNullOrEmpty(error))
                {
                    _autoExposureDebugStyle.normal.textColor =
                        new Color(1f, 0.45f, 0.35f, 1f);
                    GUI.Label(
                        new Rect(
                            panel.x + 108f,
                            panel.y + 96f,
                            panel.width - 120f,
                            20f),
                        "Meter: " + error,
                        _autoExposureDebugStyle);
                }
            }

            GUI.color = Color.white;
        }

        private void DrawRawFireDebugLegend()
        {
            if (_rawFireHeatDebug == null ||
                !_rawFireHeatDebug.Value ||
                !_sessionActive ||
                _currentMode != SeeThroughMode.FLIR ||
                (_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen))
            {
                return;
            }

            if (Event.current != null &&
                Event.current.type != EventType.Repaint)
            {
                return;
            }

            if (_rawFireDebugLegendStyle == null)
            {
                _rawFireDebugLegendStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    richText = false,
                    font = _uiBodyFont
                };
            }

            const string legend =
                "RAW FIRE DEBUG   R=fireCore (fire pixels)   " +
                "G=fireWarm (warm gate; terrain+fire=yellow)   " +
                "B=fireDetail (local contrast)";
            float width = Mathf.Min(
                Mathf.Max(420f, Screen.width * 0.62f),
                980f);
            Rect panel = new Rect(12f, 12f, width, 30f);
            GUI.depth = -930;
            GUI.color = new Color(0.01f, 0.03f, 0.02f, 0.78f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            _rawFireDebugLegendStyle.normal.textColor =
                new Color(0.92f, 0.96f, 0.92f, 1f);
            GUI.Label(
                new Rect(
                    panel.x + 8f,
                    panel.y + 4f,
                    panel.width - 16f,
                    22f),
                legend,
                _rawFireDebugLegendStyle);
            GUI.color = Color.white;
        }

        private void ApplyUiFonts()
        {
            Font body = _uiBodyFont;
            Font header = _uiHeaderFont != null ? _uiHeaderFont : body;
            Font hud = _hudFont != null ? _hudFont : body;
            if (_autoExposureDebugStyle != null)
            {
                _autoExposureDebugStyle.font = body;
            }
            if (_rawFireDebugLegendStyle != null)
            {
                _rawFireDebugLegendStyle.font = body;
            }
            if (_testerHeaderStyle != null)
            {
                _testerHeaderStyle.font = header;
            }
            if (_notificationStyle != null)
            {
                _notificationStyle.font = body;
            }
            if (_f1ButtonStyle != null)
            {
                _f1ButtonStyle.font = body;
            }
            if (!_uiFontsApplied)
            {
                StaUi.SetFonts(body, header, hud);
                _uiFontsApplied = true;
            }
        }

        private float GlowRadiusPxForUi()
        {
            float scale = Mathf.Max(1f, Screen.height) / 1080f;
            return Mathf.Max(1f, _symbologyGlowRadius.Value * scale * 0.5f);
        }

        private void OnGUI()
        {
            ApplyUiFonts();
            CrosshairEditor.UiFontScale = _uiFontScale.Value;
            CrosshairEditor.ThemeAccent = _uiAccentColor.Value;
            DrawZoomHud();
            DrawAutoExposureDebug();
            DrawRawFireDebugLegend();
            DrawTesterConsole();
            _crosshairEditor?.OnGUI();
            _settingsWindow?.OnGUI();

            if (!_showNotification.Value ||
                _notificationTimer <= 0f ||
                string.IsNullOrEmpty(_notificationText))
            {
                return;
            }

            int fontSize = Mathf.Max(14, Mathf.RoundToInt(Screen.height * 0.022f));
            if (_notificationStyle == null || _notificationStyleFontSize != fontSize)
            {
                _notificationStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = fontSize,
                    font = StaUi.BodyFont,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    richText = false
                };
                _notificationStyleFontSize = fontSize;
            }

            float alpha = Mathf.Clamp01(_notificationTimer / 0.4f);
            float width = Mathf.Min(Screen.width * 0.52f, 720f);
            float height = fontSize * 2.2f;
            Rect bar = new Rect(
                (Screen.width - width) * 0.5f,
                Screen.height * 0.08f,
                width,
                height);

            int previousDepth = GUI.depth;
            Color previousColor = GUI.color;
            Color previousContent = GUI.contentColor;
            try
            {
                GUI.depth = -1000;
                Color accent = _uiAccentColor.Value;
                if (accent.a <= 0.001f)
                {
                    accent = new Color(0.08f, 1f, 0.22f, 1f);
                }

                Color background = new Color(
                    Mathf.Lerp(0.015f, accent.r, 0.12f),
                    Mathf.Lerp(0.02f, accent.g, 0.12f),
                    Mathf.Lerp(0.02f, accent.b, 0.12f),
                    0.82f * alpha);
                GUI.color = background;
                GUI.DrawTexture(bar, Texture2D.whiteTexture);

                if (_symbologyGlowEnabled.Value &&
                    _symbologyGlowIntensity.Value > 0.001f)
                {
                    float glowSpread = Mathf.Max(
                        1.5f,
                        _symbologyGlowRadius.Value * 1.6f);
                    GUI.color = new Color(
                        accent.r,
                        accent.g,
                        accent.b,
                        0.16f * alpha *
                        Mathf.Clamp01(_symbologyGlowIntensity.Value * 3f));
                    GUI.DrawTexture(
                        new Rect(
                            bar.x - glowSpread,
                            bar.y - glowSpread,
                            bar.width + glowSpread * 2f,
                            bar.height + glowSpread * 2f),
                        Texture2D.whiteTexture);
                    GUI.color = background;
                    GUI.DrawTexture(bar, Texture2D.whiteTexture);
                }

                GUI.color = new Color(accent.r, accent.g, accent.b, alpha);
                GUI.DrawTexture(
                    new Rect(bar.x, bar.y + bar.height - 2f, bar.width, 2f),
                    Texture2D.whiteTexture);

                Color text = Color.Lerp(Color.white, accent, 0.25f);
                text.a = alpha;
                if (_symbologyGlowEnabled.Value &&
                    _symbologyGlowIntensity.Value > 0.001f)
                {
                    GUI.contentColor = new Color(
                        accent.r,
                        accent.g,
                        accent.b,
                        0.28f * alpha);
                    float textGlow = Mathf.Max(1f, GlowRadiusPxForUi() * 0.6f);
                    GUI.Label(
                        new Rect(bar.x - textGlow, bar.y, bar.width, bar.height),
                        _notificationText,
                        _notificationStyle);
                    GUI.Label(
                        new Rect(bar.x + textGlow, bar.y, bar.width, bar.height),
                        _notificationText,
                        _notificationStyle);
                    GUI.Label(
                        new Rect(bar.x, bar.y - textGlow, bar.width, bar.height),
                        _notificationText,
                        _notificationStyle);
                    GUI.Label(
                        new Rect(bar.x, bar.y + textGlow, bar.width, bar.height),
                        _notificationText,
                        _notificationStyle);
                }

                GUI.contentColor = text;
                GUI.Label(bar, _notificationText, _notificationStyle);
            }
            finally
            {
                GUI.depth = previousDepth;
                GUI.color = previousColor;
                GUI.contentColor = previousContent;
            }
        }

        private void OnDestroy()
        {
            _colorPreset.SettingChanged -= OnColorPresetChanged;
            _standardClarityPreset.SettingChanged -= OnStandardClarityChanged;
            _flirColor.SettingChanged -= OnColorSettingChanged;
            _hmdFrameColor.SettingChanged -= OnColorSettingChanged;
            _targetColor.SettingChanged -= OnColorSettingChanged;
            _targetContourColor.SettingChanged -= OnColorSettingChanged;
            _zoomHudColor.SettingChanged -= OnColorSettingChanged;
            _uiAccentColor.SettingChanged -= OnColorSettingChanged;
            _uiTextColor.SettingChanged -= OnColorSettingChanged;
            _uiWindowColor.SettingChanged -= OnColorSettingChanged;
            _uiFieldColor.SettingChanged -= OnColorSettingChanged;
            _uiSliderTrackColor.SettingChanged -= OnColorSettingChanged;
            _uiSliderThumbColor.SettingChanged -= OnColorSettingChanged;
            if (_hmdColorMaster != null)
            {
                _hmdColorMaster.SettingChanged -= OnHmdColorChanged;
                _hmdColorFollowsFrame.SettingChanged -= OnHmdColorChanged;
                _hmdColorFollowsZoom.SettingChanged -= OnHmdColorChanged;
                _hmdColorFollowsTarget.SettingChanged -= OnHmdColorChanged;
                _hmdColorFollowsContour.SettingChanged -= OnHmdColorChanged;
                _hmdColorFollowsFeed.SettingChanged -= OnHmdColorChanged;
                _hmdColorFollowsUi.SettingChanged -= OnHmdColorChanged;
            }
            _hmdHorizontalFov.SettingChanged -= OnHmdHorizontalFovChanged;
            _hmdVerticalFov.SettingChanged -= OnHmdVerticalFovChanged;
            _hmdAspectLock.SettingChanged -= OnHmdAspectLockChanged;
            _windowWidthPixels.SettingChanged -= OnHmdResolutionChanged;
            _windowHeightPixels.SettingChanged -= OnHmdResolutionChanged;
            _cockpitOverlay.SettingChanged -= OnCockpitOverlaySettingChanged;
            Config.ConfigReloaded -= OnConfigReloaded;
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
            RestoreFlirFog();
            if (_hmdBootSync != null)
            {
                _hmdBootSync.Dispose();
                _hmdBootSync = null;
            }
            DisposeAnchorMarker();

            StopFlirSession();
            ClearGroundCoolingGlobals();
            _flirMetering?.Dispose();
            _flirMetering = null;

            if (_meterMaterial != null)
            {
                UnityEngine.Object.Destroy(_meterMaterial);
                _meterMaterial = null;
            }

            RemovePanelCamera();

            if (_panelCameraObject != null)
            {
                UnityEngine.Object.Destroy(_panelCameraObject);
                _panelCameraObject = null;
                _panelCamera = null;
            }

            if (_settingsWindow != null)
            {
                _settingsWindow.CloseImmediate();
                _settingsWindow = null;
            }

            SetTesterConsoleOpen(false);

            if (_crosshairEditor != null)
            {
                _crosshairEditor.Dispose();
                _crosshairEditor = null;
            }

            if (_thermalGlow != null)
            {
                _thermalGlow.Reset();
                _thermalGlow = null;
            }

            if (_thermalMaskRenderer != null)
            {
                _thermalMaskRenderer.Dispose();
                _thermalMaskRenderer = null;
            }

            if (_explosionMaskRenderer != null)
            {
                _explosionMaskRenderer.Dispose();
                _explosionMaskRenderer = null;
            }

            _explosionDirector = null;

            if (_plumeRenderer != null)
            {
                _plumeRenderer.Dispose();
                _plumeRenderer = null;
            }


            ClearFireMaskGlobals();

            if (_targetContour != null)
            {
                _targetContour.Dispose();
                _targetContour = null;
            }

            if (_feedQuad != null)
            {
                _feedQuad.Dispose();
                _feedQuad = null;
            }

            GunfireFlirVisuals.Dispose();




            if (_flirRig != null)
            {
                _flirRig.Dispose();
                _flirRig = null;
            }

            try
            {
                AdvancedColorPicker.Dispose();
            }
            catch
            {
            }

            try
            {
                MaskDepthPrefill.DisposeStatic();
            }
            catch
            {
            }

            if (_depthCopyMaterial != null)
            {
                UnityEngine.Object.Destroy(_depthCopyMaterial);
                _depthCopyMaterial = null;
            }

            try
            {
                _depthCopyCommand.Dispose();
            }
            catch
            {
            }

            if (_bundle != null)
            {
                _bundle.Unload(false);
                _bundle = null;
            }
        }
    }
}
