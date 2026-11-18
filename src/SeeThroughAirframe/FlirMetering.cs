using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    internal sealed class FlirMetering
    {
        private const int MeterSize = 32;
        private const int DownsampleSize = 96;

        private readonly Action<string> _log;
        private readonly float[] _samples = new float[MeterSize * MeterSize];
        private readonly bool[] _skySamples =
            new bool[MeterSize * MeterSize];
        private readonly bool[] _effectSamples =
            new bool[MeterSize * MeterSize];
        private RenderTexture _downsample;
        private RenderTexture _meter;
        private bool _requestPending;
        private bool _unsupported;
        private bool _disposed;
        private bool _hasResult;
        private float _requestStarted;
        private float _lastLuma;
        private float _sceneLuma;
        private float _lastUpdateTime;
        private string _lastError = string.Empty;
        private bool _errorLogged;
        private int _skySampleCount;
        private int _effectSampleCount;
        private int _sceneSampleCount;

        public FlirMetering(Action<string> log)
        {
            _log = log;
        }

        public bool HasResult => _hasResult;
        public float LastLuma => _lastLuma;
        public float SceneLuma => _sceneLuma;
        public float LastUpdateTime => _lastUpdateTime;
        public string LastError => _lastError;
        public bool IsUnsupported => _unsupported;
        public RenderTexture MeterTexture => _meter;
        public float[] LumaSamples => _samples;
        public bool[] SkySamples => _skySamples;
        public bool[] EffectSamples => _effectSamples;
        public int SampleSize => MeterSize;
        public int SkySampleCount => _skySampleCount;
        public int EffectSampleCount => _effectSampleCount;
        public int SceneSampleCount => _sceneSampleCount;
        public float SkyFraction => SampleSize > 0
            ? _skySampleCount / (float)(MeterSize * MeterSize)
            : 0f;

        public void Request(RenderTexture source)
        {
            if (_disposed || source == null || _unsupported)
            {
                return;
            }

            if (_requestPending)
            {
                if (Time.unscaledTime - _requestStarted < 5f)
                {
                    return;
                }

                _requestPending = false;
                _lastError = "readback timeout";
                if (!_errorLogged)
                {
                    _errorLogged = true;
                    _log?.Invoke("Auto exposure feed metering readback timed out; using ambient fallback.");
                }
            }

            if (!SystemInfo.supportsAsyncGPUReadback)
            {
                _unsupported = true;
                _lastError = "AsyncGPUReadback unsupported";
                _log?.Invoke("Auto exposure feed metering is unavailable on this platform; using ambient fallback.");
                return;
            }

            EnsureTextures();
            if (_downsample == null || _meter == null)
            {
                return;
            }

            RenderTexture previous = RenderTexture.active;
            FilterMode originalFilter = source.filterMode;
            try
            {
                source.filterMode = FilterMode.Bilinear;
                Graphics.Blit(source, _downsample);
                Graphics.Blit(_downsample, _meter);
            }
            finally
            {
                source.filterMode = originalFilter;
                RenderTexture.active = previous;
            }

            try
            {
                _requestPending = true;
                _requestStarted = Time.unscaledTime;
                AsyncGPUReadback.Request(
                    _meter,
                    0,
                    TextureFormat.RGBA32,
                    OnReadback);
            }
            catch (Exception exception)
            {
                _requestPending = false;
                _lastError = exception.Message;
                if (!_errorLogged)
                {
                    _errorLogged = true;
                    _log?.Invoke(
                        "Auto exposure feed metering failed; using ambient fallback: " +
                        exception.Message);
                }
            }
        }

        public void Reset()
        {
            _hasResult = false;
            _lastLuma = 0f;
            _sceneLuma = 0f;
            _lastUpdateTime = 0f;
            _lastError = string.Empty;
            _skySampleCount = 0;
            _effectSampleCount = 0;
            _sceneSampleCount = 0;
            for (int i = 0; i < _skySamples.Length; i++)
            {
                _skySamples[i] = false;
                _effectSamples[i] = false;
            }
        }

        public void Dispose()
        {
            _disposed = true;
            _requestPending = false;
            DestroyTexture(ref _downsample);
            DestroyTexture(ref _meter);
        }

        private void OnReadback(AsyncGPUReadbackRequest request)
        {
            _requestPending = false;
            if (_disposed)
            {
                return;
            }

            if (request.hasError)
            {
                _hasResult = false;
                _lastError = "GPU readback error";
                if (!_errorLogged)
                {
                    _errorLogged = true;
                    _log?.Invoke(
                        "Auto exposure feed metering readback failed; using ambient fallback.");
                }

                return;
            }

            try
            {
                var data = request.GetData<byte>();
                int width = MeterSize;
                int height = MeterSize;
                int expected = width * height * 4;
                if (data.Length < expected)
                {
                    _lastError = "unexpected readback size";
                    return;
                }

                double lumaSum = 0.0;
                double sceneLumaSum = 0.0;
                int sampleCount = 0;
                int skyCount = 0;
                int effectCount = 0;
                int sceneCount = 0;
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int sampleIndex = y * width + x;
                        int index = sampleIndex * 4;
                        float r = data[index] / 255f;
                        float g = data[index + 1] / 255f;
                        float b = data[index + 2] / 255f;
                        float a = data[index + 3] / 255f;
                        float luma = 0.299f * r + 0.587f * g + 0.114f * b;
                        float peak = Mathf.Max(r, Mathf.Max(g, b));
                        bool sky = peak < 0.01f;
                        bool effect = !sky && a < 0.5f && peak > 0.01f;
                        _samples[sampleIndex] = luma;
                        _skySamples[sampleIndex] = sky;
                        _effectSamples[sampleIndex] = effect;
                        lumaSum += luma;
                        sampleCount++;
                        if (sky)
                        {
                            skyCount++;
                        }
                        else
                        {
                            sceneLumaSum += luma;
                            sceneCount++;
                        }

                        if (effect)
                        {
                            effectCount++;
                        }
                    }
                }

                if (sampleCount > 0)
                {
                    _lastLuma = (float)(lumaSum / sampleCount);
                    _sceneLuma = sceneCount > 0
                        ? (float)(sceneLumaSum / sceneCount)
                        : 0f;
                    _skySampleCount = skyCount;
                    _effectSampleCount = effectCount;
                    _sceneSampleCount = sceneCount;
                    _hasResult = true;
                    _lastUpdateTime = Time.unscaledTime;
                    _lastError = string.Empty;
                }
            }
            catch (Exception exception)
            {
                _hasResult = false;
                _lastError = exception.Message;
                if (!_errorLogged)
                {
                    _errorLogged = true;
                    _log?.Invoke(
                        "Auto exposure feed metering parse failed; using ambient fallback: " +
                        exception.Message);
                }
            }
        }

        private void EnsureTextures()
        {
            if (_downsample == null)
            {
                _downsample = CreateMeterTexture(DownsampleSize);
            }

            if (_meter == null)
            {
                _meter = CreateMeterTexture(MeterSize);
            }
        }

        private static RenderTexture CreateMeterTexture(int size)
        {
            RenderTexture texture = new RenderTexture(
                size,
                size,
                0,
                RenderTextureFormat.ARGB32)
            {
                name = "PilotVisionMeter",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            texture.Create();
            return texture;
        }

        private static void DestroyTexture(ref RenderTexture texture)
        {
            if (texture == null)
            {
                return;
            }

            texture.Release();
            UnityEngine.Object.Destroy(texture);
            texture = null;
        }
    }
}
