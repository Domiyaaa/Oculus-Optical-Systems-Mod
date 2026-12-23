using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;

namespace SeeThroughAirframe
{
    internal sealed class StartupAircraftProfile
    {
        public string Token;
        public StartupEffect Effect = StartupEffect.PixelFade;
        public float Duration = 1f;
        public float PixelScale = 0.02f;
        public StartupCurve Curve = StartupCurve.Smooth;
    }

    internal sealed class ZoomAircraftProfile
    {
        public string Token;
        public float MaxZoom = 10f;
        public float ResolutionScale = 0.7f;
        public FlirFilterMode FilterMode = FlirFilterMode.Bilinear;
        public bool DigitalZoomPixelation = true;
        public float MaxZoomPixelScale = 0.07f;
        public float PixelationStartZoom = 3f;
        public ZoomCurve Curve = ZoomCurve.Linear;
    }

    internal sealed class AircraftProfileStore
    {
        private readonly ConfigFile _config;
        private readonly ConfigEntry<string> _startupEntry;
        private readonly ConfigEntry<string> _zoomEntry;
        private readonly List<StartupAircraftProfile> _startup =
            new List<StartupAircraftProfile>();
        private readonly List<ZoomAircraftProfile> _zoom =
            new List<ZoomAircraftProfile>();

        public AircraftProfileStore(ConfigFile config)
        {
            _config = config;

            _startupEntry = config.Bind(
                "Startup",
                "Aircraft Overrides",
                string.Empty,
                new ConfigDescription(
                    "Per-aircraft startup overrides. Managed from the F10 settings window.",
                    null,
                    new ConfigurationManagerAttributes
                    {
                        IsAdvanced = true
                    }));

            _zoomEntry = config.Bind(
                "Zoom",
                "Aircraft Overrides",
                string.Empty,
                new ConfigDescription(
                    "Per-aircraft zoom overrides. Managed from the F10 settings window.",
                    null,
                    new ConfigurationManagerAttributes
                    {
                        IsAdvanced = true
                    }));

            Reload();
        }

        public ConfigEntry<string> StartupEntry => _startupEntry;
        public ConfigEntry<string> ZoomEntry => _zoomEntry;
        public IList<StartupAircraftProfile> StartupProfiles => _startup;
        public IList<ZoomAircraftProfile> ZoomProfiles => _zoom;

        public void Reload()
        {
            _startup.Clear();
            _zoom.Clear();
            ParseStartup(_startupEntry.Value, _startup);
            ParseZoom(_zoomEntry.Value, _zoom);
        }

        public StartupAircraftProfile FindStartup(string unitName)
        {
            return FindStartup(_startup, unitName);
        }

        public ZoomAircraftProfile FindZoom(string unitName)
        {
            return FindZoom(_zoom, unitName);
        }

        public void AddStartup(
            string unitName,
            StartupEffect effect,
            float duration,
            float pixelScale,
            StartupCurve curve)
        {
            if (string.IsNullOrEmpty(unitName))
            {
                return;
            }

            StartupAircraftProfile profile = FindStartupExact(unitName);
            if (profile == null)
            {
                profile = new StartupAircraftProfile { Token = unitName };
                _startup.Add(profile);
            }

            profile.Effect = effect;
            profile.Duration = Clamp(duration, 0.1f, 10f);
            profile.PixelScale = Clamp(pixelScale, 0.005f, 1f);
            profile.Curve = curve;
            Save();
        }

        public void RemoveStartup(string unitName)
        {
            _startup.RemoveAll(
                profile => string.Equals(
                    profile.Token,
                    unitName,
                    StringComparison.OrdinalIgnoreCase));
            Save();
        }

        public void AddZoom(
            string unitName,
            float maxZoom,
            float resolutionScale,
            FlirFilterMode filterMode,
            bool digitalZoomPixelation,
            float maxZoomPixelScale,
            float pixelationStartZoom,
            ZoomCurve curve)
        {
            if (string.IsNullOrEmpty(unitName))
            {
                return;
            }

            ZoomAircraftProfile profile = FindZoomExact(unitName);
            if (profile == null)
            {
                profile = new ZoomAircraftProfile { Token = unitName };
                _zoom.Add(profile);
            }

            profile.MaxZoom = Clamp(maxZoom, 1f, 60f);
            profile.ResolutionScale = Clamp(resolutionScale, 0.1f, 1f);
            profile.FilterMode = filterMode;
            profile.DigitalZoomPixelation = digitalZoomPixelation;
            profile.MaxZoomPixelScale = Clamp(maxZoomPixelScale, 0.01f, 0.3f);
            profile.PixelationStartZoom = Clamp(
                pixelationStartZoom,
                1f,
                profile.MaxZoom > 1f ? profile.MaxZoom : 1f);
            profile.Curve = curve;
            Save();
        }

        public void RemoveZoom(string unitName)
        {
            _zoom.RemoveAll(
                profile => string.Equals(
                    profile.Token,
                    unitName,
                    StringComparison.OrdinalIgnoreCase));
            Save();
        }

        private void Save()
        {
            _startupEntry.Value = SerializeStartup();
            _zoomEntry.Value = SerializeZoom();
            _config.Save();
        }

        private string SerializeStartup()
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            for (int i = 0; i < _startup.Count; i++)
            {
                StartupAircraftProfile profile = _startup[i];
                if (profile == null || string.IsNullOrEmpty(profile.Token))
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append(';');
                }

                builder.Append(Escape(profile.Token));
                builder.Append('|');
                builder.Append((int)profile.Effect);
                builder.Append('|');
                builder.Append(Format(profile.Duration));
                builder.Append('|');
                builder.Append(Format(profile.PixelScale));
                builder.Append('|');
                builder.Append((int)profile.Curve);
            }

            return builder.ToString();
        }

        private string SerializeZoom()
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            for (int i = 0; i < _zoom.Count; i++)
            {
                ZoomAircraftProfile profile = _zoom[i];
                if (profile == null || string.IsNullOrEmpty(profile.Token))
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append(';');
                }

                builder.Append(Escape(profile.Token));
                builder.Append('|');
                builder.Append(Format(profile.MaxZoom));
                builder.Append('|');
                builder.Append(Format(profile.ResolutionScale));
                builder.Append('|');
                builder.Append((int)profile.FilterMode);
                builder.Append('|');
                builder.Append(profile.DigitalZoomPixelation ? '1' : '0');
                builder.Append('|');
                builder.Append(Format(profile.MaxZoomPixelScale));
                builder.Append('|');
                builder.Append(Format(profile.PixelationStartZoom));
                builder.Append('|');
                builder.Append((int)profile.Curve);
            }

            return builder.ToString();
        }

        private static void ParseStartup(
            string text,
            List<StartupAircraftProfile> destination)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            string[] records = text.Split(';');
            for (int i = 0; i < records.Length; i++)
            {
                string record = records[i].Trim();
                if (record.Length == 0)
                {
                    continue;
                }

                string[] fields = record.Split('|');
                if (fields.Length < 5)
                {
                    continue;
                }

                StartupAircraftProfile profile = new StartupAircraftProfile
                {
                    Token = Unescape(fields[0]),
                    Effect = StartupEffectCatalog.Normalize(
                        ParseEnum(fields[1], StartupEffect.PixelFade)),
                    Duration = ParseFloat(fields[2], 1f),
                    PixelScale = ParseFloat(fields[3], 0.02f),
                    Curve = ParseEnum(fields[4], StartupCurve.Smooth)
                };

                if (!string.IsNullOrEmpty(profile.Token))
                {
                    destination.Add(profile);
                }
            }
        }

        private static void ParseZoom(
            string text,
            List<ZoomAircraftProfile> destination)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            string[] records = text.Split(';');
            for (int i = 0; i < records.Length; i++)
            {
                string record = records[i].Trim();
                if (record.Length == 0)
                {
                    continue;
                }

                string[] fields = record.Split('|');
                if (fields.Length < 8)
                {
                    continue;
                }

                ZoomAircraftProfile profile = new ZoomAircraftProfile
                {
                    Token = Unescape(fields[0]),
                    MaxZoom = ParseFloat(fields[1], 10f),
                    ResolutionScale = ParseFloat(fields[2], 0.7f),
                    FilterMode = ParseEnum(fields[3], FlirFilterMode.Bilinear),
                    DigitalZoomPixelation = fields[4].Trim() == "1",
                    MaxZoomPixelScale = ParseFloat(fields[5], 0.07f),
                    PixelationStartZoom = ParseFloat(fields[6], 3f),
                    Curve = ParseEnum(fields[7], ZoomCurve.Linear)
                };

                if (!string.IsNullOrEmpty(profile.Token))
                {
                    destination.Add(profile);
                }
            }
        }

        private static StartupAircraftProfile FindStartup(
            IList<StartupAircraftProfile> profiles,
            string unitName)
        {
            if (string.IsNullOrEmpty(unitName))
            {
                return null;
            }

            StartupAircraftProfile exact = null;
            StartupAircraftProfile partial = null;
            for (int i = 0; i < profiles.Count; i++)
            {
                StartupAircraftProfile profile = profiles[i];
                if (profile == null || string.IsNullOrEmpty(profile.Token))
                {
                    continue;
                }

                if (string.Equals(
                        profile.Token,
                        unitName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    exact = profile;
                    break;
                }

                if (partial == null &&
                    unitName.IndexOf(
                        profile.Token,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    partial = profile;
                }
            }

            return exact ?? partial;
        }

        private static ZoomAircraftProfile FindZoom(
            IList<ZoomAircraftProfile> profiles,
            string unitName)
        {
            if (string.IsNullOrEmpty(unitName))
            {
                return null;
            }

            ZoomAircraftProfile exact = null;
            ZoomAircraftProfile partial = null;
            for (int i = 0; i < profiles.Count; i++)
            {
                ZoomAircraftProfile profile = profiles[i];
                if (profile == null || string.IsNullOrEmpty(profile.Token))
                {
                    continue;
                }

                if (string.Equals(
                        profile.Token,
                        unitName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    exact = profile;
                    break;
                }

                if (partial == null &&
                    unitName.IndexOf(
                        profile.Token,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    partial = profile;
                }
            }

            return exact ?? partial;
        }

        private StartupAircraftProfile FindStartupExact(string unitName)
        {
            for (int i = 0; i < _startup.Count; i++)
            {
                StartupAircraftProfile profile = _startup[i];
                if (profile != null &&
                    string.Equals(
                        profile.Token,
                        unitName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return profile;
                }
            }

            return null;
        }

        private ZoomAircraftProfile FindZoomExact(string unitName)
        {
            for (int i = 0; i < _zoom.Count; i++)
            {
                ZoomAircraftProfile profile = _zoom[i];
                if (profile != null &&
                    string.Equals(
                        profile.Token,
                        unitName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return profile;
                }
            }

            return null;
        }

        private static T ParseEnum<T>(string text, T fallback) where T : struct
        {
            T value;
            if (Enum.TryParse(text, true, out value))
            {
                return value;
            }

            int number;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out number) &&
                Enum.IsDefined(typeof(T), number))
            {
                return (T)Enum.ToObject(typeof(T), number);
            }

            return fallback;
        }

        private static float ParseFloat(string text, float fallback)
        {
            float value;
            return float.TryParse(
                text,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out value)
                ? value
                : fallback;
        }

        private static string Format(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static string Escape(string text)
        {
            return (text ?? string.Empty)
                .Replace("|", "/")
                .Replace(";", ",");
        }

        private static string Unescape(string text)
        {
            return (text ?? string.Empty).Trim();
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}
