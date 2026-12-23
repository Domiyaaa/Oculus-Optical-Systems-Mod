using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace SeeThroughAirframe
{
    internal enum PerfSection
    {
        Thermal = 0,
        Outlines = 1,
        Contours = 2,
        Isolation = 3,
        RenderTarget = 4,
        FeedBlit = 5,
        Metering = 6,
        OnGui = 7,
        ThermalMask = 8,
        FireMask = 9,
        ExplosionMask = 10,
        Count = 11
    }

    internal sealed class PerformanceMonitor
    {
        private const int FrameCapacity = 600;
        private const int SpikeCapacity = 20;
        private const float SpikeThreshold = 20f;
        private const float DefaultTargetFrameMs = 1000f / 60f;

        private readonly float[] _frameMs = new float[FrameCapacity];
        private readonly float[] _sortBuffer = new float[FrameCapacity];
        private readonly long[] _sectionStart =
            new long[(int)PerfSection.Count];
        private readonly float[] _sectionLastMs =
            new float[(int)PerfSection.Count];
        private readonly float[] _sectionAvgMs =
            new float[(int)PerfSection.Count];
        private readonly float[] _sectionMaxMs =
            new float[(int)PerfSection.Count];
        private readonly int[] _sectionSamples =
            new int[(int)PerfSection.Count];
        private readonly List<string> _spikes =
            new List<string>(SpikeCapacity);
        private readonly Func<string> _contextProvider;

        private int _frameIndex;
        private int _frameCount;
        private float _windowElapsed;
        private int _windowFrames;
        private float _windowMsSum;
        private float _fps;
        private float _avgMs;
        private float _onePercentLowFps;
        private float _maxMs;
        private float _lastMs;
        private float _gcTimer;
        private float _uptime;
        private long _gcMemory;
        private long _gcMemoryBase;
        private int _gc0;
        private int _gc1;
        private int _gc2;
        private int _lastGc0;
        private int _lastGc1;
        private int _lastGc2;
        private string _lastSpike = "none";
        private int _spikeTotal;
        private int _windowSpikeCount;

        public PerformanceMonitor(Func<string> contextProvider = null)
        {
            _contextProvider = contextProvider;
            _gcMemoryBase = GC.GetTotalMemory(false);
            _gcMemory = _gcMemoryBase;
            _lastGc0 = GC.CollectionCount(0);
            _lastGc1 = GC.CollectionCount(1);
            _lastGc2 = GC.CollectionCount(2);
        }

        public float Fps => _fps;
        public float AverageMs => _avgMs;
        public float OnePercentLowFps => _onePercentLowFps;
        public float MaxMs => _maxMs;
        public float LastMs => _lastMs;
        public int FrameCount => _frameCount;
        public IList<string> Spikes => _spikes;
        public int WindowSpikeCount => _windowSpikeCount;
        public int SessionSpikeCount => _spikeTotal;
        public float SpikeThresholdMs => SpikeThreshold;
        public float TargetFrameMs => DefaultTargetFrameMs;
        public int SectionCount => (int)PerfSection.Count;

        public void Begin(PerfSection section)
        {
            _sectionStart[(int)section] = Stopwatch.GetTimestamp();
        }

        public void End(PerfSection section)
        {
            long start = _sectionStart[(int)section];
            if (start <= 0)
            {
                return;
            }

            _sectionStart[(int)section] = 0;
            long elapsed = Stopwatch.GetTimestamp() - start;
            if (elapsed <= 0)
            {
                return;
            }

            float ms = (float)(elapsed * 1000.0 / Stopwatch.Frequency);
            int index = (int)section;
            _sectionLastMs[index] = ms;
            _sectionMaxMs[index] = Math.Max(_sectionMaxMs[index], ms);
            _sectionSamples[index]++;
            float count = _sectionSamples[index];
            _sectionAvgMs[index] +=
                (ms - _sectionAvgMs[index]) / Math.Max(1f, count);
        }

        public void RecordFrame(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            float ms = deltaTime * 1000f;
            _lastMs = ms;
            _frameMs[_frameIndex] = ms;
            _frameIndex = (_frameIndex + 1) % FrameCapacity;
            if (_frameCount < FrameCapacity)
            {
                _frameCount++;
            }

            _windowElapsed += deltaTime;
            _windowFrames++;
            _windowMsSum += ms;
            _gcTimer += deltaTime;
            _uptime += deltaTime;

            if (_uptime >= 5f && ms >= SpikeThreshold)
            {
                RecordSpike(ms);
            }

            if (_gcTimer >= 0.5f)
            {
                _gcTimer = 0f;
                _gcMemory = GC.GetTotalMemory(false);
                int currentGc0 = GC.CollectionCount(0);
                int currentGc1 = GC.CollectionCount(1);
                int currentGc2 = GC.CollectionCount(2);
                _gc0 = currentGc0 - _lastGc0;
                _gc1 = currentGc1 - _lastGc1;
                _gc2 = currentGc2 - _lastGc2;
                _lastGc0 = currentGc0;
                _lastGc1 = currentGc1;
                _lastGc2 = currentGc2;
            }

            if (_windowElapsed < 1f || _windowFrames <= 0)
            {
                return;
            }

            _fps = _windowFrames / Math.Max(0.0001f, _windowElapsed);
            _avgMs = _windowMsSum / Math.Max(1, _windowFrames);
            _windowElapsed = 0f;
            _windowFrames = 0;
            _windowMsSum = 0f;
            RecalculateExtremes();
        }

        public void ClearSpikeLog()
        {
            _spikes.Clear();
            _lastSpike = "none";
            _spikeTotal = 0;
        }

        public void Reset()
        {
            _frameIndex = 0;
            _frameCount = 0;
            _windowElapsed = 0f;
            _windowFrames = 0;
            _windowMsSum = 0f;
            _fps = 0f;
            _avgMs = 0f;
            _onePercentLowFps = 0f;
            _maxMs = 0f;
            _lastMs = 0f;
            _gcTimer = 0f;
            _uptime = 0f;
            _spikes.Clear();
            _lastSpike = "none";
            _spikeTotal = 0;
            _windowSpikeCount = 0;
            _gcMemoryBase = GC.GetTotalMemory(false);
            _gcMemory = _gcMemoryBase;
            _lastGc0 = GC.CollectionCount(0);
            _lastGc1 = GC.CollectionCount(1);
            _lastGc2 = GC.CollectionCount(2);
            _gc0 = 0;
            _gc1 = 0;
            _gc2 = 0;
            for (int i = 0; i < (int)PerfSection.Count; i++)
            {
                _sectionStart[i] = 0;
                _sectionLastMs[i] = 0f;
                _sectionAvgMs[i] = 0f;
                _sectionMaxMs[i] = 0f;
                _sectionSamples[i] = 0;
            }
        }

        public int CopyFrameSamples(float[] destination)
        {
            if (destination == null || destination.Length < _frameCount)
            {
                return 0;
            }

            int start = _frameCount < FrameCapacity
                ? 0
                : _frameIndex;
            for (int i = 0; i < _frameCount; i++)
            {
                destination[i] =
                    _frameMs[(start + i) % FrameCapacity];
            }

            return _frameCount;
        }

        public ReportEntry[] BuildReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            Add(entries, "FPS (1s window)", _fps.ToString("0.0"));
            Add(entries, "Frame ms (1s avg)", _avgMs.ToString("0.00"));
            Add(entries, "Frame ms (last)", _lastMs.ToString("0.00"));
            Add(entries, "Frame ms (max)", _maxMs.ToString("0.00"));
            Add(entries, "1% low FPS", _onePercentLowFps.ToString("0.0"));
            Add(entries, "Target frame ms", TargetFrameMs.ToString("0.00"));
            Add(entries, "Spike threshold ms", SpikeThreshold.ToString("0"));
            Add(entries, "Spikes (10s window)", _windowSpikeCount);
            Add(entries, "Spikes (session total)", _spikeTotal);
            Add(entries, "Spike log entries", _spikes.Count);
            Add(entries, "Last spike", _lastSpike);
            Add(
                entries,
                "GC memory MB",
                (_gcMemory / (1024f * 1024f)).ToString("0.0"));
            Add(
                entries,
                "GC memory delta MB",
                ((_gcMemory - _gcMemoryBase) / (1024f * 1024f))
                    .ToString("+0.0;-0.0;0.0"));
            Add(entries, "GC gen0/1/2 (0.5s)", _gc0 + "/" + _gc1 + "/" + _gc2);

            for (int i = 0; i < (int)PerfSection.Count; i++)
            {
                if (_sectionSamples[i] <= 0)
                {
                    continue;
                }

                Add(
                    entries,
                    GetSectionName((PerfSection)i),
                    _sectionLastMs[i].ToString("0.00") + " ms  avg " +
                    _sectionAvgMs[i].ToString("0.00") +
                    "  max " + _sectionMaxMs[i].ToString("0.00"));
            }

            return entries.ToArray();
        }

        public string BuildSummary()
        {
            StringBuilder builder = new StringBuilder(256);
            builder.Append("fps=").Append(_fps.ToString("0.0"));
            builder.Append(" avgMs=").Append(_avgMs.ToString("0.00"));
            builder.Append(" 1%low=").Append(_onePercentLowFps.ToString("0.0"));
            builder.Append(" maxMs=").Append(_maxMs.ToString("0.00"));
            builder.Append(" spikes=").Append(_spikeTotal);
            for (int i = 0; i < (int)PerfSection.Count; i++)
            {
                if (_sectionSamples[i] <= 0)
                {
                    continue;
                }

                builder.Append(" | ").Append(GetSectionName((PerfSection)i));
                builder.Append("=").Append(_sectionLastMs[i].ToString("0.00"));
            }

            return builder.ToString();
        }

        private void RecordSpike(float ms)
        {
            string context = _contextProvider != null
                ? _contextProvider()
                : string.Empty;
            string line =
                DateTime.Now.ToString("HH:mm:ss.fff") +
                " " + ms.ToString("0.0") + " ms" +
                (string.IsNullOrEmpty(context) ? string.Empty : " " + context) +
                " | " + BuildSectionSummary();
            _lastSpike = line;
            _spikeTotal++;
            if (_spikes.Count >= SpikeCapacity)
            {
                _spikes.RemoveAt(0);
            }

            _spikes.Add(line);
        }

        private string BuildSectionSummary()
        {
            StringBuilder builder = new StringBuilder(128);
            for (int i = 0; i < (int)PerfSection.Count; i++)
            {
                if (_sectionSamples[i] <= 0)
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(GetSectionName((PerfSection)i));
                builder.Append("=");
                builder.Append(_sectionLastMs[i].ToString("0.00"));
            }

            return builder.ToString();
        }

        private void RecalculateExtremes()
        {
            if (_frameCount <= 0)
            {
                return;
            }

            int count = _frameCount;
            Array.Copy(_frameMs, _sortBuffer, count);
            Array.Sort(_sortBuffer, 0, count);
            _maxMs = _sortBuffer[count - 1];
            _windowSpikeCount = 0;
            for (int i = 0; i < count; i++)
            {
                if (_sortBuffer[i] >= SpikeThreshold)
                {
                    _windowSpikeCount++;
                }
            }

            int worstCount = Math.Max(1, count / 100);
            float worstSum = 0f;
            for (int i = count - worstCount; i < count; i++)
            {
                worstSum += _sortBuffer[i];
            }

            float worstAverage = worstSum / worstCount;
            _onePercentLowFps = worstAverage > 0.0001f
                ? 1000f / worstAverage
                : 0f;
        }

        public bool TryGetSectionStats(
            int index,
            out string name,
            out float lastMs,
            out float averageMs,
            out float maxMs,
            out int samples)
        {
            name = string.Empty;
            lastMs = 0f;
            averageMs = 0f;
            maxMs = 0f;
            samples = 0;
            if (index < 0 || index >= (int)PerfSection.Count)
            {
                return false;
            }

            name = GetSectionName((PerfSection)index);
            lastMs = _sectionLastMs[index];
            averageMs = _sectionAvgMs[index];
            maxMs = _sectionMaxMs[index];
            samples = _sectionSamples[index];
            return samples > 0;
        }

        private static void Add(
            List<ReportEntry> entries,
            string key,
            object value)
        {
            entries.Add(
                new ReportEntry(
                    key,
                    value != null ? value.ToString() : string.Empty));
        }

        private static string GetSectionName(PerfSection section)
        {
            switch (section)
            {
                case PerfSection.Thermal:
                    return "Thermal scan";
                case PerfSection.Outlines:
                    return "Target outlines";
                case PerfSection.Contours:
                    return "Target contours";
                case PerfSection.Isolation:
                    return "Isolation refresh";
                case PerfSection.RenderTarget:
                    return "FLIR RT";
                case PerfSection.FeedBlit:
                    return "Feed blit (unused)";
                case PerfSection.Metering:
                    return "AE metering";
                case PerfSection.OnGui:
                    return "OnGUI (unused)";
                case PerfSection.ThermalMask:
                    return "Thermal mask";
                case PerfSection.FireMask:
                    return "Thermal plume";
                case PerfSection.ExplosionMask:
                    return "Explosion mask";
                default:
                    return section.ToString();
            }
        }
    }
}
