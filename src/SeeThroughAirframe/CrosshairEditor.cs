using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using NuclearOption.MissionEditorScripts;
using UnityEngine;

namespace SeeThroughAirframe
{
    public enum CrosshairShapeType
    {
        Circle = 0,
        Box = 1,
        Diamond = 2,
        Cross = 3,
        Dot = 4,
        Chevron = 5,
        Line = 6,
        Png = 7,
        Contour = 8,
        RoundedBox = 9,
        Square = 10,
        Rectangle = 11,
        Triangle = 12,
        Hexagon = 13,
        Octagon = 14,
        Ring = 15,
        DoubleRing = 16,
        CornerBrackets = 17,
        Bracket = 18,
        TargetBox = 19,
        CrossTicks = 20,
        MilDot = 21,
        Arc = 22,
        Star = 23,
        Horseshoe = 24,
        Post = 25,
        DashedCircle = 26,
        DashedBox = 27,
        XCross = 28,
        DoubleChevron = 29,
        Caret = 30,
        Quadrant = 31
    }

    [Serializable]
    public sealed class CrosshairShape
    {
        public int Type = (int)CrosshairShapeType.Cross;
        public bool Enabled = true;
        public float Size = 0.65f;
        public float Width;
        public float Height;
        public float Border = 0.06f;
        public float CornerRadius;
        public int DashCount = 12;
        public float Gap = 0.18f;
        public float OffsetX = 0f;
        public float OffsetY = 0f;
        public float Rotation = 0f;
        public Color Color = Color.white;
        public string PngPath = string.Empty;
    }

    [Serializable]
    public sealed class CrosshairPreset
    {
        public string Name = "Default";
        public bool UseTargetColor = true;
        public float TargetScale = 1f;
        [SerializeField]
        public List<CrosshairShape> Shapes = new List<CrosshairShape>();
    }

    internal sealed class CrosshairEditor
    {
        private const int WindowId = 0x5EA7C0;
        private const int MarkerSize = 256;

        private sealed class ShapeOption
        {
            public readonly CrosshairShapeType Type;
            public readonly string Name;

            public ShapeOption(CrosshairShapeType type, string name)
            {
                Type = type;
                Name = name;
            }
        }

        // CrossTicks is intentionally absent from the picker. The enum value
        // stays reserved so older presets keep loading; they are remapped to
        // Cross when a preset is opened.
        private static readonly ShapeOption[] ShapeOptions =
        {
            new ShapeOption(CrosshairShapeType.Circle, "Circle"),
            new ShapeOption(CrosshairShapeType.Box, "Box"),
            new ShapeOption(CrosshairShapeType.Diamond, "Diamond"),
            new ShapeOption(CrosshairShapeType.Cross, "Cross"),
            new ShapeOption(CrosshairShapeType.Dot, "Dot"),
            new ShapeOption(CrosshairShapeType.Chevron, "Chevron"),
            new ShapeOption(CrosshairShapeType.Line, "Line"),
            new ShapeOption(CrosshairShapeType.Png, "PNG"),
            new ShapeOption(CrosshairShapeType.Contour, "Contour"),
            new ShapeOption(CrosshairShapeType.RoundedBox, "Rounded Box"),
            new ShapeOption(CrosshairShapeType.Square, "Square"),
            new ShapeOption(CrosshairShapeType.Rectangle, "Rectangle"),
            new ShapeOption(CrosshairShapeType.Triangle, "Triangle"),
            new ShapeOption(CrosshairShapeType.Hexagon, "Hexagon"),
            new ShapeOption(CrosshairShapeType.Octagon, "Octagon"),
            new ShapeOption(CrosshairShapeType.Ring, "Ring"),
            new ShapeOption(CrosshairShapeType.DoubleRing, "Double Ring"),
            new ShapeOption(CrosshairShapeType.CornerBrackets, "Corner Brackets"),
            new ShapeOption(CrosshairShapeType.Bracket, "Bracket"),
            new ShapeOption(CrosshairShapeType.TargetBox, "Target Box"),
            new ShapeOption(CrosshairShapeType.MilDot, "Mil-Dot"),
            new ShapeOption(CrosshairShapeType.Arc, "Arc"),
            new ShapeOption(CrosshairShapeType.Star, "Star"),
            new ShapeOption(CrosshairShapeType.Horseshoe, "Horseshoe"),
            new ShapeOption(CrosshairShapeType.Post, "Post"),
            new ShapeOption(CrosshairShapeType.DashedCircle, "Dashed Circle"),
            new ShapeOption(CrosshairShapeType.DashedBox, "Dashed Box"),
            new ShapeOption(CrosshairShapeType.XCross, "X-Cross"),
            new ShapeOption(CrosshairShapeType.DoubleChevron, "Double Chevron"),
            new ShapeOption(CrosshairShapeType.Caret, "Caret"),
            new ShapeOption(CrosshairShapeType.Quadrant, "Quadrant")
        };

        private readonly ConfigFile _config;
        private readonly Action<string> _log;
        private readonly ConfigEntry<TargetOutlineStyle> _styleEntry;
        private readonly ConfigEntry<TargetContourScope> _contourScope;
        private readonly ConfigEntry<bool> _contourOverlay;
        private readonly ConfigEntry<Color> _contourColor;
        private readonly ConfigEntry<float> _contourThickness;
        private readonly ConfigEntry<float> _contourOpacity;
        private readonly ConfigEntry<bool> _contourMaskFlipY;
        private readonly ConfigEntry<float> _contourSmoothing;
        private readonly ConfigEntry<bool> _contourKeepPrevious;
        private readonly ConfigEntry<int> _contourMaxTargets;
        private readonly ConfigEntry<PodTdCursorStyle> _tdCursorStyle;
        private readonly ConfigEntry<float> _tdCursorScale;
        private readonly ConfigEntry<KeyboardShortcut> _editorKey;
        private bool _tdEntriesInitialized;
        private ConfigEntry<float> _tdGateSizeEntry;
        private ConfigEntry<float> _tdCornerLengthEntry;
        private ConfigEntry<float> _tdGapEntry;
        private ConfigEntry<float> _tdLineThicknessEntry;
        private ConfigEntry<float> _tdDotSizeEntry;
        private ConfigEntry<float> _tdOpacityEntry;
        private ConfigEntry<float> _tdSecondaryScaleEntry;
        private ConfigEntry<bool> _tdShowGateEntry;
        private ConfigEntry<bool> _tdShowCornerTicksEntry;
        private ConfigEntry<bool> _tdShowCrosshairEntry;
        private ConfigEntry<bool> _tdShowCenterDotEntry;
        private ConfigEntry<bool> _tdShowLabelEntry;
        private ConfigEntry<bool> _tdShowLockStateEntry;
        private ConfigEntry<bool> _tdShowRangeEntry;
        private ConfigEntry<bool> _tdShowBearingEntry;
        private ConfigEntry<bool> _tdShowClassEntry;
        private ConfigEntry<bool> _tdShowSecondaryLabelsEntry;
        private ConfigEntry<Color> _tdLostColorEntry;
        private Vector2 _tdScroll;

        private ConfigEntry<CoffinMarkerShape> _coffinEnemyShape;
        private ConfigEntry<CoffinMarkerShape> _coffinEnemyGroundShape;
        private ConfigEntry<CoffinMarkerShape> _coffinFriendlyAirShape;
        private ConfigEntry<CoffinMarkerShape> _coffinFriendlyGroundShape;
        private ConfigEntry<CoffinMarkerShape> _coffinLockedShape;
        private ConfigEntry<float> _coffinMarkerSize;
        private ConfigEntry<float> _coffinMarkerThickness;
        private ConfigEntry<float> _coffinMarkerGap;
        private ConfigEntry<float> _coffinMarkerOpacity;
        private ConfigEntry<Color> _coffinMarkerColor;
        private ConfigEntry<Color> _coffinEnemyGroundColor;
        private ConfigEntry<Color> _coffinFriendlyColor;
        private ConfigEntry<Color> _coffinLockedColor;
        private ConfigEntry<bool> _coffinPresetMarkerColors;
        private ConfigEntry<bool> _coffinShowFriendly;
        private ConfigEntry<bool> _coffinShowGround;
        private ConfigEntry<bool> _coffinShowName;
        private ConfigEntry<bool> _coffinShowRange;
        private ConfigEntry<bool> _coffinShowType;
        private ConfigEntry<bool> _coffinShowLockedLabel;
        private ConfigEntry<float> _coffinLabelScale;
        private ConfigEntry<bool> _coffinShowHitmarker;
        private ConfigEntry<Color> _coffinHitmarkerColor;
        private ConfigEntry<float> _coffinHitmarkerSize;
        private ConfigEntry<float> _coffinHitmarkerThickness;
        private ConfigEntry<float> _coffinHitmarkerOpacity;
        private ConfigEntry<float> _coffinHitmarkerDuration;
        private ConfigEntry<CoffinGunSightMode> _coffinGunSightMode;
        private ConfigEntry<CoffinPipShape> _coffinBoresightShape;
        private ConfigEntry<float> _coffinBoresightSize;
        private ConfigEntry<float> _coffinBoresightThickness;
        private ConfigEntry<float> _coffinBoresightGap;
        private ConfigEntry<Color> _coffinBoresightColor;
        private ConfigEntry<CoffinPipShape> _coffinPipperShape;
        private ConfigEntry<float> _coffinPipperSize;
        private ConfigEntry<float> _coffinPipperThickness;
        private ConfigEntry<Color> _coffinPipperColor;
        private ConfigEntry<bool> _coffinGunLine;
        private ConfigEntry<float> _coffinGunLineThickness;
        private ConfigEntry<Color> _coffinGunLineColor;
        private ConfigEntry<float> _coffinGunSnapPixels;
        private ConfigEntry<Color> _coffinGunShootColor;
        private ConfigEntry<float> _coffinGunPipOpacity;
        private ConfigEntry<ColorPreset> _coffinColorPresetEntry;
        private int _coffinF8Tab;
        private Vector2 _coffinScroll;

        public PodHudRenderer TdPreviewRenderer { get; set; }
        public Func<PodHudSettings> TdSettingsProvider { get; set; }
        public ConfigEntry<MenuMode> MenuModeEntry { get; set; }

        private bool IsSimpleMode()
        {
            return _editorSimpleMode;
        }
        private readonly ConfigEntry<KeyboardShortcut> _reloadPngKey;
        private readonly ConfigEntry<string> _pngPath;
        private readonly ConfigEntry<bool> _pauseWhileEditing;

        private readonly Dictionary<string, Texture2D> _pngCache =
            new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, DateTime> _pngCacheTimes =
            new Dictionary<string, DateTime>();

        private CrosshairPreset _preset = new CrosshairPreset();
        private Texture2D _markerTexture;
        private Texture2D _previewTexture;
        private int _previewVisiblePixels;
        private int _previewOpaquePixels;
        private bool _open;
        private bool _closing;
        private WindowAnimator _windowAnimator;
        private TooltipController _tooltipController;
        private string _lastTooltip = string.Empty;
        private bool _previewDirty = true;
        private bool _paused;
        private bool _cursorSaved;
        private bool _prevCursorVisible;
        private CursorLockMode _prevCursorLock;
        private float _prevTimeScale = 1f;

        private Rect _windowRect = new Rect(70f, 70f, 820f, 840f);
        private Vector2 _shapeScroll;
        private Vector2 _shapeEditorScroll;
        private Vector2 _shapeTypeScroll;
        private bool _shapePickerOpen;
        private Vector2 _presetScroll;
        private Vector2 _contourScroll;
        private Vector2 _pngFileScroll;
        private int _selectedShape = -1;
        private int _tab;
        private int _advancedF8Tab;
        private bool _editorSimpleMode = true;
        private string _presetName = "Default";
        private string _presetSource = "built-in";
        private string _presetStatus = string.Empty;
        private string[] _presetFiles = new string[0];
        private GUIStyle _windowStyle;
        private Texture2D _windowTexture;
        private GUIStyle _helpStyle;

        public CrosshairEditor(
            ConfigFile config,
            Action<string> log,
            ConfigEntry<TargetOutlineStyle> styleEntry,
            ConfigEntry<TargetContourScope> contourScope,
            ConfigEntry<bool> contourOverlay,
            ConfigEntry<Color> contourColor,
            ConfigEntry<float> contourThickness,
            ConfigEntry<float> contourOpacity,
            ConfigEntry<bool> contourMaskFlipY,
            ConfigEntry<float> contourSmoothing,
            ConfigEntry<bool> contourKeepPrevious,
            ConfigEntry<int> contourMaxTargets,
            ConfigEntry<PodTdCursorStyle> tdCursorStyle,
            ConfigEntry<float> tdCursorScale,
            MenuAnimationSettings menuAnimation,
            TooltipSettings tooltips
            , ConfigEntry<ColorPreset> colorPresetEntry
            )
        {
            _config = config;
            _log = log;
            _styleEntry = styleEntry;
            _contourScope = contourScope;
            _contourOverlay = contourOverlay;
            _contourColor = contourColor;
            _contourThickness = contourThickness;
            _contourOpacity = contourOpacity;
            _contourMaskFlipY = contourMaskFlipY;
            _contourSmoothing = contourSmoothing;
            _contourKeepPrevious = contourKeepPrevious;
            _contourMaxTargets = contourMaxTargets;
            _tdCursorStyle = tdCursorStyle;
            _tdCursorScale = tdCursorScale;
            _coffinColorPresetEntry = colorPresetEntry;
            _windowAnimator = menuAnimation != null &&
                              menuAnimation.F8Enabled.Value
                ? new WindowAnimator(menuAnimation, false)
                : null;
            _tooltipController = new TooltipController(tooltips);

            _editorKey = config.Bind(
                "Crosshair Editor",
                "Editor Key",
                new KeyboardShortcut(KeyCode.F8),
                "Open or close the crosshair editor.");

            _reloadPngKey = config.Bind(
                "Crosshair Editor",
                "Reload PNG Key",
                new KeyboardShortcut(KeyCode.F7),
                "Reload the configured PNG marker.");

            _pngPath = config.Bind(
                "Crosshair Editor",
                "Custom PNG Path",
                string.Empty,
                "PNG marker path. Relative paths are resolved under BepInEx/plugins/SeeThroughAirframe/Crosshairs.");

            _pauseWhileEditing = config.Bind(
                "Crosshair Editor",
                "Pause While Editing",
                false,
                "Pause the game while the crosshair editor is open.");

            _coffinEnemyShape = config.Bind(
                "AR Canopy",
                "Enemy Air Marker Shape",
                CoffinMarkerShape.Gate,
                "TGP-style marker used for detected enemy aircraft in AR Canopy.");
            _coffinEnemyGroundShape = config.Bind(
                "AR Canopy",
                "Enemy Ground Marker Shape",
                CoffinMarkerShape.TreadGate,
                "TGP-style marker used for detected enemy ground targets in AR Canopy.");
            _coffinFriendlyAirShape = config.Bind(
                "AR Canopy",
                "Friendly Air Marker Shape",
                CoffinMarkerShape.CircleGate,
                "Marker used for friendly aircraft in AR Canopy.");
            _coffinFriendlyGroundShape = config.Bind(
                "AR Canopy",
                "Friendly Ground Marker Shape",
                CoffinMarkerShape.ReconBox,
                "Marker used for friendly ground units in AR Canopy.");
            _coffinLockedShape = config.Bind(
                "AR Canopy",
                "Locked Marker Shape",
                CoffinMarkerShape.CornerLock,
                "TGP-style marker used for selected/locked targets in AR Canopy.");
            _coffinMarkerSize = config.Bind(
                "AR Canopy",
                "Marker Size",
                1f,
                new ConfigDescription(
                    "Scale of AR Canopy enemy target markers.",
                    new AcceptableValueRange<float>(0.4f, 2.5f)));
            _coffinMarkerThickness = config.Bind(
                "AR Canopy",
                "Marker Thickness",
                1.4f,
                new ConfigDescription(
                    "Line thickness of AR Canopy target markers.",
                    new AcceptableValueRange<float>(0.5f, 4f)));
            _coffinMarkerGap = config.Bind(
                "AR Canopy",
                "Marker Gap",
                0.22f,
                new ConfigDescription(
                    "Gap used by AR Canopy gate and bracket markers.",
                    new AcceptableValueRange<float>(0.02f, 0.65f)));
            _coffinMarkerOpacity = config.Bind(
                "AR Canopy",
                "Marker Opacity",
                0.95f,
                new ConfigDescription(
                    "Opacity of AR Canopy target markers.",
                    new AcceptableValueRange<float>(0.1f, 1f)));
            _coffinMarkerColor = config.Bind(
                "AR Canopy",
                "Enemy Air Marker Color",
                new Color(0.35f, 1f, 0.52f, 1f),
                "Color of ordinary enemy aircraft markers in AR Canopy.");
            _coffinEnemyGroundColor = config.Bind(
                "AR Canopy",
                "Enemy Ground Marker Color",
                new Color(1f, 0.72f, 0.22f, 1f),
                "Color of enemy ground target markers in AR Canopy.");
            _coffinFriendlyColor = config.Bind(
                "AR Canopy",
                "Friendly Marker Color",
                new Color(0.2f, 0.68f, 1f, 1f),
                "Color of friendly air and ground markers in AR Canopy.");
            _coffinLockedColor = config.Bind(
                "AR Canopy",
                "Locked Marker Color",
                new Color(1f, 0.55f, 0.18f, 1f),
                "Color of selected/locked target markers in AR Canopy.");
            _coffinPresetMarkerColors = config.Bind(
                "AR Canopy",
                "Preset Marker Colors",
                true,
                "When Colors > Color Preset is not Custom, derive enemy, " +
                "friendly, locked, and hitmarker colors from the preset palette. " +
                "Disable to keep the explicit marker colors below.");
            _coffinShowFriendly = config.Bind(
                "AR Canopy",
                "Show Friendly Markers",
                true,
                "Show AR Canopy markers for friendly aircraft and ground units.");
            _coffinShowGround = config.Bind(
                "AR Canopy",
                "Show Ground Markers",
                true,
                "Show AR Canopy markers for ground units.");
            _coffinShowName = config.Bind(
                "AR Canopy",
                "Show Target Name",
                true,
                "Show the player or aircraft name beside AR Canopy target markers.");
            _coffinShowRange = config.Bind(
                "AR Canopy",
                "Show Target Range",
                true,
                "Show range beside AR Canopy target markers.");
            _coffinShowType = config.Bind(
                "AR Canopy",
                "Show Target Type",
                false,
                "Show the aircraft type beside AR Canopy target markers.");
            _coffinShowLockedLabel = config.Bind(
                "AR Canopy",
                "Show LOCKED Label",
                true,
                "Show a LOCKED label under selected AR Canopy target markers.");
            _coffinLabelScale = config.Bind(
                "AR Canopy",
                "Target Label Scale",
                1f,
                new ConfigDescription(
                    "Scale of AR Canopy target names and ranges.",
                    new AcceptableValueRange<float>(0.5f, 2f)));
            _coffinShowHitmarker = config.Bind(
                "AR Canopy",
                "Show Hitmarker",
                true,
                "Show a small AR Canopy square where a gun or weapon hit lands. " +
                "Uses the base game hit events; the game's Hit Markers option must be enabled.");
            _coffinHitmarkerColor = config.Bind(
                "AR Canopy",
                "Hitmarker Color",
                Color.white,
                "Color of the AR Canopy hitmarker square.");
            _coffinHitmarkerSize = config.Bind(
                "AR Canopy",
                "Hitmarker Size",
                1f,
                new ConfigDescription(
                    "Size multiplier for the AR Canopy hitmarker square.",
                    new AcceptableValueRange<float>(0.2f, 3f)));
            _coffinHitmarkerThickness = config.Bind(
                "AR Canopy",
                "Hitmarker Thickness",
                1.5f,
                new ConfigDescription(
                    "Line thickness of the AR Canopy hitmarker square.",
                    new AcceptableValueRange<float>(0.5f, 6f)));
            _coffinHitmarkerOpacity = config.Bind(
                "AR Canopy",
                "Hitmarker Opacity",
                1f,
                new ConfigDescription(
                    "Opacity of the AR Canopy hitmarker square.",
                    new AcceptableValueRange<float>(0.1f, 1f)));
            _coffinHitmarkerDuration = config.Bind(
                "AR Canopy",
                "Hitmarker Duration",
                0.25f,
                new ConfigDescription(
                    "How long an AR Canopy hitmarker remains visible.",
                    new AcceptableValueRange<float>(0.05f, 2f)));
            _coffinGunSightMode = config.Bind(
                "AR Canopy",
                "Gun Sight Mode",
                CoffinGunSightMode.GameSetting,
                "Game Setting follows the base game Lead/Lag option. Lead uses " +
                "the computed lead point; Trail uses the base lag-pip offset.");
            _coffinBoresightShape = config.Bind(
                "AR Canopy",
                "Boresight Shape",
                CoffinPipShape.Cross,
                "Shape of the gun boresight.");
            _coffinBoresightSize = config.Bind(
                "AR Canopy",
                "Boresight Size",
                1f,
                new ConfigDescription(
                    "Size multiplier for the gun boresight.",
                    new AcceptableValueRange<float>(0.2f, 3f)));
            _coffinBoresightThickness = config.Bind(
                "AR Canopy",
                "Boresight Thickness",
                1.5f,
                new ConfigDescription(
                    "Line thickness of the gun boresight.",
                    new AcceptableValueRange<float>(0.5f, 6f)));
            _coffinBoresightGap = config.Bind(
                "AR Canopy",
                "Boresight Gap",
                0.45f,
                new ConfigDescription(
                    "Center gap of cross and gate boresight shapes.",
                    new AcceptableValueRange<float>(0.05f, 0.9f)));
            _coffinBoresightColor = config.Bind(
                "AR Canopy",
                "Boresight Color",
                new Color(0.35f, 1f, 0.52f, 1f),
                "Color of the gun boresight.");
            _coffinPipperShape = config.Bind(
                "AR Canopy",
                "Pipper Shape",
                CoffinPipShape.Ring,
                "Shape of the lead/trail pipper.");
            _coffinPipperSize = config.Bind(
                "AR Canopy",
                "Pipper Size",
                1f,
                new ConfigDescription(
                    "Size multiplier for the lead/trail pipper.",
                    new AcceptableValueRange<float>(0.2f, 3f)));
            _coffinPipperThickness = config.Bind(
                "AR Canopy",
                "Pipper Thickness",
                1.5f,
                new ConfigDescription(
                    "Line thickness of the lead/trail pipper.",
                    new AcceptableValueRange<float>(0.5f, 6f)));
            _coffinPipperColor = config.Bind(
                "AR Canopy",
                "Pipper Color",
                new Color(0.35f, 1f, 0.52f, 1f),
                "Color of the lead/trail pipper.");
            _coffinGunLine = config.Bind(
                "AR Canopy",
                "Gun Sight Line",
                true,
                "Draw the line between the boresight/target and the pipper.");
            _coffinGunLineThickness = config.Bind(
                "AR Canopy",
                "Gun Sight Line Thickness",
                1.2f,
                new ConfigDescription(
                    "Line thickness of the gun sight connector.",
                    new AcceptableValueRange<float>(0.5f, 6f)));
            _coffinGunLineColor = config.Bind(
                "AR Canopy",
                "Gun Sight Line Color",
                new Color(0.35f, 1f, 0.52f, 0.55f),
                "Color of the gun sight connector line.");
            _coffinGunSnapPixels = config.Bind(
                "AR Canopy",
                "Gun Sight Snap Pixels",
                18f,
                new ConfigDescription(
                    "Pixel distance between the pipper and boresight that counts as aligned.",
                    new AcceptableValueRange<float>(2f, 80f)));
            _coffinGunShootColor = config.Bind(
                "AR Canopy",
                "Gun Sight SHOOT Color",
                new Color(1f, 0.82f, 0.22f, 1f),
                "Pipper color when the gun solution is valid and aligned.");
            _coffinGunPipOpacity = config.Bind(
                "AR Canopy",
                "Gun Sight Opacity",
                1f,
                new ConfigDescription(
                    "Opacity of the AR Canopy gun sight.",
                    new AcceptableValueRange<float>(0.1f, 1f)));

            EnsureDirectories();
            LoadDefaultPreset();
            EnsureDefaultPresetFile();
            RefreshPresetList();
            LoadWindowRect();

            // Custom PNG import is explicit. Do not let a stale PNG path
            // replace the built-in marker composition on startup.
            RebuildMarkerTexture();
        }

        public Texture2D ActiveTexture => _markerTexture;
        public bool UseTargetColor => _preset != null && _preset.UseTargetColor;
        public float ActiveTargetScale
        {
            get
            {
                if (_preset == null)
                {
                    return 1f;
                }

                return _preset.TargetScale > 0.01f
                    ? _preset.TargetScale
                    : 1f;
            }
        }
        public float ActiveAspect
        {
            get
            {
                if (_preset == null || _preset.Shapes == null)
                {
                    return 1f;
                }

                float minX = float.PositiveInfinity;
                float maxX = float.NegativeInfinity;
                float minY = float.PositiveInfinity;
                float maxY = float.NegativeInfinity;
                for (int i = 0; i < _preset.Shapes.Count; i++)
                {
                    CrosshairShape shape = _preset.Shapes[i];
                    if (shape == null || !shape.Enabled)
                    {
                        continue;
                    }

                    float halfWidth = shape.Width > 0f ? shape.Width : shape.Size;
                    float halfHeight = shape.Height > 0f ? shape.Height : shape.Size;
                    minX = Mathf.Min(minX, shape.OffsetX - halfWidth);
                    maxX = Mathf.Max(maxX, shape.OffsetX + halfWidth);
                    minY = Mathf.Min(minY, shape.OffsetY - halfHeight);
                    maxY = Mathf.Max(maxY, shape.OffsetY + halfHeight);
                }

                if (maxX <= minX || maxY <= minY)
                {
                    return 1f;
                }

                return Mathf.Clamp(
                    (maxX - minX) / Mathf.Max(0.0001f, maxY - minY),
                    0.1f,
                    10f);
            }
        }
        public bool IsOpen => _open;
        public string ActivePresetName =>
            _preset != null ? _preset.Name : "none";
        public string ActivePresetSource => _presetSource;
        public int ActiveShapeCount =>
            _preset != null && _preset.Shapes != null
                ? _preset.Shapes.Count
                : 0;
        public string ActiveShapeSummary
        {
            get
            {
                if (_preset == null || _preset.Shapes == null)
                {
                    return string.Empty;
                }

                StringBuilder builder = new StringBuilder(256);
                for (int i = 0; i < _preset.Shapes.Count; i++)
                {
                    CrosshairShape shape = _preset.Shapes[i];
                    if (shape == null)
                    {
                        continue;
                    }

                    if (builder.Length > 0)
                    {
                        builder.Append("; ");
                    }

                    builder.Append(i + 1).Append(':')
                        .Append(GetShapeName(shape.Type))
                        .Append(shape.Enabled ? "+" : "-")
                        .Append(" size=").Append(shape.Size.ToString("0.00"))
                        .Append(" w=").Append(shape.Width.ToString("0.00"))
                        .Append(" h=").Append(shape.Height.ToString("0.00"))
                        .Append(" border=").Append(shape.Border.ToString("0.000"))
                        .Append(" gap=").Append(shape.Gap.ToString("0.00"))
                        .Append(" off=").Append(shape.OffsetX.ToString("0.00"))
                        .Append('/').Append(shape.OffsetY.ToString("0.00"))
                        .Append(" rot=").Append(shape.Rotation.ToString("0"))
                        .Append(" color=#")
                        .Append(ColorUtility.ToHtmlStringRGBA(shape.Color));
                }

                return builder.ToString();
            }
        }

        public void GetCoffinMarkerSettings(CoffinMarkerSettings target)
        {
            if (target == null)
            {
                return;
            }

            target.EnemyShape = _coffinEnemyShape != null
                ? _coffinEnemyShape.Value
                : CoffinMarkerShape.Gate;
            target.EnemyGroundShape = _coffinEnemyGroundShape != null
                ? _coffinEnemyGroundShape.Value
                : CoffinMarkerShape.TreadGate;
            target.FriendlyAirShape = _coffinFriendlyAirShape != null
                ? _coffinFriendlyAirShape.Value
                : CoffinMarkerShape.CircleGate;
            target.FriendlyGroundShape = _coffinFriendlyGroundShape != null
                ? _coffinFriendlyGroundShape.Value
                : CoffinMarkerShape.ReconBox;
            target.LockedShape = _coffinLockedShape != null
                ? _coffinLockedShape.Value
                : CoffinMarkerShape.CornerLock;
            target.Size = _coffinMarkerSize != null
                ? _coffinMarkerSize.Value
                : 1f;
            target.Thickness = _coffinMarkerThickness != null
                ? _coffinMarkerThickness.Value
                : 1.4f;
            target.Gap = _coffinMarkerGap != null
                ? _coffinMarkerGap.Value
                : 0.22f;
            target.Opacity = _coffinMarkerOpacity != null
                ? _coffinMarkerOpacity.Value
                : 0.95f;
            target.Color = _coffinMarkerColor != null
                ? _coffinMarkerColor.Value
                : new Color(0.35f, 1f, 0.52f, 1f);
            target.EnemyGroundColor = _coffinEnemyGroundColor != null
                ? _coffinEnemyGroundColor.Value
                : new Color(1f, 0.72f, 0.22f, 1f);
            target.FriendlyColor = _coffinFriendlyColor != null
                ? _coffinFriendlyColor.Value
                : new Color(0.2f, 0.68f, 1f, 1f);
            target.LockedColor = _coffinLockedColor != null
                ? _coffinLockedColor.Value
                : new Color(1f, 0.55f, 0.18f, 1f);
            target.ShowFriendly = _coffinShowFriendly == null ||
                                  _coffinShowFriendly.Value;
            target.ShowGround = _coffinShowGround == null ||
                                _coffinShowGround.Value;
            target.ShowName = _coffinShowName == null ||
                              _coffinShowName.Value;
            target.ShowRange = _coffinShowRange == null ||
                               _coffinShowRange.Value;
            target.ShowType = _coffinShowType != null &&
                              _coffinShowType.Value;
            target.ShowLockedLabel = _coffinShowLockedLabel == null ||
                                     _coffinShowLockedLabel.Value;
            target.LabelScale = _coffinLabelScale != null
                ? _coffinLabelScale.Value
                : 1f;
            target.ShowHitmarker = _coffinShowHitmarker == null ||
                                   _coffinShowHitmarker.Value;
            target.HitmarkerColor = _coffinHitmarkerColor != null
                ? _coffinHitmarkerColor.Value
                : Color.white;
            target.HitmarkerSize = _coffinHitmarkerSize != null
                ? _coffinHitmarkerSize.Value
                : 1f;
            target.HitmarkerThickness = _coffinHitmarkerThickness != null
                ? _coffinHitmarkerThickness.Value
                : 1.5f;
            target.HitmarkerOpacity = _coffinHitmarkerOpacity != null
                ? _coffinHitmarkerOpacity.Value
                : 1f;
            target.HitmarkerDuration = _coffinHitmarkerDuration != null
                ? _coffinHitmarkerDuration.Value
                : 0.25f;
            if (_coffinColorPresetEntry != null &&
                _coffinColorPresetEntry.Value != ColorPreset.Custom &&
                (_coffinPresetMarkerColors == null ||
                 _coffinPresetMarkerColors.Value))
            {
                ColorPresetPalette palette =
                    ColorPresets.Get(_coffinColorPresetEntry.Value);
                target.Color = palette.Target;
                target.EnemyGroundColor = palette.Contour;
                target.FriendlyColor = palette.Flir;
                target.LockedColor = palette.Target;
                target.HitmarkerColor = palette.Frame;
            }
        }

        public void GetCoffinGunPipSettings(CoffinGunPipSettings target)
        {
            if (target == null)
            {
                return;
            }

            target.Mode = CoffinGunSightMode.GameSetting;
            target.BoresightShape = _coffinBoresightShape != null
                ? _coffinBoresightShape.Value
                : CoffinPipShape.Cross;
            target.BoresightSize = _coffinBoresightSize != null
                ? _coffinBoresightSize.Value
                : 1f;
            target.BoresightThickness = _coffinBoresightThickness != null
                ? _coffinBoresightThickness.Value
                : 1.5f;
            target.BoresightGap = _coffinBoresightGap != null
                ? _coffinBoresightGap.Value
                : 0.45f;
            target.BoresightColor = _coffinBoresightColor != null
                ? _coffinBoresightColor.Value
                : new Color(0.35f, 1f, 0.52f, 1f);
            target.PipperShape = _coffinPipperShape != null
                ? _coffinPipperShape.Value
                : CoffinPipShape.Ring;
            target.PipperSize = _coffinPipperSize != null
                ? _coffinPipperSize.Value
                : 1f;
            target.PipperThickness = _coffinPipperThickness != null
                ? _coffinPipperThickness.Value
                : 1.5f;
            target.PipperColor = _coffinPipperColor != null
                ? _coffinPipperColor.Value
                : new Color(0.35f, 1f, 0.52f, 1f);
            target.ShowLine = _coffinGunLine == null ||
                              _coffinGunLine.Value;
            target.LineThickness = _coffinGunLineThickness != null
                ? _coffinGunLineThickness.Value
                : 1.2f;
            target.LineColor = _coffinGunLineColor != null
                ? _coffinGunLineColor.Value
                : new Color(0.35f, 1f, 0.52f, 0.55f);
            target.SnapPixels = _coffinGunSnapPixels != null
                ? _coffinGunSnapPixels.Value
                : 18f;
            target.ShootColor = _coffinGunShootColor != null
                ? _coffinGunShootColor.Value
                : new Color(1f, 0.82f, 0.22f, 1f);
            target.Opacity = _coffinGunPipOpacity != null
                ? _coffinGunPipOpacity.Value
                : 1f;
        }

        public void Update()
        {
            if (ShortcutPressed(_editorKey.Value) && !InputFieldChecker.InsideInputField)
            {
                ToggleEditor();
            }

            if (ShortcutPressed(_reloadPngKey.Value) && !InputFieldChecker.InsideInputField)
            {
                ReloadConfiguredPng(true);
            }

            _windowAnimator?.Update(Time.unscaledDeltaTime);
            if (_closing &&
                _windowAnimator != null &&
                _windowAnimator.IsClosed)
            {
                FinalizeClose();
            }

            if (_open)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
                UpdatePause();
            }
            else if (_paused)
            {
                RestorePause();
            }

            if (_previewDirty && !_open)
            {
                RebuildMarkerTexture();
            }
        }

        public void OnGUI()
        {
            if (!_open)
            {
                return;
            }

            if (_previewDirty)
            {
                RebuildMarkerTexture();
            }

            EnsureWindowStyle();

            float maxWidth = Mathf.Max(760f, Screen.width - 30f);
            float maxHeight = Mathf.Max(500f, Screen.height - 30f);
            _windowRect.width = Mathf.Clamp(_windowRect.width, 820f, maxWidth);
            _windowRect.height = Mathf.Clamp(_windowRect.height, 540f, maxHeight);
            if (_windowRect.xMax > Screen.width - 15f)
            {
                _windowRect.x = Mathf.Max(15f, Screen.width - 15f - _windowRect.width);
            }

            if (_windowRect.yMax > Screen.height - 15f)
            {
                _windowRect.y = Mathf.Max(15f, Screen.height - 15f - _windowRect.height);
            }

            GUI.depth = -2000;
            float width = _windowRect.width;
            float height = _windowRect.height;
            bool interactive =
                _windowAnimator == null || _windowAnimator.IsInteractive;
            float animationAlpha = _windowAnimator != null
                ? _windowAnimator.Alpha
                : 1f;
            Vector2 animationOffset = _windowAnimator != null
                ? _windowAnimator.Offset
                : Vector2.zero;
            float animationScale = _windowAnimator != null
                ? _windowAnimator.Scale
                : 1f;
            Rect drawRect = new Rect(
                _windowRect.x + animationOffset.x,
                _windowRect.y + animationOffset.y,
                width,
                height);

            Matrix4x4 originalMatrix = GUI.matrix;
            Color originalColor = GUI.color;
            bool originalEnabled = GUI.enabled;
            if (Mathf.Abs(animationScale - 1f) > 0.0005f)
            {
                Vector3 pivot = new Vector3(
                    drawRect.center.x,
                    drawRect.center.y,
                    0f);
                GUI.matrix =
                    Matrix4x4.TRS(
                        pivot,
                        Quaternion.identity,
                        new Vector3(animationScale, animationScale, 1f)) *
                    Matrix4x4.TRS(
                        -pivot,
                        Quaternion.identity,
                        Vector3.one);
            }

            GUI.color = new Color(1f, 1f, 1f, animationAlpha);
            if (!interactive)
            {
                GUI.enabled = false;
            }

            Rect result;
            try
            {
                result = GUILayout.Window(
                    WindowId,
                    drawRect,
                    DrawWindow,
                    "See-Through Airframe - Crosshair Editor",
                    _windowStyle,
                    GUILayout.Width(width),
                    GUILayout.Height(height));
            }
            finally
            {
                GUI.matrix = originalMatrix;
                GUI.color = originalColor;
                GUI.enabled = originalEnabled;
            }

            if (_windowAnimator != null &&
                _windowAnimator.PixelProgress < 0.999f)
            {
                WindowAnimationDraw.PixelReveal(
                    drawRect,
                    _windowAnimator.PixelProgress,
                    _windowAnimator.PixelBlockSize,
                    _windowAnimator.PixelPattern);
            }

            if (interactive)
            {
                result.width = width;
                result.height = height;
                _windowRect = result;
            }

            _tooltipController?.Draw(_lastTooltip);
        }

        private void EnsureWindowStyle()
        {
            if (_windowStyle != null)
            {
                return;
            }

            _windowTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "STA Crosshair Window",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _windowTexture.SetPixel(0, 0, new Color(0.012f, 0.032f, 0.024f, 1f));
            _windowTexture.Apply();

            _windowStyle = new GUIStyle(GUI.skin.window)
            {
                border = new RectOffset(4, 4, 22, 4)
            };
            _windowStyle.normal.background = _windowTexture;
            _windowStyle.onNormal.background = _windowTexture;
            _windowStyle.normal.textColor = new Color(0.35f, 1f, 0.55f);
            _windowStyle.onNormal.textColor = new Color(0.35f, 1f, 0.55f);
            _windowStyle.fontSize = 13;
            _windowStyle.fontStyle = FontStyle.Bold;
            _helpStyle = new GUIStyle(GUI.skin.box)
            {
                wordWrap = true
            };
        }

        public void Dispose()
        {
            CloseImmediate();
            DestroyTexture(ref _markerTexture);
            DestroyTexture(ref _previewTexture);
            DestroyTexture(ref _windowTexture);

            foreach (KeyValuePair<string, Texture2D> entry in _pngCache)
            {
                Texture2D texture = entry.Value;
                DestroyTexture(ref texture);
            }

            _pngCache.Clear();
            _pngCacheTimes.Clear();
        }

        private void DrawWindow(int id)
        {
            Color previousColor = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(
                new Rect(0f, 0f, _windowRect.width, _windowRect.height),
                _windowTexture);
            GUI.color = previousColor;

            GUILayout.BeginVertical(
                GUILayout.Width(Mathf.Max(760f, _windowRect.width - 20f)),
                GUILayout.Height(Mathf.Max(500f, _windowRect.height - 20f)));

            bool simpleMode = IsSimpleMode();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Mode", _helpStyle, GUILayout.Width(42f));
            if (GUILayout.Button(
                    "Simple",
                    GUILayout.Width(66f)))
            {
                _editorSimpleMode = true;
                _tab = 0;
                _advancedF8Tab = 0;
            }

            if (GUILayout.Button(
                    "Advanced",
                    GUILayout.Width(82f)))
            {
                _editorSimpleMode = false;
                _tab = 0;
                _advancedF8Tab = 0;
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(
                simpleMode
                    ? "Crosshair Editor, gun sight, and presets."
                    : "Crosshair Editor, gun sight, TGP, and presets.",
                _helpStyle);
            GUILayout.EndHorizontal();

            GUIContent[] tabs;
            if (simpleMode)
            {
                tabs = new[]
                {
                    new GUIContent(
                        "Crosshair Editor",
                        "Marker builder, custom PNG markers, contour, and AR Canopy markers."),
                    new GUIContent(
                        "Gun Sight",
                        "Configure the boresight, pipper, line, and SHOOT cue. " +
                        "Lead/trail follows the base game gun sight option."),
                    new GUIContent(
                        "Presets",
                        "Save, load, delete, apply, and export crosshair presets.")
                };
                if (_tab > 2)
                {
                    _tab = 0;
                }
            }
            else
            {
                tabs = new[]
                {
                    new GUIContent(
                        "Crosshair Editor",
                        "Marker builder, custom PNG markers, contour, and AR Canopy markers."),
                    new GUIContent(
                        "Gun Sight",
                        "Configure the boresight, pipper, line, and SHOOT cue. " +
                        "Lead/trail follows the base game gun sight option."),
                    new GUIContent(
                        "TGP",
                        "Configure the targeting pod TD cursor style and scale."),
                    new GUIContent(
                        "Presets",
                        "Save, load, delete, apply, and export crosshair presets.")
                };
                if (_tab > 3)
                {
                    _tab = 0;
                }
            }

            _tab = GUILayout.SelectionGrid(
                _tab,
                tabs,
                tabs.Length,
                GUILayout.Width(Mathf.Max(740f, _windowRect.width - 28f)));
            GUILayout.Space(4f);

            GUILayout.BeginHorizontal();

            if (_tab == 0)
            {
                GUILayout.BeginVertical(GUILayout.Width(360f));
                DrawCrosshairEditorPage();
                GUILayout.EndVertical();

                GUILayout.BeginVertical();
                if (_advancedF8Tab == 3)
                {
                    DrawCoffinPreview();
                }
                else
                {
                    DrawPreview();
                }

                if (_advancedF8Tab == 2)
                {
                    DrawContourActions();
                }

                GUILayout.EndVertical();
            }
            else if (_tab == 1)
            {
                GUILayout.BeginVertical(GUILayout.Width(390f));
                DrawCoffinSettings(1);
                GUILayout.EndVertical();

                GUILayout.BeginVertical();
                DrawCoffinPreview();
                GUILayout.EndVertical();
            }
            else if (!simpleMode && _tab == 2)
            {
                GUILayout.BeginVertical(GUILayout.Width(400f));
                DrawTdCursorSettings();
                GUILayout.EndVertical();

                GUILayout.BeginVertical();
                DrawTdPreview();
                GUILayout.EndVertical();
            }
            else
            {
                GUILayout.BeginVertical(GUILayout.Width(400f));
                DrawPresetControls();
                GUILayout.EndVertical();

                GUILayout.BeginVertical();
                DrawPreview();
                GUILayout.EndVertical();
            }

            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            _lastTooltip = GUI.tooltip;
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
        }

        private void DrawTdCursorSettings()
        {
            EnsureTdEntries();
            GUILayout.Label("TGP TD Designator");
            GUILayout.Label(
                "Selected target uses the FLIR contour only. Other visible enemies in TGP mode use this designator. " +
                "Marker uses the active texture from the Marker tab.",
                _helpStyle,
                GUILayout.Width(380f));

            _tdScroll = GUILayout.BeginScrollView(
                _tdScroll,
                GUILayout.Height(350f));

            PodTdCursorStyle[] styles =
            {
                PodTdCursorStyle.Designator,
                PodTdCursorStyle.Diamond,
                PodTdCursorStyle.Circle,
                PodTdCursorStyle.Bracket,
                PodTdCursorStyle.Chevron,
                PodTdCursorStyle.Crosshair,
                PodTdCursorStyle.Marker
            };
            int selected = 0;
            for (int i = 0; i < styles.Length; i++)
            {
                if (_tdCursorStyle != null &&
                    _tdCursorStyle.Value == styles[i])
                {
                    selected = i;
                    break;
                }
            }

            int updated = GUILayout.SelectionGrid(
                selected,
                new[]
                {
                    "Designator",
                    "Diamond",
                    "Circle",
                    "Bracket",
                    "Chevron",
                    "Crosshair",
                    "Marker"
                },
                4);
            if (_tdCursorStyle != null &&
                updated != selected)
            {
                _tdCursorStyle.Value = styles[updated];
            }

            if (_tdCursorScale != null)
            {
                _tdCursorScale.Value = Slider(
                    "TD Scale",
                    _tdCursorScale.Value,
                    0.4f,
                    3f,
                    1f);
            }

            if (_tdGateSizeEntry != null)
            {
                _tdGateSizeEntry.Value = Slider(
                    "Gate Size",
                    _tdGateSizeEntry.Value,
                    0.5f,
                    2f,
                    1f);
            }

            if (_tdCornerLengthEntry != null)
            {
                _tdCornerLengthEntry.Value = Slider(
                    "Corner Length",
                    _tdCornerLengthEntry.Value,
                    0.1f,
                    1f,
                    0.42f);
            }

            if (_tdGapEntry != null)
            {
                _tdGapEntry.Value = Slider(
                    "Gap",
                    _tdGapEntry.Value,
                    0.05f,
                    0.7f,
                    0.26f);
            }

            if (_tdLineThicknessEntry != null)
            {
                _tdLineThicknessEntry.Value = Slider(
                    "Line Thickness",
                    _tdLineThicknessEntry.Value,
                    0.5f,
                    3f,
                    1.35f);
            }

            if (_tdDotSizeEntry != null)
            {
                _tdDotSizeEntry.Value = Slider(
                    "Dot Size",
                    _tdDotSizeEntry.Value,
                    0.05f,
                    0.6f,
                    0.18f);
            }

            if (_tdOpacityEntry != null)
            {
                _tdOpacityEntry.Value = Slider(
                    "Opacity",
                    _tdOpacityEntry.Value,
                    0.1f,
                    1f,
                    0.9f);
            }

            if (_tdSecondaryScaleEntry != null)
            {
                _tdSecondaryScaleEntry.Value = Slider(
                    "Secondary Scale",
                    _tdSecondaryScaleEntry.Value,
                    0.4f,
                    1.2f,
                    0.72f);
            }

            GUILayout.Space(6f);
            DrawTdToggle(_tdShowGateEntry, "Show Gate", "Draw the acquisition gate.");
            DrawTdToggle(_tdShowCornerTicksEntry, "Show Corner Brackets", "Draw the four corner brackets.");
            DrawTdToggle(_tdShowCrosshairEntry, "Show Crosshair", "Draw the center crosshair.");
            DrawTdToggle(_tdShowCenterDotEntry, "Show Center Dot", "Draw the center dot.");
            DrawTdToggle(_tdShowLabelEntry, "Show Label", "Show the TD or target number label.");
            DrawTdToggle(_tdShowLockStateEntry, "Show Lock State", "Show LOCK, LOST, INR, or AREA.");
            DrawTdToggle(_tdShowRangeEntry, "Show Range", "Show target range under the designator.");
            DrawTdToggle(_tdShowBearingEntry, "Show Bearing", "Show target bearing under the designator.");
            DrawTdToggle(_tdShowClassEntry, "Show Class", "Show target class under the designator.");
            DrawTdToggle(_tdShowSecondaryLabelsEntry, "Secondary Labels", "Show the target-list number on secondary designators.");

            if (_tdLostColorEntry != null)
            {
                GUILayout.Space(4f);
                GUILayout.Label("TD Lost Color");
                _tdLostColorEntry.Value = ColorSliders(
                    _tdLostColorEntry.Value);
            }

            GUILayout.Space(8f);
            GUILayout.Label(
                "Designator draws a gate, corner brackets, crosshair, center dot, lock state, " +
                "and optional range/bearing/class. The selected target stays contour-only.",
                _helpStyle,
                GUILayout.Width(380f));
            GUILayout.EndScrollView();
        }

        private void DrawTdPreview()
        {
            GUILayout.Label("Preview");
            Rect rect = GUILayoutUtility.GetRect(
                360f,
                360f,
                GUILayout.ExpandWidth(true));
            if (TdPreviewRenderer != null &&
                TdSettingsProvider != null)
            {
                TdPreviewRenderer.DrawTdPreview(
                    rect,
                    TdSettingsProvider());
            }
            else
            {
                DrawPreview();
            }

            GUILayout.Label(
                "Selected target: contour only. Secondary enemies: full designator cursor.",
                _helpStyle,
                GUILayout.Width(340f));
        }

        private void EnsureTdEntries()
        {
            if (_tdEntriesInitialized)
            {
                return;
            }

            _tdEntriesInitialized = true;
            _tdGateSizeEntry = FindTdEntry<float>("TD Gate Size");
            _tdCornerLengthEntry = FindTdEntry<float>("TD Corner Length");
            _tdGapEntry = FindTdEntry<float>("TD Gap");
            _tdLineThicknessEntry = FindTdEntry<float>("TD Line Thickness");
            _tdDotSizeEntry = FindTdEntry<float>("TD Dot Size");
            _tdOpacityEntry = FindTdEntry<float>("TD Opacity");
            _tdSecondaryScaleEntry = FindTdEntry<float>("TD Secondary Scale");
            _tdShowGateEntry = FindTdEntry<bool>("TD Show Gate");
            _tdShowCornerTicksEntry = FindTdEntry<bool>("TD Show Corner Ticks");
            _tdShowCrosshairEntry = FindTdEntry<bool>("TD Show Crosshair");
            _tdShowCenterDotEntry = FindTdEntry<bool>("TD Show Center Dot");
            _tdShowLabelEntry = FindTdEntry<bool>("TD Show Label");
            _tdShowLockStateEntry = FindTdEntry<bool>("TD Show Lock State");
            _tdShowRangeEntry = FindTdEntry<bool>("TD Show Range");
            _tdShowBearingEntry = FindTdEntry<bool>("TD Show Bearing");
            _tdShowClassEntry = FindTdEntry<bool>("TD Show Class");
            _tdShowSecondaryLabelsEntry = FindTdEntry<bool>("TD Show Secondary Labels");
            _tdLostColorEntry = FindTdEntry<Color>("TD Lost Color");
        }

        private ConfigEntry<T> FindTdEntry<T>(string key)
        {
            ConfigEntryBase[] entries = _config.GetConfigEntries();
            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i];
                if (entry is ConfigEntry<T> typed &&
                    string.Equals(
                        entry.Definition.Section,
                        "Targeting Pod",
                        StringComparison.Ordinal) &&
                    string.Equals(
                        entry.Definition.Key,
                        key,
                        StringComparison.Ordinal))
                {
                    return typed;
                }
            }

            return null;
        }

        private static void DrawTdToggle(
            ConfigEntry<bool> entry,
            string label,
            string tooltip)
        {
            if (entry == null)
            {
                return;
            }

            bool value = GUILayout.Toggle(
                entry.Value,
                new GUIContent(label, tooltip));
            if (value != entry.Value)
            {
                entry.Value = value;
            }
        }

        private void DrawCrosshairEditorPage()
        {
            GUILayout.Label("Crosshair Editor");
            GUILayout.Label(
                "Marker composition, custom PNG markers, contour masking, " +
                "and AR Canopy marker styling live here.",
                _helpStyle,
                GUILayout.Width(340f));
            if (GUILayout.Button(new GUIContent(
                    "Apply Marker",
                    "Save the current preset, rebuild the marker texture, " +
                    "and set Target Outline Style to Custom Texture."),
                    GUILayout.Width(340f)))
            {
                ApplyMarker();
            }

            if (!string.IsNullOrEmpty(_presetStatus))
            {
                GUILayout.Label(_presetStatus, _helpStyle);
            }

            int selected = GUILayout.SelectionGrid(
                _advancedF8Tab,
                new[]
                {
                    "Marker Builder",
                    "Custom PNG",
                    "Contour",
                    "AR Canopy Markers"
                },
                2,
                GUILayout.Width(340f));
            if (selected != _advancedF8Tab)
            {
                _advancedF8Tab = selected;
            }

            if (_advancedF8Tab == 0)
            {
                DrawShapeList();
                DrawSelectedShape();
            }
            else if (_advancedF8Tab == 1)
            {
                DrawPngControls();
                DrawGlobalSettings();
            }
            else if (_advancedF8Tab == 2)
            {
                DrawContourSettings();
            }
            else
            {
                DrawCoffinSettings(0);
            }
        }

        private void DrawCoffinSettings(int forcedTab = -1)
        {
            GUILayout.Label(
                forcedTab == 1 ? "Gun Sight" : "Target Markers");
            string unitLabel = PlayerSettings.unitSystem ==
                               PlayerSettings.UnitSystem.Imperial
                ? "Units: Match Game - Imperial (kt, ft, NM)"
                : "Units: Match Game - Metric (km/h, m, km)";
            string colorLabel = _coffinColorPresetEntry != null &&
                                _coffinColorPresetEntry.Value !=
                                ColorPreset.Custom
                ? "Colors: " + _coffinColorPresetEntry.Value +
                  " preset active"
                : "Colors: Custom AR Canopy colors";
            GUILayout.Label(
                unitLabel + "   |   " + colorLabel,
                _helpStyle,
                GUILayout.Width(370f));
            if (forcedTab >= 0)
            {
                if (_coffinF8Tab != forcedTab)
                {
                    _coffinScroll = Vector2.zero;
                }

                _coffinF8Tab = forcedTab;
            }
            else
            {
                int selectedTab = GUILayout.SelectionGrid(
                    _coffinF8Tab,
                    new[] { "Markers", "Gun Sight" },
                    2,
                    GUILayout.Width(370f));
                if (selectedTab != _coffinF8Tab)
                {
                    _coffinF8Tab = selectedTab;
                    _coffinScroll = Vector2.zero;
                }
            }

            _coffinScroll = GUILayout.BeginScrollView(
                _coffinScroll,
                GUILayout.Height(520f));
            if (_coffinF8Tab == 0)
            {
            GUILayout.Label("Marker Shapes");
            GUILayout.Label("Enemy Air Marker");
            DrawCoffinShapeGrid(_coffinEnemyShape);
            GUILayout.Space(5f);
            GUILayout.Label("Enemy Ground Marker");
            DrawCoffinShapeGrid(_coffinEnemyGroundShape);
            GUILayout.Space(5f);
            GUILayout.Label("Friendly Air Marker");
            DrawCoffinShapeGrid(_coffinFriendlyAirShape);
            GUILayout.Space(5f);
            GUILayout.Label("Friendly Ground Marker");
            DrawCoffinShapeGrid(_coffinFriendlyGroundShape);
            GUILayout.Space(5f);
            GUILayout.Label("Locked Marker");
            DrawCoffinShapeGrid(_coffinLockedShape);
            GUILayout.Space(6f);
            GUILayout.Label("Marker Style");

            if (_coffinMarkerSize != null)
            {
                _coffinMarkerSize.Value = Slider(
                    "Size",
                    _coffinMarkerSize.Value,
                    0.4f,
                    2.5f,
                    1f);
            }

            if (_coffinMarkerThickness != null)
            {
                _coffinMarkerThickness.Value = Slider(
                    "Thickness",
                    _coffinMarkerThickness.Value,
                    0.5f,
                    4f,
                    1.4f);
            }

            if (_coffinMarkerGap != null)
            {
                _coffinMarkerGap.Value = Slider(
                    "Gap",
                    _coffinMarkerGap.Value,
                    0.02f,
                    0.65f,
                    0.22f);
            }

            if (_coffinMarkerOpacity != null)
            {
                _coffinMarkerOpacity.Value = Slider(
                    "Opacity",
                    _coffinMarkerOpacity.Value,
                    0.1f,
                    1f,
                    0.95f);
            }

            if (_coffinLabelScale != null)
            {
                _coffinLabelScale.Value = Slider(
                    "Label Scale",
                    _coffinLabelScale.Value,
                    0.5f,
                    2f,
                    1f);
            }

            GUILayout.Space(8f);
            GUILayout.Label("AR Canopy hitmarker");
            DrawCoffinToggle(
                _coffinShowHitmarker,
                "Show Hitmarker",
                "Show a small square where a gun or weapon hit lands. " +
                "Uses the base game hit events; the game's Hit Markers option must be enabled.");
            if (_coffinHitmarkerSize != null)
            {
                _coffinHitmarkerSize.Value = Slider(
                    "Hitmarker Size",
                    _coffinHitmarkerSize.Value,
                    0.2f,
                    3f,
                    1f);
            }

            if (_coffinHitmarkerThickness != null)
            {
                _coffinHitmarkerThickness.Value = Slider(
                    "Hitmarker Thickness",
                    _coffinHitmarkerThickness.Value,
                    0.5f,
                    6f,
                    1.5f);
            }

            if (_coffinHitmarkerOpacity != null)
            {
                _coffinHitmarkerOpacity.Value = Slider(
                    "Hitmarker Opacity",
                    _coffinHitmarkerOpacity.Value,
                    0.1f,
                    1f,
                    1f);
            }

            if (_coffinHitmarkerDuration != null)
            {
                _coffinHitmarkerDuration.Value = Slider(
                    "Hitmarker Duration",
                    _coffinHitmarkerDuration.Value,
                    0.05f,
                    2f,
                    0.25f);
            }

            if (_coffinHitmarkerColor != null)
            {
                GUILayout.Label("Hitmarker Color");
                _coffinHitmarkerColor.Value = ColorSliders(
                    _coffinHitmarkerColor.Value);
            }
            }

            if (_coffinF8Tab == 1)
            {
            GUILayout.Space(8f);
            GUILayout.Label("Gun Sight");
            GUILayout.Label(
                "Lead/trail behavior follows the Nuclear Option gun sight / lag pip " +
                "menu option. Custom shapes and colors below affect only the drawing.",
                _helpStyle,
                GUILayout.Width(370f));
            GUILayout.Label("Boresight");
            DrawCoffinPipShapeGrid(_coffinBoresightShape, "Boresight Shape");
            if (_coffinBoresightSize != null)
            {
                _coffinBoresightSize.Value = Slider(
                    "Boresight Size",
                    _coffinBoresightSize.Value,
                    0.2f,
                    3f,
                    1f);
            }

            if (_coffinBoresightThickness != null)
            {
                _coffinBoresightThickness.Value = Slider(
                    "Boresight Thickness",
                    _coffinBoresightThickness.Value,
                    0.5f,
                    6f,
                    1.5f);
            }

            if (_coffinBoresightGap != null)
            {
                _coffinBoresightGap.Value = Slider(
                    "Boresight Gap",
                    _coffinBoresightGap.Value,
                    0.05f,
                    0.9f,
                    0.45f);
            }

            if (_coffinBoresightColor != null)
            {
                GUILayout.Label("Boresight Color");
                _coffinBoresightColor.Value = ColorSliders(
                    _coffinBoresightColor.Value);
            }

            GUILayout.Label("Pipper");
            DrawCoffinPipShapeGrid(_coffinPipperShape, "Pipper Shape");
            if (_coffinPipperSize != null)
            {
                _coffinPipperSize.Value = Slider(
                    "Pipper Size",
                    _coffinPipperSize.Value,
                    0.2f,
                    3f,
                    1f);
            }

            if (_coffinPipperThickness != null)
            {
                _coffinPipperThickness.Value = Slider(
                    "Pipper Thickness",
                    _coffinPipperThickness.Value,
                    0.5f,
                    6f,
                    1.5f);
            }

            if (_coffinPipperColor != null)
            {
                GUILayout.Label("Pipper Color");
                _coffinPipperColor.Value = ColorSliders(
                    _coffinPipperColor.Value);
            }

            GUILayout.Label("Connector and Behavior");
            DrawCoffinToggle(
                _coffinGunLine,
                "Gun Sight Line",
                "Draw the line between the boresight/target and the pipper.");
            if (_coffinGunLineThickness != null)
            {
                _coffinGunLineThickness.Value = Slider(
                    "Gun Line Thickness",
                    _coffinGunLineThickness.Value,
                    0.5f,
                    6f,
                    1.2f);
            }

            if (_coffinGunLineColor != null)
            {
                GUILayout.Label("Gun Line Color");
                _coffinGunLineColor.Value = ColorSliders(
                    _coffinGunLineColor.Value);
            }

            if (_coffinGunSnapPixels != null)
            {
                _coffinGunSnapPixels.Value = Slider(
                    "Snap Pixels",
                    _coffinGunSnapPixels.Value,
                    2f,
                    80f,
                    18f);
            }

            if (_coffinGunShootColor != null)
            {
                GUILayout.Label("Gun SHOOT Color");
                _coffinGunShootColor.Value = ColorSliders(
                    _coffinGunShootColor.Value);
            }

            if (_coffinGunPipOpacity != null)
            {
                _coffinGunPipOpacity.Value = Slider(
                    "Gun Sight Opacity",
                    _coffinGunPipOpacity.Value,
                    0.1f,
                    1f,
                    1f);
            }

            }

            if (_coffinF8Tab == 0)
            {
            GUILayout.Space(5f);
            GUILayout.Label("Marker Colors");
            if (_coffinPresetMarkerColors != null)
            {
                _coffinPresetMarkerColors.Value = GUILayout.Toggle(
                    _coffinPresetMarkerColors.Value,
                    "Use Color Preset for marker colors");
            }

            if (_coffinColorPresetEntry != null &&
                _coffinColorPresetEntry.Value != ColorPreset.Custom &&
                (_coffinPresetMarkerColors == null ||
                 _coffinPresetMarkerColors.Value))
            {
                GUILayout.Label(
                    "The active color preset overrides the marker colors below.",
                    _helpStyle,
                    GUILayout.Width(370f));
            }

            if (_coffinMarkerColor != null)
            {
                GUILayout.Label("Enemy Air Color");
                _coffinMarkerColor.Value = ColorSliders(
                    _coffinMarkerColor.Value);
            }

            if (_coffinEnemyGroundColor != null)
            {
                GUILayout.Label("Enemy Ground Color");
                _coffinEnemyGroundColor.Value = ColorSliders(
                    _coffinEnemyGroundColor.Value);
            }

            if (_coffinFriendlyColor != null)
            {
                GUILayout.Label("Friendly Color");
                _coffinFriendlyColor.Value = ColorSliders(
                    _coffinFriendlyColor.Value);
            }

            if (_coffinLockedColor != null)
            {
                GUILayout.Label("Locked Color");
                _coffinLockedColor.Value = ColorSliders(
                    _coffinLockedColor.Value);
            }

            GUILayout.Space(5f);
            GUILayout.Label("Visibility and Labels");
            DrawCoffinToggle(
                _coffinShowFriendly,
                "Draw Friendly Markers",
                "Draw friendly air and ground markers. F10 Include Friendly Markers controls whether friendly contacts are tracked.");
            DrawCoffinToggle(
                _coffinShowGround,
                "Show Ground Markers",
                "Show ground target markers.");
            DrawCoffinToggle(
                _coffinShowName,
                "Show Name",
                "Show the player, unit, or aircraft name.");
            DrawCoffinToggle(
                _coffinShowRange,
                "Show Range",
                "Show target range.");
            DrawCoffinToggle(
                _coffinShowType,
                "Show Type",
                "Show the aircraft type when it differs from the name.");
            DrawCoffinToggle(
                _coffinShowLockedLabel,
                "Show LOCKED",
                "Show a LOCKED label under selected targets.");

            GUILayout.Space(8f);
            if (GUILayout.Button(
                    "Reset AR Canopy Marker Defaults",
                    GUILayout.Width(230f)))
            {
                ResetCoffinMarkerDefaults();
            }

            GUILayout.Label(
                "Shapes are drawn as compact TGP-style gates and brackets. " +
                "The locked style is intentionally more assertive than the " +
                "ordinary enemy marker.",
                _helpStyle,
                GUILayout.Width(370f));
            }
            GUILayout.EndScrollView();
        }

        private void DrawCoffinShapeGrid(
            ConfigEntry<CoffinMarkerShape> entry)
        {
            if (entry == null)
            {
                return;
            }

            CoffinMarkerShape[] shapes =
                (CoffinMarkerShape[])Enum.GetValues(
                    typeof(CoffinMarkerShape));
            string[] names = new string[shapes.Length];
            for (int i = 0; i < shapes.Length; i++)
            {
                names[i] = CoffinMarkerRenderer.DisplayName(shapes[i]);
            }

            int selected = Array.IndexOf(shapes, entry.Value);
            int updated = GUILayout.SelectionGrid(
                selected,
                names,
                3,
                GUILayout.Width(370f));
            if (updated != selected && updated >= 0)
            {
                entry.Value = shapes[updated];
            }
        }

        private void DrawCoffinGunMode(
            ConfigEntry<CoffinGunSightMode> entry)
        {
            if (entry == null)
            {
                return;
            }

            CoffinGunSightMode[] modes =
                (CoffinGunSightMode[])Enum.GetValues(
                    typeof(CoffinGunSightMode));
            string[] names = { "Game Setting", "Lead", "Trail (Lag)" };
            int selected = Array.IndexOf(modes, entry.Value);
            int updated = GUILayout.SelectionGrid(
                selected,
                names,
                names.Length,
                GUILayout.Width(370f));
            if (updated != selected && updated >= 0 &&
                updated < modes.Length)
            {
                entry.Value = modes[updated];
            }
        }

        private void DrawCoffinPipShapeGrid(
            ConfigEntry<CoffinPipShape> entry,
            string label)
        {
            if (entry == null)
            {
                return;
            }

            CoffinPipShape[] shapes =
                (CoffinPipShape[])Enum.GetValues(
                    typeof(CoffinPipShape));
            string[] names = new string[shapes.Length];
            for (int i = 0; i < shapes.Length; i++)
            {
                names[i] = shapes[i].ToString();
            }

            GUILayout.Label(label);
            int selected = Array.IndexOf(shapes, entry.Value);
            int updated = GUILayout.SelectionGrid(
                selected,
                names,
                3,
                GUILayout.Width(370f));
            if (updated != selected && updated >= 0 &&
                updated < shapes.Length)
            {
                entry.Value = shapes[updated];
            }
        }

        private void DrawCoffinGunPipPreview()
        {
            Rect rect = GUILayoutUtility.GetRect(
                360f,
                160f,
                GUILayout.ExpandWidth(true));
            DrawCoffinGunPreview(rect);
        }

        private void DrawCoffinGunPreview(Rect rect)
        {
            CoffinGunPipSettings settings =
                new CoffinGunPipSettings();
            GetCoffinGunPipSettings(settings);
            PreviewFill(
                rect,
                new Color(0.025f, 0.03f, 0.025f, 1f));
            float scale = Mathf.Max(
                0.7f,
                Mathf.Min(rect.width, rect.height) / 360f);
            Vector2 center = rect.center;
            float opacity = Mathf.Clamp01(settings.Opacity);
            Color boresightColor = settings.BoresightColor;
            boresightColor.a *= opacity;
            Color pipperColor = settings.PipperColor;
            pipperColor.a *= opacity;
            Color lineColor = settings.LineColor;
            lineColor.a *= opacity;
            float boresightSize = Mathf.Max(
                6f,
                settings.BoresightSize * 26f * scale);
            float pipperSize = Mathf.Max(
                4f,
                settings.PipperSize * 12f * scale);
            CoffinHudRenderer.DrawPipShape(
                center,
                settings.BoresightShape,
                boresightSize,
                Mathf.Clamp(
                    settings.BoresightThickness * scale,
                    1f,
                    boresightSize * 0.2f),
                settings.BoresightGap,
                boresightColor);
            Vector2 pipper = center + new Vector2(
                96f * scale,
                -14f * scale);
            if (settings.ShowLine)
            {
                PreviewLineBetween(
                    center,
                    pipper,
                    Mathf.Max(1f, settings.LineThickness * scale),
                    lineColor);
            }

            CoffinHudRenderer.DrawPipShape(
                pipper,
                settings.PipperShape,
                pipperSize,
                Mathf.Clamp(
                    settings.PipperThickness * scale,
                    1f,
                    pipperSize * 0.2f),
                settings.BoresightGap,
                pipperColor);
            GUI.Label(
                new Rect(
                    rect.x + 8f,
                    rect.y + 4f,
                    rect.width - 16f,
                    18f),
                settings.Mode + "  |  boresight " +
                settings.BoresightShape + "  |  pipper " +
                settings.PipperShape,
                _helpStyle);
        }

        private static void PreviewFill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void PreviewLine(Rect rect, Color color)
        {
            PreviewFill(rect, color);
        }

        private static void PreviewLineBetween(
            Vector2 a,
            Vector2 b,
            float thickness,
            Color color)
        {
            Vector2 delta = b - a;
            float length = delta.magnitude;
            if (length < 0.1f)
            {
                return;
            }

            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            try
            {
                GUIUtility.RotateAroundPivot(angle, a);
                GUI.color = color;
                GUI.DrawTexture(
                    new Rect(
                        a.x,
                        a.y - thickness * 0.5f,
                        length,
                        Mathf.Max(1f, thickness)),
                    Texture2D.whiteTexture);
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
            }
        }

        private static void PreviewCircle(
            Vector2 center,
            float radius,
            float thickness,
            Color color)
        {
            const int segments = 24;
            Vector2 previous = center + new Vector2(radius, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector2 current = center + new Vector2(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius);
                PreviewLineBetween(
                    previous,
                    current,
                    thickness,
                    color);
                previous = current;
            }
        }

        private void DrawCoffinPreview()
        {
            if (_coffinF8Tab == 1)
            {
                GUILayout.Label("Gun Sight Preview");
                Rect gunRect = GUILayoutUtility.GetRect(
                    360f,
                    360f,
                    GUILayout.ExpandWidth(true));
                DrawCoffinGunPreview(gunRect);
                GUILayout.Label(
                    "Preview reflects the current boresight/pipper shape, size, " +
                    "thickness, colors, opacity, and connector line. The in-game " +
                    "offset is driven by the target solution.",
                    _helpStyle,
                    GUILayout.Width(360f));
                return;
            }

            GUILayout.Label("Marker Preview");
            Rect rect = GUILayoutUtility.GetRect(
                360f,
                360f,
                GUILayout.ExpandWidth(true));
            CoffinMarkerSettings settings = new CoffinMarkerSettings();
            GetCoffinMarkerSettings(settings);
            CoffinMarkerRenderer.DrawPreview(rect, settings);
            GUILayout.Label(
                "Enemy air, enemy ground, friendly ground, and locked target markers.",
                _helpStyle,
                GUILayout.Width(360f));
        }

        private static void DrawCoffinToggle(
            ConfigEntry<bool> entry,
            string label,
            string tooltip)
        {
            if (entry == null)
            {
                return;
            }

            bool value = GUILayout.Toggle(
                entry.Value,
                new GUIContent(label, tooltip));
            if (value != entry.Value)
            {
                entry.Value = value;
            }
        }

        private void ResetCoffinMarkerDefaults()
        {
            if (_coffinEnemyShape != null)
            {
                _coffinEnemyShape.Value = CoffinMarkerShape.Gate;
            }

            if (_coffinEnemyGroundShape != null)
            {
                _coffinEnemyGroundShape.Value = CoffinMarkerShape.TreadGate;
            }

            if (_coffinFriendlyAirShape != null)
            {
                _coffinFriendlyAirShape.Value = CoffinMarkerShape.CircleGate;
            }

            if (_coffinFriendlyGroundShape != null)
            {
                _coffinFriendlyGroundShape.Value = CoffinMarkerShape.ReconBox;
            }

            if (_coffinLockedShape != null)
            {
                _coffinLockedShape.Value = CoffinMarkerShape.CornerLock;
            }

            if (_coffinMarkerSize != null)
            {
                _coffinMarkerSize.Value = 1f;
            }

            if (_coffinMarkerThickness != null)
            {
                _coffinMarkerThickness.Value = 1.4f;
            }

            if (_coffinMarkerGap != null)
            {
                _coffinMarkerGap.Value = 0.22f;
            }

            if (_coffinMarkerOpacity != null)
            {
                _coffinMarkerOpacity.Value = 0.95f;
            }

            if (_coffinMarkerColor != null)
            {
                _coffinMarkerColor.Value = new Color(0.35f, 1f, 0.52f, 1f);
            }

            if (_coffinEnemyGroundColor != null)
            {
                _coffinEnemyGroundColor.Value = new Color(1f, 0.72f, 0.22f, 1f);
            }

            if (_coffinFriendlyColor != null)
            {
                _coffinFriendlyColor.Value = new Color(0.2f, 0.68f, 1f, 1f);
            }

            if (_coffinLockedColor != null)
            {
                _coffinLockedColor.Value = new Color(1f, 0.55f, 0.18f, 1f);
            }

            if (_coffinShowFriendly != null)
            {
                _coffinShowFriendly.Value = true;
            }

            if (_coffinShowGround != null)
            {
                _coffinShowGround.Value = true;
            }

            if (_coffinShowName != null)
            {
                _coffinShowName.Value = true;
            }

            if (_coffinShowRange != null)
            {
                _coffinShowRange.Value = true;
            }

            if (_coffinShowType != null)
            {
                _coffinShowType.Value = false;
            }

            if (_coffinShowLockedLabel != null)
            {
                _coffinShowLockedLabel.Value = true;
            }

            if (_coffinLabelScale != null)
            {
                _coffinLabelScale.Value = 1f;
            }

            if (_coffinShowHitmarker != null)
            {
                _coffinShowHitmarker.Value = true;
            }

            if (_coffinHitmarkerColor != null)
            {
                _coffinHitmarkerColor.Value = Color.white;
            }

            if (_coffinHitmarkerSize != null)
            {
                _coffinHitmarkerSize.Value = 1f;
            }

            if (_coffinHitmarkerThickness != null)
            {
                _coffinHitmarkerThickness.Value = 1.5f;
            }

            if (_coffinHitmarkerOpacity != null)
            {
                _coffinHitmarkerOpacity.Value = 1f;
            }

            if (_coffinHitmarkerDuration != null)
            {
                _coffinHitmarkerDuration.Value = 0.25f;
            }

            if (_coffinGunSightMode != null)
            {
                _coffinGunSightMode.Value = CoffinGunSightMode.GameSetting;
            }

            if (_coffinBoresightShape != null)
            {
                _coffinBoresightShape.Value = CoffinPipShape.Cross;
            }

            if (_coffinBoresightSize != null)
            {
                _coffinBoresightSize.Value = 1f;
            }

            if (_coffinBoresightThickness != null)
            {
                _coffinBoresightThickness.Value = 1.5f;
            }

            if (_coffinBoresightGap != null)
            {
                _coffinBoresightGap.Value = 0.45f;
            }

            if (_coffinBoresightColor != null)
            {
                _coffinBoresightColor.Value =
                    new Color(0.35f, 1f, 0.52f, 1f);
            }

            if (_coffinPipperShape != null)
            {
                _coffinPipperShape.Value = CoffinPipShape.Ring;
            }

            if (_coffinPipperSize != null)
            {
                _coffinPipperSize.Value = 1f;
            }

            if (_coffinPipperThickness != null)
            {
                _coffinPipperThickness.Value = 1.5f;
            }

            if (_coffinPipperColor != null)
            {
                _coffinPipperColor.Value =
                    new Color(0.35f, 1f, 0.52f, 1f);
            }

            if (_coffinGunLine != null)
            {
                _coffinGunLine.Value = true;
            }

            if (_coffinGunLineThickness != null)
            {
                _coffinGunLineThickness.Value = 1.2f;
            }

            if (_coffinGunLineColor != null)
            {
                _coffinGunLineColor.Value =
                    new Color(0.35f, 1f, 0.52f, 0.55f);
            }

            if (_coffinGunSnapPixels != null)
            {
                _coffinGunSnapPixels.Value = 18f;
            }

            if (_coffinGunShootColor != null)
            {
                _coffinGunShootColor.Value =
                    new Color(1f, 0.82f, 0.22f, 1f);
            }

            if (_coffinGunPipOpacity != null)
            {
                _coffinGunPipOpacity.Value = 1f;
            }

            _config.Save();
        }

        private void DrawContourSettings()
        {
            GUILayout.Label("Target contour and outline style");
            GUILayout.Label(
                "These settings control the true target silhouette and the selected-target " +
                "contour overlay. They mirror the corresponding F10 > Targets entries.",
                _helpStyle,
                GUILayout.Width(345f));

            GUILayout.BeginHorizontal();
            GUILayout.Label("Target Outline Style");
            if (GUILayout.Button(
                    new GUIContent(
                        "Reset",
                        "Restore the default Target Outline Style."),
                    GUILayout.Width(52f)))
            {
                _styleEntry.Value = (TargetOutlineStyle)_styleEntry.DefaultValue;
                _config.Save();
            }

            GUILayout.EndHorizontal();
            TargetOutlineStyle[] styleValues =
                (TargetOutlineStyle[])Enum.GetValues(typeof(TargetOutlineStyle));
            string[] styleNames = Enum.GetNames(typeof(TargetOutlineStyle));
            int selectedStyle = Array.IndexOf(styleValues, _styleEntry.Value);
            int newStyle = GUILayout.SelectionGrid(
                selectedStyle,
                styleNames,
                3,
                GUILayout.Width(345f));
            if (newStyle != selectedStyle)
            {
                _styleEntry.Value = styleValues[newStyle];
                _config.Save();
            }

            _contourScroll = GUILayout.BeginScrollView(
                _contourScroll,
                GUILayout.Width(345f),
                GUILayout.Height(430f));

            TargetContourScope previousScope = _contourScope.Value;
            Color previousColor = _contourColor.Value;
            float previousThickness = _contourThickness.Value;
            float previousOpacity = _contourOpacity.Value;
            int previousMaxTargets = _contourMaxTargets.Value;

            if (_contourOverlay != null)
            {
                GUILayout.BeginHorizontal();
                bool selectedOverlay = GUILayout.Toggle(
                    _contourOverlay.Value,
                    new GUIContent(
                        "Selected Target Contour",
                        "Draw the target contour overlay in the FLIR/HMD display, independently of the marker style. The contour scope chooses which targets are outlined."));
                if (GUILayout.Button(
                        new GUIContent(
                            "Reset",
                            "Restore the default: enabled."),
                        GUILayout.Width(52f)))
                {
                    selectedOverlay = (bool)_contourOverlay.DefaultValue;
                }

                GUILayout.EndHorizontal();
                if (selectedOverlay != _contourOverlay.Value)
                {
                    _contourOverlay.Value = selectedOverlay;
                    _config.Save();
                }
            }

            _contourScope.Value = ContourEnum(
                "FLIR Contour Scope",
                _contourScope.Value,
                2,
                (TargetContourScope)_contourScope.DefaultValue);
            _contourColor.Value = ContourColor(
                "Contour Color",
                _contourColor.Value,
                (Color)_contourColor.DefaultValue);
            _contourThickness.Value = ContourSlider(
                "Contour Thickness",
                _contourThickness.Value,
                1f,
                4f,
                (float)_contourThickness.DefaultValue);
            _contourOpacity.Value = ContourSlider(
                "Contour Opacity",
                _contourOpacity.Value,
                0f,
                1f,
                (float)_contourOpacity.DefaultValue);
            GUILayout.BeginHorizontal();
            bool flipY = GUILayout.Toggle(
                _contourMaskFlipY.Value,
                new GUIContent(
                    "Flip Contour Mask Y",
                    "Flip the contour mask vertically for cameras with inverted Y."));
            if (GUILayout.Button(
                    new GUIContent("Reset", "Restore the default."),
                    GUILayout.Width(52f)))
            {
                flipY = (bool)_contourMaskFlipY.DefaultValue;
            }

            GUILayout.EndHorizontal();
            if (flipY != _contourMaskFlipY.Value)
            {
                _contourMaskFlipY.Value = flipY;
                _config.Save();
            }

            GUILayout.BeginHorizontal();
            bool keepPrevious = GUILayout.Toggle(
                _contourKeepPrevious.Value,
                new GUIContent(
                    "Keep Previous Contours",
                    "Keep the last valid contour when the mask is temporarily empty."));
            if (GUILayout.Button(
                    new GUIContent("Reset", "Restore the default."),
                    GUILayout.Width(52f)))
            {
                keepPrevious = (bool)_contourKeepPrevious.DefaultValue;
            }

            GUILayout.EndHorizontal();
            if (keepPrevious != _contourKeepPrevious.Value)
            {
                _contourKeepPrevious.Value = keepPrevious;
                _config.Save();
            }

            _contourMaxTargets.Value = ContourInt(
                "Max Contour Targets",
                _contourMaxTargets.Value,
                1,
                64,
                (int)_contourMaxTargets.DefaultValue);

            if (_contourScope.Value != previousScope ||
                _contourColor.Value != previousColor ||
                !Mathf.Approximately(_contourThickness.Value, previousThickness) ||
                !Mathf.Approximately(_contourOpacity.Value, previousOpacity) ||
                _contourMaxTargets.Value != previousMaxTargets)
            {
                _config.Save();
            }

            GUILayout.EndScrollView();
        }

        private void DrawContourActions()
        {
            GUILayout.Space(6f);
            if (GUILayout.Button(new GUIContent(
                    "Set Target Style: Contour",
                    "Set Target Outline Style to Contour so targets use the true mesh silhouette mask. The Selected Target Contour overlay works independently of this setting.")))
            {
                _styleEntry.Value = TargetOutlineStyle.Contour;
                _config.Save();
                _presetStatus = "Target Outline Style set to Contour.";
            }

            if (GUILayout.Button(new GUIContent(
                    "Set Target Style: Corner Brackets",
                    "Set Target Outline Style back to the procedural corner-bracket marker.")))
            {
                _styleEntry.Value = TargetOutlineStyle.CornerBrackets;
                _config.Save();
                _presetStatus = "Target Outline Style set to Corner Brackets.";
            }

            if (GUILayout.Button(new GUIContent(
                    "Reset Contour Defaults",
                    "Restore the selected-target overlay and every contour value to its factory default.")))
            {
                if (_contourOverlay != null)
                {
                    _contourOverlay.Value = (bool)_contourOverlay.DefaultValue;
                }

                _contourScope.Value = (TargetContourScope)_contourScope.DefaultValue;
                _contourColor.Value = (Color)_contourColor.DefaultValue;
                _contourThickness.Value = (float)_contourThickness.DefaultValue;
                _contourOpacity.Value = (float)_contourOpacity.DefaultValue;
                _contourSmoothing.Value = (float)_contourSmoothing.DefaultValue;
                _contourMaskFlipY.Value = (bool)_contourMaskFlipY.DefaultValue;
                _contourKeepPrevious.Value = (bool)_contourKeepPrevious.DefaultValue;
                _contourMaxTargets.Value = (int)_contourMaxTargets.DefaultValue;
                _config.Save();
                _presetStatus = "Contour defaults restored.";
            }

            GUILayout.Label(
                "Contour Scope: Off disables the mask. Selected Target follows the " +
                "locked target. Target List includes all listed targets. All Known " +
                "also includes observed tracking contacts. FLIR defaults to Selected " +
                "Target. Contours are drawn in the FLIR/HMD display.",
                _helpStyle,
                GUILayout.Width(420f));

            if (!string.IsNullOrEmpty(_presetStatus))
            {
                GUILayout.Label(_presetStatus);
            }
        }

        private TargetContourScope ContourEnum(
            string label,
            TargetContourScope value,
            int columns,
            TargetContourScope defaultValue)
        {
            GUILayout.Label(Tip(label, ContourTooltip(label)));
            TargetContourScope[] values =
                (TargetContourScope[])Enum.GetValues(typeof(TargetContourScope));
            string[] names = Enum.GetNames(typeof(TargetContourScope));
            int index = Array.IndexOf(values, value);
            GUILayout.BeginHorizontal();
            int selected = GUILayout.SelectionGrid(index, names, columns);
            bool reset = GUILayout.Button(
                new GUIContent(
                    "Reset",
                    "Restore " + defaultValue + "."),
                GUILayout.Width(52f));
            GUILayout.EndHorizontal();
            if (reset)
            {
                return defaultValue;
            }

            return selected == index
                ? value
                : values[selected];
        }

        private float ContourSlider(
            string label,
            float value,
            float min,
            float max,
            float defaultValue)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Tip(label, ContourTooltip(label)), GUILayout.Width(145f));
            float updated = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.Label(updated.ToString("0.00"), GUILayout.Width(40f));
            bool reset = GUILayout.Button(
                new GUIContent(
                    "Reset",
                    "Restore " + defaultValue.ToString("0.###") + "."),
                GUILayout.Width(52f));
            GUILayout.EndHorizontal();
            if (reset)
            {
                updated = defaultValue;
            }

            return updated;
        }

        private int ContourInt(
            string label,
            int value,
            int min,
            int max,
            int defaultValue)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Tip(label, ContourTooltip(label)), GUILayout.Width(145f));
            int updated = Mathf.RoundToInt(
                GUILayout.HorizontalSlider(value, min, max));
            GUILayout.Label(updated.ToString(), GUILayout.Width(40f));
            bool reset = GUILayout.Button(
                new GUIContent(
                    "Reset",
                    "Restore " + defaultValue + "."),
                GUILayout.Width(52f));
            GUILayout.EndHorizontal();
            if (reset)
            {
                updated = defaultValue;
            }

            return updated;
        }

        private Color ContourColor(
            string label,
            Color color,
            Color defaultValue)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Tip(label, ContourTooltip(label)));
            bool reset = GUILayout.Button(
                new GUIContent(
                    "Reset",
                    "Restore #" + ColorUtility.ToHtmlStringRGBA(defaultValue) + "."),
                GUILayout.Width(52f));
            GUILayout.EndHorizontal();
            if (reset)
            {
                color = defaultValue;
            }

            Color updated = ColorSliders(color);
            return updated;
        }

        private static string ContourTooltip(string label)
        {
            switch (label)
            {
                case "Contour Scope":
                case "FLIR Contour Scope":
                    return "Contour scope in FLIR. Off disables the mask. Selected Target follows the locked target. Target List includes all listed targets. All Known also includes observed tracking contacts.";
                case "Contour Color":
                    return "Contour tint color.";
                case "Contour Thickness":
                    return "Contour outline thickness in texture pixels.";
                case "Contour Opacity":
                    return "Contour opacity multiplier.";
                case "Mask Smoothing":
                    return "Soften the mask edge before compositing.";
                case "Flip Contour Mask Y":
                    return "Flip the contour mask vertically for cameras with inverted Y.";
                case "Keep Previous Contours":
                    return "Keep the last valid contour when the mask is temporarily empty.";
                case "Max Contour Targets":
                    return "Maximum number of targets rendered into the contour mask.";
                default:
                    return label;
            }
        }

        private void DrawShapeList()
        {
            GUILayout.Label("Shapes");

            _shapeScroll = GUILayout.BeginScrollView(
                _shapeScroll,
                GUILayout.Width(325f),
                GUILayout.Height(190f));

            for (int i = 0; i < _preset.Shapes.Count; i++)
            {
                CrosshairShape shape = _preset.Shapes[i];
                if (shape == null)
                {
                    continue;
                }

                GUILayout.BeginHorizontal();
                bool enabled = GUILayout.Toggle(shape.Enabled, string.Empty, GUILayout.Width(20f));
                if (enabled != shape.Enabled)
                {
                    shape.Enabled = enabled;
                    MarkDirty();
                }

                string typeName = GetShapeName(shape.Type);
                if (GUILayout.Button(
                    new GUIContent(
                        (i == _selectedShape ? "> " : string.Empty) + typeName,
                        "Select this " + typeName + " shape to edit."),
                    GUILayout.Width(180f)))
                {
                    _selectedShape = i;
                    _shapePickerOpen = false;
                }

                if (GUILayout.Button(
                        new GUIContent("X", "Delete this shape from the preset."),
                        GUILayout.Width(26f)))
                {
                    _preset.Shapes.RemoveAt(i);
                    if (_selectedShape >= _preset.Shapes.Count)
                    {
                        _selectedShape = _preset.Shapes.Count - 1;
                    }
                    MarkDirty();
                    break;
                }

                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();

            GUILayout.Label("Add shape");
            int addIndex = GUILayout.SelectionGrid(-1, ShapeContents(), 4);
            if (addIndex >= 0 && addIndex < ShapeOptions.Length)
            {
                AddShape(ShapeOptions[addIndex].Type);
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(new GUIContent(
                    "Reset Default",
                    "Replace the current preset with the built-in Octagon, Ring, and Caret marker.")))
            {
                LoadDefaultPreset();
                MarkDirty();
            }

            if (GUILayout.Button(new GUIContent(
                    "Clear All",
                    "Remove every shape from the current preset.")))
            {
                _preset.Shapes.Clear();
                _presetSource = "edited";
                _selectedShape = -1;
                MarkDirty();
            }

            GUILayout.EndHorizontal();
        }

        private void DrawSelectedShape()
        {
            GUILayout.Space(6f);
            GUILayout.Label("Selected shape");

            if (_selectedShape < 0 || _selectedShape >= _preset.Shapes.Count)
            {
                GUILayout.Label("Select a shape to edit.");
                return;
            }

            CrosshairShape shape = _preset.Shapes[_selectedShape];
            if (shape == null)
            {
                GUILayout.Label("Invalid shape.");
                return;
            }

            int shapeIndex = ShapeIndexForType(shape.Type);
            string shapeTypeName = GetShapeName(shape.Type);
            if (GUILayout.Button(
                    new GUIContent(
                        "Type: " + shapeTypeName,
                        "Choose the shape type. The picker stays collapsed to keep the editor compact."),
                    GUILayout.Width(325f)))
            {
                _shapePickerOpen = !_shapePickerOpen;
            }

            if (_shapePickerOpen)
            {
                _shapeTypeScroll = GUILayout.BeginScrollView(
                    _shapeTypeScroll,
                    GUILayout.Width(325f),
                    GUILayout.Height(120f));
                int newIndex = GUILayout.SelectionGrid(
                    shapeIndex,
                    ShapeContents(),
                    3);
                GUILayout.EndScrollView();
                if (newIndex >= 0)
                {
                    _shapePickerOpen = false;
                    if (newIndex < ShapeOptions.Length &&
                        newIndex != shapeIndex)
                    {
                        shape.Type = (int)ShapeOptions[newIndex].Type;
                        if (IsPngShape(shape.Type) &&
                            string.IsNullOrEmpty(shape.PngPath))
                        {
                            shape.PngPath = _pngPath.Value ?? string.Empty;
                        }

                        MarkDirty();
                    }
                }
            }

            EnsureShapeDimensions(shape);
            _shapeEditorScroll = GUILayout.BeginScrollView(
                _shapeEditorScroll,
                GUILayout.Width(325f),
                GUILayout.Height(300f));
            CrosshairShape defaults = NewShape((CrosshairShapeType)shape.Type);
            if (shape.Type == (int)CrosshairShapeType.Dot)
            {
                float dotSize = Slider(
                    "Size",
                    shape.Width > 0f ? shape.Width : shape.Size,
                    0.02f,
                    0.12f,
                    defaults.Width);
                if (!Mathf.Approximately(dotSize, shape.Width) ||
                    !Mathf.Approximately(dotSize, shape.Height))
                {
                    shape.Size = dotSize;
                    shape.Width = dotSize;
                    shape.Height = dotSize;
                    MarkDirty();
                }
            }
            else
            {
                shape.Width = Slider(
                    "Width",
                    shape.Width,
                    0.02f,
                    1.2f,
                    defaults.Width);
                shape.Height = Slider(
                    "Height",
                    shape.Height,
                    0.02f,
                    1.2f,
                    defaults.Height);
            }
            if (!IsPngShape(shape.Type))
            {
                shape.Border = Slider(
                    "Border Width",
                    shape.Border,
                    0.002f,
                    0.3f,
                    defaults.Border);
            }
            if (ShapeUsesCornerRadius(shape.Type))
            {
                shape.CornerRadius = Slider(
                    "Corner Radius",
                    shape.CornerRadius,
                    0f,
                    0.5f,
                    0f);
            }

            if (ShapeUsesGap(shape.Type))
            {
                shape.Gap = Slider(
                    "Gap",
                    shape.Gap,
                    0f,
                    0.8f,
                    defaults.Gap);
            }

            if (ShapeUsesDashCount(shape.Type))
            {
                shape.DashCount = Mathf.RoundToInt(
                    Slider(
                        "Dash Count",
                        shape.DashCount,
                        2f,
                        48f,
                        defaults.DashCount));
            }

            shape.OffsetX = Slider(
                "Offset X",
                shape.OffsetX,
                -0.8f,
                0.8f,
                0f);
            shape.OffsetY = Slider(
                "Offset Y",
                shape.OffsetY,
                -0.8f,
                0.8f,
                0f);
            shape.Rotation = Slider(
                "Rotation",
                shape.Rotation,
                -180f,
                180f,
                0f);
            _preset.TargetScale = Slider(
                "Target Scale",
                _preset.TargetScale,
                0.25f,
                4f,
                1f);

            GUILayout.Label("Color");
            shape.Color = ColorSliders(shape.Color);
            if (GUILayout.Button(new GUIContent(
                    "Reset Color",
                    "Restore this shape's color to white.")))
            {
                shape.Color = Color.white;
                MarkDirty();
            }

            if (IsPngShape(shape.Type))
            {
                GUILayout.Label("PNG layer path");
                GUILayout.BeginHorizontal();
                string path = GUILayout.TextField(
                    shape.PngPath ?? string.Empty,
                    GUILayout.ExpandWidth(true));
                if (GUILayout.Button(
                        new GUIContent(
                            "Reset",
                            "Restore the configured PNG path."),
                        GUILayout.Width(52f)))
                {
                    path = _pngPath.Value ?? string.Empty;
                }

                GUILayout.EndHorizontal();
                if (!string.Equals(path, shape.PngPath, StringComparison.Ordinal))
                {
                    shape.PngPath = path;
                    MarkDirty();
                }

                if (GUILayout.Button(new GUIContent(
                        "Reload This PNG",
                        "Reload this layer's PNG from the entered path.")))
                {
                    Texture2D texture = LoadPngTexture(shape.PngPath, true);
                    if (texture != null)
                    {
                        MarkDirty();
                    }
                }
            }

            GUILayout.Space(4f);
            if (GUILayout.Button(new GUIContent(
                    "Reset Shape Settings",
                    "Restore every setting on this shape to its default value.")))
            {
                ResetShapeSettings(shape);
            }

            GUILayout.EndScrollView();
        }

        private void DrawPreview()
        {
            if (_previewDirty)
            {
                RebuildMarkerTexture();
            }

            GUILayout.Label("Preview");

            Rect rect = GUILayoutUtility.GetRect(256f, 256f);
            Color previous = GUI.color;
            GUI.color = new Color(0.10f, 0.10f, 0.10f, 1f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, false);
            GUI.color = previous;

            if (_previewTexture != null)
            {
                GUI.DrawTexture(rect, _previewTexture, ScaleMode.ScaleToFit, false);
            }

            if (_previewVisiblePixels == 0)
            {
                GUILayout.Label("Marker is empty.");
            }
            else if (_previewOpaquePixels > MarkerSize * MarkerSize * 0.95f)
            {
                GUILayout.Label("Marker is fully opaque; check the shape settings.");
            }

            if (_preset.UseTargetColor)
            {
                GUILayout.Label(
                    "Runtime tint uses the target color. Disable Tint with " +
                    "Target Color for full-color PNG markers.");
            }
            else
            {
                GUILayout.Label(
                    "Preview and runtime use the marker's own colors " +
                    "(full color).");
            }
        }

        private void DrawGlobalSettings()
        {
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            bool useTargetColor = GUILayout.Toggle(
                _preset.UseTargetColor,
                new GUIContent(
                    "Tint with target color",
                    "Off keeps the marker's own colors. This is the default for PNG markers. On uses the configured target marker color."));
            if (useTargetColor != _preset.UseTargetColor)
            {
                _preset.UseTargetColor = useTargetColor;
                MarkDirty();
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Reset",
                        "Restore full-color marker rendering (tint off)."),
                    GUILayout.Width(52f)))
            {
                if (_preset.UseTargetColor)
                {
                    _preset.UseTargetColor = false;
                    MarkDirty();
                }
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            _pauseWhileEditing.Value = GUILayout.Toggle(
                _pauseWhileEditing.Value,
                new GUIContent(
                    "Pause game while editor is open",
                    "Set Time.timeScale to zero while the F8 editor is open."));
            if (GUILayout.Button(
                    new GUIContent(
                        "Reset",
                        "Restore the default pause behavior."),
                    GUILayout.Width(52f)))
            {
                _pauseWhileEditing.Value = (bool)_pauseWhileEditing.DefaultValue;
            }

            GUILayout.EndHorizontal();

            if (GUILayout.Button(new GUIContent(
                    "Apply Marker",
                    "Rebuild the marker texture and set Target Outline Style to Custom Texture.")))
            {
                ApplyMarker();
            }

            GUILayout.Label(
                "PNG import, PNG layers, tint, and Apply are on the " +
                "Custom PNG page. Marker shapes are on Marker Builder.",
                GUI.skin.box);
        }

        private void DrawPngControls()
        {
            GUILayout.Space(4f);
            GUILayout.Label("PNG marker import");
            GUIStyle helpStyle = new GUIStyle(GUI.skin.box);
            helpStyle.wordWrap = true;
            GUILayout.Label(
                "PNG folder: " + CrosshairRoot +
                "\nImported PNG markers use full color by default. " +
                "Use target color to tint them.",
                helpStyle,
                GUILayout.Width(400f));

            string[] pngFiles = null;
            try
            {
                EnsureDirectories();
                pngFiles = Directory.GetFiles(CrosshairRoot, "*.png");
                Array.Sort(pngFiles, StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                pngFiles = null;
            }

            if (pngFiles != null && pngFiles.Length > 0)
            {
                GUILayout.Label("PNG files in the Crosshairs folder");
                _pngFileScroll = GUILayout.BeginScrollView(
                    _pngFileScroll,
                    GUILayout.Height(90f));
                for (int i = 0; i < pngFiles.Length; i++)
                {
                    string fileName = Path.GetFileName(pngFiles[i]);
                    if (GUILayout.Button(
                            fileName,
                            GUILayout.Width(390f)))
                    {
                        _pngPath.Value = fileName;
                    }
                }

                GUILayout.EndScrollView();
            }

            GUILayout.BeginHorizontal();
            string path = GUILayout.TextField(
                _pngPath.Value ?? string.Empty,
                GUILayout.ExpandWidth(true));
            if (!string.Equals(path, _pngPath.Value, StringComparison.Ordinal))
            {
                _pngPath.Value = path;
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Reset",
                        "Clear the configured PNG path."),
                    GUILayout.Width(52f)))
            {
                _pngPath.Value = (string)_pngPath.DefaultValue ?? string.Empty;
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(new GUIContent(
                    "Use PNG As Marker",
                    "Replace the current preset with this PNG as a single full-marker layer. Full color is used by default.")))
            {
                string resolved = ResolvePngPath(_pngPath.Value);
                if (ImportPngAsPreset(resolved))
                {
                    ApplyMarker();
                }
            }

            if (GUILayout.Button(new GUIContent(
                    "Add PNG Layer",
                    "Add the entered PNG as another composited layer in the current preset. Full color is used by default.")))
            {
                string resolved = ResolvePngPath(_pngPath.Value);
                if (LoadPngTexture(resolved) != null)
                {
                    CrosshairShape shape = NewShape(CrosshairShapeType.Png);
                    shape.PngPath = _pngPath.Value;
                    _preset.Shapes.Add(shape);
                    _preset.UseTargetColor = false;
                    _selectedShape = _preset.Shapes.Count - 1;
                    MarkDirty();
                }
            }

            if (GUILayout.Button(new GUIContent(
                    "Reload PNG",
                    "Reload the entered PNG as a full-color marker.")))
            {
                ReloadConfiguredPng(true);
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(new GUIContent(
                    "Open Crosshairs Folder",
                    "Open the Crosshairs folder in Windows Explorer.")))
            {
                OpenCrosshairFolder();
            }

            if (GUILayout.Button(new GUIContent(
                    "Export Composed PNG",
                    "Write the composited marker to a PNG file under the Crosshairs folder.")))
            {
                ExportPng();
            }

            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_presetStatus))
            {
                GUILayout.Label(_presetStatus);
            }
        }

        private void DrawPresetControls()
        {
            GUILayout.Space(6f);
            GUILayout.Label("Presets");

            GUILayout.BeginHorizontal();
            _presetName = GUILayout.TextField(_presetName, GUILayout.Width(180f));
            if (GUILayout.Button(new GUIContent(
                    "Save",
                    "Save the current shapes, target scale, and color mode under the preset name."),
                    GUILayout.Width(60f)))
            {
                SavePreset();
            }

            if (GUILayout.Button(new GUIContent(
                    "Delete",
                    "Delete the selected preset file from disk."),
                    GUILayout.Width(60f)))
            {
                DeletePreset();
            }

            if (GUILayout.Button(new GUIContent(
                    "Refresh",
                    "Rescan the Crosshairs folder for preset files."),
                    GUILayout.Width(70f)))
            {
                RefreshPresetList();
            }

            GUILayout.EndHorizontal();

            _presetScroll = GUILayout.BeginScrollView(
                _presetScroll,
                GUILayout.Width(390f),
                GUILayout.Height(90f));

            for (int i = 0; i < _presetFiles.Length; i++)
            {
                string file = _presetFiles[i];
                string name = Path.GetFileNameWithoutExtension(file);
                if (GUILayout.Button(new GUIContent(
                        name,
                        "Load preset '" + name + "' into the editor.")))
                {
                    LoadPreset(file);
                }
            }

            GUILayout.EndScrollView();

            if (!string.IsNullOrEmpty(_presetStatus))
            {
                GUILayout.Label(_presetStatus);
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(new GUIContent(
                    "Apply",
                    "Apply the current preset as the active target marker.")))
            {
                ApplyMarker();
            }

            if (GUILayout.Button(new GUIContent(
                    "Close",
                    "Close the F8 crosshair editor.")))
            {
                CloseEditor();
            }

            GUILayout.EndHorizontal();
        }

        private void ApplyMarker()
        {
            if (_preset == null)
            {
                return;
            }

            SavePreset();
            string saveStatus = _presetStatus;
            RebuildMarkerTexture();
            _styleEntry.Value = TargetOutlineStyle.CustomTexture;
            _config.Save();
            _presetStatus = string.IsNullOrEmpty(saveStatus) ||
                            saveStatus.StartsWith("Save failed", StringComparison.Ordinal)
                ? "Marker applied; preset save failed."
                : "Marker applied and preset saved.";
            if (saveStatus.StartsWith("Save failed", StringComparison.Ordinal))
            {
                _presetStatus = saveStatus;
            }

            _log?.Invoke("Crosshair editor applied marker '" + _preset.Name + "'.");
        }

        public void ToggleEditor()
        {
            if (_open)
            {
                CloseEditor();
            }
            else
            {
                OpenEditor();
            }
        }

        public void ShowEditor()
        {
            if (!_open)
            {
                OpenEditor();
            }
        }

        public void ShowMarkers()
        {
            _editorSimpleMode = true;
            _tab = 0;
            _advancedF8Tab = 0;
            ShowEditor();
        }

        public void OpenEditor()
        {
            _editorSimpleMode = true;
            _tab = 0;
            _advancedF8Tab = 0;
            _open = true;
            _closing = false;
            _windowAnimator?.Open();
            _cursorSaved = true;
            _prevCursorVisible = Cursor.visible;
            _prevCursorLock = Cursor.lockState;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            RefreshPresetList();
            UpdatePause();
        }

        public void CloseEditor()
        {
            if (!_open || _closing)
            {
                return;
            }

            _closing = true;
            _windowAnimator?.Close();
            if (_windowAnimator == null || _windowAnimator.IsClosed)
            {
                FinalizeClose();
            }
        }

        public void CloseImmediate()
        {
            if (!_open && !_paused)
            {
                return;
            }

            _windowAnimator?.CloseImmediate();
            FinalizeClose();
        }

        private void FinalizeClose()
        {
            if (!_open && !_paused && !_cursorSaved)
            {
                return;
            }

            _open = false;
            _closing = false;
            SaveWindowRect();
            RestorePause();
            if (_cursorSaved)
            {
                Cursor.visible = _prevCursorVisible;
                Cursor.lockState = _prevCursorLock;
                _cursorSaved = false;
            }
        }

        private void LoadWindowRect()
        {
            _windowRect.x = Mathf.Max(0f, PlayerPrefs.GetFloat("STA.Editor.X", _windowRect.x));
            _windowRect.y = Mathf.Max(0f, PlayerPrefs.GetFloat("STA.Editor.Y", _windowRect.y));
            _windowRect.width = Mathf.Max(820f, PlayerPrefs.GetFloat("STA.Editor.W", _windowRect.width));
            _windowRect.height = Mathf.Max(540f, PlayerPrefs.GetFloat("STA.Editor.H", _windowRect.height));
        }

        private void SaveWindowRect()
        {
            PlayerPrefs.SetFloat("STA.Editor.X", _windowRect.x);
            PlayerPrefs.SetFloat("STA.Editor.Y", _windowRect.y);
            PlayerPrefs.SetFloat("STA.Editor.W", _windowRect.width);
            PlayerPrefs.SetFloat("STA.Editor.H", _windowRect.height);
            PlayerPrefs.Save();
        }

        private void UpdatePause()
        {
            if (_open && _pauseWhileEditing.Value)
            {
                if (!_paused)
                {
                    _prevTimeScale = Time.timeScale;
                    Time.timeScale = 0f;
                    _paused = true;
                }
            }
            else
            {
                RestorePause();
            }
        }

        private void RestorePause()
        {
            if (!_paused)
            {
                return;
            }

            Time.timeScale = _prevTimeScale;
            _paused = false;
        }

        private void AddShape(CrosshairShapeType type)
        {
            CrosshairShape shape = NewShape(type);
            _preset.Shapes.Add(shape);
            _presetSource = "edited";
            _selectedShape = _preset.Shapes.Count - 1;
            _shapePickerOpen = false;
            MarkDirty();
        }

        private CrosshairShape NewShape(CrosshairShapeType type)
        {
            CrosshairShape shape = new CrosshairShape
            {
                Type = (int)type,
                Enabled = true,
                Size = 0.65f,
                Width = 0.65f,
                Height = 0.65f,
                Border = 0.06f,
                Gap = 0.18f,
                DashCount = 12,
                Color = Color.white
            };

            if (type == CrosshairShapeType.Dot)
            {
                shape.Size = 0.12f;
                shape.Width = 0.12f;
                shape.Height = 0.12f;
            }
            else if (type == CrosshairShapeType.Png)
            {
                shape.Size = 0.9f;
                shape.Width = 0.9f;
                shape.Height = 0.9f;
                shape.PngPath = _pngPath.Value ?? string.Empty;
            }

            return shape;
        }

        private void ResetShapeSettings(CrosshairShape shape)
        {
            if (shape == null)
            {
                return;
            }

            CrosshairShape defaults = NewShape((CrosshairShapeType)shape.Type);
            shape.Enabled = true;
            shape.Size = defaults.Size;
            shape.Width = defaults.Width;
            shape.Height = defaults.Height;
            shape.Border = defaults.Border;
            shape.CornerRadius = defaults.CornerRadius;
            shape.DashCount = defaults.DashCount;
            shape.Gap = defaults.Gap;
            shape.OffsetX = 0f;
            shape.OffsetY = 0f;
            shape.Rotation = 0f;
            shape.Color = Color.white;
            shape.PngPath = defaults.PngPath;
            MarkDirty();
        }

        private static void EnsureShapeDimensions(CrosshairShape shape)
        {
            if (shape == null)
            {
                return;
            }

            if (shape.Width <= 0f && shape.Height <= 0f)
            {
                shape.Width = Mathf.Max(0.01f, shape.Size);
                shape.Height = Mathf.Max(0.01f, shape.Size);
            }
            else if (shape.Width <= 0f)
            {
                shape.Width = shape.Height;
            }
            else if (shape.Height <= 0f)
            {
                shape.Height = shape.Width;
            }
        }

        private void MarkDirty()
        {
            _previewDirty = true;
        }

        private void RebuildMarkerTexture()
        {
            if (!_previewDirty && _markerTexture != null)
            {
                return;
            }

            _previewDirty = false;
            Texture2D texture = BuildMarkerTexture(_preset, MarkerSize);
            Texture2D old = _markerTexture;
            _markerTexture = texture;
            if (old != null && old != texture)
            {
                UnityEngine.Object.Destroy(old);
            }

            RebuildPreviewTexture();
        }

        private void RebuildPreviewTexture()
        {
            int size = MarkerSize;
            if (_previewTexture == null ||
                _previewTexture.width != size ||
                _previewTexture.height != size)
            {
                DestroyTexture(ref _previewTexture);
                _previewTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "PilotVisionEditorPreview",
                    hideFlags = HideFlags.DontSave,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
            }

            Color background = new Color(0.18f, 0.18f, 0.18f, 1f);
            Color guide = new Color(0.11f, 0.11f, 0.11f, 1f);
            Color border = new Color(0.06f, 0.06f, 0.06f, 1f);
            int center = size / 2;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color color = background;
                    if (x == center || y == center)
                    {
                        color = guide;
                    }

                    if (x == 0 || y == 0 || x == size - 1 || y == size - 1)
                    {
                        color = border;
                    }

                    pixels[y * size + x] = color;
                }
            }

            _previewVisiblePixels = 0;
            _previewOpaquePixels = 0;
            if (_markerTexture != null && _markerTexture.width == size && _markerTexture.height == size)
            {
                Color[] marker = _markerTexture.GetPixels();
                int count = Mathf.Min(marker.Length, pixels.Length);
                for (int i = 0; i < count; i++)
                {
                    Color source = marker[i];
                    float alpha = Mathf.Clamp01(source.a);
                    if (alpha > 0.0001f)
                    {
                        _previewVisiblePixels++;
                        if (alpha > 0.95f)
                        {
                            _previewOpaquePixels++;
                        }

                        pixels[i].r = source.r * alpha + pixels[i].r * (1f - alpha);
                        pixels[i].g = source.g * alpha + pixels[i].g * (1f - alpha);
                        pixels[i].b = source.b * alpha + pixels[i].b * (1f - alpha);
                    }

                    pixels[i].a = 1f;
                }
            }

            _previewTexture.SetPixels(pixels);
            _previewTexture.Apply(false, false);
        }

        private Texture2D BuildMarkerTexture(CrosshairPreset preset, int size)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "PilotVisionCustomMarker",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.clear;
            }

            if (preset != null && preset.Shapes != null)
            {
                for (int shapeIndex = 0; shapeIndex < preset.Shapes.Count; shapeIndex++)
                {
                    CrosshairShape shape = preset.Shapes[shapeIndex];
                    if (shape == null || !shape.Enabled)
                    {
                        continue;
                    }

                    if (shape.Type == (int)CrosshairShapeType.Png)
                    {
                        DrawPngShape(pixels, size, shape);
                    }
                    else
                    {
                        DrawProceduralShape(pixels, size, shape);
                    }
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private void DrawProceduralShape(Color[] pixels, int size, CrosshairShape shape)
        {
            EnsureShapeDimensions(shape);
            if (shape.Type == (int)CrosshairShapeType.Dot)
            {
                float dot = Mathf.Clamp(shape.Size, 0.02f, 0.12f);
                shape.Size = dot;
                shape.Width = Mathf.Clamp(
                    shape.Width <= 0f ? dot : Mathf.Min(shape.Width, dot),
                    0.02f,
                    0.12f);
                shape.Height = Mathf.Clamp(
                    shape.Height <= 0f ? dot : Mathf.Min(shape.Height, dot),
                    0.02f,
                    0.12f);
            }

            float aa = 2f / size;
            float border = Mathf.Max(shape.Border, 0.002f) * 0.5f;
            float halfWidth = Mathf.Clamp(shape.Width, 0.02f, 1.2f);
            float halfHeight = Mathf.Clamp(shape.Height, 0.02f, 1.2f);
            float minHalf = Mathf.Max(0.02f, Mathf.Min(halfWidth, halfHeight));
            float borderQ = border / minHalf;
            float cornerQ = Mathf.Clamp(
                shape.CornerRadius / minHalf,
                0f,
                1f);
            int type = shape.Type;
            Vector2[] polygon = BuildPolygon(type);

            for (int y = 0; y < size; y++)
            {
                float py = ((y + 0.5f) / size) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float px = ((x + 0.5f) / size) * 2f - 1f;
                    Vector2 p = new Vector2(px - shape.OffsetX, py - shape.OffsetY);
                    p = Rotate(p, -shape.Rotation * Mathf.Deg2Rad);
                    Vector2 q = new Vector2(
                        p.x / halfWidth,
                        p.y / halfHeight);

                    float coverage = 0f;
                    switch (type)
                    {
                        case (int)CrosshairShapeType.Circle:
                        case (int)CrosshairShapeType.Ring:
                            coverage = Ring(
                                Mathf.Abs(q.magnitude - 1f),
                                borderQ,
                                aa);
                            break;
                        case (int)CrosshairShapeType.Box:
                        case (int)CrosshairShapeType.Rectangle:
                        case (int)CrosshairShapeType.RoundedBox:
                            coverage = RoundedBoxCoverage(
                                q,
                                cornerQ,
                                borderQ,
                                aa);
                            break;
                        case (int)CrosshairShapeType.Square:
                        {
                            float half = Mathf.Max(halfWidth, halfHeight);
                            Vector2 square = new Vector2(
                                p.x / half,
                                p.y / half);
                            coverage = RoundedBoxCoverage(
                                square,
                                cornerQ,
                                borderQ,
                                aa);
                            break;
                        }
                        case (int)CrosshairShapeType.Diamond:
                            coverage = Ring(
                                Mathf.Abs(
                                    Mathf.Abs(q.x) + Mathf.Abs(q.y) - 1f) *
                                0.7071f,
                                borderQ,
                                aa);
                            break;
                        case (int)CrosshairShapeType.Cross:
                            coverage = CrossCoverage(
                                q,
                                1f,
                                shape.Gap,
                                borderQ,
                                aa);
                            break;
                        case (int)CrosshairShapeType.Dot:
                            coverage = 1f - SmoothEdge(
                                1f - borderQ,
                                1f,
                                q.magnitude);
                            break;
                        case (int)CrosshairShapeType.Chevron:
                            coverage = ChevronCoverage(
                                q,
                                1f,
                                shape.Gap,
                                borderQ,
                                aa);
                            break;
                        case (int)CrosshairShapeType.Line:
                            coverage =
                                (1f - SmoothEdge(
                                    borderQ,
                                    borderQ + aa,
                                    Mathf.Abs(q.y))) *
                                (1f - SmoothEdge(1f, 1f + aa, Mathf.Abs(q.x)));
                            break;
                        case (int)CrosshairShapeType.Contour:
                        {
                            float angle = Mathf.Atan2(q.y, q.x);
                            float lobe = 0.82f +
                                0.10f * Mathf.Sin(angle * 3f + 0.7f) +
                                0.05f * Mathf.Cos(angle * 5f - 0.4f);
                            coverage = Ring(
                                Mathf.Abs(q.magnitude - lobe),
                                borderQ,
                                aa);
                            break;
                        }
                        case (int)CrosshairShapeType.DoubleRing:
                            coverage = Mathf.Max(
                                Ring(Mathf.Abs(q.magnitude - 1f), borderQ, aa),
                                Ring(Mathf.Abs(q.magnitude - 0.62f), borderQ, aa));
                            break;
                        case (int)CrosshairShapeType.CornerBrackets:
                            coverage = CornerBracketCoverage(
                                q,
                                shape.Gap,
                                borderQ,
                                aa);
                            break;
                        case (int)CrosshairShapeType.Bracket:
                            coverage = BracketCoverage(
                                q,
                                shape.Gap,
                                borderQ,
                                aa);
                            break;
                        case (int)CrosshairShapeType.TargetBox:
                            coverage = Mathf.Max(
                                RoundedBoxCoverage(q, cornerQ, borderQ, aa),
                                DotCoverage(q, 0.12f, borderQ, aa));
                            break;
                        case (int)CrosshairShapeType.CrossTicks:
                            coverage = Mathf.Max(
                                CrossCoverage(q, 1f, shape.Gap, borderQ, aa),
                                TickCoverage(q, shape.Gap, borderQ, aa));
                            break;
                        case (int)CrosshairShapeType.MilDot:
                            coverage = Mathf.Max(
                                CrossCoverage(q, 1f, shape.Gap, borderQ, aa),
                                MilDotCoverage(q, borderQ, aa));
                            break;
                        case (int)CrosshairShapeType.Arc:
                            coverage = Ring(
                                Mathf.Abs(q.magnitude - 1f),
                                borderQ,
                                aa) *
                                Mathf.Clamp01(q.y * 2f + 0.25f);
                            break;
                        case (int)CrosshairShapeType.Horseshoe:
                            coverage = HorseshoeCoverage(
                                q,
                                shape.Gap,
                                borderQ,
                                aa);
                            break;
                        case (int)CrosshairShapeType.Post:
                            coverage = PostCoverage(q, borderQ, aa);
                            break;
                        case (int)CrosshairShapeType.DashedCircle:
                            coverage = DashedCircleCoverage(
                                q,
                                shape.DashCount,
                                borderQ,
                                aa);
                            break;
                        case (int)CrosshairShapeType.DashedBox:
                            coverage = DashedBoxCoverage(
                                q,
                                shape.DashCount,
                                borderQ,
                                aa);
                            break;
                        case (int)CrosshairShapeType.XCross:
                            coverage = XCrossCoverage(q, borderQ, aa);
                            break;
                        case (int)CrosshairShapeType.DoubleChevron:
                            coverage = DoubleChevronCoverage(
                                q,
                                shape.Gap,
                                borderQ,
                                aa);
                            break;
                        case (int)CrosshairShapeType.Caret:
                            coverage = CaretCoverage(q, borderQ, aa);
                            break;
                        case (int)CrosshairShapeType.Quadrant:
                            coverage = QuadrantCoverage(
                                q,
                                shape.Gap,
                                borderQ,
                                aa);
                            break;
                        case (int)CrosshairShapeType.Star:
                        case (int)CrosshairShapeType.Triangle:
                        case (int)CrosshairShapeType.Hexagon:
                        case (int)CrosshairShapeType.Octagon:
                            coverage = PolygonCoverage(
                                q,
                                polygon,
                                borderQ,
                                aa);
                            break;
                    }

                    if (coverage <= 0.0001f)
                    {
                        continue;
                    }

                    int index = y * size + x;
                    BlendPixel(ref pixels[index], shape.Color, coverage);
                }
            }
        }

        private static Vector2[] BuildPolygon(int type)
        {
            if (type == (int)CrosshairShapeType.Star)
            {
                Vector2[] star = new Vector2[10];
                for (int i = 0; i < 10; i++)
                {
                    float angle = -Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                    float radius = (i & 1) == 0 ? 1f : 0.45f;
                    star[i] = new Vector2(
                        Mathf.Cos(angle) * radius,
                        Mathf.Sin(angle) * radius);
                }

                return star;
            }

            int sides = type == (int)CrosshairShapeType.Triangle
                ? 3
                : type == (int)CrosshairShapeType.Hexagon
                    ? 6
                    : 8;
            Vector2[] polygon = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = -Mathf.PI * 0.5f +
                              i * Mathf.PI * 2f / sides;
                polygon[i] = new Vector2(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle));
            }

            return polygon;
        }

        private static float RoundedBoxCoverage(
            Vector2 p,
            float corner,
            float halfWidth,
            float aa)
        {
            float radius = Mathf.Clamp(corner, 0f, 0.95f);
            Vector2 d = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) -
                        new Vector2(1f - radius, 1f - radius);
            float outside = new Vector2(
                Mathf.Max(d.x, 0f),
                Mathf.Max(d.y, 0f)).magnitude;
            float inside = Mathf.Min(Mathf.Max(d.x, d.y), 0f);
            float signed = outside + inside - radius;
            return Ring(Mathf.Abs(signed), halfWidth, aa);
        }

        private static float DotCoverage(
            Vector2 p,
            float radius,
            float border,
            float aa)
        {
            return 1f - SmoothEdge(
                Mathf.Max(0.01f, radius - border),
                radius,
                p.magnitude);
        }

        private static float PolygonCoverage(
            Vector2 p,
            Vector2[] vertices,
            float border,
            float aa)
        {
            if (vertices == null || vertices.Length < 2)
            {
                return 0f;
            }

            float distance = float.PositiveInfinity;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector2 a = vertices[i];
                Vector2 b = vertices[(i + 1) % vertices.Length];
                distance = Mathf.Min(
                    distance,
                    DistanceToSegment(p, a, b));
            }

            return Ring(distance, border, aa);
        }

        private static float CornerBracketCoverage(
            Vector2 p,
            float gap,
            float border,
            float aa)
        {
            float arm = Mathf.Clamp01(1f - gap * 0.55f);
            float distance = float.PositiveInfinity;
            float[] signs = { -1f, 1f };
            for (int sx = 0; sx < 2; sx++)
            {
                for (int sy = 0; sy < 2; sy++)
                {
                    Vector2 corner = new Vector2(signs[sx], signs[sy]);
                    Vector2 a = new Vector2(corner.x * arm, corner.y);
                    Vector2 b = corner;
                    Vector2 c = new Vector2(corner.x, corner.y * arm);
                    distance = Mathf.Min(distance, DistanceToSegment(p, a, b));
                    distance = Mathf.Min(distance, DistanceToSegment(p, b, c));
                }
            }

            return Ring(distance, border, aa);
        }

        private static float BracketCoverage(
            Vector2 p,
            float gap,
            float border,
            float aa)
        {
            float arm = Mathf.Clamp01(gap);
            float distance = Mathf.Min(
                DistanceToSegment(
                    p,
                    new Vector2(-1f, -1f),
                    new Vector2(-1f, 1f)),
                DistanceToSegment(
                    p,
                    new Vector2(1f, -1f),
                    new Vector2(1f, 1f)));
            distance = Mathf.Min(
                distance,
                DistanceToSegment(
                    p,
                    new Vector2(-1f, 1f),
                    new Vector2(-1f + arm, 1f)));
            distance = Mathf.Min(
                distance,
                DistanceToSegment(
                    p,
                    new Vector2(1f, 1f),
                    new Vector2(1f - arm, 1f)));
            return Ring(distance, border, aa);
        }

        private static float TickCoverage(
            Vector2 p,
            float gap,
            float border,
            float aa)
        {
            float arm = Mathf.Clamp(0.75f, gap + 0.1f, 0.95f);
            float distance = float.PositiveInfinity;
            Vector2[] points =
            {
                new Vector2(-arm, 0f),
                new Vector2(arm, 0f),
                new Vector2(0f, -arm),
                new Vector2(0f, arm)
            };
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 point = points[i];
                Vector2 a = point + new Vector2(0f, -0.08f);
                Vector2 b = point + new Vector2(0f, 0.08f);
                if (Mathf.Abs(point.x) > 0.01f)
                {
                    a = point + new Vector2(-0.08f, 0f);
                    b = point + new Vector2(0.08f, 0f);
                }

                distance = Mathf.Min(distance, DistanceToSegment(p, a, b));
            }

            return Ring(distance, border, aa);
        }

        private static float MilDotCoverage(
            Vector2 p,
            float border,
            float aa)
        {
            float coverage = 0f;
            Vector2[] dots =
            {
                new Vector2(-0.6f, 0f),
                new Vector2(0.6f, 0f),
                new Vector2(0f, -0.6f),
                new Vector2(0f, 0.6f)
            };
            for (int i = 0; i < dots.Length; i++)
            {
                coverage = Mathf.Max(
                    coverage,
                    DotCoverage(p - dots[i], 0.07f, border, aa));
            }

            return coverage;
        }

        private static float DistanceToSegment(
            Vector2 p,
            Vector2 a,
            Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSq = ab.sqrMagnitude;
            if (lengthSq < 0.000001f)
            {
                return Vector2.Distance(p, a);
            }

            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSq);
            return Vector2.Distance(p, a + ab * t);
        }

        private void DrawPngShape(Color[] pixels, int size, CrosshairShape shape)
        {
            Texture2D png = LoadPngTexture(shape.PngPath);
            if (png == null)
            {
                return;
            }

            EnsureShapeDimensions(shape);
            float halfWidth = Mathf.Max(shape.Width, 0.01f);
            float halfHeight = Mathf.Max(shape.Height, 0.01f);
            Vector2 half = new Vector2(halfWidth, halfHeight);

            for (int y = 0; y < size; y++)
            {
                float py = ((y + 0.5f) / size) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float px = ((x + 0.5f) / size) * 2f - 1f;
                    Vector2 p = new Vector2(px - shape.OffsetX, py - shape.OffsetY);
                    p = Rotate(p, -shape.Rotation * Mathf.Deg2Rad);

                    float u = p.x / (half.x * 2f) + 0.5f;
                    float v = p.y / (half.y * 2f) + 0.5f;
                    if (u < 0f || u > 1f || v < 0f || v > 1f)
                    {
                        continue;
                    }

                    Color source = png.GetPixelBilinear(u, v);
                    source.a *= shape.Color.a;
                    source.r *= shape.Color.r;
                    source.g *= shape.Color.g;
                    source.b *= shape.Color.b;
                    if (source.a <= 0.0001f)
                    {
                        continue;
                    }

                    int index = y * size + x;
                    BlendPixel(ref pixels[index], source, source.a);
                }
            }
        }

        private static float SmoothEdge(float edge0, float edge1, float value)
        {
            return Mathf.SmoothStep(
                0f,
                1f,
                Mathf.InverseLerp(edge0, edge1, value));
        }

        private static float Ring(float distance, float halfWidth, float aa)
        {
            return 1f - SmoothEdge(halfWidth, halfWidth + aa, distance);
        }

        private static float CrossCoverage(
            Vector2 p,
            float radius,
            float gap,
            float halfWidth,
            float aa)
        {
            float gapRadius = Mathf.Clamp01(gap) * radius;
            float arm = Mathf.Max(radius, gapRadius + halfWidth * 2f);
            float horizontal = (1f - SmoothEdge(halfWidth, halfWidth + aa, Mathf.Abs(p.y))) *
                               SmoothEdge(gapRadius, gapRadius + aa, Mathf.Abs(p.x)) *
                               (1f - SmoothEdge(arm, arm + aa, Mathf.Abs(p.x)));
            float vertical = (1f - SmoothEdge(halfWidth, halfWidth + aa, Mathf.Abs(p.x))) *
                             SmoothEdge(gapRadius, gapRadius + aa, Mathf.Abs(p.y)) *
                             (1f - SmoothEdge(arm, arm + aa, Mathf.Abs(p.y)));
            return Mathf.Clamp01(horizontal + vertical);
        }

        private static float ChevronCoverage(
            Vector2 p,
            float radius,
            float gap,
            float halfWidth,
            float aa)
        {
            float slope = radius / Mathf.Max(radius, 0.0001f);
            float lineY = radius - Mathf.Abs(p.x) * slope;
            float distance = Mathf.Abs(p.y - lineY);
            float mask = SmoothEdge(gap * radius, gap * radius + aa, p.y) *
                         (1f - SmoothEdge(radius, radius + aa, p.y)) *
                         (1f - SmoothEdge(radius, radius + aa, Mathf.Abs(p.x)));
            return Ring(distance, halfWidth, aa) * mask;
        }

        private static float HorseshoeCoverage(
            Vector2 p,
            float gap,
            float border,
            float aa)
        {
            float angle = Mathf.Atan2(p.x, p.y);
            float halfGap = Mathf.Clamp01(gap) * Mathf.PI;
            float mask = SmoothEdge(
                halfGap,
                halfGap + aa,
                Mathf.Abs(angle));
            return Ring(
                Mathf.Abs(p.magnitude - 1f),
                border,
                aa) * mask;
        }

        private static float PostCoverage(
            Vector2 p,
            float border,
            float aa)
        {
            float vertical = DistanceToSegment(
                p,
                new Vector2(0f, -1f),
                new Vector2(0f, 0.55f));
            float horizontal = DistanceToSegment(
                p,
                new Vector2(-0.72f, 0.05f),
                new Vector2(0.72f, 0.05f));
            return Mathf.Max(
                Ring(vertical, border, aa),
                Ring(horizontal, border, aa));
        }

        private static float DashedCircleCoverage(
            Vector2 p,
            int dashCount,
            float border,
            float aa)
        {
            int dashes = Mathf.Max(2, dashCount);
            float angle = Mathf.Atan2(p.y, p.x);
            float dash = Mathf.Repeat(
                (angle + Mathf.PI) / (2f * Mathf.PI) * dashes,
                1f);
            float mask = 1f - SmoothEdge(
                0.52f,
                0.52f + aa,
                dash);
            return Ring(
                Mathf.Abs(p.magnitude - 1f),
                border,
                aa) * mask;
        }

        private static float DashedBoxCoverage(
            Vector2 p,
            int dashCount,
            float border,
            float aa)
        {
            int perEdge = Mathf.Max(
                1,
                Mathf.RoundToInt(dashCount * 0.25f));
            float coverage = 0f;
            coverage = Mathf.Max(
                coverage,
                DashedSegmentCoverage(
                    p,
                    new Vector2(-1f, -1f),
                    new Vector2(1f, -1f),
                    perEdge,
                    border,
                    aa));
            coverage = Mathf.Max(
                coverage,
                DashedSegmentCoverage(
                    p,
                    new Vector2(1f, -1f),
                    new Vector2(1f, 1f),
                    perEdge,
                    border,
                    aa));
            coverage = Mathf.Max(
                coverage,
                DashedSegmentCoverage(
                    p,
                    new Vector2(1f, 1f),
                    new Vector2(-1f, 1f),
                    perEdge,
                    border,
                    aa));
            coverage = Mathf.Max(
                coverage,
                DashedSegmentCoverage(
                    p,
                    new Vector2(-1f, 1f),
                    new Vector2(-1f, -1f),
                    perEdge,
                    border,
                    aa));
            return coverage;
        }

        private static float DashedSegmentCoverage(
            Vector2 p,
            Vector2 a,
            Vector2 b,
            int dashes,
            float border,
            float aa)
        {
            Vector2 ab = b - a;
            float lengthSq = ab.sqrMagnitude;
            if (lengthSq < 0.000001f)
            {
                return Ring(Vector2.Distance(p, a), border, aa);
            }

            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSq);
            float along = t * Mathf.Sqrt(lengthSq);
            float dash = Mathf.Repeat(
                along / Mathf.Sqrt(lengthSq) * Mathf.Max(1, dashes),
                1f);
            float mask = 1f - SmoothEdge(
                0.52f,
                0.52f + aa,
                dash);
            return Ring(
                Vector2.Distance(p, a + ab * t),
                border,
                aa) * mask;
        }

        private static float XCrossCoverage(
            Vector2 p,
            float border,
            float aa)
        {
            float first = DistanceToSegment(
                p,
                new Vector2(-1f, -1f),
                new Vector2(1f, 1f));
            float second = DistanceToSegment(
                p,
                new Vector2(-1f, 1f),
                new Vector2(1f, -1f));
            return Mathf.Max(
                Ring(first, border, aa),
                Ring(second, border, aa));
        }

        private static float DoubleChevronCoverage(
            Vector2 p,
            float gap,
            float border,
            float aa)
        {
            float lower = ChevronCoverage(
                p + new Vector2(0f, 0.20f),
                1f,
                gap,
                border,
                aa);
            float upper = ChevronCoverage(
                p - new Vector2(0f, 0.20f),
                1f,
                gap,
                border,
                aa);
            return Mathf.Max(lower, upper);
        }

        private static float CaretCoverage(
            Vector2 p,
            float border,
            float aa)
        {
            float left = DistanceToSegment(
                p,
                new Vector2(-0.48f, -0.28f),
                new Vector2(0f, 0.28f));
            float right = DistanceToSegment(
                p,
                new Vector2(0f, 0.28f),
                new Vector2(0.48f, -0.28f));
            return Mathf.Max(
                Ring(left, border, aa),
                Ring(right, border, aa));
        }

        private static float QuadrantCoverage(
            Vector2 p,
            float gap,
            float border,
            float aa)
        {
            float axisGap = Mathf.Clamp01(gap) * 0.5f;
            float mask = SmoothEdge(
                axisGap,
                axisGap + aa,
                Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y)));
            return Ring(
                Mathf.Abs(p.magnitude - 1f),
                border,
                aa) * mask;
        }

        private static Vector2 Rotate(Vector2 p, float radians)
        {
            float s = Mathf.Sin(radians);
            float c = Mathf.Cos(radians);
            return new Vector2(c * p.x - s * p.y, s * p.x + c * p.y);
        }

        private static void BlendPixel(ref Color destination, Color source, float coverage)
        {
            float alpha = Mathf.Clamp01(source.a * coverage);
            if (alpha <= 0.0001f)
            {
                return;
            }

            destination.r = source.r * alpha + destination.r * (1f - alpha);
            destination.g = source.g * alpha + destination.g * (1f - alpha);
            destination.b = source.b * alpha + destination.b * (1f - alpha);
            destination.a = alpha + destination.a * (1f - alpha);
        }

        private void ExportPng()
        {
            if (_markerTexture == null)
            {
                _presetStatus = "Nothing to export.";
                return;
            }

            EnsureDirectories();
            try
            {
                string name = string.IsNullOrEmpty(_presetName) ? "Marker" : _presetName;
                string path = Path.Combine(CrosshairRoot, SanitizeFileName(name) + ".png");
                byte[] bytes = _markerTexture.EncodeToPNG();
                File.WriteAllBytes(path, bytes);
                _presetStatus = "Exported " + Path.GetFileName(path);
            }
            catch (Exception exception)
            {
                _presetStatus = "Export failed: " + exception.Message;
            }
        }

        private void SavePreset()
        {
            EnsureDirectories();
            string name = string.IsNullOrEmpty(_presetName) ? "Preset" : _presetName;
            _preset.Name = name;
            string path = Path.Combine(PresetDirectory, SanitizeFileName(name) + ".json");

            try
            {
                File.WriteAllText(path, BuildPresetJson(_preset));
                _presetStatus = "Saved " + Path.GetFileName(path);
                RefreshPresetList();
            }
            catch (Exception exception)
            {
                _presetStatus = "Save failed: " + exception.Message;
            }
        }

        private static void NormalizePreset(CrosshairPreset preset)
        {
            if (preset == null)
            {
                return;
            }

            if (preset.Shapes == null)
            {
                preset.Shapes = new List<CrosshairShape>();
            }

            for (int i = 0; i < preset.Shapes.Count; i++)
            {
                CrosshairShape shape = preset.Shapes[i];
                if (shape == null)
                {
                    continue;
                }

                if (shape.Type == (int)CrosshairShapeType.CrossTicks)
                {
                    shape.Type = (int)CrosshairShapeType.Cross;
                }

                EnsureShapeDimensions(shape);
            }
        }

        private void LoadPreset(string path)
        {
            try
            {
                string json = File.ReadAllText(path);
                CrosshairPreset preset = JsonUtility.FromJson<CrosshairPreset>(json);
                if (preset == null)
                {
                    _presetStatus = "Invalid preset.";
                    return;
                }

                if (preset.Shapes == null)
                {
                    preset.Shapes = new List<CrosshairShape>();
                }

                NormalizePreset(preset);
                if (preset.Shapes.Count == 0)
                {
                    LoadDefaultPreset();
                    _presetStatus =
                        "Preset had no shapes; loaded the built-in " +
                        "Octagon/Ring/Caret marker.";
                    MarkDirty();
                    return;
                }

                _preset = preset;
                _presetName = string.IsNullOrEmpty(preset.Name)
                    ? Path.GetFileNameWithoutExtension(path)
                    : preset.Name;
                _presetSource = "preset";
                _selectedShape = _preset.Shapes.Count > 0 ? 0 : -1;
                _presetStatus = "Loaded " + Path.GetFileName(path);
                MarkDirty();
            }
            catch (Exception exception)
            {
                _presetStatus = "Load failed: " + exception.Message;
            }
        }

        private void DeletePreset()
        {
            EnsureDirectories();
            string name = string.IsNullOrEmpty(_presetName) ? "Preset" : _presetName;
            string path = Path.Combine(PresetDirectory, SanitizeFileName(name) + ".json");
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                    _presetStatus = "Deleted " + Path.GetFileName(path);
                }
                else
                {
                    _presetStatus = "Preset not found.";
                }

                RefreshPresetList();
            }
            catch (Exception exception)
            {
                _presetStatus = "Delete failed: " + exception.Message;
            }
        }

        private void LoadDefaultPreset()
        {
            _preset = new CrosshairPreset
            {
                Name = "Default",
                UseTargetColor = false,
                Shapes = new List<CrosshairShape>
                {
                    new CrosshairShape
                    {
                        Type = (int)CrosshairShapeType.Octagon,
                        Enabled = true,
                        Size = 0.65f,
                        Width = 0.65f,
                        Height = 0.65f,
                        Border = 0.06f,
                        Gap = 0.18f,
                        Color = Color.white
                    },
                    new CrosshairShape
                    {
                        Type = (int)CrosshairShapeType.Ring,
                        Enabled = true,
                        Size = 0.65f,
                        Width = 0.65f,
                        Height = 0.65f,
                        Border = 0.06f,
                        Gap = 0.18f,
                        Color = Color.white
                    },
                    new CrosshairShape
                    {
                        Type = (int)CrosshairShapeType.Caret,
                        Enabled = true,
                        Size = 0.65f,
                        Width = 0.65f,
                        Height = 0.65f,
                        Border = 0.06f,
                        Gap = 0.18f,
                        Color = Color.white
                    }
                }
            };

            _presetName = "Default";
            _presetSource = "built-in";
            _selectedShape = 0;
        }

        private void EnsureDefaultPresetFile()
        {
            try
            {
                EnsureDirectories();
                string path = Path.Combine(
                    PresetDirectory,
                    "Default.json");
                bool write = !File.Exists(path);
                if (!write)
                {
                    string json = File.ReadAllText(path);
                    write = json.IndexOf(
                        "\"Shapes\"",
                        StringComparison.Ordinal) < 0;
                }

                if (write)
                {
                    File.WriteAllText(
                        path,
                        BuildPresetJson(_preset));
                }
            }
            catch (Exception exception)
            {
                _log(
                    "Crosshair default preset seed failed: " +
                    exception.Message);
            }
        }

        private static string BuildPresetJson(CrosshairPreset preset)
        {
            if (preset == null)
            {
                return "{}";
            }

            StringBuilder builder = new StringBuilder(1024);
            builder.Append("{\n");
            builder.Append("    \"Name\": \"")
                .Append(EscapeJsonString(preset.Name))
                .Append("\",\n");
            builder.Append("    \"UseTargetColor\": ")
                .Append(preset.UseTargetColor ? "true" : "false")
                .Append(",\n");
            builder.Append("    \"TargetScale\": ")
                .Append(preset.TargetScale.ToString(
                    "0.######",
                    CultureInfo.InvariantCulture))
                .Append(",\n");
            builder.Append("    \"Shapes\": [");
            int count = preset.Shapes != null
                ? preset.Shapes.Count
                : 0;
            for (int i = 0; i < count; i++)
            {
                CrosshairShape shape = preset.Shapes[i];
                builder.Append(i > 0 ? ",\n" : "\n");
                string shapeJson = shape != null
                    ? JsonUtility.ToJson(shape, true)
                    : "{}";
                shapeJson = shapeJson
                    .Replace("\r\n", "\n")
                    .Replace("\n", "\n        ");
                builder.Append("        ").Append(shapeJson);
            }

            if (count > 0)
            {
                builder.Append('\n');
            }

            builder.Append("    ]\n}");
            return builder.ToString();
        }

        private static string EscapeJsonString(string value)
        {
            return string.IsNullOrEmpty(value)
                ? string.Empty
                : value.Replace("\\", "\\\\")
                       .Replace("\"", "\\\"");
        }

        private void RefreshPresetList()
        {
            EnsureDirectories();
            try
            {
                _presetFiles = Directory.GetFiles(PresetDirectory, "*.json");
                Array.Sort(_presetFiles, StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                _presetFiles = new string[0];
            }
        }

        public void ReloadConfiguredPng(bool apply)
        {
            string path = ResolvePngPath(_pngPath.Value);
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                _presetStatus = "PNG not found.";
                return;
            }

            if (!ImportPngAsPreset(path))
            {
                return;
            }

            if (apply)
            {
                ApplyMarker();
            }
            else
            {
                RebuildMarkerTexture();
            }
        }

        private bool ImportPngAsPreset(string path)
        {
            Texture2D png = LoadPngTexture(path, true);
            if (png == null)
            {
                _presetStatus = "Could not load PNG.";
                return false;
            }

            _preset = new CrosshairPreset
            {
                Name = Path.GetFileNameWithoutExtension(path),
                UseTargetColor = false,
                Shapes = new List<CrosshairShape>
                {
                    new CrosshairShape
                    {
                        Type = (int)CrosshairShapeType.Png,
                        Enabled = true,
                        Size = 0.9f,
                        Border = 0.03f,
                        Gap = 0f,
                        Color = Color.white,
                        PngPath = _pngPath.Value
                    }
                }
            };

            _presetName = _preset.Name;
            _presetSource = "png";
            _selectedShape = 0;
            _presetStatus = "Imported " + Path.GetFileName(path);
            MarkDirty();
            return true;
        }

        private Texture2D LoadPngTexture(string path, bool forceReload = false)
        {
            string resolved = ResolvePngPath(path);
            if (string.IsNullOrEmpty(resolved) || !File.Exists(resolved))
            {
                return null;
            }

            DateTime writeTime;
            try
            {
                writeTime = File.GetLastWriteTimeUtc(resolved);
            }
            catch
            {
                writeTime = DateTime.MinValue;
            }

            Texture2D cached = null;
            DateTime cachedTime;
            if (!forceReload &&
                _pngCache.TryGetValue(resolved, out cached) &&
                cached != null &&
                _pngCacheTimes.TryGetValue(resolved, out cachedTime) &&
                cachedTime == writeTime)
            {
                return cached;
            }

            if (cached != null)
            {
                UnityEngine.Object.Destroy(cached);
            }

            _pngCache.Remove(resolved);
            _pngCacheTimes.Remove(resolved);
            try
            {
                byte[] bytes = File.ReadAllBytes(resolved);
                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(bytes, false))
                {
                    UnityEngine.Object.Destroy(texture);
                    return null;
                }

                texture.name = Path.GetFileName(resolved);
                texture.hideFlags = HideFlags.DontSave;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                _pngCache[resolved] = texture;
                _pngCacheTimes[resolved] = writeTime;
                return texture;
            }
            catch (Exception exception)
            {
                _log?.Invoke("Crosshair PNG load failed: " + exception.Message);
                return null;
            }
        }

        private string ResolvePngPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            return Path.IsPathRooted(path)
                ? path
                : Path.Combine(CrosshairRoot, path);
        }

        private void OpenCrosshairFolder()
        {
            try
            {
                EnsureDirectories();
                System.Diagnostics.Process.Start(
                    "explorer.exe",
                    "\"" + CrosshairRoot + "\"");
                _presetStatus = "Opened crosshair folder.";
            }
            catch (Exception exception)
            {
                _presetStatus = "Could not open folder: " + exception.Message;
            }
        }

        private void EnsureDirectories()
        {
            try
            {
                Directory.CreateDirectory(CrosshairRoot);
                Directory.CreateDirectory(PresetDirectory);
            }
            catch
            {
            }
        }

        private static void DestroyTexture(ref Texture2D texture)
        {
            if (texture != null)
            {
                UnityEngine.Object.Destroy(texture);
                texture = null;
            }
        }

        private static string GetShapeName(int type)
        {
            for (int i = 0; i < ShapeOptions.Length; i++)
            {
                if ((int)ShapeOptions[i].Type == type)
                {
                    return ShapeOptions[i].Name;
                }
            }

            if (type == (int)CrosshairShapeType.CrossTicks)
            {
                return "Cross (legacy)";
            }

            return "Unknown";
        }

        private static int ShapeIndexForType(int type)
        {
            for (int i = 0; i < ShapeOptions.Length; i++)
            {
                if ((int)ShapeOptions[i].Type == type)
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool ShapeUsesGap(int type)
        {
            return type == (int)CrosshairShapeType.Cross ||
                   type == (int)CrosshairShapeType.Chevron ||
                   type == (int)CrosshairShapeType.CornerBrackets ||
                   type == (int)CrosshairShapeType.Bracket ||
                   type == (int)CrosshairShapeType.CrossTicks ||
                   type == (int)CrosshairShapeType.MilDot ||
                   type == (int)CrosshairShapeType.Horseshoe ||
                   type == (int)CrosshairShapeType.DoubleChevron ||
                   type == (int)CrosshairShapeType.Quadrant;
        }

        private static bool ShapeUsesDashCount(int type)
        {
            return type == (int)CrosshairShapeType.DashedCircle ||
                   type == (int)CrosshairShapeType.DashedBox;
        }

        private static bool ShapeUsesCornerRadius(int type)
        {
            return type == (int)CrosshairShapeType.Box ||
                   type == (int)CrosshairShapeType.Rectangle ||
                   type == (int)CrosshairShapeType.RoundedBox ||
                   type == (int)CrosshairShapeType.Square ||
                   type == (int)CrosshairShapeType.TargetBox;
        }

        private static bool IsPngShape(int type)
        {
            return type == (int)CrosshairShapeType.Png;
        }

        private static string SanitizeFileName(string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < invalid.Length; i++)
            {
                name = name.Replace(invalid[i], '_');
            }

            return string.IsNullOrEmpty(name) ? "Preset" : name;
        }

        private float Slider(
            string label,
            float value,
            float min,
            float max,
            float defaultValue = float.NaN)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(
                new GUIContent(label, ShapeSettingTooltip(label)),
                GUILayout.Width(84f));
            float updated = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.Label(updated.ToString("0.00"), GUILayout.Width(42f));
            if (!float.IsNaN(defaultValue) &&
                GUILayout.Button(
                    new GUIContent(
                        "Reset",
                        "Restore " + label + " to " +
                        defaultValue.ToString("0.###") + "."),
                    GUILayout.Width(52f)))
            {
                updated = defaultValue;
            }

            GUILayout.EndHorizontal();
            if (!Mathf.Approximately(updated, value))
            {
                MarkDirty();
            }

            return updated;
        }

        private static GUIContent Tip(string label, string tip)
        {
            return new GUIContent(label, tip);
        }

        private static GUIContent[] ShapeContents()
        {
            GUIContent[] contents = new GUIContent[ShapeOptions.Length];
            for (int i = 0; i < ShapeOptions.Length; i++)
            {
                contents[i] = new GUIContent(
                    ShapeOptions[i].Name,
                    "Add or select " + ShapeOptions[i].Name + ".");
            }

            return contents;
        }

        private static string ShapeSettingTooltip(string label)
        {
            switch (label)
            {
                case "Width":
                    return "Horizontal shape extent. Wide shapes can be used for brackets and target boxes.";
                case "Height":
                    return "Vertical shape extent.";
                case "Border Width":
                    return "Outline thickness independent of width and height.";
                case "Corner Radius":
                    return "Corner rounding for Box, Rectangle, Rounded Box, and Target Box.";
                case "Gap":
                    return "Inner gap for cross, chevron, tick, and bracket shapes.";
                case "Dash Count":
                    return "Number of dashes for Dashed Circle and Dashed Box.";
                case "Offset X":
                    return "Horizontal offset inside the 256x256 marker texture.";
                case "Offset Y":
                    return "Vertical offset inside the 256x256 marker texture.";
                case "Rotation":
                    return "Rotate the shape around its center.";
                case "Target Scale":
                    return "Multiplier applied when this preset is used as a target marker.";
                default:
                    return label;
            }
        }

        private Color ColorSliders(Color color)
        {
            color.r = Slider("R", color.r, 0f, 1f);
            color.g = Slider("G", color.g, 0f, 1f);
            color.b = Slider("B", color.b, 0f, 1f);
            color.a = Slider("A", color.a, 0f, 1f);
            return color;
        }

        private bool ShortcutPressed(KeyboardShortcut shortcut)
        {
            try
            {
                return shortcut.IsDown();
            }
            catch
            {
                return false;
            }
        }

        private string CrosshairRoot =>
            Path.Combine(Paths.PluginPath, "SeeThroughAirframe", "Crosshairs");

        private string PresetDirectory =>
            Path.Combine(CrosshairRoot, "Presets");
    }
}
