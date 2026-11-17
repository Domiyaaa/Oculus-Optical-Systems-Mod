using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed partial class SettingsWindow
    {
        private sealed class SettingsSubsectionDef
        {
            public string Tab = string.Empty;
            public string Id = string.Empty;
            public string Title = string.Empty;
            public string Description = string.Empty;
            public int Order;
            public bool Advanced;
        }

        private bool _modifiedOnly;
        private GUIStyle _subsectionStyle;

        private static readonly Dictionary<string, SettingsSubsectionDef>
            SubsectionCatalog = BuildSubsectionCatalog();

        private static Dictionary<string, SettingsSubsectionDef>
            BuildSubsectionCatalog()
        {
            Dictionary<string, SettingsSubsectionDef> catalog =
                new Dictionary<string, SettingsSubsectionDef>(
                    StringComparer.OrdinalIgnoreCase);

            AddSubsection(catalog, "General", "master", "Master Controls",
                "Vision mode, the main hotkeys, and quick actions.", 0);
            AddSubsection(catalog, "General", "hud", "HUD & Notifications",
                "On-screen notifications and the fade between vision modes.", 1);
            AddSubsection(catalog, "General", "feed", "Feed Behavior",
                "Core feed timing and notification behavior.", 2);
            AddSubsection(catalog, "General", "performance", "Performance & Reset",
                "Diagnostics and performance-related general options.", 3);

            AddSubsection(catalog, "Vision", "mode", "Mode Selection",
                "Off, FLIR, CCTV, and Light Amp selection.", 0);
            AddSubsection(catalog, "Vision", "cctv", "CCTV Tone",
                "Color, exposure, and scanline controls for CCTV.", 1);
            AddSubsection(catalog, "Vision", "lightamp", "Light Amp",
                "Gain, bloom, noise, and color controls for Light Amp.", 2);
            AddSubsection(catalog, "Vision", "transition", "Transition & Fade",
                "Feed transition timing and visibility.", 3);

            AddSubsection(catalog, "FLIR", "feed", "Feed & Enable",
                "Master feed switch and the base FLIR look.", 0);
            AddSubsection(catalog, "FLIR", "auto", "Auto Exposure",
                "Metering, target brightness, deadband, and exposure trim.", 1);
            AddSubsection(catalog, "FLIR", "tone", "Tone & Palette",
                "Gain, contrast, brightness, gamma, polarity, and black level.", 2);
            AddSubsection(catalog, "FLIR", "noise", "Noise & Scanlines",
                "Sensor noise, scanlines, and noise reduction.", 3);
            AddSubsection(catalog, "FLIR", "performance", "Performance & Update",
                "Feed update rate, adaptive feed rate, and contour/outline rates.", 4);
            AddSubsection(catalog, "FLIR", "sensor", "Sensor Effects",
                "Nuke distortion and screen-space dead-pixel effects.", 5);
            AddSubsection(catalog, "FLIR", "silhouette", "IR Silhouette",
                "Mesh-fill silhouette scope, opacity, buildings, and target mask diagnostics.", 6);
            AddSubsection(catalog, "FLIR", "presets", "Day/Night Presets",
                "Serialized FLIR day and night looks.", 7);

            AddSubsection(catalog, "Startup", "effect", "Startup Effect",
                "Reveal style, effect-specific controls, and Oculus startup splash.", 0);
            AddSubsection(catalog, "Startup", "timing", "Timing & Curve",
                "Duration, delay, replay, and reveal curve.", 1);
            AddSubsection(catalog, "Startup", "overrides", "Aircraft Overrides",
                "Per-aircraft startup profiles.", 2);

            AddSubsection(catalog, "Colors", "ui", "UI Theme",
                "Settings window accent, text, field, and slider colors.", 0);
            AddSubsection(catalog, "Colors", "presets", "Color Presets",
                "Global color preset selection.", 1);

            AddSubsection(catalog, "HMD", "window", "Window Size & Position",
                "Projected window size, offsets, and shape.", 0);
            AddSubsection(catalog, "HMD", "projection", "Projection & FOV",
                "Helmet projection FOV, aspect, and fullscreen clamping.", 1);
            AddSubsection(catalog, "HMD", "frame", "Frame & Glow",
                "HMD frame, glow, shadow, border, and opacity.", 2);
            AddSubsection(catalog, "HMD", "compositing", "Compositing",
                "Cockpit overlay mode and feed plane distance.", 3);
            AddSubsection(catalog, "HMD", "performance", "Performance",
                "HMD feed resolution, fast-feed coverage, and fullscreen FOV clamping.", 4);
            AddSubsection(catalog, "HMD", "weapons", "Own Weapons",
                "Hide own weapons while the HMD is active.", 5);

            AddSubsection(catalog, "AR Canopy", "feed", "Canopy Feed",
                "Feed distance, overscan, and resolution.", 0);
            AddSubsection(catalog, "AR Canopy", "hud", "Canopy HUD",
                "Optional Reference HUD style, font, density, scale, opacity, color, weapon panel, station strip, and gunsight.", 1);
            AddSubsection(catalog, "AR Canopy", "ods", "ODS",
                "AR Canopy onboard-defense side panel.", 2);
            AddSubsection(catalog, "AR Canopy", "markers", "Target Markers",
                "Marker filters, range, counts, and label options.", 3);
            AddSubsection(catalog, "AR Canopy", "cues", "NEZ, SHOOT & Hitmarkers",
                "Weapon envelope cues, notch indicators, and hitmarkers.", 4);
            AddSubsection(catalog, "AR Canopy", "gunsight", "Gun Sight",
                "Boresight, pipper, and gun line.", 5);
            AddSubsection(catalog, "AR Canopy", "colors", "Colors",
                "Marker and cue colors for AR Canopy.", 6);

            AddSubsection(catalog, "Targets", "outlines", "Target Outlines",
                "Outline style, color, range, marker opacity, and 10 ms HMD crosshair updates.", 0);
            AddSubsection(catalog, "Targets", "filters", "Marking Filters",
                "Which contacts are marked and line-of-sight requirements.", 1);
            AddSubsection(catalog, "Targets", "contours", "Contour Rendering",
                "Contour mask, scope, smoothing, and resolution.", 2);
            AddSubsection(catalog, "Targets", "scale", "Marker Style & Scale",
                "Marker size, screen size limits, and scaling mode.", 3);

            AddSubsection(catalog, "Targeting Pod", "controls", "Pod Keys",
                "Keyboard bindings for pod mode, submodes, targets, lines, and view reset.", 0);
            AddSubsection(catalog, "Targeting Pod", "display", "Pod Display",
                "Panel placement, size, and head-fixed display options.", 1);
            AddSubsection(catalog, "Targeting Pod", "camera", "Camera & Zoom",
                "Pod FOV, zoom limits, and camera smoothing.", 2);
            AddSubsection(catalog, "Targeting Pod", "tracking", "Target Tracking",
                "Track response, slew, lead, and auto-acquire.", 3);
            AddSubsection(catalog, "Targeting Pod", "hud", "HUD Styling",
                "Pod HUD text, boxes, lines, and symbology.", 4);
            AddSubsection(catalog, "Targeting Pod", "td", "TD Cursor",
                "TD designator cursor, gate, ticks, and labels.", 5);
            AddSubsection(catalog, "Targeting Pod", "limits", "Gimbal Limits",
                "Azimuth/elevation limits and limit warnings.", 6);
            AddSubsection(catalog, "Targeting Pod", "gamehud", "Game HUD",
                "Hide the stock game HUD while the pod is active.", 7);
            AddSubsection(catalog, "Targeting Pod", "colors", "Colors",
                "Pod HUD and TD colors.", 8);

            AddSubsection(catalog, "Onboard Defense", "enable", "Enable & Placement",
                "ODS switch, side, size, placement, and panel styling.", 0);
            AddSubsection(catalog, "Onboard Defense", "ring", "Ring & Range",
                "Compass ring, range, own-ship, and heading box.", 1);
            AddSubsection(catalog, "Onboard Defense", "contacts", "Contacts",
                "Missile lines, contact count, and alert behavior.", 2);
            AddSubsection(catalog, "Onboard Defense", "labels", "Labels & Readouts",
                "Which labels and readouts are shown.", 3);
            AddSubsection(catalog, "Onboard Defense", "alerts", "Alerts",
                "Missile-warning flash and alert state.", 4);
            AddSubsection(catalog, "Onboard Defense", "colors", "Colors",
                "Ring, heading, missile, and alert colors.", 5);


            AddSubsection(catalog, "Turret", "enable", "Enable & Aircraft",
                "Turret gimbal switch and aircraft token list.", 0);
            AddSubsection(catalog, "Turret", "style", "Display Style",
                "Gauge/plan-view style, text style, and gunner layout.", 1);
            AddSubsection(catalog, "Turret", "plan", "Plan View",
                "Plan-view corner, size, margin, labels, and ticks.", 2);
            AddSubsection(catalog, "Turret", "gauges", "Gauges & Labels",
                "Box size, margins, opacity, lines, markers, and text.", 3);
            AddSubsection(catalog, "Turret", "limits", "Limits & Warnings",
                "Limit ticks, warnings, flash, and aim diagnostics.", 4);
            AddSubsection(catalog, "Turret", "colors", "Colors",
                "Primary, secondary, text, warning, and coincidence colors.", 5);

            AddSubsection(catalog, "Zoom", "controls", "Zoom Controls",
                "Zoom keys, speed, acceleration, curve, and smoothing.", 0);
            AddSubsection(catalog, "Zoom", "pod", "Optical Pod Aircraft",
                "Optical-pod max zoom and aircraft tokens.", 1);
            AddSubsection(catalog, "Zoom", "clarity", "Clarity & Resolution",
                "Clarity preset, resolution scale, adaptive resolution, and filter.", 2);
            AddSubsection(catalog, "Zoom", "pixelation", "Pixelation",
                "Digital zoom pixelation, pixel scale, start zoom, and softness.", 3);
            AddSubsection(catalog, "Zoom", "hud", "Zoom HUD",
                "Zoom readout placement, format, style, size, and fade.", 4);
            AddSubsection(catalog, "Zoom", "fov", "FLIR FOV Linking",
                "Link FLIR FOV to cockpit FOV and set the fixed base FOV.", 5);
            AddSubsection(catalog, "Zoom", "overrides", "Aircraft Overrides",
                "Per-aircraft zoom profiles.", 6);

            AddSubsection(catalog, "Controls", "presets", "Preset Keys",
                "Keyboard-only day, night, CCTV, and Light Amp shortcuts.", 0);

            AddSubsection(catalog, "Editor", "png", "PNG Markers",
                "Custom PNG marker path and import behavior.", 0);
            AddSubsection(catalog, "Editor", "behavior", "Behavior",
                "Pause and cursor behavior while editing.", 1);
            AddSubsection(catalog, "Editor", "editor", "Crosshair Editor",
                "Open the F8 editor and edit marker layers.", 2);

            AddSubsection(catalog, "Advanced", "performance", "Performance",
                "Performance statistics and Vulkan feed rate.", 0);
            AddSubsection(catalog, "Advanced", "tester", "Tester Console",
                "Tester console key and diagnostics.", 1);
            AddSubsection(catalog, "Advanced", "diagnostics", "Diagnostics",
                "General diagnostic switches.", 2);
            AddSubsection(catalog, "Advanced", "hidden", "Migration & Hidden",
                "Internal migration flags. Leave these alone unless troubleshooting.", 3,
                true);

            return catalog;
        }

        private static void AddSubsection(
            Dictionary<string, SettingsSubsectionDef> catalog,
            string tab,
            string id,
            string title,
            string description,
            int order,
            bool advanced = false)
        {
            string key = tab + "|" + id;
            catalog[key] = new SettingsSubsectionDef
            {
                Tab = tab,
                Id = id,
                Title = title,
                Description = description,
                Order = order,
                Advanced = advanced
            };
        }

        private static SettingsSubsectionDef GetSubsectionDef(
            string tab,
            string id)
        {
            SettingsSubsectionDef def;
            if (SubsectionCatalog.TryGetValue(tab + "|" + id, out def))
            {
                return def;
            }

            return new SettingsSubsectionDef
            {
                Tab = tab,
                Id = id,
                Title = PrettifyId(id),
                Description = string.Empty,
                Order = 500,
                Advanced = false
            };
        }

        private static string PrettifyId(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return "Other";
            }

            string text = id.Replace('_', ' ').Replace('/', ' ');
            if (text.Length == 0)
            {
                return "Other";
            }

            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private void DrawSubsectionToolbar()
        {
            GUILayout.BeginHorizontal();
            _modifiedOnly = GUILayout.Toggle(
                _modifiedOnly,
                new GUIContent(
                    "Modified only",
                    "Show only settings that differ from their default value."),
                GUILayout.Width(125f));
            if (GUILayout.Button(
                    new GUIContent("Expand all", "Expand every subsection on this tab."),
                    GUILayout.Width(90f)))
            {
                SetAllSubsections(true);
            }

            if (GUILayout.Button(
                    new GUIContent("Collapse all", "Collapse every subsection on this tab."),
                    GUILayout.Width(100f)))
            {
                SetAllSubsections(false);
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(
                _modifiedOnly ? "Showing modified settings" : string.Empty,
                _smallStyle);
            GUILayout.EndHorizontal();
            GUILayout.Space(2f);
        }

        private void DrawEntries(IEnumerable<ConfigEntryBase> entries)
        {
            List<ConfigEntryBase> list = new List<ConfigEntryBase>();
            if (entries != null)
            {
                foreach (ConfigEntryBase entry in entries)
                {
                    if (entry == null)
                    {
                        continue;
                    }

                    if (_modifiedOnly && !IsEntryModified(entry))
                    {
                        continue;
                    }

                    list.Add(entry);
                }
            }

            if (list.Count == 0)
            {
                GUILayout.Label(
                    _modifiedOnly
                        ? "No modified settings on this tab."
                        : "No settings are available on this tab.",
                    _smallStyle);
                return;
            }

            Dictionary<string, List<ConfigEntryBase>> groups =
                new Dictionary<string, List<ConfigEntryBase>>(
                    StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < list.Count; i++)
            {
                ConfigEntryBase entry = list[i];
                string id = SubsectionFor(entry);
                List<ConfigEntryBase> group;
                if (!groups.TryGetValue(id, out group))
                {
                    group = new List<ConfigEntryBase>();
                    groups.Add(id, group);
                }

                group.Add(entry);
            }

            List<string> order = new List<string>(groups.Keys);
            order.Sort((a, b) =>
            {
                SettingsSubsectionDef left = GetSubsectionDef(_tab, a);
                SettingsSubsectionDef right = GetSubsectionDef(_tab, b);
                int result = left.Order.CompareTo(right.Order);
                return result != 0
                    ? result
                    : string.CompareOrdinal(left.Title, right.Title);
            });

            for (int i = 0; i < order.Count; i++)
            {
                string id = order[i];
                DrawSubsection(id, groups[id]);
            }
        }

        private void DrawSubsection(
            string id,
            List<ConfigEntryBase> entries)
        {
            SettingsSubsectionDef def = GetSubsectionDef(_tab, id);
            bool expanded = GetSubsectionExpanded(def);
            int modified = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (IsEntryModified(entries[i]))
                {
                    modified++;
                }
            }

            if (_subsectionStyle == null ||
                _subsectionStyle.fontSize != _sectionStyle.fontSize)
            {
                _subsectionStyle = new GUIStyle(GUI.skin.button)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontStyle = FontStyle.Bold,
                    fontSize = _sectionStyle.fontSize,
                    richText = false
                };
                _subsectionStyle.normal.textColor = _themeAccent;
                _subsectionStyle.hover.textColor = _themeText;
                _subsectionStyle.active.textColor = _themeText;
            }

            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    (expanded ? "▼  " : "▶  ") + def.Title,
                    _subsectionStyle,
                    GUILayout.ExpandWidth(true)))
            {
                SetSubsectionExpanded(def, !expanded);
            }

            GUILayout.Label(
                entries.Count +
                (entries.Count == 1 ? " setting" : " settings") +
                (modified > 0 ? "  •  " + modified + " changed" : string.Empty),
                _smallStyle,
                GUILayout.Width(150f));
            if (!def.Advanced &&
                CanResetSubsection(entries) &&
                GUILayout.Button(
                    new GUIContent(
                        "Reset",
                        "Restore every setting in this subsection to its default."),
                    GUILayout.Width(58f)))
            {
                ResetSubsection(def, entries);
            }

            GUILayout.EndHorizontal();
            if (expanded)
            {
                if (!string.IsNullOrEmpty(def.Description))
                {
                    GUILayout.Label(def.Description, _smallStyle);
                }

                GUILayout.Space(2f);
                for (int i = 0; i < entries.Count; i++)
                {
                    DrawEntry(entries[i]);
                }
            }

            GUILayout.EndVertical();
            GUILayout.Space(4f);
        }

        private bool GetSubsectionExpanded(SettingsSubsectionDef def)
        {
            string key = SubsectionPrefKey(def);
            int defaultExpanded =
                !def.Advanced && def.Order == 0 ? 1 : 0;
            return PlayerPrefs.GetInt(key, defaultExpanded) != 0;
        }

        private void SetSubsectionExpanded(
            SettingsSubsectionDef def,
            bool expanded)
        {
            PlayerPrefs.SetInt(
                SubsectionPrefKey(def),
                expanded ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void SetAllSubsections(bool expanded)
        {
            foreach (KeyValuePair<string, SettingsSubsectionDef> entry in
                     SubsectionCatalog)
            {
                SettingsSubsectionDef def = entry.Value;
                if (string.Equals(def.Tab, _tab, StringComparison.Ordinal))
                {
                    PlayerPrefs.SetInt(
                        SubsectionPrefKey(def),
                        expanded ? 1 : 0);
                }
            }

            PlayerPrefs.Save();
        }

        private string SubsectionPrefKey(SettingsSubsectionDef def)
        {
            return "STA.Settings.Sub." + def.Tab + "." + def.Id;
        }

        private bool CanResetSubsection(List<ConfigEntryBase> entries)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                ConfigEntryBase entry = entries[i];
                if (entry != null &&
                    entry.DefaultValue != null &&
                    entry.SettingType != typeof(KeyboardShortcut) &&
                    (_hotas == null || !_hotas.IsActionEntry(entry)))
                {
                    return true;
                }
            }

            return false;
        }

        private void ResetSubsection(
            SettingsSubsectionDef def,
            List<ConfigEntryBase> entries)
        {
            int changed = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                ConfigEntryBase entry = entries[i];
                if (entry == null ||
                    entry.DefaultValue == null ||
                    entry.SettingType == typeof(KeyboardShortcut) ||
                    (_hotas != null && _hotas.IsActionEntry(entry)))
                {
                    continue;
                }

                if (ConfigValuesEqual(entry.BoxedValue, entry.DefaultValue))
                {
                    continue;
                }

                _numberBuffers.Remove(entry);
                _colorBuffers.Remove(entry);
                SetEntryValue(entry, entry.DefaultValue);
                changed++;
            }

            ShowStatus(
                "Reset " + def.Title + " (" + changed + " setting" +
                (changed == 1 ? string.Empty : "s") + ").");
        }

        private void DrawSearchResults()
        {
            string query = _search.Trim();
            string lastBreadcrumb = null;
            int shown = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                ConfigEntryBase entry = _entries[i];
                if (entry == null)
                {
                    continue;
                }

                string haystack =
                    entry.Definition.Section + " " +
                    entry.Definition.Key + " " +
                    (entry.Description != null
                        ? (entry.Description.Description ?? string.Empty)
                        : string.Empty);
                if (haystack.IndexOf(
                        query,
                        StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                if (_modifiedOnly && !IsEntryModified(entry))
                {
                    continue;
                }

                string tab = TabFor(entry);
                SettingsSubsectionDef def = GetSubsectionDef(
                    tab,
                    SubsectionFor(entry));
                string breadcrumb = tab + "  >  " + def.Title;
                if (!string.Equals(
                        breadcrumb,
                        lastBreadcrumb,
                        StringComparison.Ordinal))
                {
                    if (shown > 0)
                    {
                        GUILayout.Space(6f);
                    }

                    GUILayout.Label(breadcrumb, _sectionStyle);
                    lastBreadcrumb = breadcrumb;
                }

                GUILayout.Label(
                    (IsSimpleEntry(entry) ? "BASIC" : "ADVANCED") +
                    "  " + entry.Definition.Section + " / " +
                    entry.Definition.Key,
                    _smallStyle);
                DrawEntry(entry);
                shown++;
            }

            if (shown == 0)
            {
                GUILayout.Label(
                    _modifiedOnly
                        ? "No modified settings match the search."
                        : "No settings match the search.",
                    _smallStyle);
            }
        }

        private static bool IsEntryModified(ConfigEntryBase entry)
        {
            return entry != null &&
                   entry.DefaultValue != null &&
                   !ConfigValuesEqual(entry.BoxedValue, entry.DefaultValue);
        }

        private static string SubsectionFor(ConfigEntryBase entry)
        {
            if (entry == null)
            {
                return "other";
            }

            string tab = TabFor(entry);
            string section = entry.Definition.Section;
            string key = entry.Definition.Key;

            switch (tab)
            {
                case "General":
                    if (key == "Log Renderer Report")
                    {
                        return "performance";
                    }

                    if (key == "Show Notification")
                    {
                        return "hud";
                    }

                    if (key == "Fade Duration")
                    {
                        return "feed";
                    }

                    return "master";

                case "Vision":
                    if (section == "CCTV")
                    {
                        return "cctv";
                    }

                    if (section == "Light Amp")
                    {
                        return "lightamp";
                    }

                    return "mode";

                case "FLIR":
                    if (section == "Sensor Effects")
                    {
                        return "sensor";
                    }

                    if (HasKey(key, "Day Preset") ||
                        HasKey(key, "Night Preset"))
                    {
                        return "presets";
                    }

                    if (HasKey(key, "Auto Exposure") ||
                        HasKey(key, "Exposure Compensation"))
                    {
                        return "auto";
                    }

                    if (HasKey(key, "Noise") ||
                        HasKey(key, "Scanline"))
                    {
                        return "noise";
                    }

                    if (HasKey(key, "IR Silhouette") ||
                        HasKey(key, "IR Mask") ||
                        HasKey(key, "Target Mask"))
                    {
                        return "silhouette";
                    }

                    if (HasKey(key, "Feed Update") ||
                        HasKey(key, "Adaptive Feed") ||
                        HasKey(key, "Feed Performance") ||
                        HasKey(key, "Contour Mask Update") ||
                        HasKey(key, "Target Outline Update"))
                    {
                        return "performance";
                    }

                    if (HasKey(key, "Enable Vision Feed"))
                    {
                        return "feed";
                    }

                    return "tone";

                case "Startup":
                    if (HasKey(key, "Aircraft Overrides"))
                    {
                        return "overrides";
                    }

                    if (HasKey(key, "Duration") ||
                        HasKey(key, "Delay") ||
                        HasKey(key, "Curve") ||
                        HasKey(key, "Replay") ||
                        HasKey(key, "State") ||
                        HasKey(key, "Opacity") ||
                        HasKey(key, "Flicker"))
                    {
                        return "timing";
                    }

                    return "effect";

                case "Colors":
                    return section == "UI Theme" ? "ui" : "presets";

                case "HMD":
                    if (section == "Weapons")
                    {
                        return "weapons";
                    }

                    if (key == "Sensor Feed Opacity")
                    {
                        return "compositing";
                    }

                    if (HasKey(key, "Fast-Feed") ||
                        HasKey(key, "Resolution Scale") ||
                        HasKey(key, "Clamp Feed FOV"))
                    {
                        return "performance";
                    }

                    if (HasKey(key, "FOV") ||
                        HasKey(key, "Aspect"))
                    {
                        return "projection";
                    }

                    if (HasKey(key, "Cockpit Overlay") ||
                        HasKey(key, "Feed Plane"))
                    {
                        return "compositing";
                    }

                    if (HasKey(key, "Frame") ||
                        HasKey(key, "Glow") ||
                        HasKey(key, "Shadow") ||
                        HasKey(key, "Opacity") ||
                        HasKey(key, "Border") ||
                        HasKey(key, "Corner") ||
                        HasKey(key, "Feather"))
                    {
                        return "frame";
                    }

                    return "window";

                case "AR Canopy":
                    if (key == "Enable AR Canopy")
                    {
                        return "feed";
                    }

                    if (HasKey(key, "Reference HUD"))
                    {
                        return "hud";
                    }

                    if (HasKey(key, "Color"))
                    {
                        return "colors";
                    }

                    if (HasKey(key, "ODS"))
                    {
                        return "ods";
                    }

                    if (HasKey(key, "Gun Sight") ||
                        HasKey(key, "Boresight") ||
                        HasKey(key, "Pipper"))
                    {
                        return "gunsight";
                    }

                    if (HasKey(key, "NEZ") ||
                        HasKey(key, "SHOOT") ||
                        HasKey(key, "Hitmarker") ||
                        HasKey(key, "Notch"))
                    {
                        return "cues";
                    }

                    if (HasKey(key, "Feed") ||
                        HasKey(key, "Resolution") ||
                        HasKey(key, "Overscan") ||
                        HasKey(key, "Distance"))
                    {
                        return "feed";
                    }

                    if (HasKey(key, "Marker") ||
                        HasKey(key, "Target") ||
                        HasKey(key, "Include") ||
                        HasKey(key, "Max"))
                    {
                        return "markers";
                    }

                    return "hud";

                case "Targets":
                    if (HasKey(key, "Contour"))
                    {
                        return "contours";
                    }

                    if (HasKey(key, "Enemies") ||
                        HasKey(key, "Enemy") ||
                        HasKey(key, "Neutral") ||
                        HasKey(key, "Unknown") ||
                        HasKey(key, "Require Line") ||
                        HasKey(key, "Show Last Known") ||
                        HasKey(key, "Marking Mode"))
                    {
                        return "filters";
                    }

                    if (HasKey(key, "Size") ||
                        HasKey(key, "Scale") ||
                        HasKey(key, "Screen") ||
                        HasKey(key, "Marker"))
                    {
                        return "scale";
                    }

                    return "outlines";

                case "Targeting Pod":
                    if (HasKey(key, "Key"))
                    {
                        return "controls";
                    }

                    if (HasKey(key, "Hide Game") ||
                        HasKey(key, "Hide Entire"))
                    {
                        return "gamehud";
                    }

                    if (HasKey(key, "TD") ||
                        HasKey(key, "Cursor") ||
                        HasKey(key, "Gate") ||
                        HasKey(key, "Corner") ||
                        HasKey(key, "Center Dot") ||
                        HasKey(key, "Crosshair") ||
                        HasKey(key, "Contour") ||
                        HasKey(key, "Aimpoint"))
                    {
                        return "td";
                    }

                    if (HasKey(key, "Target List") ||
                        HasKey(key, "Laser"))
                    {
                        return "hud";
                    }

                    if (HasKey(key, "Limit") ||
                        HasKey(key, "Azimuth") ||
                        HasKey(key, "Elevation") ||
                        HasKey(key, "Coincidence") ||
                        HasKey(key, "Aim Error") ||
                        HasKey(key, "Aim Stall"))
                    {
                        return "limits";
                    }

                    if (HasKey(key, "Track") ||
                        HasKey(key, "Slew") ||
                        HasKey(key, "Lead") ||
                        HasKey(key, "Auto Acquire") ||
                        HasKey(key, "Target Fill") ||
                        HasKey(key, "Auto Zoom"))
                    {
                        return "tracking";
                    }

                    if (HasKey(key, "Zoom") ||
                        HasKey(key, "FOV") ||
                        HasKey(key, "Camera"))
                    {
                        return "camera";
                    }

                    if (HasKey(key, "HUD") ||
                        HasKey(key, "Show ") ||
                        HasKey(key, "Density") ||
                        HasKey(key, "Pitch"))
                    {
                        return "hud";
                    }

                    if (HasKey(key, "Color") ||
                        HasKey(key, "Preset"))
                    {
                        return "colors";
                    }

                    return "display";

                case "Onboard Defense":
                    if (HasKey(key, "Color"))
                    {
                        return "colors";
                    }

                    if (HasKey(key, "Alert"))
                    {
                        return "alerts";
                    }

                    if (HasKey(key, "Range") ||
                        HasKey(key, "Ring") ||
                        HasKey(key, "Heading Box") ||
                        HasKey(key, "Own Ship") ||
                        HasKey(key, "Range Labels"))
                    {
                        return "ring";
                    }

                    if (HasKey(key, "Max Contacts") ||
                        HasKey(key, "Missile Lines"))
                    {
                        return "contacts";
                    }

                    if (HasKey(key, "Show"))
                    {
                        return "labels";
                    }

                    return "enable";

                case "Turret":
                    if (HasKey(key, "Color"))
                    {
                        return "colors";
                    }

                    if (HasKey(key, "Limit") ||
                        HasKey(key, "Warning") ||
                        HasKey(key, "Flash") ||
                        HasKey(key, "Aim Error") ||
                        HasKey(key, "Aim Stall") ||
                        HasKey(key, "Coincidence") ||
                        HasKey(key, "Diagnostics"))
                    {
                        return "limits";
                    }

                    if (HasKey(key, "Plan View"))
                    {
                        return "plan";
                    }

                    if (HasKey(key, "Enable") ||
                        HasKey(key, "Aircraft") ||
                        HasKey(key, "Tokens") ||
                        HasKey(key, "Door Gunners"))
                    {
                        return "enable";
                    }

                    if (HasKey(key, "Display Style") ||
                        HasKey(key, "Text Style") ||
                        HasKey(key, "Smooth Text") ||
                        HasKey(key, "Dual Gunner"))
                    {
                        return "style";
                    }

                    return "gauges";

                case "Zoom":
                    if (HasKey(key, "HUD"))
                    {
                        return "hud";
                    }

                    if (HasKey(key, "Aircraft Overrides"))
                    {
                        return "overrides";
                    }

                    if (HasKey(key, "Pixel") ||
                        HasKey(key, "Digital Zoom Blur"))
                    {
                        return "pixelation";
                    }

                    if (HasKey(key, "Clarity") ||
                        HasKey(key, "Resolution") ||
                        HasKey(key, "Adaptive") ||
                        HasKey(key, "Filter"))
                    {
                        return "clarity";
                    }

                    if (HasKey(key, "Link FLIR") ||
                        HasKey(key, "Base FOV"))
                    {
                        return "fov";
                    }

                    if (HasKey(key, "Optical Pod"))
                    {
                        return "pod";
                    }

                    return "controls";

                case "Controls":
                    return "presets";

                case "Editor":
                    if (HasKey(key, "PNG"))
                    {
                        return "png";
                    }

                    if (HasKey(key, "Pause"))
                    {
                        return "behavior";
                    }

                    return "editor";

                case "Advanced":
                    if (HasKey(key, "Tester"))
                    {
                        return "tester";
                    }

                    if (HasKey(key, "Performance") ||
                        HasKey(key, "Vulkan Feed"))
                    {
                        return "performance";
                    }

                    if (HasKey(key, "Migrat") ||
                        HasKey(key, "Revision") ||
                        HasKey(key, "Repair") ||
                        HasKey(key, "Applied") ||
                        HasKey(key, "Initialized") ||
                        HasKey(key, "Defaults"))
                    {
                        return "hidden";
                    }

                    return "diagnostics";

                default:
                    return "other";
            }
        }

        private static bool HasKey(string text, string value)
        {
            return text != null &&
                   text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string UnitFor(ConfigEntryBase entry)
        {
            if (entry == null)
            {
                return string.Empty;
            }

            string key = entry.Definition.Key;
            if (HasKey(key, "Pixels"))
            {
                return "px";
            }

            if (HasKey(key, "FOV") ||
                HasKey(key, "Angle") ||
                HasKey(key, "Heading") ||
                HasKey(key, "Pitch") ||
                HasKey(key, "Bank"))
            {
                return "°";
            }

            if (key == "Standard Max Zoom" ||
                key == "Optical Pod Max Zoom" ||
                key == "Pod Max Zoom")
            {
                return "×";
            }

            if (HasKey(key, "Duration") ||
                HasKey(key, "Delay"))
            {
                return "s";
            }

            return string.Empty;
        }

        private static string LabelFor(ConfigEntryBase entry)
        {
            if (entry == null)
            {
                return string.Empty;
            }

            string label = entry.Definition.Key;
            string unit = UnitFor(entry);
            if (!string.IsNullOrEmpty(unit))
            {
                label += " (" + unit + ")";
            }

            if (IsEntryModified(entry))
            {
                label = "● " + label;
            }

            return label;
        }
    }
}
