using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Configuration;
using NuclearOption.MissionEditorScripts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace SeeThroughAirframe
{
    internal sealed class SettingsWindow
    {
        private const int WindowId = 0x5EA7C1;
        private const float LabelWidth = 220f;
        private const float RowHeight = 22f;
        private const float DefaultWindowWidth = 1120f;
        private const float DefaultWindowHeight = 820f;
        private const float MinWindowWidth = 960f;
        private const float MinWindowHeight = 640f;
        private const float ResizeGripSize = 22f;
        private const string SearchControlName = "sta_settings_search";
        private const string ColorPickerHostId = "settings";

        private static readonly string[] Tabs =
        {
            "Home", "General", "Vision", "FLIR", "Startup", "Colors", "HMD",
            "Targets", "IR Glow", "Zoom",
            "Controls", "Editor", "Advanced", "Guide"
        };

        private static readonly string[][] TabGroups =
        {
            new[] { "Home" },
            new[] { "General", "Vision", "FLIR", "Startup", "Colors", "HMD" },
            new[] { "Targets", "IR Glow", "Zoom" },
            new[] { "Controls", "Editor" },
            new[] { "Advanced", "Guide" }
        };

        private static readonly string[] TabGroupNames =
        {
            "START", "DISPLAY", "WORLD", "INPUT", "SYSTEM"
        };

        private static readonly string[] TabTips =
        {
            "Home: dashboard with live status, the most-used vision/HMD/target controls, day/night presets, and links to every tab.",
            "General: master toggle, feed options, reset, and performance profile. Keybinds live in Controls.",
            "Vision: Off/FLIR/CCTV/Light Amp selection, CCTV color tone, and Light Amp auto exposure.",
            "FLIR: auto exposure, shared WHOT/BHOT tone mapping, palette, noise, sensor look, and off-by-default cloud ground cooling.",
            "Startup: feed startup effect, timing, menu animations, and per-aircraft startup overrides.",
            "Colors: full palettes and individual FLIR, HMD, target, contour, zoom, and UI colors.",
            "HMD: frame shape, window size/position, cockpit overlay, and helmet projection.",
            "Targets: target outlines, marking filters, scaling, and the F8 contour editor link.",
            "IR Glow: visual-only thermal heat for aircraft, ground vehicles, ships, and explosions, with polarity-colored silhouette fill. Explosion mask settings apply only when Raw Explosion Passthrough is off. Fire Effects holds afterburner and missile plume controls. Buildings are excluded.",
            "Zoom: optical pod aircraft, zoom steps, keys, and per-aircraft overrides.",
            "Controls: keyboard shortcuts and HOTAS bindings, including FLIR day/night preset keys.",
            "Editor: crosshair editor link, PNG marker path, and pause-while-editing.",
            "Advanced: diagnostics, performance stats, JSON report export, and tester console access.",
            "Guide: a detailed explanation of every feature, tab, button, and control."
        };

        private static readonly ColorPreset[] PrimaryColorPresets =
        {
            ColorPreset.Custom,
            ColorPreset.Green,
            ColorPreset.Blue,
            ColorPreset.Orange,
            ColorPreset.White,
            ColorPreset.Red
        };

        private static readonly ColorPreset[] AllColorPresets =
            (ColorPreset[])Enum.GetValues(typeof(ColorPreset));

        private static readonly ColorPreset[] ExtraColorPresets =
            BuildExtraColorPresets();

        private static readonly Dictionary<string, int> TabIndices =
            BuildTabIndices();

        private static readonly GUIContent[] TabButtons =
            BuildTabContents();

        private static readonly Dictionary<Type, Array> EnumValuesCache =
            new Dictionary<Type, Array>();

        private static readonly Dictionary<Type, Dictionary<object, string>>
            EnumNamesCache =
                new Dictionary<Type, Dictionary<object, string>>();

        private static readonly Dictionary<Type, string> EnumNameLists =
            new Dictionary<Type, string>();

        private static readonly ConfigEntryBase[] NoEntries =
            new ConfigEntryBase[0];

        private static readonly GUIContent ResizeGripContent =
            new GUIContent(
                string.Empty,
                "Drag the bottom-right corner to resize. Use Reset Layout to restore the default size and position.");

        private static ColorPreset[] BuildExtraColorPresets()
        {
            List<ColorPreset> extra = new List<ColorPreset>();
            for (int i = 0; i < AllColorPresets.Length; i++)
            {
                if (Array.IndexOf(PrimaryColorPresets, AllColorPresets[i]) < 0)
                {
                    extra.Add(AllColorPresets[i]);
                }
            }

            return extra.ToArray();
        }

        private static Dictionary<string, int> BuildTabIndices()
        {
            Dictionary<string, int> indices =
                new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < Tabs.Length; i++)
            {
                if (!indices.ContainsKey(Tabs[i]))
                {
                    indices.Add(Tabs[i], i);
                }
            }

            return indices;
        }

        private static GUIContent[] BuildTabContents()
        {
            GUIContent[] contents = new GUIContent[Tabs.Length];
            for (int i = 0; i < Tabs.Length; i++)
            {
                string tip = i < TabTips.Length ? TabTips[i] : Tabs[i];
                contents[i] = new GUIContent(Tabs[i], tip);
            }

            return contents;
        }

        private static Type _chatBoxType;
        private static MethodInfo _chatCloseMethod;
        private static bool _chatReflectionInitialized;

        private static readonly HashSet<string> AdvancedEntries =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "General/Log Renderer Report",
                "General/Configuration Manager Menu",
                "Advanced/Show Performance Stats"
            };

        private static readonly HashSet<string> HiddenEntries =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                // Live settings managed by dedicated UI or another panel.
                "HMD Window/Cockpit Overlay",
                "FLIR/Day Preset Snapshot",
                "FLIR/Night Preset Snapshot",
                "Targets/Target Outline Style",
                "Targets/Target Contour Scope",
                "Targets/Target Contour Color",
                "Targets/Target Contour Thickness",
                "Targets/Target Contour Opacity",
                "Targets/Contour Mask Flip Y",
                "Targets/Contour Smoothing",
                "Targets/Keep Previous Contours",
                "Targets/Max Contour Targets",
                "Targets/Marker Style User Applied",
                "Startup/Aircraft Overrides",
                "Zoom/Aircraft Overrides",
                "Colors/Color Preset",
                "Targets/Enemies Only",
                "HMD Frame/Legacy Frame Opacity",
                // Legacy fractional HMD geometry superseded by *Pixels keys.
                "HMD Window/Window Width",
                "HMD Window/Window Height",
                "HMD Window/Window Offset X",
                "HMD Window/Window Offset Y",
                // Keyboard bindings drawn by the Controls tab or editor.
                "General/Toggle Key",
                "General/Reset Colors Key",
                "General/Settings Key",
                "Zoom/Zoom In Key",
                "Zoom/Zoom Out Key",
                "Zoom/Zoom Reset Key",
                "Crosshair Editor/Editor Key",
                "Crosshair Editor/Reload PNG Key",
                "Controls/Preset Day Key",
                "Controls/Preset Night Key",
                "Advanced/Tester Console Key"
            };
        private readonly ConfigFile _config;
        private readonly ConfigEntry<KeyboardShortcut> _windowKey;
        private readonly Action<string> _log;
        private readonly Func<IList<string>> _getAircraft;
        private readonly Action _openCrosshairEditor;
        private readonly Action _reloadPng;
        private readonly AircraftProfileStore _profiles;
        private readonly HotasInput _hotas;
        private readonly Action<string> _addPodAircraft;
        private readonly Action<ColorPreset> _applyColorPreset;
        private readonly Action _resetFlirTone;
        private readonly Action _resetNukeDefaults;
        private readonly Action _exportJsonReport;
        private readonly Action _openTesterConsole;
        private readonly Func<string> _getAutoExposureStatus;
        private readonly Func<string> _getVisionStatus;
        private readonly Action<string> _recordTesterLog;
        private readonly Action _replayStartup;
        private readonly Action _applyDayPreset;
        private readonly Action _applyNightPreset;
        private readonly Action _captureDayPreset;
        private readonly Action _captureNightPreset;
        private readonly Action _resetFlirPresets;
        private readonly Action _applyVulkanPerformanceProfile;
        private ConfigEntry<SeeThroughMode> _modeEntry;
        private ConfigEntry<ColorPreset> _colorPresetEntry;
        private ConfigEntry<Color> _themeAccentEntry;
        private ConfigEntry<Color> _themeTextEntry;
        private ConfigEntry<Color> _themeWindowEntry;
        private ConfigEntry<Color> _themeFieldEntry;
        private ConfigEntry<Color> _themeTrackEntry;
        private ConfigEntry<Color> _themeThumbEntry;
        private ConfigEntry<float> _themeFontScaleEntry;

        private readonly List<ConfigEntryBase> _entries =
            new List<ConfigEntryBase>();
        private readonly Dictionary<ConfigEntryBase, string> _numberBuffers =
            new Dictionary<ConfigEntryBase, string>();
        private readonly Dictionary<string, ConfigEntryBase> _entryLookup =
            new Dictionary<string, ConfigEntryBase>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<ConfigEntryBase>> _entriesByTab =
            new Dictionary<string, List<ConfigEntryBase>>(StringComparer.Ordinal);
        private readonly Dictionary<ConfigEntryBase, string> _searchTextCache =
            new Dictionary<ConfigEntryBase, string>();
        private readonly Dictionary<ConfigEntryBase, EntryUiCache> _entryUiCache =
            new Dictionary<ConfigEntryBase, EntryUiCache>();
        private readonly Dictionary<ConfigEntryBase, Action<Color>>
            _colorChangedActions =
                new Dictionary<ConfigEntryBase, Action<Color>>();
        private readonly List<ColorPreset> _presetBuffer =
            new List<ColorPreset>();
        private AdvancedColorPickerOptions _colorPickerOptions;

        private Rect _windowRect = new Rect(
            480f,
            55f,
            DefaultWindowWidth,
            DefaultWindowHeight);
        private Vector2 _scroll;
        private Vector2 _aircraftScroll;
        private bool _open;
        private bool _closing;
        private bool _resizing;
        private bool _resetLayoutPending;
        private bool _cursorSaved;
        private bool _prevCursorVisible;
        private CursorLockMode _prevCursorLock;
        private bool _dirty;
        private float _saveAt;
        private float _statusUntil;
        private float _statusChangedAt = -10f;
        private string _status = string.Empty;
        private WindowAnimator _menuAnimator;
        private TooltipController _tooltipController;
        private string _lastTooltip = string.Empty;
        private bool _guiDrawLogged;
        private bool _pendingGuiFocusClear;
        private string _lastHotkeyAttempt = string.Empty;

        private string _tab = "Home";
        private string _search = string.Empty;
        private float _tabChangedAt = -10f;
        private bool _showAllColorPresets;
        private bool _confirmResetAll;
        private ConfigEntryBase _openEnum;
        private ConfigEntryBase _bindingShortcutEntry;

        private string _aircraftPicker;
        private string _selectedAircraft = string.Empty;

        private StartupEffect _startupEditEffect = StartupEffect.PixelFade;
        private float _startupEditDuration = 1f;
        private float _startupEditPixelScale = 0.02f;
        private StartupCurve _startupEditCurve = StartupCurve.Smooth;

        private float _zoomEditMaxZoom = 10f;
        private float _zoomEditResolution = 0.7f;
        private FlirFilterMode _zoomEditFilter = FlirFilterMode.Bilinear;
        private bool _zoomEditPixelation = true;
        private float _zoomEditMaxPixelScale = 0.07f;
        private float _zoomEditPixelStart = 3f;
        private ZoomCurve _zoomEditCurve = ZoomCurve.Linear;

        private GUIStyle _labelStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _smallWrapStyle;
        private GUIStyle _rowStyle;
        private GUIStyle _windowStyle;
        private GUIStyle _fieldStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _activeButtonStyle;
        private GUIStyle _swatchButtonStyle;
        private GUIStyle _tabStyle;
        private GUIStyle _sliderStyle;
        private GUIStyle _sliderThumbStyle;
        private GUIStyle _guideStyle;
        private Texture2D _windowTexture;
        private Texture2D _fieldTexture;
        private Texture2D _trackTexture;
        private Texture2D _thumbTexture;
        private Texture2D _accentTexture;
        private Color _themeAccent = new Color(0.08f, 1f, 0.22f, 1f);
        private Color _themeText = new Color(0.82f, 0.95f, 0.86f, 1f);
        private Color _themeWindow = new Color(0.012f, 0.032f, 0.024f, 0.965f);
        private Color _themeField = new Color(0.04f, 0.08f, 0.06f, 1f);
        private Color _themeTrack = new Color(0.05f, 0.11f, 0.08f, 1f);
        private Color _themeThumb = new Color(0.08f, 1f, 0.22f, 1f);
        private float _themeFontScale = 1f;
        private bool _themeInitialized;
        private float _layoutWidth = 1120f;
        private float _layoutHeight = 820f;

        public SettingsWindow(
            ConfigFile config,
            ConfigEntry<KeyboardShortcut> windowKey,
            Action<string> log,
            Func<IList<string>> getAircraft,
            Action openCrosshairEditor,
            Action reloadPng,
            AircraftProfileStore profiles,
            HotasInput hotas,
            Action<string> addPodAircraft,
            Action<ColorPreset> applyColorPreset,
            Action resetFlirTone,
            Action resetNukeDefaults,
            Action exportJsonReport,
            Action openTesterConsole,
            MenuAnimationSettings menuAnimation,
            TooltipSettings tooltips,
            Func<string> getAutoExposureStatus,
            Func<string> getVisionStatus,
            Action<string> recordTesterLog,
            Action replayStartup,
            Action applyDayPreset,
            Action applyNightPreset,
            Action captureDayPreset,
            Action captureNightPreset,
            Action resetFlirPresets,
            Action applyVulkanPerformanceProfile)
        {
            _config = config;
            _windowKey = windowKey;
            _log = log;
            _getAircraft = getAircraft;
            _openCrosshairEditor = openCrosshairEditor;
            _reloadPng = reloadPng;
            _profiles = profiles;
            _hotas = hotas;
            _addPodAircraft = addPodAircraft;
            _applyColorPreset = applyColorPreset;
            _resetFlirTone = resetFlirTone;
            _resetNukeDefaults = resetNukeDefaults;
            _exportJsonReport = exportJsonReport;
            _openTesterConsole = openTesterConsole;
            _menuAnimator = new WindowAnimator(
                menuAnimation,
                true);
            _tooltipController = new TooltipController(tooltips);
            _getAutoExposureStatus = getAutoExposureStatus;
            _getVisionStatus = getVisionStatus;
            _recordTesterLog = recordTesterLog;
            _replayStartup = replayStartup;
            _applyDayPreset = applyDayPreset;
            _applyNightPreset = applyNightPreset;
            _captureDayPreset = captureDayPreset;
            _captureNightPreset = captureNightPreset;
            _resetFlirPresets = resetFlirPresets;
            _applyVulkanPerformanceProfile = applyVulkanPerformanceProfile;

            RefreshEntries();
            ResolveModeEntry();
            ResolveThemeEntries();
        }

        private bool _rectLoaded;

        private void LoadWindowRect()
        {
            float maxWidth = Mathf.Max(720f, Screen.width - 20f);
            float maxHeight = Mathf.Max(520f, Screen.height - 20f);
            float defaultWidth = Mathf.Clamp(
                DefaultWindowWidth,
                Mathf.Min(MinWindowWidth, maxWidth),
                maxWidth);
            float defaultHeight = Mathf.Clamp(
                DefaultWindowHeight,
                Mathf.Min(MinWindowHeight, maxHeight),
                maxHeight);
            float defaultX = Mathf.Max(0f, (Screen.width - defaultWidth) * 0.5f);
            float defaultY = Mathf.Max(0f, (Screen.height - defaultHeight) * 0.5f);

            float savedW = PlayerPrefs.GetFloat("STA.Settings.W", -1f);
            float savedH = PlayerPrefs.GetFloat("STA.Settings.H", -1f);
            bool validSize =
                !float.IsNaN(savedW) &&
                !float.IsInfinity(savedW) &&
                !float.IsNaN(savedH) &&
                !float.IsInfinity(savedH) &&
                savedW >= MinWindowWidth &&
                savedH >= MinWindowHeight;
            float width = validSize
                ? Mathf.Clamp(savedW, MinWindowWidth, maxWidth)
                : defaultWidth;
            float height = validSize
                ? Mathf.Clamp(savedH, MinWindowHeight, maxHeight)
                : defaultHeight;

            float savedX = PlayerPrefs.GetFloat("STA.Settings.X", -1f);
            float savedY = PlayerPrefs.GetFloat("STA.Settings.Y", -1f);
            bool validPosition =
                !float.IsNaN(savedX) &&
                !float.IsInfinity(savedX) &&
                !float.IsNaN(savedY) &&
                !float.IsInfinity(savedY) &&
                savedX > 0f &&
                savedY > 0f &&
                savedX < Screen.width - 80f &&
                savedY < Screen.height - 60f;
            float x = validPosition ? savedX : defaultX;
            float y = validPosition ? savedY : defaultY;
            x = Mathf.Clamp(x, 0f, Mathf.Max(0f, Screen.width - width));
            y = Mathf.Clamp(y, 0f, Mathf.Max(0f, Screen.height - height));
            _windowRect = new Rect(x, y, width, height);
            _rectLoaded = true;
        }

        public bool IsOpen => _open;
        public bool IsAnimating =>
            _menuAnimator != null && _menuAnimator.IsAnimating;

        public void Update()
        {
            KeyboardShortcut shortcut = _windowKey.Value;
            bool rawDown = false;
            try
            {
                rawDown = shortcut.MainKey != KeyCode.None &&
                          UnityInput.Current.GetKeyDown(shortcut.MainKey);
            }
            catch
            {
            }

            bool pressed = ShortcutPressed(shortcut);
            if (rawDown || pressed)
            {
                string selectedName;
                string selectedType;
                DescribeSelectedObject(out selectedName, out selectedType);
                bool chatOpen = IsChatOpen();
                string message =
                    "key=" + shortcut +
                    " raw=" + rawDown +
                    " shortcut=" + pressed +
                    " binding=" + (_bindingShortcutEntry != null) +
                    " insideInput=" + InputFieldChecker.InsideInputField +
                    " selected='" + selectedName + "' (" + selectedType + ")" +
                    " chat=" + chatOpen +
                    " open=" + _open +
                    " cursor=" + Cursor.visible + "/" + Cursor.lockState +
                    " scene=" + SceneManager.GetActiveScene().name +
                    " result=" + (!pressed
                        ? (rawDown ? "shortcut-mismatch" : "raw-miss")
                        : (_bindingShortcutEntry != null
                            ? "capture"
                            : (_open ? "close" : "open")));
                _lastHotkeyAttempt =
                    DateTime.Now.ToString("HH:mm:ss") + " " + message;
                _log?.Invoke("Settings hotkey: " + message);
                _recordTesterLog?.Invoke("Settings hotkey: " + message);
            }

            if (pressed && _bindingShortcutEntry == null)
            {
                Toggle();
            }

            if (_open)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
            else if (_cursorSaved)
            {
                RestoreCursor();
            }

            if (_dirty && Time.unscaledTime >= _saveAt)
            {
                _dirty = false;
                _config.Save();
            }

            if (Time.unscaledTime > _statusUntil)
            {
                _status = string.Empty;
            }

            _menuAnimator?.Update(Time.unscaledDeltaTime);
            if (_closing &&
                _menuAnimator != null &&
                _menuAnimator.IsClosed)
            {
                FinalizeClose();
            }
        }

        public void Toggle()
        {
            if (_open)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void Open()
        {
            if (_open)
            {
                return;
            }

            _open = true;
            _closing = false;
            if (!_rectLoaded && Screen.width > 100 && Screen.height > 100)
            {
                LoadWindowRect();
            }

            _menuAnimator?.Open();
            _cursorSaved = true;
            _prevCursorVisible = Cursor.visible;
            _prevCursorLock = Cursor.lockState;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            ClearGameplayInputFocus();
            _guiDrawLogged = false;
            _pendingGuiFocusClear = true;
            _lastTooltip = string.Empty;
            _tooltipController?.Reset();
            RefreshEntries();
            ResolveModeEntry();
            RefreshSelectedAircraftEdit();
            string selectedName;
            string selectedType;
            DescribeSelectedObject(out selectedName, out selectedType);
            bool chatOpen = IsChatOpen();
            _log?.Invoke(
                "Settings window opened: screen=" + Screen.width + "x" +
                Screen.height + " rect=" + _windowRect +
                " insideInput=" + InputFieldChecker.InsideInputField +
                " selected='" + selectedName + "' (" + selectedType + ")" +
                " chat=" + chatOpen +
                " scene=" + SceneManager.GetActiveScene().name);
            _recordTesterLog?.Invoke(
                "Settings opened: insideInput=" +
                InputFieldChecker.InsideInputField +
                " selected='" + selectedName + "'" +
                " chat=" + chatOpen);
        }

        public void Close()
        {
            if (!_open || _closing)
            {
                return;
            }

            _bindingShortcutEntry = null;
            _openEnum = null;
            _lastTooltip = string.Empty;
            _tooltipController?.Reset();
            _hotas?.CancelCapture();
            AdvancedColorPicker.CloseHost(ColorPickerHostId);
            SaveWindowRect();
            if (_dirty)
            {
                _dirty = false;
                _config.Save();
            }

            _closing = true;
            _menuAnimator?.Close();
            if (_menuAnimator == null || _menuAnimator.IsClosed)
            {
                FinalizeClose();
            }
        }

        public void CloseImmediate()
        {
            if (!_open)
            {
                return;
            }

            _bindingShortcutEntry = null;
            _openEnum = null;
            _hotas?.CancelCapture();
            AdvancedColorPicker.CloseHost(ColorPickerHostId);
            SaveWindowRect();
            if (_dirty)
            {
                _dirty = false;
                _config.Save();
            }

            _menuAnimator?.CloseImmediate();
            FinalizeClose();
        }

        private void FinalizeClose()
        {
            if (!_open)
            {
                return;
            }

            _open = false;
            _closing = false;
            _lastTooltip = string.Empty;
            _tooltipController?.Reset();
            RestoreCursor();
        }

        public void ShowStatus(string message)
        {
            _status = message ?? string.Empty;
            _statusUntil = Time.unscaledTime + 5f;
            _statusChangedAt = Time.unscaledTime;
        }

        public void OnGUI()
        {
            if (!_open)
            {
                return;
            }

            if (!_guiDrawLogged)
            {
                _guiDrawLogged = true;
                _log?.Invoke(
                    "Settings GUI first draw: screen=" + Screen.width + "x" +
                    Screen.height + " scene=" +
                    SceneManager.GetActiveScene().name);
                _recordTesterLog?.Invoke("Settings GUI drawn.");
            }

            if (_pendingGuiFocusClear)
            {
                _pendingGuiFocusClear = false;
                GUI.FocusControl(null);
            }

            int originalDepth = GUI.depth;
            string previousGuiTooltip = GUI.tooltip;
            GUI.tooltip = string.Empty;
            _lastTooltip = string.Empty;

            EnsureStyles();
            UpdateThemeStyles();
            if (!_rectLoaded && Screen.width > 100 && Screen.height > 100)
            {
                LoadWindowRect();
            }

            StaUi.Ensure(
                _themeAccent,
                _themeText,
                _themeWindow,
                _themeField,
                _themeFontScale);
            bool interactive =
                _menuAnimator == null || _menuAnimator.IsInteractive;
            if (interactive)
            {
                HandleShortcutCapture();
                HandleResize();
            }

            float maxWidth = Mathf.Max(720f, Screen.width - 20f);
            float maxHeight = Mathf.Max(520f, Screen.height - 20f);
            _windowRect.width = Mathf.Clamp(
                _windowRect.width,
                Mathf.Min(MinWindowWidth, maxWidth),
                maxWidth);
            _windowRect.height = Mathf.Clamp(
                _windowRect.height,
                Mathf.Min(MinWindowHeight, maxHeight),
                maxHeight);
            _windowRect.x = Mathf.Clamp(_windowRect.x, 0f, Mathf.Max(0f, Screen.width - _windowRect.width));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, Mathf.Max(0f, Screen.height - _windowRect.height));

            _layoutWidth = _windowRect.width;
            _layoutHeight = _windowRect.height;

            float animationAlpha = _menuAnimator != null
                ? _menuAnimator.Alpha
                : 1f;
            Vector2 animationOffset = _menuAnimator != null
                ? _menuAnimator.Offset
                : Vector2.zero;
            float animationScale = _menuAnimator != null
                ? _menuAnimator.Scale
                : 1f;
            Rect drawRect = new Rect(
                _windowRect.x + animationOffset.x,
                _windowRect.y + animationOffset.y,
                _windowRect.width,
                _windowRect.height);

            GUI.depth = -3000;
            GUIStyle originalButton = GUI.skin.button;
            GUIStyle originalTextField = GUI.skin.textField;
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
                if (_fieldStyle != null)
                {
                    GUI.skin.textField = _fieldStyle;
                }

                if (_buttonStyle != null)
                {
                    GUI.skin.button = _buttonStyle;
                }

                result = GUILayout.Window(
                    WindowId,
                    drawRect,
                    DrawWindow,
                    "HMD FLIR Overlay - Settings (F10)",
                    _windowStyle,
                    GUILayout.Width(_layoutWidth),
                    GUILayout.Height(_layoutHeight));
            }
            finally
            {
                GUI.skin.button = originalButton;
                GUI.skin.textField = originalTextField;
                GUI.matrix = originalMatrix;
                GUI.color = originalColor;
                GUI.enabled = originalEnabled;
            }

            if (_menuAnimator != null &&
                _menuAnimator.PixelProgress < 0.999f)
            {
                WindowAnimationDraw.PixelReveal(
                    drawRect,
                    _menuAnimator.PixelProgress,
                    _menuAnimator.PixelBlockSize,
                    _menuAnimator.PixelPattern);
            }

            if (interactive)
            {
                result.width = _layoutWidth;
                result.height = _layoutHeight;
                _windowRect = result;
                DrawResizeGrip(drawRect);
                Rect gripRect = new Rect(
                    drawRect.xMax - ResizeGripSize,
                    drawRect.yMax - ResizeGripSize,
                    ResizeGripSize,
                    ResizeGripSize);
                if (!_resizing &&
                    gripRect.Contains(Event.current.mousePosition))
                {
                    _lastTooltip = ResizeGripContent.tooltip;
                }
            }

            ApplyPendingLayoutReset();
            bool tooltipBlocked =
                !interactive ||
                _closing ||
                _resizing ||
                _bindingShortcutEntry != null ||
                (_hotas != null && _hotas.IsCapturing) ||
                _openEnum != null;
            _tooltipController?.Draw(
                tooltipBlocked ? string.Empty : _lastTooltip,
                tooltipBlocked,
                animationAlpha);
            GUI.depth = originalDepth;
            GUI.tooltip = previousGuiTooltip;
        }

        private void DrawWindow(int id)
        {
            GUILayout.BeginVertical(
                GUILayout.Width(Mathf.Max(640f, _layoutWidth - 24f)),
                GUILayout.Height(Mathf.Max(440f, _layoutHeight - 24f)));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent("Close", "Close the F10 settings window (Esc also closes)."),
                    GUILayout.Width(58f)))
            {
                Close();
            }

            GUILayout.Label(
                new GUIContent(
                    "F11 = tester console (singleplayer)",
                    "F11 opens the live Master Tester Console in singleplayer only."),
                _smallStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(
                _hotas != null && _hotas.IsCapturing
                    ? "HOTAS capture: " + _hotas.CapturingLabel
                    : string.Empty,
                _smallStyle,
                GUILayout.Width(240f));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label(
                new GUIContent(
                    "Search",
                    "Filter every config entry by key or description across all tabs."),
                _labelStyle,
                GUILayout.Width(54f));
            GUI.SetNextControlName(SearchControlName);
            _search = GUILayout.TextField(
                _search ?? string.Empty,
                GUILayout.ExpandWidth(true));
            GUI.Label(
                GUILayoutUtility.GetLastRect(),
                new GUIContent(
                    string.Empty,
                    "Type to filter every config entry by key or description."),
                GUIStyle.none);
            if (GUILayout.Button(
                    new GUIContent("Clear", "Clear the search filter and return to the selected tab."),
                    GUILayout.Width(58f)))
            {
                _search = string.Empty;
            }

            GUILayout.EndHorizontal();

            DrawSeparator();

            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(182f));
            DrawTabSidebar();
            GUILayout.EndVertical();
            GUILayout.Space(8f);
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            Color previousContentColor = GUI.color;
            float contentAlpha = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(
                    (Time.unscaledTime - _tabChangedAt) / 0.12f));
            GUI.color = new Color(
                previousContentColor.r,
                previousContentColor.g,
                previousContentColor.b,
                previousContentColor.a * contentAlpha);
            _scroll = GUILayout.BeginScrollView(_scroll, false, true);

            if (!string.IsNullOrEmpty(_search))
            {
                DrawSearchResults();
            }
            else
            {
                DrawTabExtras(_tab);
                DrawEntries(GetEntriesForTab(_tab));
            }

            GUILayout.Space(8f);
            GUILayout.EndScrollView();
            GUI.color = previousContentColor;
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            Color previousStatusColor = GUI.color;
            float statusAlpha = string.IsNullOrEmpty(_status)
                ? 1f
                : Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.Clamp01(
                        (Time.unscaledTime - _statusChangedAt) / 0.18f));
            GUI.color = new Color(
                1f,
                1f,
                1f,
                previousStatusColor.a * statusAlpha);
            GUILayout.Label(
                string.IsNullOrEmpty(_status) ? "Changes apply immediately." : _status,
                _smallStyle);
            GUI.color = previousStatusColor;
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(
                    new GUIContent(
                        "Reset Layout",
                        "Restore the default window size and position."),
                    GUILayout.Width(96f)))
            {
                ResetWindowLayout();
            }

            if (GUILayout.Button(
                    new GUIContent("Save", "Write all pending configuration changes to disk now."),
                    GUILayout.Width(64f)))
            {
                _config.Save();
                ShowStatus("Settings saved.");
            }

            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            HandleEscapeClose();
            string liveTooltip = GUI.tooltip;
            _lastTooltip = string.IsNullOrEmpty(liveTooltip)
                ? string.Empty
                : liveTooltip;
        }

        private void HandleEscapeClose()
        {
            Event current = Event.current;
            if (current == null ||
                current.type != EventType.KeyDown ||
                current.keyCode != KeyCode.Escape ||
                !_open ||
                _closing)
            {
                return;
            }

            if (_menuAnimator != null && !_menuAnimator.IsInteractive)
            {
                return;
            }

            if (_bindingShortcutEntry != null ||
                (_hotas != null && _hotas.IsCapturing))
            {
                return;
            }

            if (GUI.GetNameOfFocusedControl() == SearchControlName)
            {
                return;
            }

            if (_openEnum != null)
            {
                _openEnum = null;
                current.Use();
                return;
            }

            Close();
            current.Use();
        }

        private void DrawTabSidebar()
        {
            for (int groupIndex = 0;
                 groupIndex < TabGroups.Length;
                 groupIndex++)
            {
                GUILayout.Label(
                    TabGroupNames[groupIndex],
                    StaUi.SidebarGroup);
                string[] tabs = TabGroups[groupIndex];
                for (int i = 0; i < tabs.Length; i++)
                {
                    string tab = tabs[i];
                    bool selected = _tab == tab;
                    GUIStyle style = selected
                        ? StaUi.SidebarActive
                        : StaUi.Sidebar;
                    int tabIndex;
                    GUIContent content =
                        TabIndices.TryGetValue(tab, out tabIndex) &&
                        tabIndex >= 0 &&
                        tabIndex < TabButtons.Length
                            ? TabButtons[tabIndex]
                            : new GUIContent(tab);
                    Color previousColor = GUI.color;
                    if (selected)
                    {
                        float alpha = Mathf.SmoothStep(
                            0f,
                            1f,
                            Mathf.Clamp01(
                                (Time.unscaledTime - _tabChangedAt) /
                                0.12f));
                        GUI.color = new Color(
                            1f,
                            1f,
                            1f,
                            previousColor.a * alpha);
                    }

                    if (GUILayout.Button(
                            content,
                            style,
                            GUILayout.Height(24f)))
                    {
                        SelectTab(tab);
                    }

                    GUI.color = previousColor;
                }

                GUILayout.Space(4f);
            }
        }

        private void SelectTab(string tab)
        {
            if (string.IsNullOrEmpty(tab) ||
                string.Equals(tab, _tab, StringComparison.Ordinal))
            {
                return;
            }

            _tab = tab;
            _openEnum = null;
            _scroll = Vector2.zero;
            _tabChangedAt = Time.unscaledTime;
            _lastTooltip = string.Empty;
            _tooltipController?.Reset();
            AdvancedColorPicker.CloseHost(ColorPickerHostId);
            RefreshSelectedAircraftEdit();
        }

        private static string TabTip(string tab)
        {
            int index;
            return !string.IsNullOrEmpty(tab) &&
                   TabIndices.TryGetValue(tab, out index) &&
                   index >= 0 &&
                   index < TabTips.Length
                ? TabTips[index]
                : tab;
        }

        private void DrawTabExtras(string tab)
        {
            switch (tab)
            {
                case "Home":
                    DrawHomeDashboard();
                    break;

                case "General":
                    DrawGeneralActions();
                    break;

                case "Vision":
                    DrawVisionActions();
                    break;

                case "Colors":
                    DrawColorPresetRow();
                    GUILayout.Space(5f);
                    break;

                case "Guide":
                    DrawGuide();
                    break;

                case "FLIR":
                    string autoExposureStatus = _getAutoExposureStatus != null
                        ? _getAutoExposureStatus()
                        : string.Empty;
                    if (!string.IsNullOrEmpty(autoExposureStatus))
                    {
                        GUILayout.Label(
                            "Auto Exposure: " + autoExposureStatus,
                            _smallStyle);
                    }

                    DrawFlirPresetActions();

                    GUILayout.Label(
                        "Shared WHOT/BHOT tone: auto exposure targets thermal tone before polarity, and BHOT is an exact display-space inversion (1 - WHOT) at the same exposure. " +
                        "Auto Exposure Gain and Exposure Compensation are pre-tone scene exposure trims; Manual Exposure EV drives exposure when Auto Exposure is off. " +
                        "Cloud Ground Cooling is off by default; it samples the game's cloud-shadow cookie to cool cloud-shaded ground in the shared WHOT/BHOT tone with matching AE metering, and no clouds are rendered in the feed.",
                        _smallStyle);
                    if (GUILayout.Button(
                            new GUIContent(
                                "Reset FLIR Tone",
                                "Restore FLIR tone and auto-exposure defaults (gain, contrast, gamma, black level, noise, metering, speed, deadband). Does not change Day/Night presets or colors."),
                            GUILayout.Width(180f)))
                    {
                        _resetFlirTone?.Invoke();
                        ShowStatus("FLIR tone reset.");
                    }

                    if (GUILayout.Button(
                            new GUIContent(
                                "Reset Nuke Defaults",
                                "Restore 1.5 kt threshold, 10 s duration, 15 Hz frequency, 40 dead pixels, 8 px distortion blocks, and Block style."),
                            GUILayout.Width(180f)))
                    {
                        _resetNukeDefaults?.Invoke();
                        ShowStatus("Nuke sensor defaults reset.");
                    }

                    GUILayout.Space(4f);
                    break;

                case "Startup":
                    DrawStartupActions();
                    DrawStartupProfiles();
                    break;

                case "Targets":
                    if (GUILayout.Button(new GUIContent("Open Crosshair / Contour Editor (F8)", "Open the F8 crosshair and contour editor."), GUILayout.Width(310f)))
                    {
                        OpenEditor();
                    }

                    GUILayout.Space(5f);
                    break;

                case "IR Glow":
                    GUILayout.Label(
                        "Visual-only thermal overlay. Aircraft use their real IRSource engine intensity; " +
                        "ground vehicles and ships use a synthetic heat model from speed, throttle, firing, and fire. " +
                        "Buildings never generate IR. Heat is white in White Hot and black in Black Hot. " +
                        "Units use a feathered silhouette fill; explosions contour their bright fireball core. " +
                        "The Explosions group below includes layered explosion mask tuning; those mask settings " +
                        "are dormant while Raw Explosion Passthrough is enabled. Fire Effects holds the live " +
                        "afterburner/missile plume controls; its legacy fire-mask tuning was removed. " +
                        "Live counts and render state are on F11 > IR Glow and Render/RT.",
                        _smallStyle);
                    GUILayout.Space(5f);
                    break;

                case "Zoom":
                    GUILayout.Label("Optical pod aircraft", _sectionStyle);
                    DrawAircraftPicker(
                        "pod",
                        "Add optical pod aircraft...",
                        name =>
                        {
                            _addPodAircraft?.Invoke(name);
                            ShowStatus("Added optical pod aircraft: " + name);
                        });
                    GUILayout.Space(5f);
                    DrawZoomProfiles();
                    break;

                case "Editor":
                    if (GUILayout.Button(new GUIContent("Open Crosshair / Contour Editor (F8)", "Open the F8 crosshair and contour editor."), GUILayout.Width(310f)))
                    {
                        OpenEditor();
                    }

                    if (GUILayout.Button(new GUIContent("Reload PNG marker", "Reload the configured custom PNG marker from disk."), GUILayout.Width(310f)))
                    {
                        _reloadPng?.Invoke();
                        ShowStatus("Reloaded PNG marker.");
                    }

                    GUILayout.Space(5f);
                    break;

                case "Controls":
                    DrawControlsTab();
                    break;

                case "Advanced":
                    bool testerConsoleAllowed =
                        GameManager.gameState == GameState.SinglePlayer;
                    GUILayout.Label(
                        "F10 is the primary settings UI; F11 opens the live tester console " +
                        "(singleplayer only). Internal migration flags and revisions are hidden " +
                        "from the list and remain available in the plugin .cfg file.",
                        _smallStyle);
                    if (GUILayout.Button(new GUIContent("Export JSON Report", "Write a diagnostic JSON report with config, HMD geometry, target state, AE trace, and logs."), GUILayout.Width(240f)))
                    {
                        _exportJsonReport?.Invoke();
                        ShowStatus("Exported tester JSON report.");
                    }

                    if (testerConsoleAllowed)
                    {
                        if (GUILayout.Button(new GUIContent("Open Master Tester Console (F11)", "Open the live tester console with auto-exposure, HUD, target, and log data."), GUILayout.Width(310f)))
                        {
                            _openTesterConsole?.Invoke();
                        }
                    }
                    else
                    {
                        GUILayout.Label(
                            "Master Tester Console is disabled outside singleplayer.",
                            _smallStyle);
                    }

                    GUILayout.Space(5f);
                    break;
            }
        }

        private void DrawFlirPresetActions()
        {
            GUILayout.Space(4f);
            GUILayout.Label("Day / Night presets", _sectionStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent(
                        "Apply Day",
                        "Apply the captured full-FLIR Day preset."),
                    GUILayout.Width(110f)))
            {
                _applyDayPreset?.Invoke();
                ShowStatus("Applied Day FLIR preset.");
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Apply Night",
                        "Apply the captured full-FLIR Night preset."),
                    GUILayout.Width(110f)))
            {
                _applyNightPreset?.Invoke();
                ShowStatus("Applied Night FLIR preset.");
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Capture Day",
                        "Capture the current FLIR look as the Day preset."),
                    GUILayout.Width(110f)))
            {
                _captureDayPreset?.Invoke();
                ShowStatus("Captured Day FLIR preset.");
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Capture Night",
                        "Capture the current FLIR look as the Night preset."),
                    GUILayout.Width(110f)))
            {
                _captureNightPreset?.Invoke();
                ShowStatus("Captured Night FLIR preset.");
            }

            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent(
                        "Reset Day/Night Defaults",
                        "Restore the shipped Day/Night preset defaults."),
                    GUILayout.Width(190f)))
            {
                _resetFlirPresets?.Invoke();
                ShowStatus("Reset Day/Night FLIR presets.");
            }

            GUILayout.Label(
                "Testers: tune the FLIR, then Capture Day or Night. " +
                "Bind Preset Day/Night keys in Controls.",
                _smallStyle);
            GUILayout.EndHorizontal();
        }

        private void DrawVisionActions()
        {
            GUILayout.Space(6f);
            GUILayout.Label("Vision mode", _sectionStyle);
            GUILayout.BeginHorizontal();
            DrawVisionModeButton(
                "Off",
                SeeThroughMode.Off,
                80f);
            DrawVisionModeButton(
                "FLIR",
                SeeThroughMode.FLIR,
                80f);
            DrawVisionModeButton(
                "CCTV",
                SeeThroughMode.CCTV,
                80f);
            DrawVisionModeButton(
                "Light Amp",
                SeeThroughMode.LightAmp,
                100f);
            GUILayout.EndHorizontal();

            if (_modeEntry != null)
            {
                GUILayout.Label(
                    "Current: " + ModeNames.DisplayName(_modeEntry.Value),
                    _smallStyle);
            }

            string status = _getVisionStatus != null
                ? _getVisionStatus()
                : string.Empty;
            if (!string.IsNullOrEmpty(status))
            {
                GUILayout.Label(status, _smallStyle);
            }

            GUILayout.Label(
                "CCTV is a full-color camera feed with skybox. Light Amp is full-color with skybox and auto-tunes gain, " +
                "gamma, and brightness every 1 second by default. Both use the game's current HDR lighting, shadows, and " +
                "outdoor grade. Feeds ignore color presets; HUD still follows them. Explosion scanline strength is under " +
                "IR Glow. F9 cycles modes; CCTV/Light Amp keys are under Controls.",
                _smallStyle);
            GUILayout.Space(4f);
        }

        private void DrawVisionModeButton(
            string label,
            SeeThroughMode mode,
            float width)
        {
            bool current = _modeEntry != null && _modeEntry.Value == mode;
            GUIStyle style = current && _activeButtonStyle != null
                ? _activeButtonStyle
                : _buttonStyle;
            if (GUILayout.Button(
                    label,
                    style,
                    GUILayout.Width(width)))
            {
                SetVisionModeFromUi(mode);
            }
        }

        private void DrawHomeDashboard()
        {
            GUILayout.Label("Dashboard", StaUi.Title);
            GUILayout.Label(
                "Live feed status and the settings changed most often. Every value here is also available on its full tab.",
                StaUi.Small);
            GUILayout.Space(6f);

            DrawHomeStatusCard();
            DrawHomeVisionCard();
            DrawHomeHmdCard();
            DrawHomePresetCard();
            DrawHomeLinksCard();
        }

        private void DrawHomeStatusCard()
        {
            string mode = _modeEntry != null
                ? ModeNames.DisplayName(_modeEntry.Value)
                : "--";
            int width = GetIntValue(
                "HMD Window",
                "Window Width Pixels",
                1408);
            int height = GetIntValue(
                "HMD Window",
                "Window Height Pixels",
                810);
            float resolutionScale = GetFloatValue(
                "Zoom",
                "Standard Resolution Scale",
                1f);
            bool adaptive = GetBoolValue(
                "Zoom",
                "Adaptive Resolution",
                false);
            float targetFps = GetFloatValue(
                "Zoom",
                "Adaptive Target FPS",
                50f);
            float feedRate = GetFloatValue(
                "FLIR",
                "Feed Update Rate",
                60f);
            bool autoExposure = GetBoolValue(
                "FLIR",
                "Auto Exposure",
                false);
            float deltaTime = Time.unscaledDeltaTime;
            float fps = deltaTime > 0.0001f ? 1f / deltaTime : 0f;
            Color fpsColor = fps >= 55f
                ? StaUi.Success
                : (fps >= 30f ? StaUi.Warning : StaUi.Error);

            StaUi.BeginCard(
                "Status",
                "Mode, native resolution, frame rate, feed rate, and auto exposure.");
            GUILayout.BeginHorizontal();
            StaUi.Chip(mode, StaUi.Accent, 110f);
            GUILayout.Space(4f);
            StaUi.Chip(width + " x " + height, StaUi.Accent, 130f);
            GUILayout.Space(4f);
            StaUi.Chip(fps.ToString("0") + " FPS", fpsColor, 100f);
            GUILayout.Space(4f);
            StaUi.Chip(
                "AE " + (autoExposure ? "ON" : "OFF"),
                autoExposure ? StaUi.Success : StaUi.Warning,
                90f);
            GUILayout.EndHorizontal();

            StaUi.Row("Mode", mode);
            StaUi.Row("Native resolution", width + " x " + height);
            StaUi.Row(
                "Resolution scale",
                resolutionScale.ToString("0.00") + "x  " +
                (adaptive
                    ? "adaptive to " + targetFps.ToString("0") + " FPS"
                    : "manual"));
            StaUi.Row("Frame rate", fps.ToString("0.0") + " FPS");
            StaUi.Row("Feed update", feedRate.ToString("0") + " Hz");
            StaUi.Row("Auto exposure", autoExposure ? "On" : "Off");

            string autoExposureStatus = _getAutoExposureStatus != null
                ? _getAutoExposureStatus()
                : string.Empty;
            if (!string.IsNullOrEmpty(autoExposureStatus))
            {
                GUILayout.Label(
                    TrimStatus(autoExposureStatus, 180),
                    _smallWrapStyle);
            }

            string visionStatus = _getVisionStatus != null
                ? _getVisionStatus()
                : string.Empty;
            if (!string.IsNullOrEmpty(visionStatus) &&
                !string.Equals(
                    visionStatus,
                    autoExposureStatus,
                    StringComparison.Ordinal))
            {
                GUILayout.Label(
                    TrimStatus(visionStatus, 180),
                    _smallWrapStyle);
            }

            StaUi.EndCard();
        }

        private void DrawHomeVisionCard()
        {
            StaUi.BeginCard(
                "Vision",
                "Feed mode and the sensor/overlay switches used in flight.");
            GUILayout.Label("Mode", StaUi.Small);
            GUILayout.BeginHorizontal();
            DrawVisionModeButton("Off", SeeThroughMode.Off, 76f);
            DrawVisionModeButton("FLIR", SeeThroughMode.FLIR, 76f);
            DrawVisionModeButton("CCTV", SeeThroughMode.CCTV, 76f);
            DrawVisionModeButton("Light Amp", SeeThroughMode.LightAmp, 96f);
            GUILayout.EndHorizontal();

            DrawHomePolarityRow();
            DrawHomeEntry("FLIR", "Auto Exposure");
            DrawHomeEntry("Targets", "Target Outlines");
            DrawHomeEntry("IR Glow", "Enable IR Glow");
            GUILayout.Space(3f);
            GUILayout.BeginHorizontal();
            DrawTabJumpButton("Vision tab", "Vision");
            DrawTabJumpButton("FLIR tab", "FLIR");
            DrawTabJumpButton("Targets tab", "Targets");
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            StaUi.EndCard();
        }

        private void DrawHomeHmdCard()
        {
            StaUi.BeginCard(
                "HMD display",
                "Overall feed/HMD opacity, frame visibility, and frame color.");
            DrawHomeEntry("HMD Frame", "HMD Opacity");
            DrawHomeEntry("HMD Frame", "Show HMD Frame");
            DrawHomeEntry("HMD Frame", "HMD Frame Color");
            DrawHomeEntry("Colors", "HMD Color Master");
            GUILayout.Space(3f);
            GUILayout.BeginHorizontal();
            DrawTabJumpButton("HMD tab", "HMD");
            DrawTabJumpButton("Colors tab", "Colors");
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            StaUi.EndCard();
        }

        private void DrawHomePresetCard()
        {
            ColorPreset current = _colorPresetEntry != null
                ? _colorPresetEntry.Value
                : ColorPreset.Custom;

            StaUi.BeginCard(
                "Color preset and Day/Night",
                "Presets recolor the HUD and this window; Day/Night applies the captured FLIR look.");
            DrawPresetGrid(PrimaryColorPresets, current, 3);
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent(
                        "Apply Day",
                        "Apply the captured full-FLIR Day preset."),
                    GUILayout.Width(110f)))
            {
                _applyDayPreset?.Invoke();
                ShowStatus("Applied Day FLIR preset.");
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Apply Night",
                        "Apply the captured full-FLIR Night preset."),
                    GUILayout.Width(110f)))
            {
                _applyNightPreset?.Invoke();
                ShowStatus("Applied Night FLIR preset.");
            }

            DrawTabJumpButton("Day/Night presets", "FLIR");
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            StaUi.EndCard();
        }

        private void DrawHomeLinksCard()
        {
            StaUi.BeginCard(
                "Jump to",
                "Open the full tab for every remaining setting.");
            GUILayout.BeginHorizontal();
            DrawTabJumpButton("General", "General");
            DrawTabJumpButton("Startup", "Startup");
            DrawTabJumpButton("IR Glow", "IR Glow");
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawTabJumpButton("Zoom", "Zoom");
            DrawTabJumpButton("Controls", "Controls");
            DrawTabJumpButton("Editor", "Editor");
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawTabJumpButton("Advanced", "Advanced");
            DrawTabJumpButton("Guide", "Guide");
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            StaUi.EndCard();
        }

        private void DrawHomeEntry(string section, string key)
        {
            ConfigEntryBase entry = FindEntryBase(section, key);
            if (entry != null)
            {
                DrawEntry(entry);
            }
        }

        private void DrawHomePolarityRow()
        {
            ConfigEntryBase entry = FindEntryBase(
                "FLIR",
                "FLIR Polarity");
            if (entry == null)
            {
                return;
            }

            FlirPolarity current = entry.BoxedValue is FlirPolarity polarity
                ? polarity
                : FlirPolarity.WhiteHot;
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(
                GetEntryLabel(entry),
                _labelStyle,
                GUILayout.Width(LabelWidth));
            DrawSegmentButton(
                "White Hot",
                current == FlirPolarity.WhiteHot,
                delegate
                {
                    SetEntryValue(entry, FlirPolarity.WhiteHot);
                },
                96f);
            DrawSegmentButton(
                "Black Hot",
                current == FlirPolarity.BlackHot,
                delegate
                {
                    SetEntryValue(entry, FlirPolarity.BlackHot);
                },
                96f);
            DrawResetButton(entry);
            GUILayout.EndHorizontal();
        }

        private void DrawSegmentButton(
            string label,
            bool active,
            Action onClick,
            float width)
        {
            GUIStyle style = active && _activeButtonStyle != null
                ? _activeButtonStyle
                : _buttonStyle;
            if (GUILayout.Button(label, style, GUILayout.Width(width)))
            {
                onClick?.Invoke();
            }
        }

        private void DrawTabJumpButton(string label, string tab)
        {
            if (GUILayout.Button(
                    new GUIContent(
                        label,
                        "Open the " + tab + " tab."),
                    GUILayout.Width(150f)))
            {
                SelectTab(tab);
            }
        }

        private ConfigEntryBase FindEntryBase(string section, string key)
        {
            string lookup = LookupKey(section, key);
            ConfigEntryBase entry;
            return _entryLookup.TryGetValue(lookup, out entry)
                ? entry
                : null;
        }

        private int GetIntValue(string section, string key, int fallback)
        {
            ConfigEntryBase entry = FindEntryBase(section, key);
            return entry != null && entry.BoxedValue is int value
                ? value
                : fallback;
        }

        private float GetFloatValue(
            string section,
            string key,
            float fallback)
        {
            ConfigEntryBase entry = FindEntryBase(section, key);
            return entry != null && entry.BoxedValue is float value
                ? value
                : fallback;
        }

        private bool GetBoolValue(string section, string key, bool fallback)
        {
            ConfigEntryBase entry = FindEntryBase(section, key);
            return entry != null && entry.BoxedValue is bool value
                ? value
                : fallback;
        }

        private static string TrimStatus(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            string trimmed = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
            return trimmed.Length > maxLength
                ? trimmed.Substring(0, maxLength - 3) + "..."
                : trimmed;
        }

        private void DrawGeneralActions()
        {
            GUILayout.Space(6f);
            GUILayout.Label("Presets and reset", _sectionStyle);

#if STA_VULKAN
            string performanceTip =
                "Apply the Vulkan heavy performance profile: Low clarity, 1280x736 feed, " +
                "adaptive 60 FPS down to 0.35 scale, 30 Hz feed updates, noise/blur off, " +
                "8 Hz outlines, 3 Hz contours, reduced target caps and IR sources, " +
                "silhouette fill off, and instant startup.";
#else
            string performanceTip =
                "Apply a performance-first preset: lower feed resolution, adaptive resolution at 50 FPS, " +
                "no noise, reduced target/contour rates, lower contour mask resolution, and reduced IR glow sources.";
#endif

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent(
                        "Apply Performance Profile",
                        performanceTip),
                    GUILayout.Width(250f)))
            {
                ApplyPerformanceProfile();
            }

            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.72f, 0.24f, 0.18f);
            if (GUILayout.Button(
                    new GUIContent(
                        "Reset All Settings to Defaults",
                        "Reset every setting except keyboard shortcuts, HOTAS bindings, window position/size, and crosshair preset files."),
                    GUILayout.Width(280f)))
            {
                _confirmResetAll = true;
            }

            GUI.backgroundColor = previous;
            GUILayout.EndHorizontal();

            if (_confirmResetAll)
            {
                GUILayout.BeginVertical(StaUi.CardBox);
                GUILayout.Label(
                    "Reset all settings to defaults?",
                    _sectionStyle);
                GUILayout.Label(
                    "This resets colors, HMD layout, FLIR tone/auto exposure, targets, contours, zoom, startup, menu animations, tooltips, crosshair editor config, and aircraft overrides. " +
                    "Keyboard shortcuts and HOTAS bindings are preserved. F10/F8 window position and size are preserved. Crosshair preset files are not deleted. " +
                    "If FLIR is active, resetting Mode to Off will close the feed.",
                    _smallStyle);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(
                        new GUIContent(
                            "Reset Everything Else",
                            "Apply the reset now."),
                        GUILayout.Width(200f)))
                {
                    ResetAllSettingsToDefaults();
                }

                if (GUILayout.Button(
                        new GUIContent(
                            "Cancel",
                            "Leave all settings unchanged."),
                        GUILayout.Width(100f)))
                {
                    _confirmResetAll = false;
                }

                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }

            GUILayout.Space(6f);
        }

        private void ApplyPerformanceProfile()
        {
#if STA_VULKAN
            if (_applyVulkanPerformanceProfile != null)
            {
                _applyVulkanPerformanceProfile();
                _dirty = false;
                ShowStatus(
                    "Vulkan heavy performance profile applied. Feed updates at 30 Hz.");
                return;
            }
#endif

            SetConfigValue(
                "Zoom",
                "Standard Clarity",
                StandardClarityPreset.Medium);
            SetConfigValue("HMD Window", "Window Width Pixels", 1280);
            SetConfigValue("HMD Window", "Window Height Pixels", 736);
            SetConfigValue("Zoom", "Standard Resolution Scale", 0.55f);
            SetConfigValue("Zoom", "Optical Pod Resolution Scale", 0.8f);
            SetConfigValue("Zoom", "Adaptive Resolution", true);
            SetConfigValue("Zoom", "Adaptive Target FPS", 50f);
            SetConfigValue("Zoom", "Adaptive Minimum Scale", 0.5f);
            SetConfigValue("Zoom", "Adaptive Adjust Interval", 2f);
            SetConfigValue("Zoom", "Adaptive Step", 0.05f);
            SetConfigValue("FLIR", "FLIR Noise", 0f);
            SetConfigValue("FLIR", "FLIR Scanlines", 0f);
            SetConfigValue("FLIR", "Noise Reduction", 0f);
            SetConfigValue("FLIR", "Auto Exposure Update Rate", 0.5f);
            SetConfigValue("FLIR", "Contour Mask Update Rate", 5f);
            SetConfigValue("FLIR", "Target Outline Update Rate", 10f);
            SetConfigValue("Targets", "Target Max Count", 16);
            SetConfigValue("Targets", "Max Contour Targets", 16);
            SetConfigValue("Targets", "Target Contour Resolution Scale", 0.5f);
            SetConfigValue("IR Glow", "Max IR Sources", 8);
            SetConfigValue("IR Glow", "IR Update Rate", 5f);
            SetConfigValue("IR Glow", "Ground Body Glow", 0.4f);
            SetConfigValue("IR Glow", "Ship Body Glow", 0.6f);
            _config.Save();
            _dirty = false;
            ShowStatus(
                "Performance profile applied. Adapting to 50 FPS; tune the manual scale if needed.");
            _recordTesterLog?.Invoke(
                "Applied performance profile (Medium clarity, adaptive 50 FPS, reduced IR glow).");
        }

        private void ResetAllSettingsToDefaults()
        {
            int resetCount = 0;
            int skippedCount = 0;
            try
            {
                ConfigEntryBase[] entries = ConfigEntryUtil.GetAllEntries(_config);
                for (int i = 0; i < entries.Length; i++)
                {
                    ConfigEntryBase entry = entries[i];
                    if (ShouldSkipReset(entry))
                    {
                        continue;
                    }

                    object defaultValue = entry.DefaultValue;
                    if (defaultValue == null &&
                        entry.SettingType == typeof(string))
                    {
                        defaultValue = string.Empty;
                    }

                    if (defaultValue == null)
                    {
                        skippedCount++;
                        _recordTesterLog?.Invoke(
                            "Reset skipped (no default): " +
                            entry.Definition.Section + "/" +
                            entry.Definition.Key);
                        continue;
                    }

                    try
                    {
                        entry.BoxedValue = defaultValue;
                        resetCount++;
                    }
                    catch (Exception exception)
                    {
                        skippedCount++;
                        _recordTesterLog?.Invoke(
                            "Reset skipped: " +
                            entry.Definition.Section + "/" +
                            entry.Definition.Key + " (" +
                            exception.Message + ")");
                    }
                }

                _config.Save();
                _dirty = false;
                _confirmResetAll = false;
                _showAllColorPresets = false;
                ShowStatus(
                    "Reset " + resetCount +
                    " settings to defaults. Keyboard/HOTAS bindings kept." +
                    (skippedCount > 0
                        ? " Skipped " + skippedCount + " entries (see log)."
                        : string.Empty));
                _recordTesterLog?.Invoke(
                    "Reset all settings to defaults; keyboard/HOTAS bindings preserved. " +
                    "reset=" + resetCount + " skipped=" + skippedCount);
            }
            catch (Exception exception)
            {
                ShowStatus("Reset failed: " + exception.Message);
                _recordTesterLog?.Invoke(
                    "Reset all settings failed: " + exception.Message);
            }
        }

        private static bool ShouldSkipReset(ConfigEntryBase entry)
        {
            if (entry == null)
            {
                return true;
            }

            if (entry.SettingType == typeof(KeyboardShortcut))
            {
                return true;
            }

            if (string.Equals(
                    entry.Definition.Section,
                    "HOTAS",
                    StringComparison.Ordinal))
            {
                return true;
            }

            if (IsInternalSetting(entry))
            {
                return true;
            }

            string section = entry.Definition.Section ?? string.Empty;
            string key = entry.Definition.Key ?? string.Empty;
            return string.Equals(section, "Advanced", StringComparison.Ordinal) &&
                   !string.Equals(
                       key,
                       "Show Performance Stats",
                       StringComparison.OrdinalIgnoreCase) &&
                   !string.Equals(
                       key,
                       "Cockpit Display Name Filters",
                       StringComparison.OrdinalIgnoreCase);
        }

        private void SetConfigValue<T>(string section, string key, T value)
        {
            ConfigEntry<T> entry = FindEntry<T>(section, key);
            if (entry != null &&
                !EqualityComparer<T>.Default.Equals(entry.Value, value))
            {
                entry.Value = value;
            }
        }

        private void DrawStartupActions()
        {
            GUILayout.Space(6f);
            GUILayout.Label("Startup preview", _sectionStyle);
            if (GUILayout.Button(
                    new GUIContent(
                        "Replay Startup Now",
                        "Replay the selected startup effect on the active FLIR feed. If FLIR is off, it plays on the next FLIR entry."),
                    GUILayout.Width(220f)))
            {
                _replayStartup?.Invoke();
                ShowStatus("Startup effect replay requested.");
            }

            GUILayout.Label(
                "Use Replay Startup Now to preview duration, curve, pixel scale, and the new reveal styles without restarting the game. " +
                "HMD Boot controls the game-tied startup animation (Physical3D loading screen at first throttle).",
                _smallStyle);

            if (GUILayout.Button(
                    new GUIContent(
                        "Reset HMD Visuals",
                        "Restore the Game HMD fit, inset white frame, subtle glow, and boot defaults without touching colors or FLIR tone."),
                    GUILayout.Width(220f)))
            {
                ResetHmdVisualDefaults();
            }

            GUILayout.Space(4f);
        }

        private void ResetHmdVisualDefaults()
        {
            SetConfigValue("HMD Frame", "HMD Fit Mode", HmdFitMode.FitGameHmd);
            SetConfigValue("HMD Window", "HMD Horizontal FOV", 37.5f);
            SetConfigValue("HMD Window", "HMD Vertical FOV", 22.1f);
            SetConfigValue("HMD Window", "Lock HMD Aspect", true);
            SetConfigValue("HMD Frame", "HMD Safe Width Fraction", 0.3270f);
            SetConfigValue("HMD Frame", "HMD Safe Height Fraction", 0.4454f);
            SetConfigValue("HMD Frame", "HMD Fit Margin", 0.03f);
            SetConfigValue("HMD Frame", "Show HMD Frame", true);
            SetConfigValue("HMD Frame", "HMD Frame Style", HmdFrameStyle.InsetSingle);
            SetConfigValue("HMD Frame", "Frame Brightness", 1f);
            SetConfigValue("HMD Frame", "Glow Brightness", 0.5f);
            SetConfigValue("HMD Frame", "Border Width", 0.0024f);
            SetConfigValue("HMD Frame", "Glow Width", 0.008f);
            SetConfigValue("HMD Frame", "Shadow Width", 0f);
            SetConfigValue("HMD Frame", "Shadow Opacity", 0f);
            SetConfigValue("HMD Frame", "Frame Follows HMD Opacity", true);
            SetConfigValue("HMD Window", "Corner Radius", 0.045f);
            SetConfigValue("HMD Window", "Edge Feather", 0.002f);
            SetConfigValue("HMD Frame", "Symbology Glow", true);
            SetConfigValue("HMD Frame", "Symbology Glow Intensity", 0.2f);
            SetConfigValue("HMD Frame", "Symbology Glow Radius", 3f);
            SetConfigValue("HMD Frame", "Symbology Glow Power", 1f);
            SetConfigValue("HMD Boot", "Use Game HMD Boot", true);
            SetConfigValue(
                "HMD Boot",
                "Fallback Boot",
                HmdBootFallback.LegacyStartup);
            _config.Save();
            _dirty = false;
            ShowStatus("HMD visuals reset to Game HMD defaults.");
        }

        private void DrawColorPresetRow()
        {
            GUILayout.Label("Color preset", _sectionStyle);
            ColorPreset current = _colorPresetEntry != null
                ? _colorPresetEntry.Value
                : ColorPreset.Custom;
            bool currentIsPrimary =
                Array.IndexOf(PrimaryColorPresets, current) >= 0;

            if (!currentIsPrimary && !_showAllColorPresets)
            {
                _presetBuffer.Clear();
                _presetBuffer.AddRange(PrimaryColorPresets);
                _presetBuffer.Add(current);
                DrawPresetGrid(_presetBuffer, current, 3);
            }
            else
            {
                DrawPresetGrid(PrimaryColorPresets, current, 3);
            }

            _showAllColorPresets = GUILayout.Toggle(
                _showAllColorPresets,
                new GUIContent(
                    "More presets",
                    "Show the full legacy palette list, including Cyan, Amber, Magenta, Violet, Lime, Ice, Gold, Teal, Rose, and Monochrome."));
            if (_showAllColorPresets)
            {
                DrawPresetGrid(ExtraColorPresets, current, 3);
            }

            GUILayout.Label(
                "Primary presets: Green, Blue, Orange, White, and Red. " +
                "More presets keeps the legacy palettes available. " +
                "Color presets also recolor the F10 settings accent, text, sliders, and window. " +
                "Manual color changes switch the preset to Custom.",
                _smallStyle);
        }

        private void DrawPresetGrid(
            IList<ColorPreset> presets,
            ColorPreset current,
            int columns)
        {
            for (int i = 0; i < presets.Count; i += columns)
            {
                GUILayout.BeginHorizontal();
                for (int j = 0; j < columns && i + j < presets.Count; j++)
                {
                    ColorPreset preset = presets[i + j];
                    Color swatch = preset == ColorPreset.Custom
                        ? new Color(0.45f, 0.45f, 0.45f)
                        : ColorPresets.Swatch(preset);
                    DrawPresetButton(
                        preset,
                        EnumDisplayName(typeof(ColorPreset), preset),
                        swatch,
                        current);
                }

                GUILayout.EndHorizontal();
            }
        }

        private void DrawPresetButton(
            ColorPreset preset,
            string label,
            Color color,
            ColorPreset current)
        {
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = color;
            string text = current == preset ? label + " *" : label;
            string tip = preset == ColorPreset.Custom
                ? "Keep the individually configured colors without applying a preset palette."
                : "Apply the " + label + " palette to FLIR, frame, targets, contour, zoom HUD, and the F10 theme.";
            if (GUILayout.Button(
                    new GUIContent(text, tip),
                    _swatchButtonStyle,
                    GUILayout.Width(92f)))
            {
                if (_colorPresetEntry != null && _colorPresetEntry.Value != preset)
                {
                    _colorPresetEntry.Value = preset;
                }
                else
                {
                    _applyColorPreset?.Invoke(preset);
                }
            }

            GUI.backgroundColor = previous;
        }

        private void DrawGuide()
        {
            GUILayout.Label(
                "HMD FLIR Overlay " +
                SeeThroughAirframePlugin.BuildLabel +
                " - Feature Guide",
                _sectionStyle);
            GUILayout.Label(
                "F10 is the primary settings UI. F11 opens the live tester console, and " +
                "F8 opens the crosshair editor. Use Search in F10 to find any setting " +
                "by name or description.",
                _guideStyle,
                GUILayout.Width(Mathf.Max(500f, _layoutWidth - 70f)));

            DrawTesterGuide();

            DrawGuideSection(
                "Quick start",
                "1. Press F9 to cycle Off, FLIR, CCTV, and Light Amp.\n" +
                "2. Press F10 to open this window; the Home dashboard shows live status and the most-used controls.\n" +
                "3. For FLIR, enable Auto Exposure and tune the Brightness Target for the image you want.\n" +
                "4. Tune FLIR Intensity, Gain, Contrast, Brightness, Gamma, and Black Level for the look you want.\n" +
                "5. Use Auto Exposure Gain and Exposure Compensation as pre-tone exposure trims; Manual Exposure EV is used when Auto Exposure is off.\n" +
                "6. Bind actions in the Controls tab; CCTV and Light Amp have direct keys there.\n" +
                "7. Press F8 for the crosshair/contour editor; F7 reloads the configured PNG marker.\n" +
                "8. Press F11 for the Master Tester Console; F10 > Advanced exports the JSON report.");

            DrawGuideSection(
                "F10 window controls",
                "The F10 window opens with the configured Menu Animation. While it opens, input is " +
                "ignored; after it finishes, all controls are live. Closing keeps the window visible " +
                "until the close animation finishes, then restores the cursor and game input. Press Esc " +
                "to close the window unless a key/HOTAS binding or the search field is capturing input.\n\n" +
                "Top row: Close closes the window; the HOTAS label shows the active capture " +
                "and times out after eight seconds.\n\n" +
                "Search filters every config entry by key or description across all tabs. Clear " +
                "empties the filter and returns to the last tab. The sidebar groups every tab into " +
                "Start, Display, World, Input, and System; Home, General, Vision, FLIR, Startup, Colors, HMD, " +
                "Targets, IR Glow, Zoom, Controls, Editor, Advanced, and Guide remain available. Internal " +
                "migration flags are hidden from the list and preserved by Reset All. " +
                "Save writes all pending values immediately; changes otherwise auto-save shortly after " +
                "you edit them. Reset Layout restores the default window size and position, and the " +
                "bottom-right grip resizes the window. The status line at the bottom shows save/export results.\n\n" +
                "Config rows are generated from every config entry: checkboxes for booleans, text " +
                "fields for strings, sliders or numeric fields for ranges, enum chips for choices, " +
                "color rows that open the shared color picker, and key-capture buttons for shortcuts. " +
                "Hover any row or button for the follow-cursor tooltip.");

            DrawGuideSection(
                "Home dashboard",
                "Home is the first tab. The status card shows the active vision mode, native feed " +
                "resolution, current frame rate, feed update rate, resolution scale, and auto exposure " +
                "state. The Vision card has the Off/FLIR/CCTV/Light Amp mode buttons, FLIR White Hot/Black " +
                "Hot buttons, Auto Exposure, Target Outlines, and IR Glow switches. The HMD card has " +
                "HMD Opacity, Show HMD Frame, and the HMD frame color picker. The Color preset card applies " +
                "a palette and includes Apply Day/Apply Night. The Jump To card links to every remaining " +
                "tab, so no setting is Home-only.");

            DrawGuideSection(
                "General and keybinds",
                "Mode selects Off, FLIR, CCTV, or Light Amp. The Controls tab merges every keyboard shortcut and HOTAS " +
                "binding into one row per action. Toggle actions fire once per press; zoom actions stay " +
                "held. Settings changes apply immediately and are saved after a short delay. Notifications " +
                "can be disabled without affecting the HUD.\n\n" +
                "The General tab has two recovery buttons. Apply Performance Profile sets Medium " +
                "clarity, a 0.55 base feed scale, adaptive resolution at 50 FPS, no noise/scanlines, 10 Hz " +
                "FLIR target outline updates, 5 Hz contour updates, a 16 target cap, and a 0.5 contour mask " +
                "scale. Reset All Settings to Defaults resets every user setting except keyboard shortcuts, " +
                "HOTAS bindings, window position/size, internal migration flags, and crosshair preset files. " +
                "Reset logs a tester event and immediately saves the defaults.");

            DrawGuideSection(
                "Reset and performance profile",
                "Reset All Settings to Defaults is destructive but debuggable: it restores every config " +
                "entry to its BepInEx default, skips internal migration flags, preserves keyboard shortcuts " +
                "and HOTAS bindings, and leaves the F10/F8 window layout untouched. Crosshair preset files " +
                "are not deleted; use F8's Reset Default for the marker preset. The reset appears in the " +
                "tester log and the status line reports how many entries were reset.\n\n" +
                "Apply Performance Profile is non-destructive and only changes performance-related values. " +
                "Use it when diagnosing frame time or when a tester needs a known fast baseline.");

            DrawGuideSection(
                "FLIR quality and auto exposure",
                "FLIR Polarity switches WhiteHot/BlackHot. FLIR Intensity scales the palette; Gain, " +
                "Contrast, Brightness, and Gamma shape the luminance response; Black Level controls the " +
                "darkest palette value. Noise and Scanlines add sensor character. Noise Reduction adds " +
                "spatial smoothing.\n\n" +
                "Auto Exposure meters the actual FLIR feed from a linear float copy and targets the shared " +
                "WHOT-domain thermal tone before polarity. BHOT is the exact display inversion (1 - WHOT) at the same exposure. " +
                "The FLIR sky is black, so feed metering ignores the darkest samples using Black Sky Trim. " +
                "Full Frame, Center 50%, and Spot 25% select strict metering regions. Ambient is a fallback lighting estimate.\n\n" +
                "Auto Exposure Gain and Exposure Compensation are scene exposure multipliers/EV trims applied before the shared tone curve. " +
                "Manual Exposure EV replaces the auto EV solver when Auto Exposure is off. " +
                "The FLIR Gain/Contrast/Gamma/Black Level controls shape one shared WHOT/BHOT tone curve; auto exposure normalizes average tone around them.\n\n" +
                "Auto Exposure Debug (FLIR mode) shows the meter thumbnail, the active region outline, raw and final " +
                "brightness, trim, sample count, polarity, EV, and manual gain. Use it to verify that the " +
                "metering region and black-sky trim are working. Feed metering holds the last EV while a fresh " +
                "readback is pending and only pushes the EV once fresh samples arrive; the ambient estimate is " +
                "used only when Metering is explicitly set to Ambient. Reset FLIR Tone restores the factory FLIR " +
                "tone and auto-exposure defaults (including metering, speed, and deadband); it does not change " +
                "colors, HMD opacity, or the Day/Night preset snapshots.\n\n" +
                "Auto Exposure Black Sky Mode adds Trim, Include, and PolarityAware. Trim excludes dark " +
                "sky samples; Include keeps them; PolarityAware is a legacy alias for Trim. Metering is polarity-independent " +
                "and targets the shared WHOT-domain thermal tone. The AE trace records raw/trimmed luma, pre/post-display signal, " +
                "target, EV, gains, exposure, samples, and mode.\n\n" +
                "Cloud Ground Cooling (off by default) makes cloud-shaded ground colder than sunlit ground in FLIR WHOT/BHOT. " +
                "It reconstructs ground world position from the FLIR depth buffer and samples the game main-light cloud-shadow cookie; " +
                "the feed camera never renders volumetric clouds or extra cloud passes. Cloud shading is applied once in the shared " +
                "WHOT-domain thermal tone (dark in WHOT, bright in BHOT) and mirrored in the FLIR auto-exposure meter so metering stays " +
                "matched. Cloud Ground Cold Strength scales the effect; 0 disables it. Day/Night presets and Reset FLIR Tone do not " +
                "change these controls.");

            DrawGuideSection(
                "Startup",
                "Startup Effect controls how the feed appears when FLIR is enabled: Fade, PixelStart, " +
                "FadeAndPixel, Flicker, Scanline, Iris, Wipe, Glitch, CRT, Blinds, Static, RadialSweep, " +
                "Hologram, FlickerPixel, BlindsStatic, ScanlinePixel, or Instant. " +
                "New installs default to FadeAndPixel (Fade + PixelStart). PixelStart begins with a fully " +
                "opaque, heavily pixelated feed and resolves to full resolution; FadeAndPixel adds the opacity " +
                "fade. Duration and Delay control timing; Startup Curve selects Linear, Smooth, EaseIn, EaseOut, " +
                "Exponential, EaseInOut, Bounce, or Elastic. Startup Pixel Scale and Softness control the initial " +
                "digital grid; lower Pixel Scale values start with larger blocks. Opacity Fade and Minimum Opacity " +
                "apply to FadeAndPixel and the other fading effects, not pure PixelStart. Flicker Intensity/Rate " +
                "set the flicker look.\n\n" +
                "The reveal effects share Startup Direction and Startup Reveal Softness. Scanline adds a moving " +
                "beam; Wipe is a soft directional reveal; Iris reveals from the Iris Center X/Y; Glitch uses " +
                "Glitch Intensity/Frequency; CRT uses CRT Beam Height/Brightness; Blinds uses Startup Band Count; " +
                "Static uses a random pixel resolve. RadialSweep sweeps an angle around the Iris Center. " +
                "FlickerPixel combines sensor flicker with the pixel grid, BlindsStatic combines banded blinds " +
                "with static noise, and ScanlinePixel combines the scanline reveal with the pixel grid. " +
                "MosaicDissolve, SpiralReveal, ScanSweep, and BlockWipe were removed; existing configs migrate " +
                "to BlindsStatic, FadeAndPixel, ScanlinePixel, and FadeAndPixel. Startup Line Thickness/Brightness " +
                "control the Scanline, Iris ring, and CRT beam glow. Replay Startup Now previews the selected effect " +
                "on the active feed; if FLIR is off, it runs on the next entry. Replay Mode controls whether the " +
                "effect plays on every FLIR entry or only the first entry per aircraft. Startup State forces Off, " +
                "FLIR, or the saved state at load.\n\n" +
                "Per-aircraft overrides use a loaded aircraft name and override the effect, duration, pixel scale, " +
                "and curve. Select an aircraft in the Startup tab and add/update the override. The new reveal style " +
                "parameters remain global.\n\n" +
                "Menu Animation controls F10 and F8 opening/closing independently: Instant, Fade, FadeAndPixel, " +
                "Slide, Scale, or Flicker. Open/close duration, delay, curve, fade start, slide distance/direction, " +
                "scale start, pixel block size/pattern, and flicker intensity/rate are configurable. Menus default " +
                "to Fade. Input is disabled until opening finishes, and closing keeps the window visible until the " +
                "animation ends.");

            DrawGuideSection(
                "Hover tooltips",
                "Hover a config row or supported control to show a follow-cursor explanation after the configured " +
                "delay. Tooltips show the feature name, description, current value, default, range/options, and " +
                "button action. Delay, cursor offset, maximum width, font size, and background opacity are configurable " +
                "under Hover Tooltip. Tooltips hide during key/HOTAS capture, dragging, resizing, and modal overlap, " +
                "and stay inside the screen.");

            DrawGuideSection(
                "Colors and UI theme",
                "Color Preset applies a complete HUD palette (FLIR, frame, targets, contour, zoom HUD) " +
                "and the F10 settings theme. Primary presets are Custom, Green, Blue, Orange, White, and Red. " +
                "More presets reveals the legacy palettes: Cyan, Amber, Magenta, Violet, Lime, Ice, Gold, Teal, " +
                "Rose, and Monochrome. The Home dashboard and the Colors tab both apply primary presets. The " +
                "Colors tab contains individual FLIR, HMD, target, contour, zoom HUD, and UI colors. " +
                "Each color row opens the shared picker: swatch, hex, saturation/value and hue/alpha strips, " +
                "RGBA fields, fixed and recent swatches, undo/redo, and revert/reset. Manual color changes " +
                "switch the preset to Custom. The Reset Colors key restores the default green palette without restarting.");

            DrawGuideSection(
                "HMD frame, window, and cockpit overlay",
                "HMD Opacity fades the whole head-mounted display: feed, frame, target markers, contour, " +
                "and zoom HUD. Frame Follows HMD Opacity is on by default so the frame, glow, and shadow fade " +
                "with the feed; turn it off to keep the frame at its own brightness. Lower the opacity to see " +
                "cockpit geometry and MFDs through the display. " +
                "Show HMD Frame draws the rounded frame and glow. Frame Color (including alpha), Brightness, " +
                "Glow Brightness, Opacity, Border Width, Glow Width, Shadow Width, and Shadow Opacity control the appearance.\n\n" +
                "The HMD is a fixed-resolution image projected at a fixed angular size onto the visor. " +
                "HMD Horizontal FOV and HMD Vertical FOV define that angular size; Lock HMD Aspect keeps them " +
                "matched to the native image. Window Width/Height Pixels are the native render resolution and " +
                "control sharpness, not size. Window offsets are native projection offsets that scale with the HMD.\n\n" +
                "Vanilla FOV is the pilot's view FOV. It changes how much of the projection is visible: a narrower " +
                "vanilla FOV magnifies the HMD, and when it exceeds the screen you see only the central crop. " +
                "The image is never resized to fit, so frame edges go offscreen and pixels magnify at extreme zoom. " +
                "At 1x FLIR, the visible image remains 1:1 with the world because the sensor FOV matches the HMD FOV. " +
                "The 2.0 migration preserves the old pixel window's look at the default FOV.\n\n" +
                "Cockpit Overlay is fixed to FullOverlay; the old alternative overlay " +
                "modes were removed. Feed Plane Distance controls the cockpit feed plane. " +
                "Own weapons, stores and pylons are protected from own-aircraft isolation and stay visible in FLIR. " +
                "The game's Physical3D HUD is left at its native positions and is never moved, masked, or cropped by the mod.");

            DrawGuideSection(
                "Targets and contours",
                "Target Outlines draws known hostile brackets. Target Marking Mode selects All Enemy " +
                "Categories, Enemy Aircraft/Ground/Ships (no buildings), or Explicit Targets Only. Enemy " +
                "Aircraft, Ground Vehicles, Ships, and Buildings enable individual categories. Neutral and " +
                "Unknown targets are off by default. Line of sight is always required, so markers occluded by terrain " +
                "or objects; Viewport Margin expands the edge test around the feed. Show Last Known Targets, " +
                "range, count, marker style, gap, arm length, rotation, size, marker opacity, and last-known " +
                "opacity control the brackets. Target Scale Mode selects World Size (distance/radius " +
                "scaling), Screen Size (fixed viewport fraction), or Hybrid (world size clamped to the " +
                "min/max screen fractions). Target Screen Size, Target Min Screen Size, and Target Max " +
                "Screen Size tune each mode. Target Outline Style and every contour setting live in the F8 " +
                "crosshair editor, not here. Contour Scope controls the FLIR mask population: Off, TargetList, " +
                "AllKnown, or SelectedTarget. CCTV / Light Amp Contour Scope controls the same modes outside FLIR " +
                "and defaults to AllKnown. Keep Previous Contours retains locked-target history; " +
                "Max Contour Targets limits the mask. Target Contour Resolution Scale lowers the contour mask cost; 0.5 is a good performance setting. " +
                "Contour color, thickness, opacity, smoothing, Y flip, and style are " +
                "in the editor.\n\n" +
                "The crosshair editor also defines custom crosshair shapes, PNG layers, presets, and contour style. " +
                "Target Outline Style = Contour uses the true mesh silhouette; other styles use procedural markers.");

            DrawGuideSection(
                "IR Glow",
                "IR Glow is a visual-only thermal overlay. Aircraft use their real IRSource engine/nozzle " +
                "intensity. Cauliflower no longer draws flare overlays and no longer scans IRFlare objects. " +
                "Ground vehicles use synthetic heat from speed and a stateful firing accumulator: sustained " +
                "fire builds heat, then it dissipates after firing stops. Ships use throttle/speed/firing heat. " +
                "Buildings are intentionally excluded and never generate thermal sources. Engine, body, muzzle, " +
                "and explosion sources are projected into the FLIR feed and checked against terrain/buildings " +
                "for line of sight; line of sight is always required and cannot be disabled. Unit heat is a feathered silhouette filled with the FLIR polarity color: " +
                "white in White Hot, black in Black Hot. Explosions use a luminance-based contour that fills the " +
                "bright fireball core, not a radial ring. Explosions are scanned from active Shockwave effects " +
                "and scale heat, radius, and duration with yield. The same 0-12 IR scale as the cockpit IR gauge " +
                "is used. Glow Intensity, Radius Scale, and Softness control effect behavior. Max IR Sources and " +
                "IR Update Rate control performance. Thermal sources always require line of sight and are hidden behind terrain and " +
                "buildings. Aircraft/Ground Vehicle/Ship/Explosion toggles enable each class. Body Glow values " +
                "add a softer hull/airframe fill. Ground/Ship Glow Strength scales those classes. Ground/Ship " +
                "Idle and Moving/Throttle Heat set the synthetic 0-12 heat; Ground Firing Heat, Firing Heat " +
                "Build/Cool Rate, and Muzzle Heat control firing signatures; Burning Heat applies to burning " +
                "vehicles and ships. Silhouette Fill Opacity, Silhouette Feather, and Silhouette Edge Glow " +
                "control the polarity fill; Fireball Luma Threshold and Fireball Edge Feather control explosion " +
                "contours. IR Glow never registers sources with the game and never changes IR missile or AI " +
                "targeting behavior. F11 > IR Glow shows live source counts and the source list; JSON reports " +
                "include Thermal[] diagnostics.");


            DrawGuideSection(
                "Zoom",
                "Standard Max Zoom and Optical Pod Max Zoom set the upper limit. Link FLIR FOV To Cockpit FOV " +
                "is off by default, so manual cockpit FOV changes do not affect the FLIR sensor FOV. " +
                "Enable it to follow the cockpit; FLIR Base FOV sets an independent base sensor FOV when linking " +
                "is off (0 uses the HMD vertical FOV). Standard Clarity (Low, Medium, High, Ultra) sets the standard-aircraft " +
                "resolution, filtering, and pixelation together; High is the default with pixelation starting at 3x. " +
                "Optical Pod Aircraft Tokens selects the pod profile; the dropdown appends aircraft. Speed, " +
                "Acceleration, Curve, and Smoothing control feel. Digital Zoom Pixelation, Pixelation Start Zoom, " +
                "Max-Zoom Pixel Scale, and Digital Zoom Blur make the image coarsen and soften as zoom increases without " +
                "reallocating the render texture. Standard Resolution Scale sets the manual base feed texture size.\n\n" +
                "Adaptive Resolution automatically multiplies the manual resolution scale between Adaptive Minimum " +
                "Scale and 1.0 to hold Adaptive Target FPS (default 50). Adaptive Adjust Interval and Adaptive Step " +
                "control how aggressively it reacts. Disable Adaptive Resolution to use the manual scale exactly. " +
                "The manual Standard Resolution Scale remains the upper bound while adaptive is on.\n\n" +
                "Per-aircraft zoom overrides replace max zoom, resolution, filter, pixelation, max pixel scale, " +
                "pixelation start, and curve for a loaded/modded aircraft. Zoom In/Out keys are held; Zoom Reset " +
                "returns to 1x. HOTAS actions mirror these. The Zoom HUD supports nine-point placement (corners, " +
                "edges, center), offset, size, multiplier/FOV/both, Text/CompactScale/FullScale styles, font " +
                "size/color, background, opacity, fade, fade delay, and show-only-while-zooming. Avoid Overlap " +
                "moves the HUD away from the center HUD area.");

            DrawGuideSection(
                "Controls and HOTAS",
                "The Controls tab merges keyboard shortcuts and HOTAS bindings into one row per action. " +
                "The mod polls Rewired directly. Bind HOTAS captures buttons, 8-way hats, d-pads, single-axis " +
                "switches, and 2D axes. Toggle actions fire once per press; zoom actions stay held. Diagonal hat " +
                "directions are supported. Each binding stores the device GUID/name, element kind, index, direction, " +
                "and axis sign. A disconnected device does not fire; reconnecting restores it. Keyboard shortcuts " +
                "remain additive. Press Bind, then move/press the desired element. Capture times out after " +
                "eight seconds. Clear removes the binding.");

            DrawGuideSection(
                "Editor and crosshair",
                "F8 opens the crosshair/contour editor. It has Marker, Contour, and Presets tabs; " +
                "the tab buttons and every control have follow-cursor tooltips.\n\n" +
                "Marker tab: the shape list has an enable checkbox, a select button per shape, and an " +
                "X delete button. Add shape inserts any shape. The selected shape uses a collapsible " +
                "type picker, then Width, Height, Border Width, Corner Radius (box shapes only), Gap " +
                "(gap-based shapes only), Dash Count (dashed shapes only), Offset X/Y, Rotation, the " +
                "preset-level Target Scale, and Color sliders. Every field has a Reset button; Reset " +
                "Shape Settings restores the whole shape, and Reset Color restores white. PNG shapes " +
                "also show a path field and Reload This PNG.\n\n" +
                "PNG import lives on the same Marker tab: Open Crosshairs Folder opens Explorer; the " +
                "text field is the filename under the Crosshairs folder; Use PNG As Marker replaces the " +
                "preset with one full-color PNG layer; Reload PNG reloads it; Add PNG Layer appends it " +
                "as a composited full-color layer; Export Composed PNG writes the current composite to " +
                "disk. Tint with target color is optional and off for new PNG imports. Pause game while " +
                "editor is open freezes time. Apply Marker rebuilds the texture and selects the Custom " +
                "Texture target style.\n\n" +
                "Contour tab: the Target Outline Style grid selects procedural or contour style. " +
                "Set Target Style: Contour selects Contour; Set Target Style: Corner Brackets returns to " +
                "brackets. Selected Target Contour is an independent overlay for FLIR, CCTV, and Light " +
                "Amp. FLIR Contour Scope and CCTV / Light Amp Scope control which targets are outlined; " +
                "FLIR defaults to SelectedTarget and CCTV/Light Amp default to AllKnown. Contour Color, " +
                "Thickness, Opacity, Mask Smoothing, Flip Contour Mask Y, " +
                "Keep Previous Contours, and Max Contour Targets control the mask. Every control has a " +
                "Reset button; Reset Contour Defaults restores the whole group.\n\n" +
                "Presets tab: enter a name, Save writes the preset, Delete removes it, Refresh rescans " +
                "the folder, clicking a preset loads it, Apply applies it, and Close exits the editor.\n\n" +
                "Procedural shapes include Circle, Box, Square, Rectangle, Rounded Box, Diamond, Cross, " +
                "Dot, Chevron, Line, Triangle, Hexagon, Octagon, Ring, Double Ring, Corner Brackets, " +
                "Bracket, Target Box, Mil-Dot, Arc, Star, Horseshoe, Post, Dashed Circle, " +
                "Dashed Box, X-Cross, Double Chevron, Caret, Quadrant, Contour, and PNG. Cross Ticks " +
                "was removed and legacy presets are remapped to Cross. Dash Count controls " +
                "the dashed shapes. Old presets " +
                "fall back to Size for Width/Height. Target Scale Mode controls world-size, fixed-screen, " +
                "or hybrid target marker scaling; Target Screen Size, Target Min Screen Size, and Target " +
                "Max Screen Size live in F10 > Targets. Custom marker aspect follows the composed shape " +
                "bounds. The editor remembers its window position and size between sessions.");

            DrawGuideSection(
                "Advanced and diagnostics",
                "Show Performance Stats logs configured contour/outline rates and average frame timing. " +
                "Log Renderer Report logs own-aircraft renderer isolation. The F10 Advanced tab contains " +
                "the diagnostics and hidden entries; the plugin .cfg remains available for direct edits. " +
                "This guide lives on the Guide tab.\n\n" +
                "F11 opens the Master Tester Console in singleplayer only. It shows live auto-exposure, HUD, vision, target, and " +
                "log data. The console and F10 Advanced tab can export a JSON report with the current config, " +
                "HMD geometry, target state, AE trace (including desired/error EV and meter age), and recent logs. " +
                "Reports are saved under BepInEx/plugins/HMDFLIROverlay/Reports. The console can switch " +
                "Black Sky Mode, clear the AE trace, toggle AE Debug, and reset the FLIR tone.");

            DrawGuideSection(
                "Performance troubleshooting",
                "- Use General > Apply Performance Profile for a known fast baseline.\n" +
                "- Adaptive Resolution targets 50 FPS by default; lower Adaptive Target FPS to the display refresh rate or disable it for a fixed manual scale.\n" +
                "- Lower Standard Resolution Scale, Optical Pod Resolution Scale, or choose a lower Standard Clarity preset.\n" +
                "- Lower Target Contour Resolution Scale to 0.5.\n" +
                "- Lower Contour Mask Update Rate and Target Outline Update Rate.\n" +
                "- Raise Auto Exposure Update Rate to sample the scene less often.\n" +
                "- Reduce Max Contour Targets or use SelectedTarget scope.\n" +
                "- Disable Noise Reduction if the GPU is limited.\n" +
                "- Use Text zoom HUD style instead of FullScale if drawing cost matters.\n" +
                "- If frame pacing is still poor, test the same mission with FLIR off to establish the baseline.");

#if STA_VULKAN
            DrawGuideSection(
                "Vulkan build",
                "This is the Vulkan OpenBeta.4.4 package with full OpenBeta.4.4 feature parity and a " +
                "heavy performance-first profile. The DX11 line is also OpenBeta.4.4. Launch the game " +
                "with the Steam option -force-vulkan, or use -force-d3d11 to return to Direct3D 11. " +
                "The first Vulkan launch applies Low clarity, a 1280x736 feed, lowered pod resolution " +
                "scale, adaptive 60 FPS down to 0.35, 30 Hz feed updates, noise/scanlines/blur off, " +
                "reduced target/contour caps and rates, fewer IR sources, and reduced IR glow. Feed updates are configurable under " +
                "F10 > FLIR > Feed Update Rate and adapt down to 15 Hz under load; this keeps the " +
                "second-scene render cost predictable. The heavy profile " +
                "writes the shared config, so switching back to DX11 keeps the last values. All " +
                "values remain editable in F10. If the feed or contours are missing, check the " +
                "BepInEx log for a shader not-supported message and confirm the package matches the " +
                "active graphics API.");
#endif

            DrawGuideSection(
                "Known limitations",
                "- The FLIR feed is a second scene render and is inherently more expensive than FLIR off.\n" +
                "- Own-aircraft canopy geometry may appear in the feed depending on aircraft/layers.\n" +
                "- Auto Exposure meters a downsampled FLIR feed, not a full-resolution GPU histogram.\n" +
                "- The F10 window is the full themed settings UI. F1 opens the BepInEx ConfigurationManager menu with quick actions.\n" +
                "- Modded aircraft names must be present in the loaded aircraft list before they can be added.");
        }

        private void DrawTesterGuide()
        {
            GUILayout.Label(
                "TESTERS GUIDE (TEMPORARY)",
                _sectionStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label(
                "Current test build: HMDFLIROverlay." + SeeThroughAirframePlugin.BuildLabel + ". Use F10 for settings, " +
                "F11 for live tester console data, and F8 for crosshair/contour editing.",
                _guideStyle,
                GUILayout.Width(Mathf.Max(500f, _layoutWidth - 220f)));
            if (GUILayout.Button(
                    new GUIContent(
                        "Copy Tester Guide",
                        "Copy a compact tester checklist and troubleshooting guide."),
                    GUILayout.Width(160f)))
            {
                GUIUtility.systemCopyBuffer = BuildTesterGuideSummary();
                ShowStatus("Tester guide copied.");
            }

            GUILayout.EndHorizontal();

            DrawGuideSection(
                "Reading the Frame Time graph",
                "F11 > Performance. The graph shows the last ~600 frames (about 10 seconds at 60 FPS). " +
                "The horizontal axis is time: oldest left, newest right. The vertical axis is frame time " +
                "in milliseconds. Green bars are at or below the 60 FPS target (~16.7 ms), amber bars are " +
                "16.7-20 ms, and red bars are at or above the 20 ms spike threshold. The white line is the " +
                "average; the red line is the spike threshold.\n\n" +
                "Spikes (10 s) counts spikes in the visible graph window. Spikes (session) counts every " +
                "spike retained since the last Reset Stats or game start. If the graph looks clean but the " +
                "session count is high, the spikes happened earlier. Use Reset Stats to clear both. The " +
                "Subsystem Cost bars show last/average/max milliseconds for thermal scan, target outlines, " +
                "contours, isolation refresh, FLIR RT, feed blit, AE metering, and the thermal mask.");

            DrawGuideSection(
                "Input/UI and menu failures",
                "F11 > Input/UI shows the settings key, raw key state, shortcut state, keybind capture, " +
                "InsideInputField, selected UI object, chat state, cursor state, scene, and the last hotkey " +
                "attempt. If F10 does not open, press F10 once, open F11, and read Last Hotkey Attempt. " +
                "Use Clear Game Input Focus to drop a stuck chat/search field. F11 itself now opens even " +
                "when a game input field is focused.\n\n" +
                "If a menu still does not open, capture the scene, the focused object, the hotkey result, " +
                "and a fresh F11 report. Check that the F10/F11 keys were not rebound in the Controls tab.");

            DrawGuideSection(
                "Capturing a useful report",
                "Open F11 > Report and click Export JSON. Attach the newest " +
                "BepInEx/plugins/HMDFLIROverlay/Reports/STA-report-*.json and the full " +
                "BepInEx/LogOutput.log. Include the scene, mode, reproduction steps, and whether the issue " +
                "happens in singleplayer, multiplayer menu/lobby, multiplayer GameWorld, or spectator.\n\n" +
                "For FPS issues, open F11 > Performance, click Reset Stats, reproduce the hitch, then export " +
                "the report. The report includes frame samples, spike entries with scene/FLIR/IR context, " +
                "subsystem timings, and render-target state.");

            DrawGuideSection(
                "IR glow, silhouette, and fireball",
                "IR Glow is the heat layer: aircraft engines/body, ground vehicle and ship synthetic heat, " +
                "firing heat, and explosions. IR heat follows the FLIR polarity: white in White Hot, " +
                "black in Black Hot. Units use a feathered silhouette mask with a soft edge glow, not a radial " +
                "ring. Explosions use a luminance-based contour that fills the bright fireball core, " +
                "not a generic circle. Cauliflower no longer draws flare overlays.\n\n" +
                "If the fill is missing, check IR Glow enabled, Silhouette Fill enabled, Silhouette Fill Opacity " +
                "above zero, FLIR polarity, FLIR mode active, and TargetMask shader support in F11 > Render/RT. " +
                "If the fireball is missing, lower Fireball Luma Threshold. Target Contour remains a separate " +
                "outline system: set Target Outline Style to Contour and choose a contour scope.");

            DrawGuideSection(
                "CCTV and Light Amp",
                "F9 cycles Off, FLIR, CCTV, and Light Amp. CCTV displays the normal full-color camera feed with " +
                "the game skybox and adjustable exposure, brightness, contrast, gamma, black level, scanlines, " +
                "noise, tint, and intensity. Light Amp is a full-color amplified camera mode with the game skybox, " +
                "bright-pass bloom, scanlines, and automatic gain/gamma/brightness tuning. Light Amp uses the same " +
                "current game linear-HDR/scene-shadow capture and shared outdoor grade as CCTV, while its original " +
                "tone controls operate without clipping HDR highlights. Its update interval defaults to 1 second and " +
                "is configurable, with brightness target and gain/gamma limits. Light Amp Color is an optional tint, " +
                "default white. Color presets do not tint either feed; they still affect the HMD frame, target markers, " +
                "and zoom HUD. Both modes disable IR heat, thermal silhouettes, fireballs, and target contour masks. " +
                "CCTV Mode Key and Light Amp Mode Key provide direct switching and default to unbound.");

            DrawGuideSection(
                "Day/Night presets",
                "F10 > FLIR contains Apply Day, Apply Night, Capture Day, Capture Night, and Reset " +
                "Day/Night Defaults. A preset captures auto exposure, brightness target, metering, black-sky " +
                "mode, exposure compensation, gains, tone, black level, noise, scanlines, polarity, and FLIR " +
                "color. HMD Opacity is a user display setting and is not overwritten by presets. Testers tune the feed and capture their " +
                "own defaults. Preset Day Key and Preset Night Key are in Controls and default to unbound.");

            DrawGuideSection(
                "Zoom blur and sensor effects",
                "Digital Zoom Blur softens the entire FLIR feed as digital zoom pixelates. Target markers " +
                "and the HUD remain sharp.\n\n" +
                "Nuke distortion is pixelated and wobbles around. Distortion Pixel Size controls the block size; " +
                "Distortion Strength, Duration, and Frequency shape the wobble. Shockwaves at or above Nuke Yield " +
                "Threshold (default 1.5 kt) leave Dead Pixel Count (default 40) pixels in Block, Speckle, or Cross " +
                "style until the player enters a new aircraft. Use F11 > Render/RT > Test Nuke FX; Clear Sensor " +
                "Damage removes the damage. Reset Nuke Defaults restores 1.5 kt / 10 s / 15 Hz / 40 pixels / 8 px " +
                "blocks / Block style.");

            DrawGuideSection(
                "HMD contours and explosion scanlines",
                "Target and thermal contour masks render at HMD feed resolution and are window-masked when " +
                "composited, so contour and heat stay inside the display without shrinking or shifting. " +
                "Explosion Scanline Strength adds local scanline contrast around the brightest fireball area as " +
                "zoom increases; Explosion Scanline Frequency controls the line spacing. Target markers and HUD " +
                "remain sharp.");

            DrawGuideSection(
                "Troubleshooting checklist",
                "F10 does not open: check Input/UI last attempt, clear game input focus, and verify the Settings " +
                "Key in Controls.\n" +
                "F11 does not open: verify the Tester Console Key and check the log for load errors.\n" +
                "No FLIR feed: enter a cockpit, press F9, confirm the feed shader loaded, and check the bundle " +
                "next to the DLL.\n" +
                "No IR glow: enable IR Glow, check class toggles/range, then inspect F11 > IR Glow. Line of sight is always enforced.\n" +
                "No thermal silhouette: enable Silhouette Fill and opacity, confirm visible IR sources, check " +
                "polarity, and check F11 > Render/RT for an active thermal mask.\n" +
                "No fireball contour: lower Fireball Luma Threshold and check F11 > IR Glow.\n" +
                "Rings still visible: the old colored contour/glow layer is removed; report the F11 IR/RT state.\n" +
                "Zoom image too sharp or too soft: adjust Digital Zoom Blur.\n" +
                "No nuke effect: lower Nuke Yield Threshold or use Test Nuke FX; Clear Sensor Damage resets dead pixels.\n" +
                "No target contour: set Target Outline Style to Contour, choose a scope, and check target list " +
                "state.\n" +
                "FPS spikes: use F11 > Performance, reset, reproduce, and export the report.\n" +
                "Settings reset: config lives in BepInEx/config/com.yaeger.hmdfliroverlay.openbeta.cfg.\n" +
                "F1 opens the BepInEx Configuration Manager menu with Open Testers Menu (singleplayer only), Open Settings, Cycle Vision Mode, and Open Crosshair Editor; use F10 for full settings.");

            DrawGuideSection(
                "Known limitations",
                "F10 is the full settings UI; F1 opens the BepInEx ConfigurationManager menu with quick actions. FullOverlay is the only cockpit overlay mode. " +
                "IR heat is polarity white/black, unit heat is a " +
                "feathered silhouette, and explosions use a luminance fireball contour. IR Glow and Target " +
                "Contour remain separate controls. F8 now uses a responsive two-column layout with a sticky footer.");
        }

        private static string BuildTesterGuideSummary()
        {
            return
                "HMD FLIR OVERLAY " + SeeThroughAirframePlugin.BuildLabel + " TESTER QUICK GUIDE\n" +
                "F10: settings. F11: Master Tester Console. F8: crosshair editor. F1: Configuration Manager menu.\n" +
                "RESET: every F10 row and F8 shape/contour setting has a Reset button.\n" +
                "F8 MARKER: shapes + PNG import/layers share one tab; gap/dash controls only appear for shapes that use them.\n" +
                "PERFORMANCE: F11 > Performance. Graph = last ~600 frames. Green <=16.7 ms, amber 16.7-20 ms, " +
                "red >=20 ms. White = average, red line = spike threshold. Spikes (10 s) vs Spikes (session). " +
                "Reset Stats clears both. Export JSON from F11 > Report.\n\n" +
                "MENU FAILURE: F11 > Input/UI. Read Last Hotkey Attempt, InsideInputField, selected object, " +
                "chat, cursor. Use Clear Game Input Focus; check the Settings Key in Controls.\n\n" +
                "REPORT: F11 > Report > Export JSON. Attach the newest STA-report JSON and BepInEx/LogOutput.log. " +
                "IR: heat is white in White Hot and black in Black Hot. Units use a feathered silhouette; " +
                "explosions use a luminance fireball contour. No rings. Flare overlays removed.\n" +
                "ZOOM: Digital Zoom Blur softens the FLIR feed as pixelation increases; target/HUD stay sharp. " +
                "Explosion Scanline Frequency controls the line spacing. Zoom pixelation uses log-zoom cell grids.\n" +
                "VISION: F9 cycles Off/FLIR/CCTV/Light Amp. CCTV is full-color with skybox and scanlines; Light Amp is " +
                "full-color amplified with skybox, bloom, and auto-tuned gain/gamma/brightness every 1 s by default. " +
                "Feeds ignore color presets; HUD still follows them. Direct CCTV/Light Amp keys are in Controls.\n" +
                "FLIR AE: feed metering holds EV until fresh linear samples arrive; deadband/speed tuned; ROI never " +
                "falls back to full frame. BHOT is an exact display inversion of the shared WHOT tone. White clip knee " +
                "is display-space and noise is applied in display space.\n" +
                "NUKE: Shockwaves at or above 1.5 kt cause a pixelated, wobbling FLIR feed for 10 s and leave " +
                "Dead Pixel Count (default 40) in Block/Speckle/Cross style until a new aircraft. Use " +
                "F11 > Render/RT > Test Nuke FX and Clear Sensor Damage. Reset Nuke Defaults restores defaults.\n" +
                "DAY/NIGHT: factory Day/Night snapshots load on new installs; Reset Day/Night restores them. " +
                "Capture/Apply remain available for custom looks.\n" +
                "STARTUP: FlickerPixel, BlindsStatic, and ScanlinePixel join RadialSweep and Hologram. " +
                "MosaicDissolve, SpiralReveal, ScanSweep, and BlockWipe were removed and migrate to the new effects.\n\n" +
                "TROUBLESHOOT: F10 no open -> Input/UI + Settings Key. No feed -> cockpit, F9, shader/bundle. " +
                "No IR -> class toggles/range/LOS/polarity. No fireball -> lower threshold. No contour -> style " +
                "Contour + scope. FPS -> reset Performance, reproduce, export. Settings reset -> " +
                "com.yaeger.hmdfliroverlay.openbeta.cfg.\n";
        }
        private void DrawGuideSection(string heading, string text)
        {
            GUILayout.Space(7f);
            GUILayout.Label(heading, _sectionStyle);
            GUILayout.Label(
                text,
                _guideStyle,
                GUILayout.Width(Mathf.Max(500f, _layoutWidth - 70f)));
        }

        private void DrawControlsTab()
        {
            GUILayout.Label(
                "All mod actions in one place. Keyboard shortcuts and HOTAS bindings are additive. " +
                "Toggle actions fire once per press; zoom actions stay held while the control is active.",
                _smallStyle);
            GUILayout.Space(4f);
            DrawControlAction(
                "Cycle Vision Mode",
                "General",
                "Toggle Key",
                HotasAction.ToggleFlir);
            DrawControlAction(
                "Reset colors",
                "General",
                "Reset Colors Key",
                HotasAction.ResetColors);
            DrawControlAction(
                "Zoom in (held)",
                "Zoom",
                "Zoom In Key",
                HotasAction.ZoomIn);
            DrawControlAction(
                "Zoom out (held)",
                "Zoom",
                "Zoom Out Key",
                HotasAction.ZoomOut);
            DrawControlAction(
                "Reset zoom",
                "Zoom",
                "Zoom Reset Key",
                HotasAction.ZoomReset);
            DrawControlAction(
                "Crosshair editor",
                "Crosshair Editor",
                "Editor Key",
                HotasAction.CrosshairEditor);
            DrawControlAction(
                "Reload PNG",
                "Crosshair Editor",
                "Reload PNG Key",
                HotasAction.ReloadPng);
            DrawControlAction(
                "Open settings",
                "General",
                "Settings Key",
                null);
            DrawControlAction(
                "Apply FLIR Day preset",
                "Controls",
                "Preset Day Key",
                HotasAction.PresetDay);
            DrawControlAction(
                "Apply FLIR Night preset",
                "Controls",
                "Preset Night Key",
                HotasAction.PresetNight);
            DrawControlAction(
                "Tester console",
                "Advanced",
                "Tester Console Key",
                null);
        }

        private void DrawControlAction(
            string label,
            string section,
            string key,
            HotasAction? action)
        {
            ConfigEntryBase keyboard = FindEntryBase(section, key);
            GUILayout.BeginHorizontal(StaUi.CardBox);
            GUILayout.Label(label, _labelStyle, GUILayout.Width(145f));
            DrawKeyboardCell(keyboard);
            if (action.HasValue)
            {
                DrawHotasCell(action.Value);
            }
            else
            {
                GUILayout.Label("HOTAS: n/a", _smallStyle, GUILayout.Width(260f));
            }

            GUILayout.EndHorizontal();

            if (action.HasValue)
            {
                string status = _hotas.CaptureStatus(action.Value);
                if (!string.IsNullOrEmpty(status))
                {
                    GUILayout.Label(status, _smallStyle);
                }
            }
        }

        private void DrawKeyboardCell(ConfigEntryBase entry)
        {
            if (entry == null)
            {
                GUILayout.Label("Keyboard: n/a", _smallStyle, GUILayout.Width(220f));
                return;
            }

            KeyboardShortcut shortcut = (KeyboardShortcut)entry.BoxedValue;
            string text = ReferenceEquals(_bindingShortcutEntry, entry)
                ? "Press a key..."
                : shortcut.MainKey != KeyCode.None
                    ? shortcut.ToString()
                    : "None";
            if (GUILayout.Button(text, GUILayout.Width(150f)))
            {
                _bindingShortcutEntry = ReferenceEquals(_bindingShortcutEntry, entry)
                    ? null
                    : entry;
            }

            if (GUILayout.Button("Clear", GUILayout.Width(52f)))
            {
                SetEntryValue(entry, new KeyboardShortcut(KeyCode.None));
            }
        }

        private void DrawHotasCell(HotasAction action)
        {
            string description = _hotas != null
                ? _hotas.DescribeAction(action)
                : "Not bound";
            GUILayout.Label(description, _smallStyle, GUILayout.Width(235f));
            bool capturing = _hotas != null &&
                             _hotas.CapturingAction.HasValue &&
                             _hotas.CapturingAction.Value == action;
            if (GUILayout.Button(
                    capturing ? "Cancel" : "Bind",
                    GUILayout.Width(62f)))
            {
                if (_hotas != null)
                {
                    if (capturing)
                    {
                        _hotas.CancelCapture();
                    }
                    else
                    {
                        _hotas.BeginCapture(action);
                    }
                }
            }

            if (GUILayout.Button("Clear", GUILayout.Width(52f)))
            {
                _hotas?.Clear(action);
            }
        }

        private static string LookupKey(string section, string key)
        {
            return (section ?? string.Empty) + "\n" + (key ?? string.Empty);
        }

        private void DrawEntries(IEnumerable<ConfigEntryBase> entries)
        {
            string lastSection = null;
            foreach (ConfigEntryBase entry in entries)
            {
                string section = entry.Definition.Section;
                if (!string.Equals(section, lastSection, StringComparison.Ordinal))
                {
                    if (lastSection != null)
                    {
                        GUILayout.Space(6f);
                    }

                    GUILayout.Label(section, _sectionStyle);
                    lastSection = section;
                }

                DrawEntry(entry);
            }
        }

        private sealed class EntryUiCache
        {
            public GUIContent Label;
            public object LastValue;
            public GUIContent ResetLabel;
            public string PickerId;
        }

        private EntryUiCache GetEntryUiCache(ConfigEntryBase entry)
        {
            EntryUiCache cache;
            if (!_entryUiCache.TryGetValue(entry, out cache))
            {
                cache = new EntryUiCache();
                _entryUiCache.Add(entry, cache);
            }

            return cache;
        }

        private GUIContent GetEntryLabel(ConfigEntryBase entry)
        {
            if (entry == null)
            {
                return GUIContent.none;
            }

            EntryUiCache cache = GetEntryUiCache(entry);
            object value = entry.BoxedValue;
            if (cache.Label == null ||
                !object.Equals(cache.LastValue, value))
            {
                cache.LastValue = value;
                cache.Label = new GUIContent(
                    entry.Definition.Key,
                    BuildEntryTooltip(entry, value));
            }

            return cache.Label;
        }

        private static string BuildEntryTooltip(
            ConfigEntryBase entry,
            object currentValue)
        {
            if (entry == null)
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder();
            builder.Append(entry.Definition.Key);
            string description = CleanDescription(
                entry.Description != null
                    ? entry.Description.Description
                    : null);
            if (!string.IsNullOrEmpty(description))
            {
                builder.Append('\n');
                builder.Append(description);
            }

            builder.Append("\nCurrent: ");
            builder.Append(FormatConfigValue(currentValue));
            object defaultValue = entry.DefaultValue;
            if (defaultValue != null)
            {
                builder.Append("\nDefault: ");
                builder.Append(FormatConfigValue(defaultValue));
            }

            AcceptableValueBase acceptable = entry.Description != null
                ? entry.Description.AcceptableValues
                : null;
            if (acceptable is AcceptableValueRange<float> floatRange)
            {
                builder.Append("\nRange: ");
                builder.Append(floatRange.MinValue.ToString("0.###"));
                builder.Append(" to ");
                builder.Append(floatRange.MaxValue.ToString("0.###"));
            }
            else if (acceptable is AcceptableValueRange<int> intRange)
            {
                builder.Append("\nRange: ");
                builder.Append(intRange.MinValue);
                builder.Append(" to ");
                builder.Append(intRange.MaxValue);
            }
            else if (entry.SettingType.IsEnum)
            {
                builder.Append("\nOptions: ");
                builder.Append(GetEnumNameList(entry.SettingType));
            }

            return builder.ToString();
        }

        private static string CleanDescription(string description)
        {
            if (string.IsNullOrEmpty(description))
            {
                return string.Empty;
            }

            const string staleText = "Use the F10 color picker.";
            int index;
            while ((index = description.IndexOf(
                       staleText,
                       StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                description = description.Remove(index, staleText.Length);
            }

            return description.Trim();
        }

        private static string FormatConfigValue(object value)
        {
            if (value == null)
            {
                return "None";
            }

            if (value is float number)
            {
                return number.ToString("0.###");
            }

            if (value is KeyboardShortcut shortcut)
            {
                return shortcut.MainKey == KeyCode.None
                    ? "None"
                    : shortcut.ToString();
            }

            if (value is Color color)
            {
                return "#" + ColorUtility.ToHtmlStringRGBA(color);
            }

            if (value is string text &&
                text.Length > 80)
            {
                return text.Substring(0, 77) + "...";
            }

            return value.ToString();
        }

        private static bool ConfigValuesEqual(object left, object right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            if (left == null || right == null)
            {
                return false;
            }

            if (left is float leftFloat && right is float rightFloat)
            {
                return Mathf.Abs(leftFloat - rightFloat) < 0.0005f;
            }

            return left.Equals(right);
        }

        private void DrawResetButton(ConfigEntryBase entry)
        {
            if (entry == null)
            {
                return;
            }

            object defaultValue = entry.DefaultValue;
            bool canReset = defaultValue != null;
            EntryUiCache cache = GetEntryUiCache(entry);
            if (cache.ResetLabel == null)
            {
                cache.ResetLabel = new GUIContent(
                    "Reset",
                    canReset
                        ? "Restore default: " + FormatConfigValue(defaultValue)
                        : "This setting has no default value.");
            }

            Color previous = GUI.backgroundColor;
            if (canReset &&
                !ConfigValuesEqual(entry.BoxedValue, defaultValue))
            {
                GUI.backgroundColor = new Color(0.30f, 0.62f, 0.95f, 1f);
            }

            bool clicked = GUILayout.Button(
                cache.ResetLabel,
                GUILayout.Width(52f));
            GUI.backgroundColor = previous;
            if (!clicked || !canReset)
            {
                return;
            }

            _numberBuffers.Remove(entry);
            SetEntryValue(entry, defaultValue);
        }

        private void DrawEntry(ConfigEntryBase entry)
        {
            if (entry == null)
            {
                return;
            }            if (_hotas != null && _hotas.IsActionEntry(entry))
            {
                GUILayout.BeginVertical(StaUi.CardBox);
                GUILayout.BeginHorizontal();
                GUILayout.Label(
                    GetEntryLabel(entry),
                    _rowStyle);
                DrawResetButton(entry);
                GUILayout.EndHorizontal();
                _hotas.DrawBindingDrawer(entry);
                GUILayout.EndVertical();
                return;
            }

            if (IsKey(entry, "Zoom", "Add Optical Pod Aircraft"))
            {
                return;
            }

            Type type = entry.SettingType;
            if (type.IsEnum)
            {
                DrawEnumEntry(entry);
            }
            else if (type == typeof(bool))
            {
                DrawBoolEntry(entry);
            }
            else if (type == typeof(int) || type == typeof(float))
            {
                DrawNumberEntry(entry, type == typeof(int));
            }
            else if (type == typeof(string))
            {
                DrawStringEntry(entry);
            }
            else if (type == typeof(Color))
            {
                DrawColorEntry(entry);
            }
            else if (type == typeof(KeyboardShortcut))
            {
                DrawKeyboardEntry(entry);
            }
            else
            {
                DrawFallbackEntry(entry);
            }
        }

        private void DrawBoolEntry(ConfigEntryBase entry)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(
                GetEntryLabel(entry),
                _labelStyle,
                GUILayout.Width(LabelWidth));
            bool value = (bool)entry.BoxedValue;
            bool updated = GUILayout.Toggle(value, string.Empty, GUILayout.Width(22f));
            if (updated != value)
            {
                SetEntryValue(entry, updated);
            }

            DrawResetButton(entry);
            GUILayout.EndHorizontal();
        }

        private void DrawStringEntry(ConfigEntryBase entry)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(
                GetEntryLabel(entry),
                _labelStyle,
                GUILayout.Width(LabelWidth));
            string value = entry.BoxedValue as string ?? string.Empty;
            string updated = GUILayout.TextField(value, GUILayout.ExpandWidth(true));
            if (!string.Equals(updated, value, StringComparison.Ordinal))
            {
                SetEntryValue(entry, updated);
            }

            DrawResetButton(entry);
            GUILayout.EndHorizontal();
        }

        private void DrawNumberEntry(ConfigEntryBase entry, bool integer)
        {
            float min = 0f;
            float max = 1f;
            bool hasRange = TryGetRange(entry, out min, out max);
            float value = Convert.ToSingle(entry.BoxedValue);
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(
                GetEntryLabel(entry),
                _labelStyle,
                GUILayout.Width(LabelWidth));

            float updated = value;
            if (hasRange)
            {
                updated = DrawSlider(value, min, max, 190f);
                if (integer)
                {
                    updated = Mathf.Round(updated);
                }
            }

            string controlName = "sta_num_" + RuntimeHelpers.GetHashCode(entry);
            GUI.SetNextControlName(controlName);
            string buffer;
            if (!_numberBuffers.TryGetValue(entry, out buffer))
            {
                buffer = FormatNumber(updated, integer);
            }

            string text = GUILayout.TextField(buffer, GUILayout.Width(66f));
            if (!string.Equals(text, buffer, StringComparison.Ordinal))
            {
                _numberBuffers[entry] = text;
                float parsed;
                if (float.TryParse(
                        text,
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out parsed))
                {
                    if (hasRange)
                    {
                        parsed = Mathf.Clamp(parsed, min, max);
                    }

                    updated = integer ? Mathf.Round(parsed) : parsed;
                }
            }

            if (GUI.GetNameOfFocusedControl() != controlName)
            {
                _numberBuffers.Remove(entry);
            }

            if (!Mathf.Approximately(updated, value))
            {
                SetEntryValue(entry, integer ? (object)Mathf.RoundToInt(updated) : updated);
            }

            DrawResetButton(entry);
            GUILayout.EndHorizontal();
        }

        private void DrawEnumEntry(ConfigEntryBase entry)
        {
            Type type = entry.SettingType;
            Array values = GetVisibleEnumValues(type);
            object current = entry.BoxedValue;
            int currentIndex = Array.IndexOf(values, current);
            string currentName = EnumDisplayName(type, current);
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(
                GetEntryLabel(entry),
                _labelStyle,
                GUILayout.Width(LabelWidth));
            if (GUILayout.Button(currentName, GUILayout.Width(220f)))
            {
                _openEnum = ReferenceEquals(_openEnum, entry) ? null : entry;
            }

            DrawResetButton(entry);
            GUILayout.EndHorizontal();

            if (!ReferenceEquals(_openEnum, entry))
            {
                return;
            }

            GUILayout.BeginVertical(StaUi.CardBox);
            int column = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if (column == 0)
                {
                    GUILayout.BeginHorizontal();
                }

                object option = values.GetValue(i);
                string optionName = EnumDisplayName(type, option);
                Color previous = GUI.backgroundColor;
                if (i == currentIndex)
                {
                    GUI.backgroundColor = new Color(0.25f, 0.75f, 0.4f);
                }

                if (GUILayout.Button(optionName, GUILayout.Width(126f)))
                {
                    SetEntryValue(entry, option);
                    _openEnum = null;
                }

                GUI.backgroundColor = previous;
                column++;
                if (column >= 3)
                {
                    GUILayout.EndHorizontal();
                    column = 0;
                }
            }

            if (column != 0)
            {
                GUILayout.EndHorizontal();
            }

            if (GUILayout.Button("Close", GUILayout.Width(70f)))
            {
                _openEnum = null;
            }

            GUILayout.EndVertical();
        }

        private void DrawColorEntry(ConfigEntryBase entry)
        {
            Color color = (Color)entry.BoxedValue;
            object defaultValue = entry.DefaultValue;
            Color defaultColor = defaultValue is Color defaultTyped
                ? defaultTyped
                : color;
            bool canReset = defaultValue is Color;
            Action<Color> apply = GetColorAction(entry);
            EntryUiCache cache = GetEntryUiCache(entry);
            if (cache.PickerId == null)
            {
                cache.PickerId =
                    ColorPickerHostId + ":" +
                    entry.Definition.Section + "/" +
                    entry.Definition.Key;
            }

            AdvancedColorPicker.DrawRow(
                cache.PickerId,
                GetEntryLabel(entry),
                color,
                defaultColor,
                canReset,
                apply,
                apply,
                GetColorPickerOptions());
        }

        private Action<Color> GetColorAction(ConfigEntryBase entry)
        {
            Action<Color> action;
            if (!_colorChangedActions.TryGetValue(entry, out action))
            {
                action = value => SetColorEntryValue(entry, value);
                _colorChangedActions.Add(entry, action);
            }

            return action;
        }

        private void SetColorEntryValue(ConfigEntryBase entry, Color value)
        {
            if (entry != null &&
                !ConfigValuesEqual(entry.BoxedValue, value))
            {
                SetEntryValue(entry, value);
            }
        }

        private AdvancedColorPickerOptions GetColorPickerOptions()
        {
            if (_colorPickerOptions == null)
            {
                _colorPickerOptions = new AdvancedColorPickerOptions
                {
                    HostId = ColorPickerHostId,
                    ShowLabel = true,
                    LabelWidth = LabelWidth,
                    ShowHex = true,
                    ShowReset = true,
                    ShowUndo = true,
                    ShowSwatches = true,
                    ShowRecent = true,
                    AlwaysOpen = false,
                    Compact = false,
                    Width = 360f,
                    Scale = _themeFontScale,
                    LabelStyle = _labelStyle,
                    SmallStyle = _smallStyle,
                    FieldStyle = _fieldStyle,
                    PanelStyle = StaUi.CardBox ?? GUI.skin.box,
                    SliderStyle = _sliderStyle,
                    SliderThumbStyle = _sliderThumbStyle
                };
            }

            _colorPickerOptions.LabelWidth = LabelWidth;
            _colorPickerOptions.Scale = _themeFontScale;
            _colorPickerOptions.PanelStyle = StaUi.CardBox ?? GUI.skin.box;
            return _colorPickerOptions;
        }

        private void DrawKeyboardEntry(ConfigEntryBase entry)
        {
            KeyboardShortcut shortcut = (KeyboardShortcut)entry.BoxedValue;
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(
                GetEntryLabel(entry),
                _labelStyle,
                GUILayout.Width(LabelWidth));
            string text = ReferenceEquals(_bindingShortcutEntry, entry)
                ? "Press a key..."
                : shortcut.MainKey != KeyCode.None ? shortcut.ToString() : "None";
            if (GUILayout.Button(text, GUILayout.Width(190f)))
            {
                _bindingShortcutEntry = ReferenceEquals(_bindingShortcutEntry, entry)
                    ? null
                    : entry;
            }

            if (GUILayout.Button("Clear", GUILayout.Width(56f)))
            {
                SetEntryValue(entry, new KeyboardShortcut(KeyCode.None));
            }

            DrawResetButton(entry);
            GUILayout.EndHorizontal();
        }

        private void DrawFallbackEntry(ConfigEntryBase entry)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(
                GetEntryLabel(entry),
                _labelStyle,
                GUILayout.Width(LabelWidth));
            GUILayout.Label(
                entry.BoxedValue != null ? entry.BoxedValue.ToString() : "None",
                _smallStyle);
            DrawResetButton(entry);
            GUILayout.EndHorizontal();
        }

        private void HandleShortcutCapture()
        {
            if (_bindingShortcutEntry == null)
            {
                return;
            }

            Event current = Event.current;
            if (current == null || current.type != EventType.KeyDown)
            {
                return;
            }

            if (current.keyCode == KeyCode.Escape)
            {
                _bindingShortcutEntry = null;
                current.Use();
                return;
            }

            if (IsModifierKey(current.keyCode) || current.keyCode == KeyCode.None)
            {
                return;
            }

            List<KeyCode> modifiers = new List<KeyCode>();
            if (current.control)
            {
                modifiers.Add(KeyCode.LeftControl);
            }

            if (current.shift)
            {
                modifiers.Add(KeyCode.LeftShift);
            }

            if (current.alt)
            {
                modifiers.Add(KeyCode.LeftAlt);
            }

            SetEntryValue(
                _bindingShortcutEntry,
                new KeyboardShortcut(current.keyCode, modifiers.ToArray()));
            _bindingShortcutEntry = null;
            current.Use();
        }

        private static bool IsModifierKey(KeyCode key)
        {
            return key == KeyCode.LeftControl ||
                   key == KeyCode.RightControl ||
                   key == KeyCode.LeftShift ||
                   key == KeyCode.RightShift ||
                   key == KeyCode.LeftAlt ||
                   key == KeyCode.RightAlt ||
                   key == KeyCode.LeftCommand ||
                   key == KeyCode.RightCommand;
        }

        private void DrawSearchResults()
        {
            string query = _search.Trim();
            foreach (ConfigEntryBase entry in _entries)
            {
                if (entry == null)
                {
                    continue;
                }

                string haystack;
                if (!_searchTextCache.TryGetValue(entry, out haystack))
                {
                    haystack =
                        entry.Definition.Section + " " +
                        entry.Definition.Key + " " +
                        CleanDescription(
                            entry.Description != null
                                ? entry.Description.Description
                                : string.Empty);
                    _searchTextCache[entry] = haystack;
                }

                if (haystack.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                GUILayout.Label(
                    entry.Definition.Section + " / " + entry.Definition.Key,
                    _sectionStyle);
                DrawEntry(entry);
            }
        }

        private IEnumerable<ConfigEntryBase> GetEntriesForTab(string tab)
        {
            List<ConfigEntryBase> entries;
            return !string.IsNullOrEmpty(tab) &&
                   _entriesByTab.TryGetValue(tab, out entries)
                ? entries
                : (IEnumerable<ConfigEntryBase>)NoEntries;
        }

        private static string TabFor(ConfigEntryBase entry)
        {
            string fullKey = entry.Definition.Section + "/" + entry.Definition.Key;
            if (AdvancedEntries.Contains(fullKey))
            {
                return "Advanced";
            }

            string section = entry.Definition.Section;
            switch (section)
            {
                case "General":
                    return "General";
                case "Vision":
                case "CCTV":
                case "Light Amp":
                    return "Vision";
                case "FLIR":
                    return "FLIR";
                case "Sensor Effects":
                    return "FLIR";
                case "Startup":
                case "HMD Boot":
                    return "Startup";
                case "Menu Animation":
                    return "Startup";
                case "Hover Tooltip":
                    return "Advanced";
                case "Colors":
                case "UI Theme":
                    return "Colors";
                case "HMD Frame":
                case "HMD Window":
                case "HUD":
                case "Weapons":
                    return "HMD";
                case "Targets":
                    return "Targets";
                case "IR Glow":
                case "Fire Effects":
                case "Explosions":
                    return "IR Glow";
                case "Zoom":
                    return "Zoom";
                case "HOTAS":
                case "Controls":
                    return "Controls";
                case "Crosshair Editor":
                    return "Editor";
                case "Advanced":
                    return "Advanced";
                default:
                    return "General";
            }
        }

        private static bool IsInternalSetting(ConfigEntryBase entry)
        {
            if (entry == null || entry.Definition == null)
            {
                return true;
            }

            string section = entry.Definition.Section ?? string.Empty;
            string key = entry.Definition.Key ?? string.Empty;
            if (string.Equals(section, "Advanced", StringComparison.Ordinal))
            {
                // Only user-facing diagnostics remain visible in Advanced;
                // migration flags/revisions are internal bookkeeping.
                return !string.Equals(
                           key,
                           "Show Performance Stats",
                           StringComparison.OrdinalIgnoreCase) &&
                       !string.Equals(
                           key,
                           "Cockpit Display Name Filters",
                           StringComparison.OrdinalIgnoreCase);
            }

            if (string.Equals(section, "Targets", StringComparison.Ordinal) &&
                string.Equals(
                    key,
                    "Marker Style User Applied",
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        private void RefreshEntries()
        {
            _entries.Clear();
            _entryLookup.Clear();
            _entriesByTab.Clear();
            _searchTextCache.Clear();
            _entryUiCache.Clear();
            _colorChangedActions.Clear();
            ConfigEntryBase[] entries = ConfigEntryUtil.GetAllEntries(_config);
            if (entries == null)
            {
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i];
                if (entry != null)
                {
                    _entryLookup[LookupKey(
                        entry.Definition.Section,
                        entry.Definition.Key)] = entry;
                }
            }

            Array.Sort(entries, CompareEntries);
            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i];
                if (entry == null)
                {
                    continue;
                }

                string key = entry.Definition.Section + "/" + entry.Definition.Key;
                if (HiddenEntries.Contains(key) ||
                    IsInternalSetting(entry) ||
                    string.Equals(
                        entry.Definition.Section,
                        "HOTAS",
                        StringComparison.Ordinal))
                {
                    continue;
                }

                _entries.Add(entry);
                string tab = TabFor(entry);
                List<ConfigEntryBase> tabEntries;
                if (!_entriesByTab.TryGetValue(tab, out tabEntries))
                {
                    tabEntries = new List<ConfigEntryBase>();
                    _entriesByTab.Add(tab, tabEntries);
                }

                tabEntries.Add(entry);
                _searchTextCache[entry] =
                    entry.Definition.Section + " " +
                    entry.Definition.Key + " " +
                    CleanDescription(
                        entry.Description != null
                            ? entry.Description.Description
                            : string.Empty);
            }
        }

        private static int CompareEntries(ConfigEntryBase a, ConfigEntryBase b)
        {
            int section = string.CompareOrdinal(
                a != null ? a.Definition.Section : string.Empty,
                b != null ? b.Definition.Section : string.Empty);
            return section != 0
                ? section
                : string.CompareOrdinal(
                    a != null ? a.Definition.Key : string.Empty,
                    b != null ? b.Definition.Key : string.Empty);
        }

        private static bool TryGetRange(ConfigEntryBase entry, out float min, out float max)
        {
            min = 0f;
            max = 1f;
            if (entry == null || entry.Description == null)
            {
                return false;
            }

            AcceptableValueRange<float> floatRange =
                entry.Description.AcceptableValues as AcceptableValueRange<float>;
            if (floatRange != null)
            {
                min = floatRange.MinValue;
                max = floatRange.MaxValue;
                return true;
            }

            AcceptableValueRange<int> intRange =
                entry.Description.AcceptableValues as AcceptableValueRange<int>;
            if (intRange != null)
            {
                min = intRange.MinValue;
                max = intRange.MaxValue;
                return true;
            }

            return false;
        }

        private static string FormatNumber(float value, bool integer)
        {
            return integer
                ? Mathf.RoundToInt(value).ToString(
                    System.Globalization.CultureInfo.InvariantCulture)
                : value.ToString(
                    "0.###",
                    System.Globalization.CultureInfo.InvariantCulture);
        }

        private void SetEntryValue(ConfigEntryBase entry, object value)
        {
            if (entry == null)
            {
                return;
            }

            entry.BoxedValue = value;
            _dirty = true;
            _saveAt = Time.unscaledTime + 0.7f;
        }

        private void SetValueByKey(string section, string key, object value)
        {
            ConfigEntryBase entry = FindEntryBase(section, key);
            if (entry != null)
            {
                SetEntryValue(entry, value);
            }
        }

        private bool IsKey(ConfigEntryBase entry, string section, string key)
        {
            return entry != null &&
                   string.Equals(entry.Definition.Section, section, StringComparison.Ordinal) &&
                   string.Equals(entry.Definition.Key, key, StringComparison.Ordinal);
        }

        private void DrawAircraftPicker(
            string picker,
            string buttonLabel,
            Action<string> onSelected)
        {
            if (GUILayout.Button(buttonLabel, GUILayout.Width(310f)))
            {
                _aircraftPicker = string.Equals(_aircraftPicker, picker, StringComparison.Ordinal)
                    ? null
                    : picker;
                _aircraftScroll = Vector2.zero;
            }

            if (!string.Equals(_aircraftPicker, picker, StringComparison.Ordinal))
            {
                return;
            }

            IList<string> aircraft = _getAircraft != null
                ? _getAircraft()
                : null;
            if (aircraft == null || aircraft.Count == 0)
            {
                GUILayout.Label("No aircraft loaded yet.", _smallStyle);
                return;
            }

            _aircraftScroll = GUILayout.BeginScrollView(
                _aircraftScroll,
                GUILayout.Width(310f),
                GUILayout.Height(150f));
            GUILayout.BeginVertical(StaUi.CardBox);
            for (int i = 0; i < aircraft.Count; i++)
            {
                string name = aircraft[i];
                if (GUILayout.Button(name))
                {
                    _aircraftPicker = null;
                    onSelected?.Invoke(name);
                    break;
                }
            }

            GUILayout.EndVertical();
            GUILayout.EndScrollView();
        }

        private void DrawStartupProfiles()
        {
            GUILayout.Label("Per-aircraft startup overrides", _sectionStyle);
            DrawAircraftPicker(
                "startup",
                string.IsNullOrEmpty(_selectedAircraft)
                    ? "Select aircraft..."
                    : "Aircraft: " + _selectedAircraft,
                name =>
                {
                    _selectedAircraft = name;
                    RefreshSelectedAircraftEdit();
                });

            if (string.IsNullOrEmpty(_selectedAircraft))
            {
                GUILayout.Label(
                    "Select a loaded or modded aircraft to add an override.",
                    _smallStyle);
                return;
            }

            _startupEditEffect = (StartupEffect)DrawEnumRow(
                "Effect",
                _startupEditEffect);
            _startupEditDuration = DrawFloatRow(
                "Duration",
                _startupEditDuration,
                0.1f,
                10f);
            _startupEditPixelScale = DrawFloatRow(
                "Pixel Scale",
                _startupEditPixelScale,
                0.005f,
                1f);
            _startupEditCurve = (StartupCurve)DrawEnumRow(
                "Curve",
                _startupEditCurve);

            if (GUILayout.Button("Add / Update Startup Override", GUILayout.Width(240f)))
            {
                _profiles.AddStartup(
                    _selectedAircraft,
                    _startupEditEffect,
                    _startupEditDuration,
                    _startupEditPixelScale,
                    _startupEditCurve);
                ShowStatus("Startup override saved for " + _selectedAircraft + ".");
            }

            DrawStartupProfileList();
        }

        private void DrawStartupProfileList()
        {
            IList<StartupAircraftProfile> profiles = _profiles.StartupProfiles;
            if (profiles.Count == 0)
            {
                return;
            }

            for (int i = 0; i < profiles.Count; i++)
            {
                StartupAircraftProfile profile = profiles[i];
                GUILayout.BeginHorizontal(StaUi.CardBox);
                GUILayout.Label(
                    profile.Token + "  " + profile.Effect +
                    "  " + profile.Duration.ToString("0.00") + "s" +
                    "  pixel " + profile.PixelScale.ToString("0.000"),
                    _smallStyle,
                    GUILayout.ExpandWidth(true));
                if (GUILayout.Button("X", GUILayout.Width(26f)))
                {
                    _profiles.RemoveStartup(profile.Token);
                    ShowStatus("Removed startup override for " + profile.Token + ".");
                    break;
                }

                GUILayout.EndHorizontal();
            }
        }

        private void DrawZoomProfiles()
        {
            GUILayout.Space(5f);
            GUILayout.Label("Per-aircraft zoom overrides", _sectionStyle);
            DrawAircraftPicker(
                "zoom",
                string.IsNullOrEmpty(_selectedAircraft)
                    ? "Select aircraft..."
                    : "Aircraft: " + _selectedAircraft,
                name =>
                {
                    _selectedAircraft = name;
                    RefreshSelectedAircraftEdit();
                });

            if (string.IsNullOrEmpty(_selectedAircraft))
            {
                return;
            }

            _zoomEditMaxZoom = DrawFloatRow(
                "Max Zoom",
                _zoomEditMaxZoom,
                1f,
                60f);
            _zoomEditResolution = DrawFloatRow(
                "Resolution",
                _zoomEditResolution,
                0.1f,
                1f);
            _zoomEditFilter = (FlirFilterMode)DrawEnumRow(
                "Filter",
                _zoomEditFilter);
            _zoomEditPixelation = DrawBoolRow(
                "Digital Pixelation",
                _zoomEditPixelation);
            _zoomEditMaxPixelScale = DrawFloatRow(
                "Max-Zoom Pixel",
                _zoomEditMaxPixelScale,
                0.01f,
                0.3f);
            _zoomEditPixelStart = DrawFloatRow(
                "Pixelation Start",
                _zoomEditPixelStart,
                1f,
                Mathf.Max(1f, _zoomEditMaxZoom));
            _zoomEditPixelStart = Mathf.Clamp(
                _zoomEditPixelStart,
                1f,
                Mathf.Max(1f, _zoomEditMaxZoom));
            _zoomEditCurve = (ZoomCurve)DrawEnumRow(
                "Zoom Curve",
                _zoomEditCurve);

            if (GUILayout.Button("Add / Update Zoom Override", GUILayout.Width(240f)))
            {
                _profiles.AddZoom(
                    _selectedAircraft,
                    _zoomEditMaxZoom,
                    _zoomEditResolution,
                    _zoomEditFilter,
                    _zoomEditPixelation,
                    _zoomEditMaxPixelScale,
                    _zoomEditPixelStart,
                    _zoomEditCurve);
                ShowStatus("Zoom override saved for " + _selectedAircraft + ".");
            }

            DrawZoomProfileList();
        }

        private void DrawZoomProfileList()
        {
            IList<ZoomAircraftProfile> profiles = _profiles.ZoomProfiles;
            if (profiles.Count == 0)
            {
                return;
            }

            for (int i = 0; i < profiles.Count; i++)
            {
                ZoomAircraftProfile profile = profiles[i];
                GUILayout.BeginHorizontal(StaUi.CardBox);
                GUILayout.Label(
                    profile.Token + "  max " + profile.MaxZoom.ToString("0.0") +
                    "x  res " + profile.ResolutionScale.ToString("0.00") +
                    "  " + profile.FilterMode +
                    (profile.DigitalZoomPixelation ? "  pixel" : string.Empty),
                    _smallStyle,
                    GUILayout.ExpandWidth(true));
                if (GUILayout.Button("X", GUILayout.Width(26f)))
                {
                    _profiles.RemoveZoom(profile.Token);
                    ShowStatus("Removed zoom override for " + profile.Token + ".");
                    break;
                }

                GUILayout.EndHorizontal();
            }
        }

        private void RefreshSelectedAircraftEdit()
        {
            if (string.IsNullOrEmpty(_selectedAircraft))
            {
                return;
            }

            StartupAircraftProfile startup = _profiles.FindStartup(_selectedAircraft);
            if (startup != null)
            {
                _startupEditEffect = startup.Effect;
                _startupEditDuration = startup.Duration;
                _startupEditPixelScale = startup.PixelScale;
                _startupEditCurve = startup.Curve;
            }

            ZoomAircraftProfile zoom = _profiles.FindZoom(_selectedAircraft);
            if (zoom != null)
            {
                _zoomEditMaxZoom = zoom.MaxZoom;
                _zoomEditResolution = zoom.ResolutionScale;
                _zoomEditFilter = zoom.FilterMode;
                _zoomEditPixelation = zoom.DigitalZoomPixelation;
                _zoomEditMaxPixelScale = zoom.MaxZoomPixelScale;
                _zoomEditPixelStart = zoom.PixelationStartZoom;
                _zoomEditCurve = zoom.Curve;
            }
            else
            {
                // Seed new overrides from the current standard zoom config
                // instead of stale legacy hard-coded values.
                ConfigEntry<float> maxZoom = FindEntry<float>(
                    "Zoom",
                    "Standard Max Zoom");
                ConfigEntry<float> resolution = FindEntry<float>(
                    "Zoom",
                    "Standard Resolution Scale");
                ConfigEntry<FlirFilterMode> filter = FindEntry<FlirFilterMode>(
                    "Zoom",
                    "Standard Filter Mode");
                ConfigEntry<bool> pixelation = FindEntry<bool>(
                    "Zoom",
                    "Standard Digital-Zoom Pixelation");
                ConfigEntry<float> pixelScale = FindEntry<float>(
                    "Zoom",
                    "Standard Max-Zoom Pixel Scale");
                ConfigEntry<float> pixelStart = FindEntry<float>(
                    "Zoom",
                    "Standard Pixelation Start Zoom");
                ConfigEntry<ZoomCurve> curve = FindEntry<ZoomCurve>(
                    "Zoom",
                    "Zoom Curve");
                _zoomEditMaxZoom = maxZoom != null ? maxZoom.Value : 10f;
                _zoomEditResolution = resolution != null ? resolution.Value : 0.7f;
                _zoomEditFilter = filter != null
                    ? filter.Value
                    : FlirFilterMode.Bilinear;
                _zoomEditPixelation = pixelation == null || pixelation.Value;
                _zoomEditMaxPixelScale = pixelScale != null
                    ? pixelScale.Value
                    : 0.07f;
                _zoomEditPixelStart = pixelStart != null
                    ? Mathf.Clamp(pixelStart.Value, 1f, Mathf.Max(1f, _zoomEditMaxZoom))
                    : 3f;
                _zoomEditCurve = curve != null ? curve.Value : ZoomCurve.Linear;
            }
        }

        private float DrawFloatRow(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(label, _labelStyle, GUILayout.Width(160f));
            float updated = DrawSlider(value, min, max, 180f);
            GUILayout.Label(updated.ToString("0.###"), _smallStyle, GUILayout.Width(52f));
            GUILayout.EndHorizontal();
            return updated;
        }

        private bool DrawBoolRow(string label, bool value)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(label, _labelStyle, GUILayout.Width(160f));
            bool updated = GUILayout.Toggle(value, string.Empty, GUILayout.Width(22f));
            GUILayout.EndHorizontal();
            return updated;
        }

        private static string EnumDisplayName(Type type, object value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            Dictionary<object, string> names;
            if (!EnumNamesCache.TryGetValue(type, out names))
            {
                names = new Dictionary<object, string>();
                EnumNamesCache.Add(type, names);
            }

            string name;
            if (!names.TryGetValue(value, out name))
            {
                name = type == typeof(StartupEffect) &&
                       value is StartupEffect effect
                    ? StartupEffectCatalog.DisplayName(effect)
                    : value.ToString();
                names.Add(value, name);
            }

            return name;
        }

        private static Array GetVisibleEnumValues(Type type)
        {
            Array values;
            if (EnumValuesCache.TryGetValue(type, out values))
            {
                return values;
            }

            values = type == typeof(StartupEffect)
                ? StartupEffectCatalog.Visible
                : Enum.GetValues(type);
            EnumValuesCache.Add(type, values);
            return values;
        }

        private static string GetEnumNameList(Type type)
        {
            string names;
            if (EnumNameLists.TryGetValue(type, out names))
            {
                return names;
            }

            names = string.Join(", ", Enum.GetNames(type));
            EnumNameLists.Add(type, names);
            return names;
        }

        private object DrawEnumRow(string label, object value)
        {
            Type type = value.GetType();
            Array values = GetVisibleEnumValues(type);
            int index = Array.IndexOf(values, value);
            if (index < 0)
            {
                index = 0;
            }

            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(label, _labelStyle, GUILayout.Width(160f));
            if (GUILayout.Button(EnumDisplayName(type, value), GUILayout.Width(160f)))
            {
                index = (index + 1) % values.Length;
            }

            GUILayout.EndHorizontal();
            return values.GetValue(index);
        }

        private void OpenEditor()
        {
            // The plugin's exclusivity check closes the crosshair editor
            // whenever this window still reports IsOpen. Finish the
            // settings close immediately so F8 can animate in.
            CloseImmediate();
            _openCrosshairEditor?.Invoke();
        }

        private void SaveWindowRect()
        {
            if (float.IsNaN(_windowRect.x) ||
                float.IsNaN(_windowRect.y) ||
                float.IsNaN(_windowRect.width) ||
                float.IsNaN(_windowRect.height) ||
                float.IsInfinity(_windowRect.x) ||
                float.IsInfinity(_windowRect.y) ||
                float.IsInfinity(_windowRect.width) ||
                float.IsInfinity(_windowRect.height))
            {
                return;
            }

            PlayerPrefs.SetFloat("STA.Settings.X", _windowRect.x);
            PlayerPrefs.SetFloat("STA.Settings.Y", _windowRect.y);
            PlayerPrefs.SetFloat("STA.Settings.W", _windowRect.width);
            PlayerPrefs.SetFloat("STA.Settings.H", _windowRect.height);
            PlayerPrefs.Save();
        }

        private void ResetWindowLayout()
        {
            _resizing = false;
            _resetLayoutPending = true;
            ShowStatus("Window layout reset.");
        }

        private void ApplyPendingLayoutReset()
        {
            if (!_resetLayoutPending)
            {
                return;
            }

            _resetLayoutPending = false;
            float maxWidth = Mathf.Max(720f, Screen.width - 20f);
            float maxHeight = Mathf.Max(520f, Screen.height - 20f);
            float width = Mathf.Clamp(
                DefaultWindowWidth,
                Mathf.Min(MinWindowWidth, maxWidth),
                maxWidth);
            float height = Mathf.Clamp(
                DefaultWindowHeight,
                Mathf.Min(MinWindowHeight, maxHeight),
                maxHeight);
            _windowRect = new Rect(
                Mathf.Max(0f, (Screen.width - width) * 0.5f),
                Mathf.Max(0f, (Screen.height - height) * 0.5f),
                width,
                height);
            SaveWindowRect();
        }

        private void DrawResizeGrip(Rect rect)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            Color previous = GUI.color;
            GUI.color = new Color(
                _themeAccent.r,
                _themeAccent.g,
                _themeAccent.b,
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

        private void HandleResize()
        {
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
                float maxWidth = Mathf.Max(720f, Screen.width - 20f);
                float maxHeight = Mathf.Max(520f, Screen.height - 20f);
                _windowRect.width = Mathf.Clamp(
                    _windowRect.width + Event.current.delta.x,
                    Mathf.Min(MinWindowWidth, maxWidth),
                    maxWidth);
                _windowRect.height = Mathf.Clamp(
                    _windowRect.height + Event.current.delta.y,
                    Mathf.Min(MinWindowHeight, maxHeight),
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

        private void RestoreCursor()
        {
            Cursor.visible = _prevCursorVisible;
            Cursor.lockState = _prevCursorLock;
            _cursorSaved = false;
        }

        private static bool ShortcutPressed(KeyboardShortcut shortcut)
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

        public ReportEntry[] BuildInputUiReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            string selectedName;
            string selectedType;
            DescribeSelectedObject(out selectedName, out selectedType);
            AddInputReportEntry(
                entries,
                "Settings Key",
                _windowKey != null ? _windowKey.Value.ToString() : "none");
            AddInputReportEntry(entries, "Settings Open", _open);
            AddInputReportEntry(entries, "Settings GUI Drawn", _guiDrawLogged);
            AddInputReportEntry(
                entries,
                "Binding Capture",
                _bindingShortcutEntry != null
                    ? _bindingShortcutEntry.Definition.Section + "/" +
                      _bindingShortcutEntry.Definition.Key
                    : "none");
            AddInputReportEntry(
                entries,
                "Inside Input Field",
                InputFieldChecker.InsideInputField);
            AddInputReportEntry(entries, "Selected UI Object", selectedName);
            AddInputReportEntry(entries, "Selected UI Type", selectedType);
            AddInputReportEntry(entries, "Chat Open", IsChatOpen());
            AddInputReportEntry(entries, "Cursor Visible", Cursor.visible);
            AddInputReportEntry(
                entries,
                "Cursor Lock",
                Cursor.lockState.ToString());
            AddInputReportEntry(
                entries,
                "Last Hotkey Attempt",
                string.IsNullOrEmpty(_lastHotkeyAttempt)
                    ? "none"
                    : _lastHotkeyAttempt);
            AddInputReportEntry(
                entries,
                "Scene",
                SceneManager.GetActiveScene().name);
            return entries.ToArray();
        }

        private static void AddInputReportEntry(
            List<ReportEntry> entries,
            string key,
            object value)
        {
            entries.Add(
                new ReportEntry(
                    key,
                    value != null ? value.ToString() : string.Empty));
        }

        public void ClearGameplayInputFocus()
        {
            string selectedName = "none";
            string selectedType = "none";
            bool cleared = false;
            try
            {
                EventSystem system = EventSystem.current;
                GameObject selected = system != null
                    ? system.currentSelectedGameObject
                    : null;
                if (selected != null)
                {
                    selectedName = selected.name;
                    selectedType = DescribeInputComponentType(selected);
                    selected.SendMessage(
                        "DeactivateInputField",
                        SendMessageOptions.DontRequireReceiver);
                    system.SetSelectedGameObject(null);
                    cleared = true;
                }
            }
            catch (Exception exception)
            {
                _log?.Invoke(
                    "Settings focus clear failed: " + exception.Message);
            }

            bool chatClosed = TryCloseChat();
            _log?.Invoke(
                "Settings focus cleared: selected='" + selectedName +
                "' (" + selectedType + ") cleared=" + cleared +
                " chatClosed=" + chatClosed);
            _recordTesterLog?.Invoke(
                "Settings focus: selected='" + selectedName +
                "' cleared=" + cleared + " chatClosed=" + chatClosed);
        }

        private static void DescribeSelectedObject(
            out string name,
            out string typeName)
        {
            name = "none";
            typeName = "none";
            EventSystem system = EventSystem.current;
            GameObject selected = system != null
                ? system.currentSelectedGameObject
                : null;
            if (selected == null)
            {
                return;
            }

            name = selected.name;
            typeName = DescribeInputComponentType(selected);
        }

        private static string DescribeInputComponentType(GameObject gameObject)
        {
            if (gameObject == null)
            {
                return "none";
            }

            Component[] components = gameObject.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component == null)
                {
                    continue;
                }

                string typeName = component.GetType().Name;
                if (typeName.IndexOf(
                        "InputField",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return typeName;
                }
            }

            return "GameObject";
        }

        private static void EnsureChatReflection()
        {
            if (_chatReflectionInitialized)
            {
                return;
            }

            _chatReflectionInitialized = true;
            try
            {
                _chatBoxType = Type.GetType("ChatBox, Assembly-CSharp");
                if (_chatBoxType == null)
                {
                    return;
                }

                _chatCloseMethod = _chatBoxType.GetMethod(
                    "CloseChat",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
            }
            catch
            {
                _chatBoxType = null;
                _chatCloseMethod = null;
            }
        }

        private static bool IsChatOpen()
        {
            EnsureChatReflection();
            if (_chatBoxType == null)
            {
                return false;
            }

            UnityEngine.Object[] chats =
                UnityEngine.Object.FindObjectsByType(_chatBoxType, FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < chats.Length; i++)
            {
                Component chat = chats[i] as Component;
                if (chat != null && chat.gameObject.activeInHierarchy)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryCloseChat()
        {
            EnsureChatReflection();
            if (_chatBoxType == null || _chatCloseMethod == null)
            {
                return false;
            }

            bool closed = false;
            UnityEngine.Object[] chats =
                UnityEngine.Object.FindObjectsByType(_chatBoxType, FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < chats.Length; i++)
            {
                Component chat = chats[i] as Component;
                if (chat == null || !chat.gameObject.activeInHierarchy)
                {
                    continue;
                }

                try
                {
                    _chatCloseMethod.Invoke(chat, null);
                    closed = true;
                }
                catch
                {
                }
            }

            return closed;
        }

        private void DrawSeparator()
        {
            Rect rect = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true));
            Color previous = GUI.color;
            GUI.color = new Color(
                _themeAccent.r,
                _themeAccent.g,
                _themeAccent.b,
                0.55f * previous.a);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void EnsureStyles()
        {
            if (_labelStyle != null)
            {
                return;
            }

            _windowTexture = CreateSolidTexture("STA Window");
            _fieldTexture = CreateSolidTexture("STA Field");
            _trackTexture = CreateSolidTexture("STA Track");
            _thumbTexture = CreateSolidTexture("STA Thumb");
            _accentTexture = CreateSolidTexture("STA Accent");

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };
            _sectionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft
            };
            _smallWrapStyle = new GUIStyle(_smallStyle)
            {
                wordWrap = true
            };
            _rowStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _windowStyle = new GUIStyle(GUI.skin.window)
            {
                border = new RectOffset(4, 4, 22, 4)
            };
            _fieldStyle = new GUIStyle(GUI.skin.textField)
            {
                padding = new RectOffset(5, 5, 3, 3)
            };
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                padding = new RectOffset(6, 6, 3, 3)
            };
            _activeButtonStyle = new GUIStyle(_buttonStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _swatchButtonStyle = new GUIStyle(_buttonStyle);
            _swatchButtonStyle.normal.background = Texture2D.whiteTexture;
            _swatchButtonStyle.hover.background = Texture2D.whiteTexture;
            _swatchButtonStyle.active.background = Texture2D.whiteTexture;
            _swatchButtonStyle.onNormal.background = Texture2D.whiteTexture;
            _swatchButtonStyle.normal.textColor = Color.black;
            _swatchButtonStyle.hover.textColor = Color.black;
            _swatchButtonStyle.active.textColor = Color.black;
            _swatchButtonStyle.onNormal.textColor = Color.black;
            _tabStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                padding = new RectOffset(4, 4, 3, 3)
            };
            _sliderStyle = new GUIStyle(GUI.skin.horizontalSlider)
            {
                fixedHeight = 7,
                margin = new RectOffset(2, 2, 4, 4)
            };
            _sliderThumbStyle = new GUIStyle(GUI.skin.horizontalSliderThumb)
            {
                fixedWidth = 11,
                fixedHeight = 17
            };
            _guideStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft
            };
            UpdateThemeStyles();
        }

        private void ResolveModeEntry()
        {
            _modeEntry = FindEntry<SeeThroughMode>("General", "Mode");
        }

        private void SetVisionModeFromUi(SeeThroughMode mode)
        {
            if (_modeEntry == null)
            {
                ResolveModeEntry();
            }

            if (_modeEntry == null || _modeEntry.Value == mode)
            {
                return;
            }

            SetEntryValue(_modeEntry, mode);
            ShowStatus("Vision mode: " + ModeNames.DisplayName(mode));
        }

        private void ResolveThemeEntries()
        {
            _colorPresetEntry = FindEntry<ColorPreset>("Colors", "Color Preset");
            _themeAccentEntry = FindEntry<Color>("UI Theme", "Accent Color");
            _themeTextEntry = FindEntry<Color>("UI Theme", "Text Color");
            _themeWindowEntry = FindEntry<Color>("UI Theme", "Window Color");
            _themeFieldEntry = FindEntry<Color>("UI Theme", "Field Color");
            _themeTrackEntry = FindEntry<Color>("UI Theme", "Slider Track Color");
            _themeThumbEntry = FindEntry<Color>("UI Theme", "Slider Thumb Color");
            _themeFontScaleEntry = FindEntry<float>("UI Theme", "Font Scale");
        }

        private ConfigEntry<T> FindEntry<T>(string section, string key)
        {
            ConfigEntryBase entry = FindEntryBase(section, key);
            return entry as ConfigEntry<T>;
        }

        private void UpdateThemeStyles()
        {
            Font bodyFont = StaUi.BodyFont;
            Font headerFont = StaUi.HeaderFont != null
                ? StaUi.HeaderFont
                : bodyFont;
            Font valueFont = StaUi.ValueFont != null
                ? StaUi.ValueFont
                : bodyFont;
            if (_labelStyle != null) _labelStyle.font = bodyFont;
            if (_smallStyle != null) _smallStyle.font = bodyFont;
            if (_smallWrapStyle != null) _smallWrapStyle.font = bodyFont;
            if (_rowStyle != null) _rowStyle.font = valueFont;
            if (_fieldStyle != null) _fieldStyle.font = valueFont;
            if (_buttonStyle != null) _buttonStyle.font = bodyFont;
            if (_activeButtonStyle != null) _activeButtonStyle.font = bodyFont;
            if (_swatchButtonStyle != null) _swatchButtonStyle.font = bodyFont;
            if (_tabStyle != null) _tabStyle.font = bodyFont;
            if (_guideStyle != null) _guideStyle.font = bodyFont;
            if (_windowStyle != null) _windowStyle.font = headerFont;
            if (_sectionStyle != null) _sectionStyle.font = headerFont;

            Color accent = _themeAccentEntry != null
                ? _themeAccentEntry.Value
                : new Color(0.08f, 1f, 0.22f, 1f);
            Color text = _themeTextEntry != null
                ? _themeTextEntry.Value
                : new Color(0.82f, 0.95f, 0.86f, 1f);
            Color window = _themeWindowEntry != null
                ? _themeWindowEntry.Value
                : new Color(0.012f, 0.032f, 0.024f, 0.965f);
            Color field = _themeFieldEntry != null
                ? _themeFieldEntry.Value
                : new Color(0.04f, 0.08f, 0.06f, 1f);
            Color track = _themeTrackEntry != null
                ? _themeTrackEntry.Value
                : new Color(0.05f, 0.11f, 0.08f, 1f);
            Color thumb = _themeThumbEntry != null
                ? _themeThumbEntry.Value
                : new Color(0.08f, 1f, 0.22f, 1f);
            float fontScale = _themeFontScaleEntry != null
                ? Mathf.Clamp(_themeFontScaleEntry.Value, 0.8f, 1.5f)
                : 1f;

            bool changed =
                !_themeInitialized ||
                accent != _themeAccent ||
                text != _themeText ||
                window != _themeWindow ||
                field != _themeField ||
                track != _themeTrack ||
                thumb != _themeThumb ||
                !Mathf.Approximately(fontScale, _themeFontScale);

            _themeInitialized = true;
            _themeAccent = accent;
            _themeText = text;
            _themeWindow = window;
            _themeField = field;
            _themeTrack = track;
            _themeThumb = thumb;
            _themeFontScale = fontScale;

            if (changed)
            {
                SetTextureColor(_windowTexture, window);
                SetTextureColor(_fieldTexture, field);
                SetTextureColor(_trackTexture, track);
                SetTextureColor(_thumbTexture, thumb);
                SetTextureColor(_accentTexture, accent);
            }

            int baseSize = Mathf.Max(9, Mathf.RoundToInt(12f * fontScale));
            _labelStyle.fontSize = baseSize;
            _labelStyle.normal.textColor = text;
            _sectionStyle.fontSize = baseSize;
            _sectionStyle.normal.textColor = accent;
            _smallStyle.fontSize = Mathf.Max(8, baseSize - 1);
            _smallStyle.normal.textColor = Color.Lerp(text, window, 0.35f);
            _smallWrapStyle.fontSize = _smallStyle.fontSize;
            _smallWrapStyle.normal.textColor = _smallStyle.normal.textColor;
            _rowStyle.fontSize = baseSize;
            _rowStyle.normal.textColor = text;
            _guideStyle.fontSize = baseSize;
            _guideStyle.normal.textColor = text;

            _windowStyle.normal.background = _windowTexture;
            _windowStyle.onNormal.background = _windowTexture;
            _windowStyle.normal.textColor = accent;
            _windowStyle.onNormal.textColor = accent;
            _windowStyle.fontSize = Mathf.Max(10, baseSize + 1);
            _windowStyle.fontStyle = FontStyle.Bold;

            _fieldStyle.normal.background = _fieldTexture;
            _fieldStyle.focused.background = _fieldTexture;
            _fieldStyle.normal.textColor = text;
            _fieldStyle.focused.textColor = text;
            _fieldStyle.fontSize = baseSize;

            _buttonStyle.normal.background = _fieldTexture;
            _buttonStyle.hover.background = _accentTexture;
            _buttonStyle.active.background = _accentTexture;
            _buttonStyle.normal.textColor = text;
            _buttonStyle.hover.textColor = window;
            _buttonStyle.active.textColor = window;
            _buttonStyle.fontSize = baseSize;
            _activeButtonStyle.normal.background = _accentTexture;
            _activeButtonStyle.hover.background = _accentTexture;
            _activeButtonStyle.active.background = _accentTexture;
            _activeButtonStyle.focused.background = _accentTexture;
            _activeButtonStyle.normal.textColor = window;
            _activeButtonStyle.hover.textColor = window;
            _activeButtonStyle.active.textColor = window;
            _activeButtonStyle.focused.textColor = window;
            _activeButtonStyle.fontSize = baseSize;

            _tabStyle.normal.background = _fieldTexture;
            _tabStyle.onNormal.background = _accentTexture;
            _tabStyle.hover.background = _accentTexture;
            _tabStyle.active.background = _accentTexture;
            _tabStyle.normal.textColor = text;
            _tabStyle.onNormal.textColor = window;
            _tabStyle.hover.textColor = window;
            _tabStyle.active.textColor = window;
            _tabStyle.fontSize = baseSize;

            _sliderStyle.normal.background = _trackTexture;
            _sliderStyle.hover.background = _trackTexture;
            _sliderStyle.active.background = _trackTexture;
            _sliderThumbStyle.normal.background = _thumbTexture;
            _sliderThumbStyle.hover.background = _accentTexture;
            _sliderThumbStyle.active.background = _accentTexture;
        }

        private static Texture2D CreateSolidTexture(string name)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            return texture;
        }

        private static void SetTextureColor(Texture2D texture, Color color)
        {
            if (texture == null)
            {
                return;
            }

            texture.SetPixel(0, 0, color);
            texture.Apply();
        }

        private float DrawSlider(float value, float min, float max, float width = 0f)
        {
            if (_sliderStyle == null || _sliderThumbStyle == null)
            {
                return GUILayout.HorizontalSlider(value, min, max);
            }

            return width > 0f
                ? GUILayout.HorizontalSlider(
                    value,
                    min,
                    max,
                    _sliderStyle,
                    _sliderThumbStyle,
                    GUILayout.Width(width))
                : GUILayout.HorizontalSlider(
                    value,
                    min,
                    max,
                    _sliderStyle,
                    _sliderThumbStyle);
        }
    }
}
