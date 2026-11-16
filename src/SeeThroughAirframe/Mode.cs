using UnityEngine;

namespace SeeThroughAirframe
{
    public enum SeeThroughMode
    {
        Off = 0,
        FLIR = 1,
        CCTV = 2,
        LightAmp = 3
    }

    public enum CoffinGunSightMode
    {
        GameSetting = 0,
        Lead = 1,
        Trail = 2
    }

    public enum CoffinPipShape
    {
        Dot = 0,
        Ring = 1,
        Cross = 2,
        Gate = 3,
        Chevron = 4,
        Diamond = 5,
        CircleDot = 6,
        Square = 7,
        Triangle = 8,
        Tee = 9,
        HL = 10,
        Bracket = 11,
        Asterisk = 12,
        DoubleRing = 13,
        DashedRing = 14
    }

    public enum CoffinApertureDistanceMode
    {
        Automatic = 0,
        Manual = 1
    }

    public enum FlirPolarity
    {
        WhiteHot = 0,
        BlackHot = 1
    }

    public enum TargetOutlineStyle
    {
        CornerBrackets = 0,
        Box = 1,
        Crosshair = 2,
        Circle = 3,
        Diamond = 4,
        Chevron = 5,
        Dot = 6,
        CustomTexture = 7,
        Contour = 8
    }

    public enum CockpitOverlayMode
    {
        BehindPanel = 0,
        SeeThroughCanopy = 1,
        FullOverlay = 2
    }

    public enum FlirFilterMode
    {
        Point = 0,
        Bilinear = 1
    }

    public enum GimbalTextStyle
    {
        Smooth = 0,
        Pixelated = 1
    }

    public enum StartupEffect
    {
        Fade = 0,
        PixelFade = 1,
        Instant = 2,
        FadeAndPixel = 3,
        Flicker = 4,
        Scanline = 5,
        Iris = 6,
        Wipe = 7,
        Glitch = 8,
        CRT = 9,
        Blinds = 10,
        StaticNoise = 11,
        RadialSweep = 12,
        // Reserved legacy values. Hidden from the picker; normalized at runtime.
        SpiralReveal = 13,
        MosaicDissolve = 14,
        ScanSweep = 15,
        Hologram = 16,
        BlockWipe = 17,
        FlickerPixel = 18,
        BlindsStatic = 19,
        ScanlinePixel = 20
    }

    public static class StartupEffectCatalog
    {
        public static readonly StartupEffect[] Visible =
        {
            StartupEffect.Fade,
            StartupEffect.PixelFade,
            StartupEffect.Instant,
            StartupEffect.FadeAndPixel,
            StartupEffect.Flicker,
            StartupEffect.Scanline,
            StartupEffect.Iris,
            StartupEffect.Wipe,
            StartupEffect.Glitch,
            StartupEffect.CRT,
            StartupEffect.Blinds,
            StartupEffect.StaticNoise,
            StartupEffect.RadialSweep,
            StartupEffect.Hologram,
            StartupEffect.FlickerPixel,
            StartupEffect.BlindsStatic,
            StartupEffect.ScanlinePixel
        };

        public static bool IsVisible(StartupEffect effect)
        {
            for (int i = 0; i < Visible.Length; i++)
            {
                if (Visible[i] == effect)
                {
                    return true;
                }
            }

            return false;
        }

        public static StartupEffect Normalize(StartupEffect effect)
        {
            switch (effect)
            {
                case StartupEffect.SpiralReveal:
                case StartupEffect.BlockWipe:
                    return StartupEffect.FadeAndPixel;
                case StartupEffect.MosaicDissolve:
                    return StartupEffect.BlindsStatic;
                case StartupEffect.ScanSweep:
                    return StartupEffect.ScanlinePixel;
                default:
                    return effect;
            }
        }

        public static int ShaderMode(StartupEffect effect)
        {
            switch (effect)
            {
                case StartupEffect.FlickerPixel:
                    return (int)StartupEffect.PixelFade + 1;
                case StartupEffect.ScanlinePixel:
                    return (int)StartupEffect.Scanline + 1;
                case StartupEffect.BlindsStatic:
                    return (int)StartupEffect.BlindsStatic + 1;
                default:
                    return (int)effect + 1;
            }
        }

        public static string DisplayName(StartupEffect effect)
        {
            switch (effect)
            {
                case StartupEffect.PixelFade:
                    return "PixelStart";
                case StartupEffect.StaticNoise:
                    return "Static";
                case StartupEffect.FlickerPixel:
                    return "Flicker Pixel";
                case StartupEffect.BlindsStatic:
                    return "Blinds Static";
                case StartupEffect.ScanlinePixel:
                    return "Scanline Pixel";
                default:
                    return effect.ToString();
            }
        }
    }

    public enum StartupDirection
    {
        TopToBottom = 0,
        BottomToTop = 1,
        LeftToRight = 2,
        RightToLeft = 3,
        CenterOut = 4,
        EdgesIn = 5
    }

    public enum LimitsWarningPosition
    {
        AboveCrosshair = 0,
        GimbalBoxes = 1,
        BottomCenter = 2
    }

    public enum TargetContourScope
    {
        Off = 0,
        TargetList = 1,
        AllKnown = 2,
        SelectedTarget = 3
    }

    public enum PodSubmode
    {
        Information = 0,
        Declutter = 1
    }

    public enum PodTrackMode
    {
        None = 0,
        Point = 1,
        Area = 2,
        Inertial = 3,
        LaserSpot = 4,
        LaserSearch = 5
    }

    public enum PodUnits
    {
        Imperial = 0,
        Metric = 1
    }

    public enum PodHudFontStyle
    {
        Smooth = 0,
        Pixelated = 1
    }

    public enum PodHudBoxStyle
    {
        Off = 0,
        Text = 1,
        GroupPanels = 2
    }

    public enum PodHudLineMode
    {
        Essential = 0,
        All = 1,
        None = 2
    }

    public enum PodHmdPlacement
    {
        TopLeft = 0,
        TopRight = 1,
        BottomLeft = 2,
        BottomRight = 3,
        Center = 4
    }

    public enum PodTdCursorStyle
    {
        Marker = 0,
        Diamond = 1,
        Circle = 2,
        Bracket = 3,
        Chevron = 4,
        Crosshair = 5,
        Designator = 6
    }

    public enum OdsSide
    {
        Left = 0,
        Right = 1,
        Auto = 2
    }

    public enum OdsVerticalPlacement
    {
        Top = 0,
        Middle = 1,
        Bottom = 2
    }

    public struct OdsNotchCue
    {
        public Vector3 Direction;
        public Color Color;
        public float Distance;
    }

    public enum PodHudColorPreset
    {
        Green = 0,
        Amber = 1,
        White = 2,
        Cyan = 3,
        Blue = 4,
        Red = 5,
        Custom = 6
    }

    public enum DualGunnerLayout
    {
        SeparateLimitRows = 0,
        PerGunnerBoxes = 1,
        PerGunnerGauges = 2
    }

    public enum ColorPreset
    {
        Custom = 0,
        Green = 1,
        Orange = 2,
        Blue = 3,
        White = 4,
        Cyan = 5,
        Amber = 6,
        Red = 7,
        Magenta = 8,
        Violet = 9,
        Lime = 10,
        Ice = 11,
        Gold = 12,
        Teal = 13,
        Rose = 14,
        Monochrome = 15
    }

    public enum StartupCurve
    {
        Linear = 0,
        Smooth = 1,
        EaseIn = 2,
        EaseOut = 3,
        Exponential = 4,
        EaseInOut = 5,
        Bounce = 6,
        Elastic = 7
    }

    public enum StartupReplayMode
    {
        EveryEntry = 0,
        FirstEntryOnly = 1
    }

    public enum StartupState
    {
        RestoreLast = 0,
        AlwaysOff = 1,
        AlwaysFlir = 2
    }

    public enum LowLightMode
    {
        Off = 0,
        Auto = 1,
        On = 2
    }

    public enum ZoomCurve
    {
        Linear = 0,
        Exponential = 1,
        Smooth = 2
    }

    public enum ZoomHudCorner
    {
        TopLeft = 0,
        TopRight = 1,
        BottomLeft = 2,
        BottomRight = 3,
        TopCenter = 4,
        MiddleLeft = 5,
        MiddleRight = 6,
        BottomCenter = 7,
        Center = 8
    }

    public enum ZoomHudFormat
    {
        Multiplier = 0,
        Fov = 1,
        Both = 2
    }

    public enum ZoomHudStyle
    {
        Text = 0,
        CompactScale = 1,
        FullScale = 2
    }

    public enum HotasAction
    {
        ToggleFlir = 0,
        ZoomIn = 1,
        ZoomOut = 2,
        ResetColors = 3,
        CrosshairEditor = 4,
        ReloadPng = 5,
        ZoomReset = 6,
        PresetDay = 7,
        PresetNight = 8,
        PresetAuto = 9
    }

    public enum HotasElementKind
    {
        None = 0,
        Button = 1,
        Hat = 2,
        DirectionalPad = 3,
        Axis = 4,
        Axis2D = 5
    }

    public enum HotasDirection
    {
        Up = 0,
        Down = 1,
        Left = 2,
        Right = 3,
        UpLeft = 4,
        UpRight = 5,
        DownLeft = 6,
        DownRight = 7
    }

    public enum TargetMarkingMode
    {
        AllEnemyCategories = 0,
        EnemyAircraftGroundShips = 1,
        ExplicitTargetsOnly = 2
    }

    public enum TargetScaleMode
    {
        WorldSize = 0,
        ScreenSize = 1,
        Hybrid = 2
    }

    public enum AutoToneMode
    {
        RuntimeBlend = 0,
        PresetSwitching = 1,
        LowLightExposureOnly = 2
    }

    public enum AutoExposureMetering
    {
        Feed = 0,
        Ambient = 1
    }

    public enum AutoExposureMeteringRegion
    {
        FullFrame = 0,
        Center50 = 1,
        Spot25 = 2
    }

    public enum AutoExposureBlackSkyMode
    {
        Trim = 0,
        Include = 1,
        PolarityAware = 2
    }

    public enum MenuAnimationEffect
    {
        Instant = 0,
        Fade = 1,
        FadeAndPixel = 2,
        Slide = 3,
        Scale = 4,
        Flicker = 5
    }

    public enum MenuSlideDirection
    {
        Top = 0,
        Bottom = 1,
        Left = 2,
        Right = 3
    }

    public enum PixelRevealPattern
    {
        Random = 0,
        Scanline = 1,
        Radial = 2
    }

    public enum GimbalDisplayStyle
    {
        Gauges = 0,
        PlanView = 1,
        Both = 2
    }

    public enum StandardClarityPreset
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    public enum DeadPixelStyle
    {
        Block = 0,
        Speckle = 1,
        Cross = 2
    }

    public static class ModeNames
    {
        public static string DisplayName(SeeThroughMode mode)
        {
            switch (mode)
            {
                case SeeThroughMode.FLIR:
                    return "FLIR";
                case SeeThroughMode.CCTV:
                    return "CCTV";
                case SeeThroughMode.LightAmp:
                    return "LIGHT AMP";
                default:
                    return "OFF";
            }
        }

        public static string Notification(SeeThroughMode mode)
        {
            return "VISION MODE: " + DisplayName(mode);
        }

        public static SeeThroughMode Next(SeeThroughMode mode)
        {
            switch (mode)
            {
                case SeeThroughMode.Off:
                    return SeeThroughMode.FLIR;
                case SeeThroughMode.FLIR:
                    return SeeThroughMode.CCTV;
                case SeeThroughMode.CCTV:
                    return SeeThroughMode.LightAmp;
                default:
                    return SeeThroughMode.Off;
            }
        }

        public static SeeThroughMode Parse(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return SeeThroughMode.Off;
            }

            switch (value.Trim().ToLowerInvariant())
            {
                case "flir":
                case "smart":
                    return SeeThroughMode.FLIR;
                case "cctv":
                case "camera":
                    return SeeThroughMode.CCTV;
                case "lightamp":
                case "light amp":
                case "lightamplify":
                case "nightvision":
                case "night vision":
                case "nv":
                    return SeeThroughMode.LightAmp;
                case "transparent":
                case "invisible":
                case "off":
                case "none":
                    return SeeThroughMode.Off;
                default:
                    return SeeThroughMode.Off;
            }
        }
    }
}
