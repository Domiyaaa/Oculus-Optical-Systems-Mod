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
    internal sealed partial class SettingsWindow
    {
        private const int WindowId = 0x5EA7C1;
        private const float LabelWidth = 240f;
        private const float RowHeight = 22f;

        private static readonly string[] Tabs =
        {
            "General", "Vision", "FLIR", "Startup", "Colors", "HMD",
            "AR Canopy",
            "Targets",
            "Targeting Pod", "Onboard Defense", "Turret", "Zoom",
            "Controls", "Editor", "Advanced", "Guide"
        };

        private static readonly string[][] TabGroups =
        {
            new[]
            {
                "General", "HMD", "Vision", "FLIR", "Startup", "Colors",
            },
            new[] { "Targets", "Targeting Pod", "Onboard Defense", "Turret", "Zoom" },
            new[] { "Controls", "Editor" },
            new[] { "Advanced", "AR Canopy", "Guide" }
        };

        private static readonly string[] TabGroupNames =
        {
            "DISPLAY", "WORLD", "INPUT", "SYSTEM"
        };

        private static readonly string[] TabTips =
        {
            "General: master toggle, feed/hotkey bindings, HUD visibility, feed options, reset, and performance profile.",
            "Vision: Off/FLIR/CCTV/Light Amp selection, CCTV color tone, and Light Amp auto exposure.",
            "FLIR: auto exposure, tone mapping, palette, noise, blur, and sensor look.",
            "Startup: feed startup effect, timing, and per-aircraft startup overrides.",
            "Colors: full palettes and individual FLIR, HMD, target, contour, gimbal, zoom, and UI colors.",
            "HMD: frame shape, window size/position, full cockpit overlay, and helmet projection.",
            "AR Canopy: rendered-cockpit vision feed overlay with an optional additive HUD, gauges, ODS, and target markers. The normal game HUD stays visible.",
            "Targets: target outlines, marking filters, scaling, contours, and the F8 editor link.",
            "Targeting Pod: compact head-fixed pod display, target tracking with all selected targets, manual 40x zoom, HUD styling/line isolation, panel placement, and INFORMATION/DECLUTTER options.",
            "Onboard Defense: optional top-down ODS sidecar on the HMD or targeting pod display. 10 km across default range, fixed compass rose, blue current heading, range-scaled red missiles, red alert state, and no flare-count duplication. Off by default.",
            "IR Glow: visual-only thermal heat for aircraft, ground vehicles, ships, flares, and explosions, with polarity-colored silhouette fill and fireball contours. Buildings are excluded.",
            "Turret: gimbal display, aircraft tokens, plan view, and sizer options.",
            "Zoom: optical pod aircraft, zoom steps, keys, and per-aircraft overrides.",
            "Controls: HOTAS/keyboard bindings and day/night/auto control presets.",
            "Editor: crosshair editor link, PNG marker path, and pause-while-editing.",
            "Advanced: diagnostics, performance stats, JSON export, tester console, and hidden config access.",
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

        private sealed class ControlActionRow
        {
            public string Group;
            public string Label;
            public string Section;
            public string Key;
            public HotasAction? Action;
        }

        private static readonly ControlActionRow[] ControlRows =
        {
            new ControlActionRow
            {
                Group = "Vision & Zoom",
                Label = "Cycle Vision Mode",
                Section = "General",
                Key = "Toggle Key",
                Action = HotasAction.ToggleFlir
            },
            new ControlActionRow
            {
                Group = "Vision & Zoom",
                Label = "Reset Colors",
                Section = "General",
                Key = "Reset Colors Key",
                Action = HotasAction.ResetColors
            },
            new ControlActionRow
            {
                Group = "Vision & Zoom",
                Label = "Zoom In (held)",
                Section = "Zoom",
                Key = "Zoom In Key",
                Action = HotasAction.ZoomIn
            },
            new ControlActionRow
            {
                Group = "Vision & Zoom",
                Label = "Zoom Out (held)",
                Section = "Zoom",
                Key = "Zoom Out Key",
                Action = HotasAction.ZoomOut
            },
            new ControlActionRow
            {
                Group = "Vision & Zoom",
                Label = "Reset Zoom",
                Section = "Zoom",
                Key = "Zoom Reset Key",
                Action = HotasAction.ZoomReset
            },
            new ControlActionRow
            {
                Group = "Editor",
                Label = "Crosshair Editor",
                Section = "Crosshair Editor",
                Key = "Editor Key",
                Action = HotasAction.CrosshairEditor
            },
            new ControlActionRow
            {
                Group = "Editor",
                Label = "Reload PNG",
                Section = "Crosshair Editor",
                Key = "Reload PNG Key",
                Action = HotasAction.ReloadPng
            },
            new ControlActionRow
            {
                Group = "Interface",
                Label = "Open Settings",
                Section = "General",
                Key = "Settings Key",
                Action = null
            },
            new ControlActionRow
            {
                Group = "Interface",
                Label = "Tester Console",
                Section = "Advanced",
                Key = "Tester Console Key",
                Action = null
            },
            new ControlActionRow
            {
                Group = "Presets",
                Label = "Preset Day",
                Section = "Controls",
                Key = "Preset Day Key",
                Action = null
            },
            new ControlActionRow
            {
                Group = "Presets",
                Label = "Preset Night",
                Section = "Controls",
                Key = "Preset Night Key",
                Action = null
            },
            new ControlActionRow
            {
                Group = "Presets",
                Label = "CCTV Mode",
                Section = "Controls",
                Key = "CCTV Mode Key",
                Action = null
            },
            new ControlActionRow
            {
                Group = "Presets",
                Label = "Light Amp Mode",
                Section = "Controls",
                Key = "Light Amp Mode Key",
                Action = null
            }
        };

        private static Type _chatBoxType;
        private static MethodInfo _chatCloseMethod;
        private static bool _chatReflectionInitialized;

        private static readonly HashSet<string> AdvancedEntries =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "General/Log Renderer Report",
                "Advanced/Show Performance Stats"
            };

        private static readonly HashSet<string> HiddenEntries =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "General/Quick Actions",
                "HMD Window/Cockpit Overlay",
                "FLIR/Day Preset Snapshot",
                "FLIR/Night Preset Snapshot",
                "IR Glow/Color",
                "IR Glow/Softness",
                "IR Glow/Thermal Contours",
                "IR Glow/Contour Color",
                "IR Glow/Contour Opacity",
                "IR Glow/Contour Bands",
                "IR Glow/Contour Thickness",
                "Sensor Effects/Dead Pixel Density",
                "Targets/Target Outline Style",
                "Targets/Target Contour Scope",
                "Targets/Target Contour Color",
                "Targets/Target Contour Thickness",
                "Targets/Target Contour Opacity",
                "Targets/Contour Mask Flip Y",
                "Targets/Contour Smoothing",
                "Targets/Keep Previous Contours",
                "Advanced/Startup Replay 6.5 Migrated",
                "Targets/Max Contour Targets",
                "Startup/Aircraft Overrides",
                "Zoom/Aircraft Overrides",
                "Zoom/Add Optical Pod Aircraft",
                "Turret Gimbal/Add Turret Gimbal Aircraft",
                "Colors/Color Preset",
                "Targets/Enemies Only",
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
                "Controls/Preset Auto Key",
                "HMD Frame/Legacy Frame Opacity",
                "HMD Window/Window Width",
                "HMD Window/Window Height",
                "HMD Window/Window Offset X",
                "HMD Window/Window Offset Y",
                "Advanced/Window Pixels Migrated",
                "Advanced/Zoom Corner Migrated",
                "Advanced/Standard Clarity Migrated",
                "Advanced/Window Pixel Repair Done",
                "Advanced/Exposure Defaults Migrated",
                "Advanced/Tester Console Key",
                "Advanced/HMD FOV Migrated",
                "Advanced/HMD FOV Migration Repaired",
                "Advanced/HMD FOV Migration Revision",
                "Advanced/Adaptive FPS Default Migrated",
                "Advanced/Light Amp Full Color Migrated",
                "Advanced/Pod HUD Box Style Migrated",
                "Advanced/Pod HUD Color Preset Initialized",
                "Advanced/Pod Edge Cues Migrated",
                "Advanced/Pod 4.2.5 Defaults Migrated",
                "Advanced/Pod TD Cursor 4.3.1 Migrated",
                "Advanced/ODS 4.3.1 Defaults Migrated",
                "Advanced/Nuke Defaults Revision",
                "Advanced/Vulkan Performance Applied",
                "Advanced/Vulkan Performance Revision",
                "FLIR/Auto Exposure Min",
                "FLIR/Auto Exposure Max",
                "FLIR/Auto Exposure Target",
                "FLIR/Auto Exposure Night Target",
                "FLIR/Auto Exposure Min EV",
                "FLIR/Auto Exposure Max EV",
                "FLIR/Auto Exposure Center Weight",
                "FLIR/Auto Exposure Brighten Speed",
                "FLIR/Auto Exposure Darken Speed",
                "FLIR/Auto Exposure Palette Compensation",
                "FLIR/Low Light Mode",
                "FLIR/Night Gain",
                "FLIR/Shadow Lift",
                "FLIR/Highlight Rolloff",
                "FLIR/Black Clip",
                "FLIR/Environment Auto",
                "FLIR/Auto Tone Mode",
                "FLIR/Auto Dawn Time",
                "FLIR/Auto Dusk Time",
                "AR Canopy/Enemy Air Marker Shape",
                "AR Canopy/Enemy Ground Marker Shape",
                "AR Canopy/Friendly Air Marker Shape",
                "AR Canopy/Friendly Ground Marker Shape",
                "AR Canopy/Locked Marker Shape",
                "AR Canopy/Marker Size",
                "AR Canopy/Marker Thickness",
                "AR Canopy/Marker Gap",
                "AR Canopy/Marker Opacity",
                "AR Canopy/Enemy Air Marker Color",
                "AR Canopy/Enemy Ground Marker Color",
                "AR Canopy/Friendly Marker Color",
                "AR Canopy/Locked Marker Color",
                "AR Canopy/Preset Marker Colors",
                "AR Canopy/Show Friendly Markers",
                "AR Canopy/Show Ground Markers",
                "AR Canopy/Show Target Name",
                "AR Canopy/Show Target Range",
                "AR Canopy/Show Target Type",
                "AR Canopy/Show LOCKED Label",
                "AR Canopy/Gun Sight Mode",
                "AR Canopy/Target Label Scale",
                "AR Canopy/Show Hitmarker",
                "AR Canopy/Hitmarker Color",
                "AR Canopy/Hitmarker Size",
                "AR Canopy/Hitmarker Thickness",
                "AR Canopy/Hitmarker Opacity",
                "AR Canopy/Hitmarker Duration",
                "AR Canopy/Gun Sight Mode",
                "AR Canopy/Boresight Shape",
                "AR Canopy/Boresight Size",
                "AR Canopy/Boresight Thickness",
                "AR Canopy/Boresight Gap",
                "AR Canopy/Boresight Color",
                "AR Canopy/Pipper Shape",
                "AR Canopy/Pipper Size",
                "AR Canopy/Pipper Thickness",
                "AR Canopy/Pipper Color",
                "AR Canopy/Gun Sight Line",
                "AR Canopy/Gun Sight Line Thickness",
                "AR Canopy/Gun Sight Line Color",
                "AR Canopy/Gun Sight Snap Pixels",
                "AR Canopy/Gun Sight SHOOT Color",
                "AR Canopy/Gun Sight Opacity"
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
        private readonly Action<string> _addTurretAircraft;
        private readonly Action<ColorPreset> _applyColorPreset;
        private readonly Action _resetFlirTone;
        private readonly Action _resetNukeDefaults;
        private readonly Action _exportJsonReport;
        private readonly Action _openTesterConsole;
        private readonly Func<string> _getAutoExposureStatus;
        private readonly Func<string> _getVisionStatus;
        private readonly Action<string> _recordTesterLog;
        private readonly Action _replayStartup;
        public ConfigEntry<string> StartupSfxPathEntry { get; set; }
        public Action TestStartupSfx { get; set; }
        public Action RefreshStartupSfxFiles { get; set; }
        public Func<IList<string>> StartupSfxFiles { get; set; }
        public Func<string> StartupSfxStatus { get; set; }
        private Vector2 _startupSfxScroll;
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
        private readonly Dictionary<ConfigEntryBase, string> _colorBuffers =
            new Dictionary<ConfigEntryBase, string>();

        private Rect _windowRect = new Rect(480f, 55f, 1120f, 820f);
        private Vector2 _scroll;
        private Vector2 _aircraftScroll;
        private bool _open;
        private bool _closing;
        private bool _resizing;
        private bool _cursorSaved;
        private bool _prevCursorVisible;
        private CursorLockMode _prevCursorLock;
        private bool _dirty;
        private float _saveAt;
        private float _statusUntil;
        private string _status = string.Empty;
        private WindowAnimator _menuAnimator;
        private TooltipController _tooltipController;
        private string _lastTooltip = string.Empty;
        private bool _guiDrawLogged;
        private bool _pendingGuiFocusClear;
        private string _lastHotkeyAttempt = string.Empty;

        private string _tab = "General";
        private string _search = string.Empty;
        private float _tabChangedAt = -10f;
        private bool _showAllColorPresets;
        private bool _confirmResetAll;
        private ConfigEntryBase _openEnum;
        private ConfigEntryBase _bindingShortcutEntry;
        private ConfigEntryBase _expandedColorEntry;

        public ConfigEntry<MenuMode> MenuModeEntry { get; set; }
        private MenuMode CurrentMenuMode =>
            MenuModeEntry != null ? MenuModeEntry.Value : MenuMode.Simple;

        private string _aircraftPicker;
        private string _selectedAircraft = string.Empty;

        private StartupEffect _startupEditEffect = StartupEffect.PixelFade;
        private float _startupEditDuration = 1f;
        private float _startupEditPixelScale = 0.02f;
        private StartupCurve _startupEditCurve = StartupCurve.Smooth;

        private float _zoomEditMaxZoom = 10f;
        private float _zoomEditResolution = 0.3f;
        private FlirFilterMode _zoomEditFilter = FlirFilterMode.Point;
        private bool _zoomEditPixelation = true;
        private float _zoomEditMaxPixelScale = 0.05f;
        private float _zoomEditPixelStart = 1.5f;
        private ZoomCurve _zoomEditCurve = ZoomCurve.Linear;

        private GUIStyle _labelStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _rowStyle;
        private GUIStyle _windowStyle;
        private GUIStyle _fieldStyle;
        private GUIStyle _buttonStyle;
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
            Action<string> addTurretAircraft,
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
            _addTurretAircraft = addTurretAircraft;
            _applyColorPreset = applyColorPreset;
            _resetFlirTone = resetFlirTone;
            _resetNukeDefaults = resetNukeDefaults;
            _exportJsonReport = exportJsonReport;
            _openTesterConsole = openTesterConsole;
            _menuAnimator = menuAnimation != null &&
                            menuAnimation.F10Enabled.Value
                ? new WindowAnimator(menuAnimation, true)
                : null;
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

            _windowRect.x = Mathf.Max(
                420f,
                PlayerPrefs.GetFloat("STA.Settings.X", _windowRect.x));
            _windowRect.y = PlayerPrefs.GetFloat("STA.Settings.Y", _windowRect.y);
            _windowRect.width = Mathf.Max(
                1000f,
                PlayerPrefs.GetFloat("STA.Settings.W", _windowRect.width));
            _windowRect.height = Mathf.Max(
                700f,
                PlayerPrefs.GetFloat("STA.Settings.H", _windowRect.height));
        }

        public bool IsOpen => _open;

        public void Update()
        {
            KeyboardShortcut shortcut = _windowKey.Value;
            bool rawDown = false;
            try
            {
                rawDown = shortcut.MainKey != KeyCode.None &&
                          Input.GetKeyDown(shortcut.MainKey);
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
            _hotas?.SetDiagnosticsActive(
                _open &&
                string.Equals(_tab, "Controls", StringComparison.Ordinal));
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
            _menuAnimator?.Open();
            _cursorSaved = true;
            _prevCursorVisible = Cursor.visible;
            _prevCursorLock = Cursor.lockState;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            ClearGameplayInputFocus();
            _guiDrawLogged = false;
            _pendingGuiFocusClear = true;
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
            _hotas?.CancelCapture();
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
            RestoreCursor();
        }

        public void ShowStatus(string message)
        {
            _status = message ?? string.Empty;
            _statusUntil = Time.unscaledTime + 5f;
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

            EnsureStyles();
            UpdateThemeStyles();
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
                Mathf.Min(900f, maxWidth),
                maxWidth);
            _windowRect.height = Mathf.Clamp(
                _windowRect.height,
                Mathf.Min(620f, maxHeight),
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
            if (_fieldStyle != null)
            {
                GUI.skin.textField = _fieldStyle;
            }

            if (_buttonStyle != null)
            {
                GUI.skin.button = _buttonStyle;
            }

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
                    "See-Through Airframe - Settings (F10)",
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
            }

            _tooltipController?.Draw(_lastTooltip);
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
                    "F1 = quick actions",
                    "F1 opens Crosshair Settings, Settings, and Vision Mode."),
                _smallStyle);
            GUILayout.FlexibleSpace();
            DrawMenuModeSwitch();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label(
                new GUIContent(
                    "Search",
                    "Filter every config entry by key or description across all tabs."),
                _labelStyle,
                GUILayout.Width(54f));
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
            bool simpleMode = IsSimpleMode();
            if (simpleMode &&
                Array.IndexOf(SimpleTabs, _tab) < 0)
            {
                _tab = "Home";
            }
            else if (!simpleMode &&
                     Array.IndexOf(Tabs, _tab) < 0)
            {
                _tab = "General";
            }

            DrawTabSidebar(simpleMode);
            GUILayout.EndVertical();
            GUILayout.Space(8f);
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            Color previousContentColor = GUI.color;
            float contentAlpha = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(
                    (Time.unscaledTime - _tabChangedAt) / 0.12f));
            GUI.color = new Color(1f, 1f, 1f, contentAlpha);
            _scroll = GUILayout.BeginScrollView(_scroll, false, true);

            if (!string.IsNullOrEmpty(_search))
            {
                DrawSearchResults();
            }
            else if (simpleMode)
            {
                DrawSimplePage(_tab);
            }
            else
            {
                DrawTabExtras(_tab);
                if (!string.Equals(_tab, "Guide", StringComparison.Ordinal) &&
                    !string.Equals(_tab, "Controls", StringComparison.Ordinal))
                {
                    DrawSubsectionToolbar();
                    DrawEntries(GetEntriesForTab(_tab));
                }
            }

            GUILayout.Space(8f);
            GUILayout.EndScrollView();
            GUI.color = previousContentColor;
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label(
                string.IsNullOrEmpty(_status) ? "Changes apply immediately." : _status,
                _smallStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(
                    new GUIContent("Save", "Write all pending configuration changes to disk now."),
                    GUILayout.Width(64f)))
            {
                _config.Save();
                ShowStatus("Settings saved.");
            }

            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            _lastTooltip = GUI.tooltip;
        }

        private static GUIContent[] TabContents()
        {
            GUIContent[] contents = new GUIContent[Tabs.Length];
            for (int i = 0; i < Tabs.Length; i++)
            {
                string tip = i < TabTips.Length ? TabTips[i] : Tabs[i];
                contents[i] = new GUIContent(Tabs[i], tip);
            }

            return contents;
        }

        private void DrawTabSidebar(bool simpleMode)
        {
            string[][] groups = simpleMode
                ? SimpleTabGroups
                : TabGroups;
            string[] groupNames = simpleMode
                ? SimpleTabGroupNames
                : TabGroupNames;
            for (int groupIndex = 0;
                 groupIndex < groups.Length;
                 groupIndex++)
            {
                GUILayout.Label(
                    groupNames[groupIndex],
                    StaUi.SidebarGroup);
                string[] tabs = groups[groupIndex];
                for (int i = 0; i < tabs.Length; i++)
                {
                    string tab = tabs[i];
                    GUIStyle style = _tab == tab
                        ? StaUi.SidebarActive
                        : StaUi.Sidebar;
                    if (GUILayout.Button(
                            new GUIContent(tab, simpleMode ? tab : TabTip(tab)),
                            style,
                            GUILayout.Height(24f)))
                    {
                        SelectTab(tab);
                    }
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
            RefreshSelectedAircraftEdit();
        }

        private static string TabTip(string tab)
        {
            int index = Array.IndexOf(Tabs, tab);
            return index >= 0 && index < TabTips.Length
                ? TabTips[index]
                : tab;
        }

        private void DrawTabExtras(string tab)
        {
            switch (tab)
            {
                case "General":
                    DrawGeneralActions();
                    break;

                case "AR Canopy":
                    GUILayout.Label(
                        "Optional AR Canopy overlay. The HMD is the primary overlay for " +
                        "this mod. Enable AR Canopy is off by default; when enabled, the " +
                        "Reference HUD is available as an option under Canopy HUD. The " +
                        "normal game HUD stays visible unless Reference HUD Enabled is on. " +
                        "AR Canopy is inactive while the targeting pod is active. Marker " +
                        "shapes/colors and the gun sight are on F8 > Markers and Gun Sight. " +
                        "No flight model, G limit, blackout, damage, or physics behavior is changed.",
                        _smallStyle);
                    GUILayout.Space(6f);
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
                        "Auto exposure targets final displayed brightness. " +
                        "Auto Exposure Gain and Exposure Compensation are manual post-AE trims.",
                        _smallStyle);
                    if (GUILayout.Button(
                            new GUIContent(
                                "Reset FLIR Tone",
                                "Restore FLIR gain, contrast, brightness, gamma, black level, and tone defaults."),
                            GUILayout.Width(180f)))
                    {
                        _resetFlirTone?.Invoke();
                        ShowStatus("FLIR tone reset.");
                    }

                    if (GUILayout.Button(
                            new GUIContent(
                                "Reset Nuke Defaults",
                                "Restore 1.5 kt threshold, 10 s duration, 15 Hz frequency, 120 dead pixels, 8 px distortion blocks, and Block style."),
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

                case "Targeting Pod":
                    GUILayout.Label(
                        "Compact head-fixed pod display in a configurable corner. The pod camera tracks the cycleable primary target from the game target list and holds its last line of sight when the target is lost. Auto Acquire provides a provisional enemy when the game target list is empty; it defaults to a 10 km range limit and only selects enemies already revealed/tracked on the map, with a fast acquisition slew. " +
                        "INFORMATION shows flight, navigation, target, target list, laser, and A-G range/time data; DECLUTTER shows only the LOS reticle, target overlay, contour, and optional mode/FOV labels. " +
                        "Pod zoom is manual with the normal = / - keys and Home reset. Cockpit FOV zoom works normally unless Lock Cockpit FOV In TGP is enabled. The toggle (P), submode (O), target cycle (U), lines (I), and reset view (Y) keys are in this Targeting Pod tab. The selected target uses the FLIR contour; other visible enemies use the TD Designator cursor.",
                        _smallStyle);
                    GUILayout.Space(5f);
                    break;

                case "Onboard Defense":
                    GUILayout.Label(
                        "Optional ODS sidecar panel attached to the left edge of the active HMD or targeting pod display. " +
                        "The display uses a fixed compass rose: 0 at the top, labels every 30 degrees, and a blue box for the current absolute heading. " +
                        "The scope is top-down with a default 10 km across range: the outer ring is 5 km from the aircraft and missiles move inward as they approach. " +
                        "Incoming missiles are shown as red markers with a line from the center; beyond-range contacts clamp to the ring with an inbound chevron. " +
                        "The panel is dim when idle and turns red while a missile warning is active. It is OFF by default. " +
                        "No flare count is shown because Nuclear Option already displays it. The ODS hides when the HMD/feed is off and follows the pod panel when the TGP is active.",
                        _smallStyle);
                    GUILayout.Space(5f);
                    break;

                case "Turret":
                    GUILayout.Label("Add aircraft", _sectionStyle);
                    DrawAircraftPicker(
                        "turret",
                        "Add turret gimbal aircraft...",
                        name =>
                        {
                            _addTurretAircraft?.Invoke(name);
                            ShowStatus("Added turret aircraft: " + name);
                        });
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
                    GUILayout.Label(
                        "F10 is the primary settings UI. F1 now provides only the quick " +
                        "actions Crosshair Settings, Settings, and Vision Mode. Raw values " +
                        "remain available here or in the plugin .cfg file.",
                        _smallStyle);
                    if (GUILayout.Button(new GUIContent("Export JSON Report", "Write a diagnostic JSON report with config, HMD geometry, target state, AE trace, and logs."), GUILayout.Width(240f)))
                    {
                        _exportJsonReport?.Invoke();
                        ShowStatus("Exported tester JSON report.");
                    }

                    if (GUILayout.Button(new GUIContent("Open Master Tester Console (F11)", "Open the live tester console with auto-exposure, HUD, target, and log data."), GUILayout.Width(310f)))
                    {
                        _openTesterConsole?.Invoke();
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
                "gamma, and brightness every 1 second by default. Feeds ignore color presets; HUD still follows them. " +
                "Explosion scanline strength is under IR Glow. F9 cycles modes; CCTV/Light Amp keys are under Controls.",
                _smallStyle);
            GUILayout.Space(4f);
        }

        private void DrawVisionModeButton(
            string label,
            SeeThroughMode mode,
            float width)
        {
            bool current = _modeEntry != null && _modeEntry.Value == mode;
            Color previous = GUI.backgroundColor;
            if (current)
            {
                GUI.backgroundColor = _themeAccent;
            }

            if (GUILayout.Button(
                    label,
                    GUILayout.Width(width)))
            {
                SetVisionModeFromUi(mode);
            }

            GUI.backgroundColor = previous;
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
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label(
                    "Reset all settings to defaults?",
                    _sectionStyle);
                GUILayout.Label(
                    "This resets colors, HMD layout, FLIR tone, targets, contours, turret, zoom, startup, tooltips, crosshair editor config, and aircraft overrides. " +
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
            SetConfigValue("FLIR", "Contour Mask Update Rate", 15f);
            SetConfigValue("Targets", "Target Outline Update Rate", 10f);
            SetConfigValue("Targets", "Target Max Count", 16);
            SetConfigValue("Targets", "Max Contour Targets", 16);
            SetConfigValue("Targets", "Target Contour Resolution Scale", 0.5f);
            _config.Save();
            _dirty = false;
            ShowStatus(
                "Performance profile applied. Adapting to 50 FPS; tune the manual scale if needed.");
            _recordTesterLog?.Invoke(
                "Applied performance profile (Medium clarity, adaptive 50 FPS).");
        }

        private void ResetAllSettingsToDefaults()
        {
            int resetCount = 0;
            int skippedCount = 0;
            try
            {
                ConfigEntryBase[] entries = _config.GetConfigEntries();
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

            string key = entry.Definition.Key ?? string.Empty;
            if (string.Equals(
                    entry.Definition.Section,
                    "Targets",
                    StringComparison.Ordinal) &&
                key.IndexOf("Revision", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            if (!string.Equals(
                    entry.Definition.Section,
                    "Advanced",
                    StringComparison.Ordinal))
            {
                return false;
            }

            return key.IndexOf("Migrat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   key.IndexOf("Repair", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   key.IndexOf("Done", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   key.IndexOf("Revision", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   key.IndexOf("Applied", StringComparison.OrdinalIgnoreCase) >= 0;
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
                "Use Replay Startup Now to preview duration, curve, pixel scale, and the new reveal styles without restarting the game.",
                _smallStyle);

            GUILayout.Space(8f);
            GUILayout.Label("Startup SFX", _sectionStyle);
            GUILayout.Label(
                "Place OGG, WAV, or MP3 files in the startupSFX folder. " +
                "Only relative filenames are accepted. Off by default. " +
                "The Interface mixer volume applies.",
                _smallStyle);
            if (GUILayout.Button(
                    new GUIContent(
                        "Open startupSFX Folder",
                        "Open the startupSFX folder."),
                    GUILayout.Width(180f)))
            {
                try
                {
                    Directory.CreateDirectory(
                        StartupSfxPlayer.SoundRoot);
                    Application.OpenURL(
                        new Uri(
                            StartupSfxPlayer.SoundRoot).AbsoluteUri);
                }
                catch (Exception exception)
                {
                    ShowStatus(
                        "Could not open startupSFX: " +
                        exception.Message);
                }
            }

            IList<string> files = StartupSfxFiles != null
                ? StartupSfxFiles()
                : null;
            if (files != null && files.Count > 0)
            {
                _startupSfxScroll = GUILayout.BeginScrollView(
                    _startupSfxScroll,
                    GUILayout.Height(86f),
                    GUILayout.Width(380f));
                for (int i = 0; i < files.Count; i++)
                {
                    string file = files[i];
                    if (GUILayout.Button(
                            file,
                            GUILayout.Width(360f)))
                    {
                        if (StartupSfxPathEntry != null)
                        {
                            StartupSfxPathEntry.Value = file;
                        }

                        ShowStatus("Selected startup SFX: " + file);
                    }
                }

                GUILayout.EndScrollView();
            }
            else
            {
                GUILayout.Label("No supported audio files found.", _smallStyle);
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent(
                        "Test Startup SFX",
                        "Play the selected startup sound once."),
                    GUILayout.Width(180f)))
            {
                TestStartupSfx?.Invoke();
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Refresh List",
                        "Rescan the startupSFX folder."),
                    GUILayout.Width(110f)))
            {
                RefreshStartupSfxFiles?.Invoke();
            }

            GUILayout.EndHorizontal();

            if (StartupSfxStatus != null)
            {
                GUILayout.Label(
                    "Status: " + StartupSfxStatus(),
                    _smallStyle);
            }

            GUILayout.Space(4f);
        }

        private void DrawColorPresetRow()
        {
            GUILayout.Label("Color preset", _sectionStyle);
            ColorPreset current = _colorPresetEntry != null
                ? _colorPresetEntry.Value
                : ColorPreset.Custom;
            ColorPreset[] all =
                (ColorPreset[])Enum.GetValues(typeof(ColorPreset));
            bool currentIsPrimary =
                Array.IndexOf(PrimaryColorPresets, current) >= 0;

            List<ColorPreset> visible =
                new List<ColorPreset>(PrimaryColorPresets);
            if (!currentIsPrimary && !_showAllColorPresets)
            {
                visible.Add(current);
            }

            DrawPresetGrid(visible, current, 3);

            _showAllColorPresets = GUILayout.Toggle(
                _showAllColorPresets,
                new GUIContent(
                    "More presets",
                    "Show the full legacy palette list, including Cyan, Amber, Magenta, Violet, Lime, Ice, Gold, Teal, Rose, and Monochrome."));
            if (_showAllColorPresets)
            {
                List<ColorPreset> extra = new List<ColorPreset>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (Array.IndexOf(PrimaryColorPresets, all[i]) < 0)
                    {
                        extra.Add(all[i]);
                    }
                }

                DrawPresetGrid(extra, current, 3);
            }

            GUILayout.Label(
                "Primary presets: Green, Blue, Orange, White, and Red. " +
                "More presets keeps the legacy palettes available. " +
                "Color presets also recolor the F10 settings accent, text, sliders, and window. " +
                "Manual color changes switch the preset to Custom.",
                _smallStyle);
        }

        private void DrawPresetGrid(
            List<ColorPreset> presets,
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
                        preset.ToString(),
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
                : "Apply the " + label + " palette to FLIR, frame, targets, contour, gimbal, zoom HUD, and the F10 theme.";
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
                "See-Through Airframe " +
                SeeThroughAirframePlugin.BuildLabel +
                " - Feature Guide",
                _sectionStyle);
            GUILayout.Label(
                "F10 opens in Simple mode by default. Simple mode shows curated " +
                "Home, HMD FLIR, Vision, Targets, Controls, and Help pages. Press the " +
                "Advanced button in the header to reveal the full detailed catalog. " +
                "Search works in both modes and labels results BASIC or ADVANCED. F1 " +
                "provides quick actions: Crosshair Settings, Settings, and Vision Mode.",
                _guideStyle,
                GUILayout.Width(Mathf.Max(500f, _layoutWidth - 70f)));

            DrawTesterGuide();

            DrawGuideSection(
                "Quick start",
                "1. Press F9 to cycle Off, FLIR, CCTV, and Light Amp.\n" +
                "2. Press F10 and use the Home page to apply an HMD preset.\n" +
                "3. Use the Simple HMD FLIR, Vision, and Targets pages for common settings.\n" +
                "4. Press Advanced for detailed FLIR, HMD, performance, and AR Canopy options.\n" +
                "5. Press F8 for the Crosshair Editor, Gun Sight, TGP, and Presets.\n" +
                "6. Press F1 for the quick-action menu; F11 opens the Debug Center.");

            DrawGuideSection(
                "F10 window controls",
                "The F10 and F8 windows open instantly; menu animation was removed. Input is " +
                "ignored; after it finishes, all controls are live. Closing keeps the window visible " +
                "until the close animation finishes, then restores the cursor and game input.\n\n" +
                "Top row: Close closes the window; the F1 label opens the quick-action menu with " +
                "Crosshair Settings, Settings, and Vision Mode; the HOTAS label shows the active capture " +
                "and times out after eight seconds.\n\n" +
                "Search filters every config entry by key or description across all tabs. Clear " +
                "empties the filter and returns to the last tab. The sidebar groups every tab into " +
                "Display, World, Input, and System; General, Vision, FLIR, Startup, Colors, HMD, Targets, IR Glow, " +
                "Turret, Zoom, Controls, Editor, Advanced, and Guide remain available. Save writes all " +
                "pending values immediately; changes otherwise auto-save shortly after you edit them. " +
                "The status line at the bottom shows save/export results.\n\n" +
                "Config rows are generated from every config entry: checkboxes for booleans, text " +
                "fields for strings, sliders or numeric fields for ranges, enum chips for choices, " +
                "RGBA fields for colors, and key-capture buttons for shortcuts. Hover any row or " +
                "button for the follow-cursor tooltip.");

            DrawGuideSection(
                "General and keybinds",
                "Mode selects Off, FLIR, CCTV, or Light Amp. The Controls tab merges every keyboard shortcut and HOTAS " +
                "binding into one row per action. Toggle actions fire once per press; zoom actions stay " +
                "held. Settings changes apply immediately and are saved after a short delay. Notifications " +
                "can be disabled without affecting the HUD.\n\n" +
                "The General tab has two debug/recovery buttons. Apply Performance Profile sets Medium " +
                "clarity, a 0.55 base feed scale, adaptive resolution at 50 FPS, no noise/scanlines, 10 Hz " +
                "target outlines, 5 Hz contours, a 16 target cap, and a 0.5 contour mask scale. Reset All " +
                "Settings to Defaults resets everything except keyboard shortcuts, HOTAS bindings, F10/F8 " +
                "window position/size, and crosshair preset files. Reset logs a tester event and immediately " +
                "saves the defaults.");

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
                "Auto Exposure meters the actual FLIR feed and targets final displayed brightness after " +
                "tone and polarity. Sky pixels are identified from the feed coverage mask and are " +
                "excluded from metering entirely. When the metering region contains only sky, exposure " +
                "holds its last scene value instead of following the sky. Full Frame, Center 50%, and " +
                "Spot 25% select the metering region. Ambient is a fallback lighting estimate.\n\n" +
                "Auto Exposure Gain is a manual multiplier applied after auto exposure. Exposure " +
                "Compensation is a manual EV trim applied after auto exposure. Auto exposure ignores both, " +
                "so they adjust final screen brightness without fighting the AE loop. The FLIR Gain/Contrast " +
                "controls shape the tone curve; auto exposure normalizes average brightness around them.\n\n" +
                "Auto Exposure Debug shows the meter thumbnail, the active region outline, raw and final " +
                "brightness, sky mask fraction, scene/effect sample counts, target mode, polarity, EV, " +
                "and manual gain. Use it to verify that sky is excluded and that sky-only views hold " +
                "exposure. Reset FLIR Tone restores the neutral " +
                "Gain/Contrast/Brightness/Gamma/Black Level/Noise/Scanline baseline without changing exposure settings.\n\n" +
                "The old Auto Exposure Sky Rejection key is retained only for config compatibility and " +
                "is no longer used. Sky is masked by feed coverage, and sky-only views hold the last " +
                "scene exposure. Hot Effects keeps afterburners, heat haze, smoke, contrails, air wake, " +
                "and KROP effects in the HMD FLIR view only. Hot effects are white in White Hot and " +
                "black in Black Hot; wingtip vortices, air wake, contrails, and cool smoke are cold " +
                "and use the opposite polarity. Damage, missile, rocket, explosion, flare, chaff, and " +
                "shattered-aircraft fire smoke stay as normal scene smoke unless Effect Mask " +
                "Damage/Missile Smoke is enabled. Engine heat blur is skipped by the mask when it " +
                "would cover a large part of the feed (Effect Mask Max Heat Blur Size). " +
                "Effects fade from 9 km and are hidden beyond 10 km. The mask uses half resolution at " +
                "low zoom and full feed resolution above about 5x. The AE trace records raw/scene luma, sky fraction, effect samples, target " +
                "mode, EV clamp state, pre/post-polarity signal, target, EV, gains, exposure, and samples.\n\n" +
                "IR Silhouette fills the target mesh with the FLIR polarity color, using a full-resolution " +
                "mask with minimal edge feathering. White Hot fills white; Black Hot fills black. " +
                "Target Contour draws a 1-4 pixel outline around the contour target mesh. " +
                "IR Silhouette Scope and Target Contour Scope select SelectedTarget, TargetList, or AllKnown. " +
                "Only map-visible/spotted units receive fills, and Target Mask Require Line Of Sight hides " +
                "targets blocked by terrain or objects. IR Silhouette Active LOD Only stops zoom-time LOD " +
                "ghosting while culled targets still fall back to all renderers. " +
                "IR Silhouette Buildings includes buildings; Max Range limits the fill. " +
                "Target Contour Thickness, Opacity, and Color control the outline. " +
                "Target Mask Preview shows the raw coverage mask; IR Mask Flip Y corrects vertical mirroring.");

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
                "on the active feed; if FLIR is off, it runs on the next entry. Replay Mode defaults to " +
                "FirstEntryOnly; EveryEntry replays on explicit FLIR entries but never on L camera-view changes " +
                "or AR Canopy toggles. Startup State forces Off, " +
                "FLIR, or the saved state at load. Show Startup Splash draws Oculus.png over the HMD while the " +
                "animation plays, then fades it out over Startup Splash Fade. Startup Splash Scale controls its " +
                "size and Startup Splash Opacity controls how strongly it covers the feed. The PNG lives in the " +
                "plugin folder next to the DLL.\n\n" +
                "Startup SFX is optional and off by default. Place OGG, WAV, or MP3 files in " +
                "BepInEx/plugins/SeeThroughAirframe/startupSFX and choose a relative filename. Absolute paths " +
                "are rejected. Startup SFX Trim is multiplied by the game Interface mixer volume. " +
                "FadeWithAnimation fades the clip with the reveal; LetClipFinish lets it play to the end. " +
                "The F11 Debug Center has the Reload Startup SFX button.\n\n" +
                "Per-aircraft overrides use a loaded aircraft name and override the effect, duration, pixel scale, " +
                "and curve. Select an aircraft in the Startup tab and add/update the override. The new reveal style " +
                "parameters remain global.\n\n" +
                "Menu animation has been removed. F10 and F8 open and close immediately; " +
                "there is no fade, pixel reveal, slide, scale, or flicker, and no " +
                "menu-animation settings are shown.");

            DrawGuideSection(
                "Hover tooltips",
                "Hover a config row or supported control to show a follow-cursor explanation after the configured " +
                "delay. Tooltips show the feature name, description, current value, default, range/options, and " +
                "button action. Delay, cursor offset, maximum width, font size, and background opacity are configurable " +
                "under Hover Tooltip. Tooltips hide during key/HOTAS capture, dragging, resizing, and modal overlap, " +
                "and stay inside the screen.");

            DrawGuideSection(
                "Colors and UI theme",
                "Color Preset applies a complete HUD palette (FLIR, frame, targets, contour, gimbal, zoom HUD) " +
                "and the F10 settings theme. Primary presets are Custom, Green, Blue, Orange, White, and Red. " +
                "More presets reveals the legacy palettes: Cyan, Amber, Magenta, Violet, Lime, Ice, Gold, Teal, " +
                "Rose, and Monochrome. The Colors tab contains individual FLIR, HMD, target, contour, gimbal, " +
                "zoom HUD, and UI colors. Manual color changes switch the preset to Custom. The Reset Colors " +
                "key restores the default green palette without restarting.");

            DrawGuideSection(
                "HMD frame, window, and cockpit overlay",
                "HMD Opacity fades the whole HMD: sensor image, frame, target markers, contour, " +
                "gimbal, zoom HUD, and other overlays. Lower it to see cockpit geometry and MFDs " +
                "through the sensor image. Sensor Feed Opacity is an extra feed-only multiplier and " +
                "defaults to 1.0. Show HMD Frame draws the rounded frame and glow. " +
                "Frame Color, Brightness, Glow Brightness, " +
                "Opacity, Border Width, Glow Width, Shadow Width, and Shadow Opacity control the appearance.\n\n" +
                "The HMD is a fixed-resolution image projected at a fixed angular size onto the visor. " +
                "HMD Horizontal FOV and HMD Vertical FOV define that angular size; Lock HMD Aspect keeps them " +
                "matched to the native image. Window Width/Height Pixels are the native render resolution and " +
                "control sharpness, not size. Window offsets are native projection offsets that scale with the HMD.\n\n" +
                "Vanilla FOV is the pilot's view FOV. It changes how much of the projection is visible: a narrower " +
                "vanilla FOV magnifies the HMD, and when it exceeds the screen you see only the central crop. " +
                "The image is never resized to fit, so frame edges go offscreen and pixels magnify at extreme zoom. " +
                "At 1x FLIR, the visible image remains 1:1 with the world because the sensor FOV matches the HMD FOV. " +
                "The 2.0 migration preserves the old pixel window's look at the default FOV.\n\n" +
                "Cockpit Overlay is fixed to FullOverlay; the old BehindPanel and SeeThroughCanopy " +
                "modes were removed. Feed Plane Distance controls the cockpit feed plane. " +
                "Hide Own Weapons hides the local aircraft's weapons and stores while FLIR is active.");

            DrawGuideSection(
                "Targets and contours",
                "Target Outlines draws known hostile brackets. Target Marking Mode selects All Enemy " +
                "Categories, Enemy Aircraft/Ground/Ships (no buildings), or Explicit Targets Only. Enemy " +
                "Aircraft, Ground Vehicles, Ships, and Buildings enable individual categories. Neutral and " +
                "Unknown targets are off by default. Require Line Of Sight hides markers occluded by terrain " +
                "or objects; Viewport Margin expands the edge test around the feed. HMD Crosshair Update " +
                "Interval controls how often bracket positions are republished, default 10 ms (100 Hz), so the " +
                "crosshairs track smoothly even when the feed texture runs at 30 Hz. Target Outline Update Rate " +
                "controls the slower candidate scan and line-of-sight refresh. Show Last Known Targets, " +
                "range, count, marker style, gap, arm length, rotation, size, marker opacity, and last-known " +
                "opacity control the brackets. Target Scale Mode selects World Size (distance/radius " +
                "scaling), Screen Size (fixed viewport fraction), or Hybrid (world size clamped to the " +
                "min/max screen fractions). Target Screen Size, Target Min Screen Size, and Target Max " +
                "Screen Size tune each mode. Target Outline Style and every contour setting live in the F8 " +
                "crosshair editor, not here. Contour Scope controls the FLIR/HMD mask population: Off, " +
                "TargetList, AllKnown, or SelectedTarget. Keep Previous Contours retains locked-target history; " +
                "Max Contour Targets limits the mask. Target Contour Resolution Scale lowers the contour mask cost; 0.5 is a good performance setting. " +
                "Contour color, thickness, opacity, Y flip, and style are in the editor.\n\n" +
                "The crosshair editor also defines custom crosshair shapes, PNG layers, presets, and contour style. " +
                "Target Outline Style = Contour uses the true mesh silhouette; other styles use procedural markers.");

            DrawGuideSection(
                "IR Glow",
                "IR Glow is a visual-only thermal overlay. Aircraft use their real IRSource engine/nozzle " +
                "intensity. Flares are scanned directly from active IRFlare objects, so they remain visible " +
                "after leaving the aircraft and use their own Flare Heat/Radius. Ground vehicles use synthetic " +
                "heat from speed and a stateful firing accumulator: sustained fire builds heat, then it " +
                "dissipates after firing stops. Ships use throttle/speed/firing heat. Buildings are " +
                "intentionally excluded and never generate thermal sources. Engine, body, flare, muzzle, and " +
                "explosion sources are projected into the FLIR feed and checked against terrain/buildings for " +
                "line of sight. Unit heat is a full-airframe silhouette including wings and pylons, not just " +
                "the fuselage or engine. Silhouettes keep full strength through the Full-Strength Signature " +
                "Range (10 km default) and fade smoothly to Max IR Range (15 km default). The mask stores a " +
                "separate heat fill and full-strength shape, so the rim stays visible even when the fill is " +
                "faint: dark rim in White Hot, pale rim in Black Hot. The fill follows the FLIR polarity and " +
                "is scaled by each aircraft's actual IRSource, engine RPM, afterburner, and burning heat, " +
                "with Signature Strength Floor (0.2 default) keeping cold aircraft faint. Ground fires, " +
                "burning aircraft/vehicles/ships, aircraft fire effects, and afterburner flames add Fire " +
                "sources; JetNozzle heat-haze particles add HeatHaze sources. Include Fire Effects is on by " +
                "default; Fire Heat, Fire Radius Scale, Fire Max Radius, and Max Fire Sources tune it. " +
                "Smoke Fade Out controls the fade tail for fire/heat/smoke particle silhouettes after " +
                "emission ends. Flares and explosions use a luminance-based contour that fills the bright " +
                "fireball core, not a radial ring. " +
                "Explosions are scanned from active Shockwave effects and scale heat, radius, and duration " +
                "with yield. The same 0-12 IR scale as the cockpit IR gauge is used. Glow Intensity, Radius " +
                "Scale, and Softness control effect behavior. Max IR Sources and IR Update Rate control " +
                "performance. Require Line Of Sight hides sources behind terrain and buildings. " +
                "Aircraft/Ground Vehicle/Ship/Explosion toggles enable each class; Include IR Flares adds " +
                "flare sources. Body Glow values add a softer hull/airframe fill. Ground/Ship Glow Strength " +
                "scales those classes. Ground/Ship Idle and Moving/Throttle Heat set the synthetic 0-12 " +
                "heat; Ground Firing Heat, Firing Heat Build/Cool Rate, and Muzzle Heat control firing " +
                "signatures; Burning Heat applies to burning vehicles and ships. Silhouette Fill Opacity, " +
                "Silhouette Feather, Silhouette Edge Glow, and Silhouette Edge Contrast control the polarity " +
                "fill. Glow Follows Polarity inverts engine points, flare cores, halos, and silhouette edges " +
                "between White Hot and Black Hot; Black Hot uses a dark core with a pale halo so flares " +
                "remain detectable. Fireball Luma Threshold and Fireball Edge Feather control " +
                "flare/explosion contours. Flare Heat Distortion adds a local scanline UV shimmer around " +
                "flares; Distortion Scanline Frequency and Distortion Speed tune it, and it is included in " +
                "the large-HMD fast path. The HMD sensor image is opaque by default so the world and its " +
                "colored fire VFX cannot bleed through the palette; adjust HMD Window > Sensor Feed " +
                "Opacity only for a deliberately translucent image. IR Glow never registers sources with " +
                "the game and never changes IR missile or AI targeting behavior. F11 > IR Glow shows live " +
                "source counts and the source list; JSON reports include Thermal[] diagnostics.");

            DrawGuideSection(
                "Turret Gimbal",
                "Enable Turret Gimbal draws the selected turret's azimuth/elevation limits. Gimbal Display " +
                "Style selects Gauges (the original display), Plan View, or Both. Plan View is a compact " +
                "azimuth/elevation plot with the true limit envelope drawn inside the box, the actual turret " +
                "aim, and a red commanded-aim cross when the command is outside the envelope. LIMITS appears " +
                "inside the plan-view box using the same warning color, flash, threshold, and text size as the " +
                "gauge warning. Plan View Corner, Size, Margin, Opacity, Background Opacity, Labels, and " +
                "Forward Tick control the box. Aircraft Tokens is a comma-separated list of aircraft " +
                "unit-name substrings; leave it empty to allow every turret-equipped aircraft. Add Turret " +
                "Gimbal Aircraft appends a loaded or modded aircraft token. Show Door Gunners includes door-gun " +
                "stations. Box size/margins, opacity, line thickness, marker size, text height, background " +
                "opacity, labels, angles, limits, ticks, and gauge fill are configurable. Dual Gunner Layout " +
                "handles stations such as the Ibis. Limits Warning, color, position, offsets, flash, rate, text " +
                "size, and threshold control the LIMITS alert.\n\n" +
                "Plan view maps azimuth horizontally and elevation vertically, with padding around the limit " +
                "rectangle so the envelope is visible. Non-full firing-cone envelopes are shown directly; " +
                "full or unlimited firing cones fall back to the mechanical traverse and elevation limits. " +
                "The turret name and current AZ/EL are shown in the header " +
                "and footer. F11 > Plan View > Capture Turret Limits + Export JSON logs the raw traverse range, " +
                "raw elevation limits, raw angles, computed limits, commanded aim, aim error, command/turret speeds, " +
                "COINCIDENCE/LIMITS flags, limit source, and the chosen command space for each turret, then exports a report for " +
                "accuracy tuning.\n\n" +
                "Plan View Aim Diagnostics adds COINCIDENCE when the actual gun direction does not line up with " +
                "the game's manual turret vector by more than Aim Error Threshold, and the gun is not at a known " +
                "limit. LIMITS appears only when the command is moving but the gun has stopped at a known limit. " +
                "Both labels hide when the aim is aligned. Aim Stall Speed sets the stop threshold; Coincidence " +
                "Warning Color controls the amber label. Turret discovery falls back to all Turret components on " +
                "the local aircraft when the selected weapon station does not expose a custom nose/swivel mount, " +
                "so AH31 and Aryx custom mounts can be read directly from their serialized limits.");

            DrawGuideSection(
                "Targeting Pod",
                "The targeting pod is a compact screen-space panel placed by Pod HMD Placement. Default is " +
                "Bottom Right at 30% screen height with a 2% margin and a capped width, so it stays out of the way. " +
                "Toggle Pod Key (P by default) replaces the normal HMD while active and restores it on exit. " +
                "Cycle Pod Submode Key (O) switches INFORMATION and DECLUTTER; the active mode is shown as INFO " +
                "or DECL in the pod HUD. U cycles the locked primary target, I cycles Pod HUD Lines, and Y resets " +
                "the pod FOV and re-locks the newest selected target. The pod keeps its primary target locked " +
                "until U/F11 explicitly changes it, aims at the unit centre of mass, and lists every selected " +
                "target with name, class, range, bearing, and live/lost state.\n\n" +
                "Pod zoom is fully manual. Hold the normal Zoom In and Zoom Out keys (= and -) while the pod is " +
                "active to change pod FOV, and press Home to restore 1x. Pod zoom uses the normal Zoom Speed, " +
                "Acceleration, Curve, and Smoothing controls. It ranges from 1x to Pod Max Zoom (40x default) and " +
                "ignores Optical Pod Aircraft Tokens. Auto Zoom was removed. Lock Cockpit FOV In TGP is opt-in " +
                "and off by default, so the game's normal cockpit FOV and zoom controls keep working while the " +
                "pod is active. Enable it only if you want the cockpit view frozen.\n\n" +
                "Pod Feed Width/Height set the native resolution. Pod HUD Text Color, Box Color, Opacity, Scale, " +
                "Units, Font (Smooth or Pixelated), Boxes (Off, Text, or Group Panels; Text is default), Text " +
                "Shadow, Box Opacity, Box Padding, Box Borders, Line Thickness, and Line Opacity control " +
                "symbology. Text and box colors also have Green/Amber/White/Cyan/Blue/Red presets. Pod HUD Lines " +
                "selects Essential, All, or None. None hides non-target pod lines but leaves the TD cursor and " +
                "target symbology visible while Show Target Symbols is on. Fixed Symbology keeps the TD cursor and " +
                "target boxes at a fixed screen size while the FLIR image zooms. INFORMATION groups can be " +
                "individually hidden: Flight, Navigation, Target, Target List, Track Mode, Laser, A-G, and Sensor. " +
                "DECLUTTER shows only the LOS reticle, target overlay, and optional mode/FOV labels.\n\n" +
                "Slew limits were removed entirely. The pod uses a fast tracking response and 240 deg/s slew cap " +
                "by default, with a temporary acquisition boost when the primary target changes. Auto Acquire " +
                "Target lets the pod display a provisional enemy when the game target list is empty; it never " +
                "changes the game weapon target list. The selected target uses the FLIR contour only by default; " +
                "other visible enemies in TGP mode use the full TD Designator cursor with a gate, corner brackets, " +
                "crosshair, center dot, and optional lock/range/bearing/class text. If the selected-target contour " +
                "is disabled, a compact Designator fallback appears. An edge locator still shows an off-panel " +
                "selected target, and a dim LOS cursor remains when no target is locked. The game HUD stays " +
                "visible; only the game turret/gimbal HUD is hidden inside the TGP and restored on exit. Keep " +
                "Game Night Vision In TGP preserves normal in-game NV while the pod is active. Pod TD Cursor " +
                "offers Designator, Diamond, Circle, Bracket, Chevron, Crosshair, and F8 Marker styles. TD/Contour " +
                "Range defaults to 40,000 m. The F8 TGP TD tab previews the contour/designator combination.\n\n" +
                "Nuclear Option has no player flight plan. STPT uses the selected target; WPT uses the nearest " +
                "active mission objective, falling back to a map waypoint. LANTIRN-style POINT/INR/LST labels " +
                "and laser statuses are derived from available game state. The laser code is a configurable pod " +
                "display value because the game does not expose a native code. F11 > Pod is the TGP Master " +
                "Tester: line isolation, target source/list and cycling, camera/zoom/slew and TD screen " +
                "diagnostics, submode forcing, line test, colors, and TD cursor.");

            DrawGuideSection(
                "Onboard Defense",
                "The ODS is an optional sidecar panel attached to the left edge of the active HMD display. " +
                "It is OFF by default. When enabled it follows the HMD window and attaches to the pod panel " +
                "when the TGP is active. The panel is top-aligned, about 26% of the display width and 52% of " +
                "its height; ODS Side can be Left, Right, or Auto. Auto flips to the right when there is not " +
                "enough room on the left. The panel uses rounded corners and a smooth bottom-right transition " +
                "into the HMD.\n\n" +
                "The display is a top-down compass scope: 0 at the top, labels every 30 degrees, and ticks every " +
                "5 degrees. The blue box at the top shows the aircraft's current absolute heading. The default " +
                "range is 10 km across, so the outer ring is 5 km from the aircraft and the inner ring is 2.5 km. " +
                "Missiles move inward as they approach; beyond-range contacts clamp to the outer ring with an " +
                "inbound chevron. A small center symbol shows the aircraft's heading. Only missiles are shown; " +
                "radar emitters and radar locks are not included in this version. No flare count, waypoint, NAV " +
                "ERROR, ODS STBY, EXCL, ATTACK, MENU, RESET, or ON labels are drawn.\n\n" +
                "The ODS is dim while idle. During a missile warning, the ring, labels, and heading turn red and " +
                "optional Alert Flash pulses the panel. ODS Range, Side, Opacity, Idle Dim, Background Opacity, " +
                "Line Thickness, Font Scale, Corner Radius, Ring Color, Heading Color, Missile Color, and Alert " +
                "Color are configurable. ODS Color Follows Pod HUD uses the active Pod HUD Color Preset for the " +
                "ring and labels. Show ODS Label, Show Heading Box, Show Ring Labels, Show Missile Lines, Show " +
                "Own Ship, Show Range Labels, Max Contacts, and Alert Flash can be toggled independently. The ODS " +
                "hides when the HMD/feed is off or not visible.");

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
                "moves the HUD when it would collide with turret gauges or the plan view.");

            DrawGuideSection(
                "Controls and HOTAS",
                "The Controls tab merges keyboard shortcuts and HOTAS bindings into one row per action. " +
                "The mod polls Rewired directly and captures raw buttons, 8-way hats, and d-pads. Analog axes " +
                "are not offered. Toggle actions fire once per press; zoom actions stay held. Diagonal hat " +
                "directions are supported. Each binding stores the device GUID/name, element kind, index, and " +
                "direction. If the GUID changes, the hardware name is used as a fallback. Keyboard shortcuts " +
                "remain additive. Pick a device in HOTAS Devices & Diagnostics or leave Any device, press " +
                "Capture, then press the desired control. A captured element shows Keep, Retry, and Cancel " +
                "before it is committed. Capture times out after fifteen seconds. Clear removes the binding. " +
                "The device panel shows detected buttons/hats/d-pads, the last raw input, and a Copy button " +
                "for diagnostics.");

            DrawGuideSection(
                "Editor and crosshair",
                "F8 opens in Simple mode on the Crosshair Editor page and Marker Builder sub-tab. " +
                "The Crosshair Editor page contains Marker Builder, Custom PNG, Contour, and AR Canopy " +
                "Markers sub-tabs. Simple tabs are Crosshair Editor, Gun Sight, and Presets. Advanced " +
                "adds the TGP tab. The F8 Simple/Advanced switch is editor-local and does not change F10.\n\n" +
                "Marker Builder: the shape list has an enable checkbox, a select button per shape, " +
                "and an X delete button. Add shape inserts any shape. The selected shape uses a " +
                "collapsible type picker, then Width, Height, Border Width, Corner Radius (box shapes " +
                "only), Gap (gap-based shapes only), Dash Count (dashed shapes only), Offset X/Y, " +
                "Rotation, the preset-level Target Scale, and Color sliders. Dot uses a single Size " +
                "slider so it cannot grow into a large disc. Every field has a Reset button; Reset " +
                "Shape Settings restores the whole shape, and Reset Color restores white.\n\n" +
                "Custom PNG: Open Crosshairs Folder opens Explorer; the text field is the filename " +
                "under the Crosshairs folder; the file list selects a PNG; Use PNG As Marker replaces " +
                "the preset with one full-color PNG layer; Reload PNG reloads it; Add PNG Layer " +
                "appends it as a composited full-color layer; Export Composed PNG writes the current " +
                "composite to disk. Tint with target color is optional and off for new PNG imports. " +
                "Pause game while editor is open freezes time. Apply Marker rebuilds the texture and " +
                "selects the Custom Texture target style.\n\n" +
                "Contour: Target Outline Style selects procedural or contour style. Set Target " +
                "Style: Contour selects Contour; Set Target Style: Corner Brackets returns to " +
                "brackets. Selected Target Contour is an independent FLIR/HMD overlay. FLIR Contour " +
                "Scope chooses which targets are outlined. Contour Color, Thickness (1-4), Opacity, " +
                "Flip Contour Mask Y, Keep Previous Contours, and Max Contour Targets control the " +
                "mask. Every control has a Reset button; Reset Contour Defaults restores the whole " +
                "group.\n\n" +
                "AR Canopy Markers: choose the reference HUD marker shapes for enemy air, enemy " +
                "ground, friendly air, friendly ground, and locked targets, plus size, thickness, " +
                "gap, opacity, colors, labels, range, type, hitmarkers, and show/hide filters.\n\n" +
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
                "Log Renderer Report logs own-aircraft renderer isolation. F1 remains available for raw configuration " +
                "access; enable its Advanced settings toggle if you need the hidden entries. The F10 Advanced tab " +
                "contains diagnostics and this guide.\n\n" +
                "F11 opens the Master Tester Console. It shows live auto-exposure, plan-view, HUD, target, and " +
                "log data. The console and F10 Advanced tab can export a JSON report with the current config, " +
                "HMD geometry, plan-view marker rectangles, turret limits, target state, AE trace, and recent logs. " +
                "Reports are saved under BepInEx/plugins/SeeThroughAirframe/Reports. The console can adjust " +
                "sky mask fraction, scene/effect samples, clear the AE trace, toggle AE Debug, and reset the FLIR tone.");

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

            DrawGuideSection(
                "AR Canopy",
                "AR Canopy is included in the standard DX11 and Vulkan 6.7.0-beta.8 packages. " +
                "It is optional, starts disabled, and is enabled from " +
                "F10 > AR Canopy. Once enabled, it activates when you enter the local " +
                "cockpit. There is no cockpit hotkey.\n\n" +
                "AR Canopy overlays the normal vision feed on the rendered cockpit. The " +
                "cockpit is always rendered. When Reference HUD is disabled the stock game HUD " +
                "remains fully visible and unmodified. When Reference HUD is enabled, the game " +
                "flight HUD, combat markers, target info, and weapon panels are hidden while the " +
                "canopy is active; missile warnings, damage feedback, chat, kill feed, and the " +
                "RWR threat list stay visible.\n\n" +
                "Normal Off/FLIR/CCTV/Light Amp controls the canopy feed. There is no " +
                "separate AR Canopy vision selector. AR Canopy is inactive while the " +
                "targeting pod is active, so normal TGP behavior is unchanged. It also does " +
                "not change G limits, blackout/GLOC, the flight model, damage, or physics.\n\n" +
                "Enable AR Canopy is the master switch and is off by default. The base game HUD " +
                "is the default HUD. Reference HUD Enabled is an independent, opt-in toggle. " +
                "When disabled, only the canopy feed is added and the game HUD remains untouched. " +
                "When enabled, the base game flight HUD, combat markers, target info, and weapon " +
                "panels are hidden while the canopy is active; warnings, chat, the kill feed, and " +
                "the RWR threat list stay visible. The reference HUD draws canopy symbology in " +
                "Tomcat, Viper, Hornet, Herc, Thunder, or Generic style, selected automatically " +
                "from the aircraft name or forced globally, anchored to the cockpit boresight and " +
                "main camera so the horizon, pitch ladder, FPM, and heading tape follow the base " +
                "game HUD. Styles use distinct tape widths, ladders, bank scales, data blocks, and " +
                "weapon-panel positions. Speed, altitude, vertical speed, and ranges use the base " +
                "game UnitConverter, so Metric and Imperial match the Nuclear Option settings " +
                "menu. Reference HUD Font selects Smooth, Pixelated, or Auto (Hornet defaults " +
                "to Pixelated). Reference HUD Density selects Information or Declutter. Scale, " +
                "Opacity, Color, Offset, and Pixel Scale tune the display. Reference HUD Style " +
                "Overrides accepts token=Style pairs separated by semicolons. The weapon panel " +
                "shows countermeasures, the selected weapon, reload state, capacitor charge, and " +
                "an active-station strip; both the panel and strip can be disabled. Target markers " +
                "reuse the shapes, colors, size, thickness, gap, labels, friendly, ground, and " +
                "locking options from the F8 AR Canopy marker page. Target labels use separate " +
                "name, type, and range lines. Pitch-ladder rungs fade with distance and the angle " +
                "numbers are intentionally low-contrast. TTG and ETA use the selected target's " +
                "range and closure speed. The Gun Sight page feeds the Reference HUD " +
                "boresight and pipper; lead/trail always follows the base game gun sight " +
                "menu option. Onboard Defense > " +
                "ODS Compact keeps the defense ring smaller; turn it off for the original size.\n\n" +
                "The feed surface sits just beyond the cockpit interior, depth-tested so " +
                "the dashboard, seat, and frame occlude it. AR Canopy Feed Distance Mode = " +
                "Automatic measures the rendered cockpit; Manual uses AR Canopy Feed " +
                "Distance. AR Canopy Feed Overscan prevents world geometry from leaking at " +
                "the viewport edges. AR Canopy Full-Resolution Feed renders the canopy feed " +
                "at screen resolution.\n\n" +
                "Leaving the cockpit, disabling AR Canopy, or activating the targeting pod " +
                "removes the canopy overlay and restores the normal feed. Install only one " +
                "SeeThroughAirframe build at a time because both packages use the same " +
                "plugin folder.");
#if STA_VULKAN
            DrawGuideSection(
                "Vulkan build",
                "This is the Vulkan 6.7.0-beta.8 package with full 6.7.0-beta.8 feature parity and a " +
                "heavy performance-first profile. The DX11 line is also 6.7.0-beta.8. AR Canopy is " +
                "included in both builds. Launch the game " +
                "with the Steam option -force-vulkan, or use -force-d3d11 to return to Direct3D 11. " +
                "The first Vulkan launch applies Low clarity, a 1280x736 feed, 0.4/0.65 resolution " +
                "scales, adaptive 60 FPS down to 0.35, 30 Hz feed updates, noise/scanlines/digital " +
                "blur off, 8 Hz target outlines, 3 Hz contours, 12/8 target caps, 6 IR sources at " +
                "4 Hz, silhouette fill off, and instant startup. Feed updates are configurable under " +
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
                "- F1 styling belongs to BepInEx Configuration Manager; the F10 window is the themed UI.\n" +
                "- Modded aircraft names must be present in the loaded aircraft list before they can be added.");
        }

        private void DrawTesterGuide()
        {
            GUILayout.Label(
                "TESTERS GUIDE (TEMPORARY)",
                _sectionStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label(
                "Current test build: 6.7.0-beta.8. Use F1 for quick actions, F10 for full settings, " +
                "F11 for live Debug Center data, and F8 for crosshair/contour editing.",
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
                "and a fresh F11 report. Check that the F10/F11 keys were not rebound in the Controls tab. " +
                "F1 > Settings always opens F10 directly.");

            DrawGuideSection(
                "Capturing a useful report",
                "Open F11 > Report and click Export JSON. Attach the newest " +
                "BepInEx/plugins/SeeThroughAirframe/Reports/STA-report-*.json and the full " +
                "BepInEx/LogOutput.log. Include the scene, mode, reproduction steps, and whether the issue " +
                "happens in singleplayer, multiplayer menu/lobby, multiplayer GameWorld, or spectator.\n\n" +
                "For FPS issues, open F11 > Performance, click Reset Stats, reproduce the hitch, then export " +
                "the report. The report includes frame samples, spike entries with scene/FLIR/IR context, " +
                "subsystem timings, and render-target state.");

            DrawGuideSection(
                "IR glow, silhouette, and fireball",
                "IR Glow is the heat layer: aircraft engines/body, ground vehicle and ship synthetic heat, " +
                "firing heat, ground fires, burning units, exhaust heat haze, afterburner flames, flares, " +
                "and explosions. IR heat follows the FLIR polarity: white in White Hot, black in Black Hot. " +
                "Units use a full-airframe mask with a separate heat fill and full-strength shape channel, " +
                "so the rim stays visible even when the fill is faint: dark rim in White Hot, pale rim in " +
                "Black Hot. The fill is scaled by the aircraft's actual IR strength, keeps full strength " +
                "through 10 km, and fades to 15 km. Fire sources are on by default and include ground " +
                "fires, burning aircraft/vehicles/ships, aircraft fire effects, and afterburner flames. " +
                "JetNozzle heat-haze particles provide exhaust heat blur and local scanline shimmer. Flares " +
                "and explosions use a luminance-based contour that fills the bright fireball core, not a " +
                "generic circle. Flares add a local scanline shimmer so they read as too hot for the sensor. " +
                "The HMD sensor image is opaque by default; lower Sensor Feed Opacity only if you want the " +
                "world visible through the feed.\n\n" +
                "If the fill is missing, check IR Glow enabled, Silhouette Fill enabled, Silhouette Fill " +
                "Opacity above zero, FLIR polarity, FLIR mode active, and TargetMask shader support in " +
                "F11 > Render/RT. The BepInEx log reports Thermal mask units, renderers, and active state; if " +
                "renderers is zero, report the unit and renderer counts. If the fill is too faint, raise " +
                "Signature Strength Floor. If fire is missing, verify Include Fire Effects and Max Fire " +
                "Sources; if exhaust heat is missing, verify Heat Haze Brightness. If the fireball is " +
                "missing, lower Fireball Luma Threshold. Target Contour remains a separate outline system: " +
                "set Target Outline Style to Contour and choose a contour scope.");

            DrawGuideSection(
                "CCTV and Light Amp",
                "F9 cycles Off, FLIR, CCTV, and Light Amp. CCTV displays the normal full-color camera feed with " +
                "the game skybox and adjustable exposure, brightness, contrast, gamma, black level, scanlines, " +
                "noise, tint, and intensity. Light Amp is a full-color amplified camera mode with the game skybox, " +
                "bright-pass bloom, scanlines, and automatic gain/gamma/brightness tuning. Night defaults are " +
                "maximum gain 256, brightness target 0.82, gamma minimum 0.40, and black lift 0.04, so dark scenes " +
                "approach daylight. Light Amp Night Boost is a final exposure multiplier after tone mapping; " +
                "raise it to 2-3 for a stronger night-to-day image. Its update interval defaults to 1 second " +
                "and is configurable, with brightness target and gain/gamma limits. Light Amp " +
                "Color is an optional tint, default white. Color presets do not tint either feed; they still affect " +
                "the HMD frame, target markers, turret overlay, and zoom HUD. Both modes disable IR heat, thermal " +
                "silhouettes, fireballs, and target contour masks. CCTV Mode Key and Light Amp Mode Key provide " +
                "direct switching and default to unbound.");

            DrawGuideSection(
                "Day/Night presets",
                "F10 > FLIR contains Apply Day, Apply Night, Capture Day, Capture Night, and Reset " +
                "Day/Night Defaults. A preset captures the full FLIR look: auto exposure, brightness " +
                "target, metering, black-sky mode, exposure compensation, gains, tone, black level, noise, " +
                "scanlines, HMD opacity, polarity, and FLIR color. Testers tune the feed and capture their " +
                "own defaults. Preset Day Key and Preset Night Key are in Controls and default to unbound.");

            DrawGuideSection(
                "Zoom blur and sensor effects",
                "Digital Zoom Blur softens the entire FLIR feed as digital zoom pixelates. Target markers, turret " +
                "overlays, and the HUD remain sharp.\n\n" +
                "Nuke distortion is pixelated and wobbles around. Distortion Pixel Size controls the block size; " +
                "Distortion Strength, Duration, and Frequency shape the wobble. Nuke Fade Out (default 2.5 s) " +
                "fades the distortion smoothly after the main duration. Shockwaves at or above Nuke Yield Threshold " +
                "(default 1.5 kt) add Dead Pixel Count " +
                "(default 120) pixels in Block, Speckle, or Cross style. Dead pixels are permanent for the current " +
                "aircraft: they persist after the nuke FX, through zoom and mode changes, until the player enters a " +
                "new aircraft or uses Clear Sensor Damage. On AR Canopy they are attached to the canopy glass and " +
                "move with it; HMD/TGP damage stays on the display. Their size and pattern stay " +
                "fixed when zooming. AR Canopy unit markers and " +
                "names jitter, pixel-snap, flicker, and occasionally drop labels during the distortion. Use " +
                "F11 > Render/RT > Test Nuke FX; Clear Sensor Damage removes the damage. Reset Nuke Defaults " +
                "restores 1.5 kt / 10 s / 15 Hz / 120 pixels / 8 px distortion blocks / Block style.");

            DrawGuideSection(
                "HMD contours and explosion scanlines",
                "Target and thermal contour masks render at HMD feed resolution and are window-masked when " +
                "composited, so contour and heat stay inside the display without shrinking or shifting. " +
                "Explosion Scanline Strength adds local scanline contrast around the brightest fireball area as " +
                "zoom increases; Explosion Scanline Frequency controls the line spacing. Target markers and HUD " +
                "remain sharp.");

            DrawGuideSection(
                "Troubleshooting checklist",
                "F10 does not open: check Input/UI last attempt, clear game input focus, verify the Settings " +
                "Key, then try F1 > Settings.\n" +
                "F11 does not open: verify the Tester Console Key and check the log for load errors.\n" +
                "No FLIR feed: enter a cockpit, press F9, confirm the feed shader loaded, and check the bundle " +
                "next to the DLL.\n" +
                "No IR glow: enable IR Glow, check class toggles/range/line-of-sight, then inspect F11 > IR Glow.\n" +
                "No thermal silhouette: enable Silhouette Fill and opacity, confirm visible IR sources, check " +
                "polarity, and check F11 > Render/RT for an active thermal mask.\n" +
                "No fireball contour: lower Fireball Luma Threshold and check F11 > IR Glow.\n" +
                "Rings still visible: the old colored contour/glow layer is removed; report the F11 IR/RT state.\n" +
                "Zoom image too sharp or too soft: adjust Digital Zoom Blur.\n" +
                "No nuke effect: lower Nuke Yield Threshold or use Test Nuke FX; Clear Sensor Damage resets dead pixels.\n" +
                "No target contour: set Target Outline Style to Contour, choose a scope, and check target list " +
                "state.\n" +
                "FPS spikes: use F11 > Performance, reset, reproduce, and export the report.\n" +
                "Settings reset: 3.2.x uses com.yaeger.seethroughairframe.cfg; copy matching values from the " +
                "old config if needed.\n" +
                "F1 shows extra entries: only Crosshair Settings, Settings, and Vision Mode should appear; report " +
                "the extra entry names.");

            DrawGuideSection(
                "Known limitations",
                "F1 is a launcher, not a raw config editor. SeeThroughCanopy and BehindPanel were removed; " +
                "FullOverlay is the only cockpit overlay mode. IR heat is polarity white/black, unit heat is a " +
                "feathered silhouette, and flares/explosions use a luminance fireball contour. IR Glow and Target " +
                "Contour remain separate controls. F8 keeps its existing visual shell until a later polish pass.");
        }

        private static string BuildTesterGuideSummary()
        {
            return
                "SEE-THROUGH AIRFRAME 6.7.0-beta.8 TESTER QUICK GUIDE\n" +
                "F1: Crosshair Settings / Settings / Vision Mode cycle\n" +
                "F10: full settings. F11: Debug Center. F8: crosshair editor.\n" +
                "RESET: every F10 row and F8 shape/contour setting has a Reset button.\n" +
                "F8 MARKER: shapes + PNG import/layers share one tab; gap/dash controls only appear for shapes that use them.\n" +
                "F8 TGP TD: full Designator controls and preview. Selected target uses contour only; secondary enemies use the designator. Marker uses the Marker-tab texture.\n" +
                "TARGETING POD: P toggles; O cycles Information/Declutter; U cycles the primary target; I cycles HUD lines; Y resets the view.\n" +
                "TGP MASTER TESTER: F11 > Pod. Line isolation, target source/list/cycle, camera/zoom/slew and TD screen diagnostics, panel size, NV/FOV lock, submode force, colors, TD cursor.\n" +
                "POD ZOOM: = / - while the pod is active; Home resets. Uses HMD zoom feel and ranges 1x..40x. Cockpit FOV zoom works normally unless Lock Cockpit FOV In TGP is enabled.\n" +
                "POD TD: selected target uses the FLIR contour only; other visible enemies use the full Designator. Off-panel selected targets keep an edge locator. Auto Acquire provides a provisional enemy when the game target list is empty.\n" +
                "POD HUD: fixed 30% panel, clipped text/lines, Text/Group Panels boxes, color presets, game HUD visible, game NV preserved, Pod HUD Lines=None keeps target symbology.\n" +
                "ODS: optional sidecar on the HMD/pod left edge, OFF by default. Top-down 10 km across scope, fixed 0-330 compass, blue current heading, range-scaled red missile markers, dim idle, red alert. No flare count.\n\n" +
                "PERFORMANCE: F11 > Performance. Graph = last ~600 frames. Green <=16.7 ms, amber 16.7-20 ms, " +
                "red >=20 ms. White = average, red line = spike threshold. Spikes (10 s) vs Spikes (session). " +
                "Reset Stats clears both. Subsystem bars show last/avg/max; scan rebuild/visible/LOS are in IR diagnostics.\n\n" +
                "MENU FAILURE: F11 > Input/UI. Read Last Hotkey Attempt, InsideInputField, selected object, " +
                "chat, cursor. Use Clear Game Input Focus. Try F1 > Settings.\n\n" +
                "REPORT: F11 > Report > Export JSON. Attach the newest STA-report JSON and BepInEx/LogOutput.log. " +
                "IR: heat is white in White Hot and black in Black Hot. Units use a feathered silhouette; " +
                "flares/explosions use a luminance fireball contour. No rings.\n" +
                "ZOOM: Digital Zoom Blur softens the FLIR feed as pixelation increases; target/HUD stay sharp. " +
                "Explosion Scanline Strength (default 0.7) applies a base effect at 1x and increases with zoom.\n" +
                "VISION: F9 cycles Off/FLIR/CCTV/Light Amp. CCTV is full-color with skybox and scanlines; Light Amp is " +
                "full-color amplified with skybox, bloom, and auto-tuned gain/gamma/brightness every 1 s by default. " +
                "Feeds ignore color presets; HUD still follows them. Direct CCTV/Light Amp keys are in Controls.\n" +
                "NUKE: Shockwaves at or above 1.5 kt cause a pixelated, wobbling FLIR feed for 10 s and leave " +
                "Dead Pixel Count (default 120) in Block/Speckle/Cross style. Damage is permanent for the current " +
                "aircraft: AR Canopy dead pixels are attached to the canopy glass, HMD/TGP pixels stay on the display, " +
                "and both persist until a new aircraft or Clear Sensor Damage. Use " +
                "F11 > Render/RT > Test Nuke FX and Clear Sensor Damage. Reset Nuke Defaults restores defaults.\n" +
                "DAY/NIGHT: factory Day/Night snapshots load on new installs; Reset Day/Night restores them. " +
                "Capture/Apply remain available for custom looks.\n" +
                "STARTUP: FlickerPixel, BlindsStatic, and ScanlinePixel join RadialSweep and Hologram. " +
                "MosaicDissolve, SpiralReveal, ScanSweep, and BlockWipe were removed and migrate to the new effects.\n\n" +
                "TROUBLESHOOT: F10 no open -> Input/UI + F1 Settings. No feed -> cockpit, F9, shader/bundle. " +
                "No IR -> class toggles/range/LOS/polarity. No fireball -> lower threshold. No contour -> style " +
                "Contour + scope. FPS -> reset Performance, reproduce, export. Settings reset -> " +
                "com.yaeger.seethroughairframe.cfg.\n";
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
                "Keyboard shortcuts and HOTAS bindings are additive. Bind HOTAS captures " +
                "buttons, hats, and d-pads only; analog axes are not used.",
                _smallStyle);
            GUILayout.Space(4f);
            DrawHotasDevicePanel();
            GUILayout.Space(6f);

            string lastGroup = null;
            for (int i = 0; i < ControlRows.Length; i++)
            {
                ControlActionRow row = ControlRows[i];
                if (!string.Equals(row.Group, lastGroup, StringComparison.Ordinal))
                {
                    GUILayout.Label(row.Group, _sectionStyle);
                    lastGroup = row.Group;
                }

                DrawControlAction(row);
            }

            GUILayout.Space(6f);
            DrawHotasConflicts();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent(
                        "Clear All HOTAS Bindings",
                        "Clear every HOTAS action binding. Keyboard shortcuts are preserved."),
                    GUILayout.Width(210f)))
            {
                _hotas?.ClearAllBindings();
                ShowStatus("All HOTAS bindings cleared.");
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Copy HOTAS Diagnostics",
                        "Copy the detected devices, recent raw inputs, and current bindings to the clipboard."),
                    GUILayout.Width(210f)))
            {
                CopyHotasDiagnostics();
            }

            GUILayout.EndHorizontal();
        }

        private void DrawControlAction(ControlActionRow row)
        {
            if (row == null)
            {
                return;
            }

            ConfigEntryBase keyboard = FindEntryBase(row.Section, row.Key);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label(row.Label, _labelStyle, GUILayout.Width(150f));
            GUILayout.Label("Key", _smallStyle, GUILayout.Width(26f));
            DrawKeyboardCell(keyboard);
            if (row.Action.HasValue)
            {
                GUILayout.Space(4f);
                GUILayout.Label("HOTAS", _smallStyle, GUILayout.Width(44f));
                DrawHotasCell(row.Action.Value);
            }
            else
            {
                GUILayout.Label("HOTAS: n/a", _smallStyle, GUILayout.Width(240f));
            }

            GUILayout.EndHorizontal();

            if (!row.Action.HasValue || _hotas == null)
            {
                GUILayout.EndVertical();
                return;
            }

            HotasAction action = row.Action.Value;
            bool pending = _hotas.PendingAction.HasValue &&
                           _hotas.PendingAction.Value == action;
            bool capturing = _hotas.CapturingAction.HasValue &&
                             _hotas.CapturingAction.Value == action;
            if (pending)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(
                    "Captured binding is waiting for confirmation.",
                    _smallStyle,
                    GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Keep", GUILayout.Width(64f)))
                {
                    _hotas.KeepPendingBinding();
                }

                if (GUILayout.Button("Retry", GUILayout.Width(64f)))
                {
                    _hotas.RetryPendingBinding();
                }

                if (GUILayout.Button("Cancel", GUILayout.Width(64f)))
                {
                    _hotas.CancelPendingBinding();
                }

                GUILayout.EndHorizontal();
            }
            else if (capturing)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(
                    "Press a HOTAS button, hat, or d-pad. Esc cancels.",
                    _smallStyle,
                    GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Cancel", GUILayout.Width(64f)))
                {
                    _hotas.CancelCapture();
                }

                GUILayout.EndHorizontal();
            }

            string status = _hotas.CaptureStatus(action);
            if (!string.IsNullOrEmpty(status))
            {
                GUILayout.Label(status, _smallStyle);
            }

            if (_hotas.IsHeld(action))
            {
                Color previous = GUI.color;
                GUI.color = new Color(0.25f, 1f, 0.45f, 1f);
                GUILayout.Label("● Pressed", _smallStyle);
                GUI.color = previous;
            }

            GUILayout.EndVertical();
        }

        private void DrawKeyboardCell(ConfigEntryBase entry)
        {
            if (entry == null)
            {
                GUILayout.Label("Keyboard: n/a", _smallStyle, GUILayout.Width(220f));
                return;
            }

            KeyboardShortcut shortcut = (KeyboardShortcut)entry.BoxedValue;
            bool capturing = ReferenceEquals(_bindingShortcutEntry, entry);
            string text = capturing
                ? "Press a key..."
                : shortcut.MainKey != KeyCode.None
                    ? shortcut.ToString()
                    : "None";
            if (GUILayout.Button(
                    new GUIContent(
                        text,
                        capturing
                            ? "Press a keyboard key. Esc cancels."
                            : "Click, then press a keyboard key."),
                    GUILayout.Width(160f)))
            {
                _bindingShortcutEntry = capturing ? null : entry;
            }

            if (GUILayout.Button("Clear", GUILayout.Width(52f)))
            {
                SetEntryValue(entry, new KeyboardShortcut(KeyCode.None));
                if (capturing)
                {
                    _bindingShortcutEntry = null;
                }
            }
        }

        private void DrawHotasCell(HotasAction action)
        {
            if (_hotas == null)
            {
                GUILayout.Label("Not bound", _smallStyle, GUILayout.Width(250f));
                return;
            }

            bool pending = _hotas.PendingAction.HasValue &&
                           _hotas.PendingAction.Value == action;
            bool capturing = _hotas.CapturingAction.HasValue &&
                             _hotas.CapturingAction.Value == action;
            GUILayout.Label(
                pending
                    ? "Awaiting confirmation"
                    : capturing
                        ? "Press a control..."
                        : _hotas.DescribeAction(action),
                _smallStyle,
                GUILayout.Width(235f));
            if (GUILayout.Button(
                    new GUIContent(
                        capturing ? "Cancel" : "Capture",
                        "Capture a raw HOTAS button, hat, or d-pad. No axes."),
                    GUILayout.Width(68f)))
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

            if (GUILayout.Button("Clear", GUILayout.Width(52f)))
            {
                _hotas.Clear(action);
            }
        }

        private void DrawHotasDevicePanel()
        {
            GUILayout.Label("HOTAS Devices & Diagnostics", _sectionStyle);
            if (_hotas == null)
            {
                GUILayout.Label("HOTAS input is unavailable.", _smallStyle);
                return;
            }

            IList<HotasDeviceInfo> devices = _hotas.GetDevices();
            string captureDeviceName = "Any device";
            if (!string.IsNullOrEmpty(_hotas.CaptureDeviceGuid))
            {
                for (int i = 0; i < devices.Count; i++)
                {
                    if (string.Equals(
                            devices[i].Guid,
                            _hotas.CaptureDeviceGuid,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        captureDeviceName = devices[i].DisplayName;
                        break;
                    }
                }
            }

            GUILayout.Label(
                "Capture device: " + captureDeviceName,
                _smallStyle);
            GUILayout.BeginHorizontal();
            DrawHotasDeviceButton(string.Empty, "Any device");
            for (int i = 0; i < devices.Count; i++)
            {
                HotasDeviceInfo device = devices[i];
                DrawHotasDeviceButton(device.Guid, device.DisplayName);
            }

            if (GUILayout.Button("Refresh", GUILayout.Width(66f)))
            {
                ShowStatus("HOTAS device list refreshed.");
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Copy",
                        "Copy the full HOTAS diagnostics to the clipboard."),
                    GUILayout.Width(52f)))
            {
                CopyHotasDiagnostics();
            }

            GUILayout.EndHorizontal();

            if (devices.Count == 0)
            {
                GUILayout.Label(
                    "Rewired has not reported a joystick yet. Check the connection and press Refresh.",
                    _smallStyle);
            }
            else
            {
                for (int i = 0; i < devices.Count; i++)
                {
                    HotasDeviceInfo device = devices[i];
                    GUILayout.Label(
                        device.DisplayName +
                        "  |  buttons=" + device.ButtonCount +
                        "  hats=" + device.HatCount +
                        "  d-pads=" + device.DPadCount +
                        "  enabled=" + device.Enabled,
                        _smallStyle);
                }
            }

            GUILayout.Label("Last input: " + _hotas.LastInput, _smallStyle);
            for (int i = 0;
                 i < _hotas.RecentInputs.Count && i < 4;
                 i++)
            {
                GUILayout.Label("  " + _hotas.RecentInputs[i], _smallStyle);
            }
        }

        private void DrawHotasDeviceButton(string guid, string label)
        {
            bool selected = string.Equals(
                _hotas != null ? _hotas.CaptureDeviceGuid : string.Empty,
                guid,
                StringComparison.OrdinalIgnoreCase);
            Color previous = GUI.backgroundColor;
            if (selected)
            {
                GUI.backgroundColor = new Color(0.20f, 0.72f, 0.36f, 1f);
            }

            string shortLabel = label ?? "Device";
            if (shortLabel.Length > 22)
            {
                shortLabel = shortLabel.Substring(0, 21) + "…";
            }

            if (GUILayout.Button(
                    new GUIContent(shortLabel, string.IsNullOrEmpty(guid)
                        ? "Capture from any detected device."
                        : (label ?? "Device") + "\n" + guid +
                          "\nCapture only from this device."),
                    GUILayout.Width(150f)))
            {
                _hotas?.SetCaptureDevice(guid ?? string.Empty);
            }

            GUI.backgroundColor = previous;
        }

        private void DrawHotasConflicts()
        {
            if (_hotas == null)
            {
                return;
            }

            IList<string> conflicts = _hotas.GetConflicts();
            if (conflicts.Count == 0)
            {
                GUILayout.Label("No HOTAS conflicts detected.", _smallStyle);
                return;
            }

            Color previous = GUI.color;
            GUI.color = new Color(1f, 0.72f, 0.25f, 1f);
            GUILayout.Label("HOTAS conflicts", _sectionStyle);
            for (int i = 0; i < conflicts.Count; i++)
            {
                GUILayout.Label("  " + conflicts[i], _smallStyle);
            }

            GUI.color = previous;
        }

        private void CopyHotasDiagnostics()
        {
            if (_hotas == null)
            {
                return;
            }

            string text = _hotas.BuildDiagnostics();
            GUIUtility.systemCopyBuffer = text;
            _log?.Invoke(text);
            ShowStatus("HOTAS diagnostics copied to the clipboard.");
        }

        private ConfigEntryBase FindEntryBase(string section, string key)
        {
            ConfigEntryBase[] entries = _config.GetConfigEntries();
            if (entries == null)
            {
                return null;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i];
                if (string.Equals(
                        entry.Definition.Section,
                        section,
                        StringComparison.Ordinal) &&
                    string.Equals(
                        entry.Definition.Key,
                        key,
                        StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }

        private static string BuildEntryTooltip(ConfigEntryBase entry)
        {
            if (entry == null)
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder();
            builder.Append(entry.Definition.Key);
            string description = entry.Description != null
                ? entry.Description.Description
                : null;
            if (!string.IsNullOrEmpty(description))
            {
                builder.Append('\n');
                builder.Append(description);
            }

            builder.Append("\nCurrent: ");
            builder.Append(FormatConfigValue(entry.BoxedValue));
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
                builder.Append(string.Join(", ", Enum.GetNames(entry.SettingType)));
            }

            return builder.ToString();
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
            Color previous = GUI.backgroundColor;
            if (canReset &&
                !ConfigValuesEqual(entry.BoxedValue, defaultValue))
            {
                GUI.backgroundColor = new Color(0.30f, 0.62f, 0.95f, 1f);
            }

            bool clicked = GUILayout.Button(
                new GUIContent(
                    "Reset",
                    canReset
                        ? "Restore default: " + FormatConfigValue(defaultValue)
                        : "This setting has no default value."),
                GUILayout.Width(52f));
            GUI.backgroundColor = previous;
            if (!clicked || !canReset)
            {
                return;
            }

            _numberBuffers.Remove(entry);
            _colorBuffers.Remove(entry);
            SetEntryValue(entry, defaultValue);
        }

        private void DrawEntry(ConfigEntryBase entry)
        {
            if (entry == null)
            {
                return;
            }            if (_hotas != null && _hotas.IsActionEntry(entry))
            {
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.BeginHorizontal();
                GUILayout.Label(
                    new GUIContent(LabelFor(entry), BuildEntryTooltip(entry)),
                    _rowStyle);
                DrawResetButton(entry);
                GUILayout.EndHorizontal();
                _hotas.DrawBindingDrawer(entry);
                GUILayout.EndVertical();
                return;
            }

            if (IsKey(entry, "Zoom", "Add Optical Pod Aircraft") ||
                IsKey(entry, "Turret Gimbal", "Add Turret Gimbal Aircraft"))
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
                new GUIContent(LabelFor(entry), BuildEntryTooltip(entry)),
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
                new GUIContent(LabelFor(entry), BuildEntryTooltip(entry)),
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
                new GUIContent(LabelFor(entry), BuildEntryTooltip(entry)),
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
            string currentName = EnumDisplayName(type, current);
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(
                new GUIContent(LabelFor(entry), BuildEntryTooltip(entry)),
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

            GUILayout.BeginVertical(GUI.skin.box);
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
                if (i == Array.IndexOf(values, current))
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
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(
                new GUIContent(LabelFor(entry), BuildEntryTooltip(entry)),
                _labelStyle,
                GUILayout.Width(LabelWidth));

            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = new Color(color.r, color.g, color.b, 1f);
            if (GUILayout.Button(
                    string.Empty,
                    _swatchButtonStyle,
                    GUILayout.Width(38f)))
            {
                _expandedColorEntry = ReferenceEquals(_expandedColorEntry, entry)
                    ? null
                    : entry;
            }

            GUI.backgroundColor = previous;

            string controlName = "sta_hex_" + RuntimeHelpers.GetHashCode(entry);
            GUI.SetNextControlName(controlName);
            string buffer;
            if (!_colorBuffers.TryGetValue(entry, out buffer))
            {
                buffer = ColorUtility.ToHtmlStringRGBA(color);
            }

            string hex = GUILayout.TextField(buffer, GUILayout.Width(96f));
            if (!string.Equals(hex, buffer, StringComparison.Ordinal))
            {
                _colorBuffers[entry] = hex;
                Color parsed;
                string candidate = hex.StartsWith("#") ? hex : "#" + hex;
                if (ColorUtility.TryParseHtmlString(candidate, out parsed))
                {
                    if (candidate.Length <= 7)
                    {
                        parsed.a = color.a;
                    }

                    SetEntryValue(entry, parsed);
                }
            }

            if (GUI.GetNameOfFocusedControl() != controlName)
            {
                _colorBuffers.Remove(entry);
            }

            DrawResetButton(entry);
            GUILayout.EndHorizontal();

            if (!ReferenceEquals(_expandedColorEntry, entry))
            {
                return;
            }

            GUILayout.BeginVertical(GUI.skin.box);
            color = (Color)entry.BoxedValue;
            Color updated = color;
            updated.r = DrawColorChannel("R", color.r);
            updated.g = DrawColorChannel("G", color.g);
            updated.b = DrawColorChannel("B", color.b);
            updated.a = DrawColorChannel("A", color.a);
            if (updated != color)
            {
                SetEntryValue(entry, updated);
            }

            GUILayout.EndVertical();
        }

        private float DrawColorChannel(string label, float value)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(18f));
            GUILayout.Label(label, _smallStyle, GUILayout.Width(16f));
            float updated = DrawSlider(value, 0f, 1f);
            GUILayout.Label(updated.ToString("0.00"), _smallStyle, GUILayout.Width(38f));
            GUILayout.EndHorizontal();
            return updated;
        }

        private void DrawKeyboardEntry(ConfigEntryBase entry)
        {
            KeyboardShortcut shortcut = (KeyboardShortcut)entry.BoxedValue;
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label(
                new GUIContent(LabelFor(entry), BuildEntryTooltip(entry)),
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
                new GUIContent(LabelFor(entry), BuildEntryTooltip(entry)),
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
            if (current == null)
            {
                return;
            }

            if (current.type == EventType.MouseDown &&
                current.button > 0 &&
                current.button <= 6)
            {
                SetEntryValue(
                    _bindingShortcutEntry,
                    new KeyboardShortcut(KeyCode.Mouse0 + current.button));
                _bindingShortcutEntry = null;
                current.Use();
                return;
            }

            if (current.type != EventType.KeyDown)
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

        private IEnumerable<ConfigEntryBase> GetEntriesForTab(string tab)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                ConfigEntryBase entry = _entries[i];
                if (IsKey(
                        entry,
                        "FLIR",
                        "Auto Exposure Sky Rejection"))
                {
                    continue;
                }

                if (TabFor(entry) == tab)
                {
                    yield return entry;
                }
            }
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
                case "Weapons":
                    return "HMD";
                case "AR Canopy":
                    return "AR Canopy";
                case "Targets":
                    return "Targets";
                case "Targeting Pod":
                    return "Targeting Pod";
                case "Onboard Defense":
                    return "Onboard Defense";
                case "Turret Gimbal":
                    return "Turret";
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

        private void RefreshEntries()
        {
            _entries.Clear();
            ConfigEntryBase[] entries = _config.GetConfigEntries();
            if (entries == null)
            {
                return;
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
                    string.Equals(
                        entry.Definition.Section,
                        "HOTAS",
                        StringComparison.Ordinal))
                {
                    continue;
                }

                _entries.Add(entry);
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
            for (int i = 0; i < _entries.Count; i++)
            {
                ConfigEntryBase entry = _entries[i];
                if (string.Equals(entry.Definition.Section, section, StringComparison.Ordinal) &&
                    string.Equals(entry.Definition.Key, key, StringComparison.Ordinal))
                {
                    SetEntryValue(entry, value);
                    return;
                }
            }

            ConfigEntryBase[] all = _config.GetConfigEntries();
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    ConfigEntryBase entry = all[i];
                    if (entry != null &&
                        string.Equals(entry.Definition.Section, section, StringComparison.Ordinal) &&
                        string.Equals(entry.Definition.Key, key, StringComparison.Ordinal))
                    {
                        SetEntryValue(entry, value);
                        return;
                    }
                }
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
            GUILayout.BeginVertical(GUI.skin.box);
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
                GUILayout.BeginHorizontal(GUI.skin.box);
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
                60f);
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
                GUILayout.BeginHorizontal(GUI.skin.box);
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
            if (type == typeof(StartupEffect) &&
                value is StartupEffect effect)
            {
                return StartupEffectCatalog.DisplayName(effect);
            }

            return value != null ? value.ToString() : string.Empty;
        }

        private static Array GetVisibleEnumValues(Type type)
        {
            if (type == typeof(StartupEffect))
            {
                return StartupEffectCatalog.Visible;
            }

            return Enum.GetValues(type);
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
            Close();
            _openCrosshairEditor?.Invoke();
        }

        private void SaveWindowRect()
        {
            PlayerPrefs.SetFloat("STA.Settings.X", _windowRect.x);
            PlayerPrefs.SetFloat("STA.Settings.Y", _windowRect.y);
            PlayerPrefs.SetFloat("STA.Settings.W", _windowRect.width);
            PlayerPrefs.SetFloat("STA.Settings.H", _windowRect.height);
            PlayerPrefs.Save();
        }

        private void HandleResize()
        {
            if (!_resizing)
            {
                Rect handle = new Rect(
                    _windowRect.xMax - 18f,
                    _windowRect.yMax - 18f,
                    18f,
                    18f);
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
                _windowRect.width = Mathf.Max(720f, _windowRect.width + Event.current.delta.x);
                _windowRect.height = Mathf.Max(480f, _windowRect.height + Event.current.delta.y);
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
                UnityEngine.Object.FindObjectsOfType(_chatBoxType);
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
                UnityEngine.Object.FindObjectsOfType(_chatBoxType);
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
            GUI.color = new Color(
                _themeAccent.r,
                _themeAccent.g,
                _themeAccent.b,
                0.55f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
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
            ConfigEntryBase[] entries = _config.GetConfigEntries();
            if (entries == null)
            {
                return null;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                ConfigEntryBase entry = entries[i];
                if (entry is ConfigEntry<T> typed &&
                    string.Equals(entry.Definition.Section, section, StringComparison.Ordinal) &&
                    string.Equals(entry.Definition.Key, key, StringComparison.Ordinal))
                {
                    return typed;
                }
            }

            return null;
        }

        private void UpdateThemeStyles()
        {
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

            _tabStyle.normal.background = _fieldTexture;
            _tabStyle.onNormal.background = _accentTexture;
            _tabStyle.hover.background = _accentTexture;
            _tabStyle.normal.textColor = text;
            _tabStyle.onNormal.textColor = window;
            _tabStyle.hover.textColor = window;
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
