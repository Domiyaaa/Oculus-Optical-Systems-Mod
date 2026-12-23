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
        private float _distortionStrength;
        private float _distortionFrequency;
        private float _deadPixelSeed;
        private float _deadPixelCount;
        private float _deadPixelSize = 2f;
        private float _distortionPixelSize = 8f;
        private DeadPixelStyle _deadPixelStyle = DeadPixelStyle.Block;
        private Color _deadPixelColor = Color.black;
        private float _lastYieldKilotons;

        public bool DistortionActive =>
            Time.unscaledTime - _distortionStart <
            Mathf.Max(0.01f, _distortionDuration);

        public float DistortionStrength
        {
            get
            {
                if (!DistortionActive)
                {
                    return 0f;
                }

                float t = Mathf.Clamp01(
                    (Time.unscaledTime - _distortionStart) /
                    Mathf.Max(0.01f, _distortionDuration));
                return _distortionStrength *
                       Mathf.Pow(1f - t, 1.4f);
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
        public bool DeadPixelsActive => _deadPixelCount > 0f;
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

            _nextScan = Time.unscaledTime + 0.25f;
            Shockwave[] waves = UnityEngine.Object.FindObjectsByType<Shockwave>(FindObjectsInactive.Include, FindObjectsSortMode.None);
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
        }

        public void ClearAll()
        {
            ClearDeadPixels();
            _distortionStart = -1000f;
            _distortionDuration = 0f;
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
                    _distortionDuration -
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
            _deadPixelCount = Mathf.Clamp(
                Mathf.Round(settings.DeadPixelCount),
                1f,
                64f);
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
