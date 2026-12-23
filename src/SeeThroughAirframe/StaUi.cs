using UnityEngine;

namespace SeeThroughAirframe
{
    internal static class StaUi
    {
        public static Color Accent { get; private set; }
        public static Color Text { get; private set; }
        public static Color Window { get; private set; }
        public static Color Field { get; private set; }
        public static Color Panel { get; private set; }
        public static Color Card { get; private set; }
        public static Color Muted { get; private set; }
        public static Color Success { get; private set; }
        public static Color Warning { get; private set; }
        public static Color Error { get; private set; }

        public static GUIStyle Title;
        public static GUIStyle Header;
        public static GUIStyle Label;
        public static GUIStyle Small;
        public static GUIStyle Value;
        public static GUIStyle Button;
        public static GUIStyle PrimaryButton;
        public static GUIStyle DangerButton;
        public static GUIStyle Sidebar;
        public static GUIStyle SidebarActive;
        public static GUIStyle SidebarGroup;
        public static GUIStyle TextField;
        public static GUIStyle TableHeader;
        public static GUIStyle CardBox;
        public static GUIStyle ChipStyle;
        public static GUIStyle AxisLabel;

        public static Font BodyFont => _bodyFont;
        public static Font HeaderFont => _headerFont;
        public static Font ValueFont => _valueFont;

        private static Texture2D _windowTexture;
        private static Texture2D _panelTexture;
        private static Texture2D _cardTexture;
        private static Texture2D _fieldTexture;
        private static Texture2D _accentTexture;
        private static Texture2D _mutedTexture;
        private static Texture2D _warningTexture;
        private static Texture2D _errorTexture;
        private static bool _initialized;
        private static bool _themedOnce;
        private static float _fontScale;
        private static Font _bodyFont;
        private static Font _headerFont;
        private static Font _valueFont;
        private static bool _fontsApplied;

        public static void SetFonts(Font body, Font header, Font value)
        {
            _bodyFont = body;
            _headerFont = header != null
                ? header
                : (body != null ? body : _headerFont);
            _valueFont = value != null
                ? value
                : (body != null ? body : _valueFont);
            _fontsApplied = false;
            if (_initialized)
            {
                ApplyFonts();
            }
        }

        private static void ApplyFonts()
        {
            if (_fontsApplied)
            {
                return;
            }

            if (_bodyFont == null &&
                _headerFont == null &&
                _valueFont == null)
            {
                return;
            }

            _fontsApplied = true;
            Font body = _bodyFont != null ? _bodyFont : _valueFont;
            Font header = _headerFont != null
                ? _headerFont
                : (body != null ? body : _valueFont);
            Font value = _valueFont != null
                ? _valueFont
                : (_bodyFont != null ? _bodyFont : _headerFont);
            Title.font = header;
            Header.font = header;
            SidebarGroup.font = header;
            Label.font = body;
            Small.font = body;
            Button.font = body;
            PrimaryButton.font = body;
            DangerButton.font = body;
            Sidebar.font = body;
            SidebarActive.font = body;
            TextField.font = body;
            Value.font = value;
            TableHeader.font = value;
            ChipStyle.font = value;
            AxisLabel.font = value;
        }

        public static void Ensure(
            Color accent,
            Color text,
            Color window,
            Color field,
            float fontScale)
        {
            fontScale = Mathf.Clamp(fontScale, 0.8f, 1.5f);
            if (!_initialized)
            {
                CreateTextures();
                CreateStyles();
                _initialized = true;
            }

            bool changed =
                !_themedOnce ||
                Accent != accent ||
                Text != text ||
                Window != window ||
                Field != field ||
                !Mathf.Approximately(_fontScale, fontScale);
            ApplyFonts();
            if (!changed)
            {
                return;
            }

            _themedOnce = true;

            Accent = accent;
            Text = text;
            Window = window;
            Field = field;
            Panel = Color.Lerp(window, field, 0.52f);
            Card = Color.Lerp(window, field, 0.74f);
            Muted = Color.Lerp(text, window, 0.46f);
            Success = new Color(0.20f, 0.90f, 0.40f, 1f);
            Warning = new Color(1f, 0.72f, 0.25f, 1f);
            Error = new Color(0.96f, 0.32f, 0.28f, 1f);
            _fontScale = fontScale;

            SetTextureColor(_windowTexture, Window);
            SetTextureColor(_panelTexture, Panel);
            SetTextureColor(_cardTexture, Card);
            SetTextureColor(_fieldTexture, Field);
            SetTextureColor(_accentTexture, Accent);
            SetTextureColor(_mutedTexture, Muted);
            SetTextureColor(_warningTexture, Warning);
            SetTextureColor(_errorTexture, Error);

            int baseSize = Mathf.Max(9, Mathf.RoundToInt(12f * fontScale));
            Title.fontSize = baseSize + 4;
            Title.normal.textColor = Accent;
            Header.fontSize = baseSize + 1;
            Header.normal.textColor = Accent;
            Label.fontSize = baseSize;
            Label.normal.textColor = Text;
            Small.fontSize = Mathf.Max(8, baseSize - 1);
            Small.normal.textColor = Muted;
            Value.fontSize = baseSize;
            Value.normal.textColor = Text;
            Button.fontSize = baseSize;
            Button.normal.textColor = Text;
            Button.hover.textColor = Window;
            Button.active.textColor = Window;
            PrimaryButton.fontSize = baseSize;
            PrimaryButton.normal.textColor = Window;
            PrimaryButton.hover.textColor = Window;
            PrimaryButton.active.textColor = Window;
            DangerButton.fontSize = baseSize;
            DangerButton.normal.textColor = Color.white;
            DangerButton.hover.textColor = Color.white;
            DangerButton.active.textColor = Color.white;
            Sidebar.fontSize = baseSize;
            Sidebar.normal.textColor = Muted;
            Sidebar.hover.textColor = Text;
            SidebarActive.fontSize = baseSize;
            SidebarActive.normal.textColor = Window;
            SidebarActive.hover.textColor = Window;
            SidebarGroup.fontSize = Mathf.Max(8, baseSize - 2);
            SidebarGroup.normal.textColor = Muted;
            TextField.fontSize = baseSize;
            TextField.normal.textColor = Text;
            TextField.focused.textColor = Text;
            TableHeader.fontSize = Mathf.Max(8, baseSize - 1);
            TableHeader.normal.textColor = Accent;
            AxisLabel.fontSize = Mathf.Max(8, baseSize - 2);
            AxisLabel.normal.textColor = Muted;
            CardBox.padding.left = Mathf.RoundToInt(10f * fontScale);
            CardBox.padding.right = Mathf.RoundToInt(10f * fontScale);
            CardBox.padding.top = Mathf.RoundToInt(8f * fontScale);
            CardBox.padding.bottom = Mathf.RoundToInt(8f * fontScale);
        }

        public static void BeginCard(string title, string subtitle = null)
        {
            GUILayout.BeginVertical(CardBox);
            if (!string.IsNullOrEmpty(title))
            {
                GUILayout.Label(title, Header);
            }

            if (!string.IsNullOrEmpty(subtitle))
            {
                GUILayout.Label(subtitle, Small);
            }

            if (!string.IsNullOrEmpty(title))
            {
                Divider();
                GUILayout.Space(2f);
            }
        }

        public static void EndCard()
        {
            GUILayout.EndVertical();
            GUILayout.Space(8f);
        }

        public static void Row(
            string key,
            string value,
            float labelWidth = 180f,
            GUIStyle valueStyle = null)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(key, Small, GUILayout.Width(labelWidth));
            GUILayout.Label(
                string.IsNullOrEmpty(value) ? "-" : value,
                valueStyle != null ? valueStyle : Label);
            GUILayout.EndHorizontal();
        }

        public static void Divider()
        {
            Rect rect = GUILayoutUtility.GetRect(
                1f,
                1f,
                GUILayout.ExpandWidth(true));
            Color previous = GUI.color;
            GUI.color = new Color(
                Accent.r,
                Accent.g,
                Accent.b,
                0.45f * previous.a);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public static void Chip(
            string text,
            Color color,
            float width = 0f)
        {
            GUIStyle style = ChipStyle;
            Color previousBackground = GUI.backgroundColor;
            Color previousContent = GUI.contentColor;
            GUI.backgroundColor = color;
            GUI.contentColor = Window;
            GUILayout.Label(
                text,
                style,
                width > 0f
                    ? GUILayout.Width(width)
                    : GUILayout.ExpandWidth(false));
            GUI.backgroundColor = previousBackground;
            GUI.contentColor = previousContent;
        }

        public static void Sparkline(
            Rect rect,
            float[] samples,
            int count,
            float maxValue,
            Color color,
            float threshold = -1f)
        {
            if (rect.width < 4f || rect.height < 4f)
            {
                return;
            }

            Color previous = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, 0.12f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color;
            int columns = Mathf.Min(
                300,
                Mathf.Max(1, Mathf.FloorToInt(rect.width)));
            float columnWidth = rect.width / columns;
            for (int x = 0; x < columns; x++)
            {
                int index = count > 0
                    ? Mathf.Clamp(
                        Mathf.RoundToInt(
                            (x / Mathf.Max(1f, columns - 1f)) *
                            (count - 1)),
                        0,
                        count - 1)
                    : 0;
                float value = count > 0 && samples != null
                    ? samples[index]
                    : 0f;
                float normalized = Mathf.Clamp01(
                    value / Mathf.Max(0.001f, maxValue));
                float height = Mathf.Max(1f, normalized * rect.height);
                GUI.DrawTexture(
                    new Rect(
                        rect.x + x * columnWidth,
                        rect.yMax - height,
                        Mathf.Max(1f, columnWidth),
                        height),
                    Texture2D.whiteTexture);
            }

            if (threshold > 0f && threshold < maxValue)
            {
                float y = rect.yMax -
                          Mathf.Clamp01(threshold / maxValue) * rect.height;
                GUI.color = new Color(Error.r, Error.g, Error.b, 0.75f);
                GUI.DrawTexture(
                    new Rect(rect.x, y, rect.width, 1f),
                    Texture2D.whiteTexture);
            }

            GUI.color = previous;
        }

        public static void FrameTimeGraph(
            Rect rect,
            float[] samples,
            int count,
            float scaleMaxMs,
            float targetMs,
            float thresholdMs,
            float averageMs,
            float currentMs)
        {
            if (rect.width < 80f || rect.height < 60f)
            {
                return;
            }

            float left = 46f;
            float bottom = 18f;
            float top = 8f;
            float right = 8f;
            Rect plot = new Rect(
                rect.x + left,
                rect.y + top,
                Mathf.Max(1f, rect.width - left - right),
                Mathf.Max(1f, rect.height - top - bottom));
            float scaleMax = Mathf.Max(
                33f,
                Mathf.Max(scaleMaxMs, thresholdMs * 1.2f));

            Color previous = GUI.color;
            GUI.color = new Color(Window.r, Window.g, Window.b, 0.92f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(0f, 0f, 0f, 0.28f);
            GUI.DrawTexture(plot, Texture2D.whiteTexture);
            GUI.color = previous;

            int columns = Mathf.Min(
                300,
                Mathf.Max(1, Mathf.FloorToInt(plot.width)));
            float columnWidth = plot.width / columns;
            for (int x = 0; x < columns; x++)
            {
                int index = count > 0
                    ? Mathf.Clamp(
                        Mathf.RoundToInt(
                            (x / Mathf.Max(1f, columns - 1f)) *
                            (count - 1)),
                        0,
                        count - 1)
                    : 0;
                float value = count > 0 && samples != null
                    ? samples[index]
                    : 0f;
                float normalized = Mathf.Clamp01(value / scaleMax);
                float height = Mathf.Max(1f, normalized * plot.height);
                Color barColor = value >= thresholdMs
                    ? Error
                    : (value > targetMs * 1.05f ? Warning : Success);
                GUI.color = barColor;
                GUI.DrawTexture(
                    new Rect(
                        plot.x + x * columnWidth,
                        plot.yMax - height,
                        Mathf.Max(1f, columnWidth),
                        height),
                    Texture2D.whiteTexture);
            }

            DrawGraphLine(plot, targetMs, scaleMax, Success, 1f);
            DrawGraphLine(plot, thresholdMs, scaleMax, Error, 1f);
            if (averageMs > 0.01f)
            {
                DrawGraphLine(
                    plot,
                    averageMs,
                    scaleMax,
                    Color.Lerp(Text, Window, 0.2f),
                    1f);
            }

            GUI.color = new Color(Success.r, Success.g, Success.b, 0.9f);
            GUI.DrawTexture(
                new Rect(plot.xMax - 1f, plot.y, 1f, plot.height),
                Texture2D.whiteTexture);
            GUI.color = previous;

            GUI.Label(
                new Rect(rect.x, plot.yMax - 7f, left - 5f, 14f),
                "0",
                AxisLabel);
            DrawGraphLabel(plot, scaleMax, scaleMax, scaleMax.ToString("0"));
            GUI.Label(
                new Rect(plot.x, plot.yMax + 2f, 44f, 14f),
                "-10 s",
                Small);
            GUI.Label(
                new Rect(plot.xMax - 44f, plot.yMax + 2f, 44f, 14f),
                "now",
                Small);
            if (count <= 0)
            {
                GUI.Label(
                    new Rect(
                        plot.x + 8f,
                        plot.center.y - 8f,
                        plot.width - 16f,
                        16f),
                    "Waiting for frame samples...",
                    Small);
            }
        }

        private static void DrawGraphLine(
            Rect plot,
            float value,
            float scaleMax,
            Color color,
            float thickness)
        {
            if (value <= 0f || value > scaleMax)
            {
                return;
            }

            float y = plot.yMax -
                      Mathf.Clamp01(value / scaleMax) * plot.height;
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(
                new Rect(plot.x, y, plot.width, thickness),
                Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void DrawGraphLabel(
            Rect plot,
            float value,
            float scaleMax,
            string text)
        {
            if (value <= 0f || value > scaleMax)
            {
                return;
            }

            float y = plot.yMax -
                      Mathf.Clamp01(value / scaleMax) * plot.height;
            GUI.Label(
                new Rect(
                    plot.x - 44f,
                    y - 7f,
                    41f,
                    14f),
                text,
                AxisLabel);
        }

        public static void MeterBar(
            Rect rect,
            float value,
            float maxValue,
            Color color)
        {
            if (rect.width < 4f || rect.height < 2f)
            {
                return;
            }

            Color previous = GUI.color;
            GUI.color = new Color(Field.r, Field.g, Field.b, 0.85f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            float normalized = Mathf.Clamp01(
                value / Mathf.Max(0.001f, maxValue));
            GUI.color = color;
            GUI.DrawTexture(
                new Rect(
                    rect.x,
                    rect.y,
                    Mathf.Max(1f, rect.width * normalized),
                    rect.height),
                Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public static void DrawOutline(Rect rect, Color color, float thickness = 1f)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(
                new Rect(rect.x, rect.y, rect.width, thickness),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(rect.x, rect.yMax - thickness, rect.width, thickness),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(rect.x, rect.y, thickness, rect.height),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(rect.xMax - thickness, rect.y, thickness, rect.height),
                Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public static void DrawPanel(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void CreateTextures()
        {
            _windowTexture = CreateTexture("STA UI Window");
            _panelTexture = CreateTexture("STA UI Panel");
            _cardTexture = CreateTexture("STA UI Card");
            _fieldTexture = CreateTexture("STA UI Field");
            _accentTexture = CreateTexture("STA UI Accent");
            _mutedTexture = CreateTexture("STA UI Muted");
            _warningTexture = CreateTexture("STA UI Warning");
            _errorTexture = CreateTexture("STA UI Error");
        }

        private static void CreateStyles()
        {
            Title = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            Header = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            Label = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft
            };
            Small = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft
            };
            Value = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight
            };
            Button = new GUIStyle(GUI.skin.button)
            {
                padding = new RectOffset(8, 8, 4, 4),
                normal = { background = _fieldTexture },
                hover = { background = _accentTexture, textColor = Window },
                active = { background = _accentTexture, textColor = Window }
            };
            PrimaryButton = new GUIStyle(Button)
            {
                normal = { background = _accentTexture, textColor = Window },
                hover = { background = _accentTexture, textColor = Window },
                active = { background = _accentTexture, textColor = Window },
                fontStyle = FontStyle.Bold
            };
            DangerButton = new GUIStyle(Button)
            {
                normal = { background = _errorTexture, textColor = Color.white },
                hover = { background = _errorTexture, textColor = Color.white },
                active = { background = _errorTexture, textColor = Color.white }
            };
            Sidebar = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(12, 6, 4, 4),
                normal = { background = _panelTexture },
                hover = { background = _fieldTexture, textColor = Text },
                active = { background = _accentTexture, textColor = Window }
            };
            SidebarActive = new GUIStyle(Sidebar)
            {
                fontStyle = FontStyle.Bold,
                normal = { background = _accentTexture, textColor = Window },
                hover = { background = _accentTexture, textColor = Window },
                active = { background = _accentTexture, textColor = Window }
            };
            SidebarGroup = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(8, 4, 6, 2)
            };
            TextField = new GUIStyle(GUI.skin.textField)
            {
                padding = new RectOffset(6, 6, 4, 4),
                normal = { background = _fieldTexture },
                focused = { background = _fieldTexture }
            };
            TableHeader = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            AxisLabel = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight
            };
            CardBox = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(10, 10, 8, 8),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { background = _cardTexture }
            };
            ChipStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(8, 8, 2, 2),
                normal = { background = Texture2D.whiteTexture }
            };
            UpdateThemeStyles();
        }

        private static void UpdateThemeStyles()
        {
            if (Button == null)
            {
                return;
            }

            Button.normal.background = _fieldTexture;
            Button.hover.background = _accentTexture;
            Button.active.background = _accentTexture;
            PrimaryButton.normal.background = _accentTexture;
            PrimaryButton.hover.background = _accentTexture;
            PrimaryButton.active.background = _accentTexture;
            DangerButton.normal.background = _errorTexture;
            DangerButton.hover.background = _errorTexture;
            DangerButton.active.background = _errorTexture;
            Sidebar.normal.background = _panelTexture;
            Sidebar.hover.background = _fieldTexture;
            Sidebar.active.background = _accentTexture;
            SidebarActive.normal.background = _accentTexture;
            SidebarActive.hover.background = _accentTexture;
            SidebarActive.active.background = _accentTexture;
            TextField.normal.background = _fieldTexture;
            TextField.focused.background = _fieldTexture;
            CardBox.normal.background = _cardTexture;
            ChipStyle.normal.background = Texture2D.whiteTexture;
        }

        private static Texture2D CreateTexture(string name)
        {
            Texture2D texture = new Texture2D(
                1,
                1,
                TextureFormat.RGBA32,
                false)
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            return texture;
        }

        private static void SetTextureColor(Texture2D texture, Color color)
        {
            if (texture == null)
            {
                return;
            }

            texture.SetPixel(0, 0, color);
            texture.Apply();
        }
    }
}
