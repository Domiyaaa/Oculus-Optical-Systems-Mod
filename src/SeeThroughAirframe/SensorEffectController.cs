using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal struct SensorEffectSettings
    {
        public bool Enabled;
        public float YieldThresholdKilotons;
        public float DistortionStrength;
        public float DistortionDuration;
        public float FadeOutSeconds;
        public float DistortionFrequency;
        public float DistortionPixelSize;
        public bool DeadPixels;
        public float DeadPixelCount;
        public float DeadPixelSize;
        public DeadPixelStyle DeadPixelStyle;
        public Color DeadPixelColor;
    }

    internal sealed class SensorEffectController
    {
        private const int DeadPixelMaskWidth = 256;
        private const int DeadPixelMaskHeight = 108;

        private static readonly FieldInfo YieldField =
            typeof(Shockwave).GetField(
                "yieldKilotons",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly HashSet<int> _seen =
            new HashSet<int>();
        private readonly HashSet<int> _active =
            new HashSet<int>();
        private readonly List<int> _stale = new List<int>();

        private Aircraft _aircraft;
        private float _nextScan;
        private float _distortionStart = -1000f;
        private float _distortionDuration;
        private float _distortionFadeOut;
        private float _distortionStrength;
        private float _distortionFrequency;
        private float _deadPixelSeed;
        private float _deadPixelCount;
        private float _deadPixelOpacity;
        private float _deadPixelSize = 2f;
        private float _distortionPixelSize = 8f;
        private DeadPixelStyle _deadPixelStyle = DeadPixelStyle.Block;
        private Color _deadPixelColor = Color.black;
        private Texture2D _deadPixelMask;
        private float _lastYieldKilotons;

        public Texture2D DeadPixelMask => _deadPixelMask;
        public Vector2 DeadPixelMaskSize => new Vector2(
            DeadPixelMaskWidth,
            DeadPixelMaskHeight);

        public bool DistortionActive =>
            Time.unscaledTime - _distortionStart <
            Mathf.Max(
                0.01f,
                _distortionDuration + _distortionFadeOut);

        public float DistortionStrength
        {
            get
            {
                if (!DistortionActive)
                {
                    return 0f;
                }

                float elapsed =
                    Time.unscaledTime - _distortionStart;
                float core = Mathf.Max(0.01f, _distortionDuration);
                if (elapsed <= core)
                {
                    // Hold part of the strength through the main effect,
                    // then spend it over the fade-out tail instead of
                    // snapping to zero at the duration boundary.
                    float t = Mathf.Clamp01(elapsed / core);
                    return _distortionStrength *
                           Mathf.Lerp(0.28f, 1f, 1f - t);
                }

                float fade = Mathf.Max(0.001f, _distortionFadeOut);
                float fadeT = Mathf.Clamp01((elapsed - core) / fade);
                return _distortionStrength * 0.28f * (1f - fadeT);
            }
        }

        public float DeadPixelOpacity
        {
            get
            {
                if (_deadPixelCount <= 0f)
                {
                    return 0f;
                }

                // Dead-pixel damage is permanent for the current aircraft.
                // The nuke distortion fades separately; sensor damage does
                // not.
                return Mathf.Clamp01(_deadPixelOpacity);
            }
        }

        public float DistortionTime =>
            Mathf.Max(0f, Time.unscaledTime - _distortionStart);

        public float DistortionFrequency => _distortionFrequency;
        public float DeadPixelSeed => _deadPixelSeed;
        public float DeadPixelCount => _deadPixelCount;
        public float DeadPixelSize => _deadPixelSize;
        public float DistortionPixelSize => _distortionPixelSize;
        public DeadPixelStyle DeadPixelStyle => _deadPixelStyle;
        public Color DeadPixelColor => _deadPixelColor;
        public bool DeadPixelsActive =>
            _deadPixelCount > 0f && DeadPixelOpacity > 0.01f;
        public float LastYieldKilotons => _lastYieldKilotons;

        public void Update(
            Aircraft aircraft,
            SensorEffectSettings settings)
        {
            if (!ReferenceEquals(_aircraft, aircraft))
            {
                _aircraft = aircraft;
                ClearDeadPixels();
            }

            _distortionPixelSize = settings.DistortionPixelSize;
            _deadPixelStyle = settings.DeadPixelStyle;

            if (!settings.Enabled)
            {
                return;
            }

            if (Time.unscaledTime < _nextScan)
            {
                return;
            }

            _nextScan = Time.unscaledTime + 0.5f;
            Shockwave[] waves = UnityEngine.Object.FindObjectsByType<Shockwave>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            _active.Clear();
            for (int i = 0; i < waves.Length; i++)
            {
                Shockwave wave = waves[i];
                if (wave == null ||
                    !wave.isActiveAndEnabled ||
                    wave.transform == null)
                {
                    continue;
                }

                int id = wave.GetInstanceID();
                _active.Add(id);
                if (_seen.Contains(id))
                {
                    continue;
                }

                float yieldKilotons = ReadYield(wave);
                if (yieldKilotons + 0.0001f >=
                    Mathf.Max(0.1f, settings.YieldThresholdKilotons))
                {
                    _seen.Add(id);
                    Trigger(yieldKilotons, settings);
                }
            }

            _stale.Clear();
            foreach (int id in _seen)
            {
                if (!_active.Contains(id))
                {
                    _stale.Add(id);
                }
            }

            for (int i = 0; i < _stale.Count; i++)
            {
                _seen.Remove(_stale[i]);
            }
        }

        public void ClearDeadPixels()
        {
            _deadPixelSeed = 0f;
            _deadPixelCount = 0f;
            _deadPixelOpacity = 0f;
            if (_deadPixelMask != null)
            {
                UnityEngine.Object.Destroy(_deadPixelMask);
                _deadPixelMask = null;
            }
        }

        public void ClearAll()
        {
            ClearDeadPixels();
            _distortionStart = -1000f;
            _distortionDuration = 0f;
            _distortionFadeOut = 0f;
            _distortionStrength = 0f;
        }

        public void TriggerTest(
            float yieldKilotons,
            SensorEffectSettings settings)
        {
            Trigger(yieldKilotons, settings);
        }

        public ReportEntry[] BuildReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            entries.Add(new ReportEntry(
                "Sensor distortion active",
                DistortionActive.ToString()));
            entries.Add(new ReportEntry(
                "Sensor distortion remaining",
                Mathf.Max(
                    0f,
                    _distortionDuration + _distortionFadeOut -
                    (Time.unscaledTime - _distortionStart)).ToString("0.00") +
                " s"));
            entries.Add(new ReportEntry(
                "Last nuke yield",
                _lastYieldKilotons.ToString("0.0") + " kt"));
            entries.Add(new ReportEntry(
                "Distortion pixel size",
                _distortionPixelSize.ToString("0.0")));
            entries.Add(new ReportEntry(
                "Dead pixels active",
                DeadPixelsActive.ToString()));
            entries.Add(new ReportEntry(
                "Dead pixel opacity",
                DeadPixelOpacity.ToString("0.00")));
            entries.Add(new ReportEntry(
                "Dead pixel style",
                _deadPixelStyle.ToString()));
            entries.Add(new ReportEntry(
                "Dead pixel count",
                _deadPixelCount.ToString("0.0")));
            entries.Add(new ReportEntry(
                "Dead pixel size",
                _deadPixelSize.ToString("0.0")));
            entries.Add(new ReportEntry(
                "Dead pixel seed",
                _deadPixelSeed.ToString("0")));
            return entries.ToArray();
        }

        private void Trigger(
            float yieldKilotons,
            SensorEffectSettings settings)
        {
            _lastYieldKilotons = yieldKilotons;
            _distortionStart = Time.unscaledTime;
            _distortionDuration = Mathf.Max(0.1f, settings.DistortionDuration);
            _distortionFadeOut = Mathf.Max(0f, settings.FadeOutSeconds);
            _distortionStrength = Mathf.Max(0f, settings.DistortionStrength);
            _distortionFrequency = Mathf.Max(
                0.5f,
                settings.DistortionFrequency);

            if (!settings.DeadPixels)
            {
                return;
            }

            _deadPixelSeed = UnityEngine.Random.Range(1, 998);
            _deadPixelSize = Mathf.Max(1f, settings.DeadPixelSize);
            _deadPixelColor = settings.DeadPixelColor;
            _deadPixelOpacity = 1f;
            _deadPixelCount = Mathf.Clamp(
                Mathf.Round(settings.DeadPixelCount),
                1f,
                128f);
            BuildDeadPixelMask(_deadPixelCount);
        }

        private void BuildDeadPixelMask(float count)
        {
            if (_deadPixelMask != null)
            {
                UnityEngine.Object.Destroy(_deadPixelMask);
                _deadPixelMask = null;
            }

            int total = DeadPixelMaskWidth * DeadPixelMaskHeight;
            int marks = Mathf.Clamp(
                Mathf.RoundToInt(count),
                1,
                Mathf.Min(128, total));
            Color32[] pixels = new Color32[total];
            System.Random random = new System.Random(
                Mathf.RoundToInt(_deadPixelSeed) * 7919 + 17);
            int placed = 0;
            while (placed < marks)
            {
                int index = random.Next(0, total);
                if (pixels[index].r != 0)
                {
                    continue;
                }

                pixels[index] = new Color32(255, 255, 255, 255);
                placed++;
            }

            _deadPixelMask = new Texture2D(
                DeadPixelMaskWidth,
                DeadPixelMaskHeight,
                TextureFormat.RGBA32,
                false)
            {
                name = "SeeThroughAirframe_DeadPixelMask",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _deadPixelMask.SetPixels32(pixels);
            _deadPixelMask.Apply(false, true);
        }

        private static float ReadYield(Shockwave wave)
        {
            if (wave == null || YieldField == null)
            {
                return 0f;
            }

            try
            {
                object value = YieldField.GetValue(wave);
                return value is float yield
                    ? Mathf.Max(0f, yield)
                    : 0f;
            }
            catch
            {
                return 0f;
            }
        }
    }
}
