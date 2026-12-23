using System;
using BepInEx.Configuration;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class MenuAnimationSettings
    {
        public readonly ConfigEntry<bool> Enabled;
        public readonly ConfigEntry<bool> F10Enabled;
        public readonly ConfigEntry<bool> F8Enabled;
        public readonly ConfigEntry<MenuAnimationEffect> Effect;
        public readonly ConfigEntry<float> Duration;
        public readonly ConfigEntry<float> CloseDuration;
        public readonly ConfigEntry<float> Delay;
        public readonly ConfigEntry<StartupCurve> Curve;
        public readonly ConfigEntry<float> FadeStart;
        public readonly ConfigEntry<float> SlideDistance;
        public readonly ConfigEntry<MenuSlideDirection> SlideDirection;
        public readonly ConfigEntry<float> ScaleStart;
        public readonly ConfigEntry<int> PixelBlockSize;
        public readonly ConfigEntry<PixelRevealPattern> PixelPattern;
        public readonly ConfigEntry<float> FlickerIntensity;
        public readonly ConfigEntry<float> FlickerRate;

        public MenuAnimationSettings(ConfigFile config)
        {
            Enabled = config.Bind(
                "Menu Animation",
                "Enabled",
                true,
                "Enable opening and closing animations for F10 and F8.");
            F10Enabled = config.Bind(
                "Menu Animation",
                "F10 Settings Window",
                true,
                "Animate the F10 settings window.");
            F8Enabled = config.Bind(
                "Menu Animation",
                "F8 Crosshair Editor",
                true,
                "Animate the F8 crosshair editor.");
            Effect = config.Bind(
                "Menu Animation",
                "Effect",
                MenuAnimationEffect.Fade,
                "Instant, Fade, FadeAndPixel, Slide, Scale, or Flicker.");
            Duration = config.Bind(
                "Menu Animation",
                "Open Duration",
                0.18f,
                new ConfigDescription(
                    "Opening animation time in seconds.",
                    new AcceptableValueRange<float>(0f, 2f)));
            CloseDuration = config.Bind(
                "Menu Animation",
                "Close Duration",
                0.12f,
                new ConfigDescription(
                    "Closing animation time in seconds.",
                    new AcceptableValueRange<float>(0f, 2f)));
            Delay = config.Bind(
                "Menu Animation",
                "Open Delay",
                0f,
                new ConfigDescription(
                    "Delay before the opening animation begins.",
                    new AcceptableValueRange<float>(0f, 2f)));
            Curve = config.Bind(
                "Menu Animation",
                "Curve",
                StartupCurve.Smooth,
                "Timing curve for opening and closing.");
            FadeStart = config.Bind(
                "Menu Animation",
                "Fade Start Opacity",
                0f,
                new ConfigDescription(
                    "Starting opacity for Fade and FadeAndPixel.",
                    new AcceptableValueRange<float>(0f, 1f)));
            SlideDistance = config.Bind(
                "Menu Animation",
                "Slide Distance",
                24f,
                new ConfigDescription(
                    "Slide distance in screen pixels.",
                    new AcceptableValueRange<float>(0f, 400f)));
            SlideDirection = config.Bind(
                "Menu Animation",
                "Slide Direction",
                MenuSlideDirection.Bottom,
                "Direction the window slides from when opening.");
            ScaleStart = config.Bind(
                "Menu Animation",
                "Scale Start",
                0.96f,
                new ConfigDescription(
                    "Starting scale for the Scale effect.",
                    new AcceptableValueRange<float>(0.5f, 1f)));
            PixelBlockSize = config.Bind(
                "Menu Animation",
                "Pixel Block Size",
                18,
                new ConfigDescription(
                    "Pixel-block size for FadeAndPixel.",
                    new AcceptableValueRange<int>(4, 96)));
            PixelPattern = config.Bind(
                "Menu Animation",
                "Pixel Reveal Pattern",
                PixelRevealPattern.Random,
                "Random, Scanline, or Radial reveal order.");
            FlickerIntensity = config.Bind(
                "Menu Animation",
                "Flicker Intensity",
                0.2f,
                new ConfigDescription(
                    "Flicker strength during opening.",
                    new AcceptableValueRange<float>(0f, 1f)));
            FlickerRate = config.Bind(
                "Menu Animation",
                "Flicker Rate",
                20f,
                new ConfigDescription(
                    "Flicker cycles per second.",
                    new AcceptableValueRange<float>(1f, 60f)));
        }
    }

    internal sealed class WindowAnimator
    {        private enum State
        {
            Closed,
            Opening,
            Open,
            Closing
        }

        private readonly MenuAnimationSettings _settings;
        private readonly bool _isF10;
        private State _state;
        private float _elapsed;

        public WindowAnimator(MenuAnimationSettings settings, bool isF10)
        {
            _settings = settings;
            _isF10 = isF10;
        }

        private bool Enabled =>
            _settings != null &&
            _settings.Enabled.Value &&
            (_isF10 ? _settings.F10Enabled.Value : _settings.F8Enabled.Value);

        public bool IsVisible => _state != State.Closed;
        public bool IsInteractive => _state == State.Open;
        public bool IsClosed => _state == State.Closed;
        public bool IsClosing => _state == State.Closing;
        public bool IsAnimating =>
            _state == State.Opening ||
            _state == State.Closing;

        public float Progress
        {
            get
            {
                if (!Enabled)
                {
                    return _state == State.Closed ? 0f : 1f;
                }

                switch (_state)
                {
                    case State.Opening:
                    {
                        float duration = Mathf.Max(0.0001f, _settings.Duration.Value);
                        float t = Mathf.Clamp01(
                            (_elapsed - _settings.Delay.Value) / duration);
                        return Evaluate(t);
                    }
                    case State.Closing:
                    {
                        float duration = Mathf.Max(
                            0.0001f,
                            _settings.CloseDuration.Value);
                        float t = 1f - Mathf.Clamp01(_elapsed / duration);
                        return Evaluate(t);
                    }
                    case State.Open:
                        return 1f;
                    default:
                        return 0f;
                }
            }
        }

        public MenuAnimationEffect Effect =>
            _settings != null ? _settings.Effect.Value : MenuAnimationEffect.Fade;

        public float Alpha
        {
            get
            {
                if (!Enabled)
                {
                    return _state == State.Closed ? 0f : 1f;
                }

                float progress = Progress;
                switch (Effect)
                {
                    case MenuAnimationEffect.Fade:
                    case MenuAnimationEffect.FadeAndPixel:
                        return Mathf.Lerp(
                            Mathf.Clamp01(_settings.FadeStart.Value),
                            1f,
                            progress);
                    case MenuAnimationEffect.Flicker:
                    {
                        float flicker = 0.5f + 0.5f * Mathf.Sin(
                            Time.unscaledTime *
                            _settings.FlickerRate.Value *
                            Mathf.PI * 2f);
                        return Mathf.Clamp01(
                            1f -
                            _settings.FlickerIntensity.Value *
                            flicker *
                            (1f - progress));
                    }
                    default:
                        return 1f;
                }
            }
        }

        public Vector2 Offset
        {
            get
            {
                if (!Enabled)
                {
                    return Vector2.zero;
                }

                if (Effect == MenuAnimationEffect.Fade ||
                    Effect == MenuAnimationEffect.FadeAndPixel)
                {
                    // A tiny slide gives the fade a little direction
                    // without moving the window far enough to hurt
                    // hit-testing or clip at screen edges.
                    return new Vector2(
                        0f,
                        6f * (1f - Progress));
                }

                if (Effect != MenuAnimationEffect.Slide)
                {
                    return Vector2.zero;
                }

                float distance = _settings.SlideDistance.Value * (1f - Progress);
                switch (_settings.SlideDirection.Value)
                {
                    case MenuSlideDirection.Top:
                        return new Vector2(0f, -distance);
                    case MenuSlideDirection.Left:
                        return new Vector2(-distance, 0f);
                    case MenuSlideDirection.Right:
                        return new Vector2(distance, 0f);
                    default:
                        return new Vector2(0f, distance);
                }
            }
        }

        public float Scale
        {
            get
            {
                if (!Enabled ||
                    Effect != MenuAnimationEffect.Scale)
                {
                    return 1f;
                }

                return Mathf.Lerp(
                    Mathf.Clamp(_settings.ScaleStart.Value, 0.5f, 1f),
                    1f,
                    Progress);
            }
        }

        public float PixelProgress
        {
            get
            {
                if (!Enabled ||
                    (Effect != MenuAnimationEffect.FadeAndPixel))
                {
                    return 1f;
                }

                return Progress;
            }
        }

        public int PixelBlockSize =>
            _settings != null ? _settings.PixelBlockSize.Value : 18;

        public PixelRevealPattern PixelPattern =>
            _settings != null
                ? _settings.PixelPattern.Value
                : PixelRevealPattern.Random;

        public void Open()
        {
            if (!Enabled ||
                _settings.Effect.Value == MenuAnimationEffect.Instant ||
                _settings.Duration.Value <= 0.001f)
            {
                _state = State.Open;
                _elapsed = 0f;
                return;
            }

            _state = State.Opening;
            _elapsed = 0f;
        }

        public void Close()
        {
            if (!Enabled ||
                _settings.Effect.Value == MenuAnimationEffect.Instant ||
                _settings.CloseDuration.Value <= 0.001f)
            {
                _state = State.Closed;
                _elapsed = 0f;
                return;
            }

            _state = State.Closing;
            _elapsed = 0f;
        }

        public void CloseImmediate()
        {
            _state = State.Closed;
            _elapsed = 0f;
        }

        public void Update(float deltaTime)
        {
            if (_state == State.Opening)
            {
                _elapsed += deltaTime;
                float duration = Mathf.Max(0.0001f, _settings.Duration.Value);
                if (_elapsed - _settings.Delay.Value >= duration)
                {
                    _state = State.Open;
                }
            }
            else if (_state == State.Closing)
            {
                _elapsed += deltaTime;
                if (_elapsed >= Mathf.Max(0.0001f, _settings.CloseDuration.Value))
                {
                    _state = State.Closed;
                }
            }
        }

        private float Evaluate(float t)
        {
            t = Mathf.Clamp01(t);
            switch (_settings.Curve.Value)
            {
                case StartupCurve.Linear:
                    return t;
                case StartupCurve.EaseIn:
                    return t * t;
                case StartupCurve.EaseOut:
                    return 1f - (1f - t) * (1f - t);
                case StartupCurve.Exponential:
                    return t <= 0f ? 0f : Mathf.Pow(2f, 10f * (t - 1f));
                case StartupCurve.EaseInOut:
                    return t * t * (3f - 2f * t);
                case StartupCurve.Bounce:
                {
                    const float n1 = 7.5625f;
                    const float d1 = 2.75f;
                    if (t < 1f / d1)
                    {
                        return n1 * t * t;
                    }

                    if (t < 2f / d1)
                    {
                        t -= 1.5f / d1;
                        return n1 * t * t + 0.75f;
                    }

                    if (t < 2.5f / d1)
                    {
                        t -= 2.25f / d1;
                        return n1 * t * t + 0.9375f;
                    }

                    t -= 2.625f / d1;
                    return n1 * t * t + 0.984375f;
                }
                case StartupCurve.Elastic:
                {
                    if (t <= 0f)
                    {
                        return 0f;
                    }

                    if (t >= 1f)
                    {
                        return 1f;
                    }

                    float p = 0.3f;
                    return Mathf.Pow(2f, -10f * t) *
                           Mathf.Sin((t - p * 0.25f) *
                                     (2f * Mathf.PI) / p) +
                           1f;
                }
                default:
                    return Mathf.SmoothStep(0f, 1f, t);
            }
        }
    }

    internal static class WindowAnimationDraw
    {
        public static void PixelReveal(
            Rect rect,
            float progress,
            int blockSize,
            PixelRevealPattern pattern)
        {
            if (progress >= 0.999f || rect.width < 2f || rect.height < 2f)
            {
                return;
            }

            // Pixel reveal is opt-in. Cap the block count so a small
            // configured block size cannot generate tens of thousands
            // of GUI draws per frame.
            const int MaxBlocks = 1800;
            int minBlock = Mathf.CeilToInt(
                Mathf.Sqrt(
                    rect.width * rect.height /
                    (float)MaxBlocks));
            blockSize = Mathf.Max(blockSize, minBlock);

            int size = Mathf.Clamp(blockSize, 4, 96);
            int columns = Mathf.CeilToInt(rect.width / size);
            int rows = Mathf.CeilToInt(rect.height / size);
            float centerX = (columns - 1) * 0.5f;
            float centerY = (rows - 1) * 0.5f;
            float maxRadius = Mathf.Max(
                0.001f,
                Mathf.Sqrt(centerX * centerX + centerY * centerY));

            Color previousColor = GUI.color;
            GUI.color = new Color(0.005f, 0.012f, 0.008f, 1f);
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    float threshold;
                    switch (pattern)
                    {
                        case PixelRevealPattern.Scanline:
                            threshold = (y + 1f) / rows;
                            break;
                        case PixelRevealPattern.Radial:
                        {
                            float dx = x - centerX;
                            float dy = y - centerY;
                            threshold = Mathf.Sqrt(dx * dx + dy * dy) /
                                        maxRadius;
                            break;
                        }
                        default:
                        {
                            uint hash = (uint)(x * 73856093) ^
                                        (uint)(y * 19349663) ^
                                        0x9E3779B9u;
                            threshold = (hash & 0xFFFF) / 65535f;
                            break;
                        }
                    }

                    if (threshold > progress)
                    {
                        GUI.DrawTexture(
                            new Rect(
                                rect.x + x * size,
                                rect.y + y * size,
                                Mathf.Min(size, rect.xMax - (rect.x + x * size)),
                                Mathf.Min(size, rect.yMax - (rect.y + y * size))),
                            Texture2D.whiteTexture);
                    }
                }
            }

            GUI.color = previousColor;
        }
    }
}
