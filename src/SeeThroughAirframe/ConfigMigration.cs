using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace SeeThroughAirframe
{
    internal static class ConfigMigration
    {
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

            text = RemoveSection(text, "Targeting Pod", ref changed);
            text = RemoveSection(text, "AR Canopy", ref changed);
            text = RemoveSection(text, "Turret Gimbal", ref changed);
            text = RemoveSection(text, "Onboard Defense", ref changed);
            text = RemoveExactLine(text, "Boot Overlay Text", ref changed);
            text = RemoveExactLine(text, "Boot Progress Bar", ref changed);
            text = RemoveExactLine(text, "BHOT Cold Ceiling", ref changed);
            text = RemoveExactLine(text, "BHOT Cold Knee", ref changed);
            text = RemoveExactLine(text, "Terrain Cold Distance Start", ref changed);
            text = RemoveExactLine(text, "Terrain Cold Distance End", ref changed);
            text = RemoveExactLine(text, "Terrain Cold Altitude Min Distance", ref changed);
            text = RemoveExactLine(text, "Fire Mask Debug", ref changed);
            text = RemoveExactLine(text, "Terrain Snow Cooling", ref changed);
            text = RemoveExactLine(text, "Terrain Snow Cold Strength", ref changed);
            text = RemoveSectionLine(
                text, "FLIR", "Snow Ground Cooling", ref changed);
            text = RemoveSectionLine(
                text, "FLIR", "Snow Ground Cold Strength", ref changed);
            text = RemoveSectionLine(
                text, "HUD", "Cut Game HUD Inside Feed", ref changed);
            text = RemoveSectionLine(
                text, "HUD", "Move Game HUD Outside Feed", ref changed);
            text = RemoveSectionLine(
                text, "HUD", "Outside Feed Clearance", ref changed);
            text = RemoveSectionLine(
                text, "HUD", "Artifact Spacing", ref changed);
            text = RemoveExactLine(text, "Terrain Cold Cooling", ref changed);
            text = RemoveExactLine(text, "Terrain Cold Strength", ref changed);
            text = RemoveExactLine(text, "Terrain Cold Altitude Start", ref changed);
            text = RemoveExactLine(text, "Terrain Cold Altitude End", ref changed);
            bool lightAmpRework = Regex.IsMatch(
                text,
                @"(?m)^Light Amp (?:Target Scene Luma|White Balance|Neutral Sky|Sky Color|Neutral Fog)\s*=") ||
                Regex.IsMatch(
                    text,
                    @"(?m)^Light Amp Pipeline Revision\s*=");
            bool lightAmpContrastMigrated = Regex.IsMatch(
                text,
                @"(?m)^Light Amp Contrast Migrated\s*=");
            if (lightAmpRework)
            {
                text = ReplaceFloatIfNear(
                    text, "Light Amp Contrast", 1.0f, "1.1", ref changed);
                text = ReplaceFloatIfNear(
                    text, "Light Amp Contrast", 0.9f, "1.1", ref changed);
                text = ReplaceFloatIfNear(
                    text, "Light Amp Bloom", 0.15f, "0.35", ref changed);
                text = ReplaceFloatIfNear(
                    text, "Light Amp Scanlines", 0.12f, "0.35", ref changed);
                text = ReplaceFloatIfNear(
                    text, "Light Amp Noise", 0.015f, "0.03", ref changed);
                text = ReplaceFloatIfNear(
                    text, "Light Amp Max Gain", 256f, "12", ref changed);
            }
            else if (lightAmpContrastMigrated)
            {
                text = ReplaceFloatIfNear(
                    text, "Light Amp Contrast", 0.9f, "1.1", ref changed);
            }

            text = RemoveExactLine(text, "Light Amp Target Scene Luma", ref changed);
            text = RemoveExactLine(text, "Light Amp White Balance", ref changed);
            text = RemoveExactLine(text, "Light Amp Neutral Sky", ref changed);
            text = RemoveExactLine(text, "Light Amp Sky Color", ref changed);
            text = RemoveExactLine(text, "Light Amp Neutral Fog", ref changed);
            text = RemoveExactLine(text, "Light Amp Pipeline Revision", ref changed);
            text = RemoveExactLine(text, "Light Amp Contrast Migrated", ref changed);
            text = RemoveExactLine(text, "Own Gun Barrel Heat", ref changed);
            text = RemoveExactLine(text, "Own Gun Barrel Heat-Up Time", ref changed);
            text = RemoveExactLine(text, "Own Gun Barrel Cool Time", ref changed);
            text = RemoveExactLine(text, "HMD Color Follows ODS", ref changed);
            text = RemoveExactLine(text, "ODS Color Follows Pod HUD", ref changed);
            text = RemoveExactLine(text, "ODS 4.3.1 Defaults Migrated", ref changed);
            text = RemoveExactLine(text, "ODS Zoom Defaults Migrated", ref changed);

            // Dead Fire Effects fire-mask tuning (the mesh/fire-mask system
            // was removed; only plume controls remain under Fire Effects).
            text = RemoveSectionLine(
                text, "Targets", "Require Line Of Sight", ref changed);
            text = RemoveSectionLine(
                text, "IR Glow", "Require Line Of Sight", ref changed);

            string[] deadFireKeys =
            {
                "Thermal Fire", "Fire Opacity", "Fire Glow", "Max Fire Range",
                "Fire Mask Update Rate", "Fire Mesh Build Rate",
                "Max Fire Sources", "Max Fire Particles",
                "Max Particle Screen Fraction", "Fire Min Particle Screen",
                "Missile Plume Thermal", "Missile Plume Max Screen Fraction",
                "Missile Plume Max Quads", "Smoke Mesh", "Smoke Particle Limit",
                "Thermal Heat Haze", "Heat Haze Opacity",
                "Heat Haze Max Screen Fraction", "Heat Haze Max Quads",
                "Heat Haze Particle Limit", "Max Renderer Source Coverage",
                "Use Live Particle Renderers", "Require Line Of Sight",
                "Fire Mask Diagnostic Log", "Fire Scan Budget Ms",
                "Fire Scan Chunk", "Smoke Suppression", "Explosion Fill",
                "Fire Core Boost", "Fire Bloom"
            };
            for (int i = 0; i < deadFireKeys.Length; i++)
            {
                text = RemoveSectionLine(
                    text, "Fire Effects", deadFireKeys[i], ref changed);
            }

            // Dead IR Glow controls superseded by silhouette fill / IR body glow.
            string[] deadIrGlowKeys =
            {
                "Glow Color", "Glow Softness", "Engine Hotspot",
                "Thermal Contours", "Contour Color", "Contour Opacity",
                "Contour Bands", "Contour Thickness", "Aircraft Body Glow"
            };
            for (int i = 0; i < deadIrGlowKeys.Length; i++)
            {
                text = RemoveSectionLine(
                    text, "IR Glow", deadIrGlowKeys[i], ref changed);
            }

            text = RemoveSectionLine(
                text, "Sensor Effects", "Dead Pixel Density", ref changed);
            text = RemoveSectionLine(
                text, "HMD Window", "Display Hide Opacity", ref changed);
            text = RemoveSectionLine(
                text, "Zoom", "Add Optical Pod Aircraft", ref changed);
            text = RemoveSectionLine(
                text, "Zoom", "Standard Pixel Softness", ref changed);
            text = RemoveSectionLine(
                text, "Zoom", "Optical Pod Pixel Softness", ref changed);
            text = RemoveSectionLine(
                text, "Startup", "Startup Pixel Softness", ref changed);
            text = RemoveSectionLine(
                text, "General", "Quick Actions", ref changed);
            text = RemoveSectionLine(
                text, "Advanced", "HMD FOV Migration Repaired", ref changed);
            text = RemoveSectionLine(
                text, "Advanced", "FLIR Tone Defaults Revision", ref changed);
            text = RemoveSectionLine(
                text, "Advanced", "Vulkan Performance Applied", ref changed);

            // Legacy FLIR auto-tone/auto-exposure keys from pre-4.4 configs.
            string[] legacyFlirKeys =
            {
                "Auto Exposure Min", "Auto Exposure Max",
                "Auto Exposure Target", "Auto Exposure Night Target",
                "Auto Exposure Min EV", "Auto Exposure Max EV",
                "Auto Exposure Center Weight", "Auto Exposure Brighten Speed",
                "Auto Exposure Darken Speed",
                "Auto Exposure Palette Compensation", "Low Light Mode",
                "Night Gain", "Shadow Lift", "Highlight Rolloff",
                "Black Clip", "Environment Auto", "Auto Tone Mode",
                "Auto Dawn Time", "Auto Dusk Time"
            };
            for (int i = 0; i < legacyFlirKeys.Length; i++)
            {
                text = RemoveSectionLine(
                    text, "FLIR", legacyFlirKeys[i], ref changed);
            }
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
            text = RemoveExactLine(text, "Flare Halo", ref changed);
            text = RemoveExactLine(text, "Include IR Flares", ref changed);
            text = RemoveExactLine(text, "Flare Heat", ref changed);
            text = RemoveExactLine(text, "Flare Radius", ref changed);
            text = RemoveExactLine(text, "Hide Own Weapons In Cockpit", ref changed);
            text = RemoveExactLine(text, "Explosion Flash", ref changed);
            text = RemoveExactLine(text, "Explosion Exposure Stop", ref changed);
            text = RemoveExactLine(text, "Explosion Exposure Floor", ref changed);
            text = ReplaceFloatIfNear(text, "Explosion Halo", 0.40f, "0.50", ref changed);
            text = ReplaceFloatIfNear(text, "Thermal Bloom", 0.20f, "0.30", ref changed);
            text = ReplaceFloatIfNear(text, "Fire Core Boost", 1.20f, "1.35", ref changed);
            text = ReplaceFloatIfNear(text, "Fire Bloom", 0.35f, "0.50", ref changed);
            text = ReplaceFloatIfNear(text, "Fire Mask Resolution Scale", 0.35f, "0.65", ref changed);
            text = ReplaceFloatIfNear(text, "Fire Mask Resolution Scale", 0.50f, "0.65", ref changed);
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

        private static string RemoveSection(
            string text,
            string section,
            ref bool changed)
        {
            string pattern =
                @"(?ms)^\[" + Regex.Escape(section) + @"\]\s*\r?\n.*?(?=^\[|\z)";
            if (!Regex.IsMatch(text, pattern))
            {
                return text;
            }

            changed = true;
            return Regex.Replace(text, pattern, string.Empty);
        }

        private static string RemoveExactLine(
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

        private static string RemoveSectionLine(
            string text,
            string section,
            string key,
            ref bool changed)
        {
            string sectionHeader = "[" + section + "]";
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            System.Collections.Generic.List<string> output =
                new System.Collections.Generic.List<string>(lines.Length);
            bool inSection = false;
            bool removed = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                string trimmed = line.Trim();
                if (trimmed.StartsWith("[", StringComparison.Ordinal) &&
                    trimmed.EndsWith("]", StringComparison.Ordinal))
                {
                    inSection = string.Equals(
                        trimmed,
                        sectionHeader,
                        StringComparison.OrdinalIgnoreCase);
                }
                else if (inSection)
                {
                    int equals = line.IndexOf('=');
                    if (equals > 0 &&
                        string.Equals(
                            line.Substring(0, equals).Trim(),
                            key,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        removed = true;
                        continue;
                    }
                }

                output.Add(line);
            }

            if (!removed)
            {
                return text;
            }

            changed = true;
            string joined = string.Join("\n", output.ToArray());
            if (text.IndexOf("\r\n", StringComparison.Ordinal) >= 0)
            {
                joined = joined.Replace("\n", "\r\n");
            }

            return joined;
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
