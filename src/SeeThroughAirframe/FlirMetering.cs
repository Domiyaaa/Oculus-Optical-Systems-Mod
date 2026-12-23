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
        private RenderTexture _downsample;
        private RenderTexture _meter;
        private bool _requestPending;
        private bool _discardPending;
        private bool _unsupported;
        private bool _disposed;
        private bool _hasResult;
        private float _requestStarted;
        private float _lastLuma;
        private float _lastDisplayLuma;
        private float _lastUpdateTime;
        private string _lastError = string.Empty;
        private bool _errorLogged;

        public Material MeterMaterial;

        public FlirMetering(Action<string> log)
        {
            _log = log;
        }

        public bool HasResult => _hasResult;
        public float LastLuma => _lastLuma;
        public float LastDisplayLuma => _lastDisplayLuma;
        public float LastUpdateTime => _lastUpdateTime;
        public string LastError => _lastError;
        public bool IsUnsupported => _unsupported;
        public RenderTexture MeterTexture => _meter;
        public float[] LumaSamples => _samples;
        public int SampleSize => MeterSize;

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
                _discardPending = false;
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

            if (!SystemInfo.SupportsRenderTextureFormat(
                    RenderTextureFormat.ARGBFloat))
            {
                _unsupported = true;
                _lastError = "ARGBFloat render texture unsupported";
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
                Material overlay = MeterMaterial;
                if (overlay != null &&
                    overlay.shader != null &&
                    overlay.shader.isSupported)
                {
                    Graphics.Blit(source, _downsample, overlay);
                }
                else
                {
                    Graphics.Blit(source, _downsample);
                }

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
                _discardPending = false;
                _requestStarted = Time.unscaledTime;
                AsyncGPUReadback.Request(
                    _meter,
                    0,
                    TextureFormat.RGBAFloat,
                    OnReadback);
            }
            catch (Exception exception)
            {
                _requestPending = false;
                _discardPending = false;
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
            _lastDisplayLuma = 0f;
            _lastUpdateTime = 0f;
            _lastError = string.Empty;
            if (_requestPending)
            {
                _discardPending = true;
            }
        }

        public void Dispose()
        {
            _disposed = true;
            _requestPending = false;
            _discardPending = false;
            DestroyTexture(ref _downsample);
            DestroyTexture(ref _meter);
        }

        private void OnReadback(AsyncGPUReadbackRequest request)
        {
            bool discard = _discardPending;
            _discardPending = false;
            _requestPending = false;
            if (_disposed || discard)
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
                var data = request.GetData<Color>();
                int width = MeterSize;
                int height = MeterSize;
                int expected = width * height;
                if (data.Length < expected)
                {
                    _hasResult = false;
                    _lastError = "unexpected readback size";
                    return;
                }

                double lumaSum = 0.0;
                double displayLumaSum = 0.0;
                int sampleCount = 0;
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int index = y * width + x;
                        Color sample = data[index];
                        // Metering runs on a linear float copy so dark night
                        // values are metered in the same linear scene domain
                        // as the tone curve instead of decoded sRGB bytes.
                        float r = Mathf.Max(sample.r, 0f);
                        float g = Mathf.Max(sample.g, 0f);
                        float b = Mathf.Max(sample.b, 0f);
                        float luma = 0.299f * r + 0.587f * g + 0.114f * b;
                        _samples[y * width + x] = luma;
                        lumaSum += luma;
                        displayLumaSum +=
                            0.299f * LinearToSrgbExact(r) +
                            0.587f * LinearToSrgbExact(g) +
                            0.114f * LinearToSrgbExact(b);
                        sampleCount++;
                    }
                }

                if (sampleCount > 0)
                {
                    _lastLuma = (float)(lumaSum / sampleCount);
                    _lastDisplayLuma =
                        (float)(displayLumaSum / sampleCount);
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
                RenderTextureFormat.ARGBFloat,
                RenderTextureReadWrite.Linear)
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

        private static float LinearToSrgbExact(float c)
        {
            c = Mathf.Max(c, 0f);
            return c <= 0.0031308f
                ? c * 12.92f
                : 1.055f * Mathf.Pow(c, 1f / 2.4f) - 0.055f;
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
