using System;
using BepInEx.Configuration;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class TooltipSettings
    {
        public readonly ConfigEntry<bool> Enabled;
        public readonly ConfigEntry<float> Delay;
        public readonly ConfigEntry<float> OffsetX;
        public readonly ConfigEntry<float> OffsetY;
        public readonly ConfigEntry<float> MaxWidth;
        public readonly ConfigEntry<int> FontSize;
        public readonly ConfigEntry<float> BackgroundOpacity;

        public TooltipSettings(ConfigFile config)
        {
            Enabled = config.Bind(
                "Hover Tooltip",
                "Enabled",
                true,
                "Show a follow-cursor explanation for controls.");
            Delay = config.Bind(
                "Hover Tooltip",
                "Delay",
                0.35f,
                new ConfigDescription(
                    "Seconds before the explanation appears.",
                    new AcceptableValueRange<float>(0f, 2f)));
            OffsetX = config.Bind(
                "Hover Tooltip",
                "Offset X",
                18f,
                new ConfigDescription(
                    "Horizontal offset from the cursor.",
                    new AcceptableValueRange<float>(-80f, 80f)));
            OffsetY = config.Bind(
                "Hover Tooltip",
                "Offset Y",
                18f,
                new ConfigDescription(
                    "Vertical offset from the cursor.",
                    new AcceptableValueRange<float>(-80f, 80f)));
            MaxWidth = config.Bind(
                "Hover Tooltip",
                "Max Width",
                420f,
                new ConfigDescription(
                    "Maximum tooltip width in screen pixels.",
                    new AcceptableValueRange<float>(160f, 900f)));
            FontSize = config.Bind(
                "Hover Tooltip",
                "Font Size",
                11,
                new ConfigDescription(
                    "Tooltip font size.",
                    new AcceptableValueRange<int>(8, 24)));
            BackgroundOpacity = config.Bind(
                "Hover Tooltip",
                "Background Opacity",
                0.94f,
                new ConfigDescription(
                    "Tooltip background opacity.",
                    new AcceptableValueRange<float>(0.2f, 1f)));
        }
    }

    internal sealed class TooltipController
    {
        private readonly TooltipSettings _settings;
        private GUIStyle _labelStyle;
        private Font _styleFont;
        private int _styleFontSize;
        private string _activeTip = string.Empty;
        private float _hoverStart;

        public TooltipController(TooltipSettings settings)
        {
            _settings = settings;
        }

        public void Reset()
        {
            _activeTip = string.Empty;
            _hoverStart = 0f;
        }

        public void Draw(
            string candidateTip = null,
            bool blocked = false,
            float alpha = 1f)
        {
            if (_settings == null || !_settings.Enabled.Value || blocked)
            {
                Reset();
                return;
            }

            if (Event.current == null ||
                Event.current.type != EventType.Repaint)
            {
                return;
            }

            string tip = candidateTip ?? string.Empty;
            if (string.IsNullOrEmpty(tip))
            {
                Reset();
                return;
            }

            if (!string.Equals(tip, _activeTip, StringComparison.Ordinal))
            {
                _activeTip = tip;
                _hoverStart = Time.unscaledTime;
            }

            if (Time.unscaledTime - _hoverStart < _settings.Delay.Value)
            {
                return;
            }

            float maxWidth = Mathf.Clamp(
                _settings.MaxWidth.Value,
                160f,
                Mathf.Max(160f, Screen.width - 24f));
            Font bodyFont = StaUi.BodyFont;
            if (_labelStyle == null ||
                _styleFontSize != _settings.FontSize.Value ||
                !ReferenceEquals(_styleFont, bodyFont))
            {
                _styleFont = bodyFont;
                _styleFontSize = _settings.FontSize.Value;
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = _settings.FontSize.Value,
                    font = bodyFont != null ? bodyFont : GUI.skin.font,
                    wordWrap = true,
                    richText = false,
                    clipping = TextClipping.Clip,
                    alignment = TextAnchor.UpperLeft,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0),
                    border = new RectOffset(0, 0, 0, 0)
                };
            }

            const float padX = 10f;
            const float padY = 8f;
            GUIContent content = new GUIContent(tip);
            _labelStyle.wordWrap = false;
            Vector2 unwrapped = _labelStyle.CalcSize(content);
            _labelStyle.wordWrap = true;
            float maxHeight = Mathf.Max(40f, Screen.height - 24f);
            float width = Mathf.Clamp(
                unwrapped.x + padX * 2f,
                120f,
                maxWidth);
            float height = Mathf.Min(
                _labelStyle.CalcHeight(content, Mathf.Max(40f, width - padX * 2f)) +
                padY * 2f,
                Mathf.Min(maxHeight, 420f));

            Vector2 mouse = Event.current != null
                ? Event.current.mousePosition
                : Vector2.zero;
            float offsetX = _settings.OffsetX.Value;
            float offsetY = _settings.OffsetY.Value;
            const float margin = 8f;
            float rootWidth = Mathf.Max(1f, Screen.width);
            float rootHeight = Mathf.Max(1f, Screen.height);

            Rect rect = new Rect(
                mouse.x + offsetX,
                mouse.y + offsetY,
                width,
                height);
            if (rect.xMax > rootWidth - margin)
            {
                float flipped = mouse.x - Mathf.Abs(offsetX) - width;
                rect.x = flipped >= margin
                    ? flipped
                    : rootWidth - margin - width;
            }

            if (rect.yMax > rootHeight - margin)
            {
                float flipped = mouse.y - Mathf.Abs(offsetY) - height;
                rect.y = flipped >= margin
                    ? flipped
                    : rootHeight - margin - height;
            }

            rect.x = Mathf.Clamp(
                rect.x,
                margin,
                Mathf.Max(margin, rootWidth - margin - width));
            rect.y = Mathf.Clamp(
                rect.y,
                margin,
                Mathf.Max(margin, rootHeight - margin - height));

            Color accent = StaUi.Accent;
            if (accent.a <= 0.001f)
            {
                accent = new Color(0.85f, 0.9f, 0.9f, 1f);
            }

            Color text = StaUi.Text;
            if (text.a <= 0.001f)
            {
                text = new Color(0.94f, 0.97f, 0.96f, 1f);
            }

            Color window = StaUi.Window;
            if (window.a <= 0.001f)
            {
                window = new Color(0.02f, 0.03f, 0.03f, 1f);
            }

            float opacity = Mathf.Clamp01(_settings.BackgroundOpacity.Value) *
                            Mathf.Clamp01(alpha);

            int previousDepth = GUI.depth;
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            Color previousContentColor = GUI.contentColor;
            Color previousBackgroundColor = GUI.backgroundColor;
            bool previousEnabled = GUI.enabled;
            try
            {
                GUI.depth = -4000;
                GUI.matrix = Matrix4x4.identity;
                GUI.enabled = true;

                // Subtle soft shadow and accent glow behind the card.
                GUI.color = new Color(0f, 0f, 0f, 0.38f * opacity);
                GUI.DrawTexture(
                    new Rect(
                        rect.x - 3f,
                        rect.y - 2f,
                        rect.width + 6f,
                        rect.height + 5f),
                    Texture2D.whiteTexture);
                GUI.color = new Color(
                    accent.r,
                    accent.g,
                    accent.b,
                    0.16f * opacity);
                GUI.DrawTexture(
                    new Rect(
                        rect.x - 1f,
                        rect.y - 1f,
                        rect.width + 2f,
                        rect.height + 2f),
                    Texture2D.whiteTexture);

                Color background = Color.Lerp(window, Color.black, 0.18f);
                GUI.color = new Color(
                    background.r,
                    background.g,
                    background.b,
                    opacity);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);

                GUI.color = new Color(
                    accent.r,
                    accent.g,
                    accent.b,
                    0.85f * alpha);
                DrawOutline(rect);

                GUI.color = Color.white;
                _labelStyle.normal.textColor = new Color(
                    text.r,
                    text.g,
                    text.b,
                    Mathf.Clamp01(alpha));
                GUI.Label(
                    new Rect(
                        rect.x + padX,
                        rect.y + padY,
                        rect.width - padX * 2f,
                        rect.height - padY * 2f),
                    tip,
                    _labelStyle);
            }
            finally
            {
                GUI.depth = previousDepth;
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                GUI.contentColor = previousContentColor;
                GUI.backgroundColor = previousBackgroundColor;
                GUI.enabled = previousEnabled;
            }
        }

        private static void DrawOutline(Rect rect)
        {
            GUI.DrawTexture(
                new Rect(rect.x, rect.y, rect.width, 1f),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(rect.x, rect.yMax - 1f, rect.width, 1f),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(rect.x, rect.y, 1f, rect.height),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(rect.xMax - 1f, rect.y, 1f, rect.height),
                Texture2D.whiteTexture);
        }
    }
}
