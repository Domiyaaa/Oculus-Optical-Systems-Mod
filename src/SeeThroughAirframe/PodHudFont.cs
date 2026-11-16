using System;
using System.IO;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class PodHudFont : IDisposable
    {
        public const string Characters =
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 .,:;+-*/()[]<>%=\u00B0'\"#@&_|\\!?$~^";
        private const int Columns = 10;
        private const int Rows = 8;
        private const float GlyphWidthRatio = 0.8f;

        private Texture2D _atlas;
        private Font _dynamicFont;
        private GUIStyle _dynamicStyle;
        private int _dynamicSize;
        private bool _loadAttempted;
        private GUIStyle _fallbackStyle;
        private int _fallbackSize;

        public bool IsReady => _atlas != null || _dynamicFont != null;
        public bool HasAtlas => _atlas != null;
        public float WidthRatio => GlyphWidthRatio;

        public void EnsureLoaded(Action<string> log)
        {
            if (_loadAttempted)
            {
                return;
            }

            _loadAttempted = true;
            try
            {
                _dynamicFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Consolas", "Cascadia Mono", "Courier New" },
                    20);
                if (_dynamicFont != null)
                {
                    log?.Invoke("Pod HUD smooth font ready.");
                }
            }
            catch
            {
                _dynamicFont = null;
            }

            try
            {
                string directory = Path.GetDirectoryName(
                    typeof(PodHudFont).Assembly.Location);
                if (string.IsNullOrEmpty(directory))
                {
                    directory = Path.Combine(
                        BepInEx.Paths.PluginPath,
                        "SeeThroughAirframe");
                }

                string path = Path.Combine(directory, "pod-font-atlas.png");
                if (!File.Exists(path))
                {
                    log?.Invoke("Pod HUD font atlas not found: " + path);
                    return;
                }

                byte[] bytes = File.ReadAllBytes(path);
                Texture2D atlas = new Texture2D(
                    2,
                    2,
                    TextureFormat.RGBA32,
                    false)
                {
                    name = "PilotVisionPodFontAtlas",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };
                if (!atlas.LoadImage(bytes))
                {
                    UnityEngine.Object.Destroy(atlas);
                    log?.Invoke("Pod HUD font atlas could not be decoded.");
                    return;
                }

                _atlas = atlas;
                log?.Invoke(
                    "Pod HUD pixel font atlas loaded: " +
                    atlas.width + "x" + atlas.height);
            }
            catch (Exception exception)
            {
                log?.Invoke(
                    "Pod HUD font atlas failed: " + exception.Message);
            }
        }

        public float Measure(
            string text,
            float glyphHeight,
            bool pixelated)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }

            if (pixelated && _atlas != null)
            {
                return text.Length * glyphHeight * GlyphWidthRatio;
            }

            if (_dynamicFont != null)
            {
                EnsureDynamicStyle(glyphHeight);
                return _dynamicStyle.CalcSize(
                    new GUIContent(text)).x;
            }

            return text.Length * glyphHeight * GlyphWidthRatio;
        }

        public void Draw(
            string text,
            float x,
            float y,
            float glyphHeight,
            Color color,
            bool pixelated)
        {
            if (string.IsNullOrEmpty(text) || glyphHeight <= 0.1f)
            {
                return;
            }

            if (pixelated && _atlas != null)
            {
                DrawAtlas(text, x, y, glyphHeight, color);
                return;
            }

            if (_dynamicFont != null)
            {
                EnsureDynamicStyle(glyphHeight);
                Color previousColor = GUI.color;
                GUI.color = color;
                GUI.Label(
                    new Rect(
                        x,
                        y,
                        _dynamicStyle.CalcSize(
                            new GUIContent(text)).x * 1.15f,
                        glyphHeight * 1.5f),
                    text,
                    _dynamicStyle);
                GUI.color = previousColor;
                return;
            }

            if (_atlas != null)
            {
                DrawAtlas(text, x, y, glyphHeight, color);
                return;
            }

            DrawFallback(text, x, y, glyphHeight, color);
        }

        private void DrawAtlas(
            string text,
            float x,
            float y,
            float glyphHeight,
            Color color)
        {
            float glyphWidth = glyphHeight * GlyphWidthRatio;
            Color previous = GUI.color;
            GUI.color = color;
            float cursor = x;
            for (int i = 0; i < text.Length; i++)
            {
                char value = char.ToUpperInvariant(text[i]);
                int glyph = Characters.IndexOf(value);
                if (glyph >= 0)
                {
                    int column = glyph % Columns;
                    int row = glyph / Columns;
                    if (row < Rows)
                    {
                        Rect uv = Rect.MinMaxRect(
                            column / (float)Columns,
                            1f - (row + 1) / (float)Rows,
                            (column + 1) / (float)Columns,
                            1f - row / (float)Rows);
                        GUI.DrawTextureWithTexCoords(
                            new Rect(cursor, y, glyphWidth, glyphHeight),
                            _atlas,
                            uv,
                            true);
                    }
                }

                cursor += glyphWidth;
            }

            GUI.color = previous;
        }

        public void DrawRight(
            string text,
            float right,
            float y,
            float glyphHeight,
            Color color,
            bool pixelated)
        {
            Draw(
                text,
                right - Measure(text, glyphHeight, pixelated),
                y,
                glyphHeight,
                color,
                pixelated);
        }

        public void DrawCentered(
            string text,
            float centerX,
            float y,
            float glyphHeight,
            Color color,
            bool pixelated)
        {
            Draw(
                text,
                centerX - Measure(text, glyphHeight, pixelated) * 0.5f,
                y,
                glyphHeight,
                color,
                pixelated);
        }

        private void EnsureDynamicStyle(float glyphHeight)
        {
            int size = Mathf.Max(
                8,
                Mathf.RoundToInt(glyphHeight * 0.82f));
            if (_dynamicStyle != null && _dynamicSize == size)
            {
                return;
            }

            _dynamicSize = size;
            _dynamicStyle = new GUIStyle(GUI.skin.label)
            {
                font = _dynamicFont,
                fontSize = size,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperLeft,
                clipping = TextClipping.Clip,
                wordWrap = false
            };
            _dynamicStyle.normal.textColor = Color.white;
        }

        private void DrawFallback(
            string text,
            float x,
            float y,
            float glyphHeight,
            Color color)
        {
            int size = Mathf.Max(8, Mathf.RoundToInt(glyphHeight * 0.82f));
            if (_fallbackStyle == null || _fallbackSize != size)
            {
                _fallbackSize = size;
                _fallbackStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = size,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.UpperLeft,
                    clipping = TextClipping.Clip,
                    wordWrap = false
                };
                _fallbackStyle.normal.textColor = Color.white;
            }

            Color previous = GUI.color;
            GUI.color = color;
            GUI.Label(
                new Rect(
                    x,
                    y,
                    Measure(text, glyphHeight, false) * 1.2f,
                    glyphHeight * 1.4f),
                text,
                _fallbackStyle);
            GUI.color = previous;
        }

        public void Dispose()
        {
            if (_atlas != null)
            {
                UnityEngine.Object.Destroy(_atlas);
                _atlas = null;
            }

            if (_dynamicFont != null)
            {
                UnityEngine.Object.Destroy(_dynamicFont);
                _dynamicFont = null;
            }
        }
    }
}
