using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace SeeThroughAirframe
{
    internal static class ConfigMigration
    {
        private static readonly HashSet<string> RetainedArCanopyKeys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "HUD Opacity",
                "HUD Scale",
                "HUD Gauge Size",
                "HUD Element Spacing",
                "HUD Color",
                "Show Speed Gauge",
                "Show Altitude Gauge",
                "IAS Buffet",
                "IAS Buffet Strength",
                "Gun Sight",
                "Notch Indicator",
                "ODS Notch Bar",
                "Show Target Markers",
                "Include Undetected Targets",
                "Include Friendly Markers",
                "Marker Max Range",
                "Max Target Markers",
                "Max Air Markers",
                "Max Ground Markers",
                "Max Friendly Markers",
                "Show NEZ Tape",
                "Show SHOOT Cue",
                "NEZ Fraction",
                "Max Range Multiplier",
                "Minimum Shooting Range",
                "NEZ Tape Height",
                "SHOOT Flash Rate",
                "Gun SHOOT Angle",
                "SHOOT Color",
                "NEZ Tape Color",
                "Enemy Air Marker Shape",
                "Enemy Ground Marker Shape",
                "Friendly Air Marker Shape",
                "Friendly Ground Marker Shape",
                "Locked Marker Shape",
                "Marker Size",
                "Marker Thickness",
                "Marker Gap",
                "Marker Opacity",
                "Enemy Air Marker Color",
                "Enemy Ground Marker Color",
                "Friendly Marker Color",
                "Locked Marker Color",
                "Preset Marker Colors",
                "Show Friendly Markers",
                "Show Ground Markers",
                "Show Target Name",
                "Show Target Range",
                "Show Target Type",
                "Show LOCKED Label",
                "Target Label Scale",
                "Show Hitmarker",
                "Hitmarker Color",
                "Hitmarker Size",
                "Hitmarker Thickness",
                "Hitmarker Opacity",
                "Hitmarker Duration",
                "Gun Sight Mode",
                "Boresight Shape",
                "Boresight Size",
                "Boresight Thickness",
                "Boresight Gap",
                "Boresight Color",
                "Pipper Shape",
                "Pipper Size",
                "Pipper Thickness",
                "Pipper Color",
                "Gun Sight Line",
                "Gun Sight Line Thickness",
                "Gun Sight Line Color",
                "Gun Sight Snap Pixels",
                "Gun Sight SHOOT Color",
                "Gun Sight Opacity"
            };

        public static bool MigrateBeforeBind(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return false;
            }

            string text;
            try
            {
                text = File.ReadAllText(path);
            }
            catch
            {
                return false;
            }

            bool legacy = text.IndexOf("See-Through Airframe v1.0.0", StringComparison.OrdinalIgnoreCase) >= 0;
            bool oldMode = Regex.IsMatch(
                text,
                @"(?m)^Mode\s*=\s*(Smart|Transparent|Invisible|Flir|flir)\s*$");

            bool changed = false;

            text = MigrateArCanopySection(text, ref changed);

            if (oldMode)
            {
                string replaced = Regex.Replace(
                    text,
                    @"(?m)^Mode\s*=\s*(Smart|Transparent|Invisible|Flir|flir)\s*$",
                    delegate (Match match)
                    {
                        changed = true;
                        string value = match.Groups[1].Value;
                        bool flir = value.Equals("Smart", StringComparison.OrdinalIgnoreCase) ||
                                    value.Equals("Flir", StringComparison.OrdinalIgnoreCase);
                        return flir ? "Mode = FLIR" : "Mode = Off";
                    });

                if (replaced != text)
                {
                    text = replaced;
                }
            }

            if (legacy && LooksLikeOldWindow(text))
            {
                text = ReplaceValue(text, "Window Width", "0.55", ref changed);
                text = ReplaceValue(text, "Window Height", "0.75", ref changed);
                text = ReplaceValue(text, "Window Offset X", "0", ref changed);
                text = ReplaceValue(text, "Window Offset Y", "0", ref changed);
            }

            if (Regex.IsMatch(text, @"(?m)^Feed Frame Rate\s*="))
            {
                text = Regex.Replace(
                    text,
                    @"(?m)^Feed Frame Rate\s*=.*(?:\r?\n)?",
                    string.Empty);
                changed = true;
            }

            text = ReplaceExactLine(text, "Zoom In Key", "Z", "Equals", ref changed);
            text = ReplaceExactLine(text, "Zoom In Key", "Plus", "Equals", ref changed);
            text = ReplaceExactLine(text, "Zoom Out Key", "X", "Minus", ref changed);
            text = ReplaceExactLine(
                text,
                "Cycle Pod Submode Key",
                "O + RightAlt",
                "F4",
                ref changed);
            text = RenameKey(
                text,
                "Enable FLIR Tint",
                "Enable Vision Feed",
                ref changed);
            text = RenameKey(
                text,
                "Fireball Scanline Boost",
                "Explosion Scanline Strength",
                ref changed);
            text = RenameKey(
                text,
                "Fireball Scanline Frequency",
                "Explosion Scanline Frequency",
                ref changed);
            text = RenameKey(
                text,
                "Auto Exposure Black Sky Trim",
                "Auto Exposure Sky Rejection",
                ref changed);
            text = RemoveKey(
                text,
                "Auto Exposure Black Sky Mode",
                ref changed);
            text = RemoveKey(text, "Canopy Grids", ref changed);
            text = RemoveKey(text, "3D Screen Layouts", ref changed);
            text = ReplaceFloatIfNear(text, "Standard Max Zoom", 4f, "10", ref changed);
            text = ReplaceFloatIfNear(text, "Standard Resolution Scale", 0.5f, "0.3", ref changed);
            text = ReplaceExactLine(
                text,
                "Optical Pod Aircraft Tokens",
                "Chicane,Cricket,Medusa,Darkreach",
                "Chicane,Cricket,Medusa,Darkreach,CAS1,A-19 Brawler",
                ref changed);

            if (Regex.IsMatch(text, @"(?m)^Target Line Thickness\s*=") &&
                !Regex.IsMatch(text, @"(?m)^Target Marker Border Width\s*="))
            {
                text = Regex.Replace(
                    text,
                    @"(?m)^Target Line Thickness(\s*=)",
                    "Target Marker Border Width$1");
                changed = true;
            }

            if (!changed)
            {
                return false;
            }

            try
            {
                File.WriteAllText(path, text);
            }
            catch
            {
                return false;
            }

            return true;
        }

        private static string MigrateArCanopySection(
            string text,
            ref bool changed)
        {
            if (text.IndexOf("[COFFIN]", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return text;
            }

            Match section = Regex.Match(
                text,
                @"(?ms)^\[COFFIN\][ \t]*\r?\n(?<body>.*?)(?=^\[[^\r\n]+\][ \t]*\r?$|\z)");
            if (!section.Success)
            {
                return text;
            }

            string newline = text.IndexOf("\r\n", StringComparison.Ordinal) >= 0
                ? "\r\n"
                : "\n";
            List<string> kept = new List<string>();
            string[] lines = section.Groups["body"].Value.Split(
                new[] { "\r\n", "\n" },
                StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                Match pair = Regex.Match(
                    lines[i],
                    @"^\s*([^#;\s][^=]*?)\s*=\s*(.*)$");
                if (!pair.Success)
                {
                    continue;
                }

                string key = pair.Groups[1].Value.Trim();
                string renamed = RenameArCanopyKey(key);
                if (renamed == null)
                {
                    continue;
                }

                kept.Add(renamed + " = " + pair.Groups[2].Value);
            }

            string result = text.Remove(section.Index, section.Length);
            if (kept.Count == 0)
            {
                changed = true;
                return result;
            }

            Match target = Regex.Match(
                result,
                @"(?ms)^\[AR Canopy\][ \t]*\r?\n(?<body>.*?)(?=^\[[^\r\n]+\][ \t]*\r?$|\z)");
            if (target.Success)
            {
                HashSet<string> existing = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);
                string[] targetLines = target.Groups["body"].Value.Split(
                    new[] { "\r\n", "\n" },
                    StringSplitOptions.None);
                for (int i = 0; i < targetLines.Length; i++)
                {
                    Match pair = Regex.Match(
                        targetLines[i],
                        @"^\s*([^#;\s][^=]*?)\s*=");
                    if (pair.Success)
                    {
                        existing.Add(pair.Groups[1].Value.Trim());
                    }
                }

                List<string> additions = new List<string>();
                for (int i = 0; i < kept.Count; i++)
                {
                    int separator = kept[i].IndexOf('=');
                    string key = separator > 0
                        ? kept[i].Substring(0, separator).Trim()
                        : kept[i];
                    if (existing.Add(key))
                    {
                        additions.Add(kept[i]);
                    }
                }

                if (additions.Count > 0)
                {
                    string insertion =
                        string.Join(newline, additions) + newline;
                    result = result.Insert(
                        target.Index + target.Length,
                        insertion);
                }
            }
            else
            {
                result = result.TrimEnd() +
                         newline + newline +
                         "[AR Canopy]" + newline +
                         string.Join(newline, kept) + newline;
            }

            changed = true;
            return result;
        }

        private static string RenameArCanopyKey(string key)
        {
            switch (key)
            {
                case "Enable COFFIN":
                case "Show COFFIN HUD":
                case "COFFIN Vision":
                case "Match Cockpit FOV":
                case "COFFIN Feed FOV":
                case "COFFIN Cockpit":
                case "Screens Mode":
                case "Screens Layout":
                case "Screens Bezel Thickness":
                case "Screens Bezel Color":
                case "Screens Outer Frame":
                case "Screens Opacity":
                case "Screens Solution Alert":
                case "Screens Solution Color":
                case "Screens NEZ Color":
                case "Screens Alert Flash Rate":
                case "Full-Resolution Primary Feed":
                case "COFFIN Target Contour":
                case "COFFIN Contour Resolution":
                case "COFFIN Contour Update Rate":
                case "COFFIN Contour Max Targets":
                case "COFFIN Contour Scope":
                case "HUD Units":
                case "3D Screen Layouts":
                case "Canopy Grids":
                    return null;

                case "Aperture Distance":
                    return "AR Canopy Feed Distance";
                case "Aperture Distance Mode":
                    return "AR Canopy Feed Distance Mode";
                case "Aperture Overscan":
                    return "AR Canopy Feed Overscan";

                case "COFFIN ODS Enabled":
                    return "AR Canopy ODS Enabled";
                case "COFFIN ODS Scale":
                    return "AR Canopy ODS Scale";
                case "COFFIN ODS Gauge Gap":
                    return "AR Canopy ODS Gauge Gap";
                case "COFFIN ODS Side":
                    return "AR Canopy ODS Side";
                case "COFFIN ODS Vertical Placement":
                    return "AR Canopy ODS Vertical Placement";
                case "COFFIN ODS Opacity":
                    return "AR Canopy ODS Opacity";

                default:
                    return RetainedArCanopyKeys.Contains(key)
                        ? key
                        : null;
            }
        }

        private static bool LooksLikeOldWindow(string text)
        {
            float width = ReadFloat(text, "Window Width", 0.55f);
            float height = ReadFloat(text, "Window Height", 0.75f);
            float offsetX = ReadFloat(text, "Window Offset X", 0f);
            float offsetY = ReadFloat(text, "Window Offset Y", 0f);

            bool oldWidth = Near(width, 0.5f) || Near(width, 0.55f);
            bool oldHeight = Near(height, 0.55f) || Near(height, 0.75f);
            bool oldOffsetX = Near(offsetX, 0f);
            bool oldOffsetY = Near(offsetY, 0f) || Near(offsetY, 0.2f);

            return oldWidth && oldHeight && oldOffsetX && oldOffsetY;
        }

        private static string ReplaceValue(string text, string key, string value, ref bool changed)
        {
            string pattern = @"(?m)^" + Regex.Escape(key) + @"\s*=\s*[-+0-9.,]+\s*$";
            if (!Regex.IsMatch(text, pattern))
            {
                return text;
            }

            string updated = Regex.Replace(text, pattern, key + " = " + value);
            if (updated != text)
            {
                changed = true;
            }

            return updated;
        }

        private static string ReplaceExactLine(
            string text,
            string key,
            string oldValue,
            string newValue,
            ref bool changed)
        {
            string pattern = @"(?m)^(" + Regex.Escape(key) + @"\s*=\s*)(.*?)\s*$";
            Match match = Regex.Match(text, pattern);
            if (!match.Success)
            {
                return text;
            }

            string current = match.Groups[2].Value.Trim();
            if (!current.Equals(oldValue, StringComparison.Ordinal))
            {
                return text;
            }

            changed = true;
            return Regex.Replace(
                text,
                pattern,
                match.Groups[1].Value + newValue);
        }

        private static string RenameKey(
            string text,
            string oldKey,
            string newKey,
            ref bool changed)
        {
            string newPattern =
                @"(?m)^" + Regex.Escape(newKey) + @"\s*=";
            if (Regex.IsMatch(text, newPattern))
            {
                return text;
            }

            string pattern =
                @"(?m)^(" + Regex.Escape(oldKey) + @")(\s*=)";
            if (!Regex.IsMatch(text, pattern))
            {
                return text;
            }

            changed = true;
            return Regex.Replace(text, pattern, newKey + "$2");
        }

        private static string RemoveKey(
            string text,
            string key,
            ref bool changed)
        {
            string pattern =
                @"(?m)^" + Regex.Escape(key) + @"\s*=.*(?:\r?\n)?";
            if (!Regex.IsMatch(text, pattern))
            {
                return text;
            }

            changed = true;
            return Regex.Replace(text, pattern, string.Empty);
        }

        private static string ReplaceFloatIfNear(
            string text,
            string key,
            float oldValue,
            string newValue,
            ref bool changed)
        {
            string pattern = @"(?m)^(" + Regex.Escape(key) + @"\s*=\s*)([-+0-9.,]+)\s*$";
            Match match = Regex.Match(text, pattern);
            if (!match.Success)
            {
                return text;
            }

            float value;
            if (!float.TryParse(
                match.Groups[2].Value.Replace(',', '.'),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out value) ||
                !Near(value, oldValue))
            {
                return text;
            }

            changed = true;
            return Regex.Replace(
                text,
                pattern,
                match.Groups[1].Value + newValue);
        }

        private static float ReadFloat(string text, string key, float fallback)
        {
            Match match = Regex.Match(
                text,
                @"(?m)^" + Regex.Escape(key) + @"\s*=\s*([-+0-9.,]+)\s*$");
            if (!match.Success)
            {
                return fallback;
            }

            float value;
            if (float.TryParse(
                match.Groups[1].Value.Replace(',', '.'),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out value))
            {
                return value;
            }

            return fallback;
        }

        private static bool Near(float a, float b)
        {
            return Math.Abs(a - b) <= 0.0005f;
        }
    }
}
