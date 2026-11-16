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
        private string _activeTip = string.Empty;
        private float _hoverStart;

        public TooltipController(TooltipSettings settings)
        {
            _settings = settings;
        }

        public void Draw(string candidateTip = null)
        {
            if (_settings == null || !_settings.Enabled.Value)
            {
                return;
            }

            if (Event.current == null ||
                Event.current.type != EventType.Repaint)
            {
                return;
            }

            string tip = !string.IsNullOrEmpty(candidateTip)
                ? candidateTip
                : GUI.tooltip;
            if (string.IsNullOrEmpty(tip))
            {
                _activeTip = string.Empty;
                return;
            }

            if (!string.Equals(tip, _activeTip))
            {
                _activeTip = tip;
                _hoverStart = Time.unscaledTime;
            }

            if (Time.unscaledTime - _hoverStart < _settings.Delay.Value)
            {
                return;
            }

            float maxWidth = Mathf.Max(160f, _settings.MaxWidth.Value);
            if (_labelStyle == null ||
                _labelStyle.fontSize != _settings.FontSize.Value)
            {
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = _settings.FontSize.Value,
                    wordWrap = true,
                    richText = false
                };
            }

            float width = Mathf.Min(
                maxWidth,
                Mathf.Max(180f, Screen.width - 24f));
            Vector2 size = _labelStyle.CalcSize(new GUIContent(tip));
            float height = Mathf.Min(
                size.y + 16f,
                Mathf.Max(40f, Screen.height - 24f));
            if (size.x > width - 16f)
            {
                size = _labelStyle.CalcSize(new GUIContent(tip));
                height = Mathf.Min(
                    _labelStyle.CalcHeight(new GUIContent(tip), width - 16f) + 16f,
                    Mathf.Max(40f, Screen.height - 24f));
            }

            Vector2 mouse = Event.current != null
                ? Event.current.mousePosition
                : Vector2.zero;
            Rect rect = new Rect(
                mouse.x + _settings.OffsetX.Value,
                mouse.y + _settings.OffsetY.Value,
                width,
                height);
            if (rect.xMax > Screen.width - 8f)
            {
                rect.x = Screen.width - 8f - rect.width;
            }

            if (rect.yMax > Screen.height - 8f)
            {
                rect.y = Screen.height - 8f - rect.height;
            }

            rect.x = Mathf.Max(8f, rect.x);
            rect.y = Mathf.Max(8f, rect.y);

            int previousDepth = GUI.depth;
            GUI.depth = -4000;
            Color previous = GUI.color;
            GUI.color = new Color(
                0.01f,
                0.025f,
                0.018f,
                Mathf.Clamp01(_settings.BackgroundOpacity.Value));
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(0.2f, 0.8f, 0.45f, 0.9f);
            DrawOutline(rect);
            GUI.color = Color.white;
            _labelStyle.normal.textColor =
                new Color(0.78f, 1f, 0.85f, 1f);
            GUI.Label(
                new Rect(
                    rect.x + 8f,
                    rect.y + 8f,
                    rect.width - 16f,
                    rect.height - 16f),
                tip,
                _labelStyle);
            GUI.color = previous;
            GUI.depth = previousDepth;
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
