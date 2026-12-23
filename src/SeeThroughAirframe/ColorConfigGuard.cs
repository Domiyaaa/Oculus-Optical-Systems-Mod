using System;
using System.Globalization;
using System.IO;
using BepInEx.Configuration;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class ColorConfigGuard
    {
        private sealed class GuardedColor
        {
            public string Key;
            public ConfigEntry<Color> Entry;
        }

        private readonly ConfigFile _config;
        private readonly GuardedColor[] _colors;
        private readonly Color[] _cachedRaw;
        private readonly bool[] _hasCachedRaw;
        private readonly Action<string> _log;
        private readonly Action<string> _warning;

        public ColorConfigGuard(
            ConfigFile config,
            ConfigEntry<Color> flirColor,
            ConfigEntry<Color> frameColor,
            ConfigEntry<Color> targetColor,
            Action<string> log,
            Action<string> warning)
        {
            _config = config;
            _log = log;
            _warning = warning;
            _colors = new[]
            {
                new GuardedColor { Key = "FLIR Overlay Color", Entry = flirColor },
                new GuardedColor { Key = "HMD Frame Color", Entry = frameColor },
                new GuardedColor { Key = "Target Outline Color", Entry = targetColor }
            };
            _cachedRaw = new Color[_colors.Length];
            _hasCachedRaw = new bool[_colors.Length];
        }

        public bool Guard()
        {
            string path = _config.ConfigFilePath;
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

            // Always parse the file contents. Timestamp/length caching could
            // keep a stale raw value when a fixed-width hex color changed within
            // the filesystem timestamp resolution, reverting valid edits.
            for (int i = 0; i < _colors.Length; i++)
            {
                string rawText = ReadRawValue(text, _colors[i].Key);
                Color raw;
                _hasCachedRaw[i] = TryParseRgba(rawText, out raw);
                if (_hasCachedRaw[i])
                {
                    _cachedRaw[i] = raw;
                }
            }

            bool corrected = false;
            for (int i = 0; i < _colors.Length; i++)
            {
                if (!_hasCachedRaw[i])
                {
                    continue;
                }

                GuardedColor guarded = _colors[i];
                Color raw = _cachedRaw[i];
                Color current = guarded.Entry.Value;
                if (Near(current, raw))
                {
                    continue;
                }

                bool rotated = IsChannelRotation(current, raw);
                guarded.Entry.Value = raw;
                corrected = true;
                _warning(
                    "Corrected " + guarded.Key + " from an " +
                    (rotated ? "channel-rotated" : "in-memory") +
                    " value (" + Format(current) + ") back to the saved RGBA value (" +
                    Format(raw) + ").");
            }

            if (corrected)
            {
                try
                {
                    _config.Save();
                }
                catch
                {
                }

                _log("Color guard restored corrupted color entries from the raw RGBA config values.");
            }

            return corrected;
        }

        private static string ReadRawValue(string text, string key)
        {
            string prefix = key + " =";
            string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return line.Substring(prefix.Length).Trim();
                }
            }

            return null;
        }

        private static bool TryParseRgba(string text, out Color color)
        {
            color = Color.clear;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            text = text.Trim();
            if (text.StartsWith("#", StringComparison.Ordinal))
            {
                text = text.Substring(1);
            }
            else if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                text = text.Substring(2);
            }

            if (text.Length == 6)
            {
                text += "FF";
            }

            if (text.Length != 8)
            {
                return false;
            }

            uint value;
            if (!uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value))
            {
                return false;
            }

            color = new Color(
                ((value >> 24) & 0xFF) / 255f,
                ((value >> 16) & 0xFF) / 255f,
                ((value >> 8) & 0xFF) / 255f,
                (value & 0xFF) / 255f);
            return true;
        }

        private static bool IsChannelRotation(Color current, Color raw)
        {
            return Near(current, Rotate1(raw)) ||
                   Near(current, Rotate2(raw)) ||
                   Near(current, Rotate3(raw));
        }

        private static Color Rotate1(Color c)
        {
            return new Color(c.g, c.b, c.a, c.r);
        }

        private static Color Rotate2(Color c)
        {
            return new Color(c.b, c.a, c.r, c.g);
        }

        private static Color Rotate3(Color c)
        {
            return new Color(c.a, c.r, c.g, c.b);
        }

        private static bool Near(Color a, Color b)
        {
            return Math.Abs(a.r - b.r) <= 0.01f &&
                   Math.Abs(a.g - b.g) <= 0.01f &&
                   Math.Abs(a.b - b.b) <= 0.01f &&
                   Math.Abs(a.a - b.a) <= 0.01f;
        }

        private static string Format(Color color)
        {
            return "#" + Mathf.RoundToInt(color.r * 255f).ToString("X2") +
                   Mathf.RoundToInt(color.g * 255f).ToString("X2") +
                   Mathf.RoundToInt(color.b * 255f).ToString("X2") +
                   Mathf.RoundToInt(color.a * 255f).ToString("X2");
        }
    }
}
