using System;
using System.Collections.Generic;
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
        public List<CrosshairShape> Shapes = new List<CrosshairShape>();
    }

    internal sealed class CrosshairEditor
    {
        private const int WindowId = 0x5EA7C0;
        private const int MarkerSize = 256;
        private const float MinWindowWidth = 720f;
        private const float MinWindowHeight = 560f;
        private const float ResizeGripSize = 22f;
        private const float ConfirmSeconds = 6f;

        /// <summary>
        /// Additional font scale applied on top of Screen.height / 1080.
        /// The F10 settings window can assign this later; it defaults to 1.
        /// </summary>
        public static float UiFontScale = 1f;

        /// <summary>
        /// Accent color used by the crosshair editor. The F10 settings window
        /// can assign the current UI theme accent here; it defaults to the
        /// editor's original green.
        /// </summary>
        public static Color ThemeAccent = new Color(0.35f, 1f, 0.55f);

        private enum StatusSeverity
        {
            Info,
            Success,
            Warning,
            Error
        }

        private enum EditorPopup
        {
            None,
            PresetDropdown,
            PresetMenu,
            OutlineStyle,
            FlirScope,
            CctvScope,
            ContourMore,
            PngMore
        }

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
        private readonly ConfigEntry<TargetContourScope> _contourCctvScope;
        private readonly ConfigEntry<bool> _contourOverlay;
        private readonly ConfigEntry<Color> _contourColor;
        private readonly ConfigEntry<float> _contourThickness;
        private readonly ConfigEntry<float> _contourOpacity;
        private readonly ConfigEntry<bool> _contourMaskFlipY;
        private readonly ConfigEntry<float> _contourSmoothing;
        private readonly ConfigEntry<bool> _contourKeepPrevious;
        private readonly ConfigEntry<int> _contourMaxTargets;
        private readonly ConfigEntry<KeyboardShortcut> _editorKey;

        public Action MarkerApplied { get; set; }
        private readonly ConfigEntry<KeyboardShortcut> _reloadPngKey;
        private readonly ConfigEntry<string> _pngPath;
        private readonly ConfigEntry<bool> _pauseWhileEditing;
        private readonly ConfigEntry<string> _activePresetEntry;

        private readonly Dictionary<string, Texture2D> _pngCache =
            new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, DateTime> _pngCacheTimes =
            new Dictionary<string, DateTime>();
        private readonly Dictionary<string, DateTime> _pngFailureTimes =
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
        private bool _dirty;
        private bool _paused;
        private bool _cursorSaved;
        private bool _prevCursorVisible;
        private CursorLockMode _prevCursorLock;
        private float _prevTimeScale = 1f;

        private Rect _windowRect = new Rect(70f, 70f, 820f, 840f);
        private float _layoutWidth = 820f;
        private float _layoutHeight = 840f;
        private bool _resizing;
        private Vector2 _shapeListScroll;
        private Vector2 _shapeEditorScroll;
        private Vector2 _contourScroll;
        private Vector2 _pngListScroll;
        private Vector2 _presetListScroll;
        private bool _shapePickerOpen;
        private string _shapeTypeSearch = string.Empty;
        private bool _addShapeOpen;
        private string _addShapeSearch = string.Empty;
        private bool _transformGroupOpen = true;
        private bool _colorGroupOpen = true;
        private bool _pngGroupOpen = true;
        private int _selectedShape = -1;
        private int _pendingDeleteShape = -1;
        private int _pendingMoveShape = -1;
        private int _pendingMoveDelta;
        private int _page;
        private EditorPopup _openPopup;
        private EditorPopup _popupAtFrameStart;
        private Rect _popupAnchor;
        private Rect _presetDropdownAnchor;
        private Rect _contourPopupAnchor;
        private string _presetName = "Default";
        private string _presetStatus = string.Empty;
        private StatusSeverity _statusSeverity = StatusSeverity.Info;
        private float _statusExpireAt;
        private string[] _presetFiles = new string[0];
        private string _selectedPresetFile = string.Empty;
        private string _deletePresetConfirmFile = string.Empty;
        private float _deletePresetConfirmUntil;
        private string _overwritePresetConfirmPath = string.Empty;
        private bool _overwritePresetConfirmSaveAs;
        private float _overwritePresetConfirmUntil;
        private float _clearAllConfirmUntil;
        private float _resetDefaultConfirmUntil;
        private bool _recoveryNeeded;
        private string _recoveryPath = string.Empty;
        private string[] _pngFiles = new string[0];
        private string _pngValidationKey = string.Empty;
        private string _pngResolvedPath = string.Empty;
        private string _pngValidationError = string.Empty;
        private string _pngDimensions = string.Empty;
        private string _lastPngError = string.Empty;
        private string _lastPngErrorPath = string.Empty;
        private DateTime _pngFolderWriteTimeUtc = DateTime.MinValue;
        private float _nextPngFolderPoll;
        private Texture2D _contourPreviewTexture;
        private string _contourPreviewKey = string.Empty;
        private bool _contourPreviewDirty = true;
        private bool _contourPreviewForceFull = true;
        private int _contourPreviewSize;
        private float _contourPreviewNextBuild;
        private float _lastMouseDragTime = -10f;

        private float _uiScale = 1f;
        private float _styleScale = -1f;
        private Color _styleAccent;
        private int _bodyFontSize = 13;
        private int _smallFontSize = 11;
        private int _titleFontSize = 15;
        private int _titleBarHeight = 24;
        private float _rowHeight = 24f;
        private float _tabRowHeight = 28f;
        private float _chipHeight = 22f;
        private float _contentPadding = 10f;
        private GUIStyle _windowStyle;
        private Texture2D _windowTexture;
        private Texture2D _popupTexture;
        private GUIStyle _labelStyle;
        private GUIStyle _labelWrapStyle;
        private GUIStyle _helpStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _listButtonStyle;
        private GUIStyle _primaryButtonStyle;
        private GUIStyle _selectedButtonStyle;
        private GUIStyle _sectionButtonStyle;
        private GUIStyle _toggleStyle;
        private GUIStyle _textFieldStyle;
        private GUIStyle _tabStyle;
        private GUIStyle _tabActiveStyle;
        private GUIStyle _chipStyle;
        private GUIStyle _cardStyle;
        private GUIStyle _popupStyle;
        private GUIStyle _headingStyle;
        private GUIStyle _statusStyle;
        private GUIStyle _dimStyle;
        private GUIStyle _errorStyle;
        private GUIStyle _warningStyle;
        private GUIStyle _successStyle;
        private GUIStyle _colorLabelStyle;
        private GUIStyle _colorFieldStyle;
        private GUIStyle _colorSmallStyle;
        private GUIStyle _colorPanelStyle;

        public CrosshairEditor(
            ConfigFile config,
            Action<string> log,
            ConfigEntry<TargetOutlineStyle> styleEntry,
            ConfigEntry<TargetContourScope> contourScope,
            ConfigEntry<TargetContourScope> contourCctvScope,
            ConfigEntry<bool> contourOverlay,
            ConfigEntry<Color> contourColor,
            ConfigEntry<float> contourThickness,
            ConfigEntry<float> contourOpacity,
            ConfigEntry<bool> contourMaskFlipY,
            ConfigEntry<float> contourSmoothing,
            ConfigEntry<bool> contourKeepPrevious,
            ConfigEntry<int> contourMaxTargets,
            MenuAnimationSettings menuAnimation,
            TooltipSettings tooltips)
        {
            _config = config;
            _log = log;
            _styleEntry = styleEntry;
            _contourScope = contourScope;
            _contourCctvScope = contourCctvScope;
            _contourOverlay = contourOverlay;
            _contourColor = contourColor;
            _contourThickness = contourThickness;
            _contourOpacity = contourOpacity;
            _contourMaskFlipY = contourMaskFlipY;
            _contourSmoothing = contourSmoothing;
            _contourKeepPrevious = contourKeepPrevious;
            _contourMaxTargets = contourMaxTargets;
            _windowAnimator = new WindowAnimator(
                menuAnimation,
                false);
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
                "Load the PNG images in the current preset again without replacing the preset.");

            _pngPath = config.Bind(
                "Crosshair Editor",
                "Custom PNG Path",
                string.Empty,
                "Choose a PNG file for the marker. Files inside the Crosshairs folder appear in the PNG Import list. " +
                "External files are copied into the Crosshairs folder when imported.");

            _pauseWhileEditing = config.Bind(
                "Crosshair Editor",
                "Pause While Editing",
                false,
                "Pause the game while the crosshair editor is open.");

            _activePresetEntry = config.Bind(
                "Crosshair Editor",
                "Active Preset",
                string.Empty,
                "Preset file name applied from the crosshair editor. Restored on startup before the configured PNG fallback.");

            EnsureDirectories();
            LoadDefaultPreset();
            RefreshPresetList();
            RefreshPngList(false);
            LoadWindowRect();

            bool restored = TryRestoreActivePreset();
            if (!restored)
            {
                bool recovery = _recoveryNeeded;
                string fallbackPath = ResolvePngPath(_pngPath.Value);
                if (!string.IsNullOrEmpty(fallbackPath) && File.Exists(fallbackPath))
                {
                    ImportPngAsPreset(fallbackPath, false);
                }

                if (recovery)
                {
                    _recoveryNeeded = true;
                    SetStatus(
                        "The active preset could not be restored. Load the built-in default or choose a preset.",
                        StatusSeverity.Error);
                }
            }

            RebuildMarkerTexture();
            if (_recoveryNeeded)
            {
                _dirty = true;
            }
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
        public bool IsAnimating =>
            _windowAnimator != null && _windowAnimator.IsAnimating;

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

            float now = Time.unscaledTime;
            if (_statusExpireAt > 0f && now >= _statusExpireAt)
            {
                _presetStatus = string.Empty;
                _statusExpireAt = 0f;
            }

            ExpireConfirmations(now);
            if (_open)
            {
                MaybeAutoRefreshPngList();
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

            EnsureStyles();

            Event currentEvent = Event.current;
            if (currentEvent != null)
            {
                if (currentEvent.type == EventType.MouseDrag)
                {
                    _lastMouseDragTime = Time.unscaledTime;
                }
                else if (currentEvent.type == EventType.MouseUp)
                {
                    _contourPreviewForceFull = true;
                }
            }

            bool interactive = _windowAnimator == null || _windowAnimator.IsInteractive;
            int originalDepth = GUI.depth;
            string previousGuiTooltip = GUI.tooltip;
            GUI.tooltip = string.Empty;
            _lastTooltip = string.Empty;
            if (interactive)
            {
                HandleResize();
            }

            const float screenMargin = 8f;
            float maxWidth = Mathf.Max(1f, Screen.width - screenMargin * 2f);
            float maxHeight = Mathf.Max(1f, Screen.height - screenMargin * 2f);
            _windowRect.width = ClampWindowValue(
                _windowRect.width,
                MinWindowWidth,
                maxWidth);
            _windowRect.height = ClampWindowValue(
                _windowRect.height,
                MinWindowHeight,
                maxHeight);
            _windowRect.x = ClampWindowValue(
                _windowRect.x,
                screenMargin,
                Mathf.Max(screenMargin, Screen.width - screenMargin - _windowRect.width));
            _windowRect.y = ClampWindowValue(
                _windowRect.y,
                screenMargin,
                Mathf.Max(screenMargin, Screen.height - screenMargin - _windowRect.height));
            _layoutWidth = _windowRect.width;
            _layoutHeight = _windowRect.height;

            GUI.depth = -2000;
            float width = _layoutWidth;
            float height = _layoutHeight;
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

            GUIStyle originalButton = GUI.skin.button;
            GUIStyle originalTextField = GUI.skin.textField;
            GUIStyle originalLabel = GUI.skin.label;
            GUIStyle originalToggle = GUI.skin.toggle;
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
                GUI.skin.button = _buttonStyle;
                GUI.skin.textField = _textFieldStyle;
                GUI.skin.label = _labelStyle;
                GUI.skin.toggle = _toggleStyle;
                result = GUILayout.Window(
                    WindowId,
                    drawRect,
                    DrawWindow,
                    "HMD FLIR Overlay - Crosshair Editor",
                    _windowStyle,
                    GUILayout.Width(width),
                    GUILayout.Height(height));
            }
            finally
            {
                GUI.skin.button = originalButton;
                GUI.skin.textField = originalTextField;
                GUI.skin.label = originalLabel;
                GUI.skin.toggle = originalToggle;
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
                float clampedX = ClampWindowValue(
                    result.x,
                    screenMargin,
                    Mathf.Max(screenMargin, Screen.width - screenMargin - width));
                float clampedY = ClampWindowValue(
                    result.y,
                    screenMargin,
                    Mathf.Max(screenMargin, Screen.height - screenMargin - height));
                _windowRect = new Rect(clampedX, clampedY, width, height);
                Rect gripRect = new Rect(
                    _windowRect.xMax - ResizeGripSize,
                    _windowRect.yMax - ResizeGripSize,
                    ResizeGripSize,
                    ResizeGripSize);
                DrawResizeGrip(gripRect);
                Event hoverEvent = Event.current;
                if (hoverEvent != null &&
                    gripRect.Contains(hoverEvent.mousePosition))
                {
                    _lastTooltip = "Drag to resize the crosshair editor.";
                }
            }

            bool tooltipBlocked =
                !interactive ||
                _openPopup != EditorPopup.None ||
                Time.unscaledTime - _lastMouseDragTime < 0.15f;
            _tooltipController?.Draw(
                tooltipBlocked ? string.Empty : _lastTooltip,
                tooltipBlocked,
                animationAlpha);
            GUI.depth = originalDepth;
            GUI.tooltip = previousGuiTooltip;
        }

        private void EnsureStyles()
        {
            float screenScale = Mathf.Clamp(Screen.height / 1080f, 0.85f, 1.8f);
            float requestedScale = Mathf.Clamp(UiFontScale, 0.5f, 2.5f);
            float scale = Mathf.Clamp(screenScale * requestedScale, 0.75f, 2.4f);
            Color accent = ThemeAccent;
            if (_windowStyle != null &&
                Mathf.Abs(_styleScale - scale) < 0.001f &&
                _styleAccent == accent)
            {
                return;
            }

            _uiScale = scale;
            _styleScale = scale;
            _styleAccent = accent;
            _bodyFontSize = Mathf.Clamp(Mathf.RoundToInt(13f * scale), 10, 30);
            _smallFontSize = Mathf.Max(9, _bodyFontSize - 2);
            _titleFontSize = _bodyFontSize + 2;
            _rowHeight = Mathf.Ceil(_bodyFontSize * 1.8f);
            _tabRowHeight = Mathf.Ceil(_bodyFontSize * 2.1f);
            _chipHeight = Mathf.Ceil(_smallFontSize * 1.9f);
            _contentPadding = Mathf.Max(8f, Mathf.Round(_bodyFontSize * 0.75f));
            _titleBarHeight = Mathf.CeilToInt(_titleFontSize * 1.8f);

            if (_windowTexture == null)
            {
                _windowTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    name = "STA Crosshair Window",
                    hideFlags = HideFlags.DontSave,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                _windowTexture.SetPixel(0, 0, new Color(0.012f, 0.032f, 0.024f, 1f));
                _windowTexture.Apply();
            }

            if (_popupTexture == null)
            {
                _popupTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    name = "STA Crosshair Popup",
                    hideFlags = HideFlags.DontSave,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                _popupTexture.SetPixel(0, 0, new Color(0.018f, 0.040f, 0.030f, 1f));
                _popupTexture.Apply();
            }

            _windowStyle = new GUIStyle(GUI.skin.window)
            {
                border = new RectOffset(4, 4, _titleBarHeight, 4),
                fontSize = _titleFontSize,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip
            };
            _windowStyle.normal.background = _windowTexture;
            _windowStyle.onNormal.background = _windowTexture;
            _windowStyle.normal.textColor = accent;
            _windowStyle.onNormal.textColor = accent;

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = _bodyFontSize,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            _labelWrapStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = _bodyFontSize,
                wordWrap = true,
                clipping = TextClipping.Clip
            };
            _helpStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = _smallFontSize,
                wordWrap = true,
                clipping = TextClipping.Clip
            };
            _helpStyle.normal.textColor = new Color(0.78f, 0.86f, 0.82f);
            _smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = _smallFontSize,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            _smallStyle.normal.textColor = new Color(0.72f, 0.82f, 0.78f);

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = _bodyFontSize,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(6, 6, 3, 3)
            };
            _listButtonStyle = new GUIStyle(_buttonStyle)
            {
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            _primaryButtonStyle = new GUIStyle(_buttonStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _primaryButtonStyle.normal.textColor = accent;
            _primaryButtonStyle.hover.textColor = accent;
            _selectedButtonStyle = new GUIStyle(_buttonStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _selectedButtonStyle.normal.textColor = accent;
            _selectedButtonStyle.hover.textColor = accent;
            _sectionButtonStyle = new GUIStyle(_buttonStyle)
            {
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                fontStyle = FontStyle.Bold
            };
            _toggleStyle = new GUIStyle(GUI.skin.toggle)
            {
                fontSize = _bodyFontSize,
                wordWrap = true,
                clipping = TextClipping.Clip
            };
            _textFieldStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = _bodyFontSize
            };
            _tabStyle = new GUIStyle(_buttonStyle)
            {
                fontStyle = FontStyle.Normal,
                wordWrap = false
            };
            _tabActiveStyle = new GUIStyle(_tabStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _tabActiveStyle.normal.textColor = accent;
            _tabActiveStyle.hover.textColor = accent;
            _chipStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = _smallFontSize,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(8, 8, 2, 2)
            };
            _cardStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = _smallFontSize,
                wordWrap = true,
                clipping = TextClipping.Clip,
                padding = new RectOffset(10, 10, 8, 8)
            };
            _popupStyle = new GUIStyle(_cardStyle);
            _popupStyle.normal.background = _popupTexture;
            _popupStyle.hover.background = _popupTexture;
            _popupStyle.active.background = _popupTexture;
            _popupStyle.focused.background = _popupTexture;
            _popupStyle.onNormal.background = _popupTexture;
            _popupStyle.border = new RectOffset(1, 1, 1, 1);
            _headingStyle = new GUIStyle(_labelStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _headingStyle.normal.textColor = accent;
            _statusStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = _smallFontSize,
                wordWrap = false,
                clipping = TextClipping.Clip,
                fontStyle = FontStyle.Bold
            };
            _statusStyle.normal.textColor = Color.white;
            _dimStyle = new GUIStyle(_smallStyle);
            _dimStyle.normal.textColor = new Color(0.55f, 0.65f, 0.6f);
            _errorStyle = new GUIStyle(_helpStyle);
            _errorStyle.normal.textColor = new Color(1f, 0.5f, 0.45f);
            _warningStyle = new GUIStyle(_helpStyle);
            _warningStyle.normal.textColor = new Color(1f, 0.82f, 0.35f);
            _successStyle = new GUIStyle(_helpStyle);
            _successStyle.normal.textColor = new Color(0.45f, 1f, 0.6f);
            _colorLabelStyle = new GUIStyle(_labelStyle);
            _colorFieldStyle = new GUIStyle(_textFieldStyle);
            _colorSmallStyle = new GUIStyle(_smallStyle);
            _colorPanelStyle = new GUIStyle(_cardStyle);

            Font bodyFont = StaUi.BodyFont;
            Font headerFont = StaUi.HeaderFont;
            Font valueFont = StaUi.ValueFont;
            _windowStyle.font = headerFont;
            _headingStyle.font = headerFont;
            _sectionButtonStyle.font = headerFont;
            _tabActiveStyle.font = headerFont;
            _primaryButtonStyle.font = headerFont;
            _selectedButtonStyle.font = headerFont;
            _labelStyle.font = bodyFont;
            _labelWrapStyle.font = bodyFont;
            _helpStyle.font = bodyFont;
            _smallStyle.font = bodyFont;
            _buttonStyle.font = bodyFont;
            _listButtonStyle.font = bodyFont;
            _toggleStyle.font = bodyFont;
            _tabStyle.font = bodyFont;
            _cardStyle.font = bodyFont;
            _popupStyle.font = bodyFont;
            _dimStyle.font = bodyFont;
            _errorStyle.font = bodyFont;
            _warningStyle.font = bodyFont;
            _successStyle.font = bodyFont;
            _chipStyle.font = bodyFont;
            _textFieldStyle.font = valueFont;
            _statusStyle.font = valueFont;
            _colorFieldStyle.font = valueFont;
            _colorLabelStyle.font = bodyFont;
            _colorSmallStyle.font = bodyFont;
            _colorPanelStyle.font = bodyFont;
        }

        private void HandleResize()
        {
            const float screenMargin = 8f;
            float maxWidth = Mathf.Max(1f, Screen.width - screenMargin * 2f);
            float maxHeight = Mathf.Max(1f, Screen.height - screenMargin * 2f);
            if (!_resizing)
            {
                Rect handle = new Rect(
                    _windowRect.xMax - ResizeGripSize,
                    _windowRect.yMax - ResizeGripSize,
                    ResizeGripSize,
                    ResizeGripSize);
                if (Event.current.type == EventType.MouseDown &&
                    Event.current.button == 0 &&
                    handle.Contains(Event.current.mousePosition))
                {
                    _resizing = true;
                    Event.current.Use();
                }

                return;
            }

            if (Event.current.type == EventType.MouseDrag)
            {
                _windowRect.width = ClampWindowValue(
                    _windowRect.width + Event.current.delta.x,
                    MinWindowWidth,
                    maxWidth);
                _windowRect.height = ClampWindowValue(
                    _windowRect.height + Event.current.delta.y,
                    MinWindowHeight,
                    maxHeight);
                Event.current.Use();
            }
            else if (Event.current.type == EventType.MouseUp)
            {
                _resizing = false;
                SaveWindowRect();
                Event.current.Use();
            }
        }

        private void DrawResizeGrip(Rect rect)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            Color previous = GUI.color;
            GUI.color = new Color(
                ThemeAccent.r,
                ThemeAccent.g,
                ThemeAccent.b,
                0.9f);
            for (int i = 0; i < 5; i++)
            {
                GUI.DrawTexture(
                    new Rect(
                        rect.xMax - 6f - i * 4f,
                        rect.yMax - 6f - i * 4f,
                        4f,
                        4f),
                    Texture2D.whiteTexture);
            }

            GUI.color = previous;
        }

        private static float ClampWindowValue(float value, float min, float max)
        {
            return Mathf.Clamp(value, Mathf.Min(min, max), max);
        }

        private void SetStatus(
            string message,
            StatusSeverity severity,
            float autoClearSeconds = -1f)
        {
            _presetStatus = message ?? string.Empty;
            _statusSeverity = severity;
            if (autoClearSeconds < 0f)
            {
                if (severity == StatusSeverity.Success)
                {
                    autoClearSeconds = 5f;
                }
                else if (severity == StatusSeverity.Info)
                {
                    autoClearSeconds = 8f;
                }
                else
                {
                    autoClearSeconds = 0f;
                }
            }

            _statusExpireAt = autoClearSeconds > 0f
                ? Time.unscaledTime + autoClearSeconds
                : 0f;
            if (severity == StatusSeverity.Error &&
                !string.IsNullOrEmpty(_presetStatus))
            {
                _log?.Invoke("Crosshair editor: " + _presetStatus);
            }
        }

        private void ExpireConfirmations(float now)
        {
            if (_deletePresetConfirmUntil > 0f &&
                now >= _deletePresetConfirmUntil)
            {
                _deletePresetConfirmFile = string.Empty;
                _deletePresetConfirmUntil = 0f;
            }

            if (_overwritePresetConfirmUntil > 0f &&
                now >= _overwritePresetConfirmUntil)
            {
                _overwritePresetConfirmPath = string.Empty;
                _overwritePresetConfirmSaveAs = false;
                _overwritePresetConfirmUntil = 0f;
            }

            if (_clearAllConfirmUntil > 0f && now >= _clearAllConfirmUntil)
            {
                _clearAllConfirmUntil = 0f;
            }

            if (_resetDefaultConfirmUntil > 0f &&
                now >= _resetDefaultConfirmUntil)
            {
                _resetDefaultConfirmUntil = 0f;
            }
        }

        private static int RemainingSeconds(float until)
        {
            return Mathf.Max(0, Mathf.CeilToInt(until - Time.unscaledTime));
        }

        private static Color StatusColor(StatusSeverity severity)
        {
            switch (severity)
            {
                case StatusSeverity.Success:
                    return new Color(0.4f, 1f, 0.55f);
                case StatusSeverity.Warning:
                    return new Color(1f, 0.82f, 0.32f);
                case StatusSeverity.Error:
                    return new Color(1f, 0.45f, 0.4f);
                default:
                    return new Color(0.65f, 0.82f, 1f);
            }
        }

        public void Dispose()
        {
            CloseImmediate();
            DestroyTexture(ref _markerTexture);
            DestroyTexture(ref _previewTexture);
            DestroyTexture(ref _contourPreviewTexture);
            DestroyTexture(ref _windowTexture);
            DestroyTexture(ref _popupTexture);

            foreach (KeyValuePair<string, Texture2D> entry in _pngCache)
            {
                Texture2D texture = entry.Value;
                DestroyTexture(ref texture);
            }

            _pngCache.Clear();
            _pngCacheTimes.Clear();
            _pngFailureTimes.Clear();
        }

        private void DrawWindow(int id)
        {
            _popupAtFrameStart = _openPopup;
            Color previousColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, previousColor.a);
            GUI.DrawTexture(
                new Rect(0f, 0f, _layoutWidth, _layoutHeight),
                _windowTexture);
            GUI.color = previousColor;

            float contentWidth = Mathf.Max(
                160f,
                _layoutWidth - _contentPadding * 2f - 6f);
            float contentHeight = Mathf.Max(
                120f,
                _layoutHeight - _titleBarHeight - _contentPadding * 2f - 4f);
            float headerHeight = _tabRowHeight + _chipHeight + 16f;
            float footerHeight = _rowHeight + 14f;
            float bodyHeight = Mathf.Max(
                100f,
                contentHeight - headerHeight - footerHeight + 12f);

            GUILayout.BeginVertical(
                GUILayout.Width(contentWidth),
                GUILayout.Height(contentHeight));
            DrawHeader(contentWidth);
            GUILayout.Space(6f);
            DrawPageBody(bodyHeight, contentWidth);
            GUILayout.Space(4f);
            DrawFooter(contentWidth);
            GUILayout.EndVertical();

            DrawActivePopup();
            _lastTooltip = GUI.tooltip;
            GUI.DragWindow(new Rect(0f, 0f, 10000f, _titleBarHeight));
        }

        private void DrawHeader(float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(_tabRowHeight));
            for (int i = 0; i < 2; i++)
            {
                GUIStyle style = i == _page ? _tabActiveStyle : _tabStyle;
                if (GUILayout.Button(
                        PageContent(i),
                        style,
                        GUILayout.ExpandWidth(true),
                        GUILayout.Height(_tabRowHeight)))
                {
                    SetPage(i);
                }

                if (i == 0)
                {
                    GUILayout.Space(4f);
                }
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal(GUILayout.Height(_chipHeight));
            string editing = EditingPresetDisplayName() +
                             (_dirty ? " *" : string.Empty);
            DrawChip(
                "Editing: " + editing,
                _dirty
                    ? "This preset has unsaved changes."
                    : (string.IsNullOrEmpty(_selectedPresetFile)
                        ? "This marker has not been saved as a preset yet."
                        : _selectedPresetFile));
            GUILayout.Space(4f);
            string activePath = ResolveActivePresetPath();
            DrawChip(
                "Active: " + ActivePresetDisplayName(),
                string.IsNullOrEmpty(activePath)
                    ? "No preset has been applied in game yet."
                    : activePath);
            GUILayout.EndHorizontal();
        }

        private static GUIContent PageContent(int page)
        {
            return page == 1
                ? new GUIContent(
                    "PNG Import",
                    "Choose a PNG file to use as a marker or add to the current marker.")
                : new GUIContent(
                    "Shape Editor",
                    "Build and edit the marker from shapes and PNG images.");
        }

        private void SetPage(int page)
        {
            page = Mathf.Clamp(page, 0, 1);
            if (_page == page)
            {
                return;
            }

            _page = page;
            _openPopup = EditorPopup.None;
            _shapeListScroll = Vector2.zero;
            _shapeEditorScroll = Vector2.zero;
            _pngListScroll = Vector2.zero;
            if (page == 1)
            {
                RefreshPngList(false);
                UpdatePngValidation(true);
            }
            else
            {
                RefreshPresetList();
            }
        }

        private void DrawChip(string text, string tooltip)
        {
            GUILayout.Label(
                new GUIContent(text, tooltip),
                _chipStyle,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(_chipHeight));
        }

        private string EditingPresetDisplayName()
        {
            string name = !string.IsNullOrEmpty(_selectedPresetFile)
                ? Path.GetFileNameWithoutExtension(_selectedPresetFile)
                : (_presetName ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(name) && _preset != null)
            {
                name = (_preset.Name ?? string.Empty).Trim();
            }

            if (name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                name = Path.GetFileNameWithoutExtension(name);
            }

            return string.IsNullOrEmpty(name) ? "Unsaved" : name;
        }

        private string ActivePresetDisplayName()
        {
            string raw = Path.GetFileNameWithoutExtension(
                _activePresetEntry.Value ?? string.Empty);
            return string.IsNullOrEmpty(raw) ? "(none)" : raw;
        }

        private string ResolveActivePresetPath()
        {
            string value = NormalizePathText(_activePresetEntry.Value);
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            if (!value.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                value += ".json";
            }

            return Path.IsPathRooted(value)
                ? value
                : Path.Combine(PresetDirectory, value);
        }

        private void DrawPageBody(float height, float width)
        {
            if (_page == 1)
            {
                DrawPngImportPage(height, width);
                return;
            }

            DrawShapeEditorPage(height, width);
        }

        private void DrawShapeEditorPage(float height, float width)
        {
            DrawPresetBar(width);
            GUILayout.Space(6f);

            float columnsHeight = Mathf.Max(160f, height - _rowHeight - 10f);
            float gap = 8f;
            float leftWidth = Mathf.Clamp(
                (width - gap) * 0.52f,
                280f,
                640f);
            if (leftWidth > width - gap - 220f)
            {
                leftWidth = Mathf.Max(240f, width - gap - 220f);
            }

            float rightWidth = Mathf.Max(200f, width - leftWidth - gap);
            GUILayout.BeginHorizontal(GUILayout.Height(columnsHeight));
            GUILayout.BeginVertical(
                GUILayout.Width(leftWidth),
                GUILayout.Height(columnsHeight));
            float shapesHeight = Mathf.Clamp(
                columnsHeight * 0.34f,
                130f,
                280f);
            DrawShapesCard(shapesHeight, leftWidth);
            DrawDivider(leftWidth);
            float editorHeight = Mathf.Max(
                120f,
                columnsHeight - shapesHeight - 9f);
            DrawShapeEditorCard(editorHeight, leftWidth);
            GUILayout.EndVertical();

            GUILayout.Space(gap);

            GUILayout.BeginVertical(
                GUILayout.Width(rightWidth),
                GUILayout.Height(columnsHeight));
            float actionsHeight = Mathf.Clamp(
                _rowHeight * 3.3f,
                62f,
                130f);
            float previewHeight = Mathf.Clamp(
                columnsHeight * 0.40f,
                140f,
                300f);
            float minContourHeight = Mathf.Clamp(
                _rowHeight * 10.2f,
                190f,
                380f);
            if (previewHeight + actionsHeight + 12f + minContourHeight >
                columnsHeight)
            {
                previewHeight = Mathf.Max(
                    150f,
                    columnsHeight - actionsHeight - 12f - minContourHeight);
            }

            DrawPreviewCard(previewHeight, rightWidth);
            GUILayout.Space(6f);
            DrawMarkerActionsCard(actionsHeight, rightWidth);
            GUILayout.Space(6f);
            float contourHeight = Mathf.Max(
                90f,
                columnsHeight - previewHeight - actionsHeight - 12f);
            if (_recoveryNeeded)
            {
                DrawRecoveryCard(contourHeight, rightWidth);
            }
            else
            {
                DrawContourOptionsCard(contourHeight, rightWidth);
            }

            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }

        private void DrawPresetBar(float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(_rowHeight));
            string label = "Preset: " + EditingPresetDisplayName() +
                           (_dirty ? " *" : string.Empty) + "  v";
            bool presetClicked = GUILayout.Button(
                new GUIContent(
                    label,
                    "Choose a saved preset. An asterisk means there are unsaved changes."),
                _listButtonStyle,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(_rowHeight));
            _presetDropdownAnchor = GUILayoutUtility.GetLastRect();
            if (presetClicked)
            {
                _popupAnchor = _presetDropdownAnchor;
                _openPopup = _openPopup == EditorPopup.PresetDropdown
                    ? EditorPopup.None
                    : EditorPopup.PresetDropdown;
                if (_openPopup == EditorPopup.PresetDropdown)
                {
                    _presetListScroll = Vector2.zero;
                }
            }

            float saveWidth = Mathf.Clamp(
                _bodyFontSize * 3.8f,
                56f,
                96f);
            float saveAsWidth = Mathf.Clamp(
                _bodyFontSize * 5.2f,
                70f,
                124f);
            float menuWidth = Mathf.Clamp(
                _bodyFontSize * 2.2f,
                30f,
                50f);
            if (GUILayout.Button(
                    new GUIContent(
                        "Save",
                        "Save changes to this preset. If it has no file yet, save it under the name in the preset menu."),
                    GUILayout.Width(saveWidth),
                    GUILayout.Height(_rowHeight)))
            {
                SavePreset();
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Save As",
                        "Save a copy under the name in the preset menu (the ... button)."),
                    GUILayout.Width(saveAsWidth),
                    GUILayout.Height(_rowHeight)))
            {
                SavePresetAs();
            }

            bool menuClicked = GUILayout.Button(
                new GUIContent(
                    "...",
                    "Rename, duplicate, delete, export, or change preset options."),
                GUILayout.Width(menuWidth),
                GUILayout.Height(_rowHeight));
            Rect menuRect = GUILayoutUtility.GetLastRect();
            if (menuClicked)
            {
                _popupAnchor = menuRect;
                _openPopup = _openPopup == EditorPopup.PresetMenu
                    ? EditorPopup.None
                    : EditorPopup.PresetMenu;
            }

            GUILayout.EndHorizontal();
        }

        private void DrawShapesCard(float height, float width)
        {
            GUILayout.BeginVertical(_cardStyle, GUILayout.Height(height));
            GUILayout.Label("SHAPES", _headingStyle);
            _shapeListScroll = GUILayout.BeginScrollView(
                _shapeListScroll,
                false,
                true,
                GUIStyle.none,
                GUI.skin.verticalScrollbar,
                GUILayout.Height(Mathf.Max(
                    50f,
                    height - _rowHeight * 2.3f - 24f)));
            if (_addShapeOpen)
            {
                DrawAddShapePicker(width - 22f);
            }
            else
            {
                DrawShapeRows(width - 22f);
            }

            GUILayout.EndScrollView();
            GUILayout.Space(4f);
            if (GUILayout.Button(
                    new GUIContent(
                        _addShapeOpen ? "Close Add Shape" : "+ Add Shape",
                        _addShapeOpen
                            ? "Close the shape picker."
                            : "Add another shape to the marker."),
                    _addShapeOpen ? _selectedButtonStyle : _primaryButtonStyle,
                    GUILayout.Height(_rowHeight * 1.3f)))
            {
                _addShapeOpen = !_addShapeOpen;
                if (_addShapeOpen)
                {
                    _addShapeSearch = string.Empty;
                    _shapeListScroll = Vector2.zero;
                }
            }

            GUILayout.EndVertical();
        }

        private void DrawShapeRows(float width)
        {
            if (_preset == null || _preset.Shapes == null)
            {
                GUILayout.Label("No preset is loaded.", _helpStyle);
                return;
            }

            if (_preset.Shapes.Count == 0)
            {
                GUILayout.Label(
                    "No shapes yet. Use + Add Shape below.",
                    _helpStyle);
            }

            float smallButton = Mathf.Clamp(
                _bodyFontSize * 1.9f,
                24f,
                42f);
            float toggleSize = Mathf.Clamp(_rowHeight, 20f, 36f);
            for (int i = 0; i < _preset.Shapes.Count; i++)
            {
                CrosshairShape shape = _preset.Shapes[i];
                if (shape == null)
                {
                    continue;
                }

                GUILayout.BeginHorizontal(GUILayout.Height(_rowHeight));
                bool enabled = GUILayout.Toggle(
                    shape.Enabled,
                    GUIContent.none,
                    _toggleStyle,
                    GUILayout.Width(toggleSize),
                    GUILayout.Height(_rowHeight));
                if (enabled != shape.Enabled)
                {
                    shape.Enabled = enabled;
                    MarkDirty();
                }

                string typeName = GetShapeName(shape.Type);
                if (GUILayout.Button(
                        new GUIContent(
                            (i == _selectedShape ? "> " : string.Empty) + typeName,
                            "Edit this " + typeName + " shape."),
                        i == _selectedShape
                            ? _selectedButtonStyle
                            : _listButtonStyle,
                        GUILayout.ExpandWidth(true),
                        GUILayout.Height(_rowHeight)))
                {
                    _selectedShape = i;
                    _shapePickerOpen = false;
                }

                bool previousEnabled = GUI.enabled;
                GUI.enabled = i > 0;
                if (GUILayout.Button(
                        new GUIContent(
                            "\u2191",
                            "Move this shape up in the list."),
                        GUILayout.Width(smallButton),
                        GUILayout.Height(_rowHeight)))
                {
                    _pendingMoveShape = i;
                    _pendingMoveDelta = -1;
                }

                GUI.enabled = i < _preset.Shapes.Count - 1;
                if (GUILayout.Button(
                        new GUIContent(
                            "\u2193",
                            "Move this shape down in the list."),
                        GUILayout.Width(smallButton),
                        GUILayout.Height(_rowHeight)))
                {
                    _pendingMoveShape = i;
                    _pendingMoveDelta = 1;
                }

                GUI.enabled = previousEnabled;
                if (GUILayout.Button(
                        new GUIContent(
                            "\u00d7",
                            "Remove this shape from the marker."),
                        GUILayout.Width(smallButton),
                        GUILayout.Height(_rowHeight)))
                {
                    _pendingDeleteShape = i;
                }

                GUILayout.EndHorizontal();
                if (_pendingDeleteShape >= 0)
                {
                    break;
                }
            }

            if (_pendingDeleteShape >= 0)
            {
                int index = _pendingDeleteShape;
                _pendingDeleteShape = -1;
                _pendingMoveShape = -1;
                _pendingMoveDelta = 0;
                if (index >= 0 && index < _preset.Shapes.Count)
                {
                    _preset.Shapes.RemoveAt(index);
                    if (_selectedShape == index)
                    {
                        _selectedShape = -1;
                    }
                    else if (_selectedShape > index)
                    {
                        _selectedShape--;
                    }

                    if (_selectedShape >= _preset.Shapes.Count)
                    {
                        _selectedShape = _preset.Shapes.Count - 1;
                    }

                    MarkDirty();
                    SetStatus("Shape removed.", StatusSeverity.Success);
                }
            }
            else if (_pendingMoveShape >= 0)
            {
                int index = _pendingMoveShape;
                int delta = _pendingMoveDelta;
                _pendingMoveShape = -1;
                _pendingMoveDelta = 0;
                MoveShape(index, delta);
            }
        }

        private void DrawAddShapePicker(float width)
        {
            GUILayout.Label("Add a Shape", _headingStyle);
            GUILayout.BeginHorizontal();
            _addShapeSearch = GUILayout.TextField(
                _addShapeSearch ?? string.Empty,
                _textFieldStyle,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(_rowHeight));
            if (GUILayout.Button(
                    new GUIContent("Clear", "Clear the shape search."),
                    GUILayout.Width(SmallButtonWidth),
                    GUILayout.Height(_rowHeight)))
            {
                _addShapeSearch = string.Empty;
            }

            GUILayout.EndHorizontal();

            ShapeOption[] filtered = FilterShapeOptions(_addShapeSearch);
            if (filtered.Length == 0)
            {
                GUILayout.Label(
                    "No shape types match the search.",
                    _helpStyle);
                return;
            }

            string[] labels = new string[filtered.Length];
            string[] tooltips = new string[filtered.Length];
            for (int i = 0; i < filtered.Length; i++)
            {
                labels[i] = filtered[i].Name;
                tooltips[i] = "Add a " + filtered[i].Name + " shape.";
            }

            int addIndex = DrawChoiceGrid(
                labels,
                tooltips,
                -1,
                2,
                1.1f);
            if (addIndex >= 0 && addIndex < filtered.Length)
            {
                AddShape(filtered[addIndex].Type);
                _addShapeOpen = false;
                _addShapeSearch = string.Empty;
            }
        }

        private void DrawDivider(float width)
        {
            GUILayout.Space(4f);
            Rect rect = GUILayoutUtility.GetRect(width, 1f);
            if (Event.current.type == EventType.Repaint)
            {
                Color previous = GUI.color;
                GUI.color = new Color(
                    ThemeAccent.r,
                    ThemeAccent.g,
                    ThemeAccent.b,
                    0.28f * previous.a);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = previous;
            }

            GUILayout.Space(4f);
        }

        private void DrawShapeEditorCard(float height, float width)
        {
            GUILayout.BeginVertical(_cardStyle, GUILayout.Height(height));
            GUILayout.Label("SHAPE EDITOR", _headingStyle);
            _shapeEditorScroll = GUILayout.BeginScrollView(
                _shapeEditorScroll,
                false,
                false,
                GUIStyle.none,
                GUI.skin.verticalScrollbar,
                GUILayout.ExpandHeight(true));
            DrawSelectedShape(width - 22f);
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawPreviewCard(float height, float width)
        {
            GUILayout.BeginVertical(_cardStyle, GUILayout.Height(height));
            GUILayout.Label("MARKER PREVIEW", _headingStyle);
            float size = Mathf.Clamp(
                Mathf.Min(width - 24f, height - 104f),
                56f,
                260f);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            Rect rect = GUILayoutUtility.GetRect(size, size);
            DrawMarkerPreviewTexture(rect);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            DrawTargetTintToggle();
            if (_previewVisiblePixels == 0)
            {
                GUILayout.Label(
                    "The marker is empty. Apply is blocked.",
                    _warningStyle);
            }
            else if (_previewOpaquePixels > MarkerSize * MarkerSize * 0.95f)
            {
                GUILayout.Label(
                    "The marker is almost fully filled. Check the shape settings.",
                    _warningStyle);
            }

            GUILayout.EndVertical();
        }

        private void DrawMarkerPreviewTexture(Rect rect)
        {
            if (_previewDirty)
            {
                RebuildMarkerTexture();
            }

            Color previous = GUI.color;
            GUI.color = new Color(
                0.10f,
                0.10f,
                0.10f,
                previous.a);
            GUI.DrawTexture(
                rect,
                Texture2D.whiteTexture,
                ScaleMode.StretchToFill,
                false);
            GUI.color = previous;
            if (_previewTexture != null)
            {
                GUI.DrawTexture(
                    rect,
                    _previewTexture,
                    ScaleMode.ScaleToFit,
                    false);
            }
        }

        private void DrawTargetTintToggle()
        {
            bool useTargetColor = GUILayout.Toggle(
                _preset != null && _preset.UseTargetColor,
                new GUIContent(
                    "Use Target Color",
                    "Tint the marker with the target color. Turn off to keep the marker's own colors."),
                _toggleStyle,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(_rowHeight * 1.1f));
            if (_preset != null && useTargetColor != _preset.UseTargetColor)
            {
                _preset.UseTargetColor = useTargetColor;
                MarkDirty();
            }
        }

        private void DrawMarkerActionsCard(float height, float width)
        {
            GUILayout.BeginVertical(_cardStyle, GUILayout.Height(height));
            if (GUILayout.Button(
                    new GUIContent(
                        "Apply & Save",
                        "Apply this marker and save the current preset."),
                    _primaryButtonStyle,
                    GUILayout.Height(_rowHeight * 1.35f)))
            {
                ApplyMarker();
            }

            bool resetPending = Time.unscaledTime <= _resetDefaultConfirmUntil;
            bool clearPending = Time.unscaledTime <= _clearAllConfirmUntil;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent(
                        resetPending ? "Confirm Reset" : "Reset Default",
                        "Replace the marker with the built-in cross and dot. Click twice to confirm."),
                    GUILayout.ExpandWidth(true),
                    GUILayout.Height(_rowHeight)))
            {
                if (!resetPending)
                {
                    _resetDefaultConfirmUntil =
                        Time.unscaledTime + ConfirmSeconds;
                    SetStatus(
                        "Click Reset Default again to confirm.",
                        StatusSeverity.Warning,
                        ConfirmSeconds);
                }
                else
                {
                    _resetDefaultConfirmUntil = 0f;
                    LoadDefaultPreset();
                    MarkDirty();
                    SetStatus(
                        "Built-in default restored.",
                        StatusSeverity.Success);
                }
            }

            if (GUILayout.Button(
                    new GUIContent(
                        clearPending ? "Confirm Clear" : "Clear All",
                        "Remove every shape from the marker. Click twice to confirm."),
                    GUILayout.ExpandWidth(true),
                    GUILayout.Height(_rowHeight)))
            {
                if (!clearPending)
                {
                    _clearAllConfirmUntil =
                        Time.unscaledTime + ConfirmSeconds;
                    SetStatus(
                        "Click Clear All again to confirm.",
                        StatusSeverity.Warning,
                        ConfirmSeconds);
                }
                else
                {
                    _clearAllConfirmUntil = 0f;
                    if (_preset != null && _preset.Shapes != null)
                    {
                        _preset.Shapes.Clear();
                    }

                    _selectedShape = -1;
                    MarkDirty();
                    SetStatus(
                        "All shapes cleared.",
                        StatusSeverity.Success);
                }
            }

            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void DrawContourOptionsCard(float height, float width)
        {
            GUILayout.BeginVertical(_cardStyle, GUILayout.Height(height));
            GUILayout.Label("CONTOUR OPTIONS", _headingStyle);
            Rect headingRect = GUILayoutUtility.GetLastRect();
            _contourPopupAnchor = new Rect(
                headingRect.x,
                headingRect.y,
                Mathf.Max(180f, width * 0.55f),
                _rowHeight);
            // Fallback for large font scales: the card scrolls internally
            // instead of forcing a page-level scroll or clipping controls.
            _contourScroll = GUILayout.BeginScrollView(
                _contourScroll,
                false,
                false,
                GUIStyle.none,
                GUI.skin.verticalScrollbar,
                GUILayout.ExpandHeight(true));

            float previousThickness = _contourThickness.Value;
            float previousOpacity = _contourOpacity.Value;
            float labelWidth = Mathf.Clamp(
                width * 0.42f,
                110f,
                230f);

            string styleName = _styleEntry != null
                ? PrettyEnumName(_styleEntry.Value.ToString())
                : "Off";
            DrawContourDropdownRow(
                "Outline Style",
                "Choose how targets are outlined in the FLIR/CCTV view.",
                styleName,
                EditorPopup.OutlineStyle,
                labelWidth);

            if (_contourOverlay != null)
            {
                bool showOutlines = GUILayout.Toggle(
                    _contourOverlay.Value,
                    new GUIContent(
                        "Selected Target Outlines",
                        "Draw an extra outline around the selected target in FLIR, CCTV, and Light Amp. This works separately from Outline Style."),
                    _toggleStyle,
                    GUILayout.ExpandWidth(true),
                    GUILayout.Height(_rowHeight));
                if (showOutlines != _contourOverlay.Value)
                {
                    _contourOverlay.Value = showOutlines;
                    _config.Save();
                }
            }

            DrawContourScopeRow(
                "Outlined Targets (FLIR)",
                "Which targets get outlines in FLIR. Selected = only your locked target; Target list = locked and tracked targets.",
                true,
                labelWidth);
            DrawContourScopeRow(
                "Outlined Targets (CCTV / Light Amp)",
                "Which targets get outlines in CCTV and Light Amp. Selected = only your locked target; Target list = locked and tracked targets.",
                false,
                labelWidth);

            _contourThickness.Value = DrawCompactSliderRow(
                "Outline Thickness",
                "How thick the target outline is.",
                _contourThickness.Value,
                0.5f,
                8f,
                "0.0",
                labelWidth);
            _contourOpacity.Value = DrawCompactSliderRow(
                "Outline Brightness",
                "How strongly the outline shows over the image.",
                _contourOpacity.Value,
                0f,
                1f,
                "0.00",
                labelWidth);
            _contourColor.Value = ContourColor(
                "Outline Color",
                _contourColor.Value,
                (Color)_contourColor.DefaultValue,
                width);

            bool moreClicked = GUILayout.Button(
                new GUIContent(
                    "More options  >",
                    "Smooth out lines, flip them, keep the last target, or limit how many targets are outlined."),
                _sectionButtonStyle,
                GUILayout.Height(_rowHeight));
            if (moreClicked)
            {
                _popupAnchor = _contourPopupAnchor;
                _openPopup = _openPopup == EditorPopup.ContourMore
                    ? EditorPopup.None
                    : EditorPopup.ContourMore;
            }

            if (!Mathf.Approximately(_contourThickness.Value, previousThickness) ||
                !Mathf.Approximately(_contourOpacity.Value, previousOpacity))
            {
                _config.Save();
            }

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawContourDropdownRow(
            string label,
            string tooltip,
            string value,
            EditorPopup popup,
            float labelWidth)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(_rowHeight));
            GUILayout.Label(
                Tip(label, tooltip),
                _smallStyle,
                GUILayout.Width(labelWidth),
                GUILayout.Height(_rowHeight));
            bool clicked = GUILayout.Button(
                new GUIContent(value + "  v", tooltip),
                _listButtonStyle,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(_rowHeight));
            if (clicked)
            {
                _popupAnchor = _contourPopupAnchor;
                _openPopup = _openPopup == popup
                    ? EditorPopup.None
                    : popup;
            }

            GUILayout.EndHorizontal();
        }

        private void DrawContourScopeRow(
            string label,
            string tooltip,
            bool flir,
            float labelWidth)
        {
            ConfigEntry<TargetContourScope> entry = flir
                ? _contourScope
                : _contourCctvScope;
            string value = entry != null
                ? PrettyEnumName(entry.Value.ToString())
                : "Off";
            string displayLabel = labelWidth < _smallFontSize * 18f
                ? (flir ? "FLIR Targets" : "CCTV / Light Amp")
                : label;
            DrawContourDropdownRow(
                displayLabel,
                tooltip,
                value,
                flir ? EditorPopup.FlirScope : EditorPopup.CctvScope,
                labelWidth);
        }

        private float DrawCompactSliderRow(
            string label,
            string tooltip,
            float value,
            float min,
            float max,
            string format,
            float labelWidth)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(_rowHeight));
            GUILayout.Label(
                Tip(label, tooltip),
                _smallStyle,
                GUILayout.Width(labelWidth),
                GUILayout.Height(_rowHeight));
            float updated = GUILayout.HorizontalSlider(
                value,
                min,
                max,
                GUILayout.Height(_rowHeight));
            GUILayout.Label(
                updated.ToString(format),
                _smallStyle,
                GUILayout.Width(ValueLabelWidth),
                GUILayout.Height(_rowHeight));
            GUILayout.EndHorizontal();
            return updated;
        }

        private void DrawRecoveryCard(float height, float width)
        {
            GUILayout.BeginVertical(_cardStyle, GUILayout.Height(height));
            GUILayout.Label("Preset Recovery", _headingStyle);
            GUILayout.Label(
                "The saved preset could not be loaded. The marker you had before is still shown.",
                _warningStyle);
            GUILayout.Label(
                string.IsNullOrEmpty(_recoveryPath)
                    ? "(active preset)"
                    : _recoveryPath,
                _smallStyle);
            if (GUILayout.Button(
                    new GUIContent(
                        "Load Built-in Default",
                        "Replace the marker with the built-in cross and dot."),
                    GUILayout.Height(_rowHeight * 1.25f)))
            {
                LoadDefaultPreset();
                MarkDirty();
                _recoveryNeeded = false;
                _recoveryPath = string.Empty;
                SetStatus(
                    "Built-in default loaded.",
                    StatusSeverity.Success);
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Choose Preset",
                        "Open the preset list at the top of the Shape Editor."),
                    GUILayout.Height(_rowHeight * 1.25f)))
            {
                _page = 0;
                _openPopup = EditorPopup.None;
                RefreshPresetList();
                _popupAnchor = _presetDropdownAnchor.width > 1f
                    ? _presetDropdownAnchor
                    : new Rect(
                        _contentPadding,
                        _titleBarHeight + 48f,
                        220f,
                        _rowHeight);
                _openPopup = EditorPopup.PresetDropdown;
                SetStatus(
                    "Choose a preset from the list.",
                    StatusSeverity.Info);
            }

            GUILayout.EndVertical();
        }

        private void DrawPngImportPage(float height, float width)
        {
            float gap = 8f;
            float leftWidth = Mathf.Clamp(
                (width - gap) * 0.48f,
                280f,
                620f);
            if (leftWidth > width - gap - 220f)
            {
                leftWidth = Mathf.Max(240f, width - gap - 220f);
            }

            float rightWidth = Mathf.Max(200f, width - leftWidth - gap);
            GUILayout.BeginHorizontal(GUILayout.Height(height));
            GUILayout.BeginVertical(
                GUILayout.Width(leftWidth),
                GUILayout.Height(height));
            DrawPngFilesCard(height, leftWidth);
            GUILayout.EndVertical();

            GUILayout.Space(gap);

            GUILayout.BeginVertical(
                GUILayout.Width(rightWidth),
                GUILayout.Height(height));
            DrawPngPreviewCard(height, rightWidth);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }

        private void DrawPngFilesCard(float height, float width)
        {
            GUILayout.BeginVertical(_cardStyle, GUILayout.Height(height));
            GUILayout.BeginHorizontal();
            GUILayout.Label(
                "PNG FILES",
                _headingStyle,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(_rowHeight));
            if (GUILayout.Button(
                    new GUIContent(
                        "Refresh",
                        "Look for PNG files in the Crosshairs folder again."),
                    GUILayout.Width(Mathf.Clamp(
                        _bodyFontSize * 5.2f,
                        60f,
                        110f)),
                    GUILayout.Height(_rowHeight)))
            {
                RefreshPngList(true);
                UpdatePngValidation(true);
            }

            GUILayout.EndHorizontal();

            UpdatePngValidation(false);

            GUILayout.BeginHorizontal();
            string path = GUILayout.TextField(
                _pngPath.Value ?? string.Empty,
                _textFieldStyle,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(_rowHeight));
            if (!string.Equals(path, _pngPath.Value, StringComparison.Ordinal))
            {
                _pngPath.Value = path;
                UpdatePngValidation(true);
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Open Folder",
                        "Open the Crosshairs folder in File Explorer."),
                    GUILayout.Width(Mathf.Clamp(
                        _bodyFontSize * 7.0f,
                        76f,
                        150f)),
                    GUILayout.Height(_rowHeight)))
            {
                OpenCrosshairFolder();
            }

            bool moreClicked = GUILayout.Button(
                new GUIContent("...", "More PNG actions."),
                GUILayout.Width(Mathf.Clamp(
                    _bodyFontSize * 2.6f,
                    32f,
                    56f)),
                GUILayout.Height(_rowHeight));
            Rect moreRect = GUILayoutUtility.GetLastRect();
            if (moreClicked)
            {
                _popupAnchor = moreRect;
                _openPopup = _openPopup == EditorPopup.PngMore
                    ? EditorPopup.None
                    : EditorPopup.PngMore;
            }

            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_pngValidationError))
            {
                GUILayout.Label(_pngValidationError, _errorStyle);
            }
            else if (!string.IsNullOrEmpty(_pngDimensions))
            {
                GUILayout.Label(
                    "Selected image: " + _pngDimensions,
                    _successStyle);
            }
            else
            {
                GUILayout.Label(
                    "Choose a PNG file. Files inside the Crosshairs folder appear in the list below.",
                    _helpStyle);
            }

            GUILayout.Label(
                _pngFiles.Length +
                (_pngFiles.Length == 1 ? " file" : " files"),
                _smallStyle);
            _pngListScroll = GUILayout.BeginScrollView(
                _pngListScroll,
                false,
                true,
                GUIStyle.none,
                GUI.skin.verticalScrollbar,
                GUILayout.ExpandHeight(true));
            if (_pngFiles.Length == 0)
            {
                DrawPngEmptyCard();
            }
            else
            {
                for (int i = 0; i < _pngFiles.Length; i++)
                {
                    string file = _pngFiles[i];
                    string stored = StoredPngPath(file);
                    bool selected = string.Equals(
                        ResolvePngPath(_pngPath.Value),
                        SafeFullPath(file),
                        StringComparison.OrdinalIgnoreCase);
                    if (GUILayout.Button(
                            new GUIContent(
                                (selected ? "> " : string.Empty) + stored,
                                file),
                            selected
                                ? _selectedButtonStyle
                                : _listButtonStyle,
                            GUILayout.ExpandWidth(true),
                            GUILayout.Height(_rowHeight)))
                    {
                        _pngPath.Value = stored;
                        UpdatePngValidation(true);
                    }
                }
            }

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawPngPreviewCard(float height, float width)
        {
            GUILayout.BeginVertical(_cardStyle, GUILayout.Height(height));
            GUILayout.Label("PNG PREVIEW", _headingStyle);

            float size = Mathf.Clamp(
                Mathf.Min(width - 28f, height * 0.48f),
                72f,
                320f);
            Texture2D texture = GetCachedPngTexture(_pngPath.Value);
            if (texture == null && string.IsNullOrEmpty(_pngValidationError))
            {
                texture = LoadPngTexture(_pngPath.Value);
            }

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            Rect rect = GUILayoutUtility.GetRect(size, size);
            Color previous = GUI.color;
            GUI.color = new Color(0.10f, 0.10f, 0.10f, 1f);
            GUI.DrawTexture(
                rect,
                Texture2D.whiteTexture,
                ScaleMode.StretchToFill,
                false);
            GUI.color = previous;
            if (texture != null)
            {
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            string name = string.IsNullOrEmpty(_pngResolvedPath)
                ? "(none)"
                : Path.GetFileName(_pngResolvedPath);
            GUILayout.Label(name, _labelStyle);
            if (!string.IsNullOrEmpty(_pngValidationError))
            {
                GUILayout.Label(_pngValidationError, _errorStyle);
            }
            else if (texture != null)
            {
                GUILayout.Label(
                    texture.width + " x " + texture.height,
                    _smallStyle);
            }
            else
            {
                GUILayout.Label(
                    "Choose a PNG file from the list.",
                    _helpStyle);
            }

            bool valid = EnteredPngIsValid();
            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && valid;
            if (GUILayout.Button(
                    new GUIContent(
                        "Use as Marker",
                        "Replace the marker with this image and apply it."),
                    _primaryButtonStyle,
                    GUILayout.Height(_rowHeight * 1.35f)))
            {
                SetPngAsMarker();
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Add as Layer",
                        "Add this image on top of the current marker."),
                    GUILayout.Height(_rowHeight)))
            {
                AddPngLayerFromField();
            }

            GUI.enabled = previousEnabled;
            GUILayout.Space(4f);
            DrawTargetTintToggle();
            GUILayout.FlexibleSpace();
            GUILayout.EndVertical();
        }

        private void DrawPngEmptyCard()
        {
            GUILayout.BeginVertical(_cardStyle);
            GUILayout.Label("No PNG files found", _headingStyle);
            GUILayout.Label(
                "Put .png files in the Crosshairs folder, then choose Refresh. You can also type a path above.",
                _helpStyle);
            GUILayout.Label(CrosshairRoot, _smallStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent(
                        "Open Folder",
                        "Open the Crosshairs folder in File Explorer."),
                    GUILayout.ExpandWidth(true),
                    GUILayout.Height(_rowHeight)))
            {
                OpenCrosshairFolder();
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Refresh",
                        "Look for PNG files in the Crosshairs folder again."),
                    GUILayout.ExpandWidth(true),
                    GUILayout.Height(_rowHeight)))
            {
                RefreshPngList(true);
                UpdatePngValidation(true);
            }

            GUILayout.EndHorizontal();
            if (GUILayout.Button(
                    new GUIContent(
                        "Copy Folder Path",
                        "Copy the Crosshairs folder path to the clipboard."),
                    GUILayout.Height(_rowHeight)))
            {
                CopyCrosshairPath();
            }

            GUILayout.EndVertical();
        }

        private void DrawFooter(float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(_rowHeight));
            Color previousColor = GUI.color;
            Color severityColor = string.IsNullOrEmpty(_presetStatus)
                ? new Color(0.4f, 0.5f, 0.45f)
                : StatusColor(_statusSeverity);
            severityColor.a *= previousColor.a;
            GUI.color = severityColor;
            GUI.DrawTexture(
                GUILayoutUtility.GetRect(4f, _rowHeight),
                Texture2D.whiteTexture);
            GUI.color = previousColor;
            GUILayout.Space(6f);
            string message = string.IsNullOrEmpty(_presetStatus)
                ? "Ready."
                : _presetStatus;
            GUIStyle style = string.IsNullOrEmpty(_presetStatus)
                ? _dimStyle
                : _statusStyle;
            GUI.color = string.IsNullOrEmpty(_presetStatus)
                ? previousColor
                : severityColor;
            GUILayout.Label(
                new GUIContent(message, message),
                style,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(_rowHeight));
            GUI.color = previousColor;
            float applyWidth = Mathf.Clamp(
                _bodyFontSize * 8.5f,
                120f,
                240f);
            float closeWidth = Mathf.Clamp(
                _bodyFontSize * 4.5f,
                64f,
                110f);
            if (GUILayout.Button(
                    new GUIContent(
                        "Apply & Save",
                        "Apply the current marker, save the preset file, and make it active."),
                    _primaryButtonStyle,
                    GUILayout.Width(applyWidth),
                    GUILayout.Height(_rowHeight)))
            {
                ApplyMarker();
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Close",
                        "Close the F8 crosshair editor."),
                    GUILayout.Width(closeWidth),
                    GUILayout.Height(_rowHeight)))
            {
                CloseEditor();
            }

            GUILayout.EndHorizontal();
        }

        private bool DrawSectionHeader(
            bool open,
            string label,
            string tooltip)
        {
            return GUILayout.Button(
                new GUIContent(
                    (open ? "v  " : ">  ") + label,
                    tooltip),
                _sectionButtonStyle,
                GUILayout.Height(_rowHeight));
        }

        private int DrawChoiceGrid(
            string[] labels,
            string[] tooltips,
            int selected,
            int columns,
            float heightScale = 1f)
        {
            int result = -1;
            if (labels == null || labels.Length == 0)
            {
                return -1;
            }

            columns = Mathf.Max(1, columns);
            float buttonHeight = _rowHeight * Mathf.Max(1f, heightScale);
            for (int i = 0; i < labels.Length; i += columns)
            {
                GUILayout.BeginHorizontal();
                for (int c = 0; c < columns; c++)
                {
                    int index = i + c;
                    if (index >= labels.Length)
                    {
                        break;
                    }

                    GUIStyle style = index == selected
                        ? _selectedButtonStyle
                        : _buttonStyle;
                    string tooltip =
                        tooltips != null && index < tooltips.Length
                            ? tooltips[index]
                            : labels[index];
                    if (GUILayout.Button(
                            new GUIContent(
                                (index == selected ? "> " : string.Empty) +
                                labels[index],
                                tooltip),
                            style,
                            GUILayout.ExpandWidth(true),
                            GUILayout.Height(buttonHeight)))
                    {
                        result = index;
                    }
                }

                GUILayout.EndHorizontal();
            }

            return result;
        }

        private float SmallButtonWidth
        {
            get { return Mathf.Clamp(_bodyFontSize * 4.2f, 50f, 120f); }
        }

        private float ValueLabelWidth
        {
            get { return Mathf.Clamp(_bodyFontSize * 3f, 34f, 70f); }
        }

        private float ShapeLabelWidth
        {
            get { return Mathf.Clamp(_bodyFontSize * 8.0f, 80f, 160f); }
        }

        private void DrawSelectedShape(float width)
        {
            if (_preset == null ||
                _preset.Shapes == null ||
                _selectedShape < 0 ||
                _selectedShape >= _preset.Shapes.Count)
            {
                GUILayout.Label(
                    "Select a shape above, or add one with + Add Shape.",
                    _helpStyle);
                return;
            }

            CrosshairShape shape = _preset.Shapes[_selectedShape];
            if (shape == null)
            {
                GUILayout.Label(
                    "This shape is invalid. Remove it and add it again.",
                    _errorStyle);
                return;
            }

            string shapeTypeName = GetShapeName(shape.Type);
            if (DrawSectionHeader(
                    _shapePickerOpen,
                    "Type: " + shapeTypeName,
                    "Choose what this shape looks like."))
            {
                _shapePickerOpen = !_shapePickerOpen;
            }

            if (_shapePickerOpen)
            {
                GUILayout.BeginHorizontal();
                _shapeTypeSearch = GUILayout.TextField(
                    _shapeTypeSearch ?? string.Empty,
                    _textFieldStyle,
                    GUILayout.ExpandWidth(true),
                    GUILayout.Height(_rowHeight));
                if (GUILayout.Button(
                        new GUIContent("Clear", "Clear the shape search."),
                        GUILayout.Width(SmallButtonWidth),
                        GUILayout.Height(_rowHeight)))
                {
                    _shapeTypeSearch = string.Empty;
                }

                GUILayout.EndHorizontal();
                ShapeOption[] filtered = FilterShapeOptions(_shapeTypeSearch);
                string[] labels = new string[filtered.Length];
                string[] tooltips = new string[filtered.Length];
                int selectedFiltered = -1;
                for (int i = 0; i < filtered.Length; i++)
                {
                    labels[i] = filtered[i].Name;
                    tooltips[i] = "Change this shape to " + filtered[i].Name + ".";
                    if ((int)filtered[i].Type == shape.Type)
                    {
                        selectedFiltered = i;
                    }
                }

                int newIndex = DrawChoiceGrid(
                    labels,
                    tooltips,
                    selectedFiltered,
                    2,
                    1.15f);
                if (newIndex >= 0 &&
                    newIndex < filtered.Length &&
                    (int)filtered[newIndex].Type != shape.Type)
                {
                    shape.Type = (int)filtered[newIndex].Type;
                    _shapePickerOpen = false;
                    _shapeTypeSearch = string.Empty;
                    if (IsPngShape(shape.Type))
                    {
                        shape.PngPath = NormalizePngPath(
                            string.IsNullOrEmpty(shape.PngPath)
                                ? _pngPath.Value
                                : shape.PngPath);
                        Texture2D png = LoadPngTexture(shape.PngPath);
                        FitPngShapeToTexture(shape, png);
                    }

                    MarkDirty();
                }

                if (filtered.Length == 0)
                {
                    GUILayout.Label(
                        "No shape types match the search.",
                        _helpStyle);
                }
            }

            EnsureShapeDimensions(shape);
            CrosshairShape defaults = NewShape((CrosshairShapeType)shape.Type);

            if (DrawSectionHeader(
                    _transformGroupOpen,
                    "Transform",
                    "Size, position, rotation, and target marker size."))
            {
                _transformGroupOpen = !_transformGroupOpen;
            }

            if (_transformGroupOpen)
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
                if (!IsPngShape(shape.Type))
                {
                    shape.Border = Slider(
                        "Outline Thickness",
                        shape.Border,
                        0.002f,
                        0.3f,
                        defaults.Border);
                }

                if (ShapeUsesCornerRadius(shape.Type))
                {
                    shape.CornerRadius = Slider(
                        "Corner Rounding",
                        shape.CornerRadius,
                        0f,
                        0.5f,
                        0f);
                }

                if (ShapeUsesGap(shape.Type))
                {
                    shape.Gap = Slider(
                        "Center Gap",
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
                    "Move Left / Right",
                    shape.OffsetX,
                    -0.8f,
                    0.8f,
                    0f);
                shape.OffsetY = Slider(
                    "Move Up / Down",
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
                    "Target Size",
                    _preset.TargetScale,
                    0.25f,
                    4f,
                    1f);
            }

            if (DrawSectionHeader(
                    _colorGroupOpen,
                    "Color",
                    "Color of this shape."))
            {
                _colorGroupOpen = !_colorGroupOpen;
            }

            if (_colorGroupOpen)
            {
                shape.Color = AdvancedColorPicker.DrawRow(
                    "crosshair/shape/" + _selectedShape,
                    new GUIContent("Shape Color", "Color of this shape."),
                    shape.Color,
                    Color.white,
                    true,
                    updated =>
                    {
                        shape.Color = updated;
                        MarkDirty();
                    },
                    updated =>
                    {
                        shape.Color = updated;
                        MarkDirty();
                    },
                    CrosshairPickerOptions(width));
            }

            if (IsPngShape(shape.Type))
            {
                if (DrawSectionHeader(
                        _pngGroupOpen,
                        "PNG Image",
                        "Choose the image file for this shape and reload it."))
                {
                    _pngGroupOpen = !_pngGroupOpen;
                }

                if (_pngGroupOpen)
                {
                    GUILayout.Label("Image file", _smallStyle);
                    GUILayout.BeginHorizontal();
                    string path = GUILayout.TextField(
                        shape.PngPath ?? string.Empty,
                        _textFieldStyle,
                        GUILayout.ExpandWidth(true),
                        GUILayout.Height(_rowHeight));
                    if (GUILayout.Button(
                            new GUIContent(
                                "Reset",
                                "Use the PNG path from the PNG Import page."),
                            GUILayout.Width(SmallButtonWidth),
                            GUILayout.Height(_rowHeight)))
                    {
                        path = _pngPath.Value ?? string.Empty;
                    }

                    GUILayout.EndHorizontal();
                    if (!string.Equals(
                            path,
                            shape.PngPath,
                            StringComparison.Ordinal))
                    {
                        shape.PngPath = path;
                        MarkDirty();
                    }

                    Texture2D layerTexture = LoadPngTexture(shape.PngPath);
                    if (layerTexture != null)
                    {
                        GUILayout.Label(
                            "Image size: " +
                            layerTexture.width +
                            " x " +
                            layerTexture.height,
                            _smallStyle);
                    }
                    else
                    {
                        GUILayout.Label(
                            string.IsNullOrEmpty(_lastPngError)
                                ? "Image not loaded."
                                : _lastPngError,
                            _errorStyle);
                    }

                    GUILayout.BeginHorizontal();
                    float pngLayerActionHeight = _rowHeight * 1.35f;
                    if (GUILayout.Button(
                            new GUIContent(
                                "Reload Image",
                                "Load this image again. The last good image is kept if loading fails."),
                            GUILayout.ExpandWidth(true),
                            GUILayout.Height(pngLayerActionHeight)))
                    {
                        string normalized = NormalizePngPath(shape.PngPath);
                        if (!string.Equals(
                                normalized,
                                shape.PngPath,
                                StringComparison.Ordinal))
                        {
                            shape.PngPath = normalized;
                        }

                        Texture2D texture = LoadPngTexture(shape.PngPath, true);
                        string resolvedPath = ResolvePngPath(shape.PngPath);
                        bool failed =
                            !string.IsNullOrEmpty(_lastPngError) &&
                            string.Equals(
                                _lastPngErrorPath,
                                resolvedPath,
                                StringComparison.OrdinalIgnoreCase);
                        if (texture != null && !failed)
                        {
                            MarkDirty();
                            SetStatus(
                                "Image reloaded.",
                                StatusSeverity.Success);
                        }
                        else
                        {
                            MarkDirty();
                            SetStatus(
                                string.IsNullOrEmpty(_lastPngError)
                                    ? "Could not reload the image; the last good image is kept."
                                    : _lastPngError + " The last good image is kept.",
                                StatusSeverity.Error);
                        }
                    }

                    if (GUILayout.Button(
                            new GUIContent(
                                "Match Image Shape",
                                "Set Width and Height from the image's shape."),
                            GUILayout.ExpandWidth(true),
                            GUILayout.Height(pngLayerActionHeight)))
                    {
                        Texture2D texture = LoadPngTexture(shape.PngPath);
                        if (texture != null)
                        {
                            FitPngShapeToTexture(shape, texture);
                            MarkDirty();
                            SetStatus(
                                "Width and Height matched to the image.",
                                StatusSeverity.Success);
                        }
                        else
                        {
                            SetStatus(
                                "Could not load the image to read its shape.",
                                StatusSeverity.Error);
                        }
                    }

                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.Space(4f);
            if (GUILayout.Button(
                    new GUIContent(
                        "Reset This Shape",
                        "Put every setting on this shape back to its default value."),
                    GUILayout.Height(_rowHeight)))
            {
                ResetShapeSettings(shape);
                SetStatus(
                    "Shape settings reset.",
                    StatusSeverity.Success);
            }
        }

        private bool EnteredPngIsValid()
        {
            if (!string.IsNullOrEmpty(_pngValidationError))
            {
                return false;
            }

            string resolved = ResolvePngPath(_pngPath.Value);
            return !string.IsNullOrEmpty(resolved) && File.Exists(resolved);
        }

        private bool PresetHasPngLayers()
        {
            if (_preset == null || _preset.Shapes == null)
            {
                return false;
            }

            for (int i = 0; i < _preset.Shapes.Count; i++)
            {
                CrosshairShape shape = _preset.Shapes[i];
                if (shape != null && IsPngShape(shape.Type))
                {
                    return true;
                }
            }

            return false;
        }

        private int PresetPngLayerCount()
        {
            if (_preset == null || _preset.Shapes == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < _preset.Shapes.Count; i++)
            {
                CrosshairShape shape = _preset.Shapes[i];
                if (shape != null && IsPngShape(shape.Type))
                {
                    count++;
                }
            }

            return count;
        }

        private static ShapeOption[] FilterShapeOptions(string search)
        {
            search = (search ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(search))
            {
                return ShapeOptions;
            }

            List<ShapeOption> matches = new List<ShapeOption>();
            for (int i = 0; i < ShapeOptions.Length; i++)
            {
                if (ShapeOptions[i].Name.IndexOf(
                        search,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    matches.Add(ShapeOptions[i]);
                }
            }

            return matches.ToArray();
        }

        private void MoveShape(int index, int delta)
        {
            if (_preset == null || _preset.Shapes == null)
            {
                return;
            }

            int target = index + delta;
            if (index < 0 ||
                index >= _preset.Shapes.Count ||
                target < 0 ||
                target >= _preset.Shapes.Count ||
                delta == 0)
            {
                return;
            }

            CrosshairShape shape = _preset.Shapes[index];
            _preset.Shapes.RemoveAt(index);
            _preset.Shapes.Insert(target, shape);
            if (_selectedShape == index)
            {
                _selectedShape = target;
            }
            else if (index < _selectedShape && target >= _selectedShape)
            {
                _selectedShape--;
            }
            else if (index > _selectedShape && target <= _selectedShape)
            {
                _selectedShape++;
            }

            MarkDirty();
        }

        private float ContourSlider(
            string label,
            float value,
            float min,
            float max,
            float defaultValue,
            string format = "0.00",
            string suffix = "")
        {
            GUILayout.Label(
                new GUIContent(label, ContourTooltip(label)),
                _labelStyle);
            GUILayout.BeginHorizontal(GUILayout.Height(_rowHeight));
            float updated = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.Label(
                updated.ToString(format) + suffix,
                _smallStyle,
                GUILayout.Width(ValueLabelWidth),
                GUILayout.Height(_rowHeight));
            if (GUILayout.Button(
                    new GUIContent(
                        "Reset",
                        "Restore " + defaultValue.ToString("0.###") + suffix + "."),
                    GUILayout.Width(SmallButtonWidth),
                    GUILayout.Height(_rowHeight)))
            {
                updated = defaultValue;
            }

            GUILayout.EndHorizontal();
            return updated;
        }

        private int ContourInt(
            string label,
            int value,
            int min,
            int max,
            int defaultValue)
        {
            GUILayout.Label(
                new GUIContent(label, ContourTooltip(label)),
                _labelStyle);
            GUILayout.BeginHorizontal(GUILayout.Height(_rowHeight));
            int updated = Mathf.RoundToInt(
                GUILayout.HorizontalSlider(value, min, max));
            GUILayout.Label(
                updated.ToString(),
                _smallStyle,
                GUILayout.Width(ValueLabelWidth),
                GUILayout.Height(_rowHeight));
            if (GUILayout.Button(
                    new GUIContent(
                        "Reset",
                        "Restore " + defaultValue + "."),
                    GUILayout.Width(SmallButtonWidth),
                    GUILayout.Height(_rowHeight)))
            {
                updated = defaultValue;
            }

            GUILayout.EndHorizontal();
            return updated;
        }

        private Color ContourColor(
            string label,
            Color color,
            Color defaultValue,
            float width)
        {
            return AdvancedColorPicker.DrawRow(
                "crosshair/contour",
                new GUIContent(label, ContourTooltip(label)),
                color,
                defaultValue,
                true,
                updated =>
                {
                    _contourColor.Value = updated;
                },
                updated =>
                {
                    _contourColor.Value = updated;
                    _config.Save();
                },
                CrosshairPickerOptions(width));
        }

        private AdvancedColorPickerOptions CrosshairPickerOptions(float width)
        {
            float pickerScale = Mathf.Clamp(_uiScale, 0.85f, 1.6f);
            return new AdvancedColorPickerOptions
            {
                HostId = "crosshair",
                ShowLabel = true,
                LabelWidth = 84f,
                ShowHex = false,
                ShowReset = true,
                ShowUndo = true,
                ShowSwatches = true,
                ShowRecent = true,
                Compact = true,
                Width = Mathf.Max(
                    150f,
                    (Mathf.Max(120f, width) - 8f) / pickerScale),
                Scale = pickerScale,
                LabelStyle = _colorLabelStyle,
                FieldStyle = _colorFieldStyle,
                SmallStyle = _colorSmallStyle,
                PanelStyle = _colorPanelStyle
            };
        }

        private static string ContourTooltip(string label)
        {
            switch (label)
            {
                case "Outline Style":
                case "Target Outline Style":
                    return "Choose how targets are outlined in the FLIR/CCTV view.";
                case "Outlined Targets (FLIR)":
                case "FLIR Contour Scope":
                    return "Which targets get outlines in FLIR. Selected = only your locked target; Target list = locked and tracked targets.";
                case "Outlined Targets (CCTV / Light Amp)":
                case "CCTV / Light Amp Scope":
                    return "Which targets get outlines in CCTV and Light Amp. Selected = only your locked target; Target list = locked and tracked targets.";
                case "Outline Color":
                case "Color":
                case "Contour Color":
                    return "Color of the target outline.";
                case "Outline Thickness":
                case "Thickness (screen px)":
                    return "How thick the target outline is.";
                case "Outline Brightness":
                case "Contour Opacity":
                    return "How strongly the outline shows over the image.";
                case "Smooth Outlines":
                case "Smoothing (feed px)":
                    return "Round off jagged outline edges. Higher = softer.";
                case "Flip Outlines Vertically":
                case "Flip Contour Mask Y":
                    return "Turn on if outlines appear upside down.";
                case "Keep Last Target":
                case "Keep Previous Contours":
                    return "Keep the last target outlined briefly after it leaves view.";
                case "Maximum Outlined Targets":
                case "Max Contour Targets":
                    return "Limit how many targets get outlines. Lower is faster.";
                default:
                    return label;
            }
        }

        private static string PrettyEnumName(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                if (i > 0 &&
                    char.IsUpper(value[i]) &&
                    !char.IsUpper(value[i - 1]))
                {
                    builder.Append(' ');
                }

                builder.Append(value[i]);
            }

            return builder.ToString();
        }

        private void EnsureContourPreviewTexture()
        {
            string key =
                (_styleEntry != null ? _styleEntry.Value.ToString() : "n/a") + "|" +
                (_contourOverlay != null && _contourOverlay.Value) + "|" +
                ColorUtility.ToHtmlStringRGBA(_contourColor.Value) + "|" +
                _contourThickness.Value.ToString("0.###") + "|" +
                _contourOpacity.Value.ToString("0.###") + "|" +
                _contourSmoothing.Value.ToString("0.###") + "|" +
                (_contourMaskFlipY.Value ? "1" : "0");
            if (!string.Equals(key, _contourPreviewKey, StringComparison.Ordinal))
            {
                _contourPreviewKey = key;
                _contourPreviewDirty = true;
            }

            bool dragging = Time.unscaledTime - _lastMouseDragTime < 0.2f;
            int desiredSize = dragging ? 128 : 256;
            if (!_contourPreviewDirty &&
                !_contourPreviewForceFull &&
                _contourPreviewTexture != null &&
                _contourPreviewSize == desiredSize)
            {
                return;
            }

            if (dragging && Time.unscaledTime < _contourPreviewNextBuild)
            {
                return;
            }

            if (!dragging &&
                !_contourPreviewDirty &&
                _contourPreviewTexture != null &&
                _contourPreviewSize == 256)
            {
                _contourPreviewForceFull = false;
                return;
            }

            BuildContourPreviewTexture(desiredSize);
            _contourPreviewDirty = false;
            _contourPreviewForceFull = false;
            _contourPreviewNextBuild = Time.unscaledTime + 0.1f;
        }

        private void BuildContourPreviewTexture(int size)
        {
            size = Mathf.Clamp(size, 64, 256);
            if (_contourPreviewTexture == null ||
                _contourPreviewTexture.width != size ||
                _contourPreviewTexture.height != size)
            {
                DestroyTexture(ref _contourPreviewTexture);
                _contourPreviewTexture = new Texture2D(
                    size,
                    size,
                    TextureFormat.RGBA32,
                    false)
                {
                    name = "PilotVisionContourPreview",
                    hideFlags = HideFlags.DontSave,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
            }

            _contourPreviewSize = size;
            Color contour = _contourColor.Value;
            float opacity = Mathf.Clamp01(_contourOpacity.Value) *
                            Mathf.Clamp01(contour.a);
            float thickness = Mathf.Clamp(_contourThickness.Value, 0.5f, 8f);
            float smoothing = Mathf.Clamp(_contourSmoothing.Value, 0f, 4f);
            float halfThickness = Mathf.Max(0.65f, thickness * 0.8f);
            float antiAlias = 1.1f + smoothing * 1.35f;
            bool flipY = _contourMaskFlipY.Value;
            Color background = new Color(0.10f, 0.10f, 0.10f, 1f);
            Color grid = new Color(0.145f, 0.145f, 0.145f, 1f);
            Color border = new Color(0.06f, 0.06f, 0.06f, 1f);
            Color fill = new Color(0.26f, 0.26f, 0.26f, 0.85f);

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float py = ((y + 0.5f) / size) * 2f - 1f;
                if (flipY)
                {
                    py = -py;
                }

                for (int x = 0; x < size; x++)
                {
                    float px = ((x + 0.5f) / size) * 2f - 1f;
                    Color color = background;
                    if (x % Mathf.Max(8, size / 8) == 0 ||
                        y % Mathf.Max(8, size / 8) == 0 ||
                        x == size / 2 || y == size / 2)
                    {
                        color = grid;
                    }

                    if (x == 0 || y == 0 || x == size - 1 || y == size - 1)
                    {
                        color = border;
                    }

                    float distance = AircraftSilhouetteDistance(px, py);
                    int index = y * size + x;
                    if (distance <= 0f)
                    {
                        BlendPixel(ref color, fill, 1f);
                    }

                    float ring = 1f - SmoothEdge(
                        halfThickness,
                        halfThickness + antiAlias,
                        Mathf.Abs(distance));
                    if (ring > 0.0001f)
                    {
                        Color line = contour;
                        line.a = opacity * ring;
                        BlendPixel(ref color, line, 1f);
                    }

                    color.a = 1f;
                    pixels[index] = color;
                }
            }

            _contourPreviewTexture.SetPixels(pixels);
            _contourPreviewTexture.Apply(false, false);
        }

        private static float AircraftSilhouetteDistance(float x, float y)
        {
            Vector2 p = new Vector2(x, y);
            float body = EllipseDistance(p, 0.16f, 0.78f);
            float wing = BoxDistance(
                p - new Vector2(0f, 0.05f),
                new Vector2(0.92f, 0.085f),
                0.06f);
            float tail = BoxDistance(
                p - new Vector2(0f, -0.60f),
                new Vector2(0.42f, 0.055f),
                0f);
            float fin = BoxDistance(
                p - new Vector2(0f, -0.68f),
                new Vector2(0.045f, 0.20f),
                0f);
            return Mathf.Min(Mathf.Min(body, wing), Mathf.Min(tail, fin));
        }

        private static float EllipseDistance(Vector2 p, float radiusX, float radiusY)
        {
            Vector2 q = new Vector2(p.x / radiusX, p.y / radiusY);
            return (q.magnitude - 1f) * Mathf.Min(radiusX, radiusY);
        }

        private static float BoxDistance(Vector2 p, Vector2 half, float rotation)
        {
            Vector2 q = Rotate(p, -rotation);
            Vector2 d = new Vector2(
                Mathf.Abs(q.x) - half.x,
                Mathf.Abs(q.y) - half.y);
            Vector2 outside = new Vector2(
                Mathf.Max(d.x, 0f),
                Mathf.Max(d.y, 0f));
            return outside.magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f);
        }

        private void DrawContourPreview(float size, float width)
        {
            EnsureContourPreviewTexture();
            GUILayout.Label("Example Outline", _smallStyle);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            Rect rect = GUILayoutUtility.GetRect(size, size);
            Color previous = GUI.color;
            GUI.color = new Color(0.10f, 0.10f, 0.10f, 1f);
            GUI.DrawTexture(
                rect,
                Texture2D.whiteTexture,
                ScaleMode.StretchToFill,
                false);
            GUI.color = previous;
            if (_contourPreviewTexture != null)
            {
                GUI.DrawTexture(
                    rect,
                    _contourPreviewTexture,
                    ScaleMode.ScaleToFit,
                    false);
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Label(
                "Example only. In game, each outline follows the target's shape.",
                _helpStyle);
            if (!ContourOutlinesEnabled())
            {
                GUILayout.Label(
                    "Target outlines are currently off.",
                    _warningStyle);
            }
        }

        private bool ContourOutlinesEnabled()
        {
            bool overlay = _contourOverlay != null && _contourOverlay.Value;
            bool styleContour =
                _styleEntry != null &&
                _styleEntry.Value == TargetOutlineStyle.Contour;
            return overlay || styleContour;
        }

        private Rect PlacePopup(Rect anchor, float width, float height)
        {
            width = Mathf.Clamp(
                width,
                160f,
                Mathf.Max(160f, _layoutWidth - 16f));
            height = Mathf.Clamp(
                height,
                80f,
                Mathf.Max(80f, _layoutHeight - 16f));
            float x = Mathf.Clamp(
                anchor.x,
                8f,
                Mathf.Max(8f, _layoutWidth - width - 8f));
            float minY = _titleBarHeight + 2f;
            float y = anchor.yMax + 4f;
            if (y + height > _layoutHeight - 8f)
            {
                y = Mathf.Max(minY, anchor.y - height - 4f);
            }

            return new Rect(x, y, width, height);
        }

        private void DrawPopupPanel(Rect rect, Action content)
        {
            GUILayout.BeginArea(rect, _popupStyle);
            content();
            GUILayout.EndArea();

            Event current = Event.current;
            if (current == null)
            {
                return;
            }

            if (current.type == EventType.KeyDown &&
                current.keyCode == KeyCode.Escape)
            {
                _openPopup = EditorPopup.None;
                current.Use();
                return;
            }

            if (_openPopup == _popupAtFrameStart &&
                current.type == EventType.MouseDown &&
                !rect.Contains(current.mousePosition))
            {
                _openPopup = EditorPopup.None;
                current.Use();
            }
        }

        private void DrawActivePopup()
        {
            switch (_openPopup)
            {
                case EditorPopup.PresetDropdown:
                    DrawPresetDropdownPopup();
                    break;
                case EditorPopup.PresetMenu:
                    DrawPresetMenuPopup();
                    break;
                case EditorPopup.OutlineStyle:
                    DrawOutlineStylePopup();
                    break;
                case EditorPopup.FlirScope:
                    DrawScopePopup(true);
                    break;
                case EditorPopup.CctvScope:
                    DrawScopePopup(false);
                    break;
                case EditorPopup.ContourMore:
                    DrawContourMorePopup();
                    break;
                case EditorPopup.PngMore:
                    DrawPngMorePopup();
                    break;
            }
        }

        private void DrawPresetDropdownPopup()
        {
            float width = Mathf.Clamp(
                _presetDropdownAnchor.width * 2.1f,
                300f,
                430f);
            float height = Mathf.Min(
                390f,
                Mathf.Max(240f, _layoutHeight * 0.62f));
            Rect rect = PlacePopup(
                _presetDropdownAnchor,
                width,
                height);
            DrawPopupPanel(rect, () =>
            {
                GUILayout.Label("Preset Name", _smallStyle);
                _presetName = GUILayout.TextField(
                    _presetName ?? string.Empty,
                    _textFieldStyle,
                    GUILayout.ExpandWidth(true),
                    GUILayout.Height(_rowHeight));
                GUILayout.Label(
                    "Selected file: " +
                    (string.IsNullOrEmpty(_selectedPresetFile)
                        ? "(unsaved)"
                        : Path.GetFileName(_selectedPresetFile)),
                    _smallStyle);
                int shapeCount = _preset != null && _preset.Shapes != null
                    ? _preset.Shapes.Count
                    : 0;
                GUILayout.Label(
                    "Shapes: " + shapeCount +
                    "   PNG images: " + PresetPngLayerCount(),
                    _smallStyle);
                GUILayout.Space(4f);
                GUILayout.Label("Saved Presets", _headingStyle);
                float listHeight = height -
                                   _contentPadding * 2f -
                                   _rowHeight * 3f -
                                   40f;
                _presetListScroll = GUILayout.BeginScrollView(
                    _presetListScroll,
                    false,
                    true,
                    GUIStyle.none,
                    GUI.skin.verticalScrollbar,
                    GUILayout.Height(Mathf.Max(80f, listHeight)));
                if (_presetFiles.Length == 0)
                {
                    GUILayout.Label(
                        "No saved presets yet. Use Save As in the bar above.",
                        _helpStyle);
                }
                else
                {
                    for (int i = 0; i < _presetFiles.Length; i++)
                    {
                        string file = _presetFiles[i];
                        string name = Path.GetFileNameWithoutExtension(file);
                        bool selected = string.Equals(
                            file,
                            _selectedPresetFile,
                            StringComparison.OrdinalIgnoreCase);
                        if (GUILayout.Button(
                                new GUIContent(
                                    (selected ? "> " : string.Empty) + name,
                                    "Load preset '" + name + "'."),
                                selected
                                    ? _selectedButtonStyle
                                    : _listButtonStyle,
                                GUILayout.ExpandWidth(true),
                                GUILayout.Height(_rowHeight)))
                        {
                            LoadPreset(file);
                            _openPopup = EditorPopup.None;
                        }
                    }
                }

                GUILayout.EndScrollView();
            });
        }

        private void DrawPresetMenuPopup()
        {
            float width = 300f;
            float height = _rowHeight * 11.5f + 50f;
            Rect rect = PlacePopup(_popupAnchor, width, height);
            DrawPopupPanel(rect, () =>
            {
                GUILayout.Label("Preset Name", _smallStyle);
                _presetName = GUILayout.TextField(
                    _presetName ?? string.Empty,
                    _textFieldStyle,
                    GUILayout.ExpandWidth(true),
                    GUILayout.Height(_rowHeight));
                GUILayout.Label("Preset Actions", _headingStyle);
                if (GUILayout.Button(
                        new GUIContent(
                            "Rename to Name Above",
                            "Rename the selected preset file to the name above."),
                        GUILayout.Height(_rowHeight)))
                {
                    RenamePreset();
                    _openPopup = EditorPopup.None;
                }

                if (GUILayout.Button(
                        new GUIContent(
                            "Duplicate",
                            "Save a copy of this preset under a new name."),
                        GUILayout.Height(_rowHeight)))
                {
                    DuplicatePreset();
                    _openPopup = EditorPopup.None;
                }

                bool deletePending =
                    !string.IsNullOrEmpty(_selectedPresetFile) &&
                    string.Equals(
                        _deletePresetConfirmFile,
                        _selectedPresetFile,
                        StringComparison.OrdinalIgnoreCase) &&
                    Time.unscaledTime <= _deletePresetConfirmUntil;
                if (GUILayout.Button(
                        new GUIContent(
                            deletePending
                                ? "Click Again to Delete"
                                : "Delete Selected",
                            "Delete the selected preset file from disk."),
                        GUILayout.Height(_rowHeight)))
                {
                    DeletePreset();
                    if (string.IsNullOrEmpty(_selectedPresetFile))
                    {
                        _openPopup = EditorPopup.None;
                    }
                }

                bool canExport = _previewVisiblePixels > 0;
                bool previousEnabled = GUI.enabled;
                GUI.enabled = previousEnabled && canExport;
                if (GUILayout.Button(
                        new GUIContent(
                            "Export Composed PNG",
                            "Save the finished marker as a new PNG in the Crosshairs folder. Existing files are not overwritten."),
                        GUILayout.Height(_rowHeight)))
                {
                    ExportPng();
                    _openPopup = EditorPopup.None;
                }

                GUI.enabled = previousEnabled;
                if (GUILayout.Button(
                        new GUIContent(
                            "Load Built-in Default",
                            "Replace the marker with the built-in cross and dot."),
                        GUILayout.Height(_rowHeight)))
                {
                    LoadDefaultPreset();
                    MarkDirty();
                    SetStatus(
                        "Built-in default loaded.",
                        StatusSeverity.Success);
                    _openPopup = EditorPopup.None;
                }

                if (GUILayout.Button(
                        new GUIContent(
                            "Refresh Preset List",
                            "Look for preset files again."),
                        GUILayout.Height(_rowHeight)))
                {
                    RefreshPresetList();
                    SetStatus(
                        "Preset list refreshed.",
                        StatusSeverity.Info);
                }

                if (GUILayout.Button(
                        new GUIContent(
                            "Clear Selection",
                            "Stop editing the selected preset file without deleting it."),
                        GUILayout.Height(_rowHeight)))
                {
                    _selectedPresetFile = string.Empty;
                    _deletePresetConfirmFile = string.Empty;
                    _deletePresetConfirmUntil = 0f;
                    _overwritePresetConfirmPath = string.Empty;
                    _overwritePresetConfirmSaveAs = false;
                    _overwritePresetConfirmUntil = 0f;
                    SetStatus(
                        "Preset file selection cleared.",
                        StatusSeverity.Info);
                    _openPopup = EditorPopup.None;
                }

                if (GUILayout.Button(
                        new GUIContent(
                            "Open Presets Folder",
                            "Open the Presets folder in File Explorer."),
                        GUILayout.Height(_rowHeight)))
                {
                    OpenFolderPath(PresetDirectory, "presets folder");
                }

                GUILayout.Space(4f);
                bool pauseWhileEditing = GUILayout.Toggle(
                    _pauseWhileEditing.Value,
                    new GUIContent(
                        "Pause Game While Editing",
                        "Pause the game while this editor is open."),
                    _toggleStyle,
                    GUILayout.ExpandWidth(true),
                    GUILayout.Height(_rowHeight * 1.6f));
                if (pauseWhileEditing != _pauseWhileEditing.Value)
                {
                    _pauseWhileEditing.Value = pauseWhileEditing;
                    _config.Save();
                    UpdatePause();
                }
            });
        }

        private void DrawOutlineStylePopup()
        {
            if (_styleEntry == null)
            {
                return;
            }

            TargetOutlineStyle[] values =
                (TargetOutlineStyle[])Enum.GetValues(typeof(TargetOutlineStyle));
            float width = Mathf.Clamp(
                _popupAnchor.width,
                260f,
                340f);
            float height = _rowHeight * values.Length +
                           _contentPadding * 2f +
                           _rowHeight;
            Rect rect = PlacePopup(_popupAnchor, width, height);
            DrawPopupPanel(rect, () =>
            {
                GUILayout.Label("Outline Style", _headingStyle);
                int selected = Array.IndexOf(values, _styleEntry.Value);
                for (int i = 0; i < values.Length; i++)
                {
                    bool isSelected = i == selected;
                    string name = PrettyEnumName(values[i].ToString());
                    if (GUILayout.Button(
                            new GUIContent(
                                (isSelected ? "> " : string.Empty) + name,
                                "Use " + name + " for target outlines."),
                            isSelected
                                ? _selectedButtonStyle
                                : _buttonStyle,
                            GUILayout.ExpandWidth(true),
                            GUILayout.Height(_rowHeight)))
                    {
                        _styleEntry.Value = values[i];
                        _config.Save();
                        SetStatus(
                            "Outline style set to " + name + ".",
                            StatusSeverity.Success);
                        _openPopup = EditorPopup.None;
                    }
                }
            });
        }

        private void DrawScopePopup(bool flir)
        {
            ConfigEntry<TargetContourScope> entry = flir
                ? _contourScope
                : _contourCctvScope;
            if (entry == null)
            {
                return;
            }

            TargetContourScope[] values =
                (TargetContourScope[])Enum.GetValues(typeof(TargetContourScope));
            float height = _rowHeight * values.Length +
                           _contentPadding * 2f +
                           _rowHeight;
            Rect rect = PlacePopup(_popupAnchor, 280f, height);
            DrawPopupPanel(rect, () =>
            {
                GUILayout.Label(
                    flir
                        ? "Outlined Targets (FLIR)"
                        : "Outlined Targets (CCTV / Light Amp)",
                    _labelStyle);
                int selected = Array.IndexOf(values, entry.Value);
                for (int i = 0; i < values.Length; i++)
                {
                    bool isSelected = i == selected;
                    string name = PrettyEnumName(values[i].ToString());
                    if (GUILayout.Button(
                            new GUIContent(
                                (isSelected ? "> " : string.Empty) + name,
                                name),
                            isSelected
                                ? _selectedButtonStyle
                                : _buttonStyle,
                            GUILayout.ExpandWidth(true),
                            GUILayout.Height(_rowHeight)))
                    {
                        entry.Value = values[i];
                        _config.Save();
                        SetStatus(
                            "Outlined targets set to " + name + ".",
                            StatusSeverity.Success);
                        _openPopup = EditorPopup.None;
                    }
                }
            });
        }

        private void DrawContourMorePopup()
        {
            float width = Mathf.Clamp(
                _popupAnchor.width * 1.4f,
                320f,
                420f);
            float height = Mathf.Min(
                560f,
                Mathf.Max(300f, _layoutHeight * 0.82f));
            Rect rect = PlacePopup(_popupAnchor, width, height);
            DrawPopupPanel(rect, () =>
            {
                GUILayout.Label("More Outline Options", _headingStyle);
                float previousSmoothing = _contourSmoothing.Value;
                int previousMaxTargets = _contourMaxTargets.Value;
                bool previousFlip = _contourMaskFlipY.Value;
                bool previousKeep = _contourKeepPrevious.Value;

                _contourSmoothing.Value = ContourSlider(
                    "Smooth Outlines",
                    _contourSmoothing.Value,
                    0f,
                    4f,
                    (float)_contourSmoothing.DefaultValue,
                    "0.0");
                _contourMaskFlipY.Value = DrawContourToggle(
                    "Flip Outlines Vertically",
                    "Turn on if outlines appear upside down.",
                    _contourMaskFlipY.Value,
                    (bool)_contourMaskFlipY.DefaultValue);
                _contourKeepPrevious.Value = DrawContourToggle(
                    "Keep Last Target",
                    "Keep the last target outlined briefly after it leaves view.",
                    _contourKeepPrevious.Value,
                    (bool)_contourKeepPrevious.DefaultValue);
                _contourMaxTargets.Value = ContourInt(
                    "Maximum Outlined Targets",
                    _contourMaxTargets.Value,
                    1,
                    64,
                    (int)_contourMaxTargets.DefaultValue);

                if (GUILayout.Button(
                        new GUIContent(
                            "Reset Outline Defaults",
                            "Put every outline setting back to its default value."),
                        GUILayout.Height(_rowHeight)))
                {
                    if (_contourOverlay != null)
                    {
                        _contourOverlay.Value =
                            (bool)_contourOverlay.DefaultValue;
                    }

                    if (_styleEntry != null)
                    {
                        _styleEntry.Value =
                            (TargetOutlineStyle)_styleEntry.DefaultValue;
                    }

                    _contourScope.Value =
                        (TargetContourScope)_contourScope.DefaultValue;
                    _contourCctvScope.Value =
                        (TargetContourScope)_contourCctvScope.DefaultValue;
                    _contourColor.Value =
                        (Color)_contourColor.DefaultValue;
                    _contourThickness.Value =
                        (float)_contourThickness.DefaultValue;
                    _contourOpacity.Value =
                        (float)_contourOpacity.DefaultValue;
                    _contourSmoothing.Value =
                        (float)_contourSmoothing.DefaultValue;
                    _contourMaskFlipY.Value =
                        (bool)_contourMaskFlipY.DefaultValue;
                    _contourKeepPrevious.Value =
                        (bool)_contourKeepPrevious.DefaultValue;
                    _contourMaxTargets.Value =
                        (int)_contourMaxTargets.DefaultValue;
                    _config.Save();
                    SetStatus(
                        "Outline settings restored to defaults.",
                        StatusSeverity.Success);
                    _openPopup = EditorPopup.None;
                }

                GUILayout.Space(4f);
                DrawContourPreview(96f, width - 20f);

                if (!Mathf.Approximately(
                        _contourSmoothing.Value,
                        previousSmoothing) ||
                    _contourMaxTargets.Value != previousMaxTargets ||
                    _contourMaskFlipY.Value != previousFlip ||
                    _contourKeepPrevious.Value != previousKeep)
                {
                    _config.Save();
                }
            });
        }

        private bool DrawContourToggle(
            string label,
            string tooltip,
            bool value,
            bool defaultValue)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(_rowHeight));
            bool updated = GUILayout.Toggle(
                value,
                new GUIContent(label, tooltip),
                _toggleStyle,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(_rowHeight));
            if (GUILayout.Button(
                    new GUIContent("Reset", "Restore the default."),
                    GUILayout.Width(SmallButtonWidth),
                    GUILayout.Height(_rowHeight)))
            {
                updated = defaultValue;
            }

            GUILayout.EndHorizontal();
            return updated;
        }

        private void DrawPngMorePopup()
        {
            float width = Mathf.Clamp(
                _popupAnchor.width * 4f,
                320f,
                420f);
            float height = _rowHeight * 6.2f + 44f;
            Rect rect = PlacePopup(_popupAnchor, width, height);
            DrawPopupPanel(rect, () =>
            {
                GUILayout.Label("More PNG Actions", _headingStyle);
                bool pngValid = EnteredPngIsValid();
                bool previousEnabled = GUI.enabled;
                bool canReplace =
                    pngValid &&
                    _preset != null &&
                    _preset.Shapes != null &&
                    _selectedShape >= 0 &&
                    _selectedShape < _preset.Shapes.Count;
                GUI.enabled = previousEnabled && canReplace;
                if (GUILayout.Button(
                        new GUIContent(
                            "Replace Selected Shape",
                            "Replace the selected shape with this image, keeping the image's shape."),
                        GUILayout.Height(_rowHeight)))
                {
                    ReplaceSelectedShapeWithPng();
                    _openPopup = EditorPopup.None;
                }

                GUI.enabled = previousEnabled && PresetHasPngLayers();
                if (GUILayout.Button(
                        new GUIContent(
                            "Reload PNG Images",
                            "Load every PNG image in this preset again."),
                        GUILayout.Height(_rowHeight)))
                {
                    ReloadPngLayers(true);
                    _openPopup = EditorPopup.None;
                }

                GUI.enabled = previousEnabled && pngValid;
                if (GUILayout.Button(
                        new GUIContent(
                            "Copy Into Crosshairs Folder",
                            "Copy this image into the Crosshairs folder and select the copy."),
                        GUILayout.Height(_rowHeight)))
                {
                    CopyEnteredPngIntoCrosshairs();
                    _openPopup = EditorPopup.None;
                }

                GUI.enabled = previousEnabled;
                if (GUILayout.Button(
                        new GUIContent(
                            "Copy Folder Path",
                            "Copy the Crosshairs folder path to the clipboard."),
                        GUILayout.Height(_rowHeight)))
                {
                    CopyCrosshairPath();
                }

                if (GUILayout.Button(
                        new GUIContent(
                            "Reset PNG Path",
                            "Clear the selected PNG file."),
                        GUILayout.Height(_rowHeight)))
                {
                    _pngPath.Value =
                        (string)_pngPath.DefaultValue ?? string.Empty;
                    UpdatePngValidation(true);
                    _openPopup = EditorPopup.None;
                }
            });
        }

        private void ApplyMarker()
        {
            if (_preset == null)
            {
                return;
            }

            _deletePresetConfirmFile = string.Empty;
            _deletePresetConfirmUntil = 0f;
            RebuildMarkerTexture();
            if (_previewVisiblePixels <= 0)
            {
                SetStatus(
                    "Marker is empty or fully transparent. Apply blocked; the last " +
                    "applied marker is kept.",
                    StatusSeverity.Error);
                _log?.Invoke(
                    "Crosshair editor blocked applying an empty marker for preset '" +
                    _preset.Name + "'.");
                return;
            }

            bool saved = EnsurePresetFileForApply();
            if (saved)
            {
                PersistActivePresetSelection();
                _dirty = false;
                _recoveryNeeded = false;
                _recoveryPath = string.Empty;
            }
            else
            {
                _activePresetEntry.Value = string.Empty;
            }

            _styleEntry.Value = TargetOutlineStyle.CustomTexture;
            _config.Save();
            MarkerApplied?.Invoke();
            if (saved)
            {
                SetStatus(
                    "Marker applied and preset saved.",
                    StatusSeverity.Success);
            }
            else
            {
                SetStatus(
                    "Marker applied, but the active preset could not be saved.",
                    StatusSeverity.Error);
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

        public void OpenEditor()
        {
            _open = true;
            _closing = false;
            _windowAnimator?.Open();
            _cursorSaved = true;
            _prevCursorVisible = Cursor.visible;
            _prevCursorLock = Cursor.lockState;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            RefreshPresetList();
            RefreshPngList(false);
            UpdatePngValidation(true);
            _previewDirty = true;
            _openPopup = EditorPopup.None;
            _shapeListScroll = Vector2.zero;
            _shapeEditorScroll = Vector2.zero;
            _pngListScroll = Vector2.zero;
            UpdatePause();
        }

        public void CloseEditor()
        {
            if (!_open || _closing)
            {
                return;
            }

            _closing = true;
            _openPopup = EditorPopup.None;
            RestorePause();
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
            AdvancedColorPicker.CloseHost("crosshair");
            if (!_open && !_paused && !_cursorSaved)
            {
                return;
            }

            _open = false;
            _closing = false;
            _resizing = false;
            _openPopup = EditorPopup.None;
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
            Vector2 defaultSize = DefaultWindowSize();
            float defaultX = Mathf.Max(0f, (Screen.width - defaultSize.x) * 0.5f);
            float defaultY = Mathf.Max(0f, (Screen.height - defaultSize.y) * 0.5f);
            _windowRect = new Rect(
                PlayerPrefs.GetFloat("STA.Editor.X", defaultX),
                PlayerPrefs.GetFloat("STA.Editor.Y", defaultY),
                PlayerPrefs.GetFloat("STA.Editor.W", defaultSize.x),
                PlayerPrefs.GetFloat("STA.Editor.H", defaultSize.y));
        }

        private static Vector2 DefaultWindowSize()
        {
            float width = Mathf.Clamp(
                Screen.width * 0.78f,
                720f,
                1180f);
            float height = Mathf.Clamp(
                Screen.height * 0.90f,
                560f,
                900f);
            return new Vector2(
                Mathf.Min(width, Mathf.Max(1f, Screen.width - 16f)),
                Mathf.Min(height, Mathf.Max(1f, Screen.height - 16f)));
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
            if (_open && !_closing && _pauseWhileEditing.Value)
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
            if (type == CrosshairShapeType.Png)
            {
                shape.PngPath = NormalizePngPath(shape.PngPath);
                FitPngShapeToTexture(shape, LoadPngTexture(shape.PngPath));
            }

            _preset.Shapes.Add(shape);
            _selectedShape = _preset.Shapes.Count - 1;
            _shapePickerOpen = false;
            MarkDirty();
            SetStatus(
                "Added " + GetShapeName((int)type) + " shape.",
                StatusSeverity.Success);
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
                shape.PngPath = NormalizePngPath(_pngPath.Value);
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
            if (IsPngShape(shape.Type))
            {
                FitPngShapeToTexture(shape, LoadPngTexture(shape.PngPath));
            }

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
            _dirty = true;
        }

        private void RebuildMarkerTexture()
        {
            if (!_previewDirty && _previewTexture != null)
            {
                return;
            }

            _previewDirty = false;
            Texture2D candidate = BuildMarkerTexture(_preset, MarkerSize);

            // The preview always shows the edited preset, but the runtime marker
            // is only replaced when the edited preset has visible pixels. This
            // keeps the last good marker if a reload or edit goes transparent.
            RebuildPreviewTexture(candidate);
            if (_previewVisiblePixels <= 0)
            {
                if (candidate != null)
                {
                    UnityEngine.Object.Destroy(candidate);
                }

                return;
            }

            Texture2D old = _markerTexture;
            _markerTexture = candidate;
            if (old != null && old != candidate)
            {
                UnityEngine.Object.Destroy(old);
            }
        }

        private void RebuildPreviewTexture(Texture2D source)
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
            if (source != null && source.width == size && source.height == size)
            {
                Color[] marker = source.GetPixels();
                int count = Mathf.Min(marker.Length, pixels.Length);
                for (int i = 0; i < count; i++)
                {
                    Color sourceColor = marker[i];
                    float alpha = Mathf.Clamp01(sourceColor.a);
                    if (alpha > 0.0001f)
                    {
                        _previewVisiblePixels++;
                        if (alpha > 0.95f)
                        {
                            _previewOpaquePixels++;
                        }

                        pixels[i].r = sourceColor.r * alpha + pixels[i].r * (1f - alpha);
                        pixels[i].g = sourceColor.g * alpha + pixels[i].g * (1f - alpha);
                        pixels[i].b = sourceColor.b * alpha + pixels[i].b * (1f - alpha);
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
                    // The PNG already carries straight alpha. Apply the layer's
                    // alpha tint here and let BlendPixel composite it once.
                    BlendPixel(ref pixels[index], source, 1f);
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
            float sourceAlpha = Mathf.Clamp01(source.a * coverage);
            if (sourceAlpha <= 0.0001f)
            {
                return;
            }

            float destinationAlpha = Mathf.Clamp01(destination.a);
            float outputAlpha = sourceAlpha + destinationAlpha * (1f - sourceAlpha);
            if (outputAlpha <= 0.0001f)
            {
                destination = Color.clear;
                return;
            }

            float inverse = 1f / outputAlpha;
            destination.r = (source.r * sourceAlpha +
                             destination.r * destinationAlpha * (1f - sourceAlpha)) *
                            inverse;
            destination.g = (source.g * sourceAlpha +
                             destination.g * destinationAlpha * (1f - sourceAlpha)) *
                            inverse;
            destination.b = (source.b * sourceAlpha +
                             destination.b * destinationAlpha * (1f - sourceAlpha)) *
                            inverse;
            destination.a = outputAlpha;
        }

        private void ExportPng()
        {
            if (_previewDirty)
            {
                RebuildMarkerTexture();
            }

            if (_markerTexture == null || _previewVisiblePixels <= 0)
            {
                SetStatus(
                    "Nothing to export; the marker is empty.",
                    StatusSeverity.Warning);
                return;
            }

            EnsureDirectories();
            try
            {
                string name = EffectivePresetName();
                string path = FindUniquePngPath(name);
                byte[] bytes = TextureImageUtil.EncodeToPNG(_markerTexture);
                File.WriteAllBytes(path, bytes);
                SetStatus(
                    "Exported " + Path.GetFileName(path),
                    StatusSeverity.Success);
                RefreshPngList(false);
            }
            catch (Exception exception)
            {
                SetStatus("Export failed: " + exception.Message, StatusSeverity.Error);
            }
        }

        private string FindUniquePngPath(string name)
        {
            EnsureDirectories();
            string baseName = SanitizeFileName(name);
            string path = Path.Combine(CrosshairRoot, baseName + ".png");
            if (!File.Exists(path))
            {
                return path;
            }

            for (int i = 2; i < 1000; i++)
            {
                path = Path.Combine(
                    CrosshairRoot,
                    baseName + " (" + i + ").png");
                if (!File.Exists(path))
                {
                    return path;
                }
            }

            return Path.Combine(
                CrosshairRoot,
                baseName + " " + Guid.NewGuid().ToString("N") + ".png");
        }

        private string EffectivePresetName()
        {
            string name = string.IsNullOrEmpty(_presetName)
                ? "Preset"
                : _presetName.Trim();
            if (name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                name = Path.GetFileNameWithoutExtension(name).Trim();
            }

            return string.IsNullOrEmpty(name) ? "Preset" : name;
        }

        private string PresetPathForName(string name)
        {
            return Path.Combine(
                PresetDirectory,
                SanitizeFileName(name) + ".json");
        }

        private string FindUniquePresetPath(string name)
        {
            string path = PresetPathForName(name);
            if (!File.Exists(path))
            {
                return path;
            }

            string baseName = SanitizeFileName(name);
            for (int i = 2; i < 1000; i++)
            {
                path = Path.Combine(
                    PresetDirectory,
                    baseName + " " + i + ".json");
                if (!File.Exists(path))
                {
                    return path;
                }
            }

            return Path.Combine(
                PresetDirectory,
                baseName + " " + Guid.NewGuid().ToString("N") + ".json");
        }

        private bool SavePresetTo(string path, string name)
        {
            EnsureDirectories();
            try
            {
                if (_preset == null)
                {
                    SetStatus("No preset to save.", StatusSeverity.Error);
                    return false;
                }

                _preset.Name = name;
                File.WriteAllText(path, JsonUtility.ToJson(_preset, true));
                _selectedPresetFile = SafeFullPath(path);
                _presetName = name;
                _overwritePresetConfirmPath = string.Empty;
                _overwritePresetConfirmSaveAs = false;
                _overwritePresetConfirmUntil = 0f;
                _deletePresetConfirmFile = string.Empty;
                _deletePresetConfirmUntil = 0f;
                _dirty = false;
                _recoveryNeeded = false;
                _recoveryPath = string.Empty;
                SetStatus("Saved " + Path.GetFileName(path), StatusSeverity.Success);
                RefreshPresetList();
                return true;
            }
            catch (Exception exception)
            {
                SetStatus("Save failed: " + exception.Message, StatusSeverity.Error);
                return false;
            }
        }

        private void SavePreset()
        {
            EnsureDirectories();
            string name = EffectivePresetName();
            if (!string.IsNullOrEmpty(_selectedPresetFile) &&
                File.Exists(_selectedPresetFile))
            {
                SavePresetTo(_selectedPresetFile, name);
                return;
            }

            string path = PresetPathForName(name);
            bool confirmed =
                string.Equals(
                    path,
                    _overwritePresetConfirmPath,
                    StringComparison.OrdinalIgnoreCase) &&
                !_overwritePresetConfirmSaveAs &&
                Time.unscaledTime <= _overwritePresetConfirmUntil;
            if (File.Exists(path) && !confirmed)
            {
                _overwritePresetConfirmPath = path;
                _overwritePresetConfirmSaveAs = false;
                _overwritePresetConfirmUntil = Time.unscaledTime + ConfirmSeconds;
                SetStatus(
                    "Preset file already exists. Click Save again to overwrite " +
                    Path.GetFileName(path) + ".",
                    StatusSeverity.Warning,
                    ConfirmSeconds);
                return;
            }

            SavePresetTo(path, name);
        }

        private void SavePresetAs()
        {
            EnsureDirectories();
            string name = EffectivePresetName();
            string path = PresetPathForName(name);
            if (!string.IsNullOrEmpty(_selectedPresetFile) &&
                string.Equals(
                    path,
                    _selectedPresetFile,
                    StringComparison.OrdinalIgnoreCase))
            {
                SavePresetTo(_selectedPresetFile, name);
                return;
            }

            bool confirmed =
                string.Equals(
                    path,
                    _overwritePresetConfirmPath,
                    StringComparison.OrdinalIgnoreCase) &&
                _overwritePresetConfirmSaveAs &&
                Time.unscaledTime <= _overwritePresetConfirmUntil;
            if (File.Exists(path) && !confirmed)
            {
                _overwritePresetConfirmPath = path;
                _overwritePresetConfirmSaveAs = true;
                _overwritePresetConfirmUntil = Time.unscaledTime + ConfirmSeconds;
                SetStatus(
                    "Save As target exists. Click Save As again to overwrite " +
                    Path.GetFileName(path) + ".",
                    StatusSeverity.Warning,
                    ConfirmSeconds);
                return;
            }

            SavePresetTo(path, name);
        }

        private void RenamePreset()
        {
            EnsureDirectories();
            if (string.IsNullOrEmpty(_selectedPresetFile) ||
                !File.Exists(_selectedPresetFile))
            {
                SavePresetAs();
                return;
            }

            string name = EffectivePresetName();
            string target = PresetPathForName(name);
            if (string.Equals(
                    target,
                    _selectedPresetFile,
                    StringComparison.OrdinalIgnoreCase))
            {
                SavePresetTo(_selectedPresetFile, name);
                return;
            }

            if (File.Exists(target))
            {
                SetStatus(
                    "Rename failed; " + Path.GetFileName(target) + " already exists.",
                    StatusSeverity.Error);
                return;
            }

            try
            {
                string previousFile = _selectedPresetFile;
                string previousActive = _activePresetEntry.Value ?? string.Empty;
                File.Move(previousFile, target);
                _preset.Name = name;
                _presetName = name;
                _selectedPresetFile = SafeFullPath(target);
                File.WriteAllText(target, JsonUtility.ToJson(_preset, true));
                if (string.Equals(
                        Path.GetFileName(previousActive),
                        Path.GetFileName(previousFile),
                        StringComparison.OrdinalIgnoreCase))
                {
                    _activePresetEntry.Value = Path.GetFileName(target);
                    _config.Save();
                }

                _deletePresetConfirmFile = string.Empty;
                _deletePresetConfirmUntil = 0f;
                _overwritePresetConfirmPath = string.Empty;
                _overwritePresetConfirmSaveAs = false;
                _overwritePresetConfirmUntil = 0f;
                _dirty = false;
                SetStatus(
                    "Renamed to " + Path.GetFileName(target),
                    StatusSeverity.Success);
                RefreshPresetList();
            }
            catch (Exception exception)
            {
                SetStatus("Rename failed: " + exception.Message, StatusSeverity.Error);
            }
        }

        private void DuplicatePreset()
        {
            EnsureDirectories();
            string baseName = EffectivePresetName();
            string name = baseName + " Copy";
            string path = FindUniquePresetPath(name);
            if (SavePresetTo(path, name))
            {
                SetStatus(
                    "Duplicated as " + Path.GetFileName(path),
                    StatusSeverity.Success);
            }
        }

        private void DeletePreset()
        {
            if (string.IsNullOrEmpty(_selectedPresetFile) ||
                !File.Exists(_selectedPresetFile))
            {
                _deletePresetConfirmFile = string.Empty;
                _deletePresetConfirmUntil = 0f;
                SetStatus(
                    "No selected preset file to delete.",
                    StatusSeverity.Error);
                return;
            }

            if (!string.Equals(
                    _deletePresetConfirmFile,
                    _selectedPresetFile,
                    StringComparison.OrdinalIgnoreCase) ||
                Time.unscaledTime > _deletePresetConfirmUntil)
            {
                _deletePresetConfirmFile = _selectedPresetFile;
                _deletePresetConfirmUntil = Time.unscaledTime + ConfirmSeconds;
                SetStatus(
                    "Click Delete again to confirm deleting " +
                    Path.GetFileName(_selectedPresetFile) + ".",
                    StatusSeverity.Warning,
                    ConfirmSeconds);
                return;
            }

            try
            {
                string deletedFile = _selectedPresetFile;
                File.Delete(deletedFile);
                if (string.Equals(
                        Path.GetFileName(_activePresetEntry.Value ?? string.Empty),
                        Path.GetFileName(deletedFile),
                        StringComparison.OrdinalIgnoreCase))
                {
                    _activePresetEntry.Value = string.Empty;
                }

                _selectedPresetFile = string.Empty;
                _deletePresetConfirmFile = string.Empty;
                _deletePresetConfirmUntil = 0f;
                _overwritePresetConfirmPath = string.Empty;
                _overwritePresetConfirmSaveAs = false;
                _overwritePresetConfirmUntil = 0f;
                _dirty = true;
                _config.Save();
                RefreshPresetList();
                SetStatus(
                    "Deleted " + Path.GetFileName(deletedFile),
                    StatusSeverity.Success);
            }
            catch (Exception exception)
            {
                SetStatus("Delete failed: " + exception.Message, StatusSeverity.Error);
            }
        }

        private void PersistActivePresetSelection()
        {
            if (!string.IsNullOrEmpty(_selectedPresetFile) &&
                File.Exists(_selectedPresetFile))
            {
                _activePresetEntry.Value = Path.GetFileName(_selectedPresetFile);
            }
            else
            {
                _activePresetEntry.Value = string.Empty;
            }

            _config.Save();
        }

        private bool EnsurePresetFileForApply()
        {
            string name = EffectivePresetName();
            if (!string.IsNullOrEmpty(_selectedPresetFile) &&
                File.Exists(_selectedPresetFile))
            {
                return SavePresetTo(_selectedPresetFile, name);
            }

            string path = FindUniquePresetPath(name);
            return SavePresetTo(path, name);
        }

        private bool TryRestoreActivePreset()
        {
            string value = NormalizePathText(_activePresetEntry.Value);
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            if (!value.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                value += ".json";
            }

            string path = Path.IsPathRooted(value)
                ? value
                : Path.Combine(PresetDirectory, value);
            if (!File.Exists(path))
            {
                _recoveryNeeded = true;
                _recoveryPath = path;
                SetStatus(
                    "Active preset not found: " + value,
                    StatusSeverity.Error);
                return false;
            }

            return LoadPreset(path, false);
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

                shape.PngPath = NormalizePngPath(shape.PngPath);
                EnsureShapeDimensions(shape);
            }
        }

        private bool LoadPreset(string path, bool announce = true)
        {
            try
            {
                string json = File.ReadAllText(path);
                CrosshairPreset preset = JsonUtility.FromJson<CrosshairPreset>(json);
                if (preset == null)
                {
                    _recoveryNeeded = true;
                    _recoveryPath = path;
                    SetStatus(
                        "Preset file could not be read: " +
                        Path.GetFileName(path) +
                        ". The previous marker was kept.",
                        StatusSeverity.Error);
                    return false;
                }

                if (preset.Shapes == null)
                {
                    preset.Shapes = new List<CrosshairShape>();
                }

                NormalizePreset(preset);
                int validShapeCount = 0;
                for (int i = 0; i < preset.Shapes.Count; i++)
                {
                    CrosshairShape shape = preset.Shapes[i];
                    if (shape == null || !shape.Enabled)
                    {
                        continue;
                    }

                    if (shape.Type == (int)CrosshairShapeType.Png)
                    {
                        string png = ResolvePngPath(shape.PngPath);
                        if (string.IsNullOrEmpty(png) ||
                            !File.Exists(png))
                        {
                            continue;
                        }
                    }

                    validShapeCount++;
                }

                if (validShapeCount == 0)
                {
                    _recoveryNeeded = true;
                    _recoveryPath = path;
                    SetStatus(
                        "Preset has no enabled, usable shapes: " +
                        Path.GetFileName(path) +
                        ". Choose another preset or load the built-in default.",
                        StatusSeverity.Error);
                    return false;
                }

                string name = string.IsNullOrEmpty(preset.Name)
                    ? Path.GetFileNameWithoutExtension(path)
                    : preset.Name;
                if (name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                {
                    name = Path.GetFileNameWithoutExtension(name);
                }

                preset.Name = name;
                _preset = preset;
                _presetName = name;
                _selectedPresetFile = SafeFullPath(path);
                _selectedShape = -1;
                for (int i = 0; i < _preset.Shapes.Count; i++)
                {
                    if (_preset.Shapes[i] != null)
                    {
                        _selectedShape = i;
                        break;
                    }
                }
                _deletePresetConfirmFile = string.Empty;
                _deletePresetConfirmUntil = 0f;
                _overwritePresetConfirmPath = string.Empty;
                _overwritePresetConfirmSaveAs = false;
                _overwritePresetConfirmUntil = 0f;
                _recoveryNeeded = false;
                _recoveryPath = string.Empty;
                if (announce)
                {
                    SetStatus(
                        "Loaded " + Path.GetFileName(path),
                        StatusSeverity.Success);
                }

                _previewDirty = true;
                _dirty = false;
                return true;
            }
            catch (Exception exception)
            {
                _recoveryNeeded = true;
                _recoveryPath = path;
                SetStatus(
                    "Load failed: " + exception.Message,
                    StatusSeverity.Error);
                return false;
            }
        }

        private void LoadDefaultPreset()
        {
            _preset = new CrosshairPreset
            {
                Name = "Default",
                UseTargetColor = true,
                Shapes = new List<CrosshairShape>
                {
                    new CrosshairShape
                    {
                        Type = (int)CrosshairShapeType.Cross,
                        Enabled = true,
                        Size = 0.65f,
                        Border = 0.05f,
                        Gap = 0.18f,
                        Color = Color.white
                    },
                    new CrosshairShape
                    {
                        Type = (int)CrosshairShapeType.Dot,
                        Enabled = true,
                        Size = 0.1f,
                        Border = 0.03f,
                        Color = Color.white
                    }
                }
            };

            _presetName = "Default";
            _selectedShape = 0;
            _selectedPresetFile = string.Empty;
            if (_activePresetEntry != null)
            {
                _activePresetEntry.Value = string.Empty;
            }
            _deletePresetConfirmFile = string.Empty;
            _deletePresetConfirmUntil = 0f;
            _overwritePresetConfirmPath = string.Empty;
            _overwritePresetConfirmSaveAs = false;
            _overwritePresetConfirmUntil = 0f;
            _recoveryNeeded = false;
            _recoveryPath = string.Empty;
            _previewDirty = true;
            _dirty = false;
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

        private void RefreshPngList(bool announce = false)
        {
            EnsureDirectories();
            List<string> files = new List<string>();
            int errors = 0;
            try
            {
                ScanPngDirectory(CrosshairRoot, files, ref errors, 0);
            }
            catch (Exception exception)
            {
                errors++;
                _log?.Invoke(
                    "Crosshair PNG scan failed at root '" + CrosshairRoot +
                    "': " + exception.Message);
            }

            if (errors == 0 || files.Count > 0 || _pngFiles.Length == 0)
            {
                files.Sort(
                    (a, b) => string.Compare(
                        SafeFullPath(a),
                        SafeFullPath(b),
                        StringComparison.OrdinalIgnoreCase));
                _pngFiles = files.ToArray();
            }

            _pngFolderWriteTimeUtc = GetDirectoryWriteTimeUtc(CrosshairRoot);
            _nextPngFolderPoll = Time.unscaledTime + 2f;
            _log?.Invoke(
                "Crosshair PNG scan: root='" + CrosshairRoot +
                "', count=" + _pngFiles.Length +
                ", errors=" + errors);
            if (errors > 0)
            {
                SetStatus(
                    "Some folders could not be read (" + errors + "). Found " +
                    _pngFiles.Length + " PNG file(s).",
                    StatusSeverity.Warning,
                    10f);
            }
            else if (announce)
            {
                SetStatus(
                    "Found " + _pngFiles.Length + " PNG file(s).",
                    StatusSeverity.Info);
            }
        }

        private void ScanPngDirectory(
            string directory,
            List<string> files,
            ref int errors,
            int depth)
        {
            if (depth > 8 || string.IsNullOrEmpty(directory))
            {
                return;
            }

            try
            {
                string[] entries = Directory.GetFiles(directory);
                for (int i = 0; i < entries.Length; i++)
                {
                    if (string.Equals(
                            Path.GetExtension(entries[i]),
                            ".png",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        files.Add(entries[i]);
                    }
                }
            }
            catch (Exception exception)
            {
                errors++;
                _log?.Invoke(
                    "Crosshair PNG scan could not read '" + directory +
                    "': " + exception.Message);
            }

            string[] subdirectories;
            try
            {
                subdirectories = Directory.GetDirectories(directory);
            }
            catch (Exception exception)
            {
                errors++;
                _log?.Invoke(
                    "Crosshair PNG scan could not list subfolders of '" +
                    directory + "': " + exception.Message);
                return;
            }

            for (int i = 0; i < subdirectories.Length; i++)
            {
                try
                {
                    ScanPngDirectory(
                        subdirectories[i],
                        files,
                        ref errors,
                        depth + 1);
                }
                catch (Exception exception)
                {
                    errors++;
                    _log?.Invoke(
                        "Crosshair PNG scan failed in '" + subdirectories[i] +
                        "': " + exception.Message);
                }
            }
        }

        private void MaybeAutoRefreshPngList()
        {
            float now = Time.unscaledTime;
            if (now < _nextPngFolderPoll)
            {
                return;
            }

            _nextPngFolderPoll = now + 2f;
            DateTime stamp = GetDirectoryWriteTimeUtc(CrosshairRoot);
            if (stamp == _pngFolderWriteTimeUtc)
            {
                return;
            }

            int previousCount = _pngFiles.Length;
            RefreshPngList(false);
            if (_pngFiles.Length != previousCount)
            {
                SetStatus(
                    "PNG files updated: " + _pngFiles.Length + ".",
                    StatusSeverity.Info,
                    5f);
            }

            UpdatePngValidation(true);
        }

        private static DateTime GetDirectoryWriteTimeUtc(string directory)
        {
            try
            {
                return Directory.Exists(directory)
                    ? Directory.GetLastWriteTimeUtc(directory)
                    : DateTime.MinValue;
            }
            catch
            {
                return DateTime.MinValue;
            }
        }

        public void ReloadConfiguredPng(bool apply)
        {
            if (_preset != null && _preset.Shapes != null)
            {
                for (int i = 0; i < _preset.Shapes.Count; i++)
                {
                    CrosshairShape shape = _preset.Shapes[i];
                    if (shape != null && IsPngShape(shape.Type))
                    {
                        ReloadPngLayers(apply);
                        return;
                    }
                }
            }

            SetStatus(
                "This preset has no PNG images. Choose Use as Marker or Add as Layer on the PNG Import page.",
                StatusSeverity.Warning);
        }

        private void ReloadPngLayers(bool apply)
        {
            if (_preset == null || _preset.Shapes == null)
            {
                return;
            }

            int reloaded = 0;
            int failed = 0;
            for (int i = 0; i < _preset.Shapes.Count; i++)
            {
                CrosshairShape shape = _preset.Shapes[i];
                if (shape == null || !IsPngShape(shape.Type))
                {
                    continue;
                }

                string resolved = ResolvePngPath(shape.PngPath);
                if (string.IsNullOrEmpty(resolved) || !File.Exists(resolved))
                {
                    failed++;
                    continue;
                }

                Texture2D texture = LoadPngTexture(shape.PngPath, true);
                if (texture != null)
                {
                    reloaded++;
                }

                if (!string.IsNullOrEmpty(_lastPngError) &&
                    string.Equals(
                        _lastPngErrorPath,
                        resolved,
                        StringComparison.OrdinalIgnoreCase))
                {
                    failed++;
                }
            }

            if (reloaded == 0 && failed == 0)
            {
                SetStatus(
                    "This preset has no PNG images. Choose Use as Marker or Add as Layer on the PNG Import page.",
                    StatusSeverity.Warning);
                return;
            }

            MarkDirty();
            if (apply)
            {
                ApplyMarker();
                return;
            }

            RebuildMarkerTexture();
            if (failed > 0)
            {
                SetStatus(
                    "Reloaded " + reloaded + " PNG image(s); " + failed +
                    " failed and kept their last good image.",
                    StatusSeverity.Warning);
            }
            else
            {
                SetStatus(
                    "Reloaded " + reloaded + " PNG image(s).",
                    StatusSeverity.Success);
            }
        }

        private bool ImportPngAsPreset(string path, bool announce = true)
        {
            string resolved = ResolvePngPath(path);
            if (!string.IsNullOrEmpty(resolved) &&
                File.Exists(resolved) &&
                !IsUnderCrosshairRoot(resolved))
            {
                string copied;
                string copyError;
                if (TryCopyPngIntoCrosshairs(resolved, out copied, out copyError))
                {
                    if (string.Equals(
                            NormalizePngPath(_pngPath.Value),
                            NormalizePngPath(path),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        _pngPath.Value = StoredPngPath(copied);
                    }

                    resolved = copied;
                    RefreshPngList();
                }
            }

            Texture2D png = LoadPngTexture(resolved, true);
            if (png == null)
            {
                SetStatus(
                    string.IsNullOrEmpty(_lastPngError)
                        ? "Could not load PNG: " + resolved
                        : _lastPngError,
                    StatusSeverity.Error);
                return false;
            }

            string storedPath = StoredPngPath(resolved);
            string name = Path.GetFileNameWithoutExtension(resolved);
            CrosshairShape shape = new CrosshairShape
            {
                Type = (int)CrosshairShapeType.Png,
                Enabled = true,
                Border = 0.03f,
                Gap = 0f,
                Color = Color.white,
                PngPath = storedPath
            };
            FitPngShapeToTexture(shape, png);

            _preset = new CrosshairPreset
            {
                Name = name,
                UseTargetColor = false,
                Shapes = new List<CrosshairShape> { shape }
            };

            _presetName = name;
            _selectedShape = 0;
            _selectedPresetFile = string.Empty;
            _deletePresetConfirmFile = string.Empty;
            _deletePresetConfirmUntil = 0f;
            _overwritePresetConfirmPath = string.Empty;
            _overwritePresetConfirmSaveAs = false;
            _overwritePresetConfirmUntil = 0f;
            _recoveryNeeded = false;
            _recoveryPath = string.Empty;
            SetStatus(
                announce
                    ? "Imported " + Path.GetFileName(resolved)
                    : "Loaded configured PNG fallback.",
                StatusSeverity.Success);
            MarkDirty();
            return true;
        }

        private bool TryGetEnteredPng(
            out string resolved,
            out string storedPath,
            out Texture2D texture)
        {
            resolved = string.Empty;
            storedPath = string.Empty;
            texture = null;

            string entered = NormalizePngPath(_pngPath.Value);
            if (string.IsNullOrEmpty(entered))
            {
                SetStatus("Choose a PNG file first.", StatusSeverity.Error);
                return false;
            }

            resolved = ResolvePngPath(entered);
            if (string.IsNullOrEmpty(resolved) || !File.Exists(resolved))
            {
                SetStatus("PNG not found: " + resolved, StatusSeverity.Error);
                return false;
            }

            if (!string.Equals(
                    Path.GetExtension(resolved),
                    ".png",
                    StringComparison.OrdinalIgnoreCase))
            {
                SetStatus("Not a PNG file: " + resolved, StatusSeverity.Error);
                return false;
            }

            if (!IsUnderCrosshairRoot(resolved))
            {
                string copied;
                string error;
                if (!TryCopyPngIntoCrosshairs(resolved, out copied, out error))
                {
                    SetStatus(error, StatusSeverity.Error);
                    return false;
                }

                resolved = copied;
                _pngPath.Value = StoredPngPath(copied);
                RefreshPngList(false);
            }

            texture = LoadPngTexture(resolved, true);
            if (texture == null)
            {
                SetStatus(
                    string.IsNullOrEmpty(_lastPngError)
                        ? "Could not load PNG: " + resolved
                        : _lastPngError,
                    StatusSeverity.Error);
                return false;
            }

            storedPath = StoredPngPath(resolved);
            _pngValidationKey = string.Empty;
            _pngResolvedPath = resolved;
            _pngValidationError = string.Empty;
            _pngDimensions = texture.width + " x " + texture.height;
            return true;
        }

        private void SetPngAsMarker()
        {
            string resolved;
            string stored;
            Texture2D texture;
            if (!TryGetEnteredPng(out resolved, out stored, out texture))
            {
                return;
            }

            if (!TextureHasVisiblePixels(texture))
            {
                SetStatus(
                    "PNG is fully transparent; the marker was not changed.",
                    StatusSeverity.Warning);
                return;
            }

            if (ImportPngAsPreset(resolved, true))
            {
                ApplyMarker();
            }
        }

        private static bool TextureHasVisiblePixels(Texture2D texture)
        {
            if (texture == null)
            {
                return false;
            }

            // Sample a bounded grid instead of allocating a Color[] for
            // the whole texture. A 4096x4096 GetPixels() needs ~256 MiB.
            int stepX = Mathf.Max(1, texture.width / 96);
            int stepY = Mathf.Max(1, texture.height / 96);
            for (int y = 0; y < texture.height; y += stepY)
            {
                for (int x = 0; x < texture.width; x += stepX)
                {
                    if (texture.GetPixel(x, y).a > 0.0001f)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void AddPngLayerFromField()
        {
            string resolved;
            string stored;
            Texture2D texture;
            if (!TryGetEnteredPng(out resolved, out stored, out texture))
            {
                return;
            }

            if (_preset.Shapes == null)
            {
                _preset.Shapes = new List<CrosshairShape>();
            }

            CrosshairShape shape = NewShape(CrosshairShapeType.Png);
            shape.PngPath = stored;
            FitPngShapeToTexture(shape, texture);
            _preset.Shapes.Add(shape);
            _preset.UseTargetColor = false;
            _selectedShape = _preset.Shapes.Count - 1;
            MarkDirty();
            SetStatus(
                "Added PNG image " + Path.GetFileName(resolved) + ".",
                StatusSeverity.Success);
        }

        private void ReplaceSelectedShapeWithPng()
        {
            if (_preset == null ||
                _preset.Shapes == null ||
                _selectedShape < 0 ||
                _selectedShape >= _preset.Shapes.Count)
            {
                SetStatus(
                    "Select a shape to replace first.",
                    StatusSeverity.Error);
                return;
            }

            CrosshairShape shape = _preset.Shapes[_selectedShape];
            if (shape == null)
            {
                SetStatus("Selected shape is invalid.", StatusSeverity.Error);
                return;
            }

            string resolved;
            string stored;
            Texture2D texture;
            if (!TryGetEnteredPng(out resolved, out stored, out texture))
            {
                return;
            }

            shape.Type = (int)CrosshairShapeType.Png;
            shape.PngPath = stored;
            shape.Enabled = true;
            FitPngShapeToTexture(shape, texture);
            MarkDirty();
            SetStatus(
                "Replaced selected shape with " +
                Path.GetFileName(resolved) + ".",
                StatusSeverity.Success);
        }

        private void CopyEnteredPngIntoCrosshairs()
        {
            string resolved = ResolvePngPath(_pngPath.Value);
            if (string.IsNullOrEmpty(resolved) || !File.Exists(resolved))
            {
                SetStatus(
                    "PNG not found: " +
                    (string.IsNullOrEmpty(resolved) ? "(no path)" : resolved),
                    StatusSeverity.Error);
                return;
            }

            if (IsUnderCrosshairRoot(resolved))
            {
                SetStatus(
                    "PNG is already in the Crosshairs folder.",
                    StatusSeverity.Info);
                return;
            }

            string copied;
            string error;
            if (!TryCopyPngIntoCrosshairs(resolved, out copied, out error))
            {
                SetStatus(error, StatusSeverity.Error);
                return;
            }

            _pngPath.Value = StoredPngPath(copied);
            RefreshPngList(false);
            UpdatePngValidation(true);
            SetStatus(
                "Copied " + Path.GetFileName(copied) +
                " into the Crosshairs folder.",
                StatusSeverity.Success);
        }

        private bool TryCopyPngIntoCrosshairs(
            string resolved,
            out string copiedPath,
            out string error)
        {
            copiedPath = resolved;
            error = string.Empty;
            string fullPath = SafeFullPath(resolved);
            if (!File.Exists(fullPath))
            {
                error = "PNG not found: " + fullPath;
                return false;
            }

            if (IsUnderCrosshairRoot(fullPath))
            {
                copiedPath = fullPath;
                return true;
            }

            try
            {
                EnsureDirectories();
                string fileName = Path.GetFileName(fullPath);
                if (string.IsNullOrEmpty(fileName))
                {
                    error = "The selected PNG has no file name.";
                    return false;
                }

                string destination = Path.Combine(CrosshairRoot, fileName);
                if (File.Exists(destination))
                {
                    string baseName = Path.GetFileNameWithoutExtension(fileName);
                    string extension = Path.GetExtension(fileName);
                    for (int i = 1; i < 1000; i++)
                    {
                        destination = Path.Combine(
                            CrosshairRoot,
                            baseName + " (" + i + ")" + extension);
                        if (!File.Exists(destination))
                        {
                            break;
                        }
                    }
                }

                File.Copy(fullPath, destination, false);
                copiedPath = destination;
                return true;
            }
            catch (Exception exception)
            {
                error = "Copy failed: " + exception.Message;
                return false;
            }
        }

        private static void FitPngShapeToTexture(
            CrosshairShape shape,
            Texture2D texture)
        {
            if (shape == null ||
                texture == null ||
                texture.width < 1 ||
                texture.height < 1)
            {
                return;
            }

            const float extent = 0.9f;
            float aspect = texture.width / (float)texture.height;
            if (aspect >= 1f)
            {
                shape.Width = extent;
                shape.Height = extent / aspect;
            }
            else
            {
                shape.Width = extent * aspect;
                shape.Height = extent;
            }

            shape.Width = Mathf.Max(0.02f, shape.Width);
            shape.Height = Mathf.Max(0.02f, shape.Height);
            shape.Size = Mathf.Max(shape.Width, shape.Height);
        }

        private Texture2D GetCachedPngTexture(string path)
        {
            string resolved = ResolvePngPath(path);
            if (string.IsNullOrEmpty(resolved))
            {
                return null;
            }

            Texture2D texture;
            return _pngCache.TryGetValue(resolved, out texture) &&
                   texture != null
                ? texture
                : null;
        }

        private Texture2D LoadPngTexture(string path, bool forceReload = false)
        {
            string resolved = ResolvePngPath(path);
            if (string.IsNullOrEmpty(resolved))
            {
                return null;
            }

            if (!File.Exists(resolved))
            {
                SetPngError(
                    resolved,
                    "PNG file not found: " + resolved,
                    false);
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
            bool hasCached =
                _pngCache.TryGetValue(resolved, out cached) &&
                cached != null;
            if (!forceReload)
            {
                if (hasCached &&
                    _pngCacheTimes.TryGetValue(resolved, out cachedTime) &&
                    cachedTime == writeTime)
                {
                    return cached;
                }

                DateTime failedTime;
                if (_pngFailureTimes.TryGetValue(resolved, out failedTime) &&
                    failedTime == writeTime)
                {
                    return cached;
                }
            }

            Texture2D texture = null;
            try
            {
                byte[] bytes = File.ReadAllBytes(resolved);
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!TextureImageUtil.LoadImage(texture, bytes, false))
                {
                    UnityEngine.Object.Destroy(texture);
                    _pngFailureTimes[resolved] = writeTime;
                    SetPngError(
                        resolved,
                        "PNG is invalid or unreadable: " +
                        Path.GetFileName(resolved),
                        true);
                    return cached;
                }

                if (texture.width < 1 ||
                    texture.height < 1 ||
                    texture.width > 4096 ||
                    texture.height > 4096)
                {
                    string dimensions = texture.width + " x " + texture.height;
                    UnityEngine.Object.Destroy(texture);
                    _pngFailureTimes[resolved] = writeTime;
                    SetPngError(
                        resolved,
                        "PNG dimensions are not supported (" + dimensions +
                        "): " + Path.GetFileName(resolved),
                        true);
                    return cached;
                }

                texture.name = Path.GetFileName(resolved);
                texture.hideFlags = HideFlags.DontSave;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                _pngCache[resolved] = texture;
                _pngCacheTimes[resolved] = writeTime;
                _pngFailureTimes.Remove(resolved);
                if (hasCached && cached != texture)
                {
                    UnityEngine.Object.Destroy(cached);
                }

                if (string.Equals(
                        _lastPngErrorPath,
                        resolved,
                        StringComparison.OrdinalIgnoreCase))
                {
                    _lastPngError = string.Empty;
                    _lastPngErrorPath = string.Empty;
                }

                return texture;
            }
            catch (Exception exception)
            {
                if (texture != null)
                {
                    UnityEngine.Object.Destroy(texture);
                }

                _pngFailureTimes[resolved] = writeTime;
                SetPngError(
                    resolved,
                    "PNG load failed: " + exception.Message,
                    true);
                return cached;
            }
        }

        private void SetPngError(string resolved, string message, bool log)
        {
            _lastPngError = message;
            _lastPngErrorPath = resolved ?? string.Empty;
            if (log)
            {
                _log?.Invoke("Crosshair PNG load failed: " + message);
            }
        }

        private void UpdatePngValidation(bool force)
        {
            string key = _pngPath.Value ?? string.Empty;
            if (!force &&
                string.Equals(key, _pngValidationKey, StringComparison.Ordinal))
            {
                return;
            }

            _pngValidationKey = key;
            string resolved = ResolvePngPath(key);
            _pngResolvedPath = resolved;
            _pngValidationError = string.Empty;
            _pngDimensions = string.Empty;

            if (string.IsNullOrEmpty(NormalizePngPath(key)))
            {
                return;
            }

            if (string.IsNullOrEmpty(resolved) || !File.Exists(resolved))
            {
                _pngValidationError = "File not found: " + resolved;
                return;
            }

            if (!string.Equals(
                    Path.GetExtension(resolved),
                    ".png",
                    StringComparison.OrdinalIgnoreCase))
            {
                _pngValidationError = "Not a .png file: " + resolved;
                return;
            }

            Texture2D texture = LoadPngTexture(resolved, force);
            if (!string.IsNullOrEmpty(_lastPngError) &&
                string.Equals(
                    _lastPngErrorPath,
                    resolved,
                    StringComparison.OrdinalIgnoreCase))
            {
                _pngValidationError = _lastPngError;
                if (texture != null)
                {
                    _pngDimensions = texture.width + " x " + texture.height;
                    _pngValidationError += " The last good image is still shown (" +
                        _pngDimensions + ").";
                }

                return;
            }

            if (texture == null)
            {
                _pngValidationError = "Could not load PNG: " + resolved;
                return;
            }

            _pngDimensions = texture.width + " x " + texture.height;
        }

        private static string NormalizePathText(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            string result = path.Trim();
            result = result.Trim('"', '\'').Trim();
            return result;
        }

        private static string NormalizePngPath(string path)
        {
            string result = NormalizePathText(path);
            if (string.IsNullOrEmpty(result))
            {
                return string.Empty;
            }

            return Path.DirectorySeparatorChar == '\\'
                ? result.Replace('/', '\\')
                : result.Replace('\\', '/');
        }

        private string ResolvePngPath(string path)
        {
            string normalized = NormalizePngPath(path);
            if (string.IsNullOrEmpty(normalized))
            {
                return string.Empty;
            }

            try
            {
                string combined = Path.IsPathRooted(normalized)
                    ? normalized
                    : Path.Combine(CrosshairRoot, normalized);
                return Path.GetFullPath(combined);
            }
            catch
            {
                return normalized;
            }
        }

        private string StoredPngPath(string resolved)
        {
            string fullPath = SafeFullPath(resolved);
            string root = SafeFullPath(CrosshairRoot)
                .TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar);
            string prefix = root + Path.DirectorySeparatorChar;
            if (fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                string relative = fullPath.Substring(prefix.Length);
                if (!string.IsNullOrEmpty(relative))
                {
                    return relative;
                }
            }

            return fullPath;
        }

        private bool IsUnderCrosshairRoot(string resolved)
        {
            string fullPath = SafeFullPath(resolved);
            string root = SafeFullPath(CrosshairRoot)
                .TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar);
            return string.Equals(
                       fullPath.TrimEnd(
                           Path.DirectorySeparatorChar,
                           Path.AltDirectorySeparatorChar),
                       root,
                       StringComparison.OrdinalIgnoreCase) ||
                   fullPath.StartsWith(
                       root + Path.DirectorySeparatorChar,
                       StringComparison.OrdinalIgnoreCase);
        }

        private static string SafeFullPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            try
            {
                return Path.GetFullPath(path);
            }
            catch
            {
                return path;
            }
        }

        private void OpenCrosshairFolder()
        {
            OpenFolderPath(CrosshairRoot, "Crosshairs folder");
        }

        private void OpenFolderPath(string path, string label)
        {
            try
            {
                EnsureDirectories();
                Directory.CreateDirectory(path);
                if (Application.platform == RuntimePlatform.WindowsPlayer ||
                    Application.platform == RuntimePlatform.WindowsEditor)
                {
                    System.Diagnostics.Process.Start(
                        new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "explorer.exe",
                            Arguments = "\"" + path + "\"",
                            UseShellExecute = true
                        });
                }
                else if (Application.platform == RuntimePlatform.OSXPlayer ||
                         Application.platform == RuntimePlatform.OSXEditor)
                {
                    System.Diagnostics.Process.Start(
                        "open",
                        "\"" + path + "\"");
                }
                else
                {
                    System.Diagnostics.Process.Start(
                        "xdg-open",
                        "\"" + path + "\"");
                }

                SetStatus(
                    "Opened " + label + ": " + path,
                    StatusSeverity.Success);
            }
            catch (Exception exception)
            {
                try
                {
                    string uri = new Uri(
                        path.TrimEnd(
                            Path.DirectorySeparatorChar,
                            Path.AltDirectorySeparatorChar) +
                        Path.DirectorySeparatorChar).AbsoluteUri;
                    Application.OpenURL(uri);
                    SetStatus(
                        "Opened " + label + ": " + path,
                        StatusSeverity.Success);
                }
                catch
                {
                    SetStatus(
                        "Could not open " + label + ": " + exception.Message,
                        StatusSeverity.Error);
                }
            }
        }

        private void CopyCrosshairPath()
        {
            try
            {
                GUIUtility.systemCopyBuffer = CrosshairRoot;
                SetStatus(
                    "Copied folder path: " + CrosshairRoot,
                    StatusSeverity.Success);
            }
            catch (Exception exception)
            {
                SetStatus(
                    "Could not copy the folder path: " + exception.Message,
                    StatusSeverity.Error);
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
            name = (name ?? string.Empty).Trim();
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < invalid.Length; i++)
            {
                name = name.Replace(invalid[i], '_');
            }

            name = name.Trim().TrimEnd('.', ' ');
            return string.IsNullOrEmpty(name) ? "Preset" : name;
        }

        private float Slider(
            string label,
            float value,
            float min,
            float max,
            float defaultValue = float.NaN)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(_rowHeight));
            GUILayout.Label(
                new GUIContent(label, ShapeSettingTooltip(label)),
                _smallStyle,
                GUILayout.Width(ShapeLabelWidth),
                GUILayout.Height(_rowHeight));
            float updated = GUILayout.HorizontalSlider(
                value,
                min,
                max,
                GUILayout.Height(_rowHeight));
            GUILayout.Label(
                updated.ToString("0.00"),
                _smallStyle,
                GUILayout.Width(ValueLabelWidth),
                GUILayout.Height(_rowHeight));
            if (!float.IsNaN(defaultValue) &&
                GUILayout.Button(
                    new GUIContent(
                        "Reset",
                        "Restore " + label + " to " +
                        defaultValue.ToString("0.###") + "."),
                    GUILayout.Width(SmallButtonWidth),
                    GUILayout.Height(_rowHeight)))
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

        private static string ShapeSettingTooltip(string label)
        {
            switch (label)
            {
                case "Width":
                    return "How wide the shape is. Higher = wider.";
                case "Height":
                    return "How tall the shape is. Higher = taller.";
                case "Outline Thickness":
                case "Border Width":
                    return "How thick the marker lines are.";
                case "Corner Rounding":
                case "Corner Radius":
                    return "Round the corners. Higher = rounder.";
                case "Center Gap":
                case "Gap":
                    return "Space left open in the middle. Higher = larger gap.";
                case "Dash Count":
                    return "How many dashes the shape is split into.";
                case "Move Left / Right":
                case "Offset X":
                    return "Move the shape sideways. Higher moves it right.";
                case "Move Up / Down":
                case "Offset Y":
                    return "Move the shape up or down. Higher moves it up.";
                case "Rotation":
                    return "Turn the shape around its center.";
                case "Target Size":
                case "Target Marker Size":
                case "Target Scale":
                    return "How large this preset draws when used as a target marker. Higher = larger.";
                default:
                    return label;
            }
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
            Path.Combine(Paths.PluginPath, "HMDFLIROverlay", "Crosshairs");

        private string PresetDirectory =>
            Path.Combine(CrosshairRoot, "Presets");
    }
}
