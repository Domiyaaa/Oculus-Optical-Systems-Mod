using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed partial class SettingsWindow
    {
        private static readonly string[] SimpleTabs =
        {
            "Home", "HMD FLIR", "Vision", "Targets", "Controls", "Help"
        };

        private static readonly string[][] SimpleTabGroups =
        {
            new[] { "Home", "HMD FLIR", "Vision" },
            new[] { "Targets", "Controls" },
            new[] { "Help" }
        };

        private static readonly string[] SimpleTabGroupNames =
        {
            "START", "TUNE", "INFO"
        };

        private static readonly HashSet<string> SimpleEntryKeys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "HMD Window|Window Width",
                "HMD Window|Window Height",
                "HMD Window|Window Offset X",
                "HMD Window|Window Offset Y",
                "HMD Window|Sensor Feed Opacity",
                "HMD Window|HMD Horizontal FOV",
                "HMD Window|HMD Vertical FOV",
                "HMD Window|Lock HMD Aspect",
                "HMD Window|HMD Feed Resolution Scale",
                "HMD Window|Corner Radius",
                "HMD Window|Edge Feather",
                "HMD Frame|HMD Opacity",
                "HMD Frame|Show HMD Frame",
                "HMD Frame|Frame Brightness",
                "HMD Frame|Glow Brightness",
                "HMD Frame|HMD Frame Color",
                "Targets|Target Outlines",
                "Targets|Enemies Only",
                "Targets|Require Line Of Sight",
                "Targets|Target Outline Color",
                "Targets|Target Max Range",
                "Targets|Target Size Scale",
                "FLIR|IR Silhouette Enabled",
                "FLIR|IR Silhouette Opacity",
                "FLIR|IR Silhouette Max Range",
                "FLIR|Target Mask Require Line Of Sight",
                "FLIR|Enable Vision Feed",
                "FLIR|FLIR Polarity",
                "FLIR|FLIR Intensity",
                "Onboard Defense|Enable Onboard Defense System",
                "Onboard Defense|ODS Compact",
                "Onboard Defense|ODS Side",
                "Onboard Defense|ODS Scale",
                "Targeting Pod|Toggle Pod Key",
                "Targeting Pod|Pod HMD Placement",
                "Targeting Pod|Pod Panel Size",
                "Targeting Pod|Pod Max Zoom",
                "General|Mode",
                "General|Toggle Key",
                "General|Settings Key",
                "General|Settings Mode",
                "Crosshair Editor|Editor Key",
                "Zoom|Zoom In Key",
                "Zoom|Zoom Out Key",
                "Zoom|Zoom Reset Key",
                "Colors|Color Preset"
            };

        private static bool IsSimpleEntry(ConfigEntryBase entry)
        {
            return entry != null &&
                   SimpleEntryKeys.Contains(
                       entry.Definition.Section + "|" +
                       entry.Definition.Key);
        }

        private void DrawMenuModeSwitch()
        {
            GUILayout.Label("Mode", _smallStyle, GUILayout.Width(38f));
            Color old = GUI.backgroundColor;
            GUI.backgroundColor = CurrentMenuMode == MenuMode.Simple
                ? _themeAccent
                : Color.white;
            if (GUILayout.Button(
                    new GUIContent(
                        "Simple",
                        "Curated essentials with presets and short explanations."),
                    GUILayout.Width(64f)))
            {
                SetMenuMode(MenuMode.Simple);
            }

            GUI.backgroundColor = CurrentMenuMode == MenuMode.Advanced
                ? _themeAccent
                : Color.white;
            if (GUILayout.Button(
                    new GUIContent(
                        "Advanced",
                        "Every detailed setting, grouped by tab and subsection."),
                    GUILayout.Width(78f)))
            {
                SetMenuMode(MenuMode.Advanced);
            }

            GUI.backgroundColor = old;
        }

        private void SetMenuMode(MenuMode mode)
        {
            if (MenuModeEntry == null || MenuModeEntry.Value == mode)
            {
                return;
            }

            MenuModeEntry.Value = mode;
            _openEnum = null;
            _scroll = Vector2.zero;
            _tabChangedAt = Time.unscaledTime;
            _tab = mode == MenuMode.Simple ? "Home" : "Advanced";
            ShowStatus(
                mode == MenuMode.Simple
                    ? "Simple mode. Advanced settings are one click away."
                    : "Advanced mode. All detailed settings are available.");
        }

        private bool IsSimpleMode()
        {
            return CurrentMenuMode == MenuMode.Simple;
        }

        private void DrawSimplePage(string tab)
        {
            switch (tab)
            {
                case "Home":
                    DrawSimpleHome();
                    break;
                case "HMD FLIR":
                    DrawSimpleHmdFlir();
                    break;
                case "Vision":
                    DrawSimpleVision();
                    break;
                case "Targets":
                    DrawSimpleTargets();
                    break;
                case "Controls":
                    DrawSimpleControls();
                    break;
                default:
                    DrawSimpleHelp();
                    break;
            }
        }

        private GUIStyle SimpleSubsectionStyle()
        {
            if (_subsectionStyle == null)
            {
                _subsectionStyle = new GUIStyle(GUI.skin.button)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontStyle = FontStyle.Bold,
                    fontSize = _sectionStyle != null
                        ? _sectionStyle.fontSize
                        : 13,
                    richText = false
                };
                _subsectionStyle.normal.textColor = _themeAccent;
                _subsectionStyle.hover.textColor = _themeText;
                _subsectionStyle.active.textColor = _themeText;
            }

            return _subsectionStyle;
        }

        private string SimpleValue(string key)
        {
            ConfigEntryBase entry = FindEntry(key);
            return entry != null && entry.BoxedValue != null
                ? entry.BoxedValue.ToString()
                : "--";
        }

        private string SimpleOnOff(string key)
        {
            ConfigEntryBase entry = FindEntry(key);
            if (entry == null || entry.BoxedValue == null)
            {
                return "--";
            }

            return entry.BoxedValue is bool value && value
                ? "On"
                : "Off";
        }

        private void DrawSimpleHome()
        {
            GUILayout.Label(
                "See-Through Airframe",
                _sectionStyle);
            GUILayout.Label(
                "Start here. Simple mode shows the settings most people need. " +
                "Advanced mode keeps every detailed option available.",
                _smallStyle);
            GUILayout.Label(
                "Current: Vision " +
                SimpleValue("General|Mode") +
                "  |  HMD opacity " +
                SimpleValue("HMD Frame|HMD Opacity") +
                "  |  Colors " +
                SimpleValue("Colors|Color Preset") +
                "  |  Target outlines " +
                SimpleOnOff("Targets|Target Outlines") +
                "  |  Units " +
                (PlayerSettings.unitSystem ==
                 PlayerSettings.UnitSystem.Imperial
                    ? "Imperial"
                    : "Metric"),
                _smallStyle);

            GUILayout.Space(6f);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("Recommended setup", SimpleSubsectionStyle());
            GUILayout.Label(
                "A balanced HMD setup: FLIR feed and IR silhouette on, " +
                "target outlines on, and matched game units.",
                _smallStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "Apply Recommended",
                    GUILayout.Height(30f),
                    GUILayout.Width(180f)))
            {
                ApplySimplePreset(SimplePreset.Recommended);
            }

            if (GUILayout.Button(
                    "Minimal HMD",
                    GUILayout.Height(30f),
                    GUILayout.Width(140f)))
            {
                ApplySimplePreset(SimplePreset.MinimalHud);
            }

            if (GUILayout.Button(
                    "Performance",
                    GUILayout.Height(30f),
                    GUILayout.Width(140f)))
            {
                ApplySimplePreset(SimplePreset.Performance);
            }

            if (GUILayout.Button(
                    "Cinematic",
                    GUILayout.Height(30f),
                    GUILayout.Width(140f)))
            {
                ApplySimplePreset(SimplePreset.Cinematic);
            }

            GUILayout.EndHorizontal();
            if (GUILayout.Button(
                    "Restore visual defaults",
                    GUILayout.Width(190f)))
            {
                ApplySimplePreset(SimplePreset.Default);
            }

            GUILayout.EndVertical();

            GUILayout.Space(6f);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("Master switches", SimpleSubsectionStyle());
            DrawSimpleEntry("FLIR|Enable Vision Feed");
            DrawSimpleEntry("FLIR|IR Silhouette Enabled");
            DrawSimpleEntry("Targets|Target Outlines");
            DrawSimpleEntry("Onboard Defense|Enable Onboard Defense System");
            GUILayout.EndVertical();

            GUILayout.Space(6f);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("Quick actions", SimpleSubsectionStyle());
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "Open Crosshair Settings",
                    GUILayout.Height(28f),
                    GUILayout.Width(200f)))
            {
                _openCrosshairEditor?.Invoke();
            }

            if (GUILayout.Button(
                    "Open Advanced Settings",
                    GUILayout.Height(28f),
                    GUILayout.Width(210f)))
            {
                SetMenuMode(MenuMode.Advanced);
            }

            GUILayout.EndHorizontal();
            GUILayout.Label(
                "F8 opens marker and gun sight settings plus presets. " +
                "The HMD is the primary overlay; AR Canopy is optional in Advanced.",
                _smallStyle);
            GUILayout.EndVertical();
        }

        private void DrawSimpleHmdFlir()
        {
            GUILayout.Label("HMD FLIR", _sectionStyle);
            GUILayout.Label(
                "The helmet-mounted display is the primary overlay. These are " +
                "the core geometry, display, and color controls. Detailed FLIR " +
                "exposure and tone remain under Advanced > FLIR.",
                _smallStyle);
            DrawSimpleSection(
                "Window",
                "Size and position of the helmet display.",
                "HMD Window|Window Width",
                "HMD Window|Window Height",
                "HMD Window|Window Offset X",
                "HMD Window|Window Offset Y",
                "HMD Window|Sensor Feed Opacity");
            DrawSimpleSection(
                "Projection",
                "Helmet field of view and aspect.",
                "HMD Window|HMD Horizontal FOV",
                "HMD Window|HMD Vertical FOV",
                "HMD Window|Lock HMD Aspect");
            DrawSimpleSection(
                "Display",
                "Opacity, resolution, and the physical HMD frame.",
                "HMD Frame|HMD Opacity",
                "HMD Window|HMD Feed Resolution Scale",
                "HMD Frame|Show HMD Frame",
                "HMD Frame|Frame Brightness",
                "HMD Frame|Glow Brightness",
                "HMD Window|Corner Radius",
                "HMD Window|Edge Feather");
            DrawSimpleSection(
                "Colors",
                "Color presets tint the HMD and all linked HUD elements. " +
                "HMD Frame Color overrides the frame.",
                "Colors|Color Preset",
                "HMD Frame|HMD Frame Color");
            DrawHmdColorPresetButtons();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "More HMD options (Advanced)",
                    GUILayout.Width(220f)))
            {
                SetMenuMode(MenuMode.Advanced);
                SelectTab("HMD");
            }

            if (GUILayout.Button(
                    "More FLIR options (Advanced)",
                    GUILayout.Width(220f)))
            {
                SetMenuMode(MenuMode.Advanced);
                SelectTab("FLIR");
            }

            GUILayout.EndHorizontal();
        }

        private void DrawHmdColorPresetButtons()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Quick colors", _smallStyle, GUILayout.Width(80f));
            DrawColorPresetButton("Green", ColorPreset.Green);
            DrawColorPresetButton("Blue", ColorPreset.Blue);
            DrawColorPresetButton("Orange", ColorPreset.Orange);
            DrawColorPresetButton("White", ColorPreset.White);
            DrawColorPresetButton("Red", ColorPreset.Red);
            DrawColorPresetButton("Custom", ColorPreset.Custom);
            GUILayout.EndHorizontal();
        }

        private void DrawColorPresetButton(
            string label,
            ColorPreset preset)
        {
            if (GUILayout.Button(label, GUILayout.Width(62f)))
            {
                SetValueByKey("Colors", "Color Preset", preset);
                ShowStatus("Color preset: " + preset + ".");
            }
        }

        private void DrawSimpleVision()
        {
            GUILayout.Label("Vision", _sectionStyle);
            GUILayout.Label(
                "Choose the vision mode and the main FLIR look. Detailed " +
                "exposure, tone, and startup settings are in Advanced.",
                _smallStyle);
            DrawSimpleSection(
                "Mode",
                "Cycle with the toggle key or choose a default mode.",
                "General|Mode",
                "General|Toggle Key",
                "FLIR|Enable Vision Feed",
                "FLIR|FLIR Polarity",
                "FLIR|FLIR Intensity");
            DrawSimpleSection(
                "Target visibility",
                "IR silhouette and line-of-sight behavior.",
                "FLIR|IR Silhouette Enabled",
                "FLIR|IR Silhouette Opacity",
                "FLIR|IR Silhouette Max Range",
                "FLIR|Target Mask Require Line Of Sight");
            DrawSimpleSection(
                "Colors",
                "A preset keeps every HUD and FLIR color coordinated.",
                "Colors|Color Preset");
            if (GUILayout.Button(
                    "More vision options (Advanced)",
                    GUILayout.Width(230f)))
            {
                SetMenuMode(MenuMode.Advanced);
                SelectTab("FLIR");
            }
        }

        private void DrawSimpleTargets()
        {
            GUILayout.Label("Targets", _sectionStyle);
            GUILayout.Label(
                "Target outlines, target markers, the targeting pod, and ODS.",
                _smallStyle);
            DrawSimpleSection(
                "Target outlines",
                "Outline detected targets on the feed.",
                "Targets|Target Outlines",
                "Targets|Enemies Only",
                "Targets|Require Line Of Sight",
                "Targets|Target Outline Color",
                "Targets|Target Max Range",
                "Targets|Target Size Scale");
            DrawSimpleSection(
                "Targeting Pod",
                "The head-fixed targeting pod display.",
                "Targeting Pod|Toggle Pod Key",
                "Targeting Pod|Pod HMD Placement",
                "Targeting Pod|Pod Panel Size",
                "Targeting Pod|Pod Max Zoom");
            if (GUILayout.Button(
                    "More target options (Advanced)",
                    GUILayout.Width(230f)))
            {
                SetMenuMode(MenuMode.Advanced);
                SelectTab("Targets");
            }
        }

        private void DrawSimpleControls()
        {
            GUILayout.Label("Controls", _sectionStyle);
            GUILayout.Label(
                "The main bindings. Open Advanced for every HOTAS action and " +
                "per-action binding.",
                _smallStyle);
            DrawSimpleSection(
                "Primary keys",
                "Keyboard shortcuts for the most-used actions.",
                "General|Toggle Key",
                "General|Settings Key",
                "Crosshair Editor|Editor Key",
                "Zoom|Zoom In Key",
                "Zoom|Zoom Out Key",
                "Zoom|Zoom Reset Key",
                "Targeting Pod|Toggle Pod Key");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    "Open Advanced Controls",
                    GUILayout.Width(200f)))
            {
                SetMenuMode(MenuMode.Advanced);
                SelectTab("Controls");
            }

            if (GUILayout.Button(
                    "Open Controls Guide",
                    GUILayout.Width(180f)))
            {
                _tab = "Guide";
            }

            GUILayout.EndHorizontal();
        }

        private void DrawSimpleHelp()
        {
            GUILayout.Label("Help", _sectionStyle);
            GUILayout.Label(
                "Simple mode is the recommended starting point. Advanced mode " +
                "keeps the full settings catalog, including performance, FLIR " +
                "tuning, per-aircraft overrides, and diagnostics.",
                _smallStyle);
            DrawSimpleSection(
                "Not finding a setting?",
                "Switch to Advanced. Search works in both modes.",
                "General|Settings Mode");
            if (GUILayout.Button(
                    "Switch to Advanced Settings",
                    GUILayout.Height(30f),
                    GUILayout.Width(240f)))
            {
                SetMenuMode(MenuMode.Advanced);
            }

            GUILayout.Space(6f);
            GUILayout.Label(
                "Tip: F8 opens marker and gun sight settings plus presets. " +
                "The HMD is the primary overlay; AR Canopy remains available " +
                "under Advanced.",
                _smallStyle);
        }

        private void DrawSimpleSection(
            string title,
            string description,
            params string[] keys)
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(title, SimpleSubsectionStyle());
            if (!string.IsNullOrEmpty(description))
            {
                GUILayout.Label(description, _smallStyle);
            }

            for (int i = 0; i < keys.Length; i++)
            {
                DrawSimpleEntry(keys[i]);
            }

            GUILayout.EndVertical();
            GUILayout.Space(4f);
        }

        private void DrawSimpleEntry(string key)
        {
            ConfigEntryBase entry = FindEntry(key);
            if (entry == null)
            {
                return;
            }

            DrawEntry(entry);
        }

        private ConfigEntryBase FindEntry(string compoundKey)
        {
            int separator = compoundKey.IndexOf('|');
            if (separator <= 0)
            {
                return null;
            }

            string section = compoundKey.Substring(0, separator);
            string key = compoundKey.Substring(separator + 1);
            for (int i = 0; i < _entries.Count; i++)
            {
                ConfigEntryBase entry = _entries[i];
                if (entry != null &&
                    string.Equals(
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

            ConfigEntryBase[] all = _config.GetConfigEntries();
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    ConfigEntryBase entry = all[i];
                    if (entry != null &&
                        string.Equals(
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
            }

            return null;
        }

        private enum SimplePreset
        {
            Recommended = 0,
            MinimalHud = 1,
            Performance = 2,
            Cinematic = 3,
            Default = 4
        }

        private void ApplySimplePreset(SimplePreset preset)
        {
            switch (preset)
            {
                case SimplePreset.Recommended:
                    SetValueByKey("FLIR", "Enable Vision Feed", true);
                    SetValueByKey("FLIR", "IR Silhouette Enabled", true);
                    SetValueByKey("Targets", "Target Outlines", true);
                    SetValueByKey("HMD Frame", "HMD Opacity", 0.8f);
                    SetValueByKey("HMD Window", "Window Width", 0.55f);
                    SetValueByKey("HMD Window", "Window Height", 0.75f);
                    SetValueByKey(
                        "HMD Window",
                        "HMD Feed Resolution Scale",
                        0.8f);
                    SetValueByKey(
                        "Onboard Defense",
                        "ODS Compact",
                        true);
                    ShowStatus("Applied Recommended HMD preset.");
                    break;
                case SimplePreset.MinimalHud:
                    SetValueByKey("HMD Frame", "HMD Opacity", 0.62f);
                    SetValueByKey("HMD Window", "Window Width", 0.45f);
                    SetValueByKey("HMD Window", "Window Height", 0.62f);
                    SetValueByKey(
                        "HMD Window",
                        "HMD Feed Resolution Scale",
                        0.6f);
                    SetValueByKey("FLIR", "IR Silhouette Enabled", false);
                    SetValueByKey("Targets", "Target Outlines", false);
                    SetValueByKey(
                        "Onboard Defense",
                        "Enable Onboard Defense System",
                        false);
                    ShowStatus("Applied Minimal HMD preset.");
                    break;
                case SimplePreset.Performance:
                    ApplyPerformanceProfile();
                    SetValueByKey(
                        "HMD Window",
                        "HMD Feed Resolution Scale",
                        0.6f);
                    SetValueByKey("HMD Frame", "Show HMD Frame", false);
                    SetValueByKey("FLIR", "IR Silhouette Enabled", false);
                    SetValueByKey(
                        "Onboard Defense",
                        "Enable Onboard Defense System",
                        false);
                    ShowStatus("Applied Performance preset.");
                    break;
                case SimplePreset.Cinematic:
                    SetValueByKey("FLIR", "Enable Vision Feed", true);
                    SetValueByKey("FLIR", "IR Silhouette Enabled", true);
                    SetValueByKey("Targets", "Target Outlines", true);
                    SetValueByKey("HMD Frame", "HMD Opacity", 0.92f);
                    SetValueByKey("HMD Window", "Window Width", 0.65f);
                    SetValueByKey("HMD Window", "Window Height", 0.85f);
                    SetValueByKey(
                        "HMD Window",
                        "HMD Feed Resolution Scale",
                        1f);
                    SetValueByKey("HMD Frame", "Show HMD Frame", true);
                    SetValueByKey(
                        "Onboard Defense",
                        "Enable Onboard Defense System",
                        true);
                    SetValueByKey("Zoom", "Adaptive Resolution", false);
                    SetValueByKey(
                        "Zoom",
                        "Standard Resolution Scale",
                        1f);
                    SetValueByKey(
                        "Zoom",
                        "Optical Pod Resolution Scale",
                        1f);
                    ShowStatus("Applied Cinematic HMD preset.");
                    break;
                default:
                    ResetVisualSettings();
                    ShowStatus("Restored visual defaults.");
                    break;
            }
        }

        private void ResetVisualSettings()
        {
            HashSet<string> sections =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "AR Canopy",
                    "Targets",
                    "FLIR",
                    "Onboard Defense",
                    "Zoom",
                    "Vision",
                    "HMD Frame",
                    "HMD Window",
                    "Startup",
                    "Colors",
                    "CCTV",
                    "Light Amp",
                    "Sensor Effects"
                };
            int changed = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                ConfigEntryBase entry = _entries[i];
                if (entry == null ||
                    entry.DefaultValue == null ||
                    entry.SettingType == typeof(KeyboardShortcut) ||
                    !sections.Contains(entry.Definition.Section) ||
                    (_hotas != null && _hotas.IsActionEntry(entry)))
                {
                    continue;
                }

                if (ConfigValuesEqual(entry.BoxedValue, entry.DefaultValue))
                {
                    continue;
                }

                SetEntryValue(entry, entry.DefaultValue);
                changed++;
            }

            ShowStatus("Restored " + changed + " visual setting" +
                       (changed == 1 ? string.Empty : "s") + " to defaults.");
        }
    }
}
