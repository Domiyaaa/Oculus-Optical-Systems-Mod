using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using NuclearOption.MissionEditorScripts;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SeeThroughAirframe
{
    [BepInPlugin(Guid, Name, Version)]
    public sealed class SeeThroughAirframePlugin : BaseUnityPlugin
    {
        public const string Guid = "com.yaeger.seethroughairframe";
        public const string Name = "See-Through Airframe";
#if STA_VULKAN
        public const string Version = "6.7.0";
        public const string BuildLabel = "6.7.0-beta.8 Vulkan";
        public const bool IsVulkanBuild = true;
#else
        public const string Version = "6.7.0";
        public const string BuildLabel = "6.7.0-beta.8";
        public const bool IsVulkanBuild = false;
#endif

        private const string FactoryDayPresetBase64 =
            "eyJBdXRvRXhwb3N1cmUiOnRydWUsIkF1dG9FeHBvc3VyZUJyaWdodG5lc3NUYXJnZXQiOjAuMzQ5OTk5OTk0MDM5NTM1NSwiQXV0b0V4cG9zdXJlU3BlZWQiOjIuNSwiQXV0b0V4cG9zdXJlTWV0ZXJpbmciOjAsIkF1dG9FeHBvc3VyZUJsYWNrU2t5TW9kZSI6MCwiQXV0b0V4cG9zdXJlQmxhY2tTa3lUcmltIjowLjMwMDAwMDAxMTkyMDkyODk4LCJBdXRvRXhwb3N1cmVEZWFkYmFuZCI6MC4wNTAwMDAwMDA3NDUwNTgwNiwiQXV0b0V4cG9zdXJlVXBkYXRlUmF0ZSI6MC40MDAwMDAwMDU5NjA0NjQ1LCJFeHBvc3VyZUNvbXBlbnNhdGlvbiI6MC4wLCJBdXRvRXhwb3N1cmVHYWluIjoxLjAsIkZsaXJJbnRlbnNpdHkiOjEuMTQ5OTk5OTc2MTU4MTQyLCJGbGlyR2FpbiI6MS42NTk5OTk5NjY2MjEzOTksIkZsaXJDb250cmFzdCI6MS4zODIwNDQxOTYxMjg4NDUzLCJGbGlyQnJpZ2h0bmVzcyI6LTAuMDA1NTI0ODYyNTU3NjQ5NjEyLCJGbGlyR2FtbWEiOjAuNDA0MDAwMDE0MDY2Njk2MTksIkZsaXJCbGFja0xldmVsIjowLjA0NTAwMDAwMTc4ODEzOTM0LCJGbGlyTm9pc2UiOjAuMDY3Njc5NTYxNjc0NTk0ODgsIkZsaXJTY2FubGluZXMiOjAuMDY3MDAwMDAxNjY4OTMwMDYsIk5vaXNlUmVkdWN0aW9uIjowLjM0OTk5OTk5NDAzOTUzNTUsIkhtZE9wYWNpdHkiOjAuODAwMDAwMDExOTIwOTI5LCJGbGlyUG9sYXJpdHkiOjEsIkZsaXJDb2xvclIiOjAuOTQ5MDE5NjEwODgxODA1NCwiRmxpckNvbG9yRyI6MC45NDkwMTk2MTA4ODE4MDU0LCJGbGlyQ29sb3JCIjowLjk0OTAxOTYxMDg4MTgwNTQsIkZsaXJDb2xvckEiOjEuMH0=";

        private const string FactoryNightPresetBase64 =
            "eyJBdXRvRXhwb3N1cmUiOnRydWUsIkF1dG9FeHBvc3VyZUJyaWdodG5lc3NUYXJnZXQiOjAuMzQ5OTk5OTk0MDM5NTM1NSwiQXV0b0V4cG9zdXJlU3BlZWQiOjIuNSwiQXV0b0V4cG9zdXJlTWV0ZXJpbmciOjAsIkF1dG9FeHBvc3VyZUJsYWNrU2t5TW9kZSI6MCwiQXV0b0V4cG9zdXJlQmxhY2tTa3lUcmltIjowLjMwMDAwMDAxMTkyMDkyODk4LCJBdXRvRXhwb3N1cmVEZWFkYmFuZCI6MC4wNTAwMDAwMDA3NDUwNTgwNiwiQXV0b0V4cG9zdXJlVXBkYXRlUmF0ZSI6MC40MDAwMDAwMDU5NjA0NjQ1LCJFeHBvc3VyZUNvbXBlbnNhdGlvbiI6MC4wLCJBdXRvRXhwb3N1cmVHYWluIjoxLjAsIkZsaXJJbnRlbnNpdHkiOjEuMTQ5OTk5OTc2MTU4MTQyLCJGbGlyR2FpbiI6MS42NTk5OTk5NjY2MjEzOTksIkZsaXJDb250cmFzdCI6MS4zODIwNDQxOTYxMjg4NDUzLCJGbGlyQnJpZ2h0bmVzcyI6LTAuMDA1NTI0ODYyNTU3NjQ5NjEyLCJGbGlyR2FtbWEiOjAuNDA0MDAwMDE0MDY2Njk2MTksIkZsaXJCbGFja0xldmVsIjowLjA0NTAwMDAwMTc4ODEzOTM0LCJGbGlyTm9pc2UiOjAuMDY3Njc5NTYxNjc0NTk0ODgsIkZsaXJTY2FubGluZXMiOjAuMDY3MDAwMDAxNjY4OTMwMDYsIk5vaXNlUmVkdWN0aW9uIjowLjM0OTk5OTk5NDAzOTUzNTUsIkhtZE9wYWNpdHkiOjAuODAwMDAwMDExOTIwOTI5LCJGbGlyUG9sYXJpdHkiOjAsIkZsaXJDb2xvclIiOjAuOTQ5MDE5NjEwODgxODA1NCwiRmxpckNvbG9yRyI6MC45NDkwMTk2MTA4ODE4MDU0LCJGbGlyQ29sb3JCIjowLjk0OTAxOTYxMDg4MTgwNTQsIkZsaXJDb2xvckEiOjEuMH0=";

        private const float WindowPadding = 0.10f;
        private const float IsolationRefreshInterval = 15f;
        private const int GimbalAtlasColumns = 9;
        private const int PixelAtlasRows = 3;
        private const int GimbalAtlasRows = 4;
        private const string SmoothGimbalCharacters = "0123456789+-°NVLRAZEMTD/ IS";
        private const string PodAircraftPlaceholder = "Select aircraft...";

        private static readonly string[][] TesterTabGroups =
        {
            new[] { "Overview", "Input / UI", "Scene" },
            new[] { "Targets", "Pod", "FLIR / AE", "Turrets", "HUD" },
            new[] { "Performance", "Feed / Zoom", "Render / RT", "Isolation" },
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

        private static readonly FieldInfo CombatHudMarkersField =
            typeof(CombatHUD).GetField(
                "markers",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);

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

        private bool UseSmoothGimbalText =>
            _turretGimbalTextStyle.Value == GimbalTextStyle.Smooth &&
            _gimbalFontAtlas != null;

        private ConfigEntry<SeeThroughMode> _mode;
        private ConfigEntry<KeyboardShortcut> _toggleKey;
        private ConfigEntry<KeyboardShortcut> _resetColorsKey;
        private ConfigEntry<KeyboardShortcut> _settingsKey;
        private ConfigEntry<MenuMode> _menuMode;
        private ConfigEntry<bool> _menuModeMigrated;
        private ConfigEntry<bool> _f1QuickActionsEntry;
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
        private ConfigEntry<float> _startupPixelSoftness;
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
        private ConfigEntry<bool> _startupReplayMigrated;
        private ConfigEntry<StartupState> _startupState;
        private ConfigEntry<bool> _startupSplashEnabled;
        private ConfigEntry<float> _startupSplashScale;
        private ConfigEntry<float> _startupSplashFade;
        private ConfigEntry<float> _startupSplashOpacity;
        private ConfigEntry<bool> _startupSfxEnabled;
        private ConfigEntry<string> _startupSfxPath;
        private ConfigEntry<float> _startupSfxTrim;
        private ConfigEntry<StartupSfxFadeMode> _startupSfxFadeMode;
        private StartupSfxPlayer _startupSfx;
        private StartupSfxFadeMode _activeStartupSfxFadeMode =
            StartupSfxFadeMode.FadeWithAnimation;
        private ConfigEntry<bool> _showNotification;
        private ConfigEntry<bool> _logRendererReport;

        private ConfigEntry<bool> _enableFlirTint;
        private ConfigEntry<FlirPolarity> _flirPolarity;
        private ConfigEntry<Color> _flirColor;
        private ConfigEntry<float> _flirIntensity;
        private ConfigEntry<bool> _irSilhouetteEnabled;
        private ConfigEntry<float> _irSilhouetteOpacity;
        private ConfigEntry<float> _irSilhouetteMaxRange;
        private ConfigEntry<bool> _irSilhouetteBuildings;
        private ConfigEntry<TargetContourScope> _irSilhouetteScope;
        private ConfigEntry<bool> _irSilhouetteActiveLod;
        private ConfigEntry<bool> _targetMaskRequireLos;
        private ConfigEntry<bool> _irMaskPreview;
        private ConfigEntry<bool> _irMaskFlipY;
        private ConfigEntry<bool> _hotEffects;
        private ConfigEntry<float> _effectFadeOut;
        private ConfigEntry<bool> _effectMaskDamageSmoke;
        private ConfigEntry<float> _effectMaskMaxHeatBlurSize;
        private ConfigEntry<float> _flirGain;
        private ConfigEntry<float> _flirContrast;
        private ConfigEntry<float> _flirBrightness;
        private ConfigEntry<float> _flirGamma;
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
        private ConfigEntry<float> _lightAmpNightBoost;
        private ConfigEntry<Color> _lightAmpColor;
        private ConfigEntry<float> _exposureCompensation;
        private ConfigEntry<bool> _autoExposure;
        private ConfigEntry<float> _autoExposureBrightnessTarget;
        private ConfigEntry<float> _autoExposureSpeed;
        private ConfigEntry<float> _autoExposureGain;
        private ConfigEntry<float> _autoExposureUpdateRate;
        private ConfigEntry<AutoExposureMetering> _autoExposureMetering;
        private ConfigEntry<AutoExposureMeteringRegion> _autoExposureMeteringRegion;
        private ConfigEntry<bool> _autoExposureDebug;
        private ConfigEntry<float> _autoExposureBlackSkyTrim;
        private ConfigEntry<float> _autoExposureDeadband;
        private ConfigEntry<bool> _exposureDefaultsMigrated;
        private ConfigEntry<KeyboardShortcut> _testerConsoleKey;
        private ConfigEntry<float> _contourMaskUpdateRate;
        private ConfigEntry<float> _targetOutlineUpdateRate;
        private ConfigEntry<float> _hmdCrosshairUpdateIntervalMs;

        private ConfigEntry<bool> _showHmdFrame;
        private ConfigEntry<Color> _hmdFrameColor;
        private ConfigEntry<float> _hmdFrameBrightness;
        private ConfigEntry<float> _hmdGlowBrightness;
        private ConfigEntry<float> _hmdFrameOpacity;
        private ConfigEntry<float> _hmdOpacity;
        private ConfigEntry<float> _hmdFeedOpacity;
        private ConfigEntry<float> _hmdBorderWidth;
        private ConfigEntry<float> _hmdGlowWidth;
        private ConfigEntry<float> _hmdShadowWidth;
        private ConfigEntry<float> _hmdShadowOpacity;

        private ConfigEntry<float> _windowWidth;
        private ConfigEntry<float> _windowHeight;
        private ConfigEntry<float> _windowOffsetX;
        private ConfigEntry<float> _windowOffsetY;
        private ConfigEntry<int> _windowWidthPixels;
        private ConfigEntry<int> _windowHeightPixels;
        private ConfigEntry<float> _hmdFastFeedCoverage;
        private ConfigEntry<float> _windowOffsetXPixels;
        private ConfigEntry<float> _windowOffsetYPixels;
        private ConfigEntry<float> _hmdHorizontalFov;
        private ConfigEntry<float> _hmdVerticalFov;
        private ConfigEntry<bool> _hmdAspectLock;
        private ConfigEntry<bool> _hmdFovMigrated;
        private ConfigEntry<bool> _hmdFovMigrationRepaired;
        private ConfigEntry<int> _hmdFovMigrationRevision;
        private ConfigEntry<bool> _windowPixelsMigrated;
        private ConfigEntry<bool> _zoomCornerMigrated;
        private ConfigEntry<bool> _standardClarityMigrated;
        private ConfigEntry<bool> _windowPixelRepairDone;
        private ConfigEntry<bool> _adaptiveFpsDefaultMigrated;
        private ConfigEntry<bool> _lightAmpFullColorMigrated;
        private ConfigEntry<bool> _lightAmpNightDefaultsMigrated;
        private ConfigEntry<bool> _lightAmpDaylightMigrated;
        private ConfigEntry<float> _feedUpdateRate;
        private ConfigEntry<bool> _adaptiveFeedRate;
        private ConfigEntry<bool> _feedPerformanceMode;
        private float _nextFeedRender;
        private float _adaptiveFeedFrameMs = 16.7f;
        private float _effectiveFeedRate = 60f;
#if STA_VULKAN
        private ConfigEntry<bool> _vulkanPerformanceApplied;
        private ConfigEntry<int> _vulkanPerformanceRevision;
#endif
        private ConfigEntry<float> _cornerRadius;
        private ConfigEntry<float> _feather;
        private ConfigEntry<CockpitOverlayMode> _cockpitOverlay;
        private ConfigEntry<float> _feedPlaneDistance;

        private ConfigEntry<ColorPreset> _colorPreset;

        private ConfigEntry<KeyboardShortcut> _zoomInKey;
        private ConfigEntry<KeyboardShortcut> _zoomOutKey;
        private ConfigEntry<KeyboardShortcut> _zoomResetKey;
        private ConfigEntry<float> _standardMaxZoom;
        private ConfigEntry<float> _podMaxZoom;
        private ConfigEntry<string> _podAircraftTokens;
        private ConfigEntry<string> _addPodAircraft;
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
        private ConfigEntry<float> _standardPixelSoftness;
        private ConfigEntry<bool> _podDigitalZoomPixelation;
        private ConfigEntry<float> _podMaxZoomPixelScale;
        private ConfigEntry<float> _podPixelationStartZoom;
        private ConfigEntry<float> _podPixelSoftness;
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

        private ConfigEntry<KeyboardShortcut> _podToggleKey;
        private ConfigEntry<KeyboardShortcut> _podSubmodeKey;
        private ConfigEntry<KeyboardShortcut> _podTargetCycleKey;
        private ConfigEntry<KeyboardShortcut> _podLineCycleKey;
        private ConfigEntry<KeyboardShortcut> _podResetViewKey;
        private ConfigEntry<PodSubmode> _podDefaultSubmode;
        private ConfigEntry<bool> _podAutoEnableFlir;
        private ConfigEntry<bool> _podRestoreVisionMode;
        private ConfigEntry<bool> _podHideGameTurretHud;
        private ConfigEntry<bool> _podKeepNightVision;
        private ConfigEntry<bool> _podLockCockpitFov;
        private ConfigEntry<PodHmdPlacement> _podHmdPlacement;
        private ConfigEntry<float> _podPanelSize;
        private ConfigEntry<float> _podPanelMaxWidth;
        private ConfigEntry<float> _podHmdMargin;
        private ConfigEntry<int> _podFeedWidthPixels;
        private ConfigEntry<int> _podFeedHeightPixels;
        private ConfigEntry<float> _podOffsetXPixels;
        private ConfigEntry<float> _podOffsetYPixels;
        private ConfigEntry<float> _podMinFov;
        private ConfigEntry<float> _podTgpMaxZoom;
        private ConfigEntry<float> _podSlewRate;
        private ConfigEntry<float> _podSlewSmoothing;
        private ConfigEntry<float> _podTrackResponse;
        private ConfigEntry<float> _podTrackLead;
        private ConfigEntry<bool> _podAutoAcquire;
        private ConfigEntry<float> _podAutoAcquireRange;
        private ConfigEntry<bool> _podAutoAcquireRequiresContact;
        private ConfigEntry<PodHudColorPreset> _podHudColorPreset;
        private ConfigEntry<Color> _podHudColor;
        private ConfigEntry<float> _podHudOpacity;
        private ConfigEntry<float> _podHudScale;
        private ConfigEntry<PodUnits> _podHudUnits;
        private ConfigEntry<PodHudFontStyle> _podHudFontStyle;
        private ConfigEntry<PodHudBoxStyle> _podHudBoxStyle;
        private ConfigEntry<bool> _podHudTextShadow;
        private ConfigEntry<float> _podHudBoxOpacity;
        private ConfigEntry<Color> _podHudBoxColor;
        private ConfigEntry<float> _podHudBoxPadding;
        private ConfigEntry<bool> _podHudBoxBorder;
        private ConfigEntry<PodHudLineMode> _podHudLineMode;
        private ConfigEntry<float> _podHudLineThickness;
        private ConfigEntry<float> _podHudLineOpacity;
        private ConfigEntry<bool> _podHudFixedSymbology;
        private ConfigEntry<PodTdCursorStyle> _podTdCursorStyle;
        private ConfigEntry<float> _podTdCursorScale;
        private ConfigEntry<float> _podTdGateSize;
        private ConfigEntry<float> _podTdCornerLength;
        private ConfigEntry<float> _podTdGap;
        private ConfigEntry<float> _podTdLineThickness;
        private ConfigEntry<float> _podTdDotSize;
        private ConfigEntry<float> _podTdOpacity;
        private ConfigEntry<float> _podTdSecondaryScale;
        private ConfigEntry<bool> _podTdShowGate;
        private ConfigEntry<bool> _podTdShowCornerTicks;
        private ConfigEntry<bool> _podTdShowCrosshair;
        private ConfigEntry<bool> _podTdShowCenterDot;
        private ConfigEntry<bool> _podTdShowLabel;
        private ConfigEntry<bool> _podTdShowLockState;
        private ConfigEntry<bool> _podTdShowRange;
        private ConfigEntry<bool> _podTdShowBearing;
        private ConfigEntry<bool> _podTdShowClass;
        private ConfigEntry<bool> _podTdShowSecondaryLabels;
        private ConfigEntry<Color> _podTdLostColor;
        private ConfigEntry<bool> _podTdCursorMigrated;
        private ConfigEntry<float> _podOverlayRange;
        private ConfigEntry<bool> _podTdContourOverlay;
        private ConfigEntry<bool> _podHudBoxStyleMigrated;
        private ConfigEntry<bool> _podHudColorPresetInitialized;
        private ConfigEntry<bool> _podEdgeCuesMigrated;
        private ConfigEntry<bool> _pod425DefaultsMigrated;
        private ConfigEntry<bool> _podShowReticle;
        private ConfigEntry<bool> _podShowFpm;
        private ConfigEntry<bool> _podShowWaterline;
        private ConfigEntry<bool> _podShowHeading;
        private ConfigEntry<bool> _podShowBankScale;
        private ConfigEntry<bool> _podShowWptSymbol;
        private ConfigEntry<bool> _podShowEdgeCues;
        private ConfigEntry<bool> _podShowSteering;
        private ConfigEntry<bool> _podShowZoom;
        private ConfigEntry<bool> _podShowSubmode;
        private ConfigEntry<bool> _podShowFlight;
        private ConfigEntry<bool> _podShowNavigation;
        private ConfigEntry<bool> _podShowTarget;
        private ConfigEntry<bool> _podShowTrackMode;
        private ConfigEntry<bool> _podShowLaser;
        private ConfigEntry<bool> _podShowAg;
        private ConfigEntry<bool> _podShowSensor;
        private ConfigEntry<bool> _podShowTargetList;
        private ConfigEntry<int> _podTargetListMax;
        private ConfigEntry<string> _podLaserCode;
        private ConfigEntry<float> _podAimpointOffsetRight;
        private ConfigEntry<float> _podAimpointOffsetUp;
        private ConfigEntry<TargetContourScope> _podContourScope;

        private ConfigEntry<bool> _odsEnabled;
        private ConfigEntry<OdsSide> _odsSide;
        private ConfigEntry<OdsVerticalPlacement> _odsVerticalPlacement;
        private ConfigEntry<float> _odsScale;
        private ConfigEntry<bool> _odsCompact;
        private ConfigEntry<float> _odsWidthFraction;
        private ConfigEntry<float> _odsHeightFraction;
        private ConfigEntry<float> _odsOverlap;
        private ConfigEntry<float> _odsOpacity;
        private ConfigEntry<float> _odsIdleDim;
        private ConfigEntry<float> _odsBackgroundOpacity;
        private ConfigEntry<float> _odsLineThickness;
        private ConfigEntry<float> _odsFontScale;
        private ConfigEntry<float> _odsCornerRadius;
        private ConfigEntry<float> _odsRangeKm;
        private ConfigEntry<bool> _odsColorFollowsPodHud;
        private ConfigEntry<bool> _odsShowLabel;
        private ConfigEntry<bool> _odsShowHeading;
        private ConfigEntry<bool> _odsShowRingLabels;
        private ConfigEntry<bool> _odsShowMissileLines;
        private ConfigEntry<bool> _odsShowOwnShip;
        private ConfigEntry<bool> _odsShowRangeLabels;
        private ConfigEntry<int> _odsMaxContacts;
        private ConfigEntry<bool> _odsAlertFlash;
        private ConfigEntry<float> _odsAlertFlashRate;
        private ConfigEntry<Color> _odsRingColor;
        private ConfigEntry<Color> _odsHeadingColor;
        private ConfigEntry<Color> _odsMissileColor;
        private ConfigEntry<Color> _odsAlertColor;
        private ConfigEntry<bool> _odsDefaultsMigrated;

        private ConfigEntry<Color> _uiAccentColor;
        private ConfigEntry<Color> _uiTextColor;
        private ConfigEntry<Color> _uiWindowColor;
        private ConfigEntry<Color> _uiFieldColor;
        private ConfigEntry<Color> _uiSliderTrackColor;
        private ConfigEntry<Color> _uiSliderThumbColor;
        private ConfigEntry<float> _uiFontScale;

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
        private ConfigEntry<bool> _targetRequireLineOfSight;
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
        private ConfigEntry<int> _targetMarkerDefaultRevision;
        private ConfigEntry<TargetContourScope> _targetContourScope;
        private ConfigEntry<bool> _targetContourOverlay;
        private ConfigEntry<Color> _targetContourColor;
        private ConfigEntry<float> _targetContourThickness;
        private ConfigEntry<float> _targetContourOpacity;
        private ConfigEntry<bool> _targetContourMaskFlipY;
        private ConfigEntry<float> _targetContourSmoothing;
        private ConfigEntry<bool> _targetContourKeepPrevious;
        private ConfigEntry<int> _targetContourMaxTargets;
        private ConfigEntry<float> _targetContourResolutionScale;

        private ConfigEntry<float> _digitalZoomBlur;
        private ConfigEntry<bool> _nukeEffectsEnabled;
        private ConfigEntry<float> _nukeYieldThreshold;
        private ConfigEntry<float> _nukeDistortionStrength;
        private ConfigEntry<float> _nukeDistortionDuration;
        private ConfigEntry<float> _nukeFadeOut;
        private ConfigEntry<float> _nukeDistortionFrequency;
        private ConfigEntry<float> _nukeDistortionPixelSize;
        private ConfigEntry<bool> _nukeDeadPixels;
        private ConfigEntry<float> _nukeDeadPixelCount;
        private ConfigEntry<float> _nukeDeadPixelDensity;
        private ConfigEntry<float> _nukeDeadPixelSize;
        private ConfigEntry<DeadPixelStyle> _nukeDeadPixelStyle;
        private ConfigEntry<Color> _nukeDeadPixelColor;
        private ConfigEntry<int> _nukeDefaultsRevision;

        private ConfigEntry<bool> _turretGimbalEnabled;
        private ConfigEntry<GimbalDisplayStyle> _turretGimbalDisplayStyle;
        private ConfigEntry<ZoomHudCorner> _planViewCorner;
        private ConfigEntry<float> _planViewSize;
        private ConfigEntry<float> _planViewMargin;
        private ConfigEntry<float> _planViewOpacity;
        private ConfigEntry<float> _planViewBackgroundOpacity;
        private ConfigEntry<bool> _planViewShowLabels;
        private ConfigEntry<bool> _planViewForwardTick;
        private ConfigEntry<string> _turretGimbalAircraftTokens;
        private ConfigEntry<string> _addTurretGimbalAircraft;
        private ConfigEntry<bool> _turretGimbalShowDoorGunners;
        private ConfigEntry<GimbalTextStyle> _turretGimbalTextStyle;
        private ConfigEntry<Color> _turretGimbalTextColor;
        private ConfigEntry<float> _turretGimbalBoxWidth;
        private ConfigEntry<float> _turretGimbalBoxHeight;
        private ConfigEntry<float> _turretGimbalMarginX;
        private ConfigEntry<float> _turretGimbalMarginY;
        private ConfigEntry<float> _turretGimbalOpacity;
        private ConfigEntry<float> _turretGimbalLineThickness;
        private ConfigEntry<float> _turretGimbalAimMarkerSize;
        private ConfigEntry<float> _turretGimbalGlyphHeight;
        private ConfigEntry<float> _turretGimbalBackgroundOpacity;
        private ConfigEntry<bool> _turretGimbalShowLabels;
        private ConfigEntry<bool> _turretGimbalShowAngles;
        private ConfigEntry<bool> _turretGimbalShowLimits;
        private ConfigEntry<bool> _turretGimbalShowLimitTicks;
        private ConfigEntry<bool> _turretGimbalShowGaugeFill;
        private ConfigEntry<DualGunnerLayout> _turretGimbalDualGunnerLayout;
        private ConfigEntry<Color> _turretGimbalPrimaryColor;
        private ConfigEntry<Color> _turretGimbalSecondaryColor;
        private ConfigEntry<Color> _turretGimbalPixelTextColor;
        private ConfigEntry<bool> _turretGimbalLimitsWarning;
        private ConfigEntry<Color> _turretGimbalLimitsWarningColor;
        private ConfigEntry<LimitsWarningPosition> _turretGimbalLimitsWarningPosition;
        private ConfigEntry<float> _turretGimbalLimitsOffsetX;
        private ConfigEntry<float> _turretGimbalLimitsOffsetY;
        private ConfigEntry<bool> _turretGimbalLimitsFlash;
        private ConfigEntry<float> _turretGimbalLimitsFlashRate;
        private ConfigEntry<float> _turretGimbalLimitsTextSize;
        private ConfigEntry<float> _turretGimbalLimitsThreshold;
        private ConfigEntry<bool> _turretGimbalAimDiagnostics;
        private ConfigEntry<float> _turretGimbalAimErrorThreshold;
        private ConfigEntry<float> _turretGimbalAimStallSpeed;
        private ConfigEntry<Color> _turretGimbalCoincidenceColor;

        private ConfigEntry<bool> _hideOwnWeapons;
        private ConfigEntry<bool> _showPerformanceStats;

        private ConfigEntry<bool> _arCanopyEnabled;
        private ConfigEntry<bool> _arCanopyHudOverlay;
        private ConfigEntry<bool> _referenceHudEnabled;
        private ConfigEntry<ReferenceHudStyle> _referenceHudStyle;
        private ConfigEntry<ReferenceHudFontMode> _referenceHudFont;
        private ConfigEntry<ReferenceHudDensity> _referenceHudDensity;
        private ConfigEntry<float> _referenceHudScale;
        private ConfigEntry<float> _referenceHudOpacity;
        private ConfigEntry<Color> _referenceHudColor;
        private ConfigEntry<float> _referenceHudOffsetX;
        private ConfigEntry<float> _referenceHudOffsetY;
        private ConfigEntry<float> _referenceHudPixelScale;
        private ConfigEntry<string> _referenceHudStyleOverrides;
        private ConfigEntry<CoffinApertureDistanceMode> _arCanopyFeedDistanceMode;
        private ConfigEntry<float> _arCanopyFeedDistance;
        private ConfigEntry<float> _arCanopyFeedOverscan;
        private ConfigEntry<bool> _arCanopyFullResolutionFeed;
        private ConfigEntry<float> _arCanopyFeedResolutionScale;
        private ConfigEntry<float> _coffinHudOpacity;
        private ConfigEntry<float> _coffinHudScale;
        private ConfigEntry<float> _coffinHudGaugeSize;
        private ConfigEntry<float> _coffinHudSpacing;
        private ConfigEntry<Color> _coffinHudColor;
        private ConfigEntry<bool> _coffinShowSpeedGauge;
        private ConfigEntry<bool> _coffinShowAltitudeGauge;
        private ConfigEntry<bool> _coffinIasBuffet;
        private ConfigEntry<float> _coffinIasBuffetStrength;
        private ConfigEntry<bool> _coffinGunSight;
        private ConfigEntry<bool> _coffinNotchIndicator;
        private ConfigEntry<bool> _coffinOdsNotch;
        private ConfigEntry<bool> _coffinShowTargets;
        private ConfigEntry<bool> _coffinIncludeFriendly;
        private ConfigEntry<float> _coffinMarkerMaxRange;
        private ConfigEntry<int> _coffinMaxTargets;
        private ConfigEntry<int> _coffinMaxAirMarkers;
        private ConfigEntry<int> _coffinMaxGroundMarkers;
        private ConfigEntry<int> _coffinMaxFriendlyMarkers;
        private ConfigEntry<bool> _coffinShowNez;
        private ConfigEntry<bool> _coffinShowShoot;
        private ConfigEntry<float> _coffinNezFraction;
        private ConfigEntry<float> _coffinNezMaxMultiplier;
        private ConfigEntry<float> _coffinNezMinRange;
        private ConfigEntry<float> _coffinNezTapeHeight;
        private ConfigEntry<float> _coffinShootFlashRate;
        private ConfigEntry<float> _coffinGunShootAngle;
        private ConfigEntry<Color> _coffinShootColor;
        private ConfigEntry<Color> _coffinNezColor;
        private ConfigEntry<bool> _coffinOdsEnabled;
        private ConfigEntry<float> _coffinOdsScale;
        private ConfigEntry<float> _coffinOdsGaugeGap;
        private ConfigEntry<OdsSide> _coffinOdsSide;
        private ConfigEntry<OdsVerticalPlacement> _coffinOdsVerticalPlacement;
        private ConfigEntry<float> _coffinOdsOpacity;
        private CoffinHudRenderer _coffinHud;
        private ReferenceHudRenderer _referenceHud;
        private ReferenceHudSuppression _referenceHudSuppression;
        private HudTargetContactSource _hudContacts;
        private CoffinHitmarkerTracker _coffinHitmarkers;
        private CoffinNotchTracker _coffinNotches;
        private Aircraft _coffinApertureAircraft;
        private Aircraft _coffinApertureRenderersAircraft;
        private float _coffinApertureCockpitRadius = 3f;
        private float _coffinApertureEffectiveDistance = 3f;
        private float _nextCoffinApertureRadiusTime;
        private readonly List<Renderer> _coffinApertureRenderers =
            new List<Renderer>();
        private readonly List<OdsNotchCue> _odsNotchCues =
            new List<OdsNotchCue>();
        private readonly CoffinMarkerSettings _coffinMarkerSettings =
            new CoffinMarkerSettings();
        private readonly CoffinGunPipSettings _coffinGunPipSettings =
            new CoffinGunPipSettings();
        private float _coffinHudDrawMs;
        private bool _arCanopyActive;
        private Aircraft _arCanopyAircraft;

        private AssetBundle _bundle;
        private Shader _feedShader;
        private Shader _targetMaskShader;
        private Shader _canopyDeadPixelShader;
        private Shader _effectMaskShader;

        private TargetMaskRenderer _targetMask;
        private readonly List<Unit> _targetMaskSilhouetteUnits =
            new List<Unit>();
        private readonly List<Unit> _targetMaskContourUnits =
            new List<Unit>();
        private readonly List<Unit> _targetMaskSources = new List<Unit>();
        private readonly HashSet<int> _targetMaskSeen = new HashSet<int>();
        private const float TargetMaskHoldSeconds = 0.5f;
        private const float TargetMaskLosHoldSeconds = 0.3f;

        private sealed class TargetMaskHoldEntry
        {
            public Unit Unit;
            public float Expires;
        }

        private enum TargetMaskLosHitKind
        {
            None = 0,
            Terrain = 1,
            OwnAircraft = 2,
            Other = 3,
            Target = 4
        }

        private struct TargetMaskLosCacheEntry
        {
            public bool Visible;
            public float Expires;
            public TargetMaskLosHitKind HitKind;
        }

        private readonly Dictionary<int, TargetMaskHoldEntry>
            _targetMaskSilhouetteHold =
                new Dictionary<int, TargetMaskHoldEntry>();
        private readonly Dictionary<int, TargetMaskHoldEntry>
            _targetMaskContourHold =
                new Dictionary<int, TargetMaskHoldEntry>();
        private readonly Dictionary<int, TargetMaskLosCacheEntry>
            _targetMaskLosCache =
                new Dictionary<int, TargetMaskLosCacheEntry>();
        private readonly List<int> _targetMaskHoldRemovals = new List<int>();
        private readonly List<int> _targetMaskLosRemovals = new List<int>();
        private int _targetMaskHeldCount;
        private float _nextTargetMaskUpdate;
        private float _targetMaskLastCollectTime;
        private float _targetMaskLastRenderTime;
        private int _targetMaskSilhouetteDrawn;
        private int _targetMaskContourDrawn;
        private int _targetMaskMapVisibleCount;
        private int _targetMaskLosRejectedCount;
        private int _targetMaskLosTerrainCount;
        private int _targetMaskLosOwnAircraftCount;
        private int _targetMaskLosOtherCount;
        private Aircraft _targetOutlineAircraft;

        private FlirFeedQuad _feedQuad;
        private FlirCameraRig _flirRig;
        private ThermalEffectMask _thermalEffectMask;
        private OwnAircraftIsolation _isolation;
        private TargetOutlineTracker _outlineTracker;
        private TurretGimbalTracker _turretGimbal;
        private SensorEffectController _sensorEffects;
        private CanopyDeadPixelRenderer _canopyDeadPixels;
        private float _canopyDeadPixelLoggedSeed = -1f;
        private float _nextCanopyDeadPixelLog;
        private CrosshairEditor _crosshairEditor;
        private SettingsWindow _settingsWindow;
        private HotasInput _hotas;
        private AircraftProfileStore _profiles;
        private TooltipSettings _tooltips;
        private Texture2D _gimbalFontAtlas;
        private Texture2D _pixelFontAtlas;
        private Texture2D _startupSplashTexture;
        private bool _startupSplashLoadAttempted;
        private bool _startupSplashWasPlaying;
        private float _startupSplashAlpha;
        private float _startupSplashFadeRemaining;
        private float _startupSplashFadeDuration = 0.18f;
        private Texture2D _limitsWarningTexture;
        private Texture2D _limitsWarningLeftTexture;
        private Texture2D _limitsWarningRightTexture;
        private bool _applyingColorPreset;
        private bool _applyingPodColorPreset;
        private bool _gimbalFontAtlasLoadAttempted;
        private bool _smoothTextFallbackLogged;
        private ColorConfigGuard _colorGuard;
        private float _nextColorGuardCheck;
        private float _suppressColorGuardUntil;

        private Aircraft _profileAircraft;
        private PodTargetState _podTarget;
        private PodNavState _podNav;
        private PodCameraController _podCamera;
        private PodHudRenderer _podHud;
        private OnboardDefenseRenderer _ods;
        private float _odsDrawMs;
        private string _odsDisplaySource = "none";
        private bool _targetingPodActive;
        private PodSubmode _podSubmode = PodSubmode.Information;
        private SeeThroughMode _podPreviousMode = SeeThroughMode.Off;
        private bool _podPreviousModeWasFlir;
        private float _podHudDrawMs;
        private float _podFovTarget = 60f;
        private bool _podFovInitialized;
        private bool _podLineTestActive;
        private string _podSubmodeEvent = "none";
        private float _podZoomHoldTime;
        private PodGameHudSuppression _podGameHud;
        private CameraStateManager _podCameraState;
        private object _podCockpitState;
        private float _podLockedEyeFov;
        private bool _podFovLockActive;
        private bool _podFovLockCaptured;
        private float _podSavedMainFov = 60f;
        private float _podSavedCockpitFov = 60f;
        private float _podSavedDesiredFov = 60f;
        private float _podSavedFovAdjustment;
        private float _nextPodFovReflectionTime;
        private FieldInfo _podDesiredFovField;
        private FieldInfo _podFovAdjustmentField;
        private Camera _mainCamera;
        private Camera _cockpitCamera;
        private Camera _panelCamera;
        private GameObject _panelCameraObject;
        private CockpitOverlayMode _appliedOverlayMode;
        private int _mainMaskOriginal;
        private int _cockpitMaskOriginal;
        private bool _masksSaved;
        private bool _sessionActive;

        private SeeThroughMode _currentMode;
        private SeeThroughMode _lastVisionMode;
        private float _flirBlend;
        private float _zoom = 1f;
        private float _zoomTarget = 1f;
        private float _maxZoom = 4f;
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
        private bool _startupEffectActive;
        private bool _startupPlayed;
        private bool _startupRequested;
        private bool _manualStartupReplayQueued;
        private string _startupTrigger = string.Empty;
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
        private float _activeStartupPixelSoftness = 0.2f;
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
        private Vector2 _turretAircraftScroll;
        private bool _turretAircraftDropdownOpen;

        private float _sceneLumaEstimate = 0.4f;
        private float _autoExposureRuntimeGain = 1f;
        private float _autoExposureRuntimeEv;
        private float _autoExposureDesiredEv;
        private float _autoExposureMeasuredSignal;
        private float _autoExposureEffectiveTarget;
        private float _autoExposureTrimmedLuma;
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
        private float _autoExposureSkyFraction;
        private float _autoExposureSkyTrim;
        private bool _autoExposureSkyDominant;
        private bool _autoExposureSkyHold;
        private bool _autoExposureTargetClamped;
        private FlirPolarity _autoExposureLastPolarity;
        private bool _autoExposurePolarityKnown;
        private const float AutoExposureMinEv = -6f;
        private const float AutoExposureMaxEv = 8f;
        private readonly float[] _meterLumaScratch = new float[32 * 32];
        private readonly float[] _meterWeightScratch = new float[32 * 32];
        private readonly List<AutoExposureTraceSample> _autoExposureTrace =
            new List<AutoExposureTraceSample>();
        private readonly List<string> _testerLogLines =
            new List<string>();
        private readonly List<PlanViewTurretReport> _planViewReports =
            new List<PlanViewTurretReport>();
        private readonly List<Rect> _planViewRects = new List<Rect>();
        private float _nextPlanViewRefresh;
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

        private string _feedDiagCamera = "none";
        private float _feedDiagSensorFov;
        private float _feedEffectiveZoom = 1f;
        private float _feedBaseFov;
        private bool _zoomFovClamped;
        private float _feedDiagHmdWidth;
        private float _feedDiagHmdHeight;
        private int _feedDiagWidthPixels;
        private int _feedDiagHeightPixels;
        private float _feedDiagDistance;
        private float _feedDiagQuadWidth;
        private float _feedDiagQuadHeight;
        private float _feedDiagZTest;
        private int _feedDiagRenderQueue;
        private bool _feedDiagRefresh;
        private bool _hmdFastFeedActive;
        private bool _feedDiagInCockpit;
        private bool _feedDiagAperture;
        private bool _testerZoomOverrideActive;
        private float _testerZoomOverrideFov = 50f;
        private float _testerZoomOriginalMainFov;
        private float _testerZoomOriginalCockpitFov;
        private bool _testerZoomTestRunning;
        private int _testerZoomTestIndex;
        private int _testerZoomTestPhase;
        private float _testerZoomTestNextTime;
        private int _testerZoomTestGc0;
        private int _testerZoomTestGc1;
        private int _testerZoomTestGc2;
        private readonly List<float> _testerZoomFrames =
            new List<float>(2048);
        private readonly StringBuilder _testerZoomReport =
            new StringBuilder(2048);
        private static readonly float[] TesterZoomFovs =
        {
            20f, 40f, 60f, 80f, 100f, 120f
        };
        private const float TesterZoomSettleSeconds = 1.5f;
        private const float TesterZoomBlockSeconds = 6f;
        private FlirMetering _flirMetering;
        private float _nextExposureUpdate;
        private float _performanceWindowStart;
        private int _performanceFrames;
        private float _performanceDeltaSum;
        private int _feedRenderCount;
        private int _lastFeedRenderCount;
        private float _nextContourRenderTime;
        private float _nextOutlineUpdateTime;
        private float _nextCrosshairUpdateTime;
        private float _nextOutlineCollectTime;
        private bool _windowGeometryMigrationChecked;
        private bool _configExistedAtLoad;
        private bool _applyingHmdFov;


        private float _zoomHoldTime;
        private float _maxZoomPixelScale = 0.05f;
        private float _pixelationStartZoom = 1.5f;
        private bool _digitalZoomPixelation = true;
        private float _pixelSoftness = 0.15f;
        private ZoomCurve _activeZoomCurve = ZoomCurve.Linear;
        private FlirFilterMode _activeFilterMode = FlirFilterMode.Point;
        private string _profileUnitName = string.Empty;
        private GUIStyle _zoomHudLabelStyle;
        private GUIStyle _zoomHudSmallStyle;
        private GUIStyle _planViewStyle;
        private GUIStyle _autoExposureDebugStyle;
        private int _zoomHudStyleFontSize;
        private float _zoomHudLastChange;
        private float _zoomHudLastValue = 1f;
        private GUIContent _zoomHudCachedContent;
        private Vector2 _zoomHudCachedTextSize;
        private float _zoomHudCachedZoom = -1f;
        private float _zoomHudCachedFov = -1f;
        private ZoomHudFormat _zoomHudCachedFormat;
        private int _zoomHudCachedFontSize = -1;
        private float _zoomHudCachedMaxZoom = -1f;
        private string _zoomHudCachedMaxText = "1x";
        private readonly List<Rect> _zoomHudObstacles = new List<Rect>();
        private static readonly ZoomHudCorner[] ZoomHudFallbackOrder =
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
        private Volume _nightVisionVolume;
        private bool _nightVisionWasEnabled;
        private bool _nightVisionSuppressed;

        private bool _kropDetected;
        private string _kropVersion = "-";
        private float _notificationTimer;
        private string _notificationText = string.Empty;
        private GUIStyle _notificationStyle;
        private int _notificationStyleFontSize;
        private bool _shortcutErrorLogged;
        private bool _shaderMissingLogged;
        private bool _missingCockpitCameraLogged;

        private void Awake()
        {
            RemoveObsoleteCanopyGridsFolder();
            DetectKrop();
            bool configExistedAtLoad = File.Exists(Config.ConfigFilePath);
            _configExistedAtLoad = configExistedAtLoad;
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
            MigrateStartupReplayMode();
            ForceFullOverlayMode();

            MigrateLightAmpFullColor();
            MigrateLightAmpNightDefaults();
            MigrateLightAmpDaylightDefaults();
            MigrateNukeDefaults();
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
            NormalizeStartupEffectConfig();
            MigratePodDefaults();
            MigrateTargetMarkerDefault();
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
            _tooltips = new TooltipSettings(Config);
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
            _podTarget = new PodTargetState();
            _podNav = new PodNavState();
            _podCamera = new PodCameraController();
            _podHud = new PodHudRenderer(Logger.LogInfo);
            _ods = new OnboardDefenseRenderer(Logger.LogInfo);
            _podGameHud = new PodGameHudSuppression(Logger.LogInfo);
            _coffinHud = new CoffinHudRenderer(Logger.LogInfo);
            _referenceHud = new ReferenceHudRenderer();
            _referenceHudSuppression =
                new ReferenceHudSuppression(Logger.LogInfo);
            _hudContacts = new HudTargetContactSource();
            _startupSfx = new StartupSfxPlayer(Logger.LogInfo);
            _startupSfx.Initialize(this);
            _coffinHitmarkers = new CoffinHitmarkerTracker();
            _coffinNotches = new CoffinNotchTracker();
            _flirRig = new FlirCameraRig();
            _thermalEffectMask = new ThermalEffectMask(_effectMaskShader);
            _flirMetering = new FlirMetering(
                message =>
                {
                    Logger.LogInfo(message);
                    RecordTesterLog("Meter: " + message);
                });
            _isolation = new OwnAircraftIsolation();
            _outlineTracker = new TargetOutlineTracker();
            _turretGimbal = new TurretGimbalTracker();
            _sensorEffects = new SensorEffectController();
            _canopyDeadPixels = new CanopyDeadPixelRenderer();
            _targetMask = new TargetMaskRenderer
            {
                Log = Logger.LogInfo
            };
            _targetMask.Ensure(_targetMaskShader);
            _crosshairEditor = new CrosshairEditor(
                Config,
                Logger.LogInfo,
                _targetStyle,
                _targetContourScope,
                _targetContourOverlay,
                _targetContourColor,
                _targetContourThickness,
                _targetContourOpacity,
                _targetContourMaskFlipY,
                _targetContourSmoothing,
                _targetContourKeepPrevious,
                _targetContourMaxTargets,
                _podTdCursorStyle,
                _podTdCursorScale,
                null,
                _tooltips
                , _colorPreset
                );
            _crosshairEditor.TdPreviewRenderer = _podHud;
            _crosshairEditor.TdSettingsProvider = BuildPodHudSettings;
            _crosshairEditor.MenuModeEntry = _menuMode;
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
                AddTurretGimbalAircraftToken,
                ApplyColorPresetFromUi,
                ResetFlirTone,
                ResetNukeDefaults,
                () => ExportTesterReport(),
                ToggleTesterConsole,
                null,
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
            _settingsWindow.MenuModeEntry = _menuMode;
            _settingsWindow.StartupSfxPathEntry = _startupSfxPath;
            _settingsWindow.TestStartupSfx = () =>
            {
                _startupSfx?.Test(
                    _startupSfxPath != null
                        ? _startupSfxPath.Value
                        : string.Empty,
                    _startupSfxTrim != null
                        ? _startupSfxTrim.Value
                        : 1f,
                    _startupSfxFadeMode != null
                        ? _startupSfxFadeMode.Value
                        : StartupSfxFadeMode.FadeWithAnimation);
            };
            _settingsWindow.RefreshStartupSfxFiles = () =>
                _startupSfx?.ScanFiles();
            _settingsWindow.StartupSfxFiles = () =>
                _startupSfx != null
                    ? _startupSfx.Files
                    : (IList<string>)new List<string>();
            _settingsWindow.StartupSfxStatus = () =>
                _startupSfx != null ? _startupSfx.Status : "unavailable";

            LoadGimbalFontAtlas();
            _pixelFontAtlas = CreatePixelFontAtlas();
            _limitsWarningTexture = CreateLimitsWarningTexture("LIMITS");
            _limitsWarningLeftTexture = CreateLimitsWarningTexture("LIMITS L");
            _limitsWarningRightTexture = CreateLimitsWarningTexture("LIMITS R");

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
            _turretGimbalPrimaryColor.SettingChanged += OnColorSettingChanged;
            _turretGimbalSecondaryColor.SettingChanged += OnColorSettingChanged;
            _turretGimbalTextColor.SettingChanged += OnColorSettingChanged;
            _turretGimbalPixelTextColor.SettingChanged += OnColorSettingChanged;
            _zoomHudColor.SettingChanged += OnColorSettingChanged;
            _uiAccentColor.SettingChanged += OnColorSettingChanged;
            _uiTextColor.SettingChanged += OnColorSettingChanged;
            _uiWindowColor.SettingChanged += OnColorSettingChanged;
            _uiFieldColor.SettingChanged += OnColorSettingChanged;
            _uiSliderTrackColor.SettingChanged += OnColorSettingChanged;
            _uiSliderThumbColor.SettingChanged += OnColorSettingChanged;
            _hmdHorizontalFov.SettingChanged += OnHmdHorizontalFovChanged;
            _hmdVerticalFov.SettingChanged += OnHmdVerticalFovChanged;
            _hmdAspectLock.SettingChanged += OnHmdAspectLockChanged;
            _windowWidthPixels.SettingChanged += OnHmdResolutionChanged;
            _windowHeightPixels.SettingChanged += OnHmdResolutionChanged;
            _podDefaultSubmode.SettingChanged += OnPodSubmodeSettingChanged;
            _podHudColorPreset.SettingChanged += OnPodHudColorPresetChanged;
            _podHudColor.SettingChanged += OnPodHudColorSettingChanged;
            _podHudBoxColor.SettingChanged += OnPodHudColorSettingChanged;
            Config.ConfigReloaded += OnConfigReloaded;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;

            ConfigureF1Menu();
            Logger.LogInfo(Name + " " + BuildLabel + " loaded.");
            RecordTesterLog("See-Through Airframe " + BuildLabel + " loaded.");
            Logger.LogInfo(
                "FLIR feed shader: " + (_feedShader != null ? _feedShader.name : "missing"));
            Logger.LogInfo(
                "Thermal effect mask shader: " +
                (_effectMaskShader != null
                    ? _effectMaskShader.name
                    : "missing"));
            Logger.LogInfo(
                "Graphics API: " + SystemInfo.graphicsDeviceVersion +
                " supported=" + (_feedShader != null && _feedShader.isSupported));
        }

        private void DetectKrop()
        {
            try
            {
                string[] files = Directory.GetFiles(
                    Paths.PluginPath,
                    "KROP-*.dll",
                    SearchOption.AllDirectories);
                _kropDetected = files.Length > 0;
                if (_kropDetected)
                {
                    _kropVersion = Path.GetFileName(files[0]);
                }
            }
            catch
            {
                _kropDetected = false;
                _kropVersion = "-";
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
                "Open or close the compact See-Through Airframe settings window. F1 opens the quick-action menu.");

            _menuMode = Config.Bind(
                "General",
                "Settings Mode",
                MenuMode.Simple,
                "Simple shows a curated, user-friendly menu. Advanced shows every detailed setting.");

            _menuModeMigrated = Config.Bind(
                "Advanced",
                "Settings Mode 6.3.2 Migrated",
                false,
                new ConfigDescription(
                    "Internal migration: forces the HMD-first Simple menu once on first 6.3.2 launch.",
                    null,
                    new ConfigurationManagerAttributes
                    {
                        Browsable = false
                    }));
            if (!_menuModeMigrated.Value)
            {
                _menuModeMigrated.Value = true;
                _menuMode.Value = MenuMode.Simple;
                Config.Save();
            }

            _f1QuickActionsEntry = Config.Bind(
                "General",
                "Quick Actions",
                false,
                new ConfigDescription(
                    "Open Crosshair Settings, Settings, or cycle the vision mode.",
                    null,
                    new ConfigurationManagerAttributes
                    {
                        CustomDrawer = DrawF1QuickActions,
                        HideDefaultButton = true,
                        HideSettingName = true,
                        Browsable = true,
                        Order = -1000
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

            _startupPixelSoftness = Config.Bind(
                "Startup",
                "Startup Pixel Softness",
                0.2f,
                new ConfigDescription(
                    "Blend between hard startup pixel blocks and the unquantized image.",
                    new AcceptableValueRange<float>(0f, 1f)));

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
                StartupReplayMode.FirstEntryOnly,
                "FirstEntryOnly plays the startup effect once per aircraft. EveryEntry replays it on each explicit FLIR entry, but never on camera-view changes.");
            _startupReplayMigrated = Config.Bind(
                "Advanced",
                "Startup Replay 6.5 Migrated",
                false,
                new ConfigDescription(
                    "Internal migration: converts the old EveryEntry startup default to FirstEntryOnly once.",
                    null,
                    new ConfigurationManagerAttributes
                    {
                        Browsable = false
                    }));

            _startupState = Config.Bind(
                "Startup",
                "Startup State",
                StartupState.RestoreLast,
                "RestoreLast keeps the saved mode. AlwaysOff and AlwaysFlir force the mode when the plugin loads.");

            _startupSplashEnabled = Config.Bind(
                "Startup",
                "Show Startup Splash",
                true,
                "Show Oculus.png over the HMD while the FLIR startup animation plays.");

            _startupSplashScale = Config.Bind(
                "Startup",
                "Startup Splash Scale",
                0.55f,
                new ConfigDescription(
                    "Startup splash size as a fraction of the HMD window's smaller dimension.",
                    new AcceptableValueRange<float>(0.2f, 0.95f)));

            _startupSplashFade = Config.Bind(
                "Startup",
                "Startup Splash Fade",
                0.18f,
                new ConfigDescription(
                    "Seconds for the splash to fade out after the startup animation ends.",
                    new AcceptableValueRange<float>(0.05f, 1f)));

            _startupSplashOpacity = Config.Bind(
                "Startup",
                "Startup Splash Opacity",
                0.8f,
                new ConfigDescription(
                    "Peak opacity of the startup splash. Lower values make the logo less dominant.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _startupSfxEnabled = Config.Bind(
                "Startup",
                "Startup SFX Enabled",
                false,
                "Play a custom sound with the startup presentation. Off by default; place OGG, WAV, or MP3 files in BepInEx/plugins/SeeThroughAirframe/startupSFX.");
            _startupSfxPath = Config.Bind(
                "Startup",
                "Startup SFX Path",
                string.Empty,
                "Filename under BepInEx/plugins/SeeThroughAirframe/startupSFX. Absolute paths are rejected. Leave empty to prefer startup.* then the first supported file.");
            _startupSfxTrim = Config.Bind(
                "Startup",
                "Startup SFX Trim",
                1f,
                new ConfigDescription(
                    "Relative volume trim; multiplied by the game's Interface mixer volume.",
                    new AcceptableValueRange<float>(0f, 1f)));
            _startupSfxFadeMode = Config.Bind(
                "Startup",
                "Startup SFX Fade Mode",
                StartupSfxFadeMode.FadeWithAnimation,
                "FadeWithAnimation fades the sound out with the startup reveal. LetClipFinish lets the clip play to the end.");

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
                new Color(0.08f, 1f, 0.22f, 1f),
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
                new Color(0.08f, 1f, 0.22f, 1f),
                "Thumb color of slider bars in the F10 settings window.");

            _uiFontScale = Config.Bind(
                "UI Theme",
                "Font Scale",
                1f,
                new ConfigDescription(
                    "Scale for text in the F10 settings window.",
                    new AcceptableValueRange<float>(0.8f, 1.5f)));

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
                new Color(0.08f, 1f, 0.22f, 1f),
                "Color of the FLIR palette. Use the F1 color picker.");

            _flirIntensity = Config.Bind(
                "FLIR",
                "FLIR Intensity",
                0.56f,
                new ConfigDescription(
                    "Overall FLIR palette intensity.",
                    new AcceptableValueRange<float>(0f, 2f)));

            _irSilhouetteEnabled = Config.Bind(
                "FLIR",
                "IR Silhouette Enabled",
                true,
                new ConfigDescription(
                    "Draw polarity-colored IR silhouettes on ground vehicles and ships. Aircraft are excluded."));

            _irSilhouetteOpacity = Config.Bind(
                "FLIR",
                "IR Silhouette Opacity",
                0.9f,
                new ConfigDescription(
                    "Fill strength of the IR silhouette.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _irSilhouetteMaxRange = Config.Bind(
                "FLIR",
                "IR Silhouette Max Range",
                12000f,
                new ConfigDescription(
                    "Maximum silhouette range in meters.",
                    new AcceptableValueRange<float>(500f, 50000f)));

            _irSilhouetteBuildings = Config.Bind(
                "FLIR",
                "IR Silhouette Buildings",
                false,
                "Include buildings in the IR silhouette fill. Off by default.");

            _irSilhouetteScope = Config.Bind(
                "FLIR",
                "IR Silhouette Scope",
                TargetContourScope.AllKnown,
                "Which ground vehicles and ships receive the IR silhouette fill: SelectedTarget, TargetList, or AllKnown. Aircraft are excluded.");

            _irSilhouetteActiveLod = Config.Bind(
                "FLIR",
                "IR Silhouette Active LOD Only",
                true,
                "Draw only the currently active LOD renderers when a target is visible. Culled targets fall back to all renderers.");

            _targetMaskRequireLos = Config.Bind(
                "FLIR",
                "Target Mask Require Line Of Sight",
                true,
                "Hide silhouette and contour fills when terrain or objects block the target.");

            _irMaskPreview = Config.Bind(
                "FLIR",
                "IR Mask Preview",
                false,
                "Debug view: draw the raw IR silhouette mask over the feed.");

            _irMaskFlipY = Config.Bind(
                "FLIR",
                "IR Mask Flip Y",
                false,
                "Flip the IR silhouette mask vertically if it appears mirrored.");

            _hotEffects = Config.Bind(
                "FLIR",
                "Hot Effects",
                true,
                "Show afterburners, heat haze, smoke, contrails, air wake, and KROP effects only in the HMD FLIR view. Hot effects are white in White Hot and black in Black Hot. Wingtip vortices, air wake, contrails, and cool smoke are cold: black in White Hot and white in Black Hot. Effects fade out from 9 km and are hidden beyond 10 km.");

            _effectFadeOut = Config.Bind(
                "FLIR",
                "Effect Fade Out",
                1.5f,
                new ConfigDescription(
                    "Seconds for smoke, contrails, and other effect masks to fade after emission stops.",
                    new AcceptableValueRange<float>(0.1f, 6f)));

            _effectMaskDamageSmoke = Config.Bind(
                "FLIR",
                "Effect Mask Damage/Missile Smoke",
                false,
                "Include damage, missile, rocket, explosion, flare, and chaff smoke in the HMD thermal effect mask. Off leaves those effects as normal scene smoke so they do not become giant HMD blobs.");

            _effectMaskMaxHeatBlurSize = Config.Bind(
                "FLIR",
                "Effect Mask Max Heat Blur Size",
                0.75f,
                new ConfigDescription(
                    "Projected screen size at which engine heat blur is skipped by the HMD effect mask. Larger values let more of the heat blur be masked; smaller values keep only distant heat blur in the mask.",
                    new AcceptableValueRange<float>(0.1f, 4f)));

            _flirGain = Config.Bind(
                "FLIR",
                "FLIR Gain",
                1.66f,
                new ConfigDescription(
                    "FLIR luminance gain.",
                    new AcceptableValueRange<float>(0.1f, 6f)));

            _flirContrast = Config.Bind(
                "FLIR",
                "FLIR Contrast",
                0.95f,
                new ConfigDescription(
                    "FLIR luminance contrast.",
                    new AcceptableValueRange<float>(0.1f, 4f)));

            _flirBrightness = Config.Bind(
                "FLIR",
                "FLIR Brightness",
                0.045f,
                new ConfigDescription(
                    "FLIR brightness offset.",
                    new AcceptableValueRange<float>(-0.5f, 0.5f)));

            _flirGamma = Config.Bind(
                "FLIR",
                "FLIR Gamma",
                0.404f,
                new ConfigDescription(
                    "FLIR gamma curve.",
                    new AcceptableValueRange<float>(0.2f, 3f)));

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
                0.045f,
                new ConfigDescription(
                    "Minimum palette brightness for dark FLIR areas.",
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
                    "Manual exposure offset in EV, applied after auto and manual gain.",
                    new AcceptableValueRange<float>(-3f, 3f)));

            _autoExposure = Config.Bind(
                "FLIR",
                "Auto Exposure",
                true,
                "Adapt the feed exposure to the measured scene brightness.");

            _autoExposureSpeed = Config.Bind(
                "FLIR",
                "Auto Exposure Speed",
                2.5f,
                new ConfigDescription(
                    "Base auto exposure response speed in EV per second.",
                    new AcceptableValueRange<float>(0.2f, 20f)));

            _autoExposureDeadband = Config.Bind(
                "FLIR",
                "Auto Exposure Deadband",
                0.05f,
                new ConfigDescription(
                    "Exposure error in EV that is ignored to prevent auto exposure hunting.",
                    new AcceptableValueRange<float>(0f, 0.5f)));

            _autoExposureGain = Config.Bind(
                "FLIR",
                "Auto Exposure Gain",
                1f,
                new ConfigDescription(
                    "Manual exposure multiplier applied after auto exposure. Auto exposure continues to adapt, and this also works when auto exposure is off.",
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
                    "Final displayed signal brightness targeted by auto exposure. Higher values produce a brighter image; lower values protect highlights.",
                    new AcceptableValueRange<float>(0.05f, 0.95f)));

            _autoExposureMeteringRegion = Config.Bind(
                "FLIR",
                "Auto Exposure Metering Region",
                AutoExposureMeteringRegion.Center50,
                "Full Frame meters the whole image. Center50 weights the central half. Spot25 weights the central quarter. Region presets apply to feed metering.");

            _autoExposureBlackSkyTrim = Config.Bind(
                "FLIR",
                "Auto Exposure Sky Rejection",
                0f,
                new ConfigDescription(
                    "Legacy setting retained for config compatibility. Sky is now excluded by the FLIR feed coverage mask, so this value no longer affects auto exposure.",
                    new AcceptableValueRange<float>(0f, 0.8f)));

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

            _contourMaskUpdateRate = Config.Bind(
                "FLIR",
                "Contour Mask Update Rate",
                30f,
                new ConfigDescription(
                    "How often target-mask units and line-of-sight are rechecked. The mask itself is redrawn at the FLIR feed rate so silhouettes and contours track movement smoothly.",
                    new AcceptableValueRange<float>(1f, 60f)));

            _targetOutlineUpdateRate = Config.Bind(
                "FLIR",
                "Target Outline Update Rate",
                20f,
                new ConfigDescription(
                    "Candidate scan and line-of-sight refresh rate for target outlines.",
                    new AcceptableValueRange<float>(1f, 60f)));

            _hmdCrosshairUpdateIntervalMs = Config.Bind(
                "Targets",
                "HMD Crosshair Update Interval",
                10f,
                new ConfigDescription(
                    "How often HMD target crosshairs publish new screen positions, in milliseconds. " +
                    "Lower values make crosshairs track more smoothly.",
                    new AcceptableValueRange<float>(5f, 100f)));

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
                    "FLIR camera render rate in Hz. Lower values reduce the second-scene render cost; the last frame is reused between updates. The HMD and pod HUD still update at full frame rate. Default 60 on DX11 and 30 on Vulkan.",
                    new AcceptableValueRange<float>(15f, 144f)));

            _adaptiveFeedRate = Config.Bind(
                "FLIR",
                "Adaptive Feed Rate",
                true,
                "Automatically lower the FLIR camera rate when frame time rises: about 30 Hz below 50 FPS and 15 Hz below 33 FPS. Disable to keep the configured Feed Update Rate fixed.");

            _feedPerformanceMode = Config.Bind(
                "FLIR",
                "Feed Performance Mode",
                true,
                "Use the fast feed-display shader path: skip multi-tap blur and noise reduction, " +
                "and simplify target/thermal contour sampling. This is the main fix for the " +
                "HMD and AR Canopy display cost. Disable for the original full-quality look.");

            _showHmdFrame = Config.Bind(
                "HMD Frame",
                "Show HMD Frame",
                false,
                "Draw the rounded frame and glow around the FLIR window.");

            _hmdFrameColor = Config.Bind(
                "HMD Frame",
                "HMD Frame Color",
                new Color(0.08f, 1f, 0.22f, 1f),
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
                0.6f,
                new ConfigDescription(
                    "HMD glow brightness.",
                    new AcceptableValueRange<float>(0f, 3f)));

            _hmdFrameOpacity = Config.Bind(
                "HMD Frame",
                "Legacy Frame Opacity",
                1f,
                new ConfigDescription(
                    "Legacy border-only opacity. HMD Opacity now controls the whole HMD.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _hmdOpacity = Config.Bind(
                "HMD Frame",
                "HMD Opacity",
                1f,
                new ConfigDescription(
                    "Opacity of the whole HMD: sensor image, frame, targets, contour, gimbal, and HUD overlays. " +
                    "At 0.8 the feed visibly dims. AR Canopy ignores this and stays opaque.",
                    new AcceptableValueRange<float>(0.05f, 1f)));

            _hmdFeedOpacity = Config.Bind(
                "HMD Window",
                "Sensor Feed Opacity",
                1f,
                new ConfigDescription(
                    "Opacity of the sensor image inside the HMD window. Keep at 1 so the world and its colored fire VFX cannot bleed through the FLIR feed. Lower only for a deliberately translucent sensor image.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _hmdBorderWidth = Config.Bind(
                "HMD Frame",
                "Border Width",
                0.004f,
                new ConfigDescription(
                    "HMD frame border thickness in screen-height units.",
                    new AcceptableValueRange<float>(0.0001f, 0.03f)));

            _hmdGlowWidth = Config.Bind(
                "HMD Frame",
                "Glow Width",
                0.02f,
                new ConfigDescription(
                    "HMD frame glow width in screen-height units.",
                    new AcceptableValueRange<float>(0f, 0.1f)));

            _hmdShadowWidth = Config.Bind(
                "HMD Frame",
                "Shadow Width",
                0.03f,
                new ConfigDescription(
                    "HMD outer shadow width in screen-height units.",
                    new AcceptableValueRange<float>(0f, 0.15f)));

            _hmdShadowOpacity = Config.Bind(
                "HMD Frame",
                "Shadow Opacity",
                0.55f,
                new ConfigDescription(
                    "HMD outer shadow opacity.",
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

            _hmdFastFeedCoverage = Config.Bind(
                "HMD Window",
                "Large HMD Fast-Feed Coverage",
                0.45f,
                new ConfigDescription(
                    "When the projected HMD covers at least this fraction of the " +
                    "screen, use the simplified feed shader. Lower values trade some " +
                    "HMD detail for smoother cockpit zoom. Set to 1 to disable the " +
                    "fast path and keep full quality.",
                    new AcceptableValueRange<float>(0.05f, 1f)));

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
                62.6f,
                new ConfigDescription(
                    "Horizontal angular size of the projected HMD image. Vanilla FOV determines how much of it is visible.",
                    new AcceptableValueRange<float>(5f, 170f)));

            _hmdVerticalFov = Config.Bind(
                "HMD Window",
                "HMD Vertical FOV",
                38.5f,
                new ConfigDescription(
                    "Vertical angular size of the projected HMD image. When this matches vanilla FOV, the display fills the screen vertically.",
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

            _hmdFovMigrationRepaired = Config.Bind(
                "Advanced",
                "HMD FOV Migration Repaired",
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

            _lightAmpFullColorMigrated = Config.Bind(
                "Advanced",
                "Light Amp Full Color Migrated",
                false,
                "Internal migration flag for the full-color Light Amp default.");

            _lightAmpNightDefaultsMigrated = Config.Bind(
                "Advanced",
                "Light Amp Night Defaults Migrated",
                false,
                "Internal migration flag for the night-to-day Light Amp defaults.");

            _lightAmpDaylightMigrated = Config.Bind(
                "Advanced",
                "Light Amp Daylight Defaults Migrated",
                false,
                "Internal migration flag for the brighter Light Amp defaults.");

            _nukeDefaultsRevision = Config.Bind(
                "Advanced",
                "Nuke Defaults Revision",
                0,
                "Internal migration revision for nuke sensor defaults.");
#if STA_VULKAN
            _vulkanPerformanceApplied = Config.Bind(
                "Advanced",
                "Vulkan Performance Applied",
                false,
                "Internal marker: the Vulkan performance profile has been applied once.");

            _vulkanPerformanceRevision = Config.Bind(
                "Advanced",
                "Vulkan Performance Revision",
                0,
                "Internal revision for the Vulkan performance profile.");
#endif

            _cornerRadius = Config.Bind(
                "HMD Window",
                "Corner Radius",
                0.05f,
                new ConfigDescription(
                    "Window corner radius in screen-height units.",
                    new AcceptableValueRange<float>(0f, 0.2f)));

            _feather = Config.Bind(
                "HMD Window",
                "Edge Feather",
                0.008f,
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
                    "Maximum FLIR zoom for aircraft without an optical targeting pod.",
                    new AcceptableValueRange<float>(1f, 60f)));

            _podMaxZoom = Config.Bind(
                "Zoom",
                "Optical Pod Max Zoom",
                20f,
                new ConfigDescription(
                    "Maximum FLIR zoom for aircraft with an optical targeting pod.",
                    new AcceptableValueRange<float>(1f, 60f)));

            _podAircraftTokens = Config.Bind(
                "Zoom",
                "Optical Pod Aircraft Tokens",
                "Chicane,Cricket,Medusa,Darkreach,CAS1,A-19 Brawler",
                "Comma-separated aircraft unit-name tokens that receive the optical-pod zoom profile.");

            _addPodAircraft = Config.Bind(
                "Zoom",
                "Add Optical Pod Aircraft",
                PodAircraftPlaceholder,
                new ConfigDescription(
                    "Select a loaded aircraft to append its unit-name token to Optical Pod Aircraft Tokens.",
                    null,
                    new ConfigurationManagerAttributes
                    {
                        CustomDrawer = DrawAddPodAircraftDrawer,
                        HideDefaultButton = true
                    }));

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
                    "Manual FLIR texture resolution scale for standard aircraft. Adaptive Resolution multiplies this value at runtime when enabled.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _adaptiveResolution = Config.Bind(
                "Zoom",
                "Adaptive Resolution",
                true,
                "Automatically reduce the FLIR feed resolution to hold the adaptive FPS target. The manual Standard Resolution Scale remains the upper bound.");

            _adaptiveTargetFps = Config.Bind(
                "Zoom",
                "Adaptive Target FPS",
                50f,
                new ConfigDescription(
                    "Frame-rate target for adaptive resolution. Lower this if your display refreshes below this value.",
                    new AcceptableValueRange<float>(30f, 240f)));

            _adaptiveMinScale = Config.Bind(
                "Zoom",
                "Adaptive Minimum Scale",
                0.5f,
                new ConfigDescription(
                    "Lowest adaptive multiplier applied to the manual resolution scale.",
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
                    "Resolution multiplier change per adaptive adjustment.",
                    new AcceptableValueRange<float>(0.01f, 0.2f)));

            _podResolutionScale = Config.Bind(
                "Zoom",
                "Optical Pod Resolution Scale",
                1f,
                new ConfigDescription(
                    "FLIR texture resolution scale for optical-pod aircraft.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _standardFilterMode = Config.Bind(
                "Zoom",
                "Standard Filter Mode",
                FlirFilterMode.Bilinear,
                "Filtering for standard-aircraft FLIR feed.");

            _standardDigitalZoomPixelation = Config.Bind(
                "Zoom",
                "Standard Digital-Zoom Pixelation",
                true,
                "Quantize the standard-aircraft scene feed to a coarser pixel grid as zoom increases. The RenderTexture stays fixed, so zooming does not reallocate or hitch.");

            _standardMaxZoomPixelScale = Config.Bind(
                "Zoom",
                "Standard Max-Zoom Pixel Scale",
                0.10f,
                new ConfigDescription(
                    "Effective scene sampling scale at standard max zoom. Lower values produce larger digital-zoom pixels.",
                    new AcceptableValueRange<float>(0.01f, 0.30f)));

            _standardPixelationStartZoom = Config.Bind(
                "Zoom",
                "Standard Pixelation Start Zoom",
                3f,
                new ConfigDescription(
                    "Zoom at which the standard-aircraft digital pixel grid begins.",
                    new AcceptableValueRange<float>(1f, 60f)));

            _standardPixelSoftness = Config.Bind(
                "Zoom",
                "Standard Pixel Softness",
                0.15f,
                new ConfigDescription(
                    "Blend between hard digital-zoom pixels and the unquantized image.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _podDigitalZoomPixelation = Config.Bind(
                "Zoom",
                "Optical Pod Digital-Zoom Pixelation",
                true,
                "Quantize the optical-pod scene feed to a coarser pixel grid as zoom increases.");

            _podMaxZoomPixelScale = Config.Bind(
                "Zoom",
                "Optical Pod Max-Zoom Pixel Scale",
                0.08f,
                new ConfigDescription(
                    "Effective scene sampling scale at pod max zoom.",
                    new AcceptableValueRange<float>(0.01f, 0.30f)));

            _podPixelationStartZoom = Config.Bind(
                "Zoom",
                "Optical Pod Pixelation Start Zoom",
                1.5f,
                new ConfigDescription(
                    "Zoom at which the optical-pod digital pixel grid begins.",
                    new AcceptableValueRange<float>(1f, 60f)));

            _podPixelSoftness = Config.Bind(
                "Zoom",
                "Optical Pod Pixel Softness",
                0.1f,
                new ConfigDescription(
                    "Blend between hard optical-pod digital-zoom pixels and the unquantized image.",
                    new AcceptableValueRange<float>(0f, 1f)));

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
                new Color(0.08f, 1f, 0.22f, 1f),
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
                "Automatically move the zoom HUD when it would overlap gimbal gauges or the turret plan view.");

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

            _targetRequireLineOfSight = Config.Bind(
                "Targets",
                "Require Line Of Sight",
                true,
                "Hide markers for targets occluded by terrain or objects.");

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
                new Color(0.08f, 1f, 0.22f, 1f),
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
                TargetOutlineStyle.CustomTexture,
                "CornerBrackets, Box, Crosshair, Circle, Diamond, Chevron, Dot, CustomTexture, or Contour.");

            _targetMarkerDefaultRevision = Config.Bind(
                "Targets",
                "Target Marker Default Revision",
                0,
                "Internal migration revision for the built-in Octagon/Ring/Caret marker.");

            _targetContourScope = Config.Bind(
                "Targets",
                "Target Contour Scope",
                TargetContourScope.SelectedTarget,
                "Off, Selected, TargetList, or AllKnown. Selected Target is the factory default for FLIR.");

            _targetContourOverlay = Config.Bind(
                "Targets",
                "Selected Target Contour",
                true,
                "Draw the target contour overlay in FLIR, CCTV, and Light Amp. Use the FLIR and CCTV/Light Amp contour scopes to choose which targets are outlined.");

            _targetContourColor = Config.Bind(
                "Targets",
                "Target Contour Color",
                new Color(0.08f, 1f, 0.22f, 1f),
                "Color of the true-silhouette target contour.");

            _targetContourThickness = Config.Bind(
                "Targets",
                "Target Contour Thickness",
                2f,
                new ConfigDescription(
                    "Target mask outline thickness in feed pixels.",
                    new AcceptableValueRange<float>(1f, 4f)));

            _targetContourOpacity = Config.Bind(
                "Targets",
                "Target Contour Opacity",
                1f,
                new ConfigDescription(
                    "Target contour opacity.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _targetContourMaskFlipY = Config.Bind(
                "Targets",
                "Contour Mask Flip Y",
                false,
                "Diagnostic alignment option. Flip if the silhouette is vertically mirrored.");

            _targetContourSmoothing = Config.Bind(
                "Targets",
                "Contour Smoothing",
                1f,
                new ConfigDescription(
                    "Mask smoothing radius in feed pixels. Higher values fill small holes.",
                    new AcceptableValueRange<float>(0f, 4f)));

            _targetContourKeepPrevious = Config.Bind(
                "Targets",
                "Keep Previous Contours",
                true,
                "Retain contours for previously locked targets until they are destroyed or the target list is cleared.");

            _targetContourMaxTargets = Config.Bind(
                "Targets",
                "Max Contour Targets",
                24,
                new ConfigDescription(
                    "Maximum number of units drawn into the contour mask, including retained targets.",
                    new AcceptableValueRange<int>(1, 64)));

            _targetContourResolutionScale = Config.Bind(
                "Targets",
                "Target Contour Resolution Scale",
                1f,
                new ConfigDescription(
                    "Target mask resolution relative to the FLIR feed. Keep at 1.0 for mesh-crisp silhouette edges.",
                    new AcceptableValueRange<float>(0.5f, 1f)));

            _digitalZoomBlur = Config.Bind(
                "Zoom",
                "Digital Zoom Blur",
                0.55f,
                new ConfigDescription(
                    "Blur applied to the FLIR feed as digital zoom pixelates. Increase for a softer sensor image.",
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
                1.05f,
                new ConfigDescription(
                    "Contrast for the CCTV feed.",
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
                "Tint applied to the CCTV feed. White keeps normal camera colors.");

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
                0.82f,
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
                256f,
                new ConfigDescription(
                    "Maximum Light Amp gain. Higher values brighten extreme darkness.",
                    new AcceptableValueRange<float>(1f, 1024f)));

            _lightAmpGammaMin = Config.Bind(
                "Light Amp",
                "Light Amp Gamma Min",
                0.40f,
                new ConfigDescription(
                    "Minimum auto-tuned Light Amp gamma. Lower values lift shadows more.",
                    new AcceptableValueRange<float>(0.15f, 3f)));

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
                1.0f,
                new ConfigDescription(
                    "Contrast for the amplified night-vision feed.",
                    new AcceptableValueRange<float>(0.1f, 4f)));

            _lightAmpBloom = Config.Bind(
                "Light Amp",
                "Light Amp Bloom",
                0.50f,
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
                0.04f,
                new ConfigDescription(
                    "Black lift for the Light Amp feed.",
                    new AcceptableValueRange<float>(0f, 0.5f)));

            _lightAmpIntensity = Config.Bind(
                "Light Amp",
                "Light Amp Intensity",
                1.1f,
                new ConfigDescription(
                    "Overall Light Amp feed intensity.",
                    new AcceptableValueRange<float>(0f, 2f)));

            _lightAmpNightBoost = Config.Bind(
                "Light Amp",
                "Light Amp Night Boost",
                1.25f,
                new ConfigDescription(
                    "Final exposure multiplier applied after Light Amp tone mapping. " +
                    "Raise to 2-3 for a night-to-day image.",
                    new AcceptableValueRange<float>(1f, 4f)));

            _lightAmpColor = Config.Bind(
                "Light Amp",
                "Light Amp Color",
                Color.white,
                "Optional tint for the full-color Light Amp feed. White preserves the original scene colors.");

            _nukeEffectsEnabled = Config.Bind(
                "Sensor Effects",
                "Nuke Effects",
                true,
                "Enable large-explosion screen distortion and fading dead pixels on the vision display.");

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

            _nukeFadeOut = Config.Bind(
                "Sensor Effects",
                "Nuke Fade Out",
                2.5f,
                new ConfigDescription(
                    "Seconds the nuke distortion and dead pixels fade out after the main effect.",
                    new AcceptableValueRange<float>(0f, 20f)));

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
                "Leave fixed dead pixels on the vision display after a large explosion. " +
                "They persist until the player enters a new aircraft.");

            _nukeDeadPixelCount = Config.Bind(
                "Sensor Effects",
                "Dead Pixel Count",
                120f,
                new ConfigDescription(
                    "Number of dead-pixel blocks left after a large explosion.",
                    new AcceptableValueRange<float>(1f, 128f)));

            _nukeDeadPixelDensity = Config.Bind(
                "Sensor Effects",
                "Dead Pixel Density",
                0.004f,
                new ConfigDescription(
                    "Legacy dead-pixel density. Replaced by Dead Pixel Count.",
                    new AcceptableValueRange<float>(0f, 0.05f)));

            _nukeDeadPixelSize = Config.Bind(
                "Sensor Effects",
                "Dead Pixel Size",
                4f,
                new ConfigDescription(
                    "Dead-pixel block size in screen pixels.",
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
                "Color of fixed dead pixels on the vision display.");

            _turretGimbalEnabled = Config.Bind(
                "Turret Gimbal",
                "Enable Turret Gimbal",
                true,
                "Draw the selected turret's azimuth and elevation limits in the FLIR feed.");

            _turretGimbalDisplayStyle = Config.Bind(
                "Turret Gimbal",
                "Gimbal Display Style",
                GimbalDisplayStyle.Gauges,
                "Gauges keeps the current display. PlanView draws a square limit box with a moving aim square. Both draws both.");

            _planViewCorner = Config.Bind(
                "Turret Gimbal",
                "Plan View Corner",
                ZoomHudCorner.TopLeft,
                "Corner used by the turret plan-view box.");

            _planViewSize = Config.Bind(
                "Turret Gimbal",
                "Plan View Size",
                150f,
                new ConfigDescription(
                    "Outer plan-view box size in screen pixels.",
                    new AcceptableValueRange<float>(70f, 400f)));

            _planViewMargin = Config.Bind(
                "Turret Gimbal",
                "Plan View Margin",
                14f,
                new ConfigDescription(
                    "Inset from the FLIR window edge in screen pixels.",
                    new AcceptableValueRange<float>(0f, 200f)));

            _planViewOpacity = Config.Bind(
                "Turret Gimbal",
                "Plan View Opacity",
                1f,
                new ConfigDescription(
                    "Opacity multiplier for the plan-view box.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _planViewBackgroundOpacity = Config.Bind(
                "Turret Gimbal",
                "Plan View Background Opacity",
                0.75f,
                new ConfigDescription(
                    "Dark backing opacity behind the plan view. Higher values keep cockpit MFDs from showing through.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _planViewShowLabels = Config.Bind(
                "Turret Gimbal",
                "Plan View Labels",
                true,
                "Show turret labels and current azimuth/elevation values beside the plan view.");

            _planViewForwardTick = Config.Bind(
                "Turret Gimbal",
                "Plan View Forward Tick",
                true,
                "Draw a 0 degree forward tick at the top center of the plan view.");

            _turretGimbalAircraftTokens = Config.Bind(
                "Turret Gimbal",
                "Aircraft Tokens",
                "Tarantula,Cricket,Chicane,Ibis",
                "Comma-separated aircraft unit-name tokens that receive the turret gimbal display. Leave empty to allow every turret-equipped aircraft.");

            _addTurretGimbalAircraft = Config.Bind(
                "Turret Gimbal",
                "Add Turret Gimbal Aircraft",
                PodAircraftPlaceholder,
                new ConfigDescription(
                    "Select a loaded aircraft, including modded aircraft, to append its unit-name token to the Turret Gimbal Aircraft Tokens list.",
                    null,
                    new ConfigurationManagerAttributes
                    {
                        CustomDrawer = DrawAddTurretGimbalAircraftDrawer,
                        HideDefaultButton = true
                    }));

            _turretGimbalShowDoorGunners = Config.Bind(
                "Turret Gimbal",
                "Show Door Gunners",
                true,
                "Include door-gunner turrets such as those on the UH-90 Ibis.");

            _turretGimbalTextStyle = Config.Bind(
                "Turret Gimbal",
                "Text Style",
                GimbalTextStyle.Smooth,
                "Smooth uses the bundled screen-space HUD font. Pixelated uses the 7-segment text drawn inside the feed shader.");

            _turretGimbalTextColor = Config.Bind(
                "Turret Gimbal",
                "Smooth Text Color",
                new Color(0.08f, 1f, 0.22f, 1f),
                "Color of the smooth screen-space gimbal text.");

            _turretGimbalBoxWidth = Config.Bind(
                "Turret Gimbal",
                "Box Width",
                220f,
                new ConfigDescription(
                    "Gimbal box width in screen pixels.",
                    new AcceptableValueRange<float>(120f, 400f)));

            _turretGimbalBoxHeight = Config.Bind(
                "Turret Gimbal",
                "Box Height",
                160f,
                new ConfigDescription(
                    "Gimbal box height in screen pixels.",
                    new AcceptableValueRange<float>(90f, 300f)));

            _turretGimbalMarginX = Config.Bind(
                "Turret Gimbal",
                "Corner Margin X",
                24f,
                new ConfigDescription(
                    "Horizontal inset from the FLIR window edge in screen pixels.",
                    new AcceptableValueRange<float>(0f, 300f)));

            _turretGimbalMarginY = Config.Bind(
                "Turret Gimbal",
                "Corner Margin Y",
                24f,
                new ConfigDescription(
                    "Vertical inset from the FLIR window edge in screen pixels.",
                    new AcceptableValueRange<float>(0f, 300f)));

            _turretGimbalOpacity = Config.Bind(
                "Turret Gimbal",
                "Opacity",
                1f,
                new ConfigDescription(
                    "Overall opacity of the gimbal display.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _turretGimbalLineThickness = Config.Bind(
                "Turret Gimbal",
                "Line Thickness",
                2f,
                new ConfigDescription(
                    "Gimbal box, gauge, and tick thickness in screen pixels.",
                    new AcceptableValueRange<float>(0.5f, 5f)));

            _turretGimbalAimMarkerSize = Config.Bind(
                "Turret Gimbal",
                "Aim Marker Size",
                6f,
                new ConfigDescription(
                    "Current-aim marker radius in screen pixels.",
                    new AcceptableValueRange<float>(2f, 14f)));

            _turretGimbalGlyphHeight = Config.Bind(
                "Turret Gimbal",
                "Text Height",
                18f,
                new ConfigDescription(
                    "Pixel-font glyph height in screen pixels.",
                    new AcceptableValueRange<float>(8f, 24f)));

            _turretGimbalBackgroundOpacity = Config.Bind(
                "Turret Gimbal",
                "Background Opacity",
                0.75f,
                new ConfigDescription(
                    "Dark backing behind each gimbal box. Set to 0 for a transparent box.",
                    new AcceptableValueRange<float>(0f, 0.9f)));

            _turretGimbalShowLabels = Config.Bind(
                "Turret Gimbal",
                "Show Labels",
                true,
                "Show the turret type label (N, V, L, R) and AZ/EL axis labels.");

            _turretGimbalShowAngles = Config.Bind(
                "Turret Gimbal",
                "Show Numeric Angles",
                true,
                "Show the current azimuth and elevation values.");

            _turretGimbalShowLimits = Config.Bind(
                "Turret Gimbal",
                "Show Limit Values",
                true,
                "Show numeric gimbal limit values.");

            _turretGimbalShowLimitTicks = Config.Bind(
                "Turret Gimbal",
                "Show Limit Ticks",
                true,
                "Draw ticks at the gimbal limits and at zero where applicable.");

            _turretGimbalShowGaugeFill = Config.Bind(
                "Turret Gimbal",
                "Show Gauge Fill",
                true,
                "Draw a subtle filled band across the allowed azimuth/elevation range.");

            _turretGimbalDualGunnerLayout = Config.Bind(
                "Turret Gimbal",
                "Dual Gunner Layout",
                DualGunnerLayout.SeparateLimitRows,
                "Layout for two-turret stations such as the Ibis. SeparateLimitRows keeps AZ/EL boxes with per-gunner limit rows. PerGunnerBoxes uses the left box for L and the right box for R. PerGunnerGauges draws a separate gauge for each gunner.");

            _turretGimbalPrimaryColor = Config.Bind(
                "Turret Gimbal",
                "Primary Color",
                new Color(0.08f, 1f, 0.22f, 1f),
                "Color of the gimbal boxes, shared limits, and the first turret's marker.");

            _turretGimbalSecondaryColor = Config.Bind(
                "Turret Gimbal",
                "Secondary Color",
                new Color(1f, 0.72f, 0.16f, 1f),
                "Color of the second turret's marker and numeric row.");

            _turretGimbalPixelTextColor = Config.Bind(
                "Turret Gimbal",
                "Pixelated Text Color",
                new Color(0.08f, 1f, 0.22f, 1f),
                "Color of all Pixelated labels, numeric rows, and limit values.");

            _turretGimbalLimitsWarning = Config.Bind(
                "Turret Gimbal",
                "Limits Warning",
                true,
                "Show a LIMITS warning when the selected turret cannot reach the commanded aim.");

            _turretGimbalLimitsWarningColor = Config.Bind(
                "Turret Gimbal",
                "Limits Warning Color",
                new Color(1f, 0.12f, 0.08f, 1f),
                "Color of the LIMITS warning.");

            _turretGimbalLimitsWarningPosition = Config.Bind(
                "Turret Gimbal",
                "Limits Warning Position",
                LimitsWarningPosition.AboveCrosshair,
                "Above Crosshair: centered just above the aim point. Gimbal Boxes: inside both gimbal boxes. Bottom Center: centered near the bottom of the FLIR window.");

            _turretGimbalLimitsOffsetX = Config.Bind(
                "Turret Gimbal",
                "Limits Warning Offset X",
                0f,
                new ConfigDescription(
                    "Horizontal LIMITS warning offset in screen pixels.",
                    new AcceptableValueRange<float>(-400f, 400f)));

            _turretGimbalLimitsOffsetY = Config.Bind(
                "Turret Gimbal",
                "Limits Warning Offset Y",
                0f,
                new ConfigDescription(
                    "Vertical LIMITS warning offset in screen pixels.",
                    new AcceptableValueRange<float>(-400f, 400f)));

            _turretGimbalLimitsFlash = Config.Bind(
                "Turret Gimbal",
                "Flash Limits Warning",
                true,
                "Flash the LIMITS warning. Disable for a static warning for accessibility.");

            _turretGimbalLimitsFlashRate = Config.Bind(
                "Turret Gimbal",
                "Limits Warning Flash Rate",
                2f,
                new ConfigDescription(
                    "LIMITS warning flashes per second.",
                    new AcceptableValueRange<float>(0.25f, 5f)));

            _turretGimbalLimitsTextSize = Config.Bind(
                "Turret Gimbal",
                "Limits Warning Text Size",
                28f,
                new ConfigDescription(
                    "LIMITS warning text height in screen pixels.",
                    new AcceptableValueRange<float>(12f, 64f)));

            _turretGimbalLimitsThreshold = Config.Bind(
                "Turret Gimbal",
                "Limits Warning Threshold",
                1f,
                new ConfigDescription(
                    "Degrees beyond a gimbal limit before LIMITS appears.",
                    new AcceptableValueRange<float>(0.25f, 10f)));

            _turretGimbalAimDiagnostics = Config.Bind(
                "Turret Gimbal",
                "Plan View Aim Diagnostics",
                true,
                "Show COINCIDENCE and stall-based LIMITS labels in the turret plan view.");

            _turretGimbalAimErrorThreshold = Config.Bind(
                "Turret Gimbal",
                "Aim Error Threshold",
                3f,
                new ConfigDescription(
                    "Aim error in degrees before COINCIDENCE appears.",
                    new AcceptableValueRange<float>(0.5f, 30f)));

            _turretGimbalAimStallSpeed = Config.Bind(
                "Turret Gimbal",
                "Aim Stall Speed",
                2f,
                new ConfigDescription(
                    "Turret angular speed in degrees per second below which a moving command is considered stalled.",
                    new AcceptableValueRange<float>(0.1f, 30f)));

            _turretGimbalCoincidenceColor = Config.Bind(
                "Turret Gimbal",
                "Coincidence Warning Color",
                new Color(1f, 0.72f, 0.12f, 1f),
                "Color of the COINCIDENCE label.");

            _hideOwnWeapons = Config.Bind(
                "Weapons",
                "Hide Own Weapons In Cockpit",
                true,
                "Hide the local aircraft's weapons, stores, and pylons while FLIR is active.");

            _showPerformanceStats = Config.Bind(
                "Advanced",
                "Show Performance Stats",
                false,
                "Log the configured feed, contour, and target update rates once per second.");

            _podToggleKey = Config.Bind(
                "Targeting Pod",
                "Toggle Pod Key",
                new KeyboardShortcut(KeyCode.P),
                "Enter or leave the targeting pod display.");

            _podSubmodeKey = Config.Bind(
                "Targeting Pod",
                "Cycle Pod Submode Key",
                new KeyboardShortcut(KeyCode.O),
                "Cycle the targeting pod between INFORMATION and DECLUTTER.");

            _podTargetCycleKey = Config.Bind(
                "Targeting Pod",
                "Cycle Pod Target Key",
                new KeyboardShortcut(KeyCode.U),
                "Cycle which selected target is the pod primary. All selected targets stay visible in the pod target list.");

            _podLineCycleKey = Config.Bind(
                "Targeting Pod",
                "Cycle Pod HUD Lines Key",
                new KeyboardShortcut(KeyCode.I),
                "Cycle Pod HUD Lines through Essential, All, and None. None keeps the TD cursor and target symbology visible.");

            _podResetViewKey = Config.Bind(
                "Targeting Pod",
                "Reset Pod View Key",
                new KeyboardShortcut(KeyCode.Y),
                "Reset the pod FOV and re-lock the newest selected target.");

            _podHideGameTurretHud = Config.Bind(
                "Targeting Pod",
                "Hide Game Turret HUD In TGP",
                true,
                "Hide the game turret/gimbal HUD while the targeting pod is active. The rest of the game HUD remains visible.");

            _podKeepNightVision = Config.Bind(
                "Targeting Pod",
                "Keep Game Night Vision In TGP",
                true,
                "Keep the normal in-game night vision active while the targeting pod is active.");

            _podLockCockpitFov = Config.Bind(
                "Targeting Pod",
                "Lock Cockpit FOV In TGP",
                false,
                "Opt-in: freeze the cockpit/HMD FOV while the pod is active. Off by default so the game's normal cockpit FOV and zoom controls keep working.");

            _podDefaultSubmode = Config.Bind(
                "Targeting Pod",
                "Default Submode",
                PodSubmode.Information,
                "Submode selected when targeting pod mode is entered. Changing it while the pod is active also forces the live pod submode.");

            _podAutoEnableFlir = Config.Bind(
                "Targeting Pod",
                "Auto Enable FLIR",
                true,
                "Switch to FLIR when targeting pod mode is entered while vision is off or in another mode.");

            _podRestoreVisionMode = Config.Bind(
                "Targeting Pod",
                "Restore Vision Mode",
                true,
                "Restore the previous vision mode when targeting pod mode exits.");

            _podHmdPlacement = Config.Bind(
                "Targeting Pod",
                "Pod HMD Placement",
                PodHmdPlacement.BottomRight,
                "Where the targeting-pod display sits on screen. The normal HMD stays centered.");

            _podPanelSize = Config.Bind(
                "Targeting Pod",
                "Pod Panel Size",
                0.30f,
                new ConfigDescription(
                    "Targeting-pod panel height as a fraction of the screen. The width follows the feed aspect and is capped by Pod Panel Max Width.",
                    new AcceptableValueRange<float>(0.15f, 0.55f)));

            _podPanelMaxWidth = Config.Bind(
                "Targeting Pod",
                "Pod Panel Max Width",
                0.34f,
                new ConfigDescription(
                    "Maximum targeting-pod panel width as a fraction of the screen.",
                    new AcceptableValueRange<float>(0.15f, 0.6f)));

            _podHmdMargin = Config.Bind(
                "Targeting Pod",
                "Pod HMD Margin",
                0.02f,
                new ConfigDescription(
                    "Screen-edge margin used by the corner placements, as a fraction of the screen.",
                    new AcceptableValueRange<float>(0f, 0.2f)));

            _podFeedWidthPixels = Config.Bind(
                "Targeting Pod",
                "Pod Feed Width Pixels",
                1920,
                new ConfigDescription(
                    "Native targeting-pod feed width. Higher values improve large-HMD sharpness.",
                    new AcceptableValueRange<int>(640, 4096)));

            _podFeedHeightPixels = Config.Bind(
                "Targeting Pod",
                "Pod Feed Height Pixels",
                1080,
                new ConfigDescription(
                    "Native targeting-pod feed height.",
                    new AcceptableValueRange<int>(360, 2160)));

            _podOffsetXPixels = Config.Bind(
                "Targeting Pod",
                "Pod HMD Offset X Pixels",
                0f,
                new ConfigDescription(
                    "Horizontal pod HMD projection offset in native pixels, applied after the placement preset.",
                    new AcceptableValueRange<float>(-2048f, 2048f)));

            _podOffsetYPixels = Config.Bind(
                "Targeting Pod",
                "Pod HMD Offset Y Pixels",
                0f,
                new ConfigDescription(
                    "Vertical pod HMD projection offset in native pixels, applied after the placement preset.",
                    new AcceptableValueRange<float>(-2048f, 2048f)));

            _podMinFov = Config.Bind(
                "Targeting Pod",
                "Minimum Pod FOV",
                1.5f,
                new ConfigDescription(
                    "Legacy minimum FOV. The Pod Max Zoom setting takes precedence when it requires a narrower FOV.",
                    new AcceptableValueRange<float>(0.5f, 45f)));

            _podTgpMaxZoom = Config.Bind(
                "Targeting Pod",
                "Pod Max Zoom",
                40f,
                new ConfigDescription(
                    "Minimum pod zoom multiplier. The pod FOV is clamped to base FOV divided by this value, independent of optical-pod aircraft tokens.",
                    new AcceptableValueRange<float>(10f, 60f)));

            _podTrackResponse = Config.Bind(
                "Targeting Pod",
                "Pod Track Response",
                30f,
                new ConfigDescription(
                    "Primary-target tracking response in per-second units. Higher values lock faster and reduce drift; lower values add smoothing.",
                    new AcceptableValueRange<float>(1f, 60f)));

            _podSlewRate = Config.Bind(
                "Targeting Pod",
                "Slew Rate",
                240f,
                new ConfigDescription(
                    "Maximum pod slew rate in degrees per second. Target changes get a temporary boost above this value.",
                    new AcceptableValueRange<float>(30f, 720f)));

            _podSlewSmoothing = Config.Bind(
                "Targeting Pod",
                "Slew Smoothing",
                0.05f,
                new ConfigDescription(
                    "Slew smoothing time constant in seconds. Lower values are snappier; 0 disables the extra smoothing term.",
                    new AcceptableValueRange<float>(0f, 2f)));

            _podTrackLead = Config.Bind(
                "Targeting Pod",
                "Track Lead",
                0.12f,
                new ConfigDescription(
                    "Seconds of target velocity used to lead the pod line of sight. Higher values reduce lag on crossing targets.",
                    new AcceptableValueRange<float>(0f, 0.75f)));

            _podAutoAcquire = Config.Bind(
                "Targeting Pod",
                "Auto Acquire Target",
                true,
                "When the game target list is empty, acquire the nearest revealed enemy near the pod line of sight within Auto Acquire Range. This only drives the pod display and never changes the game weapon target list.");

            _podAutoAcquireRange = Config.Bind(
                "Targeting Pod",
                "Auto Acquire Range",
                10000f,
                new ConfigDescription(
                    "Maximum range in meters for automatic pod target acquisition. Default 10 km. Auto-acquire never selects targets beyond this range, and the value is clamped to the TD/Contour range.",
                    new AcceptableValueRange<float>(1000f, 40000f)));

            _podAutoAcquireRequiresContact = Config.Bind(
                "Targeting Pod",
                "Auto Acquire Requires Map Contact",
                true,
                "Only auto-acquire enemies that are already revealed or tracked by your faction on the map. Disable to allow any enemy within Auto Acquire Range.");

            _podHudColorPreset = Config.Bind(
                "Targeting Pod",
                "Pod HUD Color Preset",
                PodHudColorPreset.Green,
                "Preset for pod HUD text, box, and line colors. Manual color changes switch this to Custom.");

            _podHudColor = Config.Bind(
                "Targeting Pod",
                "Pod HUD Text Color",
                new Color(0.15f, 1f, 0.35f, 1f),
                "Color of the targeting-pod HUD text and line symbology.");

            _podHudOpacity = Config.Bind(
                "Targeting Pod",
                "Pod HUD Opacity",
                1f,
                new ConfigDescription(
                    "Targeting-pod HUD opacity.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _podHudScale = Config.Bind(
                "Targeting Pod",
                "Pod HUD Scale",
                1f,
                new ConfigDescription(
                    "Targeting-pod HUD symbology scale.",
                    new AcceptableValueRange<float>(0.5f, 2f)));

            _podHudUnits = Config.Bind(
                "Targeting Pod",
                "Pod HUD Units",
                PodUnits.Imperial,
                "Imperial uses knots, feet, feet per minute, and nautical miles. Metric uses km/h, meters, m/s, and km.");

            _podHudFontStyle = Config.Bind(
                "Targeting Pod",
                "Pod HUD Font",
                PodHudFontStyle.Smooth,
                "Smooth uses a system monospaced font. Pixelated uses the bundled pod font atlas with point filtering.");

            _podHudBoxStyle = Config.Bind(
                "Targeting Pod",
                "Pod HUD Boxes",
                PodHudBoxStyle.Text,
                "Off draws text only. Text draws a background behind every string. GroupPanels draws one panel behind each data group.");

            _podHudBoxStyleMigrated = Config.Bind(
                "Advanced",
                "Pod HUD Box Style Migrated",
                false,
                "Internal marker: the old GroupPanels default was migrated to Text once.");

            _podHudColorPresetInitialized = Config.Bind(
                "Advanced",
                "Pod HUD Color Preset Initialized",
                false,
                "Internal marker: pod HUD color preset defaults were initialized once.");

            _podEdgeCuesMigrated = Config.Bind(
                "Advanced",
                "Pod Edge Cues Migrated",
                false,
                "Internal marker: the old default edge cues were disabled once.");

            _pod425DefaultsMigrated = Config.Bind(
                "Advanced",
                "Pod 4.2.5 Defaults Migrated",
                false,
                "Internal marker: cockpit FOV lock and pod slew defaults were corrected once.");

            _podHudTextShadow = Config.Bind(
                "Targeting Pod",
                "Pod HUD Text Shadow",
                true,
                "Draw a dark shadow behind pod HUD text for readability over bright FLIR scenes.");

            _podHudBoxOpacity = Config.Bind(
                "Targeting Pod",
                "Pod HUD Box Opacity",
                0.22f,
                new ConfigDescription(
                    "Opacity of pod HUD text and group box backgrounds.",
                    new AcceptableValueRange<float>(0f, 0.9f)));

            _podHudBoxColor = Config.Bind(
                "Targeting Pod",
                "Pod HUD Box Color",
                new Color(0f, 0f, 0f, 1f),
                "Color of pod HUD text and group box backgrounds.");

            _podHudBoxPadding = Config.Bind(
                "Targeting Pod",
                "Pod HUD Box Padding",
                0.18f,
                new ConfigDescription(
                    "Text box padding in font-height units.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _podHudBoxBorder = Config.Bind(
                "Targeting Pod",
                "Pod HUD Box Borders",
                true,
                "Draw a thin border around pod HUD text and group boxes.");

            _podHudLineMode = Config.Bind(
                "Targeting Pod",
                "Pod HUD Lines",
                PodHudLineMode.Essential,
                "Essential draws only the reticle, target box, FPM, and waterline. All uses the individual line toggles below. None hides non-target pod lines; the TD cursor and target symbology stay visible while Show Target Symbols is on.");

            _podHudLineThickness = Config.Bind(
                "Targeting Pod",
                "Pod HUD Line Thickness",
                1.1f,
                new ConfigDescription(
                    "Thickness multiplier for pod HUD lines.",
                    new AcceptableValueRange<float>(0.5f, 3f)));

            _podHudLineOpacity = Config.Bind(
                "Targeting Pod",
                "Pod HUD Line Opacity",
                0.8f,
                new ConfigDescription(
                    "Opacity multiplier for pod HUD lines.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _podHudFixedSymbology = Config.Bind(
                "Targeting Pod",
                "Pod HUD Fixed Symbology",
                true,
                "Keep the TD cursor and target boxes at a fixed screen size. Only the FLIR image and contour positions change with pod zoom.");

            _podTdCursorStyle = Config.Bind(
                "Targeting Pod",
                "Pod TD Cursor",
                PodTdCursorStyle.Designator,
                "TD cursor style used for secondary targets. Marker uses the F8 crosshair marker texture; Designator is the full gate/corner/crosshair style.");

            _podTdCursorScale = Config.Bind(
                "Targeting Pod",
                "Pod TD Cursor Scale",
                1f,
                new ConfigDescription(
                    "Scale of the pod TD cursor.",
                    new AcceptableValueRange<float>(0.4f, 3f)));

            _podTdGateSize = Config.Bind(
                "Targeting Pod",
                "TD Gate Size",
                1f,
                new ConfigDescription(
                    "Designator acquisition gate size multiplier.",
                    new AcceptableValueRange<float>(0.5f, 2f)));

            _podTdCornerLength = Config.Bind(
                "Targeting Pod",
                "TD Corner Length",
                0.42f,
                new ConfigDescription(
                    "Designator corner bracket length.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _podTdGap = Config.Bind(
                "Targeting Pod",
                "TD Gap",
                0.26f,
                new ConfigDescription(
                    "Designator center gap.",
                    new AcceptableValueRange<float>(0.05f, 0.7f)));

            _podTdLineThickness = Config.Bind(
                "Targeting Pod",
                "TD Line Thickness",
                1.35f,
                new ConfigDescription(
                    "Designator line thickness multiplier.",
                    new AcceptableValueRange<float>(0.5f, 3f)));

            _podTdDotSize = Config.Bind(
                "Targeting Pod",
                "TD Dot Size",
                0.18f,
                new ConfigDescription(
                    "Designator center dot size.",
                    new AcceptableValueRange<float>(0.05f, 0.6f)));

            _podTdOpacity = Config.Bind(
                "Targeting Pod",
                "TD Opacity",
                0.9f,
                new ConfigDescription(
                    "Designator opacity.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _podTdSecondaryScale = Config.Bind(
                "Targeting Pod",
                "TD Secondary Scale",
                0.72f,
                new ConfigDescription(
                    "Designator scale for secondary targets.",
                    new AcceptableValueRange<float>(0.4f, 1.2f)));

            _podTdShowGate = Config.Bind(
                "Targeting Pod",
                "TD Show Gate",
                true,
                "Draw the designator acquisition gate.");

            _podTdShowCornerTicks = Config.Bind(
                "Targeting Pod",
                "TD Show Corner Ticks",
                true,
                "Draw designator corner brackets.");

            _podTdShowCrosshair = Config.Bind(
                "Targeting Pod",
                "TD Show Crosshair",
                true,
                "Draw the designator center crosshair.");

            _podTdShowCenterDot = Config.Bind(
                "Targeting Pod",
                "TD Show Center Dot",
                true,
                "Draw the designator center dot.");

            _podTdShowLabel = Config.Bind(
                "Targeting Pod",
                "TD Show Label",
                true,
                "Show the designator TD/number label.");

            _podTdShowLockState = Config.Bind(
                "Targeting Pod",
                "TD Show Lock State",
                true,
                "Show LOCK, LOST, INR, or AREA under the designator.");

            _podTdShowRange = Config.Bind(
                "Targeting Pod",
                "TD Show Range",
                false,
                "Show target range text under the designator.");

            _podTdShowBearing = Config.Bind(
                "Targeting Pod",
                "TD Show Bearing",
                false,
                "Show target bearing text under the designator.");

            _podTdShowClass = Config.Bind(
                "Targeting Pod",
                "TD Show Class",
                false,
                "Show target class text under the designator.");

            _podTdShowSecondaryLabels = Config.Bind(
                "Targeting Pod",
                "TD Show Secondary Labels",
                true,
                "Show the target-list number on secondary designators.");

            _podTdLostColor = Config.Bind(
                "Targeting Pod",
                "TD Lost Color",
                new Color(1f, 0.62f, 0.3f, 1f),
                "Designator color for lost/inertial tracks.");

            _podTdCursorMigrated = Config.Bind(
                "Advanced",
                "Pod TD Cursor 4.3.1 Migrated",
                false,
                "Internal marker: the old Circle default was moved to the full Designator style once.");

            _podOverlayRange = Config.Bind(
                "Targeting Pod",
                "Pod TD/Contour Range",
                40000f,
                new ConfigDescription(
                    "Maximum range for TGP target designator and FLIR contour overlay.",
                    new AcceptableValueRange<float>(1000f, 60000f)));

            _podTdContourOverlay = Config.Bind(
                "Targeting Pod",
                "TD Overlay FLIR Contour",
                true,
                "Draw the FLIR contour for the pod primary/designated target.");

            _podShowReticle = Config.Bind(
                "Targeting Pod",
                "Show LOS Reticle",
                true,
                "Show the pod line-of-sight reticle.");

            _podShowFpm = Config.Bind(
                "Targeting Pod",
                "Show Flight Path Marker",
                true,
                "Show the pod flight path marker.");

            _podShowWaterline = Config.Bind(
                "Targeting Pod",
                "Show Waterline",
                true,
                "Show the pod waterline symbol.");

            _podShowHeading = Config.Bind(
                "Targeting Pod",
                "Show Heading Box",
                true,
                "Show the heading box in the All line mode.");

            _podShowBankScale = Config.Bind(
                "Targeting Pod",
                "Show Bank Scale",
                false,
                "Show the bank scale in the All line mode.");

            _podShowWptSymbol = Config.Bind(
                "Targeting Pod",
                "Show WPT Symbol",
                true,
                "Show the waypoint diamond and edge cue in the All line mode.");

            _podShowEdgeCues = Config.Bind(
                "Targeting Pod",
                "Show Edge Cues",
                false,
                "Show edge cues for off-screen targets and waypoints.");

            _podShowSteering = Config.Bind(
                "Targeting Pod",
                "Show Steering Cue",
                false,
                "Show the waypoint steering line in the All line mode.");

            _podShowZoom = Config.Bind(
                "Targeting Pod",
                "Show Pod Zoom Readout",
                true,
                "Show the current pod FOV and zoom multiplier.");

            _podShowSubmode = Config.Bind(
                "Targeting Pod",
                "Show Submode Label",
                true,
                "Show INFO or DECL in the pod HUD.");

            _podShowFlight = Config.Bind(
                "Targeting Pod",
                "Show Flight Data",
                true,
                "Show IAS, altitude, Mach, G, and vertical speed in INFORMATION.");

            _podShowNavigation = Config.Bind(
                "Targeting Pod",
                "Show Navigation",
                true,
                "Show WPT, STPT, bearing, range, and time-to-go in INFORMATION.");

            _podShowTarget = Config.Bind(
                "Targeting Pod",
                "Show Target Symbols",
                true,
                "Show the primary target box, TD diamond, and acquisition cue.");

            _podShowTargetList = Config.Bind(
                "Targeting Pod",
                "Show Target List",
                true,
                "List every target selected in the game target list and draw secondary target markers.");

            _podTargetListMax = Config.Bind(
                "Targeting Pod",
                "Target List Max Rows",
                12,
                new ConfigDescription(
                    "Maximum selected targets listed in the pod HUD. F11 > Pod always lists every selected target.",
                    new AcceptableValueRange<int>(1, 12)));

            _podShowTrackMode = Config.Bind(
                "Targeting Pod",
                "Show Track Mode",
                true,
                "Show POINT, INR, LST, and track-valid status.");

            _podShowLaser = Config.Bind(
                "Targeting Pod",
                "Show Laser Status",
                true,
                "Show derived laser arm/ready/fire/track/range status and laser code.");

            _podShowAg = Config.Bind(
                "Targeting Pod",
                "Show A-G Range Time",
                true,
                "Show air-to-ground range, slant range, TOF, TTR, TTI, and LAR.");

            _podShowSensor = Config.Bind(
                "Targeting Pod",
                "Show Sensor Status",
                true,
                "Show slaved/boresight, ground stabilize, and track status.");

            _podLaserCode = Config.Bind(
                "Targeting Pod",
                "Laser Code",
                "1688",
                "Four-digit laser code shown on the pod HUD. Nuclear Option does not expose a native code field.");

            _podAimpointOffsetRight = Config.Bind(
                "Targeting Pod",
                "Aimpoint Offset Right",
                0f,
                new ConfigDescription(
                    "Offset aimpoint marker to the right of the target in meters.",
                    new AcceptableValueRange<float>(-500f, 500f)));

            _podAimpointOffsetUp = Config.Bind(
                "Targeting Pod",
                "Aimpoint Offset Up",
                0f,
                new ConfigDescription(
                    "Offset aimpoint marker above the target in meters.",
                    new AcceptableValueRange<float>(-500f, 500f)));

            _podContourScope = Config.Bind(
                "Targeting Pod",
                "Pod Contour Scope",
                TargetContourScope.SelectedTarget,
                "Contour scope used while targeting pod mode is active.");

            _odsEnabled = Config.Bind(
                "Onboard Defense",
                "Enable Onboard Defense System",
                false,
                "Show the optional ODS sidecar panel. The panel attaches to the left edge of the active HMD or targeting pod display. Off by default.");

            _odsSide = Config.Bind(
                "Onboard Defense",
                "ODS Side",
                OdsSide.Left,
                "Side of the active HMD/pod display used for the ODS panel. Auto flips to the right when there is not enough room on the left.");

            _odsVerticalPlacement = Config.Bind(
                "Onboard Defense",
                "ODS Vertical Placement",
                OdsVerticalPlacement.Top,
                "Vertical placement of the ODS panel: Top, Middle, or Bottom.");

            _odsScale = Config.Bind(
                "Onboard Defense",
                "ODS Scale",
                1f,
                new ConfigDescription(
                    "Scale multiplier for the whole ODS panel, including its ring and lines. " +
                    "Text follows the panel size.",
                    new AcceptableValueRange<float>(0.5f, 1.5f)));

            _odsCompact = Config.Bind(
                "Onboard Defense",
                "ODS Compact",
                true,
                "Use a smaller, tighter ODS panel. Turn off for the original full-size ring.");

            _odsWidthFraction = Config.Bind(
                "Onboard Defense",
                "ODS Width Fraction",
                0.26f,
                new ConfigDescription(
                    "ODS panel width as a fraction of the active HMD/pod display width.",
                    new AcceptableValueRange<float>(0.20f, 0.45f)));

            _odsHeightFraction = Config.Bind(
                "Onboard Defense",
                "ODS Height Fraction",
                0.52f,
                new ConfigDescription(
                    "ODS panel height as a fraction of the active HMD/pod display height.",
                    new AcceptableValueRange<float>(0.35f, 0.85f)));

            _odsOverlap = Config.Bind(
                "Onboard Defense",
                "ODS Overlap",
                0f,
                new ConfigDescription(
                    "Horizontal overlap between the ODS panel and the active display. 0 makes the borders touch.",
                    new AcceptableValueRange<float>(0f, 0.08f)));

            _odsOpacity = Config.Bind(
                "Onboard Defense",
                "ODS Opacity",
                0.95f,
                new ConfigDescription(
                    "Maximum ODS opacity while a missile warning is active.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _odsIdleDim = Config.Bind(
                "Onboard Defense",
                "ODS Idle Dim",
                0.75f,
                new ConfigDescription(
                    "Opacity multiplier when no missile warning is active.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            _odsBackgroundOpacity = Config.Bind(
                "Onboard Defense",
                "ODS Background Opacity",
                0.85f,
                new ConfigDescription(
                    "Opacity of the dark ODS panel background.",
                    new AcceptableValueRange<float>(0f, 1f)));

            _odsLineThickness = Config.Bind(
                "Onboard Defense",
                "ODS Line Thickness",
                1.25f,
                new ConfigDescription(
                    "ODS ring, tick, and missile-line thickness multiplier.",
                    new AcceptableValueRange<float>(0.5f, 3f)));

            _odsFontScale = Config.Bind(
                "Onboard Defense",
                "ODS Font Scale",
                1f,
                new ConfigDescription(
                    "Scale of ODS labels and the heading readout.",
                    new AcceptableValueRange<float>(0.5f, 1.5f)));

            _odsCornerRadius = Config.Bind(
                "Onboard Defense",
                "ODS Corner Radius",
                0.08f,
                new ConfigDescription(
                    "ODS panel corner rounding as a fraction of the smaller panel dimension.",
                    new AcceptableValueRange<float>(0f, 0.2f)));

            _odsRangeKm = Config.Bind(
                "Onboard Defense",
                "ODS Range (km)",
                10f,
                new ConfigDescription(
                    "Top-down ODS range across the display. The outer ring is half this value from the aircraft. Default 10 km across.",
                    new AcceptableValueRange<float>(2f, 40f)));

            _odsColorFollowsPodHud = Config.Bind(
                "Onboard Defense",
                "ODS Color Follows Pod HUD",
                true,
                "Use the active Pod HUD Color Preset for the ODS ring, ticks, labels, and ODS label. Disable to use ODS Ring Color as a manual override.");

            _odsShowLabel = Config.Bind(
                "Onboard Defense",
                "Show ODS Label",
                true,
                "Show the small ODS label inside the panel.");

            _odsShowHeading = Config.Bind(
                "Onboard Defense",
                "Show Heading Box",
                true,
                "Show the blue current-heading box at the top of the ODS.");

            _odsShowRingLabels = Config.Bind(
                "Onboard Defense",
                "Show Ring Labels",
                true,
                "Show the 0-330 degree labels around the compass ring.");

            _odsShowMissileLines = Config.Bind(
                "Onboard Defense",
                "Show Missile Lines",
                true,
                "Draw a line from the center to each missile marker.");

            _odsShowOwnShip = Config.Bind(
                "Onboard Defense",
                "Show Own Ship",
                true,
                "Draw a small center symbol rotated to the aircraft's current heading.");

            _odsShowRangeLabels = Config.Bind(
                "Onboard Defense",
                "Show Range Labels",
                false,
                "Show a small range label in the ODS panel. Off by default to keep the display clean.");

            _odsMaxContacts = Config.Bind(
                "Onboard Defense",
                "Max Contacts",
                8,
                new ConfigDescription(
                    "Maximum missile contacts drawn on the ODS.",
                    new AcceptableValueRange<int>(1, 16)));

            _odsAlertFlash = Config.Bind(
                "Onboard Defense",
                "Alert Flash",
                true,
                "Flash the ODS while a missile warning is active.");

            _odsAlertFlashRate = Config.Bind(
                "Onboard Defense",
                "Alert Flash Rate",
                1.5f,
                new ConfigDescription(
                    "ODS alert flashes per second.",
                    new AcceptableValueRange<float>(0.5f, 5f)));

            _odsRingColor = Config.Bind(
                "Onboard Defense",
                "Ring Color",
                new Color(0.35f, 1f, 0.55f, 1f),
                "Color of the ODS compass ring, ticks, and labels.");

            _odsHeadingColor = Config.Bind(
                "Onboard Defense",
                "Heading Color",
                new Color(0.20f, 0.80f, 1f, 1f),
                "Color of the current-heading box.");

            _odsMissileColor = Config.Bind(
                "Onboard Defense",
                "Missile Color",
                new Color(1f, 0.20f, 0.15f, 1f),
                "Color of missile markers and lines.");

            _odsAlertColor = Config.Bind(
                "Onboard Defense",
                "ODS Alert Color",
                new Color(1f, 0.12f, 0.10f, 1f),
                "Color forced on the ODS ring, labels, and heading while a missile warning is active.");

            _odsDefaultsMigrated = Config.Bind(
                "Advanced",
                "ODS 4.3.1 Defaults Migrated",
                false,
                "Internal marker: the ODS panel was shrunk and its line thickness adjusted once.");

            MarkAdvanced(
                _logRendererReport,
                _startupDuration,
                _startupDelay,
                _startupPixelScale,
                _startupPixelSoftness,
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
                _standardPixelSoftness,
                _podDigitalZoomPixelation,
                _podMaxZoomPixelScale,
                _podPixelationStartZoom,
                _podPixelSoftness,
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
                _targetContourColor,
                _targetContourThickness,
                _targetContourOpacity,
                _targetContourSmoothing,
                _targetContourMaskFlipY,
                _targetContourKeepPrevious,
                _targetContourMaxTargets,
                _turretGimbalShowDoorGunners,
                _turretGimbalMarginX,
                _turretGimbalMarginY,
                _turretGimbalLineThickness,
                _turretGimbalAimMarkerSize,
                _turretGimbalGlyphHeight,
                _turretGimbalBackgroundOpacity,
                _turretGimbalShowLabels,
                _turretGimbalShowAngles,
                _turretGimbalShowLimits,
                _turretGimbalShowLimitTicks,
                _turretGimbalShowGaugeFill,
                _turretGimbalDualGunnerLayout,
                _turretGimbalLimitsOffsetX,
                _turretGimbalLimitsOffsetY,
                _turretGimbalLimitsFlashRate,
                _turretGimbalLimitsTextSize,
                _turretGimbalLimitsThreshold,
                _showPerformanceStats);

            MarkAllAdvancedExcept(
                _mode,
                _toggleKey,
                _settingsKey,
                _showNotification);

            _arCanopyEnabled = Config.Bind(
                "AR Canopy",
                "Enable AR Canopy",
                false,
                "Overlay the normal vision feed on the rendered canopy while you are in " +
                "the local cockpit. The cockpit and normal game HUD stay visible, and the " +
                "normal Off/FLIR/CCTV/Light Amp mode drives the feed. This does not change " +
                "G limits, blackout, flight physics, damage, or the targeting pod.");
            _arCanopyHudOverlay = Config.Bind(
                "AR Canopy",
                "Overlay AR Canopy HUD",
                false,
                "Draw the optional AR Canopy HUD on top of the normal game HUD. The " +
                "normal game HUD is never hidden, replaced, or recolored. Requires " +
                "Enable AR Canopy.");

            _referenceHudEnabled = Config.Bind(
                "AR Canopy",
                "Reference HUD Enabled",
                false,
                "Draw the configurable reference HUD on the canopy. While it is active " +
                "the base game flight HUD, combat markers, and weapon panels are hidden. " +
                "Warnings, chat, and the kill feed stay visible. Off means the base game " +
                "HUD is the only HUD.");

            _referenceHudStyle = Config.Bind(
                "AR Canopy",
                "Reference HUD Style",
                ReferenceHudStyle.Auto,
                "Auto selects Tomcat/Viper/Hornet/Herc/Thunder from the loaded aircraft. " +
                "Tomcat, Viper, Hornet, Herc, Thunder, or Generic override it globally.");

            _referenceHudFont = Config.Bind(
                "AR Canopy",
                "Reference HUD Font",
                ReferenceHudFontMode.Auto,
                "Auto uses Smooth for most aircraft and Pixelated for the Hornet. " +
                "Smooth or Pixelated forces the font globally.");

            _referenceHudDensity = Config.Bind(
                "AR Canopy",
                "Reference HUD Density",
                ReferenceHudDensity.Information,
                "Information shows the full data blocks. Declutter keeps heading, speed, " +
                "altitude, pitch ladder, FPM, bank, and mode only.");

            _referenceHudScale = Config.Bind(
                "AR Canopy",
                "Reference HUD Scale",
                1f,
                new ConfigDescription(
                    "Scale of the reference HUD.",
                    new AcceptableValueRange<float>(0.5f, 2f)));

            _referenceHudOpacity = Config.Bind(
                "AR Canopy",
                "Reference HUD Opacity",
                1f,
                new ConfigDescription(
                    "Opacity of the reference HUD.",
                    new AcceptableValueRange<float>(0.05f, 1f)));

            _referenceHudColor = Config.Bind(
                "AR Canopy",
                "Reference HUD Color",
                new Color(0.22f, 1f, 0.35f, 1f),
                "Primary reference HUD color.");

            _referenceHudOffsetX = Config.Bind(
                "AR Canopy",
                "Reference HUD Offset X",
                0f,
                new ConfigDescription(
                    "Horizontal reference HUD offset in pixels.",
                    new AcceptableValueRange<float>(-600f, 600f)));

            _referenceHudOffsetY = Config.Bind(
                "AR Canopy",
                "Reference HUD Offset Y",
                0f,
                new ConfigDescription(
                    "Vertical reference HUD offset in pixels.",
                    new AcceptableValueRange<float>(-400f, 400f)));

            _referenceHudPixelScale = Config.Bind(
                "AR Canopy",
                "Reference HUD Pixel Scale",
                1f,
                new ConfigDescription(
                    "Glyph size multiplier for the pixelated font.",
                    new AcceptableValueRange<float>(0.7f, 2f)));

            _referenceHudStyleOverrides = Config.Bind(
                "AR Canopy",
                "Reference HUD Style Overrides",
                string.Empty,
                "Optional token=Style pairs separated by semicolons, for example " +
                "'F-14=Tomcat;F-16=Viper;JF-17=Thunder'.");

            _arCanopyFeedDistanceMode = Config.Bind(
                "AR Canopy",
                "AR Canopy Feed Distance Mode",
                CoffinApertureDistanceMode.Automatic,
                "Automatic places the canopy feed just beyond the cockpit interior so " +
                "the dashboard, seat, and frame occlude it. Manual uses AR Canopy Feed Distance.");
            _arCanopyFeedDistance = Config.Bind(
                "AR Canopy",
                "AR Canopy Feed Distance",
                1.2f,
                new ConfigDescription(
                    "Manual distance in meters from the cockpit camera to the canopy feed surface.",
                    new AcceptableValueRange<float>(0.3f, 12f)));
            _arCanopyFeedOverscan = Config.Bind(
                "AR Canopy",
                "AR Canopy Feed Overscan",
                1.04f,
                new ConfigDescription(
                    "Extra coverage around the canopy feed to prevent world geometry " +
                    "leaking at the viewport edges.",
                    new AcceptableValueRange<float>(1f, 1.25f)));
            _arCanopyFullResolutionFeed = Config.Bind(
                "AR Canopy",
                "AR Canopy Full-Resolution Feed",
#if STA_VULKAN
                false,
#else
                true,
#endif
                "Render the canopy feed at screen resolution instead of the smaller " +
                "configured HMD feed size. Resolution scaling and adaptive resolution still apply.");

            _arCanopyFeedResolutionScale = Config.Bind(
                "AR Canopy",
                "AR Canopy Feed Resolution Scale",
                0.75f,
                new ConfigDescription(
                    "Maximum fraction of screen resolution used by the AR Canopy feed. " +
                    "The feed covers the full canopy view, so this is the main AR Canopy " +
                    "performance control. Resolution scaling and adaptive resolution apply on top.",
                    new AcceptableValueRange<float>(0.25f, 1f)));
            _coffinHudOpacity = Config.Bind(
                "AR Canopy",
                "HUD Opacity",
                1f,
                new ConfigDescription(
                    "Opacity of the optional AR Canopy HUD overlay.",
                    new AcceptableValueRange<float>(0.1f, 1f)));
            _coffinHudScale = Config.Bind(
                "AR Canopy",
                "HUD Scale",
                1f,
                new ConfigDescription(
                    "Scale of the AR Canopy HUD overlay.",
                    new AcceptableValueRange<float>(0.5f, 2f)));
            _coffinHudGaugeSize = Config.Bind(
                "AR Canopy",
                "HUD Gauge Size",
                1f,
                new ConfigDescription(
                    "Size of the circular speed and altitude gauges.",
                    new AcceptableValueRange<float>(0.6f, 1.6f)));
            _coffinHudSpacing = Config.Bind(
                "AR Canopy",
                "HUD Element Spacing",
                1f,
                new ConfigDescription(
                    "Spreads the AR Canopy HUD elements farther from or closer to the " +
                    "screen edges.",
                    new AcceptableValueRange<float>(0.7f, 1.5f)));
            _coffinHudColor = Config.Bind(
                "AR Canopy",
                "HUD Color",
                new Color(0.35f, 1f, 0.52f, 1f),
                "Primary AR Canopy HUD color when Colors > Color Preset is Custom. " +
                "When a preset is active, AR Canopy HUD, gauges, ODS, NEZ, and SHOOT " +
                "colors follow that preset. Target markers use the colors in the F8 " +
                "Crosshair Editor AR Canopy page.");
            _coffinShowSpeedGauge = Config.Bind(
                "AR Canopy",
                "Show Speed Gauge",
                true,
                "Show the left circular speed gauge and Mach/G readouts.");
            _coffinShowAltitudeGauge = Config.Bind(
                "AR Canopy",
                "Show Altitude Gauge",
                true,
                "Show the right circular altitude gauge and radar-altitude/vertical-speed readouts.");
            _coffinIasBuffet = Config.Bind(
                "AR Canopy",
                "IAS Buffet",
                true,
                "Jitter the IAS ring and speed readout during high-angle-of-attack flight.");
            _coffinIasBuffetStrength = Config.Bind(
                "AR Canopy",
                "IAS Buffet Strength",
                1f,
                new ConfigDescription(
                    "Strength of the high-AoA IAS buffet.",
                    new AcceptableValueRange<float>(0f, 2f)));
            _coffinGunSight = Config.Bind(
                "AR Canopy",
                "Gun Sight",
                true,
                "Draw the AR Canopy gun boresight and lead pipper when a gun is selected.");
            _coffinNotchIndicator = Config.Bind(
                "AR Canopy",
                "Notch Indicator",
                true,
                "Draw the base-style ARH/SARH notch direction indicator on the AR Canopy HUD.");
            _coffinOdsNotch = Config.Bind(
                "AR Canopy",
                "ODS Notch Bar",
                true,
                "Draw ARH/SARH notch bars around the AR Canopy ODS compass ring.");
            _coffinShowTargets = Config.Bind(
                "AR Canopy",
                "Show Target Markers",
                true,
                "Draw custom markers for detected enemy aircraft.");
            _coffinIncludeFriendly = Config.Bind(
                "AR Canopy",
                "Include Friendly Markers",
                true,
                "Show friendly air and ground units with distinct friendly markers.");
            _coffinMarkerMaxRange = Config.Bind(
                "AR Canopy",
                "Marker Max Range",
                100000f,
                new ConfigDescription(
                    "Maximum range for AR Canopy air and ground markers in meters.",
                    new AcceptableValueRange<float>(5000f, 200000f)));
            _coffinMaxTargets = Config.Bind(
                "AR Canopy",
                "Max Target Markers",
                32,
                new ConfigDescription(
                    "Maximum total AR Canopy markers drawn at once.",
                    new AcceptableValueRange<int>(1, 64)));
            _coffinMaxAirMarkers = Config.Bind(
                "AR Canopy",
                "Max Air Markers",
                18,
                new ConfigDescription(
                    "Maximum aircraft markers drawn at once.",
                    new AcceptableValueRange<int>(1, 64)));
            _coffinMaxGroundMarkers = Config.Bind(
                "AR Canopy",
                "Max Ground Markers",
                28,
                new ConfigDescription(
                    "Maximum ground-unit markers drawn at once.",
                    new AcceptableValueRange<int>(1, 64)));
            _coffinMaxFriendlyMarkers = Config.Bind(
                "AR Canopy",
                "Max Friendly Markers",
                18,
                new ConfigDescription(
                    "Maximum friendly markers drawn at once.",
                    new AcceptableValueRange<int>(1, 64)));
            _coffinShowNez = Config.Bind(
                "AR Canopy",
                "Show NEZ Tape",
                true,
                "Show MIN/NEZ/MAX range tape beside the locked target.");
            _coffinShowShoot = Config.Bind(
                "AR Canopy",
                "Show SHOOT Cue",
                true,
                "Flash the locked marker and show SHOOT when the target is in range.");
            _coffinNezFraction = Config.Bind(
                "AR Canopy",
                "NEZ Fraction",
                0.45f,
                new ConfigDescription(
                    "Fraction of maximum range used as the NEZ boundary.",
                    new AcceptableValueRange<float>(0.1f, 0.9f)));
            _coffinNezMaxMultiplier = Config.Bind(
                "AR Canopy",
                "Max Range Multiplier",
                1f,
                new ConfigDescription(
                    "Multiplier applied to the estimated maximum weapon range.",
                    new AcceptableValueRange<float>(0.25f, 3f)));
            _coffinNezMinRange = Config.Bind(
                "AR Canopy",
                "Minimum Shooting Range",
                300f,
                new ConfigDescription(
                    "Minimum shooting range in meters.",
                    new AcceptableValueRange<float>(0f, 3000f)));
            _coffinNezTapeHeight = Config.Bind(
                "AR Canopy",
                "NEZ Tape Height",
                150f,
                new ConfigDescription(
                    "Pixel height of the NEZ range tape.",
                    new AcceptableValueRange<float>(60f, 260f)));
            _coffinShootFlashRate = Config.Bind(
                "AR Canopy",
                "SHOOT Flash Rate",
                6f,
                new ConfigDescription(
                    "Flashes per second for the SHOOT cue and locked marker.",
                    new AcceptableValueRange<float>(0.5f, 20f)));
            _coffinGunShootAngle = Config.Bind(
                "AR Canopy",
                "Gun SHOOT Angle",
                6f,
                new ConfigDescription(
                    "Maximum angle between the gun bore and the lead/target point " +
                    "for a gun SHOOT cue. The base game uses boresight alignment.",
                    new AcceptableValueRange<float>(1f, 30f)));
            _coffinShootColor = Config.Bind(
                "AR Canopy",
                "SHOOT Color",
                new Color(1f, 0.82f, 0.22f, 1f),
                "Color of the SHOOT cue, NEZ marker, and in-range locked flash.");
            _coffinNezColor = Config.Bind(
                "AR Canopy",
                "NEZ Tape Color",
                new Color(0.35f, 1f, 0.52f, 1f),
                "Color of the NEZ range tape.");
            _coffinOdsEnabled = Config.Bind(
                "AR Canopy",
                "AR Canopy ODS Enabled",
                true,
                "Show the optional AR Canopy onboard defense panel when the HUD overlay is enabled.");
            _coffinOdsScale = Config.Bind(
                "AR Canopy",
                "AR Canopy ODS Scale",
                0.55f,
                new ConfigDescription(
                    "Scale multiplier for the whole AR Canopy ODS panel, including its " +
                    "ring and lines. Text follows the panel size.",
                    new AcceptableValueRange<float>(0.25f, 1.5f)));
            _coffinOdsGaugeGap = Config.Bind(
                "AR Canopy",
                "AR Canopy ODS Gauge Gap",
                12f,
                new ConfigDescription(
                    "Minimum pixel gap between the AR Canopy ODS panel and the IAS/ALT gauges.",
                    new AcceptableValueRange<float>(0f, 80f)));
            _coffinOdsSide = Config.Bind(
                "AR Canopy",
                "AR Canopy ODS Side",
                OdsSide.Left,
                "Side used by the AR Canopy ODS panel. Left + Middle keeps it clear " +
                "of the top-left chat and top-right weapon panel.");
            _coffinOdsVerticalPlacement = Config.Bind(
                "AR Canopy",
                "AR Canopy ODS Vertical Placement",
                OdsVerticalPlacement.Middle,
                "Vertical placement of the AR Canopy ODS panel: Top, Middle, or Bottom.");
            _coffinOdsOpacity = Config.Bind(
                "AR Canopy",
                "AR Canopy ODS Opacity",
                0.95f,
                new ConfigDescription(
                    "Maximum opacity of the AR Canopy ODS panel.",
                    new AcceptableValueRange<float>(0.1f, 1f)));
            MarkAdvanced(
                _coffinMarkerMaxRange);

            MarkAdvanced(
                _podToggleKey,
                _podSubmodeKey,
                _podTargetCycleKey,
                _podLineCycleKey,
                _podResetViewKey,
                _podDefaultSubmode,
                _podAutoEnableFlir,
                _podRestoreVisionMode,
                _podHideGameTurretHud,
                _podKeepNightVision,
                _podLockCockpitFov,
                _podHmdPlacement,
                _podPanelSize,
                _podPanelMaxWidth,
                _podHmdMargin,
                _podFeedWidthPixels,
                _podFeedHeightPixels,
                _podOffsetXPixels,
                _podOffsetYPixels,
                _podMinFov,
                _podTgpMaxZoom,
                _podSlewRate,
                _podSlewSmoothing,
                _podTrackResponse,
                _podTrackLead,
                _podAutoAcquire,
                _podAutoAcquireRange,
                _podAutoAcquireRequiresContact,
                _podHudColorPreset,
                _podHudColor,
                _podHudOpacity,
                _podHudScale,
                _podHudUnits,
                _podHudFontStyle,
                _podHudBoxStyle,
                _podHudTextShadow,
                _podHudBoxOpacity,
                _podHudBoxColor,
                _podHudBoxPadding,
                _podHudBoxBorder,
                _podHudLineMode,
                _podHudLineThickness,
                _podHudLineOpacity,
                _podHudFixedSymbology,
                _podTdCursorStyle,
                _podTdCursorScale,
                _podTdGateSize,
                _podTdCornerLength,
                _podTdGap,
                _podTdLineThickness,
                _podTdDotSize,
                _podTdOpacity,
                _podTdSecondaryScale,
                _podTdShowGate,
                _podTdShowCornerTicks,
                _podTdShowCrosshair,
                _podTdShowCenterDot,
                _podTdShowLabel,
                _podTdShowLockState,
                _podTdShowRange,
                _podTdShowBearing,
                _podTdShowClass,
                _podTdShowSecondaryLabels,
                _podTdLostColor,
                _podOverlayRange,
                _podTdContourOverlay,
                _podHudBoxStyleMigrated,
                _podHudColorPresetInitialized,
                _podEdgeCuesMigrated,
                _pod425DefaultsMigrated,
                _podTdCursorMigrated,
                _podShowReticle,
                _podShowFpm,
                _podShowWaterline,
                _podShowHeading,
                _podShowBankScale,
                _podShowWptSymbol,
                _podShowEdgeCues,
                _podShowSteering,
                _podShowZoom,
                _podShowSubmode,
                _podShowFlight,
                _podShowNavigation,
                _podShowTarget,
                _podShowTargetList,
                _podTargetListMax,
                _podShowTrackMode,
                _podShowLaser,
                _podShowAg,
                _podShowSensor,
                _podLaserCode,
                _podAimpointOffsetRight,
                _podAimpointOffsetUp,
                _podContourScope,
                _odsEnabled,
                _odsSide,
                _odsWidthFraction,
                _odsHeightFraction,
                _odsOverlap,
                _odsOpacity,
                _odsIdleDim,
                _odsBackgroundOpacity,
                _odsLineThickness,
                _odsFontScale,
                _odsCornerRadius,
                _odsRangeKm,
                _odsColorFollowsPodHud,
                _odsShowLabel,
                _odsShowHeading,
                _odsShowRingLabels,
                _odsShowMissileLines,
                _odsShowOwnShip,
                _odsShowRangeLabels,
                _odsMaxContacts,
                _odsAlertFlash,
                _odsAlertFlashRate,
                _odsRingColor,
                _odsHeadingColor,
                _odsMissileColor,
                _odsAlertColor,
                _odsDefaultsMigrated);
        }

        private void RemoveObsoleteCanopyGridsFolder()
        {
            try
            {
                string pluginDir = Path.Combine(
                    Paths.PluginPath,
                    "SeeThroughAirframe");
                string folder = Path.Combine(
                    pluginDir,
                    "CanopyGrids");
                if (!Directory.Exists(folder))
                {
                    return;
                }

                string expectedRoot = Path.GetFullPath(pluginDir)
                    .TrimEnd(
                        Path.DirectorySeparatorChar,
                        Path.AltDirectorySeparatorChar) +
                    Path.DirectorySeparatorChar;
                string fullPath = Path.GetFullPath(folder);
                if (!fullPath.StartsWith(
                        expectedRoot,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                Directory.Delete(fullPath, true);
                Logger.LogInfo(
                    "Removed obsolete CanopyGrids folder: " + fullPath);
            }
            catch (Exception exception)
            {
                Logger.LogWarning(
                    "Unable to remove obsolete CanopyGrids folder: " +
                    exception.Message);
            }
        }

        private void EnsureWindowGeometryMigration()
        {            if (_windowGeometryMigrationChecked ||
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

        private void MigrateTargetMarkerDefault()
        {
            if (_targetMarkerDefaultRevision == null ||
                _targetMarkerDefaultRevision.Value >= 1)
            {
                return;
            }

            if (_targetStyle != null &&
                _targetStyle.Value == TargetOutlineStyle.CornerBrackets)
            {
                _targetStyle.Value = TargetOutlineStyle.CustomTexture;
                Logger.LogInfo(
                    "Default target marker migrated to the built-in " +
                    "Octagon/Ring/Caret CustomTexture marker.");
            }

            _targetMarkerDefaultRevision.Value = 1;
            Config.Save();
        }

        private void MigratePodDefaults()
        {
            bool changed = false;
            KeyboardShortcut toggle = _podToggleKey.Value;
            if ((toggle.MainKey == KeyCode.F5 &&
                 !HasAnyModifier(toggle)) ||
                (toggle.MainKey == KeyCode.P &&
                 HasModifier(toggle, KeyCode.RightAlt)))
            {
                _podToggleKey.Value = new KeyboardShortcut(KeyCode.P);
                changed = true;
            }

            KeyboardShortcut submode = _podSubmodeKey.Value;
            if ((submode.MainKey == KeyCode.F4 &&
                 !HasAnyModifier(submode)) ||
                (submode.MainKey == KeyCode.O &&
                 HasModifier(submode, KeyCode.RightAlt)))
            {
                _podSubmodeKey.Value = new KeyboardShortcut(KeyCode.O);
                changed = true;
            }

            KeyboardShortcut target = _podTargetCycleKey.Value;
            if (target.MainKey == KeyCode.F3 &&
                !HasAnyModifier(target))
            {
                _podTargetCycleKey.Value = new KeyboardShortcut(KeyCode.U);
                changed = true;
            }

            if (!_podHudBoxStyleMigrated.Value)
            {
                _podHudBoxStyleMigrated.Value = true;
                if (_podHudBoxStyle.Value == PodHudBoxStyle.GroupPanels)
                {
                    _podHudBoxStyle.Value = PodHudBoxStyle.Text;
                }

                changed = true;
            }

            if (!_podEdgeCuesMigrated.Value)
            {
                _podEdgeCuesMigrated.Value = true;
                if (_podShowEdgeCues.Value)
                {
                    _podShowEdgeCues.Value = false;
                }

                changed = true;
            }

            if (!_pod425DefaultsMigrated.Value)
            {
                _pod425DefaultsMigrated.Value = true;
                if (_podLockCockpitFov.Value)
                {
                    _podLockCockpitFov.Value = false;
                }

                if (_podSlewRate.Value <= 60.01f)
                {
                    _podSlewRate.Value = 240f;
                }

                if (_podTrackResponse.Value <= 18.01f)
                {
                    _podTrackResponse.Value = 30f;
                }

                if (_podSlewSmoothing.Value > 0.001f &&
                    _podSlewSmoothing.Value <= 0.021f)
                {
                    _podSlewSmoothing.Value = 0.05f;
                }

                changed = true;
            }

            if (!_podTdCursorMigrated.Value)
            {
                _podTdCursorMigrated.Value = true;
                if (_podTdCursorStyle.Value == PodTdCursorStyle.Circle)
                {
                    _podTdCursorStyle.Value = PodTdCursorStyle.Designator;
                }

                changed = true;
            }

            if (!_odsDefaultsMigrated.Value)
            {
                _odsDefaultsMigrated.Value = true;
                if (Mathf.Abs(_odsWidthFraction.Value - 0.30f) < 0.001f)
                {
                    _odsWidthFraction.Value = 0.26f;
                }

                if (Mathf.Abs(_odsHeightFraction.Value - 0.60f) < 0.001f)
                {
                    _odsHeightFraction.Value = 0.52f;
                }

                if (Mathf.Abs(_odsLineThickness.Value - 1.2f) < 0.001f)
                {
                    _odsLineThickness.Value = 1.25f;
                }

                if (Mathf.Abs(_odsIdleDim.Value - 0.65f) < 0.001f)
                {
                    _odsIdleDim.Value = 0.75f;
                }

                if (Mathf.Abs(_odsBackgroundOpacity.Value - 0.65f) < 0.001f)
                {
                    _odsBackgroundOpacity.Value = 0.85f;
                }

                changed = true;
            }

            if (changed)
            {
                Config.Save();
                Logger.LogInfo(
                    "Targeting pod defaults migrated: YUIOP keys, Text boxes, " +
                    "cockpit FOV lock off, faster slew/tracking defaults, and the " +
                    "full TD Designator cursor.");
            }

            if (!_podHudColorPresetInitialized.Value)
            {
                _podHudColorPresetInitialized.Value = true;
                changed = true;
                if (!_configExistedAtLoad &&
                    _podHudColorPreset.Value != PodHudColorPreset.Custom)
                {
                    ApplyPodHudColorPreset(
                        _podHudColorPreset.Value,
                        false);
                }
                else if (_configExistedAtLoad &&
                         _podHudColorPreset.Value == PodHudColorPreset.Green)
                {
                    // Preserve colors from configs that predate the preset.
                    _podHudColorPreset.Value = PodHudColorPreset.Custom;
                }
            }
        }

        private static bool HasModifier(
            KeyboardShortcut shortcut,
            KeyCode modifier)
        {
            if (shortcut.Modifiers == null)
            {
                return false;
            }

            foreach (KeyCode value in shortcut.Modifiers)
            {
                if (value == modifier)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasAnyModifier(KeyboardShortcut shortcut)
        {
            if (shortcut.Modifiers == null)
            {
                return false;
            }

            foreach (KeyCode value in shortcut.Modifiers)
            {
                if (value != KeyCode.None)
                {
                    return true;
                }
            }

            return false;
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
            _vulkanPerformanceApplied.Value = true;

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
            _targetStyle.Value = TargetOutlineStyle.CustomTexture;
            _autoExposureUpdateRate.Value = 0.75f;
            _startupEffect.Value = StartupEffect.Instant;
            Config.Save();
            Logger.LogInfo(
                "Applied Vulkan 4.4.0 heavy performance profile: " +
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
                    _standardMaxZoomPixelScale.Value = 0.15f;
                    break;
                case StandardClarityPreset.Medium:
                    _standardResolutionScale.Value = 0.55f;
                    _standardFilterMode.Value = FlirFilterMode.Bilinear;
                    _standardDigitalZoomPixelation.Value = true;
                    _standardPixelationStartZoom.Value = 3f;
                    _standardMaxZoomPixelScale.Value = 0.12f;
                    break;
                case StandardClarityPreset.Ultra:
                    _standardResolutionScale.Value = 1f;
                    _standardFilterMode.Value = FlirFilterMode.Bilinear;
                    _standardDigitalZoomPixelation.Value = false;
                    _standardPixelationStartZoom.Value = 3f;
                    _standardMaxZoomPixelScale.Value = 0.1f;
                    break;
                default:
                    _standardResolutionScale.Value = 0.7f;
                    _standardFilterMode.Value = FlirFilterMode.Bilinear;
                    _standardDigitalZoomPixelation.Value = true;
                    _standardPixelationStartZoom.Value = 3f;
                    _standardMaxZoomPixelScale.Value = 0.1f;
                    break;
            }

            if (save)
            {
                Config.Save();
            }
        }

        private void ResetFlirTone()
        {
            _flirIntensity.Value = 1f;
            _flirGain.Value = 1.1f;
            _flirContrast.Value = 1.25f;
            _flirBrightness.Value = 0.03f;
            _flirGamma.Value = 0.95f;
            _flirBlackLevel.Value = 0.08f;
            _flirNoise.Value = 0.08f;
            _flirScanlines.Value = 0.08f;
            _noiseReduction.Value = 0.35f;
            Config.Save();
            RecordTesterLog("FLIR tone reset.");
            ShowNotification("FLIR TONE RESET");
        }

        private void ResetNukeDefaults()
        {
            _nukeEffectsEnabled.Value = true;
            _nukeYieldThreshold.Value = 1.5f;
            _nukeDistortionStrength.Value = 0.012f;
            _nukeDistortionDuration.Value = 10f;
            _nukeFadeOut.Value = 2.5f;
            _nukeDistortionFrequency.Value = 15f;
            _nukeDistortionPixelSize.Value = 8f;
            _nukeDeadPixels.Value = true;
            _nukeDeadPixelCount.Value = 120f;
            _nukeDeadPixelStyle.Value = DeadPixelStyle.Block;
            _nukeDeadPixelSize.Value = 4f;
            _nukeDeadPixelColor.Value = Color.black;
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
            ConfigEntryBase[] entries = Config.GetConfigEntries();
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

        private void MigrateStartupReplayMode()
        {
            if (!_configExistedAtLoad ||
                _startupReplayMigrated == null ||
                _startupReplayMigrated.Value)
            {
                return;
            }

            if (_startupReplayMode.Value ==
                StartupReplayMode.EveryEntry)
            {
                _startupReplayMode.Value =
                    StartupReplayMode.FirstEntryOnly;
            }

            _startupReplayMigrated.Value = true;
            Config.Save();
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

        private void MigrateLightAmpNightDefaults()
        {
            if (_lightAmpNightDefaultsMigrated == null ||
                _lightAmpNightDefaultsMigrated.Value)
            {
                return;
            }

            if (Mathf.Abs(_lightAmpMaxGain.Value - 12f) < 0.5f)
            {
                _lightAmpMaxGain.Value = 64f;
            }

            if (Mathf.Abs(_lightAmpBrightnessTarget.Value - 0.55f) < 0.01f)
            {
                _lightAmpBrightnessTarget.Value = 0.70f;
            }

            if (Mathf.Abs(_lightAmpBloom.Value - 0.35f) < 0.01f)
            {
                _lightAmpBloom.Value = 0.50f;
            }

            if (Mathf.Abs(_lightAmpBlackLevel.Value) < 0.005f)
            {
                _lightAmpBlackLevel.Value = 0.02f;
            }

            _lightAmpNightDefaultsMigrated.Value = true;
            Config.Save();
        }

        private void MigrateLightAmpDaylightDefaults()
        {
            if (_lightAmpDaylightMigrated == null ||
                _lightAmpDaylightMigrated.Value)
            {
                return;
            }

            if (Mathf.Abs(_lightAmpMaxGain.Value - 64f) < 0.5f)
            {
                _lightAmpMaxGain.Value = 256f;
            }

            if (Mathf.Abs(_lightAmpBrightnessTarget.Value - 0.70f) < 0.01f)
            {
                _lightAmpBrightnessTarget.Value = 0.82f;
            }

            if (Mathf.Abs(_lightAmpGammaMin.Value - 0.55f) < 0.01f)
            {
                _lightAmpGammaMin.Value = 0.40f;
            }

            if (Mathf.Abs(_lightAmpContrast.Value - 1.1f) < 0.01f)
            {
                _lightAmpContrast.Value = 1.0f;
            }

            if (Mathf.Abs(_lightAmpBlackLevel.Value - 0.02f) < 0.005f)
            {
                _lightAmpBlackLevel.Value = 0.04f;
            }

            if (Mathf.Abs(_lightAmpIntensity.Value - 1f) < 0.01f)
            {
                _lightAmpIntensity.Value = 1.1f;
            }

            _lightAmpDaylightMigrated.Value = true;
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

            if (_nukeDefaultsRevision.Value < 3)
            {
                if (_nukeDeadPixelCount.Value <= 40f)
                {
                    _nukeDeadPixelCount.Value = 120f;
                }

                if (_nukeDeadPixelSize.Value <= 2f)
                {
                    _nukeDeadPixelSize.Value = 4f;
                }

                _nukeDefaultsRevision.Value = 3;
                changed = true;
            }

            if (changed)
            {
                Config.Save();
                Logger.LogInfo(
                    "Nuke/sensor defaults updated: 1.5 kt, 10 s, 15 Hz, 120 pixels, stronger explosion scanlines.");
            }
        }

        private void EnsureFlirPresets()
        {
            bool changed = false;
            string dayStored = _presetDaySnapshot.Value;
            string dayJson = DecodePreset(dayStored);
            if (!IsPresetJson(dayJson))
            {
                _presetDaySnapshot.Value = FactoryDayPresetBase64;
                dayJson = DecodePreset(FactoryDayPresetBase64);
                changed = true;
            }
            else if (!IsBase64Preset(dayStored))
            {
                _presetDaySnapshot.Value = EncodePreset(dayJson);
                changed = true;
            }

            string nightStored = _presetNightSnapshot.Value;
            string nightJson = DecodePreset(nightStored);
            if (!IsPresetJson(nightJson))
            {
                _presetNightSnapshot.Value = FactoryNightPresetBase64;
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

        private FlirLookSnapshot CaptureFlirLook()
        {
            Color color = _flirColor.Value;
            return new FlirLookSnapshot
            {
                AutoExposure = _autoExposure.Value,
                AutoExposureBrightnessTarget =
                    _autoExposureBrightnessTarget.Value,
                AutoExposureSpeed = _autoExposureSpeed.Value,
                AutoExposureMetering = (int)_autoExposureMetering.Value,
                AutoExposureBlackSkyTrim = _autoExposureBlackSkyTrim.Value,
                AutoExposureDeadband = _autoExposureDeadband.Value,
                AutoExposureUpdateRate = _autoExposureUpdateRate.Value,
                ExposureCompensation = _exposureCompensation.Value,
                AutoExposureGain = _autoExposureGain.Value,
                FlirIntensity = _flirIntensity.Value,
                FlirGain = _flirGain.Value,
                FlirContrast = _flirContrast.Value,
                FlirBrightness = _flirBrightness.Value,
                FlirGamma = _flirGamma.Value,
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
                AutoExposure = (bool)_autoExposure.DefaultValue,
                AutoExposureBrightnessTarget =
                    (float)_autoExposureBrightnessTarget.DefaultValue,
                AutoExposureSpeed = (float)_autoExposureSpeed.DefaultValue,
                AutoExposureMetering = (int)
                    (AutoExposureMetering)_autoExposureMetering.DefaultValue,
                AutoExposureBlackSkyTrim =
                    (float)_autoExposureBlackSkyTrim.DefaultValue,
                AutoExposureDeadband =
                    (float)_autoExposureDeadband.DefaultValue,
                AutoExposureUpdateRate =
                    (float)_autoExposureUpdateRate.DefaultValue,
                ExposureCompensation =
                    (float)_exposureCompensation.DefaultValue,
                AutoExposureGain =
                    (float)_autoExposureGain.DefaultValue,
                FlirIntensity = (float)_flirIntensity.DefaultValue,
                FlirGain = (float)_flirGain.DefaultValue,
                FlirContrast = (float)_flirContrast.DefaultValue,
                FlirBrightness = (float)_flirBrightness.DefaultValue,
                FlirGamma = (float)_flirGamma.DefaultValue,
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

            _autoExposure.Value = snapshot.AutoExposure;
            _autoExposureBrightnessTarget.Value =
                snapshot.AutoExposureBrightnessTarget;
            _autoExposureSpeed.Value = snapshot.AutoExposureSpeed;
            _autoExposureMetering.Value =
                (AutoExposureMetering)snapshot.AutoExposureMetering;
            _autoExposureBlackSkyTrim.Value =
                snapshot.AutoExposureBlackSkyTrim;
            _autoExposureDeadband.Value = snapshot.AutoExposureDeadband;
            _autoExposureUpdateRate.Value = snapshot.AutoExposureUpdateRate;
            _exposureCompensation.Value = snapshot.ExposureCompensation;
            _autoExposureGain.Value = snapshot.AutoExposureGain;
            _flirIntensity.Value = snapshot.FlirIntensity;
            _flirGain.Value = snapshot.FlirGain;
            _flirContrast.Value = snapshot.FlirContrast;
            _flirBrightness.Value = snapshot.FlirBrightness;
            _flirGamma.Value = snapshot.FlirGamma;
            _flirBlackLevel.Value = snapshot.FlirBlackLevel;
            _flirNoise.Value = snapshot.FlirNoise;
            _flirScanlines.Value = snapshot.FlirScanlines;
            _noiseReduction.Value = snapshot.NoiseReduction;
            _hmdOpacity.Value = snapshot.HmdOpacity;
            _flirPolarity.Value = (FlirPolarity)snapshot.FlirPolarity;
            _flirColor.Value = new Color(
                snapshot.FlirColorR,
                snapshot.FlirColorG,
                snapshot.FlirColorB,
                snapshot.FlirColorA);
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

            if (ShortcutDown(_presetDayKey.Value))
            {
                ApplyDayPreset();
            }

            if (ShortcutDown(_presetNightKey.Value))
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
            ConfigEntryBase[] entries = Config.GetConfigEntries();
            int visible = 0;
            string visibleKeys = string.Empty;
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

                bool quickAction = ReferenceEquals(
                    entry,
                    _f1QuickActionsEntry);
                attributes.Browsable = quickAction;
                attributes.IsAdvanced = !quickAction;
                if (quickAction)
                {
                    attributes.CustomDrawer = DrawF1QuickActions;
                    attributes.HideDefaultButton = true;
                    attributes.HideSettingName = true;
                    attributes.Order = -1000;
                    visible++;
                    visibleKeys = entry.Definition.Section + "/" +
                                  entry.Definition.Key;
                }
            }

            Logger.LogInfo(
                "F1 quick menu: visible=" + visible +
                " entry=" + visibleKeys +
                " hidden=" + Mathf.Max(0, entries.Length - visible));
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

        private void DrawF1QuickActions(ConfigEntryBase entry)
        {
            GUILayout.BeginVertical();
            if (GUILayout.Button(
                    "Crosshair Settings",
                    GUILayout.Height(28f),
                    GUILayout.ExpandWidth(true)))
            {
                GUI.FocusControl(null);
                CloseConfigurationManagerWindow();
                _crosshairEditor?.ShowMarkers();
            }

            if (GUILayout.Button(
                    "Settings",
                    GUILayout.Height(28f),
                    GUILayout.ExpandWidth(true)))
            {
                GUI.FocusControl(null);
                CloseConfigurationManagerWindow();
                _settingsWindow?.Open();
            }

            string visionLabel =
                "Vision: " + ModeNames.DisplayName(_currentMode);
            if (GUILayout.Button(
                    visionLabel,
                    GUILayout.Height(28f),
                    GUILayout.ExpandWidth(true)))
            {
                GUI.FocusControl(null);
                CloseConfigurationManagerWindow();
                ToggleFlirFromF1();
            }

            GUILayout.EndVertical();
        }

        private void ToggleFlirFromF1()
        {
            SetVisionMode(
                ModeNames.Next(_currentMode),
                "F1");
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
                    UnityEngine.Object.FindObjectsOfType(
                        _configurationManagerType);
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

        private void LoadShaderBundle()
        {
            try
            {
                string directory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (string.IsNullOrEmpty(directory))
                {
                    directory = Path.Combine(Paths.PluginPath, "SeeThroughAirframe");
                }

                string bundlePath = Path.Combine(directory, "seethroughairframe.bundle");
                if (!File.Exists(bundlePath))
                {
                    bundlePath = Path.Combine(directory, "seethroughairframe");
                }

                if (!File.Exists(bundlePath))
                {
                    Logger.LogError("Shader bundle not found. Expected seethroughairframe.bundle next to SeeThroughAirframe.dll.");
                    return;
                }

                _bundle = AssetBundle.LoadFromFile(bundlePath);
                if (_bundle == null)
                {
                    Logger.LogError("Shader bundle could not be loaded: " + bundlePath);
                    return;
                }

                _targetMaskShader = null;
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
                    else if (shader.name == "SeeThroughAirframe/CanopyDeadPixel")
                    {
                        _canopyDeadPixelShader = shader;
                    }
                    else if (shader.name == "SeeThroughAirframe/ThermalEffectMask")
                    {
                        _effectMaskShader = shader;
                    }
                }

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

                if (_canopyDeadPixelShader == null)
                {
                    Logger.LogWarning(
                        "Shader bundle loaded, but SeeThroughAirframe/CanopyDeadPixel was not found. " +
                        "AR Canopy dead pixels will be unavailable.");
                }
            }
            catch (Exception exception)
            {
                Logger.LogError("Failed to load shader bundle: " + exception);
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
            _canopyDeadPixelShader = null;
            _effectMaskShader = null;
            LoadShaderBundle();
            _targetMask?.Ensure(_targetMaskShader);
            _thermalEffectMask?.SetShader(_effectMaskShader);
        }

        private void LoadGimbalFontAtlas()
        {
            if (_gimbalFontAtlasLoadAttempted)
            {
                return;
            }

            _gimbalFontAtlasLoadAttempted = true;
            try
            {
                string directory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (string.IsNullOrEmpty(directory))
                {
                    directory = Path.Combine(Paths.PluginPath, "SeeThroughAirframe");
                }

                string path = Path.Combine(directory, "gimbal-font-atlas.png");
                if (!File.Exists(path))
                {
                    Logger.LogWarning(
                        "Gimbal smooth font atlas was not found at " + path +
                        ". Smooth gimbal text will fall back to the pixelated style.");
                    return;
                }

                byte[] bytes = File.ReadAllBytes(path);
                Texture2D atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    name = "PilotVisionGimbalFontAtlas",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };

                if (!atlas.LoadImage(bytes))
                {
                    UnityEngine.Object.Destroy(atlas);
                    Logger.LogWarning("Gimbal smooth font atlas could not be decoded.");
                    return;
                }

                _gimbalFontAtlas = atlas;
                Logger.LogInfo(
                    "Gimbal smooth font atlas loaded: " +
                    atlas.width + "x" + atlas.height);
            }
            catch (Exception exception)
            {
                Logger.LogWarning(
                    "Failed to load the gimbal smooth font atlas: " +
                    exception.Message);
            }
        }

        private static Texture2D CreateLimitsWarningTexture(string text)
        {
            const int cell = 64;
            int glyphCount = string.IsNullOrEmpty(text) ? 1 : text.Length;
            int width = cell * glyphCount;
            int height = cell;
            Color32[] pixels = new Color32[width * height];
            Color32 white = new Color32(255, 255, 255, 255);

            for (int glyph = 0; glyph < glyphCount; glyph++)
            {
                int offsetX = glyph * cell;
                float left = offsetX + 10f;
                float right = offsetX + 54f;
                float bottom = 8f;
                float top = 56f;
                float middle = 32f;
                float center = offsetX + 32f;
                const float stroke = 6f;
                char value = text[glyph];

                switch (value)
                {
                    case 'L':
                        DrawWarningLine(pixels, width, height, left, bottom, left, top, stroke, white);
                        DrawWarningLine(pixels, width, height, left, bottom, right, bottom, stroke, white);
                        break;
                    case 'I':
                        DrawWarningLine(pixels, width, height, center, bottom, center, top, stroke, white);
                        DrawWarningLine(pixels, width, height, offsetX + 22f, top, offsetX + 42f, top, stroke, white);
                        DrawWarningLine(pixels, width, height, offsetX + 22f, bottom, offsetX + 42f, bottom, stroke, white);
                        break;
                    case 'M':
                        DrawWarningLine(pixels, width, height, left, bottom, left, top, stroke, white);
                        DrawWarningLine(pixels, width, height, right, bottom, right, top, stroke, white);
                        DrawWarningLine(pixels, width, height, left, top, center, middle, stroke, white);
                        DrawWarningLine(pixels, width, height, right, top, center, middle, stroke, white);
                        break;
                    case 'T':
                        DrawWarningLine(pixels, width, height, left, top, right, top, stroke, white);
                        DrawWarningLine(pixels, width, height, center, bottom, center, top, stroke, white);
                        break;
                    case 'S':
                        DrawWarningLine(pixels, width, height, left, top, right, top, stroke, white);
                        DrawWarningLine(pixels, width, height, left, middle, left, top, stroke, white);
                        DrawWarningLine(pixels, width, height, left, middle, right, middle, stroke, white);
                        DrawWarningLine(pixels, width, height, right, bottom, right, middle, stroke, white);
                        DrawWarningLine(pixels, width, height, left, bottom, right, bottom, stroke, white);
                        break;
                    case 'R':
                        DrawWarningLine(pixels, width, height, left, bottom, left, top, stroke, white);
                        DrawWarningLine(pixels, width, height, left, top, right, top, stroke, white);
                        DrawWarningLine(pixels, width, height, right, middle, right, top, stroke, white);
                        DrawWarningLine(pixels, width, height, left, middle, right, middle, stroke, white);
                        DrawWarningLine(pixels, width, height, center, middle, right, bottom, stroke, white);
                        break;
                }
            }

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "PilotVisionLimitsWarning_" + text,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Texture2D CreatePixelFontAtlas()
        {
            const int cellWidth = 40;
            const int cellHeight = 64;
            const int columns = 9;
            const int rows = 3;
            int width = cellWidth * columns;
            int height = cellHeight * rows;
            Color32[] pixels = new Color32[width * height];
            Color32 white = new Color32(255, 255, 255, 255);

            for (int i = 0; i < SmoothGimbalCharacters.Length; i++)
            {
                DrawPixelGlyph(
                    pixels,
                    width,
                    height,
                    i,
                    SmoothGimbalCharacters[i],
                    cellWidth,
                    cellHeight,
                    columns,
                    white);
            }

            Color32[] flipped = new Color32[pixels.Length];
            for (int y = 0; y < height; y++)
            {
                System.Array.Copy(
                    pixels,
                    y * width,
                    flipped,
                    (height - 1 - y) * width,
                    width);
            }

            Texture2D texture = new Texture2D(
                width,
                height,
                TextureFormat.RGBA32,
                false)
            {
                name = "PilotVisionPixelFont",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            texture.SetPixels32(flipped);
            texture.Apply(false, false);
            return texture;
        }

        private static void DrawPixelGlyph(
            Color32[] pixels,
            int width,
            int height,
            int glyphIndex,
            char value,
            int cellWidth,
            int cellHeight,
            int columns,
            Color32 color)
        {
            if (value == ' ')
            {
                return;
            }

            int column = glyphIndex % columns;
            int row = glyphIndex / columns;
            float left = column * cellWidth;
            float top = row * cellHeight;
            const float thickness = 7f;

            void Line(float x0, float y0, float x1, float y1)
            {
                DrawWarningLine(
                    pixels,
                    width,
                    height,
                    left + x0 * cellWidth,
                    top + y0 * cellHeight,
                    left + x1 * cellWidth,
                    top + y1 * cellHeight,
                    thickness,
                    color);
            }

            void Segment(int segment)
            {
                switch (segment)
                {
                    case 0:
                        Line(0.16f, 0.08f, 0.84f, 0.08f);
                        break;
                    case 1:
                        Line(0.84f, 0.08f, 0.84f, 0.5f);
                        break;
                    case 2:
                        Line(0.84f, 0.5f, 0.84f, 0.92f);
                        break;
                    case 3:
                        Line(0.16f, 0.92f, 0.84f, 0.92f);
                        break;
                    case 4:
                        Line(0.16f, 0.5f, 0.16f, 0.92f);
                        break;
                    case 5:
                        Line(0.16f, 0.08f, 0.16f, 0.5f);
                        break;
                    case 6:
                        Line(0.16f, 0.5f, 0.84f, 0.5f);
                        break;
                }
            }

            switch (value)
            {
                case '0':
                    Segment(0); Segment(1); Segment(2); Segment(3);
                    Segment(4); Segment(5);
                    break;
                case '1':
                    Segment(1); Segment(2);
                    break;
                case '2':
                    Segment(0); Segment(1); Segment(6); Segment(4);
                    Segment(3);
                    break;
                case '3':
                    Segment(0); Segment(1); Segment(6); Segment(2);
                    Segment(3);
                    break;
                case '4':
                    Segment(5); Segment(6); Segment(1); Segment(2);
                    break;
                case '5':
                    Segment(0); Segment(5); Segment(6); Segment(2);
                    Segment(3);
                    break;
                case '6':
                    Segment(0); Segment(5); Segment(6); Segment(4);
                    Segment(2); Segment(3);
                    break;
                case '7':
                    Segment(0); Segment(1); Segment(2);
                    break;
                case '8':
                    Segment(0); Segment(1); Segment(2); Segment(3);
                    Segment(4); Segment(5); Segment(6);
                    break;
                case '9':
                    Segment(0); Segment(1); Segment(2); Segment(3);
                    Segment(5); Segment(6);
                    break;
                case '+':
                    Line(0.16f, 0.5f, 0.84f, 0.5f);
                    Line(0.5f, 0.2f, 0.5f, 0.8f);
                    break;
                case '-':
                    Line(0.16f, 0.5f, 0.84f, 0.5f);
                    break;
                case '°':
                {
                    float radius = 0.16f;
                    float cx = 0.5f;
                    float cy = 0.22f;
                    const int steps = 20;
                    for (int i = 0; i < steps; i++)
                    {
                        float a0 = i * Mathf.PI * 2f / steps;
                        float a1 = (i + 1) * Mathf.PI * 2f / steps;
                        Line(
                            cx + Mathf.Cos(a0) * radius,
                            cy + Mathf.Sin(a0) * radius,
                            cx + Mathf.Cos(a1) * radius,
                            cy + Mathf.Sin(a1) * radius);
                    }

                    break;
                }
                case 'N':
                    Line(0.16f, 0.08f, 0.16f, 0.92f);
                    Line(0.16f, 0.08f, 0.84f, 0.92f);
                    Line(0.84f, 0.08f, 0.84f, 0.92f);
                    break;
                case 'V':
                    Line(0.16f, 0.08f, 0.5f, 0.92f);
                    Line(0.84f, 0.08f, 0.5f, 0.92f);
                    break;
                case 'L':
                    Line(0.16f, 0.08f, 0.16f, 0.92f);
                    Line(0.16f, 0.92f, 0.84f, 0.92f);
                    break;
                case 'R':
                    Line(0.16f, 0.08f, 0.16f, 0.92f);
                    Line(0.16f, 0.08f, 0.84f, 0.08f);
                    Line(0.84f, 0.08f, 0.84f, 0.46f);
                    Line(0.16f, 0.46f, 0.84f, 0.46f);
                    Line(0.58f, 0.46f, 0.84f, 0.92f);
                    break;
                case 'A':
                    Line(0.16f, 0.92f, 0.5f, 0.08f);
                    Line(0.84f, 0.92f, 0.5f, 0.08f);
                    Line(0.28f, 0.58f, 0.72f, 0.58f);
                    break;
                case 'Z':
                    Line(0.16f, 0.08f, 0.84f, 0.08f);
                    Line(0.84f, 0.08f, 0.16f, 0.92f);
                    Line(0.16f, 0.92f, 0.84f, 0.92f);
                    break;
                case 'E':
                    Line(0.16f, 0.08f, 0.16f, 0.92f);
                    Line(0.16f, 0.08f, 0.84f, 0.08f);
                    Line(0.16f, 0.5f, 0.74f, 0.5f);
                    Line(0.16f, 0.92f, 0.84f, 0.92f);
                    break;
                case 'M':
                    Line(0.16f, 0.08f, 0.16f, 0.92f);
                    Line(0.84f, 0.08f, 0.84f, 0.92f);
                    Line(0.16f, 0.08f, 0.5f, 0.55f);
                    Line(0.84f, 0.08f, 0.5f, 0.55f);
                    break;
                case 'T':
                    Line(0.16f, 0.08f, 0.84f, 0.08f);
                    Line(0.5f, 0.08f, 0.5f, 0.92f);
                    break;
                case 'D':
                    Line(0.16f, 0.08f, 0.16f, 0.92f);
                    Line(0.16f, 0.08f, 0.72f, 0.08f);
                    Line(0.72f, 0.08f, 0.84f, 0.2f);
                    Line(0.84f, 0.2f, 0.84f, 0.8f);
                    Line(0.72f, 0.92f, 0.84f, 0.8f);
                    Line(0.16f, 0.92f, 0.72f, 0.92f);
                    break;
                case '/':
                    Line(0.84f, 0.08f, 0.16f, 0.92f);
                    break;
                case 'I':
                    Line(0.5f, 0.08f, 0.5f, 0.92f);
                    Line(0.3f, 0.08f, 0.7f, 0.08f);
                    Line(0.3f, 0.92f, 0.7f, 0.92f);
                    break;
                case 'S':
                    Line(0.16f, 0.08f, 0.84f, 0.08f);
                    Line(0.16f, 0.08f, 0.16f, 0.5f);
                    Line(0.16f, 0.5f, 0.84f, 0.5f);
                    Line(0.84f, 0.5f, 0.84f, 0.92f);
                    Line(0.16f, 0.92f, 0.84f, 0.92f);
                    break;
            }
        }

        private static void DrawWarningLine(
            Color32[] pixels,
            int width,
            int height,
            float x0,
            float y0,
            float x1,
            float y1,
            float thickness,
            Color32 color)
        {
            float minX = Mathf.Min(x0, x1) - thickness;
            float maxX = Mathf.Max(x0, x1) + thickness;
            float minY = Mathf.Min(y0, y1) - thickness;
            float maxY = Mathf.Max(y0, y1) + thickness;
            int startX = Mathf.Max(0, Mathf.FloorToInt(minX));
            int endX = Mathf.Min(width - 1, Mathf.CeilToInt(maxX));
            int startY = Mathf.Max(0, Mathf.FloorToInt(minY));
            int endY = Mathf.Min(height - 1, Mathf.CeilToInt(maxY));

            float dx = x1 - x0;
            float dy = y1 - y0;
            float lengthSq = dx * dx + dy * dy;
            float radius = thickness * 0.5f;
            float radiusSq = radius * radius;

            for (int y = startY; y <= endY; y++)
            {
                float py = y + 0.5f;
                for (int x = startX; x <= endX; x++)
                {
                    float px = x + 0.5f;
                    float t = lengthSq > 0.0001f
                        ? ((px - x0) * dx + (py - y0) * dy) / lengthSq
                        : 0f;
                    t = Mathf.Clamp01(t);
                    float cx = x0 + t * dx;
                    float cy = y0 + t * dy;
                    float ddx = px - cx;
                    float ddy = py - cy;
                    if (ddx * ddx + ddy * ddy <= radiusSq)
                    {
                        pixels[y * width + x] = color;
                    }
                }
            }
        }

        private void Update()
        {
            _hotas?.Update();
            HandleToggleKey();
            HandleVisionModeKeys();
            HandlePodKeys();
            HandleResetColorsKey();
            HandlePresetKeys();
            HandleHotasActions();
            _settingsWindow?.Update();
            if (ShortcutDown(_testerConsoleKey.Value) &&
                (_settingsWindow == null || !_settingsWindow.IsOpen) &&
                (_crosshairEditor == null || !_crosshairEditor.IsOpen))
            {
                ToggleTesterConsole();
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

            _performance?.RecordFrame(Time.unscaledDeltaTime);
            UpdateTesterZoomTest();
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

        private void DrawAddTurretGimbalAircraftDrawer(ConfigEntryBase entry)
        {
            if (GUILayout.Button(
                    _turretAircraftDropdownOpen
                        ? "Select an aircraft..."
                        : "Add aircraft...",
                    GUILayout.ExpandWidth(true)))
            {
                _turretAircraftDropdownOpen = !_turretAircraftDropdownOpen;
            }

            if (!_turretAircraftDropdownOpen)
            {
                return;
            }

            _turretAircraftScroll = GUILayout.BeginScrollView(
                _turretAircraftScroll,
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
                        AddTurretGimbalAircraftToken(name);
                        _turretAircraftDropdownOpen = false;
                        break;
                    }
                }
            }

            GUILayout.EndScrollView();
        }

        private void AddTurretGimbalAircraftToken(string selected)
        {
            string tokens = _turretGimbalAircraftTokens.Value ?? string.Empty;
            if (TokenMatchesAny(tokens, selected))
            {
                Logger.LogInfo(
                    selected + " is already covered by the turret gimbal tokens.");
                return;
            }

            tokens = string.IsNullOrWhiteSpace(tokens)
                ? selected
                : tokens.TrimEnd() + "," + selected;
            _turretGimbalAircraftTokens.Value = tokens;
            Config.Save();
            Logger.LogInfo("Added turret gimbal aircraft token: " + selected);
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
            _settingsWindow?.Close();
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

        private void OnColorSettingChanged(object sender, EventArgs e)
        {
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
                   ReferenceEquals(sender, _turretGimbalPrimaryColor) ||
                   ReferenceEquals(sender, _turretGimbalSecondaryColor) ||
                   ReferenceEquals(sender, _turretGimbalTextColor) ||
                   ReferenceEquals(sender, _turretGimbalPixelTextColor) ||
                   ReferenceEquals(sender, _zoomHudColor) ||
                   ReferenceEquals(sender, _uiAccentColor) ||
                   ReferenceEquals(sender, _uiTextColor) ||
                   ReferenceEquals(sender, _uiWindowColor) ||
                   ReferenceEquals(sender, _uiFieldColor) ||
                   ReferenceEquals(sender, _uiSliderTrackColor) ||
                   ReferenceEquals(sender, _uiSliderThumbColor);
        }

        private void OnPodHudColorPresetChanged(
            object sender,
            EventArgs e)
        {
            if (_applyingPodColorPreset ||
                _podHudColorPreset.Value == PodHudColorPreset.Custom)
            {
                return;
            }

            ApplyPodHudColorPreset(_podHudColorPreset.Value, true);
        }

        private void OnPodHudColorSettingChanged(
            object sender,
            EventArgs e)
        {
            if (_applyingPodColorPreset ||
                _podHudColorPreset.Value == PodHudColorPreset.Custom)
            {
                return;
            }

            _applyingPodColorPreset = true;
            try
            {
                _podHudColorPreset.Value = PodHudColorPreset.Custom;
            }
            finally
            {
                _applyingPodColorPreset = false;
            }
        }

        private void ApplyPodHudColorPreset(
            PodHudColorPreset preset,
            bool save)
        {
            if (preset == PodHudColorPreset.Custom)
            {
                return;
            }

            Color text;
            Color box;
            switch (preset)
            {
                case PodHudColorPreset.Amber:
                    text = new Color(1f, 0.65f, 0.15f);
                    box = new Color(0.10f, 0.055f, 0.008f);
                    break;
                case PodHudColorPreset.White:
                    text = new Color(0.95f, 0.95f, 0.95f);
                    box = new Color(0.015f, 0.015f, 0.015f);
                    break;
                case PodHudColorPreset.Cyan:
                    text = new Color(0.2f, 0.9f, 1f);
                    box = new Color(0.008f, 0.07f, 0.09f);
                    break;
                case PodHudColorPreset.Blue:
                    text = new Color(0.3f, 0.58f, 1f);
                    box = new Color(0.008f, 0.025f, 0.09f);
                    break;
                case PodHudColorPreset.Red:
                    text = new Color(1f, 0.3f, 0.25f);
                    box = new Color(0.09f, 0.008f, 0.008f);
                    break;
                default:
                    text = new Color(0.15f, 1f, 0.35f);
                    box = new Color(0.008f, 0.08f, 0.025f);
                    break;
            }

            _applyingPodColorPreset = true;
            try
            {
                SetPresetColor(_podHudColor, text);
                SetPresetColor(_podHudBoxColor, box);
            }
            finally
            {
                _applyingPodColorPreset = false;
            }

            if (save)
            {
                Config.Save();
            }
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
                SetPresetColor(_turretGimbalPrimaryColor, palette.GimbalPrimary);
                SetPresetColor(_turretGimbalSecondaryColor, palette.GimbalSecondary);
                SetPresetColor(_turretGimbalTextColor, palette.SmoothText);
                SetPresetColor(_turretGimbalPixelTextColor, palette.PixelText);
                SetPresetColor(_zoomHudColor, palette.Flir);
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
            Color green = new Color(0.08f, 1f, 0.22f, 1f);
            _applyingColorPreset = true;
            try
            {
                _colorPreset.Value = ColorPreset.Custom;
                _flirColor.Value = green;
                _hmdFrameColor.Value = green;
                _targetColor.Value = green;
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

            if (_colorGuard.Guard())
            {
                ApplyColorGlobals();
            }

            Logger.LogInfo("Config reloaded; color guard checked.");
            ForceFullOverlayMode();
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (_flirRig != null && camera == _flirRig.Camera)
            {
                _feedRenderCount++;
                _isolation?.BeginFeedRender();

                // Publish crosshairs and redraw the target mask against the
                // exact camera matrices the feed is about to render with.
                // Both are baked into the feed texture, so publishing them in
                // Update() leaves them one camera update behind when moving.
                if (_sessionActive)
                {
                    if (_targetOutlineAircraft != null)
                    {
                        UpdateTargetOutlines(_targetOutlineAircraft);
                    }

                    RenderTargetMask(context);
                    _thermalEffectMask?.RenderMask(camera);
                }
            }

            if (_cockpitCamera != null && camera == _cockpitCamera)
            {
                _isolation?.BeginCockpitRender();
            }

            if (!_sessionActive)
            {
                return;
            }

            if (_testerZoomOverrideActive &&
                (camera == _mainCamera || camera == _cockpitCamera))
            {
                camera.fieldOfView = _testerZoomOverrideFov;
            }

            if (_targetingPodActive &&
                _podFovLockActive &&
                _podLockCockpitFov.Value &&
                (camera == _mainCamera || camera == _cockpitCamera))
            {
                camera.fieldOfView = _podLockedEyeFov;
            }

            if (camera == _mainCamera || camera == _cockpitCamera || camera == _panelCamera)
            {
                ApplyColorGlobals();
            }
        }

        private void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (_flirRig != null && camera == _flirRig.Camera)
            {
                _isolation?.EndFeedRender();
            }

            if (_cockpitCamera != null && camera == _cockpitCamera)
            {
                _isolation?.EndCockpitRender();
            }
        }

        private void LateUpdate()
        {
            EnsureWindowGeometryMigration();
            EnsureHmdFovMigration();
            UpdateModeFromConfig();
            ApplyTesterCameraFovOverride();

            bool isCockpit = IsLocalCockpitView(out Aircraft aircraft);
            UpdateArCanopyState(isCockpit, aircraft);
            if (!isCockpit || aircraft == null)
            {
                _flirBlend = 0f;
                _startupTimer = 0f;
                _startupEffectActive = false;
                _startupSplashWasPlaying = false;
                _startupSplashFadeRemaining = 0f;
                _startupSplashAlpha = 0f;
                _previousWantFlir = false;
                StopStartupSfx();
                StopFlirSession();
                ResetZoom();
                _podGameHud?.Deactivate();
                ApplyGlobals(0f);
                return;
            }

            if (_profileAircraft != aircraft)
            {
                StopStartupSfx();
                StopFlirSession();
                _profileAircraft = aircraft;
                _startupPlayed = false;
                _previousWantFlir = false;
                _podTarget?.Reset();
                _podNav?.Reset();
                _podCamera?.Reset();
                _podFovInitialized = false;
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
                    bool manual = _manualStartupReplayQueued;
                    bool explicitRequest = _startupRequested || manual;
                    bool playStartup = manual ||
                        (explicitRequest
                            ? _startupReplayMode.Value ==
                              StartupReplayMode.EveryEntry ||
                              !_startupPlayed
                            : !_startupPlayed);
                    _startupRequested = false;
                    _manualStartupReplayQueued = false;

                    if (playStartup)
                    {
                        _startupPlayed = true;
                        _startupTrigger = manual
                            ? "Manual"
                            : explicitRequest
                                ? "ModeEntry"
                                : "FirstEntry";
                        if (_activeStartupEffect != StartupEffect.Instant)
                        {
                            _startupDelayRemaining = _activeStartupDelay;
                            float effectDuration =
                                _activeStartupEffect == StartupEffect.Fade
                                    ? duration
                                    : Mathf.Max(
                                        0.1f,
                                        _activeStartupDuration);
                            _startupTimer = effectDuration;
                            _startupEffectActive = true;
                            _flirBlend = 0f;
                        }
                        else
                        {
                            _flirBlend = 1f;
                        }

                        PlayStartupSfx();
                    }
                    else
                    {
                        _startupTrigger = explicitRequest
                            ? "ModeEntrySkipped"
                            : "ViewReturnSkipped";
                        _flirBlend = 1f;
                        StopStartupSfx();
                    }
                }
                else if (_activeStartupEffect == StartupEffect.Instant)
                {
                    _flirBlend = 0f;
                }
            }

            if (wantFlir)
            {
                if (_startupDelayRemaining > 0f)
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

            UpdateStartupSplash(deltaTime, wantFlir);
            TickStartupSfx(wantFlir);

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
            }

            ApplyGlobals(_flirBlend);
        }

        private void UpdateStartupSplash(float deltaTime, bool wantFlir)
        {
            if (!wantFlir ||
                _startupSplashEnabled == null ||
                !_startupSplashEnabled.Value)
            {
                _startupSplashWasPlaying = false;
                _startupSplashFadeRemaining = 0f;
                _startupSplashAlpha = 0f;
                return;
            }

            bool playing =
                _startupEffectActive &&
                _startupDelayRemaining <= 0.0001f;
            if (playing)
            {
                _startupSplashWasPlaying = true;
                _startupSplashFadeRemaining = 0f;
                _startupSplashAlpha = 1f;
                return;
            }

            if (_startupSplashWasPlaying)
            {
                _startupSplashWasPlaying = false;
                _startupSplashFadeDuration = Mathf.Max(
                    0.05f,
                    _startupSplashFade != null
                        ? _startupSplashFade.Value
                        : 0.18f);
                _startupSplashFadeRemaining = _startupSplashFadeDuration;
                _startupSplashAlpha = 1f;
            }

            if (_startupSplashFadeRemaining > 0f)
            {
                _startupSplashFadeRemaining = Mathf.Max(
                    0f,
                    _startupSplashFadeRemaining - deltaTime);
                _startupSplashAlpha =
                    _startupSplashFadeRemaining /
                    Mathf.Max(0.05f, _startupSplashFadeDuration);
                return;
            }

            _startupSplashAlpha = 0f;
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

        private void HandlePodKeys()
        {
            if (InputFieldChecker.InsideInputField ||
                (_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen))
            {
                return;
            }

            if (!IsLocalCockpitView(out _))
            {
                return;
            }

            if (_podToggleKey != null &&
                ShortcutDown(_podToggleKey.Value))
            {
                SetTargetingPodActive(
                    !_targetingPodActive,
                    "pod key");
            }

            if (_targetingPodActive &&
                _podSubmodeKey != null &&
                ShortcutDown(_podSubmodeKey.Value))
            {
                CyclePodSubmode("key " + _podSubmodeKey.Value);
            }

            if (_targetingPodActive &&
                _podTargetCycleKey != null &&
                ShortcutDown(_podTargetCycleKey.Value))
            {
                CyclePodPrimaryTarget("key " + _podTargetCycleKey.Value);
            }

            if (_targetingPodActive &&
                _podLineCycleKey != null &&
                ShortcutDown(_podLineCycleKey.Value))
            {
                CyclePodLineMode("key " + _podLineCycleKey.Value);
            }

            if (_targetingPodActive &&
                _podResetViewKey != null &&
                ShortcutDown(_podResetViewKey.Value))
            {
                ResetPodView("key " + _podResetViewKey.Value);
            }
        }

        private void CyclePodSubmode(string source)
        {
            _podSubmode = _podSubmode == PodSubmode.Information
                ? PodSubmode.Declutter
                : PodSubmode.Information;
            _podDefaultSubmode.Value = _podSubmode;
            _podSubmodeEvent =
                _podSubmode + " at " +
                Time.unscaledTime.ToString("0.0") +
                " (" + source + ")";
            ShowNotification(
                "POD: " + _podSubmode.ToString().ToUpperInvariant());
            RecordTesterLog(
                "Targeting pod submode: " + _podSubmode +
                " (" + source + ")");
        }

        private void OnPodSubmodeSettingChanged(
            object sender,
            EventArgs e)
        {
            if (!_targetingPodActive ||
                _podDefaultSubmode.Value == _podSubmode)
            {
                return;
            }

            _podSubmode = _podDefaultSubmode.Value;
            _podSubmodeEvent = "F10 " + _podSubmode;
            ShowNotification(
                "POD: " + _podSubmode.ToString().ToUpperInvariant());
            RecordTesterLog(
                "Targeting pod submode: " + _podSubmode +
                " (F10 settings)");
        }

        private void CyclePodPrimaryTarget(string source)
        {
            if (_podTarget == null || !_podTarget.CyclePrimary())
            {
                ShowNotification("POD TARGET: NONE");
                RecordTesterLog(
                    "Targeting pod target cycle: no selected targets (" +
                    source + ")");
                return;
            }

            string name = string.IsNullOrEmpty(_podTarget.Name)
                ? "TARGET"
                : _podTarget.Name;
            ShowNotification("POD TARGET: " + name);
            RecordTesterLog(
                "Targeting pod primary target: " +
                name + " [" + _podTarget.ClassName + "] (" +
                source + ")");
        }

        private void CyclePodLineMode(string source)
        {
            PodHudLineMode next;
            switch (_podHudLineMode.Value)
            {
                case PodHudLineMode.Essential:
                    next = PodHudLineMode.All;
                    break;
                case PodHudLineMode.All:
                    next = PodHudLineMode.None;
                    break;
                default:
                    next = PodHudLineMode.Essential;
                    break;
            }

            _podHudLineMode.Value = next;
            ShowNotification("POD LINES: " + next.ToString().ToUpperInvariant());
            RecordTesterLog(
                "Targeting pod line mode: " + next + " (" + source + ")");
        }

        private void ResetPodView(string source)
        {
            float baseFov = GetPodBaseFov();
            float minFov = GetPodMinimumFov(baseFov);
            _podFovTarget = Mathf.Clamp(
                baseFov,
                minFov,
                baseFov);
            _podFovInitialized = true;
            _podTarget?.ReacquirePrimary();
            ShowNotification("POD VIEW: RESET");
            RecordTesterLog(
                "Targeting pod view reset (" + source + ")");
        }

        private void SetTargetingPodActive(bool active, string source)
        {
            if (active == _targetingPodActive)
            {
                return;
            }

            if (active)
            {
                _podPreviousMode = _currentMode;
                _podPreviousModeWasFlir =
                    _currentMode == SeeThroughMode.FLIR;
                bool canSwitch = _currentMode == SeeThroughMode.Off ||
                                 _podAutoEnableFlir.Value;
                if (canSwitch &&
                    _currentMode != SeeThroughMode.FLIR)
                {
                    SetVisionMode(SeeThroughMode.FLIR, "pod enter");
                }

                _targetingPodActive = true;
                _podSubmode = _podDefaultSubmode.Value;
                _podSubmodeEvent = "entered " + _podSubmode;
                _podTarget?.Reset();
                _podNav?.Reset();
                _podCamera?.Reset();
                _podFovTarget = GetPodBaseFov();
                _podFovInitialized = true;
                _podLineTestActive = false;
                RestorePodFovLock();
                _nextOutlineUpdateTime = 0f;
            _nextCrosshairUpdateTime = 0f;
            _nextOutlineCollectTime = 0f;
                ShowNotification(
                    "TARGETING POD: " +
                    _podSubmode.ToString().ToUpperInvariant());
                RecordTesterLog(
                    "Targeting pod: ON (" +
                    source + ") " +
                    _podSubmode);
            }
            else
            {
                _targetingPodActive = false;
                _podTarget?.Reset();
                _podNav?.Reset();
                _podCamera?.Reset();
                _podFovInitialized = false;
                _podLineTestActive = false;
                RestorePodFovLock();
                _podGameHud?.Deactivate();
                if (_podRestoreVisionMode.Value &&
                    !_podPreviousModeWasFlir)
                {
                    SetVisionMode(_podPreviousMode, "pod exit");
                }

                ShowNotification("TARGETING POD: OFF");
                RecordTesterLog(
                    "Targeting pod: OFF (" + source + ")");
            }
        }

        private void UpdateArCanopyState(bool inCockpit, Aircraft aircraft)
        {
            bool active = _arCanopyEnabled != null &&
                          _arCanopyEnabled.Value &&
                          inCockpit &&
                          aircraft != null &&
                          !_targetingPodActive;
            bool wasActive = _arCanopyActive;
            _arCanopyActive = active;
            bool referenceHudActive =
                _referenceHudEnabled != null &&
                _referenceHudEnabled.Value;
            _referenceHudSuppression?.Update(
                aircraft,
                active &&
                referenceHudActive &&
                _sessionActive &&
                _profileAircraft != null);
            UpdateCanopyDeadPixels(aircraft, active);

            if (!active)
            {
                ClearArCanopyState();
                if (wasActive)
                {
                    _arCanopyAircraft = null;
                    if (!inCockpit || aircraft == null)
                    {
                        ShowNotification("AR CANOPY: OFF");
                    }

                    RecordTesterLog(
                        "AR Canopy inactive" +
                        (!inCockpit || aircraft == null
                            ? " (left cockpit)"
                            : _targetingPodActive
                                ? " (targeting pod active)"
                                : string.Empty) +
                        ".");
                }

                return;
            }

            bool aircraftChanged = _arCanopyAircraft != aircraft;
            if (!wasActive || aircraftChanged)
            {
                ClearArCanopyState();
                _arCanopyAircraft = aircraft;
                ShowNotification("AR CANOPY: ON");
                string aircraftName = aircraft.definition != null
                    ? aircraft.definition.unitName
                    : aircraft.unitName;
                RecordTesterLog(
                    "AR Canopy active: aircraft=" + aircraftName +
                    " vision=" + ModeNames.DisplayName(_currentMode) +
                    " cockpit rendered, " +
                    (referenceHudActive
                        ? "game HUD replaced by reference HUD."
                        : "game HUD preserved."));
                Logger.LogInfo(
                    "AR Canopy active: aircraft=" + aircraftName +
                    " vision=" + ModeNames.DisplayName(_currentMode) +
                    " cockpit rendered, " +
                    (referenceHudActive
                        ? "game HUD replaced by reference HUD."
                        : "game HUD preserved."));

            }

            if (!IsArCanopyHudActive() && !referenceHudActive)
            {
                ClearArCanopyState();
                return;
            }

            _hudContacts?.Update(
                aircraft,
                Time.unscaledDeltaTime,
                _coffinIncludeFriendly == null ||
                _coffinIncludeFriendly.Value,
                _coffinMarkerMaxRange != null
                    ? _coffinMarkerMaxRange.Value
                    : 100000f);
            _coffinHitmarkers?.Update(
                _coffinMarkerSettings.HitmarkerDuration);
            _coffinNotches?.Update(aircraft);
            RebuildOdsNotchCues();
        }

        private void ClearArCanopyState()
        {
            _hudContacts?.Clear();
            _coffinHitmarkers?.Reset();
            _coffinNotches?.Reset();
            _odsNotchCues.Clear();
        }

        private void RebuildOdsNotchCues()
        {
            _odsNotchCues.Clear();
            if (_coffinOdsNotch == null ||
                !_coffinOdsNotch.Value ||
                _coffinNotches == null)
            {
                return;
            }

            IReadOnlyList<CoffinNotch> notches = _coffinNotches.Notches;
            for (int i = 0; i < notches.Count; i++)
            {
                CoffinNotch notch = notches[i];
                _odsNotchCues.Add(new OdsNotchCue
                {
                    Direction = notch.Direction,
                    Color = notch.Color,
                    Distance = notch.Distance
                });
            }
        }

        private PodUnits ResolveCoffinUnits()
        {
            try
            {
                return PlayerSettings.unitSystem ==
                       PlayerSettings.UnitSystem.Imperial
                    ? PodUnits.Imperial
                    : PodUnits.Metric;
            }
            catch
            {
                return PodUnits.Imperial;
            }
        }

        private string ResolveCoffinUnitLabel()
        {
            return ResolveCoffinUnits() == PodUnits.Imperial
                ? "Match Game - Imperial (kt, ft, NM)"
                : "Match Game - Metric (km/h, m, km)";
        }

        private bool TryGetCoffinPresetPalette(
            out ColorPresetPalette palette)
        {
            palette = default;
            if (_colorPreset == null ||
                _colorPreset.Value == ColorPreset.Custom)
            {
                return false;
            }

            palette = ColorPresets.Get(_colorPreset.Value);
            return true;
        }

        private Color ResolveCoffinHudColor()
        {
            ColorPresetPalette palette;
            if (TryGetCoffinPresetPalette(out palette))
            {
                return palette.Flir;
            }

            return _coffinHudColor != null
                ? _coffinHudColor.Value
                : new Color(0.35f, 1f, 0.52f, 1f);
        }

        private Color ResolveCoffinNezColor()
        {
            ColorPresetPalette palette;
            if (TryGetCoffinPresetPalette(out palette))
            {
                return palette.Flir;
            }

            return _coffinNezColor != null
                ? _coffinNezColor.Value
                : new Color(0.35f, 1f, 0.52f, 1f);
        }

        private Color ResolveCoffinShootColor()
        {
            ColorPresetPalette palette;
            if (TryGetCoffinPresetPalette(out palette))
            {
                return palette.Target;
            }

            return _coffinShootColor != null
                ? _coffinShootColor.Value
                : new Color(1f, 0.82f, 0.22f, 1f);
        }

        private bool IsArCanopyFeedAutomatic()
        {
            return _arCanopyFeedDistanceMode == null ||
                   _arCanopyFeedDistanceMode.Value ==
                   CoffinApertureDistanceMode.Automatic;
        }

        private float ResolveArCanopyFeedDistance(
            Aircraft aircraft,
            Camera renderCamera)
        {
            if (!IsArCanopyFeedAutomatic())
            {
                _coffinApertureEffectiveDistance =
                    _arCanopyFeedDistance != null
                        ? _arCanopyFeedDistance.Value
                        : 1.2f;
                return _coffinApertureEffectiveDistance;
            }

            UpdateArCanopyFeedRadius(aircraft, renderCamera);
            _coffinApertureEffectiveDistance = Mathf.Clamp(
                _coffinApertureCockpitRadius + 0.35f,
                1.5f,
                8f);
            return _coffinApertureEffectiveDistance;
        }

        private void UpdateArCanopyFeedRadius(
            Aircraft aircraft,
            Camera renderCamera)
        {
            if (aircraft == null || renderCamera == null)
            {
                return;
            }

            if (_coffinApertureAircraft == aircraft &&
                Time.unscaledTime < _nextCoffinApertureRadiusTime)
            {
                return;
            }

            _coffinApertureAircraft = aircraft;
            _nextCoffinApertureRadiusTime = Time.unscaledTime + 1.5f;

            // The cockpit renderer set changes only when the aircraft changes.
            // Scan it once per aircraft; the 1.5 s radius check below uses the
            // cached list without walking the hierarchy or allocating arrays.
            if (_coffinApertureRenderersAircraft != aircraft)
            {
                _coffinApertureRenderersAircraft = aircraft;
                ArCanopyFeedGeometry.CollectCockpitRenderers(
                    aircraft,
                    _coffinApertureRenderers);
            }
            Vector3 eye = renderCamera.transform.position;
            float maxDistance = 0f;
            for (int i = 0; i < _coffinApertureRenderers.Count; i++)
            {
                Renderer renderer = _coffinApertureRenderers[i];
                if (renderer == null)
                {
                    continue;
                }

                Bounds bounds = renderer.bounds;
                Vector3 min = bounds.min;
                Vector3 max = bounds.max;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = new Vector3(
                        (c & 1) == 0 ? min.x : max.x,
                        (c & 2) == 0 ? min.y : max.y,
                        (c & 4) == 0 ? min.z : max.z);
                    float distance = Vector3.Distance(eye, corner);
                    if (distance > maxDistance)
                    {
                        maxDistance = distance;
                    }
                }
            }

            _coffinApertureCockpitRadius = maxDistance > 0.1f
                ? Mathf.Clamp(maxDistance, 0.5f, 6f)
                : 3f;
        }

        private void GetCoffinOdsInsets(
            out float leftInset,
            out float rightInset)
        {
            leftInset = 0f;
            rightInset = 0f;
            if (!IsArCanopyHudActive() ||
                _coffinOdsEnabled == null ||
                !_coffinOdsEnabled.Value)
            {
                return;
            }

            Rect displayRect;
            string source;
            if (!TryGetActiveDisplayRect(out displayRect, out source))
            {
                displayRect = new Rect(
                    0f,
                    0f,
                    Screen.width,
                    Screen.height);
            }

            Rect odsRect = GetOdsScreenRect(displayRect);
            if (odsRect.width < 1f || odsRect.height < 1f)
            {
                return;
            }

            float uiScale = Mathf.Max(0.5f, _coffinHudScale != null
                ? _coffinHudScale.Value
                : 1f);
            float gaugeRadius = Mathf.Clamp(
                Screen.height * 0.084f,
                42f,
                112f) * Mathf.Clamp(
                _coffinHudGaugeSize != null
                    ? _coffinHudGaugeSize.Value
                    : 1f,
                0.6f,
                1.6f) * uiScale;
            float gaugeY = Screen.height * 0.52f;
            if (gaugeY + gaugeRadius < odsRect.yMin ||
                gaugeY - gaugeRadius > odsRect.yMax)
            {
                return;
            }

            float gap = Mathf.Max(
                0f,
                _coffinOdsGaugeGap != null
                    ? _coffinOdsGaugeGap.Value
                    : 12f);
            if (odsRect.center.x < Screen.width * 0.5f)
            {
                leftInset = Mathf.Max(0f, odsRect.xMax + gap);
            }
            else
            {
                rightInset = Mathf.Max(
                    0f,
                    Screen.width - odsRect.xMin + gap);
            }
        }

        private void DrawReferenceHud()
        {
            if (!_referenceHudEnabled.Value ||
                _referenceHud == null ||
                !IsArCanopyActive() ||
                !_sessionActive ||
                _profileAircraft == null)
            {
                return;
            }

            if ((_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen) ||
                _testerConsoleOpen ||
                Cursor.visible)
            {
                return;
            }

            ReferenceHudStyle style = ResolveReferenceHudStyle(_profileAircraft);
            ReferenceHudFontMode fontMode = _referenceHudFont.Value;
            bool pixelated =
                fontMode == ReferenceHudFontMode.Pixelated ||
                (fontMode == ReferenceHudFontMode.Auto &&
                 style == ReferenceHudStyle.Hornet);

            if (_crosshairEditor != null)
            {
                _crosshairEditor.GetCoffinMarkerSettings(
                    _coffinMarkerSettings);
                _crosshairEditor.GetCoffinGunPipSettings(
                    _coffinGunPipSettings);
            }

            bool showTargets =
                _coffinShowTargets == null ||
                _coffinShowTargets.Value;

            Unit target = null;
            if (_profileAircraft.weaponManager != null)
            {
                List<Unit> targets =
                    _profileAircraft.weaponManager.GetTargetList();
                if (targets != null && targets.Count > 0)
                {
                    target = targets[0];
                }
            }

            if (target == null && _podTarget != null)
            {
                target = _podTarget.PrimaryUnit;
            }

            ReferenceHudSettings settings = new ReferenceHudSettings
            {
                Style = style,
                Pixelated = pixelated,
                Density = _referenceHudDensity.Value,
                Scale = _referenceHudScale.Value,
                Opacity = _referenceHudOpacity.Value,
                PixelScale = _referenceHudPixelScale.Value,
                Color = _referenceHudColor.Value,
                OffsetX = _referenceHudOffsetX.Value,
                OffsetY = _referenceHudOffsetY.Value,
                Imperial = ResolveCoffinUnits() == PodUnits.Imperial,
                Target = target,
                ModeLabel = target != null ? "ARM" : "NAV",
                Baro = ResolveCoffinUnits() == PodUnits.Imperial
                    ? "29.92"
                    : "1013",
                Markers = showTargets ? _coffinMarkerSettings : null,
                Contacts = showTargets && _hudContacts != null
                    ? _hudContacts.Contacts
                    : null,
                MaxMarkers = _coffinMaxTargets != null
                    ? _coffinMaxTargets.Value
                    : 24,
                ShowGunSight = _coffinGunSight == null ||
                               _coffinGunSight.Value,
                GunPip = _coffinGunPipSettings
            };
            _referenceHud.Draw(
                _profileAircraft,
                _mainCamera != null ? _mainCamera : FindMainCamera(),
                settings);
        }

        private ReferenceHudStyle ResolveReferenceHudStyle(
            Aircraft aircraft)
        {
            if (_referenceHudStyle.Value != ReferenceHudStyle.Auto)
            {
                return _referenceHudStyle.Value;
            }

            string name = aircraft != null
                ? (aircraft.unitName + " " + aircraft.name + " " +
                   (aircraft.definition != null
                       ? aircraft.definition.unitName
                       : string.Empty)).ToLowerInvariant()
                : string.Empty;
            string overrides = _referenceHudStyleOverrides.Value;
            if (!string.IsNullOrEmpty(overrides))
            {
                string[] parts = overrides.Split(';');
                for (int i = 0; i < parts.Length; i++)
                {
                    string part = parts[i].Trim();
                    int equals = part.IndexOf('=');
                    if (equals <= 0 || equals >= part.Length - 1)
                    {
                        continue;
                    }

                    string token = part.Substring(0, equals).Trim();
                    string value = part.Substring(equals + 1).Trim();
                    if (name.IndexOf(
                            token.ToLowerInvariant(),
                            StringComparison.Ordinal) < 0)
                    {
                        continue;
                    }

                    ReferenceHudStyle parsed;
                    if (Enum.TryParse(value, true, out parsed) &&
                        parsed != ReferenceHudStyle.Auto)
                    {
                        return parsed;
                    }
                }
            }

            if (name.IndexOf("f-14", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("f14", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("tomcat", StringComparison.Ordinal) >= 0)
            {
                return ReferenceHudStyle.Tomcat;
            }

            if (name.IndexOf("f-16", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("f16", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("viper", StringComparison.Ordinal) >= 0)
            {
                return ReferenceHudStyle.Viper;
            }

            if (name.IndexOf("f/a-18", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("fa-18", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("f18", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("hornet", StringComparison.Ordinal) >= 0)
            {
                return ReferenceHudStyle.Hornet;
            }

            if (name.IndexOf("c-130", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("c130", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("herc", StringComparison.Ordinal) >= 0)
            {
                return ReferenceHudStyle.Herc;
            }

            if (name.IndexOf("jf-17", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("jf17", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("thunder", StringComparison.Ordinal) >= 0)
            {
                return ReferenceHudStyle.Thunder;
            }

            return ReferenceHudStyle.Generic;
        }

        private void DrawArCanopyHud()
        {
            if (_coffinHud == null ||
                !IsArCanopyHudActive() ||
                !_sessionActive ||
                _flirBlend <= 0.001f ||
                _profileAircraft == null)
            {
                return;
            }

            if ((_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen) ||
                (_testerConsoleOpen) ||
                Cursor.visible)
            {
                return;
            }

            Camera projectionCamera =
                _flirRig != null && _flirRig.Camera != null
                    ? _flirRig.Camera
                    : _mainCamera;
            if (projectionCamera == null)
            {
                return;
            }

            if (_crosshairEditor != null)
            {
                _crosshairEditor.GetCoffinMarkerSettings(
                    _coffinMarkerSettings);
                _crosshairEditor.GetCoffinGunPipSettings(
                    _coffinGunPipSettings);
            }

            GetCoffinOdsInsets(
                out float leftInset,
                out float rightInset);
            CoffinHudSettings settings = new CoffinHudSettings
            {
                Color = ResolveCoffinHudColor(),
                Opacity = _coffinHudOpacity != null
                    ? Mathf.Clamp01(_coffinHudOpacity.Value)
                    : 1f,
                Scale = _coffinHudScale != null
                    ? Mathf.Max(0.5f, _coffinHudScale.Value)
                    : 1f,
                GaugeSize = _coffinHudGaugeSize != null
                    ? Mathf.Clamp(_coffinHudGaugeSize.Value, 0.6f, 1.6f)
                    : 1f,
                Spacing = _coffinHudSpacing != null
                    ? Mathf.Clamp(_coffinHudSpacing.Value, 0.7f, 1.5f)
                    : 1f,
                Units = ResolveCoffinUnits(),
                ShowSpeedGauge = _coffinShowSpeedGauge == null ||
                                 _coffinShowSpeedGauge.Value,
                ShowAltitudeGauge = _coffinShowAltitudeGauge == null ||
                                    _coffinShowAltitudeGauge.Value,
                ShowIasBuffet = _coffinIasBuffet == null ||
                                _coffinIasBuffet.Value,
                IasBuffetStrength = _coffinIasBuffetStrength != null
                    ? _coffinIasBuffetStrength.Value
                    : 1f,
                ShowGunSight = _coffinGunSight == null ||
                               _coffinGunSight.Value,
                ShowNotchIndicator = _coffinNotchIndicator == null ||
                                     _coffinNotchIndicator.Value,
                GunPip = _coffinGunPipSettings,
                ShowTargets = _coffinShowTargets == null ||
                              _coffinShowTargets.Value,
                MaxTargets = _coffinMaxTargets != null
                    ? _coffinMaxTargets.Value
                    : 32,
                MaxAirMarkers = _coffinMaxAirMarkers != null
                    ? _coffinMaxAirMarkers.Value
                    : 18,
                MaxGroundMarkers = _coffinMaxGroundMarkers != null
                    ? _coffinMaxGroundMarkers.Value
                    : 28,
                MaxFriendlyMarkers = _coffinMaxFriendlyMarkers != null
                    ? _coffinMaxFriendlyMarkers.Value
                    : 18,
                LeftInset = leftInset,
                RightInset = rightInset,
                ProjectionRect = new Rect(
                    0f,
                    0f,
                    Screen.width,
                    Screen.height),
                Markers = _coffinMarkerSettings,
                Envelope = BuildCoffinEnvelopeSettings(),
                NukeDistortion = _sensorEffects != null &&
                                 _sensorEffects.DistortionActive,
                NukeStrength = _sensorEffects != null
                    ? _sensorEffects.DistortionStrength
                    : 0f,
                NukeTime = _sensorEffects != null
                    ? _sensorEffects.DistortionTime
                    : 0f,
                NukeSeed = _sensorEffects != null
                    ? _sensorEffects.DeadPixelSeed
                    : 0f
            };

            if (_startupEffectActive)
            {
                settings.Opacity *= Mathf.Clamp01(_startupProgress);
            }

            _coffinHud.Draw(
                _profileAircraft,
                projectionCamera,
                _currentMode,
                settings,
                _flirBlend,
                _hudContacts != null
                    ? _hudContacts.Contacts
                    : null,
                _coffinHitmarkers != null
                    ? _coffinHitmarkers.Hits
                    : null,
                _coffinNotches != null
                    ? _coffinNotches.Notches
                    : null);
            _coffinHudDrawMs = _coffinHud.LastDrawMs;
        }

        private CoffinEnvelopeSettings BuildCoffinEnvelopeSettings()
        {
            return new CoffinEnvelopeSettings
            {
                ShowNez = _coffinShowNez == null ||
                          _coffinShowNez.Value,
                ShowShoot = _coffinShowShoot == null ||
                            _coffinShowShoot.Value,
                NezFraction = _coffinNezFraction != null
                    ? _coffinNezFraction.Value
                    : 0.45f,
                MaxRangeMultiplier = _coffinNezMaxMultiplier != null
                    ? _coffinNezMaxMultiplier.Value
                    : 1f,
                MinRangeMeters = _coffinNezMinRange != null
                    ? _coffinNezMinRange.Value
                    : 300f,
                TapeHeight = _coffinNezTapeHeight != null
                    ? _coffinNezTapeHeight.Value
                    : 150f,
                ShootFlashRate = _coffinShootFlashRate != null
                    ? _coffinShootFlashRate.Value
                    : 6f,
                GunShootAngle = _coffinGunShootAngle != null
                    ? _coffinGunShootAngle.Value
                    : 6f,
                ShootColor = ResolveCoffinShootColor(),
                NezColor = ResolveCoffinNezColor()
            };
        }

        private bool IsArCanopyActive()
        {
            return _arCanopyActive;
        }

        private bool IsArCanopyHudActive()
        {
            // Legacy COFFIN canopy HUD retired; reference HUD has its own toggle.
            return false;
        }

        private float GetActiveWindowPadding()
        {
            if (IsArCanopyActive())
            {
                return 0f;
            }
            return WindowPadding;
        }

        private void SetVisionMode(
            SeeThroughMode mode,
            string source)
        {
            if (_targetingPodActive &&
                mode != SeeThroughMode.FLIR)
            {
                _targetingPodActive = false;
                _podTarget?.Reset();
                _podNav?.Reset();
                _podCamera?.Reset();
                _podFovInitialized = false;
                _podLineTestActive = false;
                RestorePodFovLock();
                _podGameHud?.Deactivate();
            }

            bool enteringFlir =
                mode == SeeThroughMode.FLIR &&
                _currentMode != SeeThroughMode.FLIR;
            _currentMode = mode;
            if (enteringFlir)
            {
                _startupRequested = true;
                _startupTrigger = "ModeEntry";
            }

            if (mode != SeeThroughMode.Off)
            {
                _lastVisionMode = mode;
            }

            _mode.Value = mode;
            ResetLightAmpExposure();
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

            bool enteringFlir =
                _mode.Value == SeeThroughMode.FLIR &&
                _currentMode != SeeThroughMode.FLIR;
            _currentMode = _mode.Value;
            if (enteringFlir)
            {
                _startupRequested = true;
                _startupTrigger = "ModeEntry";
            }

            if (_targetingPodActive &&
                _currentMode != SeeThroughMode.FLIR)
            {
                _targetingPodActive = false;
                _podTarget?.Reset();
                _podNav?.Reset();
                _podCamera?.Reset();
                _podFovInitialized = false;
                _podLineTestActive = false;
                RestorePodFovLock();
                _podGameHud?.Deactivate();
            }

            if (_currentMode != SeeThroughMode.Off)
            {
                _lastVisionMode = _currentMode;
            }

            ResetLightAmpExposure();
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
            _pixelSoftness = pod
                ? _podPixelSoftness.Value
                : _standardPixelSoftness.Value;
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
            _activeStartupPixelSoftness = _startupPixelSoftness.Value;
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
                _manualStartupReplayQueued = true;
                _startupTrigger = "ManualQueued";
                RecordTesterLog(
                    "Startup replay queued for the next FLIR entry.");
                return;
            }

            ApplyStartupProfile(_profileUnitName);
            _startupTrigger = "Manual";
            if (_activeStartupEffect == StartupEffect.Instant)
            {
                PlayStartupSfx();
                RecordTesterLog(
                    "Startup replay: effect is Instant; SFX only.");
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
            PlayStartupSfx();
            RecordTesterLog(
                "Startup effect replayed: " + _activeStartupEffect +
                " duration=" + duration.ToString("0.00"));
        }

        private void PlayStartupSfx()
        {
            if (_startupSfx == null)
            {
                return;
            }

            if (_startupSfxEnabled == null ||
                !_startupSfxEnabled.Value)
            {
                _startupSfx.Stop();
                return;
            }

            StartupSfxFadeMode mode = _startupSfxFadeMode != null
                ? _startupSfxFadeMode.Value
                : StartupSfxFadeMode.FadeWithAnimation;
            if (_activeStartupEffect == StartupEffect.Instant &&
                mode == StartupSfxFadeMode.FadeWithAnimation)
            {
                mode = StartupSfxFadeMode.LetClipFinish;
            }

            _activeStartupSfxFadeMode = mode;
            _startupSfx.Play(
                _startupSfxPath != null
                    ? _startupSfxPath.Value
                    : string.Empty,
                _startupSfxTrim != null ? _startupSfxTrim.Value : 1f,
                mode);
        }

        private void StopStartupSfx()
        {
            _startupSfx?.Stop();
        }

        private void TickStartupSfx(bool wantFlir)
        {
            if (_startupSfx == null)
            {
                return;
            }

            if (_startupSfx.IsTesting)
            {
                _startupSfx.Tick(
                    false,
                    0f,
                    _activeStartupSfxFadeMode,
                    _startupSfxTrim != null ? _startupSfxTrim.Value : 1f);
                return;
            }

            if (!wantFlir ||
                _startupSfxEnabled == null ||
                !_startupSfxEnabled.Value)
            {
                _startupSfx.Stop();
                return;
            }

            StartupSfxFadeMode mode = _activeStartupSfxFadeMode;
            bool active =
                _startupEffectActive ||
                _startupDelayRemaining > 0f ||
                _startupTimer > 0f;
            _startupSfx.Tick(
                active,
                _startupProgress,
                mode,
                _startupSfxTrim != null ? _startupSfxTrim.Value : 1f);
        }

        private void StartFlirSession(Aircraft aircraft)
        {
            Camera mainCamera = FindMainCamera();
            if (mainCamera == null)
            {
                return;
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
            _masksSaved = true;

            ApplyCameraMasks();

            _isolation.Apply(
                aircraft,
                aircraft.cockpit != null ? aircraft.cockpit.transform : null,
                _mainMaskOriginal,
                _cockpitMaskOriginal,
                _hideOwnWeapons.Value,
                _cockpitOverlay.Value == CockpitOverlayMode.SeeThroughCanopy,
                _logRendererReport.Value,
                message => Logger.LogInfo(message));

            _isolationRefreshTimer = IsolationRefreshInterval;
            _appliedOverlayMode = _cockpitOverlay.Value;
            _nextContourRenderTime = 0f;
            _nextTargetMaskUpdate = 0f;
            _nextOutlineUpdateTime = 0f;
            _nextCrosshairUpdateTime = 0f;
            _nextOutlineCollectTime = 0f;
            _nextExposureUpdate = 0f;
            _adaptiveScale = 1f;
            _adaptiveTimer = 0f;
            _adaptiveFrameAccum = 0f;
            _adaptiveFrames = 0;
            _autoExposureRuntimeEv = 0f;
            _autoExposureRuntimeGain = 1f;
            _sceneLumaEstimate = Mathf.Max(EstimateAmbientLuma(), 0.001f);
            _flirMetering?.Reset();
            _zoomHudLastChange = Time.unscaledTime;
            _zoomHudLastValue = _zoom;
            _sessionActive = true;
            if (!(_targetingPodActive && _podKeepNightVision.Value))
            {
                SuppressNightVisionForFeed();
            }

            Logger.LogInfo(
                "FLIR session started. mainMask=" + _mainMaskOriginal +
                " cockpitMask=" + _cockpitMaskOriginal +
                " airframeLayer=" + OwnAircraftIsolation.CockpitExternalLayer +
                "/" + OwnAircraftIsolation.WorldOnlyLayer +
                " feedLayer=" + OwnAircraftIsolation.FeedLayer);
        }

        private void StopFlirSession()
        {
            bool wasActive = _sessionActive;
            StopStartupSfx();

            _feedQuad.SetVisible(false);
            _flirRig.SetEnabled(false);
#if STA_VULKAN
            _nextFeedRender = 0f;
#endif
            RemovePanelCamera();
            _isolation.Restore();
            RestoreCameraMasks();
            _outlineTracker.Reset();
            _thermalEffectMask?.Restore();
            _targetMask?.SetActive(false);
            Shader.SetGlobalFloat(PilotVisionGlobals.TargetMaskActive, 0f);
            _targetMaskLosCache.Clear();
            _targetMaskLastCollectTime = 0f;
            _targetMaskLastRenderTime = 0f;
            _targetOutlineAircraft = null;
            _turretGimbal?.Reset();
            RestoreNightVisionAfterFeed();

            _sessionActive = false;
            _isolationRefreshTimer = 0f;
            _nextContourRenderTime = 0f;
            _nextTargetMaskUpdate = 0f;
            _nextOutlineUpdateTime = 0f;
            _nextCrosshairUpdateTime = 0f;
            _nextOutlineCollectTime = 0f;
            _adaptiveScale = 1f;
            _adaptiveTimer = 0f;
            _adaptiveFrameAccum = 0f;
            _adaptiveFrames = 0;
            _autoExposureRuntimeEv = 0f;
            _autoExposureRuntimeGain = 1f;
            _exposure = 1f;
            _autoExposureStatus = "OFF";
            ResetLightAmpExposure();
            _visionStatus = "OFF";
            _autoExposureDebugInfo = string.Empty;
            _flirMetering?.Reset();

            if (wasActive)
            {
                Logger.LogInfo("Vision feed session ended; camera masks and own-aircraft layers restored.");
            }
        }

        private void UpdateFlir(Aircraft aircraft, bool allowInput)
        {
            _targetOutlineAircraft = aircraft;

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

            if (_appliedOverlayMode != _cockpitOverlay.Value)
            {
                StopFlirSession();
                StartFlirSession(aircraft);
                return;
            }

            ApplyCameraMasks();
            if (_targetingPodActive && _podKeepNightVision.Value)
            {
                RestoreNightVisionAfterFeed();
            }
            else
            {
                SuppressNightVisionForFeed();
            }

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
            UpdateThermalEffectMask();
            _isolation.SetHideWeapons(_hideOwnWeapons.Value);
            _isolationRefreshTimer -= Time.unscaledDeltaTime;
            if (_isolationRefreshTimer <= 0f)
            {
                _isolationRefreshTimer = IsolationRefreshInterval;
                _performance?.Begin(PerfSection.Isolation);
                _isolation.Refresh();
                _performance?.End(PerfSection.Isolation);
            }

            bool arCanopyActive = IsArCanopyActive();
            _isolation?.SetFilterOwnAircraft(arCanopyActive);
            bool feedInCockpit =
                _cockpitCamera != null &&
                (arCanopyActive ||
                 _cockpitOverlay.Value != CockpitOverlayMode.BehindPanel);
            if (_cockpitOverlay.Value == CockpitOverlayMode.SeeThroughCanopy &&
                _cockpitCamera != null)
            {
                EnsurePanelCamera(_mainCamera, _cockpitCamera);
            }
            else
            {
                RemovePanelCamera();
            }

            Camera feedCamera = feedInCockpit && _cockpitCamera != null
                ? _cockpitCamera
                : _mainCamera;
            bool apertureFeed = arCanopyActive;
            _feedDiagCamera = feedCamera != null ? feedCamera.name : "none";
            _feedDiagInCockpit = feedInCockpit;
            _feedDiagAperture = apertureFeed;
            UpdatePodFovLock(feedCamera);
            float windowWidth;
            float windowHeight;
            GetHmdScreenFractions(feedCamera, out windowWidth, out windowHeight);
            _feedDiagHmdWidth = windowWidth;
            _feedDiagHmdHeight = windowHeight;
            Rect podPanelRect = _targetingPodActive
                ? GetPodPanelScreenRect()
                : default;

            int feedWidthPixels = _targetingPodActive
                ? _podFeedWidthPixels.Value
                : _windowWidthPixels.Value;
            int feedHeightPixels = _targetingPodActive
                ? _podFeedHeightPixels.Value
                : _windowHeightPixels.Value;
            if (arCanopyActive)
            {
                float canopyScale = _arCanopyFeedResolutionScale != null
                    ? Mathf.Clamp(_arCanopyFeedResolutionScale.Value, 0.25f, 1f)
                    : 0.75f;
                if (_arCanopyFullResolutionFeed == null ||
                    !_arCanopyFullResolutionFeed.Value)
                {
                    canopyScale = Mathf.Min(canopyScale, 0.5f);
                }

                // The canopy feed covers the cockpit camera frustum, so keep
                // the feed aspect equal to the screen aspect. The resolution
                // cap is the main AR Canopy performance control.
                feedWidthPixels = Mathf.Max(
                    1,
                    Mathf.RoundToInt(Screen.width * canopyScale));
                feedHeightPixels = Mathf.Max(
                    1,
                    Mathf.RoundToInt(Screen.height * canopyScale));
            }

            _feedDiagWidthPixels = feedWidthPixels;
            _feedDiagHeightPixels = feedHeightPixels;

            if (_targetingPodActive)
            {
                float podDelta = Time.unscaledDeltaTime;
                Vector3 podSensorPosition = _podCamera != null &&
                                            _podCamera.Position.sqrMagnitude >
                                            0.01f
                    ? _podCamera.Position
                    : aircraft.transform.position;
                Vector3 podForward = _podCamera != null &&
                                     _podCamera.Position.sqrMagnitude >
                                     0.01f
                    ? _podCamera.Rotation * Vector3.forward
                    : aircraft.transform.forward;
                float podFov = _podCamera != null
                    ? _podCamera.FieldOfView
                    : 60f;
                _podTarget.Update(
                    aircraft,
                    podSensorPosition,
                    podForward,
                    podFov,
                    _podAutoAcquire.Value,
                    Mathf.Min(
                        _podOverlayRange.Value,
                        _podAutoAcquireRange.Value),
                    _podAutoAcquireRequiresContact.Value,
                    podDelta);
                _podNav.Update(aircraft, 60000f, podDelta);
                _podCamera.Update(
                    aircraft,
                    _podTarget,
                    feedCamera,
                    podDelta,
                    BuildPodCameraSettings());
                _podGameHud?.Update(
                    aircraft,
                    _podHideGameTurretHud.Value);
            }
            else
            {
                _podGameHud?.Deactivate();
            }

            float sensorFov = _linkFlirToCockpitFov.Value
                ? _mainCamera.fieldOfView
                : (_flirBaseFov.Value > 0.1f
                    ? _flirBaseFov.Value
                    : _hmdVerticalFov.Value);
            if (apertureFeed)
            {
                // The canopy surface covers the cockpit camera frustum. Matching
                // the feed FOV to that camera keeps world directions aligned and
                // avoids stretching the thermal image across the viewport.
                sensorFov = feedCamera != null
                    ? feedCamera.fieldOfView
                    : _mainCamera.fieldOfView;
            }

            _feedDiagSensorFov = sensorFov;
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
            _flirRig.Configure(
                _mainCamera,
                feedWidthPixels,
                feedHeightPixels,
                sensorFov,
                _zoom,
                feedResolutionScale,
                filterMode,
                ComputeFlirCullingMask(_mainCamera),
                renderSkybox);

            if (_targetingPodActive)
            {
                PodCameraOutput podOutput = _podCamera.GetOutput();
                _flirRig.SetPodPose(
                    podOutput.Position,
                    podOutput.Rotation,
                    podOutput.FieldOfView);
            }

            float actualFeedFov = _flirRig.Camera != null
                ? _flirRig.Camera.fieldOfView
                : 0f;
            float feedBaseFov = _targetingPodActive
                ? GetPodBaseFov()
                : sensorFov;
            _feedBaseFov = feedBaseFov;
            _feedEffectiveZoom = actualFeedFov > 0.01f
                ? feedBaseFov / actualFeedFov
                : _zoom;

            float frameMs = Mathf.Clamp(
                Time.unscaledDeltaTime * 1000f,
                0.1f,
                200f);
            _adaptiveFeedFrameMs = Mathf.Lerp(
                _adaptiveFeedFrameMs,
                frameMs,
                0.1f);
            float effectiveFeedRate = _feedUpdateRate.Value;
            if (_adaptiveFeedRate.Value)
            {
                if (_adaptiveFeedFrameMs > 30f)
                {
                    effectiveFeedRate = Mathf.Min(
                        effectiveFeedRate,
                        15f);
                }
                else if (_adaptiveFeedFrameMs > 20f)
                {
                    effectiveFeedRate = Mathf.Min(
                        effectiveFeedRate,
                        30f);
                }
            }

            _effectiveFeedRate = Mathf.Clamp(
                effectiveFeedRate,
                15f,
                144f);
            float feedInterval = 1f / _effectiveFeedRate;
            bool refreshFeed = Time.unscaledTime >= _nextFeedRender;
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
                _nextFeedRender = Time.unscaledTime + feedInterval;
            }

            _feedDiagRefresh = refreshFeed;

            _flirRig.SetEnabled(refreshFeed);
            if (refreshFeed)
            {
                _performance?.Begin(PerfSection.RenderTarget);
                _flirRig.RefreshRenderTarget();
                _performance?.End(PerfSection.RenderTarget);
            }

            float feedDistance = Mathf.Max(1f, _mainCamera.nearClipPlane + 0.1f);
            CompareFunction zTest = apertureFeed
                ? CompareFunction.LessEqual
                : CompareFunction.Always;
            int renderQueue = feedInCockpit
                ? (apertureFeed ? 3000 : 3900)
                : 2900;
            _feedDiagZTest = (float)zTest;
            _feedDiagRenderQueue = renderQueue;

            if (feedInCockpit)
            {
                float configuredDistance = apertureFeed
                    ? ResolveArCanopyFeedDistance(
                        aircraft,
                        feedCamera)
                    : _feedPlaneDistance.Value;
                feedDistance = Mathf.Clamp(
                    configuredDistance,
                    _cockpitCamera.nearClipPlane + 0.02f,
                    Mathf.Max(_cockpitCamera.nearClipPlane + 0.03f, _cockpitCamera.farClipPlane - 0.05f));
            }
            else if (apertureFeed)
            {
                feedDistance = Mathf.Clamp(
                    ResolveArCanopyFeedDistance(
                        aircraft,
                        feedCamera),
                    _mainCamera.nearClipPlane + 0.02f,
                    Mathf.Max(_mainCamera.nearClipPlane + 0.03f, _mainCamera.farClipPlane - 0.05f));
            }

            _feedQuad.Configure(zTest, renderQueue);
            _feedDiagDistance = feedDistance;
            _feedDiagQuadWidth = windowWidth;
            _feedDiagQuadHeight = windowHeight;
            if (_targetingPodActive)
            {
                _feedQuad.UpdateTransformToScreenRect(
                    feedCamera,
                    feedDistance,
                    podPanelRect,
                    GetActiveWindowPadding());
            }
            else
            {
                float feedOffsetX = arCanopyActive
                    ? 0f
                    : _windowOffsetXPixels.Value;
                float feedOffsetY = arCanopyActive
                    ? 0f
                    : _windowOffsetYPixels.Value;
                float quadWindowWidth = windowWidth;
                float quadWindowHeight = windowHeight;
                if (arCanopyActive)
                {
                    // A small overscan prevents world geometry from leaking
                    // at the edges when the cockpit FOV or zoom changes.
                    float overscan = Mathf.Clamp(
                        _arCanopyFeedOverscan.Value,
                        1f,
                        1.25f);
                    quadWindowWidth *= overscan;
                    quadWindowHeight *= overscan;
                }
                _feedQuad.UpdateTransform(
                    feedCamera,
                    feedDistance,
                    quadWindowWidth,
                    quadWindowHeight,
                    feedOffsetX / Mathf.Max(
                        1f,
                        (float)feedWidthPixels),
                    feedOffsetY / Mathf.Max(
                        1f,
                        (float)feedHeightPixels),
                    GetActiveWindowPadding());
            }

            _feedQuad.SetVisible(true);
            _feedQuad.SetTexture(_flirRig.Texture);

            bool feedPerformance =
                _feedPerformanceMode == null || _feedPerformanceMode.Value;
            float hmdCoverage =
                Mathf.Clamp01(windowWidth) * Mathf.Clamp01(windowHeight);
            float fastCoverage = _hmdFastFeedCoverage != null
                ? Mathf.Clamp(_hmdFastFeedCoverage.Value, 0.05f, 1f)
                : 0.45f;
            if (fastCoverage >= 0.999f)
            {
                _hmdFastFeedActive = false;
            }
            else if (_hmdFastFeedActive)
            {
                if (hmdCoverage < fastCoverage - 0.05f)
                {
                    _hmdFastFeedActive = false;
                }
            }
            else if (hmdCoverage >= fastCoverage)
            {
                _hmdFastFeedActive = true;
            }

            _feedQuad.SetPerformanceMode(feedPerformance);
            _feedQuad.SetLargeHmdFastMode(
                feedPerformance && _hmdFastFeedActive);

            if (refreshFeed)
            {
                UpdateTargetMask(aircraft);

                UpdateSensorEffects(aircraft);
                UpdateTurretGimbal(aircraft);
            }
        }

        private void HandleZoom(bool allowInput)
        {
            float deltaTime = Time.unscaledDeltaTime;
            if (_targetingPodActive)
            {
                HandlePodZoom(allowInput, deltaTime);
                return;
            }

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

            float baseFov = GetFlirBaseFov();
            float maxByFov = Mathf.Max(1f, baseFov / 0.5f);
            float effectiveMax = Mathf.Min(
                Mathf.Max(_maxZoom, 1f),
                maxByFov);
            _zoomFovClamped =
                effectiveMax < Mathf.Max(_maxZoom, 1f) - 0.01f;
            _zoomTarget = Mathf.Clamp(_zoomTarget, 1f, effectiveMax);
            float smoothing = Mathf.Max(_zoomSmoothing.Value, 0.01f);
            _zoom = Mathf.Lerp(
                _zoom,
                _zoomTarget,
                1f - Mathf.Exp(-smoothing * deltaTime));
            _zoom = Mathf.Clamp(_zoom, 1f, effectiveMax);
        }

        private void HandlePodZoom(bool allowInput, float deltaTime)
        {
            if (!_podFovInitialized)
            {
                _podFovTarget = GetPodBaseFov();
                _podFovInitialized = true;
            }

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

            float baseFov = GetPodBaseFov();
            float minFov = GetPodMinimumFov(baseFov);
            float maxFov = baseFov;
            if (reset)
            {
                _podFovTarget = Mathf.Clamp(baseFov, minFov, maxFov);
                _podZoomHoldTime = 0f;
                ShowNotification(
                    "POD ZOOM: " + _podFovTarget.ToString("0.0") + " deg");
                RecordTesterLog(
                    "Targeting pod zoom reset: " +
                    _podFovTarget.ToString("0.0") + " deg");
                return;
            }

            if (zoomIn ^ zoomOut)
            {
                _podZoomHoldTime = Mathf.Min(
                    _podZoomHoldTime + deltaTime,
                    2.5f);
                float acceleration = Mathf.Max(
                    _zoomAcceleration.Value,
                    0f);
                float speed = Mathf.Max(_zoomSpeed.Value, 0.01f) *
                              (1f + acceleration * _podZoomHoldTime);
                float zoom = baseFov / Mathf.Max(0.5f, _podFovTarget);
                float curve = ZoomCurveMultiplier(
                    Mathf.InverseLerp(
                        1f,
                        Mathf.Max(_podTgpMaxZoom.Value, 1f),
                        zoom));
                float direction = zoomIn ? -1f : 1f;
                _podFovTarget *= Mathf.Exp(
                    direction *
                    speed *
                    curve *
                    deltaTime);
                _podFovTarget = Mathf.Clamp(
                    _podFovTarget,
                    minFov,
                    maxFov);
            }
            else
            {
                _podZoomHoldTime = Mathf.Max(
                    0f,
                    _podZoomHoldTime - deltaTime * 2f);
            }
        }

        private float GetPodMinimumFov(float baseFov)
        {
            float maxZoomFov = baseFov /
                              Mathf.Max(1f, _podTgpMaxZoom.Value);
            return Mathf.Clamp(
                Mathf.Min(_podMinFov.Value, maxZoomFov),
                0.5f,
                Mathf.Max(baseFov, 0.5f));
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

        private void UpdatePodFovLock(Camera eyeCamera)
        {
            bool shouldLock = _targetingPodActive &&
                              _podLockCockpitFov.Value;
            if (!shouldLock)
            {
                if (_podFovLockCaptured)
                {
                    RestorePodFovLock();
                }

                _podFovLockActive = false;
                return;
            }

            if (!_podFovLockActive)
            {
                CapturePodFovLock(eyeCamera);
            }

            EnsurePodFovLockReflection(false);

            if (_podCameraState != null &&
                _podDesiredFovField != null)
            {
                _podDesiredFovField.SetValue(
                    _podCameraState,
                    _podLockedEyeFov);
            }

            if (_podCockpitState != null &&
                _podFovAdjustmentField != null)
            {
                _podFovAdjustmentField.SetValue(
                    _podCockpitState,
                    0f);
            }

            if (eyeCamera != null)
            {
                eyeCamera.fieldOfView = _podLockedEyeFov;
            }

            if (_mainCamera != null)
            {
                _mainCamera.fieldOfView = _podLockedEyeFov;
            }

            if (_cockpitCamera != null &&
                !ReferenceEquals(_cockpitCamera, _mainCamera))
            {
                _cockpitCamera.fieldOfView = _podLockedEyeFov;
            }
        }

        private void CapturePodFovLock(Camera eyeCamera)
        {
            _podLockedEyeFov = eyeCamera != null &&
                               eyeCamera.fieldOfView > 0.1f
                ? eyeCamera.fieldOfView
                : (_mainCamera != null &&
                   _mainCamera.fieldOfView > 0.1f
                    ? _mainCamera.fieldOfView
                    : 60f);
            _podSavedMainFov = _mainCamera != null
                ? _mainCamera.fieldOfView
                : _podLockedEyeFov;
            _podSavedCockpitFov = _cockpitCamera != null
                ? _cockpitCamera.fieldOfView
                : _podSavedMainFov;
            _podSavedDesiredFov = _podLockedEyeFov;
            _podSavedFovAdjustment = 0f;

            EnsurePodFovLockReflection(true);
            if (_podCameraState != null &&
                _podDesiredFovField != null)
            {
                _podSavedDesiredFov = (float)_podDesiredFovField.GetValue(
                    _podCameraState);
            }

            if (_podCockpitState != null &&
                _podFovAdjustmentField != null)
            {
                _podSavedFovAdjustment = (float)_podFovAdjustmentField.GetValue(
                    _podCockpitState);
            }

            _podFovLockCaptured = true;
            _podFovLockActive = true;
        }

        private void EnsurePodFovLockReflection(bool force)
        {
            if (!force &&
                _podCameraState != null &&
                _podDesiredFovField != null)
            {
                return;
            }

            if (!force &&
                Time.unscaledTime < _nextPodFovReflectionTime)
            {
                return;
            }

            _nextPodFovReflectionTime = Time.unscaledTime + 1f;
            CameraStateManager manager =
                UnityEngine.Object.FindObjectOfType<CameraStateManager>();
            if (manager == null)
            {
                return;
            }

            _podCameraState = manager;
            _podDesiredFovField = typeof(CameraStateManager).GetField(
                "desiredFOV",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);
            FieldInfo cockpitField = typeof(CameraStateManager).GetField(
                "cockpitState",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);
            _podCockpitState = cockpitField != null
                ? cockpitField.GetValue(manager)
                : null;
            _podFovAdjustmentField = null;
            if (_podCockpitState != null)
            {
                _podFovAdjustmentField = _podCockpitState
                    .GetType()
                    .GetField(
                        "FOVAdjustment",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
            }
        }

        private void RestorePodFovLock()
        {
            if (!_podFovLockCaptured)
            {
                _podFovLockActive = false;
                return;
            }

            if (_podCameraState != null &&
                _podDesiredFovField != null)
            {
                _podDesiredFovField.SetValue(
                    _podCameraState,
                    _podSavedDesiredFov);
            }

            if (_podCockpitState != null &&
                _podFovAdjustmentField != null)
            {
                _podFovAdjustmentField.SetValue(
                    _podCockpitState,
                    _podSavedFovAdjustment);
            }

            if (_mainCamera != null)
            {
                _mainCamera.fieldOfView = _podSavedMainFov;
            }

            if (_cockpitCamera != null)
            {
                _cockpitCamera.fieldOfView = _podSavedCockpitFov;
            }

            _podFovLockCaptured = false;
            _podFovLockActive = false;
        }

        private void SuppressNightVisionForFeed()
        {
            if (_nightVisionVolume == null)
            {
                NightVision nightVision = NightVision.i;
                if (nightVision != null)
                {
                    FieldInfo field = typeof(NightVision).GetField(
                        "postProcessing",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    _nightVisionVolume = field != null
                        ? field.GetValue(nightVision) as Volume
                        : null;
                    if (_nightVisionVolume != null)
                    {
                        _nightVisionWasEnabled = _nightVisionVolume.enabled;
                    }
                }
            }

            if (_nightVisionVolume != null)
            {
                _nightVisionVolume.enabled = false;
                _nightVisionSuppressed = true;
            }

            LevelInfo levelInfo = NetworkSceneSingleton<LevelInfo>.i;
            if (levelInfo != null && levelInfo.PostProcessing != null)
            {
                levelInfo.PostProcessing.enabled = true;
            }
        }

        private void RestoreNightVisionAfterFeed()
        {
            if (!_nightVisionSuppressed || _nightVisionVolume == null)
            {
                return;
            }

            bool active = _nightVisionWasEnabled;
            NightVision nightVision = NightVision.i;
            if (nightVision != null)
            {
                FieldInfo field = typeof(NightVision).GetField(
                    "nightVisActive",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (field != null)
                {
                    active = (bool)field.GetValue(nightVision);
                }
            }

            _nightVisionVolume.enabled = active;
            LevelInfo levelInfo = NetworkSceneSingleton<LevelInfo>.i;
            if (levelInfo != null && levelInfo.PostProcessing != null)
            {
                levelInfo.PostProcessing.enabled = !active;
            }

            _nightVisionSuppressed = false;
        }

        private float GetFlirToneFloor()
        {
            float brightness = Mathf.Clamp01(_flirBrightness.Value);
            float gamma = Mathf.Max(_flirGamma.Value, 0.01f);
            return Mathf.Pow(brightness, gamma);
        }

        private float ClampExposureTarget(float target)
        {
            float floor = Mathf.Clamp(
                GetFlirToneFloor() + 0.02f,
                0.02f,
                0.9f);
            float black = Mathf.Clamp01(_flirBlackLevel.Value);
            float displayedFloor = Mathf.Clamp(
                floor,
                Mathf.Min(0.95f, black + 0.02f),
                0.95f);
            return Mathf.Clamp(target, displayedFloor, 0.95f);
        }

        private float TargetPrePolarity(float displayedTarget)
        {
            float black = Mathf.Clamp(_flirBlackLevel.Value, 0f, 0.5f);
            float display = Mathf.Clamp(
                displayedTarget,
                black + 0.001f,
                0.999f);
            float prePolarity =
                _flirPolarity.Value == FlirPolarity.BlackHot
                    ? 1f - (display - black) / Mathf.Max(0.0001f, 1f - black)
                    : display;
            return Mathf.Clamp(prePolarity, 0.02f, 0.98f);
        }

        private void UpdateExposureEstimate()
        {
            if (_currentMode == SeeThroughMode.CCTV)
            {
                _visionStatus = "CCTV";
                _autoExposureStatus = "CCTV";
                _autoExposureSkyHold = false;
                return;
            }

            if (_currentMode == SeeThroughMode.LightAmp)
            {
                UpdateLightAmpExposure();
                return;
            }

            FlirPolarity polarity = _flirPolarity.Value;
            if (!_autoExposurePolarityKnown)
            {
                _autoExposureLastPolarity = polarity;
                _autoExposurePolarityKnown = true;
            }
            else if (polarity != _autoExposureLastPolarity)
            {
                _autoExposureLastPolarity = polarity;
                _autoExposureRuntimeEv = 0f;
                _autoExposureRuntimeGain = 1f;
                _autoExposureDesiredEv = 0f;
                _autoExposureTargetClamped = false;
                _nextExposureUpdate = 0f;
                RecordTesterLog("Auto exposure reset for polarity change.");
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
            _autoExposureEffectiveTarget = target;
            float desiredEv;
            float measuredSignal;
            bool hasSceneSamples = false;
            if (feedMetering &&
                _flirMetering != null &&
                _flirMetering.HasResult)
            {
                desiredEv = ComputeFeedExposureEv(
                    target,
                    out measuredSignal,
                    out hasSceneSamples);
                if (hasSceneSamples)
                {
                    _sceneLumaEstimate = Mathf.Max(
                        _flirMetering.SceneLuma,
                        0.0001f);
                }
            }
            else
            {
                float ambient = Mathf.Max(EstimateAmbientLuma(), 0.0001f);
                float smoothing = 1f - Mathf.Exp(
                    -Mathf.Max(_autoExposureSpeed.Value, 0.1f) * interval);
                _sceneLumaEstimate = Mathf.Lerp(
                    _sceneLumaEstimate,
                    ambient,
                    smoothing);
                desiredEv = ComputeAmbientExposureEv(
                    _sceneLumaEstimate,
                    target,
                    out measuredSignal);
            }

            _autoExposureMeasuredSignal = measuredSignal;
            _autoExposureDesiredEv = desiredEv;

            float currentEv = _autoExposureRuntimeEv;
            if (!auto)
            {
                currentEv = Mathf.Lerp(
                    currentEv,
                    0f,
                    1f - Mathf.Exp(
                        -Mathf.Max(_autoExposureSpeed.Value, 0.1f) * interval));
                if (Mathf.Abs(currentEv) < 0.01f)
                {
                    currentEv = 0f;
                }
            }
            else
            {
                float error = desiredEv - currentEv;
                if (Mathf.Abs(error) > _autoExposureDeadband.Value)
                {
                    currentEv = Mathf.Lerp(
                        currentEv,
                        desiredEv,
                        1f - Mathf.Exp(
                            -Mathf.Max(_autoExposureSpeed.Value, 0.1f) * interval));
                }
            }

            currentEv = Mathf.Clamp(
                currentEv,
                AutoExposureMinEv,
                AutoExposureMaxEv);
            _autoExposureRuntimeEv = currentEv;
            float autoGain = auto ? Mathf.Pow(2f, currentEv) : 1f;
            _autoExposureRuntimeGain = autoGain;
            float manualGain = Mathf.Clamp(_autoExposureGain.Value, 0.25f, 4f);
            float compensation = Mathf.Pow(
                2f,
                Mathf.Clamp(_exposureCompensation.Value, -3f, 3f));
            _manualExposureGain = manualGain * compensation;
            _exposure = Mathf.Clamp(
                autoGain * _manualExposureGain,
                0.0001f,
                65536f);

            UpdateAutoExposureStatus(
                feedMetering,
                target,
                manualGain,
                compensation);
            _visionStatus = "FLIR AE " + (auto ? "ON" : "OFF");
            if (auto && _autoExposureSkyHold)
            {
                _visionStatus = "FLIR AE SKY HOLD";
            }

            AppendAutoExposureTrace(
                feedMetering,
                target,
                manualGain,
                compensation);
        }

        private void UpdateLightAmpExposure()
        {
            _autoExposureSkyHold = false;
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
                ? Mathf.Max(_flirMetering.LastLuma, 0.0001f)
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
                1024f);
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
                    ? (_flirMetering != null && _flirMetering.HasResult
                        ? "FEED"
                        : "FEED WAIT")
                    : "AMBIENT",
                Region = _autoExposureMeteringRegion.Value.ToString(),
                BlackSkyMode = "Automatic",
                RawLuma = _sceneLumaEstimate,
                TrimmedLuma = _autoExposureTrimmedLuma,
                SkyFraction = _autoExposureSkyFraction,
                SkyTrim = _autoExposureSkyTrim,
                SkyDominant = _autoExposureSkyDominant,
                TargetMode = _autoExposureSkyHold
                    ? "SKY HOLD"
                    : _autoExposureSkyDominant ? "SKY" : "SCENE",
                Clamped = _autoExposureTargetClamped,
                SignalPre = _autoExposureMeasuredPrePolarity,
                SignalPost = _autoExposureMeasuredSignal,
                Target = target,
                EV = _autoExposureRuntimeEv,
                AutoGain = _autoExposureRuntimeGain,
                ManualGain = manualGain,
                Compensation = compensation,
                Exposure = _exposure,
                Samples = _autoExposureIncludedSamples,
                Error = feedMetering && _flirMetering != null
                    ? _flirMetering.LastError
                    : "ambient fallback"
            });
        }

        private float ComputeFeedExposureEv(
            float target,
            out float measuredSignal,
            out bool hasSceneSamples)
        {
            measuredSignal = target;
            hasSceneSamples = false;
            _autoExposureIncludedSamples = 0;
            _autoExposureBlackCutoff = 0f;
            _autoExposureMeasuredPrePolarity = 0f;
            _autoExposureSkyFraction = 0f;
            _autoExposureSkyTrim = 0f;
            _autoExposureSkyDominant = false;
            _autoExposureSkyHold = false;
            _autoExposureTargetClamped = false;

            if (_flirMetering == null ||
                !_flirMetering.HasResult ||
                _flirMetering.SampleSize <= 0)
            {
                return 0f;
            }

            float[] samples = _flirMetering.LumaSamples;
            bool[] skySamples = _flirMetering.SkySamples;
            int size = _flirMetering.SampleSize;
            int available = size * size;
            if (samples == null || samples.Length < available)
            {
                return 0f;
            }

            int count = 0;
            int skyCount = 0;
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    int sampleIndex = y * size + x;
                    bool sky = skySamples != null &&
                               sampleIndex < skySamples.Length &&
                               skySamples[sampleIndex];
                    if (sky)
                    {
                        skyCount++;
                        continue;
                    }

                    float raw = samples[sampleIndex];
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

            _autoExposureSkyFraction = available > 0
                ? Mathf.Clamp01(skyCount / (float)available)
                : 0f;

            if (count == 0)
            {
                // The whole metering region is sky. Hold the last exposure
                // instead of letting a bright or dark sky drive the AE loop.
                _autoExposureSkyDominant = true;
                _autoExposureSkyHold = true;
                _autoExposureSkyTrim = 0f;
                return _autoExposureRuntimeEv;
            }

            hasSceneSamples = true;
            _autoExposureSkyDominant = skyCount > count;
            Array.Sort(
                _meterLumaScratch,
                _meterWeightScratch,
                0,
                count);

            int highlightTrim = Mathf.Clamp(
                Mathf.RoundToInt(count * 0.02f),
                0,
                Mathf.Max(0, count / 4));
            int start = 0;
            int end = Mathf.Clamp(
                count - highlightTrim,
                start + 1,
                count);
            _autoExposureIncludedSamples = end - start;
            _autoExposureBlackCutoff = 0f;
            _autoExposureTrimmedLuma = WeightedLumaAverage(start, end);

            float targetPrePolarity = TargetPrePolarity(target);
            float ev = FindExposureEvForSamples(
                targetPrePolarity,
                start,
                end);
            float prePolarity = EvaluateMeterSamples(ev, start, end);
            _autoExposureMeasuredPrePolarity = prePolarity;
            measuredSignal = _flirPolarity.Value == FlirPolarity.BlackHot
                ? 1f - prePolarity
                : prePolarity;
            _autoExposureTargetClamped =
                (ev >= AutoExposureMaxEv - 0.0005f &&
                 prePolarity < targetPrePolarity - 0.005f) ||
                (ev <= AutoExposureMinEv + 0.0005f &&
                 prePolarity > targetPrePolarity + 0.005f);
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
            _autoExposureSkyFraction = 0f;
            _autoExposureSkyTrim = 0f;
            _autoExposureSkyDominant = false;
            _autoExposureSkyHold = false;
            _autoExposureTargetClamped = false;
            float targetPrePolarity = TargetPrePolarity(target);
            float low = AutoExposureMinEv;
            float high = AutoExposureMaxEv;
            for (int i = 0; i < 28; i++)
            {
                float mid = (low + high) * 0.5f;
                float signal = EvaluateToneSignal(
                    luma,
                    Mathf.Pow(2f, mid));
                if (signal < targetPrePolarity)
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
            measuredSignal = _flirPolarity.Value == FlirPolarity.BlackHot
                ? 1f - prePolarity
                : prePolarity;
            _autoExposureTargetClamped =
                (ev >= AutoExposureMaxEv - 0.0005f &&
                 prePolarity < targetPrePolarity - 0.005f) ||
                (ev <= AutoExposureMinEv + 0.0005f &&
                 prePolarity > targetPrePolarity + 0.005f);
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
            float targetPrePolarity,
            int start,
            int end)
        {
            float low = AutoExposureMinEv;
            float high = AutoExposureMaxEv;
            for (int i = 0; i < 28; i++)
            {
                float mid = (low + high) * 0.5f;
                float signal = EvaluateMeterSamples(mid, start, end);
                if (signal < targetPrePolarity)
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
            float signal = Mathf.Clamp01(
                exposed *
                Mathf.Max(_flirContrast.Value, 0.01f) *
                Mathf.Max(_flirGain.Value, 0.01f) +
                _flirBrightness.Value);
            return Mathf.Pow(
                signal,
                Mathf.Max(_flirGamma.Value, 0.01f));
        }

        private float GetMeteringRegionWeight(float nx, float ny)
        {
            switch (_autoExposureMeteringRegion.Value)
            {
                case AutoExposureMeteringRegion.Center50:
                    return Mathf.Abs(nx) <= 0.5f && Mathf.Abs(ny) <= 0.5f
                        ? 1f
                        : 0.1f;
                case AutoExposureMeteringRegion.Spot25:
                    return Mathf.Abs(nx) <= 0.25f && Mathf.Abs(ny) <= 0.25f
                        ? 1f
                        : 0.05f;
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
                " sky=" + (_autoExposureSkyFraction * 100f).ToString("0") +
                "%" +
                " skyTrim=" + (_autoExposureSkyTrim * 100f).ToString("0") +
                "%" +
                " targetMode=" +
                (_autoExposureSkyHold
                    ? "SKY HOLD"
                    : _autoExposureSkyDominant ? "SKY" : "SCENE") +
                (_autoExposureTargetClamped ? " CLAMP" : string.Empty) +
                " cut=" + _autoExposureBlackCutoff.ToString("0.0000") +
                " samples=" + _autoExposureIncludedSamples +
                " region=" + region +
                " " + polarity +
                " EV=" + _autoExposureRuntimeEv.ToString("+0.00;-0.00;0.00") +
                " auto=" + auto +
                " manual=" + manualGain.ToString("0.00") +
                " comp=" + compensation.ToString("0.00") +
                " exp=" + _exposure.ToString("0.00");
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
                _cockpitCamera != null &&
                (IsArCanopyActive() ||
                 _cockpitOverlay.Value != CockpitOverlayMode.BehindPanel);

            int mainMask = _mainMaskOriginal |
                           (1 << OwnAircraftIsolation.CockpitExternalLayer) |
                           (1 << OwnAircraftIsolation.WorldOnlyLayer);
            if (!feedInCockpit)
            {
                mainMask |= 1 << OwnAircraftIsolation.FeedLayer;
            }

            _mainCamera.cullingMask = mainMask;

            if (_cockpitCamera != null)
            {
                int cockpitMask =
                    _cockpitMaskOriginal | (1 << OwnAircraftIsolation.CockpitExternalLayer);
                if (feedInCockpit)
                {
                    cockpitMask |= 1 << OwnAircraftIsolation.FeedLayer;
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

            if (_mainCamera != null)
            {
                _mainCamera.cullingMask = _mainMaskOriginal;
            }

            if (_cockpitCamera != null)
            {
                _cockpitCamera.cullingMask = _cockpitMaskOriginal;
            }

            _masksSaved = false;
            _mainMaskOriginal = 0;
            _cockpitMaskOriginal = 0;
        }

        private int ComputeFlirCullingMask(Camera mainCamera)
        {
            int mask = mainCamera.cullingMask;
            mask &= ~(1 << OwnAircraftIsolation.PanelLayer);
            mask &= ~(1 << OwnAircraftIsolation.CockpitExternalLayer);
            mask &= ~(1 << OwnAircraftIsolation.FeedLayer);
            mask &= ~(1 << OwnAircraftIsolation.WorldOnlyLayer);
            mask &= ~(1 << 3);
            mask &= ~(1 << 5);
            mask &= ~(1 << 7);
            mask &= ~(1 << 8);
            mask &= ~(1 << 9);
            mask &= ~(1 << 13);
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
                _adaptiveTimer = 0f;
                _adaptiveFrameAccum = 0f;
                _adaptiveFrames = 0;
                return;
            }

            _adaptiveTimer += deltaTime;
            _adaptiveFrameAccum += deltaTime;
            _adaptiveFrames++;
            float interval = Mathf.Max(0.5f, _adaptiveAdjustInterval.Value);
            if (_adaptiveTimer < interval)
            {
                return;
            }

            float averageFps = _adaptiveFrames /
                               Mathf.Max(0.0001f, _adaptiveFrameAccum);
            float target = Mathf.Max(30f, _adaptiveTargetFps.Value);
            float minimum = Mathf.Clamp01(_adaptiveMinScale.Value);
            float step = Mathf.Max(0.01f, _adaptiveStep.Value);
            if (averageFps < target * 0.95f)
            {
                _adaptiveScale = Mathf.Max(minimum, _adaptiveScale - step);
            }
            else if (averageFps > target * 1.05f)
            {
                _adaptiveScale = Mathf.Min(1f, _adaptiveScale + step);
            }

            _adaptiveTimer = 0f;
            _adaptiveFrameAccum = 0f;
            _adaptiveFrames = 0;
        }

        private void UpdateTargetOutlines(Aircraft aircraft)
        {
            // The AR Canopy reference HUD owns target markers while it is
            // active. Do not also publish feed-shader markers, or every target
            // receives two overlapping symbols.
            bool referenceHudOwnsMarkers =
                IsArCanopyActive() &&
                _referenceHudEnabled != null &&
                _referenceHudEnabled.Value &&
                (_coffinShowTargets == null || _coffinShowTargets.Value);
            if (referenceHudOwnsMarkers)
            {
                _outlineTracker.Reset();
                return;
            }

            if (_showTargetOutlines.Value &&
                !_targetingPodActive &&
                _flirBlend > 0.001f &&
                _flirRig != null &&
                _flirRig.Camera != null)
            {
                float interval = Mathf.Clamp(
                    _hmdCrosshairUpdateIntervalMs.Value,
                    5f,
                    100f) / 1000f;
                if (Time.unscaledTime < _nextCrosshairUpdateTime)
                {
                    return;
                }

                _nextCrosshairUpdateTime = Time.unscaledTime + interval;
                bool refreshCandidates =
                    Time.unscaledTime >= _nextOutlineCollectTime;
                if (refreshCandidates)
                {
                    float collectInterval = 1f / Mathf.Clamp(
                        _targetOutlineUpdateRate.Value,
                        1f,
                        60f);
                    _nextOutlineCollectTime =
                        Time.unscaledTime + collectInterval;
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

                _performance?.Begin(PerfSection.Outlines);
                _outlineTracker.UpdateGlobals(
                    aircraft,
                    _flirRig.Camera,
                    _targetMaxRange.Value,
                    _targetMaxCount.Value,
                    _showLastKnownTargets.Value,
                    _targetMarkingMode.Value,
                    _targetEnemyAircraft.Value,
                    _targetEnemyGround.Value,
                    _targetEnemyShips.Value,
                    _targetEnemyBuildings.Value,
                    _targetNeutrals.Value,
                    _targetUnknown.Value,
                    _targetRequireLineOfSight.Value,
                    _targetViewportMargin.Value,
                    true,
                    _flirBlend * _startupOpacity * _hmdOpacity.Value,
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
                    markerAspect,
                    _zoom,
                    refreshCandidates);
                _performance?.End(PerfSection.Outlines);
            }
            else
            {
                _outlineTracker.Reset();
            }
        }

        private void UpdateTargetMask(Aircraft aircraft)
        {
            if (_targetMask == null ||
                _flirRig == null ||
                _flirRig.Camera == null ||
                _flirRig.Texture == null)
            {
                return;
            }

            bool silhouette =
                _irSilhouetteEnabled.Value &&
                _irSilhouetteOpacity.Value > 0.001f &&
                _irSilhouetteScope.Value != TargetContourScope.Off;
            bool contour =
                !IsArCanopyActive() &&
                _targetContourOverlay.Value &&
                _targetContourOpacity.Value > 0.001f &&
                _targetContourScope.Value != TargetContourScope.Off;
            if ((!silhouette && !contour) ||
                _flirBlend <= 0.001f ||
                GetEffectiveVisionMode() != SeeThroughMode.FLIR)
            {
                _targetMask.SetActive(false);
                Shader.SetGlobalFloat(PilotVisionGlobals.TargetMaskActive, 0f);
                _targetMaskSilhouetteUnits.Clear();
                _targetMaskContourUnits.Clear();
                _targetMaskSilhouetteHold.Clear();
                _targetMaskContourHold.Clear();
                _targetMaskLosCache.Clear();
                _targetMaskHoldRemovals.Clear();
                _targetMaskHeldCount = 0;
                _targetMaskSilhouetteDrawn = 0;
                _targetMaskContourDrawn = 0;
                _targetMaskMapVisibleCount = 0;
                _targetMaskLosRejectedCount = 0;
                _targetMaskLosTerrainCount = 0;
                _targetMaskLosOwnAircraftCount = 0;
                _targetMaskLosOtherCount = 0;
                return;
            }

            float interval = 1f / Mathf.Clamp(
                _contourMaskUpdateRate.Value,
                1f,
                60f);
            if (Time.unscaledTime < _nextTargetMaskUpdate)
            {
                return;
            }

            _nextTargetMaskUpdate = Time.unscaledTime + interval;
            _targetMaskLastCollectTime = Time.unscaledTime;
            _targetMaskSilhouetteUnits.Clear();
            _targetMaskContourUnits.Clear();
            float range = Mathf.Max(1000f, _irSilhouetteMaxRange.Value);

            float now = Time.unscaledTime;
            int heldUnits = 0;
            if (silhouette)
            {
                int rejected = SelectTargetMaskUnits(
                    aircraft,
                    _flirRig.Camera,
                    _irSilhouetteScope.Value,
                    _irSilhouetteBuildings.Value,
                    false,
                    false,
                    range,
                    _targetMaskSilhouetteUnits,
                    out int mapVisible,
                    out int losTerrain,
                    out int losOwnAircraft,
                    out int losOther);
                _targetMaskMapVisibleCount = mapVisible;
                _targetMaskLosRejectedCount = rejected;
                _targetMaskLosTerrainCount = losTerrain;
                _targetMaskLosOwnAircraftCount = losOwnAircraft;
                _targetMaskLosOtherCount = losOther;
                heldUnits += ApplyTargetMaskHold(
                    _targetMaskSilhouetteUnits,
                    _targetMaskSilhouetteHold,
                    now,
                    0,
                    TargetMaskHoldSeconds);
            }
            else
            {
                _targetMaskSilhouetteHold.Clear();
            }

            if (contour)
            {
                TargetContourScope contourScope =
                    _targetingPodActive && _podTdContourOverlay.Value
                        ? _podContourScope.Value
                        : _targetContourScope.Value;
                float contourRange = _targetingPodActive
                    ? _podOverlayRange.Value
                    : _targetMaxRange.Value;
                SelectTargetMaskUnits(
                    aircraft,
                    _flirRig.Camera,
                    contourScope,
                    _targetEnemyBuildings.Value,
                    _enemiesOnly.Value,
                    true,
                    contourRange,
                    _targetMaskContourUnits,
                    out _,
                    out _,
                    out _,
                    out _);
                int limit = Mathf.Clamp(
                    _targetContourMaxTargets.Value,
                    1,
                    64);
                float contourHold = _targetContourKeepPrevious.Value
                    ? 3f
                    : TargetMaskHoldSeconds;
                heldUnits += ApplyTargetMaskHold(
                    _targetMaskContourUnits,
                    _targetMaskContourHold,
                    now,
                    limit,
                    contourHold);
            }
            else
            {
                _targetMaskContourHold.Clear();
            }

            _targetMaskHeldCount = heldUnits;

            _targetMask.ActiveLodOnly = _irSilhouetteActiveLod.Value;
            _targetMask.Update(
                _flirRig.Camera,
                _flirRig.Texture,
                _targetContourResolutionScale.Value,
                _targetMaskSilhouetteUnits,
                _targetMaskContourUnits,
                true);

            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetMaskFillOpacity,
                silhouette
                    ? Mathf.Clamp01(_irSilhouetteOpacity.Value)
                    : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetMaskOutlineOpacity,
                contour
                    ? Mathf.Clamp01(_targetContourOpacity.Value)
                    : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetMaskOutlineThickness,
                Mathf.Clamp(_targetContourThickness.Value, 1f, 4f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetMaskFlipY,
                _irMaskFlipY.Value || _targetContourMaskFlipY.Value
                    ? 1f
                    : 0f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetMaskDebug,
                _irMaskPreview.Value ? 1f : 0f);
            Color contourColor = _targetContourColor.Value;
            contourColor.a = 1f;
            Shader.SetGlobalColor(
                PilotVisionGlobals.TargetContourColor,
                contourColor);
        }

        // Called from the feed camera's begin-render callback. The mask is
        // re-rendered at feed rate using the unit list collected at the slower
        // Contour Mask Update Rate, so silhouettes follow camera and target
        // motion every feed frame instead of stepping on the collection rate.
        private void RenderTargetMask(ScriptableRenderContext context)
        {
            if (_targetMask == null)
            {
                return;
            }

            _targetMask.RefreshRenderersIfDue();
            if (!_targetMask.IsActive)
            {
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.TargetMaskActive,
                    0f);
                _targetMaskSilhouetteDrawn = 0;
                _targetMaskContourDrawn = 0;
                return;
            }

            _performance?.Begin(PerfSection.Contours);
            _targetMask.Render(context);
            _performance?.End(PerfSection.Contours);

            _targetMaskLastRenderTime = Time.unscaledTime;
            _targetMaskSilhouetteDrawn = _targetMask.SilhouetteDrawn;
            _targetMaskContourDrawn = _targetMask.ContourDrawn;
            bool active = _targetMask.IsActive &&
                          _targetMask.Texture != null;
            Shader.SetGlobalTexture(
                PilotVisionGlobals.TargetMask,
                active
                    ? (Texture)_targetMask.Texture
                    : Texture2D.blackTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetMaskActive,
                active ? 1f : 0f);
        }

        private int ApplyTargetMaskHold(
            List<Unit> units,
            Dictionary<int, TargetMaskHoldEntry> hold,
            float now,
            int limit,
            float holdSeconds)
        {
            if (limit > 0 && units.Count > limit)
            {
                units.RemoveRange(limit, units.Count - limit);
            }

            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (unit == null)
                {
                    continue;
                }

                int id = unit.GetInstanceID();
                TargetMaskHoldEntry entry;
                if (!hold.TryGetValue(id, out entry))
                {
                    entry = new TargetMaskHoldEntry();
                    hold.Add(id, entry);
                }

                entry.Unit = unit;
                entry.Expires = now + Mathf.Max(0.05f, holdSeconds);
            }

            _targetMaskHoldRemovals.Clear();
            foreach (KeyValuePair<int, TargetMaskHoldEntry> pair in hold)
            {
                Unit unit = pair.Value.Unit;
                if (unit == null ||
                    unit.disabled ||
                    pair.Value.Expires <= now)
                {
                    _targetMaskHoldRemovals.Add(pair.Key);
                }
            }

            for (int i = 0; i < _targetMaskHoldRemovals.Count; i++)
            {
                hold.Remove(_targetMaskHoldRemovals[i]);
            }

            int held = 0;
            if (limit <= 0 || units.Count < limit)
            {
                foreach (KeyValuePair<int, TargetMaskHoldEntry> pair in hold)
                {
                    if (limit > 0 && units.Count >= limit)
                    {
                        break;
                    }

                    Unit unit = pair.Value.Unit;
                    if (unit == null || unit.disabled)
                    {
                        continue;
                    }

                    bool duplicate = false;
                    for (int i = 0; i < units.Count; i++)
                    {
                        if (units[i] == unit)
                        {
                            duplicate = true;
                            break;
                        }
                    }

                    if (duplicate)
                    {
                        continue;
                    }

                    units.Add(unit);
                    held++;
                }
            }

            return held;
        }

        private int SelectTargetMaskUnits(
            Aircraft aircraft,
            Camera camera,
            TargetContourScope scope,
            bool includeBuildings,
            bool enemiesOnly,
            bool includeAircraft,
            float maxRange,
            List<Unit> results,
            out int mapVisible,
            out int losTerrain,
            out int losOwnAircraft,
            out int losOther)
        {
            results.Clear();
            _targetMaskSources.Clear();
            _targetMaskSeen.Clear();
            mapVisible = 0;
            losTerrain = 0;
            losOwnAircraft = 0;
            losOther = 0;
            if (scope == TargetContourScope.Off)
            {
                return 0;
            }

            float now = Time.unscaledTime;
            if (_targetMaskLosCache.Count > 0)
            {
                _targetMaskLosRemovals.Clear();
                foreach (KeyValuePair<int, TargetMaskLosCacheEntry> pair in
                         _targetMaskLosCache)
                {
                    if (pair.Value.Expires <= now)
                    {
                        _targetMaskLosRemovals.Add(pair.Key);
                    }
                }

                for (int i = 0; i < _targetMaskLosRemovals.Count; i++)
                {
                    _targetMaskLosCache.Remove(_targetMaskLosRemovals[i]);
                }
            }

            List<Unit> targets = aircraft != null &&
                                 aircraft.weaponManager != null
                ? aircraft.weaponManager.GetTargetList()
                : null;

            if (scope == TargetContourScope.SelectedTarget)
            {
                if (targets != null && targets.Count > 0)
                {
                    _targetMaskSources.Add(targets[0]);
                }
                else if (_podTarget != null)
                {
                    Unit podTarget = _podTarget.PrimaryUnit != null
                        ? _podTarget.PrimaryUnit
                        : _podTarget.Target;
                    if (podTarget != null)
                    {
                        _targetMaskSources.Add(podTarget);
                    }
                }
            }
            else if (scope == TargetContourScope.TargetList)
            {
                if (targets != null)
                {
                    _targetMaskSources.AddRange(targets);
                }
            }
            else
            {
                if (targets != null)
                {
                    _targetMaskSources.AddRange(targets);
                }

                FactionHQ hq = aircraft != null
                    ? aircraft.NetworkHQ
                    : null;
                if (hq != null)
                {
                    foreach (KeyValuePair<PersistentID, TrackingInfo> entry in
                             hq.trackingDatabase)
                    {
                        TrackingInfo info = entry.Value;
                        Unit unit;
                        if (info != null &&
                            info.Observed() &&
                            info.TryGetUnit(out unit) &&
                            unit != null)
                        {
                            _targetMaskSources.Add(unit);
                        }
                    }
                }

                if (CombatHudMarkersField != null &&
                    SceneSingleton<CombatHUD>.i != null)
                {
                    List<HUDUnitMarker> markers =
                        CombatHudMarkersField.GetValue(
                            SceneSingleton<CombatHUD>.i) as
                            List<HUDUnitMarker>;
                    if (markers != null)
                    {
                        for (int i = 0; i < markers.Count; i++)
                        {
                            HUDUnitMarker marker = markers[i];
                            if (marker != null && marker.unit != null)
                            {
                                _targetMaskSources.Add(marker.unit);
                            }
                        }
                    }
                }
            }

            Vector3 origin = aircraft != null
                ? aircraft.transform.position
                : camera != null
                    ? camera.transform.position
                    : Vector3.zero;
            int rejectedLos = 0;
            for (int i = 0; i < _targetMaskSources.Count; i++)
            {
                Unit unit = _targetMaskSources[i];
                if (unit == null ||
                    unit.disabled ||
                    unit == aircraft ||
                    (!includeAircraft && unit is Aircraft) ||
                    (!(unit is Aircraft) &&
                     !(unit is GroundVehicle) &&
                     !(unit is Ship) &&
                     !(includeBuildings && unit is Building)))
                {
                    continue;
                }

                if (enemiesOnly &&
                    (unit.NetworkHQ == null ||
                     unit.NetworkHQ == aircraft.NetworkHQ))
                {
                    continue;
                }

                if ((unit.transform.position - origin).sqrMagnitude >
                    maxRange * maxRange)
                {
                    continue;
                }

                if (!_targetMaskSeen.Add(unit.GetInstanceID()))
                {
                    continue;
                }

                mapVisible++;
                if (_targetMaskRequireLos.Value)
                {
                    int id = unit.GetInstanceID();
                    TargetMaskLosCacheEntry entry;
                    bool visible;
                    if (!_targetMaskLosCache.TryGetValue(id, out entry) ||
                        entry.Expires <= now)
                    {
                        TargetMaskLosHitKind hitKind;
                        visible = HasTargetMaskLineOfSight(
                            camera,
                            unit,
                            aircraft,
                            out hitKind);
                        entry.Visible = visible;
                        entry.Expires = now + TargetMaskLosHoldSeconds;
                        entry.HitKind = hitKind;
                        _targetMaskLosCache[id] = entry;
                    }
                    else
                    {
                        visible = entry.Visible;
                    }

                    if (!visible)
                    {
                        rejectedLos++;
                        switch (entry.HitKind)
                        {
                            case TargetMaskLosHitKind.Terrain:
                                losTerrain++;
                                break;
                            case TargetMaskLosHitKind.OwnAircraft:
                                losOwnAircraft++;
                                break;
                            default:
                                losOther++;
                                break;
                        }

                        continue;
                    }
                }

                results.Add(unit);
            }

            return rejectedLos;
        }

        private static bool HasTargetMaskLineOfSight(
            Camera camera,
            Unit unit,
            Unit localAircraft,
            out TargetMaskLosHitKind hitKind)
        {
            hitKind = TargetMaskLosHitKind.None;
            if (camera == null || unit == null)
            {
                return false;
            }

            // Ground-unit pivots often sit at or below the terrain. Aim at a
            // point inside the upper hull instead of the pivot, otherwise the
            // terrain hit just short of the target is reported as a blocker.
            float lift = Mathf.Clamp(unit.maxRadius * 0.5f, 0.5f, 2.5f);
            Vector3 end = unit.transform.position + Vector3.up * lift;
            Vector3 start = camera.transform.position +
                            camera.transform.forward *
                            (camera.nearClipPlane + 0.5f);

            int mask = ~((1 << OwnAircraftIsolation.PanelLayer) |
                         (1 << OwnAircraftIsolation.CockpitExternalLayer) |
                         (1 << OwnAircraftIsolation.FeedLayer) |
                         (1 << OwnAircraftIsolation.WorldOnlyLayer) |
                         (1 << 5));
            float tolerance = Mathf.Max(1.5f, unit.maxRadius * 1.5f);

            // The ray starts inside the cockpit. If it hits the local aircraft,
            // restart just past that hit instead of rejecting every target.
            for (int attempt = 0; attempt < 4; attempt++)
            {
                float distance = Vector3.Distance(start, end);
                if (distance <= camera.nearClipPlane + 0.3f)
                {
                    hitKind = TargetMaskLosHitKind.None;
                    return true;
                }

                RaycastHit hit;
                if (!Physics.Linecast(
                        start,
                        end,
                        out hit,
                        mask,
                        QueryTriggerInteraction.Ignore))
                {
                    hitKind = TargetMaskLosHitKind.None;
                    return true;
                }

                Unit hitUnit = hit.collider != null
                    ? hit.collider.GetComponentInParent<Unit>()
                    : null;
                if (hitUnit == unit)
                {
                    hitKind = TargetMaskLosHitKind.Target;
                    return true;
                }

                if (localAircraft != null && hitUnit == localAircraft)
                {
                    hitKind = TargetMaskLosHitKind.OwnAircraft;
                    Vector3 direction = (end - hit.point).normalized;
                    start = hit.point + direction * 0.1f;
                    continue;
                }

                if (hit.distance >= distance - tolerance)
                {
                    hitKind = TargetMaskLosHitKind.Target;
                    return true;
                }

                bool terrain = hit.collider != null &&
                    (hit.collider.gameObject.layer == 4 ||
                     hit.collider.GetType().Name.IndexOf(
                         "Terrain",
                         StringComparison.OrdinalIgnoreCase) >= 0);
                hitKind = terrain
                    ? TargetMaskLosHitKind.Terrain
                    : TargetMaskLosHitKind.Other;
                return false;
            }

            hitKind = TargetMaskLosHitKind.OwnAircraft;
            return false;
        }

        private void UpdateThermalEffectMask()
        {
            bool active =
                _sessionActive &&
                _flirBlend > 0.001f &&
                GetEffectiveVisionMode() == SeeThroughMode.FLIR &&
                _hotEffects != null &&
                _hotEffects.Value;
            _thermalEffectMask?.Update(
                active,
                _flirRig != null ? _flirRig.Camera : null,
                _profileAircraft,
                _effectFadeOut != null
                    ? _effectFadeOut.Value
                    : 1.5f,
                _zoom,
                _effectMaskDamageSmoke != null &&
                _effectMaskDamageSmoke.Value,
                _effectMaskMaxHeatBlurSize != null
                    ? _effectMaskMaxHeatBlurSize.Value
                    : 0.75f);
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
            UpdateCanopyDeadPixels(
                aircraft,
                IsArCanopyActive() && _flirBlend > 0.001f);
        }

        private void UpdateCanopyDeadPixels(
            Aircraft aircraft,
            bool visible)
        {
            if (_canopyDeadPixels == null)
            {
                return;
            }

            bool damageActive =
                _sensorEffects != null &&
                _sensorEffects.DeadPixelsActive &&
                _nukeDeadPixels != null &&
                _nukeDeadPixels.Value &&
                _nukeEffectsEnabled != null &&
                _nukeEffectsEnabled.Value;
            _canopyDeadPixels.Update(
                aircraft,
                _canopyDeadPixelShader,
                _cockpitCamera != null ? _cockpitCamera : _mainCamera,
                visible && damageActive,
                _sensorEffects != null
                    ? _sensorEffects.DeadPixelSeed
                    : 0f,
                _sensorEffects != null
                    ? _sensorEffects.DeadPixelCount
                    : 0f);

            if (visible && damageActive)
            {
                float seed = _sensorEffects.DeadPixelSeed;
                if (!Mathf.Approximately(seed, _canopyDeadPixelLoggedSeed) ||
                    (_canopyDeadPixels.PieceCount == 0 &&
                     Time.unscaledTime >= _nextCanopyDeadPixelLog))
                {
                    _canopyDeadPixelLoggedSeed = seed;
                    _nextCanopyDeadPixelLog =
                        Time.unscaledTime + 2f;
                    Logger.LogInfo(
                        "Canopy dead pixels: shader=" +
                        (_canopyDeadPixelShader != null
                            ? _canopyDeadPixelShader.name
                            : "missing") +
                        " seed=" + seed.ToString("0") +
                        " glass=" + _canopyDeadPixels.GlassCount +
                        " pieces=" + _canopyDeadPixels.PieceCount +
                        " status=" + _canopyDeadPixels.LastStatus);
                }
            }
        }

        private SensorEffectSettings BuildSensorEffectSettings()
        {
            return new SensorEffectSettings
            {
                Enabled = _nukeEffectsEnabled.Value,
                YieldThresholdKilotons = _nukeYieldThreshold.Value,
                DistortionStrength = _nukeDistortionStrength.Value,
                DistortionDuration = _nukeDistortionDuration.Value,
                FadeOutSeconds = _nukeFadeOut.Value,
                DistortionFrequency = _nukeDistortionFrequency.Value,
                DistortionPixelSize = _nukeDistortionPixelSize.Value,
                DeadPixels = _nukeDeadPixels.Value,
                DeadPixelCount = _nukeDeadPixelCount.Value,
                DeadPixelSize = _nukeDeadPixelSize.Value,
                DeadPixelStyle = _nukeDeadPixelStyle.Value,
                DeadPixelColor = _nukeDeadPixelColor.Value
            };
        }

        private void UpdateTurretGimbal(Aircraft aircraft)
        {
            if (_turretGimbal == null)
            {
                return;
            }

            TurretGimbalSettings settings = new TurretGimbalSettings
            {
                Enabled = _turretGimbalEnabled.Value,
                AircraftTokens = _turretGimbalAircraftTokens.Value,
                ShowDoorGunners = _turretGimbalShowDoorGunners.Value,
                LimitsWarningThreshold = _turretGimbalLimitsThreshold.Value,
                DualGunnerLayout = _turretGimbalDualGunnerLayout.Value,
                AimDiagnostics = _turretGimbalAimDiagnostics.Value,
                AimErrorThreshold = _turretGimbalAimErrorThreshold.Value,
                AimStallSpeed = _turretGimbalAimStallSpeed.Value
            };

            CameraStateManager cameraManager = SceneSingleton<CameraStateManager>.i;
            Vector3 manualAimDirection;
            if (cameraManager != null)
            {
                manualAimDirection = cameraManager.transform.forward;
            }
            else if (_cockpitCamera != null)
            {
                manualAimDirection = _cockpitCamera.transform.forward;
            }
            else if (_mainCamera != null)
            {
                manualAimDirection = _mainCamera.transform.forward;
            }
            else
            {
                manualAimDirection = aircraft.transform.forward;
            }

            _turretGimbal.UpdateGlobals(
                aircraft,
                _flirBlend,
                settings,
                manualAimDirection,
                Logger.LogInfo,
                Logger.LogWarning);

        }

        private SeeThroughMode GetEffectiveVisionMode()
        {
            return _currentMode == SeeThroughMode.Off &&
                   _lastVisionMode != SeeThroughMode.Off
                ? _lastVisionMode
                : _currentMode;
        }

        private void ApplyColorGlobals()
        {
            if (GetEffectiveVisionMode() == SeeThroughMode.FLIR)
            {
                Color flirColor = _flirColor.Value;
                flirColor.a = 1f;
                Shader.SetGlobalColor(
                    PilotVisionGlobals.OverlayColor,
                    flirColor);
            }

            Color frameColor = _hmdFrameColor.Value;
            frameColor.a = 1f;
            Shader.SetGlobalColor(PilotVisionGlobals.FrameColor, frameColor);

            Shader.SetGlobalColor(PilotVisionGlobals.TargetColor, _targetColor.Value);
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
            Shader.SetGlobalFloat(
                PilotVisionGlobals.HotEffects,
                toneMode == SeeThroughMode.FLIR && _hotEffects.Value
                    ? 1f
                    : 0f);

            switch (toneMode)
            {
                case SeeThroughMode.CCTV:
                {
                    Color tint = _cctvTint.Value;
                    tint.a = 1f;
                    Shader.SetGlobalColor(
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
                    Shader.SetGlobalColor(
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
                    float nightBoost = Mathf.Lerp(
                        1f,
                        Mathf.Max(_lightAmpNightBoost.Value, 1f),
                        1f - Mathf.Clamp01(_lightAmpMeasuredLuma / 0.10f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.ManualGain,
                        nightBoost);
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.LightAmpBloom,
                        Mathf.Max(_lightAmpBloom.Value, 0f));
                    return;
                }

                default:
                {
                    Color flirColor = _flirColor.Value;
                    flirColor.a = 1f;
                    Shader.SetGlobalColor(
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
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.Exposure,
                        Mathf.Clamp(
                            _autoExposureRuntimeGain,
                            0.0001f,
                            65536f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.ManualGain,
                        Mathf.Clamp(_manualExposureGain, 0.0001f, 64f));
                    Shader.SetGlobalFloat(
                        PilotVisionGlobals.LightAmpBloom,
                        0f);
                    return;
                }
            }
        }

        private void ApplyGlobals(float blend)
        {
            ApplyColorGlobals();

            float windowWidth = GetWindowWidthFraction();
            float windowHeight = GetWindowHeightFraction();
            if (IsArCanopyActive())
            {
                windowWidth = 1f;
                windowHeight = 1f;
            }
            if (_targetingPodActive)
            {
                float feedAspect = _podFeedWidthPixels.Value /
                                   (float)Mathf.Max(
                                       1,
                                       _podFeedHeightPixels.Value);
                windowHeight = Mathf.Clamp(
                    _podPanelSize.Value,
                    0.15f,
                    0.55f);
                windowWidth = windowHeight * feedAspect *
                              Screen.height /
                              Mathf.Max(1f, Screen.width);
            }

            float windowAspect = (Screen.width * windowWidth) /
                                 Mathf.Max(1f, Screen.height * windowHeight);

            float half = 0.5f / (1f + GetActiveWindowPadding() * 2f);
            Shader.SetGlobalVector(
                PilotVisionGlobals.Window,
                new Vector4(0.5f, 0.5f, half, half));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ArCanopyActive,
                IsArCanopyActive() ? 1f : 0f);
            Shader.SetGlobalFloat(PilotVisionGlobals.Aspect, windowAspect);
            Shader.SetGlobalVector(
                PilotVisionGlobals.DisplayPixels,
                new Vector4(
                    Mathf.Max(1f, Screen.width * windowWidth),
                    Mathf.Max(1f, Screen.height * windowHeight),
                    0f,
                    0f));

            float normalization = 1f / Mathf.Max(windowHeight * 0.5f, 0.0001f);
            bool arCanopyActive = IsArCanopyActive();
            Shader.SetGlobalFloat(
                PilotVisionGlobals.CornerRadius,
                arCanopyActive
                    ? 0f
                    : Mathf.Max(_cornerRadius.Value, 0f) * normalization);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.Feather,
                arCanopyActive
                    ? 0.00001f
                    : Mathf.Max(_feather.Value, 0.00001f) * normalization);

            float hmdOpacity = arCanopyActive ? 1f : _hmdOpacity.Value;
            float visibility = Mathf.Clamp01(
                blend * _startupOpacity * hmdOpacity);
            // HMD Opacity dims the whole HMD. Sensor Feed Opacity is an extra
            // feed-only multiplier. AR Canopy stays fully opaque.
            float feedOpacity = arCanopyActive
                ? 1f
                : Mathf.Clamp01(_hmdFeedOpacity.Value);
            float feedVisibility = Mathf.Clamp01(
                blend * _startupOpacity * feedOpacity * hmdOpacity);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FlirActive,
                _enableFlirTint.Value ? feedVisibility : 0f);
            ApplyVisionToneGlobals();

            Shader.SetGlobalFloat(
                PilotVisionGlobals.FrameBrightness,
                arCanopyActive ? 0f : Mathf.Max(_hmdFrameBrightness.Value, 0f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.GlowBrightness,
                arCanopyActive ? 0f : Mathf.Max(_hmdGlowBrightness.Value, 0f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.BorderWidth,
                arCanopyActive
                    ? 0.0001f
                    : Mathf.Max(_hmdBorderWidth.Value, 0.0001f) * normalization);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.GlowWidth,
                arCanopyActive
                    ? 0f
                    : Mathf.Max(_hmdGlowWidth.Value, 0f) * normalization);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ShadowWidth,
                arCanopyActive
                    ? 0f
                    : Mathf.Max(_hmdShadowWidth.Value, 0f) * normalization);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ShadowOpacity,
                arCanopyActive ? 0f : Mathf.Clamp01(_hmdShadowOpacity.Value));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.FrameOpacity,
                arCanopyActive || !_showHmdFrame.Value
                    ? 0f
                    : visibility * Mathf.Clamp01(_hmdFrameOpacity.Value));

            RenderTexture texture = _flirRig != null ? _flirRig.Texture : null;
            Shader.SetGlobalVector(
                PilotVisionGlobals.FeedSize,
                texture != null
                    ? new Vector4(texture.width, texture.height, 0f, 0f)
                    : new Vector4(1f, 1f, 0f, 0f));

            float pixelRatio = 1f;
            float pixelSoftness = Mathf.Clamp01(_pixelSoftness);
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

                float totalZoom = Mathf.Max(1f, _zoom * cameraZoom);
                float zoomT = Mathf.InverseLerp(
                    _pixelationStartZoom,
                    _maxZoom,
                    totalZoom);
                float maxScale = Mathf.Min(
                    _maxZoomPixelScale,
                    _resolutionScale);
                float effectiveScale = Mathf.Lerp(_resolutionScale, maxScale, zoomT);

                if (effectiveScale < _resolutionScale - 0.001f)
                {
                    float ratio = Mathf.Clamp(
                        effectiveScale / Mathf.Max(_resolutionScale, 0.0001f),
                        0.01f,
                        1f);
                    pixelRatio = Mathf.Min(pixelRatio, ratio);
                }
            }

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
                pixelSoftness = _activeStartupPixelSoftness;
            }

            float gridX = 0f;
            float gridY = 0f;
            if (texture != null && pixelRatio < 0.999f)
            {
                gridX = Mathf.Max(1f, texture.width * pixelRatio);
                gridY = Mathf.Max(1f, texture.height * pixelRatio);
            }

            Shader.SetGlobalVector(
                PilotVisionGlobals.PixelGrid,
                new Vector4(gridX, gridY, 0f, 0f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.PixelSoftness,
                pixelSoftness);

            float startupMode = _startupEffectActive
                ? (float)StartupEffectCatalog.ShaderMode(
                    _activeStartupEffect)
                : 0f;
            float startupProgress = _startupEffectActive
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

            ComputeGimbalLayout(
                windowWidth,
                windowHeight,
                out float windowPixelsX,
                out float windowPixelsY,
                out float gimbalMarginX,
                out float gimbalMarginY,
                out float gimbalWidth,
                out float gimbalHeight);

            bool showTurretGauges =
                _turretGimbalDisplayStyle.Value != GimbalDisplayStyle.PlanView;
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TurretOpacity,
                _turretGimbalEnabled.Value && showTurretGauges
                    ? visibility * Mathf.Clamp01(_turretGimbalOpacity.Value)
                    : 0f);
            Shader.SetGlobalVector(
                PilotVisionGlobals.TurretBoxSize,
                new Vector4(gimbalWidth, gimbalHeight, 0f, 0f));
            Shader.SetGlobalVector(
                PilotVisionGlobals.TurretBoxMargin,
                new Vector4(gimbalMarginX, gimbalMarginY, 0f, 0f));
            Shader.SetGlobalVector(
                PilotVisionGlobals.TurretWindowPixels,
                new Vector4(windowPixelsX, windowPixelsY, 0f, 0f));
            Shader.SetGlobalVector(
                PilotVisionGlobals.TurretStyle,
                new Vector4(
                    Mathf.Max(0.5f, _turretGimbalLineThickness.Value),
                    Mathf.Max(1f, _turretGimbalAimMarkerSize.Value),
                    Mathf.Max(6f, _turretGimbalGlyphHeight.Value),
                    Mathf.Clamp01(_turretGimbalBackgroundOpacity.Value)));
            bool smoothText = UseSmoothGimbalText;
            if (!smoothText &&
                _turretGimbalTextStyle.Value == GimbalTextStyle.Smooth &&
                _gimbalFontAtlas == null &&
                !_smoothTextFallbackLogged)
            {
                _smoothTextFallbackLogged = true;
                Logger.LogWarning(
                    "Smooth gimbal text was requested, but the font atlas is unavailable. " +
                    "Using the pixelated style.");
            }

            Shader.SetGlobalVector(
                PilotVisionGlobals.TurretFlags,
                new Vector4(
                    0f,
                    0f,
                    0f,
                    _turretGimbalShowGaugeFill.Value ? 1f : 0f));
            Shader.SetGlobalVector(
                PilotVisionGlobals.TurretFlags2,
                new Vector4(
                    _turretGimbalShowLimitTicks.Value ? 1f : 0f,
                    0f,
                    0f,
                    0f));

            Color gimbalPrimary = _turretGimbalPrimaryColor.Value;
            gimbalPrimary.a = 1f;
            Shader.SetGlobalColor(PilotVisionGlobals.TurretPrimaryColor, gimbalPrimary);

            Color gimbalSecondary = _turretGimbalSecondaryColor.Value;
            gimbalSecondary.a = 1f;
            Shader.SetGlobalColor(PilotVisionGlobals.TurretSecondaryColor, gimbalSecondary);

            Color gimbalText = _turretGimbalPixelTextColor.Value;
            gimbalText.a = 1f;
            Shader.SetGlobalColor(
                PilotVisionGlobals.TurretTextColor,
                gimbalText);

            Shader.SetGlobalFloat(
                PilotVisionGlobals.Zoom,
                Mathf.Max(1f, _zoom));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.DigitalBlur,
                _currentMode == SeeThroughMode.FLIR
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
            Texture2D deadPixelMask = _sensorEffects.DeadPixelMask;
            sensorDeadPixels = sensorDeadPixels && deadPixelMask != null;
            Shader.SetGlobalTexture(
                PilotVisionGlobals.SensorDeadPixelMask,
                deadPixelMask != null
                    ? deadPixelMask
                    : Texture2D.blackTexture);
            Shader.SetGlobalVector(
                PilotVisionGlobals.SensorDeadPixelMaskSize,
                new Vector4(
                    _sensorEffects.DeadPixelMaskSize.x,
                    _sensorEffects.DeadPixelMaskSize.y,
                    0f,
                    0f));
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
            Shader.SetGlobalFloat(
                PilotVisionGlobals.SensorDeadPixelOpacity,
                sensorDeadPixels
                    ? _sensorEffects.DeadPixelOpacity
                    : 0f);
            Shader.SetGlobalColor(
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

        private void GetHmdScreenFractions(
            Camera camera,
            out float widthFraction,
            out float heightFraction)
        {
            if (IsArCanopyActive())
            {
                widthFraction = 1f;
                heightFraction = 1f;
                return;
            }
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
        }

        private Rect GetPodPanelScreenRect()
        {
            float screenWidth = Mathf.Max(1f, Screen.width);
            float screenHeight = Mathf.Max(1f, Screen.height);
            float aspect = _podFeedWidthPixels.Value /
                           (float)Mathf.Max(1, _podFeedHeightPixels.Value);
            float panelHeight = screenHeight * Mathf.Clamp(
                _podPanelSize.Value,
                0.15f,
                0.55f);
            float panelWidth = panelHeight * aspect;
            float maxWidth = screenWidth * Mathf.Clamp(
                _podPanelMaxWidth.Value,
                0.15f,
                0.6f);
            if (panelWidth > maxWidth)
            {
                panelWidth = maxWidth;
                panelHeight = panelWidth / Mathf.Max(0.1f, aspect);
            }

            float margin = Mathf.Clamp(_podHmdMargin.Value, 0f, 0.2f);
            float marginX = screenWidth * margin;
            float marginY = screenHeight * margin;
            float x;
            float y;
            switch (_podHmdPlacement.Value)
            {
                case PodHmdPlacement.TopLeft:
                    x = marginX;
                    y = marginY;
                    break;
                case PodHmdPlacement.TopRight:
                    x = screenWidth - marginX - panelWidth;
                    y = marginY;
                    break;
                case PodHmdPlacement.BottomLeft:
                    x = marginX;
                    y = screenHeight - marginY - panelHeight;
                    break;
                case PodHmdPlacement.BottomRight:
                    x = screenWidth - marginX - panelWidth;
                    y = screenHeight - marginY - panelHeight;
                    break;
                default:
                    x = (screenWidth - panelWidth) * 0.5f;
                    y = (screenHeight - panelHeight) * 0.5f;
                    break;
            }

            x += _podOffsetXPixels.Value;
            y -= _podOffsetYPixels.Value;
            x = Mathf.Clamp(x, 0f, Mathf.Max(0f, screenWidth - panelWidth));
            y = Mathf.Clamp(y, 0f, Mathf.Max(0f, screenHeight - panelHeight));
            return Rect.MinMaxRect(
                x,
                y,
                x + panelWidth,
                y + panelHeight);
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

        private void ComputeGimbalLayout(
            float windowWidth,
            float windowHeight,
            out float windowPixelsX,
            out float windowPixelsY,
            out float marginX,
            out float marginY,
            out float boxWidth,
            out float boxHeight)
        {
            windowPixelsX = Mathf.Max(1f, Screen.width * windowWidth);
            windowPixelsY = Mathf.Max(1f, Screen.height * windowHeight);

            marginX = Mathf.Clamp(
                _turretGimbalMarginX.Value,
                0f,
                Mathf.Max(0f, windowPixelsX * 0.25f));
            marginY = Mathf.Clamp(
                _turretGimbalMarginY.Value,
                0f,
                Mathf.Max(0f, windowPixelsY * 0.25f));

            float maxWidth = Mathf.Max(
                40f,
                (windowPixelsX - marginX * 3f) * 0.5f);
            float maxHeight = Mathf.Max(
                40f,
                windowPixelsY - marginY * 2f);

            boxWidth = Mathf.Min(
                Mathf.Max(1f, _turretGimbalBoxWidth.Value),
                maxWidth);
            boxHeight = Mathf.Min(
                Mathf.Max(1f, _turretGimbalBoxHeight.Value),
                maxHeight);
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

            string[] parts = tokens.Split(',');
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
                return Input.GetKey(KeyCode.Equals) ||
                       Input.GetKey(KeyCode.KeypadPlus);
            }

            if (shortcut.MainKey == KeyCode.Minus)
            {
                return Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus);
            }

            return IsHeld(shortcut);
        }

        private static bool IsHeld(KeyboardShortcut shortcut)
        {
            if (!Input.GetKey(shortcut.MainKey))
            {
                return false;
            }

            if (shortcut.Modifiers != null)
            {
                foreach (KeyCode modifier in shortcut.Modifiers)
                {
                    if (!Input.GetKey(modifier))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private Camera FindMainCamera()
        {
            CameraStateManager cameraManager = SceneSingleton<CameraStateManager>.i;
            if (cameraManager != null && cameraManager.mainCamera != null)
            {
                return cameraManager.mainCamera;
            }

            return Camera.main;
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
                    _panelCameraObject.AddComponent<UniversalAdditionalCameraData>();
                SetPrivateField(cameraData, "m_CameraType", CameraRenderType.Overlay);
                SetPrivateField(cameraData, "m_ClearDepth", true);
                SetPrivateField(cameraData, "m_RenderShadows", false);
                SetPrivateField(cameraData, "m_RenderPostProcessing", false);
                SetPrivateField(cameraData, "m_RequiresDepthTexture", false);
                SetPrivateField(cameraData, "m_RequiresColorTexture", false);

                UniversalAdditionalCameraData cockpitData =
                    cockpitCamera.GetUniversalAdditionalCameraData();
                if (cockpitData != null)
                {
                    object rendererIndex = GetPrivateField(cockpitData, "m_RendererIndex");
                    if (rendererIndex != null)
                    {
                        SetPrivateField(cameraData, "m_RendererIndex", rendererIndex);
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
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null ? field.GetValue(target) : null;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }

        private Camera FindCockpitCamera(Camera mainCamera)
        {
            if (_cockpitCamera != null)
            {
                return _cockpitCamera;
            }

            if (mainCamera == null)
            {
                return null;
            }

            UniversalAdditionalCameraData cameraData = mainCamera.GetUniversalAdditionalCameraData();
            if (cameraData == null)
            {
                return null;
            }

            List<Camera> stack = cameraData.cameraStack;
            if (stack == null)
            {
                return null;
            }

            for (int i = 0; i < stack.Count; i++)
            {
                Camera stacked = stack[i];
                if (stacked != null &&
                    stacked.name.IndexOf("cockpit", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _cockpitCamera = stacked;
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
                " crosshairMs=" + _hmdCrosshairUpdateIntervalMs.Value.ToString("0") +
                " zoom=" + _zoom.ToString("0.0") +
                " exposure=" + _exposure.ToString("0.00") +
                " autoEV=" + _autoExposureRuntimeEv.ToString("+0.00;-0.00;0.00") +
                " luma=" + _sceneLumaEstimate.ToString("0.0000") +
                " signal=" + _autoExposureMeasuredSignal.ToString("0.000") +
                " sky=" + (_autoExposureSkyFraction * 100f).ToString("0") +
                "% skyTrim=" + (_autoExposureSkyTrim * 100f).ToString("0") +
                "% targetMode=" +
                (_autoExposureSkyDominant ? "SKY" : "SCENE") +
                (_autoExposureTargetClamped ? " CLAMP" : string.Empty) +
                " samples=" + _autoExposureIncludedSamples +
                " hmd=" + GetWindowWidthFraction().ToString("0.00") +
                "x" + GetWindowHeightFraction().ToString("0.00"));
        }

        private string BuildPerformanceContext()
        {
            float mainFov = _mainCamera != null ? _mainCamera.fieldOfView : 0f;
            float cockpitFov = _cockpitCamera != null
                ? _cockpitCamera.fieldOfView
                : 0f;
            float flirFov = _flirRig != null && _flirRig.Camera != null
                ? _flirRig.Camera.fieldOfView
                : 0f;
            int feedWidth = _flirRig != null && _flirRig.Texture != null
                ? _flirRig.Texture.width
                : 0;
            int feedHeight = _flirRig != null && _flirRig.Texture != null
                ? _flirRig.Texture.height
                : 0;
            return
                "scene=" + SceneManager.GetActiveScene().name +
                " mode=" + _currentMode +
                " flir=" + _sessionActive +
                " targets=" + (_outlineTracker != null
                    ? _outlineTracker.ActiveCount
                    : 0) +
                " input=" + InputFieldChecker.InsideInputField +
                " settings=" + (_settingsWindow != null &&
                                _settingsWindow.IsOpen) +
                " console=" + _testerConsoleOpen +
                " fov=" + mainFov.ToString("0") +
                "/" + cockpitFov.ToString("0") +
                "/" + flirFov.ToString("0") +
                " feedRT=" + feedWidth + "x" + feedHeight +
                " feedReq=" + _feedDiagWidthPixels + "x" +
                _feedDiagHeightPixels +
                " hmd=" + _feedDiagHmdWidth.ToString("0.00") + "x" +
                _feedDiagHmdHeight.ToString("0.00") +
                " scale=" + _adaptiveScale.ToString("0.00") +
                " rate=" + _effectiveFeedRate.ToString("0") +
                " refresh=" + _feedDiagRefresh +
                " ar=" + IsArCanopyActive() +
                " perf=" + (_feedPerformanceMode == null ||
                            _feedPerformanceMode.Value) +
                " rtAlloc=" + (_flirRig != null
                    ? _flirRig.AllocationCount
                    : 0);
        }

        private void UpdateNotification()
        {
            if (_notificationTimer > 0f)
            {
                _notificationTimer = Mathf.Max(0f, _notificationTimer - Time.unscaledDeltaTime);
            }
        }

        private bool LimitsWarningVisible()
        {
            if (!_turretGimbalLimitsFlash.Value)
            {
                return true;
            }

            float rate = Mathf.Max(0.25f, _turretGimbalLimitsFlashRate.Value);
            return Mathf.Repeat(Time.unscaledTime * rate, 1f) < 0.5f;
        }

        private static Rect ClampRectToScreen(Rect rect)
        {
            float xMin = Mathf.Max(0f, rect.xMin);
            float yMin = Mathf.Max(0f, rect.yMin);
            float xMax = Mathf.Min(Screen.width, rect.xMax);
            float yMax = Mathf.Min(Screen.height, rect.yMax);
            if (xMax <= xMin || yMax <= yMin)
            {
                return new Rect(0f, 0f, Screen.width, Screen.height);
            }

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private float GetPodBaseFov()
        {
            float baseFov = _linkFlirToCockpitFov.Value &&
                            _mainCamera != null
                ? _mainCamera.fieldOfView
                : (_flirBaseFov.Value > 0.1f
                    ? _flirBaseFov.Value
                    : _hmdVerticalFov.Value);
            return Mathf.Clamp(baseFov, 5f, 120f);
        }

        private float GetFlirBaseFov()
        {
            float baseFov = GetPodBaseFov();
            if (IsArCanopyActive())
            {
                Camera feed = GetFeedCamera();
                if (feed != null && feed.fieldOfView > 0.1f)
                {
                    baseFov = feed.fieldOfView;
                }
            }

            return Mathf.Clamp(baseFov, 5f, 120f);
        }

        private PodCameraSettings BuildPodCameraSettings()
        {
            float baseFov = GetPodBaseFov();
            float minFov = GetPodMinimumFov(baseFov);
            float maxFov = baseFov;
            if (!_podFovInitialized)
            {
                _podFovTarget = baseFov;
                _podFovInitialized = true;
            }

            return new PodCameraSettings
            {
                BaseFov = baseFov,
                FovTarget = Mathf.Clamp(_podFovTarget, minFov, maxFov),
                ZoomSmoothing = _zoomSmoothing.Value,
                SlewRate = _podSlewRate.Value,
                SlewSmoothing = _podSlewSmoothing.Value,
                TrackResponse = _podTrackResponse.Value,
                TrackLeadSeconds = _podTrackLead.Value
            };
        }

        private PodHudSettings BuildPodHudSettings()
        {
            return new PodHudSettings
            {
                Color = _podHudColor.Value,
                Opacity = Mathf.Clamp01(
                    _podHudOpacity.Value * _hmdOpacity.Value),
                Scale = _podHudScale.Value,
                Units = _podHudUnits.Value,
                FontStyle = _podHudFontStyle.Value,
                BoxStyle = _podHudBoxStyle.Value,
                TextShadow = _podHudTextShadow.Value,
                BoxOpacity = _podHudBoxOpacity.Value,
                BoxColor = _podHudBoxColor.Value,
                BoxPadding = _podHudBoxPadding.Value,
                BoxBorder = _podHudBoxBorder.Value,
                LineThickness = _podHudLineThickness.Value,
                LineOpacity = _podHudLineOpacity.Value,
                FixedSymbology = _podHudFixedSymbology.Value,
                TdCursorStyle = _podTdCursorStyle.Value,
                TdCursorScale = _podTdCursorScale.Value,
                TdTexture = _podTdCursorStyle.Value ==
                            PodTdCursorStyle.Marker &&
                            _crosshairEditor != null
                    ? _crosshairEditor.ActiveTexture
                    : null,
                TdAspect = _crosshairEditor != null
                    ? _crosshairEditor.ActiveAspect
                    : 1f,
                TdUseTargetColor = _crosshairEditor == null ||
                                   _crosshairEditor.UseTargetColor,
                TdGateSize = _podTdGateSize.Value,
                TdCornerLength = _podTdCornerLength.Value,
                TdGap = _podTdGap.Value,
                TdLineThickness = _podTdLineThickness.Value,
                TdDotSize = _podTdDotSize.Value,
                TdOpacity = _podTdOpacity.Value,
                TdSecondaryScale = _podTdSecondaryScale.Value,
                TdShowGate = _podTdShowGate.Value,
                TdShowCornerTicks = _podTdShowCornerTicks.Value,
                TdShowCrosshair = _podTdShowCrosshair.Value,
                TdShowCenterDot = _podTdShowCenterDot.Value,
                TdShowLabel = _podTdShowLabel.Value,
                TdShowLockState = _podTdShowLockState.Value,
                TdShowRange = _podTdShowRange.Value,
                TdShowBearing = _podTdShowBearing.Value,
                TdShowClass = _podTdShowClass.Value,
                TdShowSecondaryLabels = _podTdShowSecondaryLabels.Value,
                TdLostColor = _podTdLostColor.Value,
                PrimaryContourActive =
                    _podTdContourOverlay.Value &&
                    _podContourScope.Value != TargetContourScope.Off &&
                    _targetContourOpacity.Value > 0.001f,
                LineMode = _podHudLineMode.Value,
                ShowReticle = _podShowReticle.Value,
                ShowFpm = _podShowFpm.Value,
                ShowWaterline = _podShowWaterline.Value,
                ShowHeading = _podShowHeading.Value,
                ShowBankScale = _podShowBankScale.Value,
                ShowWptSymbol = _podShowWptSymbol.Value,
                ShowEdgeCues = _podShowEdgeCues.Value,
                ShowSteering = _podShowSteering.Value,
                ShowZoom = _podShowZoom.Value,
                ShowSubmode = _podShowSubmode.Value,
                ShowFlight = _podShowFlight.Value,
                ShowNavigation = _podShowNavigation.Value,
                ShowTarget = _podShowTarget.Value,
                ShowTrackMode = _podShowTrackMode.Value,
                ShowLaser = _podShowLaser.Value,
                ShowAg = _podShowAg.Value,
                ShowSensor = _podShowSensor.Value,
                ShowTargetList = _podShowTargetList.Value,
                TargetListMax = _podTargetListMax.Value,
                LineTest = _podLineTestActive,
                BaseFov = GetPodBaseFov(),
                LaserCode = _podLaserCode.Value,
                AimpointOffsetRight = _podAimpointOffsetRight.Value,
                AimpointOffsetUp = _podAimpointOffsetUp.Value
            };
        }

        private void DrawOds()
        {
            bool arCanopyOds = IsArCanopyHudActive();
            bool enabled = _odsEnabled.Value;
            if (arCanopyOds)
            {
                enabled = _coffinOdsEnabled != null &&
                          _coffinOdsEnabled.Value;
            }

            if (!enabled ||
                _ods == null ||
                !_sessionActive ||
                _flirBlend <= 0.001f ||
                _profileAircraft == null ||
                _feedQuad == null)
            {
                _odsDisplaySource = enabled ? "inactive" : "disabled";
                return;
            }

            if ((_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen) ||
                Cursor.visible)
            {
                return;
            }

            if (!TryGetActiveDisplayRect(
                    out Rect displayRect,
                    out string source))
            {
                _odsDisplaySource = "none";
                return;
            }

            Rect odsRect = GetOdsScreenRect(displayRect);
            if (odsRect.width < 40f || odsRect.height < 40f)
            {
                return;
            }

            MissileWarning warning = null;
            try
            {
                warning = _profileAircraft.GetMissileWarningSystem();
            }
            catch
            {
                warning = null;
            }

            float started = Time.realtimeSinceStartup;
            if (arCanopyOds)
            {
                _ods.Draw(
                    odsRect,
                    _profileAircraft,
                    warning,
                    BuildOdsSettings(),
                    _odsNotchCues);
            }
            else
            {
                _ods.Draw(
                    odsRect,
                    _profileAircraft,
                    warning,
                    BuildOdsSettings());
            }
            _odsDrawMs = (Time.realtimeSinceStartup - started) * 1000f;
            _odsDisplaySource = source;
        }

        private bool TryGetActiveDisplayRect(
            out Rect rect,
            out string source)
        {
            if (_targetingPodActive)
            {
                rect = GetPodPanelScreenRect();
                source = "TGP";
                return rect.width > 1f && rect.height > 1f;
            }

            Camera feedCamera = GetFeedCamera();
            if (feedCamera != null &&
                _feedQuad != null &&
                _feedQuad.TryGetInnerWindowScreenRect(
                    feedCamera,
                    GetActiveWindowPadding(),
                    out rect))
            {
                rect = ClampRectToScreen(rect);
                source = "HMD";
                return rect.width > 1f && rect.height > 1f;
            }

            rect = default;
            source = "none";
            return false;
        }

        private Rect GetOdsScreenRect(Rect displayRect)
        {
            const float MaxWidthScreenFraction = 0.30f;
            const float MaxHeightScreenFraction = 0.60f;
            bool arCanopyOds = IsArCanopyHudActive();
            float scale = Mathf.Clamp(
                _odsScale != null
                    ? _odsScale.Value
                    : 1f,
                0.5f,
                1.5f);
            if (arCanopyOds)
            {
                scale = Mathf.Clamp(
                    _coffinOdsScale != null
                        ? _coffinOdsScale.Value
                        : 0.55f,
                    0.25f,
                    1.5f);
            }

            float width = Mathf.Max(
                1f,
                displayRect.width *
                Mathf.Clamp(_odsWidthFraction.Value, 0.2f, 0.45f) *
                scale);
            float height = Mathf.Max(
                1f,
                displayRect.height *
                Mathf.Clamp(_odsHeightFraction.Value, 0.35f, 0.85f) *
                scale);
            if (_odsCompact != null && _odsCompact.Value)
            {
                width *= 0.78f;
                height *= 0.78f;
            }

            width = Mathf.Min(width, Screen.width * MaxWidthScreenFraction);
            height = Mathf.Min(height, Screen.height * MaxHeightScreenFraction);
            float overlap = Mathf.Min(displayRect.width, Screen.width) *
                            Mathf.Clamp(_odsOverlap.Value, 0f, 0.08f);
            OdsSide side = _odsSide.Value;
            if (arCanopyOds)
            {
                side = _coffinOdsSide != null
                    ? _coffinOdsSide.Value
                    : OdsSide.Left;
            }

            if (side == OdsSide.Auto)
            {
                side = displayRect.x - width >= 0f
                    ? OdsSide.Left
                    : OdsSide.Right;
            }

            OdsVerticalPlacement vertical =
                _odsVerticalPlacement != null
                    ? _odsVerticalPlacement.Value
                    : OdsVerticalPlacement.Top;
            if (arCanopyOds)
            {
                vertical = _coffinOdsVerticalPlacement != null
                    ? _coffinOdsVerticalPlacement.Value
                    : OdsVerticalPlacement.Middle;
            }
            float y;
            switch (vertical)
            {
                case OdsVerticalPlacement.Bottom:
                    y = displayRect.yMax - height;
                    break;
                case OdsVerticalPlacement.Middle:
                    y = displayRect.y +
                        (displayRect.height - height) * 0.5f;
                    break;
                default:
                    y = displayRect.y;
                    break;
            }

            float x;
            if (arCanopyOds)
            {
                // AR Canopy keeps the ODS inside the active feed so it remains
                // visible in both full-screen and HMD-window operation.
                x = side == OdsSide.Left
                    ? displayRect.x + overlap
                    : displayRect.xMax - width - overlap;
            }
            else
            {
                float outsideX = side == OdsSide.Left
                    ? displayRect.x - width + overlap
                    : displayRect.xMax - overlap;
                bool displayFillsScreen =
                    displayRect.width >= Screen.width * 0.98f ||
                    displayRect.height >= Screen.height * 0.98f;
                if (displayFillsScreen ||
                    outsideX < 0f ||
                    outsideX + width > Screen.width)
                {
                    x = side == OdsSide.Left
                        ? displayRect.x + overlap
                        : displayRect.xMax - width - overlap;
                }
                else
                {
                    x = outsideX;
                }
            }

            return ClampRectToScreen(
                new Rect(
                    x,
                    y,
                    width,
                    height));
        }

        private OdsSettings BuildOdsSettings()
        {
            bool arCanopyOds = IsArCanopyHudActive();
            float scale = Mathf.Clamp(
                _odsScale != null
                    ? _odsScale.Value
                    : 1f,
                0.5f,
                1.5f);
            if (arCanopyOds)
            {
                scale = Mathf.Clamp(
                    _coffinOdsScale != null
                        ? _coffinOdsScale.Value
                        : 0.55f,
                    0.25f,
                    1.5f);
            }
            float feedOpacity = Mathf.Clamp01(
                _flirBlend *
                _startupOpacity *
                (arCanopyOds ? 1f : _hmdOpacity.Value));
            float odsOpacity = Mathf.Clamp01(_odsOpacity.Value);
            if (arCanopyOds)
            {
                odsOpacity = Mathf.Clamp01(_coffinOdsOpacity.Value);
            }
            Color ringColor = _odsColorFollowsPodHud.Value
                ? _podHudColor.Value
                : _odsRingColor.Value;
            Color headingColor = _odsHeadingColor.Value;
            Color missileColor = _odsMissileColor.Value;
            Color alertColor = _odsAlertColor.Value;
            Color borderColor = ringColor;
            ColorPresetPalette arCanopyPalette;
            if (arCanopyOds &&
                TryGetCoffinPresetPalette(out arCanopyPalette))
            {
                ringColor = arCanopyPalette.Flir;
                headingColor = arCanopyPalette.Flir;
                missileColor = arCanopyPalette.Target;
                borderColor = arCanopyPalette.Frame;
                // Missile alert red stays semantic.
            }

            bool compact = _odsCompact == null || _odsCompact.Value;
            float fontScale = _odsFontScale.Value *
                              (compact ? 0.82f : 1f);
            float lineScale = compact ? 0.86f : 1f;
            return new OdsSettings
            {
                RingColor = ringColor,
                HeadingColor = headingColor,
                MissileColor = missileColor,
                AlertColor = alertColor,
                BorderColor = borderColor,
                Opacity = feedOpacity * odsOpacity,
                IdleDim = Mathf.Clamp01(_odsIdleDim.Value),
                BackgroundOpacity = Mathf.Clamp01(
                    _odsBackgroundOpacity.Value),
                LineThickness = Mathf.Max(
                    0.5f,
                    _odsLineThickness.Value *
                    Mathf.Max(0.5f, scale) * lineScale),
                FontScale = Mathf.Max(0.5f, fontScale),
                CornerRadius = Mathf.Clamp01(_odsCornerRadius.Value),
                RangeKm = Mathf.Max(2f, _odsRangeKm.Value),
                ShowLabel = _odsShowLabel.Value,
                ShowHeading = _odsShowHeading.Value,
                ShowRingLabels = _odsShowRingLabels.Value,
                ShowMissileLines = _odsShowMissileLines.Value,
                ShowOwnShip = _odsShowOwnShip.Value,
                ShowRangeLabels = _odsShowRangeLabels.Value,
                ShowNotch = true,
                MaxContacts = _odsMaxContacts.Value,
                AlertFlash = _odsAlertFlash.Value,
                AlertFlashRate = Mathf.Max(0.5f, _odsAlertFlashRate.Value)
            };
        }

        private void DrawPodHud()
        {
            if (!_targetingPodActive ||
                !_sessionActive ||
                _flirBlend <= 0.001f ||
                _profileAircraft == null ||
                _podHud == null ||
                _podCamera == null ||
                _feedQuad == null ||
                _flirRig == null ||
                _flirRig.Camera == null)
            {
                return;
            }

            if ((_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen))
            {
                return;
            }

            Rect hudRect = GetPodPanelScreenRect();

            float started = Time.realtimeSinceStartup;
            _podHud.Draw(
                hudRect,
                _profileAircraft,
                _podTarget,
                _podNav,
                _podCamera,
                _flirRig.Camera,
                _podSubmode,
                BuildPodHudSettings());
            _podHudDrawMs = (Time.realtimeSinceStartup - started) * 1000f;
        }

        private void DrawZoomHud()
        {
            if (_targetingPodActive ||
                !_zoomHudEnabled.Value ||
                !_sessionActive ||
                _flirBlend <= 0.001f ||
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

            if (Mathf.Abs(_zoom - _zoomHudLastValue) > 0.0005f)
            {
                _zoomHudLastValue = _zoom;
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
                    Mathf.Clamp01(_flirBlend) *
                    Mathf.Clamp01(_hmdOpacity.Value);
            if (fade <= 0.001f)
            {
                return;
            }

            Camera feedCamera =
                _cockpitOverlay.Value != CockpitOverlayMode.BehindPanel &&
                _cockpitCamera != null
                    ? _cockpitCamera
                    : _mainCamera;
            if (feedCamera == null ||
                _feedQuad == null ||
                !_feedQuad.TryGetInnerWindowScreenRect(
                    feedCamera,
                    GetActiveWindowPadding(),
                    out Rect windowRect))
            {
                return;
            }

            windowRect = ClampRectToScreen(windowRect);

            float fov = _flirRig != null && _flirRig.Camera != null
                ? _flirRig.Camera.fieldOfView
                : 0f;

            int fontSize = Mathf.Max(
                10,
                Mathf.RoundToInt(
                    _zoomHudFontSize.Value *
                    Mathf.Clamp(_zoomHudSize.Value, 0.5f, 2f)));
            if (_zoomHudLabelStyle == null || _zoomHudStyleFontSize != fontSize)
            {
                _zoomHudLabelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = fontSize,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    richText = false
                };
                _zoomHudStyleFontSize = fontSize;
                _zoomHudSmallStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.Max(8, Mathf.RoundToInt(fontSize * 0.68f)),
                    alignment = TextAnchor.MiddleLeft,
                    richText = false
                };
                _zoomHudCachedContent = null;
            }

            ZoomHudFormat format = _zoomHudFormat.Value;
            float zoomRounded = Mathf.Round(_zoom * 20f) / 20f;
            float fovRounded = Mathf.Round(fov * 10f) / 10f;
            if (_zoomHudCachedContent == null ||
                _zoomHudCachedFormat != format ||
                _zoomHudCachedFontSize != fontSize ||
                !Mathf.Approximately(_zoomHudCachedZoom, zoomRounded) ||
                !Mathf.Approximately(_zoomHudCachedFov, fovRounded))
            {
                string valueText;
                switch (format)
                {
                    case ZoomHudFormat.Fov:
                        valueText = "FOV " + fovRounded.ToString("0.0") + "°";
                        break;
                    case ZoomHudFormat.Both:
                        valueText = zoomRounded.ToString("0.0") + "x  FOV " +
                                    fovRounded.ToString("0.0") + "°";
                        break;
                    default:
                        valueText = zoomRounded.ToString("0.0") + "x";
                        break;
                }

                if (_zoomHudCachedContent == null)
                {
                    _zoomHudCachedContent = new GUIContent();
                }

                _zoomHudCachedContent.text = valueText;
                _zoomHudCachedTextSize =
                    _zoomHudLabelStyle.CalcSize(_zoomHudCachedContent);
                _zoomHudCachedZoom = zoomRounded;
                _zoomHudCachedFov = fovRounded;
                _zoomHudCachedFormat = format;
                _zoomHudCachedFontSize = fontSize;
            }

            ZoomHudStyle style = _zoomHudStyle.Value;
            float padding = Mathf.Max(6f, fontSize * 0.38f);
            Vector2 textSize = _zoomHudCachedTextSize;
            bool scaleStyle = style != ZoomHudStyle.Text;
            float width = scaleStyle
                ? Mathf.Max(fontSize * 9.5f, textSize.x + padding * 2f)
                : textSize.x + padding * 2f;
            float height = scaleStyle
                ? fontSize * (style == ZoomHudStyle.FullScale ? 3.2f : 2.35f) + padding
                : textSize.y + padding * 1.2f;

            Rect rect = FindZoomHudRect(windowRect, width, height);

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

            GUI.color = Color.white;
            GUI.Label(
                new Rect(
                    rect.x + padding,
                    rect.y + padding * 0.35f,
                    textSize.x,
                    textSize.y),
                _zoomHudCachedContent,
                _zoomHudLabelStyle);

            if (!scaleStyle)
            {
                GUI.color = Color.white;
                return;
            }

            float scaleLeft = rect.x + padding;
            float scaleRight = rect.xMax - padding;
            float scaleY = rect.yMax - padding * 0.9f;
            float scaleWidth = Mathf.Max(1f, scaleRight - scaleLeft);
            float maxZoom = Mathf.Max(1f, _maxZoom);
            float normalized = Mathf.InverseLerp(1f, maxZoom, _zoom);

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
                GUI.Label(
                    new Rect(scaleLeft, scaleY - 15f, 44f, 12f),
                    "1x",
                    _zoomHudSmallStyle);
                if (!Mathf.Approximately(maxZoom, _zoomHudCachedMaxZoom))
                {
                    _zoomHudCachedMaxZoom = maxZoom;
                    _zoomHudCachedMaxText =
                        maxZoom.ToString("0.#") + "x";
                }

                GUI.Label(
                    new Rect(scaleRight - 46f, scaleY - 15f, 46f, 12f),
                    _zoomHudCachedMaxText,
                    _zoomHudSmallStyle);
            }

            GUI.color = Color.white;
        }

        private void DrawTurretPlanView()
        {
            if (_targetingPodActive ||
                !_sessionActive ||
                _turretGimbal == null ||
                !_turretGimbalEnabled.Value ||
                _turretGimbalDisplayStyle.Value == GimbalDisplayStyle.Gauges ||
                _flirBlend <= 0.001f ||
                (_settingsWindow != null && _settingsWindow.IsOpen) ||
                (_crosshairEditor != null && _crosshairEditor.IsOpen) ||
                Cursor.visible)
            {
                return;
            }

            if (Event.current != null &&
                Event.current.type != EventType.Repaint)
            {
                return;
            }

            if (Time.unscaledTime >= _nextPlanViewRefresh)
            {
                _nextPlanViewRefresh = Time.unscaledTime + 0.1f;
                RefreshPlanViewReports();
            }

            if (_planViewReports.Count == 0)
            {
                return;
            }

            float visibility = Mathf.Clamp01(
                _flirBlend *
                _startupOpacity *
                _hmdOpacity.Value *
                Mathf.Clamp01(_turretGimbalOpacity.Value) *
                Mathf.Clamp01(_planViewOpacity.Value));
            if (visibility <= 0.001f)
            {
                return;
            }

            if (_planViewStyle == null)
            {
                _planViewStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    richText = false
                };
            }

            float backgroundOpacity = Mathf.Clamp01(
                _planViewBackgroundOpacity.Value);
            GUI.depth = -910;
            for (int i = 0; i < _planViewReports.Count; i++)
            {
                PlanViewTurretReport report = _planViewReports[i];
                Rect box = new Rect(
                    report.BoxX,
                    report.BoxY,
                    report.BoxWidth,
                    report.BoxHeight);
                Rect plot = new Rect(
                    report.PlotX,
                    report.PlotY,
                    report.PlotWidth,
                    report.PlotHeight);
                Color color = i == 1
                    ? _turretGimbalSecondaryColor.Value
                    : _turretGimbalPrimaryColor.Value;
                color.a = 1f;

                GUI.color = new Color(
                    0.01f,
                    0.035f,
                    0.025f,
                    backgroundOpacity * visibility);
                GUI.DrawTexture(box, Texture2D.whiteTexture);

                GUI.color = new Color(color.r, color.g, color.b, visibility);
                DrawRectOutline(box, 1.5f);

                Rect limitRect = Rect.MinMaxRect(
                    Mathf.Lerp(plot.xMin, plot.xMax, report.LimitXMin),
                    Mathf.Lerp(plot.yMax, plot.yMin, report.LimitYMax),
                    Mathf.Lerp(plot.xMin, plot.xMax, report.LimitXMax),
                    Mathf.Lerp(plot.yMax, plot.yMin, report.LimitYMin));
                bool limitFillsPlot =
                    report.LimitXMin <= 0.001f &&
                    report.LimitXMax >= 0.999f &&
                    report.LimitYMin <= 0.001f &&
                    report.LimitYMax >= 0.999f;
                if (!limitFillsPlot)
                {
                    GUI.color = new Color(
                        color.r,
                        color.g,
                        color.b,
                        visibility * 0.10f);
                    GUI.DrawTexture(limitRect, Texture2D.whiteTexture);
                    GUI.color = new Color(
                        color.r,
                        color.g,
                        color.b,
                        visibility * 0.55f);
                    DrawRectOutline(limitRect, 1f);
                }

                GUI.color = new Color(
                    color.r,
                    color.g,
                    color.b,
                    visibility * 0.35f);
                GUI.DrawTexture(
                    new Rect(
                        plot.center.x,
                        plot.yMin,
                        1f,
                        plot.height),
                    Texture2D.whiteTexture);
                GUI.DrawTexture(
                    new Rect(
                        plot.xMin,
                        plot.center.y,
                        plot.width,
                        1f),
                    Texture2D.whiteTexture);

                if (_planViewForwardTick.Value)
                {
                    GUI.color = new Color(
                        color.r,
                        color.g,
                        color.b,
                        visibility * 0.8f);
                    GUI.DrawTexture(
                        new Rect(
                            plot.center.x - 0.5f,
                            plot.yMin,
                            1f,
                            5f),
                        Texture2D.whiteTexture);
                }

                bool showLimitStall =
                    report.Limited &&
                    report.Stalled &&
                    _turretGimbalLimitsWarning.Value;
                bool showCoincidence =
                    report.Coincidence &&
                    _turretGimbalAimDiagnostics.Value;
                bool showDiagnostic = showLimitStall || showCoincidence;
                Color diagnosticColor = showLimitStall
                    ? _turretGimbalLimitsWarningColor.Value
                    : _turretGimbalCoincidenceColor.Value;
                Color markerColor = showDiagnostic
                    ? diagnosticColor
                    : color;
                markerColor.a = visibility;
                GUI.color = markerColor;
                DrawHollowSquare(
                    new Rect(
                        report.MarkerX - report.MarkerSize * 0.5f,
                        report.MarkerY - report.MarkerSize * 0.5f,
                        report.MarkerSize,
                        report.MarkerSize),
                    1.5f);

                if (showDiagnostic)
                {
                    float commandedX = Mathf.Lerp(
                        plot.xMin + report.MarkerSize * 0.5f,
                        plot.xMax - report.MarkerSize * 0.5f,
                        report.CommandedXNorm);
                    float commandedY = Mathf.Lerp(
                        plot.yMax - report.MarkerSize * 0.5f,
                        plot.yMin + report.MarkerSize * 0.5f,
                        report.CommandedYNorm);
                    Color commandedColor = diagnosticColor;
                    commandedColor.a = visibility;
                    GUI.color = commandedColor;
                    float cross = report.MarkerSize * 0.4f;
                    GUI.DrawTexture(
                        new Rect(
                            commandedX - cross,
                            commandedY - 0.5f,
                            cross * 2f,
                            1f),
                        Texture2D.whiteTexture);
                    GUI.DrawTexture(
                        new Rect(
                            commandedX - 0.5f,
                            commandedY - cross,
                            1f,
                            cross * 2f),
                        Texture2D.whiteTexture);

                    if (LimitsWarningVisible())
                    {
                        if (showLimitStall)
                        {
                            Color warning =
                                _turretGimbalLimitsWarningColor.Value;
                            warning.a *= visibility;
                            float glyphHeight = Mathf.Max(
                                10f,
                                _turretGimbalLimitsTextSize.Value);
                            DrawLimitsWarningInRect(
                                box,
                                box.center.x,
                                box.yMin + 2f,
                                BoxLimitsWarningHeight(
                                    box,
                                    glyphHeight,
                                    "LIMITS".Length),
                                warning,
                                "LIMITS",
                                _limitsWarningTexture);
                        }
                        else
                        {
                            Color coincidence =
                                _turretGimbalCoincidenceColor.Value;
                            coincidence.a = 1f;
                            _planViewStyle.normal.textColor = coincidence;
                            _planViewStyle.alignment =
                                TextAnchor.MiddleCenter;
                            GUI.color = new Color(
                                1f,
                                1f,
                                1f,
                                visibility);
                            GUI.Label(
                                new Rect(
                                    box.xMin + 4f,
                                    box.yMax - 34f,
                                    box.width - 8f,
                                    16f),
                                "COINCIDENCE",
                                _planViewStyle);
                            _planViewStyle.alignment =
                                TextAnchor.MiddleLeft;
                        }
                    }
                }

                if (_planViewShowLabels.Value)
                {
                    _planViewStyle.normal.textColor = color;
                    GUI.color = new Color(1f, 1f, 1f, visibility);
                    GUI.Label(
                        new Rect(
                            box.xMin + 6f,
                            box.yMin + 3f,
                            box.width - 12f,
                            14f),
                        report.Label,
                        _planViewStyle);
                    GUI.Label(
                        new Rect(
                            box.xMin + 6f,
                            box.yMax - 17f,
                            box.width - 12f,
                            14f),
                        "AZ " + report.Azimuth.ToString("0") +
                        "  EL " + report.Elevation.ToString("0"),
                        _planViewStyle);
                }
            }

            GUI.color = Color.white;
        }

        private void RefreshPlanViewReports()
        {
            _planViewReports.Clear();
            if (_turretGimbal == null ||
                !_turretGimbalEnabled.Value ||
                _turretGimbalDisplayStyle.Value == GimbalDisplayStyle.Gauges)
            {
                return;
            }

            TurretGimbalSnapshot snapshot = _turretGimbal.Snapshot;
            if (snapshot == null || snapshot.Count <= 0)
            {
                return;
            }

            Camera feedCamera = GetFeedCamera();
            if (feedCamera == null || _feedQuad == null)
            {
                return;
            }

            if (!_feedQuad.TryGetInnerWindowScreenRect(
                    feedCamera,
                    GetActiveWindowPadding(),
                    out Rect windowRect))
            {
                return;
            }

            windowRect = ClampRectToScreen(windowRect);
            _planViewRects.Clear();
            GetPlanViewRects(windowRect, _planViewRects);
            for (int i = 0; i < _planViewRects.Count && i < snapshot.Count; i++)
            {
                _planViewReports.Add(
                    BuildPlanViewReport(i, snapshot, _planViewRects[i]));
            }
        }

        private static float NormalizeAngleToRange(
            float value,
            float minimum,
            float maximum)
        {
            float center = (minimum + maximum) * 0.5f;
            return center + Mathf.DeltaAngle(center, value);
        }

        private PlanViewTurretReport BuildPlanViewReport(
            int index,
            TurretGimbalSnapshot snapshot,
            Rect box)
        {
            float azimuth;
            float azimuthMin;
            float azimuthMax;
            bool fullTraverse = snapshot.FullTraverses[index];
            if (fullTraverse)
            {
                azimuthMin = -180f;
                azimuthMax = 180f;
                azimuth = Mathf.Repeat(
                    snapshot.Azimuth[index] + 180f,
                    360f) - 180f;
            }
            else
            {
                azimuthMin = snapshot.AzimuthLimitsMin[index];
                azimuthMax = snapshot.AzimuthLimitsMax[index];
                azimuth = snapshot.Azimuth[index];
                if (azimuthMax - azimuthMin > 360f)
                {
                    azimuthMin = -180f;
                    azimuthMax = 180f;
                    azimuth = Mathf.Repeat(azimuth + 180f, 360f) - 180f;
                }
                else if (azimuthMax < azimuthMin)
                {
                    azimuthMax += 360f;
                    if (azimuth < azimuthMin)
                    {
                        azimuth += 360f;
                    }
                }
            }

            float elevationMin = snapshot.ElevationLimitsMin[index];
            float elevationMax = snapshot.ElevationLimitsMax[index];
            bool elevationUnlimited =
                Mathf.Abs(elevationMax - elevationMin) < 1f;
            if (elevationUnlimited)
            {
                elevationMin = -90f;
                elevationMax = 90f;
            }

            float displayAzimuthMin = azimuthMin;
            float displayAzimuthMax = azimuthMax;
            if (!fullTraverse)
            {
                float azimuthRange = Mathf.Max(
                    0.1f,
                    azimuthMax - azimuthMin);
                float azimuthPad = Mathf.Max(8f, azimuthRange * 0.12f);
                displayAzimuthMin -= azimuthPad;
                displayAzimuthMax += azimuthPad;
            }

            float displayElevationMin = elevationMin;
            float displayElevationMax = elevationMax;
            if (!elevationUnlimited)
            {
                float elevationRange = Mathf.Max(
                    0.1f,
                    elevationMax - elevationMin);
                float elevationPad = Mathf.Max(5f, elevationRange * 0.15f);
                displayElevationMin -= elevationPad;
                displayElevationMax += elevationPad;
            }

            if (displayAzimuthMax - displayAzimuthMin < 0.01f)
            {
                displayAzimuthMin -= 1f;
                displayAzimuthMax += 1f;
            }

            if (displayElevationMax - displayElevationMin < 0.01f)
            {
                displayElevationMin -= 1f;
                displayElevationMax += 1f;
            }

            azimuth = NormalizeAngleToRange(
                azimuth,
                displayAzimuthMin,
                displayAzimuthMax);
            float commandedAzimuth =
                NormalizeAngleToRange(
                    snapshot.CommandedAzimuth[index],
                    displayAzimuthMin,
                    displayAzimuthMax);
            float commandedElevation =
                snapshot.CommandedElevation[index];
            float xNorm = Mathf.Clamp01(
                Mathf.InverseLerp(
                    displayAzimuthMin,
                    displayAzimuthMax,
                    azimuth));
            float yNorm = Mathf.Clamp01(
                Mathf.InverseLerp(
                    displayElevationMin,
                    displayElevationMax,
                    snapshot.Elevation[index]));
            float commandedXNorm = Mathf.Clamp01(
                Mathf.InverseLerp(
                    displayAzimuthMin,
                    displayAzimuthMax,
                    commandedAzimuth));
            float commandedYNorm = Mathf.Clamp01(
                Mathf.InverseLerp(
                    displayElevationMin,
                    displayElevationMax,
                    commandedElevation));
            float limitXMin = Mathf.Clamp01(
                Mathf.InverseLerp(
                    displayAzimuthMin,
                    displayAzimuthMax,
                    azimuthMin));
            float limitXMax = Mathf.Clamp01(
                Mathf.InverseLerp(
                    displayAzimuthMin,
                    displayAzimuthMax,
                    azimuthMax));
            float limitYMin = Mathf.Clamp01(
                Mathf.InverseLerp(
                    displayElevationMin,
                    displayElevationMax,
                    elevationMin));
            float limitYMax = Mathf.Clamp01(
                Mathf.InverseLerp(
                    displayElevationMin,
                    displayElevationMax,
                    elevationMax));

            float displayAzimuth = azimuth;
            if (displayAzimuth > 180f)
            {
                displayAzimuth -= 360f;
            }
            else if (displayAzimuth < -180f)
            {
                displayAzimuth += 360f;
            }

            float displayCommandedAzimuth = commandedAzimuth;
            if (displayCommandedAzimuth > 180f)
            {
                displayCommandedAzimuth -= 360f;
            }
            else if (displayCommandedAzimuth < -180f)
            {
                displayCommandedAzimuth += 360f;
            }

            const float sideInset = 8f;
            const float headerHeight = 18f;
            const float footerHeight = 18f;
            Rect plot = new Rect(
                box.xMin + sideInset,
                box.yMin + headerHeight,
                Mathf.Max(10f, box.width - sideInset * 2f),
                Mathf.Max(10f, box.height - headerHeight - footerHeight));
            float markerSize = Mathf.Clamp(
                _planViewSize.Value * 0.075f,
                7f,
                Mathf.Max(7f, Mathf.Min(plot.width, plot.height) * 0.2f));
            float markerX = Mathf.Lerp(
                plot.xMin + markerSize * 0.5f,
                plot.xMax - markerSize * 0.5f,
                xNorm);
            float markerY = Mathf.Lerp(
                plot.yMax - markerSize * 0.5f,
                plot.yMin + markerSize * 0.5f,
                yNorm);

            string rawLabel = snapshot.Labels[index] ?? string.Empty;
            return new PlanViewTurretReport
            {
                Index = index,
                Label = FriendlyTurretLabel(rawLabel),
                RawLabel = rawLabel,
                Azimuth = displayAzimuth,
                Elevation = snapshot.Elevation[index],
                CommandedAzimuth = displayCommandedAzimuth,
                CommandedElevation = commandedElevation,
                AzimuthMin = azimuthMin,
                AzimuthMax = azimuthMax,
                ElevationMin = elevationMin,
                ElevationMax = elevationMax,
                DisplayAzimuthMin = displayAzimuthMin,
                DisplayAzimuthMax = displayAzimuthMax,
                DisplayElevationMin = displayElevationMin,
                DisplayElevationMax = displayElevationMax,
                LimitXMin = limitXMin,
                LimitXMax = limitXMax,
                LimitYMin = limitYMin,
                LimitYMax = limitYMax,
                FullTraverse = fullTraverse,
                UsesFiringCone = snapshot.UsesFiringCone[index],
                RawTraverseRange = snapshot.RawTraverseRange[index],
                RawMinElevation = snapshot.RawMinElevation[index],
                RawMaxElevation = snapshot.RawMaxElevation[index],
                RawTraverseAngle = snapshot.RawTraverseAngle[index],
                RawElevationAngle = snapshot.RawElevationAngle[index],
                AimError = snapshot.AimError[index],
                CommandSpeed = snapshot.CommandSpeed[index],
                TurretSpeed = snapshot.TurretSpeed[index],
                Stalled = snapshot.Stalled[index],
                Coincidence = snapshot.Coincidence[index],
                Manual = snapshot.Manual[index],
                CommandSpace = snapshot.CommandSpace[index],
                LimitSource = snapshot.LimitSource[index],
                Limited = snapshot.Limited[index],
                LimitedAzimuth = snapshot.LimitedAzimuth[index],
                LimitedElevation = snapshot.LimitedElevation[index],
                XNorm = xNorm,
                YNorm = yNorm,
                CommandedXNorm = commandedXNorm,
                CommandedYNorm = commandedYNorm,
                BoxX = box.x,
                BoxY = box.y,
                BoxWidth = box.width,
                BoxHeight = box.height,
                PlotX = plot.x,
                PlotY = plot.y,
                PlotWidth = plot.width,
                PlotHeight = plot.height,
                MarkerX = markerX,
                MarkerY = markerY,
                MarkerSize = markerSize
            };
        }

        private static string FriendlyTurretLabel(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return "TURRET";
            }

            switch (raw)
            {
                case "N":
                    return "NOSE";
                case "V":
                    return "VENTRAL";
                case "L":
                    return "DOOR L";
                case "R":
                    return "DOOR R";
                case "T":
                    return "TURRET";
                default:
                    return "TURRET " + raw;
            }
        }

        private void GetPlanViewRects(Rect windowRect, List<Rect> rects)
        {
            if (_turretGimbal == null ||
                !_turretGimbalEnabled.Value ||
                _turretGimbalDisplayStyle.Value == GimbalDisplayStyle.Gauges)
            {
                return;
            }

            TurretGimbalSnapshot snapshot = _turretGimbal.Snapshot;
            if (snapshot == null || snapshot.Count <= 0)
            {
                return;
            }

            float size = Mathf.Clamp(
                _planViewSize.Value,
                70f,
                Mathf.Min(windowRect.width * 0.38f, windowRect.height * 0.45f));
            float gap = Mathf.Max(5f, size * 0.06f);
            float totalWidth = snapshot.Count * size +
                               Mathf.Max(0, snapshot.Count - 1) * gap;
            Rect area = PlaceHudRect(
                windowRect,
                totalWidth,
                size,
                _planViewCorner.Value,
                _planViewMargin.Value,
                _planViewMargin.Value,
                0f,
                0f);
            for (int i = 0; i < snapshot.Count; i++)
            {
                rects.Add(new Rect(
                    area.x + i * (size + gap),
                    area.y,
                    size,
                    size));
            }
        }

        private void GetGimbalObstacleRects(Rect windowRect, List<Rect> rects)
        {
            if (_turretGimbal == null ||
                !_turretGimbalEnabled.Value ||
                _turretGimbalDisplayStyle.Value == GimbalDisplayStyle.PlanView ||
                _turretGimbal.Snapshot == null ||
                _turretGimbal.Snapshot.Count <= 0)
            {
                return;
            }

            float marginX = Mathf.Clamp(
                _turretGimbalMarginX.Value,
                0f,
                windowRect.width * 0.25f);
            float marginY = Mathf.Clamp(
                _turretGimbalMarginY.Value,
                0f,
                windowRect.height * 0.25f);
            float boxWidth = Mathf.Min(
                _turretGimbalBoxWidth.Value,
                Mathf.Max(40f, (windowRect.width - marginX * 3f) * 0.5f));
            float boxHeight = Mathf.Min(
                _turretGimbalBoxHeight.Value,
                Mathf.Max(40f, windowRect.height - marginY * 2f));
            rects.Add(new Rect(
                windowRect.xMin + marginX,
                windowRect.yMax - marginY - boxHeight,
                boxWidth,
                boxHeight));
            rects.Add(new Rect(
                windowRect.xMax - marginX - boxWidth,
                windowRect.yMax - marginY - boxHeight,
                boxWidth,
                boxHeight));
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

            List<Rect> obstacles = _zoomHudObstacles;
            obstacles.Clear();
            GetGimbalObstacleRects(windowRect, obstacles);
            GetPlanViewRects(windowRect, obstacles);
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

            ZoomHudCorner[] order = ZoomHudFallbackOrder;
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

        private static void DrawHollowSquare(Rect rect, float thickness)
        {
            DrawRectOutline(rect, thickness);
        }

        private void DrawTurretTextOverlay()
        {
            if (_targetingPodActive ||
                !_sessionActive ||
                _flirBlend <= 0.001f ||
                _turretGimbal == null ||
                _turretGimbalDisplayStyle.Value == GimbalDisplayStyle.PlanView)
            {
                return;
            }

            if (Event.current != null &&
                Event.current.type != EventType.Repaint)
            {
                return;
            }

            if ((_crosshairEditor != null && _crosshairEditor.IsOpen) || Cursor.visible)
            {
                return;
            }

            TurretGimbalSnapshot snapshot = _turretGimbal.Snapshot;
            if (snapshot == null || snapshot.Count <= 0)
            {
                return;
            }

            Camera feedCamera =
                _cockpitOverlay.Value != CockpitOverlayMode.BehindPanel &&
                _cockpitCamera != null
                    ? _cockpitCamera
                    : _mainCamera;
            if (feedCamera == null || _feedQuad == null)
            {
                return;
            }

            if (!_feedQuad.TryGetInnerWindowScreenRect(
                    feedCamera,
                    GetActiveWindowPadding(),
                    out Rect windowRect))
            {
                return;
            }

            float windowWidth = GetWindowWidthFraction();
            float windowHeight = GetWindowHeightFraction();
            ComputeGimbalLayout(
                windowWidth,
                windowHeight,
                out float windowPixelsX,
                out float windowPixelsY,
                out float marginX,
                out float marginY,
                out float boxWidth,
                out float boxHeight);

            float scaleX = windowRect.width / Mathf.Max(1f, windowPixelsX);
            float scaleY = windowRect.height / Mathf.Max(1f, windowPixelsY);
            float boxUvWidth = boxWidth / Mathf.Max(1f, windowPixelsX);
            float boxUvHeight = boxHeight / Mathf.Max(1f, windowPixelsY);
            float marginUvX = marginX / Mathf.Max(1f, windowPixelsX);
            float marginUvY = marginY / Mathf.Max(1f, windowPixelsY);

            Rect azimuthBox = UvRectToScreen(
                windowRect,
                new Rect(marginUvX, marginUvY, boxUvWidth, boxUvHeight));
            Rect elevationBox = UvRectToScreen(
                windowRect,
                new Rect(
                    1f - marginUvX - boxUvWidth,
                    marginUvY,
                    boxUvWidth,
                    boxUvHeight));

            float baseGlyphHeight = Mathf.Min(
                Mathf.Max(6f, _turretGimbalGlyphHeight.Value),
                Mathf.Max(6f, boxHeight * 0.12f));
            float glyphHeight = Mathf.Max(8f, baseGlyphHeight * scaleY * 1.12f);
            float glyphWidth = glyphHeight * 0.72f;
            float maxCellWidth = Mathf.Max(
                4f,
                (azimuthBox.width - 16f * scaleX) / 15f);
            if (glyphWidth > maxCellWidth)
            {
                glyphWidth = maxCellWidth;
                glyphHeight = glyphWidth / 0.72f;
            }

            bool showLabels = _turretGimbalShowLabels.Value;
            bool showAngles = _turretGimbalShowAngles.Value;
            bool showLimits = _turretGimbalShowLimits.Value;
            float limitTopFromBottom = (6f + baseGlyphHeight) * scaleY;
            float currentTopFromBottom = showLimits
                ? limitTopFromBottom + (baseGlyphHeight + 4f) * scaleY
                : (6f + baseGlyphHeight) * scaleY;
            float row0TopFromBottom = currentTopFromBottom +
                (snapshot.Count > 1
                    ? (baseGlyphHeight + 2f) * scaleY
                    : 0f);
            float row1TopFromBottom = currentTopFromBottom;

            bool perGunnerBoxes =
                snapshot.Count > 1 &&
                _turretGimbalDualGunnerLayout.Value == DualGunnerLayout.PerGunnerBoxes;

            Color textColor = UseSmoothGimbalText
                ? _turretGimbalTextColor.Value
                : _turretGimbalPixelTextColor.Value;
            textColor.a *= Mathf.Clamp01(_flirBlend) *
                           Mathf.Clamp01(_hmdOpacity.Value) *
                           Mathf.Clamp01(_turretGimbalOpacity.Value);
            if (textColor.a > 0.001f)
            {
                    if (perGunnerBoxes)
                    {
                        DrawGunnerBoxText(
                            azimuthBox,
                            0,
                            snapshot,
                            showLabels,
                            showAngles,
                            showLimits,
                            glyphWidth,
                            glyphHeight,
                            scaleX,
                            scaleY,
                            textColor);
                        DrawGunnerBoxText(
                            elevationBox,
                            1,
                            snapshot,
                            showLabels,
                            showAngles,
                            showLimits,
                            glyphWidth,
                            glyphHeight,
                            scaleX,
                            scaleY,
                            textColor);
                    }
                    else
                    {
                        DrawGimbalBoxText(
                            azimuthBox,
                            true,
                            snapshot,
                            showLabels,
                            showAngles,
                            showLimits,
                            glyphWidth,
                            glyphHeight,
                            scaleX,
                            scaleY,
                            limitTopFromBottom,
                            row0TopFromBottom,
                            row1TopFromBottom,
                            textColor);
                        DrawGimbalBoxText(
                            elevationBox,
                            false,
                            snapshot,
                            showLabels,
                            showAngles,
                            showLimits,
                            glyphWidth,
                            glyphHeight,
                            scaleX,
                            scaleY,
                            limitTopFromBottom,
                            row0TopFromBottom,
                            row1TopFromBottom,
                            textColor);
                    }
                }

            DrawLimitsWarning(windowRect, azimuthBox, elevationBox, snapshot);
        }

        private void DrawLimitsWarning(
            Rect windowRect,
            Rect azimuthBox,
            Rect elevationBox,
            TurretGimbalSnapshot snapshot)
        {
            if (!_turretGimbalLimitsWarning.Value ||
                !_turretGimbalEnabled.Value ||
                snapshot == null ||
                snapshot.Count <= 0 ||
                !LimitsWarningVisible())
            {
                return;
            }

            float glyphHeight = Mathf.Max(10f, _turretGimbalLimitsTextSize.Value);
            Color color = _turretGimbalLimitsWarningColor.Value;
            color.a *= Mathf.Clamp01(_flirBlend) *
                       Mathf.Clamp01(_hmdOpacity.Value) *
                       Mathf.Clamp01(_turretGimbalOpacity.Value);
            if (color.a <= 0.001f)
            {
                return;
            }

            if (snapshot.Count > 1)
            {
                if (snapshot.LimitsActive)
                {
                    DrawCombinedLimitsWarning(
                        windowRect,
                        azimuthBox,
                        elevationBox,
                        glyphHeight,
                        color);
                }
                else if (snapshot.AnyLimited)
                {
                    DrawPerGunnerLimitsWarnings(
                        azimuthBox,
                        elevationBox,
                        snapshot,
                        glyphHeight,
                        color,
                        _turretGimbalDualGunnerLayout.Value ==
                            DualGunnerLayout.PerGunnerBoxes);
                }

                return;
            }

            if (!snapshot.AnyLimited && !snapshot.LimitsActive)
            {
                return;
            }

            DrawCombinedLimitsWarning(
                windowRect,
                azimuthBox,
                elevationBox,
                glyphHeight,
                color);
        }

        private void DrawCombinedLimitsWarning(
            Rect windowRect,
            Rect azimuthBox,
            Rect elevationBox,
            float glyphHeight,
            Color color)
        {
            float offsetX = _turretGimbalLimitsOffsetX.Value;
            float offsetY = _turretGimbalLimitsOffsetY.Value;
            switch (_turretGimbalLimitsWarningPosition.Value)
            {
                case LimitsWarningPosition.GimbalBoxes:
                    DrawLimitsWarningInRect(
                        azimuthBox,
                        azimuthBox.center.x + offsetX,
                        azimuthBox.y + azimuthBox.height * 0.40f + offsetY,
                        BoxLimitsWarningHeight(azimuthBox, glyphHeight, 6),
                        color,
                        "LIMITS",
                        _limitsWarningTexture);
                    DrawLimitsWarningInRect(
                        elevationBox,
                        elevationBox.center.x + offsetX,
                        elevationBox.y + elevationBox.height * 0.40f + offsetY,
                        BoxLimitsWarningHeight(elevationBox, glyphHeight, 6),
                        color,
                        "LIMITS",
                        _limitsWarningTexture);
                    break;

                case LimitsWarningPosition.BottomCenter:
                    DrawLimitsWarningInRect(
                        windowRect,
                        windowRect.center.x + offsetX,
                        windowRect.yMax - glyphHeight -
                            Mathf.Max(6f, windowRect.height * 0.02f) + offsetY,
                        glyphHeight,
                        color,
                        "LIMITS",
                        _limitsWarningTexture);
                    break;

                default:
                    DrawLimitsWarningInRect(
                        windowRect,
                        windowRect.center.x + offsetX,
                        windowRect.center.y - glyphHeight * 1.35f + offsetY,
                        glyphHeight,
                        color,
                        "LIMITS",
                        _limitsWarningTexture);
                    break;
            }
        }

        private void DrawPerGunnerLimitsWarnings(
            Rect azimuthBox,
            Rect elevationBox,
            TurretGimbalSnapshot snapshot,
            float glyphHeight,
            Color color,
            bool perGunnerBoxes)
        {
            if (perGunnerBoxes)
            {
                for (int i = 0; i < snapshot.Count; i++)
                {
                    if (!snapshot.Limited[i])
                    {
                        continue;
                    }

                    DrawGunnerBoxWarning(
                        i == 0 ? azimuthBox : elevationBox,
                        snapshot.Labels[i],
                        glyphHeight,
                        color);
                }

                return;
            }

            int azimuthGunner = -1;
            int elevationGunner = -1;
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (azimuthGunner < 0 && snapshot.LimitedAzimuth[i])
                {
                    azimuthGunner = i;
                }

                if (elevationGunner < 0 && snapshot.LimitedElevation[i])
                {
                    elevationGunner = i;
                }
            }

            if (azimuthGunner >= 0)
            {
                DrawGunnerBoxWarning(
                    azimuthBox,
                    snapshot.Labels[azimuthGunner],
                    glyphHeight,
                    color);
            }

            if (elevationGunner >= 0)
            {
                DrawGunnerBoxWarning(
                    elevationBox,
                    snapshot.Labels[elevationGunner],
                    glyphHeight,
                    color);
            }
        }

        private void DrawGunnerBoxWarning(
            Rect boxRect,
            string label,
            float glyphHeight,
            Color color)
        {
            string text = "LIMITS " + label;
            Texture2D texture = label == "L"
                ? _limitsWarningLeftTexture
                : label == "R"
                    ? _limitsWarningRightTexture
                    : _limitsWarningTexture;
            DrawLimitsWarningInRect(
                boxRect,
                boxRect.center.x,
                boxRect.y + boxRect.height * 0.34f,
                BoxLimitsWarningHeight(boxRect, glyphHeight, text.Length),
                color,
                text,
                texture);
        }

        private float BoxLimitsWarningHeight(
            Rect boxRect,
            float glyphHeight,
            int textLength)
        {
            float height = Mathf.Min(glyphHeight, boxRect.height * 0.18f);
            if (!UseSmoothGimbalText)
            {
                height = Mathf.Min(
                    height,
                    boxRect.width / Mathf.Max(1, textLength));
            }

            return height;
        }

        private void DrawLimitsWarningInRect(
            Rect clipRect,
            float centerX,
            float topY,
            float glyphHeight,
            Color color,
            string text,
            Texture2D pixelTexture)
        {
            if (clipRect.width <= 0f ||
                clipRect.height <= 0f ||
                glyphHeight <= 0f ||
                string.IsNullOrEmpty(text))
            {
                return;
            }

            GUI.BeginGroup(clipRect);
            try
            {
                if (UseSmoothGimbalText)
                {
                    float glyphWidth = glyphHeight * 0.72f;
                    float totalWidth = text.Length * glyphWidth;
                    DrawSmoothText(
                        text,
                        new Vector2(
                            centerX - clipRect.x - totalWidth * 0.5f,
                            topY - clipRect.y),
                        glyphWidth,
                        glyphHeight,
                        color,
                        false);
                    return;
                }

                if (pixelTexture == null)
                {
                    return;
                }

                float pixelWidth = glyphHeight * text.Length;
                Color previous = GUI.color;
                GUI.color = color;
                GUI.DrawTexture(
                    new Rect(
                        centerX - clipRect.x - pixelWidth * 0.5f,
                        topY - clipRect.y,
                        pixelWidth,
                        glyphHeight),
                    pixelTexture,
                    ScaleMode.StretchToFill,
                    true);
                GUI.color = previous;
            }
            finally
            {
                GUI.EndGroup();
            }
        }

        private void DrawGimbalBoxText(
            Rect boxRect,
            bool isAzimuth,
            TurretGimbalSnapshot snapshot,
            bool showLabels,
            bool showAngles,
            bool showLimits,
            float glyphWidth,
            float glyphHeight,
            float scaleX,
            float scaleY,
            float limitTopFromBottom,
            float row0TopFromBottom,
            float row1TopFromBottom,
            Color textColor)
        {
            GUI.BeginGroup(boxRect);
            try
            {
                float padX = 8f * scaleX;
                float padY = 6f * scaleY;

                if (showLabels)
                {
                    DrawSmoothText(
                        snapshot.BoxLabel,
                        new Vector2(padX, padY),
                        glyphWidth,
                        glyphHeight,
                        textColor,
                        false);
                    DrawSmoothText(
                        isAzimuth ? "AZ" : "EL",
                        new Vector2(boxRect.width - padX, padY),
                        glyphWidth,
                        glyphHeight,
                        textColor,
                        true);
                }

                if (showAngles)
                {
                    for (int i = 0; i < snapshot.Count; i++)
                    {
                        float topFromBottom = i == 0
                            ? row0TopFromBottom
                            : row1TopFromBottom;
                        float y = boxRect.height - topFromBottom;
                        bool signed = !isAzimuth || !snapshot.FullTraverses[i];
                        string value =
                            snapshot.Labels[i] + " " +
                            FormatSmoothAngle(
                                isAzimuth
                                    ? snapshot.Azimuth[i]
                                    : snapshot.Elevation[i],
                                signed) +
                            "°";
                        DrawSmoothText(
                            value,
                            new Vector2(padX, y),
                            glyphWidth,
                            glyphHeight,
                            textColor,
                            false);
                    }
                }

                if (showLimits)
                {
                    if (snapshot.Count > 1)
                    {
                        float limitGlyphHeight = glyphHeight * 0.82f;
                        float limitGlyphWidth = glyphWidth * 0.82f;
                        float row1 = padY + glyphHeight + 4f;
                        float row2 = row1 + limitGlyphHeight + 2f;
                        for (int i = 0; i < snapshot.Count; i++)
                        {
                            string limitText = BuildPerGunnerLimitText(
                                snapshot,
                                i,
                                isAzimuth);
                            DrawSmoothText(
                                limitText,
                                new Vector2(padX, i == 0 ? row1 : row2),
                                limitGlyphWidth,
                                limitGlyphHeight,
                                textColor,
                                false);
                        }
                    }
                    else
                    {
                        float y = boxRect.height - limitTopFromBottom;
                        DrawSmoothText(
                            BuildPerGunnerLimitText(snapshot, 0, isAzimuth),
                            new Vector2(padX, y),
                            glyphWidth,
                            glyphHeight,
                            textColor,
                            false);
                    }
                }
            }
            finally
            {
                GUI.EndGroup();
            }
        }

        private void DrawGunnerBoxText(
            Rect boxRect,
            int gunner,
            TurretGimbalSnapshot snapshot,
            bool showLabels,
            bool showAngles,
            bool showLimits,
            float glyphWidth,
            float glyphHeight,
            float scaleX,
            float scaleY,
            Color textColor)
        {
            GUI.BeginGroup(boxRect);
            try
            {
                float padX = 8f * scaleX;
                float padY = 6f * scaleY;

                if (showLabels)
                {
                    DrawSmoothText(
                        snapshot.Labels[gunner],
                        new Vector2(padX, padY),
                        glyphWidth,
                        glyphHeight,
                        textColor,
                        false);
                    DrawSmoothText(
                        "AZ/EL",
                        new Vector2(boxRect.width - padX, padY),
                        glyphWidth,
                        glyphHeight,
                        textColor,
                        true);
                }

                if (showLimits)
                {
                    float limitGlyphHeight = glyphHeight * 0.82f;
                    float limitGlyphWidth = glyphWidth * 0.82f;
                    float row1 = padY + glyphHeight + 4f * scaleY;
                    float row2 = row1 + limitGlyphHeight + 2f * scaleY;
                    DrawSmoothText(
                        BuildGunnerLimitText(snapshot, gunner, true),
                        new Vector2(padX, row1),
                        limitGlyphWidth,
                        limitGlyphHeight,
                        textColor,
                        false);
                    DrawSmoothText(
                        BuildGunnerLimitText(snapshot, gunner, false),
                        new Vector2(padX, row2),
                        limitGlyphWidth,
                        limitGlyphHeight,
                        textColor,
                        false);
                }

                if (showAngles)
                {
                    float bottomPad = 6f * scaleY;
                    float azY = boxRect.height - bottomPad - glyphHeight * 2f - 2f;
                    float elY = boxRect.height - bottomPad - glyphHeight;
                    DrawSmoothText(
                        "AZ " + FormatSmoothAngle(
                            snapshot.Azimuth[gunner],
                            !snapshot.FullTraverses[gunner]) + "°",
                        new Vector2(padX, azY),
                        glyphWidth,
                        glyphHeight,
                        textColor,
                        false);
                    DrawSmoothText(
                        "EL " + FormatSmoothAngle(
                            snapshot.Elevation[gunner],
                            true) + "°",
                        new Vector2(padX, elY),
                        glyphWidth,
                        glyphHeight,
                        textColor,
                        false);
                }
            }
            finally
            {
                GUI.EndGroup();
            }
        }

        private static string BuildGunnerLimitText(
            TurretGimbalSnapshot snapshot,
            int gunner,
            bool isAzimuth)
        {
            if (isAzimuth)
            {
                if (snapshot.FullTraverses[gunner])
                {
                    return "AZ LMT 360°";
                }

                return "AZ LMT " +
                    FormatSmoothAngle(snapshot.AzimuthLimitsMin[gunner], true) + "°/" +
                    FormatSmoothAngle(snapshot.AzimuthLimitsMax[gunner], true) + "°";
            }

            return "EL LMT " +
                FormatSmoothAngle(snapshot.ElevationLimitsMin[gunner], true) + "°/" +
                FormatSmoothAngle(snapshot.ElevationLimitsMax[gunner], true) + "°";
        }

        private static string BuildPerGunnerLimitText(
            TurretGimbalSnapshot snapshot,
            int index,
            bool isAzimuth)
        {
            if (snapshot == null || index < 0 || index >= snapshot.Count)
            {
                return string.Empty;
            }

            string prefix = snapshot.Count > 1
                ? snapshot.Labels[index] + " "
                : string.Empty;
            if (isAzimuth)
            {
                if (snapshot.FullTraverses[index])
                {
                    return prefix + "LMT 360°";
                }

                return prefix + "LMT " +
                    FormatSmoothAngle(snapshot.AzimuthLimitsMin[index], true) + "°/" +
                    FormatSmoothAngle(snapshot.AzimuthLimitsMax[index], true) + "°";
            }

            return prefix + "LMT " +
                FormatSmoothAngle(snapshot.ElevationLimitsMin[index], true) + "°/" +
                FormatSmoothAngle(snapshot.ElevationLimitsMax[index], true) + "°";
        }

        private void DrawSmoothText(
            string text,
            Vector2 position,
            float glyphWidth,
            float glyphHeight,
            Color color,
            bool rightAligned)
        {
            if (!UseSmoothGimbalText)
            {
                DrawPixelText(text, position, glyphHeight, color, rightAligned);
                return;
            }

            if (_gimbalFontAtlas == null || string.IsNullOrEmpty(text))
            {
                return;
            }

            float totalWidth = text.Length * glyphWidth;
            float startX = rightAligned
                ? position.x - totalWidth
                : position.x;
            Color previous = GUI.color;

            GUI.color = new Color(0f, 0f, 0f, color.a * 0.62f);
            DrawSmoothTextPass(
                text,
                startX + 1f,
                position.y + 1f,
                glyphWidth,
                glyphHeight);

            GUI.color = color;
            DrawSmoothTextPass(
                text,
                startX,
                position.y,
                glyphWidth,
                glyphHeight);

            GUI.color = previous;
        }

        private void DrawSmoothTextPass(
            string text,
            float x,
            float y,
            float glyphWidth,
            float glyphHeight)
        {
            float cursor = x;
            for (int i = 0; i < text.Length; i++)
            {
                int glyph = SmoothGlyphIndex(text[i]);
                if (glyph >= 0)
                {
                    int column = glyph % GimbalAtlasColumns;
                    int row = glyph / GimbalAtlasColumns;
                    Rect uv = Rect.MinMaxRect(
                        column / (float)GimbalAtlasColumns,
                        1f - (row + 1) / (float)GimbalAtlasRows,
                        (column + 1) / (float)GimbalAtlasColumns,
                        1f - row / (float)GimbalAtlasRows);
                    GUI.DrawTextureWithTexCoords(
                        new Rect(cursor, y, glyphWidth, glyphHeight),
                        _gimbalFontAtlas,
                        uv,
                        true);
                }

                cursor += glyphWidth;
            }
        }

        private void DrawPixelText(
            string text,
            Vector2 position,
            float glyphHeight,
            Color color,
            bool rightAligned)
        {
            if (_pixelFontAtlas == null || string.IsNullOrEmpty(text))
            {
                return;
            }

            float glyphWidth = glyphHeight * 0.625f;
            float totalWidth = text.Length * glyphWidth;
            float startX = rightAligned
                ? position.x - totalWidth
                : position.x;
            Color previous = GUI.color;

            GUI.color = new Color(0f, 0f, 0f, color.a * 0.62f);
            DrawPixelTextPass(
                text,
                startX + 1f,
                position.y + 1f,
                glyphWidth,
                glyphHeight);

            GUI.color = color;
            DrawPixelTextPass(
                text,
                startX,
                position.y,
                glyphWidth,
                glyphHeight);

            GUI.color = previous;
        }

        private void DrawPixelTextPass(
            string text,
            float x,
            float y,
            float glyphWidth,
            float glyphHeight)
        {
            float cursor = x;
            for (int i = 0; i < text.Length; i++)
            {
                int glyph = SmoothGlyphIndex(text[i]);
                if (glyph >= 0)
                {
                    int column = glyph % GimbalAtlasColumns;
                    int row = glyph / GimbalAtlasColumns;
                    Rect uv = Rect.MinMaxRect(
                        column / (float)GimbalAtlasColumns,
                        1f - (row + 1) / (float)PixelAtlasRows,
                        (column + 1) / (float)GimbalAtlasColumns,
                        1f - row / (float)PixelAtlasRows);
                    GUI.DrawTextureWithTexCoords(
                        new Rect(cursor, y, glyphWidth, glyphHeight),
                        _pixelFontAtlas,
                        uv,
                        true);
                }

                cursor += glyphWidth;
            }
        }

        private static int SmoothGlyphIndex(char value)
        {
            return SmoothGimbalCharacters.IndexOf(value);
        }

        private static string FormatSmoothAngle(float value, bool signed)
        {
            int rounded = Mathf.RoundToInt(value);
            if (!signed)
            {
                return Mathf.Abs(rounded % 360).ToString("000");
            }

            string sign = rounded < 0 ? "-" : "+";
            return sign + Mathf.Abs(rounded).ToString("000");
        }

        private static Rect UvRectToScreen(Rect windowRect, Rect uvRect)
        {
            return new Rect(
                windowRect.xMin + uvRect.xMin * windowRect.width,
                windowRect.yMin + (1f - uvRect.yMax) * windowRect.height,
                uvRect.width * windowRect.width,
                uvRect.height * windowRect.height);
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
                RefreshPlanViewReports();
                StaReport report = new StaReport
                {
                    SchemaVersion = 2,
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
                    AutoExposure = BuildAutoExposureReportEntries(),
                    PlanViewSettings = BuildPlanViewSettingReportEntries(),
                    PlanView = _planViewReports.ToArray(),
                    Turret = BuildTurretReportEntries(),
                    Targets = BuildTargetReportEntries(),
                Pod = BuildPodReportEntries(),

                    InputUI = _settingsWindow != null
                        ? _settingsWindow.BuildInputUiReportEntries()
                        : new ReportEntry[0],
                    Scene = BuildSceneReportEntries(),
                    Performance = _performance != null
                        ? _performance.BuildReportEntries()
                        : new ReportEntry[0],
                    Logs = _testerLogLines.ToArray(),
                    Trace = _autoExposureTrace.ToArray()
                };

                string directory = Path.Combine(
                    Paths.PluginPath,
                    "SeeThroughAirframe",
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
            ConfigEntryBase[] configEntries = Config.GetConfigEntries();
            for (int i = 0; i < configEntries.Length; i++)
            {
                ConfigEntryBase entry = configEntries[i];
                AddReportEntry(
                    entries,
                    entry.Definition.Section + "/" + entry.Definition.Key,
                    entry.BoxedValue);
            }

            return entries.ToArray();
        }

        private ReportEntry[] BuildHmdReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            AddReportEntry(entries, "HMD Opacity", _hmdOpacity.Value);
            AddReportEntry(entries, "HMD Horizontal FOV", _hmdHorizontalFov.Value);
            AddReportEntry(entries, "HMD Vertical FOV", _hmdVerticalFov.Value);
            AddReportEntry(entries, "HMD Aspect Lock", _hmdAspectLock.Value);
            AddReportEntry(entries, "Native Width Pixels", _windowWidthPixels.Value);
            AddReportEntry(entries, "Native Height Pixels", _windowHeightPixels.Value);
            AddReportEntry(entries, "Screen Width Fraction", GetWindowWidthFraction());
            AddReportEntry(entries, "Screen Height Fraction", GetWindowHeightFraction());
            AddReportEntry(entries, "Overlay Mode", _cockpitOverlay.Value);
            AddReportEntry(entries, "Show HMD Frame", _showHmdFrame.Value);
            Camera feedCamera = GetFeedCamera();
            if (feedCamera != null &&
                _feedQuad != null &&
                _feedQuad.TryGetInnerWindowScreenRect(
                    feedCamera,
                    GetActiveWindowPadding(),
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

            AddReportEntry(entries, "ODS Enabled", _odsEnabled.Value);
            AddReportEntry(entries, "ODS Display Source", _odsDisplaySource);
            AddReportEntry(entries, "ODS Draw Ms", _odsDrawMs);
            if (_ods != null)
            {
                AddReportEntry(entries, "ODS Visible", _ods.LastVisible);
                AddReportEntry(entries, "ODS Alert", _ods.LastAlert);
                AddReportEntry(entries, "ODS Contacts", _ods.LastContactCount);
                AddReportEntry(entries, "ODS Heading", _ods.LastHeading);
                AddReportEntry(entries, "ODS Range Km", _ods.LastRangeKm);
                AddReportEntry(
                    entries,
                    "ODS Nearest Range",
                    _ods.LastNearestRange > 0f
                        ? _ods.LastNearestRange.ToString("0")
                        : "none");
                AddReportEntry(
                    entries,
                    "ODS Rect",
                    _ods.LastRect.x.ToString("0") + ", " +
                    _ods.LastRect.y.ToString("0") + ", " +
                    _ods.LastRect.width.ToString("0") + " x " +
                    _ods.LastRect.height.ToString("0"));
                AddReportEntry(
                    entries,
                    "ODS Screen Width %",
                    (_ods.LastRect.width /
                     Mathf.Max(1f, Screen.width) * 100f).ToString("0.0"));
                AddReportEntry(
                    entries,
                    "ODS Screen Height %",
                    (_ods.LastRect.height /
                     Mathf.Max(1f, Screen.height) * 100f).ToString("0.0"));
            }

            return entries.ToArray();
        }

        private ReportEntry[] BuildAutoExposureReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            AddReportEntry(entries, "Vision Mode", _currentMode);
            AddReportEntry(entries, "Vision Status", _visionStatus);
            AddReportEntry(
                entries,
                "AR Canopy Active",
                IsArCanopyActive());
            AddReportEntry(
                entries,
                "AR Canopy Enabled",
                _arCanopyEnabled != null && _arCanopyEnabled.Value);
            AddReportEntry(
                entries,
                "AR Canopy HUD Overlay",
                _arCanopyHudOverlay != null && _arCanopyHudOverlay.Value);
            AddReportEntry(
                entries,
                "AR Canopy Vision Mode",
                ModeNames.DisplayName(_currentMode));
            AddReportEntry(
                entries,
                "AR Canopy Feed FOV",
                _flirRig != null && _flirRig.Camera != null
                    ? _flirRig.Camera.fieldOfView
                    : 0f);
            AddReportEntry(
                entries,
                "AR Canopy Feed Distance Mode",
                IsArCanopyFeedAutomatic()
                    ? "Automatic"
                    : "Manual");
            AddReportEntry(
                entries,
                "AR Canopy Feed Distance",
                _arCanopyFeedDistance != null
                    ? _arCanopyFeedDistance.Value
                    : 0f);
            AddReportEntry(
                entries,
                "AR Canopy Cockpit Radius",
                _coffinApertureCockpitRadius);
            AddReportEntry(
                entries,
                "AR Canopy Effective Distance",
                _coffinApertureEffectiveDistance);
            AddReportEntry(
                entries,
                "AR Canopy Target Markers",
                _hudContacts != null
                    ? _hudContacts.MarkerCount
                    : 0);
            AddReportEntry(
                entries,
                "AR Canopy Target Names",
                _hudContacts != null
                    ? _hudContacts.NameSummary
                    : "-");
            AddReportEntry(
                entries,
                "AR Canopy Target Error",
                _hudContacts != null &&
                !string.IsNullOrEmpty(_hudContacts.LastError)
                    ? _hudContacts.LastError
                    : "-");
            AddReportEntry(
                entries,
                "AR Canopy HUD Draw Ms",
                _coffinHudDrawMs);
            AddReportEntry(
                entries,
                "AR Canopy ODS Side",
                _coffinOdsSide != null
                    ? _coffinOdsSide.Value.ToString()
                    : "Left");
            AddReportEntry(
                entries,
                "AR Canopy ODS Vertical",
                _coffinOdsVerticalPlacement != null
                    ? _coffinOdsVerticalPlacement.Value.ToString()
                    : "Middle");
            AddReportEntry(
                entries,
                "AR Canopy ODS Scale",
                _coffinOdsScale != null
                    ? _coffinOdsScale.Value
                    : 0.55f);
            AddReportEntry(
                entries,
                "AR Canopy Hitmarkers",
                _coffinHitmarkers != null
                    ? _coffinHitmarkers.Count
                    : 0);
            AddReportEntry(
                entries,
                "AR Canopy Hitmarker Error",
                _coffinHitmarkers != null &&
                !string.IsNullOrEmpty(_coffinHitmarkers.LastError)
                    ? _coffinHitmarkers.LastError
                    : "-");
            AddReportEntry(
                entries,
                "AR Canopy Notch Cues",
                _coffinNotches != null
                    ? _coffinNotches.Count
                    : 0);
            AddReportEntry(
                entries,
                "AR Canopy Notch Error",
                _coffinNotches != null &&
                !string.IsNullOrEmpty(_coffinNotches.LastError)
                    ? _coffinNotches.LastError
                    : "-");
            AddReportEntry(
                entries,
                "AR Canopy ODS Notch Cues",
                _odsNotchCues.Count);
            AddReportEntry(
                entries,
                "AR Canopy ODS Notches Drawn",
                _ods != null
                    ? _ods.LastNotchCount
                    : 0);
            AddReportEntry(
                entries,
                "AR Canopy Units",
                ResolveCoffinUnitLabel());
            AddReportEntry(
                entries,
                "AR Canopy Color Preset",
                _colorPreset != null
                    ? _colorPreset.Value.ToString()
                    : "Custom");
            AddReportEntry(
                entries,
                "AR Canopy Effective HUD Color",
                "#" + ColorUtility.ToHtmlStringRGB(
                    ResolveCoffinHudColor()));
            AddReportEntry(
                entries,
                "AR Canopy Feed Shader",
                _feedShader != null
                    ? _feedShader.name
                    : "missing");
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
            AddReportEntry(
                entries,
                "Sky Rejection (legacy)",
                _autoExposureBlackSkyTrim.Value);
            AddReportEntry(entries, "Sky Mask Fraction", _autoExposureSkyFraction);
            AddReportEntry(
                entries,
                "Sky Samples",
                _flirMetering != null
                    ? _flirMetering.SkySampleCount
                    : 0);
            AddReportEntry(
                entries,
                "Scene Samples",
                _flirMetering != null
                    ? _flirMetering.SceneSampleCount
                    : 0);
            AddReportEntry(
                entries,
                "Effect Samples",
                _flirMetering != null
                    ? _flirMetering.EffectSampleCount
                    : 0);
            AddReportEntry(entries, "Sky Hold", _autoExposureSkyHold);
            AddReportEntry(entries, "Sky Trim", _autoExposureSkyTrim);
            AddReportEntry(entries, "Sky Dominant", _autoExposureSkyDominant);
            AddReportEntry(
                entries,
                "Sky Target Mode",
                _autoExposureSkyHold
                    ? "Sky Hold"
                    : _autoExposureSkyDominant ? "Sky" : "Scene");
            AddReportEntry(entries, "EV Clamped", _autoExposureTargetClamped);
            AddReportEntry(entries, "Brightness Target", _autoExposureBrightnessTarget.Value);
            AddReportEntry(entries, "Brightness Target Effective", _autoExposureEffectiveTarget);
            AddReportEntry(entries, "Tone Floor", GetFlirToneFloor());
            AddReportEntry(entries, "Raw Luma", _sceneLumaEstimate);
            AddReportEntry(entries, "Trimmed Luma", _autoExposureTrimmedLuma);
            AddReportEntry(entries, "Signal Pre Polarity", _autoExposureMeasuredPrePolarity);
            AddReportEntry(entries, "Signal Post Polarity", _autoExposureMeasuredSignal);
            AddReportEntry(entries, "Desired EV", _autoExposureDesiredEv);
            AddReportEntry(entries, "Runtime EV", _autoExposureRuntimeEv);
            AddReportEntry(entries, "Auto Gain", _autoExposureRuntimeGain);
            AddReportEntry(entries, "Manual Gain", _autoExposureGain.Value);
            AddReportEntry(entries, "Compensation", _exposureCompensation.Value);
            AddReportEntry(entries, "Exposure", _exposure);
            AddReportEntry(entries, "Included Samples", _autoExposureIncludedSamples);
            AddReportEntry(entries, "Black Cutoff", _autoExposureBlackCutoff);
            AddReportEntry(entries, "Polarity", _flirPolarity.Value);
            AddReportEntry(entries, "Readback Error", _flirMetering != null
                ? _flirMetering.LastError
                : "none");
            return entries.ToArray();
        }

        private ReportEntry[] BuildPlanViewSettingReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            AddReportEntry(entries, "Turret Enabled", _turretGimbalEnabled.Value);
            AddReportEntry(entries, "Display Style", _turretGimbalDisplayStyle.Value);
            AddReportEntry(entries, "Plan View Corner", _planViewCorner.Value);
            AddReportEntry(entries, "Plan View Size", _planViewSize.Value);
            AddReportEntry(entries, "Plan View Margin", _planViewMargin.Value);
            AddReportEntry(entries, "Plan View Opacity", _planViewOpacity.Value);
            AddReportEntry(entries, "Plan View Background", _planViewBackgroundOpacity.Value);
            AddReportEntry(entries, "Plan View Labels", _planViewShowLabels.Value);
            AddReportEntry(entries, "Plan View Forward Tick", _planViewForwardTick.Value);
            AddReportEntry(entries, "Turret Gimbal Opacity", _turretGimbalOpacity.Value);
            return entries.ToArray();
        }

        private ReportEntry[] BuildTurretReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            AddReportEntry(entries, "Enabled", _turretGimbalEnabled.Value);
            AddReportEntry(entries, "Display Style", _turretGimbalDisplayStyle.Value);
            AddReportEntry(entries, "Opacity", _turretGimbalOpacity.Value);
            float gaugeVisibility =
                _turretGimbalDisplayStyle.Value == GimbalDisplayStyle.PlanView
                    ? 0f
                    : Mathf.Clamp01(
                        _flirBlend *
                        _startupOpacity *
                        _hmdOpacity.Value *
                        _turretGimbalOpacity.Value);
            AddReportEntry(entries, "Effective Gauge Opacity", gaugeVisibility);
            TurretGimbalSnapshot snapshot = _turretGimbal != null
                ? _turretGimbal.Snapshot
                : null;
            AddReportEntry(entries, "Turret Count", snapshot != null
                ? snapshot.Count
                : 0);
            if (snapshot != null)
            {
                for (int i = 0; i < snapshot.Count; i++)
                {
                    AddReportEntry(
                        entries,
                        "Turret " + i + " Label",
                        snapshot.Labels[i]);
                    AddReportEntry(
                        entries,
                        "Turret " + i + " Aim",
                        snapshot.Azimuth[i].ToString("0.0") + " / " +
                        snapshot.Elevation[i].ToString("0.0"));
                    AddReportEntry(
                        entries,
                        "Turret " + i + " Az Limits",
                        snapshot.AzimuthLimitsMin[i].ToString("0.0") + " .. " +
                        snapshot.AzimuthLimitsMax[i].ToString("0.0"));
                    AddReportEntry(
                        entries,
                        "Turret " + i + " El Limits",
                        snapshot.ElevationLimitsMin[i].ToString("0.0") + " .. " +
                        snapshot.ElevationLimitsMax[i].ToString("0.0"));
                    AddReportEntry(
                        entries,
                        "Turret " + i + " Full Traverse",
                        snapshot.FullTraverses[i]);
                }
            }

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
            AddReportEntry(entries, "Profile Aircraft", _profileUnitName);
            AddReportEntry(entries, "Settings Open", _settingsWindow != null &&
                                                    _settingsWindow.IsOpen);
            AddReportEntry(entries, "Console Open", _testerConsoleOpen);
            AddReportEntry(entries, "Inside Input Field",
                InputFieldChecker.InsideInputField);
            AddReportEntry(entries, "Cursor", Cursor.visible + "/" +
                                             Cursor.lockState);
            AddReportEntry(entries, "Adaptive Scale", _adaptiveScale);
            AddReportEntry(entries, "FLIR Resolution Scale",
                _resolutionScale * _adaptiveScale);

            Camera camera = _mainCamera != null
                ? _mainCamera
                : (_flirRig != null ? _flirRig.Camera : null);
            if (camera != null)
            {
                AddReportEntry(entries, "Camera", camera.name);
                AddReportEntry(entries, "Camera Position",
                    camera.transform.position.ToString("0.0"));
                AddReportEntry(entries, "Camera Rotation",
                    camera.transform.eulerAngles.ToString("0.0"));
                AddReportEntry(entries, "Camera FOV", camera.fieldOfView);
                AddReportEntry(entries, "Camera Near/Far",
                    camera.nearClipPlane.ToString("0.00") + "/" +
                    camera.farClipPlane.ToString("0"));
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
            AddReportEntry(entries, "Zoom Requested", _zoom);
            AddReportEntry(entries, "Zoom Base FOV", _feedBaseFov);
            AddReportEntry(entries, "Feed FOV", _flirRig != null && _flirRig.Camera != null
                ? _flirRig.Camera.fieldOfView
                : 0f);
            AddReportEntry(entries, "Effective Zoom", _feedEffectiveZoom);
            AddReportEntry(entries, "Zoom FOV Clamped", _zoomFovClamped);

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
                    "Isolation Feed Interior",
                    _isolation.FeedHiddenInteriorCount);
                AddReportEntry(
                    entries,
                    "Isolation Feed Exterior",
                    _isolation.FeedHiddenExteriorCount);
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

            return entries.ToArray();
        }

        private ReportEntry[] BuildPodReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            AddReportEntry(entries, "Active", _targetingPodActive);
            AddReportEntry(entries, "Submode", _podSubmode);
            AddReportEntry(entries, "Submode Event", _podSubmodeEvent);
            AddReportEntry(entries, "Pod HUD Lines", _podHudLineMode.Value);
            AddReportEntry(entries, "Pod HUD Font", _podHudFontStyle.Value);
            AddReportEntry(entries, "Pod HUD Boxes", _podHudBoxStyle.Value);
            AddReportEntry(entries, "Pod HUD Color Preset", _podHudColorPreset.Value);
            AddReportEntry(entries, "Pod TD Cursor", _podTdCursorStyle.Value);
            AddReportEntry(
                entries,
                "Pod TD/Contour Range",
                _podOverlayRange.Value.ToString("0"));
            AddReportEntry(
                entries,
                "Pod Max Zoom",
                _podTgpMaxZoom.Value.ToString("0"));
            AddReportEntry(
                entries,
                "Game Turret HUD Suppressed",
                _podGameHud != null && _podGameHud.IsActive);
            AddReportEntry(entries, "Pod HMD Placement", _podHmdPlacement.Value);
            AddReportEntry(
                entries,
                "Pod Panel Size",
                _podPanelSize.Value.ToString("0.00"));
            AddReportEntry(
                entries,
                "Pod Panel Max Width",
                _podPanelMaxWidth.Value.ToString("0.00"));
            AddReportEntry(
                entries,
                "Pod Keep Night Vision",
                _podKeepNightVision.Value);
            AddReportEntry(
                entries,
                "Pod Lock Cockpit FOV",
                _podLockCockpitFov.Value);
            AddReportEntry(
                entries,
                "HUD Draw Ms",
                _podHudDrawMs.ToString("0.00"));
            AddReportEntry(
                entries,
                "FOV Target",
                _podFovTarget.ToString("0.00"));
            if (_podCamera != null)
            {
                AddReportEntry(
                    entries,
                    "Pod Azimuth",
                    _podCamera.AzimuthDeg.ToString("0.0"));
                AddReportEntry(
                    entries,
                    "Pod Elevation",
                    _podCamera.ElevationDeg.ToString("0.0"));
                AddReportEntry(
                    entries,
                    "Slew Error",
                    _podCamera.SlewErrorDeg.ToString("0.0"));
                AddReportEntry(
                    entries,
                    "Camera FOV",
                    _podCamera.FieldOfView.ToString("0.00"));
                AddReportEntry(
                    entries,
                    "Camera Position Source",
                    _podCamera.PositionSource);
                AddReportEntry(
                    entries,
                    "Effective Slew Rate",
                    _podCamera.EffectiveSlewRateDeg.ToString("0.0"));
                AddReportEntry(
                    entries,
                    "Acquire Boost",
                    _podCamera.AcquireBoostActive);
                AddReportEntry(
                    entries,
                    "Eye FOV Lock",
                    _podFovLockActive
                        ? _podLockedEyeFov.ToString("0.0")
                        : "off");
            }

            if (_podHud != null)
            {
                AddReportEntry(
                    entries,
                    "TD Projected",
                    _podHud.LastTargetProjected);
                AddReportEntry(
                    entries,
                    "TD On Screen",
                    _podHud.LastTargetOnScreen);
                AddReportEntry(
                    entries,
                    "TD Behind",
                    _podHud.LastTargetBehind);
                AddReportEntry(
                    entries,
                    "TD Screen Point",
                    _podHud.LastTargetScreenPoint.x.ToString("0") + ", " +
                    _podHud.LastTargetScreenPoint.y.ToString("0"));
            }

            if (_podTarget != null)
            {
                AddReportEntry(
                    entries,
                    "Target Count",
                    _podTarget.TargetCount);
                AddReportEntry(
                    entries,
                    "Target",
                    _podTarget.HasTarget
                        ? _podTarget.Name
                        : "none");
                AddReportEntry(entries, "Target Class", _podTarget.ClassName);
                AddReportEntry(entries, "Target Live", _podTarget.Live);
                AddReportEntry(entries, "Target Lost", _podTarget.Lost);
                AddReportEntry(entries, "Target Source", _podTarget.TargetSource);
                AddReportEntry(
                    entries,
                    "Auto Acquire Enabled",
                    _podAutoAcquire.Value);
                AddReportEntry(
                    entries,
                    "Auto Acquire Range",
                    _podAutoAcquireRange.Value);
                AddReportEntry(
                    entries,
                    "Auto Acquire Contact Filter",
                    _podAutoAcquireRequiresContact.Value);
                AddReportEntry(
                    entries,
                    "Auto Acquired",
                    _podTarget.AutoAcquired);
                AddReportEntry(
                    entries,
                    "Auto Candidates",
                    _podTarget.LastAutoCandidateCount);
                AddReportEntry(
                    entries,
                    "Auto Contact Filtered",
                    _podTarget.LastAutoContactFiltered);
                AddReportEntry(
                    entries,
                    "Target Range",
                    _podTarget.Range.ToString("0"));
                AddReportEntry(entries, "Track Mode", _podTarget.Mode);
                AddReportEntry(
                    entries,
                    "Primary Lock",
                    _podTarget.HasPrimaryLock
                        ? _podTarget.PrimaryId.ToString()
                        : "none");
                for (int i = 0; i < _podTarget.Targets.Count; i++)
                {
                    PodTargetInfo info = _podTarget.Targets[i];
                    AddReportEntry(
                        entries,
                        "Target " + (i + 1),
                        (info.IsPrimary ? "* " : "  ") +
                        info.Name + " [" + info.ClassName + "] " +
                        info.Range.ToString("0") + "m " +
                        (info.Live ? "LIVE" : "LOST"));
                }
            }

            if (_podNav != null)
            {
                AddReportEntry(entries, "WPT Valid", _podNav.HasWaypoint);
                AddReportEntry(
                    entries,
                    "WPT Label",
                    _podNav.WaypointLabel);
                AddReportEntry(
                    entries,
                    "WPT Range",
                    _podNav.WaypointRange.ToString("0"));
            }

            return entries.ToArray();
        }

        private ReportEntry[] BuildTargetReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            AddReportEntry(entries, "Show Outlines", _showTargetOutlines.Value);
            AddReportEntry(
                entries,
                "IR Silhouette Active",
                _targetMask != null && _targetMask.IsActive);
            AddReportEntry(
                entries,
                "IR Silhouette Units",
                _targetMaskSilhouetteUnits.Count);
            AddReportEntry(
                entries,
                "IR Silhouette Renderers",
                _targetMask != null
                    ? _targetMask.SilhouetteRendererCount
                    : 0);
            AddReportEntry(
                entries,
                "IR Silhouette Drawn",
                _targetMaskSilhouetteDrawn);
            AddReportEntry(
                entries,
                "IR Map Visible",
                _targetMaskMapVisibleCount);
            AddReportEntry(
                entries,
                "IR LOS Rejected",
                _targetMaskLosRejectedCount);
            AddReportEntry(
                entries,
                "IR Held Units",
                _targetMaskHeldCount);
            AddReportEntry(
                entries,
                "IR Active LOD Only",
                _irSilhouetteActiveLod.Value);
            AddReportEntry(
                entries,
                "Contour Units",
                _targetMaskContourUnits.Count);
            AddReportEntry(
                entries,
                "Contour Drawn",
                _targetMaskContourDrawn);
            AddReportEntry(
                entries,
                "IR Silhouette Buildings",
                _irSilhouetteBuildings.Value);
            AddReportEntry(
                entries,
                "IR Mask Preview",
                _irMaskPreview.Value);
            AddReportEntry(
                entries,
                "IR Mask Flip Y",
                _irMaskFlipY.Value);
            AddReportEntry(
                entries,
                "HMD Crosshair Interval",
                _hmdCrosshairUpdateIntervalMs.Value);
            AddReportEntry(entries, "Marking Mode", _targetMarkingMode.Value);
            AddReportEntry(entries, "Enemy Aircraft", _targetEnemyAircraft.Value);
            AddReportEntry(entries, "Enemy Ground", _targetEnemyGround.Value);
            AddReportEntry(entries, "Enemy Ships", _targetEnemyShips.Value);
            AddReportEntry(entries, "Enemy Buildings", _targetEnemyBuildings.Value);
            AddReportEntry(entries, "Neutrals", _targetNeutrals.Value);
            AddReportEntry(entries, "Unknown", _targetUnknown.Value);
            AddReportEntry(entries, "Require LOS", _targetRequireLineOfSight.Value);
            AddReportEntry(entries, "Max Range", _targetMaxRange.Value);
            AddReportEntry(entries, "Max Count", _targetMaxCount.Value);
            AddReportEntry(entries, "KROP Detected", _kropDetected);
            AddReportEntry(entries, "KROP DLL", _kropVersion);
            AddReportEntry(entries, "Hot Effects", _hotEffects.Value);
            AddReportEntry(entries, "Effect Fade Out", _effectFadeOut.Value);
            AddReportEntry(entries, "Effect Mask Damage/Missile Smoke", _effectMaskDamageSmoke.Value);
            AddReportEntry(entries, "Effect Mask Max Heat Blur Size", _effectMaskMaxHeatBlurSize.Value);
            AddReportEntry(entries, "Effect Mask Heat Blur", _thermalEffectMask != null
                ? _thermalEffectMask.HeatBlurCount
                : 0);
            AddReportEntry(entries, "Effect Mask Heat Blur Skipped", _thermalEffectMask != null
                ? _thermalEffectMask.HeatBlurSkippedCount
                : 0);
            AddReportEntry(entries, "Effect Mask Active", _thermalEffectMask != null && _thermalEffectMask.Active);
            AddReportEntry(entries, "Effect Mask Sources", _thermalEffectMask != null
                ? _thermalEffectMask.SourceCount
                : 0);
            AddReportEntry(entries, "Effect Mask Masked", _thermalEffectMask != null
                ? _thermalEffectMask.MaskSourceCount
                : 0);
            AddReportEntry(entries, "Effect Mask Particles", _thermalEffectMask != null
                ? _thermalEffectMask.ParticleCount
                : 0);
            AddReportEntry(entries, "Effect Mask Meshes", _thermalEffectMask != null
                ? _thermalEffectMask.MeshCount
                : 0);
            AddReportEntry(entries, "Effect Mask Trails", _thermalEffectMask != null
                ? _thermalEffectMask.TrailCount
                : 0);
            AddReportEntry(entries, "Effect Mask In Range", _thermalEffectMask != null
                ? _thermalEffectMask.InRangeCount
                : 0);
            AddReportEntry(entries, "Effect Mask Out Of Range", _thermalEffectMask != null
                ? _thermalEffectMask.OutOfRangeCount
                : 0);
            AddReportEntry(entries, "Effect Mask Hot", _thermalEffectMask != null
                ? _thermalEffectMask.HotCount
                : 0);
            AddReportEntry(entries, "Effect Mask Cold", _thermalEffectMask != null
                ? _thermalEffectMask.ColdCount
                : 0);
            AddReportEntry(entries, "Effect Mask Faded", _thermalEffectMask != null
                ? _thermalEffectMask.FadedCount
                : 0);
            AddReportEntry(entries, "Effect Mask Hidden", _thermalEffectMask != null
                ? _thermalEffectMask.HiddenCount
                : 0);
            AddReportEntry(entries, "Effect Mask Drawn", _thermalEffectMask != null
                ? _thermalEffectMask.MaskDrawnCount
                : 0);
            AddReportEntry(entries, "Effect Mask Names", _thermalEffectMask != null
                ? _thermalEffectMask.BuildSummary()
                : string.Empty);
            AddReportEntry(entries, "Effect Mask Masked Names", _thermalEffectMask != null
                ? _thermalEffectMask.BuildMaskSummary()
                : string.Empty);
            AddReportEntry(entries, "KROP Effects", _thermalEffectMask != null
                ? _thermalEffectMask.KropCount
                : 0);
            AddReportEntry(entries, "KROP Effect Names", _thermalEffectMask != null
                ? _thermalEffectMask.BuildKropSummary()
                : string.Empty);
            AddReportEntry(entries, "Effect Mask Heat Names", _thermalEffectMask != null
                ? _thermalEffectMask.BuildHeatSummary()
                : string.Empty);
            AddReportEntry(entries, "Effect Mask Largest", _thermalEffectMask != null
                ? _thermalEffectMask.BuildLargestSummary()
                : string.Empty);
            AddReportEntry(entries, "Effect Mask Texture", _thermalEffectMask != null
                ? _thermalEffectMask.BuildTextureSummary()
                : string.Empty);
            AddReportEntry(entries, "Effect Mask Shape", _thermalEffectMask != null
                ? _thermalEffectMask.BuildShapeSummary()
                : string.Empty);
            AddReportEntry(entries, "Effect Mask Excluded", _thermalEffectMask != null
                ? _thermalEffectMask.ExcludedCount
                : 0);
            AddReportEntry(entries, "Effect Mask Excluded Names", _thermalEffectMask != null
                ? _thermalEffectMask.BuildExcludedSummary()
                : string.Empty);
            AddReportEntry(entries, "Effect Mask Hidden Names", _thermalEffectMask != null
                ? _thermalEffectMask.BuildHiddenSummary()
                : string.Empty);
            AddReportEntry(entries, "Effect Mask Hidden Mesh", _thermalEffectMask != null
                ? _thermalEffectMask.HiddenMeshCount
                : 0);
            AddReportEntry(entries, "Effect Mask Resolution", _thermalEffectMask != null
                ? _thermalEffectMask.MaskResolution
                : "none");
            AddReportEntry(entries, "Effect Mask Unmatched", _thermalEffectMask != null
                ? _thermalEffectMask.BuildUnmatchedSummary()
                : string.Empty);
            AddReportEntry(entries, "Effect Mask Age Ms", _thermalEffectMask != null
                ? _thermalEffectMask.MaskAgeMs.ToString("0.0")
                : "-1");
            AddReportEntry(entries, "Effect Mask Stale", _thermalEffectMask != null && _thermalEffectMask.MaskStale);
            AddReportEntry(entries, "Effect Mask Error", _thermalEffectMask != null
                ? _thermalEffectMask.LastError
                : "none");
            AddReportEntry(entries, "Active Candidates", _outlineTracker != null
                ? _outlineTracker.ActiveCount
                : 0);
            AddReportEntry(entries, "Crosshair Preset", _crosshairEditor != null
                ? _crosshairEditor.ActivePresetName
                : "none");
            AddReportEntry(entries, "Crosshair Source", _crosshairEditor != null
                ? _crosshairEditor.ActivePresetSource
                : "none");
            AddReportEntry(entries, "Crosshair Shapes", _crosshairEditor != null
                ? _crosshairEditor.ActiveShapeCount
                : 0);
            AddReportEntry(entries, "Crosshair Shape Summary", _crosshairEditor != null
                ? _crosshairEditor.ActiveShapeSummary
                : string.Empty);
            AddReportEntry(
                entries,
                "Mask Collect Rate",
                _contourMaskUpdateRate.Value.ToString("0"));
            AddReportEntry(
                entries,
                "Mask Render Rate",
                _sessionActive ? "feed" : "off");
            AddReportEntry(
                entries,
                "Mask Collect Age Ms",
                FormatAgeMs(_targetMaskLastCollectTime));
            AddReportEntry(
                entries,
                "Mask Render Age Ms",
                FormatAgeMs(_targetMaskLastRenderTime));
            AddReportEntry(
                entries,
                "Mask LOS Terrain",
                _targetMaskLosTerrainCount);
            AddReportEntry(
                entries,
                "Mask LOS Own Aircraft",
                _targetMaskLosOwnAircraftCount);
            AddReportEntry(
                entries,
                "Mask LOS Other",
                _targetMaskLosOtherCount);
            AddReportEntry(
                entries,
                "Crosshair Published",
                _outlineTracker != null
                    ? _outlineTracker.PublishedCount
                    : 0);
            AddReportEntry(
                entries,
                "Crosshair Live",
                _outlineTracker != null
                    ? _outlineTracker.PublishedLiveCount
                    : 0);
            AddReportEntry(
                entries,
                "Crosshair Last Known",
                _outlineTracker != null
                    ? _outlineTracker.PublishedLastKnownCount
                    : 0);
            AddReportEntry(
                entries,
                "Crosshair Age Ms",
                _outlineTracker != null
                    ? FormatAgeMs(_outlineTracker.LastPublishTime)
                    : "-");
            AddReportEntry(
                entries,
                "Target Zoom Scale",
                _outlineTracker != null
                    ? _outlineTracker.LastMarkerZoomScale
                    : 0f);
            AddReportEntry(
                entries,
                "Target Marker Max Half",
                _outlineTracker != null
                    ? _outlineTracker.LastMarkerMaxHalf
                    : 0f);
            return entries.ToArray();
        }

        private static string FormatAgeMs(float lastTime)
        {
            if (lastTime <= 0f)
            {
                return "-";
            }

            return ((Time.unscaledTime - lastTime) * 1000f)
                .ToString("0.0");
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
            if (!_testerConsoleOpen)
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

            float alpha = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(
                    (Time.unscaledTime - _testerConsoleOpenedAt) / 0.12f));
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
                "SEE-THROUGH AIRFRAME  /  DEBUG CENTER  " + BuildLabel,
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
                case "Targets":
                    DrawTesterTargetsTab();
                    break;
                case "Pod":
                    DrawTesterPodTab();
                    break;
                case "FLIR / AE":
                    DrawTesterAutoExposureTab();
                    break;
                case "Turrets":
                    DrawTesterPlanViewTab();
                    break;
                case "HUD":
                    DrawTesterHudTab();
                    break;
                case "Performance":
                    DrawTesterPerformanceTab();
                    break;
                case "Feed / Zoom":
                    DrawTesterFeedTab();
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
            GUILayout.Label(
                "Sky mask: " +
                (_autoExposureSkyFraction * 100f).ToString("0") +
                "%   Scene: " + (_flirMetering != null
                    ? _flirMetering.SceneSampleCount.ToString()
                    : "0") +
                "   Effects: " + (_flirMetering != null
                    ? _flirMetering.EffectSampleCount.ToString()
                    : "0") +
                "   Target: " +
                (_autoExposureSkyHold
                    ? "Sky Hold"
                    : _autoExposureSkyDominant ? "Sky" : "Scene") +
                (_autoExposureTargetClamped ? " (clamped)" : string.Empty),
                StaUi.Small);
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
                    " sky=" + (sample.SkyFraction * 100f).ToString("0") +
                    "% trim=" + (sample.SkyTrim * 100f).ToString("0") +
                    "% " + sample.TargetMode +
                    (sample.Clamped ? " CLAMP" : string.Empty) +
                    " raw=" + sample.RawLuma.ToString("0.0000") +
                    " luma=" + sample.TrimmedLuma.ToString("0.0000") +
                    " pre=" + sample.SignalPre.ToString("0.000") +
                    " post=" + sample.SignalPost.ToString("0.000") +
                    " target=" + sample.Target.ToString("0.000") +
                    " EV=" + sample.EV.ToString("+0.00;-0.00;0.00") +
                    " auto=" + sample.AutoGain.ToString("0.00") +
                    " samples=" + sample.Samples,
                    StaUi.Small);
            }

            StaUi.EndCard();
        }

        private void DrawTesterPlanViewTab()
        {
            StaUi.BeginCard("Turret Plan View");
            DrawReportEntries(BuildPlanViewSettingReportEntries());
            if (GUILayout.Button(
                    new GUIContent(
                        "Capture Turret Limits + Export JSON",
                        "Log raw and computed turret limits and export a JSON report for accuracy tuning."),
                    StaUi.PrimaryButton,
                    GUILayout.Width(280f)))
            {
                CaptureTurretLimits();
            }

            StaUi.EndCard();
            RefreshPlanViewReports();
            if (_planViewReports.Count == 0)
            {
                StaUi.BeginCard("No plan-view data", "Enable Turret Gimbal, select a turret aircraft, and enter FLIR.");
                StaUi.EndCard();
                return;
            }

            for (int i = 0; i < _planViewReports.Count; i++)
            {
                PlanViewTurretReport report = _planViewReports[i];
                StaUi.BeginCard(
                    "Turret " + report.Index + " - " + report.Label,
                    report.RawLabel);
                StaUi.Row(
                    "Azimuth / Elevation",
                    report.Azimuth.ToString("0.0") + " / " +
                    report.Elevation.ToString("0.0"));
                StaUi.Row(
                    "Commanded",
                    report.CommandedAzimuth.ToString("0.0") + " / " +
                    report.CommandedElevation.ToString("0.0"));
                StaUi.Row(
                    "Limits",
                    "AZ " + report.AzimuthMin.ToString("0.0") + ".." +
                    report.AzimuthMax.ToString("0.0") +
                    "   EL " + report.ElevationMin.ToString("0.0") + ".." +
                    report.ElevationMax.ToString("0.0"));
                StaUi.Row(
                    "Display",
                    "AZ " + report.DisplayAzimuthMin.ToString("0.0") + ".." +
                    report.DisplayAzimuthMax.ToString("0.0") +
                    "   EL " + report.DisplayElevationMin.ToString("0.0") + ".." +
                    report.DisplayElevationMax.ToString("0.0"));
                StaUi.Row(
                    "Aim / Speed",
                    "err " + report.AimError.ToString("0.0") +
                    "   cmd " + report.CommandSpeed.ToString("0.0") +
                    "   turret " + report.TurretSpeed.ToString("0.0"));
                StaUi.Row(
                    "Flags",
                    "Full=" + report.FullTraverse +
                    "  Source=" + report.LimitSource +
                    "  Limited=" + report.Limited +
                    "  Stalled=" + report.Stalled +
                    "  Coincidence=" + report.Coincidence +
                    "  Manual=" + report.Manual +
                    "  Space=" + report.CommandSpace);
                StaUi.Row(
                    "Geometry",
                    "Box " + report.BoxX.ToString("0") + "," +
                    report.BoxY.ToString("0") + " " +
                    report.BoxWidth.ToString("0") + "x" +
                    report.BoxHeight.ToString("0") +
                    "   Plot " + report.PlotX.ToString("0") + "," +
                    report.PlotY.ToString("0") + " " +
                    report.PlotWidth.ToString("0") + "x" +
                    report.PlotHeight.ToString("0") +
                    "   Marker " + report.MarkerX.ToString("0") + "," +
                    report.MarkerY.ToString("0") +
                    " size=" + report.MarkerSize.ToString("0.0"));
                StaUi.EndCard();
            }
        }

        private void CaptureTurretLimits()
        {
            RefreshPlanViewReports();
            TurretGimbalSnapshot snapshot = _turretGimbal != null
                ? _turretGimbal.Snapshot
                : null;
            if (snapshot == null || snapshot.Count <= 0)
            {
                RecordTesterLog(
                    "Turret limit capture: no turret data. " +
                    "Enable Turret Gimbal, select a turret aircraft, and enter FLIR.");
                return;
            }

            string aircraftName = _profileAircraft != null
                ? _profileAircraft.name
                : "unknown";
            RecordTesterLog(
                "Turret limit capture: aircraft='" + aircraftName +
                "' turrets=" + snapshot.Count);
            for (int i = 0; i < snapshot.Count; i++)
            {
                RecordTesterLog(
                    "Turret[" + i + "] label='" +
                    (snapshot.Labels[i] ?? string.Empty) +
                    "' rawRange=" +
                    snapshot.RawTraverseRange[i].ToString("0.0") +
                    " rawMinEl=" +
                    snapshot.RawMinElevation[i].ToString("0.0") +
                    " rawMaxEl=" +
                    snapshot.RawMaxElevation[i].ToString("0.0") +
                    " rawAz=" +
                    snapshot.RawTraverseAngle[i].ToString("0.0") +
                    " rawEl=" +
                    snapshot.RawElevationAngle[i].ToString("0.0") +
                    " az=" + snapshot.Azimuth[i].ToString("0.0") +
                    " el=" + snapshot.Elevation[i].ToString("0.0") +
                    " cmdAz=" +
                    snapshot.CommandedAzimuth[i].ToString("0.0") +
                    " cmdEl=" +
                    snapshot.CommandedElevation[i].ToString("0.0") +
                    " azLim=" +
                    snapshot.AzimuthLimitsMin[i].ToString("0.0") +
                    ".." + snapshot.AzimuthLimitsMax[i].ToString("0.0") +
                    " elLim=" +
                    snapshot.ElevationLimitsMin[i].ToString("0.0") +
                    ".." + snapshot.ElevationLimitsMax[i].ToString("0.0") +
                    " full=" + snapshot.FullTraverses[i] +
                    " cone=" + snapshot.UsesFiringCone[i] +
                    " limited=" + snapshot.Limited[i] +
                    " azLimited=" + snapshot.LimitedAzimuth[i] +
                    " elLimited=" + snapshot.LimitedElevation[i] +
                    " aimError=" + snapshot.AimError[i].ToString("0.0") +
                    " cmdSpeed=" + snapshot.CommandSpeed[i].ToString("0.0") +
                    " turretSpeed=" + snapshot.TurretSpeed[i].ToString("0.0") +
                    " stalled=" + snapshot.Stalled[i] +
                    " coincidence=" + snapshot.Coincidence[i] +
                    " manual=" + snapshot.Manual[i] +
                    " source=" + snapshot.LimitSource[i] +
                    " space=" + snapshot.CommandSpace[i]);
            }

            string path = ExportTesterReport();
            if (!string.IsNullOrEmpty(path))
            {
                RecordTesterLog("Turret limit capture exported: " + path);
            }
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
            StaUi.Row(
                "AR Canopy",
                IsArCanopyActive()
                    ? "active"
                    : (_arCanopyEnabled != null && _arCanopyEnabled.Value
                        ? "armed"
                        : "off"));
            StaUi.Row(
                "AR Canopy HUD",
                IsArCanopyHudActive() ? "overlay" : "off");
            StaUi.Row(
                "AR Canopy Feed",
                IsArCanopyFeedAutomatic() ? "automatic" : "manual");
            StaUi.Row(
                "AR Canopy Targets",
                _hudContacts != null
                    ? _hudContacts.MarkerCount.ToString()
                    : "0");
            StaUi.Row(
                "AR Canopy ODS",
                (_coffinOdsSide != null
                    ? _coffinOdsSide.Value.ToString()
                    : "Left") +
                " / " +
                (_coffinOdsVerticalPlacement != null
                    ? _coffinOdsVerticalPlacement.Value.ToString()
                    : "Middle") +
                " / " +
                (_coffinOdsScale != null
                    ? _coffinOdsScale.Value.ToString("0.00")
                    : "0.55"));
            StaUi.Row(
                "AR Canopy Hitmarkers",
                _coffinHitmarkers != null
                    ? _coffinHitmarkers.Count.ToString() +
                      (_coffinHitmarkers.LastError.Length > 0
                          ? "  " + _coffinHitmarkers.LastError
                          : string.Empty)
                    : "0");
            StaUi.EndCard();

            StaUi.BeginCard("Startup SFX", "F11-only reload control");
            StaUi.Row(
                "Status",
                _startupSfx != null ? _startupSfx.Status : "unavailable");
            StaUi.Row(
                "Loaded",
                _startupSfx != null &&
                !string.IsNullOrEmpty(_startupSfx.LoadedPath)
                    ? Path.GetFileName(_startupSfx.LoadedPath)
                    : "none");
            StaUi.Row(
                "Mixer",
                _startupSfx != null
                    ? _startupSfx.MixerGroupName
                    : "none");
            if (GUILayout.Button(
                    "Reload Startup SFX",
                    StaUi.Button,
                    GUILayout.Width(200f)))
            {
                _startupSfx?.Reload();
                _testerConsoleStatus = "Startup SFX reloaded.";
            }

            StaUi.EndCard();

            StaUi.BeginCard("Target Selection", "Base selector and marker visibility");
            CombatHUD combatHud = SceneSingleton<CombatHUD>.i;
            List<HUDUnitMarker> baseMarkers =
                combatHud != null && CombatHudMarkersField != null
                    ? CombatHudMarkersField.GetValue(combatHud) as List<HUDUnitMarker>
                    : null;
            int markerCount = baseMarkers != null ? baseMarkers.Count : 0;
            int enabledMarkers = 0;
            if (baseMarkers != null)
            {
                for (int i = 0; i < baseMarkers.Count; i++)
                {
                    HUDUnitMarker marker = baseMarkers[i];
                    if (marker != null &&
                        marker.image != null &&
                        marker.image.enabled &&
                        marker.image.gameObject.activeInHierarchy)
                    {
                        enabledMarkers++;
                    }
                }
            }

            StaUi.Row(
                "Icon layer",
                combatHud != null &&
                combatHud.iconLayer != null &&
                combatHud.iconLayer.gameObject.activeInHierarchy
                    ? "active"
                    : "inactive");
            StaUi.Row("Base markers", markerCount.ToString());
            StaUi.Row("Visible markers", enabledMarkers.ToString());
            StaUi.Row(
                "Designator",
                combatHud != null &&
                combatHud.targetDesignator != null &&
                combatHud.targetDesignator.gameObject.activeInHierarchy
                    ? "active"
                    : "inactive");
            StaUi.Row(
                "Target arrow",
                CombatHudObjectActive("targetArrow") ? "active" : "inactive");
            StaUi.Row(
                "Target text",
                CombatHudObjectActive("targetText") ? "active" : "inactive");
            StaUi.Row(
                "Target info",
                CombatHudObjectActive("targetInfo") ? "active" : "inactive");
            StaUi.Row("Alpha suppression", "removed");
            StaUi.EndCard();

            StaUi.BeginCard("Performance", "Sampling is always on and cheap");
            StaUi.Row("FPS", _performance != null ? _performance.Fps.ToString("0.0") : "-");
            StaUi.Row("Frame ms", _performance != null ? _performance.AverageMs.ToString("0.00") : "-");
            StaUi.Row("1% low", _performance != null ? _performance.OnePercentLowFps.ToString("0.0") : "-");
            StaUi.Row("Max ms", _performance != null ? _performance.MaxMs.ToString("0.00") : "-");
            StaUi.Row("Spikes", _performance != null ? _performance.Spikes.Count.ToString() : "0");
            StaUi.EndCard();

            StaUi.BeginCard("Sensors");
            StaUi.Row("Targets", _outlineTracker != null ? _outlineTracker.ActiveCount.ToString() : "0");
            StaUi.Row("Held outlines", _outlineTracker != null ? _outlineTracker.HeldCount.ToString() : "0");
            StaUi.Row("Held contacts", _hudContacts != null ? _hudContacts.StaleCount.ToString() : "0");
            StaUi.Row("Crosshair ms", _hmdCrosshairUpdateIntervalMs.Value.ToString("0"));
            StaUi.Row("Crosshairs", _outlineTracker != null
                ? _outlineTracker.PublishedCount +
                  " (" + _outlineTracker.PublishedLiveCount +
                  " live / " + _outlineTracker.PublishedLastKnownCount +
                  " last)"
                : "0");
            StaUi.Row("Crosshair age", _outlineTracker != null
                ? FormatAgeMs(_outlineTracker.LastPublishTime) + " ms"
                : "-");
            StaUi.Row("Target marker max", _outlineTracker != null
                ? _outlineTracker.LastMarkerMaxHalf.ToString("0.000") +
                  " @ " + _outlineTracker.LastMarkerZoomScale.ToString("0.0") + "x"
                : "-");
            StaUi.Row("Marker preset", _crosshairEditor != null
                ? _crosshairEditor.ActivePresetName +
                  " / " + _crosshairEditor.ActiveShapeCount + " shapes"
                : "none");
            StaUi.Row("Mask collect", _contourMaskUpdateRate.Value.ToString("0") + " Hz");
            StaUi.Row("Mask render", _sessionActive ? "feed" : "off");
            StaUi.Row("Mask collect age", FormatAgeMs(_targetMaskLastCollectTime) + " ms");
            StaUi.Row("Mask render age", FormatAgeMs(_targetMaskLastRenderTime) + " ms");
            StaUi.Row("IR fill", _targetMask != null && _targetMask.IsActive
                ? "active"
                : "inactive");
            StaUi.Row("IR units", _targetMaskSilhouetteUnits.Count.ToString());
            StaUi.Row("IR renderers", _targetMask != null
                ? _targetMask.SilhouetteRendererCount.ToString()
                : "0");
            StaUi.Row("IR drawn", _targetMaskSilhouetteDrawn.ToString());
            StaUi.Row("IR map visible", _targetMaskMapVisibleCount.ToString());
            StaUi.Row("IR LOS rejected", _targetMaskLosRejectedCount.ToString());
            StaUi.Row("IR LOS terrain", _targetMaskLosTerrainCount.ToString());
            StaUi.Row("IR LOS own", _targetMaskLosOwnAircraftCount.ToString());
            StaUi.Row("IR LOS other", _targetMaskLosOtherCount.ToString());
            StaUi.Row("IR held units", _targetMaskHeldCount.ToString());
            StaUi.Row("IR active LOD", _irSilhouetteActiveLod.Value ? "on" : "off");
            StaUi.Row("Contour units", _targetMaskContourUnits.Count.ToString());
            StaUi.Row("Contour drawn", _targetMaskContourDrawn.ToString());
            StaUi.Row("KROP", _kropDetected ? _kropVersion : "not found");
            StaUi.Row("Hot effects", _hotEffects.Value ? "on" : "off");
            StaUi.Row(
                "Damage/missile smoke",
                _effectMaskDamageSmoke.Value ? "masked" : "normal");
            StaUi.Row("Heat blur", _thermalEffectMask != null
                ? _thermalEffectMask.HeatBlurCount + " total / " +
                  _thermalEffectMask.HeatBlurSkippedCount + " skipped"
                : "0");
            StaUi.Row("Effect mask", _thermalEffectMask != null
                ? _thermalEffectMask.MaskSourceCount +
                  " / " + _thermalEffectMask.SourceCount +
                  " sources"
                : "0");
            StaUi.Row("Effect mask types", _thermalEffectMask != null
                ? _thermalEffectMask.ParticleCount + " particle / " +
                  _thermalEffectMask.MeshCount + " mesh / " +
                  _thermalEffectMask.TrailCount + " trail"
                : "0");
            StaUi.Row("Effect hidden", _thermalEffectMask != null
                ? _thermalEffectMask.HiddenCount.ToString()
                : "0");
            StaUi.Row("Effect mask drawn", _thermalEffectMask != null
                ? _thermalEffectMask.MaskDrawnCount.ToString()
                : "0");
            StaUi.Row("KROP effects", _thermalEffectMask != null
                ? _thermalEffectMask.KropCount.ToString()
                : "0");
            StaUi.Row("Effect heat", _thermalEffectMask != null
                ? _thermalEffectMask.HotCount + " hot / " +
                  _thermalEffectMask.ColdCount + " cold"
                : "0");
            StaUi.Row("Effect largest", _thermalEffectMask != null
                ? _thermalEffectMask.BuildLargestSummary()
                : "none");
            StaUi.Row("Effect excluded", _thermalEffectMask != null
                ? _thermalEffectMask.ExcludedCount + " / " +
                  _thermalEffectMask.BuildExcludedSummary()
                : "0");
            StaUi.Row("Effect hidden mesh", _thermalEffectMask != null
                ? _thermalEffectMask.HiddenMeshCount.ToString()
                : "0");
            StaUi.Row("Effect mask res", _thermalEffectMask != null
                ? _thermalEffectMask.MaskResolution
                : "none");
            StaUi.Row("Crosshair source", _crosshairEditor != null
                ? _crosshairEditor.ActivePresetSource
                : "none");
            if (_thermalEffectMask != null &&
                !string.IsNullOrEmpty(_thermalEffectMask.LastError))
            {
                StaUi.Row("Effect mask error", _thermalEffectMask.LastError);
            }
            StaUi.Row("Sky mask", (_autoExposureSkyFraction * 100f).ToString("0") + "%");
            StaUi.Row("Sky samples", _flirMetering != null
                ? _flirMetering.SkySampleCount.ToString()
                : "0");
            StaUi.Row("Effect samples", _flirMetering != null
                ? _flirMetering.EffectSampleCount.ToString()
                : "0");
            StaUi.Row("Sky hold", _autoExposureSkyHold ? "yes" : "no");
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

        private void DrawTesterPodTab()
        {
            StaUi.BeginCard("TGP Master Tester");
            StaUi.Row("Active", _targetingPodActive.ToString());
            StaUi.Row("Submode", _podSubmode.ToString());
            StaUi.Row("Submode Event", _podSubmodeEvent);
            StaUi.Row("Game HUD", "Left fully visible");
            StaUi.Row(
                "Game Turret HUD",
                _podGameHud != null && _podGameHud.IsActive
                    ? "HIDDEN (" + _podGameHud.HiddenCount + ")"
                    : "visible");
            if (_podGameHud != null &&
                !string.IsNullOrEmpty(_podGameHud.LastError))
            {
                StaUi.Row("Turret Suppress Error", _podGameHud.LastError);
            }
            StaUi.Row(
                "Pod Key",
                _podToggleKey != null
                    ? _podToggleKey.Value.ToString()
                    : "-");
            StaUi.Row(
                "Submode Key",
                _podSubmodeKey != null
                    ? _podSubmodeKey.Value.ToString()
                    : "-");
            StaUi.Row(
                "Target Cycle Key",
                _podTargetCycleKey != null
                    ? _podTargetCycleKey.Value.ToString()
                    : "-");
            StaUi.Row(
                "Lines Key",
                _podLineCycleKey != null
                    ? _podLineCycleKey.Value.ToString()
                    : "-");
            StaUi.Row(
                "Reset View Key",
                _podResetViewKey != null
                    ? _podResetViewKey.Value.ToString()
                    : "-");
            StaUi.Row(
                "HUD Draw",
                _podHudDrawMs.ToString("0.00") + " ms");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    _targetingPodActive ? "Exit Pod" : "Enter Pod",
                    StaUi.Button))
            {
                SetTargetingPodActive(
                    !_targetingPodActive,
                    "F11 tester");
            }

            if (GUILayout.Button("Cycle Submode", StaUi.Button))
            {
                if (_targetingPodActive)
                {
                    CyclePodSubmode("F11 tester");
                }
            }

            if (GUILayout.Button("Cycle Target", StaUi.Button))
            {
                CyclePodPrimaryTarget("F11 tester");
            }

            if (GUILayout.Button("Cycle Lines", StaUi.Button))
            {
                CyclePodLineMode("F11 tester");
            }

            if (GUILayout.Button(
                    _podLineTestActive ? "Line Test: ON" : "Line Test: OFF",
                    StaUi.Button))
            {
                _podLineTestActive = !_podLineTestActive;
                RecordTesterLog(
                    "Targeting pod line test: " + _podLineTestActive);
            }

            if (GUILayout.Button("Reset Pod View", StaUi.Button))
            {
                ResetPodTesterView();
            }

            GUILayout.EndHorizontal();
            StaUi.EndCard();

            StaUi.BeginCard("Pod Line Isolation");
            StaUi.Row("HUD Lines", _podHudLineMode.Value.ToString());
            GUILayout.BeginHorizontal();
            DrawPodLineModeButton(PodHudLineMode.Essential);
            DrawPodLineModeButton(PodHudLineMode.All);
            DrawPodLineModeButton(PodHudLineMode.None);
            GUILayout.EndHorizontal();
            DrawPodTesterToggle("Reticle", _podShowReticle);
            DrawPodTesterToggle("FPM", _podShowFpm);
            DrawPodTesterToggle("Waterline", _podShowWaterline);
            DrawPodTesterToggle("Heading Box", _podShowHeading);
            DrawPodTesterToggle("Bank Scale", _podShowBankScale);
            DrawPodTesterToggle("WPT Symbol", _podShowWptSymbol);
            DrawPodTesterToggle("Edge Cues", _podShowEdgeCues);
            DrawPodTesterToggle("Steering Cue", _podShowSteering);
            DrawPodTesterToggle("Zoom Readout", _podShowZoom);
            DrawPodTesterToggle("Submode Label", _podShowSubmode);
            StaUi.Row("Line Thickness", _podHudLineThickness.Value.ToString("0.00"));
            StaUi.Row("Line Opacity", _podHudLineOpacity.Value.ToString("0.00"));
            StaUi.EndCard();

            StaUi.BeginCard("Pod HUD Style");
            StaUi.Row("Font", _podHudFontStyle.Value.ToString());
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Smooth", StaUi.Button))
            {
                SetPodTesterValue(_podHudFontStyle, PodHudFontStyle.Smooth);
            }

            if (GUILayout.Button("Pixelated", StaUi.Button))
            {
                SetPodTesterValue(_podHudFontStyle, PodHudFontStyle.Pixelated);
            }

            GUILayout.EndHorizontal();
            StaUi.Row("Boxes", _podHudBoxStyle.Value.ToString());
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Off", StaUi.Button))
            {
                SetPodTesterValue(_podHudBoxStyle, PodHudBoxStyle.Off);
            }

            if (GUILayout.Button("Text", StaUi.Button))
            {
                SetPodTesterValue(_podHudBoxStyle, PodHudBoxStyle.Text);
            }

            if (GUILayout.Button("Group Panels", StaUi.Button))
            {
                SetPodTesterValue(
                    _podHudBoxStyle,
                    PodHudBoxStyle.GroupPanels);
            }

            GUILayout.EndHorizontal();
            DrawPodTesterToggle("Text Shadow", _podHudTextShadow);
            DrawPodTesterToggle("Box Borders", _podHudBoxBorder);
            DrawPodTesterToggle(
                "Fixed Symbology",
                _podHudFixedSymbology);
            StaUi.Row("Box Opacity", _podHudBoxOpacity.Value.ToString("0.00"));
            StaUi.Row("Box Padding", _podHudBoxPadding.Value.ToString("0.00"));
            StaUi.Row("Color Preset", _podHudColorPreset.Value.ToString());
            GUILayout.BeginHorizontal();
            DrawPodColorPresetButton(PodHudColorPreset.Green);
            DrawPodColorPresetButton(PodHudColorPreset.Amber);
            DrawPodColorPresetButton(PodHudColorPreset.White);
            DrawPodColorPresetButton(PodHudColorPreset.Cyan);
            DrawPodColorPresetButton(PodHudColorPreset.Blue);
            DrawPodColorPresetButton(PodHudColorPreset.Red);
            GUILayout.EndHorizontal();
            StaUi.Row(
                "Text Color",
                "#" + ColorUtility.ToHtmlStringRGBA(_podHudColor.Value));
            StaUi.Row(
                "Box Color",
                "#" + ColorUtility.ToHtmlStringRGBA(_podHudBoxColor.Value));
            DrawPodTesterGroupToggle("Flight Data", _podShowFlight);
            DrawPodTesterGroupToggle("Navigation", _podShowNavigation);
            DrawPodTesterGroupToggle("Target Block", _podShowTarget);
            DrawPodTesterGroupToggle("Target List", _podShowTargetList);
            DrawPodTesterGroupToggle("Track Mode", _podShowTrackMode);
            DrawPodTesterGroupToggle("Laser", _podShowLaser);
            DrawPodTesterGroupToggle("A-G Range/Time", _podShowAg);
            DrawPodTesterGroupToggle("Sensor", _podShowSensor);
            StaUi.Row("TD Cursor", _podTdCursorStyle.Value.ToString());
            GUILayout.BeginHorizontal();
            DrawPodTdCursorButton(PodTdCursorStyle.Designator);
            DrawPodTdCursorButton(PodTdCursorStyle.Diamond);
            DrawPodTdCursorButton(PodTdCursorStyle.Circle);
            DrawPodTdCursorButton(PodTdCursorStyle.Bracket);
            DrawPodTdCursorButton(PodTdCursorStyle.Chevron);
            DrawPodTdCursorButton(PodTdCursorStyle.Crosshair);
            DrawPodTdCursorButton(PodTdCursorStyle.Marker);
            GUILayout.EndHorizontal();
            StaUi.Row("TD Scale", _podTdCursorScale.Value.ToString("0.00"));
            StaUi.Row("TD/Contour Range", _podOverlayRange.Value.ToString("0") + " m");
            DrawPodTesterToggle(
                "TD Overlay Contour",
                _podTdContourOverlay);
            StaUi.EndCard();

            StaUi.BeginCard("Selected Targets");
            StaUi.Row(
                "Count",
                _podTarget != null
                    ? _podTarget.TargetCount.ToString()
                    : "0");
            StaUi.Row(
                "Source",
                _podTarget != null
                    ? _podTarget.TargetSource
                    : "none");
            StaUi.Row(
                "Auto Acquire",
                _podAutoAcquire.Value ? "on" : "off");
            StaUi.Row(
                "Auto Acquired",
                _podTarget != null && _podTarget.AutoAcquired
                    ? "yes"
                    : "no");
            StaUi.Row(
                "Primary",
                _podTarget != null && _podTarget.HasTarget
                    ? _podTarget.Name + " [" + _podTarget.ClassName + "]"
                    : "none");
            StaUi.Row(
                "Primary Lock",
                _podTarget != null && _podTarget.HasPrimaryLock
                    ? _podTarget.PrimaryId.ToString()
                    : "none");
            if (_podTarget != null && _podTarget.Targets.Count > 0)
            {
                for (int i = 0; i < _podTarget.Targets.Count; i++)
                {
                    PodTargetInfo info = _podTarget.Targets[i];
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(
                        (info.IsPrimary ? "> " : "  ") +
                        (i + 1) + ". " +
                        info.Name + " [" + info.ClassName + "]",
                        StaUi.Small,
                        GUILayout.Width(330f));
                    GUILayout.Label(
                        info.Range.ToString("0") + " m  " +
                        (info.Live ? "LIVE" : "LOST") +
                        "  brg " + info.Bearing.ToString("0"),
                        StaUi.Small);
                    if (GUILayout.Button(
                            "Track",
                            StaUi.Button,
                            GUILayout.Width(58f)))
                    {
                        _podTarget.SelectPrimary(i);
                        RecordTesterLog(
                            "Targeting pod primary target set: " +
                            info.Name);
                    }

                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.Label(
                    "No units in the game target list.",
                    StaUi.Small);
            }

            if (GUILayout.Button("Cycle Primary Target", StaUi.Button))
            {
                CyclePodPrimaryTarget("F11 tester");
            }

            StaUi.EndCard();

            StaUi.BeginCard("Camera / Zoom");
            StaUi.Row(
                "FOV Target",
                _podFovTarget.ToString("0.00") + " deg");
            StaUi.Row(
                "Max Zoom",
                _podTgpMaxZoom.Value.ToString("0") + "x");
            StaUi.Row(
                "Eye FOV Lock",
                _podFovLockActive
                    ? _podLockedEyeFov.ToString("0.0") + " deg"
                    : "off");
            StaUi.Row(
                "Game NV Suppressed",
                _nightVisionSuppressed.ToString());
            if (_podCamera != null)
            {
                StaUi.Row(
                    "Camera FOV",
                    _podCamera.FieldOfView.ToString("0.00") + " deg");
                StaUi.Row(
                    "Position Source",
                    _podCamera.PositionSource);
                StaUi.Row(
                    "Pod AZ/EL",
                    _podCamera.AzimuthDeg.ToString("0.0") + " / " +
                    _podCamera.ElevationDeg.ToString("0.0"));
                StaUi.Row(
                    "Slew Error",
                    _podCamera.SlewErrorDeg.ToString("0.0"));
                StaUi.Row(
                    "Effective Slew",
                    _podCamera.EffectiveSlewRateDeg.ToString("0.0") +
                    " deg/s");
                StaUi.Row(
                    "Acquire Boost",
                    _podCamera.AcquireBoostActive ? "active" : "off");
            }

            if (_podHud != null)
            {
                StaUi.Row(
                    "TD On Screen",
                    _podHud.LastTargetOnScreen ? "yes" : "no");
                StaUi.Row(
                    "TD Behind",
                    _podHud.LastTargetBehind ? "yes" : "no");
                StaUi.Row(
                    "TD Screen",
                    _podHud.LastTargetScreenPoint.x.ToString("0") + ", " +
                    _podHud.LastTargetScreenPoint.y.ToString("0"));
            }

            StaUi.Row(
                "Feed FOV",
                _flirRig != null && _flirRig.Camera != null
                    ? _flirRig.Camera.fieldOfView.ToString("0.00") + " deg"
                    : "-");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Zoom In (=)", StaUi.Button))
            {
                float baseFov = GetPodBaseFov();
                _podFovTarget = Mathf.Max(
                    GetPodMinimumFov(baseFov),
                    _podFovTarget * 0.75f);
            }

            if (GUILayout.Button("Zoom Out (-)", StaUi.Button))
            {
                _podFovTarget = Mathf.Min(
                    GetPodBaseFov(),
                    _podFovTarget * 1.33f);
            }

            if (GUILayout.Button("Reset FOV (Home)", StaUi.Button))
            {
                float baseFov = GetPodBaseFov();
                _podFovTarget = Mathf.Clamp(
                    baseFov,
                    GetPodMinimumFov(baseFov),
                    baseFov);
            }

            GUILayout.EndHorizontal();
            StaUi.EndCard();

            StaUi.BeginCard("Submode Control");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Force INFORMATION", StaUi.Button))
            {
                _podSubmode = PodSubmode.Information;
                _podDefaultSubmode.Value = PodSubmode.Information;
                _podSubmodeEvent = "F11 force INFORMATION";
                RecordTesterLog(
                    "Targeting pod submode: Information (F11 force)");
            }

            if (GUILayout.Button("Force DECLUTTER", StaUi.Button))
            {
                _podSubmode = PodSubmode.Declutter;
                _podDefaultSubmode.Value = PodSubmode.Declutter;
                _podSubmodeEvent = "F11 force DECLUTTER";
                RecordTesterLog(
                    "Targeting pod submode: Declutter (F11 force)");
            }

            GUILayout.EndHorizontal();
            StaUi.EndCard();

            StaUi.BeginCard("Placement");
            StaUi.Row("Placement", _podHmdPlacement.Value.ToString());
            StaUi.Row(
                "Panel Size",
                (_podPanelSize.Value * 100f).ToString("0") + "% height");
            StaUi.Row(
                "Max Width",
                (_podPanelMaxWidth.Value * 100f).ToString("0") + "%");
            StaUi.Row("Margin", _podHmdMargin.Value.ToString("0.00"));
            GUILayout.BeginHorizontal();
            DrawPodPanelSizeButton(0.25f);
            DrawPodPanelSizeButton(0.30f);
            DrawPodPanelSizeButton(0.35f);
            DrawPodPanelSizeButton(0.40f);
            GUILayout.EndHorizontal();
            StaUi.Row(
                "Keep Game NV",
                _podKeepNightVision.Value.ToString());
            StaUi.Row(
                "Lock Cockpit FOV",
                _podLockCockpitFov.Value.ToString());
            StaUi.EndCard();

            if (_podNav != null)
            {
                StaUi.BeginCard("Waypoint");
                StaUi.Row(
                    "WPT",
                    _podNav.HasWaypoint
                        ? _podNav.WaypointLabel + " " +
                          _podNav.WaypointRange.ToString("0") + "m"
                        : "none");
                StaUi.EndCard();
            }
        }

        private void DrawPodLineModeButton(PodHudLineMode mode)
        {
            Color previous = GUI.backgroundColor;
            if (_podHudLineMode.Value == mode)
            {
                GUI.backgroundColor = new Color(0.25f, 0.75f, 0.4f);
            }

            if (GUILayout.Button(mode.ToString(), StaUi.Button))
            {
                SetPodTesterValue(_podHudLineMode, mode);
            }

            GUI.backgroundColor = previous;
        }

        private void DrawPodPanelSizeButton(float size)
        {
            Color previous = GUI.backgroundColor;
            if (Mathf.Abs(_podPanelSize.Value - size) < 0.001f)
            {
                GUI.backgroundColor = new Color(0.25f, 0.75f, 0.4f);
            }

            if (GUILayout.Button(
                    Mathf.RoundToInt(size * 100f) + "%",
                    StaUi.Button))
            {
                SetPodTesterValue(_podPanelSize, size);
            }

            GUI.backgroundColor = previous;
        }

        private void DrawPodColorPresetButton(PodHudColorPreset preset)
        {
            Color previous = GUI.backgroundColor;
            if (_podHudColorPreset.Value == preset)
            {
                GUI.backgroundColor = new Color(0.25f, 0.75f, 0.4f);
            }

            if (GUILayout.Button(preset.ToString(), StaUi.Button))
            {
                SetPodTesterValue(_podHudColorPreset, preset);
            }

            GUI.backgroundColor = previous;
        }

        private void DrawPodTdCursorButton(PodTdCursorStyle style)
        {
            Color previous = GUI.backgroundColor;
            if (_podTdCursorStyle.Value == style)
            {
                GUI.backgroundColor = new Color(0.25f, 0.75f, 0.4f);
            }

            if (GUILayout.Button(style.ToString(), StaUi.Button))
            {
                SetPodTesterValue(_podTdCursorStyle, style);
            }

            GUI.backgroundColor = previous;
        }

        private void DrawPodTesterToggle(
            string label,
            ConfigEntry<bool> entry)
        {
            DrawPodTesterGroupToggle(label, entry);
        }

        private void DrawPodTesterGroupToggle(
            string label,
            ConfigEntry<bool> entry)
        {
            if (entry == null)
            {
                return;
            }

            GUILayout.BeginHorizontal();
            bool updated = GUILayout.Toggle(
                entry.Value,
                string.Empty,
                GUILayout.Width(20f));
            GUILayout.Label(label, StaUi.Small);
            GUILayout.EndHorizontal();
            if (updated != entry.Value)
            {
                SetPodTesterValue(entry, updated);
            }
        }

        private void SetPodTesterValue<T>(
            ConfigEntry<T> entry,
            T value)
        {
            if (entry == null ||
                EqualityComparer<T>.Default.Equals(entry.Value, value))
            {
                return;
            }

            entry.Value = value;
            Config.Save();
        }

        private void ResetPodTesterView()
        {
            float baseFov = GetPodBaseFov();
            _podFovTarget = Mathf.Clamp(
                baseFov,
                GetPodMinimumFov(baseFov),
                baseFov);
            _podFovInitialized = true;
            _podTarget?.ReacquirePrimary();
            _podNav?.Reset();
            _podCamera?.Reset();
            RecordTesterLog("Targeting pod view reset (F11 tester).");
        }

        private void DrawTesterHudTab()
        {
            StaUi.BeginCard("HMD");
            DrawReportEntries(BuildHmdReportEntries());
            StaUi.EndCard();
        }

        private static bool CombatHudObjectActive(string fieldName)
        {
            try
            {
                CombatHUD hud = SceneSingleton<CombatHUD>.i;
                if (hud == null)
                {
                    return false;
                }

                FieldInfo field = typeof(CombatHUD).GetField(
                    fieldName,
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
                object value = field != null ? field.GetValue(hud) : null;
                GameObject gameObject = value as GameObject;
                if (gameObject == null && value is Component component)
                {
                    gameObject = component.gameObject;
                }

                return gameObject != null &&
                       gameObject.activeInHierarchy;
            }
            catch
            {
                return false;
            }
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

        private void DrawTesterFeedTab()
        {
            StaUi.BeginCard(
                "Feed / Zoom State",
                "Live values from UpdateFlir. This is the state that explains the zoom-out cost.");
            StaUi.Row("Vision", _currentMode.ToString());
            StaUi.Row("Overlay", _cockpitOverlay.Value.ToString());
            StaUi.Row(
                "AR Canopy",
                (IsArCanopyActive() ? "active" : "off") +
                "  HUD " +
                (IsArCanopyHudActive() ? "on" : "off"));
            StaUi.Row(
                "Performance mode",
                (_feedPerformanceMode == null || _feedPerformanceMode.Value)
                    ? "ON"
                    : "OFF");
            StaUi.Row(
                "Main / cockpit FOV",
                FovText(_mainCamera) + " / " + FovText(_cockpitCamera));
            StaUi.Row("Feed camera", _feedDiagCamera);
            StaUi.Row("Feed sensor FOV", _feedDiagSensorFov.ToString("0.0"));
            StaUi.Row(
                "FLIR camera FOV",
                _flirRig != null && _flirRig.Camera != null
                    ? _flirRig.Camera.fieldOfView.ToString("0.0")
                    : "none");
            StaUi.Row("Digital zoom", _zoom.ToString("0.00"));
            StaUi.Row("Effective zoom", _feedEffectiveZoom.ToString("0.00"));
            StaUi.Row(
                "Zoom FOV clamp",
                _zoomFovClamped ? "yes" : "no");
            StaUi.Row(
                "Link FLIR FOV",
                _linkFlirToCockpitFov != null && _linkFlirToCockpitFov.Value
                    ? "ON"
                    : "OFF");
            StaUi.Row(
                "HMD window",
                PixelText(_feedDiagHmdWidth, Screen.width) + " x " +
                PixelText(_feedDiagHmdHeight, Screen.height) +
                "  (" + _feedDiagHmdWidth.ToString("0.00") + " x " +
                _feedDiagHmdHeight.ToString("0.00") + ")");
            StaUi.Row(
                "Feed request",
                _feedDiagWidthPixels + " x " + _feedDiagHeightPixels);
            StaUi.Row(
                "FLIR RT actual",
                _flirRig != null && _flirRig.Texture != null
                    ? _flirRig.Texture.width + " x " +
                      _flirRig.Texture.height
                    : "none");
            StaUi.Row(
                "RT requested",
                _flirRig != null
                    ? _flirRig.RequestedWidth + " x " +
                      _flirRig.RequestedHeight
                    : "none");
            StaUi.Row(
                "Feed distance",
                _feedDiagDistance.ToString("0.00") + " m");
            StaUi.Row(
                "Quad window",
                _feedDiagQuadWidth.ToString("0.00") + " x " +
                _feedDiagQuadHeight.ToString("0.00"));
            StaUi.Row(
                "ZTest / queue",
                _feedDiagZTest.ToString("0") + " / " +
                _feedDiagRenderQueue);
            StaUi.Row(
                "Feed in cockpit / aperture",
                _feedDiagInCockpit + " / " + _feedDiagAperture);
            StaUi.Row(
                "Refresh now / rate",
                _feedDiagRefresh + " / " +
                _effectiveFeedRate.ToString("0") + " Hz");
            StaUi.Row(
                "Next refresh",
                Mathf.Max(0f, _nextFeedRender - Time.unscaledTime)
                    .ToString("0.000") + " s");
            StaUi.Row("Feed renders", _feedRenderCount.ToString());
            StaUi.Row(
                "Adaptive",
                _adaptiveScale.ToString("0.000") +
                "  target " +
                (_adaptiveTargetFps != null
                    ? _adaptiveTargetFps.Value.ToString("0")
                    : "?") +
                "  base " + _resolutionScale.ToString("0.000"));
            StaUi.Row("GC memory", (
                GC.GetTotalMemory(false) / (1024f * 1024f))
                .ToString("0.0") + " MB");
            if (_performance != null)
            {
                StaUi.Row(
                    "FPS / 1% / max",
                    _performance.Fps.ToString("0.0") + " / " +
                    _performance.OnePercentLowFps.ToString("0.0") +
                    " / " +
                    _performance.MaxMs.ToString("0.00") + " ms");
            }

            if (GUILayout.Button(
                    "Copy Feed Snapshot",
                    StaUi.Button,
                    GUILayout.Width(170f)))
            {
                GUIUtility.systemCopyBuffer = BuildFeedSnapshot();
                _testerConsoleStatus = "Feed snapshot copied.";
            }

            StaUi.EndCard();

            StaUi.BeginCard(
                "Camera FOV Override",
                "Forces the cockpit/main camera FOV for A/B testing. Release restores the live game FOV.");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < TesterZoomFovs.Length; i++)
            {
                float fov = TesterZoomFovs[i];
                if (GUILayout.Button(
                        fov.ToString("0") + "°",
                        StaUi.Button,
                        GUILayout.Width(58f)))
                {
                    SetTesterZoomFov(fov);
                    _testerConsoleStatus = "FOV override " + fov.ToString("0") + "°.";
                }
            }

            if (GUILayout.Button(
                    "Release",
                    StaUi.Button,
                    GUILayout.Width(78f)))
            {
                ReleaseTesterZoomFov();
                _testerConsoleStatus = "FOV override released.";
            }

            GUILayout.EndHorizontal();
            StaUi.Row(
                "Override",
                _testerZoomOverrideActive
                    ? _testerZoomOverrideFov.ToString("0.0") + "°"
                    : "off");
            StaUi.Row(
                "Zoom test",
                _testerZoomTestRunning
                    ? "running " + (_testerZoomTestIndex + 1) +
                      "/" + TesterZoomFovs.Length
                    : "idle");

            GUILayout.BeginHorizontal();
            GUI.enabled = !_testerZoomTestRunning;
            if (GUILayout.Button(
                    "Run FOV Matrix 20-120",
                    StaUi.PrimaryButton,
                    GUILayout.Width(190f)))
            {
                StartTesterZoomTest();
            }

            GUI.enabled = true;
            if (GUILayout.Button(
                    "Copy Last Report Path",
                    StaUi.Button,
                    GUILayout.Width(170f)))
            {
                if (!string.IsNullOrEmpty(_lastReportPath))
                {
                    GUIUtility.systemCopyBuffer = _lastReportPath;
                    _testerConsoleStatus = "Report path copied.";
                }
            }

            GUILayout.EndHorizontal();
            StaUi.EndCard();

            StaUi.BeginCard(
                "A/B Toggles",
                "These write config values. Use them to compare HMD, AR Canopy, adaptive resolution, and feed quality.");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "AR Canopy: " +
                    (_arCanopyEnabled != null && _arCanopyEnabled.Value
                        ? "ON"
                        : "OFF"),
                    StaUi.Button,
                    GUILayout.Width(150f)))
            {
                if (_arCanopyEnabled != null)
                {
                    _arCanopyEnabled.Value = !_arCanopyEnabled.Value;
                    _testerConsoleStatus = "AR Canopy " +
                        (_arCanopyEnabled.Value ? "on." : "off.");
                }
            }

            if (GUILayout.Button(
                    "AR HUD: " +
                    (_arCanopyHudOverlay != null &&
                     _arCanopyHudOverlay.Value
                        ? "ON"
                        : "OFF"),
                    StaUi.Button,
                    GUILayout.Width(130f)))
            {
                if (_arCanopyHudOverlay != null)
                {
                    _arCanopyHudOverlay.Value =
                        !_arCanopyHudOverlay.Value;
                }
            }

            if (GUILayout.Button(
                    "Adaptive: " +
                    (_adaptiveResolution != null &&
                     _adaptiveResolution.Value
                        ? "ON"
                        : "OFF"),
                    StaUi.Button,
                    GUILayout.Width(145f)))
            {
                if (_adaptiveResolution != null)
                {
                    _adaptiveResolution.Value =
                        !_adaptiveResolution.Value;
                }
            }

            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "Perf mode: " +
                    (_feedPerformanceMode == null ||
                     _feedPerformanceMode.Value
                        ? "ON"
                        : "OFF"),
                    StaUi.Button,
                    GUILayout.Width(150f)))
            {
                if (_feedPerformanceMode != null)
                {
                    _feedPerformanceMode.Value =
                        !_feedPerformanceMode.Value;
                }
            }

            if (GUILayout.Button(
                    "Link FOV: " +
                    (_linkFlirToCockpitFov != null &&
                     _linkFlirToCockpitFov.Value
                        ? "ON"
                        : "OFF"),
                    StaUi.Button,
                    GUILayout.Width(140f)))
            {
                if (_linkFlirToCockpitFov != null)
                {
                    _linkFlirToCockpitFov.Value =
                        !_linkFlirToCockpitFov.Value;
                }
            }

            if (GUILayout.Button(
                    "Overlay: " + _cockpitOverlay.Value,
                    StaUi.Button,
                    GUILayout.Width(190f)))
            {
                _cockpitOverlay.Value =
                    _cockpitOverlay.Value == CockpitOverlayMode.FullOverlay
                        ? CockpitOverlayMode.BehindPanel
                        : _cockpitOverlay.Value ==
                          CockpitOverlayMode.BehindPanel
                            ? CockpitOverlayMode.SeeThroughCanopy
                            : CockpitOverlayMode.FullOverlay;
            }

            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "Feed 15 Hz",
                    StaUi.Button,
                    GUILayout.Width(100f)))
            {
                _feedUpdateRate.Value = 15f;
            }

            if (GUILayout.Button(
                    "Feed 30 Hz",
                    StaUi.Button,
                    GUILayout.Width(100f)))
            {
                _feedUpdateRate.Value = 30f;
            }

            if (GUILayout.Button(
                    "Feed 60 Hz",
                    StaUi.Button,
                    GUILayout.Width(100f)))
            {
                _feedUpdateRate.Value = 60f;
            }

            if (GUILayout.Button(
                    "Reset FOV",
                    StaUi.Button,
                    GUILayout.Width(100f)))
            {
                ReleaseTesterZoomFov();
            }

            GUILayout.EndHorizontal();
            StaUi.EndCard();

            StaUi.BeginCard(
                "FLIR RT Allocations",
                "Destroy/create events in FlirCameraRig.EnsureTexture.");
            StaUi.Row(
                "Allocations",
                _flirRig != null
                    ? _flirRig.AllocationCount.ToString()
                    : "none");
            StaUi.Row(
                "Last allocation",
                _flirRig != null
                    ? _flirRig.LastAllocationWidth + " x " +
                      _flirRig.LastAllocationHeight + "  " +
                      _flirRig.LastAllocationMs.ToString("0.00") + " ms"
                    : "none");
            StaUi.Row(
                "Last release",
                _flirRig != null
                    ? _flirRig.LastReleaseWidth + " x " +
                      _flirRig.LastReleaseHeight
                    : "none");
            if (_flirRig != null &&
                _flirRig.Texture != null &&
                _flirRig.RequestedWidth > 0 &&
                _flirRig.RequestedHeight > 0)
            {
                StaUi.Row(
                    "Requested vs actual",
                    _flirRig.RequestedWidth + " x " +
                    _flirRig.RequestedHeight + "  ->  " +
                    _flirRig.Texture.width + " x " +
                    _flirRig.Texture.height);
            }

            StaUi.EndCard();

            StaUi.BeginCard(
                "Recent Spikes",
                "Last captured frames. The context includes FOV, feed RT, adaptive scale, and refresh state.");
            if (_performance == null || _performance.Spikes.Count == 0)
            {
                GUILayout.Label("No spikes captured.", StaUi.Small);
            }
            else
            {
                int first = Mathf.Max(0, _performance.Spikes.Count - 6);
                for (int i = first; i < _performance.Spikes.Count; i++)
                {
                    DrawTesterLogLine(_performance.Spikes[i]);
                }
            }

            StaUi.EndCard();
        }

        private static string FovText(Camera camera)
        {
            return camera != null ? camera.fieldOfView.ToString("0.0") : "none";
        }

        private static string PixelText(float fraction, int screenSize)
        {
            return Mathf.RoundToInt(fraction * screenSize).ToString();
        }

        private string BuildFeedSnapshot()
        {
            int rtWidth = _flirRig != null && _flirRig.Texture != null
                ? _flirRig.Texture.width
                : 0;
            int rtHeight = _flirRig != null && _flirRig.Texture != null
                ? _flirRig.Texture.height
                : 0;
            return
                "version=" + Version +
                " mode=" + _currentMode +
                " overlay=" + _cockpitOverlay.Value +
                " ar=" + IsArCanopyActive() +
                " arHud=" + IsArCanopyHudActive() +
                " perf=" + (_feedPerformanceMode == null ||
                            _feedPerformanceMode.Value) +
                " fovMain=" + FovText(_mainCamera) +
                " fovCockpit=" + FovText(_cockpitCamera) +
                " fovFeed=" + _feedDiagSensorFov.ToString("0.0") +
                " feedCam=" + _feedDiagCamera +
                " hmd=" + _feedDiagHmdWidth.ToString("0.00") + "x" +
                _feedDiagHmdHeight.ToString("0.00") +
                " feedReq=" + _feedDiagWidthPixels + "x" +
                _feedDiagHeightPixels +
                " feedRT=" + rtWidth + "x" + rtHeight +
                " rtAlloc=" + (_flirRig != null
                    ? _flirRig.AllocationCount
                    : 0) +
                " rtLast=" + (_flirRig != null
                    ? _flirRig.LastAllocationWidth + "x" +
                      _flirRig.LastAllocationHeight + "@" +
                      _flirRig.LastAllocationMs.ToString("0.00") + "ms"
                    : "none") +
                " adaptive=" + _adaptiveScale.ToString("0.000") +
                " rate=" + _effectiveFeedRate.ToString("0") +
                " refresh=" + _feedDiagRefresh +
                " distance=" + _feedDiagDistance.ToString("0.00") +
                " quad=" + _feedDiagQuadWidth.ToString("0.00") + "x" +
                _feedDiagQuadHeight.ToString("0.00") +
                " ztest=" + _feedDiagZTest.ToString("0") +
                " queue=" + _feedDiagRenderQueue;
        }

        private void SetTesterZoomFov(float fov)
        {
            if (!_testerZoomOverrideActive)
            {
                _testerZoomOriginalMainFov = _mainCamera != null
                    ? _mainCamera.fieldOfView
                    : 0f;
                _testerZoomOriginalCockpitFov = _cockpitCamera != null
                    ? _cockpitCamera.fieldOfView
                    : 0f;
            }

            _testerZoomOverrideActive = true;
            _testerZoomOverrideFov = Mathf.Clamp(fov, 5f, 140f);
            ApplyTesterCameraFovOverride();
        }

        private void ReleaseTesterZoomFov()
        {
            if (!_testerZoomOverrideActive)
            {
                return;
            }

            _testerZoomOverrideActive = false;
            if (_mainCamera != null && _testerZoomOriginalMainFov > 0.1f)
            {
                _mainCamera.fieldOfView = _testerZoomOriginalMainFov;
            }

            if (_cockpitCamera != null &&
                _cockpitCamera != _mainCamera &&
                _testerZoomOriginalCockpitFov > 0.1f)
            {
                _cockpitCamera.fieldOfView = _testerZoomOriginalCockpitFov;
            }
        }

        private void ApplyTesterCameraFovOverride()
        {
            if (!_testerZoomOverrideActive)
            {
                return;
            }

            if (_mainCamera != null)
            {
                _mainCamera.fieldOfView = _testerZoomOverrideFov;
            }

            if (_cockpitCamera != null &&
                _cockpitCamera != _mainCamera)
            {
                _cockpitCamera.fieldOfView = _testerZoomOverrideFov;
            }
        }

        private void StartTesterZoomTest()
        {
            if (_testerZoomTestRunning)
            {
                return;
            }

            if (!_sessionActive ||
                _profileAircraft == null ||
                _mainCamera == null)
            {
                _testerConsoleStatus =
                    "Enter a cockpit and enable FLIR before running the zoom test.";
                return;
            }

            SetTesterZoomFov(TesterZoomFovs[0]);
            _testerZoomTestRunning = true;
            _testerZoomTestIndex = 0;
            _testerZoomTestPhase = 0;
            _testerZoomTestNextTime =
                Time.unscaledTime + TesterZoomSettleSeconds;
            _testerZoomReport.Clear();
            _testerZoomReport.AppendLine(
                "# See-Through Airframe zoom test");
            _testerZoomReport.AppendLine();
            _testerZoomReport.AppendLine(
                "- Version: " + Version);
            _testerZoomReport.AppendLine(
                "- Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            _testerZoomReport.AppendLine(
                "- Screen: " + Screen.width + "x" + Screen.height);
            _testerZoomReport.AppendLine(
                "- Aircraft: " + StressSafeAircraftName());
            _testerZoomReport.AppendLine(
                "- Mode: " + _currentMode +
                ", overlay: " + _cockpitOverlay.Value +
                ", AR: " + IsArCanopyActive() +
                ", feed mode: " +
                (_feedPerformanceMode == null ||
                 _feedPerformanceMode.Value ? "performance" : "quality"));
            _testerZoomReport.AppendLine(
                "- Settle: " + TesterZoomSettleSeconds.ToString("0.0") +
                " s, block: " + TesterZoomBlockSeconds.ToString("0.0") +
                " s");
            _testerZoomReport.AppendLine();
            _testerZoomReport.AppendLine(
                "| FOV | Avg FPS | 1% | 0.1% | Max ms | Spikes | GC 0/1/2 | Feed RT | HMD px | Scale | Feed FOV |");
            _testerZoomReport.AppendLine(
                "|---|---:|---:|---:|---:|---:|---|---:|---|---:|---:|");

            SetTesterConsoleOpen(false);
            RecordTesterLog(
                "ZOOM TEST: started FOV " +
                TesterZoomFovs[0].ToString("0") + "-" +
                TesterZoomFovs[TesterZoomFovs.Length - 1].ToString("0") +
                ".");
            _testerConsoleStatus = "Zoom test started.";
        }

        private string StressSafeAircraftName()
        {
            if (_profileAircraft == null)
            {
                return "none";
            }

            return _profileAircraft.definition != null
                ? _profileAircraft.definition.unitName
                : _profileAircraft.unitName;
        }

        private void UpdateTesterZoomTest()
        {
            if (!_testerZoomTestRunning)
            {
                return;
            }

            if (!_sessionActive || _profileAircraft == null)
            {
                AbortTesterZoomTest("session ended");
                return;
            }

            if (_testerConsoleOpen || Cursor.visible)
            {
                return;
            }

            if (Time.unscaledTime < _testerZoomTestNextTime)
            {
                return;
            }

            if (_testerZoomTestPhase == 0)
            {
                _testerZoomFrames.Clear();
                _testerZoomTestGc0 = GC.CollectionCount(0);
                _testerZoomTestGc1 = GC.CollectionCount(1);
                _testerZoomTestGc2 = GC.CollectionCount(2);
                _testerZoomTestPhase = 1;
                _testerZoomTestNextTime =
                    Time.unscaledTime + TesterZoomBlockSeconds;
                return;
            }

            _testerZoomFrames.Add(
                Mathf.Max(0f, Time.unscaledDeltaTime * 1000f));
            if (Time.unscaledTime < _testerZoomTestNextTime)
            {
                return;
            }

            RecordTesterZoomBlock(TesterZoomFovs[_testerZoomTestIndex]);
            _testerZoomTestIndex++;
            if (_testerZoomTestIndex >= TesterZoomFovs.Length)
            {
                FinishTesterZoomTest();
                return;
            }

            SetTesterZoomFov(TesterZoomFovs[_testerZoomTestIndex]);
            _testerZoomTestPhase = 0;
            _testerZoomTestNextTime =
                Time.unscaledTime + TesterZoomSettleSeconds;
        }

        private void RecordTesterZoomBlock(float fov)
        {
            int count = _testerZoomFrames.Count;
            if (count <= 0)
            {
                return;
            }

            float sum = 0f;
            float max = 0f;
            int spikes = 0;
            for (int i = 0; i < count; i++)
            {
                float ms = _testerZoomFrames[i];
                sum += ms;
                if (ms > max) max = ms;
                if (ms >= 20f) spikes++;
            }

            List<float> sorted = new List<float>(_testerZoomFrames);
            sorted.Sort();
            int low1Count = Mathf.Max(1, count / 100);
            int low01Count = Mathf.Max(1, count / 1000);
            float low1Sum = 0f;
            float low01Sum = 0f;
            for (int i = count - low1Count; i < count; i++)
            {
                low1Sum += sorted[i];
            }

            for (int i = count - low01Count; i < count; i++)
            {
                low01Sum += sorted[i];
            }

            float averageMs = sum / count;
            float low1Ms = low1Sum / low1Count;
            float low01Ms = low01Sum / low01Count;
            float low1Fps = low1Ms > 0.0001f ? 1000f / low1Ms : 0f;
            float low01Fps = low01Ms > 0.0001f ? 1000f / low01Ms : 0f;
            int gc0 = GC.CollectionCount(0) - _testerZoomTestGc0;
            int gc1 = GC.CollectionCount(1) - _testerZoomTestGc1;
            int gc2 = GC.CollectionCount(2) - _testerZoomTestGc2;
            string feedRt = _flirRig != null && _flirRig.Texture != null
                ? _flirRig.Texture.width + "x" +
                  _flirRig.Texture.height
                : "none";
            int hmdWidth = Mathf.RoundToInt(
                _feedDiagHmdWidth * Screen.width);
            int hmdHeight = Mathf.RoundToInt(
                _feedDiagHmdHeight * Screen.height);

            _testerZoomReport.Append("| ")
                .Append(fov.ToString("0"))
                .Append(" | ")
                .Append((averageMs > 0.0001f
                    ? 1000f / averageMs
                    : 0f).ToString("0.0"))
                .Append(" | ")
                .Append(low1Fps.ToString("0.0"))
                .Append(" | ")
                .Append(low01Fps.ToString("0.0"))
                .Append(" | ")
                .Append(max.ToString("0.00"))
                .Append(" | ")
                .Append(spikes)
                .Append(" | ")
                .Append(gc0).Append("/").Append(gc1).Append("/").Append(gc2)
                .Append(" | ")
                .Append(feedRt)
                .Append(" | ")
                .Append(hmdWidth).Append("x").Append(hmdHeight)
                .Append(" | ")
                .Append(_adaptiveScale.ToString("0.000"))
                .Append(" | ")
                .Append(_feedDiagSensorFov.ToString("0.0"))
                .AppendLine(" |");

            RecordTesterLog(
                "ZOOM TEST " + fov.ToString("0") +
                ": fps=" + (averageMs > 0.0001f
                    ? (1000f / averageMs).ToString("0.0")
                    : "0") +
                " 1%=" + low1Fps.ToString("0.0") +
                " 0.1%=" + low01Fps.ToString("0.0") +
                " max=" + max.ToString("0.00") +
                " spikes=" + spikes +
                " gc=" + gc0 + "/" + gc1 + "/" + gc2 +
                " rt=" + feedRt +
                " scale=" + _adaptiveScale.ToString("0.000"));
        }

        private void FinishTesterZoomTest()
        {
            _testerZoomTestRunning = false;
            _testerZoomTestPhase = 0;
            ReleaseTesterZoomFov();
            string directory = Path.Combine(
                Paths.PluginPath,
                "SeeThroughAirframe",
                "Reports");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(
                directory,
                "zoom-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") +
                ".md");
            File.WriteAllText(path, _testerZoomReport.ToString());
            _lastReportPath = path;
            _testerConsoleStatus = "Zoom report: " + path;
            RecordTesterLog("ZOOM TEST: report " + path);
        }

        private void AbortTesterZoomTest(string reason)
        {
            if (!_testerZoomTestRunning)
            {
                return;
            }

            _testerZoomTestRunning = false;
            _testerZoomTestPhase = 0;
            ReleaseTesterZoomFov();
            RecordTesterLog("ZOOM TEST: aborted (" + reason + ").");
            _testerConsoleStatus = "Zoom test aborted: " + reason;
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

            if (_flirMetering != null && _flirMetering.MeterTexture != null)
            {
                StaUi.Row(
                    "Meter RT",
                    _flirMetering.MeterTexture.width + "x" +
                    _flirMetering.MeterTexture.height);
            }

            StaUi.Row("Adaptive scale", _adaptiveScale.ToString("0.000"));
            StaUi.Row("Resolution scale", _resolutionScale.ToString("0.000"));
            StaUi.Row("FLIR gain", _flirGain.Value.ToString("0.00"));
            StaUi.Row("Fast feed path", _hmdFastFeedActive ? "active" : "inactive");
            StaUi.Row("Startup", _startupEffectActive
                ? _activeStartupEffect + " " +
                  Mathf.Clamp01(_startupProgress).ToString("0.00")
                : "inactive");
            StaUi.Row("Splash", _startupSplashTexture != null
                ? "loaded  alpha=" + _startupSplashAlpha.ToString("0.00") +
                  "  opacity=" + _startupSplashOpacity.Value.ToString("0.00")
                : (_startupSplashLoadAttempted ? "missing" : "idle"));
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
                    " sensorDistortion=" + (_sensorEffects != null && _sensorEffects.DistortionActive) +
                    " deadPixels=" + (_sensorEffects != null && _sensorEffects.DeadPixelsActive);
                _testerConsoleStatus = "Render state copied.";
            }

            GUILayout.EndHorizontal();
            StaUi.EndCard();
        }

        private void DrawTesterIsolationTab()
        {
            StaUi.BeginCard("Own Aircraft Isolation", "Hidden renderers and weapons");
            StaUi.Row("Active", (_isolation != null && _isolation.IsActive).ToString());
            StaUi.Row("Aircraft", _isolation != null && _isolation.Aircraft != null
                ? _isolation.Aircraft.name
                : "none");
            StaUi.Row("Moved", (_isolation != null ? _isolation.MovedCount : 0).ToString());
            StaUi.Row("Hidden", (_isolation != null ? _isolation.HiddenCount : 0).ToString());
            StaUi.Row("Hide weapons", _hideOwnWeapons.Value.ToString());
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
            StaUi.BeginCard("Report", "Schema 2 diagnostics");
            StaUi.Row("Last report", string.IsNullOrEmpty(_lastReportPath)
                ? "none"
                : _lastReportPath);
            StaUi.Row("Folder", Path.Combine(
                Paths.PluginPath,
                "SeeThroughAirframe",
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
            builder.Append("See-Through Airframe ").Append(BuildLabel).Append('\n');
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

            if (_outlineTracker != null)
            {
                builder.Append("Targets: ")
                    .Append(_outlineTracker.ActiveCount)
                    .Append('\n');
            }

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
                case "Targets":
                    return "Target candidates, distance, and on-screen state.";
                case "FLIR / AE":
                    return "Auto exposure settings, state, and recent trace.";
                case "Turrets":
                    return "Turret gimbal and plan-view diagnostics.";
                case "HUD":
                    return "HMD geometry and feed configuration.";
                case "Performance":
                    return "Frame time, 1% low, subsystem timings, and spike capture.";
                case "Feed / Zoom":
                    return "Camera FOVs, HMD/AR feed geometry, RT allocations, adaptive scale, and zoom tests.";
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

        private void ToggleTesterConsole()
        {
            SetTesterConsoleOpen(!_testerConsoleOpen);
        }

        private void SetTesterConsoleOpen(bool open)
        {
            if (_testerConsoleOpen == open)
            {
                return;
            }

            _testerConsoleOpen = open;
            if (open)
            {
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
            }
            else if (_testerConsoleCursorSaved)
            {
                Cursor.visible = _testerPrevCursorVisible;
                Cursor.lockState = _testerPrevCursorLock;
                _testerConsoleCursorSaved = false;
            }

            if (!open)
            {
                SaveTesterConsoleRect();
            }
        }


        private void DrawAutoExposureDebug()
        {
            if (!_autoExposureDebug.Value ||
                !_sessionActive ||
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

        private void DrawStartupSplash()
        {
            if (_startupSplashAlpha <= 0.001f ||
                _startupSplashEnabled == null ||
                !_startupSplashEnabled.Value ||
                !_sessionActive ||
                _targetingPodActive)
            {
                return;
            }

            EnsureStartupSplashTexture();
            if (_startupSplashTexture == null)
            {
                return;
            }

            if (!TryGetActiveDisplayRect(out Rect displayRect, out _))
            {
                return;
            }

            float size = Mathf.Min(displayRect.width, displayRect.height) *
                         Mathf.Clamp(_startupSplashScale.Value, 0.2f, 0.95f);
            if (size < 8f)
            {
                return;
            }

            Rect rect = new Rect(
                displayRect.center.x - size * 0.5f,
                displayRect.center.y - size * 0.5f,
                size,
                size);
            GUI.depth = -950;
            GUI.color = new Color(
                1f,
                1f,
                1f,
                Mathf.Clamp01(
                    _startupSplashAlpha *
                    (_startupSplashOpacity != null
                        ? _startupSplashOpacity.Value
                        : 0.8f)));
            GUI.DrawTexture(
                rect,
                _startupSplashTexture,
                ScaleMode.ScaleToFit,
                true);
            GUI.color = Color.white;
        }

        private void EnsureStartupSplashTexture()
        {
            if (_startupSplashTexture != null ||
                _startupSplashLoadAttempted)
            {
                return;
            }

            _startupSplashLoadAttempted = true;
            try
            {
                string directory = Path.GetDirectoryName(
                    Assembly.GetExecutingAssembly().Location);
                string path = Path.Combine(directory, "Oculus.png");
                if (!File.Exists(path))
                {
                    Logger.LogWarning(
                        "Startup splash image was not found at " + path);
                    return;
                }

                byte[] bytes = File.ReadAllBytes(path);
                Texture2D texture = new Texture2D(
                    2,
                    2,
                    TextureFormat.RGBA32,
                    false);
                if (!texture.LoadImage(bytes))
                {
                    UnityEngine.Object.Destroy(texture);
                    Logger.LogWarning(
                        "Startup splash image could not be decoded: " + path);
                    return;
                }

                texture.name = "STA Startup Splash";
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                _startupSplashTexture = texture;
            }
            catch (Exception exception)
            {
                Logger.LogWarning(
                    "Startup splash load failed: " + exception.Message);
            }
        }

        private void OnGUI()
        {
            DrawOds();
            DrawPodHud();
            DrawTurretPlanView();
            DrawZoomHud();
            DrawTurretTextOverlay();
            DrawAutoExposureDebug();
            DrawStartupSplash();
            DrawReferenceHud();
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

            GUI.depth = -1000;
            GUI.color = new Color(0.015f, 0.06f, 0.045f, 0.82f * alpha);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);

            GUI.color = new Color(0.08f, 1f, 0.22f, alpha);
            GUI.DrawTexture(
                new Rect(bar.x, bar.y + bar.height - 2f, bar.width, 2f),
                Texture2D.whiteTexture);

            GUI.color = new Color(0.78f, 1f, 0.84f, alpha);
            GUI.Label(bar, _notificationText, _notificationStyle);
            GUI.color = Color.white;
        }

        private void OnDestroy()
        {
            _colorPreset.SettingChanged -= OnColorPresetChanged;
            _standardClarityPreset.SettingChanged -= OnStandardClarityChanged;
            _flirColor.SettingChanged -= OnColorSettingChanged;
            _hmdFrameColor.SettingChanged -= OnColorSettingChanged;
            _targetColor.SettingChanged -= OnColorSettingChanged;
            _targetContourColor.SettingChanged -= OnColorSettingChanged;
            _turretGimbalPrimaryColor.SettingChanged -= OnColorSettingChanged;
            _turretGimbalSecondaryColor.SettingChanged -= OnColorSettingChanged;
            _turretGimbalTextColor.SettingChanged -= OnColorSettingChanged;
            _turretGimbalPixelTextColor.SettingChanged -= OnColorSettingChanged;
            _zoomHudColor.SettingChanged -= OnColorSettingChanged;
            _uiAccentColor.SettingChanged -= OnColorSettingChanged;
            _uiTextColor.SettingChanged -= OnColorSettingChanged;
            _uiWindowColor.SettingChanged -= OnColorSettingChanged;
            _uiFieldColor.SettingChanged -= OnColorSettingChanged;
            _uiSliderTrackColor.SettingChanged -= OnColorSettingChanged;
            _uiSliderThumbColor.SettingChanged -= OnColorSettingChanged;
            _hmdHorizontalFov.SettingChanged -= OnHmdHorizontalFovChanged;
            _hmdVerticalFov.SettingChanged -= OnHmdVerticalFovChanged;
            _hmdAspectLock.SettingChanged -= OnHmdAspectLockChanged;
            _windowWidthPixels.SettingChanged -= OnHmdResolutionChanged;
            _windowHeightPixels.SettingChanged -= OnHmdResolutionChanged;
            _podHudColorPreset.SettingChanged -= OnPodHudColorPresetChanged;
            _podHudColor.SettingChanged -= OnPodHudColorSettingChanged;
            _podHudBoxColor.SettingChanged -= OnPodHudColorSettingChanged;
            _cockpitOverlay.SettingChanged -= OnCockpitOverlaySettingChanged;
            Config.ConfigReloaded -= OnConfigReloaded;
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;

            StopFlirSession();
            _thermalEffectMask?.Dispose();
            _thermalEffectMask = null;
            _flirMetering?.Dispose();
            _flirMetering = null;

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

            if (_gimbalFontAtlas != null)
            {
                UnityEngine.Object.Destroy(_gimbalFontAtlas);
                _gimbalFontAtlas = null;
            }

            if (_pixelFontAtlas != null)
            {
                UnityEngine.Object.Destroy(_pixelFontAtlas);
                _pixelFontAtlas = null;
            }

            if (_startupSplashTexture != null)
            {
                UnityEngine.Object.Destroy(_startupSplashTexture);
                _startupSplashTexture = null;
            }

            if (_limitsWarningTexture != null)
            {
                UnityEngine.Object.Destroy(_limitsWarningTexture);
                _limitsWarningTexture = null;
            }

            if (_limitsWarningLeftTexture != null)
            {
                UnityEngine.Object.Destroy(_limitsWarningLeftTexture);
                _limitsWarningLeftTexture = null;
            }

            if (_limitsWarningRightTexture != null)
            {
                UnityEngine.Object.Destroy(_limitsWarningRightTexture);
                _limitsWarningRightTexture = null;
            }

            if (_targetMask != null)
            {
                _targetMask.Dispose();
                _targetMask = null;
            }

            if (_feedQuad != null)
            {
                _feedQuad.Dispose();
                _feedQuad = null;
            }

            if (_canopyDeadPixels != null)
            {
                _canopyDeadPixels.Dispose();
                _canopyDeadPixels = null;
            }

            if (_podHud != null)
            {
                _podHud.Dispose();
                _podHud = null;
            }

            if (_ods != null)
            {
                _ods.Dispose();
                _ods = null;
            }

            if (_podGameHud != null)
            {
                _podGameHud.Dispose();
                _podGameHud = null;
            }

            if (_coffinHud != null)
            {
                _coffinHud.Dispose();
                _coffinHud = null;
            }

            if (_referenceHud != null)
            {
                _referenceHud.Dispose();
                _referenceHud = null;
            }

            if (_referenceHudSuppression != null)
            {
                _referenceHudSuppression.Dispose();
                _referenceHudSuppression = null;
            }

            if (_startupSfx != null)
            {
                _startupSfx.Dispose();
                _startupSfx = null;
            }

            _hudContacts = null;
            _coffinHitmarkers = null;
            _coffinNotches = null;

            if (_flirRig != null)
            {
                _flirRig.Dispose();
                _flirRig = null;
            }

            if (_bundle != null)
            {
                _bundle.Unload(false);
                _bundle = null;
            }
        }
    }
}
